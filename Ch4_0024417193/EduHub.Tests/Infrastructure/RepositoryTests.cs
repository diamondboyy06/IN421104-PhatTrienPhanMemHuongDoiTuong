using EduHub.Domain.Entities;
using EduHub.Infrastructure.Repositories;
using EduHub.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Tests.Infrastructure;

public class RepositoryTests
{
    [Fact]
    public async Task SeedAsync_CalledTwice_IsIdempotent()
    {
        // Arrange
        using var fixture = new SqliteDb();

        // Act
        await fixture.Context.SeedAsync();
        await fixture.Context.SeedAsync();

        // Assert
        Assert.Equal(3, await fixture.Context.Clubs.CountAsync());
        Assert.Equal(2, await fixture.Context.Events.CountAsync());
        Assert.Equal(3, await fixture.Context.Members.CountAsync());
    }

    [Fact]
    public async Task ClubRepository_SearchAsync_FiltersCaseInsensitiveAndPaginates()
    {
        // Arrange
        using var fixture = new SqliteDb();
        await fixture.Context.SeedAsync();
        var repo = new EfClubRepository(fixture.Context);

        // Act
        var (page1, total1) = await repo.SearchAsync(null, skip: 0, take: 2);
        var (triTue, totalTriTue) = await repo.SearchAsync("trí", skip: 0, take: 10);
        var (notFound, totalNotFound) = await repo.SearchAsync("không tồn tại", skip: 0, take: 10);

        // Assert
        Assert.Equal(3, total1);
        Assert.Equal(2, page1.Count);
        Assert.Equal(1, totalTriTue);
        Assert.Equal("CLB Trí tuệ nhân tạo", triTue[0].Name);
        Assert.Equal(0, totalNotFound);
        Assert.Empty(notFound);

        var (lapTrinh, totalLapTrinh) = await repo.SearchAsync("lập trình", skip: 0, take: 10);
        Assert.Equal(1, totalLapTrinh);
        Assert.Equal("CLB Lập trình", lapTrinh[0].Name);
    }

    [Fact]
    public async Task EventRepository_SearchAsync_FiltersByClubIdAndOrdersByStartTime()
    {
        // Arrange
        using var fixture = new SqliteDb();
        await fixture.Context.SeedAsync();
        var club = await fixture.Context.Clubs.FirstAsync(c => c.Name == "CLB Lập trình");
        var repo = new EfEventRepository(fixture.Context);

        // Act
        var (items, total) = await repo.SearchAsync(club.Id, "workshop", skip: 0, take: 10);

        // Assert
        Assert.Equal(1, total);
        Assert.Single(items);
        Assert.Equal("Workshop .NET 10", items[0].Name);
    }

    [Fact]
    public async Task RegistrationRepository_CountsActiveExcludesCancelledAndJoinsMembers()
    {
        // Arrange
        using var fixture = new SqliteDb();
        await fixture.Context.SeedAsync();
        var ev = await fixture.Context.Events.FirstAsync();
        var members = await fixture.Context.Members.OrderBy(m => m.StudentId).ToListAsync();
        var repo = new EfRegistrationRepository(fixture.Context);
        var uow = new EfUnitOfWork(fixture.Context);

        var r1 = Registration.Create(members[0].Id, ev.Id);
        var r2 = Registration.Create(members[1].Id, ev.Id);
        r2.Cancel();
        repo.Add(r1);
        repo.Add(r2);
        await uow.SaveChangesAsync();

        // Act
        var activeCount = await repo.CountActiveByEventIdAsync(ev.Id);
        var exists = await repo.ExistsAsync(members[0].Id, ev.Id);
        var list = await repo.GetByEventAsync(ev.Id);

        // Assert
        Assert.Equal(1, activeCount);
        Assert.True(exists);
        Assert.Equal(2, list.Count);
        Assert.Equal("SV001", list[0].Member.StudentId);
        Assert.Equal("Cancelled", list[1].Registration.Status);
    }

    [Fact]
    public async Task Registrations_DuplicateMemberEvent_ThrowsUniqueConstraintError()
    {
        // Arrange
        using var fixture = new SqliteDb();
        await fixture.Context.SeedAsync();
        var ev = await fixture.Context.Events.FirstAsync();
        var member = await fixture.Context.Members.FirstAsync();

        fixture.Context.Registrations.Add(Registration.Create(member.Id, ev.Id));
        await fixture.Context.SaveChangesAsync();

        fixture.Context.Registrations.Add(Registration.Create(member.Id, ev.Id));

        // Act & Assert
        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.Context.SaveChangesAsync());
    }
}
