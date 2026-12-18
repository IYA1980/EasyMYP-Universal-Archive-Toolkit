# EasyMYP 通用資源解析框架 — v0.3.0-rc.4

這是**私人準備的候選版本，尚未公開發布**。官方支援平台的標準建置／測試證據尚未取得，發布就緒門檻維持 BLOCKED。

通用核心不含 MYP/ZIP 專屬結構；目前有實際運作的 MYP v5 與 classic ZIP Adapter。新有權程式與文件採 GPL-2.0-only；第三方授權另行保留。

## 已有功能與界線

- 同一 CLI/API 執行 probe、list、verify、extract 預覽與抽取。
- 實際抽取目前限本機 Windows NTFS。採固定平面安全名稱，保留 Entry ID／原名稱對照；ZIP 名稱只當資料，不當磁碟路徑；MYP 沒原名時不猜名。
- 輸出目錄必須是新目錄、上層已存在。拒絕 reparse point 祖先、既有輸出與來源碰撞。獨占新檔先設 delete-pending，解碼／適用校驗／大小／讀回 SHA256／身分通過後才保留。
- 可配置每種操作的大小、讀取、資源數、解壓、比例、時間及估算記憶體預算；另有選配工作程序 watchdog，**不是完整 Sandbox**。
- 機器介面 Schema2.0.0。無需 GUI、REST、PowerShell 或特定 AI 平台。

不宣稱所有 MYP 家族、所有 ZIP 變種或所有遊戲封包相容。尚無原封包替換、SafeReplace、重建或新增資源功能；這些目標仍保留在路線內。

## 本機檢視用法

~~~text
node tools/build-managed.mjs
dotnet artifacts/managed/Universal.Cli.dll list tests/fixtures/synthetic/generated/normal.myp --json
dotnet artifacts/managed/Universal.Cli.dll extract tests/fixtures/synthetic/generated/normal.zip --plan --directory artifacts/new-output --json
dotnet artifacts/managed/Universal.Cli.dll extract tests/fixtures/synthetic/generated/normal.zip --directory artifacts/new-output --json
~~~

預覽不寫檔。需要單一／多個資源時加入重複的 --entry ID；不指定則是完整支援範圍內的檔案資源。symlink／目錄 entry 目前明確拒絕，不會建立連結。每個成功檔案有結果紀錄與 SHA256；沒有成功紀錄的殘留目錄／檔案不得當完成成果。

標準 SDK 在這台 Windows10Pro20H2 的編譯器啟動仍遇 CET；已保留測過的 managed compiler 替代路徑，未降低安全防護。Linux/macOS CI 只有設定，尚未實際跑過，抽取保持不開放。

公開測試只有自製合成資料；私人遊戲內容、研究 CSV 與既有隔離材料不在候選包。詳細安裝、介面、Adapter 開發及限制請看 docs/ 與英文 README。

P3.1 正式驗收：請在已具備官方支援 OS、SDK10.0.400、Node24.22.3/npm 的乾淨工作副本，先執行 npm ci --ignore-scripts --prefix tools/schema-validation，再執行 node tools/validate-standard.mjs。檢閱 artifacts/standard-validation/REPORT.json；本機替代編譯成功不代表正式平台通過。原 EasyMYP 研究作者與第三方條款見 THIRD_PARTY_NOTICES。
