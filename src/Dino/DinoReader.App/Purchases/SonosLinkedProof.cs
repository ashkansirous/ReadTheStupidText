using System.Text;

namespace DinoReader;

/// <summary>
/// The subscription proof a linked Sonos home was last given (Slice 439, C4), kept on the device, and the call that swaps it at the Worker when the store gives a different one after a renewal or a change of plan
/// (<see cref="SonosProofRenewal"/> decides). Same on Android and iOS: <see cref="BookPurchases"/> reads each store's own proof after every store read (iOS StoreKit 2 transaction updates and Android Play Billing reads both
/// end there) and calls <see cref="RenewAsync"/>. The proof is a purchase token and the claim is the handle that finds the home at the Worker: both live in SecureStorage (Keychain on iOS, Keystore-backed on Android; Slice 466 item 3,
/// moved once from the old plain Preferences by <see cref="SonosProofMigration"/>) and go only to the Dino Worker, never to a log.
/// </summary>
internal static class SonosLinkedProof
{
    private const string ProofKey = "dino.sonos.linkedProof"; // the same name Preferences used, so the migration finds the old value
    private const string ClaimKey = "dino.sonos.linkClaim";
    private const string PendingClaimKey = "dino.sonos.pendingClaim";
    private const string SettledFingerprintKey = "dino.sonos.settledFingerprint";
    private const string SettledUntilKey = "dino.sonos.settledUntil";
    private const string LegacySettledProofKey = "dino.sonos.settledProof"; // before Slice 466 these held the raw proof and the time it settled; they are removed on load
    private const string LegacySettledAtKey = "dino.sonos.settledAt";
    private static readonly object Sync = new();
    private const string SonosEndpoint = StoreClient.BaseAddress + "/sonos";
    private const string JsonMime = "application/json";
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(20);
    private static readonly HttpClient Http = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly SemaphoreSlim LoadGate = new(1, 1);
    private static readonly SemaphoreSlim PersistGate = new(1, 1);
    private static readonly ISonosSecretStore Secrets = new MauiSecretStore();

    // Storage design (Slice 466, wave 2026-11-27): a load fills only a field still unknown in memory (S6); only a key the app changed since the load (dirty) is ever written or removed (S2), so a key that could not be read is left alone.
    private static bool _loaded;
    private static bool _proofKnown;
    private static bool _claimKnown;
    private static bool _settledKnown;
    private static bool _proofDirty;
    private static bool _claimDirty;
    private static string? _linked;
    private static string? _claim;
    private static string? _settledFingerprint;
    private static DateTimeOffset? _settledUntil;
    private static string? _latestCurrent;
    private static long _linkGeneration; // changes at every link or re-link (check-2 #3): a late renew answer is for the generation it was sent under, whatever the proof or claim is now

    private static bool Needed(string current)
    {
        lock (Sync)
        {
            return SonosProofRenewal.Needed(_linked, current, _claim, _settledFingerprint, _settledUntil, DateTimeOffset.UtcNow);
        }
    }

    /// <summary>Reads the kept values once: moves an old Preferences proof into SecureStorage first, then loads proof and claim into memory. A store that cannot be read counts as "nothing kept" (the link then needs a fresh Connect).</summary>
    private static async Task EnsureLoadedAsync()
    {
        if (Volatile.Read(ref _loaded))
        {
            return;
        }

        await LoadGate.WaitAsync();
        try
        {
            if (_loaded)
            {
                return;
            }

            Preferences.Default.Remove(LegacySettledProofKey);
            Preferences.Default.Remove(LegacySettledAtKey);
            (bool needProof, bool needClaim) = NeedsLoad();
            SonosLoad? proof = needProof ? await SonosProofMigration.LoadWithStatusAsync(Secrets, new PreferencesValues(), ProofKey) : null; // the Preferences copy stays the fallback until the SecureStorage write has succeeded and reads back (review finding 1)
            SonosRead? claim = needClaim ? await ReadSecretAsync(ClaimKey) : null;
            bool known = FillFromLoad(proof, claim);
            TraceLoaded(proof, claim);
            Volatile.Write(ref _loaded, known); // an unreadable store is retried on the next load (check-3 finding 1)
        }
        finally
        {
            LoadGate.Release();
        }
    }

    private static (bool Proof, bool Claim) NeedsLoad()
    {
        lock (Sync)
        {
            return (!_proofKnown, !_claimKnown);
        }
    }

    private static void TraceLoaded(SonosLoad? proof, SonosRead? claim)
    {
        PurchaseTrace.Line($"sonos proof loaded: migrated={proof?.Moved} hasProof={proof?.Value is not null} hasClaim={claim?.Value is not null}");
#if DEBUG
        Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[SonosLink] proof loaded migrated={proof?.Moved} hasProof={proof?.Value is not null} hasClaim={claim?.Value is not null}");
#endif
    }

    /// <summary>S6: a load fills only what memory does not know yet, under one lock, so a link or renew that wrote meanwhile (a settled fingerprint, hold, proof or claim) is never overwritten by a late or repeated load. True when proof and claim are both known.</summary>
    private static bool FillFromLoad(SonosLoad? proof, SonosRead? claim)
    {
        lock (Sync)
        {
            if (proof is { } p && !_proofKnown)
            {
                _linked = p.Value;
                _proofKnown = p.Readable;
            }

            if (claim is { } c && !_claimKnown)
            {
                _claim = c.Value;
                _claimKnown = !c.IsUnreadable;
            }

            if (!_settledKnown)
            {
                string fingerprint = Preferences.Default.Get(SettledFingerprintKey, string.Empty);
                long until = Preferences.Default.Get(SettledUntilKey, 0L);
                _settledFingerprint = fingerprint.Length > 0 ? fingerprint : null;
                _settledUntil = until > 0 ? new DateTimeOffset(until, TimeSpan.Zero) : null;
                _settledKnown = true;
            }

            return _proofKnown && _claimKnown;
        }
    }

    /// <summary>Check-3 finding 1: a read that throws deletes nothing and is Unreadable (the next load retries); only a read that returns no value is Absent.</summary>
    private static async Task<SonosRead> ReadSecretAsync(string key)
    {
        SonosRead read = await SonosProofVault.ReadAsync(Secrets, key);
        if (read.IsUnreadable)
        {
            PurchaseTrace.Line("sonos secret unreadable"); // Android removes a key it cannot decrypt itself; nothing here is written or removed for it
        }

        return read;
    }

    /// <summary>
    /// Notes what the Link screen just linked with (the Worker confirmed it): the proof the Worker kept (null when the home was linked without one, which forgets the old one) and the claim made for this link, so the app's idea
    /// of the linked proof follows the link and a proof bought later can be attached by the claim (Slice 466 item 1).
    /// </summary>
    public static async Task RememberAsync(string? proof, string? claim)
    {
        await EnsureLoadedAsync();
        SonosPersistResult saved = await RememberLockedAsync(proof, claim);
        if (!saved.ClaimSaved)
        {
            PurchaseTrace.Line("sonos pending claim kept: the claim is not saved yet"); // W2: the pending claim is the only durable copy until the claim key is written, so it stays (the next persist or link replaces it)
            return;
        }

        SonosPendingClaim.TryClear(Secrets, PendingClaimKey, name => PurchaseTrace.Line($"sonos pending claim not cleared: {name}")); // the link settled: the claim is now the remembered one; a failure never blocks the hand-back
    }

    /// <summary>The claim for <paramref name="code"/> (made once, saved with the code before the confirm call; see <see cref="SonosPendingClaim"/>).</summary>
    public static Task<string?> PendingClaimAsync(string code) => SonosPendingClaim.GetOrCreateAsync(Secrets, PendingClaimKey, code, DinoReader.Core.SonosLink.NewClaim, saved =>
    {
        if (!saved)
        {
            PurchaseTrace.Line("sonos pending claim not saved"); // W2: kept in memory by the link and persisted by RememberAsync
        }
    });

    private static async Task<SonosPersistResult> RememberLockedAsync(string? proof, string? claim)
    {
        lock (Sync) // review 3, finding 5: one lock for every write of the linked proof, so a renew that finishes after a re-link cannot overwrite the new proof (see Apply)
        {
            ForgetSettledLocked();
            SetLinkedLocked(proof); // a link is a newer source for both keys: memory is now what is true, whatever an earlier load could or could not read
            SetClaimLocked(claim);
            _linkGeneration = SonosProofRenewal.NextGeneration(_linkGeneration);
        }

        return await PersistAsync();
    }

    private static void SetLinkedLocked(string? value)
    {
        if (value != _linked)
        {
            Preferences.Default.Remove(ProofKey); // review high #2: a changed or dropped proof makes the old plain Preferences copy stale at once; were it kept until the SecureStorage write worked, a kill in between would load it as the linked proof (the Worker then answers 404). An unchanged value keeps it as the fallback.
        }

        _linked = value;
        _proofKnown = true;
        _proofDirty = true;
    }

    private static void SetClaimLocked(string? value)
    {
        _claim = value;
        _claimKnown = true;
        _claimDirty = true;
    }

    private static void ForgetSettledLocked()
    {
        _settledFingerprint = null;
        _settledUntil = null;
        _settledKnown = true;
        Preferences.Default.Remove(SettledFingerprintKey);
        Preferences.Default.Remove(SettledUntilKey);
    }

    /// <summary>
    /// Writes the proof and claim the app changed since they were loaded (dirty) to SecureStorage (removing what is null, through the tombstone), and only those: a key that was never changed, such as one that could not be read at load, is left
    /// alone (S2). Always writes what memory holds when its turn comes, so the last change wins whatever the order of the calls; a key whose write failed stays dirty for the next persist.
    /// </summary>
    private static async Task<SonosPersistResult> PersistAsync()
    {
        await PersistGate.WaitAsync();
        try
        {
            await PersistProofAsync();
            await PersistClaimAsync();
            lock (Sync)
            {
                return new SonosPersistResult(!_proofDirty, !_claimDirty); // W1: a key is saved when it is no longer dirty (nothing changed, or its write worked and memory still holds what was written)
            }
        }
        finally
        {
            PersistGate.Release();
        }
    }

    private static async Task PersistProofAsync()
    {
        string? proof;
        lock (Sync)
        {
            if (!_proofDirty)
            {
                return;
            }

            proof = _linked;
        }

        bool saved = await WriteSecretAsync(ProofKey, proof);
        if (saved)
        {
            Preferences.Default.Remove(ProofKey); // W1 (check-5 #1): the old plain Preferences copy is dropped only after the SecureStorage write or removal worked; until then it is the only copy that survives a kill
        }

        lock (Sync)
        {
            _proofDirty &= !(saved && _linked == proof);
        }
    }

    private static async Task PersistClaimAsync()
    {
        string? claim;
        lock (Sync)
        {
            if (!_claimDirty)
            {
                return;
            }

            claim = _claim;
        }

        bool saved = await WriteSecretAsync(ClaimKey, claim);
        lock (Sync)
        {
            _claimDirty &= !(saved && _claim == claim);
        }
    }

    private static async Task<bool> WriteSecretAsync(string key, string? value)
    {
        bool saved = value is null ? await SonosProofVault.RemoveAsync(Secrets, key) : await SonosProofVault.WriteAsync(Secrets, key, value);
        if (!saved)
        {
            PurchaseTrace.Line("sonos secret not saved"); // it stays in memory for this run only and is written again by the next persist
        }

        return saved;
    }

    /// <summary>
    /// Slice 466 item 11: the store read that gave <paramref name="current"/> (null: the subscription is gone) calls this at once, in read order (reads are serialized by BookPurchases), before the renew is queued. A queued renew for a
    /// proof that a newer read has replaced is skipped, so an older read can never overwrite a newer proof at the Worker.
    /// </summary>
    public static void NoteCurrent(string? current) => Volatile.Write(ref _latestCurrent, current);

    /// <summary>
    /// Sends the Worker the swap when <paramref name="current"/> differs from the linked proof (or attaches it by the claim when the home was linked without one). Never throws; a failure keeps the old proof for the next store read.
    /// Precondition (review high #6): the caller first told <see cref="NoteCurrent"/> the same proof, in read order; a renew whose proof is not the latest noted one is skipped as superseded (a null noted proof means the subscription is gone, so it is not "nothing newer known").
    /// </summary>
    public static async Task RenewAsync(string current)
    {
        await EnsureLoadedAsync();
        if (!Needed(current))
        {
            return;
        }

        await Gate.WaitAsync();
        try
        {
            await RenewThenFollowUpAsync(current);
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>Renew design (Slice 466, wave 2026-11-27): the answer is always applied to the proof the Worker holds; if the newest store proof then differs from it, one more renew held -> newest follows.</summary>
    private static async Task RenewThenFollowUpAsync(string current)
    {
        SonosProofRenewal.Outcome? outcome = await RenewLockedAsync(current);
        if (outcome != SonosProofRenewal.Outcome.Renewed)
        {
            return;
        }

        string? next;
        lock (Sync)
        {
            next = SonosProofRenewal.FollowUp(_linked, Volatile.Read(ref _latestCurrent), _claim);
        }

        if (next is not null && next != current)
        {
            await RenewLockedAsync(next);
        }
    }

    private static async Task<SonosProofRenewal.Outcome?> RenewLockedAsync(string current)
    {
        if (Volatile.Read(ref _latestCurrent) != current)
        {
            PurchaseTrace.Line("sonos proof renew: skipped, a newer store read replaced this proof");
#if DEBUG
            Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[SonosLink] proof renew skipped superseded");
#endif
            return null;
        }

        string? linked;
        string? claim;
        long generation;
        lock (Sync)
        {
            linked = _linked;
            claim = _claim;
            generation = _linkGeneration;
        }

        if (!Needed(current))
        {
            return null;
        }

        (int? status, string? body) = await PostAsync(SonosProofRenewal.Body(linked, current, claim));
        SonosProofRenewal.Outcome outcome = SonosProofRenewal.Interpret(status, body, linked); // W3: a claim-only 404 is not proof the home is gone
        await ApplyAsync(outcome, linked, generation, current);
        return outcome;
    }

    private static async Task ApplyAsync(SonosProofRenewal.Outcome outcome, string? sentFrom, long sentGeneration, string current)
    {
        bool relinked;
        lock (Sync)
        {
            relinked = SonosProofRenewal.Relinked(sentGeneration, _linkGeneration); // check-2 #3: a re-link changes the generation even when the proof (null before and after) does not; its answer is for a home link that is no longer the current one
            if (!relinked)
            {
                ApplyLocked(outcome, sentFrom, current);
            }
        }

        if (relinked)
        {
            PurchaseTrace.Line($"sonos proof renew: {outcome}, not applied (the home was linked again meanwhile)"); // check-1 #5: name the outcome so a split is visible
            return;
        }

        await PersistAsync();
        PurchaseTrace.Line($"sonos proof renew: {outcome}");
#if DEBUG
        Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[SonosLink] proof renew {outcome}");
#endif
    }

    private static void ApplyLocked(SonosProofRenewal.Outcome outcome, string? sentFrom, string current)
    {
        if (SonosProofRenewal.Settled(outcome))
        {
            SettleLocked(outcome, current);
        }
        else if (outcome == SonosProofRenewal.Outcome.Renewed)
        {
            ForgetSettledLocked();
            SetHeldLocked(SonosProofRenewal.HeldAfter(_linked, sentFrom, current, outcome));
        }
        else if (outcome == SonosProofRenewal.Outcome.HomeGone)
        {
            ForgetSettledLocked(); // medium review finding 2: no hold stays under the old fingerprint
            SetHeldLocked(SonosProofRenewal.HeldAfter(_linked, sentFrom, current, outcome));
            if (_claim is not null)
            {
                SetClaimLocked(null); // W3: only a renew that carried the old proof gets here (Interpret), so the Worker really knows no home for it: nothing more to send (an unread, unknown claim is not touched)
            }
        }
    }

    private static void SettleLocked(SonosProofRenewal.Outcome outcome, string current)
    {
        // review 3, findings 3, 4 and 7: a settled answer holds for this proof until it changes or its time passes (Slice 466 item 7: a 403 holds ten minutes, the others six hours), then the renew is posted once more
        DateTimeOffset until = DateTimeOffset.UtcNow + SonosProofRenewal.HoldFor(outcome);
        _settledFingerprint = SonosProofRenewal.Fingerprint(current);
        _settledUntil = until;
        _settledKnown = true;
        Preferences.Default.Set(SettledFingerprintKey, _settledFingerprint);
        Preferences.Default.Set(SettledUntilKey, until.UtcTicks);
    }

    /// <summary>A renew answer is a fresh value for the proof only when it changes it; an unchanged proof (maybe only the Preferences fallback of an unreadable store) is not written back.</summary>
    private static void SetHeldLocked(string? held)
    {
        if (held != _linked)
        {
            SetLinkedLocked(held);
        }
    }

    private static async Task<(int? Status, string? Body)> PostAsync(string body)
    {
        using var timeout = new CancellationTokenSource(CallTimeout);
        try
        {
            using var content = new StringContent(body, Encoding.UTF8, JsonMime);
            using HttpResponseMessage response = await Http.PostAsync(SonosEndpoint, content, timeout.Token);
            return ((int)response.StatusCode, await response.Content.ReadAsStringAsync(timeout.Token));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // no-fallback: an unreachable Worker or a timeout means "try again after the next store read"; the old proof stays
            return (null, null);
        }
    }

    /// <summary>Runs <see cref="RenewAsync"/> as a background task that is observed: a failure that escapes it is traced by type name only (never the proof), so it is not lost as an unobserved task exception.</summary>
    public static async Task RenewObservedAsync(string current)
    {
        try
        {
            await RenewAsync(current);
        }
        catch (Exception ex)
        {
            // no-fallback: the renew is best effort and runs again after the next store read; the failure is traced, never thrown into the purchase read
            PurchaseTrace.Line($"sonos proof renew failed: {ex.GetType().Name}");
        }
    }

    // MAUI's SecureStorage: Keychain on iOS, EncryptedSharedPreferences (Keystore) on Android.
    private sealed class MauiSecretStore : ISonosSecretStore
    {
        public Task<string?> GetAsync(string key) => SecureStorage.Default.GetAsync(key);

        public Task SetAsync(string key, string value) => SecureStorage.Default.SetAsync(key, value);

        public void Remove(string key) => SecureStorage.Default.Remove(key);
    }

    private sealed class PreferencesValues : ISonosLegacyValues
    {
        public string? Get(string key) => Preferences.Default.Get(key, string.Empty) is { Length: > 0 } value ? value : null;

        public void Remove(string key) => Preferences.Default.Remove(key);
    }
}

/// <summary>Write design W1: which keys one persist left saved. Each key's write result has one owner, <c>SonosLinkedProof.PersistAsync</c>; a caller that would drop another copy of the value (the Preferences proof, the pending claim) asks this first.</summary>
internal readonly record struct SonosPersistResult(bool ProofSaved, bool ClaimSaved);
