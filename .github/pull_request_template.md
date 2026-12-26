## What

<!-- One sentence: the single concern this PR handles. -->

## Roadmap step

- Step: <!-- e.g. 03, or 03a if the step was split — see docs/roadmap.md -->
- Base branch: <!-- main, or the previous part if the step was split -->

## Deliberately not in this PR

<!-- What's left for a later PR. -->

## Checklist

- [ ] One concern; at most 400 changed lines in `src/` + `tests/` (or labelled `size-exception` with the reason below)
- [ ] `dotnet build` passes with no warnings, and `dotnet test` passes
- [ ] `npm run lint` and `npm run typecheck` pass (if the web app changed)
- [ ] Only free MUI packages are used (no `*-pro` / `*-premium`)
- [ ] New user-owned entities implement `IUserOwned`, and isolation is tested
- [ ] No personal data, real statements, local paths or secrets in the diff
- [ ] Docs and diagrams are updated if behaviour or conventions changed
