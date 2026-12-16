using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using PortfolioAsk.Api.Ask;

namespace PortfolioAsk.Api.Limits;

/// <summary>Marks an endpoint whose requests can call the model, so the limits below apply to it.</summary>
public sealed class CostsMoney;

/// <summary>
/// Limits on <c>POST /api/ask</c>, stricter than the sibling apps' because every question can cost money:
/// per address, a few a minute and a few dozen a day; across everyone, a ceiling a minute and two at a time
/// (later ones wait briefly in a queue). Fixed windows, in memory, so a restart resets them.
/// Other endpoints are cheap reads and are not limited here.
/// </summary>
public static class RateLimits
{
    private const int QueueLength = 8;

    public static IServiceCollection AddAskRateLimits(this IServiceCollection services)
    {
        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<AskOptions>>((options, ask) =>
        {
            var limits = ask.Value;
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = "60";
                await context.HttpContext.Response.WriteAsJsonAsync(
                    AskResponse.Refusal(RefusalReasons.RateLimited), JsonSerializerOptions.Web, cancellationToken);
            };
            options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                PartitionedRateLimiter.Create<HttpContext, string>(http => IsQuestion(http)
                    ? Fixed($"minute:{Caller(http)}", limits.QuestionsPerMinute, TimeSpan.FromMinutes(1))
                    : RateLimitPartition.GetNoLimiter("")),
                PartitionedRateLimiter.Create<HttpContext, string>(http => IsQuestion(http)
                    ? Fixed($"day:{Caller(http)}", limits.QuestionsPerDay, TimeSpan.FromDays(1))
                    : RateLimitPartition.GetNoLimiter("")),
                PartitionedRateLimiter.Create<HttpContext, string>(http => IsQuestion(http)
                    ? Fixed("everyone", limits.GlobalQuestionsPerMinute, TimeSpan.FromMinutes(1))
                    : RateLimitPartition.GetNoLimiter("")),
                PartitionedRateLimiter.Create<HttpContext, string>(http => IsQuestion(http)
                    ? RateLimitPartition.GetConcurrencyLimiter("in-flight", _ => new ConcurrencyLimiterOptions
                    {
                        PermitLimit = limits.MaxConcurrentQuestions,
                        QueueLimit = QueueLength,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    })
                    : RateLimitPartition.GetNoLimiter("")));
        });
        return services;
    }

    /// <summary>
    /// Whether routing picked the question endpoint. Matching the endpoint rather than the path means every URL
    /// that reaches it (<c>/api/ask/</c>, <c>/API/ASK</c>) is limited the same way.
    /// </summary>
    private static bool IsQuestion(HttpContext http) =>
        http.GetEndpoint()?.Metadata.GetMetadata<CostsMoney>() is not null;

    /// <summary>
    /// The visitor, from X-Forwarded-For when nginx is a trusted proxy. An IPv4 address is one visitor. An IPv6
    /// address counts by its /64, because one home or phone is normally given a whole /64 and could otherwise
    /// take a fresh address, and fresh limits, for every question. A request with no address shares one bucket
    /// rather than going unlimited.
    /// </summary>
    public static string Caller(IPAddress? address)
    {
        if (address is null)
        {
            return "unknown";
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return address.ToString();
        }

        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return $"{new IPAddress(bytes)}/64";
    }

    private static string Caller(HttpContext http) => Caller(http.Connection.RemoteIpAddress);

    private static RateLimitPartition<string> Fixed(string key, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = window,
            QueueLimit = 0,
        });
}
