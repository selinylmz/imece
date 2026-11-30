using FluentValidation;
using Imece.Application.Abstractions;
using Imece.Domain.Users;
using MediatR;

namespace Imece.Application.Common;

/// <summary>Her komut/sorgu handler'a ulaşmadan önce FluentValidation kurallarından geçer.</summary>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (!validators.Any()) return await next();

        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, ct)));
        var failures = results.SelectMany(r => r.Errors).Where(f => f is not null).ToList();

        if (failures.Count != 0) throw new ValidationException(failures);
        return await next();
    }
}

/// <summary>Rol bazlı yetkilendirme isteyen istekler bu arayüzü uygular.</summary>
public interface IRequireRole
{
    UserRole RequiredRole { get; }
}

public sealed class AuthorizationBehavior<TRequest, TResponse>(ICurrentUser currentUser)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (request is IRequireRole r && (!currentUser.IsAuthenticated || currentUser.Role != r.RequiredRole))
            throw new ForbiddenException();
        return next();
    }
}

/// <summary>Domain olaylarını MediatR bildirimine saran zarf; domain katmanı MediatR'a bağımlı olmaz.</summary>
public sealed record DomainEventNotification<TEvent>(TEvent DomainEvent) : INotification;
