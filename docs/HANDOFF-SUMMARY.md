# War of Champions – Full Handoff Summary

Everything discussed so far in the claude.ai Project "War of Champions", in order.
Source chat: "Spieleentwurf mit Cloudie" (13 Nov 2026) – https://claude.ai/chat/5272ab9b-f984-4dff-bfd7-9e8ca10706a3
Main design doc: `GDD-War-of-Champions.md` (version 0.3, written in German) – lives in this folder and in the Project as `claude/GDD-War-of-Champions.md`.

---

## 1. The project in one paragraph

"War of Champions" is a fantasy tactics / collection auto-battler for **Android (Google Play Store) first, Steam later maybe**. Built in **Unity**, solo developer, heavily AI-assisted, **pixel-art style** with simple battle animations. The player collects units from **8 races** (each with variants), equips them with **visible** gear (weapons, armor, mounts, accessories), places them on a **trench-style grid formation**, and watches **automatic real-time battles**. Progress through a **story campaign** (chapters across all race realms), a **7-tier rarity system**, a **pack/loot collecting feel** (like FIFA Ultimate Team packs / Genshin Impact banners), and a **converter** that recycles unwanted units/items into better ones. Multiplayer is planned for later, so the architecture must allow it from the start.

## 2. How the conversation went (chronological)

1. **Model question.** User asked which Claude model to use. Answer: a fast model for the back-and-forth design work, switch to Opus for hard code/architecture. Agreed to treat it as a long multi-phase project.
2. **Platform.** Play Store first, maybe Steam later → mobile-first, port-friendly.
3. **Original design prompt.** User pasted a long prompt describing the full idea. (That pasted text can't be retrieved from the chat anymore – its contents are reflected in GDD v0.1 below.)
4. **GDD v0.1 created** with Claude's proposals (see section 5 – some still useful as reference) and 4 open questions.
5. **User decisions, round 1:**
   - Formation is an important part of the game; animations don't need to be complex; pixel graphics.
   - Formation described as a "trench formation": 3 rows × 6 troops, then a free strip where nothing can be placed, then 3×6 again. Mentioned "16×4".
   - Claude should define race attributes using common fantasy/gaming conventions; some races may be stronger, but **scaling must be fair and rise with rarity**; every race exists in several rarities and strengths.
   - **Full elemental system** (ice etc.) tied to magic and weapon types, with resistances per race/damage type.
   - **No energy/lives system** – players can retry a level as often as they want.
   - Work **meticulously step by step**, explain more, and **ask the user questions** along the way.
6. **GDD v0.2** written.
7. **User decisions, round 2:**
   - "4×16" is **one side**; the enemy has the same on the other side.
   - Player does **not** have to fill all fields – how many they can fill depends on how many units they own/unlocked in the inventory.
   - **Rarity expanded to 7 tiers:** Common, Uncommon, Rare, Very Rare, Epic, Legendary, Mythic.
   - Between each 3×6 battle block there is **one free 1×6 row** (wasteland, nothing placeable), then the next 3×6 block, etc. – **4 blocks**. In the middle between player and enemy a larger **wasteland**, proportional, e.g. **4 or 6** rows. Enemy side (story mode or future online mode) mirrors the player side.
   - **Not every race needs an element.** Races get **variants** (e.g. Wood Elf → Nature, Snow Elf → Ice). Elements/attributes can depend on **rarity** (e.g. Demons can bring Fire and also Darkness at higher rarity). Add mythic and legendary races/variants.
   - **Variant count per race can differ** (e.g. 10 Orcs, 9 Humans, 12 Demons) as long as it's balanced. Can be complex – it should increase collecting fun. Optimizations later.
   - Add lots of **weapons, bows, magic staffs, swords, catapults, horses, armor of all kinds and rarities** for a strong pack/collection factor.
   - Unwanted items go into the **converter/recycler** to be turned into better game elements.
8. **GDD v0.3** written (current version). Only one open item left (see section 4).

## 3. Confirmed decisions (✅)

| Topic | Decision |
|---|---|
| Platform | Android / Google Play first, Steam port possible later |
| Engine | Unity |
| Art style | Pixel art, simple battle animations |
| Races | 8: Orc, Human, Elf, Dwarf, Demon, Angel, Undead, Monster/Beasts |
| Variants | Each race has variants; counts differ per race; variants can differ per rarity |
| Elements | Not fixed per race; attached to variant + rarity; purely physical units allowed |
| Resistances | Full elemental resistance system, per damage type |
| Rarity | 7 tiers: Common → Uncommon → Rare → Very Rare → Epic → Legendary → Mythic (units AND equipment) |
| Equipment | Large variety in every category and rarity (pack/collection feel) |
| Visible gear | Equipment changes how the unit looks (layered sprites) |
| Formation | Each side has its own zone; filling all fields is not required; capacity is limited by owned units |
| Battle | Automatic real-time; player influences via composition + positioning |
| Campaign | Chapters through all race realms; **no energy/lives system**, unlimited retries |
| Converter | Core system – recycle duplicates/unwanted into other, possibly rarer, things |
| Working style | Step by step, meticulous, explain, ask questions rather than assume |

## 4. Open items (⚠️) – resolve before writing grid code

1. **Formation exact numbers.** Current interpretation: per side **4 blocks of 3 rows × 6 columns (18 cells each = 72 placeable cells)**, each block separated by **1 wasteland row (1×6)**, then a **central wasteland of 4–6 rows**, enemy side mirrored.
   - ⚠️ Inconsistency to clarify: the user said "4×16" and "16 Kästchen" per block, but 3×6 = 18. Confirm whether blocks are 3×6 (18) or something else.
   - Is the central wasteland a fixed value (e.g. 4) or configurable per game mode (story vs. online)?
   - Which direction do rows run relative to the enemy (are blocks stacked front-to-back toward the enemy)?
2. Not yet worked out (were planned as next steps): full attribute table per race × variant × 7 rarities; element list final mapping; converter exchange rates; drop rates/pack odds; damage formulas.

## 5. Earlier proposals from GDD v0.1/v0.2 (NOT confirmed – reference only)

- **Base stats (Common, 1–10 scale):** Orc 9/3/6/3 · Human 5/7/4/7 · Elf 3/9/3/9 · Dwarf 8/4/8/2 · Demon 7/7/5/5 (−30% RES vs Holy) · Angel 6/8/6/6 (weak to human banish abilities) · Undead 5/6/2/4 (lifesteal, revive, immune to poison/fear) · Monsters individual. (Order: STR/INT/RES/DEX)
- **Formulas:** Melee = weapon base × (1 + STR/50) · Ranged = weapon base × (1 + DEX/50) · Crit chance = DEX × 0.5% · Mana = INT × 10 · Spell = spell base × (1 + INT/50) · Damage reduction = RES_type / (RES_type + 100).
- **Rarity effect:** moderate raw stat increase (~+8% per tier), stronger effect via extra abilities at Epic+ so "rarer ≠ always better".
- **Battle sim:** tick-based, ~10 ticks/sec, deterministic, decoupled from rendering (server can recompute for fair PvP later). Targeting: nearest / lowest HP / row priority. Range decides whether a unit can attack across wasteland or must advance.
- **Size system:** foot 1×1 · mounted 1×2 · cannon/catapult 2×2–2×3 · big monsters 2×2–3×3; bigger units get range/AoE/blocker bonuses.
- **Equipment slots:** weapon · armor · helmet · mount · 1–2 accessories; stat minimums (e.g. heavy armor needs STR ≥ X).
- **Chests:** loot pool per chapter theme (dwarf chapter drops dwarf-related items), weighted by rarity.
- **Converter (old 5-tier numbers, to be recalculated for 7 tiers):** 5 Common → 1 Uncommon, 5 → Rare, 8 → Epic, 10 → Legendary; cross-race costs more and gives random result in same role class; gold cost + time limit as abuse protection.
- **Element start list:** Physical · Fire · Ice · Nature · Arcane · Holy · Curse/Dark · Earth/Metal.
- **Scope advice:** big vision is fine, but first playable version should start small (2–3 variants per race, ~3 active rarities) and expand via updates.

## 6. Planned development order

1. Project setup + data model (incl. variant & rarity layers)
2. One race (Human) with 1–2 variants as vertical prototype
3. Grid placement (final formation)
4. Battle simulation (tick loop)
5. Attributes, elements & equipment incl. visual swap
6. Races 2–8 with a small first variant selection
7. Size system: mounts, siege weapons, monsters
8. Story mode & chapter structure
9. Inventory, pack/loot system, converter (final numbers)
10. Balancing, polish, Play Store prep
11. Later: more variants/rarities per update, multiplayer

## 7. Files

| File | What it is |
|---|---|
| `GDD-War-of-Champions.md` | The Game Design Document v0.3 (German) – the source of truth |
| `HANDOFF-SUMMARY.md` | This summary (English) |
| `CLAUDE-CODE-PROMPT.md` | Ready-to-paste starting prompt for Claude Code |

No code, Unity project, art or other files exist yet.

---

## Stand der Umsetzung (17.12.2026, nach CP-04)

| Checkpoint | Stand | PR |
|---|---|---|
| CP-00 Werkzeuge | ✅ erledigt: Git 2.56 + LFS 3.8, GitHub CLI 2.106, Unity 6000.7.0f1 + Android (SDK/NDK/JDK), VS Community 2026, Unity CLI 1.3 | – |
| CP-01 Repository | ✅ erledigt (docs/, .gitignore, .gitattributes/LFS, CLAUDE.md) | – |
| CP-02 Unity-Projekt | ✅ abgenommen + gemergt. URP 2D, Pixel Perfect (16 PPU, 640×360), Input System, Test Framework, PrimeTween 1.5.3 (npm), Pipeline. Paket-ID `com.warofchampions.game`. Test-APK über `BuildScript.BuildAndroidDev` → `Builds/Android/` | #1, #2 |
| CP-03 Datenmodell | wartet auf Rasits Abnahme | #3 |
| CP-04 Menschen-Inhalte | wartet auf Abnahme (baut auf #3 auf) | #4 |
| CP-05 Formationsraster (Logik) | nächster Schritt | – |

**Aufbau im Code**
- `Assets/_Project/Scripts/Core` → `WarOfChampions.Core` (reines C#, `noEngineReferences`): Rarity, Element, Attributes, Footprint, EquipmentSlot/WeaponStats/Loadout, CombatProfile, DataValidation. Hier kommen auch Raster (CP-05) und Kampfsimulation (CP-07) hin.
- `Assets/_Project/Scripts/Data` → `WarOfChampions.Data`: ScriptableObjects RaceDefinition, UnitVariantDefinition (Grund-Seltenheit, Portrait + Feld-Sprite, Werte pro Seltenheit), ItemDefinition.
- `Assets/_Project/Scripts/Editor`: ProjectSetup, PixelArtImporter, BuildScript, HumanContentSetup.
- `Assets/_Project/Tests/EditMode`: 40 Tests, laufen mit `unity test "<Projekt>" --mode EditMode`.

**Arbeitsweise auf diesem PC**
- Unity im Batchmode: `C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe -batchmode -nographics -projectPath <Projekt> -buildTarget Android -executeMethod <Methode>`
- gh liegt unter `C:\Program Files\GitHub CLI\gh.exe`; Git nutzt die gh-Anmeldung.
- Nach Rasits „passt“ den PR selbst mergen (siehe CLAUDE.md).

**Entscheidungen vom 17.12.** stehen in `docs/PRD.md` Abschnitt 8b/8c: Variante = Herkunft mit Grund-Seltenheit, zwei Detailstufen pro Figur, je 1 Reihe Ödland zwischen den Blöcken, ca. 4 Reihen in der Mitte.

## Stand der Umsetzung (17.12.2026, nach CP-09)

**Fertig (Phase 1, Menschen-Prototyp):**
- CP-05 Formationsraster: 4 Blöcke à 3×6 pro Seite, 1 Ödland-Reihe zwischen Blöcken, 4 Mitte, Gegner gespiegelt. Größen: Reiter 2 Richtung Gegner × 1, Belagerung 3 Richtung Gegner × 2.
- CP-05b Führung: Kosten je Seltenheit 1/1/2/2/3/4/5, Aufschlag Reiter +1, Belagerung +2, Monster +2, Varianten-Aufschlag. Limit 20, +2 pro Level, max. 60. Max. 1 mythisch, 3 legendär. Daten: `Data/Rules/Rules_Leadership.asset`.
- CP-06 Aufstellungs-Bildschirm (`Game/FormationScreen.cs`): Ziehen per Finger, grün/rot mit Grund, Führung oben.
- CP-07 Kampfsimulation (`Core/Combat/Battle.cs`): deterministisch, Ticks 10/s, nächstes Ziel, Laufen übers Ödland, Treffer gleichzeitig pro Tick, max. 3 Minuten. Zahlen in `BattleRules` (Platzhalter).
- CP-08 Kampf-Anzeige (`Game/BattleScreen.cs`): spielt Ereignisse ab, Teamstriche blau/rot, Lebensbalken erst bei Schaden, Tod = kippen + verblassen, Tempo 1×/2×/4×, Ergebnis + Nochmal/Menü.
- CP-09 Startmenü (`Game/MenuScreen.cs`), feste Gegner-Armee, „Großer Testkampf“ 72 gegen 72.
- Szene wird per Editor-Skript gebaut: Menü „War of Champions > Aufstellungs-Szene anlegen“ (`Editor/FormationSceneSetup.cs`).
- Vorschau am PC: `BuildScript.BuildWindowsPreview`, dann `WarOfChampions.exe -wocScreenshot <png> [-wocMenu | -wocBattleTicks N | -wocStress -wocBattleTicks N]` (nur Development-Build).

**Rasits Entscheidungen dieser Runde:** Führung als Währung, Geld/Gems später. UX-Grundsätze (PRD 7b): komplex, aber durchschaubar. Tote verschwinden nach kurzer unblutiger Animation. Balancing später (Phase 7). Direkt nach CP-09: Ausrüsten-Bildschirm (Schwert, Rüstung, Bogen, sichtbarer Wechsel) + Inventar-Liste. Schild ohne Priorität.

**Arbeitsweise:** Rasit testet auf dem Handy (APK per USB in „Download“). Merge nur nach eindeutigem Satz von Rasit („Ja, übernimm PR … in main“), der Sicherheitsfilter verlangt das.

## Übergabe v0.1 Menschen-Prototyp (17.12.2026) – hier weitermachen

**Stand:** Phase 1 abgeschlossen, Git-Tag `v0.1-menschen-prototyp`. Rasit hat auf dem Handy 5+ Kämpfe ohne Absturz gespielt (inkl. 72 gegen 72).

**Architektur (Assemblies unter `Assets/_Project/Scripts`):**
- `Core` (ohne UnityEngine, deterministisch): Rarity, Element, Attributes, Footprint, Equipment/Loadout, CombatProfile, Leadership, `Battlefield/` (FormationLayout, Formation), `Combat/` (Battle, BattleRules, BattleEvent).
- `Data` (ScriptableObjects): GameDefinition, RaceDefinition, UnitVariantDefinition, ItemDefinition, LeadershipRulesDefinition. Assets unter `Data/Humans` und `Data/Rules`.
- `Game` (Unity): MenuScreen → FormationScreen → BattleScreen (eine Szene `Scenes/Formation.unity`), BoardMapping, DevScreenshot.
- `Editor`: ProjectSetup, PixelArtImporter, HumanContentSetup, FormationSceneSetup, BuildScript, PreviewCapture.
- Tests: `Tests/EditMode` (89 Tests).

**Bauen und prüfen (PowerShell):**
- Tests: `unity test "<Projekt>" --mode EditMode --output <xml> --timeout 900 --format json`
- Szene neu bauen: Unity batchmode `-executeMethod WarOfChampions.EditorTools.FormationSceneSetup.Run`
- Test-APK: `-buildTarget Android -executeMethod WarOfChampions.EditorTools.BuildScript.BuildAndroidDev` → `Builds/Android/WarOfChampions-dev.apk`
- PC-Vorschau + Bildschirmfoto: `BuildScript.BuildWindowsPreview`, dann `Builds/Windows/WarOfChampions.exe -wocScreenshot <png> [-wocMenu | -wocBattleTicks N | -wocStress -wocBattleTicks N]`

**Offene Punkte / bekannt:**
- Reiter, Katapult, Monster: Regeln fertig, aber noch keine Figuren im Spiel; Kampf rechnet größere Einheiten im MVP nur mit dem Ursprungsfeld.
- Story-Bosse mit mehr Führung („Übermacht“) und Helden/Kommandanten: geplant (Phase 5 bzw. später).
- Alle Zahlen sind Platzhalter (Balancing Phase 7). Grafik ist Platzhalter (Phase 2: echte Sprites, Aseprite kauft Rasit).
- Spielstände gibt es noch nicht (beim Einbau robust lesen, siehe CLAUDE.md).

**Nächster Schritt – Phase 2, zuerst:** Ausrüsten-Bildschirm (Schwert, Rüstung, Bogen an Truppen anlegen, sichtbarer Wechsel am Sprite) und eine einfache Inventar-Liste. Schild niedrige Priorität. Vor Beginn Phase 2 im PRD in kleine Checkpoints zerlegen und Rasit kurz vorlegen.

## Stand Phase 2 (17.12.2026, nach CP-12)

- **CP-10** ✅ (PR 14, gemergt): `Core/Army` (Armee, Inventar, `Army.Equip/Unequip/EquipMany/Groups`), neue Items Langschwert, Langbogen, Lederrüstung, Kettenhemd. `Game/UnitSpriteComposer` setzt Feld-Sprite + `ItemDefinition.FieldLayer` zusammen (Schichten unter `Art/Placeholder/Layers`, müssen Read/Write haben).
- **CP-11** ✅ (PR 15, gemergt 18.12.): `Game/ArmyScreen` (Menü „Armee ausrüsten“), `Game/GameSession` hält die Armee, `Data/Rules/StartingArmy.asset`. Aufstellung zeigt Stapel der echten Armee (3 pro Seite, Blättern), Antippen zum Platzieren (Rasits Wunsch) plus Ziehen.
- **CP-12** ✅ (PR 17, gemergt 18.12.; PR 16 wurde beim Mergen von 15 automatisch geschlossen): `Core/Army/ArmySave` + `Game/SaveStore` (JSON, `.bak`-Sicherung, 1-MB-Limit). Gespeichert bei Änderungen, Kampfstart, App-Pause.
- Rasits Entscheidungen: jede Figur einzeln ausrüsten (Waffe, Rüstung, Zauberstab, Bogen …), „Alle N gleichen“ nur als Abkürzung. Antippen zum Platzieren.
- (veraltet, siehe unten) Alte Reihenfolge CP-13 Formeln / CP-14 Elemente wurde am 18.12. ersetzt.
- Tests: 127 EditMode. Vorschaubild Armee: `WarOfChampions.exe -wocScreenshot <png> -wocArmy`.

## Stand 18.12.2026 (CP-13 fertig gebaut) – hier weitermachen

- Rasit hat CP-11/12 auf dem Handy getestet: „es funktioniert alles“, Speichern klappt. Danach neue Wünsche, eingetragen im PRD Teil B/C (Version 0.3).
- **Neuer Plan:** CP-13 Bedienung → CP-14 Mehr Inhalt (Menschen in 7 Seltenheiten, Äxte, Speere mit Reichweite 2, Armbrust, leichte/mittlere/schwere Rüstung, zweites Level mit Auswahl) → CP-15 Kampfwerte (Formeln, Krit je Waffe, Wertanzeige) → CP-16 Elfen, Untote, Kobolde (je 7 Seltenheiten) → CP-17 Elemente/Zauberstab → am Ende CP-18 Sprites (Aseprite, Kauf nur mit Rasits OK), CP-19 Animation, CP-20 Sound, CP-21 Meilenstein v0.2. Nordmensch/Wüstenmensch zurückgestellt.
- **CP-13** ✅ (PR 18, gemergt 18.12.): „Alle entfernen“-Knopf nicht mehr über dem Pfeil; „Menü“-Knopf oben links in Aufstellung (speichert) und im Kampf (bricht ab); Ausrüsten mit Anzahl (1 / - / n von N / + / Alle, `ArmyScreen.Targets`); Info- und Statuszeile der Aufstellung kompakter.
- Rasits Leitlinie: Waffen müssen logisch sein (Langbogen > Kurzbogen Reichweite, Speer schlägt aus Reihe 2 hinter einem Schwertkämpfer). Neue Konzepte (Items, Werte) erst mit Rasit abklären, mit Vorschlag.
- **Technischer Hinweis für CP-14:** `WeaponStats.Validate` lehnt Nahkampf-Reichweite > 1 ab, und die Nahkampf-Logik in der Simulation muss Reichweite 2 durch eine eigene Einheit hindurch erlauben.
- Tests: 127 EditMode grün. Vorschau: `-wocArmy`, `-wocMenu`, `-wocBattleTicks N`, `-wocStress`.

## Stand 18.12.2026 (CP-14 gebaut) – hier weitermachen

- **CP-14** gebaut auf Branch `cp-14-mehr-inhalt`, wartet auf Rasits Handy-Test. Details und Zahlen: `docs/PRD.md` unter CP-14.
- **Neue Logik (Core):** `WeaponStats.attackTicks` (Tempo je Waffe, 0 = Standard), `WeaponStats.MaxMeleeReach = 2` (Stangenwaffen), `IItemStats.ExtraMoveTicks` / `CombatProfile.MoveTicks(rules)` (Gewicht), `CombatProfile.AttackTicks(rules)`. `Battle` nutzt beides. Reichweite gilt über eigene Figuren hinweg (es gab nie eine Sichtlinien-Prüfung).
- **Level:** `Core/Battlefield/LevelPlan` (reines C#, verteilt Trupps: vorne zuerst, Mitte zuerst), `Data/LevelDefinition` (Assets in `Data/Levels/`, Reihenfolge nach Dateiname). `GameSession.Levels` + `SelectedLevel`, Menü wählt mit ‹ ›, `FormationScreen.Show(menu, level)`. Ohne Level nimmt die Aufstellung die alte feste Gegner-Armee (`enemyTypes`, auch für den Testkampf 72 gegen 72).
- **Inhalts-Pakete:** `StartingArmyDefinition.Updates` (Nummer, Einheiten, Gegenstände) + `SaveData.content`. `GameSession` gibt beim Laden jedes neuere Paket einmal; neue Spieler bekommen alle. **Neue Test-Inhalte für Rasit immer als neues Paket mit höherer Nummer anhängen**, sonst sieht er sie mit seinem Spielstand nicht.
- **Content-Skript:** `Editor/HumanContentSetup.cs` ist jetzt die Quelle der Werte. Jeder Lauf setzt Variante (7 Stufen), alle Gegenstände (`Items()`-Tabelle), Pakete und Level auf die Werte im Skript. Bilder werden nur gezeichnet, wenn sie fehlen (`HumanContentSetup.Layers.cs`). Die Startarmee-Grundausstattung wird nur beim ersten Anlegen gesetzt.
- Vorschau: neu `-wocLevel N` (z. B. `-wocLevel 2 -wocBattleTicks 60`).
- Tests: 146 EditMode grün (`Tests/EditMode/ContentCp14Tests.cs`).
- **Nächste Schritte:** Rasit testet CP-14 → bei „passt“ PR mergen. Dann CP-15 Kampfwerte (Krit je Waffe, Formeln aus GDD, Werte-Anzeige) mit Rasits Meinung, danach CP-16 Elfen/Untote/Kobolde.
- Offen/Ideen: Level 2 ist mit der Grundarmee schwer (gewollt „schwerer“), Balancing später. Seltenheit ist an der Figur selbst noch nicht sichtbar (nur Farbe im Text), kommt mit echten Sprites (CP-18).

## Stand 18.12.2026 (CP-15 gebaut) – hier weitermachen

- CP-14 (PR 19) und **CP-15** (PR 20) sind gemergt. Details und Zahlen stehen in `docs/PRD.md` unter CP-15.
- **Sandbox:** `Core/Army/Sandbox.cs` (reines C#, füllt auf, nimmt nie etwas weg). `GameSession.sandbox` (Inspector, Standard an) und `sandboxTarget` (30). `FillSandbox()` läuft nach jedem Laden und in der Vorschau. Vor einem Release `sandbox` ausschalten. Mit allen Varianten sind das etwa 1380 Figuren, die Grenze im Spielstand liegt bei 2000.
- **Sortierung:** `Game/ItemSorting.cs` (Modi, Stärke-Formel), `ItemCategory` in `Core/Equipment.cs`, Feld `category` an `ItemDefinition`. `ArmyScreen.SortGroups` sortiert Figuren nach Rasse, Variante und Seltenheit. Die Aufstellung nutzt dieselbe Sortierung und hat den Knopf „Rasse nächste >“.
- **Neue Rassen und Gegenstände:** `Editor/HumanContentSetup.Cp15.cs` (partial) enthält `MoreItems()` (14 Stück), `CreateRaces()` (Elf, Ork mit Goblin und Ork, Untoter, Engel, Dämon, Ordner `Data/<Rasse>/`) und `CreateMoreLevels()` (Level 3 bis 5). Die Bilder der Rassen zeichnet `DrawRaceField(Look)`. Porträts gibt es noch keine.
- Führung startet bei 30 (`Rules_Leadership.asset`).
- Tests: 160 EditMode grün, neu ist `Tests/EditMode/ContentCp15Tests.cs`.
- **Rasit hat entschieden (18.12.2026):** Goblin bleibt eine Variante der Orks, und vorerst bleibt es bei 8 Rassen. Starke Arten dürfen erst ab höheren Seltenheiten beginnen, auch über Ungewöhnlich hinaus, damit sie schwer zu bekommen sind.
- **Nächste Schritte:** Rasit testet → bei „passt“ PR mergen. Danach CP-16 Kampfwerte (Krit je Waffe), dann CP-17 Elemente, Zauberstab und weitere Rassen (Zwerge, Kobolde).

## Stand 18.12.2026 (CP-16 gebaut) – hier weitermachen

- **CP-16 Kampfwerte** ist auf Branch `cp-16-kampfwerte` gebaut. Die Details stehen in `docs/PRD.md` unter CP-16.
- **Krits und Fehlschläge ohne Zufall:** `BattleUnit.CritMeter` und `MissMeter` sind Leisten, die um die Chance in Prozent wachsen. Bei 100 löst es aus. Die Zahlen stehen in `BattleRules` (DefaultCritDamage, CritChancePerDexterityDivisor, MaxCritChance, BaseHitChance, HitChancePerDexterityDivisor, MinHitChance, MeterStart).
- `CombatProfile` hat die neuen Methoden `Health`, `HitDamage`, `CritChance` und `CritDamage`. `Battle.HitChance` liefert die Trefferchance, und `DamageOf(…, critical)` rechnet den Krit vor der Rüstung ein. `BattleEvent.Hit` sagt, ob ein Schlag Normal, Critical oder Miss war.
- Die Krit-Werte je Waffentyp kommen aus `HumanContentSetup.CritFor(category)`.
- Tests: 170 EditMode, alle grün. Neu ist `Tests/EditMode/CombatCp16Tests.cs`.
- **Offene Frage an Rasit:** Sollen die Leisten bleiben, oder will er echten Zufall? Echter Zufall bräuchte einen eigenen, festen Zufallsgenerator mit Startzahl, damit Kämpfe online gleich bleiben.

## Stand 19.12.2026 (CP-17 gebaut) – hier weitermachen

- **CP-17** ist auf Branch `cp-17-reiter-waffen` gebaut. Der Branch baut auf `cp-16-kampfwerte` auf, PR 21 ist also zuerst dran. Details stehen in `docs/PRD.md` unter CP-17.
- **Neue Regel:** Eine Nahkampfwaffe mit Reichweite größer als 1 muss zweihändig sein (`WeaponStats.Validate`).
- **Neue Waffenfelder:** `bonusVsMounted` (Bonus gegen Reiter) und `chargeBonus` (Ansturm).
- **Reittiere:** `ItemDefinition.mountSpeed` (Platz `Mount`, Kategorie `Mount`) und `IItemStats.MountSpeed` (Standard-Implementierung 0). `CombatProfile` hat dafür `IsMounted` und `MountSpeed`. `MoveTicks` ist nie kleiner als `BattleRules.MinTicksPerCell`.
- **Ansturm:** `BattleUnit.ChargeReady` wird gesetzt, wenn die Figur läuft, und beim nächsten Angriff verbraucht. Das Ereignis heißt `HitKind.Charge`, der Schaden kommt aus `BattleRules.ChargeDamage`.
- **Führung:** Reiter kosten über `ItemDefinition.SizeOf(items)` → `SizeClass.Mounted` 1 mehr. Das nutzt die Aufstellung (`FormationScreen.EntryOf`).
- **Bild:** `UnitSpriteComposer` macht das Bild mit Reittier `MountLift` (7) Pixel höher. Die Reittier-Bilder sind 16 × 16 und heißen `Layers/Mount_*.png`.
- **Inhalte:** `Editor/HumanContentSetup.Cp17.cs` enthält `Cp17Items()` (6 Waffen, 8 Reittiere), `DrawMount(...)` und `CreateCp17Levels()` (Level 6 und 7).
- **Inventar:** `ArmyScreen.DrawInventory` ist jetzt ein Raster. `selectedItem` ist der angetippte Gegenstand, `TapItem` heißt: erst ansehen, dann anlegen. Die Überschrift zeigt die Zahl der verschiedenen Arten.
- Tests: 183 EditMode, alle grün. Neu ist `Tests/EditMode/ContentCp17Tests.cs`.
- **Offen:** Sollen manche Reittiere nur für eine Rasse sein (Skelettpferd nur für Untote, Pegasus nur für Engel …)? Brauchen Reiter ein Feld mit 2 Plätzen? Laut GDD-Größensystem in Phase 4.

## Stand 19.12.2026 (CP-18 gebaut) – hier weitermachen

- **CP-18** ist auf Branch `cp-18-reiter-ui-level` gebaut. Die Branches bauen aufeinander auf: CP-16 → CP-17 → CP-18 (PR 21, 22, dann CP-18). Details stehen in `docs/PRD.md` unter CP-18.
- **Reittier-Passung:** `ItemDefinition.raceFits` ist eine Liste aus Rassen-ID und Werte-Änderung (darf negativ sein). Dazu gibt es `FitFor(race)` und `FitScore(race)`.
  - `ArmyText.Profile` rechnet die Passung auf die Werte der Figur. Das gilt im Kampf und in der Anzeige.
  - Die Daten setzt `ApplyRaceFits()` in `Editor/HumanContentSetup.Cp18.cs`.
  - Regel aus dem Test: Bei schlechter Passung ist der Netto-Wert (Tier-Bonus + Malus) bei keinem Wert positiv und in der Summe negativ.
- **Level:**
  - `LevelDefinition` hat jetzt `tutorial` und `tip`.
  - Die Reihenfolge im Menü kommt aus dem Dateinamen (`Level_00` … `Level_10`). `MoveLevelFiles()` benennt alte Dateien um, die GUID bleibt.
  - `MenuScreen.LevelTitle` zeigt „Lernlevel“ bzw. „Level N“.
  - Der Test `EachLevel_BeatsThePreviousOne` lässt Level N+1 gegen Level N kämpfen. Wenn du ein Level änderst, muss die Kette halten.
- **UI:**
  - `Game/StatIcons.cs` enthält die 9 × 9-Symbole und ihre Farben.
  - `ArmyScreen`:
    - `showStats` schaltet das Werte-Fenster mit Balken um (`DrawStatsPanel`), `Chip(...)` zeichnet die Kurzwerte.
    - Die Unterkategorien kommen aus `subFilter`, `SubTabs` und `SubMatch`.
    - Die Vorschau startet mit `-wocArmyView 0|1|2` (Waffen 2 Hände, Werte-Fenster, Ork mit Reittieren).
- **Bedienung:** `FormationScreen.AutoPlace` (Knopf „Automatisch“, `RoleRank` und `Value`). Die Sandbox mit beiden Seiten (`Show(..., bothSides: true)`) nutzt `twoSided`, `editEnemy`, `mainFormation` und `enemyFormation`. Die Gegner-Seite wird mit `Layout.Mirror` gespiegelt. Vorschau: `-wocAuto`, `-wocBothSides`.
- Tests: 193 EditMode, alle grün.
- **Offen:** Rasit soll aus den 6 Konzepten im PRD (CP-18, 💡) wählen.

## Nächste Aufgaben (Rasit, 19.12.2026)

- Die Reihenfolge steht in `docs/PRD.md` unter „Phase 2b“: **CP-19 Rassen-Synergien** → CP-20 Gegner-Vorschau → CP-21 Konverter → CP-22 Kisten/Shop/Währungen → CP-23 Sets ab Legendär → CP-24 Turm-Modus.
- Zu Gelände, Moral und Sternen will Rasit zuerst nur ein Konzept sehen.
- Vorher ist offen: Rasit testet PR 21, 22 und 23 und sagt „passt“. Krits und Fehlschläge sind aus (Rasit 19.12.2026), Schalter `BattleRules.CritsAndMisses`. Danach Level 5, 6, 9, 10 neu abgestimmt.

## Stand 19.12.2026 (CP-19 Synergien gebaut) – hier weitermachen

- Branch `cp-19-synergien` baut auf `cp-18-reiter-ui-level` auf (krit-freier Stand, Commit 2ff80ed, ist hineingemergt). Zahlen und Technik: `docs/PRD.md` unter CP-19.
- Synergien gelten in `FormationScreen.StartBattle` für beide Seiten (`SynergyRules.Apply`). Der Test `EachLevel_BeatsThePreviousOne` rechnet sie mit ein.
- Nächster Schritt: CP-20 Gegner-Vorschau (dort auch die Synergien des Gegners zeigen), dann CP-21 Konverter usw.
- Idee: „Automatisch“ aufstellen könnte Synergien beachten.
- **CP-20 Gegner-Vorschau** gebaut auf Branch `cp-20-gegner-vorschau` (baut auf `cp-19-synergien` auf). `FormationScreen`: `previewEnemy`, `TogglePreview`, `EnemySummary` (Konter-Tipps), `SelectEnemy`. `EnemyUnits()` liefert jetzt `EnemyUnit` (Zelle, Werte, Bild, Rasse, Variante, Seltenheit, Ausrüstung, Name). Tests: 208 grün.
- **CP-21 Konverter** gebaut auf Branch `cp-21-konverter` (baut auf CP-20 auf). Neu: `Core/Economy` (`Converter`, `ConverterRules`, `GameRandom`, `PlayerProgress` + `SavedProgress` in `SaveData.progress`), `Game/UiScreen` (Basis für Konverter/Shop/Turm, Knöpfe mit Aktion), `Game/ConverterScreen`. `GameSession.Progress` und `GameSession.Catalog`. Vorschau: `-wocScreen Konverter` (Objektname). Tests: 218 grün.
- **CP-22 Kisten/Shop/Währungen** gebaut auf Branch `cp-22-kisten-shop` (baut auf CP-21 auf). Neu: `Core/Economy/Chests.cs` (Kisten mit Chancen und Garantie, `Rewards` für Siege), `PlayerProgress` mit Gold, Kristallen, gewonnenen Leveln und Kisten-Zählern, `Game/ShopScreen`. Sieg-Belohnung über `GameSession.RewardForWin` und `BattleScreen.ResultExtra` (nicht in der Sandbox mit beiden Seiten). Vorschau: `-wocScreen Shop` (öffnet eine Eisenkiste). Tests: 227 grün.
- **CP-23 Sets ab Legendär** gebaut auf Branch `cp-23-sets` (baut auf CP-22 auf). `ItemSets.Default` (3 Sets mit Teile-IDs) → `HumanContentSetup.CreateItemSets` schreibt `Data/Rules/Set_*.asset` und verknüpft die Teile. `CombatProfile.Build` rechnet den Set-Bonus in `Bonus` ein, `SynergyRules.Apply` addiert jetzt statt zu ersetzen. Tests: 233 grün.
