COMP1551 APPLICATION DEVELOPMENT - SOURCE SUBMISSION
Student: Nguyen Thuc - 001496335
Prepared: 5 December 2026

CONTENTS
Task3/MusicFestival: required C# console application, domain, service and repository.
Task3/MusicFestival.Desktop: optional Windows Forms interface using the same business logic.
Task3/MusicFestival.Checks: offline regression checks.
Task3/MusicFestival.Evidence and WinForms.MySqlChecks: historical live-evidence harness source.
database/databasescheme.sql and database/sampledata.sql: original rebuild and seed scripts.
diagrams: editable draw.io design sources accompanying the report.
Original source code, SQL, attribution comments and historical documents are preserved.
Dated LEARNING/README/status notes describe their original verification dates;
the submitted report and video distinguish later and historical evidence.

REQUIREMENTS
Microsoft Windows, .NET 8 SDK (Visual Studio with .NET desktop development can open
the .csproj files), Oracle MySQL 8.0.16+ / 8.4 with TLS available.
MySqlConnector 2.6.2 and its dependencies restore from NuGet on the first build.
global.json requests .NET 8.0.404 or a later installed .NET 8 feature band.

BUILD (open PowerShell inside Task3)
dotnet restore MusicFestival/MusicFestival.csproj
dotnet build MusicFestival/MusicFestival.csproj -c Release
dotnet restore MusicFestival.Desktop/MusicFestival.Desktop.csproj
dotnet build MusicFestival.Desktop/MusicFestival.Desktop.csproj -c Release

DATABASE SETUP
Use a new empty coursework database; the scripts do not reset an existing database.
Both scripts target comp1551_festival. If it already exists, inspect it or choose
an unused name consistently in BOTH SQL files and the application environment.
Run databasescheme.sql FIRST, then sampledata.sql, stopping on any error.
For sampledata.sql, the mysql command-line client supports its DELIMITER wrapper:
  mysql -h 127.0.0.1 -P YOUR_PORT -u YOUR_SETUP_ACCOUNT -p
  mysql> source C:/PATH/TO/database/databasescheme.sql
  mysql> source C:/PATH/TO/database/sampledata.sql
Supply the real local paths. Never use --force to continue after SQL errors.
Expected seed: 6 People; 2 Performers; 2 Crew; 2 Vendors; 3 Genres;
4 ProductCategories; 4 PerformerGenres; 6 VendorCategories.
Use a separately configured application account with the necessary SELECT and
CRUD permissions on coursework tables; normal application access does not need
root. Setup privileges are needed to create schema/tables and run the seed wrapper.

RUN WITH MYSQL
From Task3, .\Run-Local.ps1 starts the console and .\Run-Desktop.ps1 starts WinForms.
The launchers request the application username/password privately and default to
127.0.0.1:3307 / comp1551_festival; they never save the password to a file.
For another port/host/database, configure these environment variables in the
local process and run the project/executable directly (do not record a password
in source code, launchSettings or a submitted configuration file):
MUSICFESTIVAL_DB_HOST, MUSICFESTIVAL_DB_PORT, MUSICFESTIVAL_DB_NAME,
MUSICFESTIVAL_DB_USER, MUSICFESTIVAL_DB_PASSWORD.
  dotnet run --project MusicFestival/MusicFestival.csproj
  dotnet run --project MusicFestival.Desktop/MusicFestival.Desktop.csproj
In Visual Studio, open the desired .csproj, select it as startup, and provide
the same process environment before running. The views contain no SQL.

PRACTICE AND OFFLINE CHECKS (NO MYSQL)
From Task3: .\Run-Desktop.ps1 -Demo
The practice window uses six temporary in-memory records, explicitly labelled.
Practice changes disappear on exit and are not database evidence.
  dotnet run --project MusicFestival.Checks/MusicFestival.Checks.csproj -c Release
The Desktop executable also accepts --self-test OUTPUT_FOLDER and
--design-check OUTPUT_FOLDER for fixture/control checks. Restore before using
the historical Test-Backstage.ps1 runner, which builds with --no-restore.
Do not run the live evidence harnesses unintentionally: they create or change
test data and require their own explicit setup and confirmation.

SUBMISSION FILES
The lecturer requests the source-code and video links inside the submitted PDF report.
Source code: https://github.com/thucneft-wq/COMP1551-MusicFestival
Video: https://drive.google.com/file/d/1I_ivVHDHFlPBE_5H88Xai0UOR8jzCGbA/view?usp=drivesdk
Submit the updated PDF through the relevant Moodle upload area. Keep the ZIP,
Word report and local MP4 as backup copies unless separately requested.
Video: 23:09; Part B Windows Forms begins at 13:05.
