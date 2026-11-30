package com.imece.contract.config;

import org.springframework.amqp.core.BindingBuilder;
import org.springframework.amqp.core.Declarables;
import org.springframework.amqp.core.Queue;
import org.springframework.amqp.core.QueueBuilder;
import org.springframework.amqp.core.TopicExchange;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

@Configuration
public class RabbitConfig {

    public static final String QUANTITY_ASSIGNED = "assignment.quantity-assigned";
    public static final String CONTRACT_SIGNED = "contract.signed";

    @Bean
    Declarables topology(ImeceProperties props) {
        var exchange = new TopicExchange(props.messaging().exchange(), true, false);
        Queue queue = QueueBuilder.durable(props.messaging().quantityAssignedQueue()).build();
        return new Declarables(exchange, queue, BindingBuilder.bind(queue).to(exchange).with(QUANTITY_ASSIGNED));
    }
}
