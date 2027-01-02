# ClipTyper

@kit/CLAUDE.md

- 產品行為、設定與疑難排解寫在 README.md；改了行為就一起改。
- 打字的規則不能破壞：不漏字、不送出 Ctrl／Alt／Win、浮動提示永遠不取得焦點。改了 `Typing/` 或按鍵的送法，要手動執行 GitHub Actions 的「Input lab」。
- 舊的設定檔必須讀得懂：`AppSettingsTests` 有一份舊版寫出的檔案。
- 這個儲存庫也是 `dotnet new desktopkit` 的範本。範本由 `kit/`、`eng/`、共用的測試與流程，加上 `starter/` 組成；清單在 `.template.config/template.json`。在根目錄新增要共用的檔案時，也加進那份清單。範本引擎會改寫 MSBuild 檔裡的 `Condition`，所以 `kit/` 列在 `copyOnly`，原樣複製。`eng/Test-Template.ps1` 會做出一個新程式並整個跑過一次。
