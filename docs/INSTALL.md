# Installation and quick use

SPDX-License-Identifier: GPL-2.0-only.

Source-only candidate, not an installer or a supported-platform certification. The SDK is pinned by global.json to10.0.400; target net10.0. Normal build commands are in README. No product NuGet packages are required; NuGet.Config has no remote package sources. Platform/runtime prerequisites must be satisfied independently; do not disable CET or change security settings to build.

On the observed host only, tools/build-managed.mjs invokes installed managed csc through dotnet with reference/runtime10.0.11. EASYMYP_DOTNET, EASYMYP_SDK and EASYMYP_REF may identify reviewed installed paths. Node24.22.3 was used for developer tools; compiled CLI/Core do not require Node or PowerShell.

For independent JSON validation, use npm ci --ignore-scripts --prefix tools/schema-validation. The lockfile pins Ajv8.20.0, fast-uri3.1.9 and their dependencies with registry integrity; licenses are in LICENSES/developer-dependencies. No install scripts are required.

Live extraction requires a local normal Windows NTFS output path with an existing parent and a new leaf directory. UNC, device namespace and reparse ancestors are refused. Other platforms may read supported formats but are not execution-certified here; live extraction returns unsupported. No game dictionary or proprietary resource is needed for the tests.

## P3.1 standard acceptance (prepared, not certified)

Use an already provisioned officially supported host; this project installs no system components. In a clean source directory run npm ci --ignore-scripts --prefix tools/schema-validation, then node tools/validate-standard.mjs. Require successful standard build/project-test commands, inspect skipped counts and verify OS eligibility separately. Artifacts/standard-validation/REPORT.json is private evidence, not a public source file. Current observed Windows10Pro20H2 CET startup remains blocked; Linux/macOS execution has not been obtained.
