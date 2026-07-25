
---

# Space Shooter

A Windows Forms arcade space shooter written in C#. This build targets **.NET 10**.

## Build & Run

Requires the **.NET 10 SDK** on **Windows** (Windows Forms is Windows-only).

```bash
dotnet run --project SpaceShooterGame/SpaceShooterGame.csproj
```

or open `SpaceShooterGame.sln` in Visual Studio 2022+/Rider and press Run.

## Controls

| Action | Keys |
| ------ | ---- |
| Move (full 2D) | `W` `A` `S` `D` or Arrow keys |
| Shoot (hold) | `Space` |
| Dash (short burst + i-frames) | `Shift` |
| Bomb (clear screen, costs 1000 pts) | `B` |
| Pause | `P` or `Esc` |
| Mute / unmute | `M` |
| Start / restart / menu | `Enter`, `R` |

## Features

**Structure & Flow**
- Main-menu / playing / paused / game-over **state machine** with an animated title screen showing lifetime stats and achievement progress.

**Movement & Combat**
- **Full 2D movement**.
- **Dash** ability with brief invulnerability, a cooldown meter, and the ability to ram straight through enemies.
- **Combo multiplier**: chained kills raise a score multiplier (up to ~4x) with floating "+points" / "combo" pop-ups; getting hit resets the chain.

**Enemies & Bosses**
- Two enemy types: **Zigzag** (sharp weaving) and **Kamikaze** (homes in on the player and dives).
- Boss with a **telegraphed** radial burst, **player-aimed** shots in the final phase, a glowing phase core, and per-enemy health pips for tougher foes.

**Power-ups**
- Power-ups are **timed** with on-screen countdown bars (weapon, shield, speed, rapid-fire).
- **Spread Shot** and **Rapid Fire** pickups.

**Progression & Meta**
- An **achievement system** (11 achievements) with unlock toast pop-ups, persisted to the save file.
- Wave progression driven purely by clearing enemies.

**Audio & Visuals**
- **Procedural sound effects** synthesised as in-memory WAV tones (with a safe fallback to system sounds).
- **Parallax scrolling starfield** (three depth layers), engine-flame trail, and richer bullet / explosion visuals.

## Project Layout

```
SpaceShooterGame/
├─ Enums/        EnemyType, PowerUpType, WeaponType, GameScreen
├─ Models/       Player, Enemy, Boss, Bullet, PowerUp, Particle, FloatingText, Weapon, GameObject, GameState
├─ Services/     SoundService, SaveGameService, ParticleSystem, WaveManager, AchievementService
├─ MainForm.cs   Game loop, rendering, input, HUD
└─ Program.cs    Entry point
```

Save data (high score, stats, unlocked achievements) is stored at `%AppData%/SpaceShooterGame/savegame.json`.