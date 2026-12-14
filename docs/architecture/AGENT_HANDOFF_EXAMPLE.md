# Worked agent handoff — DF-0297 Avalanche ranking algorithm

This is a concrete illustration of how to use the story package, not implemented application code. The approved Domain specification and `agent-packages/planning/df-0297.md` take precedence.

## 1. Verify source of truth and preconditions

```bash
git rev-parse --show-toplevel
git branch --show-current
git rev-parse HEAD
git status --short
```

Confirm all required story dependencies have a passing, reviewed evidence receipt and Gate G2 is approved. Read `docs/architecture/PROJECT_STRUCTURE.md`, `FINANCE_INVARIANTS.md`, and the debt planning schema. Do not start if any source/version conflicts with the actual codebase.

## 2. Inputs and fixture

Use synthetic INR values, not personal finance records:

| Debt | Principal remaining | Nominal APR | Minimum due | State |
|---|---:|---:|---:|---|
| Credit card | ₹70,000 | 36% | ₹3,000 | Active |
| Personal loan | ₹1,20,000 | 16% | ₹4,000 | Active |
| Interest-free family loan | ₹20,000 | 0% confirmed | ₹1,000 | Active |

Assume an extra **₹2,000/month** exists **after** essentials, every required minimum, and the user's protected emergency buffer. This is an illustration, not a recommendation to a real user.

## 3. Algorithm sketch

```csharp
// Design sketch, not production implementation.
PayoffResult BuildAvalanche(PayoffPlanInput input)
{
    ValidateCurrentUserOwnsAllDebts(input);
    ValidateBalancesAndRatesAndFees(input);
    var dueMinimum = input.Debts.Sum(d => d.RequiredMinimum);
    if (input.SafeAvailableForDebt < dueMinimum)
        return PayoffResult.ShortfallWithHelpResources();

    var extra = Math.Max(0m, input.SafeAvailableForDebt
                              - dueMinimum
                              - input.OptionalBufferContribution);
    var eligible = input.Debts
        .Where(d => d.HasKnownCost && d.IsEligibleForExtraPayment)
        .OrderByDescending(d => d.EffectiveAnnualizedCost)
        .ToList();

    return SimulateOnly(input.Debts, eligible, dueMinimum, extra);
}
```

Do not blindly use APR to compare a gold collateral maturity or a loan with significant foreclosure penalties. Unknown interest is *not* 0%. A projection does not debit an actual bank account.

## 4. Deterministic acceptance

1. **Positive:** Given inputs above and no special contractual constraints, credit card receives eligible extra after all minimums.
2. **Negative:** If safe available money is below required minimums, return shortfall mode rather than unsafe extra repayment.
3. **Unknown rate:** An APR-null debt cannot be asserted to be cheapest or most expensive; warn and permit manual priority.
4. **Property:** Sum of projected payments must not exceed safe available budget; no debt principal becomes negative.
5. **Ownership:** Input IDs from a second user are rejected and never leaked through error details.

## 5. Evidence and rollback

Run the targeted package's `dotnet test` and solution build **only after tests and solution exist**. Capture actual outputs in `docs/evidence/DF-0297/verification.md`; identify all changed files, git SHA, review decision and rollback approach. A passed manifest validator is not a passed finance-engine test.
