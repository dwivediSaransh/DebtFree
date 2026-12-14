# Debt Free financial rules — non-negotiable invariants

## Money and balances
- Persist INR using `decimal(19,4)` or a reviewed integer-paise representation; never binary float for sums, interest, APR or money. Define rounding (half-up/banker's) by signed ADR; do not choose per developer.
- Every amount has a currency, effective date, source, observed/estimated/manual status, source revision and last-updated timestamp. Unknown is `null`, **not** 0.
- Sum current **active liabilities** by unique facility ID at a common report cutoff. Do not sum past statements into balances twice. A partial household financial picture is not total net worth.
- Maintain raw source evidence reference and user correction history; prevent replay with idempotency key + uniqueness constraints.

## Expenditure recognition and transfer de-duplication
- A purchase on a credit card is an expense at the time of purchase. Paying the card from a savings account **reduces cash and card debt**, but is a **transfer/debt service**, not a second shopping expense.
- Transfer between two owned bank accounts is not income or expense. Refund decreases net expense, not creates salary income. A loan disbursal increases cash and debt; it is not earned income.
- Detect candidate duplicate rows but do not discard ambiguous same-date/same-amount transactions without review.

## Payment truth
- `Expected -> Due -> UserReported` does **not** establish externally verified payment. Use `ObservedPaid` only where provider/statement evidence actually exists. Sending push notifications changes no debt balance.
- Loan balance may increase via interest or fees despite a repayment. 'Debt reduced' must account for new borrowing and source freshness.
- A plan is a **scenario**, not an automated transaction or lender instruction.

## Amortization example
For fixed reducing-balance loan with principal P=₹100,000, nominal annual rate 12%, monthly rate r=0.01, n=12:
`EMI = P * r * (1+r)^n / ((1+r)^n - 1) ≈ ₹8,884.88` (illustrative, depends on provider rounding and fee convention). At 0% rate, `EMI=P/n`. Each period `interest=opening_balance*r`, `principal_payment=min(EMI-interest, opening_balance)`, `closing=opening-principal_payment`. Final period adjusts residual to zero. Test a rounded schedule and never permit negative closing principal.

## Credit cards
- A card's total outstanding, billed statement amount and minimum due are distinct fields. Grace periods and revolving interest practices vary by issuer. Without issuer terms and payment timing, show an estimated *range* and disclose assumptions.
- A minimum-payment projection can fail to converge when fees and interest exceed payments. Return `CannotProject` with plain language, not infinity or a fabricated debt-free date.
- A card repayment is not automatically a 'bank-observed paid' event. User can report a payment separately.

## Floating, gold and informal debts
- Floating rate schedule requires rate reset assumptions; future rates are unknown.
- Gold loan bullet principal/maturity and rollover fees differ from monthly EMI. Surface collateral/auction risks factually, not through fear or coercion.
- Informal family borrowing may have unknown rates/flexible schedules. Do not force fictional EMI, bank code or bureau status.

## Healthy repayment rules
- Essential living expenses, existing minimum dues and a user-chosen emergency cash buffer come before extra debt payment suggestions.
- Avalanche prioritizes highest effective rate **among eligible, known-cost debts**; snowball prioritizes smallest eligible balance. Both require debt-specific penalties and maturity warnings.
- 'No new avoidable debt' is an **opt-in reflection tool** with an emergency override, not a block on borrowing. Avoid firm claims that one loan at a time is universal advice.

## Financial advice and behavioural safety
- Do not shame, publish borrower rankings or classify inability to pay as impulsivity.
- Opt-in notifications, quiet hours, suppression of sensitive lockscreen details, consent withdrawal, and hardship exception flows are mandatory.
- Financial models are deterministic and explainable at launch; any AI or personalization is a separate future safety gate.
