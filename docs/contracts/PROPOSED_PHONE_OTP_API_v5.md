# Proposed phone OTP REST contract v5 — planning specification, not implemented

**Base URL:** `https://app.<approved-domain>/api/auth` through IIS same origin. All browsers use HTTPS cookies + CSRF for state-changing requests. OpenAPI published runtime contract will be authored by DF-0469 and is subject to security review.

## POST /otp/start
Request: `{ "phone": "+919876543210", "purpose": "signin", "locale": "hi-IN", "requestId": "uuid" }`.
Generic successful response: `{ "challengeId": "opaque-guid", "retryAfterSeconds": 30, "expiresInSeconds": 300 }`.
If known/unknown phone state needs hidden, response shape/timing remain equivalent. Do not return raw OTP or account existence. `429` includes a bounded retry signal, without leaking whether account exists. Purpose values validated against approved enum; phone format is India pilot-specific.

## POST /otp/verify
Request: `{ "challengeId": "opaque-guid", "code": "123456" }`. `code` is handled only in transient server request, hashed/verified and never logged. Success sets server session cookie for web or marks hosted browser OTP session ready for native OpenIddict authorize. The native application **does not** call this endpoint to obtain a token. Response does not contain a long-lived bearer token. Invalid/expired/replayed challenge returns a generic failure schema with correlation ID only.

## POST /otp/resend
Request: `{ "challengeId": "opaque-guid" }`. Applies resend cooldown and total challenge quota; uses the approved vendor adapter. Test fake vendor is forbidden in production.

## GET /session / POST /logout
`GET /session` returns safe `{ "authenticated": true, "displayName": null, "preferredLocale": "hi-IN" }` without full phone/balances. `POST /logout` requires CSRF and revokes server cookie and/or session family. Native clients use OpenIddict code and token endpoints via system browser / PKCE S256.

## Error and security contract
`VALIDATION_ERROR`, `CHALLENGE_UNAVAILABLE`, `AUTH_RETRY_LATER`, `NOT_AUTHENTICATED`, and `FORBIDDEN` are proposed stable machine codes. Always test CSRF, account enumeration, HMAC phone privacy, provider outage, replay and concurrent verification. All sample phone numbers here are synthetic placeholders and no SMS is sent by these docs.
