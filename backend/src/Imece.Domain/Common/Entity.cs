namespace Imece.Domain.Common;

public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
}

/// <summary>
/// Aggregate kökü. Domain olaylarını toplar; altyapı katmanı SaveChanges sırasında
/// bu olayları yayınlar ve listeyi temizler.
/// </summary>
public abstract class AggregateRoot : Entity
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}

public interface IDomainEvent;

/// <summary>
/// İş kuralı ihlali. <see cref="Code"/> dilden bağımsız, sabit bir anahtardır (örn. "listing.insufficient_quantity");
/// ön yüz kullanıcıya gösterilecek metni bu koda göre seçili dilin dosyasından alır.
/// Mesaj yalnızca API'yi doğrudan kullananlar ve loglar içindir (Türkçe).
/// <see cref="Args"/> metne yerleştirilecek değerlerdir (örn. { remaining = 10 }).
/// </summary>
public sealed class DomainException(string code, string message, object? args = null) : Exception(message)
{
    public string Code { get; } = code;
    public IReadOnlyDictionary<string, object?> Args { get; } = ErrorArgs.From(args);
}

public static class ErrorArgs
{
    /// <summary>new { min = 1, max = 5 } → { "min": 1, "max": 5 }</summary>
    public static IReadOnlyDictionary<string, object?> From(object? args) =>
        args is null
            ? new Dictionary<string, object?>()
            : args.GetType().GetProperties().ToDictionary(p => p.Name, p => p.GetValue(args));
}

internal static class Guard
{
    public static void Against(bool condition, string code, string message, object? args = null)
    {
        if (condition) throw new DomainException(code, message, args);
    }
}
