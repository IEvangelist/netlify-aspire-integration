# API Reference

The complete public surface of `Aspire.Hosting.Netlify`, generated from the
project's XML doc comments.

> Looking for guides, quickstarts, or framework walkthroughs? Head back to the
> <a href="../">main docs site</a>.

## At a glance

| Type | Kind | Description |
| --- | --- | --- |
| [`JavaScriptHostingExtensions`](xref:Aspire.Hosting.JavaScriptHostingExtensions) | Static class | `PublishAsNetlifySite` (registers the Netlify pipeline steps), plus `WithNpmCommand` / `WithNpmRunCommand` for extra commands before the build. |
| [`NetlifyDistributedApplicationPipelineExtensions`](xref:Aspire.Hosting.NetlifyDistributedApplicationPipelineExtensions) | Static class | Obsolete `AddNetlifyDeployPipeline()`. It does nothing; `PublishAsNetlifySite` registers the steps. |
| [`NetlifyDeployOptions`](xref:Aspire.Hosting.NetlifyDeployOptions) | Class | Optional settings for a deploy: `Site`, `Dir`, `Prod`, `CreateSite`, `NoBuild`, `Message`, and more. |
| [`NetlifyDeploymentResource`](xref:Aspire.Hosting.ApplicationModel.NetlifyDeploymentResource) | Class | The Aspire resource that represents a Netlify deploy in the application model. |
| [`NetlifyDeploymentAnnotation`](xref:Aspire.Hosting.NetlifyDeploymentAnnotation) | Class | Annotation linking a `JavaScriptAppResource` to its `NetlifyDeploymentResource`. |
| [`NpmCommandResource`](xref:Aspire.Hosting.ApplicationModel.NpmCommandResource) | Class | Resource that wraps an `npm`/`npm run` invocation associated with a JavaScript app. |
| [`NpmCommandAnnotation`](xref:Aspire.Hosting.ApplicationModel.NpmCommandAnnotation) | Class | Annotation linking a `JavaScriptAppResource` to its `NpmCommandResource`. |
| [`NetlifySite`](xref:Aspire.Hosting.NetlifySite) | Record | Snapshot of a Netlify site as returned by the Netlify CLI. |
| [`NetlifySiteCapabilities`](xref:Aspire.Hosting.NetlifySiteCapabilities) | Record | Per-account capability flags returned alongside `NetlifySite`. |

## Most-used methods

```csharp
// Build with the app's build script and deploy its output. Nothing else needed.
builder.AddViteApp("web", "../web")
       .PublishAsNetlifySite();

// With options and an auth token parameter.
builder.AddJavaScriptApp("angular", "../angular", "start")
       .PublishAsNetlifySite(
           new NetlifyDeployOptions
           {
               Dir = "dist/angular/browser",
               Site = "<site-id>",
               Prod = true,
           },
           authToken);

// Shorthand when you only need to set the output folder.
builder.AddJavaScriptApp("next", "../next")
       .PublishAsNetlifySite("out");
```

## TypeScript and Go bindings

The `[AspireExport]` / `[AspireDto]` attributes generate matching bindings
under `.aspire/modules/` for TypeScript and Go AppHosts:

| C# | TypeScript | Go |
| --- | --- | --- |
| `PublishAsNetlifySite(deployOptions?, authToken?)` | `publishAsNetlifySite({ deployOptions?, authToken? })` | `PublishAsNetlifySite(aspire.PublishAsNetlifySiteDeployOptions(...), aspire.PublishAsNetlifySiteAuthToken(...))` |
| `PublishAsNetlifySite(string dir, ...)` | C# only | C# only |
| `WithNpmCommand(...)` | `withNpmCommand(...)` | `WithNpmCommand(...)` |
| `WithNpmRunCommand(...)` | `withNpmRunCommand(...)` | `WithNpmRunCommand(...)` |

See the <a href="../guides/multi-language/">Multi-language guide</a> for details.
## Browse the namespace

Use the navigation on the left to browse every type, member, and overload, or
jump straight to:

- [`Aspire.Hosting`](xref:Aspire.Hosting) — extension methods, options, and core types.
- [`Aspire.Hosting.ApplicationModel`](xref:Aspire.Hosting.ApplicationModel) —
  resources and annotations attached by the integration.
