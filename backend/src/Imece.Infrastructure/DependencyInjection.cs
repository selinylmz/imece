using Imece.Application.Abstractions;
using Imece.Application.Features.Assignments;
using Imece.Application.Features.Auth;
using Imece.Infrastructure.Messaging;
using Imece.Infrastructure.Persistence;
using Imece.Infrastructure.Persistence.Outbox;
using Imece.Infrastructure.Security;
using Imece.Infrastructure.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Imece.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(
            config.GetConnectionString("Default"),
            npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", AppDbContext.Schema)));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IIntegrationEventOutbox, IntegrationEventOutbox>();

        services.AddDataProtection()
            .SetApplicationName("imece")
            .PersistKeysToDbContext<AppDbContext>();

        services.Configure<JwtOptions>(config.GetSection(JwtOptions.Section));
        services.Configure<SecurityOptions>(config.GetSection(SecurityOptions.Section));
        services.Configure<RabbitMqOptions>(config.GetSection(RabbitMqOptions.Section));
        services.Configure<PaymentOptions>(config.GetSection(PaymentOptions.Section));
        services.Configure<AuthOptions>(config.GetSection(AuthOptions.Section));
        services.Configure<Application.Features.Growth.LaunchOptions>(config.GetSection(Application.Features.Growth.LaunchOptions.Section));

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, PasswordHasherAdapter>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddScoped<ISensitiveDataProtector, SensitiveDataProtector>();
        services.AddScoped<IPaymentGateway, FakeEscrowPaymentGateway>();
        services.AddScoped<ISmsSender, LoggingSmsSender>();
        services.Configure<FileStorageOptions>(config.GetSection(FileStorageOptions.Section));
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddHostedService<OrphanFileCleanupJob>();

        services.AddSingleton<RabbitMqConnection>();
        services.AddHostedService<OutboxPublisher>();
        services.AddHostedService<ContractSignedConsumer>();
        services.AddHostedService<AutoAcceptJob>();

        services.AddScoped<DbSeeder>();
        return services;
    }
}
