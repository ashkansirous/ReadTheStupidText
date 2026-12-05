using System.Text.Json;
using DinoReader;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

// Slice 439 C4: keeping a linked Sonos home's subscription proof current at the Worker.
public class SonosProofRenewalTests
{
    private const string Old = "ios:uk.sirous.dinoreader.sub.monthly:txn-100001";
    private const string Renewed = "ios:uk.sirous.dinoreader.sub.monthly:txn-100002";

    [Fact]
    public void ProofIsDead_AnIosReadWithNoSubscriptionAtAllIsNotNullAndKillsTheProof_Slice466Item10()
    {
        // StoreKit2Answers.Subscription never returns null: nothing at all is Unknown (not entitled), so a reachable iOS read with no subscription drops the proof like Android's None does.
        SubscriptionStatus unknown = new(SubscriptionState.Unknown, null, null);
        Assert.True(SonosProofRenewal.ProofIsDead(true, true, unknown));
    }

    private const string Newest = "ios:uk.sirous.dinoreader.sub.monthly:txn-100003";

    [Fact]
    public void HeldAfter_AnAnswerThatArrivedAfterANewerStoreReadIsStillApplied_ThenOneFollowUpRenewsToTheNewest() // check-1 #1, dropped-then-applied
    {
        string? held = SonosProofRenewal.HeldAfter(Old, Old, Renewed, SonosProofRenewal.Outcome.Renewed);
        Assert.Equal(Renewed, held);
        Assert.Equal(Newest, SonosProofRenewal.FollowUp(held, Newest, null));
    }

    [Fact]
    public void HeldAfter_ATimeoutKeepsTheHeldProofAndTheSameRenewIsSentAgain() // check-1 #3, timeout after the Worker committed
    {
        Assert.Equal(Old, SonosProofRenewal.HeldAfter(Old, Old, Renewed, SonosProofRenewal.OutcomeOf(null, null)));
        Assert.Equal(SonosProofRenewal.Body(Old, Renewed, null), SonosProofRenewal.Body(Old, Renewed, null));
        Assert.Equal(SonosProofRenewal.Outcome.Renewed, SonosProofRenewal.OutcomeOf(200, "{\"renewed\":0}")); // the Worker's idempotent answer to the retry
    }

    [Fact]
    public void FollowUp_AStoreReadBackToTheOriginalProofIsRenewedBecauseTheWorkerHoldsTheNewOne() // check-1 #2
    {
        string? held = SonosProofRenewal.HeldAfter(Old, Old, Renewed, SonosProofRenewal.Outcome.Renewed);
        Assert.Equal(Old, SonosProofRenewal.FollowUp(held, Old, null));
        Assert.Null(SonosProofRenewal.FollowUp(held, Renewed, null));
        Assert.Null(SonosProofRenewal.FollowUp(held, null, null));
    }

    [Fact]
    public void HeldAfter_AReLinkDuringTheCallKeepsTheNewLinkAndAGoneAnswerForgetsOnlyTheSentProof()
    {
        Assert.Equal(Newest, SonosProofRenewal.HeldAfter(Newest, Old, Renewed, SonosProofRenewal.Outcome.Renewed));
        Assert.Null(SonosProofRenewal.HeldAfter(Old, Old, Renewed, SonosProofRenewal.Outcome.HomeGone));
        Assert.Equal(Old, SonosProofRenewal.HeldAfter(Old, Old, Renewed, SonosProofRenewal.Outcome.Refused));
    }

    [Fact]
    public void Body_NamesTheRenewOperationAndBothProofs()
    {
        using JsonDocument body = JsonDocument.Parse(SonosProofRenewal.Body(Old, Renewed));
        Assert.Equal("renew", body.RootElement.GetProperty("op").GetString());
        Assert.Equal(Old, body.RootElement.GetProperty("oldProof").GetString());
        Assert.Equal(Renewed, body.RootElement.GetProperty("newProof").GetString());
    }

    [Fact]
    public void Needed_OnlyWhenALinkedProofDiffersFromTheOneTheStoreGivesNow()
    {
        Assert.True(SonosProofRenewal.Needed(Old, Renewed));
        Assert.False(SonosProofRenewal.Needed(Old, Old));
    }

    [Fact]
    public void ProofIsDead_OnlyWhenAReachableReadSaysNotEntitled()
    {
        SubscriptionStatus lapsed = new(SubscriptionState.Expired, null, null);
        SubscriptionStatus active = new(SubscriptionState.Active, null, null);
        Assert.True(SonosProofRenewal.ProofIsDead(true, true, lapsed));
        Assert.False(SonosProofRenewal.ProofIsDead(true, true, null)); // no subscription answer: keep the proof
        Assert.False(SonosProofRenewal.ProofIsDead(false, true, lapsed)); // store not reached
        Assert.False(SonosProofRenewal.ProofIsDead(true, false, lapsed)); // offline
        Assert.False(SonosProofRenewal.ProofIsDead(true, true, active));
    }

    [Theory]
    [InlineData(null, Renewed)]
    [InlineData("", Renewed)]
    [InlineData(Old, null)]
    [InlineData(Old, "")]
    [InlineData(null, null)]
    public void Needed_NothingWhenNoHomeIsLinkedWithAProofOrTheStoreHasNoSubscription(string? linked, string? current) =>
        Assert.False(SonosProofRenewal.Needed(linked, current));

    [Fact]
    public void Settled_TakenPaidBooksOffAndRefusedAreNotRetriedForTheSameProof()
    {
        Assert.True(SonosProofRenewal.Settled(SonosProofRenewal.Outcome.ProofTaken));
        Assert.True(SonosProofRenewal.Settled(SonosProofRenewal.Outcome.PaidBooksOff));
        Assert.True(SonosProofRenewal.Settled(SonosProofRenewal.Outcome.Refused)); // review 3, finding 3
        Assert.True(SonosProofRenewal.Settled(SonosProofRenewal.Outcome.Inactive));
        Assert.False(SonosProofRenewal.Settled(SonosProofRenewal.Outcome.TryLater));
        Assert.False(SonosProofRenewal.Settled(SonosProofRenewal.Outcome.Renewed));
    }

    [Fact]
    public void Needed_ASettledProofWaitsOnlyUntilTheProofChangesOrTheSettledTimePasses()
    {
        DateTimeOffset at = new(2026, 11, 27, 9, 0, 0, TimeSpan.Zero);
        string settled = SonosProofRenewal.Fingerprint(Renewed);
        DateTimeOffset until = at + SonosProofRenewal.SettledFor;
        Assert.False(SonosProofRenewal.Needed(Old, Renewed, null, settled, until, at.AddMinutes(5))); // answered for this proof a moment ago: wait
        Assert.True(SonosProofRenewal.Needed(Old, Renewed, null, SonosProofRenewal.Fingerprint("ios:uk.sirous.dinoreader.sub.monthly:txn-1"), until, at.AddMinutes(5))); // the proof changed: ask again
        Assert.True(SonosProofRenewal.Needed(Old, Renewed, null, null, null, at));
        Assert.True(SonosProofRenewal.Needed(Old, Renewed, null, settled, until, until)); // review 3, finding 4: never settled forever (the Worker may be switched on again)
        Assert.False(SonosProofRenewal.Needed(Old, Renewed, null, settled, until, until - TimeSpan.FromSeconds(1)));
        Assert.True(SonosProofRenewal.Needed(Old, Renewed, null, settled, until + TimeSpan.FromDays(1), at)); // a clock set back does not hold it
    }

    [Fact]
    public void Inactive_A403HoldsTenMinutesNotSixHours_Slice466Item7()
    {
        Assert.Equal(SonosProofRenewal.Outcome.Inactive, SonosProofRenewal.OutcomeOf(403, "{\"error\":\"subscription_inactive\"}"));
        Assert.True(SonosProofRenewal.Settled(SonosProofRenewal.Outcome.Inactive));
        Assert.Equal(TimeSpan.FromMinutes(10), SonosProofRenewal.HoldFor(SonosProofRenewal.Outcome.Inactive));
        Assert.Equal(SonosProofRenewal.SettledFor, SonosProofRenewal.HoldFor(SonosProofRenewal.Outcome.Refused));
        DateTimeOffset at = new(2026, 11, 27, 9, 0, 0, TimeSpan.Zero);
        string settled = SonosProofRenewal.Fingerprint(Renewed);
        DateTimeOffset until = at + SonosProofRenewal.HoldFor(SonosProofRenewal.Outcome.Inactive);
        Assert.False(SonosProofRenewal.Needed(Old, Renewed, null, settled, until, at.AddMinutes(9)));
        Assert.True(SonosProofRenewal.Needed(Old, Renewed, null, settled, until, at.AddMinutes(11))); // retried after the hiccup
    }

    [Fact]
    public void Fingerprint_IsNotTheProof_AndIsStable()
    {
        Assert.Equal(SonosProofRenewal.Fingerprint(Old), SonosProofRenewal.Fingerprint(Old));
        Assert.NotEqual(SonosProofRenewal.Fingerprint(Old), SonosProofRenewal.Fingerprint(Renewed));
        Assert.DoesNotContain("txn-100001", SonosProofRenewal.Fingerprint(Old));
    }

    [Fact]
    public void Claim_AHomeLinkedWithoutAProofIsGivenOneByItsClaim_Slice466Item1()
    {
        const string claim = "0123456789abcdef0123456789abcdef";
        Assert.True(SonosProofRenewal.Needed(null, Renewed, claim)); // linked with no proof, the grown-up subscribed later
        Assert.True(SonosProofRenewal.Needed("", Renewed, claim));
        Assert.False(SonosProofRenewal.Needed(null, Renewed, null)); // no claim (linked before this change): nothing to find the home by
        Assert.False(SonosProofRenewal.Needed(null, null, claim)); // no subscription now
        Assert.False(SonosProofRenewal.Needed(Old, Old, claim));
        using JsonDocument body = JsonDocument.Parse(SonosProofRenewal.Body(null, Renewed, claim));
        Assert.Equal(claim, body.RootElement.GetProperty("claim").GetString());
        Assert.False(body.RootElement.TryGetProperty("oldProof", out _));
        Assert.Equal(Renewed, body.RootElement.GetProperty("newProof").GetString());
    }

    [Theory]
    [InlineData(429, true)]
    [InlineData(503, true)]
    [InlineData(400, false)]
    [InlineData(403, false)]
    [InlineData(200, false)]
    [InlineData(404, false)]
    [InlineData(null, false)]
    public void StoreBusy_OnlyForARateLimitOrAStoreThatCannotBeAsked(int? status, bool expected) =>
        Assert.Equal(expected, SonosProofRenewal.StoreBusy(status)); // review 3, finding 1

    [Fact]
    public void Relinked_IsTrueWheneverTheGenerationChanged_EvenWhenTheProofIsNullBeforeAndAfter()
    {
        // check-2 #3 (R3): a home linked without a proof holds null before and after a re-link, so the proof cannot tell the links apart; the generation can
        long sent = 7;
        Assert.False(SonosProofRenewal.Relinked(sent, sent));
        long relinked = SonosProofRenewal.NextGeneration(sent);
        Assert.NotEqual(sent, relinked);
        Assert.True(SonosProofRenewal.Relinked(sent, relinked));
        Assert.Null(SonosProofRenewal.HeldAfter(null, null, Renewed, SonosProofRenewal.Outcome.TryLater));
    }

    [Theory]
    [InlineData("ios:old", SonosProofRenewal.Outcome.HomeGone)] // the call carried the old proof: the Worker really knows no home for it
    [InlineData(null, SonosProofRenewal.Outcome.ClaimUnknown)] // a claim-only call: the Worker may simply never have stored the claim (check-5 #3)
    [InlineData("", SonosProofRenewal.Outcome.ClaimUnknown)]
    public void Interpret_ANotFoundAnswerProvesTheHomeGoneOnlyWhenTheCallCarriedAnOldProof(string? sentFrom, SonosProofRenewal.Outcome expected) =>
        Assert.Equal(expected, SonosProofRenewal.Interpret(404, "{\"error\":\"unknown_home\"}", sentFrom));

    [Fact]
    public void ClaimUnknown_IsSettled_SoItIsNotPostedOnEveryStoreRead_AndKeepsWhatTheAppHolds()
    {
        Assert.True(SonosProofRenewal.Settled(SonosProofRenewal.Outcome.ClaimUnknown));
        Assert.Null(SonosProofRenewal.HeldAfter(null, null, Renewed, SonosProofRenewal.Outcome.ClaimUnknown));
        Assert.Equal(Old, SonosProofRenewal.HeldAfter(Old, Old, Renewed, SonosProofRenewal.Outcome.ClaimUnknown));
    }

    [Theory]
    [InlineData(200,"{\"renewed\":1}", SonosProofRenewal.Outcome.Renewed)]
    [InlineData(200, "{\"renewed\":0}", SonosProofRenewal.Outcome.Renewed)] // check-2 #2 (R2): "already renewed" is the Worker's trusted answer (it needs both proofs), so it is Renewed; paid_books_off below keeps its own outcome
    [InlineData(404, "{\"error\":\"unknown_home\"}", SonosProofRenewal.Outcome.HomeGone)]
    [InlineData(404, "Not found", SonosProofRenewal.Outcome.TryLater)] // a Worker not deployed yet, or a proxy: not "the home is gone"
    [InlineData(404, null, SonosProofRenewal.Outcome.TryLater)]
    [InlineData(400, "{\"error\":\"bad_request\"}", SonosProofRenewal.Outcome.Refused)] // review 3, finding 3
    [InlineData(403, "{\"error\":\"subscription_inactive\"}", SonosProofRenewal.Outcome.Inactive)]
    [InlineData(409, "{\"error\":\"proof_taken\"}", SonosProofRenewal.Outcome.ProofTaken)] // review 2, finding 7
    [InlineData(409, "conflict", SonosProofRenewal.Outcome.TryLater)]
    [InlineData(200, "{\"renewed\":0,\"status\":\"paid_books_off\"}", SonosProofRenewal.Outcome.PaidBooksOff)] // review 2, finding 2
    [InlineData(429, "{\"error\":\"rate_limited\"}", SonosProofRenewal.Outcome.TryLater)]
    [InlineData(503, "{\"error\":\"unavailable\"}", SonosProofRenewal.Outcome.TryLater)]
    [InlineData(null, null, SonosProofRenewal.Outcome.TryLater)]
    public void OutcomeOf_KeepsTheOldProofUnlessTheWorkerAnswersOkOrNamesTheHomeAsGone(int? status, string? body, SonosProofRenewal.Outcome expected) =>
        Assert.Equal(expected, SonosProofRenewal.OutcomeOf(status, body));
}
