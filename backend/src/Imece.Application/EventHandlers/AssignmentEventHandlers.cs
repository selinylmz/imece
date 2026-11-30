using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Domain.Assignments;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Imece.Application.EventHandlers;

/// <summary>
/// Adet atandığında sözleşme servisi için entegrasyon olayını outbox'a yazar.
/// Sözleşme metni için gereken firma / işçi / ilan bilgileri burada zenginleştirilir.
/// </summary>
public sealed class QuantityAssignedHandler(IAppDbContext db, IIntegrationEventOutbox outbox, IClock clock)
    : INotificationHandler<DomainEventNotification<QuantityAssignedDomainEvent>>
{
    public async Task Handle(DomainEventNotification<QuantityAssignedDomainEvent> n, CancellationToken ct)
    {
        var e = n.DomainEvent;
        var listing = await db.Listings.FirstAsync(l => l.Id == e.ListingId, ct);
        var firm = await db.Users.FirstAsync(u => u.Id == e.FirmId, ct);
        var worker = await db.Users.FirstAsync(u => u.Id == e.WorkerId, ct);

        outbox.Enqueue(IntegrationEventTypes.QuantityAssigned, new QuantityAssignedIntegrationEvent(
            e.AssignmentId, e.ListingId, listing.Title, listing.QualityCriteria, listing.ShippingPayer.ToString(),
            firm.Id, firm.CompanyName ?? firm.FullName, firm.TaxNumber ?? "", worker.Id, worker.FullName,
            e.Quantity, e.UnitPrice, e.Quantity * e.UnitPrice, e.Deadline, e.AcceptanceDays, clock.UtcNow));
    }
}

/// <summary>Her durum değişikliğinde ilgili tarafa SMS / WhatsApp bildirimi (FR-15).</summary>
public sealed class StatusChangedNotificationHandler(ISmsSender sms)
    : INotificationHandler<DomainEventNotification<AssignmentStatusChangedDomainEvent>>
{
    public async Task Handle(DomainEventNotification<AssignmentStatusChangedDomainEvent> n, CancellationToken ct)
    {
        var e = n.DomainEvent;
        var (recipient, message) = e.To switch
        {
            AssignmentStatus.DemoRequested => (e.WorkerId, "Firma sizden demo istedi."),
            AssignmentStatus.DemoApproved => (e.WorkerId, "Demonuz onaylandı. Adet ataması bekleniyor."),
            AssignmentStatus.QuantityAssigned => (e.WorkerId, "Size adet atandı. Lütfen sözleşmeyi imzalayın."),
            AssignmentStatus.ContractSigned => (e.FirmId, "Sözleşme imzalandı. Ödemeyi bloke edebilirsiniz."),
            AssignmentStatus.InProduction => (e.WorkerId, "Malzemeler kargoya verildi. Üretime başlayabilirsiniz."),
            AssignmentStatus.Shipped => (e.FirmId, "İşçi partiyi kargoya verdi. Lütfen kabul / red yapın."),
            AssignmentStatus.Paid => (e.WorkerId, "Ödemeniz hesabınıza aktarıldı."),
            AssignmentStatus.Rejected => (e.WorkerId, "Partiniz reddedildi. Uyuşmazlık açabilirsiniz."),
            _ => (Guid.Empty, "")
        };

        if (recipient != Guid.Empty) await sms.SendAsync(recipient, message, ct);
    }
}
