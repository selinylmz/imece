using FluentValidation;
using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Imece.Application.Features.Auth;

public sealed record UserDto(Guid Id, string Role, string FullName, string DisplayName, string PhoneNumber, string? City, bool IsApproved)
{
    public static UserDto From(User u) =>
        new(u.Id, u.Role.ToString(), u.FullName, u.DisplayName, u.PhoneNumber, u.City, u.IsApproved);
}

public sealed record AuthResponse(string Token, UserDto User);

internal static class PhoneRules
{
    public const string Pattern = @"^5\d{9}$";
    public const string Message = "Telefon numarası 5XXXXXXXXX biçiminde olmalı.";
}

// ---------------- İşçi kaydı ----------------

public sealed record RegisterWorkerCommand(
    string PhoneNumber, string Password, string FullName, string NationalId,
    DateOnly BirthDate, string? City, string Iban) : IRequest<AuthResponse>;

public sealed class RegisterWorkerValidator : AbstractValidator<RegisterWorkerCommand>
{
    public RegisterWorkerValidator()
    {
        RuleFor(x => x.PhoneNumber).Matches(PhoneRules.Pattern).WithMessage(PhoneRules.Message);
        RuleFor(x => x.Password).MinimumLength(8);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.NationalId).Must(TurkishNationalId.IsValid).WithMessage("Geçersiz T.C. kimlik numarası.");
        RuleFor(x => x.Iban).Matches(@"^TR\d{24}$").WithMessage("IBAN TR ile başlamalı ve 26 karakter olmalı.");
    }
}

public sealed class RegisterWorkerHandler(
    IAppDbContext db, IPasswordHasher hasher, ITokenService tokens,
    ISensitiveDataProtector protector, IClock clock) : IRequestHandler<RegisterWorkerCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(RegisterWorkerCommand cmd, CancellationToken ct)
    {
        var nationalIdHash = protector.Hash(cmd.NationalId);

        if (await db.Users.AnyAsync(u => u.PhoneNumber == cmd.PhoneNumber, ct))
            throw new ConflictException("Bu telefon numarası ile kayıtlı bir hesap var.");
        if (await db.Users.AnyAsync(u => u.NationalIdHash == nationalIdHash, ct))
            throw new ConflictException("Bu T.C. kimlik numarası ile kayıtlı bir hesap var.");

        // Not: Üretimde burada NVİ KPS üzerinden ad-soyad + doğum yılı doğrulaması yapılır.
        var user = User.RegisterWorker(cmd.PhoneNumber, cmd.FullName.Trim(), nationalIdHash, cmd.BirthDate,
            cmd.City, protector.Protect(cmd.Iban), clock.Today);
        user.SetPasswordHash(hasher.Hash(cmd.Password));

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return new AuthResponse(tokens.CreateToken(user), UserDto.From(user));
    }
}

// ---------------- Firma kaydı ----------------

public sealed record RegisterFirmCommand(
    string PhoneNumber, string Password, string FullName, string CompanyName,
    string TaxNumber, string? City) : IRequest<AuthResponse>;

public sealed class RegisterFirmValidator : AbstractValidator<RegisterFirmCommand>
{
    public RegisterFirmValidator()
    {
        RuleFor(x => x.PhoneNumber).Matches(PhoneRules.Pattern).WithMessage(PhoneRules.Message);
        RuleFor(x => x.Password).MinimumLength(8);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.TaxNumber).Matches(@"^\d{10}$").WithMessage("Vergi numarası 10 haneli olmalı.");
    }
}

public sealed class RegisterFirmHandler(IAppDbContext db, IPasswordHasher hasher, ITokenService tokens)
    : IRequestHandler<RegisterFirmCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(RegisterFirmCommand cmd, CancellationToken ct)
    {
        if (await db.Users.AnyAsync(u => u.PhoneNumber == cmd.PhoneNumber, ct))
            throw new ConflictException("Bu telefon numarası ile kayıtlı bir hesap var.");

        var user = User.RegisterFirm(cmd.PhoneNumber, cmd.FullName.Trim(), cmd.CompanyName.Trim(), cmd.TaxNumber, cmd.City);
        user.SetPasswordHash(hasher.Hash(cmd.Password));

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return new AuthResponse(tokens.CreateToken(user), UserDto.From(user));
    }
}

// ---------------- Giriş ----------------

public sealed record LoginCommand(string PhoneNumber, string Password) : IRequest<AuthResponse>;

public sealed class LoginHandler(IAppDbContext db, IPasswordHasher hasher, ITokenService tokens)
    : IRequestHandler<LoginCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(LoginCommand cmd, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.PhoneNumber == cmd.PhoneNumber, ct);
        if (user is null || !hasher.Verify(user.PasswordHash, cmd.Password))
            throw new ForbiddenException("Telefon numarası veya şifre hatalı.");

        return new AuthResponse(tokens.CreateToken(user), UserDto.From(user));
    }
}

// ---------------- Oturumdaki kullanıcı ----------------

public sealed record GetMeQuery : IRequest<UserDto>;

public sealed class GetMeHandler(IAppDbContext db, ICurrentUser current) : IRequestHandler<GetMeQuery, UserDto>
{
    public async Task<UserDto> Handle(GetMeQuery q, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([current.UserId], ct) ?? throw new NotFoundException("Kullanıcı", current.UserId);
        return UserDto.From(user);
    }
}
