<p align="center">
  <img src="docs/banner.png" alt="Bromodoro: a round tomato timer above a Windows taskbar, with a small timer on the taskbar itself" width="100%">
</p>

<p align="center">
  <a href="#will-it-run-on-my-computer">Will it run?</a> &nbsp;·&nbsp;
  <a href="#install">Install</a> &nbsp;·&nbsp;
  <a href="#use-it">Use it</a> &nbsp;·&nbsp;
  <a href="#the-tomato-dial">The dial</a> &nbsp;·&nbsp;
  <a href="#fix-a-problem">Fix a problem</a>
</p>

Work for 25 minutes. Rest for 5. After four rounds, take a longer break. That is the Pomodoro method, and Bromodoro keeps it going from your taskbar, with no window in your way.

<p align="center">
  <img src="docs/demo.webp" alt="Animation: the focus length is set by turning the lit rim of the tomato, then the tomato turns green for a break" width="420">
</p>

- **Always in sight.** The time left sits on the taskbar, and your app icons move over to make room for it.
- **Turn it like a kitchen timer.** Pick a length and turn the glowing rim.
- **Red to work, green to rest.** You can tell which one it is at a glance.
- **Light.** The app is about 0.3 MB and uses around 50 MB of memory.
- **Private.** No account and no internet connection. Everything stays on your computer.

## Will it run on my computer?

Bromodoro is made for the **Windows 11 taskbar**. What counts is your version of Windows, not the brand or shape of the computer.

| Your computer | Works? | What to do |
|---|---|---|
| **Windows 11**, Intel or AMD<br>most laptops, desktops, mini PCs and all-in-ones | **Yes** | Follow [Install](#install) with `win-x64` |
| **Windows 11 on ARM**<br>Snapdragon laptops, some Surface models | **Should work.** It builds, but has not been tried on a real one | Follow [Install](#install) with `win-arm64` |
| **Windows 10** | **Not tested.** It may start, but the taskbar will not make room for it | Windows 11 is recommended |
| **Mac** | **No** | Only inside a Windows 11 virtual machine (not tested) |
| **Linux** or **Chromebook** | **No** | Only inside a Windows 11 virtual machine (not tested) |
| **Phone** or **tablet** (Android, iPad) | **No** | |

**Not sure what you have?** Open **Settings > System > About**. *Edition* shows your Windows version. *System type* says `x64-based` or `ARM-based`.

## Install

There is no ready-made download yet, so you build the app once. It takes four steps and no programming.

**1. Open a terminal.** Right-click the Start button and choose **Terminal**.

**2. Install the free .NET 10 SDK.** Paste this and press Enter, then close the terminal when it finishes:

```powershell
winget install Microsoft.DotNet.SDK.10
```

**3. Get Bromodoro.** At the top of this page, click **Code > Download ZIP**. Right-click the downloaded file, choose **Extract All**, and open the extracted folder until you see this README. Right-click an empty spot there and choose **Open in Terminal**.

**4. Build it.** Paste the line for your computer:

| Your computer | Command |
|---|---|
| Intel or AMD | `dotnet publish src/Bromodoro -c Release -r win-x64 -o dist` |
| ARM | `dotnet publish src/Bromodoro -c Release -r win-arm64 -o dist` |

Now open the new `dist` folder and double-click **Bromodoro.exe**. Keep that file somewhere permanent, because the app runs from there.

<details>
<summary><b>Put it on another PC without installing anything there</b></summary>
<br>

Add `-p:SelfContained=true` to pack .NET inside the app. The file grows to about 60 MB and runs on its own:

```powershell
dotnet publish src/Bromodoro -c Release -r win-x64 -p:SelfContained=true -o dist-standalone
```

Copy `Bromodoro.exe` from `dist-standalone` to the other PC. Use `win-arm64` if that PC is ARM. Windows may warn about an unknown publisher, because the app is not signed: choose **More info > Run anyway** if you built the file yourself.

</details>

## Use it

No window opens when you start Bromodoro. Look at your **taskbar**: a small tomato appears there with the time beside it.

| To | Do this |
|---|---|
| Start or pause | Click the small tomato |
| Open the big tomato | Click the time |
| Move the timer | Drag the time |
| Close the big tomato | Click anywhere else, or press <kbd>Esc</kbd> |

When time is up, a small tomato pops up above the taskbar and a sound plays. Press play to start your break. The pop-up never takes over your typing, and it stays hidden during full-screen videos, games and presentations.

## The tomato dial

<table>
  <tr>
    <td align="center" width="33%"><img src="docs/focus.png" alt="Red tomato counting down a focus session"></td>
    <td align="center" width="33%"><img src="docs/dial.png" alt="The rim used as a dial, set to 50 minutes"></td>
    <td align="center" width="33%"><img src="docs/break.png" alt="Green tomato counting down a short break"></td>
  </tr>
  <tr>
    <td align="center"><b>Focus</b><br>The rim lights go out as time passes</td>
    <td align="center"><b>Set a length</b><br>Turn the rim to the minutes you want</td>
    <td align="center"><b>Break</b><br>The tomato turns green</td>
  </tr>
</table>

The middle holds the timer, with **reset**, **play** and **skip**. The seeds above the time count your sessions until the long break. Every other setting has its own chamber:

| Chamber | What it sets | At first |
|---|---|---|
| **Focus** | Length of a focus session, 1 to 180 minutes | 25 |
| **Short break** | Length of a short break, 1 to 60 minutes | 5 |
| **Long break** | Length of the long break, 1 to 60 minutes | 15 |
| **Sessions** | Focus sessions before the long break, 1 to 12 | 4 |
| **Auto focus** | Starts the next focus session by itself | Off |
| **Auto break** | Starts the next break by itself | Off |
| **Sound** | Plays a sound when time is up | On |
| **At sign-in** | Opens Bromodoro when you sign in to Windows | Off |
| **Place** | Puts the timer on the left or right of the taskbar | Left |
| **Quit** | Closes Bromodoro | |

**Four ways to change a number.** Click its chamber, then turn the rim, scroll the mouse wheel, press the arrow keys, or type the number. One full turn is 60 minutes; keep turning for more.

## Good to know

- **Laptops:** if the computer sleeps during a focus session, the timer pauses, so the lost time does not count.
- **Small screens:** the big tomato shrinks to fit.
- **Two or more screens:** the timer appears on the main one only.
- **Quit or restart in the middle of a session:** it comes back paused where you left off.

## Fix a problem

<details>
<summary><b>I opened it and nothing happened</b></summary>
<br>

Look at the far left of the taskbar on your main screen. If you still cannot see it, double-click `Bromodoro.exe` again: that opens the big tomato of the copy already running. The timer also hides while an app is full screen.

</details>

<details>
<summary><b>The timer covers my icons on the right</b></summary>
<br>

Windows 11 only makes room on the taskbar for tray icons, so Bromodoro adds four blank ones and sits on top of them. Open **Settings > Personalization > Taskbar > Other system tray icons** and turn on every **Bromodoro** entry. If something else sits between them, drag it away.

</details>

<details>
<summary><b>It stopped opening when I sign in</b></summary>
<br>

The file was probably moved. Open `Bromodoro.exe` once from its new place and it will remember.

</details>

<details>
<summary><b>I want to remove it</b></summary>
<br>

Turn off **At sign-in**, press **Quit**, and delete the folder with `Bromodoro.exe`. To erase your settings and history too, delete `%LOCALAPPDATA%\Bromodoro`.

</details>

## Your data

Settings, the current session and your daily totals are saved in one readable file: `%LOCALAPPDATA%\Bromodoro\data.json`. Bromodoro never connects to the internet.

## For developers

Written in C# with WPF on .NET 10, with no other libraries in the app.

```powershell
dotnet test
```

Set the `BROMODORO_DATA` environment variable to an empty folder to run a second copy without touching your real data.

| File in `src/Bromodoro` | What it does |
|---|---|
| `PomodoroTimer.cs` | The focus and break cycle, without any UI |
| `TaskbarWidget.xaml` | The small timer on the taskbar |
| `TraySlot.cs` | Makes the taskbar leave room for it |
| `Flyout.xaml` | The tomato dial |
| `Store.cs` | Loads and saves `data.json` |
