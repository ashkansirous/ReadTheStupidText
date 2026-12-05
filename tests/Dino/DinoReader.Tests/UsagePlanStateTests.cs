using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

// Slice 500: the plan state every count carries, read from the held subscription record only.
public class UsagePlanStateTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private static SubscriptionRecord Record(SubscriptionState state, DateTimeOffset? endsAt = null, string? product = "dino.sub.monthly") =>
        new(state, endsAt, Now, product);

    [Fact]
    public void NoRecord_IsNever() => Assert.Equal("never", UsageContext.PlanStateOf(null, Now));

    [Fact]
    public void UnknownRecord_IsNever() => Assert.Equal("never", UsageContext.PlanStateOf(Record(SubscriptionState.Unknown), Now));

    [Fact]
    public void ExpiredWithNoEndAndNoProduct_IsNever_TheStoreSaidThereIsNoSubscription() =>
        Assert.Equal("never", UsageContext.PlanStateOf(Record(SubscriptionState.Expired, null, null), Now));

    [Fact]
    public void ExpiredThatHadAProduct_IsExpired() => Assert.Equal("expired", UsageContext.PlanStateOf(Record(SubscriptionState.Expired, Now.AddDays(-3)), Now));

    [Fact]
    public void ExpiredWithAnEndDateAndNoProduct_IsExpired() => Assert.Equal("expired", UsageContext.PlanStateOf(Record(SubscriptionState.Expired, Now.AddDays(-1), null), Now));

    [Theory]
    [InlineData(SubscriptionState.Active)]
    [InlineData(SubscriptionState.InGrace)]
    public void ActiveAndGrace_ArePaid(SubscriptionState state) => Assert.Equal("paid", UsageContext.PlanStateOf(Record(state, Now.AddDays(20)), Now));

    // A 7-day trial: 7 days left is day 1, 1 day left is day 7; the days are counted from the end date.
    [Theory]
    [InlineData(7.0, "trial_d1_2")]
    [InlineData(6.5, "trial_d1_2")]
    [InlineData(6.0, "trial_d1_2")]
    [InlineData(5.5, "trial_d1_2")]
    [InlineData(5.0, "trial_d3_5")]
    [InlineData(3.0, "trial_d3_5")]
    [InlineData(2.5, "trial_d3_5")]
    [InlineData(2.0, "trial_d6_7")]
    [InlineData(1.0, "trial_d6_7")]
    [InlineData(0.2, "trial_d6_7")]
    [InlineData(-0.5, "trial_d6_7")]
    [InlineData(30.0, "trial_d1_2")]
    public void Trial_IsSplitByItsDayFromTheEndDate(double daysLeft, string expected) =>
        Assert.Equal(expected, UsageContext.PlanStateOf(Record(SubscriptionState.Trial, Now.AddDays(daysLeft)), Now));

    [Theory]
    [InlineData(0, "trial_d1_2")]
    [InlineData(1, "trial_d1_2")]
    [InlineData(2, "trial_d3_5")]
    [InlineData(4, "trial_d3_5")]
    [InlineData(5, "trial_d6_7")]
    [InlineData(40, "trial_d6_7")]
    public void TrialWithNoEndDate_CountsFromTheDayThePhoneFirstSawIt(int daysAgo, string expected) =>
        Assert.Equal(expected, UsageContext.PlanStateOf(Record(SubscriptionState.Trial), Now, DateOnly.FromDateTime(Now.UtcDateTime).AddDays(-daysAgo)));

    [Fact]
    public void TrialWithNoEndDateAndNothingSeen_IsDayOne() => Assert.Equal("trial_d1_2", UsageContext.PlanStateOf(Record(SubscriptionState.Trial), Now));
}
