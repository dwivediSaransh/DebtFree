#!/usr/bin/env python3
import csv
from pathlib import Path
R=Path(__file__).resolve().parents[1]
FEATURE_LINKS={
 'auth':('session restoration; sign-in and logout','/auth/session; /auth/logout','src/DebtFree.Api/Auth/SessionEndpoints.cs','identity + consent'),
 'onboarding':('financial profile and optional consent','profile mutation; setConsent','src/DebtFree.Api/GraphQL/Privacy/ConsentResolver.cs','Users + ConsentRecords'),
 'privacy':('revoke individual purpose; export; delete','consentStatus; setConsent; requestExport; requestAccountDeletion','src/DebtFree.Api/GraphQL/Privacy/ConsentResolver.cs','ConsentRecords + PrivacyRequests'),
 'debts':('list/add/edit/close debt by owner','myDebts; debt; createManualDebt; updateDebt','src/DebtFree.Api/GraphQL/Debts/DebtMutations.cs','DebtFacilities + BalanceSnapshots'),
 'accounts':('cash account balances and ownership','myAccounts; createCashAccount','src/DebtFree.Api/GraphQL/Accounts/AccountResolver.cs','CashAccounts + BalanceSnapshots'),
 'transactions':('filters and manual correction','transactions; createManualTransaction; correctCategory','src/DebtFree.Api/GraphQL/Transactions/TransactionResolver.cs','Transactions + CategoryOverrides'),
 'import':('upload stage preview review and commit','POST /api/imports; commitStatementImport','src/DebtFree.Api/Uploads/UploadEndpoint.cs','ImportBatches + ImportStagingRows'),
 'home':('debt total; due feed; source freshness','dashboard(asOf)','src/DebtFree.Api/GraphQL/Dashboard/DashboardResolver.cs','DebtFacilities + Snapshots + Obligations'),
 'cashflow':('income expense budgets and warnings','cashflow; saveBudget','src/DebtFree.Api/GraphQL/Cashflow/CashflowResolver.cs','Transactions + Budgets'),
 'planning':('avalanche; snowball; hybrid; assumptions','payoffScenarios; savePlan','src/DebtFree.Api/GraphQL/Planning/PlanResolver.cs','DebtFacilities + Plans'),
 'calendar':('date-bound dues and user-reported status','dueCalendar; markPaymentReported; reminderPreferences','src/DebtFree.Api/GraphQL/Calendar/CalendarResolver.cs','PaymentObligations + ReminderPreferences'),
 'goals':('create goal; opt-in pause; override','goals; manageGoal; feedbackNudge','src/DebtFree.Api/GraphQL/Goals/GoalResolver.cs','Goals + UserOverrides'),
 'reports':('request/list/download reports','reports; requestReport; GET /api/reports/{id}/download','src/DebtFree.Api/Reports/DownloadReportEndpoint.cs','ReportRequests + ExportBlobs'),
 'settings':('consent; locale; quiet hours; data rights','consentStatus; setConsent; notificationPreferences','src/DebtFree.Api/GraphQL/Privacy/ConsentResolver.cs','UserPreferences + ConsentRecords'),
 'household':('invite adult and grant selected facilities only','inviteMember; grantScope; revokeScope','src/DebtFree.Application/Households/GrantScope.cs','HouseholdGrants'),
 'support':('create issue and view own case','createSupportCase; supportCases','src/DebtFree.Api/GraphQL/Support/SupportResolver.cs','SupportCases'),
}
def infer(path):
    low=path.lower()
    for k in sorted(FEATURE_LINKS,key=len,reverse=True):
        if '/features/'+k+'/' in low or '/'+k+'screen' in low:return k
    if 'app-shell' in low or 'navigation/' in low:return 'onboarding'
    return 'onboarding'
with (R/'Debt_Free_Master_Backlog_v3.csv').open(encoding='utf8',newline='') as f: data=list(csv.DictReader(f))
link=[]
for item in data:
    if item['Story ID'].startswith('DF-EP'):continue
    target=item['Files Changed'].split(';')[0].strip()
    if not target.startswith(('apps/web/','apps/mobile/')):continue
    feature=infer(target);journey,ops,backend,db=FEATURE_LINKS[feature]
    link.append(dict(
        **{'Story ID':item['Story ID'],'UI Target File':target,'Feature':feature,'Input & Behavior':item['Scope Summary'],
           'Service API (planned)':ops,'Owning Backend Path (planned)':backend,'Store / Projection (planned)':db,
           'Test and Error Requirement':item['Acceptance Criteria'], 'Status':'To Do — mapping only'}))
with (R/'UI_API_Backend_Wiring.csv').open('w',encoding='utf8',newline='') as f:
    w=csv.DictWriter(f,fieldnames=list(link[0]),lineterminator='\r\n');w.writeheader();w.writerows(link)
content='''# UI → API → Application → Database traceability\n\n**Planning artefact only.** This is a proposed wiring matrix; no referenced endpoint or source file is claimed to exist. The machine-readable full row-wise mapping is `UI_API_Backend_Wiring.csv` (''' + str(len(link)) + ''' UI stories).\n\n## Required integration pattern\n\n1. Web Angular or React Native view owns fields, validation, loading/offline/empty/error states and accessibility.\n2. Typed GraphQL client (REST only for uploads/auth/health) calls the backend through an approved authenticated client. No mobile/browser SQL connections.\n3. Backend resolver derives current user from principal, authorizes resource ownership and active data-purpose consent, and invokes a scoped Application use case.\n4. Domain applies money and debt rules. Infrastructure writes EF Core records, blobs and audit data.\n5. Response includes state/revision, as-of date, provenance, uncertainty, and safe error code. Null/unknown must not be shown as zero.\n6. UI does not infer that a submitted payment reminder equals a successful bank payment or that a statement parser automatically committed transactions.\n7. Each UI story must test valid, invalid, unauthorized, empty and source-stale states and verify that it calls the correct operation and maps errors.\n\n## Feature-level service contract\n\n| Feature | Purpose | GraphQL/REST | Backend target | Storage |\n|---|---|---|---|---|\n'''
content+='\n'.join('| '+k+' | '+v[0]+' | `'+v[1]+'` | `'+v[2]+'` | '+v[3]+' |' for k,v in FEATURE_LINKS.items())
content+='''\n\n## Example end-to-end flows\n\n**Manual debt**: UI collects debtType, balance amount INR, asOf, lender nickname, conditional APR/minimum/due; validates; `createManualDebt` uses auth owner; domain accepts amount and correct type; SQL writes `DebtFacility` with source `MANUAL`; server returns id, revision, provenance. Web/mobile shows manual as-of and offers edit. Reject invalid or negative amount.\n\n**Imported statements**: file chooser → authenticated REST upload → quarantine+parse → column mapping+preview → user confirmation GraphQL mutation → idempotent ledger append → reconciliation; reject malicious file, ambiguous mapping, duplicate retry; no silent credit card expense duplication.\n\n**Payoff plan**: user edits extra monthly payment and protected emergency buffer → `payoffScenarios` → compare deterministic avalanche/snowball; preserve essential expenditures, minimum payments, late fees and source uncertainty; show assumptions and no-money-transferred disclaimer.\n\n**Mobile offline**: save draft with client operation ID, display pending badge; on restored connectivity send idempotently with expected version; conflicts show explicit choice. Consent withdrawal requires online server processing with visible pending state.\n'''
(R/'docs/architecture/UI_API_WIRING.md').write_text(content,encoding='utf8')
print(f'{len(link)} UI-to-API story mappings generated')
