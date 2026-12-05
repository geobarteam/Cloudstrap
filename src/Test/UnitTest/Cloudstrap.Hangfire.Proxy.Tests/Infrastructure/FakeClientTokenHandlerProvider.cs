namespace Cloudstrap.Hangfire.Proxy.Tests.Infrastructure
{
    using System.Net.Http.Headers;
    using Cloudstrap.Core;
    using Cloudstrap.Extensions;

    /// <summary>
    /// The front door's client-token seam: its handler sets <c>Authorization: Bearer app:{clientName}</c> (the
    /// application token of the cluster it was asked for), keeping an <c>Authorization</c> header already on the
    /// request, as the real client-credentials handler does.
    /// </summary>
    internal sealed class FakeClientTokenHandlerProvider : IClientAccessTokenHandlerProvider
    {
        /// <summary>The application token the seam attaches for a cluster.</summary>
        /// <param name="clientName">The client name (the cluster id).</param>
        /// <returns>The token value.</returns>
        public static string TokenFor(string clientName)
        {
            return $"app:{clientName}";
        }

        /// <inheritdoc />
        public DelegatingHandler CreateClientTokenHandler(string clientName, TokenRequestOptions? tokenRequest)
        {
            return new BearerHandler(TokenFor(clientName));
        }

        private sealed class BearerHandler(string token) : DelegatingHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                request.Headers.Authorization ??= new AuthenticationHeaderValue("Bearer", token);
                return base.SendAsync(request, cancellationToken);
            }
        }
    }
}
