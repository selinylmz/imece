using FluentValidation;
using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Domain.Assignments;
using Imece.Domain.Ratings;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Imece.Application.Features.Ratings;

public sealed record RateAssignmentCommand(Guid AssignmentId, int Score, string? Comment) : IRequest;

public sealed class RateAssignmentValidator : AbstractValidator<RateAssignmentCommand>
{
    public RateAssignmentValidator()
    {
        RuleFor(x => x.Score).InclusiveBetween(1, 5);
        RuleFor(x => x.Comment).MaximumLength(500);
    }
}

public sealed class RateAssignmentHandler(IAppDbContext db, ICurrentUser current) : IRequestHandler<RateAssignmentCommand>
{
    public async Task Handle(RateAssignmentCommand c, CancellationToken ct)
    {
        var a = await db.Assignments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == c.AssignmentId, ct)
                ?? throw new NotFoundException("Atama", c.AssignmentId);

        if (a.Status != AssignmentStatus.Paid) throw new ConflictException("Yalnızca tamamlanmış işler puanlanabilir.", "rating.not_paid");

        Guid target;
        if (a.FirmId == current.UserId) target = a.WorkerId;
        else if (a.WorkerId == current.UserId) target = a.FirmId;
        else throw new ForbiddenException();

        if (await db.Ratings.AnyAsync(r => r.AssignmentId == a.Id && r.FromUserId == current.UserId, ct))
            throw new ConflictException("Bu işi zaten puanladınız.", "rating.already_rated");

        db.Ratings.Add(Rating.Create(a.Id, current.UserId, target, c.Score, c.Comment));
        await db.SaveChangesAsync(ct);
    }
}
