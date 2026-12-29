# UsageBar

English | [한국어](README.md)

A small unofficial program that keeps your Claude Code subscription usage (5-hour and 7-day limit usage) on the Windows taskbar.

![UsageBar on the taskbar (left: dark taskbar, right: light taskbar)](docs/images/preview.png)

> **This is an unofficial program.** It is a personal project, not affiliated with, made by, or endorsed by Anthropic. "Claude" and "Claude Code" are trademarks of Anthropic; this project uses the names only to describe what it works with.

## Contents

- [Requirements](#requirements)
- [Install](#install)
- [Update](#update)
- [What it shows](#what-it-shows)
- [Usage](#usage)
- [Connecting the statusline in detail](#connecting-the-statusline-in-detail)
- [Manual setup](#manual-setup)
- [Settings file (config.json)](#settings-file-configjson)
- [Policy and privacy](#policy-and-privacy)
- [Known limitations](#known-limitations)
- [Troubleshooting](#troubleshooting)
- [Uninstall](#uninstall)
- [Build it yourself](#build-it-yourself)
- [License](#license)

## Requirements

- **Windows 10 22H2 or Windows 11 22H2 or later**, 64-bit (x64). ARM64 is not supported.
- **Claude Code signed in with a subscription account** (Pro, Max, and so on). With API keys, Bedrock, and similar, Claude Code does not provide usage values, so it shows `N/A`.
- **Git for Windows (Git Bash).** On Windows, Claude Code runs the statusline with Git Bash if it is installed and with PowerShell otherwise, and UsageBar supports only the Git Bash case. If searching for "Git Bash" in the Start menu finds it, it is installed. If not, install it from [git-scm.com](https://git-scm.com/).
- .NET Framework 4.8 is built into Windows 10/11, so there is nothing else to install. No administrator rights needed.

## Install

There is no installer. Put the single file `UsageBar.exe` in a folder and run it.

### 1. Download

On [Releases](https://github.com/NasKim311/code-usage-taskbar/releases), expand **Assets** of the latest version and download `UsageBar.exe`. It goes to your browser's Downloads folder.

- If the file name changed to something like `UsageBar (1).exe`, right-click it → **Rename** (F2) and change it back to `UsageBar.exe`. **It cannot be connected under another name.**
- If your browser warns that the file "is not commonly downloaded", choose to **Keep** the file from the menu (…) next to the warning. The warning appears because it is a new, unsigned file.
- **Do not open the file from the browser right away**; move it in step 2 below first, then run it. If you already ran it, right-click the mini window → **Exit**, then move it.
- `SHA256SUMS.txt` next to it is for checking the download. Checking before you run it is recommended; see [Check the download (recommended)](#check-the-download-recommended) below.

### 2. Move it to a folder

It runs from any folder, but moving it later means reconnecting, so this folder is recommended from the start:

```
%LOCALAPPDATA%\Programs\UsageBar
```

This is usually `C:\Users\<you>\AppData\Local\Programs\UsageBar`.

1. Open File Explorer, type `%LOCALAPPDATA%\Programs` in the address bar at the top, and press Enter (typing it in the `Win + R` box works too). If it says the `Programs` folder does not exist, open `%LOCALAPPDATA%` and create a `Programs` folder in it first.
2. Right-click an empty area → **New → Folder** and name it `UsageBar`.
3. Drag `UsageBar.exe` from the Downloads folder into this `UsageBar` folder. You do not need to move `SHA256SUMS.txt`.

- `AppData` is a hidden folder, so it may not appear if you browse to it. Typing it in the address bar is easiest. To browse to it, turn on **View → Show → Hidden items** in File Explorer (on Windows 10, **Hidden items** on the **View** tab).
- It cannot be connected from a folder path containing `$` or `` ` ``.

### 3. Run it

1. Double-click `UsageBar.exe` in the `UsageBar` folder.
2. It is not code-signed, so a **"Windows protected your PC"** window may appear. Click **More info**, then **Run anyway**. If you would rather not, you can [build it yourself](#build-it-yourself).
3. On the first run, a **"Connect the Claude Code statusline?"** window appears.
   - **Connect** shows a confirmation of what will change in the Claude Code settings file (`settings.json`). When you confirm, it makes a backup and then changes it ([details](#connecting-the-statusline-in-detail)).
   - **Later** changes nothing. You can connect later by right-clicking the mini window and choosing **Connect statusline**.
   - The **"Start with Windows"** check box at the bottom is on by default and applies whichever button you press, even if you just close the window. Turn it off first if you do not want it.
   - If this window does not appear, see [The first-run window does not appear](#the-first-run-window-does-not-appear).

### 4. Check it

A mini window appears just left of the clock on the taskbar. At first it shows `5h --` / `7d --`; ask Claude Code something and, after the response, the usage appears. Running Claude Code sessions pick up the change right away.

### Check the download (recommended)

`SHA256SUMS.txt` holds the fingerprint (SHA256 hash) of the `UsageBar.exe` built on GitHub. If the value you compute for your download matches it, the file is the same one, not corrupted or changed on the way. Checking before you run it is recommended. Skipping it does not affect running.

1. In the File Explorer address bar of the folder that has `UsageBar.exe` (the Downloads folder, or the `UsageBar` folder if you already moved it), type `cmd` and press Enter. A Command Prompt opens in that folder.
2. Type:

   ```
   certutil -hashfile UsageBar.exe SHA256
   ```

3. Compare the 64-character value with the one in `SHA256SUMS.txt` (opens in Notepad). The `*UsageBar.exe` after it is just the file name. If they differ, do not run it; download it again.

The value differs for each version, so compare the two files from the same release.

## Update

Just replace the exe in the same folder with the new version. The path stays the same, so you do not need to reconnect or turn on Start with Windows again, and your settings and backups stay.

1. Right-click the mini window → **Open program folder** to open the folder that has the exe (on an older version without this item, open the folder yourself).
2. Right-click the mini window → **Exit**. A running exe cannot be overwritten.
3. Download the new `UsageBar.exe` and overwrite the old file in the folder you opened. If the downloaded file is named `UsageBar (1).exe`, rename it to `UsageBar.exe` first, then move it and choose **Replace the file in the destination** if asked.
4. Run `UsageBar.exe`. Right-click → **About** shows the current version.

There are no automatic updates. Check [Releases](https://github.com/NasKim311/code-usage-taskbar/releases) for new versions.

## What it shows

A mini window sits in the free space just left of the notification area (clock) on the taskbar of every monitor. It picks a spot that does not overlap taskbar icons. On other monitors it appears when "Show my taskbar on all displays" is on in Windows Settings.

```
┌──────────────────────────────────┐
│ 5h 68%      1h20m │ 7d       41% │   ← 5-hour usage · time until reset │ 7-day usage
│ ━━━━━━━━━━━━░░░░░ │ ━━━━━━░░░░░░ │
└──────────────────────────────────┘
```

- **Colors:** normally the 5-hour limit is blue and the 7-day limit is green. From 80% (`thresholds.danger`) a limit turns amber, and at 100% it turns red with a lock icon at the far left (the narrow form has no lock icon). The color of the whole mini window follows the worse of the two limits. A limit whose reset time has passed and has no new value yet shows gray `0%`.
- **Usage:** a whole number with the fraction dropped. It shows `100%` only when the limit is really used up.
- **Time left:** rounded down, such as `<1m`, `42m`, `1h20m`, `3d4h`. The mini window shows the time left only for the 5-hour limit; see the tooltip or panel for the 7-day limit.
- **When space is short:** it shrinks to a two-line medium form, then to a narrow form with two vertical bars and only the 5-hour usage. If there is still no room, it hides on that taskbar (other taskbars are not affected).
- **Tooltip (hover):**

  ```
  5-hour limit          68% (1h20m)
  Resets                    3:00 PM
  7-day limit            41% (3d4h)
  Resets             Fri 12/18 9:00 AM
  ──────────────────────────────────
  Last updated: 3 min ago
  ```

- **Panel (left-click):** clicking the mini window opens a usage panel above it (below it if the taskbar is at the top of the screen). It shows the usage and time left for both limits, reset times, the last update, the current state (Normal, Caution, Near limit, Paused, and so on), and any notice. Click the mini window again, click outside, or press Esc to close it.
- **Old values:** 30 minutes (`staleMinutes`) after the last update, the whole mini window is dimmed to half (only when there are usage values).
- **No values:** before connecting or before the first response it shows `5h --` / `7d --`. Where subscription usage is not provided, such as API keys or Bedrock, it shows `5h N/A` / `7d N/A`. The tooltip and panel say why.
- **Language:** menus, tooltips, the panel and dialogs are in Korean if the Windows display language is Korean, and in English otherwise. The mini window text (`5h`, `7d`, `m`·`h`·`d`, `N/A`) is the same in both.

## Usage

**Left-click** the mini window to open the [panel](#what-it-shows), or **right-click** it to open the menu. The gear button at the bottom of the panel also opens the menu.

| Menu | What it does |
|---|---|
| Connect statusline / Disconnect statusline / Reconnect statusline | Only the one that fits the current state is shown ([details](#connecting-the-statusline-in-detail)) |
| Start with Windows | When checked, it runs when you sign in. If you disabled it in Task Manager, the check mark shows that too |
| Open settings file | Opens [`config.json`](#settings-file-configjson) in its default editor (Notepad if none) |
| Reset display | Deletes the stored usage. New values show from the next response. **Use it after switching accounts with `/login` in Claude Code** |
| Open data folder | Opens `%LOCALAPPDATA%\UsageBar` |
| Open program folder | Opens the folder of the running `UsageBar.exe` with the file selected. Handy when updating |
| About | Version, repository address, and the note about moving the exe |
| Uninstall UsageBar… | Disconnects the statusline, turns off Start with Windows, and deletes the data folder (including settings backups) in one go ([details](#uninstall)) |
| Exit | Closes UsageBar |

**Opening the menu when the mini window is hidden:** run `UsageBar.exe` again. The running UsageBar opens the menu at the mouse position (the second one exits right away).

## Connecting the statusline in detail

UsageBar shows the usage values that Claude Code passes to the statusline command. So UsageBar has to be added to `statusLine` in the Claude Code settings file (`settings.json`). **Connect** in the first-run window or **Connect statusline** in the menu lets UsageBar do this for you.

- **Target file:** `%USERPROFILE%\.claude\settings.json`, or `settings.json` in the `CLAUDE_CONFIG_DIR` folder if that environment variable is set.
- **Confirmation:** it shows the full path of the target file, the current command, and the new command, and changes nothing until you confirm.
- **What changes:**
  - If there was no statusline, UsageBar becomes the statusline. It shows one line such as `5h 81% · 7d 59%`.

    ```json
    "statusLine": { "type": "command", "command": "\"C:/Users/<you>/AppData/Local/Programs/UsageBar/UsageBar.exe\" --statusline" }
    ```

  - If there is already a statusline command, UsageBar is put **in front of** it. Your statusline still shows as before. Other entries such as `padding` are kept.

    ```
    { "C:/Users/<you>/AppData/Local/Programs/UsageBar/UsageBar.exe" --tee || cat; } | <original command>
    ```

    UsageBar passes its input unchanged to the original command. If the exe cannot run because it was deleted or moved, `|| cat` passes the input instead, so your statusline keeps working (only the usage updates stop).
- **Backups:** before any change it makes a backup in `%LOCALAPPDATA%\UsageBar\backups\`.
  - `settings.json.original`: the file as it was before the first connection. Kept until you [uninstall](#uninstall) from the menu.
  - `settings.json.YYYYMMDD-HHmmss`: a backup for each connect and disconnect. Only the latest 10 are kept.
- No notification appears after connecting. If no values are saved yet, the tooltip changes to "Connected — shown after Claude Code gets a response", and values appear after Claude Code's next response.
- When the file is rewritten, JSON formatting (2-space indentation, number notation, escapes, duplicate keys) may be normalized. The values mean the same.

**Disconnect:** right-click → **Disconnect statusline**. It removes only the part it added and restores the original command (if the statusline only ran UsageBar, the `statusLine` entry is removed). If you edited the original command part while connected, your edits stay. A backup is made before disconnecting too.

**Reconnect:** if you move the exe to another folder (or, if you copied it, delete the old file and run UsageBar again), settings.json still has the old path. The tooltip then shows "Reconnect needed" and the menu shows **Reconnect statusline**, which updates the path to the current location. If Start with Windows was on, **Start with Windows** in the menu also shows as off because the registry still has the old path; turn it on again. See [By hand](#by-hand) for what to do before moving it.

**When it does not connect automatically** (it shows a message and changes nothing):

- Git for Windows (Git Bash) was not found. If you installed it somewhere other than the default location, add `CLAUDE_CODE_GIT_BASH_PATH` to settings.json as described in [Tell Claude Code where Git Bash is](#tell-claude-code-where-git-bash-is) and connect again.
- settings.json is not valid JSON or not UTF-8 (including loose JSON such as single quotes, and an empty file), contains a value UsageBar cannot write back unchanged (such as a lone `\uD800`), or it cannot be opened because another program is using it or access is denied.
- The original command chains commands (`&&`, `||`, `;`, `&`, `|`, newline).
- The original command uses syntax UsageBar cannot check (`$(`, `${`, backtick, `$'`, `#`).
- The original command starts with `time` or `!` (they only work at the very start of a command, so putting UsageBar in front of it would break it; the manual setup form below works).
- `statusLine` is not an object, has a `type` other than `command`, or the command is empty.
- The exe path contains `$`, `` ` `` or an unusable character (exit UsageBar, move it to another folder and run it again; if you turned on Start with Windows, turn it on again from the menu).
- The exe file name is not `UsageBar.exe` (exit UsageBar, rename it and run it again; if you turned on Start with Windows, turn it on again from the menu).
- The path in the `CLAUDE_CONFIG_DIR` environment variable is not valid (it must be a full path starting with `C:\…` or `\\server\…`; `~` and relative paths are not supported).

## Manual setup

If automatic connection was refused, you can edit `settings.json` yourself. Copy the file first. If it was refused because of the exe path (`$` or `` ` ``) or file name, fix that instead of setting it up by hand. Writing it by hand anyway leaves usage not updating or the connection unrecognized.

> This also **needs Git Bash**. Without Git Bash, Claude Code runs the statusline in PowerShell, where the form below is a syntax error and breaks the statusline. If it was refused because Git Bash was not found, see [Tell Claude Code where Git Bash is](#tell-claude-code-where-git-bash-is) first.

1. Write the path of `UsageBar.exe` with **forward slashes (`/`)**, for example `C:/Users/<you>/AppData/Local/Programs/UsageBar/UsageBar.exe`. Git Bash treats unquoted backslashes differently.
2. Wrap the original command in `{ ` and `; }`, and put UsageBar in front of it.

   ```
   { "<exe path>" --tee || cat; } | { <original command>; }
   ```

   Remove any `;`, `&`, newline, or `#` comment **at the end of** the original command before wrapping it. Otherwise they clash with the `; }` after it, or the comment swallows the `; }`, and the command breaks. Write the front part `{ "<exe path>" --tee || cat; } | ` exactly as above, spaces included, so UsageBar recognizes it as connected.

3. Inside a JSON string, write double quotes as `\"`. For example, if the original command is `node a.js && node b.js`:

   ```json
   "statusLine": {
     "type": "command",
     "command": "{ \"C:/Users/<you>/AppData/Local/Programs/UsageBar/UsageBar.exe\" --tee || cat; } | { node a.js && node b.js; }"
   }
   ```

4. Claude Code reloads the file when you save it. UsageBar recognizes this form as connected, and **Disconnect statusline** in the menu leaves just `{ node a.js && node b.js; }`.

### Tell Claude Code where Git Bash is

If Git Bash is installed somewhere other than the default location, put its path in `env` in settings.json. This helps in two cases:

- UsageBar could not find Git Bash and refused to connect: add the path, then choose **Connect statusline** in the menu again. UsageBar reads this value first too.
- UsageBar found Git Bash but Claude Code did not: the statusline runs in PowerShell and breaks. Adding the path fixes it.

Add the line below inside `env` (adjust the path to your installation). If `env` already exists, add just the line inside it; do not create a second `"env"`. If there is no `env`, create one as `"env": { … }`.

```json
"CLAUDE_CODE_GIT_BASH_PATH": "C:\\Program Files\\Git\\bin\\bash.exe"
```

## Settings file (config.json)

`%LOCALAPPDATA%\UsageBar\config.json`. **Open settings file** in the menu opens it, and changes apply as soon as you save, without restarting.

```json
{
  "language": "auto",
  "thresholds": { "warn": 50, "danger": 80 },
  "staleMinutes": 30,
  "offsetX": 0
}
```

| Key | Meaning | Allowed values | Default |
|---|---|---|---|
| `language` | Language of menus, tooltips, the panel and dialogs (mini window text is the same) | `auto`, `ko`, `en` | `auto` |
| `thresholds.warn` | Where the panel state changes from "Normal" to "Caution" (does not change colors) | Integer 0–100, `warn` < `danger` | 50 |
| `thresholds.danger` | From this value a limit turns amber (danger) | Integer 0–100, `warn` < `danger` | 80 |
| `staleMinutes` | Dim after this many minutes without an update | Integer 1 or more | 30 |
| `offsetX` | Extra gap to the left of the notification area's left edge (the clock on other taskbars), in px at 100% scale | Integer 0 or more | 0 |

- A value that is not allowed falls back to its default and is recorded in `error.log`. If `warn` is not less than `danger`, both use their defaults.
- The colors themselves and the layout cannot be changed.
- If the file is broken, at startup it is kept as `config.json.broken` and a new file with defaults is created.

## Policy and privacy

- **Reads only official values.** It uses only `rate_limits` (5-hour and 7-day) in the input Claude Code passes to the statusline command. It does not call undocumented APIs or read credential files (such as `.credentials.json`).
- **No network communication.** It talks to no outside server. The repository address in the About window is plain text; it does not open a browser.
- **Stores the minimum.** Only the following is kept in `%LOCALAPPDATA%\UsageBar\`. Other statusline input values, such as working paths, session names, or cost, are not stored.

  | File | Contents |
  |---|---|
  | `usage.json` | 5-hour and 7-day usage, reset times, last update time |
  | `config.json` | The settings above |
  | `config.json.broken` | The original file kept at startup when config.json was broken (only if that happened) |
  | `backups\` | settings.json backups. Each is a **full copy** of the file, so values you put in `env` in settings.json are in it too. `settings.json.original` is deleted only when you uninstall from the menu |
  | `error.log` | Only the kind of error and where it happened (never the input itself). Over 256 KB it is renamed to `error.log.1` and a new one starts |

- **Protects your settings.** settings.json is always backed up before a change, and disconnecting restores the original command.
- Turning on Start with Windows writes one `UsageBar` value in the registry `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. If it had been set to Disabled in Task Manager, turning it on also sets the `UsageBar` value in `StartupApproved\Run` (used by Task Manager) back to Enabled. Turning it off removes that value and the `UsageBar` value in `StartupApproved\Run` used by Task Manager.

## Known limitations

- A `statusLine` in project settings (`.claude/settings.json`, `.claude/settings.local.json`) or managed settings takes priority over user settings. While you work in such a project, usage does not update.
- UsageBar relies on the `rate_limits` value that Claude Code passes to the statusline. If Claude Code changes this value or stops passing it, usage may not be shown.
- claude.ai web and app usage counts toward the same limits, but shows up only when Claude Code gets its next response.
- The official documentation does not say whether the statusline runs in IDE extensions or the desktop app. This README assumes Claude Code in a terminal.
- Switching accounts with `/login` in the same settings folder can leave the previous account's values or mix them. Press **Reset display** after switching.
- If you set `CLAUDE_CONFIG_DIR` only in a shell profile (such as `.bashrc`) or in the `env` of a Claude Code settings file (user or managed settings), UsageBar does not know it (it reads this value only from Windows environment variables). Check the target path in the connect confirmation.
- Not supported: vertical taskbars (hidden on that taskbar), setups where the statusline runs in PowerShell without Git Bash, Claude Code running in WSL or over SSH, showing several accounts at once, limits other than 5-hour and 7-day, automatic updates.
- If several Claude Code sessions save at the same moment, a lower value may show. It corrects itself at the next response of any session.
- Tested on the developer's PC (Windows 11 23H2). Not yet checked on other versions (Windows 11 22H2, 24H2 or later, Windows 10). Please open an issue if something goes wrong.

## Troubleshooting

### The first-run window does not appear

If it has run before (`config.json` exists in the data folder `%LOCALAPPDATA%\UsageBar`), it starts without the window. In the mini window's right-click menu:

- If the first item is **Connect statusline** or **Reconnect statusline**, choose it.
- If the first item is **Disconnect statusline**, it is already connected, so do not choose it. But if a `UsageBar.exe` remains in another folder (such as Downloads), it is connected to that file. Exit UsageBar, delete that file, and run it again; **Reconnect statusline** then appears.
- If **Start with Windows** is off, check it.

### "Git for Windows (Git Bash) was not found" appears

Search for "Git Bash" in the Start menu. If it is not there, install Git for Windows from [git-scm.com](https://git-scm.com/) and connect again. If it is installed and the message still appears, it is installed somewhere other than the default location; see [Tell Claude Code where Git Bash is](#tell-claude-code-where-git-bash-is).

### Values stay at `--`

- If the tooltip says "Right-click → Connect statusline", it is not connected yet.
- If it says "Connected — …", get one response in Claude Code.
- If it still does not change, check project settings priority in [Known limitations](#known-limitations) and [Tell Claude Code where Git Bash is](#tell-claude-code-where-git-bash-is).

### The mini window is not visible

- It hides when there is no room left of the clock because of many app buttons. Close a few apps or check `offsetX`.
- It hides on vertical taskbars.
- It hides together with the taskbar when the taskbar auto-hides or while a full-screen app is in use.
- In any case, run `UsageBar.exe` again to open the menu.

### The statusline broke, or you want settings.json back

1. First try **Disconnect statusline** in the menu.
2. If that does not help, check the **latest backup** (`settings.json.YYYYMMDD-HHmmss`) in `%LOCALAPPDATA%\UsageBar\backups\` and copy it over settings.json.
3. If you need the state before UsageBar was first connected, use `settings.json.original`. Any changes you made since then are lost, so be careful.

**`error.log`:** errors are recorded in the data folder (**Open data folder** in the menu). It helps when you open an issue (it never contains the input itself).

## Uninstall

### From the menu

1. Right-click → **Uninstall UsageBar…**
2. Check the file to be changed and the folder to be deleted, then press **Uninstall**. It disconnects the statusline, turns off Start with Windows, and deletes the data folder `%LOCALAPPDATA%\UsageBar`. **The settings backups are deleted too.** If you need them, copy the `backups` folder somewhere else first.
3. File Explorer opens with `UsageBar.exe` selected and UsageBar closes. Delete that file yourself.

- If it cannot confirm that the statusline was disconnected, it stops without deleting anything. Follow the message to fix settings.json and try again, or uninstall by hand as described below.
- If a statusline run has not finished, it waits up to about 10 seconds. It tells you at the end if something could not be removed.
- If the data folder is a link to another place (a junction or symbolic link), it is not deleted and you are told so.

### By hand

Use this on an older version without the menu item, or when the menu cannot finish.

> Do steps 1 and 2 **before** deleting or moving the exe. Otherwise the old path stays in settings.json and in the Start with Windows registry value (if UsageBar wrapped an existing statusline, that statusline keeps working).

1. Right-click → **Disconnect statusline**. If the menu does not show it but `statusLine` in settings.json still contains UsageBar, delete that part yourself.
2. Uncheck **Start with Windows** → **Exit**
3. Delete `UsageBar.exe` (or the `%LOCALAPPDATA%\Programs\UsageBar` folder) and the data folder `%LOCALAPPDATA%\UsageBar` (including backups).

## Build it yourself

It uses only the C# compiler (`csc.exe`) of .NET Framework 4.8 that comes with Windows. No SDK, Visual Studio, PowerShell, or administrator rights needed. In Command Prompt (cmd):

```
git clone https://github.com/NasKim311/code-usage-taskbar.git
cd code-usage-taskbar
build.cmd
dist\tests.exe
```

- Output: `dist\UsageBar.exe` (the app) and `dist\tests.exe` (automated tests).
- If it occasionally fails with `CS1583` or `CVT1108` because of a temporary-file problem, run it again (probably caused by antivirus scanning or similar).
- `spikes/` holds tools used during development to check screens and behavior, and `docs/superpowers/` holds the design spec and implementation plans. Neither goes into `UsageBar.exe`.

## License

[MIT](LICENSE) © 2026 NasKim311

This is an unofficial program not affiliated with Anthropic. "Claude" and "Claude Code" are trademarks of Anthropic; this project uses the names only to describe what it works with.
