using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PortfolioAsk.Api.Ask;
using PortfolioAsk.Api.Usage;

namespace PortfolioAsk.Tests.Api;

public sealed class DailyCountsTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("ask-usage-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private DailyCounts Counts(ManualTime time, string? file = "usage.json") => new(
        time,
        Options.Create(new AskOptions { UsagePath = file is null ? "" : Path.Combine(folder, file) }),
        new Environment(folder),
        NullLogger<DailyCounts>.Instance);

    [Fact]
    public void Questions_are_counted_by_outcome_on_the_eastern_day()
    {
        // 03:30 UTC on Nov 12 is still Nov 11 in New York.
        var time = new ManualTime(new DateTimeOffset(2026, 11, 12, 3, 30, 0, TimeSpan.Zero));
        var counts = Counts(time);

        counts.Record("answered", 900, 120);
        counts.Record("refused", 0, 0);
        time.Now = time.Now.AddHours(2);
        counts.Record("failed", 0, 0);

        Assert.Equal(
            new Dictionary<DateOnly, DayCount>
            {
                [new(2026, 11, 11)] = new(2, 1, 1, 0, 900, 120),
                [new(2026, 11, 12)] = new(1, 0, 0, 1, 0, 0),
            },
            counts.Days);
    }

    [Fact]
    public void Counts_survive_a_restart_through_the_file()
    {
        var time = new ManualTime(new DateTimeOffset(2026, 11, 11, 17, 0, 0, TimeSpan.Zero));
        Counts(time).Record("answered", 10, 2);

        var restarted = Counts(time);
        restarted.Record("answered", 5, 1);

        Assert.Equal(new DayCount(2, 2, 0, 0, 15, 3), Assert.Single(restarted.Days).Value);
        Assert.Contains("\"2026-11-11\"", File.ReadAllText(Path.Combine(folder, "usage.json")));
    }

    [Fact]
    public void An_unreadable_file_starts_the_counts_again_and_no_path_keeps_them_in_memory()
    {
        var time = new ManualTime(new DateTimeOffset(2026, 11, 11, 17, 0, 0, TimeSpan.Zero));
        File.WriteAllText(Path.Combine(folder, "usage.json"), "not json");
        Assert.Empty(Counts(time).Days);

        var memory = Counts(time, file: null);
        memory.Record("answered", 1, 1);
        Assert.Single(memory.Days);
        Assert.Equal(["usage.json"], Directory.GetFiles(folder).Select(Path.GetFileName));
    }

    [Fact]
    public async Task Each_question_through_the_api_is_counted()
    {
        using var host = new AskHost();
        host.Chat.Then("""{"answer":"Every query is scoped to the family [1].","sources":[1],"notInDocs":false}""");

        await host.AskOk("How does Wheelhouse keep one family from seeing another family's data?");
        await host.AskOk("What is the weather on Mars?");

        var day = Assert.Single(host.Services.GetRequiredService<DailyCounts>().Days);
        Assert.Equal(new DateOnly(2026, 11, 11), day.Key);
        Assert.Equal(2, day.Value.Questions);
        Assert.Equal(1, day.Value.Answered);
        Assert.Equal(1, day.Value.Refused);
    }

    private sealed class Environment(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "PortfolioAsk.Api";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
