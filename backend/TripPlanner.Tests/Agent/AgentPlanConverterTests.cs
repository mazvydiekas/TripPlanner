using TripPlanner.Api.DTOs.Agent;
using TripPlanner.Api.Models;
using TripPlanner.Api.Services.Agent;

namespace TripPlanner.Tests.Agent;

public class AgentPlanConverterTests
{
    private static readonly DateOnly Tomorrow = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

    // A small valid one-day plan; each test changes one thing and checks that Validate notices
    private static AgentPlan ValidPlan(DateOnly? date = null, string startTime = "10:00") =>
        new("A museum morning in Porto.", "One day in Porto", "Porto", 41.15, -8.61, "EUR",
        [
            new AgentDay(date ?? Tomorrow, null,
            [
                new AgentStop("Museu dos Clérigos", 41.1457, -8.6145, StopCategory.Museum,
                    startTime, 90, null, null, null)
            ])
        ]);

    [Fact]   // one test, no parameters
    public void Validate_ValidPlan_ReturnsNoErrors()
    {
        var errors = AgentPlanConverter.Validate(ValidPlan());
        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_PastDate_ReturnsError()
    {
        var errors = AgentPlanConverter.Validate(ValidPlan(date: Tomorrow.AddDays(-3)));
        Assert.Contains(errors, e => e.Contains("is in the past"));
    }

    [Theory]   // the same test runs once per InlineData row
    [InlineData("9:30")]        // needs two digits for the hour
    [InlineData("09:30:00Z")]   // what Gemini once wrote for TimeOnly
    [InlineData("25:00")]
    public void Validate_BadStartTime_ReturnsError(string startTime)
    {
        var errors = AgentPlanConverter.Validate(ValidPlan(startTime: startTime));
        Assert.Contains(errors, e => e.Contains("is not in HH:mm format"));
    }
}