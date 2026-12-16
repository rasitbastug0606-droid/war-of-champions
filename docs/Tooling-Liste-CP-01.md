# Tooling-Liste für War of Champions (Stand 16.12.2026)

Geprüft auf kommerzielle Nutzung (Verkauf im Play Store, später Steam). Keine Rechtsberatung; Lizenztexte vor Release nochmal gegenlesen.

## A. Auf dem PC installiert (eigenständige Programme)

| Tool | Zweck | Lizenz / kommerziell | Kosten |
|---|---|---|---|
| Unity 6.7 LTS (6000.7.0f1) + Android | Engine | Unity Personal: kostenlos bis 200.000 $ Umsatz/Jahr, danach Pro nötig | 0 € |
| Unity CLI (`unity`) | Editor steuern, bauen, testen, **offizieller MCP-Server** (`unity mcp`) | Teil von Unity, laut Unity-FAQ kostenlos, keine AI-Credits nötig | 0 € |
| Git + Git LFS, GitHub CLI | Versionierung | GPLv2 / MIT, Werkzeuge, kein Einfluss aufs Spiel | 0 € |
| Visual Studio Community 2026 + Workload „Spieleentwicklung mit Unity“ | C#-IDE, Debugger | Einzelentwickler dürfen damit kommerzielle Apps bauen (auch Teams bis 5 Entwickler, nicht „Enterprise“) | 0 € |
| Pixelorama | Pixel-Art + Animation (Gratis-Alternative zu Aseprite) | MIT, kommerziell frei | 0 € |
| Audacity 4 | Sounds schneiden | GPLv3, Programm kommerziell nutzbar; eigene Exporte gehören dir | 0 € |
| ChipTone (Browser, keine Installation): https://sfbgames.itch.io/chiptone | Retro-Soundeffekte | erzeugte Sounds laut Entwickler CC0, kommerziell frei | 0 € |

## B. Kaufempfehlung (Rasit kauft selbst)

| Tool | Warum | Preis | Link |
|---|---|---|---|
| **Aseprite** | Industriestandard für Pixel-Art-Animation, Spritesheet-Export direkt für Unity, große Tutorial-Basis. Eigene Grafiken dürfen kommerziell genutzt werden. | ca. 19,99 $ / ~20 € einmalig | https://store.steampowered.com/app/431730/Aseprite/ |
| Google Play Developer-Konto | Pflicht zum Veröffentlichen | 25 $ einmalig | https://play.google.com/console/signup |
| *Optional:* JetBrains Rider | Bessere Unity-IDE als VS. **Achtung:** die Gratis-Version ist nur für nicht-kommerzielle Nutzung, für unser Spiel bräuchte es die bezahlte. Nicht nötig, da Claude den Code schreibt. | 149 $ im 1. Jahr, dann 119 $ / 89 $ | https://www.jetbrains.com/rider/buy/ |

## C. In CP-01 einrichten (brauchen ein Unity-Projekt)

| Paket | Zweck | Lizenz / kommerziell | Installation |
|---|---|---|---|
| Universal Render Pipeline (2D-Template) inkl. **Pixel Perfect Camera** | scharfe Pixel-Art | Unity Companion License, frei in Unity-Projekten | Projekt aus 2D-URP-Template anlegen |
| Input System (`com.unity.inputsystem`) | Touch-/Maus-Eingabe | Unity Companion License | Package Manager |
| Test Framework (`com.unity.test-framework`) | EditMode/PlayMode-Tests, `unity test` | Unity Companion License | meist schon im Template |
| 2D Sprite / 2D Animation / Sprite Atlas | Sprites, Animationen | Unity Companion License | im 2D-Template enthalten |
| **Unity Pipeline Package** | Brücke für `unity mcp`, `unity recompile`, `unity command` | Unity, kostenlos | `unity pipeline install --project-path <Projekt>` |
| **Unity MCP (offiziell)** | Claude steuert den Editor | kostenlos, keine Credits | `unity mcp configure claude-code` bzw. `unity setup claude` (installiert das offizielle Unity-Plugin aus dem Anthropic-Marketplace; braucht Rasits OK, siehe unten) |
| **PrimeTween** statt DOTween | Animationen/Tweens (Treffer, UI) | eigene Lizenz: kommerziell erlaubt, nur Weiterverkauf der Bibliothek verboten | Asset Store (kostenlos) oder npm-Registry |

### Warum diese Wahl statt der ursprünglichen Vorschläge
- **Unity MCP:** Statt des Community-Projekts (CoplayDev, MIT) nehmen wir den **offiziellen MCP-Server in der Unity CLI**, die schon installiert ist. Kostenlos, von Unity gepflegt, passend zu Unity 6.7. CoplayDev bleibt Ausweichlösung (MIT, kommerziell frei).
- **DOTween → PrimeTween:** DOTween ist auch kommerziell frei, erzeugt aber bei jeder Animation Müll für den Garbage Collector, was auf Handys zu kleinen Rucklern führt. PrimeTween ist ohne Speicher-Allokation und hat eine ähnlich einfache API. Alternative mit MIT-Lizenz: LitMotion.
- **LibreSprite → Pixelorama:** LibreSprite ist ein Stand von Aseprite aus 2016 und wird kaum weiterentwickelt. Pixelorama ist aktiv, MIT-lizenziert und moderner. Für ernsthafte Animationen bleibt Aseprite die Empfehlung.
- **Visual Studio vs. Rider:** Rider ist komfortabler, kostet aber für ein kommerzielles Spiel Geld. VS Community ist für Einzelentwickler kommerziell erlaubt und reicht, weil Claude Fehler auch über `unity recompile` sieht.

### Grenzen, die man kennen sollte
- **Unity Personal**: Ab 200.000 $ Umsatz in 12 Monaten ist Unity Pro Pflicht.
- **Unity AI Assistant** (im Editor) kostet nach Testphase 10 $/Monat; brauchen wir nicht, Claude übernimmt das.
- **Assets von Dritten** (Grafik, Musik, Fonts) einzeln prüfen: nur CC0, CC-BY (mit Nennung) oder gekaufte Asset-Store-Lizenzen.
