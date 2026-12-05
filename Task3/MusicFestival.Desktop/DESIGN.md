# Windows extension design

## ADR 001 Separate executable and shared existing logic

Status: approved scope on 22 October 2026; implementation verified with offline fixtures. Live database integration through the GUI is not yet verified.

The assessment requires the existing console workflow, while the user requested a graphical extension. Options were to replace the console, refactor it into shared libraries, or add an executable referencing the existing project. The third option preserves the original assessed implementation and evidence. The cost is a desktop reference to an executable assembly; a future library extraction would require a separately approved regression-tested refactor.

MainForm and RecordForm depend on DesktopController. It depends on FestivalService, which depends on IPersonRepository. Program selects PersonRepository in normal mode and PracticeRepository only with explicit --demo, --self-test or --design-check. Theme centralizes appearance. DesktopChecks and BackstageChecks supply executable fixture evidence. No new tables, migrations, SQL statements or catalogue-management features are added.

## Interface

ADR 002 — Approved Figma adaptation, 23 October 2026. Preserve the reference's Backstage identity while using native WinForms controls. The directory is the primary surface, with a charcoal top bar, persistent data-mode label, combined name/email search and role toolbar, read-only table and selected-record details. The panel is beside the table at wide widths and below it at compact widths. Lime marks primary actions and active filters; red accompanies error text and deletion. Segoe UI, docking and TableLayoutPanel provide hierarchy and resizing. Add/Edit separates common and role-specific fields into two columns. This is a Windows-native adaptation, not pixel-identical Figma/browser output.

Main colors: charcoal/text #20221F; lime #D6EF68; paper #F4F1E9; muted #595E53; border #D6D8CE; error #933C30. Errors have inline text as well as colour. No decorative third-party packages, remote assets, analytics or network services are required beyond the existing MySQL repository.

Two corrections to the reference are mandatory: display Performer fee and genres in both layouts, and obtain all genre/category options from the existing repository. Do not add prototype-only catalogue values or change cardinality rules. The 125% DPI renders and additional checks validate these corrections; other DPI scales remain unverified.

## State and safety

Reads move through loading, results, empty or failed states. Controls are disabled during pending operations to prevent overlapping requests. Read failure removes stale rows. Search filters are captured before background work. UI continuations update controls after await.

Editors keep an original detached snapshot and construct a separate candidate. Local input checks mirror existing rules; service/domain validation remains authoritative. Identity and role stay fixed on edit. Cancel has no persistence call. Saves and deletion have explicit confirmation with Cancel/Keep editing as both the Enter and Escape default. Unknown write outcomes require refresh before another attempt. There is no silent retry or implicit switch to offline data.

## Scope boundaries

Existing console diagrams, source comment statistics, recordings and tests describe their historical baseline. This extension adds a separate UI adapter, form classes and fixture-only evidence. It does not establish a new performance guarantee or replace the required console submission. Full native interaction, DPI/accessibility and live MySQL acceptance remain separate checks.

AI-assisted design documentation: OpenAI ChatGPT, 22–23 October 2026. Reference: https://www.figma.com/design/DSCKIbBOKScjAieLYCMNt2/Untitled (reviewed design; Figma not edited in this task).
