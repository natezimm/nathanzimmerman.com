namespace PortfolioAsk.Evals;

/// <summary>
/// A test that calls the real model. Skipped unless the job can sign in, with federation
/// (<c>ANTHROPIC_FEDERATION_RULE_ID</c>, as in <c>ask-evals.yml</c>) or a local <c>ANTHROPIC_API_KEY</c>, so
/// <c>dotnet test</c> on a pull request never spends money.
/// </summary>
public sealed class LiveFactAttribute : FactAttribute
{
    public LiveFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ANTHROPIC_FEDERATION_RULE_ID"))
            && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")))
        {
            Skip = "Set ANTHROPIC_FEDERATION_RULE_ID (or ANTHROPIC_API_KEY locally) to run the paid eval.";
        }
    }
}
