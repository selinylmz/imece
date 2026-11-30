using Imece.Application.Features.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Imece.Api.Controllers;

/// <summary>
/// Kayıt, giriş ve oturum yönetimi.
///
/// Oturum modeli:
/// - Access token (JWT, 15 dk): JSON yanıtta döner, ön yüz onu sadece bellekte tutar.
/// - Refresh token (14 gün): httpOnly + SameSite=Strict bir çerezde durur. JavaScript bu çereze erişemez,
///   bu yüzden sayfaya zararlı bir script sızsa (XSS) bile kalıcı oturum çalınamaz.
/// </summary>
[ApiController]
[Route("api/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class AuthController(ISender mediator, IWebHostEnvironment env) : ControllerBase
{
    public const string RefreshCookie = "imece_refresh";

    // ---- Telefon doğrulama (kayıt ve şifre sıfırlamada ortak) ----

    [HttpPost("phone/send-code")]
    public Task<SendPhoneCodeResponse> SendCode(SendPhoneCodeCommand command, CancellationToken ct) =>
        mediator.Send(command, ct);

    [HttpPost("phone/verify")]
    public async Task<IActionResult> VerifyCode(VerifyPhoneCodeCommand command, CancellationToken ct)
    {
        await mediator.Send(command, ct);
        return NoContent();
    }

    // ---- Kayıt ----

    [HttpPost("register/worker")]
    public async Task<AuthResponse> RegisterWorker(RegisterWorkerCommand command, CancellationToken ct) =>
        StartSession(await mediator.Send(command, ct));

    [HttpPost("register/firm")]
    public async Task<AuthResponse> RegisterFirm(RegisterFirmCommand command, CancellationToken ct) =>
        StartSession(await mediator.Send(command, ct));

    // ---- Oturum ----

    [HttpPost("login")]
    public async Task<AuthResponse> Login(LoginCommand command, CancellationToken ct) =>
        StartSession(await mediator.Send(command, ct));

    /// <summary>Sayfa yenilendiğinde veya access token süresi dolduğunda ön yüz burayı çağırır. Gövde yok; token çerezden okunur.</summary>
    [HttpPost("refresh")]
    public async Task<AuthResponse> Refresh(CancellationToken ct)
    {
        try
        {
            return StartSession(await mediator.Send(new RefreshSessionCommand(Request.Cookies[RefreshCookie]), ct));
        }
        catch
        {
            Response.Cookies.Delete(RefreshCookie, CookieOptions(DateTimeOffset.UnixEpoch));
            throw;
        }
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await mediator.Send(new LogoutCommand(Request.Cookies[RefreshCookie]), ct);
        Response.Cookies.Delete(RefreshCookie, CookieOptions(DateTimeOffset.UnixEpoch));
        return NoContent();
    }

    [HttpPost("password/reset")]
    public async Task<IActionResult> ResetPassword(ResetPasswordCommand command, CancellationToken ct)
    {
        await mediator.Send(command, ct);
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public Task<UserDto> Me(CancellationToken ct) => mediator.Send(new GetMeQuery(), ct);

    // ---- Yardımcılar ----

    private AuthResponse StartSession(AuthResult result)
    {
        Response.Cookies.Append(RefreshCookie, result.RefreshToken, CookieOptions(result.RefreshExpiresAt));
        return result.Response;
    }

    private CookieOptions CookieOptions(DateTimeOffset expires) => new()
    {
        HttpOnly = true,                       // JavaScript okuyamaz (XSS koruması)
        SameSite = SameSiteMode.Strict,        // başka sitelerden gelen isteklere eklenmez (CSRF koruması)
        Secure = Request.IsHttps || !env.IsDevelopment(), // üretimde sadece HTTPS üzerinden gönderilir
        Path = "/api/auth",                    // sadece kimlik uç noktalarına gönderilir
        Expires = expires
    };
}

public static class RateLimitPolicies
{
    public const string Auth = "auth";
}
