# DesktopKit 的規則

先讀 `kit/README.md`：分層、擴充方式與設計系統。

- 指令：`dotnet build`、`dotnet test`、`./publish.ps1`。WPF 的測試與桌面檢查只能在 Windows 執行；Linux 上可以建置。
- 依賴只往內指。`kit/` 裡不能出現任何一個程式的名稱或功能。
- 直接改成對的樣子，不加相容層，也不留用不到的程式。同一件事只寫在一個地方。
- 畫面沒有邏輯，只有繫結。顏色用 `Brush.*`，間距、字級、圓角用 `Tokens.xaml`，文字放在 `.resx`。
- 時間用 `TimeProvider`；外界（檔案、Win32、瀏覽器）一律經過 Core 的介面。
- 警告就是錯誤。註解寫原因，不寫程式已經說明的事。
- 程式碼、註解與 commit 訊息用英文；介面文字與文件用繁體中文。
