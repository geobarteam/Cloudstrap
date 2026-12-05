# Spec: Cookie consent — `Cloudstrap.CookieConsent` (extraction deliverable #21)

## Status

- 2026-12-05: written on the job branch `zyggy/01M932DGWXJTKE06PXBNA9FJ6D` from `main` @ `8f3f4ab` (unattended job `01M932DGWXJTKE06PXBNA9FJ6D`: the job may not create or switch branches). The spec branch `feature/cookie-consent` from `origin/dev` is created when the owner approves; this file moves there.
- 2026-12-05: investigation done (unattended: no interview was held, so every open question carries a recommendation). The reference repository was read; nothing was built or run, and there was no network access, so nothing about the upstream orejime project could be checked online.
- 2026-12-05: spec written as a **Draft** on the recommended answers. Not approved: Q-1…Q-9 wait for the owner. Critic run, one pass: verdict "not ready, 6 blocking" (report `artifacts/21-CookieConsent-critic-report.md`, ignored by git, so listed here). (1) The open questions, and Q-1 leaving the orejime version floating: stands until the owner answers; the stop rule and the translation keys were tightened. (2) AC-CC1 asked for the language that Slice 2 builds: removed from AC-CC1. (3) No rule for a failing strict policy, middleware placement unstated: BR-10 and the Slice 1 wiring line added. (4) Rules and edge cases without a criterion: AC-CC1, AC-CC8 and AC-CC10 extended, AC-CC12 added, BR-7 corrected, the rest moved to Out of scope. (5) Slice 1 too large: the event, the reopen link and the opt-in script moved to Slice 3; the demo change stays in Slice 1 against the critic's advice, because `CLAUDE.md` § Extraction Phase puts a demo change in the slice whose behavior it shows. (6) Slice 3's test did not reach the C#/JS contract: AC-CC13 added and AC-CC8 reworded to the service's own rules; the split into two slices was not followed, because activation in a WASM client has nothing an in-process test can observe (finding 14) — it is proven by AC-CC11 only, and the spec now says so. Improvements 7–11 worked in.

## Goal

A developer of a Blazor app shows a cookie-consent banner by registering one service call and placing one component: the visitor's choice per purpose is stored in a first-party cookie, optional purposes stay off until the visitor opts in, every asset is served from the app's own origin so a strict Content-Security-Policy needs no exception, and other code (the analytics adapters of #22) can ask for and react to the choice without knowing the consent library.

## Findings

Sources read, all in the read-only reference repo `D:\source\Nihdi-Core-Configuration\Nihdi-Core-Configuration\`: `src\Nihdi.Core.Configuration.CookieConsent\` in full (`.csproj`, `README.md`, `wwwroot\Nihdi.Core.Configuration.CookieConsent.lib.module.js`, `wwwroot\js\orejime-config.js`; `wwwroot\js\orejime.js` and `wwwroot\css\cookie-consent.min.css` by header and by search, both are minified), the consumer side `src\Nihdi.Core.Configuration.Analytics.Matomo\README.md` and `wwwroot\js\matomoJsInterop.js` (search), the project references under `src\Test\`, `RELEASE_NOTES.md` and `_reviews\2026-07-03-full-codebase-review.md` (search). In this repository: `docs/extraction-backlog.md`, `_specs/Cloudstrap.md`, `src/Directory.Build.props`, `src/Directory.Packages.props`, `.claude/spec-driven.json`, `src/Cloudstrap.BlazorServer/` (csproj, security headers, interactivity), `src/Cloudstrap.BlazorWasm/Cloudstrap.BlazorWasm.csproj`, `src/Test/UnitTest/Cloudstrap.BlazorServer.Tests/` (csproj, `Infrastructure/BlazorServerTestHost.cs`), the demo hosts `src/demo/BlazorServer/` and `src/demo/BlazorWasm/`, and `src/Test/E2E/Cloudstrap.Demo.E2E.Tests/` (`BlazorServerTests.cs`, `AssemblyInfo.cs`).

1. **The source has no C# at all.** The package is a Razor class library with four static files and a README: no component, no service, no options, no public type — glob over the source folder outside `bin`/`obj`. "In one component" (backlog goal) is therefore new design, not a port (Q-2).
2. **How the source works.** A Blazor JS initializer (`<AssemblyName>.lib.module.js`, hooks `beforeWebStart` and `beforeWebAssemblyStart`) appends a stylesheet link and two script tags (`orejime-config.js`, then `orejime.js`) to `<head>`; the orejime bundle initialises itself from the global `window.orejimeConfig`. Referencing the package is the whole setup: the banner appears with a fixed configuration the consumer cannot change — `lib.module.js`, README § Installation, and the bundle's auto-init (`window.orejime=o.init(window.orejimeConfig)`, search in `orejime.js`).
3. **The vendored orejime.** Line 1 says it was copied from the organisation's own static host on 2026-02-26, not from the upstream project; line 2 is the banner `orejime v2.2.1 - BSD-3-Clause license, original work Copyright (c) 2018 DPKit, modified work Copyright (c) 2019 Empreinte Digitale`. The bundle embeds third-party code: Preact with its compatibility layer (identifiers `__preactattr_`, `preactCompat…`), react-modal and prop-types (their warning texts), a block "Adapted from jQuery UI core … Released under the MIT license", and two blocks "Copyright (c) 2015 Jed Watson … Facebook, Inc." (classnames / exenv style headers) — search in `orejime.js`. The bundle carries only one-line banners, not the licence texts, and whether the copy was modified after leaving upstream cannot be told from the file. **Not verified** (no network): the current upstream version, its licence today, the licences of every embedded component, and whether upstream is still maintained (Q-1).
4. **What the bundle does on its own** (search in `orejime.js`): stores the choice in one cookie (name from the configuration, default `orejime`; `path=/`, `SameSite=Lax`, `Secure`; expiry from `cookieExpiresAfterDays`, default 120); deletes the cookies a purpose lists when that purpose is withdrawn; activates elements marked with `data-name="<purpose>"` (a script with a placeholder `type` and `data-src`) only when the purpose is granted; ships its own texts in several languages (`en`, `fr`, `nl`, `de`, `it`, `hu`, `ro`, `nb`, `oc` seen); renders into the element named by `elementID`.
5. **The stylesheet is not orejime's.** Its header names the organisation's internal Styleguide repository and a commit of it; the release notes call it "the latest version from the NIHDI Styleguide design repository" — `cookie-consent.min.css` line 2, `RELEASE_NOTES.md`. It is internal design-system material without a stated licence.
6. **The configuration is organisation-specific throughout** (`orejime-config.js`): cookie name `nihdi.consent`, cookie domain `riziv-inami.fgov.be` (with a `localhost` exception), element id `nihdiconsent`, policy URLs on the internal static host, three hard-coded purposes (`essential` and `functional` required, `analytical` optional) with Matomo and Dynatrace cookie names, institute-written texts in `nl`/`fr`/`en`, a `gdprCompliant` flag that the bundle never reads (no occurrence in `orejime.js`), and a consent callback that calls Dynatrace's `dtrum` and pushes Matomo `_paq` commands.
7. **Consent and analytics are coupled in both directions.** The consent configuration knows Matomo and Dynatrace (finding 6); the Matomo package detects consent by looking for a script tag whose `src` contains `orejime` or for `window.Orejime`, and reads the `mtm_cookie_consent` cookie — `matomoJsInterop.js`, Matomo `README.md` § Cookie Consent Integration. Without the consent package Matomo tracks at once. The consent README's statement that orejime writes `mtm_cookie_consent` is wrong: that cookie is Matomo's own (`rememberCookieConsentGiven`); orejime writes `nihdi.consent`.
8. **Language.** The initializer reads the two-letter language from the `.AspNetCore.Culture` cookie, falls back to `<html lang>` and then to `nl`, and overwrites `<html lang>` with the result — `lib.module.js`.
9. **No tests and one consumer pattern.** The source review lists `CookieConsent` under "zero tests"; the two sample apps reference the package from their Presentation projects (a Blazor Server front end and a WASM one) and write no line of code for it — `_reviews\2026-07-03-full-codebase-review.md` P2-38, the `.csproj` files under `src\Test\`.
10. **Port decisions** (porting rules of `docs/extraction-backlog.md`):

    | Source feature | Verdict | Target | Why |
    |---|---|---|---|
    | The consent UI and engine (orejime bundle) | **Replace** (kept library, new copy) | upstream orejime, taken from the upstream release at a pinned version, with its licence texts (Q-1) | The founding spec and the backlog name orejime. The vendored copy came through an internal host (finding 3): provenance and notices cannot be shown for it. |
    | Bundling as static web assets, same origin, no CDN | **Port** | `_content/Cloudstrap.CookieConsent/…` | The headline value: no CSP exception. |
    | Auto-injecting JS initializer, "no setup" | **Redesign** | one registration call + one component that carries the configuration; a small initializer only activates what the component rendered (Q-2) | The backlog asks for one component; a banner that appears by package reference alone, with a configuration nobody can set, fits no open-source consumer. |
    | `orejime-config.js`: fixed purposes, cookie names, element id | **Redesign** | `Cloudstrap:CookieConsent` options, validated | De-NIHDI-fication; every convention has an override. |
    | Cookie domain `riziv-inami.fgov.be` + `localhost` exception | **Drop** | host-only cookie by default, `CookieDomain` optional | Hard-coded enterprise naming; a host-only default needs no exception. |
    | Policy URLs on the internal static host | **Drop** | `PrivacyPolicyUrl` required, no default | The Matomo precedent of the founding spec: no default pointing anywhere. |
    | Institute-written `nl`/`fr`/`en` texts, empty "powered by" | **Drop** | orejime's own texts, overridable per language | Organisation wording and legal claims; orejime ships neutral texts (finding 4). |
    | Internal Styleguide stylesheet | **Drop** | orejime's upstream stylesheet; bundled link can be switched off | Internal design system, no licence (finding 5); "internal design system → plain" is a founding decision. |
    | Consent callback → Matomo `_paq` | **Redesign** | a neutral seam (a DOM event and a C# service); the Matomo calls move to #22 (Q-3) | Consent must not know its consumers; #22 needs "no tracking before consent". |
    | Consent callback → Dynatrace `dtrum` | **Drop** | — | Dynatrace is out of scope everywhere. |
    | Matomo's detection of orejime by script tag | **Drop** (for #22) | #22 uses the seam | Recorded here for #22; nothing to build in #21. |
    | `gdprCompliant` flag, `console.log` of the choice | **Drop** | — | Dead key (finding 6); noise. |
    | Language from the `.AspNetCore.Culture` cookie, default `nl`, rewriting `<html lang>` | **Redesign** | the current UI culture where the component renders, `Language` override, fallback `en`; `<html lang>` untouched | Stock .NET culture instead of cookie parsing; a library must not rewrite the document language. |
    | Consent cookie (365 days, `SameSite=Lax`, `Secure`, `path=/`) | **Port** | same attributes; name and lifetime configurable (Q-6) | orejime's own behavior (finding 4). |
    | Opt-in elements (`data-name`, `data-src`) and cookie deletion on withdrawal | **Port** (library behavior, documented) | README | Works without any Cloudstrap code. |
11. **This repository has no shipped Razor class library yet.** No shipped package holds a `.razor`, `.js` or `.css` file or uses `Microsoft.NET.Sdk.Razor` (glob over `src/Cloudstrap.*`); only test and demo projects do. `Microsoft.AspNetCore.Components.Web` is pinned (10.0.10) in the "demo apps + E2E only" group of `src/Directory.Packages.props`. `Cloudstrap.BlazorWasm` keeps "zero ProjectReferences, zero FrameworkReference" so it loads in WebAssembly (its csproj, AC-BW8); the same holds for a consent package used in a WASM client.
12. **No Content-Security-Policy is sent anywhere today.** `Cloudstrap.BlazorServer` sends `X-Content-Type-Options`, `Referrer-Policy` and `X-Frame-Options` only; no demo sends a CSP (grep over `src`). "CSP-friendly" can only be proven by a host that sends an enforced policy and a browser that loads the banner under it. **Not verified**: that the Blazor Server runtime of the demo and orejime itself (it positions a modal) work under `script-src 'self'; style-src 'self'`; the demo's layout carries one inline `style` attribute that such a policy refuses (`src/demo/BlazorServer/Components/Layout/MainLayout.razor`); the Hangfire dashboard on that host is third-party HTML whose behavior under a strict policy is unknown.
13. **The Blazor Server demo renders statically.** `AddCloudstrapBlazorServer` registers Interactive Server, but no component of the demo declares a render mode (grep `rendermode` over `src/demo/BlazorServer`: none), so its pages are static server rendering: a component there cannot call JavaScript from .NET. The WASM demo is interactive from its layout down and uses MudBlazor (`src/demo/BlazorWasm/Presentation/Shared/MainLayout.razor`), which needs inline styles and the WebAssembly runtime (`'wasm-unsafe-eval'`). A consent component must therefore work in both situations, and the strict-policy proof fits the Blazor Server demo only (Q-4). The source's initializer used the hooks `beforeWebStart` and `beforeWebAssemblyStart` and its README states it runs in both hosting models; that the framework's start script loads a library's initializer and calls its `afterWebStarted` hook on a page with no interactive component is recalled from the framework's documentation, **not verified** here — Slice 1's Try-it and AC-CC10 show it.
14. **Test levels.** Host-level tests of Razor components exist: `Cloudstrap.BlazorServer.Tests` boots a TestServer with fixture components and asserts the HTML over HTTP; its host switches static assets off because "the fixture assembly carries no built static-asset manifest on TestServer". Whether a test host can serve a referenced library's `_content/…` files on TestServer is **not verified**. bUnit, named in `CLAUDE.md` § Test levels, is referenced by no project (grep over `src`). No in-process test can run JavaScript: what the browser does (banner shown, cookie written, event raised) is observable only in the E2E suite. The E2E assembly is non-parallel and already starts the Blazor Server demo on 5340 in two fixtures.
15. **Risk areas touched**: public API (a new package: component, options, service), a new third-party dependency (vendored JavaScript with licence obligations), personal data in the wider sense (the package records a visitor's consent choice; it stores no identifier). No authentication code.

## Open questions

Unattended job: none was put to the owner. Each has the recommended answer first; the Draft below is written on it. Security- or privacy-relevant ones are marked ⚠️.

- [ ] **Q-1 — which orejime, and its licence** (⚠️ licence; backlog Risk; findings 3 and 10). (a) **Recommended**: the latest stable upstream release at build time, downloaded from the upstream project's own release (npm registry or GitHub release), never from the reference repo's copy; before any code the builder verifies and records in this spec: the version, the licence (must be OSI-approved; BSD-3-Clause expected), the licence of every component embedded in the distributed bundle, and the date of the last upstream release. If the licence is not OSI-approved, or that version cannot do what Behavior asks of orejime (a choice per purpose, required purposes, opt-in only, the cookie settings of BR-7, texts per language with overrides, opt-in markup, reading and observing the choice from script, reopening the dialog), the build stops for the owner before any code; the result is written into this spec through `amend-spec`. (b) Pin upstream v2.2.1, the version the source used (known behavior, finding 4), from the upstream release. (c) Another library (for example a different consent script or a Blazor-native component) — this would change a founding decision (package map: orejime) and is the owner's alone.
- [ ] **Q-2 — one component, and what activates it** (finding 1, 2, 13). (a) **Recommended**: `AddCloudstrapCookieConsent()` + a `CookieConsentBanner` component that renders the stylesheet link, a container and the configuration as a JSON data block; a small JS initializer of the package activates the banner when the framework starts, and the component activates it itself after an interactive first render. One activation function, safe to call twice. Works on static server rendering, Interactive Server and WebAssembly. Deliberate change: a package reference alone shows nothing. (b) Interactive-only: the component calls JavaScript from .NET and nothing else; simpler, but no banner on statically rendered pages (the Blazor Server demo as it is). (c) Keep the source's reference-only initializer with a configuration file the consumer overrides.
- [ ] **Q-3 — the seam for #22** (⚠️ privacy: it carries "no tracking before consent"; finding 7). (a) **Recommended**: both in #21 — a DOM event `cloudstrap:consent-changed` on `document` (detail: purpose id → granted), raised at activation and at every change, usable from any script on any page; and a C# service `ICookieConsent` (is a purpose granted, be told when it changes, reopen the preferences) for interactive code. (b) The DOM event only; the C# service comes with #22 where its first consumer is. (c) Nothing in #21; #22 designs the seam (it would reopen this package).
- [ ] **Q-4 — demo host and the strict-policy proof** (finding 12, 13). (a) **Recommended**: the banner in both browser demos — the Blazor Server demo (5340) sends an enforced `Content-Security-Policy` on its own pages (not on `/hangfire`, third-party HTML) and proves "no exception needed"; the WASM demo (5300) shows the interactive path and `ICookieConsent`. `CLAUDE.md` maps "browser features → the BlazorWasm app"; the Blazor Server demo is added because the WASM demo cannot carry a strict policy (MudBlazor, WebAssembly). (b) The WASM demo only, with a policy limited to `script-src 'self' 'wasm-unsafe-eval'`. (c) The Blazor Server demo only; Slice 3's interactive path is then proven by its integration test alone, and the E2E for it is dropped.
- [ ] **Q-5 — reopening the preferences** (⚠️ privacy: withdrawing consent must be as easy as giving it). The source offered no way to reopen the banner from the app. **Recommended**: `ICookieConsent` can reopen the preferences dialog, and any element with the attribute `data-cloudstrap-cookie-consent="open"` does the same on click without .NET (for statically rendered pages). Alternative: leave it out as "a feature the source never had".
- [ ] **Q-6 — defaults of the consent cookie** (⚠️ privacy). **Recommended**: name `cloudstrap-consent`, host-only (no domain), lifetime 365 days as in the source, all overridable. Alternative lifetime: 180 days (some regulators advise about six months — recalled, not verified in this job); orejime's own default is 120.
- [ ] **Q-7 — are optional purposes ever pre-selected?** (⚠️ privacy). **Recommended**: never — no option exists to pre-select an optional purpose; only `Required` purposes are on. Alternative: a per-purpose `Default` flag as orejime offers (opt-out style), which most European regulators refuse.
- [ ] **Q-8 — MVC and Razor Pages hosts.** **Recommended**: out of v1 — the source served Blazor only (finding 9); the README shows the three tags an MVC layout would need, unsupported. Alternative: a tag helper, a new surface the source never had.
- [ ] **Q-9 — bUnit.** **Recommended**: not added — the slices' integration tests go through HTTP on a real host or through the real container with only the browser edge (`IJSRuntime`) faked. Alternative: add bUnit (MIT, test-only) to render the component interactively in a test; it would be a new dependency for one test.

## Behavior

On the recommended answers (Q-1 a, Q-2 a, Q-3 a, Q-4 a, Q-5 yes, Q-6 as stated, Q-7 never, Q-8 out, Q-9 no).

- **Registration**: `services.AddCloudstrapCookieConsent(configure?)` on `IServiceCollection` (the same call on a server host and in a WASM client). It binds `Cloudstrap:CookieConsent`, validates it (on host start where the host validates on start; in a WASM client, whose host runs no start validation, when the options are first read — the same validator and message), and registers `ICookieConsent` (scoped).
- **Component**: `<CookieConsentBanner />`, placed once in the root layout or root component. It renders, in this order: the link to the bundled stylesheet (unless `IncludeStylesheet` is off), an empty container element with id `cloudstrap-cookie-consent` marked `data-permanent` (so enhanced navigation keeps the banner), and a `<script type="application/json" id="cloudstrap-cookie-consent-config">` data block holding the effective configuration. No inline script, no inline style, no external origin. All asset URLs are relative, under `_content/Cloudstrap.CookieConsent/`.
- **Activation**: the package's JS initializer loads the orejime bundle from the same origin and starts it from the data block when the framework has started; the component calls the same activation after an interactive first render. A second activation does nothing.
- **Options** `Cloudstrap:CookieConsent`:

  | Key | Default | Meaning |
  |---|---|---|
  | `PrivacyPolicyUrl` | none, required | The policy the banner links to: an absolute `http`/`https` URL or a rooted path |
  | `Purposes` | none, at least one | The list the visitor decides on |
  | `Purposes:{n}:Id` | required | Stable id (`a`–`z`, `0`–`9`, `-`), unique; the key of the stored choice, of `data-name` and of the seam |
  | `Purposes:{n}:Title`, `Description` | `Title` required | Texts in the default language |
  | `Purposes:{n}:Required` | `false` | Always on, shown as such, cannot be refused |
  | `Purposes:{n}:Cookies` | none | Cookie names orejime deletes when the purpose is withdrawn |
  | `CookieName` | `cloudstrap-consent` | Name of the consent cookie |
  | `CookieDomain` | none (host-only) | Domain of the consent cookie |
  | `CookieExpiresAfterDays` | `365` | Lifetime of the choice, 1…730 |
  | `Language` | none | Fixed two-letter language; when unset, the current UI culture's two-letter language where the component renders |
  | `Translations:{language}:Texts:{key}` | none | Replaces one of orejime's texts for a language. The keys are those of the pinned orejime version, passed through unchanged and listed in the README in Slice 2; Cloudstrap defines none of its own |
  | `Translations:{language}:Purposes:{id}:Title`, `Description` | none | Purpose texts for a language |
  | `IncludeStylesheet` | `true` | Off: the consumer supplies its own stylesheet |

- **Language**: the language used is `Language`, else the UI culture's two-letter code; when neither orejime nor `Translations` has texts for it, `en`. Culture affects nothing else: the lifetime is an integer of days, no date or number is formatted by this package; the data block is UTF-8 JSON.
- **Seam** (Q-3): on `document`, the event `cloudstrap:consent-changed` with `detail.purposes` (an object: purpose id → `true`/`false`), raised once at activation with the stored or default state and again at every change. `ICookieConsent` offers: whether a purpose is granted (asynchronous, cancellable), a notification when the choice changes, and reopening the preferences dialog. Before the visitor decides, and whenever JavaScript is not available (static rendering, prerendering), every non-required purpose is **not granted**.
- **Opt-in markup** (orejime's own, documented in the README): a script or other element marked for a purpose stays inert until that purpose is granted.
- **Licence material**: the package carries `THIRD-PARTY-NOTICES.txt` (orejime's licence text and the notice of every embedded component), the bundle keeps its licence banners, and the README names orejime, its version, its licence and where the copy came from. A manifest records the version, the source URL and the SHA-256 of every vendored file.

### Rules

| # | Rule | Error or message |
|---|------|------------------|
| BR-1 | Every script, stylesheet and other asset the banner needs is served from the app's own origin under `_content/Cloudstrap.CookieConsent/`; the component renders no inline script and no inline style, and the package's scripts create none | — |
| BR-2 | A non-required purpose is not granted until the visitor grants it: nothing pre-selects it, and no option can (Q-7) | — |
| BR-3 | ⚠️ Text from configuration never becomes markup or script: the data block is JSON whose encoder escapes `<`, `>`, `&`, `'` and `"`-breaking sequences, so a value containing `</script>` stays data; titles, descriptions and texts reach the page as text, not HTML | — |
| BR-4 | ⚠️ `PrivacyPolicyUrl` is an absolute `http` or `https` URL, or a path starting with one `/`; anything else (`javascript:`, `data:`, `//host`, a relative path, empty) is refused | start fails naming `Cloudstrap:CookieConsent:PrivacyPolicyUrl` and the accepted forms |
| BR-5 | `Purposes` holds at least one entry; every `Id` is present, matches `[a-z0-9-]+` and is unique; every purpose has a `Title` | start fails naming the key (`Cloudstrap:CookieConsent:Purposes`, or `…:Purposes:{n}:Id` / `:Title`) and the fault |
| BR-6 | `CookieName` is a valid cookie name (no whitespace, `;`, `,`, `=`); `CookieExpiresAfterDays` is 1…730; `Language`, when set, is two letters | start fails naming the key and the accepted values |
| BR-7 | The consent cookie is written by orejime, unmodified: first-party, `path=/`, `SameSite=Lax`, `Secure` (the attributes of finding 4, confirmed for the pinned version under Q-1). Cloudstrap sets only its name, its lifetime and, when `CookieDomain` is set, its domain (host-only otherwise). Its value holds the choice per purpose id and nothing else: nothing that identifies the visitor | — |
| BR-8 | Without a running browser script (`ICookieConsent` asked during static rendering or prerendering, or the script call fails), the answer for a non-required purpose is "not granted"; it never throws to the caller | — |
| BR-9 | The package knows no consumer: no analytics, monitoring or vendor name in its code or assets beyond orejime's own | — |
| BR-10 | The vendored orejime files are never edited, and the demo's policy of AC-CC10 is never relaxed to make the banner work. If the banner, or the Blazor runtime of the demo, does not work under that policy (finding 12), the build stops for the owner with the browser's violation message | — |
| BR-11 | `CookieConsentBanner` without `AddCloudstrapCookieConsent()` fails when it renders | "CookieConsentBanner requires AddCloudstrapCookieConsent() on the service collection." |

### Edge cases

| Case | Expected behavior |
|------|-------------------|
| The component is placed without `AddCloudstrapCookieConsent()` | BR-11 (AC-CC12) |
| The visitor's language has no texts | `en` (AC-CC6) |
| Only required purposes are configured | The banner informs; nothing can be refused; `ICookieConsent` reports them granted without asking the browser (AC-CC8) |
| `IncludeStylesheet: false` | No stylesheet link; everything else unchanged (AC-CC7) |
| The app runs under a path base | Asset URLs are relative (no leading `/`), so they resolve against the document's `<base href>` (AC-CC1) |
| `ICookieConsent` asked before the banner activated | "not granted" for non-required purposes, then the change notification when the stored choice is read (AC-CC8) |
| An unknown purpose id is asked of `ICookieConsent` | "not granted" (AC-CC8) |

## What happens

```mermaid
sequenceDiagram
    participant V as Visitor browser
    participant A as Consumer app
    participant C as Cloudstrap.CookieConsent
    participant O as orejime bundle, same origin
    participant S as Other code, for example analytics
    A->>C: AddCloudstrapCookieConsent at start
    C-->>A: options valid, or start fails naming the key
    V->>A: GET page
    A->>C: render CookieConsentBanner
    C-->>V: stylesheet link, container, JSON data block
    V->>A: GET _content assets
    A-->>V: scripts and stylesheet, same origin
    V->>O: activate from the data block
    alt no stored choice
        O-->>V: banner shown, optional purposes off
        O-->>S: consent-changed event, optional purposes false
        V->>O: accept or choose per purpose
        O->>V: write the consent cookie
        O-->>S: consent-changed event with the choice
    else stored choice
        O-->>S: consent-changed event with the stored choice
    end
    S->>C: is purpose granted, through ICookieConsent
    C-->>S: granted, or not granted when unknown
```

## Acceptance criteria

Prefix `AC-CC`. AC-ASP2 is carried from the founding spec.

| # | Given | When | Then | Check |
|---|-------|------|------|-------|
| AC-CC1 | A host with `AddCloudstrapCookieConsent()`, a valid `Cloudstrap:CookieConsent` section (two purposes, one required) and a page holding `CookieConsentBanner` | The page is requested | The HTML holds, once each: a stylesheet link and the container `cloudstrap-cookie-consent` with `data-permanent`, and a JSON data block `cloudstrap-cookie-consent-config` whose parsed content has the configured policy URL (`/privacy`), both purposes with their ids, titles and `required` flags, the cookie name and the lifetime, and marks no purpose as pre-selected (BR-2: the optional purpose carries no "on by default" value); the HTML holds no `<script>` without `src` other than the data block and no `style=` attribute from the component; every URL the component renders outside the data block is relative, without a host and without a leading `/` | integration: real host on TestServer, the page fetched over HTTP |
| AC-CC2 | The same host | Each asset URL the page and the package's initializer refer to is requested | 200 with a JavaScript or CSS content type, from `_content/Cloudstrap.CookieConsent/`; the initializer is at the root of that folder under the name the framework discovers (`Cloudstrap.CookieConsent.lib.module.js`) | integration: over HTTP on the test host. Finding 14: if TestServer cannot serve a referenced library's static web assets even in the Development environment with the static-web-assets manifest enabled, the fallback is the same requests against the test host on a loopback Kestrel port; if that fails too, the build stops and reports |
| AC-CC3 | ⚠️ A purpose `Title`, a `Description` and a translation text each set to `</script><script>alert(1)</script>`, to `<img src=x onerror=alert(1)>` and to a value with `"`, `'`, `&` and a line break | The page is requested | The response contains the literal `</script>` only as the closing tag of the page's own script elements and of the data block; the data block parses as JSON and returns each value unchanged | integration, data-driven over the three values |
| AC-CC4 | ⚠️ `PrivacyPolicyUrl` set in turn to: missing, empty, `javascript:alert(1)`, `JaVaScRiPt:alert(1)`, `data:text/html,x`, `//evil.example/p`, `policy.html`, `ftp://example.com/p`; then to `https://example.com/privacy` and `/privacy` | The host starts | Start fails naming `Cloudstrap:CookieConsent:PrivacyPolicyUrl` for each of the first eight; it starts for the last two. For one refused value, reading the options from a container that was built but never started (the WASM situation) throws with the same message | integration (host start), data-driven |
| AC-CC5 | `Purposes` empty; an `Id` missing; an `Id` `Ana lytics`; two purposes with the same `Id`; a purpose without `Title`; `CookieName` `a;b`; `CookieExpiresAfterDays` `0` and `731`; `Language` `english` | The host starts | Start fails naming the key and the fault for each | integration (host start), data-driven |
| AC-CC6 | UI culture `fr-BE` and no `Language`; then `Language: nl`; then UI culture `ja-JP` with no texts for `ja`; with `Translations:fr:Texts` and `Translations:fr:Purposes` set | The page is requested | The data block's language is `fr`, then `nl`, then `en`; the `fr` overrides and purpose texts are in the data block under `fr` | integration, data-driven |
| AC-CC7 | `CookieDomain` unset, then `example.com`; `IncludeStylesheet: false` | The page is requested | The data block carries no domain, then `example.com`; no stylesheet link is rendered and the rest is unchanged | integration |
| AC-CC8 | ⚠️ A container built with `AddCloudstrapCookieConsent()` (one required, one optional purpose) and a fake browser edge (`IJSRuntime`) that in turn: has no stored choice, reports the optional purpose granted, raises a change to refused, throws, is absent (static rendering) | Code asks `ICookieConsent` about the optional purpose, the required purpose and an unknown id, subscribes to changes, and reopens the preferences | The rules the service owns hold: the required purpose is "granted" in every state and the browser is not asked for it; the optional purpose is "not granted" with no stored choice, on a throwing browser edge and on an absent one, and nothing throws to the caller (BR-8); "granted" only when the browser edge reports it; the unknown id is "not granted"; the subscriber receives the change with the purpose id and the new value; reopening makes exactly one call to the browser edge | integration: real DI container, only `IJSRuntime` faked |
| AC-CC9 | The package project | Its closure, surface, files and text are inspected | Dependencies: `Microsoft.AspNetCore.Components.Web` and `Microsoft.Extensions.Options.ConfigurationExtensions` only, no `FrameworkReference`, no project reference, no `Aspire.*` (AC-ASP2); public types sealed or static with XML docs; `THIRD-PARTY-NOTICES.txt` is packed and holds orejime's licence text and one notice per embedded component listed in the manifest; the SHA-256 of every vendored file equals the manifest's; the README names orejime, its version, licence and source; zero `Nihdi`/`NIHDI`/`Riziv`/`riziv-inami`/`dtrum`/`_paq`/`matomo` in the package folder outside the vendored bundle | unit: package surface, closure, vendor-manifest and hygiene tripwires; the final review opens the Release `.nupkg` and lists `staticwebassets/` and the notices file |
| AC-CC10 | The Blazor Server demo sending an enforced `Content-Security-Policy: default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'self'` on its pages, with one required and one optional purpose and a demo script marked for the optional purpose | A fresh browser opens the home page; then accepts all; then reloads; then reopens the preferences through the demo's link and withdraws the optional purpose | First: the banner is visible, no consent cookie exists, the marked script has not run, the browser reported no policy violation and requested nothing from another origin. After accepting: the cookie `cloudstrap-consent` exists (`path=/`, `SameSite=Lax`, host-only) and its decoded value holds the two purpose ids with `true`/`false` and nothing else, the marked script has run, the page shows the choice it received through `cloudstrap:consent-changed`. After reload: no banner, the choice is still shown. After withdrawing: the page shows the optional purpose as refused | E2E in `Cloudstrap.Demo.E2E.Tests`, written in the final review |
| AC-CC11 | The WASM demo with the banner in its layout and a page element bound to `ICookieConsent` | A fresh browser opens the app, sees "not granted", accepts all | The banner appears after the app starts; the element switches to "granted" without a reload; a reload keeps "granted" and shows no banner. This is the only proof of activation in an interactive client and of the real calls between `ICookieConsent` and the package's script (finding 14) | E2E in `Cloudstrap.Demo.E2E.Tests`, written in the final review |
| AC-CC12 | A host with a page holding `CookieConsentBanner` and no `AddCloudstrapCookieConsent()` | The page is requested | The request fails with BR-11's message | integration |
| AC-CC13 | The package's script as the test host serves it, and the names `ICookieConsent`'s implementation calls in the browser | The script is fetched over HTTP | It exports every function name the implementation calls, and contains the event name `cloudstrap:consent-changed`, the data block id and the attribute `data-cloudstrap-cookie-consent`; the names are taken from the implementation's own constants, not repeated in the test | integration: over HTTP on the test host — a tripwire against a renamed function, not a proof that the functions work (AC-CC11 is) |

## Constraints

- ⚠️ Public API — a new package: `AddCloudstrapCookieConsent`, `CookieConsentBanner`, `CookieConsentOptions` (+ the purpose options), `ICookieConsent`; and a JavaScript contract other packages build on (the event name and its detail, the data block id, the `data-cloudstrap-cookie-consent` attribute).
- ⚠️ New third-party dependency, vendored — **orejime** (BSD-3-Clause per the banner of the source's copy; current licence to be verified at pin time, Q-1) with the components embedded in its bundle (Preact, react-modal, prop-types and others seen in v2.2.1; MIT where a header was readable, the rest to be verified). Obligation: redistribute the copyright notice, the licence conditions and the disclaimer with the package — `THIRD-PARTY-NOTICES.txt` in the `.nupkg`, banners kept in the files, no use of the authors' names for endorsement. Not a `PackageReference`: no NuGet audit covers it, so the manifest (version, source, hashes) is the record and an upgrade is a deliberate change.
- ⚠️ Dependency move — `Microsoft.AspNetCore.Components.Web` (MIT, already pinned at 10.0.10) leaves the "demo apps + E2E only" group of `src/Directory.Packages.props` for a shipped group; no version change.
- ⚠️ Personal data — the package records a consent choice in the visitor's browser; BR-2, BR-7 and BR-8 are its privacy rules. It is a technical aid: it does not make an application compliant, and the README says so.
- No authentication code is touched.
- The package is a leaf: it references no other `Cloudstrap.*` package (backlog: depends on #0 only), so it loads in a WASM client.
- Aspire: no overlap with ServiceDefaults; AC-ASP2 holds by AC-CC9.

## Out of scope

- Analytics of any kind, the Matomo consent calls and Matomo's detection of the banner (#22); Dynatrace.
- MVC and Razor Pages helpers (Q-8); a CSP header feature in `Cloudstrap.BlazorServer` or any other package (the demo sets its own header).
- Server-side reading of the consent cookie, a consent log or proof-of-consent store, geolocation rules, IAB TCF.
- A Cloudstrap theme or design for the banner; a build pipeline that compiles orejime from source (the upstream distribution files are vendored as released).
- The source's institute texts and stylesheet.
- More than one `CookieConsentBanner` on a page: unsupported, said in the README; no rule and no test.
- What orejime does by itself and Cloudstrap adds nothing to: asking again when the purpose list changed since the last visit, deleting a withdrawn purpose's cookies, the `Secure` attribute. Documented from the pinned version, not tested here.
- A browser test of `CookieDomain` (it needs a real registrable domain): the value is checked up to the configuration handed to orejime (AC-CC7).

## Slices

| # | Slice | AC | Outer test | Human check | State |
|---|-------|----|-----------|-------------|-------|
| 1 ⚠️ | A visitor of a server-rendered app sees the consent banner and decides, with everything served from the app's origin, after one registration call and one component; shown in the Blazor Server demo under the strict policy. Single slice: nothing to judge on a stub (the banner is orejime's own UI, and there is no backend to fake) | AC-CC1, AC-CC2, AC-CC3, AC-CC9 (the banner half of AC-CC10's demo change; its E2E in the final review) | a host with the call and a page with the component → the HTML has the link, the container and a JSON data block with the configured purposes and policy URL and no pre-selected purpose, no inline script or style, only relative URLs; every asset URL answers 200; a title of `</script><script>alert(1)</script>` stays data | run IdP, Api and the Blazor Server demo (`src/demo/README.md`); open http://127.0.0.1:5340/ in a private window with the developer tools open → the banner shows, the optional purpose is off, the console has no Content-Security-Policy message, the network tab lists only 127.0.0.1:5340; refuse → the banner closes and the cookie `cloudstrap-consent` exists; clear the cookie, reload, accept → the same with the purpose on; reload → no banner. A policy message in the console is BR-10: report it, do not work around it | todo |
| 2 ⚠️ | A developer who misconfigures the banner is stopped with the key or the call to fix, and can set language, texts, cookie name, domain and lifetime | AC-CC4, AC-CC5, AC-CC6, AC-CC7, AC-CC12 | host start with each bad value → fails naming the key; the component without the registration call → fails naming the call; UI culture `fr-BE` → language `fr` and the `fr` overrides in the data block; `ja-JP` → `en`; a cookie domain → in the data block | start the Blazor Server demo with `--Cloudstrap:CookieConsent:PrivacyPolicyUrl=javascript:alert(1)` → it refuses to start and names the key; start it with `--Cloudstrap:CookieConsent:Language=fr` → the banner is in French | todo |
| 3 ⚠️ | Other code can act on the choice: a script hears `cloudstrap:consent-changed`, a marked script runs only after consent, a link reopens the preferences, and code in an interactive app asks `ICookieConsent`; the banner activates in a WASM client; shown in both demos. One slice: the in-process test can reach only `ICookieConsent`'s own rules and the script's names; activation in a WASM client and the real calls are provable in the browser only (AC-CC11), so they cannot carry a slice of their own | AC-CC8, AC-CC13 (the rest of AC-CC10's demo change and AC-CC11's; their E2E in the final review) | a real container with only the browser edge faked: no stored choice, a throwing or an absent browser edge → optional "not granted", required "granted", no exception; granted only when the browser edge reports it; a change → the subscriber is told; reopen → one call; the served script exports every function the service calls | Blazor Server demo, private window at http://127.0.0.1:5340/ → the page says the statistics purpose is refused and the demo statistics line is empty; accept → both change without a reload; "Cookie settings" → the dialog opens, withdraw → the page says refused. WASM demo (IdP, Api, Bff), private window at http://127.0.0.1:5300/ → the banner shows and the indicator says "not granted"; accept → "granted" without a reload; reload → still "granted", no banner | todo |

After Slice 3: the final review (feature gate, code analysis, `spec-reviewer`, and `security-review` once over the whole diff because the slices are ⚠️), with the AC-CC10 and AC-CC11 E2E tests and the inspection of the Release `.nupkg`.

Before Slice 1's first test, the builder carries out Q-1's verification (version, licences, last release) and writes the result into Findings; a result outside the recommended answer stops the build.

## Scaffold

Checked against the code on 2026-12-05 (`8f3f4ab`); files marked create do not exist yet. Names of vendored files follow the upstream distribution of the pinned version and are fixed in the manifest at Slice 1.

### Slice 1

| File | Change | Why |
|------|--------|-----|
| `src/Cloudstrap.CookieConsent/Cloudstrap.CookieConsent.csproj` | create | shipped Razor class library (`Microsoft.NET.Sdk.Razor`, `SupportedPlatform` browser); `PackageReference` to `Microsoft.AspNetCore.Components.Web` and `Microsoft.Extensions.Options.ConfigurationExtensions` only; packs `README.md` and `THIRD-PARTY-NOTICES.txt`; `InternalsVisibleTo` the test project |
| `src/Cloudstrap.CookieConsent/ServiceCollectionExtensions.cs` | create | `AddCloudstrapCookieConsent(this IServiceCollection, Action<CookieConsentOptions>?)`: binds `Cloudstrap:CookieConsent` |
| `src/Cloudstrap.CookieConsent/CookieConsentOptions.cs`, `CookieConsentPurposeOptions.cs` | create | the options of Behavior (the keys Slice 1 reads: policy URL, purposes, cookie name, lifetime) |
| `src/Cloudstrap.CookieConsent/CookieConsentBanner.razor`, `CookieConsentBanner.razor.cs` | create | the component: link, container, JSON data block (BR-1, BR-3). The JSON is produced with the default escaping encoder (it writes `<`, `>`, `&`, `'` as `\u…`) and emitted as raw markup, because the renderer's HTML encoding would corrupt JSON inside a script element; the encoder is never relaxed to make a test pass |
| `src/Cloudstrap.CookieConsent/CookieConsentClientConfiguration.cs` | create | internal mapping from the options to the data block's shape |
| `src/Cloudstrap.CookieConsent/_Imports.razor` | create | component usings |
| `src/Cloudstrap.CookieConsent/wwwroot/Cloudstrap.CookieConsent.lib.module.js` | create | the JS initializer: activates after the framework starts (Blazor Web App and WebAssembly hooks) |
| `src/Cloudstrap.CookieConsent/wwwroot/cloudstrap-cookie-consent.js` | create | Cloudstrap's own glue: reads the data block, maps it to orejime's configuration (no purpose pre-selected), loads and starts orejime once |
| `src/Cloudstrap.CookieConsent/wwwroot/orejime/*` | create | the upstream orejime script and stylesheet of the pinned version, unmodified, banners kept |
| `src/Cloudstrap.CookieConsent/wwwroot/orejime/vendor-manifest.json` | create | version, source URL, SHA-256 per vendored file, embedded components with their licences |
| `src/Cloudstrap.CookieConsent/THIRD-PARTY-NOTICES.txt` | create | orejime's licence text and the notices of its embedded components |
| `src/Cloudstrap.CookieConsent/README.md` | create | setup, options, the CSP statement, static-versus-interactive notes, one banner per page, what orejime does by itself, the MVC note (Q-8), "not a compliance guarantee", third-party section |
| `src/Directory.Packages.props` | modify | move `Microsoft.AspNetCore.Components.Web` to a shipped group with a comment for #21; no version change |
| `src/Cloudstrap.sln` | modify | the package and its test project |
| `src/Test/UnitTest/Cloudstrap.CookieConsent.Tests/Cloudstrap.CookieConsent.Tests.csproj` | create | Razor SDK test project with the ASP.NET Core framework reference and `Microsoft.AspNetCore.TestHost` (the `Cloudstrap.BlazorServer.Tests` pattern); references the package only |
| `src/Test/UnitTest/Cloudstrap.CookieConsent.Tests/Infrastructure/CookieConsentTestHost.cs` | create | a plain ASP.NET Core host on TestServer with Razor components and static web assets, registering through `AddCloudstrapCookieConsent` |
| `src/Test/UnitTest/Cloudstrap.CookieConsent.Tests/Fixtures/App.razor`, `BannerPage.razor`, `_Imports.razor` | create | the fixture root and the page holding the component |
| `src/Test/UnitTest/Cloudstrap.CookieConsent.Tests/BannerRenderingTests.cs` | create | AC-CC1, AC-CC2, AC-CC3 |
| `src/Test/UnitTest/Cloudstrap.CookieConsent.Tests/PackageSurfaceTests.cs`, `VendorManifestTests.cs`, `RepositoryHygieneTests.cs` | create | AC-CC9 |
| `.claude/spec-driven.json` | modify | the new test executable in `verify.commands` |
| `CLAUDE.md` | modify | the new test project in § Pack values **Test projects** |
| `src/demo/BlazorServer/Cloudstrap.Demo.BlazorServer.csproj` | modify | reference the package |
| `src/demo/BlazorServer/Program.cs` | modify | `builder.Services.AddCloudstrapCookieConsent()`; a demo-only middleware that adds the AC-CC10 `Content-Security-Policy` to responses outside `/hangfire` |
| `src/demo/BlazorServer/appsettings.json` | modify | `Cloudstrap:CookieConsent`: `PrivacyPolicyUrl` `/privacy`, purposes `essential` (required) and `statistics` (optional) |
| `src/demo/BlazorServer/Components/Layout/MainLayout.razor` | modify | `<CookieConsentBanner />`; the inline `style` attribute removed (the policy refuses it) |
| `src/demo/BlazorServer/Components/Pages/Privacy.razor` | create | the anonymous policy page the banner links to |
| `src/demo/BlazorServer/wwwroot/app.css` | create | the layout style moved out of the attribute |
| `src/demo/BlazorServer/Components/App.razor` | modify | link `app.css` |
| `src/demo/BlazorServer/README.md`, `src/demo/README.md` | modify | the feature row and the policy note |
| `docs/extraction-backlog.md` | modify | #21 State |
| DI registrations and wiring | create | `AddCloudstrapCookieConsent` registers the options bound to `Cloudstrap:CookieConsent`; the demo calls it before `Build()` and places the component in `MainLayout`; the demo's policy middleware is the first middleware of the pipeline, added with `app.Use` before `app.UseCloudstrapBlazorServer<App>(…)`, so the header is on every response of that pipeline (pages, static assets, `_framework`), skipped for paths under `/hangfire`; it does not change the composite's fixed order. The policy restricts loads, not navigations, so the sign-in redirect to the IdP is unaffected; the test host calls `AddCloudstrapCookieConsent` and maps the fixture `App` |

### Slice 2

| File | Change | Why |
|------|--------|-----|
| `src/Cloudstrap.CookieConsent/CookieConsentOptionsValidator.cs` | create | BR-4, BR-5, BR-6 with their messages |
| `src/Cloudstrap.CookieConsent/CookieConsentOptions.cs` | modify | `CookieDomain`, `Language`, `Translations`, `IncludeStylesheet` |
| `src/Cloudstrap.CookieConsent/CookieConsentTranslationOptions.cs` | create | per-language `Texts` and `Purposes` overrides |
| `src/Cloudstrap.CookieConsent/CookieConsentClientConfiguration.cs` | modify | language resolution (option, UI culture two-letter code, `en` fallback; invariant, no formatting), translations, cookie domain |
| `src/Cloudstrap.CookieConsent/CookieConsentBanner.razor` | modify | `IncludeStylesheet` |
| `src/Cloudstrap.CookieConsent/wwwroot/cloudstrap-cookie-consent.js` | modify | pass language, translations and cookie domain to orejime |
| `src/Cloudstrap.CookieConsent/ServiceCollectionExtensions.cs` | modify | register the validator, validate on start; register the internal marker BR-11 looks for |
| `src/Cloudstrap.CookieConsent/CookieConsentBanner.razor.cs` | modify | BR-11: fail with its message when the registration is missing |
| `src/Cloudstrap.CookieConsent/README.md` | modify | the validation messages and the pinned version's translation keys |
| `src/Test/UnitTest/Cloudstrap.CookieConsent.Tests/MisconfigurationTests.cs` | create | AC-CC4, AC-CC5, AC-CC12 |
| `src/Test/UnitTest/Cloudstrap.CookieConsent.Tests/LanguageAndCookieTests.cs` | create | AC-CC6, AC-CC7 |
| DI registrations and wiring | modify | the validator registered as `IValidateOptions<CookieConsentOptions>` with `ValidateOnStart`. `ValidateOnStart` is expected in `Microsoft.Extensions.Options` (recalled, not verified; no shipped package uses it yet): if it needs `Microsoft.Extensions.Hosting.Abstractions`, that changes AC-CC9's dependency list and goes through `amend-spec` |

### Slice 3

| File | Change | Why |
|------|--------|-----|
| `src/Cloudstrap.CookieConsent/ICookieConsent.cs` | create | the public seam: granted per purpose, change notification, reopen |
| `src/Cloudstrap.CookieConsent/CookieConsentService.cs` | create | internal implementation over `IJSRuntime`; BR-8 |
| `src/Cloudstrap.CookieConsent/CookieConsentBanner.razor.cs` | modify | activation after an interactive first render |
| `src/Cloudstrap.CookieConsent/wwwroot/cloudstrap-cookie-consent.js` | modify | raise `cloudstrap:consent-changed` at activation and at every change; handle `data-cloudstrap-cookie-consent="open"`; the functions the service calls (state, subscribe, open) |
| `src/Cloudstrap.CookieConsent/ServiceCollectionExtensions.cs` | modify | register `ICookieConsent` |
| `src/Cloudstrap.CookieConsent/README.md` | modify | the event contract, the opt-in markup, the reopen attribute, `ICookieConsent`, the WASM setup |
| `src/Test/UnitTest/Cloudstrap.CookieConsent.Tests/Infrastructure/FakeBrowser.cs` | create | the faked browser edge (`IJSRuntime`) |
| `src/Test/UnitTest/Cloudstrap.CookieConsent.Tests/CookieConsentServiceTests.cs` | create | AC-CC8, AC-CC13 |
| `src/Test/UnitTest/Cloudstrap.CookieConsent.Tests/PackageSurfaceTests.cs` | modify | the new public interface |
| `src/demo/BlazorServer/Components/Layout/MainLayout.razor` | modify | a "Cookie settings" link with `data-cloudstrap-cookie-consent="open"` |
| `src/demo/BlazorServer/Components/Pages/Home.razor` | modify | an element showing the choice received through the event, and the element the demo opt-in script fills |
| `src/demo/BlazorServer/wwwroot/demo-consent.js`, `wwwroot/demo-statistics.js` | create | the page's listener for the event; the script marked for `statistics` |
| `src/demo/BlazorServer/Components/App.razor` | modify | reference `demo-consent.js` and the marked `demo-statistics.js` |
| `src/demo/BlazorServer/README.md` | modify | the seam rows |
| `src/demo/BlazorWasm/Presentation/Cloudstrap.Demo.BlazorWasm.Presentation.csproj` | modify | reference the package |
| `src/demo/BlazorWasm/Presentation/Shared/MainLayout.razor` | modify | `<CookieConsentBanner />`, a consent indicator bound to `ICookieConsent`, a "Cookie settings" link |
| `src/demo/BlazorWasm/Client/Program.cs` | modify | `builder.Services.AddCloudstrapCookieConsent()` |
| `src/demo/BlazorWasm/Client/wwwroot/appsettings.json` | modify | `Cloudstrap:CookieConsent` (policy URL, the two purposes) |
| `src/demo/BlazorWasm/README.md` | modify | the feature row |
| DI registrations and wiring | modify | `AddCloudstrapCookieConsent` adds `ICookieConsent` (scoped) → `CookieConsentService`; the WASM client calls it; the layout injects `ICookieConsent` |

### Final review

| File | Change | Why |
|------|--------|-----|
| `src/Test/E2E/Cloudstrap.Demo.E2E.Tests/BlazorServerTests.cs` | modify | AC-CC10 on the host this fixture already starts (5340) |
| `src/Test/E2E/Cloudstrap.Demo.E2E.Tests/CookieConsentTests.cs` | create | AC-CC11 on the WASM demo (5300) |
