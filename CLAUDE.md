# CLAUDE.md – War of Champions

## Projekt
War of Champions ist ein Pixel-Art-Fantasy-Auto-Battler für Android (Google Play), später eventuell Steam.
Der Spieler sammelt Einheiten aus 8 Rassen, rüstet sie mit sichtbarer Ausrüstung aus und stellt sie in einer Grabenformation auf (4 Blöcke à 3×6 pro Seite, gespiegelt).
Der Kampf läuft automatisch in Echtzeit, das erste Ziel ist der Menschen-Prototyp (MVP).

## Rollen
- **Rasit = Management.** Er entscheidet. Er ist kein Programmierer: alles einfach und auf Deutsch erklären, keine Fachbegriffe ohne Erklärung.
- **Claude = Macher.** Setzt um, prüft, macht aktiv Vorschläge (mehrere Optionen mit Empfehlung). Große Design-Entscheidungen nie still treffen, sondern fragen.

## UX-Leitlinie (Rasit, 17.12.2026)
Komplex, aber durchschaubar: klares, aufgeräumtes Interface, wenige Knöpfe, große Felder, klare Rückmeldung (grün/rot). Glücks- und Converter-Mechaniken transparent (Wahrscheinlichkeiten, Pity, Kurse sichtbar). Details: PRD Abschnitt 7b.

## Quelle der Wahrheit
- `docs/PRD.md`: Bauplan mit Checkpoints und Abnahmekriterien.
- `docs/GDD-War-of-Champions.md`: Spieldesign im Detail. Bei Widerspruch gelten ✅-Entscheidungen.
- `docs/Tooling-Liste-CP-01.md`: geprüfte Werkzeuge und Pakete.
- `References/`: Gestaltungsreferenzen (Bilder).
- Entscheidungen von Rasit sofort in PRD/GDD nachtragen.

## Workflow pro Checkpoint
1. PRD lesen: Welcher Checkpoint ist dran, was sind die Abnahmekriterien?
2. Umsetzen auf eigenem Branch `cp-XX-name`.
3. Prüfen: Tests laufen lassen + Review (Code-Qualität UND Sicherheit).
4. Rasit nimmt ab (kurz testen oder Screenshot).
5. Commit + Push, Pull Request in `main`.
6. Nach Rasits Abnahme („passt“) den PR **selbst mergen**, ohne erneut zu fragen (Rasits Entscheidung vom 17.12.2026). Dann `main` lokal aktualisieren und den Zweig aufräumen.
7. Checkpoint im PRD abhaken (✅ mit Datum).
- Ein Checkpoint = ein Branch, wenige kleine Commits. `main` bleibt immer lauffähig.
- Commit-Nachrichten auf Deutsch mit Präfix, z. B. `CP-03: Datenmodell angelegt`.
- Alle 2 bis 3 Checkpoints den Stand für eine Übergabe dokumentieren (`docs/HANDOFF-SUMMARY.md`).

## Technik-Regeln
- Unity 6.7 LTS (6000.7.0f1), C#, URP 2D, Pixel Perfect Camera, Input System, Unity Test Framework.
- PrimeTween statt DOTween (keine Speicher-Allokationen).
- Kampfsimulation: reines, deterministisches C# **ohne** `UnityEngine`, mit Tests. Grafik spielt nur ab, was die Simulation berechnet (ca. 10 Ticks/s).
- Spieldaten (Rassen, Varianten, Items, Werte) als ScriptableObjects, nicht im Code.
- Querformat, Android zuerst, Multiplayer-tauglich planen.
- Unity-Projekt liegt direkt im Hauptordner (`Assets/`, `Packages/`, `ProjectSettings/`).

## Lizenzen
Das Spiel wird verkauft. Jedes Tool, Paket und Asset muss kommerziell nutzbar sein. Lizenz **vor** der Aufnahme prüfen und in der Tooling-Liste vermerken (erlaubt: z. B. MIT, CC0, CC-BY mit Nennung, gekaufte Asset-Store-Lizenzen).

## Sicherheit
- Keine Geheimnisse im Repo: keine Passwörter, API-Schlüssel, Tokens, Keystores (`*.keystore`, `*.jks`).
- Nur vertrauenswürdige Pakete (Unity Package Manager, Asset Store, bekannte Quellen).
- Minimale Android-Berechtigungen.
- Spielstände robust lesen: eine kaputte Datei darf das Spiel nicht abstürzen lassen.
- Bilder, Audio, Schriften laufen über Git LFS (siehe `.gitattributes`).
