# DCFormaCalc - Android APK Download Guide

This guide explains how to get the DCFormaCalc APK onto your Android phone from GitHub.

---

## Option 1: Download from GitHub Releases (Recommended)

### For the Developer (You)

1. **Create a release** by pushing a version tag:
   ```bash
   git tag v0.1.0
   git push origin v0.1.0
   ```
   This triggers the GitHub Actions workflow which:
   - Builds the APK
   - Creates a GitHub Release with the APK attached
   - Publishes release notes automatically

2. **Or manually trigger a build** from GitHub:
   - Go to your repo → **Actions** → **Build Android APK**
   - Click **Run workflow** → select **Release** → **Run workflow**
   - Wait for completion (2-5 minutes)
   - Download the APK from the workflow run's **Artifacts** section

### For Your Phone

1. Open **GitHub in your phone's browser** (Chrome, Firefox, etc.)
2. Navigate to your repository: `https://github.com/<your-username>/IzracunajMe`
3. Tap **Releases** (on the right sidebar or under "≡" menu)
4. Tap the latest release (e.g., `v0.1.0`)
5. Tap **Assets** → **dcformacalc-android-Release.apk** (or similar name)
6. The APK will download
7. Open the downloaded file (via notification or Files app)
8. Tap **Install** (you may need to allow "Install unknown apps" for your browser)

---

## Option 2: Direct Artifact Download (No Release Needed)

If you don't want to create a release tag:

1. Go to **Actions** tab on GitHub (mobile browser works)
2. Tap the latest **Build Android APK** workflow run (green checkmark)
3. Scroll to **Artifacts** section at bottom
4. Tap `dcformacalc-android-Release` to download the ZIP
5. Extract the APK from the ZIP (use Files app or ZArchiver)
6. Install the APK

---

## Option 3: GitHub Pages (Host APK Directly)

For a permanent download link, you can enable GitHub Pages:

1. Repo Settings → **Pages** → Source: **GitHub Actions**
2. Add a workflow to deploy APK to Pages (see below)
3. Access at: `https://<username>.github.io/IzracunajMe/dcformacalc.apk`

### Example Pages Deploy Workflow (`.github/workflows/deploy-apk.yml`)

```yaml
name: Deploy APK to Pages

on:
  workflow_run:
    workflows: ["Build Android APK"]
    types: [completed]
    branches: [main]

permissions:
  contents: read
  pages: write
  id-token: write

jobs:
  deploy:
    runs-on: ubuntu-latest
    steps:
      - name: Download APK artifact
        uses: actions/download-artifact@v4
        with:
          name: dcformacalc-android-Release
          path: ./apk

      - name: Setup Pages
        uses: actions/configure-pages@v4

      - name: Upload artifact
        uses: actions/upload-pages-artifact@v3
        with:
          path: ./apk

      - name: Deploy to GitHub Pages
        id: deployment
        uses: actions/deploy-pages@v4
```

---

## Important Notes

### API Connection

**⚠️ IMPORTANT: App crashes on phone if API is unreachable!**

The app connects to an API backend. For **physical phone testing**, you have two options:

#### Option A: USB + adb reverse (Easiest, no config change needed)
```bash
# On your PC with phone connected via USB:
adb reverse tcp:5200 tcp:5200
```
Then the phone reaches your PC's API at `http://10.0.2.2:5200` (default config works).

#### Option B: Wireless (LAN IP) - Update appsettings.json
1. Find your PC's LAN IP: `ipconfig | findstr IPv4`
2. Edit `src/DCFormaCalc.Mobile/appsettings.json` (NOT Development.json):
   ```json
   { "ApiSettings": { "BaseUrl": "http://192.168.x.x:5200", "TimeoutSeconds": 10 } }
   ```
3. Push to GitHub (triggers rebuild) OR build locally:
   ```bash
   .\build-android-apk.bat
   ```
4. Download new APK from GitHub Actions artifacts

> **Note:** The app now loads `appsettings.json` first (for production/LAN), then falls back to `appsettings.Development.json` (for emulator). The default fallback is `http://10.0.2.2:5200` for emulator testing.

### Security Settings on Phone
- **Allow unknown apps**: Settings → Apps → Special access → Install unknown apps → Chrome/Files → Allow
- **Play Protect warning**: Tap "Install anyway" (your APK is unsigned/debug)

### Minimum Requirements
- Android 7.0 (API 24) or higher
- Internet permission (for API calls)

---

## Troubleshooting

| Issue | Solution |
|-------|----------|
| "App not installed" | Enable "Install unknown apps" for your browser |
| "Parse error" | Phone Android version < 7.0, or corrupt download |
| App opens but no data | API not reachable — check `adb reverse` or LAN IP config |
| White screen / crash | Check logcat: `adb logcat -s DCFormaCalc` |

---

## Quick Commands Reference

```bash
# Local build & install (from project root)
.\run-android-emulator.bat

# Manual adb install (if you have APK)
adb install -r path/to/dcformacalc.apk

# Reverse proxy for phone testing
adb reverse tcp:5200 tcp:5200

# View device logs
adb logcat -s DCFormaCalc:* *:E
```