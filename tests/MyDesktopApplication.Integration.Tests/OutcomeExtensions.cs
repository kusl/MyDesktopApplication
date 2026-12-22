using MyDesktopApplication.Core.Exchange;

namespace MyDesktopApplication.Integration.Tests;

internal static class OutcomeExtensions
{
    public static ImportSummary ShouldBeImported(this ImportOutcome outcome) => outcome switch
    {
        ImportSummary summary => summary,
        ImportRejected rejected => throw new InvalidOperationException("The import was rejected: " + rejected.Reason)
    };

    public static ImportRejected ShouldBeRejected(this ImportOutcome outcome) => outcome switch
    {
        ImportSummary summary => throw new InvalidOperationException($"The import was accepted: {summary}"),
        ImportRejected rejected => rejected
    };
}
