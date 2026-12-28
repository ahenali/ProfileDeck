# ProfileDeck

Open several Google Chrome profiles at once.

It can get annoying to open multiple chrome profiles manually one after another. This program helps you open up all your chrome profiles with ease.

## Use
1. Put `ProfileDeck.exe` and `ProfileDeckSetup.exe` in one permanent folder.
2. Run **ProfileDeckSetup**, tick your profiles and press **Save**.
3. From then on, run **ProfileDeck**. It opens your saved profiles and closes. Pin it to Start or the taskbar for one-click access.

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
