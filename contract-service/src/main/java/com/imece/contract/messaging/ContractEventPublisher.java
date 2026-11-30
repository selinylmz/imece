package com.imece.contract.messaging;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.imece.contract.config.ImeceProperties;
import com.imece.contract.config.RabbitConfig;
import com.imece.contract.messaging.IntegrationEvents.ContractSigned;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.amqp.core.MessageBuilder;
import org.springframework.amqp.core.MessageDeliveryMode;
import org.springframework.amqp.rabbit.core.RabbitTemplate;
import org.springframework.stereotype.Component;
import org.springframework.transaction.event.TransactionPhase;
import org.springframework.transaction.event.TransactionalEventListener;

/**
 * İmza veritabanına commit edildikten SONRA olayı yayınlar; böylece geri alınan bir imza için olay gitmez.
 * Not: Commit ile yayın arasında servis çökerse olay kaybolabilir. Üretimde .NET tarafındaki gibi
 * transactional outbox kullanılmalıdır (README'de "bilinen sınırlar").
 */
@Component
public class ContractEventPublisher {

    private static final Logger log = LoggerFactory.getLogger(ContractEventPublisher.class);

    private final RabbitTemplate rabbit;
    private final ObjectMapper objectMapper;
    private final ImeceProperties props;

    public ContractEventPublisher(RabbitTemplate rabbit, ObjectMapper objectMapper, ImeceProperties props) {
        this.rabbit = rabbit;
        this.objectMapper = objectMapper;
        this.props = props;
    }

    @TransactionalEventListener(phase = TransactionPhase.AFTER_COMMIT)
    public void on(ContractSigned event) throws JsonProcessingException {
        var message = MessageBuilder.withBody(objectMapper.writeValueAsBytes(event))
                .setContentType("application/json")
                .setDeliveryMode(MessageDeliveryMode.PERSISTENT)
                .setMessageId(event.contractId().toString())
                .setType(RabbitConfig.CONTRACT_SIGNED)
                .build();
        rabbit.send(props.messaging().exchange(), RabbitConfig.CONTRACT_SIGNED, message);
        log.info("contract.signed yayınlandı: sözleşme {} atama {}", event.contractId(), event.assignmentId());
    }
}
