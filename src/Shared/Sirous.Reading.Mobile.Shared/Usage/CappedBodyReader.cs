using Sirous.Reading.Application.Reading;

namespace Sirous.Reading.Mobile.Shared.Usage;

/// <summary>
/// Reads a small response body to its end through <see cref="GuardedResponse.OpenBodyAsync"/> (Slice 472), so an unread rest of an okhttp body is closed with the response off the UI thread (Slice 400)
/// and a stalled read gives up. The caller owns the <see cref="GuardedResponse"/> and disposes it.
/// </summary>
public static class CappedBodyReader
{
    private const int BufferBytes = 4096;

    /// <summary>The whole body; <see cref="IOException"/> when it is longer than <paramref name="maxBytes"/>.</summary>
    public static async Task<byte[]> ReadAsync(GuardedResponse response, TimeSpan stallTimeout, int maxBytes, CancellationToken cancel)
    {
        await using Stream body = await response.OpenBodyAsync(stallTimeout, cancel).ConfigureAwait(false);
        using var copy = new MemoryStream();
        byte[] buffer = new byte[BufferBytes];
        int read;
        while ((read = await body.ReadAsync(buffer, cancel).ConfigureAwait(false)) > 0)
        {
            if (copy.Length + read > maxBytes)
            {
                throw new IOException("The body is larger than allowed.");
            }

            copy.Write(buffer, 0, read);
        }

        return copy.ToArray();
    }
}
