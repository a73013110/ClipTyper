# StarterApp

一句話說明這個程式做什麼。

## 從這裡開始

這個專案由 DesktopKit 範本產生，已經可以執行、測試與發版。

1. 看一眼 `AppIdentity.props`：名稱、說明、著作權、網址與授權。授權換成別的時，`LICENSE` 也要一起換。
2. 把 `src/StarterApp.App/StarterApp.ico` 與 `App.xaml` 裡的 `AppIcon` 換成自己的圖示。
3. 把首頁（`HomeViewModel`、`HomeView`）換成你要做的事。加頁面、設定與快捷鍵的方法在 [kit/README.md](kit/README.md)。
4. 改寫這份 README 與 `.github/release-notes.md`。

## 開發

需要 Windows 與 [.NET 10 SDK](https://dotnet.microsoft.com/download)。

```powershell
dotnet run --project src/StarterApp.App
dotnet test
.\publish.cmd
```

`publish.cmd` 在 `publish` 資料夾產出單一執行檔 `StarterApp.exe`，內含 .NET 與 Windows App SDK 的執行環境，在 Windows 10 1809 以上或 Windows 11（x64）直接執行。介面是 WinUI 3，要在 Windows 上建置。

推送到 `main` 或開 pull request 時，CI 會建置、測試、在真正的桌面上操作程式並截圖，還會量啟動時間。發版時到 GitHub 的 **Actions → Release** 輸入版號，或推送 `v1.2.3` 這樣的 tag。

設定存在 `%APPDATA%\StarterApp\settings.json`，錯誤紀錄在 `%LOCALAPPDATA%\StarterApp\logs\app.log`。
