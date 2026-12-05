namespace Cloudstrap.Hangfire.Proxy
{
    using Cloudstrap.Proxy;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.Configuration.Memory;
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
        /// <exception cref="InvalidOperationException">The method was already called on this host.</exception>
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
        /// <para>
        /// <see cref="HangfireDashboardProxyOptions.AuthorizationPolicy"/> names a consumer policy that is used on the
        /// route in place of the built-in one; <see cref="HangfireDashboardProxyOptions.RequiredRole"/> is then ignored.
        /// </para>
        /// <para>
        /// Host startup fails, naming what to fix, when <c>Destination</c> is missing or relative, when <c>Path</c> is
        /// not rooted or ends with <c>/</c>, when <c>AddCloudstrapProxy</c> was not called, or when another
        /// configuration source declares a YARP route or cluster with the reserved id <c>Cloudstrap.HangfireDashboard</c>.
        /// </para>
        /// </remarks>
        public static IHostApplicationBuilder AddCloudstrapHangfireDashboardProxy(
            this IHostApplicationBuilder builder,
            Action<HangfireDashboardProxyOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(builder);

            if (builder.Services.Any(descriptor => descriptor.ServiceType == typeof(DashboardProxyRegistrationMarker)))
            {
                throw new InvalidOperationException(
                    $"{nameof(AddCloudstrapHangfireDashboardProxy)} was already called on this host. Call it once; the"
                    + $" dashboard route is configured through '{HangfireDashboardProxyOptions.SectionName}'.");
            }

            builder.Services.AddSingleton<DashboardProxyRegistrationMarker>();

            OptionsBuilder<HangfireDashboardProxyOptions> options = builder.Services.AddOptions<HangfireDashboardProxyOptions>()
                .BindConfiguration(HangfireDashboardProxyOptions.SectionName);
            if (configure is not null)
            {
                options.Configure(configure);
            }

            HangfireDashboardProxyOptions settings = ReadSettings(builder.Configuration, configure);
            string section = builder.Configuration[$"{CloudstrapProxyOptions.SectionName}:{nameof(CloudstrapProxyOptions.ConfigurationSection)}"]
                ?? _defaultProxySection;

            options.ValidateOnStart();
            builder.Services.AddSingleton<IValidateOptions<HangfireDashboardProxyOptions>, HangfireDashboardProxyOptionsValidator>();
            builder.Services.AddSingleton<IValidateOptions<HangfireDashboardProxyOptions>, DashboardProxyShapeValidator>();
            builder.Services.AddSingleton<IValidateOptions<HangfireDashboardProxyOptions>, DashboardProxyRegistrationValidator>();
            builder.Services.AddSingleton<IValidateOptions<HangfireDashboardProxyOptions>>(
                services => new ReservedDashboardIdValidator(services.GetRequiredService<IConfiguration>(), section));

            builder.Configuration.Add(new DashboardRouteConfigurationSource(RouteKeys(section, settings)));

            if (!string.IsNullOrWhiteSpace(settings.AuthorizationPolicy))
            {
                return builder;
            }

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
        /// The route and cluster, in YARP's own configuration schema, under <paramref name="section"/>. A key whose
        /// setting is invalid is left out (no route for an invalid path, no destination for an invalid address), so YARP
        /// still loads when the routes are mapped and host startup fails on the options instead, naming the key to fix.
        /// The cluster's token mode is always written, so the section exists.
        /// </summary>
        private static Dictionary<string, string?> RouteKeys(string section, HangfireDashboardProxyOptions settings)
        {
            string route = $"{section}:Routes:{DashboardId}";
            string cluster = $"{section}:Clusters:{DashboardId}";
            Dictionary<string, string?> keys = new()
            {
                [$"{cluster}:Metadata:{ProxyMetadataKeys.TokenMode}"] = nameof(ProxyTokenMode.Client),
            };

            if (DashboardProxyShapeValidator.IsAbsolute(settings.Destination))
            {
                keys[$"{cluster}:Destinations:{DestinationName}:Address"] = settings.Destination!.ToString();
            }

            if (DashboardProxyShapeValidator.IsRootedPath(settings.Path))
            {
                keys[$"{route}:ClusterId"] = DashboardId;
                keys[$"{route}:AuthorizationPolicy"] = string.IsNullOrWhiteSpace(settings.AuthorizationPolicy)
                    ? DashboardId
                    : settings.AuthorizationPolicy;
                keys[$"{route}:Match:Path"] = $"{settings.Path}/{{**catch-all}}";
            }

            return keys;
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

        /// <summary>
        /// Marks the collection as already carrying the dashboard proxy registration, so a second call fails fast.
        /// </summary>
        private sealed class DashboardProxyRegistrationMarker;
    }

    /// <summary>
    /// The configuration source holding the dashboard route and cluster keys, so the reserved-id check can tell the
    /// package's own keys from a consumer's.
    /// </summary>
    /// <param name="keys">The route and cluster keys.</param>
    internal sealed class DashboardRouteConfigurationSource(IDictionary<string, string?> keys) : IConfigurationSource
    {
        /// <inheritdoc/>
        public IConfigurationProvider Build(IConfigurationBuilder builder)
        {
            return new DashboardRouteConfigurationProvider(new MemoryConfigurationSource { InitialData = keys });
        }
    }

    /// <summary>The provider of <see cref="DashboardRouteConfigurationSource"/>.</summary>
    /// <param name="source">The in-memory source holding the keys.</param>
    internal sealed class DashboardRouteConfigurationProvider(MemoryConfigurationSource source) : MemoryConfigurationProvider(source)
    {
    }
}
