# ProfileDeck

Open several Google Chrome profiles at once, one at a time, so your PC isn't hit with all of them together.

## Use
1. Put `ProfileDeck.exe` and `ProfileDeckSetup.exe` in one permanent folder.
2. Run **ProfileDeckSetup**, tick your profiles and press **Save**.
3. From then on, run **ProfileDeck**. It opens your saved profiles and closes. Pin it to Start or the taskbar for one-click access.

## Why antivirus or EDR may flag it
ProfileDeck reads Chrome's profile list and launches `chrome.exe` with a profile argument — the same pattern used by some Chrome session-stealing malware, so heuristic scanners sometimes flag unsigned tools that do this. The code has no network access, no shell/COM automation, and does nothing beyond what's described above; you can read all of it in `src/Program.cs`. If your antivirus removes it:
- Build it yourself with `build.bat` rather than using the downloaded release.
- Report it as a false positive to your antivirus vendor (for Windows Security: [microsoft.com/wdsi/filesubmission](https://www.microsoft.com/wdsi/filesubmission)).
- On a work PC, ask your IT admin to allow it — managed EDR tools are usually controlled centrally, not by the user.

## Requirements
Windows 10 or 11 and Google Chrome. No installer.

The exes are unsigned, so SmartScreen may warn: click **More info > Run anyway**, or build from source with `build.bat`. Windows 11 Smart App Control can block unsigned apps with no override.

## Build
Run `build.bat`. It uses the C# compiler included with Windows.

## Release
    git tag v1.0.0
    git push origin v1.0.0

GitHub Actions builds the exe and attaches it to the release.

## Privacy
Reads profile names and emails from Chrome's `Local State` file. No network access. Settings are stored in `%APPDATA%\ProfileDeck`.

Not affiliated with Google.
