# OROUBOROS

A top-down, turn-based 2.5D RPG inspired by the original Pokémon games. Made for the Tugas Besar of Pemrograman Game (TSK1624512).

## Team

Trello board members: Farras Sheehan, Frin, M. Reswara Suryawan, Arga Mulyana Saputra.

Roles (temporary split):

| Person | Role |
| --- | --- |
| Arga | Fighting Mechanics |
| Farras | Quest Tracking & Shop mechanics |
| Reswara | Map Design, Exploration & Puzzle |
| Faiz | UI, Story & Sprite (helping out, not an official group member) |

## Tech stack

- Godot 4.7.2 (.NET build)
- C# on .NET 8. Every script is C#, with no GDScript.

## Running the game

1. Install the .NET build of Godot 4.7.2 and the .NET 8 SDK.
2. Open `project.godot` in Godot.
3. Press Play.

## Current progress

Working now:

- Map exploration with collision against water and the bridge, item pickup and obstacle interaction
- Turn-based combat against slimes: Attack, Block (limited Guard uses) and Flee
- Title screen, file select with three save slots, pause menu and settings
- Menu and battle music
- Campfire that heals and saves the game
- XP and levels
- Doors into a house interior, a pitfall that drops into a cave, and a floor-switch puzzle with a chest

Still to do: see [docs/ROADMAP.md](docs/ROADMAP.md). Ideas nobody has picked up yet are in [docs/IDEAS.md](docs/IDEAS.md).

## Workflow

Tasks move across the project board like this:

Brainstorm → Tasks → Test (someone else checks it) → Ready For Deployment (done)
