# Quickstart.AppHost.Go

The [C# quickstart](../Quickstart.AppHost/) as a Go AppHost: one Astro site
([`samples/astro`](../astro)) deployed to Netlify. Go AppHosts are new in
Aspire 17 and still in preview. The Go bindings are generated from the same
`[AspireExport]` attributes as the TypeScript ones.

```go
authToken := builder.AddParameterFromConfiguration(
	"netlify-token", "NETLIFY_AUTH_TOKEN",
	aspire.AddParameterFromConfigurationSecret(true))

builder.AddJavaScriptApp("astro", "../astro").
	WithHttpEndpoint(aspire.HttpEndpointTargetPort(4321), aspire.HttpEndpointEnv("PORT")).
	PublishAsNetlifySite(aspire.PublishAsNetlifySiteAuthToken(authToken))
```

Every option is optional, so `PublishAsNetlifySite()` works too. To set
options:

```go
PublishAsNetlifySite(
	aspire.PublishAsNetlifySiteDeployOptions(&aspire.NetlifyDeployOptions{
		Site: aspire.StringPtr("<site-id>"),
		Prod: true,
	}),
	aspire.PublishAsNetlifySiteAuthToken(authToken))
```

## Setup

You need Go 1.26+ on top of the usual .NET 10 SDK, Aspire CLI 17, and Node.js.
Generate the bindings once after cloning (they live in `.aspire/modules/`,
which is gitignored):

```sh
cd samples/Quickstart.AppHost.Go
aspire restore
```

[`go.mod`](go.mod) points the `apphost/modules/aspire` import at the generated
code:

```txt
replace apphost/modules/aspire => ./.aspire/modules
```

[`aspire.config.json`](aspire.config.json) references `Aspire.Hosting.JavaScript`
17.0.2 and the integration's local project. In your own AppHost, use the NuGet
version instead:

```json
{
  "appHost": { "path": "apphost.go", "language": "go" },
  "packages": {
    "Aspire.Hosting.JavaScript": "17.0.2",
    "IEvangelist.Aspire.Hosting.Netlify": "<version>"
  }
}
```

## Run

```sh
aspire run --apphost samples/Quickstart.AppHost.Go/apphost.go
```

## Deploy

```sh
aspire deploy --apphost samples/Quickstart.AppHost.Go/apphost.go
```

Same pipeline as C#: install, `npm run build`, upload `dist`. Auth and site
resolution are identical; see the
[Authentication guide](https://ievangelist.github.io/netlify-aspire-integration/guides/auth/).