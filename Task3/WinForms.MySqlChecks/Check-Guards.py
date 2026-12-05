"""No credentials and no DB access: verify executable rejects unsafe targets first."""
from pathlib import Path
import datetime as dt
import importlib.util
import json
import os
import subprocess
import tempfile

base = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location('live', base / 'Run-Live.py')
live = importlib.util.module_from_spec(spec)
spec.loader.exec_module(live)
live.prepare()
folder = Path(tempfile.mkdtemp(prefix='guards-', dir=base))
safe = 'comp1551_winforms_test_20261024_1234abcd'
cases = [
    ('original-database', 'comp1551_festival', 'comp1551_festival', 'cw_gui_1234567890', '3307'),
    ('historical-database', 'comp1551_rebuild_check_20261020', 'comp1551_rebuild_check_20261020', 'cw_gui_1234567890', '3307'),
    ('admin-account', safe, safe, 'root', '3307'),
    ('mismatched-target', safe, safe + 'x', 'cw_gui_1234567890', '3307'),
    ('wrong-port', safe, safe, 'cw_gui_1234567890', '3306'),
]
results = []
for label, target, expected, username, port in cases:
    env = os.environ.copy()
    env.update(MUSICFESTIVAL_DB_HOST='127.0.0.1', MUSICFESTIVAL_DB_PORT=port,
               MUSICFESTIVAL_DB_NAME=target, MUSICFESTIVAL_DB_USER=username,
               MUSICFESTIVAL_DB_PASSWORD='non-secret-guard-probe', CW_TEST_DATABASE=expected)
    destination = folder / label
    process = subprocess.run([str(live.HARNESS), 'exercise', str(destination)], env=env, timeout=20)
    result = json.loads((destination / 'exercise-results.json').read_text())
    passed = process.returncode != 0 and 'Safety guard:' in result['failure'] and result['checks'] == []
    results.append({'name': label, 'passed': passed})
    if not passed:
        raise AssertionError('Guard failed: ' + label)
out = {'timestamp': dt.datetime.now(dt.timezone.utc).isoformat(), 'scope': 'Unsafe configuration rejected before SQL; no real password used', 'checks': results}
(folder / 'guard-results.json').write_text(json.dumps(out, indent=2), encoding='utf-8')
print(f'PASS: {len(results)} safety guards. Evidence: {folder}')
