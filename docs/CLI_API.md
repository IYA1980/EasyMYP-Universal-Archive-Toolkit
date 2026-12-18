# CLI/API2.0.0

SPDX-License-Identifier: GPL-2.0-only.

probe|list|verify|extract INPUT [--json] [--mode strict|compatibility] [--output NEW_REPORT]. extract additionally requires --directory NEW_DIRECTORY; --plan previews without writes; repeat --entry ID for one/multiple resources, omit it for all supported regular-file entries. API: ArchiveEngine.Run(...,outputDirectory,selectedEntries,planOnly); adapters supply Decode, not output filenames.

Schema: schemas/response-2.0.0.schema.json. This is a deliberate major change from P2 schema1.0: probe can omit the full-file hash (source.sha256=null), capabilities adds extract, limits adds estimated max_memory_bytes, extraction provides per-entry mapping/status/hash/reason. The old schema is historical and is not used for new responses.

probe recognizes signatures, not full validity. list/verify hash the input before/after successful operations; extract additionally validates each committed output. Failures can leave source.unchanged=null if the final recheck was not performed; this does not claim mutation. observed compatibility is never treated as successful extraction.

Output names are fixed ASCII entry-index/ID-hash .bin names and are unique ignoring case; original ZIP names including traversal/UNC/ADS/device forms remain escaped JSON metadata only. No guessed MYP filenames. Directory/symlink entries are unsupported for materialization. File retention occurs only after checksum/length/write-readback/identity validation; files are exclusive and delete-pending during construction. The operation is per-file, not an all-or-nothing multi-file transaction. A later failure does not invalidate an earlier independently verified output; inspect every item and overall status.

stdout contains one machine/human response, stderr diagnostics. --output uses CreateNew for a new report, not archive mutation. No overwrite option. Exit0 observed/verified;2usage;3unknown;4unsupported;5invalid;6limit;7cancelled;8timeout;9I/O. Inspect status and warnings even when exit0. Newly created output directories may remain empty after failure. Never treat presence alone as success.

Limits: --max-input-bytes, --max-read-bytes, --max-entries, --max-tables, --max-entry-bytes, --max-total-bytes, --max-ratio, --timeout-ms and --max-memory-bytes. max_tables is only consumed by formats needing traversal; ZIP does not inherit MYP structures. Memory budget is estimated managed indexing, not a hard process heap cap. Cancellation/timeouts are cooperative in-process.

Optional tools/watchdog supervises a separate process with polling working-set and wall-time kill. It permits overshoot between polls, is not an OS memory quota or sandbox, and does not establish security for arbitrary plugin code. Trusted build-time registration remains the only adapter loading model.
