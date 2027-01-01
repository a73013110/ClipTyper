# DesktopKit

Windows 桌面程式（[Avalonia](https://avaloniaui.net/)、.NET 10）共用的部分。程式只寫自己的功能，其他都從這裡來：單一執行個體、通知區域、登入時啟動、全域快捷鍵、設定的儲存與備份、錯誤紀錄、主題、設計系統，以及設定頁與關於頁的共同部分。

DesktopKit 不認識任何一個程式。改這裡的東西時，先想它是不是每個程式都需要；只有一個程式需要的，放在那個程式的 `src/`。

## 分層

一個專案屬於哪一層，看名稱的最後一段；程式自己的專案（`src/MyApp.*`）也用同一套規則。

| 層 | 放什麼 | 可以參考 |
| --- | --- | --- |
| `Core` | 領域邏輯、設定的模型，以及對外界的介面（連接埠） | 無 |
| `Windows` | 用 Win32 實作 Core 的介面 | Core |
| `Presentation` | 服務、ViewModel、介面文字。不碰 UI 框架，任何平台都能測試 | Core |
| `UI` | 設計系統：色盤、樣式、控制項、動畫。不認識程式的內容 | 無 |
| `App` | 組合根與畫面 | 全部 |

程式的每一層還可以參考 DesktopKit 的同一層。`tests/DesktopKit.Architecture.Tests` 會檢查，參考錯了測試就失敗。

## 設計原則

- **依賴反轉**：Core 只定義介面，實作在外層，由 `DesktopHost` 與程式的 `Composition` 組起來，啟動時檢查每個服務都建立得了。外界（檔案、Win32、瀏覽器、時間）一律經過介面或 `TimeProvider`，測試就能換成假的、把時鐘快轉。
- **狀態只有一份**：跨畫面的狀態放在服務裡，ViewModel 只讀它，不另存一份。別人保管的狀態（例如登入時啟動由 Windows 保存）每次都去問。
- **畫面只有版面**：沒有邏輯，只有繫結。文字放在 `.resx`，顏色、字級、間距與動畫來自設計系統。
- **一件事只寫在一個地方**：直接改成對的樣子，不加相容層，也不留用不到的程式。

## 一個程式要提供什麼

| 內容 | 位置 |
| --- | --- |
| 名稱、說明、著作權、網址、授權 | `AppIdentity.props`（只寫這一處，「關於」頁、設定資料夾、通知區域與發版都讀它） |
| 設定的模型，實作 `IAppSettings<T>` | `MyApp.Core/Settings` |
| 頁面：繼承 `PageViewModel` 的 ViewModel | `MyApp.Presentation/ViewModels` |
| 每個頁面的畫面，以及 `App.axaml` 裡的 DataTemplate 與 `AppIcon` | `MyApp.App` |
| 主視窗與它的 `IShellViewModel` | `MyApp.App/Views`、`MyApp.Presentation/ViewModels` |
| 程式圖示 `MyApp.ico` | `MyApp.App`（專案檔匯入 `kit/DesktopApp.props`，其他設定都在裡面） |
| 要註冊的服務與啟動時要做的事 | `MyApp.App/Composition.cs` |

`Program.Main` 只有一行：`DesktopHost.Run<App, ShellWindow>(args, Composition.ConfigureServices, Composition.Start)`。

## 常見的擴充

- **新的頁面**：寫 ViewModel 與畫面，在 `App.axaml` 的 `Application.DataTemplates` 加 DataTemplate，用 `AddPage<T>()` 註冊。標題列的按鈕、切換與「返回」都會自己出現；第一個註冊的是首頁。
- **新的設定**：在設定模型加屬性（在 `Sanitized()` 修正超出範圍的值），在設定頁的 ViewModel 加屬性，在畫面加一列 `ui:SettingRow`。讀螢幕軟體需要的名稱由 `SettingRow` 帶給裡面的控制項。
- **新的全域快捷鍵**：`HotkeyManager.Bind(動作)` 得到一個繫結，設定它的 `Hotkey` 就生效，設成 `null` 就停用。要讓使用者能改，用 `SettingsPageViewModel.AddHotkey` 加上畫面上的 `kit:ShortcutRecorder`。
- **浮在其他視窗上的提示**：繼承 `ui:OverlayWindow`，繫結 `IsOpen`，內容用 `Flyout`。它永遠不會取得焦點，外圍的陰影也不會擋住底下程式的點擊。
- **要使用者知道的訊息**：呼叫 `StatusService.Report`；畫面把 `ui:LiveRegion.News` 繫結到 `News`，讀螢幕軟體就會唸出來。有進度的訊息用第二個參數給不變的部分，才不會每一步都唸。
- **錯誤紀錄**：注入 `ILogger<T>`。紀錄寫在 `%LOCALAPPDATA%\<程式名稱>\logs\app.log`，沒有人處理的例外也在裡面。

## 設計系統

- **顏色**只用色盤的 `Brush.*`（DynamicResource）。淺色、深色、高對比三個色盤的鍵相同，文字對比至少 4.5:1，用來辨識控制項的線條與圖示至少 3:1，都有測試檢查。`Palettes.axaml` 寫明每個鍵的用途；高對比的色盤用使用者在 Windows 選的顏色做成（`HighContrastPalette`）。
- **字級、間距、圓角、陰影**用 `Tokens.axaml`（StaticResource）。
- **圖示**是 `Icons.axaml` 的向量圖（Fluent UI System Icons），用 `ui:SymbolIcon Symbol="Settings"` 或按鈕的 `ui:ButtonAssist.Icon` 顯示；名稱在 `Glyphs`。
- **動畫**只動透明度與位置，時間長度在 `MotionSystem`。使用者在 Windows 關掉動畫效果時，全部直接到位。
- **Mica**：Windows 11 22H2 以上由系統畫在視窗後面，標題列也是；舊版 Windows 與高對比主題用色盤的 `Brush.Window`。`ThemeManager` 處理，畫面不用管。
- **標題列**：主視窗把內容延伸到標題列（`ExtendClientAreaToDecorationsHint`），左邊放程式名稱，右邊放頁面的按鈕（`Shell.PageButtons`），最小化、最大化與關閉由 Avalonia 畫在最右邊。標題列上不能點的東西設 `IsHitTestVisible="False"`，拖曳才拖得動視窗。
- 卡片用 `Border` 的 `card` 類別，浮起來的東西用 `Flyout` 佈景，頁面用 `ScrollViewer` 裡的 `StackPanel` 加 `page-column` 類別，設定用 `ui:SettingsGroup` 與 `ui:SettingRow`，底部的狀態與主要動作用 `command-bar`。文字的類別有 `title`、`subtitle`、`secondary`、`caption` 等，都在 `DesignSystem.axaml`。

## 測試

- `DesktopKit.Testing`：假的剪貼簿、快捷鍵、瀏覽器、設定檔，以及單一執行緒的訊息迴圈。
- `DesktopKit.Testing.Avalonia`：在 Avalonia 的無畫面平台上跑測試（`UiThread.Run`），不需要螢幕。測試專案用 `[assembly: AvaloniaTestApplication(typeof(App))]` 指定程式。
  - `AppInspection.Inspect<ShellWindow>`：打開程式的每一頁，每種主題各一次，找出建立不了的服務、失敗的繫結、沒有名稱的控制項。新頁面不用另外寫測試。
  - `ThemeInspection.Inspect`：把設計系統的每個控制項佈景套到控制項上，每種主題、每種狀態各一次，找出缺少的資源與失敗的繫結。
- `eng/DesktopTesting.psm1`：在真正的桌面上操作程式並截圖，CI 每次都會跑。
