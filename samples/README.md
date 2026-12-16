# Samples

Runnable AppHosts for [`IEvangelist.Aspire.Hosting.Netlify`](../src/IEvangelist.Aspire.Hosting.Netlify).

| Sample | What it shows |
| --- | --- |
| [`Quickstart.AppHost`](Quickstart.AppHost/) | One Astro site from a C# AppHost with `PublishAsNetlifySite(authToken: authToken)`. Start here. |
| [`Quickstart.AppHost.TypeScript`](Quickstart.AppHost.TypeScript/) | The same deploy from a TypeScript AppHost (`apphost.mts`). |
| [`Quickstart.AppHost.Go`](Quickstart.AppHost.Go/) | The same deploy from a Go AppHost (`apphost.go`, preview in Aspire 17). |
| [`AllFrameworks.AppHost`](AllFrameworks.AppHost/) | Angular, Astro, Next.js, React, Svelte, and Vue in one AppHost, each with its own site ID. |

## Frontend apps

The AppHosts above point at these apps:

- [`angular/`](angular/): Angular CLI, output in `dist/angular/browser`
- [`astro/`](astro/): Astro static site, output in `dist`
- [`next/`](next/): Next.js with `output: 'export'`, output in `out`
- [`react/`](react/): Vite + React + TypeScript, output in `dist`
- [`svelte/`](svelte/): Vite + Svelte + TypeScript, output in `dist`
- [`vue/`](vue/): Vite + Vue 3, output in `dist`

You don't need to build them first; `aspire deploy` installs and builds each one.

## Run a sample

From the repo root:

```sh
aspire run --apphost samples/Quickstart.AppHost/Quickstart.AppHost.csproj
aspire run --apphost samples/Quickstart.AppHost.TypeScript/apphost.mts
aspire run --apphost samples/Quickstart.AppHost.Go/apphost.go
aspire run --apphost samples/AllFrameworks.AppHost/AllFrameworks.AppHost.csproj
```

Swap `run` for `deploy` to ship to Netlify. The repo's
[`aspire.config.json`](../aspire.config.json) points at `AllFrameworks.AppHost`,
so a bare `aspire run` from the root starts the full demo.