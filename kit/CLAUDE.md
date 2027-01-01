# 在 DesktopKit 專案裡寫程式

分層、設計原則、擴充方式、設計系統與測試都在這裡，以它為準：

@README.md

- 指令：`dotnet build`、`dotnet test`、`./publish.ps1`。介面是 WinUI 3，它的 XAML 編譯器、測試與桌面檢查只能在 Windows 執行；Linux 上只能建置與測試 Core、Presentation 這些不碰 UI 的專案。
- 警告就是錯誤。規則寫在 `.editorconfig` 與 `Directory.Build.props`；要排除一條時，在那裡寫明原因，不要在程式裡個別關掉。
- 註解寫原因，不寫程式已經說明的事。
- 程式碼、註解與 commit 訊息用英文；介面文字與文件用繁體中文。
