# AllFrameworks.AppHost

One AppHost that runs and deploys six frontends side by side: Angular, Astro,
Next.js, React, Svelte, and Vue. Each `PublishAsNetlifySite(...)` call sets an
explicit `Site` ID, and only Angular and Next.js set `Dir` because their output
isn't the default `dist`.

```csharp
builder.AddJavaScriptApp("angular", "../angular", "start")
    .WithHttpEndpoint(targetPort: 4200, env: "PORT")
    .PublishAsNetlifySite(
        new NetlifyDeployOptions
        {
            Dir = "dist/angular/browser",
            Site = "<site-id>"
        },
        authToken);
```

The site IDs in [`AppHost.cs`](AppHost.cs) belong to the repo's own Netlify
account. Replace them with yours (or remove `Site` and you'll be prompted)
before deploying.

## Run

```sh
aspire run --apphost samples/AllFrameworks.AppHost/AllFrameworks.AppHost.csproj
```

Starts all six dev servers and the Aspire dashboard.

## Deploy

```sh
# All six
aspire deploy --apphost samples/AllFrameworks.AppHost/AllFrameworks.AppHost.csproj

# Just one
aspire do netlify-deploy-react --apphost samples/AllFrameworks.AppHost/AllFrameworks.AppHost.csproj
```

The six builds run in parallel, then each site is uploaded. The end-of-run
summary lists every live URL.

Auth: the `netlify-token` parameter wins, then `NETLIFY_AUTH_TOKEN`, then an
existing `ntl login`. If both the parameter and the env var are set to
different values, you get a warning and the parameter is used.

The [`aspire-deploy.yml`](../../.github/workflows/aspire-deploy.yml) workflow
deploys this AppHost from GitHub Actions.