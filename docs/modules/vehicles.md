# Module 3: Vehicles (future)

> **Draft.** This module is not planned yet. Requirements are confirmed in its own planning step after roadmap step 06 (see [../roadmap.md](../roadmap.md)).

Maintenance and running-cost history per vehicle. It will be added as a new slice folder (`Features/Vehicles/`) without touching the existing modules.

## Draft entities

- `Vehicle : IUserOwned`: nickname, make, model, year, registration (optional; treat it as personal data and never put real values in examples).
- `ServiceRecord : IUserOwned`: vehicle, date, mileage, type (service, MOT, tyres, repair), garage, cost, currency, notes.

## Ideas for later

- Reminders for upcoming service or MOT dates.
- Costs feeding into the yearly expense report.

The scope is confirmed in its own PR before any code is written.
