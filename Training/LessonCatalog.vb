Option Strict On

Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    Public NotInheritable Class Lesson
        ''' <summary>Kapitel, zu dem die Lektion gehört (für die Überschrift).</summary>
        Public Property Chapter As String = ""
        Public Property Title As String
        Public Property Blocks As New List(Of InfoBlock)
        Public Property Preset As SimSettings
        ''' <summary>Reiter der rechten Leiste, den die Lektion braucht (TabLead, TabDevice, TabSignal).</summary>
        Public Property RightTab As Integer
        ''' <summary>Im Reiter »Ableitung« die Impedanzen statt der Verschaltung zeigen.</summary>
        Public Property ShowImpedances As Boolean

        ' Dieselben drei Reiter gibt es in jedem Lernbereich
        Public Const TabLead As Integer = 0
        Public Const TabDevice As Integer = 1
        Public Const TabSignal As Integer = 2
    End Class

    ''' <summary>
    ''' Die geführten Lektionen, in der Reihenfolge des Signalwegs:
    ''' Grundlagen, Verstärker und Impedanz, Verschaltungen, Filter, Provokation, Darstellung und Praxis.
    ''' Texte bewusst ohne Formeln und Fachchinesisch.
    ''' </summary>
    Public Module LessonCatalog

        Public Const ChapterBasics As String = "Grundlagen"
        Public Const ChapterAmplifier As String = "Verstärker und Impedanz"
        Public Const ChapterMontage As String = "Verschaltungen"
        Public Const ChapterFilter As String = "Filter"
        Public Const ChapterProvocation As String = "Provokation: Augen, HV und FS"
        Public Const ChapterPractice As String = "Darstellung und Praxis"

        Private Function Preset(tc As Double, hiCut As Double, notch As Boolean, ecg As Boolean, sens As Double,
                                montageId As String, channelLabel As String, showRaw As Boolean, showRemoved As Boolean,
                                ParamArray parts As SignalPart()) As SimSettings
            Dim s As New SimSettings With {
                .LowCutTc = tc, .HighCutHz = hiCut, .Notch = notch, .EcgFilter = ecg, .Sensitivity = sens,
                .ShowRaw = showRaw, .ShowRemoved = showRemoved,
                .Parts = New HashSet(Of SignalPart)(parts)}
            Return s.WithMontage(montageId, channelLabel)
        End Function

        Public Function Create() As List(Of Lesson)
            Dim L As New List(Of Lesson)

            L.Add(New Lesson With {
                .Chapter = ChapterBasics,
                .Title = "Willkommen: Was zeigt ein EEG?",
                .RightTab = Lesson.TabDevice,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Excerpt, "P3-O1", False, False, SignalPart.Alpha, SignalPart.Beta),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Das EEG misst winzige elektrische Spannungen der Hirnrinde – nur wenige millionstel Volt (Mikrovolt, µV)."),
                    InfoBlock.Para("Zum Vergleich: Eine AA-Batterie hat 1,5 Volt. Das ist rund 50.000-mal mehr als eine typische Alpha-Welle von etwa 30 µV. Deshalb sind EEG-Signale so empfindlich für Störungen."),
                    InfoBlock.Para("Jede Kurve ist ein Kanal: der Spannungsunterschied zwischen zwei Elektroden (z. B. P3-O1). Hier sehen Sie ein ruhiges Wach-EEG mit geschlossenen Augen. Über dem Hinterkopf (P3-O1, P4-O2) erkennt man den Alpha-Rhythmus mit etwa 10 Wellen pro Sekunde."),
                    InfoBlock.Bullet("Gezeigt wird ein Ausschnitt aus einer Längsreihe: die rechte Elektrodenkette oben, die linke darunter (Empfehlung der DGKN: rechts über links, vorne über hinten), dazu das EKG, das bei jeder Ableitung mitläuft. Eine vollständige Montage hat mindestens 18 Kanäle."),
                    InfoBlock.Bullet("Die kräftigen senkrechten Linien markieren je 1 Sekunde."),
                    InfoBlock.Bullet("Wie am echten Gerät gilt die EEG-Konvention »negativ nach oben«: Ist die erste Elektrode eines Kanals negativer als die zweite, schlägt die Kurve nach oben aus."),
                    InfoBlock.Bullet("Unten sehen Sie die Frequenz-Ansicht: Sie zeigt, wie viel von jeder Wellen-Geschwindigkeit im Signal steckt."),
                    InfoBlock.Tip("Frequenz = wie viele Wellen pro Sekunde. Die Einheit ist Hertz (Hz).  10 Hz = 10 Wellen pro Sekunde."),
                    InfoBlock.TryIt("Zählen Sie in P3-O1 die Wellen zwischen zwei Sekundenlinien. Klicken Sie dann links auf einen anderen Kanalnamen – die Frequenz-Ansicht zeigt jetzt diesen Kanal. Mit »Abspielen« läuft die Schreiblinie wie am Gerät von links nach rechts und schreibt das EEG neu.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterBasics,
                .Title = "Langsam und schnell: die Frequenzbänder",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Excerpt, "F3-C3", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Theta, SignalPart.Delta),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Ein EEG ist immer eine Mischung aus Wellen unterschiedlicher Geschwindigkeit. Man teilt sie in Bänder ein:"),
                    InfoBlock.Bullet("Delta (unter 4 Hz): sehr langsam – z. B. Tiefschlaf oder an einer krankhaften Stelle (Herd)."),
                    InfoBlock.Bullet("Theta (4 bis unter 8 Hz): z. B. bei Müdigkeit; bei Kindern je nach Alter normal."),
                    InfoBlock.Bullet("Alpha (8–13 Hz): entspannt wach mit geschlossenen Augen."),
                    InfoBlock.Bullet("Beta (über 13 Hz, je nach Quelle bis 30 oder 40 Hz; meist 15–25 Hz): schnelle, niedrige Wellen, frontozentral betont; verstärkt z. B. durch Medikamente (Benzodiazepine)."),
                    InfoBlock.Tip("Bildhaft gesprochen: Langsame Wellen sind wie lange Meereswellen, schnelle wie das kleine Gekräusel auf dem Wasser. Ein Filter ist ein Sieb, das bestimmte Wellen zurückhält."),
                    InfoBlock.TryIt("Schalten Sie rechts im Reiter »Signal« Delta, Theta, Alpha und Beta einzeln aus und wieder an. Beobachten Sie, wo in der Frequenz-Ansicht die farbigen Balken wachsen und schrumpfen.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterAmplifier,
                .Title = "Die Headbox: vom Kopf in den Computer",
                .RightTab = Lesson.TabLead,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Amplifier, "P3-O1", False, False, SignalPart.Alpha, SignalPart.Beta),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Die Headbox (Elektrodenanschlussbox) ist das Kästchen, in das die Elektrodenkabel gesteckt werden. Zusammen mit dem Verstärker und dem Analog-Digital-Wandler – je nach Gerät im selben Gehäuse oder getrennt davon – macht sie aus der winzigen Spannung am Kopf ein Signal, das der Computer anzeigen und speichern kann."),
                    InfoBlock.Para("Das Wichtigste zuerst: Eine Spannung kann man nie an **einem** Punkt messen, sondern immer nur **zwischen** zwei Punkten – so wie man eine Höhe immer von irgendwo aus misst. Jeder Verstärkerkanal hat deshalb zwei Eingänge und zeigt ihren Unterschied: Eingang 1 minus Eingang 2. Darum heißt er Differenzverstärker."),
                    InfoBlock.Para("Rechts ist ein einziger Kanal in seine Teile zerlegt: oben die Spannung an P3 (Eingang 1), darunter die an O1 (Eingang 2) – jeweils gegen die Erdelektrode gemessen und 20-fach verkleinert gezeichnet. Darunter steht, was der Verstärker daraus macht: P3 minus O1. Ein echtes Gerät zeigt die einzelnen Eingänge nicht an; hier dienen sie nur zur Erklärung."),
                    InfoBlock.Bullet("Beide Eingänge wandern gemeinsam langsam auf und ab. Das ist keine Hirnaktivität, sondern das Potential des ganzen Körpers – es ist an allen Elektroden gleich."),
                    InfoBlock.Bullet("Am Ausgang ist davon nichts zu sehen: Was an beiden Eingängen gleich ist, fällt beim Abziehen heraus. Übrig bleibt, was sich zwischen P3 und O1 unterscheidet – hier vor allem der Alpha-Rhythmus."),
                    InfoBlock.Tip("An der Headbox gibt es drei Arten von Anschlüssen: die Messelektroden (Fp1 bis O2 und die Ohren), die Referenz für die Aufzeichnung und die Erde (Neutralelektrode). Übliche Verstärker messen jeden Eingang zunächst gegen die Erde und bilden dann den Unterschied. Die Erde selbst erscheint deshalb in keinem Kanal."),
                    InfoBlock.Para("Digitale Geräte zeichnen alle Elektroden des 10/20-Systems gleichzeitig auf – ohne zusätzliche Filter. Jede Elektrode wird dabei gegen eine Referenzelektrode abgeleitet und digitalisiert. Damit sich später jede Verschaltung berechnen lässt, liegt diese Referenz außerhalb des 10/20-Systems, typischerweise bei CPz zwischen Cz und Pz. Welche Elektrode in der Anzeige mit welcher verglichen wird (die Verschaltung) und wie gefiltert wird, rechnet der Computer erst für die Darstellung aus. Deshalb lässt sich beides nachträglich ändern."),
                    InfoBlock.TryIt("Schalten Sie im Reiter »Signal« Alpha aus und wieder an. Am Ausgang (P3-O1) verschwindet und erscheint der Rhythmus – die beiden Eingänge wandern unverändert gemeinsam weiter.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterAmplifier,
                .Title = "Der Differenzverstärker: Störungen verschwinden",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Amplifier, "P3-O1", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Hum),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Der Körper wirkt wie eine Antenne: Stromleitungen, Lampen, Bildschirme und andere Geräte in der Umgebung erzeugen auf ihm eine Störspannung im Takt des Stromnetzes, also 50-mal pro Sekunde. Sie ist an den Eingängen riesig: Bei geerdetem Körper liegt sie im Millivolt-Bereich – in diesem Beispiel bei 1000 µV, rund 30-mal größer als eine Alpha-Welle."),
                    InfoBlock.Para("Sehen Sie sich die beiden Eingänge an: ein dickes 50-Hz-Band, vom EEG ist nichts zu erkennen. Trotzdem ist der Ausgang darunter sauber."),
                    InfoBlock.Para("Der Grund: Die Störung kommt an beiden Elektroden gleich groß und gleichzeitig an. Man nennt das Gleichtakt. Der Verstärker bildet den Unterschied – und Gleiches minus Gleiches ergibt null. Das EEG ist dagegen an P3 und O1 verschieden und bleibt übrig."),
                    InfoBlock.Tip("Wie bei einer Balkenwaage: Liegt auf beiden Seiten dasselbe Gewicht, bleibt sie im Gleichgewicht – egal wie schwer es ist. Sie zeigt nur den Unterschied."),
                    InfoBlock.Para("Wie gut ein Verstärker Gleiches unterdrückt, heißt Gleichtaktunterdrückung. Der Verstärker soll mindestens 80 dB erreichen – das heißt, ein Gleichtaktsignal wird mindestens 10.000-fach abgeschwächt. Aus 1000 µV Störung werden dann höchstens 0,1 µV. Moderne Geräte liegen bei mindestens 100.000 zu 1 (100 dB)."),
                    InfoBlock.Bullet("Was der Differenzverstärker **nicht** kann: Eine Störung, die nur **eine** Elektrode trifft (eine Elektrode bewegt sich, schlechter Kontakt, Elektroden-Pop), ist kein Gleichtakt. Sie bleibt voll erhalten. Auch Störungen aus dem Körper selbst wie Muskelaktivität oder Augenblinzeln fallen nicht heraus."),
                    InfoBlock.Bullet("Die Kehrseite: Auch echte Hirnaktivität, die an beiden Elektroden gleich ist, fällt heraus. Das wird im Kapitel »Verschaltungen« wichtig."),
                    InfoBlock.TryIt("Schalten Sie im Reiter »Signal« die 50-Hz-Einstreuung aus und wieder an. An den Eingängen ändert sich das Bild völlig, am Ausgang fast nichts. In der nächsten Lektion sehen Sie, was passiert, wenn eine der beiden Elektroden schlecht sitzt.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterAmplifier,
                .Title = "Warum niedrige und gleiche Impedanzen zählen",
                .RightTab = Lesson.TabLead, .ShowImpedances = True,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Amplifier, "P3-O1", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Hum).WithImpedance("O1", 25),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Jetzt sitzt O1 schlecht: 25 kΩ, während P3 mit 2 kΩ gut anliegt (siehe Kopfschema rechts). Die Störung in der Umgebung ist dieselbe wie in der vorigen Lektion – trotzdem erscheint am Ausgang jetzt Netzbrumm."),
                    InfoBlock.Para("Warum? Die Störung fällt nur heraus, wenn beide Eingänge gleich behandelt werden. Störströme aus der Umgebung erzeugen an jeder Elektrode einen Spannungsabfall – je höher ihre Impedanz, desto größer. Sind beide Impedanzen gleich, ist auch dieser Spannungsabfall gleich und fällt heraus. Sind sie ungleich, bleibt der Unterschied stehen."),
                    InfoBlock.Warning("Aus einer gemeinsamen Störung ist damit ein Unterschied zwischen den Eingängen geworden – und den behandelt der Verstärker wie EEG: Er wird genauso verstärkt, gefiltert und aufgezeichnet. Der Verstärker kann nicht wissen, was vom Gehirn kommt und was von der Steckdose."),
                    InfoBlock.Bullet("Zahlenbeispiel der Simulation: je kΩ entstehen etwa 2 µV Störspannung (ein Beispielwert, in Wirklichkeit hängt er stark von der Umgebung ab). 2 kΩ gegen 25 kΩ sind 23 kΩ Unterschied, also rund 46 µV Brumm – mehr als das Alpha."),
                    InfoBlock.Bullet("Wie gut ein Verstärker beide Eingänge gleich behandeln kann, hängt vom Verhältnis zwischen Elektrodenimpedanz und Eingangswiderstand des Verstärkers ab. Der Eingangswiderstand ist fest und sehr groß (Megaohm-Bereich oder höher). Die Elektrodenimpedanz schwankt dagegen von Person zu Person, von Elektrode zu Elektrode und mit der Zeit. Je höher die Impedanzen insgesamt sind, desto größer fallen auch die zufälligen Unterschiede zwischen den Elektroden aus – und desto schlechter wird die Gleichtaktunterdrückung."),
                    InfoBlock.Bullet("Auch die Erdelektrode zählt: Ist der Körper über sie mit dem Verstärker verbunden, liegt die Gleichtaktstörung im Millivolt-Bereich. Ohne diese Verbindung kann sie rund tausendmal größer sein."),
                    InfoBlock.Tip("Niedrig **und** gleich. Gleich, weil nur Gleiches herausfällt. Niedrig, weil bei hohen Impedanzen auch die Unterschiede zwischen den Elektroden größer werden. Die DGKN verlangt 1 bis 10 kΩ und möglichst gleichmäßige Werte."),
                    InfoBlock.TryIt("1. Klicken Sie O1 mit der rechten Maustaste herunter auf 3 kΩ: Der Brumm am Ausgang verschwindet, obwohl die Eingänge weiter voller Störung sind. 2. Stellen Sie O1 wieder auf 25 kΩ und zusätzlich P3 auf 25 kΩ: Der Brumm verschwindet ebenfalls – beide sind jetzt gleich schlecht. Die Kurve bleibt aber unruhig und springt: Dazu mehr in den nächsten beiden Lektionen.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterAmplifier,
                .Title = "Impedanz: der Kontakt zur Kopfhaut",
                .RightTab = Lesson.TabLead, .ShowImpedances = True,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Excerpt, "C3-P3", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Hum).WithImpedance("C3", 25),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Die Impedanz (Übergangswiderstand) beschreibt, wie gut der elektrische Kontakt zwischen Elektrode und Kopfhaut ist. Sie wird in Kiloohm (kΩ) gemessen. Niedrig heißt: guter Kontakt. Hornschicht, Hautfett, Haare unter der Elektrode oder eingetrocknete Paste erhöhen sie."),
                    InfoBlock.Para("Rechts sehen Sie jetzt im Reiter »Ableitung« unter »Impedanzen« das Kopfschema – wie bei der Impedanzmessung am Gerät. C3 hat hier 25 kΩ (rot), alle anderen Elektroden 2–3 kΩ."),
                    InfoBlock.Tip("Empfehlung: unter 10 kΩ und **möglichst gleichmäßig** (nicht unter 1 kΩ), weil stark unterschiedliche Übergangswiderstände die Gleichtaktunterdrückung beeinträchtigen."),
                    InfoBlock.Para("Der Impedanztest gehört zur Aufzeichnung: Er sollte vor und nach der Ableitung mit aufgezeichnet werden, bei Artefakten auch zwischendurch. Die meisten Geräte speichern die Messung automatisch in der Aufnahme. Bei Kindern werden die Impedanzen zwischendurch wiederholt geprüft."),
                    InfoBlock.Para("Warum »gleich« so wichtig ist, haben Sie in der vorigen Lektion am Verstärker gesehen: Nur was an beiden Eingängen gleich ankommt, fällt beim Abziehen heraus. Hat eine Elektrode 2 kΩ und die andere 25 kΩ, bleibt der Unterschied als Netzbrumm in der Kurve stehen."),
                    InfoBlock.Para("Deshalb ist der Brumm genau in den zwei Kanälen zu sehen, in denen C3 vorkommt: F3-C3 und C3-P3. (Die zusätzlichen Sprünge und die unruhige Grundlinie besprechen wir in der nächsten Lektion.)"),
                    InfoBlock.TryIt("1. Klicken Sie C3 mit der rechten Maustaste herunter auf 2 kΩ: Der Brumm verschwindet – ganz ohne Filter. 2. Stellen Sie C3 wieder auf 25 kΩ und zusätzlich F3 auf 25 kΩ: In F3-C3 verschwindet der Brumm (beide gleich schlecht!), dafür brummt jetzt Fp1-F3. Gleich schlecht ist also keine Lösung – der Brumm wandert nur weiter, und die Kurven bleiben unruhig."),
                    InfoBlock.Warning("Hohe und ungleiche Impedanzen begünstigen Netzbrumm. Der 50-Hz-Filter überdeckt das Problem nur.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterAmplifier,
                .Title = "Schlechte Impedanz verfälscht das EEG",
                .RightTab = Lesson.TabLead, .ShowImpedances = True,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Excerpt, "F4-C4", False, False, SignalPart.Alpha, SignalPart.Beta).WithImpedance("F4", 50),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Netzbrumm ist nicht die einzige Folge. Hier ist die Netzeinstreuung ausgeschaltet, und F4 hat 50 kΩ – die Elektrode sitzt locker. Schauen Sie auf Fp2-F4 und F4-C4:"),
                    InfoBlock.Bullet("Unruhige Grundlinie: Die Kurve schwankt langsam hin und her. Studien zeigen, dass bei hoher Impedanz vor allem das langsame Rauschen (unter 5 Hz) zunimmt – besonders, wenn es warm ist und der Patient schwitzt."),
                    InfoBlock.Bullet("Elektroden-Pops: plötzliche, sehr steile Sprünge, die langsam zurücklaufen. Sie entstehen, wenn sich der Kontakt kurz ändert."),
                    InfoBlock.Warning("Verwechslungsgefahr! Ein Pop kann wie ein Spike aussehen, die langsame Unruhe wie ein Herdbefund. Das Erkennungszeichen: Die Störung betrifft nur **eine** Elektrode. In einer bipolaren Reihe wie hier erscheint sie in den beiden Nachbarkanälen spiegelbildlich (F4 ist einmal zweite, einmal erste Elektrode), in allen anderen Kanälen ist nichts zu sehen. In Referenzableitungen gibt es kein Spiegelbild: Dort steckt die Störung nur im Kanal dieser Elektrode – oder, wenn es die Bezugselektrode ist, in allen Kanälen dieses Bezugs. Ein echter Spike hat ein »Feld«: Er ist abgeschwächt auch in der Umgebung sichtbar (mehr dazu im Kapitel »Verschaltungen«)."),
                    InfoBlock.Para("Was **nicht** passiert: Das EEG wird durch hohe Impedanz nicht kleiner. Moderne Verstärker haben einen so hohen Eingangswiderstand (über 100 MΩ), dass selbst bei 50 kΩ weniger als 0,1 % der Spannung verloren gehen. Auch das reine Widerstandsrauschen ist winzig (unter 0,5 µV). Das »Rauschen« kommt vom instabilen Kontakt und von eingestreuten Störungen."),
                    InfoBlock.Para("Zu niedrig ist auch falsch: Verläuft Elektrodenpaste zwischen zwei Nachbarelektroden, entsteht eine leitende Gelbrücke. Beide Elektroden messen dann fast dasselbe, und der Kanal dazwischen wird flach. Ein Warnzeichen sind Übergangswiderstände unter 1 kΩ – deshalb empfiehlt die DGKN 1 bis 10 kΩ. (Für das EEG zur Feststellung des irreversiblen Hirnfunktionsausfalls gelten eigene Vorgaben; sie sind nicht Teil dieser Anwendung.)"),
                    InfoBlock.TryIt("1. Versuchen Sie, die Störung wegzufiltern (LowCut, HiCut, 50-Hz-Filter): Es gelingt nicht, ohne das EEG zu verändern. 2. Stellen Sie F4 auf 2 kΩ: sofort sauber. 3. Schalten Sie »Gelbrücke F3–C3« ein und sehen Sie sich den Kanal F3-C3 an. (Die Filter finden Sie im Reiter »Gerät«.)"),
                    InfoBlock.Tip("Impedanzprobleme lassen sich nicht wegfiltern. Elektrode neu setzen: Haare zur Seite, Haut mit Alkohol entfetten, abrasive Reinigungspaste sparsam verwenden, Elektrode mit ausreichend Kontaktgel oder Paste aufsetzen und fixieren – danach erneut messen und auf kleine Unterschiede zwischen den Elektroden achten.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterMontage,
                .Title = "Was ist eine Verschaltung?",
                .RightTab = Lesson.TabLead,
                .Preset = Preset(0.3, 70, False, False, 10, Montages.Longitudinal, "P3-O1", False, False, SignalPart.Alpha, SignalPart.Beta),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Die Headbox misst jede Elektrode einzeln. Eine Verschaltung (auch Montage oder Ableiteprogramm genannt) legt fest, welche Elektroden in jedem Kanal miteinander verglichen werden – und in welcher Reihenfolge die Kanäle untereinander stehen."),
                    InfoBlock.Para("Das EEG im Kopf ist dabei immer dasselbe. Die Verschaltung ist nur der Blickwinkel – wie bei einem Berg, den man von verschiedenen Seiten fotografiert: Jede Ansicht zeigt etwas anderes deutlich und verdeckt etwas anderes."),
                    InfoBlock.Para("Rechts im Reiter »Ableitung« unter »Verschaltung« sehen Sie das Kopfschema mit den 21 Elektroden des 10/20-Systems. Die Linien zeigen, welche Elektroden verbunden sind. Klicken Sie links auf einen Kanalnamen: Eingang 1 wird blau markiert, Eingang 2 orange."),
                    InfoBlock.Bullet("Die Namen: Fp = frontopolar, F = frontal, C = zentral, P = parietal, O = okzipital, T = temporal, A = Ohr. Ungerade Zahlen liegen links, gerade rechts, z in der Mitte. T3/T5 und T4/T6 heißen in der neueren Bezeichnung T7/P7 und T8/P8."),
                    InfoBlock.Bullet("Es gibt zwei Familien: bipolare Reihen (Nachbar gegen Nachbar, z. B. Längsreihe und Querreihe) und Referenzableitungen (alle Elektroden gegen denselben Bezug, z. B. Ohr, Cz oder Durchschnitt)."),
                    InfoBlock.Bullet("Anordnung nach DGKN: rechts über links, vorne über hinten, mindestens 18 Kanäle. Das EKG läuft immer mit."),
                    InfoBlock.Tip("Jeder Befund muss in mindestens zwei Verschaltungen angesehen werden – einer bipolaren und einer Referenzableitung (DGKN). Erst der Wechsel des Blickwinkels zeigt, was echt ist."),
                    InfoBlock.Para("Weil digitale Geräte alle Elektroden gleichzeitig aufzeichnen, lässt sich die Verschaltung jederzeit wechseln, auch nachträglich bei der Auswertung. Laut DGKN müssen die Programme auch während der Ableitung gewechselt werden, damit alle Elektroden beurteilt werden können."),
                    InfoBlock.TryIt("Wählen Sie im Reiter »Ableitung« unter »Verschaltung« nacheinander die anderen Verschaltungen. Beobachten Sie den Alpha-Rhythmus: Er sitzt immer hinten am Kopf – sieht aber jedes Mal anders aus.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterMontage,
                .Title = "Die Längsreihe",
                .RightTab = Lesson.TabLead,
                .Preset = Preset(0.3, 70, False, False, 10, Montages.Longitudinal, "F3-C3", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Spikes),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("In der Längsreihe laufen Ketten von vorne nach hinten, und jede Elektrode wird mit der nächsten dahinter verglichen: Fp1-F3, F3-C3, C3-P3, P3-O1. So entstehen auf jeder Seite eine äußere (temporale) und eine innere (parasagittale) Kette, dazu die Mittellinie."),
                    InfoBlock.Para("Wozu? Benachbarte Elektroden sehen fast dieselbe weit ausgebreitete Aktivität und dieselben Störungen – das fällt beim Abziehen heraus. Übrig bleibt, was sich auf kurzer Strecke ändert. Eine bipolare Reihe zeigt also das Gefälle der Spannung und hebt kleine, umschriebene Befunde hervor."),
                    InfoBlock.Para("Das wichtigste Zeichen ist die Phasenumkehr. Liegt ein Herd unter einer Elektrode mitten in der Kette, ist sie im einen Kanal Eingang 2 und im nächsten Eingang 1. Die Ausschläge zeigen dann in entgegengesetzte Richtungen. Hier sitzen Spikes unter C3: In F3-C3 zeigt die Spitze nach unten, in C3-P3 nach oben – die Spitzen zeigen aufeinander zu, C3 ist also am stärksten negativ."),
                    InfoBlock.Warning("Grenzen: 1. Die Höhe des Ausschlags sagt nichts über die Größe der Spannung, nur über den Unterschied zwischen zwei Elektroden. Ist die Aktivität an beiden gleich groß, bleibt der Kanal flach. 2. Am Ende einer Kette (Fp1, O1) gibt es keine Phasenumkehr, ein Herd dort kann übersehen werden. 3. Weit ausgebreitete Aktivität wird unterschätzt."),
                    InfoBlock.Tip("Für den Seitenvergleich immer die gleichen Kanäle rechts und links ansehen, zum Beispiel F4-C4 und F3-C3."),
                    InfoBlock.TryIt("Suchen Sie die Phasenumkehr in der inneren Kette links (F3-C3 und C3-P3). Sehen Sie dann in die äußere Kette (F7-T3 und T3-T5): Dort gibt es eine kleinere Phasenumkehr bei T3 – das Feld des Herdes reicht bis dorthin. Rechts ist nichts zu sehen.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterMontage,
                .Title = "Die Querreihe",
                .RightTab = Lesson.TabLead,
                .Preset = Preset(0.3, 70, False, False, 10, Montages.Transverse, "Cz-C3", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Spikes),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("In der Querreihe laufen die Ketten quer über den Kopf von rechts nach links, zum Beispiel A2-T4, T4-C4, C4-Cz, Cz-C3, C3-T3, T3-A1. Es gibt eine frontale, eine zentrale und eine parietale Reihe, dazu vorne und hinten je einen Bogen."),
                    InfoBlock.Para("Wozu, wenn es die Längsreihe gibt? Eine Kette ist nur in ihrer eigenen Richtung empfindlich. Die Längsreihe findet einen Herd auf der Linie vorne–hinten, die Querreihe auf der Linie rechts–links. Erst beide zusammen ergeben ein Fadenkreuz."),
                    InfoBlock.Para("Hier derselbe Spike-Herd wie in der vorigen Lektion: Jetzt liegt die Phasenumkehr zwischen Cz-C3 (Spitze nach unten) und C3-T3 (Spitze nach oben). C3 kommt in beiden Verschaltungen als gemeinsame Elektrode heraus – der Ort ist damit sicher."),
                    InfoBlock.Bullet("Sie verbindet die Mittellinie (Fz, Cz, Pz) mit beiden Seiten. Befunde nahe der Mittellinie, die in der Längsreihe unklar bleiben, können hier eine Phasenumkehr zeigen. Die Vertexwellen des Schlafs zum Beispiel haben ihre Phasenumkehr bei Cz."),
                    InfoBlock.Bullet("Jede Kette läuft über beide Seiten: Rechts und links stehen in derselben Reihe nebeneinander."),
                    InfoBlock.Warning("Auch hier gilt: Am Kettenende gibt es keine Phasenumkehr, und was an beiden Elektroden gleich ist, fällt heraus. Der Alpha-Rhythmus ist rechts und links ähnlich – deshalb ist er in O2-O1 nur etwa halb so groß wie an der einzelnen Elektrode."),
                    InfoBlock.TryIt("Suchen Sie die Phasenumkehr in der zentralen Reihe. Wechseln Sie dann im Reiter »Ableitung« unter »Verschaltung« zurück zur Längsreihe und vergleichen Sie: In beiden ist C3 die gemeinsame Elektrode.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterMontage,
                .Title = "Referenzableitung zu den Ohren",
                .RightTab = Lesson.TabLead,
                .Preset = Preset(0.3, 70, False, False, 10, Montages.Ear, "C3-A1", False, False, SignalPart.Alpha, SignalPart.Spikes),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("In einer Referenzableitung werden alle Elektroden mit derselben Bezugselektrode verglichen – hier mit dem Ohr der gleichen Seite: links A1, rechts A2. Die Idee: Der Bezug liegt abseits des Geschehens und ist möglichst ruhig. Dann zeigt jeder Kanal, was unter **seiner** Elektrode passiert."),
                    InfoBlock.Bullet("Vorteil 1: Die Höhe des Ausschlags entspricht der Größe der Spannung. Der größte Ausschlag gehört zur Elektrode über dem Herd – hier C3-A1. In F3, P3, T3 und Cz ist der Spike kleiner (das Feld) und zeigt ebenfalls nach oben (negativ). Eine Phasenumkehr gibt es nicht und braucht es nicht."),
                    InfoBlock.Bullet("Vorteil 2: Auch weit ausgebreitete Aktivität bleibt in voller Größe sichtbar. Form und Seitenvergleich lassen sich gut beurteilen."),
                    InfoBlock.Warning("Aber: Kein Bezug ist wirklich stumm – eine ruhige Referenz gibt es am Kopf nicht. Was am Ohr anliegt, erscheint umgekehrt in **allen** Kanälen dieser Seite. In dieser Simulation liegt am Ohr ein Teil des Alpha-Rhythmus an: Er taucht deshalb klein, aber regelmäßig auch in den Stirnkanälen auf (Fp1-A1, Fp2-A2), obwohl er dort kaum vorhanden ist."),
                    InfoBlock.Warning("Die Ohrelektroden gelten als besonders störanfällig. In dieser Simulation ist das EKG-Artefakt (hier noch ausgeschaltet) in der Ohrreferenz am größten und links stärker als rechts."),
                    InfoBlock.Tip("Faustregel: Zeigt sich dieselbe Welle fast gleich groß in allen Kanälen einer Seite, steckt sie wahrscheinlich in der Referenz. Dann den Bezug wechseln."),
                    InfoBlock.Para("Die Abstände zum Ohr sind sehr unterschiedlich (T3-A1 kurz, Fp1-A1 lang). Die DGKN weist darauf hin, dass das beachtet werden muss. Statt der Ohren können laut DGKN auch die Mastoid-Elektroden benutzt werden."),
                    InfoBlock.TryIt("1. Schalten Sie im Reiter »Signal« Alpha aus und wieder an und achten Sie auf Fp1-A1. 2. Schalten Sie das EKG-Artefakt ein und vergleichen Sie rechts und links. 3. Wechseln Sie zur Längsreihe: Das EKG-Artefakt ist dort viel kleiner.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterMontage,
                .Title = "Referenzableitung zu Cz (Vertex)",
                .RightTab = Lesson.TabLead,
                .Preset = Preset(0.3, 70, False, False, 10, Montages.Vertex, "C3-Cz", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Spikes),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Hier ist Cz der Bezug, der Scheitelpunkt in der Mitte des Kopfes. Jede andere Elektrode wird mit Cz verglichen."),
                    InfoBlock.Bullet("Vorteile: Cz liegt weit weg von den Schläfen und vom Hinterkopf. Befunde dort lassen sich gegen Cz gut darstellen – die Amplitude des Alpha-Rhythmus misst man am einfachsten in einer Cz-Referenzableitung. Ob eine Welle am Hinterkopf positiv oder weiter vorne negativ ist, lässt sich in bipolaren Reihen nicht immer leicht entscheiden; gegen Cz gelingt das meist sofort. Die Cz-Elektrode ist außerdem weniger störanfällig als die Ohrelektroden, und beide Seiten haben denselben Bezug."),
                    InfoBlock.Warning("Nachteile: Auch Cz ist nicht stumm. Liegt der Befund in der Nähe von Cz – zentral oder nahe der Mittellinie –, steckt er in der Referenz und erscheint in allen Kanälen. Im Schlaf liegen Vertexwellen und K-Komplexe genau bei Cz; bei ausgeprägter Schlafaktivität ist Cz deshalb keine gute Wahl. Elektroden nahe an Cz (C3, C4, Fz, Pz) haben außerdem nur einen kurzen Abstand zum Bezug – und je kleiner der Elektrodenabstand, desto kleiner die gemessene Spannungsdifferenz."),
                    InfoBlock.Para("Sehen Sie auf den Spike-Herd unter C3: Sein Feld reicht bis Cz. C3-Cz zeigt den Spike deshalb kleiner als die Ohrreferenz. Und in fast allen **anderen** Kanälen – auch auf der rechten Seite – erscheint ein kleiner Ausschlag in Gegenrichtung (nach unten). Dort ist kein Herd: Der Ausschlag steckt in der Referenz."),
                    InfoBlock.Tip("Faustregel: Den Bezug dort wählen, wo der Befund **nicht** ist. Bei einem Befund an der Schläfe oder am Hinterkopf ist Cz gut geeignet. Bei einem zentralen oder frontalen Befund und im Schlaf sind die Ohren besser."),
                    InfoBlock.TryIt("Vergleichen Sie C3-Cz mit T4-Cz und O2-Cz. Wechseln Sie dann zur Ohrreferenz: Die Gegenausschläge rechts verschwinden, und C3-A1 ist größer.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterMontage,
                .Title = "Die Durchschnittsreferenz (AV)",
                .RightTab = Lesson.TabLead,
                .Preset = Preset(0.3, 70, False, False, 10, Montages.Average, "C3-AV", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Spikes),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Statt einer einzelnen Elektrode dient hier der Mittelwert vieler Elektroden als Bezug: Kanal = Elektrode minus Durchschnitt. AV steht für Average. Diesen Durchschnitt gibt es nicht als Elektrode am Kopf – der Computer rechnet ihn aus."),
                    InfoBlock.Para("Die Idee: Aktivität, die nur an wenigen Elektroden anliegt, geht im Mittelwert fast unter. Der Bezug ist damit ziemlich ruhig und hängt nicht an einer einzelnen Elektrode. Amplituden lassen sich gut vergleichen, und der Herd ist dort, wo der Ausschlag am größten ist – hier C3-AV."),
                    InfoBlock.Bullet("Üblicherweise gehen nicht alle Elektroden in den Durchschnitt ein. Laut DGKN bleiben typischerweise Fp1 und Fp2 (wegen der Augenartefakte) und die Ohren draußen. So ist es auch hier gerechnet."),
                    InfoBlock.Warning("Große oder weit ausgebreitete Spannungen verschieben den Durchschnitt mit. Sie erscheinen dann kleiner und zusätzlich umgekehrt in den übrigen Kanälen. Hier sehen Sie zu jedem Spike einen kleinen Gegenausschlag in den Kanälen abseits des Herdes. Auch der Alpha-Rhythmus steckt im Durchschnitt und erscheint deshalb umgekehrt in den vorderen Kanälen, wo er kaum vorhanden ist. Bei Aktivität, die den ganzen Kopf erfasst, hilft die Durchschnittsreferenz meist nicht weiter."),
                    InfoBlock.Warning("Eine einzige schlechte Elektrode, die in den Durchschnitt eingeht, stört über den Durchschnitt **alle** Kanäle."),
                    InfoBlock.Tip("Die DGKN erlaubt die Durchschnittsreferenz, wenn den Auswertenden bewusst ist, dass sie keiner physikalischen Referenz entspricht."),
                    InfoBlock.TryIt("1. Schalten Sie im Reiter »Signal« das Augenblinzeln ein: Obwohl Fp1 und Fp2 nicht im Durchschnitt stecken, gelangt es über F7, F3, Fz, F4 und F8 in den Durchschnitt. In den Stirnkanälen zeigt es weiter nach unten, in allen Kanälen dahinter erscheint es umgekehrt, bis nach okzipital. 2. Stellen Sie im Reiter »Ableitung« unter »Impedanzen« T4 auf 50 kΩ: Die Pops dieser einen Elektrode tauchen klein in allen Kanälen auf.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterMontage,
                .Title = "Die Quellenableitung",
                .RightTab = Lesson.TabLead,
                .Preset = Preset(0.3, 70, False, False, 10, Montages.Source, "C3-Q", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Spikes),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Die Quellenableitung (nach Hjorth, auch Laplace-Ableitung genannt) vergleicht jede Elektrode mit dem Mittelwert ihrer direkten Nachbarn. C3 zum Beispiel mit dem Durchschnitt aus F3, T3, Cz und P3. In der Kanalliste steht dafür hier das Kürzel Q."),
                    InfoBlock.Para("Die Frage hinter dieser Verschaltung lautet: Was ist **hier** anders als ringsum? Weit Ausgebreitetes wird stark abgeschwächt, und was in der Referenz der Aufnahme steckt, fällt ganz heraus. Übrig bleibt vor allem, was örtlich begrenzt ist."),
                    InfoBlock.Bullet("Stärke: scharfe Ortsangabe, unabhängig von einer fernen Referenzelektrode. Sie eignet sich am besten für umschriebene Entladungen mit kleinem Feld. Der Spike erscheint hier fast nur noch in C3-Q."),
                    InfoBlock.Warning("Schwächen: 1. Weit ausgebreitete Aktivität wird verkleinert – der Alpha-Rhythmus über O1 ist hier nur noch etwa halb so groß wie in der Ohrreferenz. 2. Am Rand eines ausgedehnten Befundes kann fälschlich ein Herd erscheinen. 3. Um den Herd herum entstehen kleine Ausschläge in Gegenrichtung, hier zum Beispiel in T3-Q, F7-Q und T5-Q. 4. Die Elektroden am Rand des Kopfes haben in dieser Simulation nur drei Nachbarn, die alle auf einer Seite liegen."),
                    InfoBlock.Para("Die Kurven zeigen hier keine Spannung zwischen zwei Elektroden mehr, sondern eine berechnete Größe. Sie ist annähernd proportional zum Strom, der an dieser Stelle senkrecht durch die Kopfhaut tritt – daher der Name Quellenableitung. Die Berechnung hängt von der jeweiligen Elektrode und ihren Nachbarn ab; hier sind es vereinfacht die direkten Nachbarn mit gleichem Gewicht. Die DGKN-Empfehlung führt die Quellenableitung nicht unter ihren Standardprogrammen auf – sie ist eine Ergänzung."),
                    InfoBlock.TryIt("Vergleichen Sie im Reiter »Ableitung« unter »Verschaltung« nacheinander Ohrreferenz, Durchschnittsreferenz und Quellenableitung. Wie groß ist jeweils das Feld des Spikes um C3? Und was passiert mit dem Alpha-Rhythmus über O1 und O2?")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterMontage,
                .Title = "Welche Verschaltung wofür?",
                .RightTab = Lesson.TabLead,
                .Preset = Preset(0.3, 70, False, False, 10, Montages.Longitudinal, "F3-C3", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Delta),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Keine Verschaltung ist die richtige. Jede beantwortet eine andere Frage und hat ihre eigene Schwäche:"),
                    InfoBlock.Bullet("Längsreihe: zum Durchsehen der Ableitung und zur Herdsuche von vorne nach hinten (Phasenumkehr). Schwäche: Kettenenden, ausgebreitete Aktivität."),
                    InfoBlock.Bullet("Querreihe: Herdsuche von rechts nach links, Befunde nahe der Mittellinie. Ergänzt die Längsreihe zum Fadenkreuz."),
                    InfoBlock.Bullet("Ohrreferenz: Größe und Form, ausgebreitete Aktivität, zentrale und frontale Befunde. Schwäche: Was am Ohr anliegt, steckt in allen Kanälen der Seite; die Ohrelektroden sind besonders störanfällig."),
                    InfoBlock.Bullet("Vertexreferenz (Cz): Befunde an Schläfe und Hinterkopf, Amplitude des Alpha-Rhythmus; weniger störanfällig als die Ohren. Schwäche: Befunde nahe Cz und Schlaf."),
                    InfoBlock.Bullet("Durchschnittsreferenz (AV): Überblick und Verteilung über den Kopf. Schwäche: große oder generalisierte Spannungen und Artefakte verschieben den Bezug."),
                    InfoBlock.Bullet("Quellenableitung: kleine, umschriebene Herde. Schwäche: Ausgebreitetes wird verkleinert; der Rand eines ausgedehnten Befundes kann wie ein Herd aussehen."),
                    InfoBlock.Tip("Darum verlangt die DGKN, dass die Programme Referenzschaltungen sowie bipolare Längs- und Querreihen enthalten und dass jeder Befund in mindestens zwei Verschaltungen – bipolar und referenziell – beurteilt wird. Erscheint in einer Referenzableitung unerwünschte Aktivität im Bezug, wird ein anderer Bezug gewählt und der Wechsel vermerkt."),
                    InfoBlock.Para("Für die Ableitung heißt das: Alle Verschaltungen setzen voraus, dass die Elektroden richtig ausgemessen sind und an der richtigen Buchse stecken. Ein falscher Abstand oder eine vertauschte Elektrode verfälscht jede Verschaltung. Beim Ableiten sollte jede gesetzte Elektrode in der gewählten Verschaltung sichtbar sein, damit Artefakte früh erkannt und beseitigt werden. Verschaltungen nach dem Standard des Labors benutzen; auf dem Bildschirm und im Ausdruck muss für jeden Kanal eindeutig erkennbar sein, welche Elektroden verschaltet sind (DGKN)."),
                    InfoBlock.TryIt("In dieser Aufnahme steckt ein Delta-Herd. Finden Sie die Elektrode über dem Herd in drei Verschaltungen: in der Längsreihe (Phasenumkehr), in der Querreihe (Phasenumkehr) und in der Ohrreferenz (größter Ausschlag). Kommen Sie dreimal auf dieselbe Elektrode?")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterFilter,
                .Title = "Der LowCut (FU): Sieb für langsame Wellen",
                .RightTab = Lesson.TabDevice,
                .Preset = Preset(0, 70, False, False, 7, Montages.Excerpt, "Fp1-F3", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Sweat),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Der LowCut heißt auch Hochpass, untere Grenzfrequenz (FU) oder Zeitkonstante (TC). Er lässt schnelle Wellen durch und dämpft sehr langsame."),
                    InfoBlock.Para("Wofür? Gegen langsame Störungen: Schwitzen, Bewegung der Elektrodenkabel, Atmung. Sie lassen die Grundlinie »wandern«. Im Moment ist der LowCut **aus** – sehen Sie, wie die Kurven auf und ab wandern?"),
                    InfoBlock.Tip("Zeitkonstante und Grenzfrequenz sind zwei Namen für dieselbe Einstellung:  TC 0,3 s entspricht 0,53 Hz,  TC 0,1 s entspricht 1,6 Hz.  Faustregel: **kleinere** Zeitkonstante = **stärkerer** Filter."),
                    InfoBlock.Para("Woher der Name kommt: Gibt man einen Spannungssprung (Eichsignal) auf den Verstärker, fällt die Kurve wieder zur Grundlinie zurück. Die Zeitkonstante ist die Zeit, nach der nur noch 37 % des Sprungs übrig sind."),
                    InfoBlock.Para("Ein Filter schneidet nicht wie mit der Schere ab. Genau an der Grenzfrequenz bleiben noch etwa 70 % der Wellenhöhe übrig – je langsamer die Welle, desto weniger kommt durch. Das zeigt die türkise Linie in der Frequenz-Ansicht."),
                    InfoBlock.TryIt("Stellen Sie den LowCut nacheinander auf TC 1,0 s, 0,3 s und 0,1 s. Schalten Sie dann »Entfernten Anteil rot zeigen« ein: Rot ist genau das, was der Filter herausnimmt. Sie sehen: Bei TC 0,3 s bleibt ein Teil des Schwitzartefakts sichtbar – Schwitzen muss man an der Ursache bekämpfen (Raum kühlen, Haut trocknen).")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterFilter,
                .Title = "Vorsicht: LowCut zu hoch",
                .RightTab = Lesson.TabDevice,
                .Preset = Preset(0.03, 70, False, False, 7, Montages.Excerpt, "F3-C3", True, False, SignalPart.Beta, SignalPart.Delta, SignalPart.Blinks),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Ein zu starker LowCut entfernt nicht nur Störungen, sondern auch echte langsame Hirnaktivität. In dieser Aufnahme steckt ein Delta-Herd links zentral (F3-C3 und C3-P3)."),
                    InfoBlock.Para("Eingestellt ist gerade TC 0,03 s (5,3 Hz). Grau unterlegt sehen Sie das ungefilterte Original."),
                    InfoBlock.Warning("Bei TC 0,03 s schrumpfen die Delta-Wellen auf etwa ein Viertel ihrer Höhe – ein krankhafter Befund kann so übersehen werden!"),
                    InfoBlock.Para("Die Augen sind in dieser Aufnahme geöffnet: Deshalb fehlt der Alpha-Rhythmus, und man sieht Augenblinzeln."),
                    InfoBlock.Para("Auch das Augenblinzeln in Fp1-F3 und Fp2-F4 (großer Ausschlag nach unten) wird verformt: Es wird schmaler und bekommt danach einen Gegenschwinger nach oben."),
                    InfoBlock.Tip("Empfehlung der DGKN für die Routine-Ableitung: Hochpass höchstens 0,5 Hz, das entspricht TC 0,3 s. (Die US-Leitlinie der ACNS nennt höchstens 1 Hz.) Stärker filtern nur bewusst und vorübergehend – und im Protokoll vermerken."),
                    InfoBlock.TryIt("Wechseln Sie zwischen TC 0,3 s und TC 0,03 s und vergleichen Sie Kanal F3-C3. Achten Sie in der Frequenz-Ansicht auf die blauen Delta-Balken.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterFilter,
                .Title = "Der HiCut (FO): Sieb für schnelle Wellen",
                .RightTab = Lesson.TabDevice,
                .Preset = Preset(0.3, 0, False, False, 7, Montages.Excerpt, "Fp1-F3", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Emg),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Der HiCut heißt auch Tiefpass oder obere Grenzfrequenz (FO). Er lässt langsame Wellen durch und dämpft schnelle."),
                    InfoBlock.Para("Typische Störung: Muskelartefakte (EMG) – z. B. durch Zähne zusammenbeißen, Stirnrunzeln oder allgemeine Anspannung. Sie erscheinen als »Gekritzel« mit sehr vielen schnellen Zacken, hier vor allem frontal (Fp1-F3, Fp2-F4)."),
                    InfoBlock.Para("Im Moment ist der HiCut **aus**."),
                    InfoBlock.TryIt("Stellen Sie den HiCut nacheinander auf 70 Hz, 35 Hz und 15 Hz. Beobachten Sie, wie das Muskelartefakt kleiner wird – und schauen Sie, was mit den roten Balken rechts in der Frequenz-Ansicht passiert."),
                    InfoBlock.Tip("Empfehlung von DGKN und ACNS: HiCut mindestens 70 Hz. Bei Muskelartefakten ist es immer besser, den Patienten zu entspannen (Mund leicht öffnen, Schultern locker), als stärker zu filtern.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterFilter,
                .Title = "Vorsicht: HiCut zu niedrig",
                .RightTab = Lesson.TabDevice,
                .Preset = Preset(0.3, 15, False, False, 7, Montages.Excerpt, "F3-C3", True, False, SignalPart.Alpha, SignalPart.Spikes, SignalPart.Emg),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Spikes (spitze Potentiale, Dauer 20 bis unter 70 Millisekunden) sind wichtige Hinweise, z. B. bei Epilepsie. Weil sie so steil sind, enthalten sie viele schnelle Anteile."),
                    InfoBlock.Warning("Bei einem HiCut von 15 Hz werden Spikes stumpfer und breiter und verlieren rund 40 % ihrer Höhe – sie können dann wie harmlose Wellen aussehen."),
                    InfoBlock.Warning("Gefiltertes Muskelartefakt wird zu gleichmäßigeren Wellen, die wie Beta-Aktivität oder sogar wie steile Wellen aussehen können. Ein Filter macht aus einer Störung also nicht immer »nichts« – manchmal macht er etwas Täuschendes daraus."),
                    InfoBlock.Para("Grau unterlegt sehen Sie wieder das Original zum Vergleich."),
                    InfoBlock.TryIt("Vergleichen Sie die Spikes in F3-C3 und C3-P3 bei 70 Hz und bei 15 Hz. Achten Sie auch auf die Phasenumkehr: in F3-C3 zeigt die Spitze nach unten, in C3-P3 nach oben – die Spitzen zeigen aufeinander zu. Die gemeinsame Elektrode C3 ist also am stärksten negativ: Dort liegt der Herd.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterFilter,
                .Title = "Der 50-Hz-Filter (Netzfilter / Notch)",
                .RightTab = Lesson.TabDevice,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Excerpt, "P4-O2", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Hum).WithImpedance("P4", 15),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Unser Stromnetz schwingt 50-mal pro Sekunde (50 Hz) und streut überall ein wenig in die Ableitung ein. Normalerweise unterdrückt der Verstärker diese Störung, weil sie an beiden Elektroden eines Kanals gleich groß ist. Liegt aber eine Elektrode schlecht an (hoher oder ungleicher Übergangswiderstand = Impedanz), gelingt das nicht mehr: Die Kurve wird dick und »pelzig«."),
                    InfoBlock.Para("Hier hat die Elektrode P4 einen schlechten Kontakt (15 kΩ, siehe Kopfschema im Reiter »Ableitung« unter »Impedanzen«): Betroffen sind C4-P4 und P4-O2 – also genau die beiden Kanäle, in denen P4 vorkommt. Warum das so ist, zeigt das Kapitel »Verstärker und Impedanz«."),
                    InfoBlock.Para("Der 50-Hz-Filter ist ein »Kerbfilter«: Er schneidet gezielt einen schmalen Bereich um 50 Hz heraus und lässt den Rest in Ruhe. Der normale HiCut von 70 Hz hilft hier kaum – 50 Hz liegt ja noch darunter!"),
                    InfoBlock.Tip("Erst die Ursache beheben: Impedanz prüfen, Elektrode nachpräparieren, Kabelführung ändern, Störquellen suchen (Motor der Liege, Leuchtstofflampen, Geräte und Monitore in Patientennähe, defekter Schutzleiter)."),
                    InfoBlock.Warning("Der 50-Hz-Filter darf bei einer Standard-Ableitung nicht routinemäßig eingeschaltet sein: Er verdeckt Elektroden- und Kabeldefekte. Zulässig ist er allenfalls vorübergehend, z. B. auf der Intensivstation, wenn notwendige Geräte nicht abgeschaltet werden können."),
                    InfoBlock.TryIt("Schalten Sie den 50-Hz-Filter ein und aus. In der Frequenz-Ansicht sehen Sie die schmale Kerbe bei 50 Hz.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterFilter,
                .Title = "Der EKG-Filter",
                .RightTab = Lesson.TabDevice,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Excerpt, "P4-O2", False, False, SignalPart.Beta, SignalPart.Theta, SignalPart.Ecg),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Das Herz erzeugt viel größere Spannungen als das Gehirn. Ein Teil davon erreicht die Kopfelektroden: Es entstehen kleine, regelmäßige Zacken im Takt des Herzschlags – das EKG-Artefakt. Vergleichen Sie mit dem EKG-Kanal ganz unten."),
                    InfoBlock.Para("Ein normaler Frequenzfilter hilft hier nicht: Die EKG-Zacke enthält Frequenzen, die auch im EEG vorkommen. Man würde das EEG gleich mit wegfiltern."),
                    InfoBlock.Para("Der EKG-Filter arbeitet deshalb anders – mit einer Schablone:"),
                    InfoBlock.Bullet("1. Im EKG-Kanal werden alle Herzschläge (R-Zacken) gefunden – die roten Dreiecke."),
                    InfoBlock.Bullet("2. Für jeden EEG-Kanal wird ausgerechnet, wie das Artefakt dort im Durchschnitt aussieht. Beim Mitteln vieler Herzschläge heben sich die echten Hirnwellen gegenseitig auf – übrig bleibt die typische Form des Artefakts (die Schablone)."),
                    InfoBlock.Bullet("3. Diese Schablone wird bei jedem Herzschlag abgezogen."),
                    InfoBlock.Tip("Voraussetzung ist ein sauberer EKG-Kanal! Ist das EKG gestört oder werden Herzschläge nicht erkannt, kann der Filter nicht richtig arbeiten."),
                    InfoBlock.TryIt("Schalten Sie den EKG-Filter ein und aus und schauen Sie auf P3-O1 und P4-O2. Mit »Entfernten Anteil rot zeigen« sehen Sie in Rot, was abgezogen wird. Schalten Sie danach im Reiter »Signal« Alpha dazu: Im kräftigen Alpha-Rhythmus fällt das Artefakt viel weniger auf – der Filter arbeitet trotzdem.")
                }})

            ' ================= Provokation: Augen, HV und FS =================

            L.Add(New Lesson With {
                .Chapter = ChapterProvocation,
                .Title = "Augen öffnen und schließen (Berger-Effekt)",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Excerpt, "P3-O1", False, False, SignalPart.Alpha, SignalPart.Beta).WithProvocation(Provocation.EyesOpenClose),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Bei jeder Ableitung wird die Patientin oder der Patient mehrfach gebeten, die Augen zu öffnen und wieder zu schließen. Die DGKN nennt das Augenöffnen und -schließen als feste (obligate) Prüfung der Reaktivität."),
                    InfoBlock.Para("Mit geschlossenen Augen ist über dem Hinterkopf der Alpha-Rhythmus zu sehen. Öffnen sich die Augen, wird er innerhalb von Sekundenbruchteilen blockiert. Nach dem Schließen kehrt er nach einem kurzen Moment zurück. Hans Berger hat das 1929 als Erster beim Menschen beschrieben – daher der Name Berger-Effekt (auch Alpha-Blockade)."),
                    InfoBlock.Bullet("Oben im EEG steht, wann die Augen geöffnet (»Augen auf«) und geschlossen (»Augen zu«) wurden – so, wie Sie es auch am Gerät markieren."),
                    InfoBlock.Bullet("Vorne (Fp1-F3, Fp2-F4) erscheinen die Lidbewegungen: beim Öffnen ein Lidschlag, während die Augen offen sind ein Blinzeln, beim Schließen ein breiter Ausschlag nach unten. Beim Lidschluss drehen sich die Augäpfel nach oben (Bell-Phänomen): Die positiv geladene Hornhaut kommt näher an Fp1 und Fp2."),
                    InfoBlock.Tip("Ein Alpha-Rhythmus, der beim Augenöffnen blockiert, zeigt, dass das Gehirn auf Reize reagiert. Fehlt die Blockade auf einer Seite, wird das im Befund erwähnt. Deshalb Augen auf und zu mehrfach während der Ableitung prüfen und jedes Mal markieren."),
                    InfoBlock.Warning("Ist die Person müde, kann der Alpha-Rhythmus schon bei geschlossenen Augen verschwinden – und beim Öffnen sogar kurz wiederkommen (paradoxe Alpha-Reaktion). Werden die Augen nicht wirklich geöffnet, fehlt die Blockade ebenfalls. Wachheit und Mitarbeit mit dokumentieren."),
                    InfoBlock.TryIt("Klicken Sie auf »Abspielen« und beobachten Sie P3-O1 und P4-O2 bei »Augen auf« und »Augen zu«. Stellen Sie dann rechts unter »Provokation« auf »Keine (Ruhe-EEG)« zurück: Der Alpha-Rhythmus läuft ohne Unterbrechung durch.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterProvocation,
                .Title = "Hyperventilation: Warum und wie?",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 10, Montages.Ear, "Fz-A2", False, False, SignalPart.Alpha, SignalPart.Beta).WithProvocation(Provocation.HvNormal),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Bei der Hyperventilation (HV) atmet die Patientin oder der Patient einige Minuten lang tief und gleichmäßig, etwa 15 bis 30 Atemzüge pro Minute. Sie gehört neben der Fotostimulation zu den Standard-Provokationen: Sie kann epilepsietypische Potentiale und Anfälle hervorrufen, die im Ruhe-EEG fehlen – vor allem Absencen."),
                    InfoBlock.Para("Warum das wirkt: Durch das vertiefte Atmen wird mehr Kohlendioxid (CO₂) abgeatmet. Der CO₂-Gehalt im Blut sinkt (Hypokapnie), die Blutgefäße im Gehirn verengen sich, und das Blut wird basischer. Das EEG wird langsamer. Früher galt die schwächere Durchblutung als alleinige Ursache, das ist widerlegt. Heute nimmt man an, dass der CO₂-Mangel direkt auf Hirnstamm und Thalamus wirkt (DGKN)."),
                    InfoBlock.Subtitle("Durchführung"),
                    InfoBlock.Bullet("DGKN: 3 Minuten HV, danach mindestens 2 Minuten weiter ableiten. Der internationale Mindeststandard (IFCN/ILAE) verlangt mindestens 3 Minuten, die britische Leitlinie 3 bis 5 Minuten."),
                    InfoBlock.Bullet("Vorher erklären, kurz vormachen und nach Gegenanzeigen fragen (siehe Lektion »Kontraindikationen und Abbruch«). Die Person darf jederzeit aufhören."),
                    InfoBlock.Bullet("Beginn und Ende im EEG markieren, anfeuern und die Mitarbeit beurteilen. Die DGKN verlangt, die Qualität der HV zu dokumentieren (z. B. gut, mäßig, unzureichend). Kinder lassen sich gut mit einem Windrad anleiten."),
                    InfoBlock.Bullet("Die Fotostimulation kommt vor der HV oder frühestens 3 Minuten nach ihrem Ende (Kasteleijn-Nolst Trenité et al. 2012)."),
                    InfoBlock.Subtitle("Was die Reaktion beeinflusst"),
                    InfoBlock.Para("Wie stark das EEG reagiert, hängt ab vom **Alter** (Kinder und Jugendliche reagieren viel stärker als Erwachsene), von der **Mitarbeit** (wie tief und wie schnell geatmet wird), vom **Blutzucker** (nüchtern oder bei niedrigem Blutzucker stärker) und von der **Körperlage**."),
                    InfoBlock.Para("Hier ist die HV stark verkürzt: »HV Beginn« bei 2 s, »HV Ende« bei 42 s. Wie bei vielen Erwachsenen entsteht nur eine leichte, frontal betonte Verlangsamung (Fz, F3, F4), die sich danach zurückbildet. Hinten (O1, O2) schwankt die Kurve langsam im Atemtakt: Der Kopf bewegt sich bei jedem Atemzug auf der Unterlage – ein Artefakt."),
                    InfoBlock.Tip("Eine leichte, beidseits gleiche Verlangsamung, die sich nach der HV zurückbildet, ist normal. Auffällig sind epilepsietypische Potentiale, eine deutlich einseitige Verlangsamung oder ein Herd, der erst unter HV sichtbar wird."),
                    InfoBlock.TryIt("Blättern Sie mit den Pfeiltasten von Seite zu Seite und vergleichen Sie Fz-A2 vor, während und nach der HV. Stellen Sie danach unter »Provokation« »HV: deutliche Verlangsamung« ein.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterProvocation,
                .Title = "HV: deutliche Verlangsamung (Build-up)",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 15, Montages.Ear, "Fz-A2", False, False, SignalPart.Alpha, SignalPart.Beta).WithProvocation(Provocation.HvBuildUp),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Bei Kindern und Jugendlichen löst die HV oft eine ausgeprägte Verlangsamung aus: hohe, rhythmische Delta- und Theta-Wellen über beiden Seiten, die im Verlauf der HV immer größer und langsamer werden. Das nennt man Build-up. Meist ist es eine normale, altersgemäße Reaktion."),
                    InfoBlock.Bullet("Bei Erwachsenen ist die Verlangsamung meist schwächer und frontal betont, bei jüngeren Kindern oft hinten (okzipital) am stärksten. Hier sehen Sie die frontal betonte Form."),
                    InfoBlock.Bullet("Die Amplitude steht auf 15 µV/mm, damit die hohen Wellen nicht ineinanderlaufen. Eine solche Änderung im Protokoll vermerken."),
                    InfoBlock.Bullet("Für ausgebreitete Aktivität ist eine Referenzableitung günstig (hier zu den Ohren). In der Längsreihe wird sie kleiner, weil benachbarte Elektroden Ähnliches messen."),
                    InfoBlock.Warning("Bewusstsein prüfen: Auch ohne Spike-Wave kann während einer sehr hohen, rhythmischen Verlangsamung die Reaktion gestört sein. In einer Studie trat eine solche Verlangsamung bei etwa jedem dritten Kind zwischen 5 und 15 Jahren auf, und die meisten davon reagierten dabei verändert (Nasreddine et al. 2020). Deshalb während der HV ansprechen und antworten lassen."),
                    InfoBlock.Tip("Unauffällig ist die Verlangsamung, wenn sie beidseits gleich ist, keine epilepsietypischen Potentiale enthält und sich nach dem Ende der HV zurückbildet: bei Kindern meist in 30 bis 40 Sekunden, sonst innerhalb weniger Minuten (DGKN)."),
                    InfoBlock.Warning("Hält die Verlangsamung deutlich länger an, ist sie einseitig betont oder bei einem Erwachsenen sehr ausgeprägt, der Ärztin oder dem Arzt mitteilen. Ein niedriger Blutzucker verstärkt die Reaktion: nach der letzten Mahlzeit fragen und dokumentieren."),
                    InfoBlock.TryIt("Vergleichen Sie die Seite 30–40 s (Ende der HV) mit 50–60 s (Erholung). Wechseln Sie dann im Reiter »Ableitung« unter »Verschaltung« zur Längsreihe und vergleichen Sie die Größe der Wellen.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterProvocation,
                .Title = "HV: Eine Absence wird ausgelöst",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 20, Montages.Ear, "Fz-A2", False, False, SignalPart.Alpha, SignalPart.Beta).WithProvocation(Provocation.HvAbsence),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Die HV ist die wichtigste Provokation für Absencen, zum Beispiel bei der kindlichen Absence-Epilepsie. Bei etwa 80 % der unbehandelten Kinder lassen sich so epilepsietypische Potentiale auslösen (DGKN)."),
                    InfoBlock.Para("Ab 24 s erscheinen plötzlich generalisierte, regelmäßige Spike-Wave-Komplexe, etwa 3 pro Sekunde, frontal am höchsten. Beginn und Ende sind abrupt. Nach rund 9 Sekunden ist alles vorbei, und das EEG sieht sofort wieder aus wie vorher."),
                    InfoBlock.Bullet("Während der Absence hört die Person auf zu atmen: Die Atemschwankung hinten (O1, O2) setzt aus. Oft starrt sie vor sich hin, die Augenlider können flattern."),
                    InfoBlock.Bullet("Was die MTF tut: Sobald die Entladung beginnt, die Person mit Namen ansprechen und ein Merkwort nennen (hier »Pferd«). Nach dem Ende fragen, ob sie das Wort noch weiß. Wird es nicht erinnert, war das Bewusstsein gestört. So sieht es der internationale Mindeststandard vor (IFCN/ILAE): Ansprechen, Arme heben lassen, Wörter merken lassen, danach nachfragen."),
                    InfoBlock.Tip("Alles im EEG markieren – Beginn der Entladung, Merkwort, Antwort und was Sie sehen (Starren, Lidflattern, Atempause). Wenn möglich mit Video. Danach die Ärztin oder den Arzt informieren; ob die HV fortgesetzt wird, regelt der Standard Ihres Labors."),
                    InfoBlock.Warning("Hält eine Entladung ungewöhnlich lange an, folgen mehrere dicht aufeinander oder kommt es zu einem anderen Anfall, sofort ärztliche Hilfe holen (siehe Lektion »Notfall: Anfall während der Ableitung«)."),
                    InfoBlock.TryIt("Blättern Sie zur Seite 20–30 s. Wo beginnt die Entladung, und in welchen Kanälen ist sie am größten? Wechseln Sie in die Längsreihe: Woran erkennen Sie sie dort?")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterProvocation,
                .Title = "HV: Kontraindikationen und Abbruch",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 10, Montages.Ear, "Fz-A2", False, False, SignalPart.Alpha, SignalPart.Beta).WithProvocation(Provocation.HvNormal),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Die HV ist für die meisten Menschen harmlos. Sie belastet aber Kreislauf, Atmung und die Durchblutung des Gehirns. Vor jeder HV deshalb gezielt fragen und die Anforderung prüfen – der internationale Mindeststandard (IFCN/ILAE) empfiehlt eine Checkliste."),
                    InfoBlock.Subtitle("Keine HV, oder nur nach ärztlicher Entscheidung, bei"),
                    InfoBlock.Bullet("kürzlichem Schlaganfall, TIA oder Hirnblutung (IFCN/ILAE: in den letzten 3 Monaten; die britische Leitlinie nennt einen Schlaganfall in den letzten 12 Monaten)"),
                    InfoBlock.Bullet("Moyamoya-Erkrankung, hochgradigen Engstellen der Hirn- und Halsgefäße (DGKN) und Gefäßfehlbildungen im Gehirn, z. B. Aneurysmen"),
                    InfoBlock.Bullet("erhöhtem Hirndruck"),
                    InfoBlock.Bullet("Herzinfarkt, Herzrhythmusstörungen oder anderen schweren Herzerkrankungen"),
                    InfoBlock.Bullet("schweren Lungenerkrankungen, z. B. COPD mit Atemnot schon in Ruhe; bei Asthma nach Abwägung"),
                    InfoBlock.Bullet("Sichelzellkrankheit, auch bei Anlageträgern"),
                    InfoBlock.Bullet("Schwangerschaft"),
                    InfoBlock.Tip("Ob eine HV trotz Risiko sinnvoll ist, entscheidet die Ärztin oder der Arzt. Wird sie weggelassen oder gelingt sie nur schwach, den Grund im Protokoll vermerken."),
                    InfoBlock.Subtitle("Was dazugehört"),
                    InfoBlock.Para("Kribbeln um den Mund und in den Fingern und ein etwas schnellerer Puls sind typische Folgen der HV und allein kein Grund zum Abbruch (IFCN/ILAE, britische Leitlinie). Vorher ankündigen, damit niemand erschrickt."),
                    InfoBlock.Warning("HV sofort beenden, wenn die Person es möchte, bei Brustschmerz und bei Rhythmusstörungen oder auffälligen Veränderungen im EKG (britische Leitlinie), ebenso wenn ein Anfall beginnt. Dann normal und ruhig weiteratmen lassen, beruhigen, die Ableitung weiterlaufen lassen und die Ärztin oder den Arzt informieren."),
                    InfoBlock.Bullet("Für Atemnot, starke Benommenheit und verkrampfte Hände (Pfötchenstellung) nennen diese Leitlinien keine eigene Abbruchregel. Klären Sie vorab mit der Ärztin oder dem Arzt, was in Ihrem Labor gilt. Im Zweifel aufhören und nachfragen."),
                    InfoBlock.Bullet("Während der HV die Person nie allein lassen, beobachten und ansprechen. Das EKG läuft mit – ein Blick darauf gehört dazu."),
                    InfoBlock.TryIt("Ein Fall zum Durchdenken: Eine 70-jährige Patientin hatte vor sechs Wochen einen Schlaganfall. Was tun Sie? (Keine HV ohne ärztliche Entscheidung, Grund im Protokoll vermerken.)")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterProvocation,
                .Title = "Fotostimulation: Warum und wie?",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Excerpt, "P3-O1", False, False, SignalPart.Beta).WithProvocation(Provocation.PhoticDriving),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Bei der Fotostimulation (FS, auch Photostimulation) blitzt eine Lampe vor den Augen, in Serien mit fester Frequenz. Sie prüft, wie das Gehirn auf Lichtreize reagiert, und deckt eine Fotosensibilität auf: Bei manchen Menschen, vor allem mit generalisierten Epilepsien, lösen flackernde Lichtreize epilepsietypische Entladungen oder Anfälle aus."),
                    InfoBlock.Subtitle("Durchführung"),
                    InfoBlock.Bullet("Lampe mit rundem Reflektor etwa 30 cm vor dem Nasion, Raum gedämpft beleuchtet (europäisches Protokoll, Kasteleijn-Nolst Trenité et al. 2012)."),
                    InfoBlock.Bullet("DGKN: etwa 2 Minuten, mit auf- und absteigenden Blitzfrequenzen, typischerweise 1 bis 20 Hz. Das europäische Protokoll nutzt 1, 2, 8, 10, 15, 18, 20, 25, 40, 50 und 60 Hz, jede Serie 5 Sekunden mit 5 Sekunden Pause. Das Leitlinienbuch der DGKN nennt Serien von 4 bis 10 Sekunden mit mehr als 7 Sekunden Pause."),
                    InfoBlock.Bullet("Augen: Am stärksten provoziert der Augenschluss zu Beginn einer Serie, dann geschlossene, am wenigsten offene Augen. Im ausführlichen Protokoll wird jede Frequenz in allen drei Zuständen geprüft. Ist die Zeit knapp, wird nur zu Beginn jeder Serie das Schließen der Augen verlangt."),
                    InfoBlock.Bullet("Jede Serie mit ihrer Frequenz im EEG markieren. Die meisten Geräte tun das automatisch und zeigen die Blitze in einem eigenen Kanal."),
                    InfoBlock.Para("In dieser Aufnahme läuft auf jeder Seite eine Serie: 2, 8, 10, 15, 20 und 25 Hz, mit geschlossenen Augen. Die gelben Streifen zeigen die Blitze, oben steht die Frequenz. Der Alpha-Rhythmus ist der Übersicht halber ausgeschaltet."),
                    InfoBlock.Tip("Die FS kommt vor der HV oder frühestens 3 Minuten nach ihrem Ende (Kasteleijn-Nolst Trenité et al. 2012). Was bei der FS passiert, wird für jede Frequenz notiert – auch, wenn nichts passiert."),
                    InfoBlock.TryIt("Blättern Sie durch die Seiten und vergleichen Sie P3-O1 und P4-O2 bei den verschiedenen Frequenzen. Bei welcher Frequenz folgt der Hinterkopf dem Takt am deutlichsten?")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterProvocation,
                .Title = "Photic Driving: Das Gehirn folgt dem Takt",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Excerpt, "P3-O1", False, False, SignalPart.Beta).WithProvocation(Provocation.PhoticDriving),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Photic Driving (fotische Folgereaktion) heißt: Über dem Hinterkopf erscheinen rhythmische Wellen genau im Takt der Blitze. Jeder Blitz löst in der Sehrinde eine kleine Antwort aus. Folgen die Blitze schnell genug aufeinander, verschmelzen die Antworten zu einem Rhythmus mit der Frequenz der Blitze."),
                    InfoBlock.Bullet("Am deutlichsten ist es meist bei Frequenzen nahe dem eigenen Alpha-Rhythmus – hier bei 8 und 10 Hz. Bei sehr langsamen Blitzen (1–2 Hz) sieht man nur kleine Einzelantworten, bei hohen Frequenzen wird die Antwort kleiner."),
                    InfoBlock.Bullet("Das EEG kann auch einem Vielfachen oder einem Bruchteil der Blitzfrequenz folgen (Harmonische und Subharmonische). Das zeigt diese Simulation nicht."),
                    InfoBlock.Tip("Photic Driving ist eine normale Reaktion. Fehlt es, ist das ebenfalls kein krankhafter Befund."),
                    InfoBlock.Warning("Ein Seitenunterschied wird im Befund erwähnt, ist für sich allein aber selten bedeutsam (Coull und Pedley 1978). Und: Driving nicht mit Spikes verwechseln. Wellen, die genau im Blitztakt kommen, hinten liegen und mit der Serie enden, sind Driving."),
                    InfoBlock.TryIt("Schalten Sie im Reiter »Signal« Alpha dazu: Bei 10 Hz vermischen sich Alpha-Rhythmus und Driving. Wechseln Sie dann zur Ohrreferenz und vergleichen Sie O1-A1 mit O2-A2.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterProvocation,
                .Title = "Fotoparoxysmale Reaktion: sofort stoppen",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 15, Montages.Ear, "Fz-A2", False, False, SignalPart.Beta).WithProvocation(Provocation.PhotoParoxysmal),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Bei einer fotoparoxysmalen Reaktion (PPR) löst die Fotostimulation epilepsietypische Entladungen aus: Spikes, Polyspikes oder Spike-Wave-Komplexe. Hier beginnen sie in der 15-Hz-Serie bei etwa 33 s, generalisiert über beiden Seiten."),
                    InfoBlock.Warning("Blitze **sofort** stoppen, sobald epilepsietypische Potentiale auftreten (DGKN) – egal, ob sie von selbst aufhören oder nicht. Wer bei einer generalisierten Entladung weiterblitzt, riskiert einen generalisierten Anfall (Kasteleijn-Nolst Trenité et al. 2012). Hier wurde bei 33,6 s gestoppt (»FS gestoppt«); die Entladung endet kurz danach."),
                    InfoBlock.Bullet("Danach wird die Reihe nicht nach oben fortgesetzt. Im europäischen Protokoll beginnt man stattdessen bei 60 Hz und geht absteigend weiter (60, 50, 40, 25 Hz …), bis wieder eine generalisierte Reaktion auftritt. So erhält man den Frequenzbereich, in dem die Person fotosensibel ist. Hier bleibt das EEG bei 60 und 50 Hz ruhig."),
                    InfoBlock.Bullet("Die Person beobachten und testen: Ist sie ansprechbar? Zucken Augenlider, Gesicht oder Arme? Alles markieren, Video ist hilfreich."),
                    InfoBlock.Bullet("Bei bekannter Fotosensibilität kann eine erweiterte Testung folgen (z. B. Muster, Bildschirme, farbiges Licht) – nach ärztlicher Anordnung."),
                    InfoBlock.Tip("Auf den Hinterkopf beschränkte Spikes gelten als mildere Reaktion. Das europäische Protokoll nennt als Stoppgrund nur generalisierte Entladungen. Die DGKN macht diesen Unterschied nicht: Auch dann die Blitze stoppen, markieren und ärztlich klären, wie es weitergeht."),
                    InfoBlock.TryIt("Blättern Sie zur Seite 30–40 s. Wann beginnt die Entladung im Verhältnis zum Beginn der Serie, und wo ist sie am größten? Vergleichen Sie mit der Seite 40–50 s.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterProvocation,
                .Title = "Fotomyogene Reaktion: Muskeln, kein Anfall",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Excerpt, "Fp1-F3", False, False, SignalPart.Beta).WithProvocation(Provocation.PhotoMyogenic),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Die fotomyogene (auch fotomyoklonische) Reaktion entsteht nicht im Gehirn, sondern in den Muskeln um die Augen und an der Stirn: Sie zucken im Takt der Blitze. Im EEG erscheinen spitze Potentiale vorne (Fp1, Fp2, F7, F8), jeweils kurz nach jedem Blitz."),
                    InfoBlock.Bullet("Erkennungszeichen: vorne betont, streng an die Blitze gekoppelt, hört sofort mit der Serie auf, kein Feld über den ganzen Kopf. Oft sieht man die Lider zucken."),
                    InfoBlock.Bullet("Hinten (P3-O1, P4-O2) läuft gleichzeitig das normale Photic Driving."),
                    InfoBlock.Tip("Kein Grund, die Stimulation abzubrechen – aber nicht mit einer fotoparoxysmalen Reaktion verwechseln (IFCN/ILAE) und im Protokoll beschreiben. Die Lampe in 30 cm Abstand verringert diese Reaktion."),
                    InfoBlock.Warning("Ein niedriger HiCut (15 oder 20 Hz) macht aus den Muskelspitzen rundere Wellen, die wie Spikes aussehen können. Zur Beurteilung den HiCut auf 70 Hz lassen."),
                    InfoBlock.TryIt("Vergleichen Sie Fp1-F3 und P3-O1 während der 15-Hz-Serie (Seite 30–40 s). Stellen Sie danach unter »Provokation« die fotoparoxysmale Reaktion ein und vergleichen Sie: Wo liegt der Unterschied?")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterProvocation,
                .Title = "Fotostimulation: Kontraindikationen und Abbruch",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Excerpt, "P3-O1", False, False, SignalPart.Beta).WithProvocation(Provocation.PhoticDriving),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Für die Fotostimulation gibt es wenige feste Gegenanzeigen. Eine **Schwangerschaft** gilt als Kontraindikation (IFCN/ILAE), weil ein ausgelöster Anfall Mutter und Kind gefährden kann: dann nur nach Rücksprache mit der Ärztin oder dem Arzt stimulieren. Bei bekannter Fotosensibilität, nach einem durch Licht ausgelösten Anfall oder wenn die Person nicht mitarbeiten kann, entscheidet die Ärztin oder der Arzt, ob und wie stimuliert wird."),
                    InfoBlock.Bullet("Höher ist das Risiko für einen Anfall bei Menschen zwischen 10 und 20 Jahren, nach Schlafmangel, bei noch unbehandelter Epilepsie und nach früheren Anfällen durch Lichtreize. Ein Notfallmedikament sollte bereitliegen (Kasteleijn-Nolst Trenité et al. 2012)."),
                    InfoBlock.Bullet("Vorher fragen: Epilepsie bekannt? Anfälle durch Bildschirme, Flackerlicht oder Sonnenlicht durch Bäume? Schwangerschaft? Medikamente kürzlich geändert?"),
                    InfoBlock.Warning("Blitze sofort stoppen, wenn epilepsietypische Potentiale auftreten (DGKN), wenn ein Anfall beginnt (Zuckungen, Bewusstseinsstörung) oder wenn die Person nicht mehr möchte, z. B. wegen Übelkeit oder Kopfschmerz."),
                    InfoBlock.Bullet("Nicht abbrechen muss man bei Photic Driving oder einer fotomyogenen Reaktion – beides wird nur beschrieben."),
                    InfoBlock.Tip("Wie bei der HV die Person nie allein lassen, beobachten, ansprechen und alles im EEG markieren."),
                    InfoBlock.TryIt("Stellen Sie unter »Provokation« »FS: fotoparoxysmale Reaktion« ein, klicken Sie auf »Abspielen« und sagen Sie laut, an welcher Stelle Sie gestoppt hätten.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterProvocation,
                .Title = "Notfall: Anfall während der Ableitung",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 15, Montages.Ear, "Fz-A2", False, False, SignalPart.Beta).WithProvocation(Provocation.PhotoParoxysmal),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("HV und FS sollen epileptische Aktivität aufdecken – deshalb kann dabei auch ein Anfall auftreten. Wer ableitet, muss vorbereitet sein: den Notfallplan des Labors kennen, jederzeit Hilfe rufen können und die Notfallausrüstung griffbereit haben (z. B. Sauerstoff, Absaugung, Notfallmedikament nach ärztlicher Anordnung)."),
                    InfoBlock.Subtitle("Während des Anfalls"),
                    InfoBlock.Bullet("Ruhe bewahren, bei der Person bleiben, Hilfe rufen (Ärztin oder Arzt)."),
                    InfoBlock.Bullet("Provokation sofort beenden: Blitze aus, HV stoppen."),
                    InfoBlock.Bullet("Vor Verletzungen schützen: Gegenstände wegräumen, Kopf weich lagern, Liege sichern. Nicht festhalten und die Bewegungen nicht unterdrücken."),
                    InfoBlock.Bullet("Nichts zwischen die Zähne schieben, nichts zu essen oder zu trinken geben, bis die Person wieder ganz wach ist."),
                    InfoBlock.Bullet("Uhrzeit notieren und die Dauer messen. Die Ableitung weiterlaufen lassen – das EEG während des Anfalls ist wertvoll; wenn möglich mit Video."),
                    InfoBlock.Bullet("Ansprechen und testen (Name, Arme heben, Merkwort) und alles im EEG markieren."),
                    InfoBlock.Subtitle("Danach"),
                    InfoBlock.Bullet("Stabile Seitenlage, Atemwege frei halten, Atmung und Puls kontrollieren."),
                    InfoBlock.Bullet("Bei der Person bleiben, bis sie wieder voll orientiert ist; auf Verletzungen achten (z. B. Zungenbiss)."),
                    InfoBlock.Bullet("Dokumentieren: Beginn, Ablauf, Dauer, Testergebnisse und Maßnahmen."),
                    InfoBlock.Warning("Dauert ein Anfall länger als 5 Minuten oder folgen Anfälle aufeinander, ohne dass die Person dazwischen wieder zu sich kommt, ist das ein Status epilepticus – ein Notfall, der sofort ärztlich mit Medikamenten behandelt wird (ILAE, Trinka et al. 2015). Sofortige ärztliche Hilfe auch, wenn die Person nach dem Anfall schlecht atmet oder nicht wieder wach wird, wenn sie sich verletzt hat, wenn es ihr erster Anfall ist oder wenn sie schwanger ist (CDC, Erste Hilfe bei Anfällen). Ist keine Ärztin und kein Arzt da: Notruf 112."),
                    InfoBlock.Para("Bei der HV kann es auch zu einer Ohnmacht oder zu einer Hyperventilationstetanie kommen: Durch das Abatmen von CO₂ sinkt das freie Calcium im Blut, Nerven und Muskeln werden übererregbar. Erst kribbelt es um den Mund und in den Fingern, dann verkrampfen sich Hände und Füße (Pfötchenstellung). Das ist kein epileptischer Anfall, das Bewusstsein bleibt erhalten. HV beenden, beruhigen und ruhig und normal atmen lassen; bei drohender Ohnmacht flach lagern."),
                    InfoBlock.Tip("Diese Lektion ersetzt keine Notfallschulung. Maßgeblich sind der Notfallplan Ihres Labors und die Anweisungen der Ärztin oder des Arztes."),
                    InfoBlock.TryIt("Gehen Sie den Ablauf für diese Aufnahme im Kopf durch: Wann stoppen Sie die Blitze, wen rufen Sie, was markieren und was dokumentieren Sie?")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterPractice,
                .Title = "Die Amplitude (Empfindlichkeit)",
                .RightTab = Lesson.TabDevice,
                .Preset = Preset(0.3, 70, False, False, 7, Montages.Excerpt, "P3-O1", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Theta),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Die Amplitude (Empfindlichkeit) bestimmt, wie groß die Kurven gezeichnet werden. Sie wird in µV/mm angegeben: wie viele Mikrovolt nötig sind, damit die Kurve 1 mm ausschlägt."),
                    InfoBlock.Tip("Umgekehrte Logik: **kleinere** Zahl = **größere** Kurven.  Bei 7 µV/mm ist eine 70-µV-Welle 1 cm hoch, bei 3 µV/mm schon etwa 2,3 cm."),
                    InfoBlock.Para("Wichtig: Die Amplitude ist **kein** Filter. Das Signal selbst bleibt gleich, nur die Darstellung ändert sich. Deshalb verändert sich die Frequenz-Ansicht nicht."),
                    InfoBlock.Warning("Zu klein dargestellt (große Zahl): niedrige Aktivität wird übersehen. Zu groß dargestellt: Kurven überlappen und werden unlesbar."),
                    InfoBlock.Para("Hinweis: Wie groß ein Millimeter am Bildschirm wirklich ist, hängt von den Monitor-Einstellungen ab."),
                    InfoBlock.Para("Die Amplitude gilt für die EEG-Kanäle. Das EKG ist viel größer und hat deshalb eine eigene Einstellung, die neben dem Kanalnamen steht (hier 70 µV/mm): Ein Klick auf die EKG-Kurve zeichnet sie größer, ein Rechtsklick kleiner."),
                    InfoBlock.TryIt("Ändern Sie die Amplitude mit den Schaltflächen – und + (oder den Tasten + und − auf der Tastatur) und beobachten Sie den Eichbalken unten rechts im EEG. Das EKG bleibt dabei gleich groß. Klicken Sie dann auf die EKG-Kurve.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterPractice,
                .Title = "Augenbewegungen und Kauen erkennen",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 10, Montages.Longitudinal, "F7-T3", False, False, SignalPart.Beta, SignalPart.Theta, SignalPart.EyeMovement, SignalPart.Chewing),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Auch die Augen und die Kaumuskeln erzeugen Spannungen, die das EEG stören. Beide erkennt man an ihrer typischen Verteilung über den Kopf."),
                    InfoBlock.Subtitle("Seitliche Augenbewegungen"),
                    InfoBlock.Bullet("Das Auge ist ein kleiner elektrischer Dipol: Die Hornhaut ist positiv gegenüber der Netzhaut. Schaut die Person nach links, kommt die Hornhaut näher an F7 (positiv) und entfernt sich von F8 (negativ). Beim Blick nach rechts ist es umgekehrt."),
                    InfoBlock.Bullet("Links und rechts schlagen deshalb immer gegensinnig aus. In der Längsreihe zeigen Fp1-F7 und F7-T3 eine Phasenumkehr bei F7, rechts spiegelbildlich bei F8."),
                    InfoBlock.Bullet("Die Ausschläge sind kastenförmig: Der Blick springt und bleibt dann stehen. Der LowCut lässt die Stufen langsam zur Grundlinie zurücklaufen."),
                    InfoBlock.Warning("Verwechslungsgefahr: Eine Augenbewegung kann wie ein Herd mit Phasenumkehr bei F7 aussehen. Das Erkennungszeichen ist die gleichzeitige, entgegengesetzte Auslenkung auf der anderen Seite bei F8."),
                    InfoBlock.Subtitle("Kauen"),
                    InfoBlock.Bullet("Kauen erzeugt kurze Schübe von Muskelaktivität im Kaurhythmus, etwa 1- bis 2-mal pro Sekunde, temporal am stärksten (T3, T4, F7, F8)."),
                    InfoBlock.Bullet("Abhilfe: Kaugummi vor der Ableitung herausnehmen lassen, Mund leicht öffnen, Kiefer entspannen."),
                    InfoBlock.Tip("Augenbewegungen und Kauen im EEG markieren (z. B. »Blick nach links«, »kaut«). Bei unklaren Kurven die Person beobachten – oft klärt ein Blick zur Patientin oder zum Patienten die Frage."),
                    InfoBlock.TryIt("Schalten Sie im Reiter »Signal« »Kauen« aus und betrachten Sie nur die Augenbewegungen: Vergleichen Sie Fp1-F7 mit F7-T3 und dann mit der rechten Seite (Fp2-F8, F8-T4). Wechseln Sie danach zur Ohrreferenz.")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterPractice,
                .Title = "Pulsartefakt und Kabelbewegung",
                .RightTab = Lesson.TabSignal,
                .Preset = Preset(0.3, 70, False, False, 10, Montages.Longitudinal, "F8-T4", False, False, SignalPart.Beta, SignalPart.Theta, SignalPart.Ecg, SignalPart.Pulse, SignalPart.CableMove),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Zwei weitere Störungen mit eindeutigem Erkennungszeichen: das Pulsartefakt und die Kabelbewegung."),
                    InfoBlock.Subtitle("Pulsartefakt"),
                    InfoBlock.Bullet("Liegt eine Elektrode über einer Schlagader, bewegt sie sich bei jedem Pulsschlag ein wenig. Es entstehen langsame, gleichförmige Wellen genau im Herzrhythmus, jeweils etwas nach der R-Zacke im EKG – so lange braucht die Pulswelle bis zum Kopf."),
                    InfoBlock.Bullet("Hier liegt T4 über einer Schlagader. Betroffen sind nur F8-T4 und T4-T6, spiegelbildlich."),
                    InfoBlock.Tip("Das Erkennungszeichen ist der Vergleich mit dem EKG-Kanal: Jede Welle folgt einer R-Zacke im gleichen Abstand. Abhilfe: die Elektrode leicht versetzen."),
                    InfoBlock.Warning("Rhythmische Pulswellen können wie ein Delta-Herd an einer Elektrode aussehen. Immer prüfen: Kommt die Welle im Takt des EKG? Bleibt sie auf eine Elektrode beschränkt?"),
                    InfoBlock.Subtitle("Kabelbewegung"),
                    InfoBlock.Bullet("Werden Elektrodenkabel bewegt – durch Kopfbewegung, Berührung oder frei schwingende Kabel –, entstehen große, unregelmäßige Ausschläge in den Kanälen der betroffenen Elektroden, hier P3, O1 und T5. Sie haben kein Feld und keine sinnvolle Verteilung über den Kopf."),
                    InfoBlock.Tip("Kabel bündeln, nicht frei hängen lassen und am Kopf oder an der Kleidung fixieren; die Person bequem lagern. Bewegungen im EEG markieren."),
                    InfoBlock.TryIt("Schalten Sie im Reiter »Gerät« den EKG-Filter ein und beobachten Sie F8-T4: Ein Teil der Pulswelle wird mit abgezogen, weil sie im Herztakt kommt – die Ursache bleibt. Schalten Sie dann im Reiter »Signal« das Pulsartefakt aus: Welche Kanäle zeigen noch die Kabelbewegung?")
                }})

            L.Add(New Lesson With {
                .Chapter = ChapterPractice,
                .Title = "Alles zusammen: Ihre Einstellung",
                .RightTab = Lesson.TabDevice,
                .Preset = Preset(0, 0, False, False, 7, Montages.Excerpt, "Fp1-F3", False, False, SignalPart.Alpha, SignalPart.Beta, SignalPart.Theta, SignalPart.Sweat, SignalPart.Emg, SignalPart.Hum, SignalPart.Ecg).WithImpedance("P4", 15),
                .Blocks = New List(Of InfoBlock) From {
                    InfoBlock.Para("Im Alltag kommen Störungen selten allein. Hier sind fast alle typischen Artefakte gleichzeitig eingeschaltet – und alle Filter stehen auf **aus**."),
                    InfoBlock.Para("Empfehlungen der DGKN für das Routine-EEG von Erwachsenen:"),
                    InfoBlock.Bullet("Impedanzen: unter 10 kΩ und möglichst gleichmäßig, nicht unter 1 kΩ; Impedanztest mit aufzeichnen"),
                    InfoBlock.Bullet("LowCut: höchstens 0,5 Hz, entspricht TC 0,3 s"),
                    InfoBlock.Bullet("HiCut: mindestens 70 Hz"),
                    InfoBlock.Bullet("50-Hz-Filter: nicht routinemäßig, nur vorübergehend im Ausnahmefall"),
                    InfoBlock.Bullet("EKG: wird immer mit aufgezeichnet; EKG-Filter nur bei Bedarf"),
                    InfoBlock.Bullet("Verschaltung: mindestens 18 Kanäle; jeder Befund wird bipolar **und** in einer Referenzableitung betrachtet"),
                    InfoBlock.Bullet("Amplitude: 5–10 µV/mm, üblich 7 µV/mm (= 70 µV/cm). Bei Kindern gelten laut DGKN dieselben Geräte- und Darstellungseinstellungen wie bei Erwachsenen."),
                    InfoBlock.Para("Bei digitalen Geräten werden Filter, Verschaltung, Amplitude und Zeitachse rechnerisch angewendet und können bei der Auswertung nachträglich geändert werden. Bitte immer an die Standards Ihres Labors halten."),
                    InfoBlock.TryIt("Beheben Sie zuerst, was sich an der Ursache beheben lässt (Kopfschema im Reiter »Ableitung« unter »Impedanzen«!). Finden Sie dann die beste Einstellung, sodass Alpha gut erkennbar ist und die Störungen möglichst verschwinden. Prüfen Sie danach mit »Rohsignal grau unterlegen«, was Sie verändert haben."),
                    InfoBlock.Tip("Goldene Regel: So wenig filtern wie möglich, so viel wie nötig. Zuerst die Ursache beheben (Elektroden, Entspannung, Raum) – und jede Filteränderung dokumentieren.")
                }})

            Return L
        End Function

    End Module

End Namespace
