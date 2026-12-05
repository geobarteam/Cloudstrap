namespace Cloudstrap.Hangfire.Proxy
{
    using Cloudstrap.Proxy;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Options;

    /// <summary>
    /// Serves a dashboard host's Hangfire dashboard at the front door, through the trusted-subsystem proxy of
    /// <c>Cloudstrap.Proxy</c>.
    /// </summary>
    public static class HostApplicationBuilderExtensions
    {
        /// <summary>
        /// The id of the YARP route and cluster this method adds, and the name of the authorization policy it registers.
        /// </summary>
        internal const string DashboardId = "Cloudstrap.HangfireDashboard";

        /// <summary>The name of the route's single destination.</summary>
        internal const string DestinationName = "Destination";

        /// <summary>The proxy's default YARP section name.</summary>
        private const string _defaultProxySection = "ReverseProxy";

        /// <summary>
        /// Adds the dashboard route to the front door's proxy: the YARP route and cluster
        /// <c>Cloudstrap.HangfireDashboard</c>, forwarding <see cref="HangfireDashboardProxyOptions.Path"/> and
        /// everything under it to <see cref="HangfireDashboardProxyOptions.Destination"/> with the front door's own
        /// application token, and the authorization policy <c>Cloudstrap.HangfireDashboard</c> on that route: a
        /// signed-in user, in <see cref="HangfireDashboardProxyOptions.RequiredRole"/> when it is set. Settings bind from
        /// <c>Cloudstrap:Hangfire:Proxy</c>.
        /// </summary>
        /// <param name="builder">The front door's host application builder.</param>
        /// <param name="configure">
        /// Optional code-level settings, applied after the <c>Cloudstrap:Hangfire:Proxy</c> configuration section.
        /// </param>
        /// <returns>The same builder, for chaining.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// <para>
        /// Call it after <c>AddCloudstrapProxy</c>, which forwards the route, and with an application token seam
        /// registered (for example <c>AddCloudstrapClientCredentials</c>). <c>MapCloudstrapProxy</c> maps the route;
        /// there is no other mapping call. The settings, and the YARP section name
        /// (<c>Cloudstrap:Proxy:ConfigurationSection</c>), are read when this method runs: add the configuration
        /// sources that set them before calling it.
        /// </para>
        /// <para>
        /// The route and cluster are written as configuration keys under the YARP section, after every other
        /// configuration source, so the proxy's own rules apply to them unchanged: the caller's <c>Cookie</c> and
        /// <c>Authorization</c> never reach the dashboard host, which receives the application token
        /// (<c>Cloudstrap.TokenMode: Client</c>). The cluster's token request parameters, if any, are the proxy's key
        /// <c>Cloudstrap:Proxy:Clusters:Cloudstrap.HangfireDashboard:TokenRequestParameters</c>.
        /// </para>
        /// </remarks>
        public static IHostApplicationBuilder AddCloudstrapHangfireDashboardProxy(
            this IHostApplicationBuilder builder,
            Action<HangfireDashboardProxyOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(builder);

            OptionsBuilder<HangfireDashboardProxyOptions> options = builder.Services.AddOptions<HangfireDashboardProxyOptions>()
                .BindConfiguration(HangfireDashboardProxyOptions.SectionName);
            if (configure is not null)
            {
                options.Configure(configure);
            }

            options.ValidateOnStart();

            HangfireDashboardProxyOptions settings = ReadSettings(builder.Configuration, configure);
            string section = builder.Configuration[$"{CloudstrapProxyOptions.SectionName}:{nameof(CloudstrapProxyOptions.ConfigurationSection)}"]
                ?? _defaultProxySection;
            builder.Configuration.AddInMemoryCollection(RouteKeys(section, settings));

            builder.Services.AddAuthorization(authorization => authorization.AddPolicy(DashboardId, policy =>
            {
                policy.RequireAuthenticatedUser();
                if (!string.IsNullOrWhiteSpace(settings.RequiredRole))
                {
                    policy.RequireRole(settings.RequiredRole);
                }
            }));

            return builder;
        }

        /// <summary>
        /// The route and cluster, in YARP's own configuration schema, under <paramref name="section"/>.
        /// </summary>
        private static Dictionary<string, string?> RouteKeys(string section, HangfireDashboardProxyOptions settings)
        {
            string route = $"{section}:Routes:{DashboardId}";
            string cluster = $"{section}:Clusters:{DashboardId}";
            return new Dictionary<string, string?>
            {
                [$"{route}:ClusterId"] = DashboardId,
                [$"{route}:AuthorizationPolicy"] = DashboardId,
                [$"{route}:Match:Path"] = $"{settings.Path}/{{**catch-all}}",
                [$"{cluster}:Metadata:{ProxyMetadataKeys.TokenMode}"] = nameof(ProxyTokenMode.Client),
                [$"{cluster}:Destinations:{DestinationName}:Address"] = settings.Destination?.ToString(),
            };
        }

        /// <summary>
        /// Reads the settings the way the options will be: the configuration section, then the code-level delegate.
        /// </summary>
        private static HangfireDashboardProxyOptions ReadSettings(IConfiguration configuration, Action<HangfireDashboardProxyOptions>? configure)
        {
            HangfireDashboardProxyOptions settings = new();
            configuration.GetSection(HangfireDashboardProxyOptions.SectionName).Bind(settings);
            configure?.Invoke(settings);
            return settings;
        }
    }
}
