# Identity Service

## Responsibilities
User accounts, login, session and access tokens, password policy, account lockout.

## Tokens
- Access tokens: JWT, 15 minutes lifetime.
- One-time tokens (email verification, password reset): random 32 bytes, stored only as a SHA-256 hash,
  single use, configurable lifetime (default 30 minutes).

## Password policy
- Minimum 12 characters, checked against a breached-password list.
- Passwords hashed with Argon2id.
- After 5 failed logins in 15 minutes the account is locked for 15 minutes.

## Events published
- identity.password-reset-requested (userId, email, resetLink, expiresAt)
- identity.password-changed (userId, changedAt, source)

## Rules
- Never reveal whether an email address is registered (prevents account enumeration).
- Rate limit: max 5 password reset requests per email per hour.