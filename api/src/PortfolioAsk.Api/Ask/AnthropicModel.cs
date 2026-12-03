using Anthropic;
using Anthropic.Core;
using Anthropic.Credentials;
using Anthropic.Helpers;
using Anthropic.Models.Messages;
using Microsoft.Extensions.AI;

namespace PortfolioAsk.Api.Ask;

/// <summary>
/// Claude Haiku 5.5 through the Anthropic SDK's Microsoft.Extensions.AI adapter (<c>AsIChatClient</c>).
/// The adapter maps <c>stop_reason</c> to <see cref="ChatResponse.FinishReason"/> (max_tokens to Length,
/// refusal to ContentFilter) and <c>usage</c> to <see cref="ChatResponse.Usage"/>; the request fields it has no
/// portable name for go through <see cref="ChatOptions.RawRepresentationFactory"/>, which it leaves untouched.
/// </summary>
public static class AnthropicModel
{
    /// <summary>The service key of the raw model client, before the kill switch and budget layers.</summary>
    public const string ServiceKey = "anthropic";

    /// <summary>
    /// The SDK client, signed in one of two ways, never logged:
    /// <list type="bullet">
    /// <item>Workload Identity Federation, when <c>ANTHROPIC_FEDERATION_RULE_ID</c> is set: no key exists anywhere.
    /// The workload proves who it is with a short-lived identity token (from the VM's Google metadata server,
    /// or from GitHub Actions in the eval job) and the SDK swaps it for an Anthropic access token that lasts
    /// minutes. See <see cref="IdentityTokens"/>.</item>
    /// <item>An API key, <c>ANTHROPIC_API_KEY</c>, for running locally.</item>
    /// </list>
    /// One retry, inside the request's own timeout. Tests pass an <paramref name="http"/> client that answers
    /// locally, which also carries the token exchange.
    /// </summary>
    public static IAnthropicClient CreateClient(IConfiguration configuration, AskOptions options, HttpClient? http = null)
    {
        var timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        var key = configuration["ANTHROPIC_API_KEY"];
        var rule = configuration["ANTHROPIC_FEDERATION_RULE_ID"];

        var client = new ClientOptions { MaxRetries = 1, Timeout = timeout };
        if (http is not null) client.HttpClient = http;
        if (!string.IsNullOrEmpty(key))
        {
            client.ApiKey = key;
        }
        else if (!string.IsNullOrEmpty(rule))
        {
            client.Credentials = new WorkloadIdentityCredentials(new WorkloadIdentityOptions
            {
                FederationRuleId = rule,
                OrganizationId = configuration["ANTHROPIC_ORGANIZATION_ID"],
                ServiceAccountId = NullIfEmpty(configuration["ANTHROPIC_SERVICE_ACCOUNT_ID"]),
                WorkspaceId = NullIfEmpty(configuration["ANTHROPIC_WORKSPACE_ID"]),
                IdentityTokenProvider = IdentityTokens.For(configuration, http),
                HttpClient = http,
            });
        }
        return new AnthropicClient(client);
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    public static IChatClient CreateChatClient(IAnthropicClient client, AskOptions options) =>
        client.AsIChatClient(options.Model, options.MaxOutputTokens);

    /// <summary>
    /// Thinking off at low effort (Haiku 5.5 accepts disabled thinking at effort high or below), or adaptive when
    /// <see cref="AskOptions.Thinking"/> is on, and the answer constrained to <see cref="ModelAnswer"/>'s JSON schema.
    /// </summary>
    public static ChatOptions ChatOptions(AskOptions options) => new()
    {
        ModelId = options.Model,
        MaxOutputTokens = options.MaxOutputTokens,
        RawRepresentationFactory = _ => new MessageCreateParams
        {
            Model = options.Model,
            MaxTokens = options.MaxOutputTokens,
            Messages = [],
            Thinking = options.Thinking ? new ThinkingConfigAdaptive() : new ThinkingConfigDisabled(),
            OutputConfig = new OutputConfig
            {
                Effort = Effort.Low,
                Format = StructuredOutput.CreateJsonFormat<ModelAnswer>(),
            },
        },
    };
}
