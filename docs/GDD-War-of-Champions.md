# Game Design Document: War of Champions

**Version:** 0.3 (nach zweiter Entscheidungsrunde)
**Plattform:** Android (Google Play Store), spätere Steam-Portierung möglich
**Engine:** Unity
**Entwicklung:** Solo-Entwicklung mit starker KI-Unterstützung

> Legende: 🔹 = deine ursprüngliche Vorgabe · ✅ = von dir entschieden · 💡 = mein Vorschlag · ⚠️ = offener Punkt, der noch eine Entscheidung braucht

---

## 1. Analyse der ursprünglichen Idee

🔹 Kernidee: Sammel-Armee aus acht Rassen, individuelle Ausrüstung, taktische Aufstellung auf einem Raster, automatisierte Kämpfe, Kampagnen-Fortschritt, Seltenheitssystem, Converter.

⚠️ **Scope-Hinweis (wichtig für die Planung):** Mit den Entscheidungen aus Runde 2 (variable Rassen-Varianten, 7 Seltenheitsstufen, große Ausrüstungsvielfalt) wächst der Content-Umfang in Richtung eines Live-Service-Sammelspiels (vergleichbar Genshin Impact / FIFA Ultimate Team). Das ist als **Vision** völlig in Ordnung und architektonisch bereits vorbereitet (zentrale Datenhaltung, modular). 💡 Für die *erste* spielbare Version empfehle ich trotzdem, die Content-**Menge** bewusst klein zu starten (z. B. 2–3 Varianten je Rasse, 3 aktive Seltenheitsstufen) und über spätere Updates auf die volle Vision auszubauen – das ändert nichts an der Vision selbst, nur an der Reihenfolge.

---

## 2. Spielprinzip (Kurzfassung)

🔹 *War of Champions*: Fantasy-Taktik-Sammelspiel. Armee aus acht Rassen (mit Varianten) aufbauen, ausrüsten, auf einem Raster positionieren, automatisierte Kämpfe gegen gegnerische Armeen bestreiten. Kampagne durch die Reiche aller Rassen; Sammel-Loop über Beute, Seltenheit, Converter.

---

## 3. Übersicht aller Spielsysteme

🔹 Rassen & Varianten · Attribut- & Elementsystem · Ausrüstung (Waffen/Rüstung/Reittiere/Accessoires) · Aufstellung/Schlachtfeld · Größensystem · Kampfsystem (Auto-Battle) · Story/Kampagne · Inventar · Seltenheit (7 Stufen) · Converter · (später) Multiplayer

---

## 4. Die acht Rassen & ihre Varianten

✅ **Entschieden:** Jede Rasse kann mehrere **Varianten/Typen** besitzen (z. B. Elf → Waldelf, Schnee-Elf), die eigene Attribute und Elementaraffinitäten mitbringen können. Die Anzahl der Varianten darf zwischen Rassen **unterschiedlich** sein (z. B. 10 Ork-Varianten, 9 Menschen-Varianten, 12 Dämonen-Varianten) – solange es balanciert bleibt. Varianten/Elemente können außerdem je **Seltenheitsstufe** variieren (z. B. gewöhnlicher Dämon = nur Feuer, legendärer Dämon = Feuer + Dunkelheit).

✅ **Entschieden (17.12.2026):** Eine Variante ist eine **Herkunft/ein Volk** (z. B. Standardmensch, Nordmensch, Wüstenmensch) mit logischen Vorteilen (Nordmensch: Eis-Resistenz). Jede Variante hat eine **Grund-Seltenheit** und kommt nur ab dieser Stufe aufwärts vor (Standardmensch ab Gewöhnlich, Nordmensch/Wüstenmensch ab Ungewöhnlich bzw. Selten). Richtwert: pro Rasse **ungefähr gleich viele** Varianten. Jede Variante hat zwei Grafiken: ein detailreiches **Portrait** (Startbildschirm, Inventar, Detailansicht) und ein kleineres, klar erkennbares **Feld-Sprite** (Schlachtfeld).

💡 Datenmodell-Konsequenz: `UnitVariant` (Rasse + Typ + Seltenheit) als eigene Datenebene über der Basis-`RaceDefinition` – passt gut zur geplanten ScriptableObject-Architektur, erhöht aber die Zahl der zu pflegenden Datensätze deutlich (siehe Scope-Hinweis oben).

Rollen-Grundgerüst (unverändert):

| Rasse | Grundrolle | Beispiel-Varianten (Vorschlag) |
|---|---|---|
| Ork | Schwerer Nahkämpfer | Kriegsork, Berserker, Schamanen-Ork |
| Mensch | Vielseitig | Ritter, Bogenschütze, Paladin, Magier |
| Elf | Fernkampf/Magie | Waldelf (Natur), Schneeelf (Eis), Hochelf (Arkan) |
| Zwerg | Schwere Rüstung/Technik | Minenzwerg, Kanonier, Rüstungsschmied |
| Dämon | Offensiv-Allrounder | Feuerdämon, Schattendämon, Höllenfürst (hoch selten) |
| Engel | Licht/Heilung | Wächterengel, Erzengel (hoch selten) |
| Untoter | Lebensraub/Wiederbelebung | Skelett, Lich, Vampir |
| Monster/Bestien | Einzeleinheiten | Drache, Troll, Golem, Riesenspinne, Greif |

---

## 5. Attribut- und Elementsystem

🔹 STR → Nahkampfschaden & Ausrüstungslast · INT → Mana & Zauberstärke · RES → Schadensreduktion · DEX → Fernkampfschaden, Präzision, Kritchance.

✅ **Entschieden:** Elemente sind **nicht fest an eine Rasse gebunden**, sondern eine Eigenschaft, die eine konkrete Variante/Seltenheitsstufe mitbringen kann – muss aber nicht (rein physische Einheiten bleiben möglich).

💡 Mögliche Elementtypen (Startliste, erweiterbar): Physisch · Feuer · Eis · Natur · Arkan · Heilig · Fluch/Dunkel · Erde/Metall (Zwergentechnik). Resistenz wird dadurch pro Schadenstyp geführt statt global: Schadensreduktion = RES_Typ / (RES_Typ + 100).

---

## 6. Raster- und Aufstellungssystem ⚠️ **letzte Zahlen noch zu bestätigen**

✅ Bestätigt: Jede Seite (Spieler **und** Gegner) hat ihre eigene Formationszone. Der Spieler muss nicht alle Felder füllen – wie viele Felder er überhaupt bestücken kann, hängt davon ab, wie viele Einheiten/Varianten er im Inventar freigeschaltet hat.

💡 **So verstehe ich deine genauere Beschreibung** (bitte final bestätigen):

Eine Formationszone (pro Seite) besteht aus **mehreren Kampfreihen-Blöcken**, jeder Block = 3 Reihen × 6 Spalten (18 Felder), getrennt durch 1 Reihe × 6 Spalten „Ödland" (nicht platzierbar):

```
Block 1:  [ ][ ][ ][ ][ ][ ]   (Reihe 1)
          [ ][ ][ ][ ][ ][ ]   (Reihe 2)
          [ ][ ][ ][ ][ ][ ]   (Reihe 3)
Ödland:   ░░░░░░░░░░░░░░░░░░   (1 Reihe, nicht platzierbar)
Block 2:  [ ][ ][ ][ ][ ][ ]
          [ ][ ][ ][ ][ ][ ]
          [ ][ ][ ][ ][ ][ ]
Ödland:   ░░░░░░░░░░░░░░░░░░
Block 3:  ... (usw., insgesamt 4 Blöcke)
```

Danach folgt ein **größeres** zentrales Ödland (Spieler- zu Gegnerzone), dessen Breite konfigurierbar ist (z. B. 4–6 Reihen) – und auf der Gegnerseite spiegelt sich exakt die gleiche Struktur.

⚠️ **Bitte einmal kurz gegenchecken, damit ich das final festzurren kann:**
1. Sind es wirklich **4 Blöcke** à 3×6 pro Seite (= 72 platzierbare Felder pro Seite, zzgl. Ödland-Reihen dazwischen)?
2. Das zentrale Ödland zwischen den Seiten: fester Wert (z. B. 4) oder variabel je Spielmodus (Story vs. späterer Online-Modus)?

💡 Technischer Hinweis: Das ergibt ein recht großes Gesamtraster. Spielmechanisch kein Problem (nicht alle Felder müssen besetzt sein), aber bei der Grafik-Performance auf älteren Android-Geräten behalte ich das im Blick, sobald wir ans Rendering gehen.

---

## 7. Größen- und Platzsystem

🔹/💡 Formen-Raster:

| Einheitentyp | Feldgröße | Form |
|---|---|---|
| Fußeinheit | 1 Feld | 1×1 |
| Berittene Einheit (Pferd, Einhorn, Pegasus) | 2 Felder | 2 Richtung Gegner × 1 breit ✅ |
| Kanone/Katapult/Ballista | 6 Felder | 3 Richtung Gegner (ganze Blocktiefe) × 2 breit ✅ |
| Große Monster | individuell | 2×2 bis 3×3 |

✅ **Führung (17.12.2026):** Neben dem Platz kostet jede Einheit „Führung“. Kosten je Seltenheit 1/1/2/2/3/4/5 (Gewöhnlich bis Mythisch), Aufschlag Reiter +1, Belagerungswaffe +2, großes Monster +2, eigener Aufschlag je Variante möglich. Startlimit 20 (ab 18.12.2026: 30, Rasit), +2 pro Spielerlevel, höchstens 60. Max. 1 mythische und 3 legendäre Einheiten pro Armee. Gegner nutzen dasselbe Budget, Story-Bosse dürfen mehr haben („Übermacht“, vorher sichtbar). Später: Helden/Kommandanten erhöhen die Führung. Alles Platzhalter, Balancing später.

✅ **Waffen und Reittiere (Rasit, 19.12.2026):** Nahkampfwaffen mit Reichweite 2 (Langspeer, Pike, Langaxt, Hellebarde) und große Waffen (Langschwert, Streitaxt) sind zweihändig, also ohne Schild. Speere mit Schild reichen nur 1 Feld. Speere, Piken und Lanzen machen Bonus-Schaden gegen Reiter. Reittiere: Jeder darf alles reiten, unpassende Tiere geben aber einen Malus statt des Bonus (z. B. Ork auf Pferd, Engel auf Skelett- oder Höllenpferd). Passende Tiere geben einen Extra-Bonus. Reiter laufen schneller, stürmen nach dem Laufen an und kosten 1 Führung mehr.

✅ **Level-Aufbau Beta (Rasit, 19.12.2026):** Ein Lernlevel mit Anleitung, danach 5 Beta-Level, dann weitere, die immer schwerer werden. Jedes Level hat einen Tipp.
✅ **Rassen und Arten (18.12.2026, Rasit):** Innerhalb einer Rasse gibt es Arten (Varianten), z. B. Goblin und Ork bei den Orks, so wie Bauer oder Kommandant bei Menschen. Vorerst bleibt es bei 8 Rassen, später dürfen es mehr werden. Starke Arten (z. B. Engel, Dämonen) beginnen erst ab höheren Seltenheiten (Ungewöhnlich oder höher) und sollen später schwer zu bekommen sein.

---

## 8. Ausrüstungs- und Inventarsystem

✅ **Entschieden:** Große Ausrüstungsvielfalt über alle Seltenheitsstufen, bewusst als Sammel-/Pack-Faktor gestaltet (ähnlich FIFA-Packs / Genshin-Banner-Gefühl):

- **Waffen:** Schwerter, Äxte, Bögen, Armbrüste, Magiestäbe, Speere, Hämmer, Kanonen, Katapulte
- **Rüstung:** leicht/mittel/schwer, Helme, Schilde
- **Reittiere:** Pferd, Einhorn, Pegasus, weitere
- **Accessoires:** Ringe, Amulette, magische Gegenstände

💡 Jede Kategorie existiert über alle 7 Seltenheitsstufen – Drop-Raten/Pack-Chancen pro Stufe sind ein eigener Balancing-Schritt, den wir später konkret ausarbeiten.

🔹 Inventar: zentral, filterbar nach Kategorie, Rasse, Variante, Seltenheit, Gegenstandstyp.

⚠️ Technischer Hinweis (unverändert wichtig): sichtbare Ausrüstung = mehrschichtige Sprite-Varianten pro Rasse/Variante → größter Art-Aufwand im Projekt.

---

## 9. Seltenheitssystem

✅ **Entschieden – 7 Stufen statt 5:** Gewöhnlich → Ungewöhnlich → Selten → Sehr Selten → Episch → Legendär → **Mythisch**.

Gilt für Einheiten/Varianten **und** Ausrüstung. Jede Rasse kann über alle 7 Stufen hinweg vorkommen, muss aber nicht symmetrisch viele Varianten pro Stufe haben.

---

## 10. Kampfsystem

🔹 Automatisches Echtzeit-System, Spieler wirkt über Zusammenstellung & Positionierung.

💡 Tick-basierte Simulation, von der Grafik entkoppelt (wichtig für späteren Multiplayer). Reichweite entscheidet, ob eine Einheit über Ödland-Reihen hinweg angreifen kann oder vorrücken muss – passt zur Block-Struktur aus Abschnitt 6.

✅ **Tod und Anzeige (17.12.2026):** Gestorbene Einheiten spielen eine kurze, unblutige Todesanimation je Truppentyp und verschwinden dann (keine Leichen, spart Leistung). Lebensbalken über den Köpfen. Animationen und Sound im Detail später.

---

## 11. Story-Modus und Belohnungen

🔹 Kampagne mit Kapiteln durch die Reiche aller Rassen.

✅ **Entschieden:** Kein Energie-/Lebenssystem – beliebig viele Wiederholungsversuche pro Level.

💡 Belohnungen: XP, Währung, Truhen/Packs (siehe Abschnitt 8), Ausrüstung, Reittiere, neue Einheiten/Varianten.

---

## 12. Converter-System

✅ **Bestätigt, Grundidee bleibt zentral:** Überflüssige Einheiten/Items werden gegen andere, ggf. seltenere, eingetauscht – wichtiger Ausgleich dafür, dass bei einem Pack-System immer unerwünschte Doppel/Items anfallen.

💡 Die genauen Umtauschkurse (wie viele Items pro Stufe, Cross-Rasse-Kosten, Missbrauchsschutz) rechne ich neu, sobald die 7 Stufen und die Varianten-Zahl pro Rasse feststehen – sonst würde ich jetzt Zahlen festlegen, die wir gleich wieder anpassen müssten.

---

## 13. Technische Architektur-Hinweise (Unity)

💡 Zentrale Datenhaltung über ScriptableObjects: `RaceDefinition` → `UnitVariantDefinition` (pro Variante) → Werte pro Seltenheitsstufe. Kampf-Simulation als eigenes, von der Darstellung entkoppeltes Modul. Ausrüstungs-Visuals über Sprite-Layering.

---

## 14. Vorgeschlagene Entwicklungsreihenfolge

1. Projekt-Setup + Datenmodell (inkl. Varianten- & Seltenheits-Ebenen)
2. Eine Rasse (Mensch) mit 1–2 Varianten als vertikaler Prototyp
3. Grid-Aufstellung (finale Formation aus Abschnitt 6)
4. Kampf-Simulation (Tick-Loop)
5. Attribut-, Element- & Ausrüstungssystem inkl. visueller Swap
6. Rassen 2–8 mit erster, kleiner Varianten-Auswahl ergänzen
7. Größensystem: Reittiere, Belagerungswaffen, Monster
8. Story-Modus & Kapitelstruktur
9. Inventar, Pack-/Loot-System, Converter (mit finalen Zahlen)
10. Balancing, Polish, Play-Store-Vorbereitung
11. *(später)* Mehr Varianten/Seltenheitsstufen pro Update, Multiplayer

---

## Offene Entscheidungen (Stand aktuell)

1. ⚠️ Formation Abschnitt 6: 4 Blöcke à 3×6 pro Seite – so korrekt? Zentrales Ödland fest oder variabel?

(Alle anderen vorherigen Punkte sind entschieden.)
