#!/usr/bin/env python3
"""Validates only BACKLOG/AGENT-OPS packaging; does not claim product code was tested."""
import csv, json, re, sys
from pathlib import Path
from collections import Counter
R=Path(__file__).resolve().parents[1]
COLS=['Story ID','Sprint','Epic','Title','Priority','Owner','Layer','Agent Package','Status','Dependencies','User Story','Scope Summary','Acceptance Criteria','Files Changed','What Was Verified','Known Gaps','Notes']
errors=[]
def fail(s): errors.append(s)
raw=(R/'Debt_Free_Master_Backlog_v5.csv').read_bytes()
if raw.startswith(b'\xef\xbb\xbf'): fail('UTF8 BOM found')
if b'\r\n' not in raw: fail('Expected RFC4180 CRLF line endings')
try:
    with (R/'Debt_Free_Master_Backlog_v5.csv').open(encoding='utf-8',newline='') as f:
        reader=csv.reader(f,strict=True); header=next(reader); cells=list(reader)
except Exception as e:
    fail('CSV parse failed: '+repr(e)); header=[]; cells=[]
if header!=COLS: fail('Header/order mismatch')
for i,row in enumerate(cells,2):
    if len(row)!=17: fail(f'Row {i} has {len(row)} columns')
rows=[dict(zip(COLS,row)) for row in cells if len(row)==17]
ids=[r['Story ID'] for r in rows]
if len(ids)!=len(set(ids)): fail('Duplicate IDs: '+str([k for k,v in Counter(ids).items() if v>1]))
all_ids=set(ids); deps={}
for r in rows:
    sid=r['Story ID']; pkg=r['Agent Package']
    if not re.fullmatch(r'[A-Z0-9]+-[A-Z0-9]+',sid):fail('Invalid ID: '+sid)
    if r['Priority'] not in ('P0','P1','P2','P3'):fail('Invalid priority: '+sid)
    if r['Layer'] not in ('frontend','backend','contracts','database','infra'):fail('Invalid layer: '+sid)
    if r['Status']!='To Do':fail('Unexpected status: '+sid)
    if r['What Was Verified']!='':fail('Unperformed verification must be blank: '+sid)
    if r['Sprint'][:7]!='Sprint ':fail('Invalid sprint label: '+sid)
    if not r['Files Changed'] or not r['Scope Summary'] or len(r['Scope Summary'])<65:fail('Underspecified story: '+sid)
    if not r['Acceptance Criteria'].startswith('1. '):fail('Acceptance unnumbered: '+sid)
    if not pkg.startswith('agent-packages/') or '..' in Path(pkg).parts:fail('Unsafe package path: '+sid)
    p=R/pkg
    if not p.is_file():fail('Missing package: '+pkg)
    else:
        content=p.read_text(encoding='utf-8')
        if len(content)<950:fail('Too-short package: '+pkg)
        if not content.startswith('# '+sid):fail('Package wrong ID: '+pkg)
        if sid.startswith('DF-EP'):
            for key in ('## Child stories in required sequence','## Owner and entry conditions','## Acceptance / verification','## Known gaps'):
                if key not in content: fail(f'{pkg} missing epic section {key}')
        else:
            for key in ('## WHEN','## WHERE','## WHAT','## HOW','## ACCEPTANCE','## VERIFICATION','## Known gaps'):
                if key not in content:fail(f'{pkg} missing section {key}')
            if 'TC-'+sid+'-NEG' not in content or 'Implementation sketch' not in content:
                fail(f'{pkg} missing edge-case test or pseudocode')
    d=[x.strip() for x in r['Dependencies'].split(';') if x.strip()]
    if sid in d:fail('Self dependency '+sid)
    for dd in d:
        if dd not in all_ids:fail('Dangling dependency: '+sid+' -> '+dd)
    deps[sid]=d
seen=set(); visiting=set()
def visit(n):
    if n in seen:return
    if n in visiting:fail('Cycle at '+n);return
    visiting.add(n)
    for d in deps.get(n,[]):visit(d)
    visiting.remove(n);seen.add(n)
for n in ids:visit(n)
with (R/'Jira_Import_Mapping.csv').open(encoding='utf-8',newline='') as f:
    mapping=list(csv.DictReader(f))
if len(mapping)!=len(rows):fail('Jira map count mismatch')
parents={}
for m in mapping:
    mid=m['Story ID']; parent=m['Parent Epic']
    if mid not in all_ids:fail('Jira map unknown id: '+mid)
    if m['Issue Type']=='Story' and parent not in all_ids:fail('Jira map unknown epic '+mid)
    parents[mid]=parent
story_rows=[r for r in rows if not r['Story ID'].startswith('DF-EP')]
epic_rows=[r for r in rows if r['Story ID'].startswith('DF-EP')]
if len(epic_rows)<30 or len(story_rows)<250:fail('Coverage threshold not met')
for r in story_rows:
    sid=r['Story ID']
    if not parents.get(sid,'').startswith('DF-EP'):fail('Story missing parent '+sid)
if errors:
    print(f'FAILED ({len(errors)} errors):')
    for e in errors[:70]:print(' -',e)
    sys.exit(1)
print('PASS: RFC4180 UTF-8 no BOM 17 columns; unique valid IDs; 0 cycles/dangling deps; correct statuses and priorities.')
print('PASS: all Agent-Ops packages and Jira issue-type/epic mapping accounted for.')
print(f'Counts: {len(epic_rows)} epics + {len(story_rows)} stories = {len(rows)} rows; packages = {len(rows)}.')
print('IMPORTANT: Planning validation only — no app code, live financial integration, or tests executed.')
