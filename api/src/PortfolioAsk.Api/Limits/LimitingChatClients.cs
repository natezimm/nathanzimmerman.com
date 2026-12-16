using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using PortfolioAsk.Api.Ask;

namespace PortfolioAsk.Api.Limits;

/// <summary>Thrown when the kill switch (<c>Ask:Enabled</c>) is off.</summary>
public sealed class AskPausedException() : Exception("Ask my portfolio is paused.");

/// <summary>
/// The outer layer around the model: refuses every call while <c>Ask:Enabled</c> is false, so a config change
/// stops all spending even if a caller forgot to check. Streaming is refused too; nothing here uses it, and
/// allowing it would be a way round the budget layer.
/// </summary>
public sealed class KillSwitchChatClient(IChatClient inner, IOptionsMonitor<AskOptions> options) : DelegatingChatClient(inner)
{
    public override Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? chatOptions = null, CancellationToken cancellationToken = default)
    {
        if (!options.CurrentValue.Enabled)
        {
            throw new AskPausedException();
        }

        return base.GetResponseAsync(messages, chatOptions, cancellationToken);
    }

    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? chatOptions = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Ask my portfolio does not stream.");
}

/// <summary>
/// Refuses a call before it is made when today's budget is spent. Every call that is sent reserves an estimate
/// first (the prompt's characters over three, plus the output cap) and settles to the response's usage after.
/// A call that fails, times out or is cancelled because the visitor left keeps its estimate: Anthropic may
/// have billed it, and an uncounted failure would let a script that posts and disconnects spend for free.
/// A response without usage counts as at least <see cref="UnreportedUsage"/> tokens.
/// </summary>
public sealed class TokenBudgetChatClient(IChatClient inner, TokenBudget budget, ILogger<TokenBudgetChatClient> logger) : DelegatingChatClient(inner)
{
    public const long UnreportedUsage = 4_000;

    /// <summary>The output cap assumed when a call sets none.</summary>
    public const int DefaultOutputTokens = 1_024;

    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? chatOptions = null, CancellationToken cancellationToken = default)
    {
        if (budget.IsSpent)
        {
            throw new BudgetExhaustedException();
        }

        var sent = messages as IReadOnlyCollection<ChatMessage> ?? messages.ToList();
        var reservation = budget.Reserve(Estimate(sent, chatOptions));
        var reserved = reservation.Tokens;

        ChatResponse response;
        try
        {
            response = await base.GetResponseAsync(sent, chatOptions, cancellationToken);
        }
        catch
        {
            logger.LogWarning("A model call ended without a response; counting its estimate of {Tokens} tokens", reserved);
            throw;
        }

        var tokens = response.Usage?.TotalTokenCount
            ?? (response.Usage is { InputTokenCount: { } input, OutputTokenCount: { } output } ? input + output : null);
        if (tokens is null)
        {
            logger.LogWarning("A response had no usage; counting {Tokens} tokens", Math.Max(reserved, UnreportedUsage));
        }

        budget.Settle(reservation, tokens ?? Math.Max(reserved, UnreportedUsage));
        return response;
    }

    /// <summary>An upper-end guess at a call's cost: about three characters a token, plus the whole output cap.</summary>
    public static long Estimate(IEnumerable<ChatMessage> messages, ChatOptions? chatOptions) =>
        messages.Sum(m => (long)(m.Text?.Length ?? 0)) / 3 + (chatOptions?.MaxOutputTokens ?? DefaultOutputTokens);

    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? chatOptions = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Ask my portfolio does not stream.");
}
