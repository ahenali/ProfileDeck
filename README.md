# ProfileDeck

Open several Google Chrome profiles at once, one at a time, so your PC isn't hit with all of them together.

## Use
1. Put `ProfileDeck.exe` and `ProfileDeckSetup.exe` in one permanent folder.
2. Run **ProfileDeckSetup**, tick your profiles and press **Save**. This adds a desktop shortcut.
3. From then on, click the **ProfileDeck** shortcut. It opens your saved profiles and closes.

## How it limits lag
- Windows open one by one, with a delay you choose (1–30 seconds).
- Before each one it checks free RAM and stops if less than 1 GB is left.

This lowers the load spike. It can't limit what Chrome uses after opening, so heavy tabs can still slow a PC. Turning on Memory Saver in Chrome (Settings > Performance) helps.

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
