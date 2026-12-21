# API migration provenance

Source revision: [d653b26291bf99e8a332596e5a9ffd05d7f4b025](https://github.com/dwivediSaransh/Coefficiant/commit/d653b26291bf99e8a332596e5a9ffd05d7f4b025). Original standalone revision: [4d59f43](https://github.com/dwivediSaransh/DebtFree/commit/4d59f43cbbb5d08de2eb2cfa9fd4758fb1c2d7fe). The independent API branch shares this original API ancestor with planning PR #1; the planning package is intentionally excluded.

- 89 upstream solution/source/test paths projected at standalone root (38 source and 30 test paths were absent from old baseline; 3 existing API files had stale content).
- Original test assertions remain intact. Twelve test files use bundled copies of the pinned contract JSONs in output-local paths rather than monorepo/hardcoded drive paths. The test project copies all seven JSON contract files.
- Documentation copied to docs/api and upstream-only links point at the pinned commit. No environment credentials or automation state copied.
- [Story-status snapshot](UPSTREAM_BACKEND_STORIES.csv) records DF-BE-001–051; it is not a replacement live runner ledger.

## Cutover after standalone review and merge
1. Re-point reviewed backend assignment manifest, prompts, execution configuration and dependency scripts from Coefficiant services/debt-free to this repository and relative solution path.
2. Re-point web/mobile/shared contract verification consumers to the pinned standalone contract version; keep API endpoint and synthetic boundary unchanged.
3. Establish standalone CI as authoritative, with SDK pin and direct test project assertions; verify CI in an isolated clean checkout.
4. Update documentation, automation ledger and source ownership; verify cross-repo frontend/mobile contract tests, no external providers or databases.
5. Only then propose removing the old duplicate from Coefficiant in a separate reviewed PR. No destructive cutover in this migration.
