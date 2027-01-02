# DesktopKit

Windows 桌面程式（WinUI 3、Windows App SDK、.NET 10）共用的部分。程式只寫自己的功能，其他都從這裡來：單一執行個體、通知區域、登入時啟動、全域快捷鍵、設定的儲存與備份、錯誤紀錄、主題、設計系統，以及設定頁與關於頁的共同部分。

DesktopKit 不認識任何一個程式。改這裡的東西時，先想它是不是每個程式都需要；只有一個程式需要的，放在那個程式的 `src/`。

## 分層

一個專案屬於哪一層，看名稱的最後一段；程式自己的專案（`src/MyApp.*`）也用同一套規則。

| 層 | 放什麼 | 可以參考 |
| --- | --- | --- |
| `Core` | 領域邏輯、設定的模型，以及對外界的介面（連接埠） | 無 |
| `Windows` | 用 Win32 實作 Core 的介面 | Core |
| `Presentation` | 服務、ViewModel、介面文字。不碰 UI 框架，任何平台都能測試 | Core |
| `UI` | 設計系統：WinUI 之外的樣式、控制項、動畫、主題與浮動視窗。不認識程式的內容 | 無 |
| `App` | 組合根與畫面 | 全部 |

程式的每一層還可以參考 DesktopKit 的同一層。`tests/DesktopKit.Architecture.Tests` 會檢查，參考錯了測試就失敗。

## 設計原則

- **依賴反轉**：Core 只定義介面，實作在外層，由 `DesktopHost` 與程式的 `Composition` 組起來，啟動時檢查每個服務都建立得了。外界（檔案、Win32、瀏覽器、時間）一律經過介面或 `TimeProvider`，測試就能換成假的、把時鐘快轉。
- **狀態只有一份**：跨畫面的狀態放在服務裡，ViewModel 只讀它，不另存一份。別人保管的狀態（例如登入時啟動由 Windows 保存）每次都去問。
- **畫面只有版面**：沒有邏輯，只有編譯時檢查的繫結（`x:Bind`）。文字放在 `.resx`，顏色、字級、間距與動畫來自 WinUI 的主題資源與設計系統。
- **一件事只寫在一個地方**：直接改成對的樣子，不加相容層，也不留用不到的程式。

## 一個程式要提供什麼

| 內容 | 位置 |
| --- | --- |
| 名稱、說明、著作權、網址、授權 | `AppIdentity.props`（只寫這一處，「關於」頁、設定資料夾、通知區域與發版都讀它） |
| 設定的模型，實作 `IAppSettings<T>` | `MyApp.Core/Settings` |
| 頁面：繼承 `PageViewModel` 的 ViewModel | `MyApp.Presentation/ViewModels` |
| 每個頁面的畫面（建構子接收它的 ViewModel），以及 `App.xaml` 裡的 `AppIcon` | `MyApp.App` |
| 主視窗：把 `kit:ShellView`（標題列、頁面、狀態列）放進去並填入自己的內容，以及它的 `IShellViewModel` | `MyApp.App/Views`、`MyApp.Presentation/ViewModels` |
| 程式圖示 `MyApp.ico` | `MyApp.App`（專案檔匯入 `kit/DesktopApp.props`，其他設定都在裡面） |
| 要註冊的服務、每個頁面用哪個畫面（`AddPageView`），以及啟動時要做的事 | `MyApp.App/Composition.cs` |

`Program.Main` 只有一行：`DesktopHost.Run<App, ShellWindow>(args, Composition.ConfigureServices, Composition.Start)`。

## 常見的擴充

- **新的頁面**：寫 ViewModel 與畫面，用 `AddPage<T>()` 註冊 ViewModel、在 `Composition` 用 `AddPageView<T, 畫面>()` 配上畫面。標題列的按鈕、通知區域選單的項目、切換與「返回」（`kit:PageHeader`）都會自己出現；第一個註冊的是首頁。由另一頁打開的頁面（例如「關於」裡的「授權」）覆寫 `Parent`，就沒有自己的按鈕，返回時回到那一頁。每個畫面在第一次打開時才建立，而且只建立一次，切到別頁時保留內容與復原紀錄。
- **新的設定**：在設定模型加屬性（在 `Sanitized()` 修正超出範圍的值），在設定頁的 ViewModel 加屬性，在畫面的 `ui:SettingsGroup` 加一列 `ui:SettingRow`；新的一組要給 `Glyph`（名稱在 `Glyphs`）。開關用 `ToggleSwitch.Row` 樣式，數字用 `ui:NumberField`，幾個選項用 `SettingsPageViewModel.AddChoice` 加上 `ui:SegmentedControl`（`Segments` 是名稱、`SelectedIndex` 是選了哪個）。讀螢幕軟體需要的名稱由 `SettingRow` 帶給裡面的控制項。
- **新的全域快捷鍵**：`HotkeyManager.Bind(動作)` 得到一個繫結，設定它的 `Hotkey` 就生效，設成 `null` 就停用。要讓使用者能改，用 `SettingsPageViewModel.AddHotkey` 加上畫面上的 `kit:ShortcutRecorder`；要在首頁提醒這組按鍵，用 `kit:HotkeyHint`。
- **浮在其他視窗上的提示**：畫面的根是 `ui:OverlayCard`，繫結它的 `IsOpen`；再寫一個繼承 `ui:OverlayWindow` 的視窗包住畫面，用 `AddOverlay<T>()` 註冊。視窗大小跟著卡片的內容走，進出場的動畫也在裡面；進度條用 `ProgressBar.Thick` 樣式放在內容裡。會自己關掉的提示要繫結 `IsPointerOver`，滑鼠在上面時先別關。它永遠不會取得焦點，按鈕要設 `AllowFocusOnInteraction="False"`；圓角與陰影由 Windows 畫，不會擋住底下程式的點擊。
- **不在任何視窗裡的選單**：`ui:ScreenMenu` 在螢幕的某一點打開一個 WinUI 的 `MenuFlyout`，通知區域的選單就是它。
- **要使用者知道的訊息**：呼叫 `StatusService.Report`；畫面把 `LiveRegion.News`（`DesktopKit.UI.Accessibility`）繫結到 `News`，讀螢幕軟體就會唸出來。有進度的訊息用第二個參數給不變的部分，才不會每一步都唸。
- **關於與授權**：`AddAboutPage()` 加上「關於」頁與它打開的「授權」頁。授權頁的清單由 `kit/Licenses.targets` 在建置時從套件產生，文字嵌在程式裡：加了套件就會自己列出來。套件只寫授權名稱、沒有附全文時，建置會失敗並說明要把全文放在 `kit/licenses` 的哪個檔案；只在建置時用到的套件加進 `UnshippedPackage`。
- **錯誤紀錄**：注入 `ILogger<T>`。紀錄寫在 `%LOCALAPPDATA%\<程式名稱>\logs\app.log`，沒有人處理的例外也在裡面。

## 設計系統

- **顏色**只用 WinUI 的主題資源（`{ThemeResource CardBackgroundFillColorDefaultBrush}` 這類），淺色、深色與高對比都由 WinUI 切換。WinUI 沒有的只有強調色的淡底（`Brush.AccentSubtle`、`Brush.OnAccentSubtle`），定義在 `DesignSystem.xaml` 的 `ThemeDictionaries`，跟著使用者在 Windows 選的強調色走。畫面上不寫死任何顏色；程式圖示 `AppIcon` 是例外。
- **字級**沿用 WinUI 的級距：內文不用樣式，其他用 `Page.Title`、`Text.Subtitle`、`Text.Strong`、`Text.Secondary`、`Text.Caption`。要強調時用 `Weight.Strong`，不用 `SemiBold`：微軟正黑體沒有半粗體，Windows 會把一般體抹粗，筆畫就糊了。間距以 4 px 為單位，寫在 `DesignSystem.xaml`。
- **動畫**只動透明度與位置，時間長度在 `MotionSystem`。使用者在 Windows 關掉動畫效果時，全部直接到位。
- **背景材質**：Windows 11 上主視窗用 Mica、浮動提示用壓克力；舊版 Windows 與高對比主題用純色。`ThemeManager` 處理，也替標題列的按鈕配色，畫面不用管。
- **標題列**：主視窗的內容延伸到標題列，用 WinUI 的 `TitleBar` 放圖示、名稱與頁面按鈕，由 `ShellChrome.Apply` 接好。
- **版面**：頁面用 `Page.Scroll`，裡面一個 `Grid`，再放 `Page.Column`（欄寬 720；直接放進 `ScrollViewer` 不會置中）。同一類的設定收在一張卡片裡：`ui:SettingsGroup` 畫圖示、標題與卡片，`ui:SettingRow` 是其中一列，列與列之間的線會自己出現。
- **卡片**用 `Card`，填滿整頁、不捲動的用 `Card.Fill`，介紹頁面主角的第一張用 `Card.Hero`，說明內容的第一行用 `Card.Header`，最後一行的數字用 `Card.Footer`；填滿卡片的文字（編輯區、授權全文）用 `TextBox.Surface`；還沒有內容時，在上面疊一個 `ui:EmptyState`（圖示、標題、該做什麼）。
- **狀態**用顏色加文字：`ui:IconBadge`（淡底上的圖示）與 `ui:StatusDot`（狀態列前的圓點）的 `Tone` 有中性、強調、成功、停止四種；版號這類短標籤用 `Pill`、`Pill.Accent`。
- **按鈕**的圖示與文字用 `ui:IconLabel`。視窗底部的狀態與主要動作用 `BottomBar`，快捷鍵的字鍵用 `KeyCaps`，工具列的按鈕用 `Button.Subtle`、`ToggleButton.Subtle`，主要動作用 WinUI 的 `AccentButtonStyle`。

## 發行

`publish.ps1` 產出一個不需要安裝任何東西的執行檔，改成任何檔名都能執行。`kit/DesktopApp.props` 裡的設定會裁掉沒有用到的程式碼並預先編譯，檔案大小與啟動時間都少了將近一半，代價是不能靠反射找型別：用原始碼產生器（`JsonSerializerContext`、`[ObservableProperty]`）、`x:Bind` 與明確的註冊。寫了裁剪後會壞的程式，平常建置時就會出現警告而失敗。`eng/Measure-Startup.ps1` 量檔案大小、啟動時間與記憶體，CI 每次都會把結果寫在摘要裡。

## 測試

- `DesktopKit.Testing`：假的剪貼簿、快捷鍵、瀏覽器、設定檔，以及單一執行緒的訊息迴圈。
- 畫面的繫結全用 `x:Bind`，寫錯屬性名稱或型別在建置時就失敗。`DesktopKit.UI.Tests` 與 `DesktopKit.App.Tests` 只測不需要視窗的邏輯（`kit/WinUI.Tests.props`），不需要 Windows App SDK 的執行環境。
- `eng/DesktopTesting.psm1`：在真正的桌面上操作程式並截圖，CI 每次都會跑：每一頁、兩種主題、關於頁、通知區域、登入時啟動，以及改了檔名的執行檔。
