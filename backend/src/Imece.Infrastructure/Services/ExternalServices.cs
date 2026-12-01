using Imece.Application.Abstractions;
using Imece.Application.Features.Assignments;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Imece.Infrastructure.Services;

internal sealed class SystemClock : IClock
{
    private static readonly TimeZoneInfo Istanbul = ResolveIstanbul();

    private static TimeZoneInfo ResolveIstanbul()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.CreateCustomTimeZone("TRT", TimeSpan.FromHours(3), "TRT", "TRT"); }
    }

    public DateTime UtcNow => DateTime.UtcNow;
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Istanbul));
}

/// <summary>
/// Geliştirme ortamı için sahte escrow. Üretimde iyzico / PayTR pazaryeri API'si ile değiştirilir;
/// uygulama katmanı yalnızca IPaymentGateway portunu bilir (hexagonal mimari).
/// </summary>
internal sealed class FakeEscrowPaymentGateway(ILogger<FakeEscrowPaymentGateway> logger) : IPaymentGateway
{
    public Task<string> HoldAsync(Guid assignmentId, decimal amount, CancellationToken ct)
    {
        var reference = $"FAKE-ESCROW-{Guid.NewGuid():N}"[..28];
        logger.LogInformation("[ESCROW] {Amount:N2} TL bloke edildi. Atama={AssignmentId} Ref={Ref}", amount, assignmentId, reference);
        return Task.FromResult(reference);
    }

    public Task ReleaseAsync(string providerReference, decimal toWorker, decimal commission, decimal refundToFirm, CancellationToken ct)
    {
        logger.LogInformation("[ESCROW] Ref={Ref} işçiye {Worker:N2} TL, platforma {Commission:N2} TL, firmaya iade {Refund:N2} TL",
            providerReference, toWorker, commission, refundToFirm);
        return Task.CompletedTask;
    }
}

/// <summary>Geliştirme ortamında SMS'leri loglar. Üretimde Netgsm / WhatsApp Business API adaptörü kullanılır.</summary>
internal sealed class LoggingSmsSender(ILogger<LoggingSmsSender> logger) : ISmsSender
{
    public bool DeliversToPhones => false;

    public Task SendAsync(Guid userId, string message, CancellationToken ct)
    {
        logger.LogInformation("[SMS] Kullanıcı={UserId}: {Message}", userId, message);
        return Task.CompletedTask;
    }

    // Not: Gerçek adaptör doğrulama kodlarını asla loglamaz. Bu sınıf yalnızca geliştirme ortamı içindir.
    public Task SendToPhoneAsync(string phoneNumber, string message, CancellationToken ct)
    {
        logger.LogInformation("[SMS] {Phone}: {Message}", Imece.Domain.Users.PhoneNumber.Mask(phoneNumber), message);
        return Task.CompletedTask;
    }
}

/// <summary>Kabul süresi dolan partileri dakikada bir otomatik kabul eder (FR-12).</summary>
internal sealed class AutoAcceptJob(IServiceScopeFactory scopeFactory, ILogger<AutoAcceptJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var count = await scope.ServiceProvider.GetRequiredService<ISender>()
                    .Send(new AutoAcceptExpiredShipmentsCommand(), stoppingToken);
                if (count > 0) logger.LogInformation("{Count} parti otomatik kabul edildi", count);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Otomatik kabul işi başarısız");
            }
        }
    }
}
