package com.imece.contract.domain;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.Table;

import java.time.Duration;
import java.time.Instant;
import java.util.UUID;

/** İmza için gönderilen tek kullanımlık SMS kodu. Kod düz metin değil, hash olarak saklanır. */
@Entity
@Table(name = "otp_challenges")
public class OtpChallenge {

    @Id
    private UUID id;

    @Column(name = "contract_id", nullable = false)
    private UUID contractId;

    @Column(name = "user_id", nullable = false)
    private UUID userId;

    @Column(name = "code_hash", nullable = false, length = 64)
    private String codeHash;

    @Column(name = "expires_at", nullable = false)
    private Instant expiresAt;

    @Column(nullable = false)
    private int attempts;

    @Column(name = "consumed_at")
    private Instant consumedAt;

    @Column(name = "created_at", nullable = false)
    private Instant createdAt;

    protected OtpChallenge() {
    }

    public static OtpChallenge issue(UUID contractId, UUID userId, String code, Duration ttl, Instant now) {
        var c = new OtpChallenge();
        c.id = UUID.randomUUID();
        c.contractId = contractId;
        c.userId = userId;
        c.codeHash = hashOf(c.id, code);
        c.expiresAt = now.plus(ttl);
        c.createdAt = now;
        return c;
    }

    /** Kodu doğrular ve tüketir. Hatalı denemeler sayılır; sınır aşılırsa kod geçersizleşir. */
    public void verifyAndConsume(String code, int maxAttempts, Instant now) {
        if (consumedAt != null) throw new ContractException("otp.used", "Bu kod zaten kullanıldı. Yeni kod isteyin.");
        if (now.isAfter(expiresAt)) throw new ContractException("otp.expired", "Kodun süresi doldu. Yeni kod isteyin.");
        if (attempts >= maxAttempts) throw new ContractException("otp.locked", "Çok fazla hatalı deneme. Yeni kod isteyin.");

        if (!hashOf(id, code).equals(codeHash)) {
            attempts++;
            throw new ContractException("otp.invalid", "Doğrulama kodu hatalı.");
        }
        consumedAt = now;
    }

    private static String hashOf(UUID salt, String code) {
        return Hashing.sha256Hex(salt + ":" + code);
    }

    public UUID getId() { return id; }
    public Instant getExpiresAt() { return expiresAt; }
    public int getAttempts() { return attempts; }
}
