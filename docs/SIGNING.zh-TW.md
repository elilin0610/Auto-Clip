# 程式碼簽章

[English](SIGNING.md)

有了簽章，別人（以及 Smart App Control）才能在不關閉 SAC 的情況下信任 `ApexHighlighter.App.exe`、`apexhl.exe` 和專案的 `.dll`。即使透過微軟簽過章的 `dotnet.exe` 啟動，Windows Code Integrity 仍會逐檔檢查 CoreCLR 載入的未簽章 `.dll`，因此 `dotnet ...\apexhl.dll` 或重新組建的 `.dll` 依然可能被 `0x800711C7` 擋下；要穩定通過 SAC，必須使用受信任 CA 簽發的簽章。

**目前狀態：** 本專案尚未取得程式碼簽章憑證，因此現階段的發佈檔皆為**未簽章**（仍會附上 `SHA256SUMS.txt`）。

申請憑證（或向 SignPath Foundation 提交開源簽章申請）需由維護者本人操作；本 repo 的打包與發佈腳本已先預留好對應結構，待核准後即可接上。

## 怎麼選

| 方式 | 費用 | 誰能申請 | 在這裡怎麼簽 |
|---|---|---|---|
| Azure Artifact Signing（舊名 Trusted Signing） | 約每月 US$9.99 | 組織：美國、加拿大、歐盟、英國；個人：只有美國、加拿大（2026-11 時）。**台灣目前還不能用。** | CI：`.github/workflows/release.yml` |
| 向憑證商買 OV 程式碼簽章憑證（例如 DigiCert、Sectigo、SSL.com、Certum） | 約每年 US$150–300 | 大多數國家的個人和公司，包含台灣 | 在本機插 USB token 簽：`scripts/package.ps1 -CertThumbprint ...`，或用憑證商的雲端簽章服務 |
| SignPath Foundation | 免費 | 符合條件的開源專案（公開 repo、OSI 授權） | 用他們代管的流程（見 signpath.org） |
| 自簽憑證 | 免費 | 任何人 | **沒有用**：SAC 和其他電腦都不信任 |

資料來源：微軟〈Code signing options for Windows app developers〉（learn.microsoft.com/windows/apps/package-and-deploy/code-signing-options），2026-11-27 查詢。開放的國家會變動，付款前請再確認一次。

注意：
- Smart App Control 看的是「受信任 CA 簽發的有效簽章」。新的發行者剛開始被下載時，SmartScreen 可能還是會警告，持續用同一個身分簽章，累積信譽後就會消失。
- 從 2023 年起，OV 憑證的私鑰必須放在硬體 token 或雲端 HSM 裡，所以不能存成 GitHub secret。

## 方式 A：在 CI 用 Azure Artifact Signing

1. 在 Azure 入口網站建立 Artifact Signing 帳戶，完成身分驗證，建立憑證設定檔（Public Trust）。
2. 建立 app registration（或使用者指派的受控識別），加上這個 GitHub repo 的 federated credential，並在帳戶上給它「Artifact Signing Certificate Profile Signer」角色（舊名「Trusted Signing Certificate Profile Signer」）。這是 OpenID Connect，GitHub 裡不存任何密碼或 client secret。
3. 在 GitHub：Settings > Secrets and variables > Actions：
   - Secrets：`AZURE_CLIENT_ID`、`AZURE_TENANT_ID`、`AZURE_SUBSCRIPTION_ID`
   - Variables：`SIGNING_MODE` = `artifact-signing`、`ARTIFACT_SIGNING_ENDPOINT`（例如 `https://eus.codesigning.azure.net/`）、`ARTIFACT_SIGNING_ACCOUNT`、`ARTIFACT_SIGNING_PROFILE`
4. 推一個標籤，例如 `v0.3.0`。流程會跑測試、publish、只簽本專案自己的 `.exe`／`.dll`、逐一檢查簽章、壓縮、寫出 `SHA256SUMS.txt`，再建立 GitHub Release。

流程裡用的是 `azure/trusted-signing-action@v0`。如果微軟把它改名成 Artifact Signing，改那一行就好。

## 方式 B：OV 憑證 + USB token（台灣可用）

1. 購買 OV 程式碼簽章憑證，完成憑證商的驗證。憑證商會寄 USB token，或給你雲端簽章服務的帳號。
2. 安裝 Windows SDK（裡面有 `signtool.exe`）和 token 的驅動程式，插上 token，查憑證指紋：`Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert`。
3. 組建、簽章、壓縮、算雜湊：
   ```powershell
   powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts\package.ps1 -Version 0.3.0 -CertThumbprint <指紋>
   ```
4. 把 `out\release\*.zip` 和 `out\release\SHA256SUMS.txt` 上傳到 GitHub Release。

如果憑證商提供的是雲端簽章而不是 token，就照它的 signtool 或 GitHub Action 說明，在 `package.ps1 -PublishOnly` 和 `package.ps1 -PackOnly` 之間簽 `out\publish`。

## 方式 C：SignPath Foundation（開源專案免費）

本專案已採用 MIT 授權，符合 SignPath Foundation 的開源授權條件。

1. 將 GitHub repo 設為公開，並先發佈至少一個初始 Release（例如在未設定 `SIGNING_MODE` 時推一個 `v0.1.0` 標籤，`.github/workflows/release.yml` 會先產出含 `SHA256SUMS.txt` 的未簽章 GitHub Release）。
2. 到 [signpath.org](https://signpath.org/) 提交開源專案申請（審核通常約 1 週）。
3. 核准後，在 SignPath 設定信任本 repo 的 GitHub Actions 流程，將 SignPath 簽章步驟接進 `.github/workflows/release.yml`，並依 SignPath 規定在 README 補上免費簽章聲明與隱私說明。
4. 注意：
   - 簽出來的數位簽章發行者會顯示為 **SignPath Foundation**。
   - SignPath 用於 CI 正式發佈版簽章，不適用於本機開發時 `dotnet build` 產出的暫時檔。

## 核對下載檔（給使用者）

```powershell
Get-FileHash .\ApexHighlighter-0.3.0-app.zip -Algorithm SHA256
```

結果要和同一個 Release 的 `SHA256SUMS.txt` 裡那一行相同。有簽章的版本，在 `ApexHighlighter.App.exe` 按右鍵 > 內容 > 數位簽章，應該看得到發行者。
