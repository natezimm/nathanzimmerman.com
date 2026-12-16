using System.Text.Json;
using Microsoft.Extensions.Options;
using PortfolioAsk.Api.Ask;

namespace PortfolioAsk.Api.Usage;

/// <summary>One day's questions by outcome, and the tokens they used. Never the questions themselves.</summary>
public sealed record DayCount(int Questions, int Answered, int Refused, int Failed, long InputTokens, long OutputTokens);

/// <summary>
/// How many questions the section gets each day, kept in a small JSON file (<see cref="AskOptions.UsagePath"/>)
/// on a volume so a redeploy does not lose it, unlike the log, which starts over with each container. The day
/// runs midnight to midnight in <see cref="AskOptions.TimeZone"/>, as the token budget's does. Only the last
/// <see cref="DaysKept"/> days are kept. With no path the counts live in memory only. A file that cannot be
/// read or written is logged and skipped: counting must never stop a question being answered.
/// </summary>
public sealed class DailyCounts
{
    public const int DaysKept = 400;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private readonly Lock gate = new();
    private readonly TimeProvider time;
    private readonly TimeZoneInfo zone;
    private readonly string? path;
    private readonly ILogger<DailyCounts> logger;
    private readonly SortedDictionary<DateOnly, DayCount> days;

    public DailyCounts(TimeProvider time, IOptions<AskOptions> options, IHostEnvironment environment, ILogger<DailyCounts> logger)
    {
        this.time = time;
        this.logger = logger;
        zone = TimeZoneInfo.TryFindSystemTimeZoneById(options.Value.TimeZone, out var found) ? found : TimeZoneInfo.Utc;
        path = string.IsNullOrWhiteSpace(options.Value.UsagePath)
            ? null
            : Path.GetFullPath(options.Value.UsagePath, environment.ContentRootPath);
        days = Load();
    }

    /// <summary>A copy of every kept day, oldest first.</summary>
    public IReadOnlyDictionary<DateOnly, DayCount> Days
    {
        get
        {
            lock (gate)
            {
                return new SortedDictionary<DateOnly, DayCount>(days);
            }
        }
    }

    /// <summary>Adds one question with its outcome (answered, refused or failed) to today's count, and saves.</summary>
    public void Record(string outcome, long inputTokens, long outputTokens)
    {
        lock (gate)
        {
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), zone).DateTime);
            var day = days.GetValueOrDefault(today) ?? new DayCount(0, 0, 0, 0, 0, 0);
            days[today] = day with
            {
                Questions = day.Questions + 1,
                Answered = day.Answered + (outcome == "answered" ? 1 : 0),
                Refused = day.Refused + (outcome == "refused" ? 1 : 0),
                Failed = day.Failed + (outcome == "failed" ? 1 : 0),
                InputTokens = day.InputTokens + Math.Max(0, inputTokens),
                OutputTokens = day.OutputTokens + Math.Max(0, outputTokens),
            };

            while (days.Count > DaysKept)
            {
                days.Remove(days.Keys.First());
            }

            Save();
        }
    }

    private SortedDictionary<DateOnly, DayCount> Load()
    {
        if (path is null || !File.Exists(path))
        {
            return [];
        }

        try
        {
            var saved = JsonSerializer.Deserialize<Dictionary<DateOnly, DayCount>>(File.ReadAllText(path), Json);
            return new SortedDictionary<DateOnly, DayCount>(saved ?? []);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning("Could not read the daily counts ({ErrorType}); starting them again", ex.GetType().Name);
            return [];
        }
    }

    // Written to a temporary file and moved over the old one, so a crash mid-write never leaves half a file.
    private void Save()
    {
        if (path is null)
        {
            return;
        }

        try
        {
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(days, Json));
            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("Could not save the daily counts ({ErrorType})", ex.GetType().Name);
        }
    }
}
