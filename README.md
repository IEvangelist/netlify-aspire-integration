# 🚀 Aspire.Hosting.Netlify

> Published to NuGet as **`IEvangelist.Aspire.Hosting.Netlify`** — the `Aspire.*` prefix is reserved by Microsoft, so this community integration ships under the `IEvangelist.*` prefix.

[![NuGet](https://img.shields.io/nuget/v/IEvangelist.Aspire.Hosting.Netlify.svg?logo=nuget&label=NuGet)](https://www.nuget.org/packages/IEvangelist.Aspire.Hosting.Netlify)
[![PR Validation](https://github.com/IEvangelist/netlify-aspire-integration/actions/workflows/pr-validation.yml/badge.svg)](https://github.com/IEvangelist/netlify-aspire-integration/actions/workflows/pr-validation.yml)
[![Publish NuGet Package](https://github.com/IEvangelist/netlify-aspire-integration/actions/workflows/publish-nuget.yml/badge.svg)](https://github.com/IEvangelist/netlify-aspire-integration/actions/workflows/publish-nuget.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

> **Deploy any JavaScript frontend to Netlify with one line in your Aspire AppHost.**
>
> An [Aspire](https://aspire.dev) integration that turns `aspire deploy` into a
> Netlify deploy for Angular, Astro, Next.js, React, Svelte, Vue, or anything
> else `AddJavaScriptApp` / `AddViteApp` can run. Works from C#, TypeScript, and
> Go AppHosts.

📚 **[Read the docs →](https://ievangelist.github.io/netlify-aspire-integration/)**

![Terminal window showing a successful Netlify deployment process with green checkmarks indicating completed build steps and deploy confirmation messages](assets/deploy.png)

## Quickstart

Requires the Aspire CLI 17 and Node.js 20+, plus the .NET 10 SDK for C#
AppHosts or Go 1.26+ for Go AppHosts.

Add the package by hand. `aspire add` can't find it yet
(the CLI only finds `Aspire*` package IDs):

**C#**

```sh
aspire add javascript
dotnet add package IEvangelist.Aspire.Hosting.Netlify
```

In a single-file `apphost.cs`, use `#:package IEvangelist.Aspire.Hosting.Netlify@<version>` instead.

**TypeScript**

Add both packages to `aspire.config.json`, then run `aspire restore` to
regenerate `.aspire/modules/`:

```json
"packages": {
  "Aspire.Hosting.JavaScript": "17.0.2",
  "IEvangelist.Aspire.Hosting.Netlify": "<version>"
}
```

**Go**

Same as TypeScript: add those two entries to `aspire.config.json` and run
`aspire restore`. The Go bindings land in `.aspire/modules/` and are imported
as `apphost/modules/aspire`.

Use the latest version from the NuGet badge above. Then, in C# (the
[Quickstart](https://ievangelist.github.io/netlify-aspire-integration/guides/quickstart/)
has the TypeScript and Go versions):

```csharp
var builder = DistributedApplication.CreateBuilder(args);

builder.AddViteApp("web", "../web")
    .PublishAsNetlifySite();

builder.Build().Run();
```

```sh
aspire run     # dev server + dashboard
aspire deploy  # build and ship to Netlify
```

On `aspire deploy` the pipeline installs the Netlify CLI if it's missing,
resolves your token (`authToken` parameter > `NETLIFY_AUTH_TOKEN` > existing
`ntl login`), installs dependencies with the app's package manager, runs its
`build` script, and uploads the output. You get the live URL at the end.

Need options? Pass a `NetlifyDeployOptions`:

```csharp
builder.AddJavaScriptApp("angular", "../angular", "start")
    .PublishAsNetlifySite(new NetlifyDeployOptions
    {
        Dir = "dist/angular/browser",   // only when it isn't the app's default
        Site = "<your-site-id>",
        Prod = true,
    }, authToken);
```

Upgrading from 13.x? Delete `AddNetlifyDeployPipeline()` and
`WithNpmRunCommand("build")`; see the
[17.0 upgrade notes](https://ievangelist.github.io/netlify-aspire-integration/release-notes/17-0-upgrade/).

## Features

- One command. Each site gets `netlify-build-<app>` and `netlify-deploy-<app>`
  steps in Aspire's pipeline; `aspire do netlify-deploy-<app>` ships just one.
- Uses what your app already declares: npm, pnpm, yarn, or bun, its install
  command, build script, and output folder.
- TypeScript and Go AppHosts get a generated `publishAsNetlifySite(...)` via the
  [Aspire Type System](https://aspire.dev/extensibility/multi-language-integration-authoring/).
- Tokens flow through Aspire parameters; site IDs and tokens are redacted from logs.
- Site IDs are remembered between deploys, and failures tell you what to fix.
- Six framework demos under [`samples/`](samples/), published to NuGet.org via
  OIDC Trusted Publishing.

## Documentation

| | |
| --- | --- |
| 🚀 [Quickstart](https://ievangelist.github.io/netlify-aspire-integration/guides/quickstart/) | First deploy from C#, TypeScript, or Go. |
| 🛠️ [Configuration](https://ievangelist.github.io/netlify-aspire-integration/guides/configuration/) | Every option, site ID and token resolution. |
| 🔁 [Deploy pipeline](https://ievangelist.github.io/netlify-aspire-integration/guides/pipeline/) | The step graph and adding your own steps. |
| 🔐 [Authentication](https://ievangelist.github.io/netlify-aspire-integration/guides/auth/) | Tokens, secrets, and `ntl login`. |
| 🤖 [CI/CD](https://ievangelist.github.io/netlify-aspire-integration/guides/ci-cd/) | Deploying from GitHub Actions. |
| 🩺 [Troubleshooting](https://ievangelist.github.io/netlify-aspire-integration/guides/troubleshooting/) | What each error message means. |
| 📚 [API reference](https://ievangelist.github.io/netlify-aspire-integration/api/) | Generated from XML doc comments. |

## Samples

```sh
# Single Astro site, one per AppHost language
aspire run --apphost samples/Quickstart.AppHost/Quickstart.AppHost.csproj
aspire run --apphost samples/Quickstart.AppHost.TypeScript/apphost.mts
aspire run --apphost samples/Quickstart.AppHost.Go/apphost.go

# Six frameworks in one AppHost
aspire run --apphost samples/AllFrameworks.AppHost/AllFrameworks.AppHost.csproj
```

See [`samples/README.md`](samples/README.md) for what each one shows.
## Contributing

Issues and PRs welcome on [GitHub](https://github.com/IEvangelist/netlify-aspire-integration).
The codebase is straightforward: the integration lives in
[`src/IEvangelist.Aspire.Hosting.Netlify/`](src/IEvangelist.Aspire.Hosting.Netlify/), tests in
[`src/IEvangelist.Aspire.Hosting.Netlify.Tests/`](src/IEvangelist.Aspire.Hosting.Netlify.Tests/), samples
in [`samples/`](samples/), and docs in [`docs/`](docs/).

```sh
dotnet build      # build everything
dotnet test       # run the test suite
aspire run        # launch the AllFrameworks demo
```

## License

[MIT](LICENSE)
