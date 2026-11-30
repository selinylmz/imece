using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Application.Features.Auth;
using Imece.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Imece.Application.Features.Admin;

public sealed record FirmApprovalDto(Guid Id, string CompanyName, string FullName, string TaxNumber, string PhoneNumber,
    string? City, DateTime CreatedAt);

public sealed record GetPendingFirmsQuery : IRequest<IReadOnlyList<FirmApprovalDto>>, IRequireRole
{
    public UserRole RequiredRole => UserRole.Admin;
}

public sealed record ApproveFirmCommand(Guid FirmId) : IRequest<UserDto>, IRequireRole
{
    public UserRole RequiredRole => UserRole.Admin;
}

public sealed class AdminHandlers(IAppDbContext db) :
    IRequestHandler<GetPendingFirmsQuery, IReadOnlyList<FirmApprovalDto>>,
    IRequestHandler<ApproveFirmCommand, UserDto>
{
    public async Task<IReadOnlyList<FirmApprovalDto>> Handle(GetPendingFirmsQuery q, CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Firm && !u.IsApproved)
            .OrderBy(u => u.CreatedAt)
            .Select(u => new FirmApprovalDto(u.Id, u.CompanyName!, u.FullName, u.TaxNumber!, u.PhoneNumber, u.City, u.CreatedAt))
            .ToListAsync(ct);

    public async Task<UserDto> Handle(ApproveFirmCommand c, CancellationToken ct)
    {
        var firm = await db.Users.FindAsync([c.FirmId], ct) ?? throw new NotFoundException("Firma", c.FirmId);
        firm.ApproveFirm();
        await db.SaveChangesAsync(ct);
        return UserDto.From(firm);
    }
}
