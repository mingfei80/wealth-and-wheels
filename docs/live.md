# Running live on one laptop

The app runs as a Windows service, `WealthAndWheels`, at `https://wealth-wheels.localhost`. Only this laptop can open it. The plan is in the [roadmap](roadmap.md#live-on-one-laptop).

**Everything on this page is done by a person.** Agents write and test the scripts, but never run them against live.

| What | Where |
|---|---|
| The app | `C:\Program Files\WealthAndWheels`. Replaced by each new version. |
| Settings and sign-in keys | `C:\ProgramData\WealthAndWheels`. Only administrators and the service can open it. |
| Certificate | The certificate store of Windows, trusted on this laptop only. Its private key can't be exported. |
| The version from before | `C:\Program Files\WealthAndWheels.old` |
| Nightly backups | `C:\ProgramData\WealthAndWheels\backups`. Only administrators, SQL Server and the person who set it up can open it. |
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

## Copy your data to live, once

Do this after the setup and before the first deploy. A copy has everything: the accounts to sign in with, approvals, locked years, company events and typed prices. Importing the broker files again would lose those.

1. Start the **development** app and note the figures on Summary and History.
2. Back up the development database, and **enter nothing in it after this**:

   ```powershell
   ./scripts/backup-dev-database.ps1 -Folder <folder outside the repo>
   ```

3. In PowerShell as administrator, with the file that step 2 named:

   ```powershell
   ./scripts/copy-to-live.ps1 -BackupFile <file>
   ```

   It stops if live already has a database. It only goes one way: a database of SQL Server 2025 can't go back to the 2022 of development. So keep the backup file.
4. Deploy (below), open `https://wealth-wheels.localhost` and sign in as before.
5. Check that the top bar says **Live**, and that the figures are the same. Those with live prices may have moved.
6. Turn on the [nightly backup](#back-up-every-night).

**From then on, enter real data only where the top bar says Live.** The development database keeps its old copy, which is still real data.

## Put a new version live

Do this for the first version and for every later one. Stop the development app first. In PowerShell as administrator, on an up-to-date `main`:

```powershell
./scripts/deploy-live.ps1
```

1. It builds the app. The live app keeps running.
2. It shows the versions and the SQL of the database changes, and waits. **Read the SQL**, and look for lines that remove something. Anything but `yes` stops here, with nothing changed.
3. It stops the app, backs up the database, changes it, replaces the app and starts it. This takes a moment.
4. It checks that the app answers and can read its database.

If live has no database, it creates an empty one without accounts, so nobody can sign in. That is why you copy your data first.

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

## Back up every night

Once, after the first deploy, in PowerShell as administrator:

```powershell
./scripts/backup-live.ps1 -Register
```

Windows Task Scheduler then makes a backup every day at 21:00 (`-At 19:30` for another time), and the script makes the first one at once. If the laptop is off or asleep, the backup is made when it is on again.

**Each backup is really restored**, into a temporary database next to live, and checked for damage. Only then does it count as a backup, and only then are old ones removed. Backups are kept for 30 days, and the first of each month for a year.

- **See the last results:** `Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = 'WealthAndWheels'; Id = 100, 101 } -MaxEvents 5`. 100 is a good backup, 101 a failed one. **Look now and then:** nothing else tells you when it fails.
- **After a change to the script,** run `-Register` again. The task uses its own copy.
- **Stop it:** `./scripts/backup-live.ps1 -Unregister`. The backups are kept.

### Keep an encrypted copy off the laptop

The nightly backups are lost when the laptop is lost, stolen or broken. So copy one to a USB drive or a cloud folder, for example each week and after each import. A backup has everything in it and isn't encrypted, so **never copy the `.bak` file itself.**

1. Once: install [7-Zip](https://www.7-zip.org/) (free), and choose a long passphrase. Keep it in a password manager, or on paper away from the laptop. **Without it, nobody can open the copy.**
2. Encrypt the newest backup. 7-Zip asks for the passphrase twice:

   ```powershell
   $newest = Get-ChildItem 'C:\ProgramData\WealthAndWheels\backups\*.bak' | Sort-Object Name | Select-Object -Last 1
   & 'C:\Program Files\7-Zip\7z.exe' a -mhe=on -p "<USB or cloud folder>\$($newest.BaseName).7z" $newest.FullName
   ```

3. Check that the copy opens: `& 'C:\Program Files\7-Zip\7z.exe' t '<the .7z file>'`. It should end with "Everything is Ok".

### Restore a backup

Everything saved after the backup is lost. For an encrypted copy, first extract the `.bak` with 7-Zip into the backups folder, because SQL Server can read files there. On a new laptop, do [Set up, once](#set-up-once) first. Then stop the app with `Stop-Service WealthAndWheels`, and in SSMS:

```sql
USE master;
ALTER DATABASE wealthdb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;  -- leave out if there is no wealthdb
RESTORE DATABASE wealthdb FROM DISK = 'C:\ProgramData\WealthAndWheels\backups\<file>.bak' WITH REPLACE, CHECKSUM;
ALTER DATABASE wealthdb SET MULTI_USER;
```

Then run `./scripts/deploy-live.ps1`: it lets the service use the restored database, and starts the app.

## Later

- **See warnings and errors:** `Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = 'WealthAndWheels' } -MaxEvents 20`
- **The certificate lasts 5 years.** Run the setup script again in the last 60 days, then restart the service. The settings and keys are kept.
- **Change a setting:** edit `appsettings.json` in the settings folder as administrator, then restart the service.
- **Undo the setup:** `./scripts/setup-live-service.ps1 -Remove`. It removes the service and the certificate, and keeps the settings, the app and the database.
