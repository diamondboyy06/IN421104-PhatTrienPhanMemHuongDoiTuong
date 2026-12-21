using EduHub.Application.Common;
using EduHub.Application.Registrations;
using EduHub.Domain.Abstractions;
using EduHub.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EduHub.Tests.Registrations;

public class RegisterForEventTests
{
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IRegistrationRepository> _registrations = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    private RegisterForEventCommandHandler CreateHandler()
        => new(_events.Object, _registrations.Object, _uow.Object,
            NullLogger<RegisterForEventCommandHandler>.Instance);

    [Fact]
    public async Task Register_Valid_AddsAndSavesOnce()
    {
        // Arrange
        var ev = Event.Create("Workshop .NET", Guid.NewGuid(), DateTime.UtcNow.AddDays(7), capacity: 10);
        var memberId = Guid.NewGuid();
        _events.Setup(r => r.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _registrations.Setup(r => r.MemberExistsAsync(memberId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _registrations.Setup(r => r.ExistsAsync(memberId, ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _registrations.Setup(r => r.CountActiveByEventIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var handler = CreateHandler();

        // Act
        var dto = await handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id));

        // Assert
        Assert.Equal(ev.Id, dto.EventId);
        Assert.Equal(memberId, dto.MemberId);
        Assert.Equal("Pending", dto.Status);
        _registrations.Verify(r => r.Add(It.Is<Registration>(x => x.MemberId == memberId && x.EventId == ev.Id)), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Register_UnknownEvent_ThrowsNotFound()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        _events.Setup(r => r.GetByIdAsync(eventId, It.IsAny<CancellationToken>())).ReturnsAsync((Event?)null);
        var handler = CreateHandler();

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.HandleAsync(new RegisterForEventCommand(Guid.NewGuid(), eventId)));
        _registrations.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Register_UnknownMember_ThrowsNotFound()
    {
        // Arrange
        var ev = Event.Create("Workshop .NET", Guid.NewGuid(), DateTime.UtcNow.AddDays(7), capacity: 10);
        var memberId = Guid.NewGuid();
        _events.Setup(r => r.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _registrations.Setup(r => r.MemberExistsAsync(memberId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var handler = CreateHandler();

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id)));
        _registrations.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Register_Duplicate_ThrowsConflict()
    {
        // Arrange
        var ev = Event.Create("Workshop .NET", Guid.NewGuid(), DateTime.UtcNow.AddDays(7), capacity: 10);
        var memberId = Guid.NewGuid();
        _events.Setup(r => r.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _registrations.Setup(r => r.MemberExistsAsync(memberId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _registrations.Setup(r => r.ExistsAsync(memberId, ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var handler = CreateHandler();

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(
            () => handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id)));
        _registrations.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Register_WhenFull_ThrowsBusinessRule()
    {
        // Arrange
        var ev = Event.Create("Hackathon", Guid.NewGuid(), DateTime.UtcNow.AddDays(7), capacity: 2);
        var memberId = Guid.NewGuid();
        _events.Setup(r => r.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _registrations.Setup(r => r.MemberExistsAsync(memberId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _registrations.Setup(r => r.ExistsAsync(memberId, ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _registrations.Setup(r => r.CountActiveByEventIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(2);
        var handler = CreateHandler();

        // Act & Assert
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id)));
        _registrations.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Cancel_ValidRegistration_SetsCancelledAndSavesOnce()
    {
        // Arrange
        var reg = Registration.Create(Guid.NewGuid(), Guid.NewGuid());
        _registrations.Setup(r => r.GetAsync(reg.EventId, reg.Id, It.IsAny<CancellationToken>())).ReturnsAsync(reg);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var handler = new CancelRegistrationCommandHandler(
            _registrations.Object, _uow.Object, NullLogger<CancelRegistrationCommandHandler>.Instance);

        // Act
        await handler.HandleAsync(reg.EventId, reg.Id);

        // Assert
        Assert.Equal("Cancelled", reg.Status);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Cancel_UnknownRegistration_ThrowsNotFound()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        var registrationId = Guid.NewGuid();
        _registrations.Setup(r => r.GetAsync(eventId, registrationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Registration?)null);
        var handler = new CancelRegistrationCommandHandler(
            _registrations.Object, _uow.Object, NullLogger<CancelRegistrationCommandHandler>.Instance);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.HandleAsync(eventId, registrationId));
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
