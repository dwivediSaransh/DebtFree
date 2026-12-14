# Phone-first self-hosted identity — web and mobile flow v5

## Trust model
- Host A publicly exposes `https://app.<approved-domain>/` via IIS, which serves Angular, ASP.NET Core API at `/api/graphql` and REST auth at `/api/auth/*`, and self-hosted OpenIddict authorize/token endpoints. Host B is private SQL Server only; no public SQL or RDP.
- User entity is ASP.NET Core Identity User with opaque immutable ID and protected verified phone; OTP is a short-lived factor, never a user identifier or password stored in plaintext.
- Self-hosted OpenIddict selected for mobile OIDC. Server-side signing keys must be persistent under approved Windows certificate store/key custody; never development ephemeral keys in production.

## Angular browser (same origin)
```text
Angular (+91 phone, consent) -> POST /api/auth/otp/start (generic challengeId/retryAfter)
    -> server validates phone, rate, CSRF, challenge -> queue approved SMS delivery
Angular (6-digit code) -> POST /api/auth/otp/verify (challengeId, otp, CSRF)
    -> atomic verify/consume -> ASP.NET Core Identity verified phone user
    -> secure HttpOnly Secure SameSite cookie + server-side session
Angular -> GET /api/auth/session -> minimal profile; POST /api/auth/logout with CSRF
Angular -> POST /api/graphql with cookie + CSRF. Browser JS never sees bearer/refresh token.
```
Use HMAC-blinded phone selector with encryption for recoverable contact. Never expose account-existence in response/timing. Use bounded attempts/resend and generic failure. No OTP in logs or SMS provider callback telemetry. SameSite policy must be reviewed with all browser sign-in redirects.

## React Native Android/iOS
```text
Installed app -> system browser OIDC /connect/authorize (state, nonce, code_challenge S256)
    -> hosted OTP page -> approved vendor SMS -> atomic verified phone -> user session
    -> authorization server returns short-lived code to allowlisted Android/iOS app callback
    -> app validates state/nonce and exchanges code with PKCE verifier via HTTPS
    -> access token held in memory, rotating refresh token in OS Keychain/Keystore
    -> logout revokes token family; expired/reused refresh rejects and clears session
```
Avoid embedded webviews, direct OTP grant, OTP autofill permission claims and browser localStorage tokens. Android App Link/iOS Universal Link/custom URI owner binding and OIDC native redirect verification must be tested on physical devices. No direct SQL or SMS inbox access.

## OTP state machine and agreed defaults requiring security signoff
`Created -> Queued -> Sent -> Verified/Consumed` or `Expired/RateLimited/Revoked`. Proposed initial OTP challenge TTL: 5 minutes; 6 digits, CSPRNG, max 5 verification attempts; resend cooldown 30 seconds and configurable risk backoff. **Threshold values remain reviewable security config, not unconditional policy or evidence.** Atomic transaction and rowversion prevents double consumption. Redact phone/OTP from logs, errors and support tools.

## Accounts and recovery
- New verified phone yields new account; existing verified phone maps to existing account only after risk-based controls, unique constraints and proof of ownership.
- A recycled phone number can create account-takeover risk: require delayed/risk-based re-verification or support verification in flagged cases; previously verified secondary email may assist recovery but cannot be invented or trusted unverified. Never grant access solely from raw phone string.
- No irreversible `change phone` without reauthentication, verified new number, audit and revocation.

## Contracts and negative tests
- API reference: `packages/contracts/auth-otp.openapi.yaml` (planned by DF-0469).
- Reject invalid country code, wrong OTP, expired/replayed token, concurrent verify, wrong purpose, brute force, forged CSRF, redirect substitution, missing PKCE, unregistered mobile client, SMS vendor outage, signing key loss and user B trying to access A's debt.
- Delivery receipt and SMS expense are not proof of verified sign-in; provider absence blocks live auth only, not synthetic local development.
