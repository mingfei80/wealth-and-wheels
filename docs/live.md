# Running live on one laptop

The app runs as a Windows service, `WealthAndWheels`, at `https://wealth-wheels.localhost`. Only this laptop can open it. The plan is in the [roadmap](roadmap.md#live-on-one-laptop).

**Everything on this page is done by a person.** Agents write and test the scripts, but never run them against live.

| What | Where |
|---|---|
| The app | `C:\Program Files\WealthAndWheels`. Replaced by each new version. |
| Settings and sign-in keys | `C:\ProgramData\WealthAndWheels`. Only administrators and the service can open it. |
| Certificate | The certificate store of Windows, trusted on this laptop only. Its private key can't be exported. |
| Warnings and errors | The Windows event log |

There is no password in the settings: the service has its own Windows account, `NT SERVICE\WealthAndWheels`, and signs in to SQL Server with it.

## Set up, once

1. Install SQL Server 2025 Express. Its instance is called `.\SQLEXPRESS`, unless you choose another name.
2. Open PowerShell with **Run as administrator**, in the folder of this repo. See what the script would do, then run it:

   ```powershell
   ./scripts/setup-live-service.ps1 -SqlServer '.\SQLEXPRESS' -WhatIf
   ./scripts/setup-live-service.ps1 -SqlServer '.\SQLEXPRESS'
   ```

3. When the live database exists (steps 22 and 24 of the roadmap), let the service use it. In SSMS:

   ```sql
   CREATE LOGIN [NT SERVICE\WealthAndWheels] FROM WINDOWS;
   USE wealthdb;
   CREATE USER [NT SERVICE\WealthAndWheels] FOR LOGIN [NT SERVICE\WealthAndWheels];
   ALTER ROLE db_datareader ADD MEMBER [NT SERVICE\WealthAndWheels];
   ALTER ROLE db_datawriter ADD MEMBER [NT SERVICE\WealthAndWheels];
   ```

   It can read and write data, but not change tables: a person applies the migrations.

The service isn't started yet. That needs the app and the database, which come with the deploy script (step 22).

## Later

- **See warnings and errors:** `Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = 'WealthAndWheels' } -MaxEvents 20`
- **The certificate lasts 5 years.** Run the setup script again in the last 60 days, then restart the service. The settings and keys are kept.
- **Change a setting:** edit `appsettings.json` in the settings folder as administrator, then restart the service.
- **Undo the setup:** `./scripts/setup-live-service.ps1 -Remove`. It removes the service and the certificate, and keeps the settings, the app and the database.
