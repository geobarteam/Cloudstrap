# Mutation check: 2

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 86.3% (killed 63, survived 10, no coverage 0, timeout 0)
outside the slice: 22 (not scored)

- Base: `c1f0670c9cc0`
- Threshold: 80%
- Report: `artifacts/mutation/2/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Cloudstrap.Hangfire.Proxy/HangfireDashboardProxyOptions.cs` lines 3-4, 19-21, 32, 34-35
- `src/Cloudstrap.Hangfire.Proxy/HangfireDashboardProxyOptionsValidator.cs` (whole file, new in the slice)
- `src/Cloudstrap.Hangfire.Proxy/HostApplicationBuilderExtensions.cs` lines 5, 41, 57-65, 73-81, 92-105, 120-123, 129, 133-148, 161-185

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Cloudstrap.Hangfire.Proxy/HangfireDashboardProxyOptionsValidator.cs:26 Statement mutation` | survived | accepted | `ArgumentNullException.ThrowIfNull(options)` removed: the options framework never passes `null` to a validator, so no host can reach it; kept as the guard every validator in the repo has. |
| `src/Cloudstrap.Hangfire.Proxy/HangfireDashboardProxyOptionsValidator.cs:44 Conditional (false) mutation` | survived | equivalent | Always `Fail(failures)`: with no failure the list is empty, and `OptionsFactory` throws only when the collected failure messages are non-empty, so a valid configuration still starts (every valid front door in the suite runs with this mutant). |
| `src/Cloudstrap.Hangfire.Proxy/HangfireDashboardProxyOptionsValidator.cs:82 String mutation` | survived | accepted | Message wording before the named missing call: BR-4 requires the message to name `AddCloudstrapProxy` (line 83, killed); this part names the package method, guidance only. |
| `src/Cloudstrap.Hangfire.Proxy/HangfireDashboardProxyOptionsValidator.cs:84 String mutation` | survived | accepted | Message tail pointing at `MapCloudstrapProxy`: guidance beyond what BR-4 requires the message to name. |
| `src/Cloudstrap.Hangfire.Proxy/HangfireDashboardProxyOptionsValidator.cs:119 String mutation` | survived | accepted | Reserved-id message wording after the id: BR-5 requires the id (line 118, killed); this part names the package method, guidance only. |
| `src/Cloudstrap.Hangfire.Proxy/HangfireDashboardProxyOptionsValidator.cs:120 String mutation` | survived | accepted | Reserved-id message tail pointing at `Cloudstrap:Hangfire:Proxy`: guidance beyond what BR-5 requires. |
| `src/Cloudstrap.Hangfire.Proxy/HangfireDashboardProxyOptionsValidator.cs:124 Conditional (false) mutation` | survived | equivalent | Same as line 44: an empty failure list does not fail options validation, so the outcome is identical for every input. |
| `src/Cloudstrap.Hangfire.Proxy/HostApplicationBuilderExtensions.cs:77 String mutation` | survived | accepted | Second-call message tail naming the options section: BR-4 requires the method name (line 76, killed); guidance only. |
| `src/Cloudstrap.Hangfire.Proxy/HostApplicationBuilderExtensions.cs:102 String mutation` | survived | accepted | `(AuthorizationPolicy != "")`: the only change is that the built-in `Cloudstrap.HangfireDashboard` policy is also registered when a consumer policy is set; the route still uses the consumer policy (AC-HP4 passes), so no request outcome changes, only an unused registered policy. |
| `src/Cloudstrap.Hangfire.Proxy/HostApplicationBuilderExtensions.cs:103 Block removal mutation` | survived | accepted | Same as line 102: removing the early return registers the unused built-in policy next to the consumer one; the route keeps the consumer policy. |

## How the check was run

- Command: `node scripts/mutation-check.mjs --feature 18-HangfireDashboardProxy --slice 2 --base c1f0670c9cc0` (2026-12-05, job `01M932P7ABZF4A3JECW7T4A0G7`), with a temporary `src/Cloudstrap.Hangfire.Proxy/stryker-config.json` setting `"concurrency": 1`, removed after the run and not committed (the same reason as Slice 1: the suite resets one SQL Server catalog per fixture). The first run at the default concurrency reported 10 mutants without coverage on lines the tests do execute (the path, the missing-proxy and the second-call failures).
- After the first single-threaded run (83.6%, 12 survivors) `Start_InvalidOption_FailureStatesTheExpectedForm` was added: BR-3 requires the message to name the expected form, and the two string survivors on that wording (lines 33 and 41) are now killed.
