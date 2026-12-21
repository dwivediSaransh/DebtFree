# ADR-007 — Self-hosted phone-first identity, IIS same-origin and native OIDC

**Architecture decision:** owner-approved 2026-11-02; **security review and runtime verification:** pending. This ADR binds DF-0099, DF-0118..0125, DF-0160..0161, DF-0169..0170 and DF-0465..0488.

## Context and decision
The India-first product serves web Angular users and installed React Native Android/iOS clients without a managed Azure identity provider. Authentication begins with verified Indian mobile number. Chosen reference stack is ASP.NET Core Identity storing UserId and verified contact on SQL Server, with self-hosted **OpenIddict** for OAuth2/OIDC native mobile authorization. Pick compatible maintained versions at dependency-lock story; the name is an architecture selection, not proof of version compliance or runtime deployment.

Browser access is served under one origin `https://app.<approved-domain>`: Angular routes under `/`, GraphQL at `/api/graphql`, REST under `/api/auth/` and `/api/uploads/`. A secure `HttpOnly`, `Secure`, reviewed `SameSite` cookie and CSRF token protect state-changing requests. Do not persist access or refresh bearer tokens in browser storage.

Native mobile runs authorization-code + PKCE S256 through the device system browser and registered redirect. OTP is entered into a server-hosted login screen within that flow; it **must not** be converted into an unrestricted custom OAuth password/OTP grant. Mobile client stores only the minimum refresh credential in OS Keychain/Keystore; short-lived access token stays in memory. Rotate/revoke token families. Do not use embedded WebViews for OAuth.

## User / account lifecycle
1. Normalize/validate +91 phone and approve privacy notice.
2. Issue random single-use OTP challenge; persist only protected selector and code digest, short expiry, attempt and resend bounds.
3. SMS adapter sends under verified legal/vendor route; generic errors mask existence of account.
4. Verify atomically; only verified claim may find-or-provision immutable internal UserId.
5. Issue web session cookie or native OIDC authorization code; never send OTP to logs, analytics or cleartext SQL.
6. Allow revoke/logout, secure phone change and carefully reviewed lost-SIM/recycled-number recovery; no existing account access solely because SIM ownership has changed.

## Security properties and tests
Use SQL transaction + rowversion for one-time verification and idempotent provisioning. Limit attempt, per HMAC phone selector, IP/device and purpose with bounded blocks. CSRF/Origin checks for browser mutations; state/nonce/code_challenge validation and strict redirect URI for native. Test concurrent replay, enumeration, brute force, insecure callback, invalid issuer, key rotation, session expiry and stolen refresh. Redact phone, message body, OTP, and financial details in logs.

## Constraints and unapproved prerequisites
- Actual Windows hostname, TLS certificate/renewal path, IIS application-pool identities, key custody and signing certificates: NOT YET PROVIDED.
- India transactional SMS provider, contract, required telecom/DLT template approvals, secrets, unit price and failover: OPEN. Fake sender is for local tests ONLY.
- Legal retention and SIM-reassignment recovery SOP: requires counsel/security sign-off.
- The v5 planning documents and story packages **do not** implement, deploy or test an authorization server.

## Consequences and alternatives
This approach limits third-party managed-IdP dependency but increases operational burden: signing key custody, account recovery, SMS abuse, regulator/policy review, certificate expiry, incident response and 24x7 operational readiness. Managed identity and password/email-first login were not chosen. Any proposal to reverse the decision must be approved and update all cross-platform contracts and tests.
