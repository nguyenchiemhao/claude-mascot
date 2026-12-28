# Claude Mascot

The Claude mascot sits on the Windows taskbar and shows what Claude Code is
doing on this PC.

| Claude | Mascot |
| --- | --- |
| works | types |
| asks a question or needs permission | waves with a red "!" until you answer |
| has finished | jumps for joy for 6 seconds |
| hits an API error | shakes with crossed eyes for 20 seconds |
| does nothing | looks at the mouse, scuttles, stretches, naps after 5 minutes |

- Every busy session has its own mascot, 5 at most, with its own hat: crown, top
  hat, Santa hat, chef hat, woolly hat. The idle mascot wears none. If there are
  more sessions, waiting ones come first, then errors, finished and working ones.
- Every running agent is a small mascot beside its session. After 4 a number
  shows how many more there are.
- What an agent wears tells which one it is, and it keeps that while it runs:
  hard hat, wizard hat, cap, headphones, bow, sprout. After 6 they repeat.
- What an agent holds tells what it does: a magnifying glass for reading and
  searching, a keyboard for commands and other tools, paper and pencil for
  writing files, three dots for thinking.
- A finished agent drinks tea for 7 seconds, waves goodbye for 3, and leaves.
- Rest the mouse on a mascot to see the folder and the number of agents.
- Click it and it says "Hi!". Drag it along the taskbar.
- The tray icon has "Start with Windows" and "Exit".
- They hide while a full-screen app is active or the PC is locked.

## Install on a PC

Needs 64-bit Windows 10 or 11, Git, and Claude Code (tested with 2.1.340).
The compiler is part of Windows, so there is nothing else to download.

### Let Claude Code do it

Open Claude Code in the folder that should hold the app and paste this:

```text
Install Claude Mascot on this Windows PC from
https://github.com/nguyenchiemhao/claude-mascot

1. Clone the repository into the current folder and read its README.md. If it is
   already there, use it.
2. Build it: powershell -ExecutionPolicy Bypass -File mascot\build.ps1
   Stop and show me the output if a check or the build fails.
3. Back up %USERPROFILE%\.claude\settings.json. Then add the 12 hooks from the
   README section "Install by hand" to it, with the full path of the
   ClaudeMascot.exe you built. Create the file if it is missing. Keep every
   other setting and every existing hook, and do not add a hook twice.
4. Check that the file is still valid JSON and show me what changed.
5. Start mascot\bin\ClaudeMascot.exe and check that the process is running.
6. Tell me how to turn on "Start with Windows" in the tray menu. Do not turn it
   on yourself.
```

### Install by hand

1. Get the code and build it. The build also runs the checks.

   ```powershell
   git clone https://github.com/nguyenchiemhao/claude-mascot.git
   cd claude-mascot
   powershell -ExecutionPolicy Bypass -File mascot\build.ps1
   ```

2. Add these hooks to `%USERPROFILE%\.claude\settings.json`. If the file already
   has settings, add only the `"hooks"` part. If it already has a hook for one of
   these events, add the new entry to that event's list.

   The path does not have to be right yet: the next step corrects it.

```json
{
  "hooks": {
    "UserPromptSubmit": [{ "hooks": [{ "type": "command", "command": "D:\\claude-mascot\\mascot\\bin\\ClaudeMascot.exe", "args": ["--hook"], "async": true, "timeout": 10 }] }],
    "PreToolUse": [{ "hooks": [{ "type": "command", "command": "D:\\claude-mascot\\mascot\\bin\\ClaudeMascot.exe", "args": ["--hook"], "async": true, "timeout": 10 }] }],
    "PostToolUse": [{ "hooks": [{ "type": "command", "command": "D:\\claude-mascot\\mascot\\bin\\ClaudeMascot.exe", "args": ["--hook"], "async": true, "timeout": 10 }] }],
    "PostToolUseFailure": [{ "hooks": [{ "type": "command", "command": "D:\\claude-mascot\\mascot\\bin\\ClaudeMascot.exe", "args": ["--hook"], "async": true, "timeout": 10 }] }],
    "PermissionRequest": [{ "hooks": [{ "type": "command", "command": "D:\\claude-mascot\\mascot\\bin\\ClaudeMascot.exe", "args": ["--hook"], "async": true, "timeout": 10 }] }],
    "Notification": [{ "hooks": [{ "type": "command", "command": "D:\\claude-mascot\\mascot\\bin\\ClaudeMascot.exe", "args": ["--hook"], "async": true, "timeout": 10 }] }],
    "Stop": [{ "hooks": [{ "type": "command", "command": "D:\\claude-mascot\\mascot\\bin\\ClaudeMascot.exe", "args": ["--hook"], "async": true, "timeout": 10 }] }],
    "StopFailure": [{ "hooks": [{ "type": "command", "command": "D:\\claude-mascot\\mascot\\bin\\ClaudeMascot.exe", "args": ["--hook"], "async": true, "timeout": 10 }] }],
    "Interrupt": [{ "hooks": [{ "type": "command", "command": "D:\\claude-mascot\\mascot\\bin\\ClaudeMascot.exe", "args": ["--hook"], "async": true, "timeout": 10 }] }],
    "SubagentStart": [{ "hooks": [{ "type": "command", "command": "D:\\claude-mascot\\mascot\\bin\\ClaudeMascot.exe", "args": ["--hook"], "async": true, "timeout": 10 }] }],
    "SubagentStop": [{ "hooks": [{ "type": "command", "command": "D:\\claude-mascot\\mascot\\bin\\ClaudeMascot.exe", "args": ["--hook"], "async": true, "timeout": 10 }] }],
    "SessionEnd": [{ "hooks": [{ "type": "command", "command": "D:\\claude-mascot\\mascot\\bin\\ClaudeMascot.exe", "args": ["--hook"], "async": true, "timeout": 10 }] }]
  }
}
```

3. Correct the path and start the mascot:

   ```powershell
   powershell -ExecutionPolicy Bypass -File mascot\relink.ps1
   ```

4. To start it with Windows, right-click the mascot in the notification area and
   choose "Start with Windows".

Send Claude Code a message: the mascot starts typing. If it does not, restart
Claude Code.

### What the hooks do

Each hook starts `ClaudeMascot.exe --hook` in the background. It passes on the event,
session, tool, agent and folder name, and nothing leaves the PC. Prompts and
results are not kept. Without a running mascot it ends at once.

### Uninstall

1. Turn off "Start with Windows" in the tray menu and choose "Exit".
2. Remove the 12 hooks from `settings.json`. Do this before deleting the folder,
   or Claude Code calls a file that no longer exists.
3. Delete the folder and `%LOCALAPPDATA%\ClaudeMascot`.

## After moving or renaming the folder

Exit the mascot from its tray icon first. Then, in the new folder:

```powershell
powershell -ExecutionPolicy Bypass -File mascot\relink.ps1
```

It corrects the path in the hooks and in "Start with Windows", and starts the
mascot.

## Good to know

- Claude sessions in the cloud do not use the hooks on this PC.
- A session or agent that vanishes while working is forgotten after 30 minutes.
- Problems are logged in `%LOCALAPPDATA%\ClaudeMascot\log.txt`.

---

# Fish Desk

An older, separate app in the same repository. The mascot does not need it, but
they share a few files in `host`.

A 3D fish tank that runs in the browser or as the Windows desktop wallpaper.
Click to drop food. Fish swim, eat, grow, breed, age and die in real time.

## Run in a browser

```
npm start
```

Open http://127.0.0.1:5173/. Add `?debug` to reach the tank from the console
as `fishDesk.tank`, and to force day or night with `fishDesk.night = 0` or `1`.

## Run as the wallpaper

Needs 64-bit Windows 10 or 11 with the WebView2 Runtime (part of Windows 11).

1. Get the WebView2 SDK 1.0.4443.33 from
   https://www.nuget.org/packages/Microsoft.Web.WebView2 and unzip it. Copy
   these files to `host/lib`:
   - `lib/net462/Microsoft.Web.WebView2.Core.dll`
   - `lib/net462/Microsoft.Web.WebView2.WinForms.dll`
   - `runtimes/win-x64/native/WebView2Loader.dll`
2. Build: `powershell -ExecutionPolicy Bypass -File host/build.ps1`
3. Start `host/bin/FishDesk.exe`.

Click an empty part of the desktop to feed the fish. The fish icon in the
notification area has "Start with Windows" and "Exit".

The tank covers the primary monitor only. It pauses while a full-screen app
covers that monitor or the PC is locked. Behind a maximized window the fish live
on, but nothing is drawn. Problems are logged to
`%LOCALAPPDATA%\FishDesk\log.txt`.

## How much to feed

One click drops 5 pellets. In simulated runs of 45 days no fish starved with:

- 5 to 6 clicks a day when the PC is on about 8 hours a day
- 8 clicks a day when the PC is always on

With only 2 clicks a day about one fish a day starves. Uneaten food disappears
after two minutes and does no harm.

## Good to know

- An unfed fish starves after about 72 hours of running time. Time while the
  tank is off or paused counts for at most 12 hours per break and never kills a
  fish by hunger.
- The browser tank and the wallpaper tank are saved separately. Keep the page
  open in one browser tab only, because two tabs overwrite each other's save.
- The app sits behind the icons with an undocumented Windows technique. If an
  update breaks it, the app offers a normal window instead.

## Test

```
npm test
```
