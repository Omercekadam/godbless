using System.Net;
using System.Text;

namespace Godbless.Core.Calendar;

// Status: "ok" | "same" (degismemis) | "gone" (adres artik yok) | "network"
public sealed record FetchResult(string Status, string? Text = null, string? ETag = null);

// Takvim adresini indirir. Yonlendirme elle izlenir: hedef de izinli servislerden biri degilse gidilmez.
// handler yonlendirmeyi kendisi izlememeli.
public sealed class CalendarFetcher : IDisposable
{
    public const int MaxBytes = 15 * 1024 * 1024;
    private const int MaxRedirects = 4;

    private readonly HttpClient _http;

    public CalendarFetcher(HttpMessageHandler? handler = null)
    {
        _http = new HttpClient(handler ?? new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            AutomaticDecompression = DecompressionMethods.All,
        })
        { Timeout = TimeSpan.FromSeconds(30) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("godbless/1.0");
    }

    public async Task<FetchResult> GetAsync(Uri uri, string? etag, CancellationToken ct)
    {
        try
        {
            for (var i = 0; i <= MaxRedirects; i++)
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, uri);
                if (etag is not null) req.Headers.TryAddWithoutValidation("If-None-Match", etag);
                using var res = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                if (res.StatusCode == HttpStatusCode.NotModified) return new FetchResult("same");
                if ((int)res.StatusCode is 301 or 302 or 303 or 307 or 308 && res.Headers.Location is { } to)
                {
                    if (!CalendarAddress.TryParse(new Uri(uri, to).AbsoluteUri, out uri, out _)) return new FetchResult("gone");
                    continue;
                }
                if (res.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone or HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized) return new FetchResult("gone");
                if (!res.IsSuccessStatusCode || res.Content.Headers.ContentLength > MaxBytes) return new FetchResult("network");
                if (await ReadAsync(res, ct).ConfigureAwait(false) is not { } text) return new FetchResult("network");
                return new FetchResult("ok", text, res.Headers.ETag?.ToString());
            }
            return new FetchResult("network");
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            return new FetchResult("network");
        }
    }

    private static async Task<string?> ReadAsync(HttpResponseMessage res, CancellationToken ct)
    {
        await using var stream = await res.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int n;
        while ((n = await stream.ReadAsync(chunk, ct).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + n > MaxBytes) return null;
            buffer.Write(chunk, 0, n);
        }
        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    public void Dispose() => _http.Dispose();
}
