using System.Text.Json;
using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// The pure part of keeping a linked Sonos home's subscription proof current (Slice 439, C4): the proof the store gives changes when the subscription renews (an iOS transaction id) or its plan changes, so the app
/// sends the Worker the old and the new proof and the Worker swaps the one it holds. No network and no Preferences here, so it is unit-tested; <see cref="SonosLinkedProof"/> does the sending.
/// </summary>
public static class SonosProofRenewal
{
    private const string OperationField = "op";
    private const string RenewOperation = "renew";
    private const string OldProofField = "oldProof";
    private const string NewProofField = "newProof";
    private const string ClaimField = "claim";
    private const int StatusOk = 200;
    private const int StatusBadRequest = 400;
    private const int StatusForbidden = 403;
    private const int StatusNotFound = 404;
    private const int StatusTooManyRequests = 429;
    private const int StatusUnavailable = 503;
    private const int StatusConflict = 409;
    private const string ProofTakenReason = "proof_taken";
    private const string PaidBooksOffReason = "paid_books_off";

    // The Worker's own reason for a 404 on renew (worker/sonos-link.ts NO_HOME_ERROR). A 404 from anywhere else (a Worker not deployed yet, a proxy) is not "the home is gone".
    private const string UnknownHomeReason = "unknown_home";

    /// <summary>What the app does with the Worker's answer to a renew call.</summary>
    public enum Outcome
    {
        /// <summary>The Worker holds the new proof now: remember it as the linked one.</summary>
        Renewed,

        /// <summary>The Worker said no home holds the old proof any more (<c>unknown_home</c>: unlinked, replaced by a newer link, or never linked with it): stop sending renewals for it.</summary>
        HomeGone,

        /// <summary>No answer, or an error: keep the old proof and send again after the next store read.</summary>
        TryLater,

        /// <summary>Another home already holds the new proof (<c>proof_taken</c>, 409): sending it again changes nothing, so do not retry until the store gives a different proof.</summary>
        ProofTaken,

        /// <summary>The Worker's paid books are switched off (<c>paid_books_off</c>): nothing to swap, and the old proof stays the linked one. Not retried until the store gives a different proof.</summary>
        PaidBooksOff,

        /// <summary>The Worker refused this proof as not a subscription's (400): the same proof gets the same answer, so it is not retried until <see cref="SettledFor"/> has passed or the proof changes.</summary>
        Refused,

        /// <summary>Slice 466 item 7: the Worker's store check did not confirm this proof as active (403). It may be a brief store hiccup, so it is retried after <see cref="InactiveSettledFor"/>, not after hours.</summary>
        Inactive,

        /// <summary>Write design W3 (Slice 466, check-5 #3): a renew that carried only the claim (no old proof) got <c>unknown_home</c>. The Worker answers that too when it never stored the claim (a link made before its ALTERs ran), so it does not prove the home is gone: the claim and proof are kept and the answer holds for <see cref="SettledFor"/>.</summary>
        ClaimUnknown,
    }

    /// <summary>True for an outcome the app must not repeat for the same current proof until <see cref="HoldFor"/> has passed (the answer would be the same, so the renew is not posted on every store read).</summary>
    public static bool Settled(Outcome outcome) => outcome is Outcome.ProofTaken or Outcome.PaidBooksOff or Outcome.Refused or Outcome.Inactive or Outcome.ClaimUnknown;

    /// <summary>How long a settled answer holds for the same proof (review 3, finding 4): a different proof ends it at once, and so does this time, so a Worker switched on again or a store that confirms later is asked once more.</summary>
    public static readonly TimeSpan SettledFor = TimeSpan.FromHours(6);

    /// <summary>Slice 466 item 7: how long a 403 holds. A lapsed-looking proof must not keep a home on free books for hours after a brief store hiccup, so the renew is posted again after this.</summary>
    public static readonly TimeSpan InactiveSettledFor = TimeSpan.FromMinutes(10);

    /// <summary>How long <paramref name="outcome"/> holds for the same proof.</summary>
    public static TimeSpan HoldFor(Outcome outcome) => outcome == Outcome.Inactive ? InactiveSettledFor : SettledFor;

    /// <summary>
    /// What is kept of the proof a settled answer was for (Slice 466 item 3): a SHA-256 hex of it, so the purchase token itself is never written to Preferences. The same proof gives the same fingerprint.
    /// </summary>
    public static string Fingerprint(string proof) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(proof)));

    /// <summary>
    /// As <see cref="Needed(string?, string?, string?)"/>, and false when the Worker answered this very proof (<paramref name="settledFingerprint"/> is its <see cref="Fingerprint"/>) with a settled outcome that still holds:
    /// <paramref name="settledUntil"/> is ahead of <paramref name="now"/> but not by more than <see cref="SettledFor"/> (a clock set back does not hold it).
    /// </summary>
    public static bool Needed(string? linkedProof, string? currentProof, string? claim, string? settledFingerprint, DateTimeOffset? settledUntil, DateTimeOffset now) =>
        Needed(linkedProof, currentProof, claim) && !(currentProof is { Length: > 0 } && Fingerprint(currentProof) == settledFingerprint && settledUntil is { } until && until > now && until - now <= SettledFor);

    /// <summary>Slice 439 (review 3, finding 2): only a read that reached the store and answered about the subscription with "not entitled" kills the kept proof; a read with no subscription answer (offline, error, no reply) keeps it.</summary>
    public static bool ProofIsDead(bool reachable, bool hasInternet, SubscriptionStatus? answer) =>
        reachable && hasInternet && answer is { } status && !SubscriptionAccess.IsEntitled(status.State);

    /// <summary>True when the Worker's confirm call answered that the store is busy or cannot be asked (429, 503): the Link screen asks the grown-up to try again, it does not link without the proof (review 3, finding 1).</summary>
    public static bool StoreBusy(int? statusCode) => statusCode is StatusTooManyRequests or StatusUnavailable;

    /// <summary>The JSON the app posts to the Worker's Sonos endpoint: the proof the Worker holds for the home and the one the store gives now.</summary>
    public static string Body(string oldProof, string newProof) => Body(oldProof, newProof, null);

    /// <summary>
    /// The renew JSON with the home's link claim (Slice 466 item 1): the Worker finds the home by the claim, so <paramref name="oldProof"/> may be null (a home linked without a proof). Without a claim the old proof is what finds the home.
    /// </summary>
    public static string Body(string? oldProof, string newProof, string? claim)
    {
        var fields = new Dictionary<string, string> { [OperationField] = RenewOperation, [NewProofField] = newProof };
        if (!string.IsNullOrEmpty(oldProof))
        {
            fields[OldProofField] = oldProof;
        }

        if (!string.IsNullOrEmpty(claim))
        {
            fields[ClaimField] = claim;
        }

        return JsonSerializer.Serialize(fields);
    }

    /// <summary>True when a home is linked with a subscription proof and the store now gives a different one. No linked proof (never linked, or linked without a subscription) or no current proof (no subscription) needs nothing.</summary>
    public static bool Needed(string? linkedProof, string? currentProof) => Needed(linkedProof, currentProof, null);

    /// <summary>
    /// As <see cref="Needed(string?, string?)"/>, and true too when the home was linked without a proof but the app holds its link <paramref name="claim"/> and the store now gives a proof (Slice 466 item 1: the grown-up subscribed
    /// after linking, so the proof is attached with no relink). Nothing is needed without a current proof.
    /// </summary>
    public static bool Needed(string? linkedProof, string? currentProof, string? claim) =>
        !string.IsNullOrEmpty(currentProof) && (string.IsNullOrEmpty(linkedProof) ? !string.IsNullOrEmpty(claim) : linkedProof != currentProof);

    /// <summary>
    /// The outcome by the HTTP status and body of the renew call (null status: the Worker could not be reached). Only a 404 whose body names <c>unknown_home</c> means the home is gone; every refusal
    /// keeps the old proof: 400 and 403 (not a subscription's, or the store does not confirm it) and 409 (held by another home) settle that proof for <see cref="SettledFor"/>; 429, 503 and no answer try again after the next store read.
    /// </summary>
    public static Outcome OutcomeOf(int? statusCode, string? body) => statusCode switch
    {
        StatusOk when Names(body, PaidBooksOffReason) => Outcome.PaidBooksOff,
        StatusOk => Outcome.Renewed,
        StatusConflict when Names(body, ProofTakenReason) => Outcome.ProofTaken,
        StatusNotFound when Names(body, UnknownHomeReason) => Outcome.HomeGone,
        StatusForbidden => Outcome.Inactive,
        StatusBadRequest => Outcome.Refused,
        _ => Outcome.TryLater,
    };

    /// <summary>Write design W3: <see cref="OutcomeOf"/> for the call that was sent from <paramref name="sentFrom"/> (the old proof it carried, null or empty for a claim-only renew). Only a call that carried an old proof can prove the home gone; a claim-only 404 is <see cref="Outcome.ClaimUnknown"/>.</summary>
    public static Outcome Interpret(int? statusCode, string? body, string? sentFrom)
    {
        Outcome outcome = OutcomeOf(statusCode, body);
        return outcome == Outcome.HomeGone && string.IsNullOrEmpty(sentFrom) ? Outcome.ClaimUnknown : outcome;
    }

    /// <summary>
    /// Renew design (Slice 466, wave 2026-11-27): the proof the Worker holds after an answer. The answer is applied even when a newer store read arrived meanwhile (it is never dropped); only a re-link, which changed
    /// <paramref name="held"/> under the call (<paramref name="held"/> no longer equals <paramref name="sentFrom"/>), discards it. Renewed holds <paramref name="current"/>, HomeGone holds nothing, every other outcome (a timeout included) keeps <paramref name="held"/>.
    /// </summary>
    public static string? HeldAfter(string? held, string? sentFrom, string current, Outcome outcome)
    {
        if (held != sentFrom)
        {
            return held;
        }

        return outcome switch
        {
            Outcome.Renewed => current,
            Outcome.HomeGone => null,
            _ => held,
        };
    }

    /// <summary>Check-2 #3: the link generation after a link or re-link. The proof cannot tell two links apart (a home linked without a proof holds null before and after), so every link takes a new number.</summary>
    public static long NextGeneration(long generation) => unchecked(generation + 1);

    /// <summary>Check-2 #3: true when the link changed since a renew was sent (its answer is for the earlier link and is not applied).</summary>
    public static bool Relinked(long sentGeneration, long currentGeneration) => sentGeneration != currentGeneration;

    /// <summary>The proof a follow-up renew is for: the newest store proof when it differs from what the Worker <paramref name="held"/> (so a store read that arrived mid-call, or one that went back to an earlier proof, is still sent), else null.</summary>
    public static string? FollowUp(string? held, string? newest, string? claim) => Needed(held, newest, claim) ? newest : null;

    private static bool Names(string? body, string reason) => body is not null && body.Contains(reason, StringComparison.Ordinal);
}
