using EduHub.Application.Common;
using EduHub.Application.Events;
using EduHub.Domain.Abstractions;
using EduHub.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EduHub.Tests.Events;

public class EventServiceTests
{
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IClubRepository> _clubs = new();
    private readonly Mock<IRegistrationRepository> _registrations = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    private EventService CreateService()
        => new(_events.Object, _clubs.Object, _registrations.Object, _uow.Object, NullLogger<EventService>.Instance);

    [Fact]
    public async Task CreateAsync_WhenClubMissing_ThrowsBusinessRuleException()
    {
        // Arrange
        var clubId = Guid.NewGuid();
        _clubs.Setup(c => c.ExistsAsync(clubId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var cmd = new CreateEventCommand("Workshop", "Mô tả", clubId, "B101", DateTime.UtcNow.AddDays(5), 50);

        // Act & Assert
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(cmd));
        _events.Verify(e => e.Add(It.IsAny<Event>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenValid_AddsEventAndSavesOnce()
    {
        // Arrange
        var clubId = Guid.NewGuid();
        _clubs.Setup(c => c.ExistsAsync(clubId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var localTime = DateTime.Now.AddDays(5);
        var cmd = new CreateEventCommand("Workshop", "Mô tả", clubId, "B101", localTime, 50);

        // Act
        var dto = await CreateService().CreateAsync(cmd);

        // Assert
        Assert.Equal("Workshop", dto.Name);
        Assert.Equal(DateTimeKind.Utc, dto.StartTime.Kind);
        _events.Verify(e => e.Add(It.IsAny<Event>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenCapacityLessThanRegistered_ThrowsBusinessRuleException()
    {
        // Arrange
        var ev = Event.Create("Workshop", Guid.NewGuid(), DateTime.UtcNow.AddDays(5), 20);
        _events.Setup(e => e.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _registrations.Setup(r => r.CountActiveByEventIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(5);
        var cmd = new UpdateEventCommand("Workshop mới", null, "B102", DateTime.UtcNow.AddDays(6), 4);

        // Act & Assert
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().UpdateAsync(ev.Id, cmd));
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetEventsQuery_NormalizesPagingAndReturnsPagedResult()
    {
        // Arrange
        var clubId = Guid.NewGuid();
        var items = new List<Event>
        {
            Event.Create("E1", clubId, DateTime.UtcNow.AddDays(1), 10)
        };
        _events.Setup(e => e.SearchAsync(clubId, "E", 0, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, 3));
        var handler = new GetEventsQueryHandler(_events.Object);

        // Act
        var result = await handler.HandleAsync(new GetEventsQuery(clubId, "E", Page: 0, PageSize: 1));

        // Assert
        Assert.Equal(1, result.Page);
        Assert.Equal(1, result.PageSize);
        Assert.Equal(3, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.Single(result.Items);
    }
}
