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
        : throw new ForbiddenException("Oturum bulunamadı.", "session.not_found");

    public UserRole Role => Enum.TryParse<UserRole>(User?.FindFirst("role")?.Value, out var role)
        ? role
        : throw new ForbiddenException("Oturum bulunamadı.", "session.not_found");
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
        object? details = null;
        if (exception is ValidationException ve)
        {
            errors = ve.Errors.GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            // Ön yüz hatayı seçili dilde gösterebilsin diye her hatanın kodu ve kural değerleri de gönderilir.
            // Girilen değer (PropertyValue) bilerek gönderilmez: şifre gibi hassas bir alan olabilir.
            details = ve.Errors.Select(e => new
            {
                field = e.PropertyName,
                code = e.ErrorCode,
                args = e.FormattedMessagePlaceholderValues?
                    .Where(kv => kv.Key is not ("PropertyValue" or "PropertyName" or "PropertyPath"))
                    .ToDictionary(kv => kv.Key, kv => kv.Value)
            }).ToList();
        }

        (int status, string title, string code, IReadOnlyDictionary<string, object?>? args) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Doğrulama hatası", "validation", null),
            DomainException d => (StatusCodes.Status422UnprocessableEntity, d.Message, d.Code, d.Args),
            NotFoundException e => (StatusCodes.Status404NotFound, e.Message, e.Code, e.Args),
            UnauthorizedException e => (StatusCodes.Status401Unauthorized, e.Message, e.Code, e.Args),
            AccountLockedException e => (StatusCodes.Status423Locked, e.Message, e.Code, e.Args),
            TooManyRequestsException e => (StatusCodes.Status429TooManyRequests, e.Message, e.Code, e.Args),
            ForbiddenException e => (StatusCodes.Status403Forbidden, e.Message, e.Code, e.Args),
            ConflictException e => (StatusCodes.Status409Conflict, e.Message, e.Code, e.Args),
            BadRequestException e => (StatusCodes.Status400BadRequest, e.Message, e.Code, e.Args),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict,
                "Kayıt siz işlem yaparken değişti. Lütfen sayfayı yenileyip tekrar deneyin.", "concurrency",
                (IReadOnlyDictionary<string, object?>?)null),
            _ => (StatusCodes.Status500InternalServerError, "Beklenmeyen bir hata oluştu.", "internal", null)
        };

        if (status == StatusCodes.Status500InternalServerError) logger.LogError(exception, "İşlenmeyen hata");

        context.Response.StatusCode = status;
        var problem = new ProblemDetails { Status = status, Title = title, Extensions = { ["code"] = code } };
        if (args is { Count: > 0 }) problem.Extensions["args"] = args;
        if (errors is not null) problem.Extensions["errors"] = errors;
        if (details is not null) problem.Extensions["details"] = details;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception
        });
    }
}
