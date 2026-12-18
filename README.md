# EasyMYP Universal Archive Toolkit — v0.3.0-rc.3

**Private release-candidate preparation. Not published; release readiness is BLOCKED pending a standard build/test on an officially supported host.**

A format-neutral .NET10 headless library and CLI, starting with MYP research and a real classic ZIP adapter. New owned source/documents are GPL-2.0-only. Existing third-party rights are unchanged.

## Real scope

- probe, list, verify and extraction planning for the documented MYP v5 / classic ZIP subsets.
- Experimental live extraction on local Windows NTFS only: fixed flat safe names, explicit new output directory, entry-ID/name mapping, no overwrite, reparse checks and directory locks, exclusive delete-pending files, decode/checksum/read-back verification before retention.
- Generic adapter registration and metadata model; format rules live in adapters, not the universal core. No arbitrary DLL discovery.
- Per-operation input/read/count/output/ratio/time/estimated-memory budgets; optional independent watchdog. This is **not a complete sandbox**.
- Schema2.0.0 JSON and human-readable output. No GUI, REST server, PowerShell or specific AI platform required.

Not supported: all MYP families, arbitrary ZIP variants, encryption, ZIP64, ZIP data descriptors, archive replacement/rebuilding/new entries. SafeReplace/rebuilding/more formats remain planned.

## Build and run

~~~text
dotnet restore src/cli/Universal.Cli.csproj --locked-mode --configfile NuGet.Config
dotnet build src/cli/Universal.Cli.csproj -c Release --no-restore
dotnet src/cli/bin/Release/net10.0/Universal.Cli.dll list tests/fixtures/synthetic/generated/normal.zip --json
~~~

The observed Windows10Pro20H2 host cannot complete the normal compiler apphost launch (CET). A tested optional developer fallback is supplied; it changes no security setting:

~~~text
node tools/build-managed.mjs
dotnet artifacts/managed/Universal.Cli.dll extract tests/fixtures/synthetic/generated/normal.myp --plan --directory artifacts/new-output --json
dotnet artifacts/managed/Universal.Cli.dll extract tests/fixtures/synthetic/generated/normal.zip --directory artifacts/new-output --json
~~~

Omit --plan only when you intend to create output files. The directory must not exist and its parent must exist; output is flat entry-index/hash-derived .bin names. ZIP original names are metadata, never filesystem paths. MYP names are not guessed. Use repeated --entry ID to select entries. Do not interpret a partial directory or missing result record as successful extraction.

The Node build fallback defaults to the documented installed Windows SDK/reference pack and is a developer tool, not a runtime dependency of compiled product DLLs. Official Linux/macOS execution is NOT RUN; live extraction there is deliberately unavailable.

## Tests

~~~text
dotnet artifacts/managed/Universal.Tests.dll tests/fixtures/synthetic/generated
node tests/run-cli.mjs
npm ci --ignore-scripts --prefix tools/schema-validation
node tests/run-p3-cli.mjs
~~~

All public fixtures contain artificial payload/metadata only. Local evidence and unresolved gates are summarized in VALIDATION_STATUS.md; no users/downloads/community history are claimed. See README.zh-TW.md, docs/INSTALL.md, docs/CLI_API.md, docs/ADAPTER_DEVELOPER_GUIDE.md, FORMAT_SUPPORT_MATRIX.md, SECURITY.md, CONTRIBUTING.md and ROADMAP.md.

Standard private acceptance on an already provisioned supported host: install no components through this project; first run npm ci --ignore-scripts --prefix tools/schema-validation, then node tools/validate-standard.mjs. Read artifacts/standard-validation/REPORT.json and review host eligibility. See THIRD_PARTY_NOTICES for the original EasyMYP research authors; this is not an endorsement.
