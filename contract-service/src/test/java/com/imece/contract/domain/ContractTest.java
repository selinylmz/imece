package com.imece.contract.domain;

import org.junit.jupiter.api.Test;

import java.time.Duration;
import java.time.Instant;
import java.util.UUID;

import static org.assertj.core.api.Assertions.assertThat;
import static org.assertj.core.api.Assertions.assertThatThrownBy;

class ContractTest {

    private final UUID firm = UUID.randomUUID();
    private final UUID worker = UUID.randomUUID();
    private final Instant now = Instant.parse("2026-12-01T10:00:00Z");

    private Contract newContract() {
        return Contract.draft(UUID.randomUUID(), firm, worker, "ESER-v1", "metin", Hashing.sha256Hex("metin"), now);
    }

    @Test
    void becomes_signed_only_after_both_parties_sign() {
        var c = newContract();

        c.recordSignature(Party.WORKER, now);
        assertThat(c.isFullySigned()).isFalse();

        c.recordSignature(Party.FIRM, now.plusSeconds(60));
        assertThat(c.isFullySigned()).isTrue();
        assertThat(c.getCompletedAt()).isEqualTo(now.plusSeconds(60));
    }

    @Test
    void same_party_cannot_sign_twice() {
        var c = newContract();
        c.recordSignature(Party.FIRM, now);

        assertThatThrownBy(() -> c.recordSignature(Party.FIRM, now))
                .isInstanceOf(ContractException.class)
                .extracting("code").isEqualTo("contract.already_signed");
    }

    @Test
    void only_firm_and_worker_are_parties() {
        var c = newContract();

        assertThat(c.partyOf(firm)).contains(Party.FIRM);
        assertThat(c.partyOf(worker)).contains(Party.WORKER);
        assertThat(c.partyOf(UUID.randomUUID())).isEmpty();
    }

    @Test
    void otp_is_single_use_and_expires() {
        var otp = OtpChallenge.issue(UUID.randomUUID(), worker, "123456", Duration.ofMinutes(5), now);

        assertThatThrownBy(() -> otp.verifyAndConsume("000000", 5, now))
                .extracting("code").isEqualTo("otp.invalid");
        assertThat(otp.getAttempts()).isEqualTo(1);

        otp.verifyAndConsume("123456", 5, now.plusSeconds(30));
        assertThatThrownBy(() -> otp.verifyAndConsume("123456", 5, now.plusSeconds(40)))
                .extracting("code").isEqualTo("otp.used");

        var expired = OtpChallenge.issue(UUID.randomUUID(), worker, "123456", Duration.ofMinutes(5), now);
        assertThatThrownBy(() -> expired.verifyAndConsume("123456", 5, now.plus(Duration.ofMinutes(6))))
                .extracting("code").isEqualTo("otp.expired");
    }

    @Test
    void otp_locks_after_max_attempts() {
        var otp = OtpChallenge.issue(UUID.randomUUID(), worker, "123456", Duration.ofMinutes(5), now);
        for (int i = 0; i < 3; i++) {
            assertThatThrownBy(() -> otp.verifyAndConsume("999999", 3, now)).isInstanceOf(ContractException.class);
        }
        assertThatThrownBy(() -> otp.verifyAndConsume("123456", 3, now))
                .extracting("code").isEqualTo("otp.locked");
    }

    @Test
    void sha256_is_stable_hex() {
        assertThat(Hashing.sha256Hex("abc"))
                .isEqualTo("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
    }
}
