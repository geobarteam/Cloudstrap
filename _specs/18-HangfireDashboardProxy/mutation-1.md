# Mutation check: 1

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 96.2% (killed 25, survived 1, no coverage 0, timeout 0)
outside the slice: 0 (not scored)

- Base: `a04979cedc5c`
- Threshold: 80%
- Report: `artifacts/mutation/1/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Cloudstrap.Hangfire.Proxy/HangfireDashboardProxyOptions.cs` (whole file, new in the slice)
- `src/Cloudstrap.Hangfire.Proxy/HostApplicationBuilderExtensions.cs` (whole file, new in the slice)

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Cloudstrap.Hangfire.Proxy/HostApplicationBuilderExtensions.cs:69 Statement mutation` | survived | accepted | `options.ValidateOnStart()` removed: Slice 1 registers no validator for `HangfireDashboardProxyOptions`, so nothing fails at start either way; Slice 2 adds the validator (BR-3) and its start-failure tests will observe this line. |

## How the check was run

- Command: `node scripts/mutation-check.mjs --slice 1 --base a04979cedc5c --feature 18-HangfireDashboardProxy --files src/Cloudstrap.Hangfire.Proxy/HostApplicationBuilderExtensions.cs src/Cloudstrap.Hangfire.Proxy/HangfireDashboardProxyOptions.cs` (2026-12-05, job `01M92YY4JATVJ12V0VA78ZFKJ5`), with a temporary `src/Cloudstrap.Hangfire.Proxy/stryker-config.json` setting `"concurrency": 1`, removed after the run and not committed.
- Why `concurrency: 1`: the suite's fixture resets its SQL Server catalog (`CloudstrapHangfireProxyTests`) in `OneTimeSetUp`. With Stryker's default concurrency the parallel test sessions reset the same catalog under each other, and the runs were not trustworthy: every mutant's coverage was attributed to a single test case (a no-coverage and survivors on lines the other tests exercise), and behaviour-identical mutants (the null-guard removal, `RequiredRole != ""` with `ops`) came back "killed". Single-threaded, each mutant is covered by about ten tests and the results match the code.
- `--files`: the slice's other changed production files are demo code (`src/demo/Api/Program.cs`, `src/demo/BlazorWasm/Bff/Program.cs`); no test project of Pack values **Test projects** references a demo host in process, so Stryker cannot mutate them (as recorded for #17 Slice 4). The demo change is proven by the E2E test of the final review (AC-HP8).
- For the owner: either commit a `stryker-config.json` with `"concurrency": 1` for this package, or give the suite a catalog per test session, so the plain command gives this result.
