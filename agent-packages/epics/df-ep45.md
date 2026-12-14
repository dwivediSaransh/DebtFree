# DF-EP45 — Maharashtra pilot segmentation and operational readiness

Status: To Do; Type: Epic; Phase: Discovery to Pilot.

## Owner and entry conditions
Product lead + technical/security lead; approvals are human decisions. All prerequisites and source contracts must be signed.

## Child stories in required sequence
- DF-0489
- DF-0490
- DF-0491
- DF-0492
- DF-0493
- DF-0494
- DF-0495
- DF-0496
- DF-0497
- DF-0498
- DF-0499
- DF-0500

## Acceptance / verification
1. Every child has a completed focused test and signed evidence receipt.
2. External gates (server inventory, DR, SMS compliance) remain blocked until reviewed.
3. Negative/security test reports are linked.
4. `python scripts/validate_delivery.py` checks only package consistency, not runtime behavior.

## Known gaps
The actual repo, licensing, SMS contract, domain, certificate and recovery objectives have not been confirmed.

## Scope and exclusions
The epic aggregates independent stories; no implementation is complete until each story has a real positive, negative and access-control test receipt, review and rollback. No access to bank APIs, no direct SQL from mobile, no user financial data included in planning fixtures.
