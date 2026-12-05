# Backstage Operations Windows extension

This optional Windows Forms interface supplements the required COMP1551 console application. The original console project, database scripts and historical evidence remain unchanged. This extension is AI-assisted work, not evidence of independent student authorship.

## Run

From the Task3 folder, use `./Run-Desktop.ps1 -Demo` for isolated practice, or double-click `Open-Desktop-Demo.cmd` after building. Six fictional records are held in memory. Changes disappear on exit. The top-bar label explicitly identifies temporary practice data; it is never an automatic fallback after a database error.

Use `./Run-Desktop.ps1` for MySQL. The launcher identifies the target, asks you to type OPEN, builds before collecting credentials, and requests the application account password privately. Do not paste passwords into chat or include them in screenshots. The default endpoint is 127.0.0.1:3307 / comp1551_festival, with the existing TLS requirement. To use a separately prepared test database, supply `-Database YOUR_TEST_DATABASE`. No schema is created or migrated by the GUI.

Requires Windows and the .NET 8 SDK for building, or the .NET 8 Windows Desktop Runtime to run the built application. Keep the executable with its complete Release output folder and dependencies. Visual Studio can open MusicFestival.Desktop.csproj directly; set it as the startup project. Forms are constructed in C# rather than a generated Designer file.

## Operations

- The directory displays ID, name, role, email and telephone. Select a row to see its role-specific details.
- Search accepts part of a name or email, not a PersonID. Enter submits; Ctrl+F focuses search; F5 refreshes.
- Toolbar buttons filter roles. An active search and role filter intersect. Clear filters restores the full list.
- Add record opens common fields and role-specific inputs. Performer selects two distinct genres; Vendor selects three distinct categories, matching the existing implementation's interpretation, not a new claim about the brief.
- Edit selected preserves identity and role. It constructs a replacement object; cancelling does not mutate the original record.
- Save and Delete require confirmation. Cancel (or Keep editing) is the default, including Enter/Escape. Closing a changed form asks whether to discard unsaved input.
- A failed read clears stale results. An uncertain save blocks retry in that form: close it, refresh and check the outcome first. Do not repeatedly submit an uncertain operation.

## Verification on 22 October 2026

Release build: zero warnings and zero errors. The unchanged console suite passes 347 offline checks. The new harness passes 44 checks using real WinForms controls, the unchanged FestivalService and PracticeRepository. Evidence/results.json lists individual checks; build.txt and console-regression.txt retain raw output. GUI01–GUI04 are actual form renders produced by DrawToBitmap during the fixture run, not screenshots of live MySQL.

The historical `Test-Desktop.ps1` writes to the original Evidence directory. To preserve that evidence, use the additive `./Test-Backstage.ps1` runner described below. The original checks test list/search/filter, validation, boundary hours, signed monetary values, additions and edits for all roles, cancellation, duplicate email, deletion, stale snapshots, read recovery, uncertain-save retry blocking and safe error messages. They do not connect to MySQL. The fixture does not reproduce every MySQL collation or transaction behaviour.

Not verified: GUI-to-MySQL workflows, persistence after restart, database rollback under injected failure, the 1,000-record/one-second target, screen-reader use, all DPI settings, and comprehensive physical mouse/keyboard testing. Native UI automation was unavailable because app approval timed out. In-process control tests and form renders are the verified scope.

## Live acceptance checklist

Use a separately backed-up test database and the normal application account. Do not use an empty database unless the schema and catalogues have been prepared separately.

1. Start MySQL mode; confirm the mode label, list count and role details against read-only SQL queries.
2. Search by partial name and email; combine with role filters; check no-match and invalid input.
3. Add one clearly named test record of each role. Record the actual generated IDs. Check the stored role/link rows independently.
4. Reject duplicate email and invalid hours; verify no unintended change. Cancel add/edit/delete and check preservation.
5. Edit each role, confirm and independently read back. Restart the GUI and console to check persistence.
6. Delete only the newly created test IDs after confirmation. Compare the database with the backup/baseline.
7. Record actual results, screenshots and limitations in a new evidence set. Do not reuse the fixture PASS status as live evidence.

## Figma-based presentation update — 23 October 2026

The approved Backstage design replaces the earlier navy sidebar with a charcoal top bar, warm paper background, lime primary actions, and a combined search/role toolbar. At wide sizes the selected-record panel is beside the directory; below 1,240 logical pixels it moves underneath. Add/Edit uses two columns for common and role-specific fields, inline validation and explicit safe-default confirmations. Windows-native controls and Segoe UI adapt the reference to WinForms rather than reproduce browser rendering pixel-for-pixel.

Both requested corrections are included: Performer details show performance fee and all genres in wide and compact layouts; selection lists come from the unchanged repository, not invented Figma values. The current fixture catalogues are Rock/Pop/Electronic and Food/Drinks/Merchandise/Accessories. The existing two-genre/three-category validation is unchanged.

Run `./Test-Backstage.ps1` from Task3. It builds Release, runs the unchanged 347 console and 44 legacy GUI checks, and adds 47 presentation/control checks. Each execution uses a new timestamped folder under Evidence-Backstage, preserving previous outcomes. The new checks exercise responsive details, catalogues, form identity, filters, search, inline errors, empty/retry states, and safe confirmation defaults. The checked renders use Windows 125% scaling and isolated in-memory fixtures, not MySQL. See BACKSTAGE_HANDOFF.md for the final evidence location and limits.

No console/domain/service/repository code, database scripts, existing test sources, historical CRUD/Search evidence, Figma file or report was changed by this presentation update. Live MySQL integration, other display scales and comprehensive native mouse/keyboard interaction remain unverified. The native automation session could not obtain the demo window; rendered control evidence must not be presented as a physical interaction test.

## Learning and attribution

OpenAI (2026), ChatGPT assistance, 22 October 2026: desktop UI implementation, launcher, test harness, form-render evidence, documentation and report supplement. AI-generated C# is identified by comment quotation boundaries, which do not affect execution. The new GUI images were generated from the running test harness by the assistant; the student's earlier diagrams, console/SQL screenshots and video retain their original provenance.

OpenAI (2026), ChatGPT assistance, 23 October 2026: WinForms adaptation of the user-approved Figma design, the two requested UI corrections, additional offline checks and this technical documentation. This entry does not change authorship declarations in the report.

Understand the flow before demonstrating it: MainForm/RecordForm collect input; DesktopController delegates; FestivalService applies rules; IPersonRepository selects either PersonRepository for MySQL or PracticeRepository for isolated practice. The views contain no SQL. Awaited work resumes on the UI thread, while blocking repository calls run in Task.Run; controls are never accessed from that worker.

References: [Microsoft Windows Forms overview](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/overview/) and [thread-safe control access](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/how-to-make-thread-safe-calls), accessed 22 October 2026.
