# Wickbound

> Climb the Wickwell. Relight the Spire.

A 2D action platformer made in Unity 6. You play as Kindler, a small figure made of candle wax. The flame on your head is your light and your fuel, and every Dash leaves a little of it behind. Strike next to that ember and it explodes.

This is my first game in Unity. I started it in December 2026. You can play it from start to finish, and I am still testing it with players.

[![Wickbound demo](docs/demo-preview.webp)](docs/wickbound-demo.mp4)

**[Watch the full demo with sound (47 seconds)](docs/wickbound-demo.mp4)**

*The demo and the screens below come from the real game running in Unity, with its own sound. In the video a scripted bot is playing, not a person.*

**Contents:** [How to play](#how-to-play) · [The Wick and the Ignition Burst](#the-wick-and-the-ignition-burst) · [Wickline](#wickline) · [Weapons](#weapons) · [What is in the game](#what-is-in-the-game) · [Tech stack](#tech-stack) · [Open it in Unity](#open-it-in-unity) · [How it is built](#how-it-is-built) · [Project structure](#project-structure) · [Tests](#tests) · [Still to do](#still-to-do) · [Credits](#credits)

![Rooms, combat, the Wickline, and The Snuffer](docs/screens.jpg)

## How to play

The button pictures in the game change with the device you are using.

| Action | Keyboard | Xbox controller | PlayStation controller |
|---|---|---|---|
| **Move** | `A` `D` | Left stick or D-pad | Left stick or D-pad |
| **Look up, look down** | `W` `S` | Left stick or D-pad | Left stick or D-pad |
| **Jump** (hold to go higher) | `Space` | `A` | Cross |
| **Dash** | `K` | `B` | Circle |
| **Strike** (hold for a Heavy Strike) | `J` | `X` | Square |
| **Interact** | `E` | `Y` | Triangle |
| **Wickline** | `U` | `LT` | `L2` |
| **Pass the Flame** (tap to swap, hold to choose) | `Q` | `LB` | `L1` |
| **Ember Throw** | `L` | `RB` | `R1` |
| **Wildfire** | `I` | `RT` | `R2` |
| **Pause** | `Esc` | Menu | Options |

Some moves are two buttons together:

| Move | How | What it does |
|---|---|---|
| **Up Strike** | Up + Strike | Hits what is above you |
| **Plunge Strike** | Down + Strike in the air | You fall blade first |
| **Melt** | Down + Dash on the ground | You turn to wax and slide under low gaps |
| **Fuse Ride** | Dash into a fuse | You become the flame and ride along it |
| **Flash Dash** | Dash just before a blow lands | Time slows down for a moment |

You start with a few of these and find the others on the way up. The tower explains each move right before you need it.

## The Wick and the Ignition Burst

Your light is called the Wick, and it goes from 0 to 100.

| | |
|---|---|
| **Dash** | Costs 15 Wick and leaves an ember |
| **Strike** | Gives back 6 Wick for a hit, and double when your flame is almost out |
| **Ignition Burst** | Gives back 35 Wick |

To make an **Ignition Burst**, strike an enemy that stands next to an ember. A normal Strike with the Taper does 1 damage and a Burst does 4. If you make another Burst within 5 seconds it gets stronger, up to 6.

You can also strike the ember itself. Then it flies straight ahead and bursts on the first thing it hits.

So the best way to keep your light is to fight, not to save it.

## Wickline

The Wickline throws the wick on your head like a rope. It can grab lit lamps, embers, fuses, and small enemies.

1. A frame shows which light you will grab. A dotted line shows the way, and the button is next to it.
2. **Tap** to pull yourself there, or **hold** to swing.
3. When the arc of dots and **LET GO** appear, release the button to fly that way.

The rope burns while you hold it, so you cannot hang there forever. Small marks under other lamps show which ones you can also reach, and dim ones are too far away.

## Weapons

There is only one flame, so your weapons take turns with it.

| Weapon | Feel | What makes it different |
|---|---|---|
| **Taper** | Balanced | One steady flame. It is the one you start with. |
| **Twin Sparks** | Very fast | A Dash leaves two small embers |
| **Long Match** | Long and narrow | Its Burst runs straight ahead |
| **Wax Ladle** | Slow and wide | Its wax pulls embers to enemies |

When you swap, the old weapon stays behind and burns for a moment. Swap right as your strike lands and you get a **Perfect Pass**.

## What is in the game

| | |
|---|---|
| **Rooms** | Ten: The Drip, Effigy Stair, Cold Brazier, Tallow Canal, Moth Loft, Candlemakers Row, Ashfall Shaft, The Long Dark, Hall of Kindlers, and Beacon Crest |
| **Enemies** | Ashling, Crusted Ashling, Pale Moth, and Cinder Spitter |
| **Bosses** | The First Taper, and The Snuffer with two phases |
| **Weapons** | Four, and you can swap at any time |
| **Secrets** | Four hidden paths with someone to warm at the end |
| **Story** | An opening in five scenes, carvings on the walls, and short lines from the tower |
| **Audio** | 64 sound effect files, one ambience loop, and 13 music tracks |
| **Settings** | Music and sound volume, vibration, tutorial hints, and fewer flashes |

## Tech stack

| Part | Used for |
|---|---|
| **Unity 6** (6000.7.1f1) | The game engine |
| **C#** | All the game code |
| **Universal Render Pipeline, 2D Renderer** | 2D lights, so your flame really lights the room |
| **Pixel Perfect Camera** | Keeps the pixels sharp |
| **Input System** | Keyboard, Xbox, PlayStation, and Nintendo controllers |
| **Meshy and Blender** | 3D models that are rendered into pixel sprites |
| **Python** | Scripts that prepare the backgrounds, effects, music, and sound |

You only need Blender or Python if you want to make the assets again.

## Open it in Unity

There is no download yet, so you open the project yourself.

**You need** Unity **6000.7.1f1**, installed from Unity Hub. I build and test it on a Mac.

1. Clone the repository.
   ```sh
   git clone https://github.com/Dearry12/wickbound.git
   ```
2. In Unity Hub, choose **Add project from disk** and pick the `wickbound` folder.
3. Open it. The first time takes a few minutes, because Unity imports everything.
4. Open `Assets/Scenes/MainMenu.unity` and press **Play**.

To make a Mac app, choose **Wickbound > Build Mac** in the menu bar. The app is saved in a folder called `Wickbound-build`, next to the project folder.

> If you press Play in the `Wickwell` scene, you skip the menu and your progress is not saved. That is on purpose, so testing never touches a real save.

## How it is built

Each script does one job. The rules do not know about pictures or sound. They only announce what happened, and other scripts react to it.

```mermaid
flowchart LR
    Input["<b>KindlerInput</b><br/>keyboard and controller"] --> Rules["<b>Rules</b><br/>movement, strike, Wickline, Wick"]
    Rules -- "events" --> Look["<b>Visuals</b><br/>animation, effects, rope"]
    Rules -- "events" --> Sound["<b>Sound</b><br/>effects, music, vibration"]
    Tuning["<b>Tuning assets</b><br/>all the numbers"] --> Rules
```

- **The numbers are in assets.** `CombatTuning`, `TraversalTuning`, and one file per weapon, so I can change the feel without changing code.
- **One rule, one place.** The icon over an enemy asks the same code that decides if a Burst is possible, so the icon is never wrong.
- **The flame is a real light.** The Wick changes the size of a 2D light, and that light is most of what you see by.
- **3D models, 2D game.** Kindler's body is a 3D model rendered into 93 sprite frames.

## Project structure

```text
Assets/
├── Scenes/            MainMenu, Wickwell (the game), SampleScene (a test arena)
├── Scripts/           Game code, with editor tools in Editor/
├── Settings/          Tuning numbers, weapons, and render settings
├── Kindler/           Kindler's sprites and animations
├── Enemies/           Enemy sprites and data
├── World/             Rooms, backgrounds, and effects
├── UI/                Font, HUD, menus, and button pictures
├── Audio/, Music/     Sound effects and music
├── Echo/              Recorded moves that the tutorials show
└── Prefabs/
Tools/                 Python and Blender scripts for assets
docs/                  Demo video and screenshots
```

The comments in the code and my study notes (`Catatan belajar`) are in Indonesian. Everything the player sees is in English.

## Tests

There is no test suite in this repository yet. The game is checked in two other ways:

- **Bots that play the real game.** They press the buttons through a virtual keyboard or controller, walk through all ten rooms, fight both bosses, and use every move. They are run on a copy of the project with a separate save folder.
- **A text check before every build.** It stops the build if a line of player text is not in English or uses a letter the font does not have. You can run it from **Wickbound > Periksa Teks Pemain**.

## Still to do

- Playtest with more people, and see if the tutorials are clear enough
- Check the frame rate on more computers
- Make a Windows build and a download page
- Put the test bots into the repository in a clean form

## Credits

Game design, direction, and playtesting by **Derry Meiraldy**. AI tools assisted with the art, the audio, and the code. Claude has written the code since December 24, 2026, following my direction. The 3D models were made with Meshy, and the concept images with an AI image generator.

**Music:** 13 tracks written in code for this game with help from Claude, and played with the **FluidR3 GM** instruments by Frank Wen (MIT License).

**Sound effects:** cut and layered from CC0 recordings on [OpenGameArt](https://opengameart.org) by Kenney, rubberduck, artisticdude, StarNinjas, BMacZero, PagDev, JaggedStone, AntumDeluge, dave.des, cyberdevil, qubodup, Independent.nu, vehicle (Jan Schupke), and NenadSimic. The full list with links is in [Assets/Audio/ASAL_SUARA.md](Assets/Audio/ASAL_SUARA.md), in Indonesian.
