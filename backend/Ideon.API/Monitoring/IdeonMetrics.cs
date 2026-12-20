
using System.Diagnostics.Metrics;

namespace Ideon.API.Monitoring;

public static class IdeonMetrics
{
    public const string MeterName = "Ideon.API";

    private static readonly Meter Meter = new(MeterName);
    // Define a counter metric for tracking the number of successfully created ideas. This metric will be used to monitor the creation of ideas within the application.
    private static readonly Counter<long> IdeasCreatedCounter =
        Meter.CreateCounter<long>(
            "ideon_ideas_created",
            unit: "{idea}",
            description: "Number of successfully created ideas."
        );
    // This method increments the "ideon_ideas_created" counter by 1 each time a new idea is successfully created. It allows for tracking the total number of ideas created over time, which can be useful for monitoring application usage and performance.
    public static void RecordIdeaCreated()
    {
        IdeasCreatedCounter.Add(1);
    }
}
