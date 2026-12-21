# Junior / small-context agent handoff — do not improvise

1. Receive exactly one Story ID, its markdown path, allowed branch and approved gate reference.
2. Run `git rev-parse HEAD`, `git status --short`, `ls` and read manifest/ADR; report local version and dirty files. Do not inspect GitHub and claim it includes unpushed local changes.
3. Fetch dependency receipts and confirm they are actually Done. If not, STOP and report blocker, without writing files.
4. Read intended source; if absent and scaffolding prerequisite approved, create only the planned file. If actual repo differs, ask lead to map path.
5. Translate the package pseudocode into idiomatic approved language (.NET C# / Angular TS / React Native TSX); write a focused test first for financial/security code.
6. Make a minimal patch, run its prescribed command; capture stdout/stderr, exit, SHA, changed paths, test fixture(s), screenshot only for UI work. Never claim a test passed if tool unavailable.
7. Check security/privacy/financial assumptions, review artifacts, and record receipt at `docs/evidence/<Story ID>/verification.md`.
8. Report Completed for review (NOT automatically Done); do not push, merge, deploy, or self-approve a legal gate.

## Mandatory completion receipt

```markdown
# DF-xxxx — Implementation evidence
Date (UTC):
Actual branch:
Commit:
Pre-work tree status:
Files touched:
Tests/fixtures added:
Command:
Exit code:
Relevant test summary:
Negative/auth check:
Review observations:
Risk and known gaps:
Rollback:
Reviewer:
```

## Abandon / split conditions
If an agent must change >3 unrelated modules, add an unreviewed dependency, invent bank integration or financial policy, or exceed ~60 min of focused work, leave a minimal findings note and propose child tickets. Never force a green build through skipped tests or mock success in production.
