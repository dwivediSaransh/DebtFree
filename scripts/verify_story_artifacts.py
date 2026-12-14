#!/usr/bin/env python3
"""Post-implementation story receipt checker. Expected to FAIL for unimplemented stories."""
import argparse, csv, sys
from pathlib import Path
R=Path(__file__).resolve().parents[1]
p=argparse.ArgumentParser();p.add_argument('--id',required=True);a=p.parse_args()
with (R/'Debt_Free_Master_Backlog_v3.csv').open(encoding='utf8',newline='') as f:
    matches=[r for r in csv.DictReader(f) if r['Story ID']==a.id]
if len(matches)!=1:sys.exit('ERROR: Unknown or duplicate story ID')
r=matches[0]; intended=[x.strip() for x in r['Files Changed'].split(';') if x.strip()]
missing=[]
for q in intended:
    fp=R/q
    if not fp.is_file() and not fp.is_dir():missing.append(q)
    elif fp.is_file() and fp.stat().st_size<80:missing.append(q+' (too short)')
receipt=R/'docs'/'evidence'/a.id/'verification.md'
if not receipt.is_file():missing.append(str(receipt.relative_to(R)))
else:
    c=receipt.read_text(encoding='utf8')
    for k in ('Command:','Exit code:','Commit:','Reviewer:','Rollback:'):
        if k not in c:missing.append('receipt lacks '+k)
if missing:
    print('NOT READY — target implementation/evidence missing (expected for To Do stories):')
    for x in missing:print(' -',x)
    sys.exit(1)
print('FILE/EVIDENCE PRESENCE CHECK PASS — reviewer must still examine actual test logs and code correctness.')
