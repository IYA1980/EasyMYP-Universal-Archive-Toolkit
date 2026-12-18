# Roadmap

SPDX-License-Identifier: GPL-2.0-only.

- Current v0.3.0-rc.3: two real adapters, versioned read/verify/plan interface, local NTFS experimental extraction, operation budgets, watchdog and independent schema validation. Source-only private candidate; no public release.
- Release gate: standard build/tests on at least one officially supported platform, clean staging revalidation and Human review. Prepared CI is not execution evidence. Linux/macOS live extraction stays disabled until equivalent safe output handling is implemented/tested.
- Next hardening: independent deflate corpus/fuzz scale, process isolation/OS quotas, extraction crash/race stress, broader explicit ZIP/MYP profiles, and performance/memory testing at OLG scale.
- Later authorized phase: safe extraction on more platforms, SafeReplace with verified backups and comprehensive rollback/non-target integrity, recompression, packet rebuilding/table growth/new entries, unknown-format research and more format adapters.

Read-only-first did not cancel write/rebuild goals. No timeline, users, downloads or contributor history is fabricated. No public repository or push is part of this preparation.

## Long-term goals (NOT IMPLEMENTED)

- SafeReplace: verified backups, safe replacement and rollback.
- More format adapters and unknown-format research tools.
- read: direct selected-entry access; stream: bounded resource streams.
- VFS: virtual filesystem and archive mounting.
- Cross-platform secure extraction backends.
- Archive rebuilding.
- OS-level isolation and hard resource quotas (Job Object/cgroup).

These goals are not current capabilities and do not authorize P4 work.
