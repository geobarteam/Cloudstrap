namespace Cloudstrap.Hangfire.Proxy.Tests
{
    using System.Net;
    using Cloudstrap.Hangfire.Proxy.Tests.Infrastructure;
    using Cloudstrap.Proxy;
    using Microsoft.AspNetCore.Builder;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Options;
    using NUnit.Framework;

    /// <summary>
    /// A misconfigured front door (Slice 2, ⚠️ auth): every misconfiguration fails start with the key, the id, the
    /// missing call or the method to fix, and a consumer authorization policy replaces the built-in one.
    /// </summary>
    [TestFixture]
    public sealed class MisconfigurationTests
    {
        private const string _reservedId = "Cloudstrap.HangfireDashboard";
        private const string _destinationKey = "Cloudstrap:Hangfire:Proxy:Destination";
        private const string _pathKey = "Cloudstrap:Hangfire:Proxy:Path";

        /// <summary>An address nothing listens on: no case below ever forwards.</summary>
        private static readonly Uri _unusedDestination = new("http://127.0.0.1:9/");

        private DashboardHost _dashboardHost = null!;

        [OneTimeSetUp]
        public async Task OneTimeSetUp()
        {
            await TestDatabase.Instance.ResetAsync();
            _dashboardHost = await DashboardHost.StartAsync(readOnly: true);
        }

        [OneTimeTearDown]
        public async Task OneTimeTearDown()
        {
            await _dashboardHost.DisposeAsync();
        }

        [SetUp]
        public void SetUp()
        {
            _dashboardHost.ClearRequests();
        }

        /// <summary>
        /// AC-HP5 (BR-3): a missing or relative <c>Destination</c>, or a <c>Path</c> that is not rooted or ends with
        /// <c>/</c>, fails start with a message naming the key.
        /// </summary>
        /// <param name="destination">The configured destination; <see langword="null"/> leaves it unset.</param>
        /// <param name="path">The configured path.</param>
        /// <param name="expectedKey">The key the message must name.</param>
        [TestCase(null, "/hangfire", _destinationKey, TestName = "Start_DestinationMissing_FailsNamingTheKey")]
        [TestCase("jobs.example.com/", "/hangfire", _destinationKey, TestName = "Start_DestinationRelative_FailsNamingTheKey")]
        [TestCase("http://127.0.0.1:9/", "hangfire", _pathKey, TestName = "Start_PathNotRooted_FailsNamingTheKey")]
        [TestCase("http://127.0.0.1:9/", "/hangfire/", _pathKey, TestName = "Start_PathWithTrailingSlash_FailsNamingTheKey")]
        [TestCase("http://127.0.0.1:9/", "", _pathKey, TestName = "Start_PathEmpty_FailsNamingTheKey")]
        public void Start_InvalidOption_FailsNamingTheKey(string? destination, string path, string expectedKey)
        {
            // Arrange
            void Configure(HangfireDashboardProxyOptions options)
            {
                options.Destination = destination is null ? null : new Uri(destination, UriKind.RelativeOrAbsolute);
                options.Path = path;
            }

            // Act
            OptionsValidationException? failure = Assert.ThrowsAsync<OptionsValidationException>(
                async () => await FrontDoor.StartAsync(FrontDoorScheme.Bearer, _unusedDestination, configure: Configure));

            // Assert
            Assert.That(failure!.Message, Does.Contain($"'{expectedKey}'"));
        }

        /// <summary>
        /// AC-HP5 (BR-3): the start failure for an invalid option also states the expected form of the value, missing
        /// or malformed alike.
        /// </summary>
        /// <param name="destination">The configured destination; <see langword="null"/> leaves it unset.</param>
        /// <param name="path">The configured path.</param>
        /// <param name="expectedForm">The description of the expected form the message must carry.</param>
        [TestCase(null, "/hangfire", "absolute address of the dashboard host, for example 'https://jobs.example.com/'", TestName = "Start_DestinationMissing_FailureStatesTheExpectedForm")]
        [TestCase("jobs.example.com/", "/hangfire", "absolute address of the dashboard host, for example 'https://jobs.example.com/'", TestName = "Start_DestinationRelative_FailureStatesTheExpectedForm")]
        [TestCase("http://127.0.0.1:9/", "hangfire", "rooted path with no trailing '/', for example '/hangfire'", TestName = "Start_PathNotRooted_FailureStatesTheExpectedForm")]
        public void Start_InvalidOption_FailureStatesTheExpectedForm(string? destination, string path, string expectedForm)
        {
            // Arrange
            void Configure(HangfireDashboardProxyOptions options)
            {
                options.Destination = destination is null ? null : new Uri(destination, UriKind.RelativeOrAbsolute);
                options.Path = path;
            }

            // Act
            OptionsValidationException? failure = Assert.ThrowsAsync<OptionsValidationException>(
                async () => await FrontDoor.StartAsync(FrontDoorScheme.Bearer, _unusedDestination, configure: Configure));

            // Assert
            Assert.That(failure!.Message, Does.Contain(expectedForm));
        }

        /// <summary>
        /// AC-HP5 (BR-5): a consumer route or cluster with the reserved id <c>Cloudstrap.HangfireDashboard</c>, in any
        /// letter case, fails start naming the id, instead of merging with the package's own.
        /// </summary>
        /// <param name="key">The consumer's configuration key under the YARP section.</param>
        /// <param name="value">Its value.</param>
        [TestCase("ReverseProxy:Routes:Cloudstrap.HangfireDashboard:Match:Path", "/jobs/{**catch-all}", TestName = "Start_ConsumerRouteWithTheReservedId_FailsNamingTheId")]
        [TestCase("ReverseProxy:Clusters:Cloudstrap.HangfireDashboard:Destinations:other:Address", "http://127.0.0.1:9/", TestName = "Start_ConsumerClusterWithTheReservedId_FailsNamingTheId")]
        [TestCase("ReverseProxy:Clusters:cloudstrap.hangfiredashboard:Metadata:Cloudstrap.TokenMode", "None", TestName = "Start_ConsumerClusterWithTheReservedIdInOtherCase_FailsNamingTheId")]
        public void Start_ConsumerRouteOrClusterWithTheReservedId_FailsNamingTheId(string key, string value)
        {
            // Arrange
            Dictionary<string, string?> settings = new() { [key] = value };

            // Act
            OptionsValidationException? failure = Assert.ThrowsAsync<OptionsValidationException>(
                async () => await FrontDoor.StartAsync(FrontDoorScheme.Bearer, _unusedDestination, settings: settings));

            // Assert
            Assert.That(failure!.Message, Does.Contain($"'{_reservedId}'"));
        }

        /// <summary>
        /// AC-HP5 (BR-5): the reserved id is looked up in the YARP section the proxy actually loads, here a renamed one.
        /// </summary>
        [Test]
        public void Start_ConsumerRouteWithTheReservedIdInARenamedSection_FailsNamingTheId()
        {
            // Arrange
            Dictionary<string, string?> settings = new()
            {
                ["Cloudstrap:Proxy:ConfigurationSection"] = "Yarp",
                ["Yarp:Routes:Cloudstrap.HangfireDashboard:Match:Path"] = "/jobs/{**catch-all}",
            };

            // Act
            OptionsValidationException? failure = Assert.ThrowsAsync<OptionsValidationException>(
                async () => await FrontDoor.StartAsync(FrontDoorScheme.Bearer, _unusedDestination, settings: settings));

            // Assert
            Assert.That(failure!.Message, Does.Contain($"'{_reservedId}'"));
        }

        /// <summary>
        /// AC-HP5 (BR-4): <c>AddCloudstrapHangfireDashboardProxy</c> without <c>AddCloudstrapProxy</c> fails start naming
        /// the missing call.
        /// </summary>
        [Test]
        public void Start_WithoutAddCloudstrapProxy_FailsNamingTheMissingCall()
        {
            // Act
            OptionsValidationException? failure = Assert.ThrowsAsync<OptionsValidationException>(
                async () => await FrontDoor.StartAsync(FrontDoorScheme.Bearer, _unusedDestination, addProxy: false));

            // Assert
            Assert.That(failure!.Message, Does.Contain(nameof(Cloudstrap.Proxy.HostApplicationBuilderExtensions.AddCloudstrapProxy)));
        }

        /// <summary>
        /// AC-HP5 (BR-4): a second call to <c>AddCloudstrapHangfireDashboardProxy</c> fails at that call, naming the
        /// method.
        /// </summary>
        [Test]
        public void AddCloudstrapHangfireDashboardProxy_CalledTwice_FailsAtTheSecondCallNamingTheMethod()
        {
            // Arrange
            WebApplicationBuilder builder = WebApplication.CreateBuilder();
            builder.Configuration["Cloudstrap:Hangfire:Proxy:Destination"] = _unusedDestination.ToString();
            builder.AddCloudstrapProxy();
            builder.AddCloudstrapHangfireDashboardProxy();

            // Act
            InvalidOperationException? failure = Assert.Throws<InvalidOperationException>(
                () => builder.AddCloudstrapHangfireDashboardProxy());

            // Assert
            Assert.That(failure!.Message, Does.Contain(nameof(Cloudstrap.Hangfire.Proxy.HostApplicationBuilderExtensions.AddCloudstrapHangfireDashboardProxy)));
        }

        /// <summary>
        /// AC-HP4: with <c>AuthorizationPolicy: custom</c> naming a consumer policy, that policy decides who is
        /// forwarded and <c>RequiredRole</c> is ignored: a caller passing the consumer policy without the role is
        /// forwarded, a caller in the role who fails the consumer policy is not.
        /// </summary>
        /// <param name="roles">The signed-in caller's roles.</param>
        /// <param name="expectedStatus">The front door's answer.</param>
        /// <param name="expectedForwarded">The number of requests the dashboard host received.</param>
        [TestCase("auditor", HttpStatusCode.OK, 1, TestName = "ConsumerPolicy_CallerPassesIt_IsForwardedWithoutTheRequiredRole")]
        [TestCase("ops", HttpStatusCode.Forbidden, 0, TestName = "ConsumerPolicy_CallerFailsIt_IsNotForwardedDespiteTheRequiredRole")]
        public async Task ConsumerPolicy_DecidesInPlaceOfTheBuiltInOne(string roles, HttpStatusCode expectedStatus, int expectedForwarded)
        {
            // Arrange
            Dictionary<string, string?> settings = new() { ["Cloudstrap:Hangfire:Proxy:AuthorizationPolicy"] = "custom" };
            await using FrontDoor frontDoor = await FrontDoor.StartAsync(
                FrontDoorScheme.Bearer,
                _dashboardHost.Address,
                requiredRole: "ops",
                settings: settings,
                arrange: builder => builder.Services.AddAuthorizationBuilder()
                    .AddPolicy("custom", policy => policy.RequireAuthenticatedUser().RequireRole("auditor")));

            // Act
            using HttpResponseMessage response = await frontDoor.SendAsync(HttpMethod.Get, "/hangfire", "alice", roles);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
                Assert.That(_dashboardHost.Requests, Has.Count.EqualTo(expectedForwarded));
            });
        }

        /// <summary>
        /// AC-HP4: with a consumer policy named, the package's own <c>Cloudstrap.HangfireDashboard</c> policy is not
        /// registered at all, so nothing can reach it; without one it is.
        /// </summary>
        /// <param name="policyName">The configured consumer policy; <see langword="null"/> leaves it unset.</param>
        /// <param name="expectedRegistered">Whether the built-in policy must exist.</param>
        [TestCase("custom", false, TestName = "BuiltInPolicy_ConsumerPolicySet_IsNotRegistered")]
        [TestCase(null, true, TestName = "BuiltInPolicy_NoConsumerPolicy_IsRegistered")]
        public async Task BuiltInPolicy_Registration_FollowsTheConsumerPolicy(string? policyName, bool expectedRegistered)
        {
            // Arrange
            Dictionary<string, string?> settings = new();
            if (policyName is not null)
            {
                settings["Cloudstrap:Hangfire:Proxy:AuthorizationPolicy"] = policyName;
            }

            await using FrontDoor frontDoor = await FrontDoor.StartAsync(
                FrontDoorScheme.Bearer,
                _dashboardHost.Address,
                settings: settings,
                arrange: builder => builder.Services.AddAuthorizationBuilder()
                    .AddPolicy("custom", policy => policy.RequireAuthenticatedUser()));

            // Act
            Microsoft.AspNetCore.Authorization.AuthorizationPolicy? builtIn = await frontDoor.App.Services
                .GetRequiredService<Microsoft.AspNetCore.Authorization.IAuthorizationPolicyProvider>()
                .GetPolicyAsync(_reservedId);

            // Assert
            Assert.That(builtIn is not null, Is.EqualTo(expectedRegistered));
        }
    }
}
