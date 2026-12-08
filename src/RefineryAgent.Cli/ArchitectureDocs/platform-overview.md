# Platform architecture overview

## Principles
- Services own their data; no shared databases.
- Synchronous calls via the API Gateway (REST, JSON). Asynchronous work via the event bus (Azure Service Bus).
- All personal data (PII) is encrypted at rest and never written to logs.
- Every user-facing action that changes security settings is written to the audit log.

## Core services
- Identity Service: user accounts, login, tokens, password policy. See DOC:identity-service
- Notification Service: email, SMS, push. See DOC:notification-service
- Audit Service: append-only audit trail and admin reporting. See DOC:audit-logging
- Payments Service: checkout and refunds. See DOC:payments-service

## Non-functional defaults
- p95 latency for user-facing APIs: under 300 ms.
- Availability target: 99.9% per service.