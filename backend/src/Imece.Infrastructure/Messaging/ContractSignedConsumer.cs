using System.Text.Json;
using Imece.Application.Common;
using Imece.Application.Features.Assignments;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Imece.Infrastructure.Messaging;

/// <summary>
/// Java sözleşme servisinin yayınladığı "contract.signed" olayını dinler ve atamayı ilerletir.
/// Komut idempotent olduğu için aynı mesajın tekrar gelmesi sorun yaratmaz.
/// </summary>
public sealed class ContractSignedConsumer(
    IServiceScopeFactory scopeFactory, RabbitMqConnection rabbit, ILogger<ContractSignedConsumer> logger) : BackgroundService
{
    private const string Queue = "imece-api.contract-signed";
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _channel = await rabbit.CreateChannelAsync(stoppingToken);
        await _channel.QueueDeclareAsync(Queue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await _channel.QueueBindAsync(Queue, rabbit.Exchange, IntegrationEventTypes.ContractSigned, cancellationToken: stoppingToken);
        await _channel.BasicQosAsync(0, 10, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var evt = JsonSerializer.Deserialize<ContractSignedIntegrationEvent>(ea.Body.Span, JsonSerializerOptions.Web)
                          ?? throw new InvalidOperationException("Boş mesaj");

                using var scope = scopeFactory.CreateScope();
                var mediator = scope.ServiceProvider.GetRequiredService<ISender>();
                await mediator.Send(new MarkContractSignedCommand(evt.AssignmentId, evt.ContractId), stoppingToken);

                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, stoppingToken);
                logger.LogInformation("Sözleşme imzalandı olayı işlendi: atama {AssignmentId}", evt.AssignmentId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "contract.signed mesajı işlenemedi");
                // Basitlik için yeniden kuyruğa alınmıyor; üretimde dead-letter exchange kullanılmalı.
                await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, stoppingToken);
            }
        };

        await _channel.BasicConsumeAsync(Queue, autoAck: false, consumer, stoppingToken);
        await Task.Delay(Timeout.Infinite, stoppingToken).ContinueWith(_ => { });
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null) await _channel.CloseAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }
}
