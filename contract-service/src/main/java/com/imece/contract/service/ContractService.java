package com.imece.contract.service;

import com.imece.contract.config.ImeceProperties;
import com.imece.contract.domain.Contract;
import com.imece.contract.domain.ContractException;
import com.imece.contract.domain.Hashing;
import com.imece.contract.domain.OtpChallenge;
import com.imece.contract.domain.Party;
import com.imece.contract.domain.SignatureEvidence;
import com.imece.contract.messaging.IntegrationEvents.ContractSigned;
import com.imece.contract.messaging.IntegrationEvents.QuantityAssigned;
import com.imece.contract.repository.ContractRepository;
import com.imece.contract.repository.OtpChallengeRepository;
import com.imece.contract.repository.SignatureEvidenceRepository;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.context.ApplicationEventPublisher;
import org.springframework.security.access.AccessDeniedException;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.security.SecureRandom;
import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.util.List;
import java.util.UUID;

@Service
public class ContractService {

    private static final Logger log = LoggerFactory.getLogger(ContractService.class);
    private static final SecureRandom RANDOM = new SecureRandom();

    private final ContractRepository contracts;
    private final OtpChallengeRepository otps;
    private final SignatureEvidenceRepository evidence;
    private final ContractTemplateRenderer renderer;
    private final ApplicationEventPublisher events;
    private final ImeceProperties props;
    private final Clock clock;

    public ContractService(ContractRepository contracts, OtpChallengeRepository otps, SignatureEvidenceRepository evidence,
                           ContractTemplateRenderer renderer, ApplicationEventPublisher events, ImeceProperties props,
                           Clock clock) {
        this.contracts = contracts;
        this.otps = otps;
        this.evidence = evidence;
        this.renderer = renderer;
        this.events = events;
        this.props = props;
        this.clock = clock;
    }

    /** "assignment.quantity-assigned" olayından sözleşme üretir. Aynı olay tekrar gelirse mevcut sözleşmeyi döner. */
    @Transactional
    public Contract createFromAssignment(QuantityAssigned event) {
        var existing = contracts.findByAssignmentId(event.assignmentId());
        if (existing.isPresent()) {
            log.info("Atama {} için sözleşme zaten var, olay yok sayıldı", event.assignmentId());
            return existing.get();
        }

        var content = renderer.render(event);
        var contract = Contract.draft(event.assignmentId(), event.firmUserId(), event.workerUserId(),
                ContractTemplateRenderer.TEMPLATE_VERSION, content, Hashing.sha256Hex(content), clock.instant());
        // Eşzamanlı iki tüketici aynı olayı işlerse assignment_id üzerindeki unique kısıt ikincisini durdurur;
        // listener'ın yeniden denemesinde yukarıdaki kontrol mevcut sözleşmeyi bulur.
        contracts.saveAndFlush(contract);
        log.info("Sözleşme oluşturuldu: {} (atama {})", contract.getId(), event.assignmentId());
        return contract;
    }

    @Transactional(readOnly = true)
    public ContractView getByAssignment(UUID assignmentId, UUID userId) {
        var contract = contracts.findByAssignmentId(assignmentId)
                .orElseThrow(() -> new NotFoundException("contract.not_ready", "Sözleşme henüz hazırlanmadı."));
        return ContractView.of(contract, requireParty(contract, userId));
    }

    @Transactional
    public OtpIssued requestOtp(UUID contractId, UUID userId) {
        var contract = load(contractId);
        var party = requireParty(contract, userId);
        if (contract.hasSigned(party)) {
            throw new ContractException("contract.already_signed", "Bu sözleşmeyi zaten imzaladınız.");
        }

        var code = "%06d".formatted(RANDOM.nextInt(1_000_000));
        var challenge = OtpChallenge.issue(contractId, userId, code,
                Duration.ofSeconds(props.otp().ttlSeconds()), clock.instant());
        otps.save(challenge);

        // Üretimde burada SMS sağlayıcısına gönderilir.
        log.info("[SMS] Kullanıcı {} için sözleşme imza kodu üretildi", userId);
        return new OtpIssued(challenge.getExpiresAt(), props.otp().exposeInResponse() ? code : null);
    }

    /**
     * OTP'yi doğrular, imzayı ve kanıt kaydını yazar. İki taraf da imzaladıysa, transaction commit
     * edildikten sonra "contract.signed" olayı yayınlanır. Hatalı OTP denemesi sayacının kaybolmaması için
     * iş kuralı hatalarında rollback yapılmaz.
     */
    @Transactional(noRollbackFor = ContractException.class)
    public ContractView sign(UUID contractId, UUID userId, String code, String ipAddress, String userAgent) {
        var contract = load(contractId);
        var party = requireParty(contract, userId);

        var challenge = otps.findFirstByContractIdAndUserIdOrderByCreatedAtDesc(contractId, userId)
                .orElseThrow(() -> new ContractException("otp.missing", "Önce doğrulama kodu isteyin."));
        challenge.verifyAndConsume(code, props.otp().maxAttempts(), clock.instant());

        var now = clock.instant();
        contract.recordSignature(party, now);
        evidence.save(SignatureEvidence.record(contract, userId, party, now, ipAddress, userAgent, challenge.getId()));

        if (contract.isFullySigned()) {
            events.publishEvent(new ContractSigned(contract.getId(), contract.getAssignmentId(),
                    contract.getContentHash(), now));
        }
        return ContractView.of(contract, party);
    }

    @Transactional(readOnly = true)
    public List<SignatureEvidence> evidence(UUID contractId, UUID userId) {
        requireParty(load(contractId), userId);
        return evidence.findByContractIdOrderBySignedAt(contractId);
    }

    private Contract load(UUID id) {
        return contracts.findById(id).orElseThrow(() -> new NotFoundException("contract.not_found", "Sözleşme bulunamadı."));
    }

    private static Party requireParty(Contract contract, UUID userId) {
        return contract.partyOf(userId)
                .orElseThrow(() -> new AccessDeniedException("Bu sözleşmenin tarafı değilsiniz."));
    }

    public record OtpIssued(Instant expiresAt, String devCode) {
    }

    public record ContractView(UUID id, UUID assignmentId, String status, String templateVersion, String content,
                               String contentHash, Instant createdAt, Instant firmSignedAt, Instant workerSignedAt,
                               String myParty, boolean iHaveSigned) {
        static ContractView of(Contract c, Party me) {
            return new ContractView(c.getId(), c.getAssignmentId(), c.getStatus().name(), c.getTemplateVersion(),
                    c.getContent(), c.getContentHash(), c.getCreatedAt(), c.getFirmSignedAt(), c.getWorkerSignedAt(),
                    me.name(), c.hasSigned(me));
        }
    }

    public static class NotFoundException extends RuntimeException {
        private final String code;

        public NotFoundException(String code, String message) {
            super(message);
            this.code = code;
        }

        public String getCode() {
            return code;
        }
    }
}
