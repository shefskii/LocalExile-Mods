# Important Notice
LocalExile is not an official Grinding Gear Games product, and it is not affiliated with or endorsed by Path of Exile or
Grinding Gear Games. LocalExile does not in any case sponsor nor support illegal public servers. If you use this project
to run an illegal public server and not for testing and learning it is your own personal choice.

This project is for fun and education only. It is intended for local gameplay with no internet, much like MMO solutions
(TrinityCore, AzerothCore, MaNGOS).

# shefskii's LocalExile Mods
Personal mods by **shefskii** for [LocalExile](https://github.com/LocalExile/LocalExile), using the standard
[LocalExile-Mods](https://github.com/LocalExile/LocalExile-Mods) repository layout and `mods.json` index so it can be
added directly to **Waypoint**'s Browse panel by URL (`https://github.com/shefskii/LocalExile-Mods`).

## Mods

| Mod | What it does |
|---|---|
| [shefs-qol](mods/shefs-qol/) | Personal QoL tweaks: low-level Headhunter / chase / levelling uniques, all classes starting at Scion on the passive tree (new characters), all-class Act 1–10 vendor skill & support gems, and cheap low-scaling / flat gold passive respecs and vendor/Faustus gambling |
| [headhunterqol](mods/headhunterqol/) | Pinned Headhunter buff & scrollable `Alt+H` stolen-buff panel with timers and hover descriptions (LECE), plus `/hh` chat fallback |
| [deathrecap](mods/deathrecap/) | Path of Exile 2–style Death Summary panel (`Alt+D` with LECE) and `/recap` chat fallback: damage taken & mitigated by type with paired DoTs, numbered scrollable attackers, and active ailments/debuffs |

## To install a mod
1. Open **Waypoint** → **Browse** → add `https://github.com/shefskii/LocalExile-Mods` as a mod repository, or copy a mod's
   built folder into `Mods/Binaries/<id>/` (and its optional LECE client plugin into `Client/Mods/<id>/`).
2. Start the game as usual with `LocalExile.exe` (or `live.ps1` in a checkout). A running Gateway loads server mods
   automatically.
3. In game, `/mod` lists loaded mods; `/mod_enable <id>` and `/mod_disable <id>` toggle them.

Each mod's own `README.md` covers its features, chat commands, settings, and compatible LocalExile versions.
