# COMP1551 Music Festival Management System

C# console application with an optional Windows Forms interface, backed by MySQL.

## Contents
- `Task3/MusicFestival`: console UI, models, business service and MySQL repository.
- `Task3/MusicFestival.Desktop`: optional Windows Forms interface using the same business rules.
- `Task3/MusicFestival.Checks`: offline regression checks.
- `Task3/MusicFestival.Evidence` and `Task3/WinForms.MySqlChecks`: verification harness source.
- `database/databasescheme.sql` and `database/sampledata.sql`: fresh database schema and sample data.
- `diagrams`: editable draw.io design files.
- [Setup and run instructions](README_SUBMISSION.txt).

## Requirements and quick start
Windows, .NET 8 SDK and Oracle MySQL 8.0.16+ / 8.4. Restore NuGet packages, run the schema script followed by the sample-data script on a fresh database, then run the console or WinForms launcher from `Task3`.

```powershell
cd Task3
dotnet build MusicFestival/MusicFestival.csproj -c Release
dotnet build MusicFestival.Desktop/MusicFestival.Desktop.csproj -c Release
.\Run-Local.ps1
# or: .\Run-Desktop.ps1
```

The launchers default to `127.0.0.1:3307` and `comp1551_festival`; enter local application credentials privately. No password is included. To practise without MySQL, use `.\Run-Desktop.ps1 -Demo` (temporary in-memory data).

## Demonstration
[Console and Windows Forms video (23:09)](https://drive.google.com/file/d/1I_ivVHDHFlPBE_5H88Xai0UOR8jzCGbA/view)

## Verification and provenance
The source and SQL match the prepared submission ZIP. Packaging verification on 5 December 2026 built five projects with no warnings or errors; offline checks passed 347 console assertions, 44 WinForms assertions and 47 presentation/control assertions. These packaging checks did not access MySQL and do not replace the historical live database evidence in the report.

Existing AI acknowledgements, original comments and dated historical notes are retained. See the report and the original LEARNING/README documents for their scopes and limitations.
