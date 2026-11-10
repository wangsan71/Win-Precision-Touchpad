# Changelog

## v0.1.7 — 新應用程式圖示（2026-11-10，Asia/Taipei）

- 圖示改為「三指手勢＋視窗」像素風設計（沿用使用者提供之 32×32 原圖，存於 `Assets/app-source.png`）
- `tools/generate_app_icon.py` 改為由源圖產生：16px 使用手繪簡化版，32 以上用最近鄰放大保持像素銳利
- ICO 內含 16／32／48／64／128／256 六個尺寸；省略 24（0.75× 縮放會丟失輪廓，改由 32 縮放）
- 系統匣圖示、執行檔圖示、安裝程式圖示同步更新

## v0.1.6 — 拖曳訊息合併策略修正（2026-11-10，Asia/Taipei）

- **反轉預設**：注入的移動預設重新允許 Windows 合併（`MOUSEEVENTF_MOVE_NOCOALESCE` **不再**使用）
- 原因：真機對照顯示，關閉合併後「游標已到位、被拖曳視窗仍在後面」明顯改善；不同視窗重繪能力不同，追趕速度各異。外接滑鼠沒有此問題（其輸入本來就會合併），證實瓶頸在目標視窗需處理的 `WM_MOUSEMOVE` 數量，而非本程式注入延遲
- 設定窗保留「禁止滑鼠移動訊息合併（NoCoalesce）」開關（預設**關閉**），供日後 A/B 對照
- 設定欄位 `mouseMoveNoCoalesce`，預設 `false`；舊設定檔缺此欄時同樣為 `false`
- 單元測試 39／39（NoCoalesce 傳遞、預設值、設定往返）

## v0.1.5 — 輸入穩定性修正（2026-11-09，Asia/Taipei）

- **跨執行緒競態**：`DragEngine` 全程加鎖，狀態機與 `SendInput` 呼叫不再被 UI 執行緒（設定／系統匣開關／退出）與 Raw Input 執行緒交錯；狀態事件改為鎖外派發，observer 可安全回頭呼叫引擎
- **左鍵卡住**：`ReleasePending` 不再永久卡死；手勢結束後會自動重試 `LeftUp`，成功才回到 Idle
- **重複執行**：新增具名 Mutex 單一執行個體保護，避免兩份程式同時注入滑鼠輸入
- **HID 抬指判定**：解析 `Tip Switch (0x0D/0x42)`，抬指後的殘留 slot 不再被當成手指；value caps 改為「collection → usage」雙鍵排序；`Contact Count = 0` 時改以實際解析到的 contact 為準
- **裝置熱插拔**：處理 `WM_INPUT_DEVICE_CHANGE` 並清除 preparsed-data 快取（WinUI 與 legacy 兩條路徑）
- **自啟讀取**：`AutostartHelper.IsEnabled()` 對註冊表存取失敗不再拋出，避免鎖定環境下無法啟動
- **設定窗顯示**：視窗改為依內容自動調整高度（上限為工作區），常見螢幕上整頁可見、無需滾動；視窗過高時自動上移避免按鈕被截
- **設定窗滾輪**：WinUI 3／Windows App SDK 已知回歸（microsoft-ui-xaml #10091、#10480）導致實體滑鼠滾輪在部分情況下無效；已加入 `PointerWheelChanged` 兜底，框架未滾動時由 App 自行滾動
- **拖曳跟手**：退出 Windows EcoQoS「效能模式」節流（背景程序啟動約 1 秒後會被系統套用，這與電源上限無關，40–60W 也會拖慢 Raw Input → SendInput）；啟動後多次重試，並在每次拖曳開始時重新斷言
- **日誌窗**：修正日誌滿屏後跳回頂端；改為保留最近 2000 行，停留在底部時自動跟隨最新行，向上翻閱時不強制跳轉
- **雜項**：`RawInputHost.Dispose` 不再從錯誤執行緒呼叫 `DestroyWindow`；`DragProcessBoost` 改用鎖保護前一優先級
- 單元測試 37／37 通過（新增 ReleasePending 重試、跨執行緒競態、Tip Switch、可空 slot 等）
- Release：`WinTouchpad-Setup-v0.1.5.exe` + `WinTouchpad-win-x64-v0.1.5.zip`

## v0.1.4 — 穩定性與潛在問題修正（2026-11-05，Asia/Taipei）

- 托盤啟動：隱藏生命週期視窗改為建立後直接 Hide，避免短暫閃現空視窗
- 拖曳引擎：新增 ReleasePending；左鍵釋放失敗時保留責任並於 Reset 重試；狀態觀察者例外不中斷恢復
- 輸入管線：記錄失敗不干擾處理；DragEngine.Process 例外時先 Reset 再記錄
- Raw Input：RID_DEVICE_INFO 改為正確 union 配置，避免裝置資訊解析錯誤
- 設定：Sensitivity／StartDistanceThreshold 對非有限值防護；儲存改為帶備份的原子寫入
- 安裝／發佈腳本：版本參數化、輸出路徑限制於 artifacts\publish、拒絕經符號連結發佈；移除危險的卸載整目錄刪除
- 單元測試補強（ReleasePending、設定備份、原生結構配置等）
- Release：`WinTouchpad-Setup-v0.1.4.exe` + `WinTouchpad-win-x64-v0.1.4.zip`

## v0.1.3 — 安裝精靈視窗拖曳修正（2026-11-03，Asia/Taipei）

- 維持 `WizardStyle=modern` 與系統原生標題列
- 以 `CreateCallback` 子類化精靈視窗：於客戶區頂部（約 72 DIP）收到滑鼠左鍵時發送 `SC_DRAGMOVE`，便於以滑鼠／觸控板點擊拖移安裝視窗
- Release：`WinTouchpad-Setup-v0.1.3.exe` + `WinTouchpad-win-x64-v0.1.3.zip`
## v0.1.2 — 拖曳跟手／延遲優化（2026-11-03，Asia/Taipei）

- 快取裝置 HID preparsed data 與排序後的 value caps，避免每次 `WM_INPUT` 重算
- 拖曳期間抑制每幀詳細日誌；其餘詳細日誌間隔改為 250ms；INFO 改為緩衝寫入（WARN／ERROR 仍立即寫入）
- 相對滑鼠移動使用 `MOUSEEVENTF_MOVE_NOCOALESCE`；重用 SendInput 緩衝區
- Raw Input 執行緒優先權 `AboveNormal`；拖曳期間進程優先權短暫提升（`DragProcessBoost`）
- 僅在剛新增接觸點／仍在取得接觸時套用 settle frame
- `ContactTracker` 重用列表；單元測試 20／20 通過
- Release：`WinTouchpad-Setup-v0.1.2.exe` + `WinTouchpad-win-x64-v0.1.2.zip`
- README 改為書面語撰寫

## v0.1.1 — Inno Setup 安裝檔（2026-11-03，Asia/Taipei）

- `installer/WinTouchpad.iss` 與 `scripts/publish-release.ps1`／`build-installer.ps1`
- Setup.exe：安裝至 `LocalAppData\Programs\WinTouchpad`、開始功能表、可選桌面捷徑／開機啟動／安裝後啟動
- 安裝精靈語言：en／zh-TW／zh-CN
- Release 產物：`WinTouchpad-Setup-v0.1.1.exe` + zip（延續 v0.1.0 崩潰修復：WASDK FDD + Bootstrap + `.xbf`）

## 多語系 UI + Release 打包（2026-11-03，Asia/Taipei）

- `Localization/Strings*.resx`：zh-TW（預設）、zh-CN、en／en-US／en-GB
- 依 Windows 顯示語言選擇介面；未知語系後備為繁體中文
- Self-contained win-x64 publish → `dist/WinTouchpad-win-x64-v0.1.0.zip`

## WinUI 3 設定／Tray 遷移（2026-11-03，Asia/Taipei）

- 新增 `WinTouchpad.App`（WinUI 3／Windows App SDK 1.7，unpackaged `WindowsPackageType=None`、self-contained）
- Settings：卡片式頁面、敏感度 Slider **0.2–2.0**（預設 **0.6**）、開關、路徑、儲存、開機自啟
- Tray：`H.NotifyIcon.WinUI`；Core `RawInputHost` 保留；拖曳邏輯仍在 Core
- `Directory.Build.targets`：在缺少 Visual Studio AppxPackage MSBuild 任務的環境 stub `GetMrtPackagingOutputs`／`CopyLocalFilesOutputGroup` 等，使 unpackaged 建置可通過
- `WinTouchpad.Tray`（WinForms）保留為 legacy；**請改執行 `WinTouchpad.App`**
- 建置：`dotnet build src\WinTouchpad.App -c Debug -p:Platform=x64`；Core 單元測試通過

## UI — 設定面板升級（2026-11-03）

- `SettingsForm`：分區 GroupBox（拖曳／啟動／關於・路徑）
- 視覺：淺灰底、白卡片、Microsoft JhengHei UI、間距與說明文字
- 行為不變：即時套用、儲存 + AutostartHelper、`Close()`、`SyncFrom`；預設敏感度仍為 0.6

摘要至 **M4**（2026-11-03，Asia/Taipei）。細節見 [plan.md](plan.md) §11、[testing.md](testing.md)。

## M4 — 文件收束

- README：建置 → 關閉系統三指 → 執行 → 設定／已知限制
- `testing.md`：M1–M3 清單；標示「已驗證（本專案對話）」與「用戶尚待確認」
- `architecture.md`／`setup-touchpad.md`／`settings-upgrade.md`／`licenses.md`／`oss-references.md` 交叉連結對齊
- `plan.md`：M4 完成；shared understanding 註記
- 本檔新增

## M3 — 設定窗／持久化／自啟

- `SettingsStore` + `settings.json`（`settingsVersion = 1`）
- WinForms 設定窗：啟用、敏感度、開始距離、開機自啟
- `AutostartHelper`（HKCU Run）
- **修復：** `Show()` 開窗時「關閉」改為 `Click → Close()`；窗高 310、按鈕 y=255，路徑提示不遮擋按鈕
- `docs/settings-upgrade.md`

## M2 — DragEngine + SendInput

- `MouseInjector`、`DragEngine`（Idle→Pending→Dragging→End）
- Pipeline 接三指；Tray 啟用開關
- 預設 **Sensitivity 0.6**（由 1.0 調低；用戶確認手感較接近系統）

## M1 — Raw Input 骨架

- Core／Tray 方案；PTP Raw Input；`contacts=3` 日誌
- FingerCountRouter（3／4 指分流預留）
- 單元測試起步

## M0 — Plan

- Grilling Round 1–5；正式 `plan.md`；用戶確認開始實作