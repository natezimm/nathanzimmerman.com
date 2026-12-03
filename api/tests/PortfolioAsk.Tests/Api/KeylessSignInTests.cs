using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PortfolioAsk.Api.Ask;

namespace PortfolioAsk.Tests.Api;

/// <summary>
/// Workload Identity Federation with every hop answered locally: the identity token from Google's metadata
/// server or GitHub Actions, the exchange at Anthropic's token endpoint, then the model call with the
/// short-lived token it returned. No key is configured anywhere.
/// </summary>
public sealed class KeylessSignInTests
{
    private const string Rule = "fdrl_test";
    private const string Org = "00000000-0000-0000-0000-000000000000";
    private const string Jwt = "eyJ.google-or-github.signed";
    private const string AccessToken = "sk-ant-oat01-short-lived";

    [Fact]
    public async Task On_the_vm_the_google_identity_token_is_swapped_for_a_short_lived_token()
    {
        var wire = new Wire();
        using var host = Host(wire);

        var answer = await host.AskOk("How does a family's data stay private?");

        Assert.Equal("Every query is filtered by family [1].", answer.Answer);

        var metadata = Assert.Single(wire.Requests, r => r.Host == "metadata.test");
        Assert.Equal("/computeMetadata/v1/instance/service-accounts/default/identity", metadata.Path);
        Assert.Contains("audience=https%3A%2F%2Fapi.anthropic.com", metadata.Query, StringComparison.Ordinal);
        Assert.Contains("format=full", metadata.Query, StringComparison.Ordinal);
        Assert.Equal("Google", metadata.MetadataFlavor);

        using var exchange = JsonDocument.Parse(Assert.Single(wire.Requests, r => r.Path == "/v1/oauth/token").Body);
        Assert.Equal(Jwt, exchange.RootElement.GetProperty("assertion").GetString());
        Assert.Equal(Rule, exchange.RootElement.GetProperty("federation_rule_id").GetString());
        Assert.Equal(Org, exchange.RootElement.GetProperty("organization_id").GetString());

        Assert.Equal($"Bearer {AccessToken}", Assert.Single(wire.Requests, r => r.Path == "/v1/messages").Authorization);
        Assert.DoesNotContain(Jwt, host.Logs.All, StringComparison.Ordinal);
        Assert.DoesNotContain(AccessToken, host.Logs.All, StringComparison.Ordinal);
    }

    [Fact]
    public async Task In_github_actions_the_job_token_is_used_instead()
    {
        var wire = new Wire();
        using var host = Host(wire);
        host.Settings["ACTIONS_ID_TOKEN_REQUEST_URL"] = "http://github.test/token?api-version=2.0";
        host.Settings["ACTIONS_ID_TOKEN_REQUEST_TOKEN"] = "runner-request-token";

        await host.AskOk("How does a family's data stay private?");

        var github = Assert.Single(wire.Requests, r => r.Host == "github.test");
        Assert.Equal("?api-version=2.0&audience=https%3A%2F%2Fapi.anthropic.com", github.Query);
        Assert.Equal("Bearer runner-request-token", github.Authorization);
        Assert.DoesNotContain(wire.Requests, r => r.Host == "metadata.test");
        Assert.Equal($"Bearer {AccessToken}", Assert.Single(wire.Requests, r => r.Path == "/v1/messages").Authorization);
    }

    private static AskHost Host(Wire wire)
    {
        var host = new AskHost { FakeModel = false };
        host.Settings["ANTHROPIC_FEDERATION_RULE_ID"] = Rule;
        host.Settings["ANTHROPIC_ORGANIZATION_ID"] = Org;
        host.Settings["Ask:MetadataUrl"] = "http://metadata.test";
        host.ConfigureServices = services => services.AddSingleton(provider => AnthropicModel.CreateClient(
            provider.GetRequiredService<IConfiguration>(), new AskOptions(), new HttpClient(wire)));
        return host;
    }

    private sealed record Seen(string Host, string Path, string Query, string Body, string? Authorization, string? MetadataFlavor);

    /// <summary>Plays Google's metadata server, GitHub's token endpoint and the Anthropic API.</summary>
    private sealed class Wire : HttpMessageHandler
    {
        public List<Seen> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!;
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            request.Headers.TryGetValues("Metadata-Flavor", out var flavor);
            lock (Requests)
            {
                Requests.Add(new Seen(uri.Host, uri.AbsolutePath, uri.Query, body,
                    request.Headers.Authorization?.ToString(), flavor?.SingleOrDefault()));
            }

            return (uri.Host, uri.AbsolutePath) switch
            {
                ("metadata.test", _) => Text(Jwt, "text/plain"),
                ("github.test", _) => Text(JsonSerializer.Serialize(new { value = Jwt }), "application/json"),
                (_, "/v1/oauth/token") => Text(
                    JsonSerializer.Serialize(new { access_token = AccessToken, token_type = "Bearer", expires_in = 600 }),
                    "application/json"),
                (_, "/v1/messages") => Text(Message, "application/json"),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound),
            };
        }

        private static HttpResponseMessage Text(string content, string type) =>
            new(HttpStatusCode.OK) { Content = new StringContent(content, Encoding.UTF8, type) };

        private static readonly string Message = $$$"""
            {"id":"msg_test","type":"message","role":"assistant","model":"claude-haiku-5-5",
             "content":[{"type":"text","text":{{{JsonSerializer.Serialize("""{"answer":"Every query is filtered by family [1].","sources":[1],"notInDocs":false}""")}}}}],
             "stop_reason":"end_turn","stop_sequence":null,
             "usage":{"input_tokens":2400,"output_tokens":120}}
            """;
    }
}
