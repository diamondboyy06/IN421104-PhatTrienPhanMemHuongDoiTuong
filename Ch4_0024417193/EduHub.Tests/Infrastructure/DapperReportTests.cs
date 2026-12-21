using EduHub.Domain.Entities;
using EduHub.Infrastructure.Reports;
using EduHub.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Tests.Infrastructure;

public class DapperReportTests
{
    [Fact]
    public async Task GetRegistrationSummaryAsync_ExcludesCancelledAndFiltersMinRegistered()
    {
        // Arrange
        using var fixture = new SqliteDb();
        await fixture.Context.SeedAsync();

        var events = await fixture.Context.Events.OrderBy(e => e.Name).ToListAsync();
        var members = await fixture.Context.Members.ToListAsync();
        var hackathon = events.First(e => e.Name == "Hackathon nhỏ");

        var r1 = Registration.Create(members[0].Id, hackathon.Id);
        var r2 = Registration.Create(members[1].Id, hackathon.Id);
        r2.Cancel();
        fixture.Context.Registrations.AddRange(r1, r2);
        await fixture.Context.SaveChangesAsync();

        var report = new DapperEventReportQuery(fixture.Context);

        // Act
        var all = await report.GetRegistrationSummaryAsync(minRegistered: 0);
        var filtered = await report.GetRegistrationSummaryAsync(minRegistered: 1);

        // Assert
        Assert.Equal(2, all.Count);
        Assert.Equal("Hackathon nhỏ", all[0].EventName);
        Assert.Equal(1, all[0].Registered);
        Assert.Equal(50.0, all[0].FillRate);
        Assert.Equal(0, all[1].Registered);

        Assert.Single(filtered);
        Assert.Equal("Hackathon nhỏ", filtered[0].EventName);
    }
}
