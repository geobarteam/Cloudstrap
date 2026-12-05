namespace Cloudstrap.Hangfire.Tests
{
    using System.Net;
    using System.Text.RegularExpressions;
    using Cloudstrap.Hangfire.Tests.Infrastructure;
    using NUnit.Framework;

    /// <summary>
    /// AC-HP6, the dashboard-host half (BR-7): a real dashboard host mapped through
    /// <c>MapCloudstrapHangfireDashboard</c> serves <c>/hangfire</c> as a front door under <c>/ops</c> forwards it
    /// (the front door strips its path base); with <c>Cloudstrap:Hangfire:Dashboard:PrefixPath: /ops</c> the URLs the
    /// page renders start with <c>/ops/hangfire</c>, without it none starts with <c>/ops</c>.
    /// </summary>
    [TestFixture]
    public sealed partial class DashboardPrefixPathTests
    {
        private const string _pathBase = "/ops";

        /// <summary>
        /// Hangfire's "Back to site" link (<c>DashboardOptions.AppPath</c>, default <c>/</c>): a link to the site, not
        /// one of the dashboard's URLs.
        /// </summary>
        private const string _backToSite = "/";

        /// <summary>
        /// AC-HP6: with <c>Dashboard:PrefixPath: /ops</c>, every site-rooted anchor <c>href</c>,
        /// <c>script</c>/<c>link</c> asset URL and the polling URL of the dashboard page starts with
        /// <c>/ops/hangfire</c>.
        /// </summary>
        [Test]
        public async Task PrefixPathSet_DashboardUrls_StartWithThePathBaseAndPath()
        {
            // Arrange
            await using DashboardTestApp app = await DashboardTestApp.StartAsync(
                settings: new Dictionary<string, string?> { ["Cloudstrap:Hangfire:Dashboard:PrefixPath"] = _pathBase });

            // Act
            using HttpResponseMessage response = await app.GetAsync("/hangfire", user: "alice");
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
        /// AC-HP6: without the option, the same page renders no URL that starts with <c>/ops</c>.
        /// </summary>
        [Test]
        public async Task PrefixPathUnset_DashboardUrls_LackThePathBase()
        {
            // Arrange
            await using DashboardTestApp app = await DashboardTestApp.StartAsync();

            // Act
            using HttpResponseMessage response = await app.GetAsync("/hangfire", user: "alice");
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
