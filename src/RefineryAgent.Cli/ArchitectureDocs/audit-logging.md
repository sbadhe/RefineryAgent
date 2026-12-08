# Audit logging

## Responsibilities
Append-only audit trail of security-relevant actions, and reporting for administrators.

## What must be audited
- Logins, failed logins, lockouts.
- Password changes and password reset requests (who, when, from which IP; never the password or token).
- Permission changes.

## Admin access
Admins see audit events in the Admin Portal, filterable by user, action type and date.
Retention: 1 year, then archived.