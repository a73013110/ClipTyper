# 在 DesktopKit 專案裡寫程式

分層、設計原則、擴充方式、設計系統與測試都在這裡，以它為準：

@README.md

- 指令：`dotnet build`、`dotnet test`、`./publish.ps1`。畫面的測試用 Avalonia 的無畫面平台，Linux 上也能執行；用到 Win32 的測試與桌面檢查只能在 Windows 執行。
- 警告就是錯誤。規則寫在 `.editorconfig` 與 `Directory.Build.props`；要排除一條時，在那裡寫明原因，不要在程式裡個別關掉。
- 註解寫原因，不寫程式已經說明的事。
- 程式碼、註解與 commit 訊息用英文；介面文字與文件用繁體中文。
