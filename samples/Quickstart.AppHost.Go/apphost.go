// Copyright (c) David Pine. All rights reserved.
// Licensed under the MIT License.

// Multi-language quickstart: deploy a single Astro site to Netlify from a
// Go AppHost using the [AspireExport]-generated surface from
// IEvangelist.Aspire.Hosting.Netlify.
//
// Run with:
//     aspire run --apphost samples/Quickstart.AppHost.Go/apphost.go
//
// Deploy with:
//     aspire deploy --apphost samples/Quickstart.AppHost.Go/apphost.go
package main

import (
	"log"

	"apphost/modules/aspire"
)

func main() {
	builder, err := aspire.CreateBuilder()
	if err != nil {
		log.Fatal(aspire.FormatError(err))
	}

	authToken := builder.AddParameterFromConfiguration(
		"netlify-token", "NETLIFY_AUTH_TOKEN",
		aspire.AddParameterFromConfigurationSecret(true))

	builder.AddJavaScriptApp("astro", "../astro").
		WithHttpEndpoint(aspire.HttpEndpointTargetPort(4321), aspire.HttpEndpointEnv("PORT")).
		// On `aspire deploy`: install deps, run the `build` script, upload `dist` to Netlify.
		PublishAsNetlifySite(aspire.PublishAsNetlifySiteAuthToken(authToken))

	application, err := builder.Build()
	if err != nil {
		log.Fatal(aspire.FormatError(err))
	}
	if err := application.Run(); err != nil {
		log.Fatal(aspire.FormatError(err))
	}
}
