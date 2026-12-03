namespace PickleballTournaments.Api.Endpoints;

/// <summary>
/// A small page at "/" so visiting the domain shows what this API is and where to go,
/// instead of an empty 404.
/// </summary>
public static class LandingPage
{
    public const string Html = """
        <!DOCTYPE html>
        <html lang="en">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <title>Pickleball Tournaments API</title>
          <style>
            :root { color-scheme: light dark; }
            body { font-family: system-ui, -apple-system, Segoe UI, sans-serif; max-width: 44rem; margin: 3rem auto; padding: 0 1.25rem; line-height: 1.55; }
            h1 { margin-bottom: .25rem; }
            p.lead { margin-top: 0; opacity: .8; }
            code { font-family: ui-monospace, SFMono-Regular, Menlo, monospace; font-size: .92em; }
            ul { padding-left: 1.2rem; }
            li { margin: .35rem 0; }
          </style>
        </head>
        <body>
          <h1>Pickleball Tournaments API</h1>
          <p class="lead">Read-only data on U.S. pickleball tournaments, gathered from several listing sites and de-duplicated.</p>

          <h2>Start here</h2>
          <ul>
            <li><a href="/scalar/v1">Interactive API reference</a></li>
            <li><a href="/openapi/v1.json">OpenAPI schema</a> (<code>/openapi/v1.json</code>)</li>
            <li><a href="/api/cities">Metro areas covered</a> (<code>GET /api/cities</code>)</li>
            <li><a href="/api/tournaments?city=Houston&amp;window=1m">Example: Houston, next month</a> (<code>GET /api/tournaments?city=Houston&amp;window=1m</code>)</li>
            <li><a href="/health">Health check</a> (<code>GET /health</code>)</li>
          </ul>

          <h2>Tournament filters</h2>
          <p><code>city</code> (a metro name from <code>/api/cities</code>), <code>radius</code> (miles, default 100), <code>state</code>, <code>from</code> / <code>to</code> (YYYY-MM-DD) or <code>window</code> (<code>1m</code> or <code>3m</code>), <code>source</code>, <code>includeCanceled</code>, <code>page</code>, <code>pageSize</code> (up to 100).</p>
        </body>
        </html>
        """;
}
