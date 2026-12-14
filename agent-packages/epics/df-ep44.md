# DF-EP44 — Phone-first self-hosted identity and recovery

Status: To Do; Type: Epic; Phase: Foundation.

## Owner and entry conditions
Product lead + technical/security lead; approvals are human decisions. All prerequisites and source contracts must be signed.

## Child stories in required sequence
- DF-0465
- DF-0466
- DF-0467
- DF-0468
- DF-0469
- DF-0470
- DF-0471
- DF-0472
- DF-0473
- DF-0474
- DF-0475
- DF-0476
- DF-0477
- DF-0478
- DF-0479
- DF-0480
- DF-0481
- DF-0482
- DF-0483
- DF-0484
- DF-0485
- DF-0486
- DF-0487
- DF-0488

## Acceptance / verification
1. Every child has a completed focused test and signed evidence receipt.
2. External gates (server inventory, DR, SMS compliance) remain blocked until reviewed.
3. Negative/security test reports are linked.
4. `python scripts/validate_delivery.py` checks only package consistency, not runtime behavior.

## Known gaps
The actual repo, licensing, SMS contract, domain, certificate and recovery objectives have not been confirmed.

## Scope and exclusions
The epic aggregates independent stories; no implementation is complete until each story has a real positive, negative and access-control test receipt, review and rollback. No access to bank APIs, no direct SQL from mobile, no user financial data included in planning fixtures.
