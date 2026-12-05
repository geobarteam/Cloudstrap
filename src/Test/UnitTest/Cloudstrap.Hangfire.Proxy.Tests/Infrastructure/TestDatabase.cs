namespace Cloudstrap.Hangfire.Proxy.Tests.Infrastructure
{
    using Cloudstrap.TestInfrastructure;

    /// <summary>The suite's own SQL Server catalog: the dashboard host's Hangfire storage.</summary>
    internal static class TestDatabase
    {
        /// <summary>The schema Hangfire is installed into.</summary>
        public const string Schema = "hangfire_proxy_tests";

        /// <summary>Gets the suite's test database on catalog <c>CloudstrapHangfireProxyTests</c>.</summary>
        public static SqlServerTestDatabase Instance { get; } = new("CloudstrapHangfireProxyTests");
    }
}
