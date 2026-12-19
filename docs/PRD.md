# PRD: War of Champions

**Version:** 0.3 (Phase 2 in Checkpoints zerlegt, 17.12.2026)
**Stand:** 16.12.2026
**Rollen:** Rasit = Management (entscheidet). Claude = Macher (setzt um, schlägt vor, prüft).
**Grundlage:** `GDD-War-of-Champions.md` v0.3, `HANDOFF-SUMMARY.md`, Entscheidungen vom 16.12.2026

> **Was ist ein PRD?** Ein „Product Requirements Document" sagt, **was** wir bauen, **für wen**, **was zuerst** kommt und **wann ein Schritt fertig ist**. Das GDD beschreibt das Spiel im Detail. Das PRD ist unser Bauplan mit Checkpoints.
>
> Legende: ✅ entschieden · 💡 Vorschlag von Claude · ❓ offene Frage an Rasit

---

## 1. Ziel

Ein Pixel-Art-Fantasy-Spiel für **Android (Google Play Store)**, später eventuell **Steam**. Der Spieler sammelt Einheiten aus 8 Rassen, rüstet sie mit sichtbarer Ausrüstung aus, stellt sie in einer Grabenformation auf und schaut zu, wie die Schlacht automatisch abläuft.

**Erstes großes Ziel (MVP / „Menschen-Prototyp"):** Ein spielbarer Kampf auf dem Handy. Menschen gegen Menschen, auf der echten Formation, mit automatischem Kampf und Sieg/Niederlage.

## 2. Zielgruppe

- Handy-Spieler, die Sammeln und Taktik mögen (Fans von Auto-Battlern, Pack-Öffnen wie in FIFA Ultimate Team, Sammeln wie in Genshin Impact).
- Kurze Sessions: ein Kampf soll in wenigen Minuten vorbei sein. 💡
- Keine Energie, keine Leben: beliebig oft wiederholen. ✅

## 3. Umfang

### Im MVP (Menschen-Prototyp)
- 1 Rasse: **Mensch**, 3 Seltenheitsstufen (💡 Gewöhnlich, Ungewöhnlich, Selten).
- Die Rolle entsteht durch die Ausrüstung: ein Mensch mit Schwert und Schild wird zum Nahkämpfer, mit Bogen zum Fernkämpfer. ✅ Für den MVP reichen 2 bis 3 einfache Waffen (💡 Schwert, Schild, Bogen), noch ohne sichtbaren Sprite-Wechsel.
- Querformat. ✅
- Die echte Formation: pro Seite **4 Blöcke à 3×6 = 18 Felder** hintereinander, Gegner gespiegelt. ✅
- Einheiten per Ziehen auf Felder setzen. Alle Blöcke sind frei bestückbar, auch Nahkämpfer ganz hinten. ✅ Nicht alle Felder müssen voll sein. ✅
- Automatischer Echtzeitkampf, Ergebnis Sieg oder Niederlage. ✅
- Platzhalter-Grafik (einfache Pixel-Figuren reichen), gebaut mit Pixelorama. Farben und Größe orientieren sich an den Eclipse-Court-Bildern (siehe Abschnitt „Grafik-Stil und Referenzen“). ✅
- Läuft als Test-App (APK) auf Rasits Android-Handy.

### Später (nicht im MVP)
- Attribute, Elemente und Ausrüstung mit sichtbarem Wechsel am Sprite
- Rassen 2 bis 8, mehr Varianten, alle 7 Seltenheitsstufen
- Größensystem (Reiter 1×2, Kanonen 2×2 bis 2×3, Monster bis 3×3)
- Belagerungswaffen (Katapult, Ballista, Kanone) als Gerät, das von einer Einheit (z. B. einem Menschen) bedient wird ✅
- Story-Modus mit Kapiteln
- Inventar, Packs/Truhen, Converter
- Balancing, Play-Store-Veröffentlichung
- Multiplayer (Architektur wird **jetzt schon** darauf vorbereitet) ✅
- Ödland-Design je Map, Kapitel oder Online-Modus, eventuell als Cosmetic pro Spieler ✅

## 4. Anforderungen

### Spiel (funktional)
| # | Anforderung | Status |
|---|---|---|
| F1 | 8 Rassen mit unterschiedlich vielen Varianten | ✅ (MVP: nur Mensch) |
| F1b | Rolle (Ritter, Bogenschütze …) ist keine Variante, sondern ergibt sich aus der Ausrüstung | ✅ |
| F1c | Belagerungswaffen werden von einer Einheit bedient | ✅ (nach MVP) |
| F2 | 7 Seltenheitsstufen für Einheiten und Ausrüstung | ✅ (MVP: 3 aktiv) |
| F3 | Attribute STR, INT, RES, DEX | ✅ |
| F4 | Elemente hängen an Variante und Seltenheit, nicht an der Rasse | ✅ |
| F5 | Formation: 4 Blöcke à 3×6 pro Seite, gespiegelt, alle Blöcke frei bestückbar | ✅ |
| F6 | Ödland in der Mitte ist nur Optik und austauschbar | ✅ |
| F7 | Wie viele Felder man füllen kann, hängt von den eigenen Einheiten ab | ✅ |
| F8 | Kampf läuft automatisch, Spieler wirkt nur über Aufstellung und Auswahl | ✅ |
| F9 | Keine Energie, keine Leben | ✅ |
| F10 | Converter als Kernsystem | ✅ (nach MVP) |
| F11 | Aufstellungs-Währung **„Führung“**: jede Einheit kostet Führung (je Seltenheit + Größen-Aufschlag), Limit pro Aufstellung wächst mit dem Spielerlevel, Gegner nutzen dasselbe Budget | ✅ Logik in CP-05b, Anzeige ab CP-06 |
| F12 | Gestorbene Einheiten: kurze, unblutige Todesanimation je Truppentyp, danach verschwinden sie (keine Leichen). Lebensbalken über den Köpfen | ✅ (CP-08 einfach, schön ab Phase 2) |

### Technik (nicht-funktional)
| # | Anforderung |
|---|---|
| T1 | Alle Spieldaten (Rassen, Varianten, Items, Werte) liegen als Daten vor (ScriptableObjects), nicht im Code. Neue Inhalte ohne Code-Änderung. |
| T2 | Die Kampfsimulation ist reines C#, ohne Unity-Abhängigkeit, deterministisch (gleicher Start = gleiches Ergebnis), mit Tests. Wichtig für späteren Multiplayer. |
| T3 | Simulation und Grafik sind getrennt. Die Grafik spielt nur ab, was die Simulation berechnet. 💡 ca. 10 Ticks pro Sekunde |
| T4 | Flüssig auf einem Mittelklasse-Android-Handy. 💡 Ziel 60 FPS, Minimum 30 FPS |
| T5 | Offline spielbar. Spielstand lokal gespeichert. |
| T6 | Keine Passwörter, API-Schlüssel oder Signier-Schlüssel im Git-Repo. |

## 5. Werkzeuge und Technik (Empfehlung)

| Was | Empfehlung | Warum |
|---|---|---|
| Engine | **Unity 6.7 LTS** (aktuelle Langzeit-Version) | Stark für 2D und Android, riesige Community, KI kennt Unity sehr gut. „LTS" = 2 Jahre Fehlerbehebungen. |
| Sprache | **C#** | Die Sprache von Unity, daran führt kein Weg vorbei. |
| Render-Vorlage | **Universal 2D (URP)** | Offizielle 2D-Vorlage, gut für Pixel-Art und Handys. |
| Code-Editor | **Visual Studio Community 2022** (kostenlos) oder **VS Code** mit Unity-Erweiterung | Visual Studio wird vom Unity Hub direkt mitinstalliert, am einfachsten. |
| Versionskontrolle | **Git** + **Git LFS** | Git speichert jeden Stand (Checkpoint) und man kann jederzeit zurück. Git LFS ist nötig für große Dateien wie Bilder und Sounds. |
| Online-Ablage | **GitHub**, privates Repository | Sicherung in der Cloud, Grundlage für Reviews und Automatisierung. |
| Tests | **Unity Test Framework** | Automatische Prüfung, dass die Kampflogik stimmt. |
| Pixel-Grafik | MVP: **Pixelorama** (kostenlos, installiert). Ab Phase 2: **Aseprite** (19,99 $ einmalig, Steam oder aseprite.org) ✅ | Aseprite erst kaufen, wenn Phase 2 beginnt: Ebenen und Animationen für sichtbare Ausrüstung, offizieller Unity-Importer. 💡 Optional KI-Tool PixelLab (ab 12 $/Monat) erst in Phase 2 testen. |
| Docker | **Nicht nötig** | Docker braucht man für Server. Ein Unity-Handyspiel läuft ohne. Erst beim Multiplayer-Server wird es wieder interessant. |
| Automatisierung | 💡 später **GitHub Actions** mit **GameCI** | Baut und testet automatisch bei jedem Push. Lohnt sich erst nach dem MVP. |

**Git vs. GitHub, kurz erklärt:** Git ist das Programm auf deinem PC, das alle Versionen speichert. GitHub ist die Webseite, auf der diese Versionen als Backup liegen und geteilt werden können. Wir brauchen beides.

## 6. Arbeitsablauf pro Checkpoint ✅

```
1. PRD lesen      → Welcher Checkpoint ist dran? Was sind die Abnahmekriterien?
2. Umsetzen       → Claude baut den Checkpoint.
3. Prüfen         → Tests laufen lassen + Review (Code-Qualität UND Sicherheit).
4. Abnahme        → Rasit schaut drauf (kurz testen oder Screenshot) und sagt OK.
5. Commit         → Git-Commit mit klarer Nachricht, Push zu GitHub.
6. PRD abhaken    → Checkpoint als erledigt markieren.
```

**Was das Sicherheits-Review prüft:**
- Keine Geheimnisse im Repo (Passwörter, Schlüssel, Keystore für den Play Store).
- Nur vertrauenswürdige Pakete und Assets (Unity Package Manager, Asset Store).
- Keine unnötigen Android-Berechtigungen.
- Spielstand-Dateien werden sauber gelesen (kaputte Datei darf das Spiel nicht abstürzen lassen).
- Später bei Multiplayer: der Server entscheidet, nicht das Handy (Schutz gegen Schummeln).

💡 **Weitere Empfehlungen zum Ablauf:**
- **Ein Checkpoint = ein Commit** (oder wenige). Kleine Schritte, damit man leicht zurück kann.
- **Branches:** 💡 Für jeden Checkpoint ein eigener Zweig (`cp-03-datenmodell`), danach Zusammenführen in `main` per Pull Request. So bleibt `main` immer lauffähig.
- **Tags** für Meilensteine (z. B. `v0.1-menschen-prototyp`).
- **CLAUDE.md** im Projekt: kurze Regeln für Claude, damit jede neue Sitzung gleich weiß, wie wir arbeiten.
- **Backup:** GitHub ist das Backup. Nach jedem Checkpoint pushen.

## 7. Checkpoints

### Phase 0: Einrichtung

**CP-00: Werkzeuge installieren** ✅ erledigt 16.12.2026
- Git und Git LFS installieren, Git mit Name und E-Mail einrichten.
- Unity Hub + Unity 6.7 LTS mit Modul „Android Build Support" (inkl. SDK/NDK/OpenJDK) und Visual Studio.
- GitHub-Konto prüfen, privates Repository „war-of-champions" anlegen.
- **Fertig, wenn:** `git --version` und `git lfs version` antworten, Unity Hub zeigt 6.7 LTS mit Android-Modul, leeres GitHub-Repo existiert.

**CP-01: Repository einrichten** ✅ erledigt 16.12.2026
- Ordnerstruktur: `docs/` (GDD, Handoff, PRD), Unity-Projekt im Hauptordner.
- `.gitignore` für Unity (Library, Temp, Builds usw. nicht hochladen).
- `.gitattributes` für Git LFS (png, psd, aseprite, wav, mp3 …).
- `CLAUDE.md` mit Projektregeln.
- **Fertig, wenn:** Erster Commit ist auf GitHub, keine Unity-Müllordner im Repo, Bilder laufen über LFS.

**CP-02: Unity-Projekt anlegen** ✅ erledigt 17.12.2026
- Projekt mit Vorlage „Universal 2D".
- Pixel-Art-Einstellungen (kein Weichzeichnen, Pixel Perfect Camera).
- Build-Ziel Android, App-Name und Paket-ID gesetzt.
- **Fertig, wenn:** Leere Szene startet im Editor ohne Fehler und eine leere Test-App lässt sich auf Rasits Handy installieren.

### Phase 1: Menschen-Prototyp (MVP)

**CP-03: Datenmodell** ✅ 17.12.2026
- Grundbausteine als Daten: Seltenheit (7 Stufen), Element, Attribute (STR/INT/RES/DEX), Rasse, Variante, Werte pro Seltenheit, Item mit Ausrüstungsplätzen (Waffe, Schild …).
- **Fertig, wenn:** Man im Unity-Editor eine neue Rasse/Variante per Rechtsklick anlegen kann und automatische Tests für die Werte grün sind.

**CP-04: Menschen-Inhalte und erste Waffen** ✅ 17.12.2026
- Rasse Mensch mit 3 Seltenheitsstufen und Startwerten.
- Erste Ausrüstung: Schwert, Schild, Bogen. Die Waffe bestimmt Reichweite und Schadensart.
- Platzhalter-Sprites (Pixelorama, ca. 32 × 32 Pixel, gemeinsame Fußlinie).
- **Fertig, wenn:** Ein Mensch mit Schwert und Schild sich im Test wie ein Nahkämpfer verhält und ein Mensch mit Bogen wie ein Fernkämpfer.

**CP-05: Formationsraster (Logik)** ✅ 17.12.2026
- Raster als reines C#: 4 Blöcke à 3×6 pro Seite, Trennreihen, Ödland in der Mitte, Gegner gespiegelt.
- Regeln: Feld frei/belegt, nicht auf Ödland setzen, Kapazität = eigene Einheiten.
- **Fertig, wenn:** Tests prüfen Feldzahl (72 pro Seite), Spiegelung, Platzierungsregeln, alles grün.
- Größen (Bildschirmsicht, Block = 3 Spalten Richtung Gegner × 6 Zeilen): Reiter = 2 Felder Richtung Gegner × 1 Zeile (6 Reiter + 6 Fußtruppen füllen einen Block). Belagerungswaffe = 3 Felder Richtung Gegner × 2 Zeilen (3 füllen einen Block). ✅ 17.12.2026

**CP-05b: Führung (Logik)** ✅ 17.12.2026
- Kosten je Seltenheit (Platzhalter): Gewöhnlich 1, Ungewöhnlich 1, Selten 2, Sehr selten 2, Episch 3, Legendär 4, Mythisch 5.
- Größen-Aufschlag: Reiter +1, Belagerungswaffe +2, großes Monster +2. Varianten können einen eigenen Aufschlag haben (z. B. Engel).
- Startlimit 20, +2 pro Spielerlevel, höchstens 60 (Platzhalter, Rasit 17.12.2026). Höchstens 1 mythische und 3 legendäre Einheiten pro Armee.
- Story-Bosse dürfen mehr Führung haben als der Spieler. Das wird vor dem Kampf angezeigt („Übermacht: Gegner hat 30 Führung“). Umsetzung mit dem Story-Modus (Phase 5).
- Später (notiert): Ein Held/Kommandant kann die Führung erhöhen (z. B. +5), wie in King’s Bounty.
- Alle Zahlen stehen in den Spieldaten (`Data/Rules/Rules_Leadership.asset`), nicht im Code. Balancing später.
- **Fertig, wenn:** Tests zeigen: Limit wird eingehalten, Entfernen gibt Führung zurück, 2. mythische Einheit wird abgelehnt.

**CP-06: Formation anzeigen und aufstellen** ✅ 17.12.2026 (Rasit auf dem Handy: Felder übersichtlich, Ziehen klappt, Grafik später)
- Raster auf dem Bildschirm, Einheiten per Finger ziehen und ablegen, wieder entfernen.
- **Lesbarkeits-Test:** Alle 4 Blöcke voll besetzt auf echter Handygröße prüfen. Sind Felder und Figuren noch gut zu treffen und zu erkennen?
- **Fertig, wenn:** Rasit kann auf dem Handy eine Aufstellung bauen. Ungültige Felder werden abgelehnt.

**CP-07: Kampfsimulation (Logik)** ✅ 17.12.2026
- Reines C#, Tick-Schleife, Zielwahl (z. B. nächster Gegner), Bewegen, Angreifen, Sterben, Sieg/Niederlage.
- Reichweite entscheidet: über Ödland schießen oder vorrücken.
- **Fertig, wenn:** Tests zeigen: gleicher Start ergibt immer dasselbe Ergebnis, ein Kampf endet immer (kein Endlos-Kampf).

**CP-08: Kampf anzeigen** ✅ 17.12.2026 (Rasit auf dem Handy: „läuft flüssig“)
- Die Grafik spielt den Kampf ab: Laufen, Angriff, Treffer, Tod, einfache Lebensbalken.
- Tod: kurze, unblutige Animation, danach verschwindet die Einheit (keine Leichen, spart Leistung). Lebensbalken über den Köpfen. Schöne Animationen und Sound kommen später (Phase 2). ✅ 17.12.2026
- Ergebnis-Bildschirm mit Sieg/Niederlage und „Nochmal".
- **Lesbarkeits-Test:** Kampf mit 72 Einheiten pro Seite auf dem Handy. Freund und Feind am Teamzeichen (z. B. farbiger Ring) unterscheidbar? Falls zu klein: Zoom oder Kamerafahrt einplanen.
- **Fertig, wenn:** Ein kompletter Kampf läuft auf dem Handy flüssig von Anfang bis Ende.

**CP-09: Meilenstein Menschen-Prototyp** ✅ 17.12.2026 (Rasit: „passt, keine Abstürze, funktioniert einwandfrei“)
- Feste Gegner-Aufstellung, ein einfaches Menü (Aufstellen → Kampf → Ergebnis).
- Review der ganzen Phase, Git-Tag `v0.1-menschen-prototyp`.
- **Fertig, wenn:** Rasit spielt 5 Kämpfe hintereinander auf dem Handy ohne Absturz und sagt „passt".

### Phase 2: Ausrüstung, Kampfwerte, Grafik (💡 Vorschlag 17.12.2026, Rasit hat den Start freigegeben)

**Teil A: Ausrüstung**

**CP-10: Ausrüstung in Schichten (Logik + Grafik)** ✅ 17.12.2026 (Rasit: „sieht gut aus, passt“)
- Armee und Inventar als reines C#: jede Einheit hat eine feste ID, Variante, Seltenheit und Ausrüstung. Das Inventar zählt Gegenstände. Anlegen nimmt den Gegenstand aus dem Inventar, Ablegen legt ihn zurück. Zweihändig (Bogen) und Schild schließen sich aus.
- Neuer Platz im Spiel: **Rüstung** (Lederrüstung, Kettenhemd). Dazu je eine bessere Waffe (Langschwert, Langbogen), damit das Inventar mehr als eine Seltenheit zeigt.
- Sichtbarer Wechsel: die Figur besteht aus Schichten (Körper, Rüstung, Schild, Waffe). Jede Kombination wird automatisch zusammengesetzt, Kampf und Aufstellung zeigen sie sofort.
- **Fertig, wenn:** Tests zeigen Anlegen/Ablegen/Tauschen mit korrektem Inventar, ein Vorschaubild zeigt dieselbe Figur in 4 Ausrüstungen.

- ✅ Rasit 17.12.2026: **Jede Figur wird einzeln ausgerüstet** (Waffe, Rüstung, Zauberstab, Bogen …). Zauberstab kommt als Waffe dazu (Magie über INT, Details mit CP-13/14).

**CP-11: Ausrüsten-Bildschirm und Inventar-Liste** ✅ 18.12.2026 (Rasit am Handy: „funktioniert alles“)
- Neuer Menüpunkt „Armee“. Links die Einheiten (gleiche Einheiten gestapelt, z. B. „Standardmensch · Schwert + Schild ×12“), Mitte die große Figur mit ihren Plätzen, rechts das Inventar.
- Gegenstand antippen = anlegen. Werte vorher → nachher sichtbar, grün/rot mit Grund („Bogen braucht beide Hände, Schild wird abgelegt“).
- Die Aufstellung nutzt danach die ausgerüsteten Einheiten.
- ✅ Rasit 17.12.2026: Aufstellen auch per **Antippen**: Truppe unten antippen, dann freie Felder antippen (eine Figur pro Tipp). Ziehen von der Leiste und Verschieben auf dem Feld bleiben zusätzlich.
- **Fertig, wenn:** Rasit auf dem Handy umrüstet und den Wechsel an der Figur, in der Aufstellung und im Kampf sieht.

**CP-12: Spielstand** ✅ 18.12.2026 (Rasit: nach Neustart war alles noch da)
- Armee, Inventar und letzte Aufstellung werden auf dem Handy gespeichert.
- Robust: kaputte oder fremde Datei → Spiel startet trotzdem (Sicherungskopie, sonst Startarmee), nie Absturz.
- **Fertig, wenn:** Tests mit kaputten Dateien grün, und nach App-Neustart ist alles noch da.

**Teil B: Rasits Wünsche vom 18.12.2026** ✅ (Rasit hat CP-11/CP-12 am Handy getestet: „funktioniert alles“)

Leitlinie von Rasit: Ausrüstung muss **logisch** sein (Langbogen schießt weiter als Kurzbogen, Speer reicht weiter als Schwert). Claude entwickelt eigene, schlüssige Konzepte und spricht größere Ideen vorher kurz mit Rasit ab.

**CP-13: Bedienung verbessern** ✅ 18.12.2026 (PR 18)
- Knopf „Alle entfernen“ (Truppen zurück auf die Bank) sitzt nicht mehr über dem Pfeil, sauber platziert.
- Neuer Knopf **„Menü“ oben links** in Aufstellung und Kampf: Kampf abbrechen, zurück ins Menü.
- Ausrüsten übersichtlicher: oben wählt man **wie viele** Figuren des Stapels man ausrüstet (1, 5, 10 oder alle, mit + / −), dann einen Gegenstand antippen. Anzeige „Gilt für 5 von 12“.
- **Fertig, wenn:** Rasit auf dem Handy eine bestimmte Anzahl Figuren auf einmal ausrüsten und einen Kampf abbrechen kann.

**CP-14: Mehr Inhalt** ✅ 18.12.2026 (PR 19)
- Menschen in **allen 7 Seltenheiten** (Gewöhnlich bis Mythisch), Werte steigen fair.
- Mehr Ausrüstung in mehreren Seltenheiten: Schwerter, Äxte, **Speere** (reichen 2 Felder weit: ein Speerkämpfer hinter einem Schwertkämpfer kämpft mit), Bögen (Langbogen weiter als Kurzbogen), Armbrust, Schilde, Rüstungen (leicht/mittel/schwer).
- **Zweites Level** mit anderer Gegner-Armee, Level-Auswahl im Menü.
- Nordmensch/Wüstenmensch erst später (Rasit 18.12.2026).
- **Fertig, wenn:** Tests zeigen: höhere Seltenheit = stärker, Speer trifft aus der 2. Reihe, beide Level spielbar.

*Umgesetzt (💡 Claudes Konzepte, Zahlen sind Platzhalter, Balancing Phase 7):*
- **Menschen:** Bonus auf alle 4 Attribute je Seltenheit 0 / 2 / 4 / 7 / 10 / 14 / 19 (Gewöhnlich bis Mythisch). Steigt immer schneller, höher ist immer stärker.
- **Drei neue Waffen-Eigenschaften:**
  - **Reichweite 2 für Stangenwaffen** (Speer, Hellebarde, Heldenspeer): trifft aus der 2. Reihe über eine eigene Figur hinweg.
  - **Angriffstempo je Waffe** (`attackTicks`, 10 Ticks = 1 s): Dolch 0,6 s, Schwert 1,0 s, Handaxt 1,3 s, Streitaxt 1,6 s, Kurzbogen 1,3 s, Langbogen 1,7 s, Armbrust 2,5 s. Leichte Waffen schlagen oft und schwach (Rüstung bremst sie stark), schwere selten und hart.
  - **Gewicht** (`extraMoveTicks`): Kettenhemd/Schuppenpanzer +1, Paladin-Harnisch und Turmschild +2, Plattenrüstung +3 Ticks pro Feld. Mehr Schutz = langsamer.
- **Bögen logisch:** Kurzbogen Reichweite 6 (schneller), Kompositbogen 7, Langbogen 8 (langsamer), Sturmbogen 9.
- **23 Gegenstände** (vorher 7), jede Seltenheit kommt vor: Dolch, Schwert, Handaxt, Speer, Kurzbogen, Holzschild, Lederrüstung (Gewöhnlich) · Langschwert, Langbogen, Armbrust, Eisenschild, Kettenhemd (Ungewöhnlich) · Hellebarde, Streitaxt, Kompositbogen, Turmschild, Schuppenpanzer (Selten) · Ritterschwert, Plattenrüstung (Sehr selten) · Königsklinge, Paladin-Harnisch (Episch) · Sturmbogen (Legendär) · Heldenspeer (Mythisch).
- **Level als Spieldaten** (`LevelDefinition`, `Data/Levels/`): Trupps pro Block, Figuren stehen vorne zuerst, in der Reihe von der Mitte nach außen. Gegner halten sich an das Start-Führungs-Limit (damals 20, ab CP-15 30). Menü: Level mit ‹ › wählen.
  - Level 1 „Grenzposten“: 12 Schwertkämpfer mit Schild, 6 Bogenschützen.
  - Level 2 „Speerwall“: 6 Schildwachen (Ungewöhnlich, Kettenhemd), direkt dahinter 6 Speerträger, ein Hauptmann mit Hellebarde, 4 Armbrüste, 2 Langbögen.
- **Inhalts-Pakete** für bestehende Spielstände: Die Startarmee hat eine Liste „Pakete“ mit Nummer. Jeder Spielstand bekommt jedes Paket genau einmal (Feld `content` im Spielstand). Paket 1 (CP-14): 6 gewöhnliche, 2 seltene, je 1 sehr seltener, epischer, legendärer und mythischer Mensch + alle neuen Gegenstände zum Testen.
- Armee-Bildschirm: Inventar mit Reitern **Alle / Waffe / Schild / Rüstung**, jede Zeile zeigt Reichweite, Schaden, Tempo und Boni. Werte der Figur zeigen „Schlag alle x s“ und „Schwer“.
- Tests: 146 EditMode grün (u. a. Speer aus Reihe 2, Schwert nicht, Dolch öfter als Streitaxt, Platte langsamer, beide Level enden, Paket nur einmal).

**CP-15: Sandbox, Sortierung, neue Rassen** ✅ 18.12.2026 (PR 20)
*Rasits Wünsche (18.12.2026):* „von allem 30“ zum Testen, Führung 20 → 30, neue Rassen (Elfen, Goblins, Engel, Dämonen …) mit anderen Werten, mehr und ausgewogenere Gegenstände, Inventar sortieren nach Seltenheit, Waffentyp, Schaden, Stärke, Tempo.
- **Führung:** Start-Limit 30 (statt 20), +2 je Spieler-Level bleibt.
- **Sandbox** (`GameSession.sandbox`, an für die Testphase): Beim Laden wird die Armee aufgefüllt, bis von **jeder Einheit (Rasse + Seltenheit) und jedem Gegenstand 30** da sind. Nimmt nie etwas weg, ausgerüstete Figuren bleiben. Knopf „Auffüllen (30)“ im Armee-Bildschirm. Höchstens 2000 Figuren (Spielstand-Limit). Vor dem Verkauf abschalten.
- **Sortierung im Inventar:** Knopf „Sortiert: …“ wechselt Seltenheit → Waffentyp → Schaden → Stärke → Tempo. Stärke = Schaden pro 10 s (Waffen) bzw. RES × 10 (Schild/Rüstung). Gleichstand: höhere Seltenheit, dann Name. Jeder Gegenstand hat dafür eine **Kategorie** (Dolch, Schwert, Axt, Keule, Stangenwaffe, Bogen, Armbrust, Wurfwaffe, Schild, leichte/mittlere/schwere Rüstung).
- **Rassen-Filter:** Armee-Bildschirm „Rasse: …“, Aufstellung Knopf unten links springt zur nächsten Rasse auf der Bank. Figuren sind nach Rasse, dann Seltenheit (höchste zuerst) sortiert.
- **Neue Rassen** (💡 Werte STR/INT/RES/DEX, Platzhalter-Bilder, Seltenheits-Bonus wie Menschen):
  - Elf 8/13/7/14: **Waldelf** (ab Gewöhnlich). Flink, gute Schützen, zerbrechlich.
  - Ork 9/6/8/11: **Goblin** (ab Gewöhnlich, flink und schwach) und **Ork** (ab Ungewöhnlich, +5 STR +4 RES). ✅ Goblin bleibt eine Variante (Art) der Ork-Rasse, wie Bauer oder Kommandant bei Menschen. Erstmal bleibt es bei 8 Rassen, später dürfen es mehr werden (Rasit 18.12.2026).
  - Untoter 11/8/9/7: **Skelettkrieger** (ab Gewöhnlich). Stark, ungeschickt.
  - Engel 12/14/12/12: **Himmelswächter**, Dämon 15/11/10/10: **Höllenkrieger**. Beide erst ab Ungewöhnlich und **+1 Führung**. ✅ Rasit 18.12.2026: Starke Arten dürfen erst ab höheren Seltenheiten beginnen, auch höher als Ungewöhnlich. Manche Arten sollen später sehr schwer zu bekommen sein.
  - Zwerge und Monster kommen später.
- **14 neue Gegenstände** (jetzt 37): Schleuder, Wurfspeer, Faustschild (Gewöhnlich) · Gambeson, Streitkolben (Ungewöhnlich) · Säbel (Selten) · Elfenbogen, Kriegshammer (Sehr selten) · Repetierarmbrust (Episch) · Runenaxt, Sonnenschild, Drachenschuppen (Legendär) · Sternenpanzer, Phönixbogen (Mythisch).
- **Ausgewogener:** Streitaxt 16 → 18 Schaden (lohnt sich gegen das langsame Tempo), Armbrust 7 Felder, 14 Schaden, alle 2,5 s.
- **Level 3–5:** „Elfenhain“ (wenige Elfen vorne, viele Bogenschützen mit großer Reichweite), „Totenacker“ (eine Masse aus Skeletten), „Höllentor“ (Goblins mit Speer und Schleuder, dahinter Orks und Dämonen). Gegner halten sich an 30 Führung.
- Tests: 160 EditMode grün (u. a. Sandbox füllt auf und nimmt nichts weg, alle Sortierungen, Rassen haben eigene Stärken, Engel/Dämon teurer, alle 5 Level enden).
- **Fertig, wenn:** Rasit auf dem Handy von allem 30 hat, sortieren kann und mit den neuen Rassen kämpft.

**CP-16: Kampfwerte** 🔨 gebaut 18.12.2026, wartet auf Rasits Handy-Test (Branch `cp-16-kampfwerte`)
- Formeln aus dem GDD: STR für Nahkampf, DEX für Fernkampf, Treffer und **kritische Treffer je Waffe** (z. B. Dolch/Bogen höher), RES und Rüstung senken Schaden. Zahlen in den Spieldaten.
- Werte-Anzeige im Ausrüsten-Bildschirm (Schaden, Leben, Krit, Reichweite). Rasit gibt danach seine Meinung.
- **Fertig, wenn:** Tests zu jeder Formel grün, Kampf bleibt deterministisch.

*Umgesetzt (💡 Claudes Konzepte, Zahlen in `BattleRules`, Platzhalter):*
- **Ohne Würfel: Leisten.** Jede Figur hat eine Krit-Leiste und eine Fehlschlag-Leiste. Jeder Angriff füllt sie um die Chance in Prozent. Bei 100 passiert es, dann beginnt die Leiste von vorn. 20 % Krit heißt also genau jeder 5. Schlag. Das ist fair, vorhersehbar und durchschaubar (UX-Leitlinie), und gleiche Aufstellung ergibt weiterhin den gleichen Kampf (online-tauglich). Die Leisten starten in der Mitte (50). ✅ Rasit 19.12.2026: „keine Krits erstmal, zu schwer zu balancen für den Anfang“ → Krits und Fehlschläge sind **aus** (`BattleRules.CritsAndMisses = false`, jeder Schlag trifft normal, Krit-Anzeigen ausgeblendet). Der Code bleibt, damit man es später wieder einschalten kann.
- **Leben** = 40 + 2 × RES. **Schaden pro Schlag** = Waffe + STR (Nahkampf) bzw. DEX (Fernkampf) / 2. Danach wird der Schaden um RES/4 kleiner, und ein Schild hält 2 ab (unverändert).
- **Krit-Chance** = Waffe + DEX / 5, höchstens 60 %. Ein **Krit** vervielfacht den Schaden **vor** der Rüstung (Standard ×1,5).
- **Trefferchance** = 95 % + (DEX Angreifer − DEX Ziel) / 2, zwischen 70 und 100 %. Flinke Ziele (Elfen, Goblins) weichen öfter aus. Ein Fehlschlag macht keinen Schaden.
- **Krit je Waffentyp** (Chance, Schaden):

  | Waffentyp | Krit-Chance | Krit-Schaden |
  |---|---|---|
  | Dolch | 25 % | ×2 |
  | Schwert | 12 % | ×1,5 |
  | Axt | 10 % | ×1,75 |
  | Keule/Hammer | 5 % | ×1,5 |
  | Stangenwaffe | 8 % | ×1,5 |
  | Bogen | 15 % | ×1,5 |
  | Armbrust | 20 % | ×2 |
  | Wurfwaffe | 10 % | ×1,5 |

  Gespeichert ist das in `WeaponStats.critChance` und `critDamage`, gesetzt über `HumanContentSetup.CritFor`.
- **Anzeige:**
  - Die Figur zeigt „Leben · Schaden · Krit % ×Faktor“.
  - Das Inventar zeigt „Krit x %“.
  - Beim Ausrüsten siehst du „Schaden a → b, Krit a % → b %“.
  - Im Kampf blitzt ein Krit gold auf, ein Fehlschlag gar nicht.
- Tests: 170 EditMode grün. Geprüft wird u. a.: genau jeder 5. Schlag ist ein Krit, ein Krit wirkt vor der Rüstung, ein flinkes Ziel weicht 15 von 100 Mal aus, und jede Waffe hat Krit-Werte.

**CP-17: Waffenvarianten, Reittiere, besseres Inventar** 🔨 gebaut 19.12.2026, wartet auf Rasits Handy-Test (Branch `cp-17-reiter-waffen`, baut auf CP-16 auf)
*Rasits Wünsche (19.12.2026):* Waffen in Lang- und Kurzform (Langaxt, Kurzaxt, Langspeer, Kurzspeer, Wurfspeer als Fernwaffe). Zweihänder wie Langschwert, große Axt und großer Speer gehen wie der Bogen nicht mit Schild. Speere mit Schild schlagen nur 1 Reihe weit, sonst wären sie zu stark. Speere und Lanzen sind stark gegen Reiter. Dazu kommen Pferde und Fantasy-Reittiere (Skelettpferd, Einhorn, Pegasus, Höllenpferd …), aber nicht jede Rasse braucht ein eigenes. Das Inventar zeigt **verschiedene Gegenstände je Kategorie** statt der Gesamtstückzahl. Die Oberfläche soll sich an Sammelspielen wie Capybara Go orientieren.
- ✅ **Regel:** Jede Nahkampfwaffe mit Reichweite 2 ist zweihändig, also ohne Schild. Das wird beim Prüfen der Spieldaten erzwungen. Einhändige Speere reichen 1 Feld.
- **Waffen:**
  - Kurzspeer (der alte „Speer“) reicht jetzt 1 Feld, eine Hand, Schild möglich, +50 % gegen Reiter.
  - Langschwert: zweihändig, 12 Schaden.
  - Heldenspeer: zweihändig, +100 % gegen Reiter.
  - Hellebarde: +75 % gegen Reiter.
  - Wurfspeer: Fernwaffe, +30 % gegen Reiter.
  - Die Handaxt heißt jetzt Kurzaxt.
  - Neu: Kurzschwert (C), Langspeer (C, Reichweite 2, zweihändig, +75 %), Wurfaxt (U, Fern 3, einhändig), Langaxt (U, Reichweite 2, zweihändig), Reiterlanze (R, einhändig, Ansturm ×2), Pike (VR, Reichweite 2, doppelter Schaden gegen Reiter).
- **Reiter** (💡 Claudes Konzept):
  - Reittiere liegen im neuen Platz „Reittier“. Wer eines trägt, ist ein Reiter und kostet **1 Führung mehr** (GDD-Aufschlag).
  - Reiter laufen schneller: Pferd 0,3 s pro Feld statt 0,5 s, schnelle Reittiere 0,2 s. Niemand läuft schneller als 0,2 s.
  - **Ansturm:** Der erste Nahkampf-Schlag nach dem Laufen macht ×1,5 Schaden, mit der Reiterlanze ×2. Er blitzt wie ein Krit.
  - **Bonus gegen Reiter:** Speere, Piken und Lanzen machen mehr Schaden, wenn das Ziel ein Reiter ist. Beides wirkt vor der Rüstung.
  - Das Reiterbild wird 7 Pixel höher, die Figur sitzt auf dem Tier.
- **8 Reittiere:**

  | Reittier | Seltenheit | Boni |
  |---|---|---|
  | Pferd | C | RES +2 |
  | Warg (Riesenwolf) | U | STR +3, RES +1, DEX +2 |
  | Schlachtross | R | STR +2, RES +6 |
  | Skelettpferd | R | STR +2, RES +4, DEX +1, schnell (0,2 s pro Feld) |
  | Einhorn | E | INT +6, RES +2, DEX +6, schnell |
  | Höllenross | L | STR +8, RES +6, schnell |
  | Pegasus | L | STR +2, INT +2, RES +4, DEX +8, schnell |
  | Greif | M | STR +10, RES +8, DEX +6, schnell |

  Alle Reittiere kann jede Rasse nutzen (⚠️ Rasit fragen, ob manche nur für eine Rasse sein sollen).
- **Inventar neu (wie in Sammelspielen):**
  - Raster mit 4 × 3 Feldern. Jedes Feld hat einen Rahmen in der Farbe der Seltenheit, zeigt das Bild der Figur mit dem Gegenstand und klein die Stückzahl (×30).
  - Innen ist das Feld grün, wenn der Gegenstand passt, und rot, wenn nicht.
  - Oben steht „Waffen · 30 Arten“, also wie viele **verschiedene** Gegenstände es in der Kategorie gibt.
  - Die Reiter heißen Alle / Waffen / Schilde / Rüstung / Reittier.
  - Einmal antippen zeigt Name, Seltenheit, Waffentyp und Werte. Nochmal antippen oder „Anlegen“ legt an.
- **Level 6 „Reitersturm“** (Ritter mit Lanze auf Schlachtross, Reiter, Bogenschützen) und **Level 7 „Wilde Jagd“** (Höllenreiter, Skelettreiter, Knochen mit Langspeer).
- Die Level 2 bis 4 nutzen jetzt Langspeere ohne Schild.
- Tests: 183 EditMode grün. Geprüft wird u. a.:
  - Reichweite 2 nur zweihändig.
  - Ein Reittier macht schneller, und Reiter kosten +1 Führung.
  - Speere treffen nur Reiter härter.
  - Ansturm gibt es nur einmal nach dem Laufen, und Fußsoldaten stürmen nie an.
  - Das Reiterbild ist höher.

**CP-18: Reittier passt zur Rasse, Unterkategorien, Lernlevel, Werte mit Symbolen** 🔨 gebaut 19.12.2026, wartet auf Rasits Handy-Test (Branch `cp-18-reiter-ui-level`, baut auf CP-17 auf)
*Rasits Wünsche (19.12.2026):*
- Jeder darf alles reiten, aber unpassende Reittiere geben **einen Malus statt eines Bonus**, z. B. ein Ork auf einem Pferd oder ein Engel auf einem untoten oder dämonischen Pferd.
- Die Waffen bekommen Unterkategorien wie Nahkampf und Fernkampf, die anderen Reiter (Schilde, Rüstung, Reittier) auch.
- Es kommt ein Lernlevel, danach 5 Beta-Level, und 3 neue Level, die immer schwerer werden.
- Die Werte der Figur werden übersichtlicher: mit Symbolen und Balken (wie in Brotato), alle Werte erst nach Antippen. Stärke = Schwert, Intelligenz = Gehirn.

- ✅ **Reittier-Passung** (`ItemDefinition.raceFits`, Zahlen von Claude, Balancing später):
  - Wenn ein Tier gut zur Rasse passt, gibt es einen Extra-Bonus.
  - Wenn es schlecht passt, hebt der Malus den Bonus des Tiers auf und geht darunter. Am Ende ist kein Wert besser als ohne Tier, mindestens einer ist schlechter.
  - Tempo und Ansturm bleiben auch bei schlechter Passung.

  | Reittier | passt gut | passt schlecht |
  |---|---|---|
  | Pferd | Mensch, Elf | Ork, Untoter, Dämon |
  | Warg | Ork (auch Goblin) | Mensch, Elf, Engel |
  | Schlachtross | Mensch, Engel | Ork, Untoter, Dämon |
  | Skelettpferd | Untoter, Dämon | Engel, Elf, Mensch |
  | Einhorn | Elf, Engel | Ork, Untoter, Dämon |
  | Höllenross | Dämon, Untoter | Engel, Elf, Mensch |
  | Pegasus | Engel, Elf | Dämon, Untoter |
  | Greif | Mensch, Engel | Untoter, Dämon |

  - Im Inventar zeigt ein grünes ▲ „passt gut“ und ein rotes ▼ „passt schlecht“, jeweils für die gewählte Figur.
  - Die Detailansicht und die Meldung beim Anlegen zeigen, was am Ende gilt, z. B. „Ork: passt schlecht, Malus (RES −1, DEX −2)“.
- **Unterkategorien im Inventar:**
  - Waffen: Alle / Nah / Fern / 2 Hände / 1 Hand
  - Schilde: Alle / Leicht / Schwer
  - Rüstung: Alle / Leicht / Mittel / Schwer
  - Reittier: Alle / Passt gut / Schnell
  - Die Überschrift zeigt z. B. „Zweihänder · 17 Arten“.
- **Werte mit Symbolen:**
  - Unter den Plätzen stehen 7 kleine Felder mit Symbol und Zahl:
    - Stärke (Schwert), Intelligenz (Gehirn), Widerstand (Schild), Geschick (Pfeil)
    - Leben (Herz), Schaden (Stern-Blitz), Reichweite (Zielscheibe)
  - Wer die Figur oder „Werte“ antippt, sieht alle 10 Werte mit Balken: Leben, Schaden, Schlagtempo, Reichweite, Krit, Laufen, STR, INT, RES, DEX. Dazu kommen eine kurze Erklärung und die Reittier-Passung.
  - Die Symbole sind im Code gezeichnet (`Game/StatIcons.cs`). So gibt es keine fremden Bilder und keine Lizenzfragen.
- **Level neu (11 Stück, leicht → schwer):**
  - Lernlevel: Übungsplatz (4 Rekruten, 2 Schützen, mit Anleitung)
  - Beta-Level 1 bis 5: Grenzposten, Totenacker, Orkhorde (neu), Höllentor, Elfenhain
  - Level 6 bis 10: Speerwall, Reitersturm, Wilde Jagd, Himmelswacht (neu), Thron der Champions (neu)
  - Jedes Level hat einen **Tipp**, der im Menü und beim Aufstellen steht. Im Menü steht „Lernlevel“ statt einer Nummer.
  - Die Level-Dateien wurden umbenannt, ihre IDs bleiben gleich.
  - **Schwierigkeit geprüft:** Ein Test lässt jedes Level als Armee gegen das vorige kämpfen, und das spätere muss gewinnen. Dafür wurden Elfenhain etwas leichter und Höllentor, Reitersturm und Wilde Jagd besser ausgerüstet. Alle Gegner bleiben bei höchstens 30 Führung.
- **Bequemer (Rasit: „besser zum Nutzen, sehr angenehm für den Spieler“):**
  - Neuer Knopf **„Automatisch“** beim Aufstellen. Ein Tipp nimmt die stärksten bewaffneten Stapel (höchstens 6 je Stapel, bis die Führung voll ist) und stellt sie sinnvoll auf: Schilde ganz vorne, dahinter Nahkämpfer, dann Langspeere, Fernkämpfer hinten. Danach kann man alles noch ändern.
  - „Alle entfernen“ steht direkt darunter.
- **Sandbox mit beiden Seiten** (Rasits Wunsch):
  - Im Menü gibt es den Knopf „Sandbox: beide Seiten aufstellen“.
  - Links schaltet der Knopf „Seite“ zwischen deiner Seite und der Gegner-Seite um. Beide Seiten nutzen alle Figuren, auch „Automatisch“ geht für beide.
  - Die Gegner-Seite wird im Kampf gespiegelt und nicht gespeichert.
- Krits und Fehlschläge vorerst aus (Rasit). Danach Level neu abgestimmt, die Leiter „jedes Level schlägt das vorige“ gilt weiter.
- Tests: 193 EditMode grün (neu: `ContentCp18Tests`).
- 💡 **Weitere Konzepte (Vorschläge, noch nicht gebaut, Rasit entscheidet):**
  1. **Rassen-Synergien** wie in Auto-Battlern: Stehen 6 oder mehr Figuren einer Rasse in einem Block, bekommt der Block einen kleinen Bonus (z. B. Elfen +DEX).
  2. **Sterne je Level** (1 bis 3): 1 Stern fürs Gewinnen, 2 für wenige Verluste, 3 für schnell gewonnen. Das lädt zum Wiederholen ein.
  3. **Belohnung nach dem Sieg:** eine Truhe mit Gegenständen. Die Wahrscheinlichkeiten stehen sichtbar dabei (UX-Leitlinie).
  4. **Kampf-Auswertung:** Nach dem Kampf zeigen Balken den Schaden je Trupp, damit man sieht, was gewirkt hat.
  5. **Aufstellungen speichern:** 3 Plätze für eigene Formationen.
  6. **Gelände je Level:** z. B. Wald (Fernkampf −1 Reichweite) oder Brücke (nur 3 Reihen).

### Phase 2b: Spieltiefe und Fortschritt (Rasits Entscheidungen vom 19.12.2026)
*Quelle: Rasits Antwort auf die 10-Ideen-Liste im Projekt-Chat. Zuerst kommt die Bedienung, Aussehen erst später.*

| Idee | Rasits Entscheidung | Plan |
|---|---|---|
| Synergien | ✅ bauen und gut balancieren | **CP-19** |
| Gegner-Vorschau | ✅ bauen | **CP-20** |
| Bedienung weiter verbessern | ✅ laufend | in jedem CP |
| Konverter | ✅ bauen | **CP-21** |
| Kisten, Shop, erste Währungen | ✅ bauen (Kisten statt Kapseln) | **CP-22** |
| Ausrüstungs-Sets | ✅ nur Sets ab Legendär geben Boni | **CP-23** |
| Turm-Modus | ✅ „sehr gute Idee“ | **CP-24** |
| Gelände | ✅ als Hintergrund mit Effekt, kein Karten-Bauen | erst Konzept, dann CP |
| Tägliche Aufgaben, Login-Belohnung | ✅ kommt, Details später | später |
| Moral und Flucht | ❓ erst nur Konzept | nicht umsetzen |
| Sterne/Verbessern | ❓ erst Konzept, muss zum Konverter passen | nicht umsetzen |
| Helden/Kommandanten | ❌ nicht als feste Figuren. Helden baut man sich selbst über Ausrüstung | nicht umsetzen |
| Wiederholung/Zeitlupe | ❌ lieber nicht | nicht umsetzen |
| Dekoratives Feld bauen | ❌ erst mal beiseite | nicht umsetzen |

✅ **Leitlinie (Rasit):** Das Feld soll nicht voller Mythischer stehen. Mythische Figuren sind sehr selten und dafür richtig stark, das gilt auch für Waffen. Es gibt die Führungs-Grenzen max. 1 mythische und 3 legendäre Figuren.

**CP-19: Rassen-Synergien und -Konflikte** 💡
- Rasits Idee:
  - Eine Armee nur aus einer Rasse bekommt einen Bonus.
  - Bestimmte Rassen-Paare passen gut zusammen, z. B. Untote + Dämonen, Orks + Elfen („Natur“), Menschen + Engel („heilig“).
  - Feindliche Paare bekommen einen Malus, z. B. Dämonen + Engel.
- Claude macht vor dem Bau das Konzept mit Zahlen, zeigt die Bonusse sichtbar vor dem Kampf an (UX-Leitlinie) und prüft das Balancing mit Testkämpfen.
- **Gebaut 19.12.2026** (Branch `cp-19-synergien`, wartet auf Rasits Test):
  - Eine Rasse zählt ab **25 %** der aufgestellten Figuren (mindestens 3). Reine Armee: 100 % eine Rasse, mindestens 6 Figuren. Gilt für beide Seiten, auch für Level-Gegner.
  - Reine Armee: Mensch „Disziplin“ Leben +10 %, Schaden +8 % · Elf „Waldläufer“ Leben +5 %, Tempo +10 % · Ork „Blutrausch“ Schaden +18 % · Untote „Unsterblich“ Leben +15 % · Engel „Himmelsschild“ Schutz 12 % · Dämon „Höllenglut“ Schaden +10 %, Tempo +5 %.
  - Bündnisse (für beide Rassen): Naturbund Elf + Ork Leben +4 %, Tempo +4 % · Heiliger Bund Mensch + Engel Schutz 8 % · Schattenpakt Untote + Dämon Schaden +10 % · Alte Allianz Mensch + Elf Tempo +8 %.
  - Fehden: Erbfeinde Engel + Dämon Schaden −10 % · Licht gegen Tod Engel + Untote Tempo −10 %.
  - Technik: `Core/Combat/Synergies.cs` (Regeln, `BattleBonus`, `Apply`), `CombatProfile.Bonus/WithBonus`, Übertrag in `Battle` (kleine Prozente wirken genau). Daten: `Data/Rules/Rules_Synergies.asset`. Anzeige: Zeile unter der Führung (grün/rot) plus Hinweis „Noch 2× Engel für Heiliger Bund“.
  - Balancing: Tests in `SynergyCp19Tests` (jeder Bonus gewinnt einen gleichen Kampf, keiner ist mehr wert als 4 Extra-Figuren, reine Armee im Schnitt stärker als ein Bündnis, Fehden schaden). Level 2, 4, 8, 9 leicht angepasst, damit die Kette „jedes Level schwerer“ hält.

**CP-20: Gegner-Vorschau** 💡
Die Gegner-Armee ist vor dem Kampf sichtbar, damit man gezielt kontern kann (z. B. Speere gegen Reiter).
- **Gebaut 19.12.2026** (Branch `cp-20-gegner-vorschau`, baut auf CP-19 auf): Knopf „Gegner ansehen“ links in der Aufstellung. Er zeigt die Gegner-Armee auf derselben Fläche (gespiegelt), dazu die Trupps („6× Goblinspeer (Nah 2)“), die Synergien des Gegners und Konter-Tipps (viele Reiter → Speere, viele Fernkämpfer → Schilde, viele Stangenwaffen → Fernkampf). Eine Gegner-Figur antippen zeigt ihre Werte. „Zurück zum Aufstellen“ oder der Kampf beenden die Vorschau. In der Sandbox mit beiden Seiten bleibt der Knopf „Seite wechseln“. Vorschau-Bild: `-wocEnemy`.

**CP-21: Konverter** 💡
- Man legt Gegenstände (später auch Figuren) hinein und bekommt andere, mit Chance auf eine höhere Seltenheit. Beispiel von Rasit: 8 ungewöhnliche Gegenstände, dann eine Chance auf eine höhere Seltenheit.
- Kurse und Wahrscheinlichkeiten stehen sichtbar dabei, mit Pity (garantierter Treffer nach X Versuchen).
- Claude rechnet die Zahlen aus und orientiert sich an ähnlichen Spielen.
- **Gebaut 19.12.2026** (Branch `cp-21-konverter`): Menü „Konverter“. Seltenheit wählen, Anzahl mit − / + / „Für 100 %“, Ergebnis-Art wählen (Alles, Waffe, Rüstung, Schild, Reittier). Chance pro Stück: Gewöhnlich 12,5 %, Ungewöhnlich 10 %, Selten 10 %, Sehr selten 8 %, Episch 6 %, Legendär 4 % (mindestens 3 Stück). Fehlschlag gibt 1 Gegenstand derselben Stufe. **Pech-Schutz:** Die Chance eines Fehlversuchs wird gespeichert und beim nächsten Versuch dieser Stufe dazugezählt. Die letzte Kopie und angelegte Ausrüstung werden nie genommen. Zufall über `GameRandom` mit Zustand im Spielstand (Neuladen ändert nichts). Technik: `Core/Economy/Converter.cs`, `PlayerProgress` (`SaveData.progress`), `Game/UiScreen.cs` (Grundgerüst für einfache Bildschirme), `Game/ConverterScreen.cs`. Später: auch Figuren einlegen.

**CP-22: Kisten, Shop, erste Währungen** 💡
- Kisten in verschiedenen Stufen mit sichtbaren Chancen je Seltenheit, ein Shop und die ersten Währungen.
- Echtgeld kommt erst später und nur mit Rasits OK.
- **Gebaut 19.12.2026** (Branch `cp-22-kisten-shop`): Menü „Shop (Kisten)“, Gold und Kristalle oben rechts im Menü und im Shop. **Währungen:** Gold für jeden Sieg (40 + 20 je Level), beim ersten Sieg zusätzlich 100 + 25 je Level Gold und 10 + 2 je Level Kristalle. Die Belohnung steht im Ergebnis-Fenster. **Kisten** (je 3 Gegenstände, jeder einzeln gezogen, Chancen stehen dabei): Holzkiste 150 Gold (Gewöhnlich 60 %, Ungewöhnlich 30 %, Selten 8,5 %, Sehr selten 1,5 %; Selten garantiert spätestens in der 5. Kiste). Eisenkiste 400 Gold (Ungewöhnlich 45 %, Selten 35 %, Sehr selten 15 %, Episch 5 %; Episch garantiert spätestens in der 10.). Goldkiste 40 Kristalle (Selten 40 %, Sehr selten 35 %, Episch 18 %, Legendär 6,5 %, Mythisch 0,5 %; Legendär garantiert spätestens in der 15.). Der Garantie-Zähler je Kiste wird gespeichert und angezeigt („spätestens in N Kisten“). Kein Echtgeld. Sandbox füllt auf 5000 Gold und 500 Kristalle auf. Technik: `Core/Economy/Chests.cs` (`ChestType`, `Chests`, `Rewards`), `PlayerProgress` (Gold, Kristalle, gewonnene Level, Kisten-Zähler, alles beim Laden begrenzt), `Game/ShopScreen.cs`, `GameSession.RewardForWin`, `BattleScreen.ResultExtra`. Zahlen sind Platzhalter fürs Balancing.

**CP-23: Ausrüstungs-Sets** 💡
Nur Sets ab Legendär geben einen Set-Bonus, z. B. 2 oder 3 Teile desselben Sets.
- **Gebaut 19.12.2026** (Branch `cp-23-sets`): Nur Gegenstände ab Legendär können zu einem Set gehören. Der Bonus gilt pro Figur (jede Figur wird einzeln ausgerüstet) und kommt zu den Rassen-Synergien dazu. **Drachenblut** (Runenaxt, Drachenschuppen, Höllenross): 2 Teile Schaden +8 %, 3 Teile zusätzlich Leben +8 %. **Sturmreiter** (Sturmbogen, Pegasus): 2 Teile Schaden +6 % und Tempo +8 %. **Heldenzeit** (mythisch: Heldenspeer, Sternenpanzer, Greif): 2 Teile Schaden +10 %, 3 Teile zusätzlich Leben +10 % und Schutz +6 %. Anzeige: „Set X“ beim Gegenstand, „Set X 2/3: …“ im Werte-Fenster der Figur, Rückmeldung beim Anlegen („Set Drachenblut 2/3 aktiv …“ bzw. „Bonus weg“). Technik: `Core/Combat/ItemSets.cs`, `Data/ItemSetDefinition.cs` (Assets `Data/Rules/Set_*.asset`), `ItemDefinition.itemSet`, `CombatProfile.Sets`. Zahlen sind Platzhalter fürs Balancing.

**CP-24: Turm-Modus** 💡
Endlose Stockwerke, die immer schwerer werden. Für erreichte Höhen gibt es Belohnungen (Kisten mit Gegenständen).

**CP-25: Elemente, Resistenzen, Zauberstab** 💡
- Elementschaden (z. B. Feuer, Eis, Heilig) und Resistenzen wirken im Kampf, Zauberstab für Magier (INT). Weitere Rassen (Zwerge, Kobolde …) mit eigenen Elementen.

**Teil C: Grafik und Gefühl (ganz am Ende, Rasit 18.12.2026)**

**CP-26: Echte Sprites im Eclipse-Court-Stil** 💡 (vorher kauft Rasit Aseprite, 19,99 $)
**CP-27: Animationen** 💡
**CP-28: Soundeffekte** 💡 (nur kommerziell nutzbare Sounds, z. B. CC0)
**CP-29: Meilenstein v0.2** 💡 (Review, Git-Tag `v0.2-ausruestung`)

### Phase 3 und später (werden vor Beginn in kleine Checkpoints zerlegt)
| Phase | Inhalt |
|---|---|
| 2 | Siehe oben: CP-10 bis CP-29 |
| 3 | Übrige Rassen und Varianten (Nordmensch, Wüstenmensch …), soweit nicht in CP-15/CP-25 |
| 4 | Größensystem: Reiter, Belagerungswaffen, Monster |
| 5 | Story-Modus und Kapitel |
| 6 | Inventar, Packs/Truhen, Converter |
| 7 | Balancing, Feinschliff, Play-Store-Vorbereitung |
| 8 | Mehr Inhalte per Update, Multiplayer |

## 7b. UX-Grundsätze ✅ 17.12.2026 (gilt ab CP-06 für jedes UI)

- Das Spiel darf komplex sein, muss aber **durchschaubar** wirken. Nie unübersichtlich.
- Klares, aufgeräumtes Interface: wenige Knöpfe, große Felder, gut lesbare Texte.
- Klare Rückmeldung: grün = passt, rot = geht nicht, mit kurzem Grund.
- Wichtige Zahlen immer sichtbar (z. B. Führung: verbraucht / Limit).
- Spätere Glücks-Mechaniken (Packs, Truhen, Converter) transparent: Drop-Wahrscheinlichkeiten sichtbar, Garantie-System (Pity), Converter-Kurse vorher sichtbar. Auch wegen Lootbox-Regeln in manchen Ländern.

## 8. Entscheidungen vom 16.12.2026 ✅

- Claude darf Git, Git LFS, Unity und alles Nötige installieren.
- Privates GitHub-Repo „war-of-champions“ wird angelegt.
- Querformat.
- Alle 4 Blöcke frei bestückbar (z. B. Nahkämpfer hinten als Taktik).
- Rollen kommen aus der Ausrüstung, nicht aus Varianten. Belagerungswaffen werden von Einheiten bedient.

## 8b. Grafik-Stil und Referenzen ✅

- Zielbilder (Endprodukt-Look): `References/War-of-Champions-Eclipse-Court/EclipseCourt/` (Figuren, Burgbrücke, Armee, Aufstellung, Schlacht). Rasit hat sie freigegeben, sie sind die Stil-Vorlage.
- Stil „Eclipse Court“: Lila, Periwinkle und Gold, kleine Akzente in Türkis und Rot, dicke dunkle Umrisse, grobe 16-Bit-Pixel, eine klare Silhouette pro Figur.
- Die Bilder sind Konzeptbilder, keine fertigen Spielgrafiken (kein echtes Pixelraster, keine Ebenen, keine Animationen). Alle Sprites werden neu gezeichnet, ca. 24–32 Pixel pro Standardfigur.
- Hintergründe breiter als 16:9 anlegen (Handys sind meist 20:9).
- Rechte: KI-Bilder nur als Referenz. Von Hand neu gezeichnete Sprites gehören klar Rasit. Steam verlangt später einen Hinweis auf KI-Inhalte.
- Werkzeuge nur laden oder kaufen, wenn der Checkpoint sie braucht.
- Die Referenzbilder hat Rasit mit seinem eigenen ChatGPT-Abo erstellt. Sie dienen nur als Stimmungsbilder. ✅ 17.12.2026
- **Zwei Detailstufen pro Figur** ✅ 17.12.2026:
  - **Portrait/Detail:** größere, detailreichere Pixel-Art für den Startbildschirm, das Inventar und die Einheiten-Detailansicht.
  - **Feld-Sprite:** kleiner und gröber für das Schlachtfeld, aber klar erkennbar (eindeutige Silhouette, kein „Pixel-Slop“).
  - Im Datenmodell hat jede Variante dafür zwei Bild-Felder (Portrait und Feld-Sprite).

## 8c. Entscheidungen vom 17.12.2026 ✅

- **Variante = Herkunft/Volk** (z. B. Standardmensch, Nordmensch, Wüstenmensch) mit logischen Vorteilen, z. B. Eis-Resistenz beim Nordmenschen.
- Jede Variante hat eine **Grund-Seltenheit**: Standardmensch = Gewöhnlich, Nordmensch oder Wüstenmensch eher Ungewöhnlich bzw. Selten. Es gibt sie ab dieser Stufe aufwärts, nie darunter.
- Pro Rasse ungefähr gleich viele Varianten (Richtwert, kein Zwang im Code). Claude entwirft die Varianten frei und sinnvoll, Balancing kommt später.
- Formation: Zwischen den 4 Blöcken liegt je 1 Reihe Ödland (nicht platzierbar), in der Mitte ca. 4 Reihen Lücke.
- Block-Nummern: Block 1 ist vorne am Gegner. Reiter und Belagerungswaffen siehe CP-05.
- **Führung** als Aufstellungs-Währung (Rasits Idee), siehe F11 und CP-05b. Geld/Gems kommen später.
- Tote Einheiten verschwinden nach kurzer Todesanimation, Lebensbalken über den Köpfen (siehe F12).

## 9. Offene Fragen ❓

1. ~~**Trennreihen:** Bleibt zwischen den Blöcken je 1 Reihe Ödland?~~ ✅ Beantwortet 17.12.2026: Ja, je 1 Reihe (1×6), nicht platzierbar.
2. ~~**Ödland in der Mitte:** Wie viele Reihen breit im MVP?~~ ✅ Beantwortet 17.12.2026: ca. 4 Reihen.
3. ~~**Varianten:** Was ist eine Variante bei Menschen?~~ ✅ Beantwortet 17.12.2026: Herkunft/Volk mit Grund-Seltenheit, siehe 8c.
4. **Bezahlung (später):** Packs nur mit Spielwährung oder auch mit echtem Geld? Echtgeld-Lootboxen haben in manchen Ländern Regeln.
5. ~~**Grafik:** Wer macht die Pixel-Art?~~ ✅ Beantwortet 16.12.2026: Claude zeichnet die Sprites (Platzhalter im MVP, echte ab Phase 2), Vorlage sind Rasits Eclipse-Court-Bilder. KI-Tools nur ergänzend.
6. ~~**Herkunft der Vorlage:** Woher stammt die „RPG-Figurenübersicht“?~~ ✅ Beantwortet 16.12.2026: Rasit hat ChatGPT die Figuren selbst beschrieben. Claude gestaltet die finalen Sprites eigenständig im Eclipse-Court-Stil.
