namespace Cloudstrap.Hangfire.Proxy.Tests.Infrastructure
{
    using System.Net.Http.Headers;
    using System.Security.Claims;
    using System.Text.Encodings.Web;
    using Cloudstrap.Extensions;
    using Cloudstrap.Proxy;
    using Microsoft.AspNetCore.Authentication;
    using Microsoft.AspNetCore.Authentication.Cookies;
    using Microsoft.AspNetCore.Builder;
    using Microsoft.AspNetCore.Hosting;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.TestHost;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Options;
    using Microsoft.Net.Http.Headers;

    /// <summary>The sign-in scheme of the front door.</summary>
    public enum FrontDoorScheme
    {
        /// <summary>A bearer-style header scheme: challenge 401, forbid 403.</summary>
        Bearer,

        /// <summary>The framework cookie scheme: challenge redirects to the login path, forbid to the access-denied path.</summary>
        Cookie,
    }

    /// <summary>
    /// The front door: a <see cref="WebApplication"/> on <see cref="TestServer"/> with one sign-in scheme,
    /// <c>AddCloudstrapProxy</c> + <c>AddCloudstrapHangfireDashboardProxy</c> and no <c>ReverseProxy</c> section of its
    /// own, the fake client-token seam, then <c>UseAuthentication</c>, <c>UseAuthorization</c> and
    /// <c>MapCloudstrapProxy</c>.
    /// </summary>
    internal sealed class FrontDoor : IAsyncDisposable
    {
        /// <summary>The cookie scheme's test sign-in endpoint: <c>?user=…&amp;roles=…</c>.</summary>
        private const string _signInPath = "/test-signin";

        private FrontDoor(WebApplication app, FrontDoorScheme scheme)
        {
            App = app;
            Scheme = scheme;
            Client = app.GetTestServer().CreateClient();
        }

        /// <summary>Gets the running application.</summary>
        public WebApplication App
        {
            get;
        }

        /// <summary>Gets the sign-in scheme.</summary>
        public FrontDoorScheme Scheme
        {
            get;
        }

        /// <summary>Gets a client bound to the in-process server; it follows no redirect and keeps no cookie.</summary>
        public HttpClient Client
        {
            get;
        }

        /// <summary>Builds and starts a front door forwarding the dashboard to <paramref name="destination"/>.</summary>
        /// <param name="scheme">The sign-in scheme.</param>
        /// <param name="destination">The dashboard host's address.</param>
        /// <param name="requiredRole">The value of <c>Cloudstrap:Hangfire:Proxy:RequiredRole</c>, if any.</param>
        /// <param name="configure">The code-level settings passed to <c>AddCloudstrapHangfireDashboardProxy</c>, if any.</param>
        /// <param name="settings">Extra front-door configuration (for example <c>Cloudstrap:Proxy:*</c>), if any.</param>
        /// <param name="arrange">Extra registrations on the builder (for example a consumer policy), run before the proxy's.</param>
        /// <param name="addProxy">
        /// Whether the front door calls <c>AddCloudstrapProxy</c> and <c>MapCloudstrapProxy</c>; <see langword="false"/>
        /// leaves the package's call alone.
        /// </param>
        /// <param name="pathBase">The front door's path base (<c>UsePathBase</c>), if any.</param>
        /// <returns>The running front door.</returns>
        public static async Task<FrontDoor> StartAsync(
            FrontDoorScheme scheme,
            Uri destination,
            string? requiredRole = null,
            Action<HangfireDashboardProxyOptions>? configure = null,
            IDictionary<string, string?>? settings = null,
            Action<WebApplicationBuilder>? arrange = null,
            bool addProxy = true,
            string? pathBase = null)
        {
            ArgumentNullException.ThrowIfNull(destination);

            WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
            builder.WebHost.UseTestServer();
            builder.Logging.ClearProviders();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cloudstrap:Hangfire:Proxy:Destination"] = destination.ToString(),
                ["Cloudstrap:Hangfire:Proxy:RequiredRole"] = requiredRole,
            });
            builder.Configuration.AddInMemoryCollection(settings ?? new Dictionary<string, string?>());

            if (scheme == FrontDoorScheme.Cookie)
            {
                builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();
            }
            else
            {
                builder.Services.AddAuthentication(HeaderAuthenticationHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(HeaderAuthenticationHandler.SchemeName, _ => { });
            }

            builder.Services.AddAuthorization();
            builder.Services.AddSingleton<IClientAccessTokenHandlerProvider, FakeClientTokenHandlerProvider>();

            arrange?.Invoke(builder);
            if (addProxy)
            {
                builder.AddCloudstrapProxy();
            }

            builder.AddCloudstrapHangfireDashboardProxy(configure);

            WebApplication app = builder.Build();
            if (pathBase is not null)
            {
                app.UsePathBase(pathBase);
            }

            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapGet(_signInPath, SignInAsync);
            if (addProxy)
            {
                app.MapCloudstrapProxy();
            }

            try
            {
                await app.StartAsync();
            }
            catch
            {
                await app.DisposeAsync();
                throw;
            }

            return new FrontDoor(app, scheme);
        }

        /// <summary>Sends a request as the given caller.</summary>
        /// <param name="method">The HTTP method.</param>
        /// <param name="path">The request path.</param>
        /// <param name="user">The signed-in user, or <see langword="null"/> for an anonymous caller.</param>
        /// <param name="roles">The user's roles, comma-separated.</param>
        /// <param name="form">A form body, if any, sent as <c>application/x-www-form-urlencoded</c>.</param>
        /// <returns>The front door's response.</returns>
        public async Task<HttpResponseMessage> SendAsync(
            HttpMethod method,
            string path,
            string? user,
            string? roles = null,
            IEnumerable<KeyValuePair<string, string>>? form = null)
        {
            using HttpRequestMessage request = new(method, path);
            request.Headers.Accept.ParseAdd("text/html");
            if (form is not null)
            {
                request.Content = new FormUrlEncodedContent(form);
            }

            if (user is not null)
            {
                await SignInAsync(request, user, roles ?? string.Empty);
            }

            return await Client.SendAsync(request);
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.StopAsync();
            await App.DisposeAsync();
        }

        private static async Task SignInAsync(HttpContext context)
        {
            string user = context.Request.Query["user"].ToString();
            string roles = context.Request.Query["roles"].ToString();
            await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, Principal(user, roles, CookieAuthenticationDefaults.AuthenticationScheme));
        }

        private static ClaimsPrincipal Principal(string user, string roles, string scheme)
        {
            List<Claim> claims = [new Claim("name", user)];
            claims.AddRange(roles.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(role => new Claim("role", role.Trim())));
            return new ClaimsPrincipal(new ClaimsIdentity(claims, scheme, "name", "role"));
        }

        /// <summary>
        /// Puts the caller's credential on the request: <c>Authorization: Test user;roles</c> on the bearer-style
        /// scheme, the session cookie from the test sign-in endpoint on the cookie scheme.
        /// </summary>
        private async Task SignInAsync(HttpRequestMessage request, string user, string roles)
        {
            if (Scheme == FrontDoorScheme.Bearer)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue(HeaderAuthenticationHandler.SchemeName, $"{user};{roles}");
                return;
            }

            using HttpResponseMessage signIn = await Client.GetAsync(
                $"{_signInPath}?user={Uri.EscapeDataString(user)}&roles={Uri.EscapeDataString(roles)}");
            signIn.EnsureSuccessStatusCode();
            string cookie = string.Join("; ", signIn.Headers.GetValues(HeaderNames.SetCookie).Select(value => value.Split(';')[0]));
            request.Headers.Add(HeaderNames.Cookie, cookie);
        }

        /// <summary>
        /// <c>Authorization: Test user;role1,role2</c> is a signed-in user with those <c>role</c> claims. The base
        /// handler's challenge is 401 and its forbid is 403, like a bearer scheme.
        /// </summary>
        private sealed class HeaderAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
        {
            public const string SchemeName = "Test";

            protected override Task<AuthenticateResult> HandleAuthenticateAsync()
            {
                string authorization = Request.Headers.Authorization.ToString();
                const string prefix = SchemeName + " ";
                if (!authorization.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return Task.FromResult(AuthenticateResult.NoResult());
                }

                string[] parts = authorization[prefix.Length..].Split(';', 2);
                ClaimsPrincipal principal = Principal(parts[0], parts.Length > 1 ? parts[1] : string.Empty, SchemeName);
                return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
            }
        }
    }
}
