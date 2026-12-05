using System.Text.Json;
using DinoReader;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

// Slice 466 item 3: the one-time move of the Sonos proof from plain Preferences to SecureStorage (Keychain / Keystore).
public class SonosProofVaultTests
{
    private const string Key = "dino.sonos.linkedProof";
    private const string Proof = "ios:uk.sirous.dinoreader.sub.monthly:txn-100001";

    private sealed class FakeSecure(bool throws = false) : ISonosSecretStore
    {
        public Dictionary<string, string> Values { get; } = [];

        public bool ThrowOnGet { get; set; } = throws;

        public bool ThrowOnSet { get; set; } = throws;

        public bool ThrowOnRemove { get; set; }

        public Task<string?> GetAsync(string key) => ThrowOnGet ? throw new InvalidOperationException("no keys") : Task.FromResult(Values.TryGetValue(key, out string? v) ? v : null);

        public Task SetAsync(string key, string value) => ThrowOnSet ? throw new InvalidOperationException("no keys") : Task.FromResult(Values[key] = value);

        public void Remove(string key)
        {
            if (ThrowOnRemove)
            {
                throw new InvalidOperationException("no keys");
            }

            Values.Remove(key);
        }
    }

    private sealed class FakeLegacy : ISonosLegacyValues
    {
        public Dictionary<string, string> Values { get; } = [];

        public string? Get(string key) => Values.TryGetValue(key, out string? v) ? v : null;

        public void Remove(string key) => Values.Remove(key);
    }

    [Fact]
    public async Task AnOldPreferencesProof_IsCopiedToTheSecretStoreAndRemovedFromPreferences()
    {
        var secure = new FakeSecure();
        var legacy = new FakeLegacy { Values = { [Key] = Proof } };
        Assert.True(await SonosProofMigration.MigrateAsync(secure, legacy, Key));
        Assert.Equal(Proof, secure.Values[Key]);
        Assert.Empty(legacy.Values);
    }

    [Fact]
    public async Task ASecretStoreThatAlreadyHoldsAValue_Wins_AndPreferencesIsStillEmptied()
    {
        var secure = new FakeSecure { Values = { [Key] = "newer" } };
        var legacy = new FakeLegacy { Values = { [Key] = Proof } };
        Assert.True(await SonosProofMigration.MigrateAsync(secure, legacy, Key));
        Assert.Equal("newer", secure.Values[Key]);
        Assert.Empty(legacy.Values);
    }

    [Fact]
    public async Task NothingInPreferences_ChangesNothing_AndRunsTwiceSafely()
    {
        var secure = new FakeSecure { Values = { [Key] = Proof } };
        var legacy = new FakeLegacy();
        Assert.True(await SonosProofMigration.MigrateAsync(secure, legacy, Key));
        Assert.True(await SonosProofMigration.MigrateAsync(secure, legacy, Key));
        Assert.Equal(Proof, secure.Values[Key]);
    }

    [Fact]
    public async Task ASecretStoreThatThrows_KeepsThePreferencesValueForTheNextStart()
    {
        var secure = new FakeSecure(throws: true);
        var legacy = new FakeLegacy { Values = { [Key] = Proof } };
        Assert.False(await SonosProofMigration.MigrateAsync(secure, legacy, Key));
        Assert.Equal(Proof, legacy.Values[Key]);
    }

    [Fact]
    public async Task LoadAsync_WithAStoreThatThrows_StillReturnsThePreferencesProof()
    {
        var secure = new FakeSecure(throws: true);
        var legacy = new FakeLegacy { Values = { [Key] = Proof } };
        Assert.Equal(Proof, await SonosProofMigration.LoadAsync(secure, legacy, Key));
        Assert.Equal(Proof, legacy.Values[Key]);
    }

    [Fact]
    public async Task LoadWithStatus_WhenTheReadThrows_DeletesNothing_AndIsNotReadable()
    {
        var secure = new FakeSecure(throws: true) { Values = { [Key] = Proof } };
        SonosLoad load = await SonosProofMigration.LoadWithStatusAsync(secure, new FakeLegacy(), Key);
        Assert.Null(load.Value);
        Assert.False(load.Readable);
        Assert.Equal(Proof, secure.Values[Key]);
    }

    [Fact]
    public async Task LoadWithStatus_WhenTheReadReturnsNothing_IsReadableAndAbsent()
    {
        SonosLoad load = await SonosProofMigration.LoadWithStatusAsync(new FakeSecure(), new FakeLegacy(), Key);
        Assert.Null(load.Value);
        Assert.True(load.Readable);
    }

    [Fact]
    public async Task Read_GivesValueAbsentOrUnreadable_AndAnEmptyStringIsAbsent()
    {
        var secure = new FakeSecure { Values = { [Key] = Proof, ["empty"] = string.Empty } };
        Assert.Equal(new SonosRead(SonosReadKind.Value, Proof), await SonosProofVault.ReadAsync(secure, Key));
        Assert.Equal(SonosReadKind.Absent, (await SonosProofVault.ReadAsync(secure, "empty")).Kind);
        Assert.Equal(SonosReadKind.Absent, (await SonosProofVault.ReadAsync(secure, "none")).Kind);
        secure.ThrowOnGet = true;
        Assert.Equal(SonosReadKind.Unreadable, (await SonosProofVault.ReadAsync(secure, Key)).Kind);
    }

    [Fact]
    public async Task Remove_WritesATombstoneThenRemoves_AndAFailedRemoveStillReadsAbsent()
    {
        var secure = new FakeSecure { Values = { [Key] = Proof } };
        Assert.True(await SonosProofVault.RemoveAsync(secure, Key));
        Assert.False(secure.Values.ContainsKey(Key));

        secure.Values[Key] = Proof;
        secure.ThrowOnRemove = true;
        Assert.True(await SonosProofVault.RemoveAsync(secure, Key));
        Assert.Equal(string.Empty, secure.Values[Key]);
        Assert.Equal(SonosReadKind.Absent, (await SonosProofVault.ReadAsync(secure, Key)).Kind);
        Assert.Null(await SonosProofMigration.LoadAsync(secure, new FakeLegacy(), Key));
    }

    [Fact]
    public async Task Remove_ThatDoesNotThrowButLeavesTheValue_ReportsFalse()
    {
        var secure = new KeepsValueOnRemove { Values = { [Key] = Proof } };
        Assert.False(await SonosProofVault.RemoveAsync(secure, Key));
    }

    private sealed class KeepsValueOnRemove : ISonosSecretStore
    {
        public Dictionary<string, string> Values { get; } = [];

        public Task<string?> GetAsync(string key) => Task.FromResult(Values.TryGetValue(key, out string? v) ? v : null);

        public Task SetAsync(string key, string value) => throw new InvalidOperationException("no keys");

        public void Remove(string key)
        {
        }
    }

    [Fact]
    public async Task Remove_ThatCanNeitherTombstoneNorRemove_ReportsFalse()
    {
        var secure = new FakeSecure { Values = { [Key] = Proof }, ThrowOnSet = true, ThrowOnRemove = true };
        Assert.False(await SonosProofVault.RemoveAsync(secure, Key));
        Assert.Equal(Proof, secure.Values[Key]);
    }

    [Fact]
    public async Task Migration_RunsOnlyWhenTheStoreReadsAbsent_AndNeverTouchesAnUnreadableKey()
    {
        var secure = new FakeSecure { ThrowOnGet = true };
        var legacy = new FakeLegacy { Values = { [Key] = Proof } };
        SonosLoad load = await SonosProofMigration.LoadWithStatusAsync(secure, legacy, Key);
        Assert.Equal(Proof, load.Value);
        Assert.False(load.Readable);
        Assert.False(load.Moved);
        Assert.Empty(secure.Values);
        Assert.Equal(Proof, legacy.Values[Key]);
    }

    [Fact]
    public async Task Migration_TreatsAnEmptyLegacyValueAsAbsent_AndAnEmptyStoreValueAsAbsent()
    {
        var secure = new FakeSecure { Values = { [Key] = string.Empty } };
        var legacy = new FakeLegacy { Values = { [Key] = string.Empty } };
        SonosLoad load = await SonosProofMigration.LoadWithStatusAsync(secure, legacy, Key);
        Assert.Null(load.Value);
        Assert.True(load.Readable);
        Assert.Equal(string.Empty, secure.Values[Key]);
    }

    [Fact]
    public async Task Migration_KeepsTheLegacyCopy_WhenTheWriteSucceedsButTheReadBackFails()
    {
        var secure = new ReadBackFails();
        var legacy = new FakeLegacy { Values = { [Key] = Proof } };
        SonosLoad load = await SonosProofMigration.LoadWithStatusAsync(secure, legacy, Key);
        Assert.Equal(Proof, load.Value);
        Assert.False(load.Readable);
        Assert.False(load.Moved);
        Assert.Equal(Proof, legacy.Values[Key]);
    }

    [Fact]
    public async Task Migration_WhoseFirstReadThrowsButTheReReadWorks_IsNotReadableUntilAFreshLoad()
    {
        var secure = new FakeSecure { ThrowOnGet = true };
        var legacy = new FakeLegacy { Values = { [Key] = Proof } };
        Assert.False((await SonosProofMigration.LoadWithStatusAsync(secure, legacy, Key)).Readable);
        secure.ThrowOnGet = false;
        SonosLoad second = await SonosProofMigration.LoadWithStatusAsync(secure, legacy, Key);
        Assert.True(second.Readable);
        Assert.Equal(Proof, secure.Values[Key]);
        Assert.Empty(legacy.Values);
    }

    private sealed class ReadBackFails : ISonosSecretStore
    {
        private bool _written;

        public Task<string?> GetAsync(string key) => _written ? throw new InvalidOperationException("no keys") : Task.FromResult<string?>(null);

        public Task SetAsync(string key, string value)
        {
            _written = true;
            return Task.CompletedTask;
        }

        public void Remove(string key)
        {
        }
    }

    [Fact]
    public void TryClear_WhenTheStoreThrows_ReportsAndDoesNotThrow()
    {
        string? reported = null;
        SonosPendingClaim.TryClear(new ThrowingRemove(), "k", name => reported = name);
        Assert.Equal(nameof(InvalidOperationException), reported);
    }

    private sealed class ThrowingRemove : ISonosSecretStore
    {
        public Task<string?> GetAsync(string key) => Task.FromResult<string?>(null);

        public Task SetAsync(string key, string value) => Task.CompletedTask;

        public void Remove(string key) => throw new InvalidOperationException("no keys");
    }

    [Fact]
    public async Task LoadAsync_AfterTheMove_ReturnsTheStoredProof_AndPreferencesIsEmpty()
    {
        var secure = new FakeSecure();
        var legacy = new FakeLegacy { Values = { [Key] = Proof } };
        Assert.Equal(Proof, await SonosProofMigration.LoadAsync(secure, legacy, Key));
        Assert.Empty(legacy.Values);
    }

    [Fact]
    public async Task LoadAsync_WithNothingAnywhere_ReturnsNull()
    {
        Assert.Null(await SonosProofMigration.LoadAsync(new FakeSecure(), new FakeLegacy(), Key));
    }

    [Fact]
    public void NewClaim_Is32LowerCaseHexDigits_AndDiffersEachTime()
    {
        string first = SonosLink.NewClaim();
        Assert.Matches("^[0-9a-f]{32}$", first);
        Assert.NotEqual(first, SonosLink.NewClaim());
    }

    [Fact]
    public void ConfirmBody_CarriesTheClaimOnlyWhenThereIsOne()
    {
        string claim = SonosLink.NewClaim();
        using JsonDocument with = JsonDocument.Parse(SonosLink.ConfirmBody("c".PadRight(32, 'c'), "en", null, claim));
        Assert.Equal(claim, with.RootElement.GetProperty("claim").GetString());
        using JsonDocument without = JsonDocument.Parse(SonosLink.ConfirmBody("c".PadRight(32, 'c'), "en"));
        Assert.False(without.RootElement.TryGetProperty("claim", out _));
    }

    private const string PendingKey = "dino.sonos.pendingClaim";

    [Fact]
    public async Task APendingClaim_SurvivesARestart_ForTheSameCode_AndIsReplacedForAnotherCode()
    {
        var secure = new FakeSecure();
        string? first = await SonosPendingClaim.GetOrCreateAsync(secure, PendingKey, "code-a", SonosLink.NewClaim);
        Assert.Equal(first, await SonosPendingClaim.GetOrCreateAsync(secure, PendingKey, "code-a", SonosLink.NewClaim));
        string? other = await SonosPendingClaim.GetOrCreateAsync(secure, PendingKey, "code-b", SonosLink.NewClaim);
        Assert.NotEqual(first, other);
        Assert.Equal(other, await SonosPendingClaim.GetOrCreateAsync(secure, PendingKey, "code-b", SonosLink.NewClaim));
    }

    [Fact]
    public async Task APendingClaim_ReportsTheWriteResultToItsCaller()
    {
        bool? saved = null;
        Assert.NotNull(await SonosPendingClaim.GetOrCreateAsync(new FakeSecure(), PendingKey, "code-a", SonosLink.NewClaim, s => saved = s));
        Assert.True(saved);

        saved = null;
        var failing = new FakeSecure { ThrowOnSet = true };
        Assert.NotNull(await SonosPendingClaim.GetOrCreateAsync(failing, PendingKey, "code-a", SonosLink.NewClaim, s => saved = s));
        Assert.False(saved);
    }

    [Fact]
    public async Task APendingClaim_IsGoneOnceTheLinkSettles_AndAnUnusableStoreStillGivesAClaim()
    {
        var secure = new FakeSecure();
        string? first = await SonosPendingClaim.GetOrCreateAsync(secure, PendingKey, "code-a", SonosLink.NewClaim);
        SonosPendingClaim.TryClear(secure, PendingKey, _ => { });
        Assert.NotEqual(first, await SonosPendingClaim.GetOrCreateAsync(secure, PendingKey, "code-a", SonosLink.NewClaim));
    }

    [Fact]
    public async Task APendingClaim_WhoseReadThrows_IsNoClaimThisRun_AndNeverASecondOne()
    {
        var secure = new FakeSecure();
        string first = (await SonosPendingClaim.GetOrCreateAsync(secure, PendingKey, "code-a", SonosLink.NewClaim))!;
        secure.ThrowOnGet = true;
        int made = 0;
        Assert.Null(await SonosPendingClaim.GetOrCreateAsync(secure, PendingKey, "code-a", () => { made++; return "second"; }));
        Assert.Equal(0, made);
        secure.ThrowOnGet = false;
        Assert.Equal(first, await SonosPendingClaim.GetOrCreateAsync(secure, PendingKey, "code-a", SonosLink.NewClaim));
    }

    [Fact]
    public async Task APendingClaim_WhoseSaveThrows_IsMadeOnceAndReturned()
    {
        int made = 0;
        string? claim = await SonosPendingClaim.GetOrCreateAsync(new FakeSecure { ThrowOnSet = true }, PendingKey, "code-a", () => { made++; return "only"; });
        Assert.Equal("only", claim);
        Assert.Equal(1, made);
    }

    [Fact]
    public async Task APendingClaim_ReadingAnEmptyString_IsAbsentAndMakesOne()
    {
        var secure = new FakeSecure { Values = { [PendingKey] = string.Empty } };
        Assert.Equal("new", await SonosPendingClaim.GetOrCreateAsync(secure, PendingKey, "code-a", () => "new"));
    }

    [Fact]
    public void TryClear_IsTheOnlyClearPath()
    {
        Assert.Null(typeof(SonosPendingClaim).GetMethod("Clear"));
    }
}
