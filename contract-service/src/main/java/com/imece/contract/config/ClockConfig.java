package com.imece.contract.config;

import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

import java.time.Clock;

@Configuration
public class ClockConfig {

    /** Testlerde sabit saat verilebilsin diye zaman bir bean üzerinden okunur. */
    @Bean
    Clock clock() {
        return Clock.systemUTC();
    }
}
