namespace Cloudstrap.Hangfire.Proxy.Tests.Infrastructure
{
    using System.Collections.Concurrent;
    using System.Globalization;
    using System.Net.Http.Headers;
    using System.Security.Claims;
    using System.Text.Encodings.Web;
    using global::Hangfire;
    using Microsoft.AspNetCore.Authentication;
    using Microsoft.AspNetCore.Builder;
    using Microsoft.AspNetCore.Hosting;
    using Microsoft.AspNetCore.Http;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Options;

    /// <summary>One request as the dashboard host received it.</summary>
    /// <param name="Method">The HTTP method.</param>
    /// <param name="Path">The request path, query string excluded.</param>
    /// <param name="Authorization">The <c>Authorization</c> header, or <see langword="null"/>.</param>
    /// <param name="Cookie">The <c>Cookie</c> header, or <see langword="null"/>.</param>
    internal sealed record DashboardRequest(string Method, string Path, string? Authorization, string? Cookie);

    /// <summary>
    /// The dashboard host: a storage-only <c>Cloudstrap.Hangfire</c> host on loopback Kestrel (ephemeral port) over
    /// the suite's SQL Server catalog, mapping <c>MapCloudstrapHangfireDashboard</c> behind a bearer-style scheme that
    /// admits only the front door's application token. No antiforgery services are registered (a JWT API or worker
    /// host). It records every request it receives, before authentication.
    /// </summary>
    internal sealed class DashboardHost : IAsyncDisposable
    {
        /// <summary>The cluster id whose application token the dashboard host admits.</summary>
        public const string AdmittedClient = "Cloudstrap.HangfireDashboard";

        private readonly WebApplication _app;
        private readonly ConcurrentQueue<DashboardRequest> _requests = new();

        private DashboardHost(WebApplication app)
        {
            _app = app;
        }

        /// <summary>Gets the host's base address, for example <c>http://127.0.0.1:54321/</c>.</summary>
        public Uri Address { get; private set; } = null!;

        /// <summary>Gets the requests received since the last <see cref="ClearRequests"/>, in arrival order.</summary>
        public IReadOnlyList<DashboardRequest> Requests => [.. _requests];

        /// <summary>Gets the host's service provider.</summary>
        public IServiceProvider Services => _app.Services;

        /// <summary>Starts a dashboard host.</summary>
        /// <param name="readOnly">The value of <c>Cloudstrap:Hangfire:Dashboard:ReadOnly</c>.</param>
        /// <param name="prefixPath">The value of <c>Cloudstrap:Hangfire:Dashboard:PrefixPath</c>, if any.</param>
        /// <returns>The running host.</returns>
        public static async Task<DashboardHost> StartAsync(bool readOnly, string? prefixPath = null)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Logging.ClearProviders();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cloudstrap:Application:SystemName"] = "contoso",
                ["Cloudstrap:Application:SubsystemName"] = "jobs",
                ["Cloudstrap:Application:SubsystemType"] = "api",
                ["ConnectionStrings:DefaultConnection"] = TestDatabase.Instance.ConnectionString,
                ["Cloudstrap:Hangfire:Storage:SchemaName"] = TestDatabase.Schema,
                ["Cloudstrap:Hangfire:Storage:PrepareSchema"] = "true",
                ["Cloudstrap:Hangfire:Dashboard:ReadOnly"] = readOnly.ToString(CultureInfo.InvariantCulture),
                ["Cloudstrap:Hangfire:Dashboard:PrefixPath"] = prefixPath,
            });
            builder.AddCloudstrapHangfire(hangfire => hangfire.RunServer = false);
            builder.Services.AddAuthentication(AppTokenAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, AppTokenAuthenticationHandler>(AppTokenAuthenticationHandler.SchemeName, _ => { });
            builder.Services.AddAuthorization();

            WebApplication app = builder.Build();
            DashboardHost host = new(app);
            app.Use(host.RecordAsync);
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapCloudstrapHangfireDashboard();

            await app.StartAsync();
            host.Address = new Uri(app.Urls.Single().TrimEnd('/') + "/");
            return host;
        }

        /// <summary>The number of jobs waiting in a queue of the host's storage.</summary>
        /// <param name="queue">The queue name.</param>
        /// <returns>The enqueued count.</returns>
        public long EnqueuedCount(string queue)
        {
            return _app.Services.GetRequiredService<JobStorage>().GetMonitoringApi().EnqueuedCount(queue);
        }

        /// <summary>Sends a request directly to the dashboard host with the admitted application token.</summary>
        /// <param name="request">The request; its URI is relative to <see cref="Address"/>.</param>
        /// <returns>The response.</returns>
        public async Task<HttpResponseMessage> SendDirectAsync(HttpRequestMessage request)
        {
            ArgumentNullException.ThrowIfNull(request);
            using HttpClient client = new() { BaseAddress = Address };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", FakeClientTokenHandlerProvider.TokenFor(AdmittedClient));
            return await client.SendAsync(request);
        }

        /// <summary>Forgets the requests recorded so far.</summary>
        public void ClearRequests()
        {
            _requests.Clear();
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }

        private Task RecordAsync(HttpContext context, RequestDelegate next)
        {
            IHeaderDictionary headers = context.Request.Headers;
            _requests.Enqueue(new DashboardRequest(
                context.Request.Method,
                context.Request.Path.Value ?? string.Empty,
                headers.Authorization.Count == 0 ? null : headers.Authorization.ToString(),
                headers.Cookie.Count == 0 ? null : headers.Cookie.ToString()));
            return next(context);
        }

        /// <summary>
        /// Admits exactly <c>Authorization: Bearer app:Cloudstrap.HangfireDashboard</c>, the front door's application
        /// token, as a principal with <c>client_id</c> = the cluster id. Anything else is anonymous: challenge 401.
        /// </summary>
        private sealed class AppTokenAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
        {
            public const string SchemeName = "AppToken";

            protected override Task<AuthenticateResult> HandleAuthenticateAsync()
            {
                string expected = "Bearer " + FakeClientTokenHandlerProvider.TokenFor(AdmittedClient);
                if (!string.Equals(Request.Headers.Authorization.ToString(), expected, StringComparison.Ordinal))
                {
                    return Task.FromResult(AuthenticateResult.NoResult());
                }

                ClaimsPrincipal principal = new(new ClaimsIdentity([new Claim("client_id", AdmittedClient)], SchemeName));
                return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
            }
        }
    }
}
