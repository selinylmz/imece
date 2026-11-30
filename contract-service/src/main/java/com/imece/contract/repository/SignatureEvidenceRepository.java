package com.imece.contract.repository;

import com.imece.contract.domain.SignatureEvidence;
import org.springframework.data.jpa.repository.JpaRepository;

import java.util.List;
import java.util.UUID;

public interface SignatureEvidenceRepository extends JpaRepository<SignatureEvidence, UUID> {
    List<SignatureEvidence> findByContractIdOrderBySignedAt(UUID contractId);
}
