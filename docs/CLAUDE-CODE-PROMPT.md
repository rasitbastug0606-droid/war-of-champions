# Prompt for Claude Code – War of Champions

Copy everything below the line into Claude Code. Put `GDD-War-of-Champions.md` and `HANDOFF-SUMMARY.md` in the project root (or a `docs/` folder) first.

---

You're helping me build **"War of Champions"**, a pixel-art fantasy tactics / collection auto-battler in **Unity**, targeting **Android (Google Play Store)** first and possibly **Steam** later. I'm a solo developer and will build this almost entirely with AI help.

## Read first
1. `docs/HANDOFF-SUMMARY.md` (English) – everything decided so far, open questions, earlier proposals.
2. `docs/GDD-War-of-Champions.md` (German, v0.3) – the Game Design Document and source of truth.
If they conflict, the confirmed (✅) decisions win; 💡 items are proposals, ⚠️ items are open.

## Core facts (short version)
- 8 races (Orc, Human, Elf, Dwarf, Demon, Angel, Undead, Monster/Beasts), each with a variable number of **variants**; variants and their elements can differ by **rarity**.
- **7 rarities:** Common, Uncommon, Rare, Very Rare, Epic, Legendary, Mythic – for units and equipment.
- Stats STR / INT / RES / DEX; full elemental damage + per-type resistances; elements optional per variant.
- **Visible equipment** (layered sprites): weapons, armor, helmets, shields, mounts, accessories – lots of variety for a pack/collection feel.
- **Trench formation grid**: per side 4 blocks of 3×6 cells separated by 1 non-placeable wasteland row, big central wasteland (4–6 rows), enemy side mirrored. Player doesn't need to fill every cell; capacity depends on owned units.
- **Automatic real-time battles**, deterministic tick-based simulation decoupled from rendering (multiplayer later).
- Story campaign with chapters, **no energy system** (unlimited retries), rewards/packs, and a **converter** to recycle unwanted units/items.
- Unit sizes: 1×1 foot, 1×2 mounted, 2×2–2×3 siege, up to 3×3 monsters.

## How I want you to work
- Go **step by step and meticulously**. Explain what you're doing and why, in plain language – I'm learning as we go.
- **Ask me questions** whenever something is unclear instead of assuming. Don't make big design decisions silently.
- I may write in German or English – reply in the language I use.
- All game data (races, variants, items, rarity values, levels) should be **data-driven** (ScriptableObjects / data files) so content can be added without code changes.
- Keep the battle simulation in its own pure C# module (no MonoBehaviour dependency, deterministic, testable) so it can later run on a server.
- Start small: first playable = Human race, 1–2 variants, a few rarities. Architecture must already support the full vision.
- Keep `docs/GDD-War-of-Champions.md` up to date when we decide something, and keep a short `CLAUDE.md` in the repo root with project conventions.

## First tasks
1. Read both docs and give me a short summary of your understanding plus a list of questions – **especially the open formation question** (the GDD says blocks are 3×6 = 18 cells, but I once wrote "4×16" / "16 cells"; also: is the central wasteland fixed or configurable per mode, and in which direction do blocks face the enemy?).
2. Ask me which Unity version I have installed (or recommend one) and whether a Unity project already exists.
3. Then propose the folder structure and the data model (`RaceDefinition` → `UnitVariantDefinition` → per-rarity values, `ItemDefinition`, `Rarity`, `Element`, formation/grid definition) and wait for my OK before writing code.
4. After that, follow the development order in the handoff summary (vertical slice with Humans → grid placement → tick battle sim → stats/elements/equipment → …).
