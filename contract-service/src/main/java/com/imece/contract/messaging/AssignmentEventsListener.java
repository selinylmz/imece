package com.imece.contract.messaging;

import com.fasterxml.jackson.databind.ObjectMapper;
import com.imece.contract.messaging.IntegrationEvents.QuantityAssigned;
import com.imece.contract.service.ContractService;
import org.springframework.amqp.core.Message;
import org.springframework.amqp.rabbit.annotation.RabbitListener;
import org.springframework.stereotype.Component;

import java.io.IOException;

/** .NET API'nin outbox üzerinden yayınladığı "adet atandı" olayını dinler ve sözleşme taslağını üretir. */
@Component
public class AssignmentEventsListener {

    private final ContractService contractService;
    private final ObjectMapper objectMapper;

    public AssignmentEventsListener(ContractService contractService, ObjectMapper objectMapper) {
        this.contractService = contractService;
        this.objectMapper = objectMapper;
    }

    @RabbitListener(queues = "${imece.messaging.quantity-assigned-queue}")
    public void onQuantityAssigned(Message message) throws IOException {
        var event = objectMapper.readValue(message.getBody(), QuantityAssigned.class);
        contractService.createFromAssignment(event);
    }
}
