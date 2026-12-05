using System.Text;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared.Usage;
using Xunit;

namespace ReadTheStupidText.Tests;

// Slice 472: the config and subscription answers are read through the guarded body.
public sealed class CappedBodyReaderTests
{
    private static readonly TimeSpan Stall = TimeSpan.FromSeconds(5);

    private static GuardedResponse ResponseOf(string text) =>
        new(new HttpResponseMessage { Content = new StringContent(text, Encoding.UTF8, "application/json") });

    [Fact]
    public async Task ReadsTheWholeBody()
    {
        string text = new('a', 10_000);
        using GuardedResponse response = ResponseOf(text);

        byte[] bytes = await CappedBodyReader.ReadAsync(response, Stall, 64 * 1024, TestContext.Current.CancellationToken);

        Assert.Equal(text, Encoding.UTF8.GetString(bytes));
    }

    [Fact]
    public async Task ABodyOverTheCapThrowsIOException()
    {
        using GuardedResponse response = ResponseOf(new string('a', 5000));

        await Assert.ThrowsAsync<IOException>(() => CappedBodyReader.ReadAsync(response, Stall, 4096, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TheBodyCanBeOpenedOnlyOnce()
    {
        using GuardedResponse response = ResponseOf("{}");
        await CappedBodyReader.ReadAsync(response, Stall, 100, TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() => CappedBodyReader.ReadAsync(response, Stall, 100, TestContext.Current.CancellationToken));
    }
}
