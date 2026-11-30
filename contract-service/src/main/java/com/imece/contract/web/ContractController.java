package com.imece.contract.web;

import com.imece.contract.domain.SignatureEvidence;
import com.imece.contract.service.ContractService;
import com.imece.contract.service.ContractService.ContractView;
import com.imece.contract.service.ContractService.OtpIssued;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.validation.Valid;
import jakarta.validation.constraints.Pattern;
import org.springframework.security.core.annotation.AuthenticationPrincipal;
import org.springframework.security.oauth2.jwt.Jwt;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

import java.time.Instant;
import java.util.List;
import java.util.UUID;

@RestController
@RequestMapping("/api/contracts")
public class ContractController {

    private final ContractService service;

    public ContractController(ContractService service) {
        this.service = service;
    }

    public record SignRequest(@Pattern(regexp = "\\d{6}", message = "Kod 6 haneli olmalı") String code) {
    }

    public record EvidenceResponse(UUID id, String party, Instant signedAt, String ipAddress, String userAgent,
                                   String contentHash, String templateVersion) {
        static EvidenceResponse of(SignatureEvidence e) {
            return new EvidenceResponse(e.getId(), e.getParty().name(), e.getSignedAt(), e.getIpAddress(),
                    e.getUserAgent(), e.getContentHash(), e.getTemplateVersion());
        }
    }

    @GetMapping("/by-assignment/{assignmentId}")
    public ContractView byAssignment(@PathVariable UUID assignmentId, @AuthenticationPrincipal Jwt jwt) {
        return service.getByAssignment(assignmentId, userId(jwt));
    }

    @PostMapping("/{id}/otp")
    public OtpIssued requestOtp(@PathVariable UUID id, @AuthenticationPrincipal Jwt jwt) {
        return service.requestOtp(id, userId(jwt));
    }

    @PostMapping("/{id}/sign")
    public ContractView sign(@PathVariable UUID id, @Valid @RequestBody SignRequest body,
                             @AuthenticationPrincipal Jwt jwt, HttpServletRequest request) {
        return service.sign(id, userId(jwt), body.code(), clientIp(request), request.getHeader("User-Agent"));
    }

    @GetMapping("/{id}/evidence")
    public List<EvidenceResponse> evidence(@PathVariable UUID id, @AuthenticationPrincipal Jwt jwt) {
        return service.evidence(id, userId(jwt)).stream().map(EvidenceResponse::of).toList();
    }

    private static UUID userId(Jwt jwt) {
        return UUID.fromString(jwt.getSubject());
    }

    /** Ters proxy (nginx) arkasında gerçek istemci IP'si X-Forwarded-For başlığındadır. */
    private static String clientIp(HttpServletRequest request) {
        var forwarded = request.getHeader("X-Forwarded-For");
        return forwarded != null && !forwarded.isBlank() ? forwarded.split(",")[0].trim() : request.getRemoteAddr();
    }
}
