# Cloudstrap.Hangfire.Proxy

The Hangfire dashboard of a separate **dashboard host** (a JWT API or a worker sharing the Hangfire storage), served at
a **front door** (a BFF, an interactive web app) in one registration call. An operator signed in at the front door
opens `/hangfire` there; the front door checks the role, forwards the request with **its own** application token, and
the dashboard host never sees the operator's cookie or token.

```
Operator browser ──(session cookie)──▶ Front door ──(application token)──▶ Dashboard host
                                        Cloudstrap.Hangfire.Proxy           Cloudstrap.Hangfire
                                        on Cloudstrap.Proxy                 MapCloudstrapHangfireDashboard
```

The package builds on the trusted-subsystem proxy of [`Cloudstrap.Proxy`](../Cloudstrap.Proxy/README.md) and
references nothing else: **the front door carries no Hangfire package**. Hangfire (LGPL-3.0) stays on the dashboard
host, which references `Cloudstrap.Hangfire`.

## Front door

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthentication(/* your sign-in scheme */);
builder.Services.AddAuthorization();
builder.Services.AddCloudstrapClientCredentials();   // the front door's application token
builder.AddCloudstrapProxy();                        // the trusted-subsystem proxy
builder.AddCloudstrapHangfireDashboardProxy();       // the dashboard route, its cluster and its policy

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapCloudstrapProxy();                            // maps the dashboard route too; there is no other mapping call
app.Run();
```

```json
{
  "Cloudstrap": {
    "Hangfire": {
      "Proxy": {
        "Destination": "https://jobs.example.com/",
        "RequiredRole": "operations"
      }
    }
  }
}
```

`AddCloudstrapHangfireDashboardProxy` adds, under the proxy's YARP section (`ReverseProxy` unless
`Cloudstrap:Proxy:ConfigurationSection` says otherwise):

- the route `Cloudstrap.HangfireDashboard`, matching `Path` and everything under it, forwarded unchanged;
- the cluster `Cloudstrap.HangfireDashboard`, whose one destination is `Destination`, with
  `Cloudstrap.TokenMode: Client`: every request carries the front door's application token;
- the authorization policy `Cloudstrap.HangfireDashboard` on that route: a signed-in user, in `RequiredRole` when it
  is set.

Nothing is forwarded for anyone else: an anonymous caller gets the front door's challenge (401 on a bearer-style
scheme, the login redirect on a cookie scheme), a signed-in user outside the role gets the front door's forbid (403 on
a bearer-style scheme, the access-denied redirect on a cookie scheme). The proxy's own rules apply to the route
unchanged: the caller's `Cookie` and `Authorization` are removed before forwarding.

Call it after `AddCloudstrapProxy`. The settings and the YARP section name are read when it runs, so add the
configuration sources that set them before the call. The route and cluster are written after every other
configuration source; the front door needs no `ReverseProxy` route of its own.

| Setting (`Cloudstrap:Hangfire:Proxy:…`) | Default | Meaning |
|---|---|---|
| `Destination` | — (required) | The absolute address of the dashboard host |
| `Path` | `/hangfire` | Where the dashboard is served, rooted, no trailing `/`; must equal the dashboard host's `Cloudstrap:Hangfire:Dashboard:Path` |
| `RequiredRole` | none: any signed-in user | The role a signed-in user must be in |
| `AuthorizationPolicy` | none | A consumer policy used in place of the built-in one |

The application token comes from the token seam the proxy uses (`Cloudstrap.Authentication.ClientCredentials`). Token
request parameters for the dashboard cluster, if any, are the proxy's own key:
`Cloudstrap:Proxy:Clusters:Cloudstrap.HangfireDashboard:TokenRequestParameters`.

### Start failures

A misconfigured front door fails start (or the second call fails), naming what to fix:

| Misconfiguration | The failure names |
|---|---|
| `Destination` missing or relative | the key `Cloudstrap:Hangfire:Proxy:Destination` and the expected form (an absolute address) |
| `Path` not rooted (`hangfire`) or ending with `/` (`/hangfire/`) | the key `Cloudstrap:Hangfire:Proxy:Path` and the expected form (rooted, no trailing `/`) |
| A route or cluster of your own with the id `Cloudstrap.HangfireDashboard` | the reserved id |
| `AddCloudstrapProxy` not called | the missing call |
| `AddCloudstrapHangfireDashboardProxy` called twice | the method, at the second call |

## Dashboard host

The dashboard host maps the dashboard with `Cloudstrap.Hangfire`, in the posture of a host reached through a proxy:

```csharp
builder.AddCloudstrapJwtBearer();                                   // validates the front door's token
builder.AddCloudstrapHangfire(hangfire => hangfire.RunServer = false); // RunServer = false unless it processes jobs
builder.Services.AddAuthorization(options => options.AddPolicy("front-door-only", policy =>
    policy.RequireAuthenticatedUser().RequireClaim("client_id", "my-front-door")));

app.UseCloudstrapWebApi(pipeline =>
    pipeline.ConfigureEndpoints = endpoints => endpoints.MapCloudstrapHangfireDashboard());
```

```json
{
  "Cloudstrap": {
    "Hangfire": {
      "Dashboard": {
        "ReadOnly": true,
        "AuthorizationPolicy": "front-door-only"
      }
    }
  }
}
```

- **No `RequiredRole`**: the dashboard host sees the front door's application, not the operator; the front door checks
  the role.
- **Admit only the front door**: an `AuthorizationPolicy` requiring the front door's `client_id` claim, so another
  application holding a token for the same audience is refused (403).
- **`ReadOnly: true`**: the proxied dashboard is read-only. Dashboard actions (trigger, delete, requeue) are protected
  with the dashboard host's antiforgery tokens, whose cookie the proxy never forwards, so they cannot work through the
  front door; actions stay available on a dashboard host signed into directly.
- **No `IAntiforgery` on the dashboard host**: the dashboard's live statistics are fetched by a periodic `POST`, which
  Hangfire checks against the antiforgery token whenever `IAntiforgery` is registered. A JWT API or worker host does
  not register it, and the poll works; an MVC or Blazor Server host does, and refuses the poll behind a proxy. Serve
  such a host's dashboard directly instead.
