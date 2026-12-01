using Imece.Domain.Common;
using Imece.Domain.Users;

namespace Imece.Domain.Growth;

public enum LeadStatus
{
    New = 1,        // form geldi
    Contacted = 2,  // firmayla konuşuldu
    Matched = 3,    // iş üreticilere elle dağıtıldı (concierge)
    Completed = 4,  // iş teslim edildi
    Lost = 5        // firma vazgeçti / uygun değil
}

/// <summary>
/// Firmanın "işimi anlat" formu. Ön kayıt döneminde bu talepler elle (WhatsApp, telefon) karşılanır;
/// tamamlanan her talep, platformun gerçekten iş taşıyabildiğinin kanıtıdır.
/// </summary>
public sealed class FirmLead : AggregateRoot
{
    public string CompanyName { get; private set; } = default!;
    public string ContactName { get; private set; } = default!;
    public string PhoneNumber { get; private set; } = default!;
    public string City { get; private set; } = default!;
    public string Category { get; private set; } = default!;
    public string ProductDescription { get; private set; } = default!;
    public int Quantity { get; private set; }
    public decimal? TargetUnitPrice { get; private set; }
    public DateOnly? NeededBy { get; private set; }
    public string? Notes { get; private set; }

    public LeadStatus Status { get; private set; }
    public string? AdminNote { get; private set; }
    public DateTime? StatusChangedAt { get; private set; }

    public string KvkkVersion { get; private set; } = default!;
    public string? ConsentIp { get; private set; }
    public string? UtmSource { get; private set; }
    public string? UtmMedium { get; private set; }
    public string? UtmCampaign { get; private set; }
    public string? Referrer { get; private set; }

    /// <summary>Talep edilen işin toplam büyüklüğü (birim fiyat verildiyse).</summary>
    public decimal? EstimatedValue => TargetUnitPrice * Quantity;

    private FirmLead() { }

    public static FirmLead Submit(string companyName, string contactName, string phoneNumber, string city,
        string category, string productDescription, int quantity, decimal? targetUnitPrice, DateOnly? neededBy,
        string? notes, Attribution attribution, string? ip)
    {
        Guard.Against(quantity <= 0, "lead.invalid_quantity", "Adet sıfırdan büyük olmalı.");
        Guard.Against(targetUnitPrice is <= 0, "lead.invalid_price", "Birim fiyat sıfırdan büyük olmalı.");
        var a = attribution.Normalize();

        return new FirmLead
        {
            CompanyName = companyName.Trim(),
            ContactName = contactName.Trim(),
            PhoneNumber = phoneNumber,
            City = city.Trim(),
            Category = category.Trim(),
            ProductDescription = productDescription.Trim(),
            Quantity = quantity,
            TargetUnitPrice = targetUnitPrice,
            NeededBy = neededBy,
            Notes = notes,
            Status = LeadStatus.New,
            KvkkVersion = ConsentVersions.Kvkk,
            ConsentIp = ip,
            UtmSource = a.Source,
            UtmMedium = a.Medium,
            UtmCampaign = a.Campaign,
            Referrer = a.Referrer
        };
    }

    public void ChangeStatus(LeadStatus status, string? note, DateTime now)
    {
        Status = status;
        if (!string.IsNullOrWhiteSpace(note)) AdminNote = note.Trim();
        StatusChangedAt = now;
    }
}
