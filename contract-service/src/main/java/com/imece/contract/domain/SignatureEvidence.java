package com.imece.contract.domain;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.EnumType;
import jakarta.persistence.Enumerated;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import org.hibernate.annotations.Immutable;

import java.time.Instant;
import java.util.UUID;

/**
 * Basit elektronik imzanın delil değeri için tutulan kanıt kaydı (iş analizi, bölüm 4):
 * kim, ne zaman, hangi IP / cihazdan, metnin hangi hash'ini, hangi OTP doğrulamasıyla onayladı.
 * Hem JPA (@Immutable) hem veritabanı trigger'ı ile değiştirilemez.
 */
@Entity
@Immutable
@Table(name = "signature_evidence")
public class SignatureEvidence {

    @Id
    private UUID id;

    @Column(name = "contract_id", nullable = false)
    private UUID contractId;

    @Column(name = "user_id", nullable = false)
    private UUID userId;

    @Enumerated(EnumType.STRING)
    @Column(nullable = false)
    private Party party;

    @Column(name = "signed_at", nullable = false)
    private Instant signedAt;

    @Column(name = "ip_address", length = 64)
    private String ipAddress;

    @Column(name = "user_agent", length = 500)
    private String userAgent;

    @Column(name = "content_hash", nullable = false, length = 64)
    private String contentHash;

    @Column(name = "template_version", nullable = false)
    private String templateVersion;

    @Column(name = "otp_challenge_id", nullable = false)
    private UUID otpChallengeId;

    protected SignatureEvidence() {
    }

    public static SignatureEvidence record(Contract contract, UUID userId, Party party, Instant signedAt,
                                           String ipAddress, String userAgent, UUID otpChallengeId) {
        var e = new SignatureEvidence();
        e.id = UUID.randomUUID();
        e.contractId = contract.getId();
        e.userId = userId;
        e.party = party;
        e.signedAt = signedAt;
        e.ipAddress = truncate(ipAddress, 64);
        e.userAgent = truncate(userAgent, 500);
        e.contentHash = contract.getContentHash();
        e.templateVersion = contract.getTemplateVersion();
        e.otpChallengeId = otpChallengeId;
        return e;
    }

    private static String truncate(String value, int max) {
        return value == null || value.length() <= max ? value : value.substring(0, max);
    }

    public UUID getId() { return id; }
    public UUID getContractId() { return contractId; }
    public UUID getUserId() { return userId; }
    public Party getParty() { return party; }
    public Instant getSignedAt() { return signedAt; }
    public String getIpAddress() { return ipAddress; }
    public String getUserAgent() { return userAgent; }
    public String getContentHash() { return contentHash; }
    public String getTemplateVersion() { return templateVersion; }
    public UUID getOtpChallengeId() { return otpChallengeId; }
}
