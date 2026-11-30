package com.imece.contract.service;

import com.imece.contract.messaging.IntegrationEvents.QuantityAssigned;
import org.junit.jupiter.api.Test;

import java.math.BigDecimal;
import java.time.Instant;
import java.time.LocalDate;
import java.util.UUID;

import static org.assertj.core.api.Assertions.assertThat;

class ContractTemplateRendererTest {

    @Test
    void renders_all_commercial_terms_into_contract() {
        var event = new QuantityAssigned(UUID.randomUUID(), UUID.randomUUID(), "Örgü bebek patiği",
                "Kusur oranı en fazla %3", "Firm", UUID.randomUUID(), "Demir Tekstil", "1234567890",
                UUID.randomUUID(), "Ayşe Kaya", 200, new BigDecimal("18.00"), new BigDecimal("3600.00"),
                LocalDate.of(2026, 12, 31), 5, Instant.now());

        var text = new ContractTemplateRenderer().render(event);

        assertThat(text)
                .contains("Türk Borçlar Kanunu madde 470")
                .contains("Demir Tekstil", "1234567890", "Ayşe Kaya")
                .contains("Örgü bebek patiği", "200")
                .contains("31.12.2026")
                .contains("5 gün")
                .contains("Kusur oranı en fazla %3")
                .contains("İŞ SAHİBİ")
                .contains(ContractTemplateRenderer.TEMPLATE_VERSION);
    }
}
