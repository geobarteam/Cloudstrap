namespace Cloudstrap.Demo.E2E.Tests
{
    using System.Net;
    using System.Net.Http.Headers;
    using System.Text.Json;
    using Cloudstrap.Demo.E2E.Tests.Infrastructure;
    using Microsoft.Playwright;
    using NUnit.Framework;

    /// <summary>
    /// The deliverable #18 demonstration (AC-HP8): the Bff forwards <c>/hangfire/**</c> to the Api demo host, a
    /// read-only, storage-only Hangfire dashboard host on the Worker's storage, through one
    /// <c>AddCloudstrapHangfireDashboardProxy()</c> call. A signed-in <c>tester</c> sees the Worker's recurring
    /// job at the Bff; an anonymous browser is challenged at the Bff; at the Api directly, no token gets 401 and
    /// a token of another application (<c>demo-machine</c>) gets 403. A Worker is self-booted on health port 5354
    /// (5350–5353 belong to the other Worker fixtures) so the recurring job is in storage; the Api and the Bff are
    /// the assembly fixture's.
    /// </summary>
    [TestFixture]
    public sealed class HangfireDashboardProxyTests : PageTestBase
    {
        private const string _workerBaseUrl = "http://127.0.0.1:5354";
        private const string _workerProjectPath = "src/demo/Worker/Cloudstrap.Demo.Worker.csproj";
        private const string _tokenEndpoint = "http://127.0.0.1:5310/connect/token";
        private const string _demoTaskId = "DemoOrderCountRecurringTask";

        private SutProcess? _workerHost;

        [OneTimeSetUp]
        public async Task StartWorkerAsync()
        {
            List<string> arguments = ["--Cloudstrap:Worker:HealthPort=5354"];
            DemoDatabase.AddConnectionStringOverride(arguments);

            string? blobOverride = Environment.GetEnvironmentVariable(AzuriteProcess.EnvironmentVariable);
            if (!string.IsNullOrWhiteSpace(blobOverride))
            {
                arguments.Add("--Cloudstrap:Storage:ConnectionString=" + blobOverride);
            }

            _workerHost = SutProcess.Start(_workerBaseUrl, arguments, _workerProjectPath);
            await WaitUntilHealthyAsync(_workerHost);
        }

        [OneTimeTearDown]
        public void StopWorker()
        {
            _workerHost?.Dispose();
        }

        /// <summary>
        /// AC-HP8 (a): a signed-in <c>tester</c> opens <c>/hangfire</c> on the Bff and sees the Worker's recurring
        /// job, rendered by the Api's dashboard, read-only (no trigger command), its links on the Bff.
        /// </summary>
        [Test]
        public async Task SignedInTester_OpensTheDashboardAtTheBff_SeesTheWorkersRecurringJob_ReadOnly()
        {
            // Arrange — the anonymous navigation is challenged at the Bff; the seeded user (role tester) signs in.
            await Page.GotoAsync(BaseUrl + "/hangfire/recurring");
            await Page.WaitForURLAsync($"http://127.0.0.1:{E2eFixture.IdentityProviderPort}/**");
            await BrowserSignIn.FillLoginFormAsync(Page);

            // Act
            await Page.WaitForURLAsync(BaseUrl + "/hangfire/recurring**");

            // Assert — the Worker's job, served at the Bff's own URL; the read-only dashboard offers no trigger.
            await Assertions.Expect(Page.GetByRole(AriaRole.Cell, new PageGetByRoleOptions { Name = _demoTaskId, Exact = true }).First)
                .ToBeVisibleAsync();
            int triggerButtons = await Page
                .Locator("button.js-jobs-list-command", new PageLocatorOptions { HasTextString = "Trigger now" })
                .CountAsync();
            Assert.Multiple(() =>
            {
                Assert.That(Page.Url, Does.StartWith(BaseUrl + "/hangfire/recurring"));
                Assert.That(triggerButtons, Is.Zero, "a dashboard behind the proxy is read-only");
            });
        }

        /// <summary>AC-HP8 (b): an anonymous browser is challenged at the Bff — sent to the identity provider.</summary>
        [Test]
        public async Task AnonymousBrowser_OpeningTheDashboardAtTheBff_IsChallengedToTheIdentityProvider()
        {
            // Act
            await Page.GotoAsync(BaseUrl + "/hangfire");

            // Assert — the login page of the IdP, never the dashboard.
            await Page.WaitForURLAsync($"http://127.0.0.1:{E2eFixture.IdentityProviderPort}/**");
            Assert.That(await Page.ContentAsync(), Does.Not.Contain("Hangfire Dashboard"));
        }

        /// <summary>AC-HP8 (c): at the Api's dashboard directly, a caller without a token gets 401.</summary>
        [Test]
        public async Task ApiDashboardDirectly_WithoutAToken_Returns401()
        {
            // Arrange
            using HttpClientHandler handler = new() { AllowAutoRedirect = false };
            using HttpClient client = new(handler);

            // Act
            using HttpResponseMessage response = await client.GetAsync(new Uri(E2eFixture.ApiBaseUrl + "/hangfire"));
            string body = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), body);
                Assert.That(body, Does.Not.Contain("Hangfire Dashboard"));
            });
        }

        /// <summary>
        /// AC-HP8 (d): at the Api's dashboard directly, a valid token of another application for the same audience
        /// (<c>demo-machine</c>) gets 403 — the Api admits only the Bff's application.
        /// </summary>
        [Test]
        public async Task ApiDashboardDirectly_WithAnotherApplicationsToken_Returns403()
        {
            // Arrange
            string token = await AcquireOtherApplicationTokenAsync();
            using HttpClientHandler handler = new() { AllowAutoRedirect = false };
            using HttpClient client = new(handler);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            using HttpResponseMessage response = await client.GetAsync(new Uri(E2eFixture.ApiBaseUrl + "/hangfire"));
            string body = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), body);
                Assert.That(body, Does.Not.Contain("Hangfire Dashboard"));
            });
        }

        private static async Task<string> AcquireOtherApplicationTokenAsync()
        {
            using HttpClient client = new HttpClient();
            using FormUrlEncodedContent form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = "demo-machine",
                ["client_secret"] = "local-e2e-placeholder-secret-machine",
                ["scope"] = "selfapi",
            });
            using HttpResponseMessage response = await client.PostAsync(new Uri(_tokenEndpoint), form);
            string body = await response.Content.ReadAsStringAsync();
            Assert.That(response.IsSuccessStatusCode, Is.True, $"token request failed: {body}");
            using JsonDocument document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("access_token").GetString()!;
        }

        private static async Task WaitUntilHealthyAsync(SutProcess process)
        {
            using HttpClient client = new HttpClient { BaseAddress = new Uri(_workerBaseUrl) };
            DateTime deadline = DateTime.UtcNow.AddSeconds(90);
            while (DateTime.UtcNow < deadline && !process.HasExited)
            {
                try
                {
                    using HttpResponseMessage response = await client.GetAsync(new Uri("/healthz", UriKind.Relative));
                    if (response.IsSuccessStatusCode)
                    {
                        return;
                    }
                }
                catch (HttpRequestException)
                {
                    // Not listening yet — keep polling until the deadline.
                }

                await Task.Delay(250);
            }

            throw new InvalidOperationException(
                $"The Worker demo host did not answer /healthz in time.{Environment.NewLine}{process.CapturedOutput}");
        }
    }
}
