namespace Cloudstrap.Hangfire.Proxy
{
    /// <summary>
    /// Settings of the front door's dashboard route, bound from the <c>Cloudstrap:Hangfire:Proxy</c> configuration
    /// section.
    /// </summary>
    public sealed class HangfireDashboardProxyOptions
    {
        /// <summary>
        /// The configuration section the options bind from.
        /// </summary>
        public const string SectionName = "Cloudstrap:Hangfire:Proxy";

        /// <summary>
        /// Gets or sets the absolute address of the dashboard host, for example <c>https://jobs.example.com/</c>.
        /// </summary>
        /// <value>The dashboard host's base address. Required.</value>
        public Uri? Destination
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the path the dashboard is served at, on the front door and on the dashboard host alike.
        /// </summary>
        /// <value>
        /// A rooted path with no trailing slash. Defaults to <c>/hangfire</c>; it must equal the dashboard host's
        /// <c>Cloudstrap:Hangfire:Dashboard:Path</c>.
        /// </value>
        public string Path { get; set; } = "/hangfire";

        /// <summary>
        /// Gets or sets the role a signed-in user must be in to reach the dashboard through the front door.
        /// </summary>
        /// <value>The role name, or <see langword="null"/> (the default) to admit any signed-in user.</value>
        public string? RequiredRole
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the name of a consumer authorization policy that replaces the built-in one.
        /// </summary>
        /// <value>
        /// The policy name, or <see langword="null"/> (the default) to use the built-in policy: a signed-in user, in
        /// <see cref="RequiredRole"/> when it is set.
        /// </value>
        public string? AuthorizationPolicy
        {
            get; set;
        }
    }
}
