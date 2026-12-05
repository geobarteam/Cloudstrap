namespace Cloudstrap.Hangfire.Proxy
{
    using Cloudstrap.Proxy;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.Options;

    /// <summary>
    /// Validates the data-annotation rules declared on <see cref="HangfireDashboardProxyOptions"/>.
    /// The rule checks are emitted by the options source generator, so validation is reflection-free.
    /// Every failure message names the offending <c>Cloudstrap:Hangfire:Proxy:*</c> key (BR-3).
    /// </summary>
    [OptionsValidator]
    internal sealed partial class HangfireDashboardProxyOptionsValidator : IValidateOptions<HangfireDashboardProxyOptions>
    {
    }

    /// <summary>
    /// Validates the shape rules the data annotations cannot express (BR-3): the destination is an absolute address,
    /// and the path is rooted with no trailing <c>/</c>.
    /// </summary>
    internal sealed class DashboardProxyShapeValidator : IValidateOptions<HangfireDashboardProxyOptions>
    {
        /// <inheritdoc/>
        public ValidateOptionsResult Validate(string? name, HangfireDashboardProxyOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);

            List<string> failures = [];
            if (options.Destination is not null && !IsAbsolute(options.Destination))
            {
                failures.Add(
                    $"'{HangfireDashboardProxyOptions.SectionName}:Destination' must be an absolute address of the dashboard"
                    + " host, for example 'https://jobs.example.com/'.");
            }

            // An empty path is the Required rule's failure; reporting it twice adds nothing.
            if (!string.IsNullOrEmpty(options.Path) && !IsRootedPath(options.Path))
            {
                failures.Add(
                    $"'{HangfireDashboardProxyOptions.SectionName}:Path' must be a rooted path with no trailing '/', for"
                    + " example '/hangfire'.");
            }

            return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
        }

        /// <summary>Whether <paramref name="destination"/> is an absolute address.</summary>
        /// <param name="destination">The configured destination.</param>
        /// <returns><see langword="true"/> when it is set and absolute.</returns>
        internal static bool IsAbsolute(Uri? destination)
        {
            return destination is { IsAbsoluteUri: true };
        }

        /// <summary>Whether <paramref name="path"/> is rooted, with no trailing <c>/</c>.</summary>
        /// <param name="path">The configured path.</param>
        /// <returns><see langword="true"/> when it starts with <c>/</c> and does not end with one.</returns>
        internal static bool IsRootedPath(string? path)
        {
            return path is not null && path.StartsWith('/') && !path.EndsWith('/');
        }
    }

    /// <summary>
    /// Fails startup when the front door has no trusted-subsystem proxy (BR-4): without <c>AddCloudstrapProxy</c>
    /// nothing loads the dashboard route, and nothing strips the caller's credentials or attaches the application
    /// token.
    /// </summary>
    /// <param name="proxyValidators">The validators <c>AddCloudstrapProxy</c> registers; none means it was not called.</param>
    internal sealed class DashboardProxyRegistrationValidator(IEnumerable<IValidateOptions<CloudstrapProxyOptions>> proxyValidators)
        : IValidateOptions<HangfireDashboardProxyOptions>
    {
        /// <inheritdoc/>
        public ValidateOptionsResult Validate(string? name, HangfireDashboardProxyOptions options)
        {
            if (proxyValidators.Any())
            {
                return ValidateOptionsResult.Success;
            }

            return ValidateOptionsResult.Fail(
                $"{nameof(HostApplicationBuilderExtensions.AddCloudstrapHangfireDashboardProxy)} needs the trusted-subsystem"
                + $" proxy: call builder.{nameof(Cloudstrap.Proxy.HostApplicationBuilderExtensions.AddCloudstrapProxy)}()"
                + $" before it, and map the routes with app.{nameof(EndpointRouteBuilderExtensions.MapCloudstrapProxy)}().");
        }
    }

    /// <summary>
    /// Fails startup when a consumer configuration source declares a YARP route or cluster with the package's reserved
    /// id (BR-5): configuration keys merge, so such a route or cluster would silently change the dashboard route (for
    /// example add a destination). The package's own source is ignored; the ids compare in any letter case, as
    /// configuration keys do.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="section">The YARP section the proxy loads.</param>
    internal sealed class ReservedDashboardIdValidator(IConfiguration configuration, string section)
        : IValidateOptions<HangfireDashboardProxyOptions>
    {
        /// <inheritdoc/>
        public ValidateOptionsResult Validate(string? name, HangfireDashboardProxyOptions options)
        {
            if (configuration is not IConfigurationRoot root)
            {
                return ValidateOptionsResult.Success;
            }

            List<string> failures = [];
            foreach (string kind in (string[])["Routes", "Clusters"])
            {
                string parent = $"{section}:{kind}";
                bool declared = root.Providers
                    .Where(provider => provider is not DashboardRouteConfigurationProvider)
                    .Any(provider => provider.GetChildKeys([], parent)
                        .Contains(HostApplicationBuilderExtensions.DashboardId, StringComparer.OrdinalIgnoreCase));
                if (declared)
                {
                    failures.Add(
                        $"'{parent}' declares the id '{HostApplicationBuilderExtensions.DashboardId}', which is reserved for"
                        + $" the route and cluster that {nameof(HostApplicationBuilderExtensions.AddCloudstrapHangfireDashboardProxy)}"
                        + $" adds. Give the consumer entry another id, and set the dashboard through '{HangfireDashboardProxyOptions.SectionName}'.");
                }
            }

            return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
        }
    }
}
