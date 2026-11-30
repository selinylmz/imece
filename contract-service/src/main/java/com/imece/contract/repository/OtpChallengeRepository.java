package com.imece.contract.repository;

import com.imece.contract.domain.OtpChallenge;
import org.springframework.data.jpa.repository.JpaRepository;

import java.util.Optional;
import java.util.UUID;

public interface OtpChallengeRepository extends JpaRepository<OtpChallenge, UUID> {
    Optional<OtpChallenge> findFirstByContractIdAndUserIdOrderByCreatedAtDesc(UUID contractId, UUID userId);
}
