package com.imece.contract.repository;

import com.imece.contract.domain.Contract;
import org.springframework.data.jpa.repository.JpaRepository;

import java.util.Optional;
import java.util.UUID;

public interface ContractRepository extends JpaRepository<Contract, UUID> {
    Optional<Contract> findByAssignmentId(UUID assignmentId);
}
