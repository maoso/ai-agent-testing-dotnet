namespace SupportAgent.EvaluationTests.TestSupport;

/// <summary>
/// A clock that always returns the same instant, keeping policy evaluations
/// deterministic with respect to the synthetic order dates.
/// </summary>
internal sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}
