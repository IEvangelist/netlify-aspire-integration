// Copyright (c) David Pine. All rights reserved.
// Licensed under the MIT License.

var builder = DistributedApplication.CreateBuilder(args);

var authToken = builder.AddParameterFromConfiguration(
   "netlify-token", "NETLIFY_AUTH_TOKEN", secret: true);

// Astro app - Static Site Generator
builder.AddJavaScriptApp("astro", "../astro")
    .WithHttpEndpoint(targetPort: 4321, env: "PORT")
    .PublishAsNetlifySite(
        new NetlifyDeployOptions { Site = "eace4cd9-35ba-4076-9129-5b54418b7512" },
        authToken);

// React app - Vite + TypeScript
builder.AddJavaScriptApp("react", "../react")
    .WithHttpEndpoint(targetPort: 5173, env: "PORT")
    .PublishAsNetlifySite(
        new NetlifyDeployOptions { Site = "e936ef36-d1fa-46b2-98d5-8e61b4459330" },
        authToken);

// Vue app - Vite
builder.AddJavaScriptApp("vue", "../vue")
    .WithHttpEndpoint(targetPort: 5174, env: "PORT")
    .PublishAsNetlifySite(
        new NetlifyDeployOptions { Site = "a8f5b603-a496-499a-b575-f8786f9456a5" },
        authToken);

// Angular app - Angular CLI (non-default output directory)
builder.AddJavaScriptApp("angular", "../angular", "start")
    .WithHttpEndpoint(targetPort: 4200, env: "PORT")
    .PublishAsNetlifySite(
        new NetlifyDeployOptions
        {
            Dir = "dist/angular/browser",
            Site = "73d17585-2fe2-4bda-84d8-ad503cec7cab"
        },
        authToken);

// Svelte app - Vite + TypeScript
builder.AddJavaScriptApp("svelte", "../svelte")
    .WithHttpEndpoint(targetPort: 5175, env: "PORT")
    .PublishAsNetlifySite(
        new NetlifyDeployOptions { Site = "de97e199-3b64-4824-b838-81ee33e13976" },
        authToken);

// Next.js app - Static Export (requires next.config.ts with output: 'export')
builder.AddJavaScriptApp("next", "../next")
    .WithHttpEndpoint(targetPort: 3000, env: "PORT")
    .PublishAsNetlifySite(
        new NetlifyDeployOptions
        {
            Dir = "out",
            Site = "79a9e3b6-337e-4008-88c4-883bc53c90bc"
        },
        authToken);

builder.Build().Run();
