using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.YtsTorrents.Yts;

public class YtsClient : IYtsClient
{
    private const string DefaultBaseUrl = "https://yts.pw/api/v2";

    // YTS has moved domains several times (yts.mx -> yts.gg -> yts.pw), and the API itself now
    // advertises movies-api.accel.li as the next base URL. Keep these as automatic fallbacks so an
    // existing install with a stale configured URL keeps working without the admin editing settings.
    private static readonly string[] FallbackBaseUrls =
    {
        "https://yts.pw/api/v2",
        "https://movies-api.accel.li/api/v2",
    };

    private readonly HttpClient _httpClient;

    public YtsClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<YtsMovie>> SearchAsync(string query, int limit, CancellationToken cancellationToken)
    {
        var clampedLimit = Math.Clamp(limit, 1, 50);
        var path = $"/list_movies.json?query_term={Uri.EscapeDataString(query)}&limit={clampedLimit}";
        var json = await GetStringAsync(path, cancellationToken).ConfigureAwait(false);
        return YtsResponseParser.ParseSearchResponse(json);
    }

    public async Task<YtsMovie?> GetByMovieIdAsync(long movieId, CancellationToken cancellationToken)
    {
        var json = await GetStringAsync($"/movie_details.json?movie_id={movieId}", cancellationToken).ConfigureAwait(false);
        return YtsResponseParser.ParseMovieDetailsResponse(json);
    }

    public async Task<YtsMovie?> GetByImdbIdAsync(string imdbId, CancellationToken cancellationToken)
    {
        var path = $"/movie_details.json?imdb_id={Uri.EscapeDataString(imdbId)}";
        var json = await GetStringAsync(path, cancellationToken).ConfigureAwait(false);
        return YtsResponseParser.ParseMovieDetailsResponse(json);
    }

    private async Task<string> GetStringAsync(string pathAndQuery, CancellationToken cancellationToken)
    {
        YtsUnavailableException? lastError = null;

        foreach (var baseUrl in CandidateBaseUrls())
        {
            try
            {
                return await GetStringOnceAsync(baseUrl + pathAndQuery, cancellationToken).ConfigureAwait(false);
            }
            catch (YtsUnavailableException ex)
            {
                // Try the next mirror. A cancellation still propagates as OperationCanceledException,
                // and parser errors happen after this method returns.
                lastError = ex;
            }
        }

        throw lastError ?? new YtsUnavailableException("No YTS API base URL is configured.");
    }

    private IEnumerable<string> CandidateBaseUrls()
    {
        var configured = (Plugin.Instance?.Configuration.YtsBaseUrl ?? DefaultBaseUrl).Trim().TrimEnd('/');
        if (configured.Length > 0)
        {
            yield return configured;
        }

        foreach (var fallback in FallbackBaseUrls)
        {
            if (!string.Equals(fallback, configured, StringComparison.OrdinalIgnoreCase))
            {
                yield return fallback;
            }
        }
    }

    private async Task<string> GetStringOnceAsync(string url, CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new YtsUnavailableException("Could not reach YTS: " + ex.Message, ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new YtsUnavailableException("YTS request timed out.", ex);
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new YtsUnavailableException($"YTS returned HTTP {(int)response.StatusCode}.");
        }

        var contentType = response.Content.Headers.ContentType?.MediaType;
        if (contentType is not null && !contentType.Contains("json", StringComparison.OrdinalIgnoreCase))
        {
            throw new YtsUnavailableException("YTS returned a non-JSON response (likely a Cloudflare challenge page).");
        }

        return body;
    }
}
