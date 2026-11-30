package com.imece.contract.domain;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.EnumType;
import jakarta.persistence.Enumerated;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import jakarta.persistence.Version;

import java.time.Instant;
import java.util.Optional;
import java.util.UUID;

/**
 * Firma ile işçi arasındaki işe özel eser sözleşmesi (TBK 470 vd.).
 * Platform taraf değildir; sözleşme metni ve hash'i oluşturulduktan sonra değişmez.
 */
@Entity
@Table(name = "contracts")
public class Contract {

    @Id
    private UUID id;

    @Column(name = "assignment_id", nullable = false, unique = true)
    private UUID assignmentId;

    @Column(name = "firm_user_id", nullable = false)
    private UUID firmUserId;

    @Column(name = "worker_user_id", nullable = false)
    private UUID workerUserId;

    @Column(name = "template_version", nullable = false)
    private String templateVersion;

    @Column(nullable = false, columnDefinition = "text")
    private String content;

    @Column(name = "content_hash", nullable = false, length = 64)
    private String contentHash;

    @Enumerated(EnumType.STRING)
    @Column(nullable = false)
    private ContractStatus status;

    @Column(name = "created_at", nullable = false)
    private Instant createdAt;

    @Column(name = "firm_signed_at")
    private Instant firmSignedAt;

    @Column(name = "worker_signed_at")
    private Instant workerSignedAt;

    @Column(name = "completed_at")
    private Instant completedAt;

    @Version
    private long version;

    protected Contract() {
    }

    public static Contract draft(UUID assignmentId, UUID firmUserId, UUID workerUserId,
                                 String templateVersion, String content, String contentHash, Instant now) {
        var c = new Contract();
        c.id = UUID.randomUUID();
        c.assignmentId = assignmentId;
        c.firmUserId = firmUserId;
        c.workerUserId = workerUserId;
        c.templateVersion = templateVersion;
        c.content = content;
        c.contentHash = contentHash;
        c.status = ContractStatus.PENDING_SIGNATURES;
        c.createdAt = now;
        return c;
    }

    /** Kullanıcının sözleşmedeki tarafını döner; taraf değilse boş. */
    public Optional<Party> partyOf(UUID userId) {
        if (firmUserId.equals(userId)) return Optional.of(Party.FIRM);
        if (workerUserId.equals(userId)) return Optional.of(Party.WORKER);
        return Optional.empty();
    }

    public boolean hasSigned(Party party) {
        return party == Party.FIRM ? firmSignedAt != null : workerSignedAt != null;
    }

    public void recordSignature(Party party, Instant now) {
        if (status == ContractStatus.SIGNED) {
            throw new ContractException("contract.already_completed", "Sözleşme zaten iki tarafça imzalanmış.");
        }
        if (hasSigned(party)) {
            throw new ContractException("contract.already_signed", "Bu sözleşmeyi zaten imzaladınız.");
        }
        if (party == Party.FIRM) firmSignedAt = now;
        else workerSignedAt = now;

        if (firmSignedAt != null && workerSignedAt != null) {
            status = ContractStatus.SIGNED;
            completedAt = now;
        }
    }

    public boolean isFullySigned() {
        return status == ContractStatus.SIGNED;
    }

    public UUID getId() { return id; }
    public UUID getAssignmentId() { return assignmentId; }
    public UUID getFirmUserId() { return firmUserId; }
    public UUID getWorkerUserId() { return workerUserId; }
    public String getTemplateVersion() { return templateVersion; }
    public String getContent() { return content; }
    public String getContentHash() { return contentHash; }
    public ContractStatus getStatus() { return status; }
    public Instant getCreatedAt() { return createdAt; }
    public Instant getFirmSignedAt() { return firmSignedAt; }
    public Instant getWorkerSignedAt() { return workerSignedAt; }
    public Instant getCompletedAt() { return completedAt; }
}
