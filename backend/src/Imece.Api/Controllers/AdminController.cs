using Imece.Application.Features.Admin;
using Imece.Application.Features.Assignments;
using Imece.Application.Features.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Imece.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public sealed class AdminController(ISender mediator) : ControllerBase
{
    public sealed record ResolveRequest(bool WorkerWins, string Note);

    [HttpGet("firms/pending")]
    public Task<IReadOnlyList<FirmApprovalDto>> PendingFirms(CancellationToken ct) =>
        mediator.Send(new GetPendingFirmsQuery(), ct);

    [HttpPost("firms/{id:guid}/approve")]
    public Task<UserDto> ApproveFirm(Guid id, CancellationToken ct) => mediator.Send(new ApproveFirmCommand(id), ct);

    [HttpGet("disputes")]
    public Task<IReadOnlyList<AssignmentDto>> Disputes(CancellationToken ct) => mediator.Send(new GetDisputesQuery(), ct);

    [HttpPost("disputes/{id:guid}/resolve")]
    public async Task<IActionResult> Resolve(Guid id, ResolveRequest r, CancellationToken ct)
    {
        await mediator.Send(new ResolveDisputeCommand(id, r.WorkerWins, r.Note), ct);
        return NoContent();
    }
}
