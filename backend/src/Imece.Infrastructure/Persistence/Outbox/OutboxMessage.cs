using System.Text.Json;
using Imece.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Imece.Infrastructure.Persistence.Outbox;

/// <summary>Transactional outbox kaydı. İş verisiyle aynı transaction'da yazılır, arka plan servisi RabbitMQ'ya yayınlar.</summary>
public sealed class OutboxMessage
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Type { get; init; } = default!;
    public string Payload { get; init; } = default!;
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
}

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> b)
    {
        b.ToTable("OutboxMessages");
        b.HasKey(x => x.Id);
        b.Property(x => x.Type).HasMaxLength(100).IsRequired();
        b.Property(x => x.Payload).HasColumnType("jsonb").IsRequired();
        b.Property(x => x.LastError).HasMaxLength(2000);
        b.HasIndex(x => x.OccurredAt).HasFilter("processed_at IS NULL");
    }
}

internal sealed class IntegrationEventOutbox(AppDbContext db) : IIntegrationEventOutbox
{
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Enqueue(string eventType, object payload) =>
        db.OutboxMessages.Add(new OutboxMessage
        {
            Type = eventType,
            Payload = JsonSerializer.Serialize(payload, payload.GetType(), JsonOptions)
        });
}
