# Fish Desk: design

Status: approved 2026-12-28

## Intent

A fish tank web page that also runs as the Windows desktop wallpaper. Fish swim
naturally, eat when the user clicks, grow, breed and really die. It should look
and behave as close to real life as possible.

Items marked **(proposed)** were not specified by the user.

## Goals

- Natural swimming, not sprites sliding along paths.
- Click anywhere on the tank or desktop to drop food.
- Fish die of hunger or old age; breeding keeps the tank populated.
- The same page works in a browser and as a wallpaper.

## Non-goals (proposed)

Sound, settings menu, tank editing, disease, water chemistry, predation,
multiple tanks, macOS or Linux wallpaper support.

## Anti-goals

- Returning from a holiday to a dead tank because the PC was off.
- A wallpaper that noticeably slows the PC down.

## Approaches

The user chose a custom wallpaper app over Lively Wallpaper and left Rust or C#
to us.

1. **C# host with WebView2 (chosen).** Microsoft ships the WebView2 SDK for C#.
   This PC already has .NET Framework 4.8.1, its compiler and the WebView2
   runtime, so only the WebView2 SDK package must be downloaded.
2. Rust host with WebView2. Smaller native binary, but needs the Rust toolchain
   and probably newer C++ build tools (only 2017 is installed). The page runs in
   the same WebView2 processes either way, so it would not use much less memory.
3. Lively Wallpaper. Least work, rejected by the user.

The page itself uses Three.js for a real 3D tank; a 2D canvas would look flat.

## Structure

- `src/sim/`: plain JavaScript simulation, no rendering or DOM code.
- `src/view/`: Three.js scene that draws the simulation state.
- `src/storage.js`: load, validate and save the tank.
- `src/main.js`: loop, clicks, startup.
- `host/`: C# WinForms wallpaper app, described below.
- Three.js is vendored so the tank works offline. The page has no build step.
- The installed Node is 14, so tests are plain Node scripts using `assert`.

## Wallpaper app

- Attaches its window behind the desktop icons using the undocumented
  Progman/WorkerW technique. A Windows update can break this. If attaching
  fails, the app says so and offers to open the tank in a normal window.
- Serves the page to WebView2 from a virtual host name, so ES modules load and
  `localStorage` keeps a stable origin. Browser data lives in the user's local
  app data folder.
- A window behind the icons gets no clicks. The app listens for left clicks with
  Raw Input, keeps only those on empty desktop (not on icons or other windows),
  and sends the position to the page as a message.
- Covers the primary monitor only (proposed). This PC has two monitors with
  different scaling, so the app must be per-monitor DPI aware.
- Tray icon: start with Windows (off by default), exit (proposed).
- Single instance. Reattaches if Explorer restarts and restores the normal
  wallpaper on exit.
- Pauses while a full-screen app covers the tank or the PC is locked.

## Swimming

- Each fish has position, velocity, heading, and limits on speed, acceleration
  and turn rate. Steering forces are summed by priority: avoid glass, avoid
  neighbours, reach food, school, wander.
- Burst and glide: tail beats add thrust, then drag slows the glide.
- Tail frequency follows thrust; the body bends into turns.
- Schooling species use separation, alignment and cohesion within a vision
  range. Larger species swim alone.
- Each fish has its own boldness, pace and preferred depth.
- At night (local clock) fish slow down and rest lower.

## Feeding

- A click drops 5 pellets at the surface above the click. At most 60 exist.
- Pellets drift, sink, rest on the sand and dissolve after 2 minutes.
- A fish notices food within its senses. Hungrier fish react from further away
  and faster. A full fish ignores food.

## Life cycle (numbers proposed, kept in one species table)

Time is real time.

| Rule | Value |
|---|---|
| Energy | 0 to 1; full to empty in about 72 h, faster when active |
| Looks for food | below 0.85, about 10 h after a full meal |
| Weak: thin, pale, slow | below 0.33, about 48 h after a full meal |
| Starves | at 0 |
| Growth | fast when young, slowing toward adult size; only above 0.5 energy |
| Adult | after about 5 well-fed days |
| Lifespan | 30 days for small species, 60 for large, varied by 20% |
| Breeding | adult male and female, same species, both above 0.7 energy |
| Brood | 2 to 4 fry; the female then waits 3 days |
| Tank limit | 20 fish, with a limit per species; no breeding at the limit |

- Fry inherit colour and size from both parents with small variation.
- A dead fish stops, turns over, drifts to the surface and fades in 5 minutes.
- Breeding alone cannot save a species with no possible pair. After 1 day in
  that state, one young fish of the missing sex arrives. If the whole tank is
  dead, a young pair of each species arrives after 1 hour.

## Time away

When the PC is off, asleep or the wallpaper is paused, the missed time is
applied on return, capped at 12 h per gap. Missed time can make fish weak but
energy stops at 0.05, so no fish starves unseen. Ageing uses the same cap.
While the wallpaper runs, starvation is real.

## Saving

- Save to `localStorage` every 10 seconds and when the page is hidden.
- Saves carry a version and are validated on load. An unreadable save is copied
  to a backup key before a new tank starts.

## Look

Three species: a small schooling fish, a mid-size fish and one larger solitary
fish. Procedural meshes with shader-driven bending, light shafts, caustics,
sand, swaying plants, bubbles and depth haze. Day and night lighting.

## Performance

30 FPS cap as wallpaper, limited pixel ratio, nothing drawn while hidden.
Measure CPU and GPU use on this PC before calling it done.

## Order of work

1. Wallpaper spike on this PC (Windows build 26300): attach behind the icons,
   render WebGL, receive a click, keep `localStorage` after a restart. This is
   the largest unknown; none of it has been tested yet.
2. Simulation with tests.
3. Scene and fish.
4. Clicks, saving and time away.
5. Finish the wallpaper app, performance check, short usage guide.

## Tests

Fish stay inside the glass; hungry fish reach food; full fish ignore it; unfed
fish starve at about 72 h; old fish die; a fed pair breeds; limits hold; an
empty tank refills; a long gap kills nobody by hunger; bad saves are backed up.

## Left to the builder

Exact species, colours, force weights, shader details and plant layout.
