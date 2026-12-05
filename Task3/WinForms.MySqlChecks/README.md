# Isolated live MySQL / WinForms acceptance suite

Prepared 24 October 2026, with OpenAI ChatGPT assistance. Not an application feature, report replacement or historical test edit.

The separate test executable links the unchanged MainForm, RecordForm, Theme, ConfirmationForm and DesktopController source files, and references the unchanged MusicFestival domain/service/repository project. It calls real form event methods in a Windows message loop with a live PersonRepository. This is not mouse/keyboard automation or an in-memory repository.

Run Start-Live.ps1 in an interactive PowerShell window only after compilation. Enter the MySQL administrator username and password locally. The password is hidden and passed only through process memory/child environment, not command arguments, source, evidence or report. Do not paste it into chat.

Safety boundaries:

- Endpoint is fixed to 127.0.0.1:3307 with TLS required.
- Existing comp1551_festival is accessed only through read-only SQL snapshots before/after. No UPDATE, INSERT, DELETE, DDL, restore or cleanup targets it.
- Each run creates a unique comp1551_winforms_test_20261024_<random> database. Existing names are refused, never reused or dropped.
- Copied schema/seed SQL only replace the database name. The original scripts remain unchanged.
- A random localhost-only, SSL-required test account receives exact table-level SELECT permissions and writes only to the six record/link tables in the newly created database. No catalogue writes or original database privileges.
- The temporary account is removed after the run; its password is never displayed or stored. The test database is retained. A failed run keeps its database for investigation.
- Source/report/historical evidence hashes are compared before/after. Results go only into a new Evidence subfolder here.
- Do not use another application to modify the existing database during the comparison.

Coverage: SQL rebuild and seeds; lists/details for all roles; partial/case-insensitive name/email search and literal metacharacters; role/search intersection; empty/invalid search; real connection failure and recovery; required fields/cardinality/money/hours; duplicate email on add/edit; cancel/discard; add/edit all roles with independent SQL readback; identity preservation; stale edit/delete; actual FK failure rollback after partial repository writes; process-restart persistence; cancel/confirm deletion of owned test records only; missing ID; catalogue preservation; unchanged console reads final six seed records.

Boundary validation checks use the real form candidate validation, not a claim that each boundary was written to MySQL. FK fault tests deliberately call the real repository directly to bypass the service's early catalogue check; their evidence is repository transaction coverage, not a physical UI action. Confirmation decisions are injected through the existing test delegate; the actual confirmation form's safe defaults are also checked/rendered.

Not covered: MySQL server restart, 1,000-record performance target, network interruption exactly during COMMIT, full accessibility/DPI matrix or exhaustive native interaction. No report PASS entry should be written before the live summary and preservation checks have succeeded.

Privilege boundary reference: [MySQL 8.4 GRANT](https://dev.mysql.com/doc/refman/8.4/en/grant.html). Exact table-level grants avoid database-wildcard ambiguity. The existing MySQL 8.4 CLI accepts the temporary child-only MYSQL_PWD environment variable, but this mechanism is deprecated and is not a general-purpose secret vault: [MySQL environment variables](https://dev.mysql.com/doc/refman/8.4/en/environment-variables.html). No secret is persisted by this harness; privileged software on the local machine can still inspect process memory/environment.

Result files: summary.json (coordinator/preservation), exercise-results.json and restart-results.json (individual assertions/process IDs), restart-manifest.json, independent SQL logs, console-live-read output and LIVE*.png form renders. Progress is IN_PROGRESS until completed. A successful build/preflight is not a successful live test.

Harness correction, 24 October 2026: run 20261024_211852_85f65461 stopped after 75 successful assertions at “Keep editing prevents form close”. The old helper entered data immediately after Show(), before the posted Shown event initialized the unchanged form's dirty-state baseline. The separate `lifecycle` diagnostic reproduces this timing error without MySQL, then verifies the corrected asynchronous helper (await Shown before any input) over three cancel/keep-editing/discard cycles. All 11 diagnostic assertions passed. Only the test harness changed; this is not evidence that the remaining live checks passed. The failed run and its test database remain retained. The explicitly selected lifecycle diagnostic uses PracticeRepository; exercise/restart still use only the real PersonRepository and never fall back to practice data.
