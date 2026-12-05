# Mutation check: 3

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 100% (killed 5, survived 0, no coverage 0, timeout 0)
outside the slice: 341 (not scored)

- Base: `42a5be7`
- Threshold: 80%
- Report: `artifacts/mutation/3/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Cloudstrap.Hangfire/DashboardOptionsComposer.cs` lines 7-8, 16-19, 21, 30-33
- `src/Cloudstrap.Hangfire/EndpointRouteBuilderExtensions.cs` lines 43-45, 69
- `src/Cloudstrap.Hangfire/HangfireDashboardOptions.cs` lines 41-54

## Survivors

None.
