package com.imece.contract.config;

import org.springframework.boot.context.properties.ConfigurationProperties;

import java.util.List;

@ConfigurationProperties(prefix = "imece")
public record ImeceProperties(Jwt jwt, Messaging messaging, Otp otp, Cors cors) {

    public record Jwt(String secret, String issuer) {}

    public record Messaging(String exchange, String quantityAssignedQueue) {}

    public record Otp(int ttlSeconds, int maxAttempts, boolean exposeInResponse) {}

    public record Cors(List<String> origins) {}
}
