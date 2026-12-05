# Spec: Localization setup — `Cloudstrap.Localization` (extraction deliverable #24)

## Status

- 2026-12-05: written on the job branch `zyggy/01M932DMMX5VX5HF5ND0W76VXG` from `main` @ `8f3f4ab` (unattended job `01M932DMMX5VX5HF5ND0W76VXG`: the job may not create or switch branches). The spec branch `feature/localization` from `origin/dev` is created when the owner approves; this file moves there.
- 2026-12-05: investigation done (unattended: no interview was held, so every open question carries a recommendation). The reference repository was read; nothing was built or run (the job has no build tool), so every statement about framework behavior below is marked as recalled where it was not read in this repository.
- 2026-12-05: spec written as a **Draft** on the recommended answers. Not approved: Q-1…Q-11 wait for the owner. Critic run, one pass: verdict "not ready, 2 blocking" (report `artifacts/24-Localization-critic-report.md`, ignored by git, so listed here). (1) The open questions Q-1…Q-9 change behavior and are unanswered: stands until the owner answers, the security ones (Q-1…Q-4) first. (2) AC-LOC4's second case named no expected value: worked in (a named provider and culture, and the unsupported case). Improvements worked in: the cookie name's reader wiring stated as Slice 3's; `returnUrl` under a path base (AC-LOC9) and the encoded-slash and app-relative forms (BR-6, AC-LOC7); Slice 1's behavior without `SupportedCultures`; the surface tripwire extended in Slice 3; the demo's view localizer named. Not followed: folding Slice 2 into Slice 1 (a start failure and a served request are two outcomes, as in #18), and cutting the Findings (left for the owner's answers).
- 2026-12-05: continued on the job branch `zyggy/01M934S7ZP4G22Z15GJ2944HW9` (unattended job `01M934S7ZP4G22Z15GJ2944HW9`, spec only, nothing built or run). Q-1…Q-11 **decided**: the owner's assistant (Zyggy, Central), on the owner's instruction of 2026-12-05, takes the recommended answer on every one, with two notes (Q-3, Q-4) recorded with the answers. The recalled framework facts of finding 9 became F-1…F-10, each proved by a test in Slice 1's first step before anything depends on it (AC-LOC14). Critic run on the result, one pass: verdict "NOT READY, 3 blocking" (report `artifacts/24-Localization-critic-report.md`, ignored by git, so listed here). (1) The framework-fact tests break testing rule R-2 and the slice order: this contradicts the instruction that asked for them, so it is the new open question **Q-13**, with a recommendation; the Draft stays on the instruction. (2) BR-6 rested on an unnamed framework check that a recalled fact could flip in mid-slice: worked in — the package defines "local" itself, in Behavior, and F-8 and F-9 are no longer leaned on. (3) Slice 3 too large: worked in — split into Slice 3 (the switch with its security rules and path base) and Slice 4 (the cookie settings); AC-LOC9 and AC-LOC11 were cut accordingly and AC-LOC15, AC-LOC16 added. Improvements worked in: the Scaffold rows of the final review, Slice 2's human check, the unproven `Secure` cookie over loopback HTTP named as a stop. Not followed: cutting Status, Findings and the decided questions, and moving the test and file names out of the Findings (left as the record until the owner approves); splitting AC-LOC2's row. Also open: **Q-12** (F-7 cannot be proved in process). Still a **Draft**: not approved; Q-12 and Q-13 wait for the owner, neither changes the package's behavior.
- 2026-12-05: Q-12 decided on the recommended answer (no test for invariant-globalization mode; the README makes no claim about it). Q-13 decided against the recommendation: no exception to testing rule R-2. Central withdraws its earlier instruction to prove the recalled framework facts with separate tests first, because the repository's own testing rules take precedence. The separate fact tests, AC-LOC14 and Slice 1's "first step" are removed; F-1…F-10 stay in Findings, marked "recalled, not verified"; the Scaffold of Slice 1 says what the builder does when an outer test shows a fact wrong.
- 2026-12-05: approved. The owner instructed Zyggy (Central) on 2026-12-05 to approve and coordinate the remaining extraction deliverables; Q-1 to Q-13 are decided, after two critic passes.

## Goal

A developer of a multilingual ASP.NET Core application (MVC, Blazor Server, API or BFF host) lists the supported cultures in one `Cloudstrap:Localization` section and gets, with one registration call and one pipeline call, validated request-culture negotiation and the resource-path convention on stock ASP.NET Core localization; with one more opt-in call a visitor can switch language through a hardened endpoint that remembers the choice in the culture cookie.

## Findings

Sources read: `docs/extraction-backlog.md` §24 and Porting rules; `_specs/Cloudstrap.md` (Decisions Made "Localization", the package-map row, the De-NIHDI-fication Checklist); the history specs `_specs/6-MvcBootstrap.md`, `_specs/12-BlazorServerHelpers.md` (D-8), `_specs/13-BlazorWasmHelpers.md` (finding 6, D-1, D-9, DL-4), `_specs/4-ConfigKeyVaultHttpExtensions.md` (the cut Extensions→Localization edge); the #21 Draft on `origin/feature/cookie-consent`; in this repository `src/Cloudstrap.Mvc/` (`WebApplicationBuilderExtensions.cs`, `WebApplicationExtensions.cs`, `MvcPipelineOptions.cs`, `CloudstrapMvcConfigurator.cs`, the `.csproj`), `src/Cloudstrap.Core/ServiceCollectionExtensions.cs`, the pipeline-option types of `Cloudstrap.WebApi` and `Cloudstrap.BlazorServer`, `src/demo/Mvc/` (all files), the E2E `MvcHostTests.cs` and `Infrastructure/PageTestBase.cs`, `Cloudstrap.Mvc.Tests` (`Infrastructure/MvcTestHost.cs`, `PackageSurfaceTests.cs`), `Cloudstrap.BlazorWasm.Tests/PackageSurfaceTests.cs`, `.claude/spec-driven.json`, `.claude/rules/testing-for-agents.md`. In the reference repository (read-only, `D:\source\Nihdi-Core-Configuration\Nihdi-Core-Configuration\`): every hit of a search for localization, culture and language-switch terms over the whole repository, and the files they point to — `src\Nihdi.Core.Configuration.BlazorWasm\Extensions\WebAssemblyHostExtensions.cs` and its tests, `…BlazorWasm\Extensions\WebAssemblyHostBuilderExtensions.cs`, `src\Nihdi.Core.Configuration.Common\Extensions\ApplicationBuilderExtensions.cs`, `…BlazorServer\Extensions\WebApplicationExtensions.cs` and `WebApplicationBuilderExtensions.cs`, `…Mvc\Extensions\WebApplicationBuilderExtensions.cs`, `…CookieConsent\wwwroot\…lib.module.js`, and the test applications `src\Test\WasmTestProject\` (`Host\Wasm\Program.cs`, `Presentation\Shared\Components\CultureSelector.razor`, the Wasm host `.csproj`), `src\Test\TestProject\…\CultureSelector.razor`, `src\Test\MVC\WebApplication1\Views\Shared\` (`_Layout.cshtml`, `Components\LanguageSelectorWidget\RenameToDefault.cshtml`).

1. **The source of the localization feature is not in the reference repository.** `Nihdi.AspNetCore.Localization` 10.0.3 is an internal NuGet package referenced by `Nihdi.Core.Configuration.Common.csproj:33`; the repository holds only its compiled assembly in `bin` folders. It was not decompiled. Its surface is known only from its call sites (finding 2). Which configuration keys it read, which cultures it defaulted to, which providers it used and in which order are **not known**: a search of the source tree for culture names and culture settings found none in any `appsettings` file (Q-10).
2. **What the source material shows, and the verdict per feature** (backlog Porting rules):

   | Source feature (where seen) | Verdict | Target | Why |
   |---|---|---|---|
   | `AddNihdiLocalization(IConfiguration)` — registration, called by the MVC and both Blazor Server composites (`Mvc\…\WebApplicationBuilderExtensions.cs:70`, `BlazorServer\…\WebApplicationBuilderExtensions.cs:208, 279`) | **Redesign** | `AddCloudstrapLocalization` on `IServiceCollection`: binds `Cloudstrap:Localization`, validates on start, configures stock `RequestLocalizationOptions` and stock `AddLocalization` | The founding spec's decision (thin layer over stock, no engine). The shape changes: options pattern instead of a configuration parameter, no hidden call from a composite (#6, #12 D-8). |
   | `UseNihdiRequestLocalization()` — middleware, placed by the source composites after routing and before CORS and authentication (`Common\…\ApplicationBuilderExtensions.cs:99`, `BlazorServer\…\WebApplicationExtensions.cs:133`) | **Redesign** | `UseCloudstrapLocalization` on `IApplicationBuilder`, over stock `UseRequestLocalization`, placed by the consumer in a composite's hook | The middleware is stock; the call keeps the `UseCloudstrap<Feature>` convention and fails loud when the registration is missing (Q-9 covers whether the wrapper earns its place). |
   | Language-switch endpoint `Localization/SetLanguage?culture=…&returnUrl=…` (an MVC controller inside the internal package; called by `TestProject\…\CultureSelector.razor:54` and the MVC widget view, line 18) | **Redesign** (Q-1) | opt-in `MapCloudstrapCultureEndpoint`, a minimal-API endpoint with a validated culture, a local-only redirect and a hardened cookie | Every multilingual server-rendered application needs it, and its two pitfalls are security pitfalls (open redirect, a cookie written from request input). A controller would force MVC on API and Blazor hosts; an endpoint does not. |
   | `LanguageSelectorWidget` view component / tag helper, `LanguageSelectionModel`, the static asset `css/LanguageSelectorWidget.css` (`WebApplication1\Views\Shared\_Layout.cshtml:33`, `RenameToDefault.cshtml`) | **Drop** | — (the demo shows the few lines of markup) | A list of links styled by the enterprise design; markup and styling are the application's. Shipping it needs an MVC view component, a Razor component for Blazor and static assets, for five lines a consumer writes once. |
   | `CultureSelector.razor`, both variants (test applications only) | **Drop** | — | Application code in the source's test beds, never part of a shipped package. |
   | `WebAssemblyHostExtensions.ApplyStoredCultureAsync(storageKey = "culture")` — reads the culture from browser `localStorage` and sets the default thread cultures (`BlazorWasm\Extensions\WebAssemblyHostExtensions.cs`; deferred to #24 by #13 D-9 / DL-4) | **Drop from the package; documented recipe** (Q-5) | a README section | See finding 6. |
   | The hidden `AddLocalization()` in the WASM composite | **Drop** | — | Already dropped by #13 D-1. |
   | The cookie-consent script reading `.AspNetCore.Culture` (`CookieConsent\wwwroot\…lib.module.js`) | not #24's | #21 | The #21 Draft replaces the cookie parsing with the current UI culture where the component renders, so no contract on the cookie's name or format exists between #21 and #24. |
3. **Nothing of the feature exists in Cloudstrap today.** No `src/Cloudstrap.Localization` folder, no localization registration in any package (the BlazorWasm composite is tested to register none: `CompositeRegistrationTests.AddCloudstrapBlazorWasmServices_RegistersNoLocalization`), no localized text in any demo application. Three READMEs point at this deliverable: `src/Cloudstrap.Mvc/README.md:231`, `src/Cloudstrap.BlazorWasm/README.md:127`, `src/Cloudstrap.BlazorServer/README.md:158`.
4. **No new package reference is needed.** Stock localization (`Microsoft.AspNetCore.Localization`, `Microsoft.Extensions.Localization`) is part of the `Microsoft.AspNetCore.App` shared framework, which shipped packages reference with a `FrameworkReference` (`src/Cloudstrap.Mvc/Cloudstrap.Mvc.csproj:20`). No localization package is pinned in `src/Directory.Packages.props`, and none has to be.
5. **The composites leave room for the middleware.** `UseCloudstrapMvc`, `UseCloudstrapWebApi` and the Blazor Server pipeline each carry `BeforeRouting`, `BeforeAuthorization` and `BeforeEndpoints` hooks of type `Action<IApplicationBuilder>` and a `ConfigureEndpoints` hook (`MvcPipelineOptions.cs`, `WebApiPipelineOptions.cs`, `BlazorServerPipelineOptions.cs`); `AddCloudstrapMvc` carries an `IMvcBuilder` hook for `AddViewLocalization` (`CloudstrapMvcConfigurator.cs`). So `UseCloudstrapLocalization` on `IApplicationBuilder` fits `BeforeRouting` (the stock query-string, cookie and header providers need no route data) and no composite has to change. In `UseCloudstrapMvc` the exception handler sits before that hook; whether the re-executed error page is localized was not run and is not claimed.
6. **The WASM stored-culture helper cannot live in this package, and its evidence is thin.** (i) `Cloudstrap.Localization` needs the `Microsoft.AspNetCore.App` framework reference; a browser-hosted WASM project cannot reference such a package, so the helper would need `Cloudstrap.BlazorWasm` or a new package. (ii) `Cloudstrap.BlazorWasm.Tests/PackageSurfaceTests.cs` (lines 127–147) is a tripwire against any type or member named `Localization` or `Culture` in `Cloudstrap.BlazorWasm` (#13 D-1, D-9). (iii) The only call sites are the source's own test application (`WasmTestProject\…\Program.cs:51`, `CultureSelector.razor`); no production consumer is known, and no Cloudstrap demo localizes its WASM client. (iv) The helper is the eight-line recipe of Microsoft's Blazor globalization documentation, and it needs consumer-side MSBuild globalization properties to work at all (`BlazorWebAssemblyLoadAllGlobalizationData` in the source's Wasm host project). (v) As written it passes the stored string straight to `new CultureInfo(…)`: a tampered or stale `localStorage` value throws at start, and the value is never checked against a supported list.
7. **The options type cannot be named `LocalizationOptions`.** The repository's `<Feature>Options` convention collides with stock `Microsoft.Extensions.Localization.LocalizationOptions`; `CloudstrapMvcOptions` is the precedent for the prefixed name `CloudstrapLocalizationOptions`.
8. **`Cloudstrap.Core` is not needed.** The backlog lists "Depends on 1"; the feature needs nothing of `Cloudstrap.Core`: its options bind their own section and are validated with the stock `IValidateOptions` + `ValidateOnStart` pattern that Core itself uses (`ServiceCollectionExtensions.cs`), and the path base is read from the request. The backlog's rule "`Cloudstrap.Extensions` must not depend on it" is kept either way (Q-8).
9. **Framework facts the spec rests on — recalled, not verified.** They cannot be checked by reading this repository and no separate test proves them (Q-13: testing rule R-2 forbids tests of framework behavior). They are listed with what leans on them under Behavior § Recalled framework facts (F-1…F-10; F-7 has no in-process proof and no test, Q-12; F-8 and F-9 are no longer leaned on since the critic's pass). The feature's own outer tests observe the ones that matter; when one fails because a fact is wrong, the builder stops (Scaffold, Slice 1). In short: the stock provider order; the stock culture cookie's name and value format; an unsupported culture is skipped, not an error; a specific culture falls back to its supported parent; the stock `ResourcesPath` is empty; the runtime rejects an unknown culture name when asked for predefined cultures only; invariant-globalization mode; the framework's local-URL check and what it accepts; how `~/` resolves in a local redirect; the configuration binder adds to a list property's default items.
10. **Test levels.** The integration test of this package boots a real ASP.NET Core host on TestServer with the package's public calls and asserts over HTTP, as `Cloudstrap.Mvc.Tests` does through `MvcTestHost`; a new `Cloudstrap.Localization.Tests` project needs its own small host and embedded test resources. The E2E level drives the demo MVC host on 5320 (`MvcHostTests`); `PageTestBase` opens the browser context without a locale, so the E2E test sets the language header itself.
11. **Risk areas touched**: public API (a new package); the language-switch endpoint is security-relevant (redirect target and cookie from request input, and its authorization posture, Q-2) and writes a cookie that holds a user preference (Q-4). No auth code, no shared contract, no new or updated `PackageReference`. No Aspire overlap: Aspire ServiceDefaults configure no localization.
12. **Deliberate differences from the source** (as far as the source is known): no default cultures (the list is required); the switch endpoint is opt-in, at another route, on a hardened contract; no selector widget; the WASM helper is a recipe; the middleware is placed by the consumer, not by a composite.

## Open questions

Q-1…Q-13 are **decided on 2026-12-05**: the owner's assistant (Zyggy, Central), on the owner's instruction of 2026-12-05, takes the recommended answer on every one except Q-13. Each keeps its options for the record, with the decision at its end. ⚠️ marks the security-relevant ones. No interview was held; the spec is approved (Status).

- [x] **Q-1 ⚠️ — the language-switch endpoint: in the package, or a recipe?** (a) **Recommended**: opt-in `MapCloudstrapCultureEndpoint` (Slice 3) — the source had the feature, every multilingual server-rendered application writes it, and the open-redirect and cookie rules are worth owning once. (b) Not shipped: the README shows the stock recipe; Slice 3 and Q-2…Q-4 disappear, and the demo carries its own endpoint. → **Decided 2026-12-05: (a).**
- [x] **Q-2 ⚠️ — who may call the endpoint.** (a) **Recommended**: the endpoint carries no authorization metadata of its own, so the host's policies decide (under a fallback policy that requires a signed-in user, an anonymous visitor is challenged); the call returns the endpoint convention builder and the README shows `.AllowAnonymous()` for a host that lets visitors choose a language before signing in. A library does not open a hole in a fallback policy silently. (b) Anonymous by default: friendlier (language choice on a landing or sign-in page is the common case, and the endpoint changes nothing but a validated preference), but it bypasses the host's fallback policy without the consumer writing it. → **Decided 2026-12-05: (a).**
- [x] **Q-3 ⚠️ — verb.** (a) **Recommended**: `GET` with query parameters, as the source and Microsoft's Blazor guidance do, so a plain link and a Blazor forced navigation work. The price is a cross-site request that can change a visitor's language among the supported ones — a nuisance, no data or privilege involved; the response is marked not cacheable. (b) `POST` with antiforgery validation: no cross-site switching, but every selector becomes a form and the host must have antiforgery services. → **Decided 2026-12-05: (a), with a note:** because the endpoint changes state on a `GET`, the open-redirect rule (BR-6) and the cookie-injection rule (BR-7) stay hard acceptance criteria with tests (AC-LOC7, AC-LOC8, every class each rule names): neither may be weakened, merged away or downgraded to a README remark by a later amendment (Constraints).
- [x] **Q-4 ⚠️ (personal data) — the culture cookie written by the endpoint.** (a) **Recommended**: name `.AspNetCore.Culture` (the stock name, so the stock reader needs no setting), `Secure` always, `HttpOnly`, `SameSite=Lax`, path = the request's path base, lifetime 365 days, and marked essential — a language choice the visitor makes explicitly is a user-interface preference, the kind generally treated as exempt from consent; the README says the legal call is the consumer's and how to turn `IsEssential` off. Name, lifetime, secure policy, `HttpOnly` and `IsEssential` are settings. (b) Not essential by default: under a consent-gating stock cookie policy the switch then silently does nothing until consent. (c) Not `HttpOnly` by default, so client script (a WASM client, Q-5's recipe) can read it. → **Decided 2026-12-05: (a), with a note:** the cookie is marked essential **only because** it stores a preference the visitor explicitly chose (it is written by nothing but the visitor's own switch), and the README must say so in those terms, next to the `IsEssential` setting (Constraints; Scaffold Slice 3).
- [x] **Q-5 — the BlazorWasm stored-culture helper** (finding 6; #13 D-9 deferred it here). (a) **Recommended**: not shipped in v1; the `Cloudstrap.Localization` README carries a short "Blazor WebAssembly client" section (the Microsoft recipe, with the value checked against a supported list) and `Cloudstrap.BlazorWasm`'s README points to it — call-site evidence is one test application. (b) Ship a hardened `ApplyStoredCultureAsync` in `Cloudstrap.BlazorWasm`: amends #13's D-1/D-9 and its tripwire test. (c) A new WASM-compatible package: amends the founding spec's package map, which only the owner does. → **Decided 2026-12-05: (a).**
- [x] **Q-6 — default negotiation order.** (a) **Recommended**: the culture cookie, then `Accept-Language`; the query-string provider is off unless listed in `Providers` — a URL parameter that changes the language of any page is a development convenience more than a production default, and the switch endpoint covers deliberate switching. (b) The stock order (query string, cookie, header): no difference from stock to explain. → **Decided 2026-12-05: (a).**
- [x] **Q-7 — supported cultures are required.** (a) **Recommended**: no default list; a host that calls `AddCloudstrapLocalization` without `SupportedCultures` fails start naming the key (the source's enterprise defaults, whatever they were, do not carry over). (b) Default to the host's current culture only: starts without configuration, but negotiates nothing and hides the missing section. → **Decided 2026-12-05: (a).**
- [x] **Q-8 — project references.** (a) **Recommended**: `Cloudstrap.Localization` references no other Cloudstrap package (finding 8); the backlog's "Depends on 1" becomes "none". (b) Reference `Cloudstrap.Core` and call `AddCloudstrapCore`, as the composites do — nothing in this feature uses it. → **Decided 2026-12-05: (a).**
- [x] **Q-9 — `UseCloudstrapLocalization`, or stock `UseRequestLocalization` in the README?** (a) **Recommended**: ship the call — one name pair with the registration, and it fails loud when the registration is missing instead of silently negotiating nothing. (b) No wrapper (Replace beats Redesign): the README tells the consumer to call the stock middleware; the missing-registration guard is lost. → **Decided 2026-12-05: (a).**
- [x] **Q-10 — the internal package's source.** **Recommended**: accept that it was not read (finding 1); when a behavior of it matters to the owner (its default cultures, its configuration keys, its provider order, anything the call sites do not show), the owner names it before approval. The spec does not depend on it. → **Decided 2026-12-05: the recommended answer** — accepted as not read; no behavior of it was named.
- [x] **Q-11 — demo host.** (a) **Recommended**: `Cloudstrap.Demo.Mvc` (5320) — server-rendered views show a localized text and a formatted date with no sign-in, and the source's own evidence is an MVC and a server-rendered selector. Its `Program.cs` grows from two calls to about fifteen lines and its README's "nothing else" claim is reworded. (b) `Cloudstrap.Demo.BlazorServer` (5340): needs the IdP and a sign-in for every check. → **Decided 2026-12-05: (a).**

Raised on 2026-12-05 by the continuation job, decided the same day:

- [x] **Q-13 — the framework-fact tests against the testing guideline** (critic finding 1, blocking). The instruction for this spec was: prove each recalled fact with a test, as Slice 1's first step, before anything depends on it. The critic reads that against `.claude/rules/testing-for-agents.md`: R-2 forbids tests of "framework or third-party behavior" and "a test that still passes with the feature removed", and the order says "a slice starts with its slice test". Options: (a) an explicit exception for this feature — the fact tests written first and committed. (b) The facts proved first by the same tests, then deleted before the slice gate. (c) No fact test at all. → **Decided 2026-12-05: no exception to R-2, against the recommendation (a).** Central withdraws its earlier instruction, because the repository's own testing rules take precedence. No separate fact tests, no AC-LOC14, no "first step" in Slice 1; F-1…F-10 stay in Findings as recalled, not verified; if an outer test fails because one of them is wrong, the builder stops, reports the fact and changes nothing else.

- [x] **Q-12 — the one framework fact a test in this suite cannot prove (F-7, invariant-globalization mode).** The mode is process-wide and read once at start, so no in-process test can switch it on. (a) **Recommended**: no test and no claim — nothing built leans on the fact; the README does not assert what such a host does, it only names invariant globalization as a thing to check when every culture fails BR-2, with a link to the runtime's documentation. (b) A child-process test. → **Decided 2026-12-05: (a).** No test for invariant-globalization mode; the README makes no claim about it.

## Behavior

On the decided answers (Q-1 a, Q-2 a, Q-3 a, Q-4 a, Q-5 a, Q-6 a, Q-7 a, Q-8 a, Q-9 a, Q-11 a).

**Entry points** (all in namespace `Cloudstrap.Localization`):

- `services.AddCloudstrapLocalization(configure?)` on `IServiceCollection` — binds `Cloudstrap:Localization` to `CloudstrapLocalizationOptions` (the delegate runs after the binding and wins), validates on start, calls stock `AddLocalization` with the resource path, and configures stock `RequestLocalizationOptions` from the validated options when they are first resolved (no eager read: a configuration source added after the call is still seen). Calling it again is safe. A consumer's own `services.Configure<RequestLocalizationOptions>(…)` after the call runs later and has the final say: that is the override for everything this package gives no setting for (separate UI cultures, a custom provider, the response's `Content-Language`).
- `app.UseCloudstrapLocalization()` on `IApplicationBuilder` — adds stock request-localization middleware. The consumer places it: before routing in the usual case (`BeforeRouting` of a Cloudstrap composite). It registers nothing and reads nothing but the stock options.
- `endpoints.MapCloudstrapCultureEndpoint(pattern = "/culture/set")` on `IEndpointRouteBuilder`, opt-in, returns the endpoint convention builder — the language-switch endpoint (contract below).

**Options** `Cloudstrap:Localization`:

| Key | Default | Meaning |
|---|---|---|
| `SupportedCultures` | none — required | Culture names (`en`, `fr-BE`). Applied to both the culture (formatting) and the UI culture (resources). |
| `DefaultCulture` | the first of `SupportedCultures` | The culture when no provider yields a supported one. Must be in the list. |
| `Providers` | `Cookie`, `AcceptLanguage` | Ordered list of `QueryString`, `Cookie`, `AcceptLanguage`. A configured list replaces the default list, it is never added to it. |
| `ResourcesPath` | `Resources` | Passed to stock `AddLocalization`. An empty value restores the stock behavior (resources next to their type). |
| `Cookie:Name` | `.AspNetCore.Culture` | One setting for the stock cookie provider (reader) and the endpoint (writer). |
| `Cookie:LifetimeDays` | `365` | 1–400. |
| `Cookie:SecurePolicy` | `Always` | Stock `CookieSecurePolicy`. |
| `Cookie:HttpOnly` | `true` | |
| `Cookie:IsEssential` | `true` | Q-4. |

All `Cookie:` keys arrive with Slice 4, the reader's use of `Cookie:Name` included; until then the stock cookie name is read and Slice 3's endpoint writes the cookie with exactly the defaults of this table, not configurable. The keys other than `Name` affect only the endpoint. Until Slice 2 adds the rules, a host without `SupportedCultures` is not defined: Slice 1's tests and the demo always supply the list.

**The language-switch endpoint** — `GET {pattern}?culture={name}&returnUrl={path}`:

- `culture` must equal, ignoring case, one of `SupportedCultures`; the cookie is built from the configured entry, never from the request text.
- Success: `302`, `Cache-Control: no-store`, one `Set-Cookie` with the configured name, the stock value for that culture as both culture and UI culture, `max-age` = `LifetimeDays` × 86400, `path` = the request's path base or `/`, `samesite=lax`, `secure` and `httponly` per the settings.
- `returnUrl` is the path and query the browser shows (path base included), percent-encoded as a URL. It is followed only when it is **local**; in every other case the redirect goes to the path base root. The package decides this itself, on the value as the endpoint receives it (after query-string decoding), and leans on no framework check (critic finding 2; F-8 and F-9 are no longer leaned on). **Local** means all of: the value is not empty; every character is printable ASCII (no control character, nothing above U+007E); and it is either *rooted* — it starts with `/` and its second character, when there is one, is neither `/` nor `\` — or *app-relative* — it starts with `~/` and its third character, when there is one, is neither `/` nor `\`. Everything else is not local.
- A rooted value is sent back in `Location` unchanged; the path base is not interpreted, so a rooted path on the same origin outside the path base is followed as given. An app-relative value is sent back as the path base followed by the value without its `~`. A non-local value never reaches a response header.
- The endpoint has no authorization metadata of its own (Q-2).

**Culture and encoding.** The package formats no user-visible output. Culture names are compared ordinally, ignoring case; the cookie value is built by the stock helper from culture names; `max-age` is an integer of seconds; validation messages are English and culture-invariant.

### Recalled framework facts

The facts of finding 9 were recalled, never run, and are **not verified**: no separate test proves them (Q-13, testing rule R-2). The feature's outer tests observe the ones that matter. **A fact that proves false stops the builder** (Scaffold, Slice 1): it reports the fact and changes nothing else, and the spec is changed through `amend-spec` with the owner's approval; the column "If false" says where the change lands. A security rule is never weakened to fit a fact: when the framework does less than BR-6 or BR-7 need, the package does the rest itself.

| # | Fact (recalled, not verified) | What leans on it | Observed by | If false |
|---|---|---|---|---|
| F-1 | Stock `RequestLocalizationOptions` lists its providers in the order query string, cookie, `Accept-Language` | The `Providers` default as a stated difference from stock (Q-6) and the README sentence on it; the setup that replaces the list | AC-LOC1, AC-LOC2 | The README sentence and Q-6's wording; the package's own order does not change |
| F-2 | The stock culture cookie is named `.AspNetCore.Culture`; the stock helper writes `c=<culture>\|uic=<ui culture>` and the stock parser reads that value back | `Cookie:Name`'s default, AC-LOC6, the `fr\|uic=en` row of AC-LOC8 | AC-LOC6, AC-LOC8 | The default name and the cookie expectations of AC-LOC6 |
| F-3 | A culture from a provider that is not in the supported list (a garbled cookie value included) is skipped: the next provider, then the default, decides, and the request is served | BR-9, AC-LOC1, AC-LOC4's `de` provider | AC-LOC1, AC-LOC4 | BR-9 becomes the package's own work (a filtering step), not a stock behavior |
| F-4 | A specific culture falls back to its supported parent by default (`fr-BE` → `fr`), for the culture and the UI culture | AC-LOC1's `fr-BE` row, the first edge case | AC-LOC1 | The setup switches the fallback on explicitly, or the edge case changes |
| F-5 | The stock `ResourcesPath` is empty by default (resources are looked up next to their type) | The `ResourcesPath` row: "an empty value restores the stock behavior" | not observed | That sentence of the options table |
| F-6 | `CultureInfo.GetCultureInfo(name, predefinedOnly: true)` throws for a name the runtime's globalization data does not know and returns the culture for a known one | BR-2, AC-LOC5's `xx-notaculture` case | AC-LOC5 | BR-2's "known to the runtime" needs another check, or narrows to "well-formed" |
| F-7 | A host in invariant-globalization mode knows no culture but the invariant one | Nothing that is built: no test, no README claim (Q-12) | not observed | — |
| F-8 | .NET 10 exposes the framework's local-URL check to a minimal-API endpoint, with a given verdict per class of BR-6 | **Nothing any more**: the endpoint decides "local" by the definition written in this spec (critic finding 2 — a security rule does not rest on a recalled fact) | AC-LOC7 and AC-LOC9 test the package's own check | — |
| F-9 | A framework local redirect resolves `~/home` under the path base | **Nothing any more**: the endpoint resolves an app-relative value itself | AC-LOC7, AC-LOC9 | — |
| F-10 | The configuration binder adds configured list items to a list property's default items instead of replacing them | "A configured list replaces the default list" (`Providers`) and the Scaffold's "defaults resolved in code" | AC-LOC2 | Nothing breaks (defaults in code stay correct); the note is dropped |

Not in the list because they are read in this repository or proved by a criterion of their own: the composites' hooks (finding 5, read), the order in which options delegates run (AC-LOC4), the view localizer's resource naming in the demo (Slice 1's human check and AC-LOC13).

### Rules

| # | Rule | Error or message |
|---|------|------------------|
| BR-1 | `SupportedCultures` lists at least one culture | start fails: names `Cloudstrap:Localization:SupportedCultures` and says at least one culture is required |
| BR-2 | Every entry of `SupportedCultures` is a non-empty culture name known to the runtime, and no name appears twice (ignoring case) | start fails: names the key with the entry's index and the offending value |
| BR-3 | `DefaultCulture`, when set, is one of `SupportedCultures` (ignoring case) | start fails: names `Cloudstrap:Localization:DefaultCulture`, the value and the supported list |
| BR-4 | `Cookie:Name` is not blank; `Cookie:LifetimeDays` is 1–400 | start fails: names the key and the allowed form |
| BR-5 | `UseCloudstrapLocalization` and `MapCloudstrapCultureEndpoint` require `AddCloudstrapLocalization` | the call throws `InvalidOperationException` naming `AddCloudstrapLocalization` |
| BR-6 ⚠️ | The endpoint redirects only to a local URL, as Behavior defines local: a `returnUrl` that is missing, empty, absolute, scheme-relative (`//host`, `~//host`, also when it arrives through an encoded slash), backslash-prefixed (`/\host`, `\\host`, `~/\host`), of another scheme (`javascript:`), or that contains a control character or a character above U+007E is never followed, and no part of it is written to a response header | `302` to the path base root |
| BR-7 ⚠️ | The endpoint writes the cookie only for a supported culture, built from the configured entry; a `culture` that is missing, empty, unsupported (a specific culture whose parent only is supported included) or malformed writes no cookie and redirects nowhere | `400` |
| BR-8 ⚠️ | The endpoint adds no authorization metadata: the host's policies apply to it as to any endpoint without metadata | the host's challenge |
| BR-9 | A culture from the cookie, the header or the query string that is not supported is ignored and the next provider, then `DefaultCulture`, decides | — (the request is served) |

### Edge cases

| Case | Expected behavior |
|------|-------------------|
| `Accept-Language: fr-BE`, only `fr` supported | `fr` (the stock parent fallback) |
| A culture cookie with an unsupported or garbled value | ignored (BR-9); the next provider decides; `200` |
| `?culture=fr` while `QueryString` is not in `Providers` | ignored |
| `culture=FR` at the endpoint, `fr` supported | accepted; the cookie holds `fr` as configured |
| The host is under a path base | the cookie's path and the fallback redirect are the path base |
| `AddCloudstrapLocalization` called twice | one set of registrations; delegates compose in call order |

## What happens

```mermaid
sequenceDiagram
    participant B as Browser
    participant H as Consumer host
    participant L as Cloudstrap.Localization on stock localization
    Note over H,L: start - options bound and validated, start fails naming the key when invalid
    B->>H: GET page with Accept-Language fr-BE
    H->>L: request localization middleware
    L->>L: cookie, then header, else default culture
    L-->>H: culture fr for this request
    H-->>B: page in French
    B->>H: GET /culture/set with culture nl and returnUrl
    H->>L: language-switch endpoint
    alt culture not supported
        L-->>B: 400, no cookie, no redirect
    else culture supported
        L->>L: returnUrl local, else path base root
        L-->>B: 302 with the culture cookie, no-store
        B->>H: GET returnUrl with the culture cookie
        H-->>B: page in Dutch
    end
```

## Acceptance criteria

Prefix `AC-LOC`. AC-ASP2 and AC-A3 are carried from the founding spec. "Reports the culture" means a test endpoint that returns the request's current culture and UI culture names.

| # | Given | When | Then | Check |
|---|-------|------|------|-------|
| AC-LOC1 | A host with `SupportedCultures: en, fr`, `AddCloudstrapLocalization()` and `UseCloudstrapLocalization()` | Requests arrive with: no language header; `Accept-Language: fr-BE`; `Accept-Language: de`; the culture cookie for `fr` and `Accept-Language: en`; a culture cookie for an unsupported culture and `Accept-Language: fr`; a garbled culture cookie and no header; `?culture=fr` and no header | The reported culture and UI culture are `en`; `fr`; `en`; `fr`; `fr`; `en`; `en` — every answer `200` | integration, data-driven; fails if the binding, the order, the fallback or BR-9 is broken |
| AC-LOC2 | The same with `DefaultCulture: fr`; then `Providers: QueryString` only | No header; then `?culture=fr`, and separately the `fr` cookie plus `Accept-Language: fr` without the query parameter | `fr`; then `fr`, and `en` for the request without the parameter (the configured list replaced the default one) | integration |
| AC-LOC3 | A text resource for `fr` under the application's `Resources` folder and another under `Texts`; `ResourcesPath` unset, then `Texts` | A request with `Accept-Language: fr` reads the text through the stock string localizer; then one with `Accept-Language: en` | The `Resources` text, then the `Texts` text; for `en` the resource key (no resource) | integration with embedded test resources; fails if the path convention is not applied |
| AC-LOC4 | Configuration says `DefaultCulture: en`; the delegate sets `fr`; separately, with `en, fr, nl` supported, a consumer `Configure<RequestLocalizationOptions>` after the call inserts first a custom provider that always answers `nl`; then one that always answers `de` | No header | `fr` (the delegate wins over configuration); `nl` (the stock options are the last word); `en` for the `de` provider (unsupported, ignored per BR-9) | integration |
| AC-LOC5 | A host whose `Cloudstrap:Localization` has: no `SupportedCultures`; an empty entry; an entry the runtime does not know (`xx-notaculture`); `en` twice (`en`, `EN`); `DefaultCulture: de` with `en, fr` supported — and a host that calls `UseCloudstrapLocalization` without the registration | The host starts (or the call runs) | Start fails with an options validation failure whose message names the key (with the index for an entry) and the value; the unregistered call throws naming `AddCloudstrapLocalization` | integration (host start), data-driven |
| AC-LOC6 | A host with `en, fr, nl`, the endpoint mapped | `GET /culture/set?culture=fr&returnUrl=/home/index?x=1`; then a request carrying the returned cookie; then `culture=FR` | `302` to exactly `/home/index?x=1`, `Cache-Control: no-store`, one `Set-Cookie` named `.AspNetCore.Culture` with `max-age=31536000`, `path=/`, `secure`, `httponly`, `samesite=lax`; the next request reports `fr`; `FR` is accepted and the cookie's value names `fr` | integration |
| AC-LOC7 ⚠️ | The same host | The endpoint is called with a supported culture and each `returnUrl` of BR-6: absent; empty; `https://evil.example/`; `//evil.example`; `/%2F/evil.example` and `%2F%2Fevil.example` (encoded slashes); `/\evil.example`; `\\evil.example`; `javascript:alert(1)`; a path with an encoded tab (`/%09/evil.example`); a path with an encoded CR LF followed by a header line; `~//evil.example`; `~/\evil.example`; a path with an encoded non-ASCII character (`/caf%C3%A9`) — and, as the followed counterparts, `~/home`, `/` and `/caf%25C3%25A9` (the path given percent-encoded) | Each of the first group answers `302` with `Location` equal to `/`; no part of the supplied value appears in any response header; the cookie is set. `~/home` answers `302` to `/home`, `/` to `/`, the encoded path to `/caf%C3%A9` | integration, data-driven over every variant: at least one row per class BR-6 names; the same rows at unit level on the package's local-URL check |
| AC-LOC8 ⚠️ | The same host | The endpoint is called with each `culture` of BR-7: absent; empty; `de`; `fr-BE`; `zz-ZZ`; `fr|uic=en`; `fr; Path=/x`; `fr` followed by an encoded CR LF and a header line | Each answers `400` with no `Set-Cookie` and no `Location` | integration, data-driven over every variant |
| AC-LOC9 ⚠️ | A host under path base `/app`; the endpoint mapped at a pattern of the consumer's | A switch to `fr` at the custom pattern without `returnUrl`; with `returnUrl=/app/home`; with `returnUrl=~/home`; with `returnUrl=/other`; with `returnUrl=//evil.example`; then a request with the returned cookie | `302` to `/app/`; to `/app/home`; to `/app/home`; to `/other` (local, the path base is not interpreted); to `/app/`; the cookie has `path=/app`; the next request reports `fr` | integration |
| AC-LOC10 ⚠️ | A host with an authentication scheme and a fallback policy requiring a signed-in user; the endpoint mapped as is, then with `.AllowAnonymous()` on the returned builder | An anonymous caller switches to `fr` | `401` and no `Set-Cookie`; then `302` with the cookie | integration |
| AC-LOC11 | A host that maps the endpoint without the registration | The mapping runs | It throws naming `AddCloudstrapLocalization` (BR-5) | integration (host build) |
| AC-LOC12 | `Cloudstrap.Localization` and every file of the deliverable | Closure, surface and text are inspected | The assembly references only `System*` and `Microsoft.*` framework assemblies: no other `Cloudstrap.*`, no `Aspire.*`, no `Nihdi.*` (AC-ASP2, AC-A3); `Cloudstrap.Extensions` does not reference it; public types are sealed or static, in the one namespace, none an engine type (no implementation of the stock localizer or culture-provider abstractions); zero `Nihdi`/`NIHDI`/`Riziv` in identifiers | unit: package-surface tripwires, plus the final-review grep |
| AC-LOC13 | The demo MVC host (Q-11) with `en, fr, nl` | The E2E suite runs: a browser preferring French opens the home page, follows the Dutch language link, reloads | The greeting is French; after the link it is Dutch and the page's formatted date follows the Dutch culture; after the reload it is still Dutch; the browser holds the culture cookie with `Secure`, `HttpOnly`, `SameSite=Lax` | E2E in `Cloudstrap.Demo.E2E.Tests`, written in the final review |
| AC-LOC15 ⚠️ | A host with `en, fr`, `Cookie:Name: .Contoso.Culture`, `Cookie:LifetimeDays: 30`, `Cookie:HttpOnly: false`; separately `Cookie:SecurePolicy: SameAsRequest` on a plain-HTTP request; separately a host with the stock cookie-policy middleware requiring consent, no consent given, with `Cookie:IsEssential` at its default and then `false`; the endpoint mapped | A switch to `fr`; then a request with the returned cookie; then a request with a stock-named `fr` cookie only | The cookie is `.Contoso.Culture` with `max-age=2592000` and no `httponly`; the next request reports `fr` (the reader follows the name); the stock-named cookie is ignored (`en`); under `SameAsRequest` on HTTP the cookie has no `secure`, and with the default policy it has it on the same request; under the consent-requiring policy the cookie is written with the default and not written with `IsEssential: false` (the redirect still happens) | integration |
| AC-LOC16 | `Cookie:Name` blank; `Cookie:LifetimeDays` `0` and `401` | The host starts | Start fails with an options validation failure naming the key and the allowed form (BR-4) | integration (host start), data-driven |

## Constraints

- ⚠️ Public API — a new package with three entry points and one options type (Slices 1, 3 and 4).
- ⚠️ Security — the language-switch endpoint: redirect target and cookie from request input, authorization posture (Slice 3; BR-6, BR-7, BR-8 stated in full, their outer tests cover every case named).
- ⚠️ State change on a `GET` (Q-3's note) — the endpoint writes a cookie on a `GET`, so a cross-site request can reach it. BR-6 (open redirect) and BR-7 (cookie injection) are therefore **hard acceptance criteria with tests**: AC-LOC7 and AC-LOC8 run every class each rule names, and Slice 3 is not done while one row is missing or red. Neither rule is relaxed for convenience; a change to either goes through `amend-spec` and the owner.
- Personal data — the culture cookie stores a visitor's language preference on their device; no identifier, nothing server-side. It is marked essential **only because it stores a preference the visitor explicitly chose**: the package writes it nowhere but in the switch endpoint, on the visitor's own request, and the README must say so in those terms, with the `IsEssential` setting and the remark that the legal call is the consumer's (Q-4's note).
- Recalled framework facts — F-1…F-10 are recalled, not verified, and have no test of their own (Q-13); a wrong one stops the builder (Scaffold, Slice 1).
- No new third-party dependency: stock localization comes with the `Microsoft.AspNetCore.App` shared framework (MIT, already the platform). No licence obligation arises.
- Aspire: no overlap (ServiceDefaults configure no localization); zero `Aspire.*` (AC-LOC12).
- Not auth code: the package registers no scheme and no policy; Q-2 is about not interfering with the host's.

## Out of scope

- A localization engine, custom resource stores (database, JSON), translation tooling — the founding spec's decision.
- A language-selector component, view component, tag helper or stylesheet (finding 2); the demo shows the markup.
- A BlazorWasm culture helper in any package (Q-5 a); a README recipe only.
- Route-segment cultures (`/{culture}/…`) and a route-data provider; separate culture and UI-culture lists as settings; `Content-Language` and `Vary` response headers — reachable through the stock options, no setting here.
- Any change to the Cloudstrap composites: they do not call this package (#6, #12 D-8).
- Detecting invariant-globalization mode: no code for it and no claim about it (F-7, Q-12): no test, and the README makes no claim about it. No criterion, because the mode is process-wide and cannot be set inside an in-process test.
- Localizing the exception handler's re-executed error page (finding 5, not verified).

## Slices

| # | Slice | AC | Outer test | Human check | State |
|---|-------|----|-----------|-------------|-------|
| 1 ⚠️ | A host serves each request in the visitor's language from one configuration section and two calls; shown in the MVC demo | AC-LOC1, AC-LOC2, AC-LOC3, AC-LOC4, AC-LOC12 (AC-LOC13's first demo change; its E2E in the final review) | a TestServer host with `en, fr`: no header → `en`; `Accept-Language: fr-BE` → `fr` and the French text from `Resources`; the `fr` cookie beats an `en` header; an unsupported cookie is ignored | `dotnet run --project src/demo/Mvc`; open http://127.0.0.1:5320/ with the browser's preferred language set to French → the greeting and the date are French; set it to German → English | todo |
| 2 | A misconfigured host fails start with the key to fix | AC-LOC5 | host start with each misconfiguration → an options validation failure naming the key and the value; `UseCloudstrapLocalization` without the registration → throws naming it | remove `SupportedCultures` from the demo's `appsettings.json` and run the demo → it does not start and the message names `Cloudstrap:Localization:SupportedCultures`; put the key back | todo |
| 3 ⚠️ | A visitor switches language through the endpoint and the choice is remembered; nothing else can be done with the endpoint; shown in the MVC demo | AC-LOC6, AC-LOC7, AC-LOC8, AC-LOC9, AC-LOC10, AC-LOC11, AC-LOC12 again for the surface this slice adds (AC-LOC13's second demo change) | a host with `en, fr, nl` and the endpoint: a switch to `fr` → `302` to the local `returnUrl` with the hardened cookie (the defaults, not yet configurable), and the next request is French; every non-local `returnUrl` → the root (the path base root under a path base); every unsupported or malformed `culture` → `400` and no cookie; under a fallback policy an anonymous caller is challenged | run the demo; click `NL` → the page is Dutch and stays Dutch after a reload; open http://127.0.0.1:5320/culture/set?culture=nl&returnUrl=https://example.com → you land on the demo's home page, not on example.com; open `…/culture/set?culture=xx` → a 400 | todo |
| 4 ⚠️ | An operator tunes the culture cookie (name, lifetime, secure policy, `HttpOnly`, `IsEssential`) from configuration, the reader follows the name, and a wrong value fails start | AC-LOC15, AC-LOC16, AC-LOC12 again for the settings type | a host with a custom cookie name and a 30-day lifetime: the switch writes that cookie, the next request is French, a stock-named cookie is ignored; `LifetimeDays: 0` → start fails naming the key | run the demo with the environment variable `Cloudstrap__Localization__Cookie__Name=.Demo.Culture`; click `NL` → the browser's cookie list shows `.Demo.Culture` and the page stays Dutch after a reload; run it with `Cloudstrap__Localization__Cookie__LifetimeDays=0` → it does not start and the message names the key | todo |

Single slices, no stub: the package has no page of its own, and the demo's language links leave nothing to judge on fake data.

Slice 3 was one slice with the cookie settings until the critic's pass of 2026-12-05 (finding 3: too large, mixed outcomes). The security rules stay with the functionality they protect: BR-6, BR-7 and BR-8, the path-base behavior and the hardened cookie are all Slice 3; Slice 4 only makes the cookie's attributes configurable. Slice 4 is ⚠️ because it adds public surface and lets a consumer relax `Secure` and `HttpOnly`.

Not proved by any test of the package: that a browser keeps a `Secure` cookie set over plain HTTP on loopback (the demo runs on `http://127.0.0.1:5320`). Slice 3's human check and AC-LOC13 show it. When a browser refuses the cookie, that is a stop: the `Cookie:SecurePolicy` setting moves from Slice 4 to Slice 3 through `amend-spec`, and the demo sets it for its HTTP profile.

After Slice 4: the final review (feature gate, code analysis, `spec-reviewer`, and `security-review` once over the whole diff because Slices 1, 3 and 4 are ⚠️), with the AC-LOC13 E2E test and the backlog row moved to Done.

## Scaffold

Checked against the code on 2026-12-05 (`8f3f4ab`); files marked create do not exist yet.

### Slice 1

If an outer test fails because one of the recalled framework facts (F-1…F-10, Findings) is wrong, the builder stops, reports the fact and changes nothing else.

| File | Change | Why |
|------|--------|-----|
| `src/Cloudstrap.Localization/Cloudstrap.Localization.csproj` | create | shipped package: `FrameworkReference` `Microsoft.AspNetCore.App`, no project reference (Q-8), description, tags, README, `InternalsVisibleTo` the test project — the shape of `Cloudstrap.Mvc.csproj` |
| `src/Cloudstrap.Localization/ServiceCollectionExtensions.cs` | create | `AddCloudstrapLocalization(this IServiceCollection, Action<CloudstrapLocalizationOptions>?)` |
| `src/Cloudstrap.Localization/ApplicationBuilderExtensions.cs` | create | `UseCloudstrapLocalization(this IApplicationBuilder)` over the stock middleware |
| `src/Cloudstrap.Localization/CloudstrapLocalizationOptions.cs` | create | `Cloudstrap:Localization`: `SupportedCultures`, `DefaultCulture`, `Providers`, `ResourcesPath`; the collection defaults are resolved in code, not as property initializers (F-10, the binder adds to a default list) |
| `src/Cloudstrap.Localization/RequestCultureSource.cs` | create | the `Providers` values: `QueryString`, `Cookie`, `AcceptLanguage` |
| `src/Cloudstrap.Localization/RequestLocalizationOptionsSetup.cs` | create | internal: configures stock `RequestLocalizationOptions` (supported cultures and UI cultures, default, provider list in order) and the stock resource path from the bound options; culture names resolved invariant, compared ordinally ignoring case |
| `src/Cloudstrap.Localization/README.md` | create | the two calls, the configuration table, placement in each composite's `BeforeRouting`, `AddViewLocalization` through the MVC hook, the stock-options override, the "Blazor WebAssembly client" recipe (Q-5) |
| `src/Cloudstrap.sln` | modify | the package and its test project |
| `src/Test/UnitTest/Cloudstrap.Localization.Tests/Cloudstrap.Localization.Tests.csproj` | create | references the package and `Microsoft.AspNetCore.TestHost` (pinned already); embeds the test resources |
| `src/Test/UnitTest/Cloudstrap.Localization.Tests/Infrastructure/LocalizationTestHost.cs` | create | a TestServer host built with the public calls, an endpoint reporting the request's cultures and one returning a localized text |
| `src/Test/UnitTest/Cloudstrap.Localization.Tests/Infrastructure/Greeting.cs`, `Resources/Infrastructure/Greeting.fr.resx`, `Texts/Infrastructure/Greeting.fr.resx` | create | the marker type and its French text under each resource path (AC-LOC3) |
| `src/Test/UnitTest/Cloudstrap.Localization.Tests/CultureNegotiationTests.cs` | create | AC-LOC1…AC-LOC4 |
| `src/Test/UnitTest/Cloudstrap.Localization.Tests/PackageSurfaceTests.cs` | create | AC-LOC12 |
| `.claude/spec-driven.json` | modify | the new test executable in `verify.commands` |
| `CLAUDE.md` | modify | the new test project in § Pack values **Test projects** |
| `src/demo/Mvc/Cloudstrap.Demo.Mvc.csproj` | modify | reference the package |
| `src/demo/Mvc/Program.cs` | modify | `builder.Services.AddCloudstrapLocalization()`, `AddViewLocalization` through the `Mvc` hook, `UseCloudstrapLocalization` in `BeforeRouting` |
| `src/demo/Mvc/appsettings.json` | modify | `Cloudstrap:Localization:SupportedCultures`: `en`, `fr`, `nl` |
| `src/demo/Mvc/Views/Home/Index.cshtml` | modify | a localized greeting, today's date in the long date format of the request's current culture, `<html lang>` from the UI culture; the existing test ids stay |
| `src/demo/Mvc/Resources/Views/Home/Index.fr.resx`, `Index.nl.resx` | create | the French and Dutch greeting, read in the view through the stock view localizer (`IViewLocalizer`, from `AddViewLocalization`), whose resource naming under `ResourcesPath` follows the view's path |
| `src/demo/Mvc/README.md`, `src/demo/README.md` | modify | the feature row; the "nothing else" claim reworded (Q-11) |
| `src/Cloudstrap.Mvc/README.md`, `src/Cloudstrap.BlazorWasm/README.md` | modify | the two "localization is its own deliverable" notes point to the package and to its WASM recipe |
| DI registrations and wiring | create | `AddCloudstrapLocalization` registers the options (`BindConfiguration` + the delegate), stock `AddLocalization` with the resource path, and the internal setup as `IConfigureOptions<RequestLocalizationOptions>` (idempotent); the demo calls it on `builder.Services` and places the middleware through `MvcPipelineOptions.BeforeRouting` |

### Slice 2

| File | Change | Why |
|------|--------|-----|
| `src/Cloudstrap.Localization/CloudstrapLocalizationOptionsValidator.cs` | create | BR-1, BR-2, BR-3; messages English, invariant, naming key, index and value |
| `src/Cloudstrap.Localization/ServiceCollectionExtensions.cs` | modify | register the validator with `ValidateOnStart`, and the marker the pipeline call checks |
| `src/Cloudstrap.Localization/ApplicationBuilderExtensions.cs` | modify | BR-5 for `UseCloudstrapLocalization` |
| `src/Cloudstrap.Localization/README.md` | modify | the validation rules |
| `src/Test/UnitTest/Cloudstrap.Localization.Tests/MisconfigurationTests.cs` | create | AC-LOC5 |
| DI registrations and wiring | modify | the validator as `IValidateOptions<CloudstrapLocalizationOptions>` (`TryAddEnumerable`), `ValidateOnStart` on the options, an internal marker service |

### Slice 3

| File | Change | Why |
|------|--------|-----|
| `src/Cloudstrap.Localization/EndpointRouteBuilderExtensions.cs` | create | `MapCloudstrapCultureEndpoint(this IEndpointRouteBuilder, string pattern)`: BR-5…BR-8; the cookie with the fixed defaults of the options table, its value from the stock helper, `max-age` in whole seconds, invariant; the path base for the cookie path and the fallback redirect |
| `src/Cloudstrap.Localization/LocalReturnUrl.cs` | create | internal: the package's own definition of a local `returnUrl` (Behavior) and the `Location` value for a rooted and an app-relative one; no framework check (BR-6) |
| `src/Cloudstrap.Localization/README.md` | modify | the endpoint's contract, the definition of a local `returnUrl` and that it is passed percent-encoded, the selector markup, `.AllowAnonymous()` (Q-2), the cookie's fixed attributes and the consent note (Q-4): the cookie is marked essential only because it stores a preference the visitor explicitly chose, and that the legal call is the consumer's; the note that the endpoint changes state on a `GET` and what BR-6 and BR-7 guarantee (Q-3) |
| `src/Test/UnitTest/Cloudstrap.Localization.Tests/Infrastructure/LocalizationTestHost.cs` | modify | the endpoint mapping at a chosen pattern, a path base, a test authentication scheme with a fallback policy |
| `src/Test/UnitTest/Cloudstrap.Localization.Tests/CultureEndpointTests.cs` | create | AC-LOC6…AC-LOC11 |
| `src/Test/UnitTest/Cloudstrap.Localization.Tests/LocalReturnUrlTests.cs` | create | unit: every `returnUrl` row of AC-LOC7 and AC-LOC9 on the internal check |
| `src/Test/UnitTest/Cloudstrap.Localization.Tests/PackageSurfaceTests.cs` | modify | AC-LOC12 over the endpoint extension, when the existing tripwires do not already reach it |
| `src/demo/Mvc/Program.cs` | modify | `MapCloudstrapCultureEndpoint()` in `ConfigureEndpoints` |
| `src/demo/Mvc/Views/Home/Index.cshtml` | modify | the `EN` / `FR` / `NL` links to the endpoint with the current path, percent-encoded, as `returnUrl` |
| `src/demo/Mvc/README.md` | modify | the switch row |
| DI registrations and wiring | modify | no new service; the endpoint resolves the bound options per request; the demo maps it through `MvcPipelineOptions.ConfigureEndpoints` |

### Slice 4

| File | Change | Why |
|------|--------|-----|
| `src/Cloudstrap.Localization/CultureCookieSettings.cs` | create | `Cookie:Name`, `LifetimeDays`, `SecurePolicy`, `HttpOnly`, `IsEssential`, with the defaults Slice 3 hard-codes |
| `src/Cloudstrap.Localization/CloudstrapLocalizationOptions.cs` | modify | the `Cookie` settings |
| `src/Cloudstrap.Localization/EndpointRouteBuilderExtensions.cs` | modify | the cookie is written from the settings instead of the fixed defaults |
| `src/Cloudstrap.Localization/RequestLocalizationOptionsSetup.cs` | modify | the stock cookie provider reads `Cookie:Name` |
| `src/Cloudstrap.Localization/CloudstrapLocalizationOptionsValidator.cs` | modify | BR-4 |
| `src/Cloudstrap.Localization/README.md` | modify | the cookie settings table; how to turn `IsEssential` off, next to the Q-4 sentence |
| `src/Test/UnitTest/Cloudstrap.Localization.Tests/Infrastructure/LocalizationTestHost.cs` | modify | a plain-HTTP request and the stock cookie-policy middleware requiring consent, for AC-LOC15 |
| `src/Test/UnitTest/Cloudstrap.Localization.Tests/CultureCookieSettingsTests.cs` | create | AC-LOC15, AC-LOC16 |
| `src/Test/UnitTest/Cloudstrap.Localization.Tests/PackageSurfaceTests.cs` | modify | AC-LOC12 over the cookie settings type, when the existing tripwires do not already reach it |
| DI registrations and wiring | modify | no new service: the settings are part of the bound options; the validator gains BR-4 |

### Final review

| File | Change | Why |
|------|--------|-----|
| `src/Test/E2E/Cloudstrap.Demo.E2E.Tests/MvcHostTests.cs` | modify | AC-LOC13: the browser context with a French `Accept-Language`, the Dutch link, the reload, the cookie's attributes |
| `docs/extraction-backlog.md` | modify | #24: "Depends on" from 1 to none (Q-8), the row to Done |
