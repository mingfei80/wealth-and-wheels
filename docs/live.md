# Running live on one laptop

The app runs as a Windows service, `WealthAndWheels`, at `https://wealth-wheels.localhost`. Only this laptop can open it. The plan is in the [roadmap](roadmap.md#live-on-one-laptop).

**Everything on this page is done by a person.** Agents write and test the scripts, but never run them against live.

| What | Where |
|---|---|
| The app | `C:\Program Files\WealthAndWheels`. Replaced by each new version. |
| Settings and sign-in keys | `C:\ProgramData\WealthAndWheels`. Only administrators and the service can open it. |
| Certificate | The certificate store of Windows, trusted on this laptop only. Its private key can't be exported. |
| The version from before | `C:\Program Files\WealthAndWheels.old` |
| Warnings and errors | The Windows event log |

There is no password in the settings: the service has its own Windows account, `NT SERVICE\WealthAndWheels`, and signs in to SQL Server with it.

## Set up, once

1. Install SQL Server 2025 Express. Its instance is called `.\SQLEXPRESS`, unless you choose another name. To try things out, a Developer edition works too (`-SqlServer '.'` for a default instance), but its license doesn't allow real use.
2. Open PowerShell with **Run as administrator**, in the folder of this repo. See what the script would do, then run it:

   ```powershell
   ./scripts/setup-live-service.ps1 -SqlServer '.\SQLEXPRESS' -WhatIf
   ./scripts/setup-live-service.ps1 -SqlServer '.\SQLEXPRESS'
   ```

The service isn't started yet: it has no app and no database.

## Put a new version live

Do this for the first version and for every later one. Stop the development app first. In PowerShell as administrator, on an up-to-date `main`:

```powershell
./scripts/deploy-live.ps1
```

1. It builds the app. The live app keeps running.
2. It shows the versions and the SQL of the database changes, and waits. **Read the SQL**, and look for lines that remove something. Anything but `yes` stops here, with nothing changed.
3. It stops the app, backs up the database, changes it, replaces the app and starts it. This takes a moment.
4. It checks that the app answers and can read its database.

The first time, it creates an empty database without accounts, so nobody can sign in until your data is copied there (step 24 of the roadmap).

If a step fails before the database or the app is changed, the version from before starts again by itself. Otherwise the script says so, and you choose: solve the problem and run it again, or go back.

## Go back

The version from before is kept in `C:\Program Files\WealthAndWheels.old`. As administrator:

```powershell
Stop-Service WealthAndWheels
Rename-Item 'C:\Program Files\WealthAndWheels' WealthAndWheels.failed
Rename-Item 'C:\Program Files\WealthAndWheels.old' WealthAndWheels
```

**Only if the deploy changed the database**, also restore the backup that the script named. Everything saved since then is lost. In SSMS:

```sql
USE master;
ALTER DATABASE wealthdb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
RESTORE DATABASE wealthdb FROM DISK = 'wealthdb-before-deploy-<date>-<time>.bak' WITH REPLACE, CHECKSUM;
ALTER DATABASE wealthdb SET MULTI_USER;
```

Then start the app with `Start-Service WealthAndWheels`, and delete the `WealthAndWheels.failed` folder. If the script stopped before it replaced the app, there is still a `WealthAndWheels.new` folder: skip the two `Rename-Item` lines.

## Later

- **See warnings and errors:** `Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = 'WealthAndWheels' } -MaxEvents 20`
- **The certificate lasts 5 years.** Run the setup script again in the last 60 days, then restart the service. The settings and keys are kept.
- **Change a setting:** edit `appsettings.json` in the settings folder as administrator, then restart the service.
- **Undo the setup:** `./scripts/setup-live-service.ps1 -Remove`. It removes the service and the certificate, and keeps the settings, the app and the database.
