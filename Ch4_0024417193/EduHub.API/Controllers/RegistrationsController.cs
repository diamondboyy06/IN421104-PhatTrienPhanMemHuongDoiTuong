using EduHub.API.Contracts;
using EduHub.Application.Dtos;
using EduHub.Application.Registrations;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/events/{eventId:guid}/registrations")]
public class RegistrationsController(
    RegisterForEventCommandHandler registerHandler,
    GetEventRegistrationsQueryHandler listHandler,
    CancelRegistrationCommandHandler cancelHandler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrationDto>> Register(Guid eventId, RegisterRequest req, CancellationToken ct)
    {
        var dto = await registerHandler.HandleAsync(new RegisterForEventCommand(req.MemberId, eventId), ct);
        return CreatedAtAction(nameof(GetByEvent), new { eventId }, dto);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<RegistrationMemberDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<RegistrationMemberDto>>> GetByEvent(Guid eventId, CancellationToken ct)
        => Ok(await listHandler.HandleAsync(eventId, ct));

    [HttpDelete("{registrationId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(Guid eventId, Guid registrationId, CancellationToken ct)
    {
        await cancelHandler.HandleAsync(eventId, registrationId, ct);
        return NoContent();
    }
}
