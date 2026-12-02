using Imece.Application.Features.Assignments;
using Imece.Application.Features.Listings;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Imece.Api.Controllers;

[ApiController]
[Route("api/listings")]
public sealed class ListingsController(ISender mediator) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ListingDto>> Search([FromQuery] string? search, [FromQuery] string? category,
        [FromQuery] string? city, CancellationToken ct) =>
        mediator.Send(new SearchListingsQuery(search, category, city), ct);

    [HttpGet("{id:guid}")]
    public Task<ListingDto> Get(Guid id, CancellationToken ct) => mediator.Send(new GetListingQuery(id), ct);

    [Authorize(Roles = "Firm")]
    [HttpGet("mine")]
    public Task<IReadOnlyList<ListingDto>> Mine(CancellationToken ct) => mediator.Send(new GetMyListingsQuery(), ct);

    [Authorize(Roles = "Firm")]
    [HttpPost]
    public async Task<IActionResult> Create(CreateListingCommand command, CancellationToken ct)
    {
        var id = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id }, new { id });
    }

    [Authorize(Roles = "Firm")]
    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken ct)
    {
        await mediator.Send(new PublishListingCommand(id), ct);
        return NoContent();
    }

    [Authorize(Roles = "Firm")]
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await mediator.Send(new CancelListingCommand(id), ct);
        return NoContent();
    }

    public sealed record UpdateImagesRequest(IReadOnlyList<Guid> ImageIds);

    /// <summary>İlanın görsellerini istenen sırayla değiştirir (ilki kapak).</summary>
    [Authorize(Roles = "Firm")]
    [HttpPut("{id:guid}/images")]
    public async Task<IActionResult> UpdateImages(Guid id, UpdateImagesRequest request, CancellationToken ct)
    {
        await mediator.Send(new UpdateListingImagesCommand(id, request.ImageIds ?? []), ct);
        return NoContent();
    }

    [Authorize(Roles = "Firm")]
    [HttpGet("{id:guid}/assignments")]
    public Task<IReadOnlyList<AssignmentDto>> Assignments(Guid id, CancellationToken ct) =>
        mediator.Send(new GetListingAssignmentsQuery(id), ct);

    public sealed record ApplyRequest(int Quantity, string? Note);

    [Authorize(Roles = "Worker")]
    [HttpPost("{id:guid}/apply")]
    public async Task<IActionResult> Apply(Guid id, ApplyRequest request, CancellationToken ct)
    {
        var assignmentId = await mediator.Send(new ApplyToListingCommand(id, request.Quantity, request.Note), ct);
        return Ok(new { id = assignmentId });
    }
}
