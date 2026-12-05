# Spec: Dashboard backend — `Cloudstrap.Dashboard.Contracts` + `Cloudstrap.Dashboard.Api` (extraction deliverable #19)

## Status

- 2026-12-05: written on the job branch `zyggy/01M932D1S1GGCPJWX0KX1091E0` from `origin/main` @ `8f3f4ab` (which holds `origin/dev` @ `5d46011` through pull request #9). The job's tool rules allow no branch switch, so the spec branch `feature/dashboard-backend` from `origin/dev` is **still to be created**; this file moves there before approval.
- 2026-12-05: investigation done (job `01M932D1S1GGCPJWX0KX1091E0`, unattended: no interview was held, so every open question carries a recommendation).
- 2026-12-05: spec written as a **Draft** on the recommended answers. Not approved: Q-1…Q-12 wait for the owner.
- 2026-12-05: critic run, one pass: verdict "not ready, 6 blocking" (report `artifacts/19-DashboardBackend-critic-report.md`, ignored by git, so the findings are listed here). Worked in: **B-1** the scope rule had no dangerous variants and no boundary → BR-3 now requires `{prefix}-`, refuses `/`, `$`, `%`, and AC-DB8 / AC-DB13 carry the sibling-system, casing and sub-queue-path rows; **B-2** 401 / 403 was checked on three routes only → AC-DB18 sweeps every route and the endpoint metadata; **B-3** "all" was silently capped → `BulkResultDto` with `LimitReached` (BR-5, AC-DB11), and the purge no longer leans on an unverified SDK call; **B-4** `DiagnosticsInfoDto` had untyped members and a base address against BR-10 → the members are typed and BR-10 states the one exception, without user-info or query; **B-5** how the in-memory seam meets the "connection resolves" predicate → Behavior § Service Bus connection (lazy clients, placeholder namespace, replaced seam). **B-6** (the retry design rests on two unverified facts) is narrowed, not closed: neither fact is relied on any more, and both go to Q-12's job. Also taken from the improvements: BR-13 / AC-DB19 (the opt-out against a role or policy) and a claim marker that makes AC-DB1's log assertion able to fail. Not taken, for the owner to weigh at approval: splitting Slice 3 (about seven behaviors) and Slice 5, and moving AC-DB15's closure checks earlier.

## Goal

An operations engineer signed in to a consumer's application can, after one registration call and one mapping call on an ASP.NET Core host, list the Azure Service Bus queues, topics and subscriptions of their own system, peek the messages of a queue, retry or purge them, read the host's diagnostics, and any signed-in user can read their own claims to pass on to support — without message decryption, and never outside the system's own entities.

## Findings

Sources read in the read-only reference repo (`D:\source\Nihdi-Core-Configuration\Nihdi-Core-Configuration\src\`): `Nihdi.Core.Configuration.Dashboard\README.md`; all of `Dashboard.Contracts\` (csproj, 9 types); in `Dashboard.Api\`: the csproj, `README.md`, `IServiceCollectionExtensions.cs`, the four controllers, `GetDiagnosticsQuery`, `GetMyClaimsQuery`, `GetQueuesQuery`, `GetTopicsQuery`, `GetSubscriptionsQuery`, `ServiceBusService`, `ServiceBusAdministrationService`, `CertificateService` (head), the handlers `PeekAllMessages`, `RetryMessage`, `RetryAllMessagesUnfiltered`, `PurgeAllMessages`, the six `Shared\` helpers, `Functionalities\ServiceBus\Extensions\IServiceCollectionExtension.cs`; and `Nihdi.Core.Configuration\Settings\Dashboard\DashboardConfiguration.cs`. **Not opened**: the handlers `PeekMessages`, `PurgeMessage`, `PurgeMessagesFiltered`, `RetryAllMessagesFiltered`, `DecryptMessage`, `MessageDecryptionService`, the command records and the query interfaces (their shape is known from the controllers and helpers that call them), and the source test project `Test\Dashboard.Tests\` (file list only: controller tests for Diagnostics, MyClaims and Queue, `GetMyClaimsQueryTests`, `ServiceBusServiceTests`) — Q-12.

In this repository: `docs/extraction-backlog.md` §19 and porting rules; `_specs/Cloudstrap.md` (Decisions Made rows *Message encryption*, *Dashboard scope*, *Functional primitives*; the package map); `_specs/14-Messaging.md` (D-2, deliberate behavior change 3); `_specs/18-HangfireDashboardProxy/spec.md` (the Draft this one follows); the code of `src/Cloudstrap.Messaging/` (`AzureServiceBusOptions.cs`, `DeadLetterOptions.cs`, `MessagingTransportSetup.cs`, `CloudstrapRoutingConvention.cs`, `MessagingRegistrationState.cs`), `src/Cloudstrap.Core/ApplicationOptions.cs`, `src/Cloudstrap.WebApi/` (`WebApplicationBuilderExtensions.cs`, `WebApiPipelineOptions.cs`), `src/Test/UnitTest/Cloudstrap.WebApi.Tests/Infrastructure/WebApiTestHost.cs`, `src/demo/Api/` (`Program.cs`, `appsettings.json`, csproj), `src/demo/Shared/IdentityProvider/TestIdentityProviderSeed.cs` (grep), `src/Directory.Packages.props` (grep), `.claude/spec-driven.json`. Nothing was compiled or run: the job's tool rules allow no build.

1. **What the source is.** Two packages. `Dashboard.Contracts` has no reference at all and holds the DTOs and the settings type. `Dashboard.Api` is a `Microsoft.NET.Sdk.Web` library referencing `Azure.Messaging.ServiceBus` 7.20.1, `Scrutor` 7.0.0, the Core package, the NServiceBus package and `Nihdi.Core.Functional`; `AddDashboardApi(services, nihdiConfiguration, logger)` registers two Azure SDK clients, two wrapper services, the decryption services, an `IHttpClientFactory`, a Scrutor scan and the package's MVC controllers as an application part — both csproj files, `IServiceCollectionExtensions.cs`.
2. **Port decisions, per public type and feature.** Verdicts as `docs/extraction-backlog.md` § Porting rules defines them.

   **`Dashboard.Contracts`**

   | Source type / feature | Verdict | Target | Why |
   |---|---|---|---|
   | `DashboardConfiguration` (`MaxPeekMessages` 1000, `AccessRole`) | **Port** | `DashboardOptions` in `Cloudstrap.Dashboard.Contracts`, section `Cloudstrap:Dashboard`; `AccessRole` → `RequiredRole` | Backlog decision: the settings live here so `Cloudstrap.Core` stays a leaf (checked: `src/Cloudstrap.Core/` has no dashboard type). `RequiredRole` is the name #16 already uses for the same thing. |
   | The `TypeForwardedTo` stub in the old Core `Settings\Dashboard\` | **Drop** | — | Binary compatibility with a package Cloudstrap never shipped. |
   | `QueueInfoDto` (`Name`, `ActiveMessageCount` as `int`) | **Redesign** | same name; counts as `long`; plus `DeadLetterMessageCount` (Q-5) | The source casts the SDK's `long` to `int`. The source README promises "queues with dead letter messages are highlighted", yet the DTO has no such count. |
   | `TopicInfoDto`, `SubscriptionInfoDto` | **Port** | same names, sealed records | Plain shapes; nothing enterprise-specific. |
   | `MessageDto` (`Id`, `Body`, `Label`, `EnqueuedTime`, `ScheduledEnqueueTime`, `DeliveryCount`, `ContentType`, `Properties` as `Dictionary<string, object>`) | **Redesign** | same name; `SequenceNumber` added (Q-6); times as UTC `DateTimeOffset`; `Properties` as string values | `object` values do not survive System.Text.Json in a WASM client (they come back as `JsonElement`); `DateTime` loses the offset; `MessageId` is not unique on Service Bus (finding 9). |
   | `DiagnosticsInfoDto` | **Redesign** | same name, without `UserClaims`, cookies as names only, `ConnectivityResults` → health-check results (Q-8, Q-9) | Findings 7 and 8. |
   | `MyClaimsDto`, `ClaimDto` | **Port** | same names | Small, deliberate, well reasoned in the source ("computed from the principal of the current request — no parameter can select another user"). |
   | `DecryptMessageRequest` | **Drop** | — | Founding decision: message encryption and the dashboard's decryption are dropped permanently. |

   **`Dashboard.Api`**

   | Source type / feature | Verdict | Target | Why |
   |---|---|---|---|
   | `AddDashboardApi(services, NihdiConfiguration, ILogger)` | **Redesign** | `builder.AddCloudstrapDashboardApi(configure?)` + `endpoints.MapCloudstrapDashboardApi()` | Options pattern of #1 instead of a configuration object and a bootstrap logger passed in; a separate mapping call gives the path override and the authorization the source lacks (finding 4). |
   | `AddAzureServiceBusAdministration` (second, near-identical registration) | **Drop** | — | Duplicate of the above. |
   | MVC controllers added as an application part (`QueueController`, `TopicController`, `DiagnosticsController`, `MyClaimsController`), fixed routes `api/servicebus/**` and `api/dashboard/**` | **Redesign** | endpoints mapped by `MapCloudstrapDashboardApi` under one overridable prefix | An application part gives the host no say over the route prefix or the policy ("every convention has an override"), forces MVC on the host, and the controllers map errors by matching substrings of error text (finding 6). The actions themselves are ported one by one below. |
   | Queue list, filtered by the business-system prefix (`GetQueuesQuery`) | **Port** | `GET …/servicebus/queues` | Core of the goal. `BusinessSystemName` → the shipped `SystemName`. |
   | Peek (`peek`, default 10) and peek-all (`peek-all`, sequence-number batching in `BatchingHelper`) | **Redesign** | one `GET …/queues/{queue}/messages?max=` | Two routes do the same thing with different defaults; the batching (100 per SDK call) is ported. `MaxPeekMessages` becomes a server-side limit: in the source only the UI honours it and the API accepts up to 100 000. |
   | `POST {queue}/receive`, `GET topics/{t}/subscriptions/{s}/peek` | **Drop** | — | Both are stubs answering 501. |
   | Retry one / selected / all (`RetryMessage*`, `RetryMessageHelper`, `MessageFinderHelper`) | **Redesign** | `POST …/messages/{sequenceNumber}/retry`, `…/messages/retry`, `…/messages/retry-all` | The capability is the goal's; the design is NServiceBus's: the destination is read from the `NServiceBus.FailedQ` header, which no Wolverine node writes (findings 3 and 5). |
   | Purge one / selected / all (`PurgeMessage*`) | **Redesign** | `DELETE …/messages/{sequenceNumber}`, `POST …/messages/purge`, `POST …/messages/purge-all` | The source sends the selected ids in the body of a `DELETE`, which intermediaries may drop; the scope and limit rules are missing (finding 4). |
   | `POST queues/decrypt`, `DecryptMessageCommand(+Handler)`, `IMessageDecryptionService`, `MessageDecryptionService`, `ICertificateService`, `CertificateService`, `CommandValidationHelper.ValidateEncryptedBody` | **Drop** | — | Founding decision (encryption dropped). |
   | Topic list, subscription list (`GetTopicsQuery`, `GetSubscriptionsQuery`) | **Port** (scope: Q-7) | `GET …/servicebus/topics`, `GET …/topics/{topic}/subscriptions` | Read-only overview. The source logs a prefix for topics but never applies it (finding 4). |
   | Diagnostics (`DiagnosticsController`, `GetDiagnosticsQuery`) | **Redesign** | `GET …/diagnostics` | Findings 7 and 8. |
   | Claims viewer (`MyClaimsController`, `GetMyClaimsQuery`) | **Port** | `GET …/claims` | Finding 2 table above; `Cache-Control: no-store` and "never log the payload" are kept. |
   | `IServiceBusService` / `ServiceBusService`, `IServiceBusAdministrationService` / `ServiceBusAdministrationService` (public wrappers over the two SDK clients) | **Redesign** | one **internal** seam over the SDK, the only thing the tests fake | Needed for tests without Azure; no reason to be public. The one-receiver-per-queue rule of `ServiceBusService` (a lock token is bound to the receiver's link) is kept. |
   | Hand-rolled retry loops in `ServiceBusAdministrationService` (3 attempts, backoff, transient classification) | **Replace** | the Azure SDK's own retry policy on the client options | The SDK already retries transient failures; about 300 lines disappear. |
   | Credential selection (`IsRunningInAks` → `WorkloadIdentityCredential`, else `ClientSecretCredential` from tenant / client id / secret in configuration) | **Replace** | `DefaultAzureCredential` with a namespace, or a named `ConnectionStrings:` entry — as #14 does | Host sniffing defaults to Drop (porting rules); a client secret in the settings model is what #14 already refused (`AzureServiceBusOptions`: "deliberately no tenant, client id, secret or key setting"). |
   | `AmqpWebSockets` forced on the client | **Redesign** | SDK default transport; a code hook on the configurator reaches the client options | An enterprise firewall choice, not a library default (Q-11). |
   | Scrutor scan of `*Handler` / `*Query` | **Drop** | explicit internal registrations | A handful of internal types; one dependency less in this package. |
   | `ICommandHandler<,>`, `Result<T>`, `Unit` from `Nihdi.Core.Functional` | **Replace** | LanguageExt.Core (Q-10) | Founding and backlog decision. |
   | Public helpers `BatchingHelper`, `MessageFinderHelper`, `MessageMappingHelper`, `RetryMessageHelper`, `CommandValidationHelper`, `ServiceBusErrorHandler`; public command records and query interfaces | **Redesign** | internal | Implementation detail made public by accident; `BatchingHelper.FindMessageByIdInBatchesAsync` has no caller in the files read. |
   | `services.AddHttpClient()` for the connectivity probes | **Drop** | — | Follows Q-9. |
3. **Where Cloudstrap's failed messages actually are.** #14 changed dead-lettering: with a durability provider, a Wolverine node's dead letters land in the SQL message store's dead-letter table, not on Service Bus; `{SystemName}-error` is applied as the transport-level error queue name "wherever one materializes" (`MessagingTransportSetup.cs` sets it on the node's inbox queue; `_specs/14-Messaging.md` D-2 and behavior change 3). So on a durable Cloudstrap node the source's headline use — browse the error queue, retry, purge — finds an empty queue. What Service Bus still holds: each queue's and subscription's **native dead-letter sub-queue** (delivery count exceeded, expiry) and, on non-durable nodes, the `{SystemName}-error` queue. **Not verified**: which application properties Wolverine 6.39.1 writes on a message it moves to that error queue (the original queue name among them, or not) — the job could not read the package (Q-2, Q-3).
4. **The source API authorizes less than its README says** (⚠️ security). Every controller carries a bare `[Authorize]`; `AccessRole` is enforced only in the Blazor components (README § Architecture: "The Dashboard.Api inherits security from its hosting application"). The prefix is applied only when *listing* queues: peek, retry and purge take any queue name from the route, and the topic query never filters. So any authenticated caller of the hosting API can purge any queue of the namespace. The retry destination is read from a message header and used as is. Known from `QueueController.cs`, `TopicController.cs`, `GetQueuesQuery.cs`, `GetTopicsQuery.cs`, `RetryMessageHelper.cs`, and a grep for `BusinessSystemName|AccessRole` over `Dashboard.Api\` (two hits, both in list queries).
5. **Finding one message means locking others.** Service Bus cannot receive by id: `MessageFinderHelper` receives batches under peek-lock and abandons every message that is not the target. On a regular queue each abandon spends one delivery attempt of an unrelated message, and a message that reaches the queue's maximum is dead-lettered by the broker. The retry itself is a send followed by a complete, not atomic: when the complete fails the message exists twice. The source accepts both silently. **Recalled, not verified**: recent `Azure.Messaging.ServiceBus` versions have a batch delete on the receiver (`DeleteMessagesAsync` / `PurgeMessagesAsync`) that could Replace the purge-all receive loop. The Draft does not rely on it: the loop is the specified mechanism (Behavior § Purge); the check belongs to Q-12's job.
6. **Errors leak and are matched as text.** Handlers return `Result<T>.Failure("… {ex.Message}")`; controllers choose 400 / 404 / 500 with `result.Error.Contains("not found")` and put the error text, exception message included, in the response body — `QueueController.cs`, `ServiceBusErrorHandler.cs`, `PurgeAllMessagesCommandHandler.cs`.
7. **Diagnostics returns more than "non-sensitive" data** (⚠️ security). `DiagnosticsController` masks only `Authorization`; every other header is returned up to 150 characters — the `Cookie` header among them — and every cookie shorter than 101 characters is returned whole, which covers most session identifiers. It also returns the caller's claims (the claims endpoint exists for that), the machine name, the current directory and every configuration key name.
8. **The connectivity probes are enterprise conventions.** For each configured HTTP client `GetDiagnosticsQuery` calls `{scheme}://{host}:9000/health` (a fixed internal port), then `{base}/live`, then the authority's discovery document read from the enterprise security settings. Cloudstrap's hosts already expose their dependencies through the stock `IHealthChecksBuilder` (`AddCloudstrapWebApi` registers it; CLAUDE.md § Aspire Coexistence).
9. **`MessageId` is not an identity.** Service Bus does not enforce unique message ids unless duplicate detection is on; the source's retry and purge take the first message whose id matches (`MessageFinderHelper`). The sequence number is unique per entity and is already used by the source for peek paging (`BatchingHelper`).
10. **Dependencies.** `Azure.Identity` 1.21.0 and `Scrutor` are pinned in `src/Directory.Packages.props`. `Azure.Messaging.ServiceBus` is **not** pinned: it arrives only transitively through `WolverineFx.AzureServiceBus` (the comment at the Wolverine pins says so). `LanguageExt.Core` is **not** pinned anywhere: #19 would be its first consumer, and the founding spec leaves the type mapping "settled when the first consuming package is planned". Both are new `PackageReference`s — a risk area.
11. **A reference to `Cloudstrap.Messaging` would cost more than it gives.** The backlog lists #14 as a dependency. What the dashboard needs from it is two configuration keys (`Cloudstrap:Messaging:AzureServiceBus:FullyQualifiedNamespace` / `:ConnectionStringName`) and one naming convention (`{SystemName}-error`); a project reference would add Wolverine, its SQL Server and EF Core integrations and runtime compilation to the closure of every host that mounts the dashboard API — `Cloudstrap.Messaging.csproj` (Q-4).
12. **Who the API sees depends on where it is mounted.** On a JWT API behind #17's proxy in `Client` token mode, the caller is the front door's application: its claims have no user and no user role. The claims viewer and a role rule only mean what the source intends when the API runs in the host that signs the user in (a BFF or Blazor Server host), or receives the user's token. The demo Api is a pure JWT host whose tokens come from machine clients (`demo-machine`, `demo-bff`, both with audience `demo-api`; the seeded user's role is `tester`) — `src/demo/Api/Program.cs`, `TestIdentityProviderSeed.cs`. Where #20's UI finds this API is #20's question; this spec keeps the API mountable on any host that has authentication.
13. **No Service Bus in the tests or the demo today.** The demo hosts run the SQL Server transport (`src/demo/Api/appsettings.json`); `Cloudstrap.TestInfrastructure` offers LocalDB and Azurite helpers, nothing for Service Bus; CLAUDE.md § Test Conventions forbids live Azure in tests. Microsoft's Service Bus emulator is a Docker image; nothing in this repository starts containers (Q-1).
14. **Test levels and the reference.** `Cloudstrap.WebApi.Tests` boots a real pipeline on `TestServer` through the two calls a consumer writes (`WebApiTestHost`), with test tokens; `WebApiPipelineOptions.ConfigureEndpoints` is the hook where a host maps extra endpoints. A new `Cloudstrap.Dashboard.Api.Tests` project follows it: real host, real endpoints, real authorization and options; only Azure Service Bus is replaced, by an in-memory implementation of the internal seam.
15. **Risk areas touched**: auth (who may purge a queue; a claims endpoint), personal data (claims, message bodies), public API (two new packages), shared contracts (the DTOs #20 consumes), dependency updates (two new package references).

## Open questions

Unattended job: none was put to the owner. Each has the recommended answer first; the Draft below is written on it. The spec is not ready for approval until Q-1…Q-11 are answered. ⚠️ marks the security-relevant ones.

- [ ] **Q-1 — the Service Bus half cannot be shown in the demo or the E2E suite as the repository stands** (finding 13). (a) **Recommended**: the demo Api mounts the dashboard API; the E2E proves claims and diagnostics through the running app; the queue endpoints are proven by host-level integration tests on the in-memory seam, are not mapped in the demo (no Service Bus configured), and one manual check against a real namespace is listed for the owner before shipping. This leaves CLAUDE.md's "headline behavior demonstrated in the demo app" met only for the non-Service-Bus half — the owner accepts that or picks (b). (b) The E2E fixture starts Microsoft's Service Bus emulator in Docker (a new prerequisite for every developer machine and CI; its administration-API coverage is unverified). (c) A demo-only in-memory seam in the demo Api — rejected: it demonstrates a fake.
- [ ] **Q-2 — which messages the dashboard operates on** (finding 3). (a) **Recommended**: any in-scope queue and, with `subQueue=deadLetter`, its native dead-letter sub-queue; retry from a dead-letter sub-queue resends to its own queue. That covers a non-durable node's `{SystemName}-error` queue (a regular queue) and the broker's own dead letters. (b) Regular queues only, as the source — retry then depends entirely on Q-3. In both: the dead letters of a durable Wolverine node (SQL table) are **not** reachable; a dashboard over them is a feature the source never had and is left to a later deliverable.
- [ ] **Q-3 ⚠️ — the retry destination from a regular queue.** (a) **Recommended**: the name of the application property that holds the original queue is an option, `Cloudstrap:Dashboard:Api:ServiceBus:RetryDestinationProperty`, with no default; without it, or when a message lacks it, retry from a regular queue is refused (409), and the destination must itself be in scope. Before approval one read-only job establishes what Wolverine writes on the error queue; if it writes the origin, that property becomes the default. (b) Retry only from dead-letter sub-queues in v1 (no header is ever trusted).
- [ ] **Q-4 — the relation to `Cloudstrap.Messaging`** (finding 11). (a) **Recommended**: no package reference. `Cloudstrap.Dashboard.Api` has its own keys `Cloudstrap:Dashboard:Api:ServiceBus:FullyQualifiedNamespace` / `:ConnectionStringName` and, when both are unset, reads the same two keys under `Cloudstrap:Messaging:AzureServiceBus`, so a messaging host configures the namespace once; a test in the dashboard's test project (which may reference `Cloudstrap.Messaging`) pins the key names. (b) Reference `Cloudstrap.Messaging` and reuse its options type — the Wolverine closure on every dashboard host.
- [ ] **Q-5 — the queue's dead-letter count in `QueueInfoDto`.** (a) **Recommended**: add `DeadLetterMessageCount` (the runtime properties call already returns it; the source logs it and its README promises the highlight). (b) Leave the DTO as the source has it.
- [ ] **Q-6 ⚠️ — how a message is addressed for retry and purge** (finding 9). (a) **Recommended**: by sequence number (unique per entity), carried in `MessageDto`; purge is destructive and must not hit a second message that happens to share an id. (b) By `MessageId`, as the source: first match wins.
- [ ] **Q-7 ⚠️ — the scope of topics and subscriptions.** Cloudstrap names a topic after the event type and a subscription after the consuming workload (`CloudstrapRoutingConvention`), so the system prefix fits subscriptions, not topics. (a) **Recommended**: a subscription is in scope when its name starts with the prefix; a topic is listed when it has at least one in-scope subscription (one extra administration call per topic). (b) All topics of the namespace, as the source does in fact — names of other systems' topics become visible in a shared namespace. (c) A second option, a topic prefix, default none.
- [ ] **Q-8 ⚠️ — who may call what, and what happens when no role is configured.** The source: any authenticated caller, role unset by default (finding 4). (a) **Recommended**: fail closed. Every endpoint except `claims` requires the dashboard policy: authenticated and in `Cloudstrap:Dashboard:RequiredRole`, or the consumer policy named by `Cloudstrap:Dashboard:Api:AuthorizationPolicy`. With neither set, start fails naming both keys; `Cloudstrap:Dashboard:Api:AllowAnyAuthenticatedUser: true` is the explicit opt-out. `claims` requires authentication only, as the source deliberately does (its audience is the end user who lacks the role). This differs from #16, where an unset `RequiredRole` admits any signed-in user; the reason is that this API deletes messages and is typically mounted on a host whose ordinary callers are end users. (b) As #16 and the source: unset role → any authenticated user.
- [ ] **Q-9 ⚠️ — what diagnostics returns** (findings 7 and 8). (a) **Recommended**: request header values are returned only for headers not on a mask list (default: `Authorization`, `Proxy-Authorization`, `Cookie`, `Set-Cookie`, and any header whose name contains `token`, `secret`, `key` or `auth`; the list is an option), masked ones as "present"; cookies as names with their length, never a value; no claims (the claims endpoint has them); the connectivity probes are **replaced** by the host's own health-check results (name, status, duration — no description, no exception text). (b) The source's rules unchanged (150-character truncation, cookies under 101 characters whole, the `:9000/health` probe made configurable).
- [ ] **Q-10 — LanguageExt.Core in this package** (finding 10; founding decision *Functional primitives*, backlog *Decisions already taken*). (a) **Recommended**, following the decisions: `LanguageExt.Core` (MIT) as a direct reference of `Cloudstrap.Dashboard.Api`, latest stable 4.x at build time; the mapping, set here for later packages: `Result<T>` → `Fin<T>`, error text → `Error` with a code, `Unit` → `LanguageExt.Unit`, absence → `Option<T>`; used inside the package only — no LanguageExt type in a public signature or in `Cloudstrap.Dashboard.Contracts` (the WASM client must not carry it). (b) Evidence against the decision, for the owner to weigh: with the handlers internal, the package needs one small outcome type; a large library is then referenced for internal plumbing only. Choosing (b) amends a founding decision — the owner's call, not this spec's.
- [ ] **Q-11 — the AMQP transport.** (a) **Recommended**: the SDK default (TCP 5671); a configurator hook reaches `ServiceBusClientOptions` for hosts that need WebSockets (443). (b) Keep the source's forced WebSockets.
- [ ] **Q-12 — the checks this job could not make.** **Recommended**: one read-only job with package access before approval, for three things: (i) the source files not opened (listed at the top of Findings) and the source tests, to look for a behavior missing here; (ii) what Wolverine 6.39.1 writes on a message it moves to the transport-level error queue — it decides the default of Q-3 (the Draft's rule holds either way: no default, refuse without a destination); (iii) whether the Service Bus SDK version the solution resolves has a batch delete (the Draft does not use it). The Draft depends on none of the three; (ii) may add a default, (iii) may simplify Slice 4 through `amend-spec`.

## Behavior

On the recommended answers (a) throughout.

- **Entry points.** `builder.AddCloudstrapDashboardApi(configure?)` on the host application builder registers the options, the dashboard authorization policy and the services. `endpoints.MapCloudstrapDashboardApi()` maps the endpoints under the path prefix and returns the convention builder of the group. The package registers **no** authentication scheme: the host has one (for example `AddCloudstrapJwtBearer` or `AddCloudstrapOpenIdConnect`).
- **Options `Cloudstrap:Dashboard`** (in `Cloudstrap.Dashboard.Contracts`, shared with #20): `RequiredRole` (default none), `MaxPeekMessages` (default 1000, 1…100 000).
- **Options `Cloudstrap:Dashboard:Api`**: `PathPrefix` (default `/api/dashboard`, rooted, no trailing `/`); `AuthorizationPolicy` (default none; names a consumer policy used in place of the built-in one); `AllowAnyAuthenticatedUser` (default `false`); `ServiceBus:FullyQualifiedNamespace`, `ServiceBus:ConnectionStringName` (default: the values under `Cloudstrap:Messaging:AzureServiceBus`); `ServiceBus:EntityPrefix` (default `Cloudstrap:Application:SystemName`; compared case-insensitively); `ServiceBus:RetryDestinationProperty` (default none); `Diagnostics:MaskedHeaders` (default as Q-9). Validated on start.
- **Service Bus connection.** A namespace is used with `DefaultAzureCredential`; a named connection string is the emulator fallback; the value of a connection string never appears in a log, an exception or a response. A `ServiceBusClient` or `ServiceBusAdministrationClient` already registered by the host (for example by an Aspire integration) is used as is. When neither a namespace nor a connection string resolves and no client is registered, the Service Bus endpoints are **not mapped**, and one startup log line says so; claims and diagnostics still work. The predicate reads configuration and the service registrations only: the SDK clients and the credential are created on first use, never at start or at mapping. So the integration tests configure a placeholder namespace (the endpoints are mapped) and replace the internal seam's registration with the in-memory one; no client and no credential is ever built in a test.
- **Endpoints**, all under `PathPrefix`:

  | Method and route | Policy | Answer |
  |---|---|---|
  | `GET /claims` | authenticated | `MyClaimsDto`; `Cache-Control: no-store` |
  | `GET /diagnostics` | dashboard | `DiagnosticsInfoDto`; `Cache-Control: no-store` |
  | `GET /servicebus/queues` | dashboard | `QueueInfoDto[]`, in-scope queues only |
  | `GET /servicebus/queues/{queue}/messages?max=&subQueue=` | dashboard | `MessageDto[]`, oldest first; `no-store` |
  | `POST /servicebus/queues/{queue}/messages/{sequenceNumber}/retry?subQueue=` | dashboard | `true` |
  | `POST /servicebus/queues/{queue}/messages/retry?subQueue=` — body `{ "sequenceNumbers": [..] }` | dashboard | `BulkResultDto` |
  | `POST /servicebus/queues/{queue}/messages/retry-all?subQueue=` | dashboard | `BulkResultDto` |
  | `DELETE /servicebus/queues/{queue}/messages/{sequenceNumber}?subQueue=` | dashboard | `true` |
  | `POST /servicebus/queues/{queue}/messages/purge?subQueue=` — body `{ "sequenceNumbers": [..] }` | dashboard | `BulkResultDto` |
  | `POST /servicebus/queues/{queue}/messages/purge-all?subQueue=` | dashboard | `BulkResultDto` |
  | `GET /servicebus/topics` | dashboard | `TopicInfoDto[]` (Q-7) |
  | `GET /servicebus/topics/{topic}/subscriptions` | dashboard | `SubscriptionInfoDto[]`, in-scope subscriptions only |

  `subQueue` is `none` (default) or `deadLetter`. `max` defaults to `MaxPeekMessages`.
- **Contracts** (the shape is the requirement; all sealed records in `Cloudstrap.Dashboard.Contracts`, which references nothing):
  - `QueueInfoDto`: `Name`, `ActiveMessageCount` (long), `DeadLetterMessageCount` (long).
  - `TopicInfoDto`: `Name`, `SubscriptionCount`. `SubscriptionInfoDto`: `Name`, `TopicName`, `ActiveMessageCount`, `DeadLetterMessageCount`, `Status`.
  - `MessageDto`: `SequenceNumber` (long), `Id`, `Body` (the body decoded as UTF-8), `Label`, `EnqueuedTime` (UTC), `ScheduledEnqueueTime` (UTC, null when none), `DeliveryCount`, `ContentType`, `Properties` (name → value formatted with the invariant culture).
  - `MyClaimsDto`: `UserName` ("(unknown)" when absent), `IsAuthenticated`, `AuthenticationType`, `Roles` (the values of each identity's role claim type), `Claims` (`ClaimDto`: `Type`, `Value`, `Issuer`; ordered by type, ordinal; duplicates kept), `MachineName`, `EnvironmentName`, `UtcTimestamp`.
  - `BulkResultDto`: `Count` (int), `LimitReached` (bool) — the answer of the selected, purge-all and retry-all routes.
  - `DiagnosticsInfoDto`: `EnvironmentName` (string), `MachineName` (string), `UtcStartTime` (`DateTimeOffset`), `ConfigurationKeys` (list of string: names only, never a value), `HealthChecks` (list of `HealthCheckResultDto`: `Name`, `Status` — `Healthy` / `Degraded` / `Unhealthy` —, `DurationMilliseconds`), and six display maps, each name → display string as in the source: `AssemblyVersions` (assembly name → informational version), `MemoryInfo`, `HostInfo`, `KubernetesInfo` (pod environment metadata, empty outside Kubernetes), `HttpClientInfo` (per `Cloudstrap:HttpClients` entry: base address as BR-10 allows, timeout, whether a token is attached), `RequestHeaders`, `RequestCookies` (name → "n characters"). The keys of `MemoryInfo`, `HostInfo` and `KubernetesInfo` are labels for display, not a contract: #20 renders the maps as they come. Every number and date in the display strings uses the invariant culture.
- **Retry.** The message is received under lock, sent to its destination with its body, message id, subject, content type, correlation id, reply-to, session id, time-to-live and every application property, then completed in the source. Destination: from a dead-letter sub-queue, the queue it belongs to; from a regular queue, the queue named by the message's `RetryDestinationProperty`.
- **Purge.** The message is received under lock and completed. This receive-and-complete loop is the specified mechanism and does not depend on any newer SDK call; a batch delete of the SDK (finding 5, unverified) may replace the loop only through `amend-spec`, once its presence in the pinned version is established.
- **Errors** are RFC 9457 problem details produced by the host's handler; a response never carries an exception message, a connection string or a message body. Logs carry the queue name, the operation, the sequence numbers and the counts — never a body, a claim value or a header value.

### Rules

| # | Rule | Error or message |
|---|------|------------------|
| BR-1 ⚠️ | Every endpoint requires an authenticated caller; every endpoint except `claims` requires the dashboard policy: in `RequiredRole`, or passing the consumer policy named by `AuthorizationPolicy` (which then decides alone) | 401 without a valid credential; 403 for a caller that fails the policy (a cookie scheme answers with its own challenge and access-denied redirects) |
| BR-2 ⚠️ | With neither `RequiredRole` nor `AuthorizationPolicy` set and `AllowAnyAuthenticatedUser` not `true`, start fails | names `Cloudstrap:Dashboard:RequiredRole`, `Cloudstrap:Dashboard:Api:AuthorizationPolicy` and the opt-out key |
| BR-3 ⚠️ | A queue, a subscription, and a retry destination, is in scope only when its name starts with `EntityPrefix` followed by `-` (compared case-insensitively, ordinal): with prefix `contoso`, `contoso-error` and `CONTOSO-orders-api` are in scope, `contoso`, `contoso2-orders` and `contosoerror` are not. A name holding `/`, `$` or `%` (after URL decoding) is never in scope, so no route value can address a sub-queue path. Out of scope is answered exactly as "does not exist", for every queue endpoint, and Service Bus is not called for it. This is stricter than the source's plain "starts with" (a sibling system `contoso2` would otherwise be reachable); a system whose queues do not follow `{prefix}-…` sets `EntityPrefix` accordingly | 404 "queue not found" |
| BR-4 ⚠️ | `claims` describes the principal of the current request only; no parameter selects another user; the payload is never cached and never logged | — |
| BR-5 | `max`, and the number of messages one retry or purge call may receive, never exceed `MaxPeekMessages`; `max` below 1 or above it is refused. A selected, purge-all or retry-all call that stops at the limit says so: its answer is `BulkResultDto` with `Count` and `LimitReached: true`, and the caller repeats the call for the rest — "all" is never silently partial (as the source's own `maxMessageReceive` bound was) | 400 naming `max` and the limit |
| BR-6 | A sequence-number list that is missing, empty, or holds a value below 1 is refused | 400 naming `sequenceNumbers` |
| BR-7 | A message not found within the limit is not an error of the server | 404 "message not found" for the single-message routes; the selected and all routes answer the number done |
| BR-8 ⚠️ | A retry whose destination cannot be established (no `RetryDestinationProperty` configured, the message lacks it, or the destination is out of scope) changes nothing: the message is released back to the queue | 409 "no retry destination" for the single-message route; in the selected and all routes such a message is skipped and not counted |
| BR-9 | A failure of Service Bus is reported without its message text | 502 with the SDK's failure reason name; 404 "queue not found" when the entity does not exist |
| BR-10 ⚠️ | Diagnostics never returns a cookie value, the value of a masked header, a claim, or a configuration value — with one stated exception: the base address of each `Cloudstrap:HttpClients` entry, returned as scheme, host, port and path only (user-info and query string removed) | masked header values read "present" |
| BR-13 ⚠️ | `AllowAnyAuthenticatedUser: true` together with `RequiredRole` or `AuthorizationPolicy` is a contradiction and fails start | names the keys in conflict |
| BR-11 | `PathPrefix` not rooted or ending with `/`, `MaxPeekMessages` outside 1…100 000, an empty `EntityPrefix`, or `FullyQualifiedNamespace` and `ConnectionStringName` both set under `Cloudstrap:Dashboard:Api:ServiceBus` fail start | names the key and the expected form |
| BR-12 | A `ConnectionStringName` that does not resolve fails start | names the `ConnectionStrings:` entry to add, never a value |

### Edge cases

| Case | Expected behavior |
|------|-------------------|
| No Service Bus configured (the demo) | the Service Bus routes answer 404 like any unmapped route; one startup log line; claims and diagnostics work |
| A queue's runtime properties cannot be read while listing | the queue is listed with both counts 0 and a warning is logged (as the source) |
| The same sequence number twice in a list | handled once |
| Messages locked while searching for a target | released (abandoned) before the answer; on a regular queue this spends one delivery attempt of each (finding 5) — stated in the README; in a dead-letter sub-queue the count also rises, but the broker moves nothing from there |
| The send of a retry succeeds and the complete fails | the answer is 502; the message may now exist in both places (at-least-once) — stated in the README |
| A body that is not valid UTF-8 | returned with the replacement character; never an error |
| A health check throws during diagnostics | reported as `Unhealthy` with its duration; the diagnostics answer is still 200 |
| A caller with a valid token of another audience | 401 from the host's scheme; nothing of the dashboard runs |
| `AuthorizationPolicy` names a policy that is not registered | start fails naming the policy and the key |

## What happens

```mermaid
sequenceDiagram
    participant O as Operator or dashboard UI
    participant H as Consumer host with Cloudstrap.Dashboard.Api
    participant A as Host authentication and authorization
    participant S as Azure Service Bus
    O->>H: POST retry for a message of a queue
    H->>A: authenticate and apply the dashboard policy
    alt no valid credential
        H-->>O: 401, nothing else runs
    else caller fails the policy
        H-->>O: 403, nothing else runs
    else queue outside the system prefix
        H-->>O: 404 queue not found, Service Bus not called
    else allowed and in scope
        H->>S: receive under lock up to the limit
        S-->>H: locked messages
        H->>S: release the messages that are not the target
        alt destination established and in scope
            H->>S: send the copy to the destination queue
            H->>S: complete the original
            H-->>O: 200 true
        else no destination
            H->>S: release the target
            H-->>O: 409 no retry destination
        end
    end
```

## Acceptance criteria

Prefix `AC-DB`. AC-ASP2 (no `Aspire.*` reference) is carried from the founding spec.

| # | Given | When | Then | Check |
|---|-------|------|------|-------|
| AC-DB1 ⚠️ | A host with an authentication scheme, `AddCloudstrapDashboardApi()` and `MapCloudstrapDashboardApi()`, `RequiredRole: ops` | `GET /api/dashboard/claims` by an anonymous caller, then by an authenticated caller **without** the role holding two role claims, a duplicate claim and one claim whose value is a marker string found nowhere else | 401; then 200 (the marker is in the body, and in no captured log entry of any level) with that caller's name, authentication type, both roles, every claim with type, value and issuer (the duplicate kept, ordered by type), `Cache-Control: no-store`; a second caller gets their own claims, not the first's; the log of the request holds no claim value | integration: real host on TestServer, test tokens, a log capture |
| AC-DB2 | The same host with `PathPrefix: /ops/dash` | `GET /ops/dash/claims` and `GET /api/dashboard/claims` | 200 and 404 | integration |
| AC-DB3 ⚠️ | The host with `RequiredRole: ops` | `GET /api/dashboard/diagnostics` by an anonymous caller, an authenticated caller without `ops`, a caller with `ops` | 401; 403; 200 | integration, data-driven over the three callers |
| AC-DB4 ⚠️ | The host; a request by an `ops` caller carrying `Authorization`, a `Cookie` header with a 20-character session value, `X-Api-Key`, and `Accept-Language`; a configuration holding `ConnectionStrings:Main` with a marker value; two registered health checks, one healthy, one throwing | `GET …/diagnostics` | 200, `no-store`; the body holds the key name `ConnectionStrings:Main` and not the marker value; `Authorization`, `Cookie` and `X-Api-Key` read "present" and `Accept-Language` its value; the cookie is listed by name with its length and its value appears nowhere in the body; no claim of the caller appears; both health checks are listed, `Healthy` and `Unhealthy`, and the thrown exception's text appears nowhere; the environment name, start time and at least the package's own assembly version are present | integration |
| AC-DB5 ⚠️ | Neither `RequiredRole` nor `AuthorizationPolicy`; then `AllowAnyAuthenticatedUser: true`; then `AuthorizationPolicy: custom` with a registered consumer policy and `RequiredRole: ops`; then `AuthorizationPolicy: missing` | The host starts; diagnostics is called | start fails naming the three keys; starts, and any authenticated caller gets 200; the consumer policy alone admits and refuses (a caller with `ops` that fails it gets 403); start fails naming the policy | integration (host start), data-driven |
| AC-DB6 | `PathPrefix` `api` or `/api/`; `MaxPeekMessages` 0; `EntityPrefix` empty; both Service Bus keys set; a `ConnectionStringName` that does not resolve | The host starts | It fails naming the key (BR-11, BR-12), and no connection string value is in the message | integration (host start), data-driven |
| AC-DB7 | A host with Service Bus configured on the in-memory seam holding queues `contoso-orders-api` (3 active, 2 dead-lettered), `CONTOSO-error`, `fabrikam-billing` | `GET …/servicebus/queues` by an `ops` caller | exactly the two `contoso` queues, with their active and dead-letter counts; `fabrikam-billing` absent | integration |
| AC-DB8 ⚠️ | The same; `contoso-orders-api` holds 250 messages, `MaxPeekMessages: 200` | `GET …/queues/contoso-orders-api/messages?max=120`; `?max=201`; `?max=0`; `…/queues/fabrikam-billing/messages`; `…/queues/contoso-missing/messages`; `?subQueue=deadLetter`; and the dangerous variants of BR-3, each as its own row: `contoso2-orders`, `contosoerror`, `contoso`, `contoso-orders-api%2F%24deadletterqueue`, `contoso-orders-api/$deadletterqueue`, and `CONTOSO-ORDERS-API` | 120 messages, oldest first, each with sequence number, id, body, label, UTC times, delivery count, content type and string properties, `no-store`; 400 naming `max`; 400; 404 with the same body as the missing queue and the seam not called for `fabrikam-billing`; 404; the 2 dead-lettered messages; for the first five variants 404 with the seam not called (the seam holds a queue `contoso2-orders`, so a prefix-only check would answer 200); for the upper-case name 200 | integration, data-driven; plus the unit test of the scope rule, one row per case |
| AC-DB9 | The seam holds topic `OrderPlacedEvent` with subscriptions `contoso-orders-worker` and `fabrikam-billing-worker`, and topic `InvoiceSentEvent` with only `fabrikam-billing-worker` | `GET …/servicebus/topics`; `GET …/topics/OrderPlacedEvent/subscriptions`; `GET …/topics/InvoiceSentEvent/subscriptions` | only `OrderPlacedEvent`; only `contoso-orders-worker` with its counts and status; an empty list | integration |
| AC-DB10 | A host with no Service Bus key and no registered client | The host starts; `GET …/servicebus/queues`; `GET …/claims` | It starts and logs once that the Service Bus endpoints are not mapped; 404; 200 | integration |
| AC-DB11 ⚠️ | The seam holds `contoso-orders-api` with messages at sequence numbers 1…5 | An `ops` caller deletes message 3; posts purge for `[1, 9]`; posts purge-all; and, separately: a caller without `ops` posts purge-all; an `ops` caller posts purge-all on `fabrikam-billing`; purge with an empty list | `true`, and 1, 2, 4, 5 remain; `Count` 1 (9 does not exist), `LimitReached` false, and 2, 4, 5 remain, none left locked; `Count` 3, `LimitReached` false, and the queue is empty; 403 and nothing removed; 404 and the seam not called; 400 naming `sequenceNumbers`. And with `MaxPeekMessages: 3` on a queue of 5: purge-all answers `Count` 3, `LimitReached` true and 2 messages remain; a second call answers `Count` 2, `LimitReached` false | integration |
| AC-DB12 ⚠️ | The seam holds `contoso-orders-api` with 2 messages in its dead-letter sub-queue, each with a body, an id and two application properties | An `ops` caller retries one of them with `subQueue=deadLetter`; then retry-all | `true`: the queue holds a copy with the same body, id and properties and the sub-queue holds one message; then `Count` 1, `LimitReached` false, and the sub-queue is empty | integration |
| AC-DB13 ⚠️ | `RetryDestinationProperty: Origin`; the regular queue `contoso-error` holds five messages whose `Origin` is `contoso-orders-api`, `fabrikam-billing`, absent, `contoso2-orders` (a sibling system sharing the prefix's letters; the seam holds that queue), and `contoso-orders-api` | Retry of the first; of the second; of the third; of the fourth; retry-all; and retry of one with `RetryDestinationProperty` unset; and retry by a caller without `ops` | `true` and the copy is in `contoso-orders-api`; 409, nothing sent to `fabrikam-billing`, the message still in `contoso-error` and not locked; 409 likewise; 409 and nothing sent to `contoso2-orders`; `Count` 1 (the fifth), the three refused ones remain; 409; 403 and nothing moved | integration, data-driven where the setup is shared |
| AC-DB14 | The seam fails a peek with an SDK failure whose message holds a marker text | `GET …/messages` | 502 problem details with the failure reason name; the marker appears nowhere in the response | integration |
| AC-DB15 | Both packages and every file of the deliverable | Closure, surface, docs and text are inspected | `Cloudstrap.Dashboard.Contracts` references no package and no project; `Cloudstrap.Dashboard.Api` references `Cloudstrap.Core`, `Cloudstrap.Dashboard.Contracts`, `Azure.Messaging.ServiceBus`, `Azure.Identity`, `LanguageExt.Core` and nothing else — no `Cloudstrap.Messaging`, `WolverineFx*`, `Scrutor` or `Aspire.*` (AC-ASP2); no public signature of either package mentions a `LanguageExt` or `Azure.Messaging.ServiceBus` type; public types sealed or static with XML docs; no route, type or option for decryption exists; READMEs with the RBAC roles needed, the lock and at-least-once notes and the fail-closed default; MIT metadata; zero `Nihdi` / `NIHDI` / `Riziv` / `NServiceBus` | unit: package surface, closure and hygiene tripwires in both test projects' style, plus the final-review grep |
| AC-DB16 | The key names `Cloudstrap:Messaging:AzureServiceBus:FullyQualifiedNamespace` and `:ConnectionStringName` as `Cloudstrap.Messaging` binds them | A host sets only those two (one at a time) | The dashboard's Service Bus endpoints are mapped and the seam is built for that namespace or connection string; the dashboard's own keys win when set | integration, plus a unit test binding `Cloudstrap.Messaging`'s options type from the same keys |
| AC-DB18 ⚠️ | The host with `RequiredRole: ops` and Service Bus on the in-memory seam | Every route of the Behavior's endpoint table except `claims`, one row per route (twelve minus one), is called by an anonymous caller and by an authenticated caller without `ops`; and the host's endpoint data source is read | 401 and 403 for every row, and the seam records no call at all; every endpoint whose route starts with `PathPrefix`, other than `claims`, carries the dashboard policy in its metadata — so a route added later without the policy fails the test without being listed | integration, data-driven over the routes; each slice's own outer test already holds the 401 / 403 rows of the routes it adds, this sweep closes the set in Slice 5 |
| AC-DB19 ⚠️ | `AllowAnyAuthenticatedUser: true` with `RequiredRole: ops`; with `AuthorizationPolicy: custom` | The host starts | It fails naming the keys in conflict (BR-13) | integration (host start), with AC-DB5 |
| AC-DB17 ⚠️ | The demo: `Cloudstrap.Demo.Api` mounts the dashboard API with a demo policy admitting the `demo-machine` client | The E2E suite runs | with a `demo-machine` token, `GET /api/dashboard/diagnostics` → 200 naming the environment and no configuration value; with a `demo-bff` token → 403; without a token → 401; `GET /api/dashboard/claims` with a `demo-bff` token → 200 showing that client's claims; `GET /api/dashboard/servicebus/queues` → 404 (Q-1) | E2E in `Cloudstrap.Demo.E2E.Tests`, written in the final review |

## Constraints

- ⚠️ Auth — the policy decides who may delete messages and read host internals; fail closed (Slices 1–5).
- ⚠️ Personal data — claims and message bodies are returned to the caller only, never cached, never logged.
- ⚠️ Public API — two new packages; the surface is the two entry points, the configurator and the options.
- ⚠️ Shared contract — the DTOs and `Cloudstrap:Dashboard` options are what #20 builds on; they are fixed by this spec's Contracts list.
- ⚠️ New dependencies: `Azure.Messaging.ServiceBus` (MIT, Microsoft; pinned at or above the version `WolverineFx.AzureServiceBus` 6.39.1 already brings, so the solution resolves one version) and `LanguageExt.Core` (MIT; Q-10). `Azure.Identity` (MIT) is pinned already. No copyleft.
- Aspire (AC-ASP1–3): no `Aspire.*` reference; an already registered `ServiceBusClient` / `ServiceBusAdministrationClient` is used as is; the namespace comes from a standard `ConnectionStrings:` name or the fully qualified namespace; health information is read from the stock health-check service, nothing is registered on it.
- Cloud-native only: no host sniffing, no client secret in the settings model.

## Out of scope

- Message decryption, in any form (founding decision).
- Dead letters of a durable Wolverine node (the SQL message store) — Q-2.
- Receiving messages, peeking a subscription, and retry or purge on a subscription (the source has stubs or nothing).
- Operating outside the entity prefix; several namespaces.
- Paging of peeked messages and truncation of large bodies (the source has neither; `MaxPeekMessages` is the only bound) — a risk for very large messages, stated in the README.
- An audit trail of who retried or purged (the source has none; the operations are logged without the caller's identity).
- The dashboard UI and its HTTP client (#20), and where #20 mounts this API.
- Any change to `Cloudstrap.Messaging` or `Cloudstrap.Core`.

## Slices

| # | Slice | AC | Outer test | Human check | State |
|---|-------|----|-----------|-------------|-------|
| 1 ⚠️ | A signed-in caller reads their own claims from the mounted dashboard API, under a path prefix the host chooses; shown in the demo Api | AC-DB1, AC-DB2 (AC-DB17's demo change; its E2E in the final review) | host with test tokens: anonymous → 401; a caller without the role → 200 with exactly their claims, `no-store`, no claim value in the log; another prefix → 200 there and 404 at the default | run the IdP and the Api (`src/demo/README.md`); get a `demo-machine` token as the README shows and call `http://127.0.0.1:5330/api/dashboard/claims` → that client's claims; without a token → 401 | todo |
| 2 ⚠️ | An operator reads the host's diagnostics; nobody else can; a host without a role or policy does not start | AC-DB3, AC-DB4, AC-DB5, AC-DB6 (the non-Service-Bus rows), AC-DB19 | host: anonymous → 401, no role → 403, `ops` → 200 with masked headers, cookie names only, key names without values, both health checks; start without role and policy → fails naming the keys | with the demo Api running, call `/api/dashboard/diagnostics` with a `demo-machine` token → 200, read it for anything that should not be there; with a `demo-bff` token → 403 | todo |
| 3 ⚠️ | An operator lists the queues, topics and subscriptions of their system and peeks a queue's messages, dead letters included; nothing outside the system is visible | AC-DB6 (the Service Bus rows), AC-DB7, AC-DB8, AC-DB9, AC-DB10, AC-DB14, AC-DB16 | host on the in-memory seam: only the `contoso` queues with counts; peek 120 of 250 in order; `max` over the limit → 400; a `fabrikam` queue → 404 with the seam untouched; SDK failure → 502 without its text; no Service Bus configured → routes absent | none in the demo (no Service Bus there, Q-1). For the owner, once before shipping: point a host at a real namespace or the emulator and list and peek a queue | todo |
| 4 ⚠️ | An operator purges one, selected or all messages of a queue of their system | AC-DB11 | host on the in-memory seam: delete 3 of 1…5 → four remain; purge `[1, 9]` → 1; purge-all → empty; no role → 403 and nothing removed; out of scope → 404 and the seam untouched | as Slice 3: on a real namespace, purge one message of a test queue and see the count drop | todo |
| 5 ⚠️ | An operator retries one, selected or all messages: from a dead-letter sub-queue back to its queue, from a regular queue to the in-scope destination the message names | AC-DB12, AC-DB13, AC-DB15, AC-DB18 | host on the in-memory seam: retry from the dead-letter sub-queue → the copy with body, id and properties is in the queue and gone from the sub-queue; destination out of scope or absent → 409, nothing sent, nothing locked | as Slice 3: dead-letter a message of a test queue, retry it, see it processed | todo |

No stub/wire pair: the feature has no page (the UI is #20). After Slice 5: the final review (feature gate, code analysis, `spec-reviewer`, and `security-review` once over the whole diff because every slice is ⚠️), with the AC-DB17 E2E tests.

## Scaffold

Checked against the code on 2026-12-05 (`8f3f4ab`); files marked create do not exist yet (`src/Cloudstrap.Dashboard.*` and their test projects: no file found).

### Slice 1

| File | Change | Why |
|------|--------|-----|
| `src/Cloudstrap.Dashboard.Contracts/Cloudstrap.Dashboard.Contracts.csproj` | create | shipped package, no reference; MIT, icon, README |
| `src/Cloudstrap.Dashboard.Contracts/DashboardOptions.cs` | create | `Cloudstrap:Dashboard` (`RequiredRole`, `MaxPeekMessages`) |
| `src/Cloudstrap.Dashboard.Contracts/MyClaims/MyClaimsDto.cs`, `ClaimDto.cs` | create | the claims contract |
| `src/Cloudstrap.Dashboard.Contracts/README.md` | create | what the package is and who references it |
| `src/Cloudstrap.Dashboard.Api/Cloudstrap.Dashboard.Api.csproj` | create | shipped package; `FrameworkReference` to ASP.NET Core; references `Cloudstrap.Core` and the Contracts project; `InternalsVisibleTo` the test project |
| `src/Cloudstrap.Dashboard.Api/HostApplicationBuilderExtensions.cs` | create | `AddCloudstrapDashboardApi(configure?)` |
| `src/Cloudstrap.Dashboard.Api/EndpointRouteBuilderExtensions.cs` | create | `MapCloudstrapDashboardApi()`: the route group under `PathPrefix`, the claims endpoint |
| `src/Cloudstrap.Dashboard.Api/DashboardApiOptions.cs` | create | `Cloudstrap:Dashboard:Api` (`PathPrefix` in this slice) |
| `src/Cloudstrap.Dashboard.Api/CloudstrapDashboardApiConfigurator.cs` | create | the code-level hook type (empty of members until Slice 3) |
| `src/Cloudstrap.Dashboard.Api/Claims/MyClaimsReader.cs` | create | builds the snapshot from the request's principal |
| `src/Cloudstrap.Dashboard.Api/README.md` | create | mounting, the claims endpoint, what it returns and to whom |
| `src/Cloudstrap.sln` | modify | the two packages and the two test projects |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/Cloudstrap.Dashboard.Api.Tests.csproj` | create | references the package and `Cloudstrap.WebApi` (the host the tests boot) |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/Infrastructure/*` | create | the test host (TestServer, `AddCloudstrapWebApi` + a test authentication scheme with roles), a log capture |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/ClaimsEndpointTests.cs` | create | AC-DB1, AC-DB2 |
| `.claude/spec-driven.json` | modify | the new test executable in `verify.commands` |
| `CLAUDE.md` | modify | the test project in § Pack values **Test projects** |
| `src/demo/Api/Cloudstrap.Demo.Api.csproj`, `Program.cs`, `appsettings.json` | modify | reference the package; `builder.AddCloudstrapDashboardApi()`; `MapCloudstrapDashboardApi()` through `UseCloudstrapWebApi`'s `ConfigureEndpoints`; `Cloudstrap:Dashboard:Api:AllowAnyAuthenticatedUser: true` until Slice 2 replaces it with the demo policy |
| `src/demo/README.md`, `src/demo/Api/README.md` | modify | the dashboard API row and how to call it |
| DI registrations and wiring | create | `AddCloudstrapDashboardApi` binds both option types with `ValidateOnStart` and calls `AddAuthorization`; `MapCloudstrapDashboardApi` maps the group with `RequireAuthorization` (authenticated) and the claims endpoint; the demo Api calls both |

### Slice 2

| File | Change | Why |
|------|--------|-----|
| `src/Cloudstrap.Dashboard.Contracts/Diagnostics/DiagnosticsInfoDto.cs` | create | the diagnostics contract |
| `src/Cloudstrap.Dashboard.Api/DashboardApiOptions.cs` | modify | `AuthorizationPolicy`, `AllowAnyAuthenticatedUser`, `Diagnostics:MaskedHeaders` |
| `src/Cloudstrap.Dashboard.Api/DashboardApiOptionsValidator.cs` | create | BR-2, BR-11 (`PathPrefix`, `MaxPeekMessages`), the unregistered policy |
| `src/Cloudstrap.Dashboard.Api/DashboardAuthorization.cs` | create | the `Cloudstrap.Dashboard` policy: role, consumer policy, or the explicit opt-out |
| `src/Cloudstrap.Dashboard.Api/Diagnostics/DiagnosticsCollector.cs`, `RequestSnapshot.cs` | create | host, memory, assembly, configuration-key, HTTP-client and health-check information; header and cookie masking |
| `src/Cloudstrap.Dashboard.Api/EndpointRouteBuilderExtensions.cs` | modify | the diagnostics endpoint under the dashboard policy |
| `src/Cloudstrap.Dashboard.Api/README.md` | modify | the policy, the fail-closed default and its opt-out, what diagnostics returns and masks |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/DiagnosticsEndpointTests.cs`, `AuthorizationStartupTests.cs` | create | AC-DB3, AC-DB4; AC-DB5, AC-DB6 |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/HeaderMaskingTests.cs` | create | the mask list, one row per distinct case (unit) |
| `src/demo/Api/Program.cs`, `appsettings.json` | modify | a demo policy admitting the `demo-machine` client, named by `Cloudstrap:Dashboard:Api:AuthorizationPolicy`; the opt-out removed |
| DI registrations and wiring | modify | the validator and the policy registered with the options; the diagnostics collector as a scoped service; the stock `HealthCheckService` resolved, nothing added to it |

### Slice 3

| File | Change | Why |
|------|--------|-----|
| `src/Directory.Packages.props` | modify | pin `Azure.Messaging.ServiceBus` and `LanguageExt.Core`, each with its licence comment |
| `src/Cloudstrap.Dashboard.Api/Cloudstrap.Dashboard.Api.csproj` | modify | the two package references and `Azure.Identity` |
| `src/Cloudstrap.Dashboard.Contracts/ServiceBus/QueueInfoDto.cs`, `TopicInfoDto.cs`, `SubscriptionInfoDto.cs`, `MessageDto.cs` | create | the Service Bus contracts |
| `src/Cloudstrap.Dashboard.Api/DashboardApiOptions.cs`, `DashboardApiOptionsValidator.cs` | modify | the `ServiceBus` options and their rules (BR-11, BR-12) |
| `src/Cloudstrap.Dashboard.Api/CloudstrapDashboardApiConfigurator.cs` | modify | the hook on the Service Bus client options |
| `src/Cloudstrap.Dashboard.Api/ServiceBus/IServiceBusGateway.cs`, `AzureServiceBusGateway.cs` | create | the internal seam over the two SDK clients and its Azure implementation (one receiver per entity for the lifetime of an operation) |
| `src/Cloudstrap.Dashboard.Api/ServiceBus/ServiceBusConnection.cs` | create | resolves the namespace or connection string (own keys, then the messaging keys), builds the clients unless the host registered them |
| `src/Cloudstrap.Dashboard.Api/ServiceBus/EntityScope.cs` | create | BR-3 |
| `src/Cloudstrap.Dashboard.Api/ServiceBus/ServiceBusBrowser.cs`, `MessageMapper.cs`, `DashboardError.cs` | create | list and peek (batches of 100 by sequence number), the mapping to `MessageDto`, the error codes behind 400 / 404 / 409 / 502 |
| `src/Cloudstrap.Dashboard.Api/EndpointRouteBuilderExtensions.cs` | modify | the queue, message, topic and subscription `GET` endpoints, mapped only when a connection resolves |
| `src/Cloudstrap.Dashboard.Api/README.md` | modify | configuration, the RBAC roles, the scope rule, the Aspire note |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/Infrastructure/InMemoryServiceBusGateway.cs` | create | the fake of the one true external, recording its calls |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/ServiceBusBrowseTests.cs` | create | AC-DB6 (Service Bus rows), AC-DB7…AC-DB10, AC-DB14, AC-DB16 |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/EntityScopeTests.cs`, `MessageMapperTests.cs` | create | the prefix cases; the body, time and property mapping (unit) |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/Cloudstrap.Dashboard.Api.Tests.csproj` | modify | a reference to `Cloudstrap.Messaging` for the key-name test (AC-DB16) |
| DI registrations and wiring | modify | `AddCloudstrapDashboardApi` registers the connection, `TryAdd`s the two SDK clients as singletons and the gateway as scoped, and the browser; `MapCloudstrapDashboardApi` asks the connection whether to map the Service Bus group |

### Slice 4

| File | Change | Why |
|------|--------|-----|
| `src/Cloudstrap.Dashboard.Api/ServiceBus/IServiceBusGateway.cs`, `AzureServiceBusGateway.cs` | modify | receive under lock, complete, abandon |
| `src/Cloudstrap.Dashboard.Contracts/ServiceBus/BulkResultDto.cs` | create | the answer of the selected and all routes (BR-5) |
| `src/Cloudstrap.Dashboard.Api/ServiceBus/MessageLocator.cs` | create | finds messages by sequence number within the limit and releases the others |
| `src/Cloudstrap.Dashboard.Api/ServiceBus/MessagePurger.cs` | create | purge one, selected, all |
| `src/Cloudstrap.Dashboard.Api/EndpointRouteBuilderExtensions.cs` | modify | the three purge endpoints |
| `src/Cloudstrap.Dashboard.Api/README.md` | modify | purge, and the lock note of finding 5 |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/Infrastructure/InMemoryServiceBusGateway.cs` | modify | locks, completion, release |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/PurgeTests.cs` | create | AC-DB11 |
| DI registrations and wiring | modify | the locator and the purger as scoped services |

### Slice 5

| File | Change | Why |
|------|--------|-----|
| `src/Cloudstrap.Dashboard.Api/ServiceBus/IServiceBusGateway.cs`, `AzureServiceBusGateway.cs` | modify | send |
| `src/Cloudstrap.Dashboard.Api/ServiceBus/RetryDestination.cs` | create | BR-8: the destination from the sub-queue or the configured property, checked against the scope |
| `src/Cloudstrap.Dashboard.Api/ServiceBus/MessageRetrier.cs` | create | retry one, selected, all; the copy of the message |
| `src/Cloudstrap.Dashboard.Api/DashboardApiOptions.cs` | modify | `ServiceBus:RetryDestinationProperty` |
| `src/Cloudstrap.Dashboard.Api/EndpointRouteBuilderExtensions.cs` | modify | the three retry endpoints |
| `src/Cloudstrap.Dashboard.Api/README.md`, `src/Cloudstrap.Dashboard.Contracts/README.md` | modify | retry, its destination rule and the at-least-once note; the final contract list |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/Infrastructure/InMemoryServiceBusGateway.cs` | modify | send |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/RetryTests.cs` | create | AC-DB12, AC-DB13 |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/RetryDestinationTests.cs` | create | the destination cases (unit) |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/PackageSurfaceTests.cs`, `RepositoryHygieneTests.cs` | create | AC-DB15, for both packages |
| `src/Test/UnitTest/Cloudstrap.Dashboard.Api.Tests/EndpointAuthorizationSweepTests.cs` | create | AC-DB18 |
| DI registrations and wiring | modify | the retrier as a scoped service |
