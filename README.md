# Claude Mascot

The Claude mascot sits on the Windows taskbar and shows what Claude Code is
doing on this PC.

![Three sessions greet each other, one asks a question, two finish together and chat over a coffee, while small clouds show what is left of the usage limits](docs/images/demo.gif)

| Claude | Mascot |
| --- | --- |
| works | types a command, reads with a magnifying glass, writes on paper, or thinks with three dots |
| has agents at work | directs them with a baton and a megaphone |
| asks a question or needs permission | waves with a red "!" until you answer |
| has waited for you for 2 minutes | jumps and waves both arms |
| runs one command for over 10 minutes | scratches its head; it may hang, or just be slow |
| has finished | jumps for joy for 6 seconds; two neighbours that finish together clap hands |
| hits an API error | shakes with a worried face for 20 seconds, then waves and leaves |
| does nothing | rests as the hour suggests: coffee in the morning, the beach or fishing by day, music in the evening, sleep from 22:00 to 5:00 |

![What the mascot does while Claude works, asks, finishes or fails, with a face for each](docs/images/work.png)

![Free time: coffee, beach, music, sleep, fishing, a chat between sessions and the visiting cat](docs/images/free-time.png)

![The sky: rain, snow, sunset, a summer night, Tet and Christmas](docs/images/sky.png)

- Every busy session has its own mascot, 5 at most. The hat tells the project, and
  a project keeps its hat: crown, top hat, Santa hat, chef hat, woolly hat, each in
  two colours. After 10 projects they repeat. The Santa hat is for December only; in
  other months it is a straw hat. The idle mascot wears none. Two projects whose folders
  have the same name get a hat each, and their labels show the folder around them, such
  as "clone-1/my-app". If there are more sessions, waiting ones come first, then errors,
  finished and working ones.
- Every running agent is a small mascot beside its session. After 4 a number
  shows how many more there are.
- What an agent wears tells which one it is, and it keeps that while it runs:
  hard hat, wizard hat, cap, headphones, bow, sprout. After 6 they repeat.
- When Claude keeps a list of steps, its mascot stands on a small bar: green for finished
  steps, yellow for the one at work. Rest the mouse on the mascot to read "3/5: Build".
  Claude does not make a list for every task, and in some apps hardly ever.
- The paper next to a mascot shows how full the memory of a session is. It appears at 25%
  and piles up; at 85% it sways and the mascot sweats, so it is a good time for a new
  session. Claude Code sums up long sessions by itself, at about 367,000 tokens unless you
  have changed that. For a model with 200,000 tokens choose "Full at 170k" in the tray menu.
- A small cloud shows how much is left of the limits of your account, in percent: the
  shorter one of the 5-hour and the weekly limit. It turns grey below 50, rains below 20,
  and shows a clock while you wait for a limit to end. Each account has its own edge color
  and one cloud: over the first mascot that uses it, or in the sky when none does. Rest the
  mouse on the cloud to read both limits, like "sam: 73%, week 78%"; the tray menu also tells
  when the 5 hours end and what time the numbers are from. The cloud floats a little. See [where the numbers come from](#usage).
- When the work of the last hour would use up the 5 hours before they end, the cloud turns grey
  early, and dark grey in the last hour before that. The mouse then reads "sam: 73%, out ~15:40,
  week 78%". This is a rough guess: it needs numbers over at least 8 minutes, does not look at
  the weekly limit, and goes away when the numbers are older than 30 minutes.
- The face tells how it goes: focused at work, a raised brow while Claude thinks or
  searches, big eyes when it waits for you, a smile after work and stars in the eyes after
  long work or a push. It worries after an error, cries at a usage limit, looks worn out when the
  memory is nearly full, and yawns when a break is due. A click that opens nothing gets a
  wink. Move the mouse to and fro over a mascot, without a click, and it falls in love.
- While tests run, the mascot shakes a test tube, and after a push to Git it waves a green
  flag for 6 seconds. A push that was rejected or had nothing to send gets no flag.
- When Claude ends its turn while commands still run in the background, its mascot is glad
  for a moment, then goes on typing until they end. Rest the mouse on it to read "my-app, Run
  the import, 3m 10s". When only servers or watchers are left, like `npm run dev`, it sits by a small
  server with blinking lamps instead, and that time does not count as work of the day. The mascot knows
  the common commands, and descriptions like "Start the dev server"; others look like work. If you stop a task
  yourself, the mascot learns of it at the end of the next turn. Cloud sessions do not tell this.
- What an agent holds tells what it does: a magnifying glass for reading and
  searching, a keyboard for commands and other tools, paper and pencil for
  writing files, a test tube for tests, three dots for thinking.
- Sessions and agents come and leave in one of six ways, chosen by chance each time: with
  a jump, a spin among stars, through a portal in the ground, on a balloon, in a puff of
  smoke, or in the beam of a flying saucer. A jump takes a session to the sky and an agent
  to its session. After Esc, or when a session closes while it works, they leave at once.
- A finished agent drinks tea for 7 seconds, waves goodbye for 3, and leaves.
- When a session comes to the taskbar, it and the others wave hello for 3 seconds, except
  those that wait for you or direct agents.
- Two neighbours at work bump fists for 3 seconds every 30 seconds. With more sessions
  the pairs take turns. One that waits for you, directs agents or may hang is left alone.
- A finished session has a coffee for 20 seconds after its joy, waves goodbye for 3, and
  leaves. If another one is resting, they chat for 12 seconds, one at a time with a
  speech balloon, and then wave and leave together. One with a blue "?" waves to its
  friends but stays until you answer, or says goodbye after half an hour.
- When a finished session leaves and you have not looked at its work, a small letter
  with the hat of the project stays. Click it to open the session. It also goes when you
  write to the session, or when its window is in front while you use the PC. If several
  sessions share that window, this counts for the one you wrote to last. While a letter
  lies there, the cat stays away.
- When a usage limit stops a session, its mascot says "my-app: limit reached, back at
  7:30pm", waves goodbye after 8 seconds and leaves a letter with a clock. Rest the mouse
  on the letter to read the time again. An agent that a limit or another error has stopped
  leaves like a finished one, and its session goes on. In the cloud the reason is not known.
- When that time has come, the mascot is back with a soft sound: "my-app: the limit is
  over, you can go on". It keeps a blue "?" for half an hour, then leaves a letter. Click
  it, or press the hotkey, to open the session. This needs the time in the message of
  Claude Code, and the window of the session must still be open.
- While Claude works on this PC, Windows does not go to sleep by itself, but the screen
  may turn off. It may sleep again when Claude is done, waits for you, or only a server
  runs. Closing the lid or choosing Sleep still works. A single command that runs for more
  than 30 minutes, or one that you had to allow, does not keep the PC awake.
- When Claude starts to wait, a bubble shows its question, or the tool that needs
  permission. After a turn it says "my-app, done in 12m 05s", and then what the
  next-step box of the desktop app asks. Each text leaves after 5 seconds; the red "!"
  stays until you answer, a blue "?" until your next prompt, for half an hour at most.
  Rest the mouse on the mascot to read the question again. Several bubbles take turns.
  In the focus mode they only show under the mouse.
- After a minute with nothing to do, a cat may drop in: it plays with a blossom, a
  butterfly, a leaf or a snow crystal, takes a nap and leaves. It comes every 4 minutes.
  Click it: it meows and shows hearts.
- Ctrl+Alt+J opens the session that has waited longest for you, first those that
  cannot go on without you, then those with a blue "?".
- Rest the mouse on a mascot to see the folder, the number of agents and how long
  the turn has taken. On a small one it shows the kind of agent and its time.
- A rest lasts 60 to 100 seconds, then comes another one. A click ends it sooner.
- Click a mascot, or one of its agents, to open its session: the desktop app and
  VS Code show the session itself, a terminal only comes to the front. Drag it
  along the taskbar.
- Right-click a mascot to open its session, to open the folder of the project, or to
  hide the session. A hidden session shows nothing and makes no sound, even when it needs
  you, until you write to it again. The tray menu still lists it.
- Before you share your screen, right-click a mascot or the tray icon and choose "Meeting mode" for 30
  minutes, 1 hour or 2 hours. The mascots go on moving, but show no names, questions or
  other texts, make no sound and do not jump. The two menus hide the names, too. Rest the
  mouse on a mascot to see until when it lasts; the same menus end it sooner. Afterwards
  everything shows again. It survives a restart of the mascot.
- Click the idle mascot to open Claude: the desktop app, or a new Claude tab in VS Code,
  Cursor, Windsurf or VSCodium with the Claude Code extension. The one you used last
  comes to the front; when none is open, one is started. Without any of them the
  mascot says "Hi!". The same happens when the window of a session is gone.
- In VS Code the session opens only if the folder name in the window title, or a
  single open window, tells which window is right. When two open folders have the same
  name, VS Code is asked for the window with the right path.
  The first time, VS Code may ask whether the extension may open the link.
- A soft sound plays when Claude starts to wait for you, and a short cheerful tune when
  it is done and no agent is still at work. There is no sound while the
  mascots are hidden.
- The tray menu shows the turns of the day and how long Claude worked and waited
  for you. Sessions that run side by side are added up.
- After you allow a command, Claude Code reports nothing until it ends. Until then
  the mascot goes on waving, and that time counts as waiting.
- The tray menu lists the open sessions, those that need you first. A click opens
  the session.
- Sessions and their times survive a restart of the mascot.
- A sky stands above the mascots, and the mouse goes through it: sun by day, moon
  and stars by night. The sun rises at 6:00 and sets at 18:00, or at the real times
  with real weather. Sun and moon climb and sink on an arc and change color by the hour:
  the sun from red over gold to pale yellow at noon and back, the moon from orange over
  silver at midnight to pale blue. Each season adds something slow: blossoms in
  spring, birds on summer days and fireflies on summer nights, leaves in autumn, a cold wind with a few ice crystals
  in winter (only the wind above 18 °C). Holidays bring their own things: New Year, Tet, Valentine, 30 April,
  2 September, Mid-Autumn, Halloween and Christmas.
- The mascots dress for that sky: an umbrella in the rain, a scarf in the snow, at
  18 °C and below or in winter without real weather, sunglasses in the sun (with real weather, or in summer).
- Confetti flies for 15 seconds when Claude finishes a turn of 10 minutes or more, but
  not in the focus mode.
- After 90 minutes at the PC a mascot stretches and asks you to take a break, for 30
  seconds and again every 15 minutes. Five minutes without mouse and keyboard count as
  a break. It makes no sound, and stays away in the focus mode.
- Right-click the tray icon to change:
  - Weather: by season, auto (the real weather where you are), always rain or snow,
    the real weather of a city, or off.
  - Focus: no sound and no jumping for 30 minutes, 1 hour or until 18:00 (after
    that, until midnight). The mascot still waves.
  - Side: the right or the left end of the taskbar. On the left the row turns around, so
    the oldest session always stands in the corner. Agents stay on the right of theirs.
  - Size: 75% to 200%.
  - Sound: Harp, Bell, Marimba, Lullaby or Off, and its volume. A choice plays it.
  - Cheering sound, for finished work: Sparkle, Fanfare, Gentle or Off. It uses the
    instrument and volume above, so Sound: Off turns it off, too.
  - Free time: by the hour, or always the same rest.
  - Coming and leaving: turn each of the six ways on or off. With none, mascots just appear.
  - Paper pile: how many tokens make it full (170k, 370k or 950k), or off.
  - Usage: show the cloud always, below 50%, or off.
  - Break reminder: after 90 minutes, or off.
  - Keep the PC awake: while Claude works, or off.
  - Hotkey: Ctrl+Alt+J, Ctrl+Alt+M, Ctrl+Shift+F12 or off. A message tells you when
    another app already has it.
  - Cloud sessions: off, or on after the setup [below](#cloud-sessions).
  - "Back to the corner", "Start with Windows", "Restart" and "Exit".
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
session, tool, agent and folder name to the mascot on this PC, and the text of a
question to you and of the steps of the work, which are shown but never saved. When a usage limit stops
Claude, it passes on the time of the reset, which is saved. Of a
command it only passes on whether it runs tests, has pushed to Git or is a server, and for one in the
background its description, which is never saved. It reads the size of
the conversation from the end of the session log. Prompts, commands and results are not
passed on. Only these are saved: the open sessions
(id, link, path of the folder, tool names, times, ids of background tasks, size of the conversation, id of the paying organization), the hats of your projects, the names of your accounts, the totals of the day,
your settings and the place on the taskbar. Nothing leaves the PC, with
three exceptions. For the usage cloud, Claude Code itself asks Anthropic for your numbers
(see [Usage](#usage)). With Cloud sessions on, the mascot listens to your channel at ntfy.sh,
which sees your IP address. And if you choose Auto or a city under Weather, the mascot asks
[Open-Meteo.com](https://open-meteo.com) for its weather every 30 minutes. That
request holds only the place of the city, but shows your IP address. Auto gets the
place from Windows, needs Location to be on in the Windows settings, and rounds it to
about 10 km before it sends it. The place is not saved. The service is
free for non-commercial use, and its data is under CC BY 4.0.

The saved files are in `%LOCALAPPDATA%\ClaudeMascot`. Without a running mascot it ends at once.

### Usage

The mascot does not touch your sign-in. It reads two files that are already on the PC:

- Claude Code keeps the last numbers of its account in `.claude.json` in your user folder.
  While its sessions work, the mascot runs `claude -p /usage` every 10 minutes, so that
  Claude Code renews them; after a limit it asks within a minute. The command starts no turn and uses
  nothing of your limits.
- The Claude desktop app writes the numbers of its account to `plan-usage-history.json` every
  15 minutes while it runs, without the time of the reset. A forecast for it assumes that the 5 hours
  began with their first number, so it can warn although they end a little sooner.

Both files are not documented, so an update of Claude can make a cloud disappear. Numbers
older than 24 hours are not shown. The mascot saves none of them. The name on a cloud is the
name of the account in Claude Code, or what comes before the @ of its mail address. For the
desktop app the mascot learns that name from its first session, saves it, and says
"Claude app" until then.

### Uninstall

1. Turn off "Start with Windows" in the tray menu and choose "Exit".
2. Remove the 12 hooks from `settings.json`. Do this before deleting the folder,
   or Claude Code calls a file that no longer exists.
3. Delete the folder and `%LOCALAPPDATA%\ClaudeMascot`.

## Cloud sessions

Claude Code sessions in the cloud can show up, too. Their mascots are a little
smaller and stand on a cloud, and a click shows the Chrome, Edge or Brave tab that has
the session, or opens it on claude.ai in a new tab.

They run on the machines of Anthropic and do not read the settings of this PC. So a script
in the cloud environment adds hooks there, which send news through
[ntfy.sh](https://ntfy.sh), a free message service.

1. Right-click the tray icon and set Cloud sessions to On, then choose "Copy cloud setup
   script".
2. At [claude.ai/code](https://claude.ai/code), open the settings of your cloud
   environment. Paste the script at the end of **Setup script**, but before a last line
   `exit 0`.
3. Under **Network access**, add `ntfy.sh` to the allowed domains, unless the access is Full.
4. Save. The script works in sessions that start after that, in every repository that
   uses this environment.

What to know:

- **What is sent:** the name of the event, the session id, the name of a tool at times,
  the id and type of an agent, and the project folder. Prompts, code, questions and answers are not sent.
- **The channel is like a password.** Its name is in the script. Whoever knows it can
  read this news and send false news, so keep the script out of repositories. For a new
  channel, exit the mascot, delete `cloud.txt` in `%LOCALAPPDATA%\ClaudeMascot`, start it
  and do the setup again.
- ntfy.sh takes 250 messages a day from one address and keeps them for 12 hours. To save
  messages, cloud mascots and their agents always type, whatever tool they use.
- Ordinary chats on claude.ai have no hooks, so they cannot be shown.

After an update of the mascot that changes the script, copy it again and replace the old
one in the environment. Old scripts still work, but the first one does not report agents.

## After moving or renaming the folder

Exit the mascot from its tray icon first. Then, in the new folder:

```powershell
powershell -ExecutionPolicy Bypass -File mascot\relink.ps1
```

It corrects the path in the hooks and in "Start with Windows", and starts the
mascot.

## Good to know

- Claude sessions in the cloud do not use the hooks on this PC. See
  [Cloud sessions](#cloud-sessions).
- A session or agent that vanishes while working is forgotten after 30 minutes.
- Problems are logged in `%LOCALAPPDATA%\ClaudeMascot\log.txt`.
