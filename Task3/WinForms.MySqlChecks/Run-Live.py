"""Isolated WinForms/MySQL acceptance coordinator. No writes to existing databases.
AI-assisted test tooling, OpenAI ChatGPT, 24 October 2026.
Passwords exist only in this process and child-process environments, not files/args.
"""
from pathlib import Path
import datetime as dt
import getpass
import hashlib
import json
import os
import re
import secrets
import subprocess
import sys

BASE = Path(__file__).resolve().parent
TASK = BASE.parent
COURSEWORK = TASK.parent
MYSQL = Path('C:/Program Files/MySQL/MySQL Server 8.4/bin/mysql.exe')
HARNESS = BASE / 'bin/Release/net8.0-windows/WinForms.MySqlChecks.exe'
CONSOLE = TASK / 'MusicFestival/bin/Release/net8.0/MusicFestival.exe'
ORIGINAL = 'comp1551_festival'
TABLES = ('people', 'performers', 'crew', 'vendors', 'genres', 'productcategories', 'performergenres', 'vendorcategories')
EXPECTED = dict(zip(TABLES, (6, 2, 2, 2, 3, 4, 4, 6)))

def digest(data):
    return hashlib.sha256(data).hexdigest()

def source_files():
    return {str(p.relative_to(COURSEWORK)): digest(p.read_bytes())
            for p in COURSEWORK.rglob('*') if p.is_file() and BASE not in p.parents
            and not any(x in p.parts for x in ('bin', 'obj', '.dotnet-local', '.evidence-build'))}

def prepare():
    for file in (MYSQL, HARNESS, CONSOLE):
        if not file.is_file():
            raise RuntimeError('Required executable is missing: ' + file.name)
    sources = {name: (COURSEWORK / 'database' / name).read_text(encoding='utf-8-sig')
               for name in ('databasescheme.sql', 'sampledata.sql')}
    if len(re.findall(r'CREATE DATABASE comp1551_festival\b', sources['databasescheme.sql'])) != 1:
        raise RuntimeError('Unexpected schema source; stop for review.')
    for name, sql in sources.items():
        if not re.search(r'USE comp1551_festival;', sql):
            raise RuntimeError('Missing expected USE statement: ' + name)
        executable = re.sub(r'/\*.*?\*/|--[^\n]*', '', sql, flags=re.S)
        if re.search(r'\b(DROP\s+(DATABASE|TABLE)|TRUNCATE|CREATE\s+USER|GRANT)\b', executable, re.I):
            raise RuntimeError('Unexpected destructive/privilege statement: ' + name)
    return sources

def run():
    sources = prepare()
    suffix = secrets.token_hex(4)
    target = 'comp1551_winforms_test_20261024_' + suffix
    account = 'cw_gui_' + secrets.token_hex(5)
    run_id = '20261024_' + dt.datetime.now().strftime('%H%M%S') + '_' + suffix
    evidence = BASE / 'Evidence' / run_id
    evidence.mkdir(parents=True, exist_ok=False)
    state = {'status': 'AWAITING_CREDENTIALS', 'client_date': '2026-10-24',
             'started_at_utc': dt.datetime.now(dt.timezone.utc).isoformat(),
             'original_database': ORIGINAL, 'test_database': target,
             'endpoint': '127.0.0.1:3307', 'test_account': account + '@localhost',
             'scope': 'Unchanged WinForms controls with live MySQL; separate process restart and SQL verification; no native mouse/keyboard automation.',
             'limitations': ['Not a MySQL server restart', 'No 1000-record performance claim',
                             'No connection loss at COMMIT injection', 'No exhaustive accessibility/DPI test'],
             'checks': [], 'failure': None, 'database_created': False}
    before_files = source_files()
    (evidence / 'source-before.json').write_text(json.dumps(before_files, indent=2), encoding='utf-8')
    def save():
        (evidence / 'summary.json').write_text(json.dumps(state, indent=2), encoding='utf-8')
    save()
    print('\nWINFORMS + MYSQL ISOLATED TEST', flush=True)
    print('Existing database stays READ ONLY: ' + ORIGINAL, flush=True)
    print('New database: ' + target, flush=True)
    print('Please do not edit the existing database while checks run.', flush=True)
    print('Evidence: ' + str(evidence), flush=True)
    username = input('MySQL admin username [root]: ').strip() or 'root'
    password = getpass.getpass('MySQL admin password (hidden; never saved): ')
    if not password:
        state['status'] = 'CANCELLED'; state['failure'] = 'No password entered. No database connection attempted.'; save(); return
    test_password = secrets.token_hex(24)
    created_account = False
    before = None
    def redact(text):
        for secret in (password, test_password):
            if secret:
                text = text.replace(secret, '[REDACTED]')
        return text
    def query(sql, *, app=False, log=None):
        env = os.environ.copy()
        env['MYSQL_PWD'] = test_password if app else password
        command = [str(MYSQL), '--no-defaults', '--no-login-paths', '--protocol=TCP', '--host=127.0.0.1',
                   '--port=3307', '--user=' + (account if app else username), '--ssl-mode=REQUIRED',
                   '--connect-timeout=5', '--default-character-set=utf8mb4', '--batch', '--skip-column-names']
        result = subprocess.run(command, input=sql, text=True, encoding='utf-8', errors='replace',
                                capture_output=True, env=env, timeout=90)
        output = redact(result.stdout)
        error = redact(result.stderr)
        if log:
            (evidence / log).write_text(f'Exit: {result.returncode}\nSTDOUT\n{output}\nSTDERR\n{error}', encoding='utf-8')
        if result.returncode:
            raise RuntimeError('MySQL command failed: ' + error.strip())
        return output.strip()
    def check(name, passed):
        state['checks'].append({'name': name, 'passed': bool(passed)}); save()
        if not passed:
            raise RuntimeError('Check failed: ' + name)
        print('PASS: ' + name, flush=True)
    def snapshot(database):
        if database not in (ORIGINAL, target):
            raise RuntimeError('Snapshot target is outside approved scope.')
        tables = query("SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA='" + database + "' AND TABLE_TYPE='BASE TABLE' ORDER BY TABLE_NAME;").splitlines()
        if {t.lower() for t in tables} != set(TABLES):
            raise RuntimeError('Expected exactly eight coursework tables in ' + database)
        statements = ['SET TRANSACTION ISOLATION LEVEL REPEATABLE READ;', 'START TRANSACTION READ ONLY;']
        for table in tables:
            if not re.fullmatch('[A-Za-z]+', table):
                raise RuntimeError('Unexpected table identifier.')
            statements.extend([f"SELECT 'TABLE:{table}';", f'SELECT * FROM `{database}`.`{table}` ORDER BY 1,2;'])
        statements.append('COMMIT;')
        data = query('\n'.join(statements))
        structure = '\n'.join(query(f'SHOW CREATE TABLE `{database}`.`{t}`;') for t in tables)
        counts = {t: int(query(f'SELECT COUNT(*) FROM `{database}`.`{t}`;')) for t in tables}
        return {'data_sha256': digest(data.encode()), 'structure_sha256': digest(structure.encode()), 'counts': counts}
    try:
        state['status'] = 'RUNNING'; save()
        server = query('SELECT VERSION(), @@port, CURRENT_USER();', log='01-server.txt')
        check('MySQL 8.4 on port 3307 verified', bool(re.match(r'8\.4\.\S+\t3307\t', server)))
        check('Target database does not exist', query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + target + "';") == '0')
        check('Temporary account does not exist', query("SELECT COUNT(*) FROM mysql.user WHERE User='" + account + "';") == '0')
        before = snapshot(ORIGINAL); state['original_before'] = before; save()
        print('Existing database fingerprint captured (read-only). Creating isolated schema...', flush=True)
        for name, sql in sources.items():
            copy = re.sub(r'\bcomp1551_festival\b', target, sql)
            if ORIGINAL in copy:
                raise RuntimeError('Original database name remains in copied SQL.')
            (evidence / name).write_text(copy, encoding='utf-8')
            query(copy, log=name + '.log')
            if name == 'databasescheme.sql':
                state['database_created'] = True; save()
        seed = snapshot(target); state['seed_snapshot'] = seed
        check('Seed counts match all eight tables', {k.lower(): v for k, v in seed['counts'].items()} == EXPECTED)
        # Exact TABLE-level grants avoid wildcard matching of underscores in schema names.
        # A fresh localhost account has no roles/global grants and cannot access the original.
        query(f"CREATE USER '{account}'@'localhost' IDENTIFIED BY '{test_password}' REQUIRE SSL;")
        created_account = True
        for table in TABLES:
            rights = 'SELECT' if table in ('genres', 'productcategories') else 'SELECT,INSERT,UPDATE,DELETE'
            query(f"GRANT {rights} ON `{target}`.`{table}` TO '{account}'@'localhost';")
        grants = query(f"SHOW GRANTS FOR '{account}'@'localhost';")
        (evidence / '02-test-account-grants.txt').write_text(grants, encoding='utf-8')
        check('Restricted account connects using TLS', bool(query("SHOW SESSION STATUS LIKE 'Ssl_cipher';", app=True).split('\t')[-1]))
        denied = False
        try:
            query(f'SELECT COUNT(*) FROM `{ORIGINAL}`.`People`;', app=True)
        except RuntimeError as exc:
            denied = '1142' in str(exc) or '1044' in str(exc)
        check('Test account cannot read original database', denied)
        env = {k: v for k, v in os.environ.items() if k != 'MYSQL_PWD' and not k.startswith('MUSICFESTIVAL_')}
        env.update(MUSICFESTIVAL_DB_HOST='127.0.0.1', MUSICFESTIVAL_DB_PORT='3307', MUSICFESTIVAL_DB_NAME=target,
                   MUSICFESTIVAL_DB_USER=account, MUSICFESTIVAL_DB_PASSWORD=test_password, CW_TEST_DATABASE=target)
        for phase in ('exercise', 'restart'):
            print('Running live WinForms phase: ' + phase + ' ...', flush=True)
            completed = subprocess.run([str(HARNESS), phase, str(evidence)], env=env, timeout=240,
                                       capture_output=True, text=True, encoding='utf-8', errors='replace')
            result_file = evidence / (phase + '-results.json')
            if not result_file.exists():
                raise RuntimeError('Harness produced no result: ' + phase + '; exit=' + str(completed.returncode))
            result = json.loads(result_file.read_text(encoding='utf-8'))
            state[phase] = {'checks': len(result['checks']), 'failure': result['failure'], 'exit_code': completed.returncode}
            check(phase + ' live-control checks', completed.returncode == 0 and result['failure'] is None and all(c['passed'] for c in result['checks']))
        # Launch the unchanged console in another process, with read-only menu input.
        console = subprocess.run([str(CONSOLE)], input='2\n\n0\n', env=env, timeout=45,
                                 capture_output=True, text=True, encoding='utf-8', errors='replace')
        (evidence / '03-console-live-read.txt').write_text(redact(console.stdout + '\n' + console.stderr), encoding='utf-8')
        check('Unchanged console reads the final six records', console.returncode == 0 and 'Total records: 6' in console.stdout and 'Alex Morgan' in console.stdout)
        final = snapshot(target); state['test_final'] = final
        check('SQL verifies seed data/catalogues unchanged after test cleanup', final['data_sha256'] == seed['data_sha256'] and final['counts'] == seed['counts'])
        state['status'] = 'PASSED'
    except (Exception, KeyboardInterrupt) as exc:
        state['status'] = 'FAILED_OR_INTERRUPTED'; state['failure'] = redact(type(exc).__name__ + ': ' + str(exc))
        print('STOP: ' + state['failure'], flush=True)
    finally:
        if created_account:
            try:
                # Only the account created by this run, never pre-existing accounts.
                query(f"DROP USER '{account}'@'localhost';")
                state['temporary_account_removed'] = True
            except Exception as exc:
                state['temporary_account_removed'] = False
                state['account_cleanup_error'] = redact(str(exc)); state['status'] = 'FAILED_OR_INTERRUPTED'
        if before is not None:
            try:
                after = snapshot(ORIGINAL); state['original_after'] = after
                state['original_unchanged'] = after == before
                if after != before:
                    state['status'] = 'FAILED_OR_INTERRUPTED'
                    state['preservation_warning'] = 'Original database fingerprint changed. Investigate concurrent writers; no restoration attempted.'
            except Exception as exc:
                state['original_unchanged'] = None; state['preservation_warning'] = redact(str(exc)); state['status'] = 'FAILED_OR_INTERRUPTED'
        after_files = source_files()
        changed = [name for name, value in before_files.items() if after_files.get(name) != value]
        state['source_preservation'] = {'baseline_count': len(before_files), 'changed_or_missing': changed}
        if changed:
            state['status'] = 'FAILED_OR_INTERRUPTED'
        state['finished_at_utc'] = dt.datetime.now(dt.timezone.utc).isoformat(); save()
        password = ''; test_password = ''
        print('\nRESULT: ' + state['status'], flush=True)
        print('Original database unchanged: ' + str(state.get('original_unchanged', 'not checked')), flush=True)
        print('Test database retained for inspection.' if state['database_created'] else 'Database creation was not confirmed; inspect SQL logs if present.', flush=True)
        print('No database was dropped.', flush=True)
        print('Evidence: ' + str(evidence), flush=True)

if __name__ == '__main__':
    if '--preflight' in sys.argv:
        sources = prepare()
        print('Preflight OK: executables present; schema/seed target verified; no connection or writes performed.')
    else:
        try:
            run()
        except Exception as exc:
            print('Preparation stopped: ' + type(exc).__name__ + ': ' + str(exc), flush=True)
        input('\nFinished or stopped. Press Enter to close this window...')
