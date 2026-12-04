# shef's QoL (`shefs-qol`)

Personal quality-of-life tweaks for LocalExile, configurable via Mod Options, `data/mods/shefs-qol.json`, or `/shefsqol` (`/sqol`).

## Features
- **Low-Level Uniques:** Overrides the character level requirement of Headhunter (and Replica), popular chase uniques, and levelling uniques to a configurable level (default `4`).
- **All Classes Start at Scion (new characters):** Moves newly created characters' passive skill tree starting point to the Scion center start (`58833`), with an optional LECE client patch and transparent center-ring overlay. Existing characters are untouched.
- **All-Class Vendor Gems:** Adds every class's starter and quest-unlocked active skill and support gems to their corresponding Act 1–10 gem vendors.
- **Cheaper Gold Passive Respecs:** Replaces the steep exponential level-based passive tree gold respec curve with a configurable `baseCost + (level - 1) * perLevel` formula (default `2 + 0.5/level`, or set `goldRespecPerLevel` to `0` for a flat cost). Includes a matching LECE client patch for `Data/VillageBalancePerLevelShared.datc64`.
- **Cheaper Gold Gambling (Vendors & Faustus):** Replaces exponential Black Market / vendor gambling prices (and removes the high-level alt price hike) with `baseCost + (characterLevel - 1) * perLevel` (default `10 + 2/level`, or `0` per level for a flat cost).

## Chat Commands
- `/shefsqol` (or `/sqol`) — show current settings
- `/shefsqol level <1-100>` — set unique level requirement override
- `/shefsqol <headhunter|chase|levelling|uniques|scionstart|supports|skills|gems|respec|gamble> [on|off]`
- `/shefsqol respecbase <0-10000>` / `/shefsqol respecperlevel <0-100>`
- `/shefsqol gamblebase <1-10000>` / `/shefsqol gambleperlevel <0-500>`

## Requirements
- LocalExile `0.7.2-beta` (with `Game.GoldRespecCostOverride` and `OrdinaryPassiveRules.StartNodeOverride` hooks in `Modules/Core/Game`)
- Optional: LECE (NativeMods) client plugin for the Scion start passive tree UI, center ring overlay, and displayed gold respec cost
