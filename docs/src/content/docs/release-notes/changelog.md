---
title: Changelog
description: Release history for Aspire.Hosting.Netlify, with links to the detailed upgrade notes.
---

Every release is published as a
[GitHub Release](https://github.com/IEvangelist/netlify-aspire-integration/releases).
Versions come from git tags via [MinVer](/netlify-aspire-integration/guides/versioning/)
and follow the Aspire version they target.

## 17.0

Built on Aspire 17.0.2. `PublishAsNetlifySite()` alone is enough: the pipeline
builds the app with its own package manager, infers the output folder, and
registers per-site `netlify-build-<app>` / `netlify-deploy-<app>` steps.
`AddNetlifyDeployPipeline()` is obsolete. Go AppHosts are supported (preview).
A failed deploy now fails the pipeline, and `CreateSite` only creates the site
once.

[17.0 upgrade notes](/netlify-aspire-integration/release-notes/17-0-upgrade/)

## 13.4

Built on Aspire 13.4.0. Integration analyzers enabled, XML docs flow into the
generated TypeScript SDK, and the TypeScript sample moved to the `apphost.mts`
layout.

[13.4 upgrade notes](/netlify-aspire-integration/release-notes/13-4-upgrade/)

## 13.2

Built on Aspire 13.2.4. First release with TypeScript AppHost support, the
`PublishAsNetlifySite("dist")` shorthand, and OIDC publishing to NuGet.org.

[13.2 upgrade notes](/netlify-aspire-integration/release-notes/13-2-upgrade/)