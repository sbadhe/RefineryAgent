# Notification Service

## Responsibilities
Sends email, SMS and push messages on behalf of other services. Other services never call email providers directly.

## How to send
Publish an event to the event bus; the Notification Service subscribes, renders the template and sends.
Templates live in the Notification Service repository, one per message type.

## Email delivery
- Provider: SendGrid (primary), with automatic failover to a secondary provider.
- Transactional emails: 95% delivered to the provider within 10 seconds of the event.
- Retries: 3 attempts with exponential backoff; failures go to a dead-letter queue and raise an alert.