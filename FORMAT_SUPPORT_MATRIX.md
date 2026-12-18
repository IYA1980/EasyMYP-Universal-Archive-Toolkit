# Format / Capability Matrix — v0.3.0-rc.4

|能力|MYP|ZIP|
|---|---|---|
|Profile|已觀察v5，非全家族|classic single-disk，非全部ZIP|
|probe/list|實作，signature不等於驗證|實作，central/local/EOCD有界預檢|
|verify|method0/1，DEFLATE end/consumed、length/CRC/Adler|stored/deflate，結構/end/length/CRC|
|extract plan|同一介面、保留hash ID，不猜名|同一介面、原名只當metadata|
|live extract|本機Windows NTFS安全平面輸出|同一backend；symlink/directory entry拒絕|
|其他OS抽取|unsupported，未驗等價backend|unsupported，未驗等價backend|
|明確不支援|其他版本/method、未知空descriptor語義|ZIP64、加密、多disk、data descriptor、自解壓prefix、其他method|
|歷史私人資料|9551method1：8372verified、1179缺Adler拒絕|沒有商業資料驗收宣稱|
|replace/rebuild/write archive|未實作/未開放|未實作/未開放|

Core不含任一格式的專屬欄位。Extract能力表示Adapter提供decoder，實際materialization另受OS/backend gate限制。公開資料只有合成fixtures；全平台、全遊戲與完整Sandbox均未宣稱。
