Glass Controls

Keyboard remapper for Roblox with a glass-style interface. It remaps your keys only while the game window is in the foreground; outside the game, your keyboard works normally.

<img width="1152" height="864" alt="Gemini_Generated_Image_v7vydav7vydav7vy" src="https://github.com/user-attachments/assets/14c23198-6468-4888-b46e-cb3f19520e16" />

Features
12 remappable actions: movement, actions, and camera controls.
Up to 12 independent profiles, each with a customizable name, duplicate, and delete options.
12 languages (ES, EN, PT, FR, DE, IT, RU, JA, KO, ZH, TR, AR). The language is selected on first launch and can be changed using the header chip.
F9 enables or pauses key remapping. F9 is reserved and cannot be assigned.
No macros: each physical key press produces exactly one key press in the game.
Remapping only works while Roblox is in the foreground.
Requirements
Windows 10 or 11, 64-bit.
.NET Framework 4.x (included with Windows).
Roblox Player. Windowed or borderless windowed mode is recommended.

No administrator permissions required. Does not modify Roblox files, inject DLLs, or install drivers.

How to Use
Run GlassControls.exe.
Select your language on the welcome screen.
Select a profile from the left-hand list or click New Profile.
Click the key you want to change in a row (for example, Forward).
Press the new key. The row will be marked as Custom.
Launch Roblox. The status changes to Live Remapping when the game is in focus.
Press F9 to pause or resume remapping at any time.

Changes are saved automatically. When you close and reopen the app, your active profile, key bindings, and language are preserved.

How It Works

The app installs a low-level keyboard hook (WH_KEYBOARD_LL). When a physical key matches an action in the active profile and Roblox is the foreground window, the key is intercepted and the corresponding key is sent to the game using SendInput with the hardware scan code, just like a real key press. If Roblox is not in focus, the key passes through untouched.

Foreground detection checks the PID of the foreground window against a cached list of Roblox processes. This cache is updated every two seconds by the UI thread. The hook callback does not enumerate processes or write to disk, ensuring it never runs out of time and Windows does not disable it.

Saved Data
Profiles: %APPDATA%\GlassControls\profiles.dat
Language: %APPDATA%\GlassControls\settings.dat

Deleting these files restores the default profiles (Classic, Left-Handed, Arrows) and prompts you to select a language again.

Building from Source

The project uses C# 5 and can be compiled with the csc compiler included with Windows. From the project directory, run:

bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe ^
  /out:GlassControls.exe /codepage:65001 /win32icon:src\app.ico ^
  /win32manifest:src\app.manifest /optimize+ ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /resource:src\FredokaOne-Regular.ttf,FredokaOne src\*.cs

Frequently Asked Questions
Windows SmartScreen warns you when opening the EXE. This is normal for an executable without a digital signature: click More info → Run anyway.
The status says "Roblox in Background". The game is running, but another window has focus. Switch back to Roblox and remapping will activate automatically.
A key doesn't work in the game. Try borderless windowed mode instead of exclusive fullscreen. Some overlays with their own keyboard hooks may interfere with key input; close them if the problem persists.
I want to restore the default settings. Close the app and delete %APPDATA%\GlassControls\profiles.dat.
