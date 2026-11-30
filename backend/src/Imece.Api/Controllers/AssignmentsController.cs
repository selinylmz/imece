using Imece.Application.Features.Assignments;
using Imece.Application.Features.Ratings;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Imece.Api.Controllers;

/// <summary>Atama yaşam döngüsü. Her uç nokta, durum makinesindeki tek bir geçişe karşılık gelir.</summary>
[ApiController]
[Authorize]
[Route("api/assignments")]
public sealed class AssignmentsController(ISender mediator) : ControllerBase
{
    public sealed record ReferenceRequest(string Value);
    public sealed record ReasonRequest(string Reason);
    public sealed record QuantityRequest(int Quantity);
    public sealed record ReviewRequest(int AcceptedQuantity, string? Note);
    public sealed record RatingRequest(int Score, string? Comment);

    [Authorize(Roles = "Worker")]
    [HttpGet("mine")]
    public Task<IReadOnlyList<AssignmentDto>> Mine(CancellationToken ct) => mediator.Send(new GetMyAssignmentsQuery(), ct);

    [HttpGet("{id:guid}")]
    public Task<AssignmentDto> Get(Guid id, CancellationToken ct) => mediator.Send(new GetAssignmentQuery(id), ct);

    // ---- Firma ----
    [Authorize(Roles = "Firm")]
    [HttpPost("{id:guid}/request-demo")]
    public Task<IActionResult> RequestDemo(Guid id, CancellationToken ct) => Run(new RequestDemoCommand(id), ct);

    [Authorize(Roles = "Firm")]
    [HttpPost("{id:guid}/approve-demo")]
    public Task<IActionResult> ApproveDemo(Guid id, CancellationToken ct) => Run(new ApproveDemoCommand(id), ct);

    [Authorize(Roles = "Firm")]
    [HttpPost("{id:guid}/reject-demo")]
    public Task<IActionResult> RejectDemo(Guid id, ReasonRequest r, CancellationToken ct) =>
        Run(new RejectDemoCommand(id, r.Reason), ct);

    [Authorize(Roles = "Firm")]
    [HttpPost("{id:guid}/assign")]
    public Task<IActionResult> Assign(Guid id, QuantityRequest r, CancellationToken ct) =>
        Run(new AssignQuantityCommand(id, r.Quantity), ct);

    [Authorize(Roles = "Firm")]
    [HttpPost("{id:guid}/fund")]
    public Task<IActionResult> Fund(Guid id, CancellationToken ct) => Run(new FundAssignmentCommand(id), ct);

    [Authorize(Roles = "Firm")]
    [HttpPost("{id:guid}/ship-material")]
    public Task<IActionResult> ShipMaterial(Guid id, ReferenceRequest r, CancellationToken ct) =>
        Run(new ShipMaterialCommand(id, r.Value), ct);

    [Authorize(Roles = "Firm")]
    [HttpPost("{id:guid}/review")]
    public Task<IActionResult> Review(Guid id, ReviewRequest r, CancellationToken ct) =>
        Run(new ReviewShipmentCommand(id, r.AcceptedQuantity, r.Note), ct);

    // ---- İşçi ----
    [Authorize(Roles = "Worker")]
    [HttpPost("{id:guid}/submit-demo")]
    public Task<IActionResult> SubmitDemo(Guid id, ReferenceRequest r, CancellationToken ct) =>
        Run(new SubmitDemoCommand(id, r.Value), ct);

    [Authorize(Roles = "Worker")]
    [HttpPost("{id:guid}/ship-product")]
    public Task<IActionResult> ShipProduct(Guid id, ReferenceRequest r, CancellationToken ct) =>
        Run(new ShipProductCommand(id, r.Value), ct);

    [Authorize(Roles = "Worker")]
    [HttpPost("{id:guid}/withdraw")]
    public Task<IActionResult> Withdraw(Guid id, CancellationToken ct) => Run(new WithdrawApplicationCommand(id), ct);

    [Authorize(Roles = "Worker")]
    [HttpPost("{id:guid}/dispute")]
    public Task<IActionResult> Dispute(Guid id, ReasonRequest r, CancellationToken ct) =>
        Run(new OpenDisputeCommand(id, r.Reason), ct);

    [Authorize(Roles = "Worker")]
    [HttpPost("{id:guid}/accept-rejection")]
    public Task<IActionResult> AcceptRejection(Guid id, CancellationToken ct) => Run(new AcceptRejectionCommand(id), ct);

    // ---- Ortak ----
    [HttpPost("{id:guid}/rate")]
    public Task<IActionResult> Rate(Guid id, RatingRequest r, CancellationToken ct) =>
        Run(new RateAssignmentCommand(id, r.Score, r.Comment), ct);

    private async Task<IActionResult> Run(IRequest command, CancellationToken ct)
    {
        await mediator.Send(command, ct);
        return NoContent();
    }
}
