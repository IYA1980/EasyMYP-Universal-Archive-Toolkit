# Security and scope

SPDX-License-Identifier: GPL-2.0-only.

This is a private, experimental release candidate, not a security-certified product. No public reporting endpoint/repository is established; contact the maintainer through the channel in which the candidate was provided, without attaching proprietary archives or secrets publicly.

Only read-only archive operations are supported. Live extraction is local Windows NTFS only, into a new directory, flat generated names, with ancestor reparse checks/directory locks, exclusive create-new handles and delete-pending construction. Missing success records are not proof of complete files. No archive replace/rebuild/overwrite command exists.

Limits and the optional watchdog do not form a complete sandbox. Memory accounting is estimated; watchdog polls may overshoot; hard OS Job/cgroup quotas are not implemented. Adapters are trusted code. Other filesystems/platforms remain gated. Standard build on an official supported host is still a release blocker.

Private regression found1,179 structurally complete DEFLATE bodies without the required Adler trailer; CRC match does not make them valid zlib. Strict and Compatibility refuse them. Some variants remain unsupported. Historical legacy backup/rollback/extraction problems remain tracked privately; isolating legacy code does not fix it.

Please provide minimal synthetic reproduction, tool/schema/runtime version, command and diagnostics. Do not include original game data, account identifiers, tokens or full private metadata in a public report.
