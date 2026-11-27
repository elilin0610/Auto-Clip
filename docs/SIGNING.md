# Code signing

[繁體中文](SIGNING.zh-TW.md)

Signing is what lets people (and Smart App Control) trust `ApexHighlighter.App.exe`, `apexhl.exe`, and their `.dll` files without turning SAC off. Even when launched through Microsoft-signed `dotnet.exe`, Windows Code Integrity still evaluates unsigned `.dll` assemblies loaded by CoreCLR—so running `dotnet ...\apexhl.dll` or rebuilt `.dll` files can still be blocked with `0x800711C7`. Trusted CA signing is the reliable solution.

**Current status:** This project does not have a code signing certificate yet, so current releases are **unsigned** (they still ship with `SHA256SUMS.txt`).

Getting a certificate (or applying to SignPath Foundation) has to be done by the maintainer. The build and packaging scripts in this repo are prepared for once signing is set up.

## Which option fits

| Option | Cost | Who can get it | How it signs here |
|---|---|---|---|
| Azure Artifact Signing (formerly Trusted Signing) | about US$9.99/month | Organizations in the USA, Canada, EU, UK. Individuals in the USA and Canada only (as of 2026-11). **Not yet available in Taiwan.** | CI: `.github/workflows/release.yml` |
| OV code signing certificate from a CA (for example DigiCert, Sectigo, SSL.com, Certum) | about US$150–300/year | Individuals and companies in most countries, including Taiwan | Locally with the USB token: `scripts/package.ps1 -CertThumbprint ...`, or the CA's cloud signing service |
| SignPath Foundation | free | Open-source projects that meet their rules (public repo, OSI license) | Their managed pipeline (see signpath.org) |
| Self-signed certificate | free | anyone | **Does not help**: SAC and other PCs do not trust it |

Source: Microsoft, "Code signing options for Windows app developers" (learn.microsoft.com/windows/apps/package-and-deploy/code-signing-options), checked 2026-11-27. Availability changes, so check it again before paying.

Notes:
- A valid signature from a trusted CA is what Smart App Control looks for. SmartScreen may still warn on the first downloads of a new publisher until reputation builds; that is expected and goes away with consistent signing.
- Since 2023 the private key of an OV certificate must live on a hardware token or cloud HSM, so it cannot be stored as a GitHub secret.

## Option A: Azure Artifact Signing in CI

1. In the Azure portal, create an Artifact Signing account, finish identity validation, and create a certificate profile (Public Trust).
2. Create an app registration (or user-assigned managed identity) with a federated credential for this GitHub repo, and give it the "Artifact Signing Certificate Profile Signer" role (older name: "Trusted Signing Certificate Profile Signer") on the account. This uses OpenID Connect, so no password or client secret is stored in GitHub.
3. In GitHub: Settings > Secrets and variables > Actions:
   - Secrets: `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`
   - Variables: `SIGNING_MODE` = `artifact-signing`, `ARTIFACT_SIGNING_ENDPOINT` (for example `https://eus.codesigning.azure.net/`), `ARTIFACT_SIGNING_ACCOUNT`, `ARTIFACT_SIGNING_PROFILE`
4. Push a tag such as `v0.3.0`. The workflow tests, publishes, signs only this project's own `.exe`/`.dll` files, checks every signature, zips, writes `SHA256SUMS.txt` and creates the GitHub Release.

The workflow uses `azure/trusted-signing-action@v0`. If Microsoft has renamed it to match "Artifact Signing", update that one line.

## Option B: OV certificate on a USB token (works in Taiwan)

1. Buy an OV code signing certificate and complete the CA's validation. The CA ships a USB token, or gives you access to its cloud signing service.
2. Install the Windows SDK (for `signtool.exe`) and the token's driver, plug in the token, and find the certificate thumbprint: `Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert`.
3. Build, sign, zip and hash:
   ```powershell
   powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts\package.ps1 -Version 0.3.0 -CertThumbprint <thumbprint>
   ```
4. Upload `out\release\*.zip` and `out\release\SHA256SUMS.txt` to a GitHub Release.

If the CA offers cloud signing instead of a token, follow its signtool or GitHub Action instructions and sign `out\publish` between `package.ps1 -PublishOnly` and `package.ps1 -PackOnly`.

## Option C: SignPath Foundation (free for open-source projects)

This repository is MIT-licensed, which meets SignPath Foundation's open-source license requirement.

1. Make the GitHub repository public and publish at least one initial release (for example, push tag `v0.1.0` with `SIGNING_MODE` unset; `.github/workflows/release.yml` will create the unsigned GitHub Release with `SHA256SUMS.txt`).
2. Apply at [signpath.org](https://signpath.org/) (review typically takes about 1 week).
3. Once approved, configure your SignPath project/signing policy to trust this repository's GitHub Actions workflow, add the SignPath signing step to `.github/workflows/release.yml`, and include SignPath's required code-signing attribution and privacy statement in the README.
4. Notes:
   - Signed releases show **SignPath Foundation** as the publisher.
   - SignPath signs official CI releases (not local dev builds from `dotnet build`).

## Checking a download (for users)

```powershell
Get-FileHash .\ApexHighlighter-0.3.0-app.zip -Algorithm SHA256
```

The hash must match the line in `SHA256SUMS.txt` from the same release. For a signed build, right-click `ApexHighlighter.App.exe` > Properties > Digital Signatures should show the publisher.
