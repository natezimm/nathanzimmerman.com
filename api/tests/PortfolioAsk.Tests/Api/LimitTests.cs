using System.Net;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PortfolioAsk.Api.Ask;
using PortfolioAsk.Api.Limits;

namespace PortfolioAsk.Tests.Api;

public sealed class LimitTests
{
    private static IOptionsMonitor<AskOptions> Options(AskOptions options) =>
        new OptionsMonitor<AskOptions>(new OptionsFactory<AskOptions>([new ConfigureOptions<AskOptions>(o =>
        {
            o.Enabled = options.Enabled;
            o.DailyTokenBudget = options.DailyTokenBudget;
            o.TimeZone = options.TimeZone;
        })], []), [], new OptionsCache<AskOptions>());

    [Fact]
    public void The_budget_resets_at_midnight_eastern_not_utc()
    {
        // 23:30 in New York on 10 November is 04:30 UTC on 11 November.
        var time = new ManualTime(new DateTimeOffset(2026, 11, 11, 4, 30, 0, TimeSpan.Zero));
        var budget = new TokenBudget(time, Options(new AskOptions { DailyTokenBudget = 1_000 }), NullLogger<TokenBudget>.Instance);

        budget.Record(1_000);
        Assert.True(budget.IsSpent);

        time.Now = time.Now.AddMinutes(29);
        Assert.True(budget.IsSpent);

        time.Now = time.Now.AddMinutes(1);
        Assert.Equal(0, budget.Used);
        Assert.False(budget.IsSpent);
    }

    [Fact]
    public async Task The_kill_switch_layer_refuses_calls_and_streaming_whoever_calls_it()
    {
        var fake = new FakeChatClient();
        var options = Options(new AskOptions { Enabled = false });
        using var paused = new KillSwitchChatClient(fake, options);

        await Assert.ThrowsAsync<AskPausedException>(() => paused.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")]));
        Assert.Throws<NotSupportedException>(() => paused.GetStreamingResponseAsync([new ChatMessage(ChatRole.User, "hi")]));
        Assert.Empty(fake.Requests);
    }

    [Fact]
    public async Task A_response_without_usage_still_counts_against_the_budget()
    {
        var fake = new FakeChatClient().Then(() => new ChatResponse(new ChatMessage(ChatRole.Assistant, "{}")));
        var budget = new TokenBudget(TimeProvider.System, Options(new AskOptions { DailyTokenBudget = 1_000_000 }), NullLogger<TokenBudget>.Instance);
        using var client = new TokenBudgetChatClient(fake, budget, NullLogger<TokenBudgetChatClient>.Instance);

        await client.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")]);

        Assert.Equal(TokenBudgetChatClient.UnreportedUsage, budget.Used);
    }

    private static TokenBudget Budget() =>
        new(TimeProvider.System, Options(new AskOptions { DailyTokenBudget = 1_000_000 }), NullLogger<TokenBudget>.Instance);

    [Fact]
    public async Task A_completed_call_counts_exactly_its_usage()
    {
        var fake = new FakeChatClient().Then("{}", input: 2_400, output: 120);
        var budget = Budget();
        using var client = new TokenBudgetChatClient(fake, budget, NullLogger<TokenBudgetChatClient>.Instance);

        await client.GetResponseAsync([new ChatMessage(ChatRole.User, new string('x', 9_000))], new ChatOptions { MaxOutputTokens = 600 });

        Assert.Equal(2_520, budget.Used);
    }

    [Fact]
    public async Task A_call_that_fails_or_is_cancelled_keeps_its_estimate()
    {
        var budget = Budget();
        var messages = new List<ChatMessage> { new(ChatRole.User, new string('x', 9_000)) };
        var options = new ChatOptions { MaxOutputTokens = 600 };
        var estimate = TokenBudgetChatClient.Estimate(messages, options);
        Assert.Equal(3_600, estimate);

        using var timesOut = new TokenBudgetChatClient(
            new FakeChatClient().Then(() => throw new TaskCanceledException()), budget, NullLogger<TokenBudgetChatClient>.Instance);
        await Assert.ThrowsAsync<TaskCanceledException>(() => timesOut.GetResponseAsync(messages, options));
        Assert.Equal(estimate, budget.Used);

        using var fails = new TokenBudgetChatClient(
            new FakeChatClient().Then(() => throw new HttpRequestException("boom")), budget, NullLogger<TokenBudgetChatClient>.Instance);
        await Assert.ThrowsAsync<HttpRequestException>(() => fails.GetResponseAsync(messages, options));
        Assert.Equal(2 * estimate, budget.Used);
    }

    [Fact]
    public void Settling_after_midnight_adds_only_the_real_usage()
    {
        var time = new ManualTime(new DateTimeOffset(2026, 11, 11, 4, 59, 0, TimeSpan.Zero));
        var budget = new TokenBudget(time, Options(new AskOptions { DailyTokenBudget = 1_000 }), NullLogger<TokenBudget>.Instance);

        budget.Settle(budget.Reserve(3_000), 500);
        Assert.Equal(500, budget.Used);

        // Two calls in flight across midnight: each reservation stays with the day it was counted on.
        var first = budget.Reserve(3_000);
        var second = budget.Reserve(3_000);
        time.Now = time.Now.AddMinutes(2);
        budget.Settle(first, 400);
        budget.Settle(second, 500);
        Assert.Equal(900, budget.Used);

        // A reservation made today is still refunded today.
        budget.Settle(budget.Reserve(3_000), 100);
        Assert.Equal(1_000, budget.Used);
    }

    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData("::ffff:203.0.113.7", "203.0.113.7")]
    [InlineData("2001:db8:1:2:aaaa:bbbb:cccc:dddd", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:2::/64")]
    public void Visitors_are_an_ipv4_address_or_an_ipv6_64(string address, string caller) =>
        Assert.Equal(caller, RateLimits.Caller(IPAddress.Parse(address)));

    [Fact]
    public void A_request_without_an_address_shares_one_bucket() =>
        Assert.Equal("unknown", RateLimits.Caller(null));
}
