namespace SupportAgent.UnitTests.TestSupport;

/// <summary>
/// A clock that always returns the same instant, keeping date-based tests stable.
/// </summary>
internal sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}
