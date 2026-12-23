<p align="center"><img src="Assets/logo.png" width="120" alt="NeuroSim-Logo"></p>

# NeuroSim

**EEG, Neurographie und evozierte Potentiale am Simulator verstehen.**

NeuroSim ist eine interaktive Schulungsanwendung (VB.NET, WinForms, .NET 10) für Medizinische Technologinnen und Technologen für Funktionsdiagnostik (MTF) und weiteres Fachpersonal in der Neurophysiologie.
Im Bereich **Neurographie** reizt man sechs Standardnerven (Medianus, Ulnaris, Radialis, Peronaeus, Tibialis, Suralis), misst F-Wellen, setzt Latenzmarker und vergleicht die Messwerte mit Grenzwerten.
Der Bereich **Evozierte Potentiale** beginnt mit einer Einleitung und führt dann durch VEP, AEP, SEP der Arme, SEP der Beine (je 1 bis 4 Kanäle) und MEP: richtig reizen, ableiten, mitteln, ausmessen und den Ort einer Störung finden.
Im Bereich **EEG** zeigt sie an simulierten Kurven, wie die Aufnahmekette arbeitet und wie sich diese Einstellungen auswirken:
- **Verstärker (Headbox)**: Differenzverstärker, Gleichtaktunterdrückung, die beiden Eingänge eines Kanals einzeln sichtbar
- **Verschaltungen (Montagen)**: Längsreihe, Querreihe, Ohrreferenz, Vertexreferenz (Cz), Durchschnittsreferenz (AV), Quellenableitung
- **LowCut (FU, mit Zeitkonstante)**
- **HiCut (FO)**
- **Amplitude (Empfindlichkeit)**
- **50-Hz-Filter**
- **Impedanzen der Elektroden** (Netzbrumm, unruhige Grundlinie, Elektroden-Pops, Gelbrücke)
- **EKG-Filter**

Das didaktische Konzept und die Quellen stehen in [KONZEPT.md](KONZEPT.md).

**Projektseite:** [soetbaer.github.io/EEGSimulator](https://soetbaer.github.io/EEGSimulator/)

![NeuroSim](docs/willkommen.png)

## Installation

Die fertige `NeuroSim.exe` gibt es unter [Releases](https://github.com/soetbaer/EEGSimulator/releases). Sie läuft ohne Installation und ohne .NET auf Windows 10 und 11 (64 Bit).

Weil die EXE nicht signiert ist, zeigt Windows beim ersten Start eventuell den Hinweis „Der Computer wurde durch Windows geschützt“. Über **Weitere Informationen → Trotzdem ausführen** lässt sie sich starten.

Laden Sie NeuroSim nur von der [Release-Seite](https://github.com/soetbaer/EEGSimulator/releases) oder der Projektseite. Wer die Datei prüfen möchte, vergleicht in PowerShell die Ausgabe von `Get-FileHash NeuroSim.exe` mit dem Wert in `NeuroSim.exe.sha256` beim Release. Bei Versionen nach 1.0.4 bestätigt außerdem `gh attestation verify NeuroSim.exe --repo soetbaer/EEGSimulator` (GitHub CLI) die Herkunft.

## Bedienung

- Beim Start zeigt NeuroSim eine **Startseite** mit drei Karten nebeneinander (EEG, Neurographie, Evozierte Potentiale). Darunter stehen immer sichtbar die Schalter für die Update-Suche und die Startseite. Dort wählt man zwischen den Lektionen und „Freier Simulator“. Über **Startseite** in der Kopfzeile kommt man jederzeit zurück; mit „Weiter mit Lektion …“ geht es an derselben Stelle weiter, auch nach einem Neustart. Ist der Schalter „Startseite beim Start anzeigen“ aus, öffnet NeuroSim künftig direkt die zuletzt angesehene Lektion. Wieder einschalten lässt sich die Startseite im Info-Dialog (`F1`) im Reiter **Einstellungen**.
- **Erklärung** (`Strg+L`) und **Regler** (`Strg+R`) in der Kopfzeile blenden die linke und die rechte Leiste ein oder aus. In schmalen Fenstern ist immer nur eine der beiden Leisten zu sehen, damit genug Platz für die Kurven bleibt.
- **Lektionen** (im Bereich EEG 36 Lektionen in sechs Kapiteln: Grundlagen, Verstärker und Impedanz, Verschaltungen, Filter, Provokation: Augen, HV und FS, Darstellung und Praxis): links lesen, rechts ausprobieren. Mit „Weiter“ geht es zur nächsten Lektion. „Lektion zurücksetzen“ stellt den Ausgangszustand wieder her. Ein Klick auf den Kapitelnamen über dem Text öffnet die **Übersicht** aller Kapitel und Lektionen.
- **Simulator** (Umschalter oben links): Verschaltung, alle Regler und Signal-Bausteine sind frei wählbar.
- Ein Klick auf einen **Kanalnamen** wählt den Kanal für die Frequenz-Ansicht und markiert seine Eingänge im Kopfschema der Verschaltung.
- Die rechte Leiste hat drei Reiter: **Ableitung** (Wo leite ich ab? Verschaltung und Impedanzen), **Gerät** (Wie stelle ich das Gerät ein? Filter, Amplitude, Anzeige) und **Signal** (Was steckt im Signal?). Die Lektionen öffnen jeweils den passenden Reiter.
- Im Reiter **Signal** spielt die Auswahl **Provokation** Augen öffnen und schließen (Berger-Effekt), Hyperventilation (leichte oder deutliche Verlangsamung, Absence) oder Fotostimulation (Photic Driving, fotoparoxysmale oder fotomyogene Reaktion) in die Aufnahme ein. Oben im EEG stehen dann Beschriftungen wie »Augen auf« oder »HV Beginn«; Blitzserien sind gelb hinterlegt, mit einem Strich je Blitz und der Frequenz. HV und FS sind stark verkürzt (in Wirklichkeit mehrere Minuten).
- Weitere Artefakte im Reiter **Signal**: seitliche Augenbewegungen, Kauen, Pulsartefakt (T4) und Kabelbewegung.
- Die **Amplitude** gilt nur für die EEG-Kanäle. Das EKG hat eine eigene Größe, einstellbar mit `−` und `+` im Reiter **Gerät**. Schneller geht es direkt an der EKG-Kurve: Klick zeichnet sie größer, Rechtsklick kleiner.
- Im Reiter **Ableitung** unter „Verschaltung“ wählt man die Verschaltung. Das Kopfschema zeigt die 21 Elektroden des 10/20-Systems, die Ketten der Verschaltung und für den gewählten Kanal Eingang 1 (blau) und Eingang 2 bzw. Bezug (orange).
- Im **Kopfschema** (Reiter **Ableitung** unter „Impedanzen“) ändert ein Klick auf eine Elektrode deren Impedanz (Rechtsklick: zurück). Per Tastatur: Pfeiltasten wählen die Elektrode, `+` und `−` ändern den Wert.
- **Abspielen** startet die Schreiblinie: Die Seite bleibt stehen, die Linie läuft von links nach rechts und schreibt die nächste Seite über die alte, wie am EEG-Gerät. Tastatur:
  - `P` startet und stoppt die Wiedergabe.
  - `+` / `−` machen die Kurven größer bzw. kleiner (Amplitude).
  - `←` / `→` blättern um 10 s zurück bzw. vor. Die Seiten liegen auf vollen 10 s; die letzte Seite (60–66 s) ist nur teilweise gefüllt.
  - `↑` / `↓` wählen den Kanal, wenn die Kurven den Fokus haben (Klick oder `Tab`).
  - `Bild ↑` / `Bild ↓` blättern im Erklärungstext, wenn er den Fokus hat.

### Neurographie

- 28 **Lektionen** in sieben Kapiteln: Grundlagen, Reizen und Ableiten, Messen, Nerven am Arm, Nerven am Bein, F-Welle, Befunde erkennen. Im **Simulator** sind Nerv, Technik und Befund frei wählbar.
- Das **Schema** zeigt Arm oder Bein mit dem Verlauf des Nervs und dem abgeleiteten Muskel, dazu Reizorte (1, 2, 3), aktive Ableitelektrode (A, −), Referenz (R, +), Erde (E) und den Reizblock mit Kathode und Anode. Ein Klick auf einen Punkt beschreibt den genauen Ort.
- Die **Latenzmarker** in den Kurven lassen sich mit der Maus ziehen oder mit `←` / `→` verschieben. Die Messwerte darunter rechnen sofort mit.
- Rechte Leiste: **Ableitung** (Nerv, motorisch, sensibel oder F-Welle, Temperatur, Elektroden, Strecken), **Gerät** (Reizort, Reizstärke, Reizdauer, Mitteln, Verstärkung) und **Signal** (Befund).
- **F-Welle** (N. medianus, ulnaris, peronaeus und tibialis): 10 oder 20 Einzelreize untereinander, links die M-Antwort, rechts zehnfach vergrößert die F-Wellen. Drei Marker messen M-Antwort, kürzeste und längste F-Latenz; `↑` / `↓` wechselt den Marker.
- **Grenzwerte:** Wo eine Leitlinie der DGKN oder mit ihrer Beteiligung Zahlen nennt, gelten diese, sonst Beispielwerte aus den Lehrbüchern. Die Herkunft steht an jedem Wert.

### Evozierte Potentiale

- Sechs Abschnitte in der Leiste unter der Kopfzeile: **Einleitung** (was evozierte Potentiale sind, welche Arten es gibt, worauf zu achten ist), **VEP**, **AEP**, **SEP Arme**, **SEP Beine** und **MEP**. Jeder Abschnitt hat eigene Kapitel und einen eigenen Simulator.
- **AEP:** 26 Lektionen vom Klick bis zum Befund. Das Bild zeigt Kopfhörer, Elektroden und die Hörbahn mit den Orten der Wellen I, III und V. Hörschwelle, Lautstärke (dB HL oder dB SPL), Rauschen auf dem Gegenohr, Sog und Druck sowie Reizseite und Gegenseite lassen sich ausprobieren. Positiv zeigt nach oben.
- **SEP:** N. medianus und N. tibialis mit 1, 2, 3 oder 4 Kanälen. Zu jeder Kanalzahl gibt es ein Kapitel mit Warum, Wann, Wo und Wie. Das Bild zeigt den Weg des Signals und den Ort jeder Elektrode, die Kurven darunter tragen dieselbe Farbe.
- **MEP:** Handmuskel und Schienbeinmuskel, Spulenlage, Reizstärke und Anspannung; die Zeiten von Gehirn und Wurzel ergeben die zentralmotorische Leitungszeit.
- **VEP** (Schachbrett-Musterumkehr): 20 Lektionen von der Ableitung über Raum, Monitor und Mitarbeit bis zu eigenen Normwerten und Befunden.
- Das **Bild** im VEP zeigt die Person vor dem Monitor mit Oz (A, −), Fz (R, +) und Erde (Cz), daneben ihre Augen und das, was sie sieht. Raumlicht, Abstand, Augenklappe, Brille, Pupillen und Blick ändern sich mit den Einstellungen.
- Die **Kurven** beider Augen stehen untereinander, negativ nach oben, je zwei Durchgänge übereinander. Die Marker N75 und P100 lassen sich ziehen oder mit den Pfeiltasten verschieben.
- **Eigene Normwerte:** Im Reiter **Signal** misst man 10, 20 oder 40 gesunde Personen unter den eingestellten Bedingungen. Die Grenze ist der Mittelwert plus 2,5 Standardabweichungen. Ändern sich die Bedingungen, meldet das Programm, dass die Normwerte nicht mehr gelten.

## Info, Lizenz und Updates

- Die Schaltfläche **Info** (oder `F1`) zeigt Entwickler, Quellen, Haftungsausschluss und Lizenz.
- **Updates:** Ob NeuroSim beim Start nach neuen Versionen sucht, stellt man auf der Startseite ein (Standard: aus). Ohne Zustimmung wird nichts abgefragt. Mit Zustimmung fragt NeuroSim höchstens einmal am Tag die neueste Versionsnummer bei GitHub ab. Gibt es eine neue Version, lädt es zusätzlich deren Versionshinweise und Prüfsumme von GitHub und bietet sie zum Installieren an. Die Auswahl lässt sich im Info-Dialog ändern; dort gibt es auch „Jetzt nach Updates suchen“. Übertragen werden keine Nutzungsdaten; GitHub sieht technisch bedingt die IP-Adresse.
- **Einstellungen:** NeuroSim merkt sich die Schalter und die zuletzt geöffnete Lektion je Bereich in `%AppData%\NeuroSim\NeuroSim.config` (XML), getrennt für jeden Windows-Benutzer. Die Datei bleibt auf dem Rechner. Wer sie löscht, beginnt wieder mit den Standardwerten und Lektion 1.
- Beim Aktualisieren lädt NeuroSim die `NeuroSim.exe` aus dem Release, prüft sie (Größe, Dateityp und die SHA-256-Prüfsumme aus `NeuroSim.exe.sha256`) und ersetzt sich selbst. Unmittelbar vor dem Start vergleicht es die eingesetzte Datei noch einmal mit der Prüfsumme. Fehlt die Prüfsumme oder stimmt sie nicht, wird nichts installiert. Liegt die EXE in einem schreibgeschützten Ordner, verweist der Dialog auf die Release-Seite.
- **Für Administratoren:** Die Update-Funktion (Suche und Selbst-Update) lässt sich ganz abschalten, entweder durch eine leere Datei `NeuroSim.noupdate` im Ordner der EXE oder durch den Registry-Wert `DisableUpdate` = `1` unter `HKEY_LOCAL_MACHINE\Software\Policies\NeuroSim`. Der Info-Dialog zeigt dann „vom Administrator abgeschaltet“.

## Bauen und Starten

Voraussetzung ist Visual Studio 2026 (Workload „.NET-Desktopentwicklung“) oder das .NET 10 SDK unter Windows.

```
dotnet run
```

Oder in Visual Studio `NeuroSim.vbproj` öffnen und F5 drücken.

Eine einzelne EXE ohne .NET-Installation auf dem Schulungsrechner erzeugen:

```
dotnet publish NeuroSim.vbproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none
```

Die EXE liegt danach in `bin\Release\net10.0-windows\win-x64\publish\`.

## Tests und CI

Im Ordner `Tests/` liegt ein Testprojekt (xUnit). Es prüft die Zahlen, auf die sich die Lektionstexte stützen (Filter, Simulation, Voreinstellungen der Lektionen), und die Update-Funktion:

```
dotnet test Tests/NeuroSim.Tests.vbproj
```

Bei jedem Push baut GitHub Actions (`.github/workflows/ci.yml`) die Anwendung unter Windows, führt die Tests aus und stellt die fertige `NeuroSim.exe` 14 Tage lang als Artefakt `NeuroSim-exe` bereit.

## Projektstruktur

| Ordner | Inhalt |
|---|---|
| `Dsp/` | Filter (Hochpass/Tiefpass/Notch), FFT, EKG-Template-Subtraktion |
| `Simulation/` | Generator des simulierten EEG an den 21 Elektroden (`EegSimulator.vb`), Elektroden und ihre Lage (`Head.vb`), Verschaltungen (`Montage.vb`); Nerven mit Orten und Grenzwerten (`Nerves.vb`), Reizantworten (`NerveSimulator.vb`); evozierte Potentiale (`VepSimulator.vb`, `SepSimulator.vb`, `MepSimulator.vb`, `EvokedIntroSimulator.vb`, Rechenhelfer `EvokedMath.vb`) |
| `Training/` | Einstellungen, Lektionstexte (`LessonCatalog.vb`), Live-Erklärungen (`Explainer.vb`); Neurographie: `NerveLessons.vb`, Messwerte und Erklärungen `NerveReport.vb`; evozierte Potentiale: je Abschnitt `…Lessons.vb` und `…Report.vb` (`EvokedIntro`, `Vep`, `Sep`, `Mep`) |
| `Services/` | Update-Funktion, gespeicherte Einstellungen (`AppSettings.vb`), Programminformationen, Texte für Quellen und Haftungsausschluss |
| `Assets/` | Logo (`logo.svg`) und Programm-Icon |
| `docs/` | Projektseite für GitHub Pages (`index.html`) und die Screenshots |
| `Tests/` | Automatische Tests (xUnit) |
| `UI/` | Hauptfenster (`MainForm.vb`) und Startseite, Grundlage aller Bereiche (`AreaPage.vb`), Bereiche EEG (`EegArea.vb`), Neurographie (`NerveArea.vb`, `NerveSchemaView.vb`, Zeichnungen in `NerveDrawing.vb`, `NerveCurveView.vb`, `FWaveView.vb`) und Evozierte Potentiale (`EvokedArea.vb` mit den Abschnitten `EvokedIntroPage.vb`, `VepPage.vb`, `SepPage.vb`, `MepPage.vb`, gemeinsamer Aufbau `EvokedPage.vb`, Kurven `EvokedTraceView.vb`, Bilder `…SceneView.vb` und `EvokedArt.vb`), Messwerttabelle (`ValuesView.vb`), gemeinsame Zeichenhelfer (`SchemaArt.vb`), linke und rechte Leiste (`LessonPane.vb`, `ControlPane.vb`), EEG-Ansicht, Frequenz-Ansicht, Kopfschemata für Verschaltung und Impedanzen, Schalter, Info-Karte, Farben (`Theme.vb`) |

## Anpassen

- **Texte der Lektionen**: `Training/LessonCatalog.vb`. Jede Lektion hat Texte und eine Ausgangseinstellung (`Preset`).
- **Auswahllisten** (Zeitkonstanten, HiCut-Werte, µV/mm): `Training/SimSettings.vb` → `FilterText`
- **Verschaltungen** (Kanalfolgen, weitere Programme): `Simulation/Montage.vb` → `Montages.All`
- **Laborstandards** (z. B. andere Standardwerte): Preset der letzten Lektion („Alles zusammen“) bzw. `SimSettings`-Vorgaben
- **Neurographie** (Reiz- und Ableitorte, Strecken, Grenzwerte): `Simulation/Nerves.vb` → `NerveCatalog`; Lektionen: `Training/NerveLessons.vb`
- **Evozierte Potentiale**: Grenzwerte in `Training/VepReport.vb`, `SepReport.vb` und `MepReport.vb`, Lektionen in den Dateien `…Lessons.vb` daneben
- **Farben/Schriften**: `UI/Theme.vb`

## Ein Release veröffentlichen

1. In `NeuroSim.vbproj` die `<Version>` erhöhen.
2. In `RELEASE_NOTES.md` beschreiben, was sich geändert hat. Die Datei wird zum Text des Releases.
3. Beides auf `main` bringen.
4. Auf GitHub unter **Actions → Release veröffentlichen → Run workflow** (Branch `main`) starten. Der Lauf baut und testet die Anwendung und legt das Release mit dem Tag `X.Y.Z` sowie `NeuroSim.exe` und `NeuroSim.exe.sha256` an. Gibt es die Version schon, bricht er ab, außer `replace` ist angehakt.

Die Update-Funktion liest die Tag-Nummer des neuesten Releases, vergleicht sie mit der Programmversion und lädt `NeuroSim.exe` aus diesem Release. Die Datei `NeuroSim.exe.sha256` ist Pflicht: Ohne sie oder bei abweichender Prüfsumme installiert die Update-Funktion nichts. Der Lauf legt sie selbst an.

Zusätzlich hinterlegt der Lauf für die EXE einen Herkunftsnachweis (Attestation) bei GitHub. Er belegt, dass die Datei in diesem Repository gebaut wurde.

## NeuroSim unterstützen

NeuroSim ist kostenlos und bleibt es auch. Ich entwickle es in meiner Freizeit. Wenn dir NeuroSim in der Ausbildung oder im Arbeitsalltag hilft und du die Weiterentwicklung unterstützen möchtest, freue ich mich über einen Kaffee auf Ko-fi. Das ist natürlich völlig freiwillig.

<a href="https://ko-fi.com/soetbaer"><img src="https://ko-fi.com/img/githubbutton_sm.svg" alt="NeuroSim auf Ko-fi unterstützen"></a>

Genauso helfen Rückmeldungen, Fehlerberichte und Ideen unter [Issues](https://github.com/soetbaer/EEGSimulator/issues).

## Lizenz

Copyright © 2026 F. Soetbeer

NeuroSim ist freie Software unter der [GNU General Public License, Version 3 oder später](LICENSE). Sie ist kostenlos; jeder darf sie nutzen, weitergeben und verändern. Wer eine veränderte Fassung weitergibt, muss sie unter derselben Lizenz und mit Quellcode weitergeben.

## Haftungsausschluss

NeuroSim dient ausschließlich der Aus-, Fort- und Weiterbildung. Die Kurven sind simuliert. NeuroSim ist kein Medizinprodukt und nicht für Diagnose, Befundung, Therapie oder Überwachung bestimmt. Die Inhalte wurden nach bestem Wissen und Gewissen zusammengestellt, jedoch ohne Gewähr für Richtigkeit, Vollständigkeit und Aktualität. Die Software wird ohne jede Gewährleistung bereitgestellt; die Haftung ist ausgeschlossen, soweit gesetzlich zulässig. Der vollständige Text steht im Info-Dialog der Anwendung.

## Hinweise

- Die Signale sind simuliert und didaktisch vereinfacht. Sie ersetzen keine Geräte-Einweisung.
- Wie groß „1 mm“ am Bildschirm ist, hängt von der Windows-Skalierung ab.
