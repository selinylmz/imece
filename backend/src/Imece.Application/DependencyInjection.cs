using FluentValidation;
using Imece.Application.Common;
using Imece.Application.Features.Assignments;
using Microsoft.Extensions.DependencyInjection;

namespace Imece.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenBehavior(typeof(AuthorizationBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        services.AddScoped<SettlementService>();
        services.AddScoped<Features.Auth.SessionIssuer>();
        services.AddScoped<AssignmentReadModel>();
        return services;
    }
}
