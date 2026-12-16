# War of Champions · Eclipse Court

Gestaltungsreferenz für das Android-Spiel im Querformat. Der bestehende Titelbildschirm darf detailreicher bleiben. Im Spiel zählen Formen, die auf dem Handy auch zwischen vielen anderen Figuren zu erkennen sind. Der gekrönte Ritter behält den roten Mantel, die schwebende Krone und das türkisfarbene Schildzeichen. „Hollow King“, Level, englische UI-Texte und Anordnung der Menüs sind Vorschläge. Für Umfang und Regeln gilt die aktuelle Projektplanung.

## Dateien

- 01-Figuren.png ist ein transparentes Blatt mit acht Einzelposen. Figuren.json liefert für jede Pose ein Rechteck mit etwas Rand, einmal ab links oben und einmal ab links unten. Angaben in Bildpixeln, Breite und Höhe jeweils als Anzahl. Keine gleichmäßige automatische Rasterteilung voraussetzen. JSON ist eine Koordinatenhilfe, kein Unity-Importer.
- 02-Burgbruecke.png ist die leere Bühne. Figuren, Effekte und Bedienelemente separat darüberlegen. Die freie Fläche zwischen den Mauern liegt ungefähr zwischen 27 und 88 Prozent der Bildhöhe von oben.
- 03-Armee.png zeigt Figurenauswahl und Ausrüstung. Die Silhouette im großen Vorschaubild soll auch auf dem Feld erkennbar bleiben.
- 04-Aufstellung.png zeigt einen Block mit drei Reihen und sechs Spalten. Die vier Reiter sind ein Vorschlag, um auf dem Handy zwischen den vier Blöcken zu wechseln.
- 05-Schlacht.png dient als Maßstab für die Lesbarkeit. Die gezeigten Reihen sind illustrativ. Für eine Umsetzung die rechte Armee zum Gegner ausrichten und beide Seiten auch an der Silhouette oder einem kleinen Teamzeichen unterscheiden. Bei voller Besetzung mit bis zu 72 Feldern pro Seite die Übersicht separat testen.
- Prompts.txt enthält die verwendeten Bildprompts. Die PNGs sind die maßgebliche visuelle Referenz.

## Für den ersten Test

Zuerst die menschliche Figur auf der Brücke in mehreren Reihen auf echter Handygröße prüfen. Eine gemeinsame Fußlinie wählen, die Krone mit in den Ausschnitt nehmen und den Schädel schwebend ausrichten. Die Farbflächen und Konturen beim Verkleinern prüfen. Für finale Sprites ein einheitliches Pixelraster testen, zum Beispiel 32 × 32 pro Standardfigur, mit zusätzlichen Reserven für große Einheiten. Die hoch aufgelösten Konzeptbilder besitzen kein verbindliches natives Pixelraster. Die Einzelposen enthalten keine Animationsphasen, die drei UI-Bilder keine getrennten Ebenen. Interaktive Elemente und das Spielfeld in Unity separat aufbauen. Die weiteren Völker illustrieren die spätere Spielvision.
