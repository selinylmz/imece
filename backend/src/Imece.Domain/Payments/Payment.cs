using Imece.Domain.Common;

namespace Imece.Domain.Payments;

public enum PaymentStatus
{
    Held = 1,
    Released = 2,
    PartiallyReleased = 3,
    Refunded = 4
}

/// <summary>
/// Escrow ödemesi. Para platformun hesabında değil, lisanslı ödeme kuruluşunda bloke tutulur
/// (iş analizi, bölüm 5). Komisyonu firma öder: firmadan çekilen tutar = brüt iş bedeli + komisyon.
/// Kabulde, kabul edilen adet kadar iş bedeli işçiye, oransal komisyon platforma geçer; kalanı firmaya iade edilir.
/// </summary>
public sealed class Payment : AggregateRoot
{
    public Guid AssignmentId { get; private set; }
    public Guid FirmId { get; private set; }
    public Guid WorkerId { get; private set; }
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal CommissionRate { get; private set; }
    public decimal GrossAmount { get; private set; }
    public decimal CommissionAmount { get; private set; }
    public decimal TotalCharged { get; private set; }
    public decimal ReleasedToWorker { get; private set; }
    public decimal ReleasedCommission { get; private set; }
    public decimal RefundedToFirm { get; private set; }
    public string ProviderReference { get; private set; } = default!;
    public PaymentStatus Status { get; private set; }
    public DateTime? SettledAt { get; private set; }

    private Payment() { }

    public static Payment Hold(Guid assignmentId, Guid firmId, Guid workerId, int quantity, decimal unitPrice,
        decimal commissionRate, string providerReference)
    {
        Guard.Against(quantity <= 0 || unitPrice <= 0, "payment.invalid_amount", "Ödeme tutarı geçersiz.");
        Guard.Against(commissionRate is < 0 or >= 1, "payment.invalid_rate", "Komisyon oranı geçersiz.");

        var gross = Round(quantity * unitPrice);
        var commission = Round(gross * commissionRate);

        return new Payment
        {
            AssignmentId = assignmentId,
            FirmId = firmId,
            WorkerId = workerId,
            Quantity = quantity,
            UnitPrice = unitPrice,
            CommissionRate = commissionRate,
            GrossAmount = gross,
            CommissionAmount = commission,
            TotalCharged = gross + commission,
            ProviderReference = providerReference,
            Status = PaymentStatus.Held
        };
    }

    public static decimal CalculateTotalCharge(int quantity, decimal unitPrice, decimal commissionRate)
    {
        var gross = Round(quantity * unitPrice);
        return gross + Round(gross * commissionRate);
    }

    /// <summary>Kabul edilen adede göre dağıtım. 0 adet = tam iade.</summary>
    public void Settle(int acceptedQuantity, DateTime now)
    {
        Guard.Against(Status != PaymentStatus.Held, "payment.already_settled", "Ödeme zaten sonuçlandırılmış.");
        Guard.Against(acceptedQuantity < 0 || acceptedQuantity > Quantity, "payment.invalid_quantity", "Geçersiz kabul adedi.");

        ReleasedToWorker = Round(acceptedQuantity * UnitPrice);
        ReleasedCommission = acceptedQuantity == Quantity ? CommissionAmount : Round(ReleasedToWorker * CommissionRate);
        RefundedToFirm = TotalCharged - ReleasedToWorker - ReleasedCommission;
        SettledAt = now;

        Status = acceptedQuantity == 0 ? PaymentStatus.Refunded
            : acceptedQuantity == Quantity ? PaymentStatus.Released
            : PaymentStatus.PartiallyReleased;
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
