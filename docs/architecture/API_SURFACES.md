# Draft GraphQL/REST boundaries — owner approval required

The API contracts are proposed. GraphQL is used for domain queries and mutations; REST only where HTTP semantics make sense. **Authenticated resource-scoped authorization must be in every resolver**, including nested collections and reports.

## GraphQL query surfaces

```graphql
type Query {
  myDebts(filter: DebtFilter, first: Int, after: String): DebtConnection!
  debt(id: ID!): DebtFacility
  myAccounts(first: Int): AccountConnection!
  transactions(filter: TransactionFilter!): TransactionConnection!
  dashboard(asOf: Date): FinancialDashboard!
  payoffScenarios(input: PayoffInput!): [PayoffScenario!]!
  dueCalendar(from: Date!, to: Date!): [PaymentObligation!]!
  consentStatus: [ConsentPurpose!]!
}

type Mutation {
  createManualDebt(input: ManualDebtInput!, idempotencyKey: UUID!): DebtFacility!
  updateDebt(input: UpdateDebtInput!, expectedVersion: Long!): DebtFacility!
  adjustBalance(input: BalanceAdjustmentInput!): BalanceSnapshot!
  createManualTransaction(input: ManualTransactionInput!, idempotencyKey: UUID!): Transaction!
  commitStatementImport(batchId: ID!, expectedVersion: Long!): ImportReceipt!
  saveBudget(input: BudgetInput!): Budget!
  savePlan(input: PayoffInput!): SavedPayoffPlan!
  setConsent(purpose: ConsentPurposeId!, granted: Boolean!, noticeVersion: String!): ConsentResult!
  requestExport: ExportRequest!
  requestAccountDeletion(confirmation: String!): DeletionRequest!
}
```

### Manual debt sample (JSON-like, not a production schema)

```json
{
  "debtType": "CREDIT_CARD",
  "lenderNickname": "My primary card",
  "currency": "INR",
  "currentOutstanding": "68500.00",
  "balanceAsOf": "2026-10-01",
  "annualRatePercent": null,
  "statementAmountDue": "48000.00",
  "minimumDue": "2400.00",
  "paymentDueDate": "2026-10-25",
  "sourceType": "MANUAL"
}
```

Amounts are quoted decimal strings in JSON to avoid floating point issues; GraphQL money scalar may use this representation. Provider/source/consent fields are not trusted simply because a client submits them. Client cannot set `OBSERVED_BY_BANK`.

## REST operations

- `POST /api/imports` — authenticated multi-part upload, rate and byte limit, content-sniffed, returns **uncommitted staging batch**.
- `GET /api/imports/{id}/status` — owner-scoped parse status and safe error summary.
- `GET /api/reports/{id}/download` — owner-scoped short-lived sensitive file delivery with cache controls.
- `/auth/callback`, `/auth/session`, `/auth/logout` — identity provider/BFF-specific endpoints, configured only after ADR.
- `/health/live`, `/health/ready` — split live vs dependency checks.

## Error shape and provenance

Use error codes `VALIDATION`, `UNAUTHENTICATED`, `FORBIDDEN`, `NOT_FOUND`, `CONFLICT`, `SOURCE_UNAVAILABLE`, `INSUFFICIENT_DATA`, `RATE_LIMITED`, `INTERNAL`; never expose stack traces. Provide correlation IDs without raw PII. Calculated responses include `asOf`, `assumptions`, `confidence`, `sourceRevision`, `estimated` and `warnings`.

## Future integrations

AA is a consent-based regulated ecosystem; our product does not gain access merely by using an AA SDK. Direct FIU eligibility, contractual partnership, supported FIPs and financial information types must be verified. Credit bureaus require a separately reviewed licensed integration. UPI, third-party app scraping and autopay are NOT MVP endpoints.
