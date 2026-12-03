using System.Net.Http.Headers;
using System.Text.Json;
using Anthropic.Credentials;

namespace PortfolioAsk.Api.Ask;

/// <summary>
/// Where the workload's identity token comes from, for Workload Identity Federation. Each token is signed by
/// Google or GitHub, names this workload, is meant only for <see cref="Audience"/>, and expires within the hour,
/// so there is nothing long-lived to steal. The SDK asks for a fresh one whenever its Anthropic token runs out.
/// </summary>
public static class IdentityTokens
{
    /// <summary>The audience the Anthropic federation rules expect.</summary>
    public const string Audience = "https://api.anthropic.com";

    /// <summary>
    /// GitHub Actions when the job can mint OIDC tokens (the eval workflow, with <c>id-token: write</c>);
    /// otherwise the Google Compute Engine metadata server, which every container on the VM can reach.
    /// </summary>
    public static IIdentityTokenProvider For(IConfiguration configuration, HttpClient? http = null)
    {
        var url = configuration["ACTIONS_ID_TOKEN_REQUEST_URL"];
        var token = configuration["ACTIONS_ID_TOKEN_REQUEST_TOKEN"];
        return !string.IsNullOrEmpty(url) && !string.IsNullOrEmpty(token)
            ? new GitHubActions(url, token, http ?? Shared)
            : new GoogleMetadata(configuration["Ask:MetadataUrl"] ?? GoogleMetadata.DefaultUrl, http ?? Shared);
    }

    private static readonly HttpClient Shared = new() { Timeout = TimeSpan.FromSeconds(10) };

    /// <summary>The VM's attached Google service account, from the metadata server.</summary>
    public sealed class GoogleMetadata(string baseUrl, HttpClient http) : IIdentityTokenProvider
    {
        /// <summary>The metadata server's fixed address, which Docker's bridge network routes to from a container.</summary>
        public const string DefaultUrl = "http://169.254.169.254";

        public async Task<string> GetIdentityTokenAsync(CancellationToken cancellationToken = default)
        {
            // format=full adds the email claim, which the federation rule matches along with sub.
            var url = $"{baseUrl.TrimEnd('/')}/computeMetadata/v1/instance/service-accounts/default/identity" +
                $"?audience={Uri.EscapeDataString(Audience)}&format=full";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("Metadata-Flavor", "Google");
            using var response = await http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadAsStringAsync(cancellationToken)).Trim();
        }
    }

    /// <summary>The GitHub Actions job's own OIDC token. Each lasts about five minutes, so fetch one per exchange.</summary>
    public sealed class GitHubActions(string requestUrl, string requestToken, HttpClient http) : IIdentityTokenProvider
    {
        public async Task<string> GetIdentityTokenAsync(CancellationToken cancellationToken = default)
        {
            var separator = requestUrl.Contains('?') ? '&' : '?';
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{requestUrl}{separator}audience={Uri.EscapeDataString(Audience)}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", requestToken);
            using var response = await http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            return body.RootElement.GetProperty("value").GetString()
                ?? throw new InvalidOperationException("GitHub returned no OIDC token.");
        }
    }
}
