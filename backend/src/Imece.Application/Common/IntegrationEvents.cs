namespace Imece.Application.Common;

/// <summary>Servisler arası sözleşme (RabbitMQ). Alan adları Java tarafındaki record ile birebir eşleşir.</summary>
public static class IntegrationEventTypes
{
    public const string QuantityAssigned = "assignment.quantity-assigned";
    public const string ContractSigned = "contract.signed";
}

public sealed record QuantityAssignedIntegrationEvent(
    Guid AssignmentId,
    Guid ListingId,
    string ListingTitle,
    string QualityCriteria,
    string ShippingPayer,
    Guid FirmUserId,
    string FirmName,
    string FirmTaxNumber,
    Guid WorkerUserId,
    string WorkerName,
    int Quantity,
    decimal UnitPrice,
    decimal TotalAmount,
    DateOnly Deadline,
    int AcceptanceDays,
    DateTime OccurredAt);

public sealed record ContractSignedIntegrationEvent(
    Guid ContractId,
    Guid AssignmentId,
    string ContentHash,
    DateTime SignedAt);
