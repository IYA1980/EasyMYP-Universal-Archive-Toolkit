# CHANGELOG

## 2026-12-18 — P1 preparation (not a product release)

- 建立隔離工作區與使用者要求的目錄結構，未建立本地或遠端 Git Repository。
- 固定 EasyMYP 上游 commit，將原始文字材料與本機修改分開保存；原來源不變。
- 產生逐檔來源、授權、完整性、default-deny 發布清單與排除清單。
- 以額外文件勘誤格式定義；舊文件原樣保留，未覆寫其歷史狀態或失敗紀錄。
- 保留 P0 全部 14 個安全問題及長期 SafeReplace/抽取/重建/跨格式目標。
- 執行唯讀主機診斷；直接 PowerShell 5.1 成功，既有命令工具 CET 啟動錯誤仍可重現。
- 無產品建置、模組功能測試或新格式相容性驗收；沒有新增任何 PASS 宣稱。

## 2026-12-18 — P2 implementation (private, not a public release)

- Format-neutral core/contract, bounded read access, MYP/ZIP adapters and external Catalog composition.
- Versioned human/JSON CLI and schema1.0.0, no archive writes.
- Synthetic generator/corpus;65 functional/security+18CLI/schema tests passed locally.
- Normal SDK compilation CET-blocked; offline restore and managed-compiler build executed successfully; diagnostics and initial failures preserved.
- New owned code/docs GPL-2.0-only per Human decision; legacy/third-party unknowns remain isolated.
- Historical1,179-stream corpus and Linux/macOS not tested.

## 2026-12-18 — v0.3.0-rc.1 private preparation

- Unified extraction plans/selections, local NTFS protected create-new/delete-pending materialization and mapping; no archive mutation.
- Per-operation budgets, estimated memory accounting, independent worker watchdog, DEFLATE structure/end/consumption inspection.
- Private historical regression:9551method1,8372complete,1179missingAdler rejected in both modes; no payload retained.
- Schema2.0.0 major change for nullable probe hash/extraction/capabilities/budgets; independent pinned patched validator.
- P2baseline83reproduced; final local suite126PASS/0FAIL incl watchdog/crash cleanup.
- Normal SDK/compiler official-platform gate BLOCKED; CI prepared only; no public release.

## 0.3.0-rc.2 — 2026-12-18 (private P3.1)

Fixed failed-item reporting for access-denied extraction errors; added 8 functional failure/locking/cancellation cases and explicit SKIPPED accounting. Prepared portable standard SDK acceptance runner; SDK CET gate remains open. Local final total139PASS/0FAIL includes sampled128MiB and actual private-directory ACL evidence. Retained historical failures, original source and rc.1 baseline. No public release, SafeReplace or archive writes.

Also fixed watchdog fast-exit Process.WorkingSet64/kill races; one 40-iteration regression case added. Historical intermittent failures retained.

## 0.3.0-rc.3 — 2026-12-18 (private P3.2 preparation)

Manual, single standard hosted runner per dispatch; Windows first. Fixed SDK/Node/Action commits, read-only workflow permissions, 20-minute timeout, necessary reports retained seven days, no automatic push/PR/schedule runs or package cache. Added explicit CI environment evidence. No new parser/write features. Runner results remain NOT_RUN until actual execution.

## 0.3.0-rc.4 — 2026-12-18 (private CI evidence correction)

Test report now records the actual loaded .NET runtime and process architecture, separately from dotnet Host/installed runtime inventory. No test removed, no safety rule or parser behavior relaxed. rc.3 successful runs retained; exact new commit is revalidated.
