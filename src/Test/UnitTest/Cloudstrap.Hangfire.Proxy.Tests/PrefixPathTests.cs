namespace Cloudstrap.Hangfire.Proxy.Tests
{
    using System.Net;
    using System.Text.RegularExpressions;
    using Cloudstrap.Hangfire.Proxy.Tests.Infrastructure;
    using NUnit.Framework;

    /// <summary>
    /// The dashboard under a front-door path base (Slice 3, BR-7): a front door under <c>/ops</c> forwards
    /// <c>/ops/hangfire</c> to a storage-only dashboard host; with the dashboard host's
    /// <c>Cloudstrap:Hangfire:Dashboard:PrefixPath</c> equal to the path base, the links, assets and polling URL the
    /// dashboard renders stay on the front door; without it, they lack the path base.
    /// </summary>
    [TestFixture]
    public sealed partial class PrefixPathTests
    {
        private const string _pathBase = "/ops";

        /// <summary>
        /// Hangfire's "Back to site" link: the dashboard host's own <c>DashboardOptions.AppPath</c> (default <c>/</c>),
        /// a link to the site, not to the dashboard, so it is not one of the dashboard's URLs.
        /// </summary>
        private const string _backToSite = "/";

        private DashboardHost _prefixedHost = null!;
        private DashboardHost _plainHost = null!;

        [OneTimeSetUp]
        public async Task OneTimeSetUp()
        {
            await TestDatabase.Instance.ResetAsync();
            _prefixedHost = await DashboardHost.StartAsync(readOnly: true, prefixPath: _pathBase);
            _plainHost = await DashboardHost.StartAsync(readOnly: true);
        }

        [OneTimeTearDown]
        public async Task OneTimeTearDown()
        {
            await _prefixedHost.DisposeAsync();
            await _plainHost.DisposeAsync();
        }

        /// <summary>
        /// AC-HP6: with <c>Dashboard:PrefixPath: /ops</c> on the dashboard host, every site-rooted anchor
        /// <c>href</c>, <c>script</c>/<c>link</c> asset URL and the polling URL of the page served at
        /// <c>/ops/hangfire</c> through the front door starts with <c>/ops/hangfire</c>.
        /// </summary>
        [Test]
        public async Task PrefixPathSet_DashboardUrls_StartWithThePathBaseAndPath()
        {
            // Arrange
            await using FrontDoor frontDoor = await FrontDoor.StartAsync(FrontDoorScheme.Cookie, _prefixedHost.Address, pathBase: _pathBase);

            // Act
            using HttpResponseMessage response = await frontDoor.SendAsync(HttpMethod.Get, "/ops/hangfire", user: "alice");
            string body = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(DashboardUrls(body), Is.Not.Empty.And.All.StartsWith("/ops/hangfire"), body);
                Assert.That(PollUrl(body), Does.StartWith("/ops/hangfire/"), body);
            });
        }

        /// <summary>
        /// AC-HP6: without the option, the same page through the same front door renders no URL that starts with
        /// <c>/ops</c>.
        /// </summary>
        [Test]
        public async Task PrefixPathUnset_DashboardUrls_LackThePathBase()
        {
            // Arrange
            await using FrontDoor frontDoor = await FrontDoor.StartAsync(FrontDoorScheme.Cookie, _plainHost.Address, pathBase: _pathBase);

            // Act
            using HttpResponseMessage response = await frontDoor.SendAsync(HttpMethod.Get, "/ops/hangfire", user: "alice");
            string body = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(DashboardUrls(body), Is.Not.Empty.And.None.StartsWith("/ops"), body);
                Assert.That(PollUrl(body), Does.StartWith("/hangfire/"), body);
            });
        }

        /// <summary>
        /// The site-rooted anchor <c>href</c>s and <c>script</c>/<c>link</c> asset URLs of a page, the "Back to site"
        /// link excepted.
        /// </summary>
        private static string[] DashboardUrls(string html)
        {
            return [.. RootedUrl().Matches(html)
                .Select(match => WebUtility.HtmlDecode(match.Groups["url"].Value))
                .Where(url => url != _backToSite)];
        }

        /// <summary>The page's stats polling URL (<c>data-pollurl</c>).</summary>
        private static string PollUrl(string html)
        {
            return WebUtility.HtmlDecode(PollUrlAttribute().Match(html).Groups["url"].Value);
        }

        [GeneratedRegex("""<(?:a|script|link)\b[^>]*\b(?:href|src)="(?<url>/(?!/)[^"]*)""", RegexOptions.IgnoreCase)]
        private static partial Regex RootedUrl();

        [GeneratedRegex("""data-pollurl="(?<url>[^"]*)""", RegexOptions.IgnoreCase)]
        private static partial Regex PollUrlAttribute();
    }
}
