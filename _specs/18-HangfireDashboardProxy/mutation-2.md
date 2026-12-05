# Mutation check: 2

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 89.7% (killed 70, survived 8, no coverage 0, timeout 0)
outside the slice: 363 (not scored)

- Base: `c1f0670c9cc0`
- Threshold: 80%
- Report: `artifacts/mutation/2/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Cloudstrap.Hangfire.Proxy/HangfireDashboardProxyOptions.cs` lines 3-4, 19-21, 32, 34-35
- `src/Cloudstrap.Hangfire.Proxy/HangfireDashboardProxyOptionsValidator.cs` lines 1-127
- `src/Cloudstrap.Hangfire.Proxy/HostApplicationBuilderExtensions.cs` lines 5, 41, 57-65, 73-81, 92-105, 120-123, 129, 133-148, 161-185
- `src/Cloudstrap.Hangfire/DashboardOptionsComposer.cs` lines 7-8, 16-19, 21, 30-33
- `src/Cloudstrap.Hangfire/EndpointRouteBuilderExtensions.cs` lines 43-45, 69
- `src/Cloudstrap.Hangfire/HangfireDashboardOptions.cs` lines 41-54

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

## How the check was run

- Command: `node scripts/mutation-check.mjs --feature 18-HangfireDashboardProxy --slice 2 --base c1f0670c9cc0` (2026-12-05, final-review job `01M93BS4ZEP8KWV8GQJJCM9F0C`), with a temporary `src/Cloudstrap.Hangfire.Proxy/stryker-config.json` setting `"concurrency": 1`, removed after the run and not committed (the suite resets one SQL Server catalog per fixture). Because the base is the Slice 1 commit and HEAD now holds Slice 3, the mutated lines also include the `Cloudstrap.Hangfire` files Slice 3 changed; the score covers them too.
- First run (earlier, 86.3%): `Start_InvalidOption_FailureStatesTheExpectedForm` had been added to kill the two wording survivors on BR-3 (lines 33 and 41).
- Final review rerun (89.7%): `BuiltInPolicy_Registration_FollowsTheConsumerPolicy` was added. The built-in `Cloudstrap.HangfireDashboard` policy was already not registered when a consumer policy is set (the test passed on its first run, so it was never seen red: T-2), and it now kills the two survivors previously accepted at `HostApplicationBuilderExtensions.cs` lines 102 and 103. The other survivors above stay as classified.
