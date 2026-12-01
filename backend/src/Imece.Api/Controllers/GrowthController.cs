using Imece.Application.Features.Growth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Imece.Api.Controllers;

/// <summary>Açılış öncesi talep ölçümü: platform ayarı, ziyaret sayımı, üretici ön kaydı ve firma talebi.</summary>
[ApiController]
[Route("api")]
public sealed class GrowthController(ISender mediator) : ControllerBase
{
    /// <summary>Ön yüz açılışta bunu okur ve ön kayıt modundaysa arayüzü ona göre değiştirir.</summary>
    [HttpGet("platform/config")]
    public Task<PlatformConfigDto> Config(CancellationToken ct) => mediator.Send(new GetPlatformConfigQuery(), ct);

    [HttpPost("platform/visit")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Visit(RecordVisitCommand command, CancellationToken ct)
    {
        await mediator.Send(command, ct);
        return NoContent();
    }

    [HttpPost("waitlist")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public Task<JoinWaitlistResponse> JoinWaitlist(JoinWaitlistCommand command, CancellationToken ct) =>
        mediator.Send(command, ct);

    public sealed record ConfirmRequest(Guid VerificationId);

    [HttpPost("waitlist/{id:guid}/confirm-phone")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> ConfirmPhone(Guid id, ConfirmRequest request, CancellationToken ct)
    {
        await mediator.Send(new ConfirmWaitlistPhoneCommand(id, request.VerificationId), ct);
        return NoContent();
    }

    [HttpPost("firm-leads")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> SubmitLead(SubmitFirmLeadCommand command, CancellationToken ct)
    {
        var id = await mediator.Send(command, ct);
        return Ok(new { id });
    }

    // ---- Yönetim ----

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/growth/summary")]
    public Task<GrowthSummaryDto> Summary(CancellationToken ct) => mediator.Send(new GetGrowthSummaryQuery(), ct);

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/growth/waitlist")]
    public Task<IReadOnlyList<WaitlistDto>> Waitlist(CancellationToken ct) => mediator.Send(new GetWaitlistQuery(), ct);

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/growth/leads")]
    public Task<IReadOnlyList<FirmLeadDto>> Leads(CancellationToken ct) => mediator.Send(new GetFirmLeadsQuery(), ct);

    public sealed record LeadStatusRequest(Imece.Domain.Growth.LeadStatus Status, string? Note);

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/growth/leads/{id:guid}/status")]
    public async Task<IActionResult> LeadStatus(Guid id, LeadStatusRequest request, CancellationToken ct)
    {
        await mediator.Send(new UpdateLeadStatusCommand(id, request.Status, request.Note), ct);
        return NoContent();
    }
}
