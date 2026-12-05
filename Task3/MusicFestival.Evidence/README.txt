MusicFestival live evidence runner - 20 October 2026

Purpose
Run the existing application as real child processes with scripted menu input.
Verify the resulting MySQL rows using SELECT-only queries. Collect raw text and
JSON evidence, NOT screenshots and NOT fabricated/recreated console pictures.
This helper is separate from the coursework application and is not a substitute
for understanding or demonstrating the application's code.

Run
Open PowerShell in Task3 and enter: .\Run-Evidence.ps1
Keep MySQL84 running. Close other application sessions or do not edit the database.
Build and offline self-test happen first. Type RUN TESTS only after reading the
impact summary. Enter festival_app's password locally (hidden; Esc cancels).
Do not send a password in chat, put it in source, or pass it as a command argument.
If execution policy blocks the script, stop and share the error; do not bypass it.
The launcher uses this machine's already restored packages (--no-restore).
On another machine restore packages normally first; package vulnerability checking
was not available during the assistant's offline build verification.

Expected prerequisites
127.0.0.1:3307, comp1551_festival, festival_app, TLS Required.
SELECT on all eight tables; INSERT/DELETE on the six person/role/link tables;
UPDATE on People, Performers, Crew, Vendors. The runner does not grant privileges.
Baseline counts: People 6, Performers 2, Crew 2, Vendors 2, Genres 3,
ProductCategories 4, PerformerGenres 4, VendorCategories 6.
Genre IDs 1,2,3 and category IDs 1,2,3,4; two people in each role; no orphans.

Coverage
Actual View all, role filters, invalid menu input, Add cancellation, duplicate
email rejection, blank name/invalid decimal/FullTime 24/duplicate catalogue IDs
then valid recovery, Add/Edit for all three roles, unchanged own email,
Edit/Delete cancellation, no-op edits, duplicate email on Edit, process restarts,
exact junction rows after Edit, targeted Delete, missing deleted IDs, final
comparison of ALL rows/columns in ALL eight tables and both-end orphan checks.
This does not test server restart, forced transaction rollback, simultaneous
writers, outage/recovery, missing permissions, or every input boundary.

Safety and side effects
Creates three unique evidence.*@example.com identities. Only their assigned IDs
are eligible for editing/deletion. Reads compare original rows after each step.
Deleting test records is permanent. Original six records/catalogues are retained.
Successful completion restores TABLE CONTENTS, not AUTO_INCREMENT counters.
IDs advance during testing. No counter reset, reseed, schema change, user change,
grant, root connection, or direct INSERT/UPDATE/DELETE is performed by the runner.
An unexpected failure stops all further writes; test records MAY REMAIN.
Do not rerun blindly. Inspect run-manifest.json, observed-at-end.json and results.
If Add committed before a failure, the unique email in the manifest identifies
the candidate even if its generated ID could not be captured. Never delete a
broad ID range or records merely because their name starts with Evidence.

Evidence
Evidence/<local timestamp>-<random token>/results.json is the overall verdict.
*.console.txt is actual captured stdout; *.input.json records ordered lines sent.
Any exact occurrence of the entered password in captured console output is redacted.
Inputs are stored separately because redirected console input does not echo.
*.database.json captures SELECT results after the action. baseline.json and
final.json support full row equality. run-info.json stores application DLL SHA256.
run-manifest.json records the specific test identities and observed progress.
Times come from the local machine; these files are not cryptographically signed.
They include stored sample contact details, but no password or connection string.
Do not edit raw evidence. A report may quote it with the run ID and honest labels.

Credentials
The password exists briefly in runner memory and child-process environment only.
That is not a secret vault; use a private local session. It is never persisted or
placed on the command line. Managed strings cannot guarantee memory zeroisation.
No screenshots are generated. The Word report is updated only AFTER real results
have been reviewed, with failed/unexecuted cases distinguished from passed cases.
