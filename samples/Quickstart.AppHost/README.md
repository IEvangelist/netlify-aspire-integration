# Quickstart.AppHost (C#)

The smallest useful C# AppHost: one Astro site ([`samples/astro`](../astro))
deployed to Netlify.

```csharp
var authToken = builder.AddParameterFromConfiguration(
    "netlify-token", "NETLIFY_AUTH_TOKEN", secret: true);

builder.AddJavaScriptApp("astro", "../astro")
    .WithHttpEndpoint(targetPort: 4321, env: "PORT")
    .PublishAsNetlifySite(authToken: authToken);
```

The `authToken` is optional. Drop it and the pipeline uses `NETLIFY_AUTH_TOKEN`
or your existing `ntl login`.

## Run

```sh
aspire run --apphost samples/Quickstart.AppHost/Quickstart.AppHost.csproj
```

Starts the Astro dev server and the Aspire dashboard.

## Deploy

```sh
aspire deploy --apphost samples/Quickstart.AppHost/Quickstart.AppHost.csproj
```

The pipeline runs `npm ci` and `npm run build` in `samples/astro`, then uploads
`dist`. On the first deploy you're asked for your Netlify site ID (or set
`NETLIFY_SITE_ID`, or run `ntl link` in `samples/astro`). It's saved for next
time.

To store a token in user secrets instead of the environment:

```sh
aspire secret set NETLIFY_AUTH_TOKEN "<your-token>" --apphost samples/Quickstart.AppHost/Quickstart.AppHost.csproj
```