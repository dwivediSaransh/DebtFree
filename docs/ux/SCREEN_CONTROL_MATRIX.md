# Web and Mobile screen/control requirements matrix

| Screen | Primary controls and fields | Primary service/contract | Empty/loading/error | Critical validation |
|---|---|---|---|---|
| Welcome | language switch; sign in; explore; privacy summary | session | guest-safe | No forced bank connection |
| Create profile | optional locale; monthly income; pay frequency; skip | profile mutation | partial input | Essential inputs optional |
| Add debt | debt type picker; lender; balance INR; as-of date; optional interest; due | `createManualDebt` | save draft | Type-specific fields; amount positive |
| Add credit card | total outstanding; statement due; minimum due; due date; APR optional | debt mutation | unknown APR explicitly | minimum <= statement due |
| Add gold loan | principal; maturity; paid interest; renewal terms; pledge notes | debt mutation | absent fee notes | bullet schedule not EMI |
| Debt list/detail | search; filter; sort; status; edit; archive; balance source | `myDebts`/`debt` | no loans CTA | cross-user IDOR and stale badge |
| Add cash account | type; nickname; opening balance; as-of date | `myAccounts` | manual-only | no external account password |
| Transactions | date search; type; category; merchant; edit; transfer link | `transactions` | no history | card repayments not expenses |
| CSV import | file; date/debit/credit column mapper; sample preview; duplicates; commit | `/api/imports` + GraphQL commit | manual fallback | nothing posted before confirmation |
| Home | total debt; monthly due; cashflow; source age; add debt | `dashboard` | no-value CTA | source date and coverage |
| Budget | month selector; essential categories; limit; save; warning | budget mutation | unknown income | never allocate essentials to payoff |
| Payoff planner | avalanche/snowball/hybrid; extra amount; safety buffer; date; disclosures | `payoffScenarios` | insufficient data warning | user can override emergency |
| Calendar | month/week; due cards; mark as user-reported; reminder settings | `dueCalendar` | no upcoming payments | report != bank confirmation |
| Goals/wellness | goal amount; pause; reminders; hardship support; override | goals/behaviour APIs | no judgment | avoid shame and coercion |
| Reports | export CSV/PDF; date; report preview; source confidence | reports REST/GraphQL | missing fields flag | signed download and injection safety |
| Household | invite; pick exact facilities; accept/revoke; shared summary | household API | no family access | explicit grant only |
| Settings/privacy | language; consent per purpose; revoke; export; deletion status; support | privacy APIs | pending states | separate disclosures/approvals |

Controls must have documented placement for 360, 768 and 1440px web widths plus Android/iOS safe areas; each screen spec in `docs/ux/screens/` owns focused wireframe, fields, validation, loading, offline, empty and error states. No design is approved solely because the table exists.
