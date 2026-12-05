namespace DinoReader;

/// <summary>Where the Sonos link's secrets live (Slice 466 item 3): the Keychain on iOS, the Keystore-backed encrypted store on Android. A seam so the move from Preferences is tested without a device.</summary>
public interface ISonosSecretStore
{
    Task<string?> GetAsync(string key);

    Task SetAsync(string key, string value);

    void Remove(string key);
}

/// <summary>The plain Preferences the proof was kept in before Slice 466; read once to move the value, then emptied.</summary>
public interface ISonosLegacyValues
{
    string? Get(string key);

    void Remove(string key);
}

/// <summary>What one read of a secret gave (Slice 466, storage design 2026-11-27, S1): a value, nothing kept (no key or an empty string), or a read that threw.</summary>
public enum SonosReadKind
{
    Value,
    Absent,
    Unreadable,
}

public readonly record struct SonosRead(SonosReadKind Kind, string? Value)
{
    public static SonosRead Unreadable => new(SonosReadKind.Unreadable, null);

    public bool IsUnreadable => Kind == SonosReadKind.Unreadable;

    public static SonosRead Of(string? value) => value is { Length: > 0 } ? new(SonosReadKind.Value, value) : new(SonosReadKind.Absent, null);
}

/// <summary>
/// The only code that reads, writes or removes a stored Sonos secret (storage design S1 to S3). A read is Value, Absent or Unreadable; a throwing read is never "absent". A removal writes an empty string first (a tombstone, read back
/// as Absent) and then removes, so a remove that fails still leaves nothing a later load can bring back.
/// </summary>
public static class SonosProofVault
{
    public static async Task<SonosRead> ReadAsync(ISonosSecretStore secure, string key)
    {
        try
        {
            return SonosRead.Of(await secure.GetAsync(key));
        }
        catch (Exception)
        {
            // no-fallback: an unreadable secret (locked Keychain, store not ready) is reported as Unreadable; the caller touches nothing and reads again on its next load
            return SonosRead.Unreadable;
        }
    }

    /// <summary>True when the value was stored (the store accepted it).</summary>
    public static async Task<bool> WriteAsync(ISonosSecretStore secure, string key, string value)
    {
        try
        {
            await secure.SetAsync(key, value);
            return true;
        }
        catch (Exception)
        {
            // no-fallback: a secret that cannot be saved stays in memory for this run only; the caller writes it again on its next change
            return false;
        }
    }

    /// <summary>Tombstone, then remove (S3). True when the key now reads Absent: the remove worked, or at least the tombstone did. The tombstone is best effort (check-5 #5): an empty-string write that throws (not yet seen on an iOS Keychain) leaves the removal resting on Remove alone, and the result is then true only when that worked.</summary>
    public static async Task<bool> RemoveAsync(ISonosSecretStore secure, string key)
    {
        await WriteAsync(secure, key, string.Empty);
        try
        {
            secure.Remove(key);
        }
        catch (Exception)
        {
            // no-fallback: a failed remove leaves the tombstone (read back as Absent) when it was written; the read-back below decides whether anything is left
        }

        // Review high #3: MAUI's Remove reports a failed or missing key with a bool, not an exception, so success is what the store reads back, never that Remove did not throw.
        return (await ReadAsync(secure, key)).Kind == SonosReadKind.Absent;
    }
}

/// <summary>
/// The claim made for a link code that is not confirmed yet (Slice 466 item 1, medium review finding 1), kept with its code in the secret store so a process kill between the Worker's confirm answer and the proof save
/// still renews with the claim the Worker kept (the Worker stores the claim of the latest confirm, check-2 R4, so a retry must send this same claim). Stored as "claim:code" (a claim is hex, so the first colon splits it).
/// </summary>
public static class SonosPendingClaim
{
    private const char Separator = ':';

    /// <summary>
    /// The claim kept for <paramref name="code"/>; a new one (from <paramref name="newClaim"/>, made once, saved with the code) only when the key reads Absent or holds the claim of another code (stale, replaced).
    /// A key that reads Unreadable gives null: no claim this run, never a second claim (storage design S4). A save that fails still returns the one claim made, kept in memory by the caller.
    /// </summary>
    public static async Task<string?> GetOrCreateAsync(ISonosSecretStore secure, string key, string code, Func<string> newClaim, Action<bool>? onSaved = null)
    {
        SonosRead kept = await SonosProofVault.ReadAsync(secure, key);
        if (kept.IsUnreadable)
        {
            return null;
        }

        if (kept.Value is { } value && Decode(value, code) is { } claim)
        {
            return claim;
        }

        string created = newClaim();
        bool saved = await SonosProofVault.WriteAsync(secure, key, $"{created}{Separator}{code}");
        onSaved?.Invoke(saved); // W2 (check-5 #4): the write result is reported, not dropped; the claim is still returned (the link settles with it in memory and RememberAsync persists it, keeping the pending copy until it has)
        return created;
    }

    /// <summary>The only way to remove the kept claim (the link settled; S7): a store that throws is reported to <paramref name="onFailure"/> (the exception type name) and never stops the caller (check-3 finding 5): the link already settled, so a stale pending claim is harmless (it is bound to its code and replaced by the next code), which is why no tombstone is written.</summary>
    public static void TryClear(ISonosSecretStore secure, string key, Action<string> onFailure)
    {
        try
        {
            secure.Remove(key);
        }
        catch (Exception ex)
        {
            // no-fallback: a pending claim that cannot be removed is replaced by the next link code; the failure is traced by type name and the Sonos hand-back goes on
            onFailure(ex.GetType().Name);
        }
    }

    private static string? Decode(string kept, string code)
    {
        int split = kept.IndexOf(Separator);
        return split > 0 && string.Equals(kept[(split + 1)..], code, StringComparison.Ordinal) ? kept[..split] : null;
    }
}

/// <summary>
/// Moves a value from the old plain Preferences into the secret store (Slice 466 item 3), once. Plain .NET, so it is unit-tested; <see cref="SonosLinkedProof"/> runs it before the first read.
/// </summary>
public static class SonosProofMigration
{
    /// <summary>The value the app should use: the secret store's, else (only while the move has not succeeded) the Preferences copy, so a store that cannot be used never hides the proof.</summary>
    public static async Task<string?> LoadAsync(ISonosSecretStore secure, ISonosLegacyValues legacy, string key) => (await LoadWithStatusAsync(secure, legacy, key)).Value;

    /// <summary>
    /// Like <see cref="LoadAsync"/>, and says whether the store could be read. A read that throws (Unreadable) deletes, writes and migrates nothing (check-3 finding 1, S2): <c>Readable</c> is false so the caller retries on its next load.
    /// The migration runs only when the key reads Absent (S5): it copies a non-empty legacy value, reads it back, and only then clears the legacy copy. <c>Readable</c> is true only when the final read succeeded on the first try or after a fresh write.
    /// </summary>
    public static async Task<SonosLoad> LoadWithStatusAsync(ISonosSecretStore secure, ISonosLegacyValues legacy, string key)
    {
        SonosRead stored = await SonosProofVault.ReadAsync(secure, key);
        if (stored.IsUnreadable)
        {
            string? fallback = legacy.Get(key); // review finding 1: the Preferences copy is the only copy an unreadable store cannot hide
            return new SonosLoad(fallback, false, fallback is null);
        }

        if (stored.Value is not null)
        {
            legacy.Remove(key); // the store wins; a legacy copy is stale
            return new SonosLoad(stored.Value, true, true);
        }

        return await MigrateAbsentAsync(secure, legacy, key);
    }

    /// <summary>True when no legacy value is left in Preferences after the move was tried (nothing to move, the store held a value, or the copy was read back and cleared). A store that throws leaves the legacy value for the next start.</summary>
    public static async Task<bool> MigrateAsync(ISonosSecretStore secure, ISonosLegacyValues legacy, string key) => (await LoadWithStatusAsync(secure, legacy, key)).Moved;

    private static async Task<SonosLoad> MigrateAbsentAsync(ISonosSecretStore secure, ISonosLegacyValues legacy, string key)
    {
        if (legacy.Get(key) is not { Length: > 0 } old)
        {
            return new SonosLoad(null, true, true);
        }

        bool stored = await SonosProofVault.WriteAsync(secure, key, old) && await ReadsBackAsync(secure, key, old);
        if (stored)
        {
            legacy.Remove(key);
        }

        return new SonosLoad(old, stored, stored);
    }

    private static async Task<bool> ReadsBackAsync(ISonosSecretStore secure, string key, string expected) => (await SonosProofVault.ReadAsync(secure, key)).Value == expected;
}

/// <summary>What <see cref="SonosProofMigration.LoadWithStatusAsync"/> found: the value to use, whether the store was read cleanly, and whether no legacy copy is left.</summary>
public readonly record struct SonosLoad(string? Value, bool Readable, bool Moved);
