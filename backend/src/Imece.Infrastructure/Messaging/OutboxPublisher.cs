using System.Text;
using Imece.Infrastructure.Persistence;
using Imece.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace Imece.Infrastructure.Messaging;

/// <summary>
/// Outbox tablosundaki yayınlanmamış olayları RabbitMQ'ya gönderir.
/// FOR UPDATE SKIP LOCKED sayesinde API birden fazla instance ile çalışsa da bir olay iki kez alınmaz.
/// Teslim garantisi "at-least-once"tır; tüketiciler idempotent yazılmıştır.
/// </summary>
public sealed class OutboxPublisher(
    IServiceScopeFactory scopeFactory, RabbitMqConnection rabbit, ILogger<OutboxPublisher> logger) : BackgroundService
{
    private const int BatchSize = 50;
    private const int MaxAttempts = 10;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        IChannel? channel = null;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                if (channel is not { IsOpen: true })
                {
                    channel = await rabbit.CreateChannelAsync(stoppingToken);
                }
                await PublishBatchAsync(channel, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Outbox yayınlama döngüsünde hata");
            }
        }
    }

    private async Task PublishBatchAsync(IChannel channel, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var messages = await db.OutboxMessages
            .FromSqlInterpolated($"""
                SELECT * FROM core.outbox_messages
                WHERE processed_at IS NULL AND attempts < {MaxAttempts}
                ORDER BY occurred_at
                LIMIT {BatchSize}
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(ct);

        if (messages.Count == 0) return;

        foreach (var message in messages)
        {
            try
            {
                var props = new BasicProperties
                {
                    MessageId = message.Id.ToString(),
                    Type = message.Type,
                    ContentType = "application/json",
                    DeliveryMode = DeliveryModes.Persistent,
                    Timestamp = new AmqpTimestamp(new DateTimeOffset(message.OccurredAt).ToUnixTimeSeconds())
                };
                await channel.BasicPublishAsync(rabbit.Exchange, message.Type, mandatory: false, props,
                    Encoding.UTF8.GetBytes(message.Payload), ct);

                message.ProcessedAt = DateTime.UtcNow;
                logger.LogInformation("Olay yayınlandı: {Type} ({Id})", message.Type, message.Id);
            }
            catch (Exception ex)
            {
                message.Attempts++;
                message.LastError = ex.Message;
                logger.LogWarning(ex, "Olay yayınlanamadı: {Id}", message.Id);
            }
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
