namespace Cloudstrap.Hangfire.Proxy.Tests
{
    using System.Net;
    using Cloudstrap.Hangfire.Proxy.Tests.Infrastructure;
    using global::Hangfire;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Options;
    using NUnit.Framework;

    /// <summary>
    /// The dashboard through the front door (Slice 1, ⚠️ auth): a front door with <c>AddCloudstrapProxy</c> +
    /// <c>AddCloudstrapHangfireDashboardProxy</c> and no route of its own, in front of a real storage-only dashboard
    /// host on SQL Server. Only a signed-in user in the role is forwarded; the dashboard host sees the front door's
    /// application token and never the caller's credential; the proxied dashboard reads and polls but an action
    /// changes nothing.
    /// </summary>
    [TestFixture]
    public sealed class DashboardProxyTests
    {
        private const string _dashboardMarker = "Hangfire Dashboard";
        private const string _jobId = "nightly-invoice-export";
        private const string _queue = "default";

        private static readonly KeyValuePair<string, string>[] _statsPoll =
        [
            new("metrics[]", "succeeded:count"),
            new("metrics[]", "failed:count"),
        ];

        private static readonly string[] _oneApplicationTokenRequest = ["Bearer app:Cloudstrap.HangfireDashboard"];

        private static readonly KeyValuePair<string, string>[] _triggerJob = [new("jobs[]", _jobId)];

        private DashboardHost _readOnlyHost = null!;
        private DashboardHost _writableHost = null!;

        [OneTimeSetUp]
        public async Task OneTimeSetUp()
        {
            await TestDatabase.Instance.ResetAsync();
            _readOnlyHost = await DashboardHost.StartAsync(readOnly: true);
            _writableHost = await DashboardHost.StartAsync(readOnly: false);
            _readOnlyHost.Services.GetRequiredService<IRecurringJobManager>()
                .AddOrUpdate(_jobId, _queue, () => InvoiceExport.Run(), Cron.Never());
        }

        [OneTimeTearDown]
        public async Task OneTimeTearDown()
        {
            await _readOnlyHost.DisposeAsync();
            await _writableHost.DisposeAsync();
        }

        [SetUp]
        public void SetUp()
        {
            _readOnlyHost.ClearRequests();
        }

        /// <summary>
        /// AC-HP1: a signed-in user opens <c>/hangfire</c> at a front door whose only route is the package's; the
        /// dashboard host's dashboard comes back, and the dashboard host saw the front door's application token and no
        /// cookie.
        /// </summary>
        [Test]
        public async Task SignedInUser_OpensTheDashboard_DashboardHostSeesTheApplicationTokenAndNoCookie()
        {
            // Arrange
            await using FrontDoor frontDoor = await FrontDoor.StartAsync(FrontDoorScheme.Cookie, _readOnlyHost.Address);

            // Act
            using HttpResponseMessage response = await frontDoor.SendAsync(HttpMethod.Get, "/hangfire", user: "alice");
            string body = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Does.Contain(_dashboardMarker));
                Assert.That(_readOnlyHost.Requests, Has.Count.EqualTo(1));
                Assert.That(_readOnlyHost.Requests.Select(request => request.Authorization), Is.All.EqualTo("Bearer app:Cloudstrap.HangfireDashboard"));
                Assert.That(_readOnlyHost.Requests.Select(request => request.Cookie), Is.All.Null);
            });
        }

        /// <summary>
        /// AC-HP2 (BR-1): with <c>RequiredRole: ops</c>, only a signed-in user in <c>ops</c> is forwarded; every other
        /// caller gets the front door's own challenge or forbid answer and nothing reaches the dashboard host.
        /// </summary>
        [TestCase(FrontDoorScheme.Bearer, null, null, HttpStatusCode.Unauthorized, null, 0)]
        [TestCase(FrontDoorScheme.Cookie, null, null, HttpStatusCode.Redirect, "/Account/Login", 0)]
        [TestCase(FrontDoorScheme.Bearer, "alice", "reader", HttpStatusCode.Forbidden, null, 0)]
        [TestCase(FrontDoorScheme.Cookie, "alice", "reader", HttpStatusCode.Redirect, "/Account/AccessDenied", 0)]
        [TestCase(FrontDoorScheme.Bearer, "alice", "Ops", HttpStatusCode.Forbidden, null, 0)]
        [TestCase(FrontDoorScheme.Bearer, "alice", "reader,ops", HttpStatusCode.OK, null, 1)]
        [TestCase(FrontDoorScheme.Cookie, "alice", "ops", HttpStatusCode.OK, null, 1)]
        public async Task Caller_IsForwardedOnlyWhenSignedInAndInTheRequiredRole(
            FrontDoorScheme scheme,
            string? user,
            string? roles,
            HttpStatusCode expectedStatus,
            string? expectedLocationPath,
            int expectedForwarded)
        {
            // Arrange
            await using FrontDoor frontDoor = await FrontDoor.StartAsync(scheme, _readOnlyHost.Address, requiredRole: "ops");

            // Act
            using HttpResponseMessage response = await frontDoor.SendAsync(HttpMethod.Get, "/hangfire", user, roles);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
                Assert.That(LocationPath(response), Is.EqualTo(expectedLocationPath));
                Assert.That(_readOnlyHost.Requests, Has.Count.EqualTo(expectedForwarded));
            });
        }

        /// <summary>
        /// AC-HP1: the route covers the dashboard path and nothing else; a front-door path outside it, or one that only
        /// starts with the same letters, is not forwarded.
        /// </summary>
        /// <param name="path">A front-door path outside the dashboard.</param>
        [TestCase("/api/orders")]
        [TestCase("/hangfire-reports")]
        public async Task PathOutsideTheDashboard_IsNotForwarded(string path)
        {
            // Arrange
            await using FrontDoor frontDoor = await FrontDoor.StartAsync(FrontDoorScheme.Bearer, _readOnlyHost.Address);

            // Act
            using HttpResponseMessage response = await frontDoor.SendAsync(HttpMethod.Get, path, "alice");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
                Assert.That(_readOnlyHost.Requests, Is.Empty);
            });
        }

        /// <summary>
        /// AC-HP1 under a front door whose proxy settings differ from the defaults: a YARP section of another name and
        /// <c>DefaultTokenMode: None</c> for its other clusters. The dashboard route lands in that section and still
        /// carries the application token.
        /// </summary>
        [Test]
        public async Task FrontDoorWithItsOwnProxySectionAndNoDefaultToken_StillServesTheDashboardWithTheApplicationToken()
        {
            // Arrange
            Dictionary<string, string?> proxySettings = new()
            {
                ["Cloudstrap:Proxy:ConfigurationSection"] = "Gateway",
                ["Cloudstrap:Proxy:DefaultTokenMode"] = "None",
            };
            await using FrontDoor frontDoor = await FrontDoor.StartAsync(FrontDoorScheme.Bearer, _readOnlyHost.Address, settings: proxySettings);

            // Act
            using HttpResponseMessage response = await frontDoor.SendAsync(HttpMethod.Get, "/hangfire", "alice");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(_readOnlyHost.Requests.Select(request => request.Authorization), Is.EqualTo(_oneApplicationTokenRequest));
            });
        }

        /// <summary>The public entry point's guard clause (CLAUDE.md § Public API Design).</summary>
        [Test]
        public void AddCloudstrapHangfireDashboardProxy_NullBuilder_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.That(
                () => HostApplicationBuilderExtensions.AddCloudstrapHangfireDashboardProxy(null!),
                Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("builder"));
        }

        /// <summary>
        /// AC-HP2 with the role set in code: the code-level settings are applied after the configuration section, both
        /// to the route's policy and to the options the front door resolves.
        /// </summary>
        [Test]
        public async Task RequiredRoleSetInCode_StopsAUserOutsideIt_AndIsTheResolvedOption()
        {
            // Arrange
            await using FrontDoor frontDoor = await FrontDoor.StartAsync(
                FrontDoorScheme.Bearer,
                _readOnlyHost.Address,
                configure: options => options.RequiredRole = "ops");

            // Act
            using HttpResponseMessage response = await frontDoor.SendAsync(HttpMethod.Get, "/hangfire", "alice", "reader");
            HangfireDashboardProxyOptions resolved = frontDoor.App.Services.GetRequiredService<IOptions<HangfireDashboardProxyOptions>>().Value;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(_readOnlyHost.Requests, Is.Empty);
                Assert.That(resolved.RequiredRole, Is.EqualTo("ops"));
            });
        }

        /// <summary>
        /// AC-HP3 (BR-6): behind the front door, a read-only dashboard host lists the recurring job and answers the
        /// page's stats poll, but the trigger action posted through the front door is refused and enqueues nothing.
        /// </summary>
        [Test]
        public async Task ReadOnlyDashboardHost_ThroughTheFrontDoor_ListsAndPollsButATriggerEnqueuesNothing()
        {
            // Arrange
            await using FrontDoor frontDoor = await FrontDoor.StartAsync(FrontDoorScheme.Cookie, _readOnlyHost.Address, requiredRole: "ops");
            long enqueuedBefore = _readOnlyHost.EnqueuedCount(_queue);

            // Act
            using HttpResponseMessage page = await frontDoor.SendAsync(HttpMethod.Get, "/hangfire/recurring", "alice", "ops");
            string pageBody = await page.Content.ReadAsStringAsync();
            using HttpResponseMessage poll = await frontDoor.SendAsync(HttpMethod.Post, "/hangfire/stats", "alice", "ops", _statsPoll);
            string pollBody = await poll.Content.ReadAsStringAsync();
            using HttpResponseMessage trigger = await frontDoor.SendAsync(HttpMethod.Post, "/hangfire/recurring/trigger", "alice", "ops", _triggerJob);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(page.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(pageBody, Does.Contain(_jobId));
                Assert.That(poll.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(poll.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/json"));
                Assert.That(pollBody, Does.Contain("succeeded:count"));
                Assert.That(trigger.IsSuccessStatusCode, Is.False, $"the trigger was accepted: {(int)trigger.StatusCode}");
                Assert.That(_readOnlyHost.EnqueuedCount(_queue), Is.EqualTo(enqueuedBefore));
            });
        }

        /// <summary>
        /// AC-HP3, the control: the same trigger post sent directly to a dashboard host that is not read-only enqueues
        /// the job, so the posting path the read-only test uses is real.
        /// </summary>
        [Test]
        public async Task WritableDashboardHost_DirectTrigger_EnqueuesTheJob()
        {
            // Arrange
            long enqueuedBefore = _writableHost.EnqueuedCount(_queue);
            using HttpRequestMessage request = new(HttpMethod.Post, "hangfire/recurring/trigger") { Content = new FormUrlEncodedContent(_triggerJob) };

            // Act
            using HttpResponseMessage response = await _writableHost.SendDirectAsync(request);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(response.IsSuccessStatusCode, Is.True, $"the trigger was refused: {(int)response.StatusCode}");
                Assert.That(_writableHost.EnqueuedCount(_queue), Is.EqualTo(enqueuedBefore + 1));
            });
        }

        private static string? LocationPath(HttpResponseMessage response)
        {
            Uri? location = response.Headers.Location;
            return location is null ? null : new Uri(new Uri("http://localhost"), location).AbsolutePath;
        }

        /// <summary>The recurring job's target; never run (the dashboard hosts run no Hangfire server).</summary>
        public static class InvoiceExport
        {
            /// <summary>Does nothing.</summary>
            public static void Run()
            {
            }
        }
    }
}
