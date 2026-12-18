# Architecture — v0.3.0-rc.1

SPDX-License-Identifier: GPL-2.0-only.

Universal.Core owns bounded read access, registry/selection, generic entry/diagnostic/budget models and output safety. It has no MYP/ZIP signatures, header sizes or format checksum semantics. Format adapters own parsing/Decode; Catalog owns reviewed build-time registration; CLI renders generic operations.

The Windows NTFS output backend is policy, not a format adapter. It never uses archive names as paths. Current implementation creates exclusive fixed-name files under locked non-reparse directories, keeps them delete-pending until applicable validation and read-back/identity checks pass, and clears the disposition only for verified outputs. No rename/unlock race is used. Other OS output backends are gated until equivalent evidence exists.

Core does not load arbitrary DLLs or execute archive scripts. Adapters are trusted in-process code; estimated managed memory and cooperative deadlines are not a sandbox. An optional separate watchdog has actual wall/working-set kill tests but no OS hard memory quota.

JSON major version2.0 documents extraction and nullable probe hashes. New format additions require adapter+Catalog changes, not format-specific changes in Core/CLI. Schema/API changes require explicit versioning and compatibility tests.
