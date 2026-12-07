namespace ReviewService.Tests.Unit.Builders;

/// <summary>
/// Values shared by the builders so tests stay deterministic without repeating
/// the same literal in every setup.
/// </summary>
internal static class TestData
{
    public static readonly DateTimeOffset Timestamp = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
}
