# Quickstart.AppHost.TypeScript

The [C# quickstart](../Quickstart.AppHost/) as a TypeScript AppHost: one Astro
site ([`samples/astro`](../astro)) deployed to Netlify. The
`publishAsNetlifySite` binding is generated from the integration's C#
`[AspireExport]` attributes via the
[Aspire Type System](https://aspire.dev/extensibility/multi-language-integration-authoring/).

```ts
const astro = await builder.addJavaScriptApp("astro", "../astro");
await astro
  .withHttpEndpoint({ targetPort: 4321, env: "PORT" })
  .publishAsNetlifySite({ authToken });
```

Both `deployOptions` and `authToken` are optional, so `.publishAsNetlifySite()`
works too. To set options:
`.publishAsNetlifySite({ deployOptions: { site: "<site-id>", prod: true }, authToken })`.

## Setup

Generate the bindings once after cloning (they live in `.aspire/modules/`,
which is gitignored):

```sh
cd samples/Quickstart.AppHost.TypeScript
aspire restore
```

[`aspire.config.json`](aspire.config.json) references `Aspire.Hosting.JavaScript`
17.0.2 and the integration's local project, so changes under `src/` show up
after the next `aspire restore`. In your own AppHost, use the NuGet version
instead:

```json
{
  "appHost": { "path": "./apphost.mts", "language": "typescript/nodejs" },
  "packages": {
    "Aspire.Hosting.JavaScript": "17.0.2",
    "IEvangelist.Aspire.Hosting.Netlify": "<version>"
  }
}
```

## Run

```sh
aspire run --apphost samples/Quickstart.AppHost.TypeScript/apphost.mts
```

## Deploy

```sh
aspire deploy --apphost samples/Quickstart.AppHost.TypeScript/apphost.mts
```

Same pipeline as C#: install, `npm run build`, upload `dist`. Auth and site
resolution are identical; see the
[Authentication guide](https://ievangelist.github.io/netlify-aspire-integration/guides/auth/).