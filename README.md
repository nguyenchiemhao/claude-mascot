# Fish Desk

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
