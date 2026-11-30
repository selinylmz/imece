using FluentValidation;
using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Domain.Common;
using Imece.Domain.Users;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Imece.Api.Infrastructure;

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private System.Security.Claims.ClaimsPrincipal? User => accessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    public Guid UserId => Guid.TryParse(User?.FindFirst("sub")?.Value, out var id)
        ? id
        : throw new ForbiddenException("Oturum bulunamadı.");

    public UserRole Role => Enum.TryParse<UserRole>(User?.FindFirst("role")?.Value, out var role)
        ? role
        : throw new ForbiddenException("Oturum bulunamadı.");
}

/// <summary>
/// İstemcinin gerçek IP'si. nginx arkasında RemoteIpAddress, UseForwardedHeaders sayesinde
/// X-Forwarded-For başlığından gelir; aksi halde herkes nginx'in IP'siyle görünürdü.
/// </summary>
internal sealed class HttpRequestInfo(IHttpContextAccessor accessor) : IRequestInfo
{
    public string? IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
    public string? UserAgent => accessor.HttpContext?.Request.Headers.UserAgent.ToString();
}

/// <summary>Uygulama ve domain hatalarını RFC 7807 ProblemDetails yanıtına çevirir.</summary>
internal sealed class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        Dictionary<string, string[]>? errors = null;
        if (exception is ValidationException ve)
            errors = ve.Errors.GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        (int status, string title, string code) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Doğrulama hatası", "validation"),
            DomainException d => (StatusCodes.Status422UnprocessableEntity, d.Message, d.Code),
            NotFoundException => (StatusCodes.Status404NotFound, exception.Message, "not_found"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, exception.Message, "unauthorized"),
            AccountLockedException => (StatusCodes.Status423Locked, exception.Message, "locked"),
            TooManyRequestsException => (StatusCodes.Status429TooManyRequests, exception.Message, "too_many_requests"),
            ForbiddenException => (StatusCodes.Status403Forbidden, exception.Message, "forbidden"),
            ConflictException => (StatusCodes.Status409Conflict, exception.Message, "conflict"),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict,
                "Kayıt siz işlem yaparken değişti. Lütfen sayfayı yenileyip tekrar deneyin.", "concurrency"),
            _ => (StatusCodes.Status500InternalServerError, "Beklenmeyen bir hata oluştu.", "internal")
        };

        if (status == StatusCodes.Status500InternalServerError) logger.LogError(exception, "İşlenmeyen hata");

        context.Response.StatusCode = status;
        var problem = new ProblemDetails { Status = status, Title = title, Extensions = { ["code"] = code } };
        if (errors is not null) problem.Extensions["errors"] = errors;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception
        });
    }
}
