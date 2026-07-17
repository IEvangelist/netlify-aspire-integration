// Copyright (c) David Pine. All rights reserved.
// Licensed under the MIT License.

// Multi-language quickstart: deploy a single Astro site to Netlify from a
// TypeScript AppHost using the [AspireExport]-generated `publishAsNetlifySite`
// surface from `Aspire.Hosting.Netlify`.
//
// Prereq: run `aspire restore` once to generate `.aspire/modules/` from
// `aspire.config.json`. The integration's exports surface in
// `.aspire/modules/aspire.mjs`.
//
// Run with:
//     aspire run --apphost samples/Quickstart.AppHost.TypeScript/apphost.mts
//
// Deploy with:
//     aspire deploy --apphost samples/Quickstart.AppHost.TypeScript/apphost.mts

import { createBuilder } from "./.aspire/modules/aspire.mjs";

const builder = await createBuilder();

const authToken = await builder.addParameterFromConfiguration(
  "netlify-token",
  "NETLIFY_AUTH_TOKEN",
  { secret: true },
);

await builder.pipeline().addNetlifyDeployPipeline();

const astro = await builder.addJavaScriptApp("astro", "../astro");
await astro
  .withHttpEndpoint({ targetPort: 4321, env: "PORT" })
  // Build the site before deploying so the `dist` folder exists.
  // The deploy pipeline's "Run npm commands" step runs this during `aspire deploy`.
  .withNpmRunCommand("build")
  .publishAsNetlifySite({ dir: "dist", noBuild: true }, { authToken });

await builder.build().run();
