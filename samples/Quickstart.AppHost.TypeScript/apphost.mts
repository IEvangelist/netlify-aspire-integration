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

const astro = await builder.addJavaScriptApp("astro", "../astro");
await astro
  .withHttpEndpoint({ targetPort: 4321, env: "PORT" })
  // On `aspire deploy`: install deps, run the `build` script, upload `dist` to Netlify.
  .publishAsNetlifySite({ authToken });

await builder.build().run();
