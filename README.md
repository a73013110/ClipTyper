# ClipTyper

把本機剪貼簿的文字「逐字模擬鍵盤輸入」到目前的焦點視窗。

主要用途：遠端桌面（RDP）停用了剪貼簿重新導向，無法複製貼上時，在本機複製 SQL 等文字，再由 ClipTyper 打進 RDP 視窗。RDP 會把鍵盤事件轉送到遠端，因此不需要剪貼簿通道。

## 功能

- **全域快捷鍵**（預設 `Ctrl+Shift+V`）：在任何視窗按下，就把剪貼簿文字打進目前的焦點視窗。
- **編輯後倒數送出**：在 ClipTyper 視窗裡貼上或修改文字，按「倒數後送出」，在倒數期間點選目標視窗即可。
- **在背景執行**：視窗縮到最小時會收進右下角的通知區域（系統匣），全域快捷鍵照常可用；按視窗右上角的 X 則是結束程式。
- **隨時中斷**：輸入中按 `Esc`、任何按鍵、點滑鼠、切換視窗，或再按一次快捷鍵，都會立即停止。中斷時按下的按鍵會被攔下，直到全部放開，不會混進目標視窗。
- **從中斷處續打**：誤碰滑鼠或按鍵而中斷時，不必整段重來。按 `Ctrl+Alt+V` 或浮動提示上的「續打」，就從停下的那個字接著打。
- **浮動進度提示**：輸入時在螢幕右下角顯示進度、剩餘時間與停止的原因，不會搶走目標視窗的焦點。
- **淺色／深色**：可以跟隨 Windows，也可以固定其中一種。Windows 11 上，視窗背景會帶一點桌布的色調（Mica）；在 Windows 關掉動畫效果時，介面也不會有動畫。
- **登入 Windows 時自動啟動**（預設關閉）：不開視窗，直接在通知區域待命。
- **關於頁**：看得到目前的版號，也能直接前往 GitHub 專案與授權條款。
- **不漏字、不亂碼、不誤觸組合鍵**：
  - 文字字元預設直接以 Unicode 字元送出，不經過鍵盤配置或 Shift，所以不會出現「# 變 3」、大小寫顛倒、字序錯亂；Enter、Tab 則是真正的按鍵。
  - 可選在每個 Enter、Tab 前先按 Esc，關掉 SSMS、Visual Studio、VS Code 的自動完成清單，避免 Enter 被拿去選字而沒換行。
  - 打字期間會暫時關掉目標視窗的輸入法，打完再打開（中／英、全／半形維持原樣），避免注音把收到的字留在組字裡。
  - 每個字元用一次 `SendInput` 原子送出，不會和其他輸入交錯；從不送出 Ctrl、Alt、Win，所以不會觸發任何快捷鍵。
  - 開始前會等你放開所有按鍵（包含快捷鍵本身），避免快捷鍵的 Ctrl/Shift 和文字疊在一起。
  - 可調整每字間隔、Enter 後間隔、分批暫停，避免 RDP 或忙碌的編輯器掉字。
- **文字整理**：換行統一成一個 Enter（CRLF 不會變成兩次 Enter）；移除看不見的控制字元與 BOM；可選 Tab 轉空白、移除每行開頭縮排、移除行尾空白；預設移除結尾空行（避免最後的 Enter 在命令列直接執行）、把不換行空白（網頁或 Word 複製來的 U+00A0）換成一般空白；可選全形符號改成半形（例如 （，。 → (,.），應付遠端卡住全形符號的輸入法。

## 安裝與執行

需要 Windows 10 1607 以上或 Windows 11（x64）。

- 下載：到 [Releases](https://github.com/a73013110/ClipTyper/releases/latest) 下載 `ClipTyper.exe`（[直接下載最新版](https://github.com/a73013110/ClipTyper/releases/latest/download/ClipTyper.exe)）。這是單一執行檔，內含 .NET 執行環境，不需另外安裝任何東西，放在任何資料夾直接執行即可；更新時用新版覆蓋舊檔，設定保留在 `%APPDATA%\ClipTyper`。
  - 已安裝 [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)（x64）的電腦，也可以改下載檔案小很多的 `ClipTyper-framework-dependent.exe`。兩者功能相同、共用設定；沒裝執行環境時它無法啟動，會提示前往下載。
  - 執行檔沒有程式碼簽章，第一次執行時 Windows SmartScreen 可能顯示「Windows 已保護您的電腦」，按「其他資訊 → 仍要執行」即可。
  - 想確認下載的檔案沒被竄改：用 `Get-FileHash` 算出的 SHA256 對照 Release 附的 `SHA256SUMS.txt`；或用 [GitHub CLI](https://cli.github.com/) 執行 `gh attestation verify <檔名> --repo a73013110/ClipTyper`，確認它是由本專案的發版流程從原始碼建置的。
  - 還沒發版的最新程式碼：到 GitHub Actions 的 CI 執行結果下載 `executables` 成品。
- 自行建置執行檔（需要 [.NET 10 SDK](https://dotnet.microsoft.com/download)）：在專案根目錄執行

  ```powershell
  .\publish.cmd
  ```

  會先跑完所有測試，再在 `publish` 資料夾產出和 Release 相同的兩個單一執行檔 `ClipTyper.exe` 與 `ClipTyper-framework-dependent.exe`（`publish` 資料夾不會進 git）。`publish.cmd` 只是用不更動執行原則的方式呼叫 `publish.ps1`；已允許執行腳本的話也可直接執行 `.\publish.ps1`，加上 `-SkipTests` 可跳過測試。

- 開發時直接執行：`dotnet run --project src/ClipTyper.App`

同一時間只能執行一個 ClipTyper（全域快捷鍵只能被註冊一次）。已在執行時再開一次，會把原本的視窗叫回前景，包括收在通知區域的視窗。

## 使用方式

### 快捷鍵輸入剪貼簿

1. 在本機複製文字。
2. 點選 RDP 視窗（或任何目標視窗），把游標放在要輸入的位置。
3. 按 `Ctrl+Shift+V`，然後放開所有按鍵。ClipTyper 會在按鍵全部放開後開始輸入。

### 編輯後倒數送出

1. 按「從剪貼簿載入」或直接在編輯區輸入、修改文字。
2. 按「倒數後送出」，在倒數期間點選目標視窗。
3. 倒數結束後開始輸入。倒數期間可按「停止」或快捷鍵取消。

### 從中斷處續打

輸入中途停下來時（按到鍵盤、點到滑鼠、切換視窗，或自己按 `Esc`），沒打完的部分會留著，浮動提示也會一直顯示已輸入幾個字。

1. 把游標放回目標視窗剛才停下的位置。
2. 按 `Ctrl+Alt+V`，或點浮動提示上的「續打剩下的 N 字」；點它不會搶走焦點，會直接打進目前的視窗。也可以在 ClipTyper 視窗按同名的按鈕，倒數後再續打。

- 目標視窗失去焦點（例如點了別的視窗，或別的視窗跳到前面）時，最後送出的一個字有可能沒被收下，而 ClipTyper 無法從外部得知。浮動提示會寫出停在哪幾個字，續打前請確認最後一個字有出現，沒有就先補上。
- 續打的是當初那段文字（已套用當時的文字整理設定），剪貼簿之後換成別的內容也不影響。輸入方式與節奏則用最新的設定，所以掉字時可以先調慢再續打。
- `Ctrl+Alt+V` 只在有東西可續打時才會註冊，平常不占用；可在設定換成別的組合。
- 開始輸入另一段文字、或按浮動提示的 X，就會放棄沒打完的部分。沒打完的文字只放在記憶體，不會存檔，結束程式就消失。

### 在背景執行

- 按視窗的「最小化」，視窗會離開工作列，收進通知區域的 ClipTyper 圖示；快捷鍵照常可用。Windows 11 預設把新圖示放在「顯示隱藏的圖示」（^）裡，可在 設定 → 個人化 → 工作列 → 其他系統匣圖示 把 ClipTyper 打開，讓它固定顯示。
- 點一下圖示（或再開一次 ClipTyper）就會回到原本的視窗。
- 在圖示上按右鍵，選「開啟 ClipTyper」或「結束」。
- 按視窗的 X 會直接結束程式，不會留在背景；圖示也一併移除。

## 設定

按視窗右上角的齒輪開啟設定頁，每次變更都會立即套用並存到 `%APPDATA%\ClipTyper\settings.json`。「登入 Windows 時自動啟動」例外：它記在 Windows 的啟動項目裡，所以在工作管理員或 設定 → 應用程式 → 啟動 關掉它，這裡也會顯示為關閉。

| 設定 | 預設 | 說明 |
| --- | --- | --- |
| 主題 | 跟隨系統 | 跟隨 Windows 的淺色／深色模式（設定 → 個人化 → 色彩），或固定為淺色、深色，切換後立即生效。Windows 使用高對比主題時，一律以高對比顯示。 |
| 浮動進度提示 | 開 | 輸入時在目標視窗所在螢幕的右下角顯示進度。完成後自動消失；還有文字可續打時會留著。 |
| 登入 Windows 時自動啟動 | 關 | 登入後直接在通知區域待命，不開視窗。執行檔搬到別處後，手動開一次 ClipTyper 就會更新啟動項目。 |
| 快捷鍵：輸入剪貼簿 | `Ctrl+Shift+V` | 點一下欄位後直接按下新的組合鍵。需搭配 Ctrl、Alt 或 Win（F1–F24 可單獨使用）。 |
| 快捷鍵：從中斷處續打 | `Ctrl+Alt+V` | 只在有文字沒打完時啟用。不能和上一個相同。 |
| 倒數秒數 | 3 | 「倒數後送出」的等待秒數。 |
| 輸入方式 | Unicode | 見下方說明。 |
| 最大字數 | 50000 | 超過就拒絕輸入，避免誤把超大的剪貼簿打出去。 |
| Enter／Tab 前關閉自動完成 | 關 | 每個 Enter、Tab 前先按 Esc，關掉程式碼編輯器開著的自動完成清單。打到命令列（cmd、PowerShell）時別開：那裡的 Esc 會清掉整行。 |
| 每字間隔 | 15 ms | RDP 掉字時調高。 |
| Enter 後間隔 | 60 ms | 讓會自動縮排的編輯器先處理完新的一行。 |
| 每批字數／每批後暫停 | 64 字／200 ms | 每打一批就多停一下，讓遠端跟上。 |
| Tab 轉成空白 | 關 | 目標編輯器把 Tab 當成自動完成時使用。 |
| 移除每行開頭縮排 | 關 | 目標編輯器（例如 SSMS）會自動縮排時，避免縮排越來越深。 |
| 移除行尾空白 | 關 | |
| 移除結尾空行 | 開 | 避免最後一個 Enter 在 sqlcmd、psql 等命令列直接執行。 |
| 不換行空白改成一般空白 | 開 | |
| 全形符號改成半形 | 關 | （ ） 、 ， 。 「 」 分別改成 ( ) , , . " "，全形英數也改成半形；中文字不變。遠端的中文輸入法卡住全形符號、又不能改遠端設定時使用。 |

`settings.json` 另有 `startDelayMs`（放開按鍵後到開始輸入的等待，預設 200 ms）與 `keyReleaseTimeoutMs`（等待放開按鍵的上限，預設 5000 ms），可手動修改。

### 輸入方式

- **Unicode**（建議，預設）：每個文字字元直接以字元本身送出，Enter、Tab 用真正的按鍵。不受鍵盤配置、Shift 影響，本機與 RDP 都適用。
- **模擬按鍵**：每個字元都模擬成鍵盤上的按鍵（掃描碼，必要時加 Shift），只給不收 Unicode 的目標使用，例如虛擬機主控台。新版記事本這類程式處理模擬 Shift 的方式不可靠，不建議用在一般程式。文字裡有鍵盤打不出的字元時，整段拒絕送出並列出那些字元。

舊版設定檔裡的「自動」「僅 Unicode」會自動改成「Unicode」，「僅按鍵」改成「模擬按鍵」，其他設定保留。

## 關於頁

按視窗右上角齒輪旁的「關於」圖示，可以看到：

- **版本**：和 Release 的 tag 相同，下方附上建置自哪個 commit，回報問題時請一併提供。自行建置的版本是 `0.0.0-dev`。
- **原始碼**、**授權**：用預設瀏覽器開啟 GitHub 上的專案與授權條款。
- **第三方元件**：程式內含的開放原始碼元件與它們的授權。

按標題旁的「返回」，或再按一次圖示，就回到編輯區。

## 疑難排解

- **程式出錯或突然結束**：詳細紀錄在 `%LOCALAPPDATA%\ClipTyper\logs\app.log`，回報問題時請一併提供。紀錄裡沒有剪貼簿或輸入的內容。
- **設定變回預設值**：設定檔壞掉讀不懂時，會改用預設值，並把原檔改名成同資料夾的 `settings.damaged-<時間>.json`，狀態列也會說明。修好後改回 `settings.json` 即可。
- **大小寫、符號不對或變成注音**：確認輸入方式是「Unicode」。「模擬按鍵」會經過目標的鍵盤配置與輸入法。
- **遠端桌面裡的全形符號（例如「（」）出現虛線底線、跑到後面，換行也不見**：這是遠端那台的注音輸入法把收到的全形標點留在組字裡，後面的字打在它前面，下一個 Enter 被拿去確認組字；注音的「英」模式一樣會。ClipTyper 只能經由遠端桌面送出按鍵，碰不到遠端的輸入法（本機程式則會自動暫停輸入法）。能改遠端設定時，在遠端切到「英文（美國）」鍵盤（`Win+空白鍵`；沒有的話在遠端的「設定 → 時間與語言 → 語言」加入）再送出；不能改時，開啟「全形符號改成半形」，半形符號不會被輸入法攔住。
- **SSMS 裡某些行的換行不見，下一行接在後面（例如 `a.CaseCodeINNER JOIN`）**：這些行都以「別名.欄位」結尾，打完時 IntelliSense 的自動完成清單還開著，送出的 Enter 被拿去選字，沒有換行。開啟「Enter／Tab 前關閉自動完成」；Esc 是一般按鍵，遠端桌面也會轉送到遠端的 SSMS。Esc 也會取消輸入法還沒確認的組字，所以遠端有注音時請一併開啟「全形符號改成半形」。
- **偶爾掉字**：調高「每字間隔」或「每批後暫停」。
- **RDP 全螢幕時快捷鍵沒反應**：遠端桌面在全螢幕時會把組合鍵直接送到遠端。請在遠端桌面連線的「本機資源 → 鍵盤 → 套用 Windows 組合鍵」選「這台電腦」，或用視窗模式；也可改用「倒數後送出」。
- **顯示「Windows 拒絕了模擬輸入」**：目標程式以系統管理員身分執行時，一般權限的程式無法送入按鍵（UIPI）。請以系統管理員身分執行 ClipTyper（登入時自動啟動的是一般權限，需要時請先結束再以系統管理員身分開啟）。
- **快捷鍵無法註冊**：該組合已被其他程式使用，請換一組。
- **SSMS 等編輯器把縮排或括號弄亂**：開啟「移除每行開頭縮排」，或先關掉目標編輯器的自動縮排、自動補齊括號／引號。

## 架構

方案分成兩部分：`kit/` 是每個桌面程式都能用的 **DesktopKit**，`src/` 是 ClipTyper 自己的功能。兩邊用同一套分層，依賴只往內指，由 `tests/DesktopKit.Architecture.Tests` 自動檢查。

```
  src/（ClipTyper）        ClipTyper.App ──► Windows、Presentation ──► Core
        │ 每一層只用 DesktopKit 的同一層，以及規則允許的內層
        ▼
  kit/（DesktopKit）       DesktopKit.App ──► Windows、Presentation ──► Core
                                 └──────────► UI（設計系統）
```

| 專案 | 職責 |
| --- | --- |
| `ClipTyper.Core` | 文字整理（`Text/`）、按鍵規劃（`Input/`）、輸入引擎與續打（`Typing/`）、設定模型（`Settings/`）。任何平台都能測試。 |
| `ClipTyper.Windows` | 用 Win32 實作打字：`SendInput`、鍵盤配置、輸入法、低階 hook、計時器。 |
| `ClipTyper.Presentation` | `TypingService`（剪貼簿、倒數、輸入、停止、續打）、`HotkeyService`、各頁面的 ViewModel、介面文字（`Strings.resx`）。 |
| `ClipTyper.App` | 畫面（`Views/`）與組合根（`Composition`）。 |
| `DesktopKit.*` | 單一執行個體、通知區域、登入時啟動、全域快捷鍵、設定的儲存與備份、錯誤紀錄、主題與設計系統、設定頁與關於頁的共同部分。分層規則、擴充方式與設計系統寫在 [kit/README.md](kit/README.md)。 |

其他資料夾：`tests/`（單元測試、`Desktop/` 的桌面檢查、`ClipTyper.InputLab` 的實機輸入測試）、`eng/`（發佈設定、桌面檢查的共用部分、啟動量測、範本測試）、`starter/`（範本的起始程式）、`assets/icon/`（圖示原稿）。

### 設計原則

- **依賴反轉**：Core 只定義介面（`ITypingPlatform`、`IClipboard`、`IGlobalHotkeys` 等），實作在外層，由 `DesktopHost` 與 `Composition` 用 Microsoft.Extensions.DependencyInjection 組起來，啟動時檢查每個服務都建立得了。時間一律經由 `TimeProvider`，測試可以快轉時鐘。
- **狀態只有一份**：輸入的階段、進度與訊息由 `TypingService.Activity` 一次公布，主視窗與浮動提示都讀它；登入時啟動由 Windows 保存，程式每次都向系統查；名稱、著作權、授權與網址只寫在 `AppIdentity.props`，版號由 git tag 帶入，「關於」頁再從執行檔讀出來。
- **畫面只有版面**：`Views/` 沒有邏輯，只有繫結；顏色、字級、間距與動畫都來自設計系統。
- **ClipTyper 的擴充點**：新的輸入方式擴充 `InputMode` 與 `KeystrokePlanner`；新的打字平台實作 `ITypingPlatform`。頁面、設定與快捷鍵的加法見 [kit/README.md](kit/README.md)。

### 用它開新專案

這個儲存庫本身就是一個 `dotnet new` 範本。在根目錄安裝一次，之後一行指令就有一個能執行、測試與發版的新程式：

```powershell
dotnet new install .
dotnet new desktopkit --name MyApp --owner 你的GitHub帳號 --description "一句話說明"
```

新專案有首頁、設定頁、關於頁、全域快捷鍵、通知區域、登入時啟動與整套 CI，沒有任何 ClipTyper 的內容。下一步寫在新專案的 README。更新範本：拉下新版後再執行一次 `dotnet new install . --force`；已經產生的專案不會跟著改。

CI 的「Template」流程每次都會用範本做出一個新程式，建置、測試、發佈並實際操作它，所以範本不會和程式脫節。

## 開發

```powershell
dotnet build ClipTyper.slnx
dotnet test --solution ClipTyper.slnx
```

推送到 `main` 或開 pull request 時，CI 會在 Windows 上建置與測試，再到真正的桌面上檢查：打進記事本，中途點別的視窗再續打，每次停下時最多只少最後一個字（浮動提示會請使用者確認），補上再續打後內容一字不差，過程中焦點都留在記事本；以及登入時啟動、主題、「關於」頁與通知區域。淺色與深色的畫面在成品 `screenshots`，執行檔大小、啟動時間與記憶體寫在該次執行的摘要。

修改圖示時，編輯 `assets/icon` 裡的 SVG，再執行 `python assets/icon/build_ico.py`（需要 `pip install cairosvg pillow`）重新產生 `ClipTyper.ico`。視窗與工作列直接使用 exe 內的圖示，不需要另外設定；「關於」頁的圖示是 `App.xaml` 裡的向量圖 `AppIcon`，請照 `ClipTyper-256.svg` 一併修改。

測試使用 Microsoft Testing Platform（設定在 `global.json`）。專案設定了 `EnableWindowsTargeting`，因此在 Linux 也能建置與執行單元測試，但實際輸入只能在 Windows 上驗證。

### 發布新版本

每次發版由 GitHub Actions 的「Release」流程完成：在 Windows 上建置並跑完所有測試，產出帶有該版本號的兩個執行檔，再建立 GitHub Release，附上 `ClipTyper.exe`、`ClipTyper-framework-dependent.exe`、`SHA256SUMS.txt`、`THIRD-PARTY-NOTICES.txt` 與建置來源證明（artifact attestation）。版本說明開頭是 `.github/release-notes.md` 的下載指引，後面接著自動產生的、上一版之後合併的 PR 清單。

**從網頁或手機發版**（不需要 git）：

1. 到 GitHub 專案頁的 **Actions → Release**，按右側的 **Run workflow**。
2. 「Use workflow from」保持 `main`，在 version 欄輸入版號（例如 `1.0.2`），再按 **Run workflow**。
3. 建置和測試通過後，流程會在建置的那個 commit 建立 tag `v1.0.2`，並發布 Release。

版號已經存在、格式不對（例如 `1.0`），或不是從 `main` 執行時，流程會直接失敗，不會建置也不會建 tag。建置或測試失敗時也不會建 tag，修好並合併到 `main` 後，用同一個版號再執行一次即可。

**從 git 發版**：在 `main` 上推送 tag，效果相同。

```powershell
git checkout main
git pull
git tag v1.0.2
git push origin v1.0.2
```

推送的 tag 格式不對，或建置、測試失敗時，不會建立 Release；刪掉該 tag（`git tag -d v1.0.2`、`git push origin :refs/tags/v1.0.2`），修好後再推一次。

- 版號帶有預先發行版本字尾（例如 `1.1.0-beta.1`）時會標成「Pre-release」，不會成為「最新版」，「安裝與執行」裡的直接下載連結也不會指到它。
- 本機建置的執行檔版本是 `0.0.0-dev`；要在本機產出指定版本可執行 `.\publish.cmd -Version 1.0.2`。

## 授權

[Apache License 2.0](LICENSE)
