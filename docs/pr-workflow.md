# PR workflow

## Rules

1. **One PR at a time.** Each PR is one roadmap step ([roadmap.md](roadmap.md)), branched from `main`, and merged before the next one starts.
2. **One concern per PR.** For example "add AppDbContext with the user filter", not "database + auth + UI".
3. **Size budget: at most 400 changed lines** (additions + deletions) under `src/` and `tests/`.
   - **Not counted:** EF `Migrations/`, `src/web/src/api/generated/`, `package-lock.json`, `*.Designer.cs`, and everything outside `src/` and `tests/` (docs, config, CI).
   - Enforced by the `pr-size` GitHub Action ([../.github/workflows/pr-size.yml](../.github/workflows/pr-size.yml)).
   - A deliberate exception needs the `size-exception` label and a sentence in the PR description explaining why.
4. **Too big? Split the step.** Step `03` becomes `03a`, `03b`, ... on branches `database-a`, `database-b`.
   - Each part is based on the previous part.
   - Each part must build and pass its tests on its own.
   - Merge from the bottom up (`03a` first).
5. **Branch name:** the step's short name from the roadmap (e.g. `database`).
6. **PR description:** fill in the template.

## Definition of done

- `dotnet build` passes with no warnings (warnings are errors).
- `dotnet test` passes.
- `npm run lint` and `npm run typecheck` pass, if the web app changed.
- Docs are updated if behaviour or conventions changed.
- No personal data or secrets in the diff (see [AGENTS.md](../AGENTS.md)).
