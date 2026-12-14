# DF-EP44 — Phone-First Self-Hosted Identity and Recovery

**Owner:** Security Architect + Backend Lead. **State:** Planning / To Do. **Principal decisions:** F09 self-host Identity; F10 phone-first; F21 same origin. **External gate:** approved India SMS provider/DLT and signing-key custody.

Deliverable sequence: DF-0465/0466 legal+ADR -> 0469 contract -> 0467/0468 SQL schema -> 0470..0478 normalized phone/OTP store/verify/sessions -> 0479 web + 0480/0481 mobile OIDC -> 0482/0483 recovery and phone change -> 0484/0485 abuse monitoring/tests -> 0486 staging cross-client test -> 0487 support/privacy signoff -> 0488 production Go/No-Go. The dependency graph (not this prose sequence) is authoritative.

**Exit conditions:** no raw OTP in logs, no account enumeration, secure cookie + CSRF, native PKCE, vendor readiness, tested revocation and account takeover protections. A copied code skeleton, mocked SMS or planning validator cannot constitute deployment approval. Follow ADR-007.
