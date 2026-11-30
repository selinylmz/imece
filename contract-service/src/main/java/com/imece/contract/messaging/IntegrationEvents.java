package com.imece.contract.messaging;

import java.math.BigDecimal;
import java.time.Instant;
import java.time.LocalDate;
import java.util.UUID;

/** RabbitMQ üzerinden .NET API ile paylaşılan olay sözleşmeleri. Alan adları C# record'larıyla birebir aynıdır. */
public final class IntegrationEvents {

    private IntegrationEvents() {
    }

    public record QuantityAssigned(
            UUID assignmentId,
            UUID listingId,
            String listingTitle,
            String qualityCriteria,
            String shippingPayer,
            UUID firmUserId,
            String firmName,
            String firmTaxNumber,
            UUID workerUserId,
            String workerName,
            int quantity,
            BigDecimal unitPrice,
            BigDecimal totalAmount,
            LocalDate deadline,
            int acceptanceDays,
            Instant occurredAt) {
    }

    public record ContractSigned(UUID contractId, UUID assignmentId, String contentHash, Instant signedAt) {
    }
}
