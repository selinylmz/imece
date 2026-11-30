using Imece.Application.Features.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Imece.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(ISender mediator) : ControllerBase
{
    [HttpPost("register/worker")]
    public Task<AuthResponse> RegisterWorker(RegisterWorkerCommand command, CancellationToken ct) =>
        mediator.Send(command, ct);

    [HttpPost("register/firm")]
    public Task<AuthResponse> RegisterFirm(RegisterFirmCommand command, CancellationToken ct) =>
        mediator.Send(command, ct);

    [HttpPost("login")]
    public Task<AuthResponse> Login(LoginCommand command, CancellationToken ct) =>
        mediator.Send(command, ct);

    [Authorize]
    [HttpGet("me")]
    public Task<UserDto> Me(CancellationToken ct) => mediator.Send(new GetMeQuery(), ct);
}
