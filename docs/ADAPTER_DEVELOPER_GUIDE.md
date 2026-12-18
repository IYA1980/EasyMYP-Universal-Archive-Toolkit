# Adapter Developer Guide — contract1.0 with optional Decode extension

SPDX-License-Identifier: GPL-2.0-only.

1. Create adapters/your-format/Your.Adapter.csproj targeting the shared net10.0 configuration. Reference Universal.Core; generic checksum/deflate helpers are optional, never mandatory format semantics. Put SPDX/provenance/license information on your own implementation; do not transplant unresolved third-party fragments.
2. Implement IFormatAdapter.Id, Capabilities, Probe and Read. Id must be unique. Probe uses bounded SafeInput and returns a ranking/reason; it must not claim full validity or write authority.
3. Read returns format-neutral Entry objects (Id, optional Name, stored/decoded size, metadata). Put format-specific offsets, checksums and unknown data in metadata. Do not add mandatory fields to the universal model merely for one format.
4. Declare exact capabilities/scope/unsupported variants. For extraction, set Extract=true only when Decode is implemented. The default Decode throws unsupported, so older read-only adapters remain usable.
5. Decode(input,entry,mode,destination) reads format-specific payload and returns verified only after applicable structural/size/checksum validation. Bound actual output as well as declarations; never choose paths, create symlinks or mutate archives. Destination is owned by the core. An observed compatibility result cannot be materialized as success.
6. Use SafeInput.DeclareSize, ReserveMemory, At/View and cancellation checks. Respect operation budgets; no hidden unbounded buffering or independent unrestricted FileStream accesses. Adapters are trusted in-process code, not sandboxed plugins.
7. Reference/register the adapter in adapters/catalog project and BuiltInCatalog.Create. Core and CLI need no format-specific changes. No directory scanning/LoadFrom. Add format-specific synthetic normal/invalid/unsupported/limits/checksum and extraction cases, plus shared CLI/schema tests.
8. Build with the standard project flow on a supported host; on the documented local host only the managed compiler fallback has actual execution evidence. The MYP/ZIP implementations and tests are real examples; no empty third-format example is counted as support.

New operations/mandatory output fields require versioned contract/schema review. Use the same CLI commands and errors; do not introduce game/GUI/private-platform dependencies. For non-Windows output backends, preserve equivalent race-free directory-relative/no-follow/create-new/delete-on-failure guarantees and obtain platform evidence before enabling live extraction.
