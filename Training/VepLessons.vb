Option Strict On

Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    Public NotInheritable Class VepLesson
        Public Property Chapter As String = ""
        Public Property Title As String = ""
        Public Property Blocks As New List(Of InfoBlock)
        Public Property Preset As VepSettings
        ''' <summary>Reiter der rechten Leiste (siehe <see cref="Lesson"/>).</summary>
        Public Property RightTab As Integer
        ''' <summary>Punkt im Bild, der zu Beginn erklärt wird.</summary>
        Public Property PointKey As String = "A"
    End Class

    ''' <summary>
    ''' Lektionen zu den VEP: erst das Mitteln, dann Elektroden und Kurve, danach Raum, Monitor und Mitarbeit,
    ''' eigene Normwerte und zuletzt die Befunde. Zahlen nach der DGKN, sonst nach Lehrbuch (Milnik, Baum).
    ''' </summary>
    Public Module VepLessons

        Public Const ChapterAverage As String = "Aus Rauschen wird Antwort"
        Public Const ChapterRecord As String = "VEP ableiten"
        Public Const ChapterRoom As String = "Raum und Monitor"
        Public Const ChapterPerson As String = "Auge und Mitarbeit"
        Public Const ChapterNorm As String = "Eigene Normwerte"
        Public Const ChapterFindings As String = "Befunde erkennen"

        Private Function Preset(Optional edit As Action(Of VepSettings) = Nothing) As VepSettings
            Dim s As New VepSettings()
            If edit IsNot Nothing Then edit(s)
            Return s
        End Function

        Private Function Make(chapter As String, title As String, tab As Integer, point As String, preset As VepSettings, ParamArray blocks As InfoBlock()) As VepLesson
            Return New VepLesson With {.Chapter = chapter, .Title = title, .RightTab = tab, .PointKey = point, .Preset = preset, .Blocks = blocks.ToList()}
        End Function

        Public Function Create() As List(Of VepLesson)
            Dim L As New List(Of VepLesson)

            ' ---------- 1. Mitteln ----------
            L.Add(Make(ChapterAverage, "Was sind evozierte Potentiale?", Lesson.TabLead, "2", Preset(),
                InfoBlock.Para("Ein Reiz löst im Gehirn eine kleine elektrische Antwort aus. Diese Antwort heißt **evoziertes Potential (EP)**. Man reizt das Auge, das Ohr oder einen Nerv und misst, wann die Antwort ankommt."),
                InfoBlock.Bullet("**VEP:** visuell, über das Auge"),
                InfoBlock.Bullet("**AEP:** akustisch, über das Ohr"),
                InfoBlock.Bullet("**SEP:** somatosensibel, über einen Nerv an Arm oder Bein"),
                InfoBlock.Para("Hier geht es um das **VEP**. Die Person schaut auf ein Schachbrett. Schwarz und Weiß tauschen immer wieder den Platz. Etwa 100 ms nach jedem Wechsel antwortet die Sehrinde am Hinterkopf."),
                InfoBlock.Tip("Die **Latenz** ist der wichtigste Wert. Sie zeigt, wie schnell die Sehbahn leitet, und ist viel zuverlässiger als die Größe oder die Form der Antwort (DGKN)."),
                InfoBlock.TryIt("Klicken Sie im Bild nacheinander auf die Punkte. Darunter steht, worauf es dort ankommt.")))

            L.Add(Make(ChapterAverage, "Mitteln: Die Antwort steckt im Rauschen", Lesson.TabDevice, "A", Preset(Sub(s) s.Averages = 1),
                InfoBlock.Para("Das laufende EEG ist größer als die Antwort. Nach einem einzigen Reiz ist nichts zu erkennen."),
                InfoBlock.Para("Das Gerät reizt deshalb viele Male und bildet den Mittelwert. Die Antwort kommt immer zur selben Zeit und bleibt. Das EEG ist jedes Mal anders und hebt sich auf."),
                InfoBlock.Bullet("Beim VEP genügen meist **50 bis 100** Mittelungen (DGKN)."),
                InfoBlock.Bullet("Vierfache Zahl, halbes Rauschen. Irgendwann lohnt sich mehr nicht, denn die Person wird müde."),
                InfoBlock.Bullet("Große Störungen, etwa durch eine Bewegung, mitteln sich schlecht weg. Das Gerät lässt solche Durchgänge aus, wenn eine Schwelle eingestellt ist (**Reject**)."),
                InfoBlock.TryIt("Erhöhen Sie rechts im Reiter »Gerät« die Mittelungen Schritt für Schritt. Ab wann erkennen Sie den großen Ausschlag nach unten?")))

            L.Add(Make(ChapterAverage, "Zweimal messen", Lesson.TabDevice, "A", Preset(Sub(s) s.Averages = 25),
                InfoBlock.Para("Jedes Auge wird mindestens **zweimal** gemessen. Beide Durchgänge liegen hier übereinander. Decken sie sich, ist die Antwort echt. Das heißt **reproduziert**."),
                InfoBlock.Bullet("Die Latenz der P100 darf um höchstens **3 ms** abweichen (DGKN)."),
                InfoBlock.Bullet("Die Amplitude darf um höchstens **20 %** abweichen (DGKN)."),
                InfoBlock.Warning("Mit nur 25 Mittelungen weichen die Durchgänge hier zu stark voneinander ab. Solche Kurven darf man nicht auswerten."),
                InfoBlock.TryIt("Stellen Sie 100 Mittelungen ein und vergleichen Sie unten in der Tabelle den Abstand der Durchgänge.")))

            L.Add(Make(ChapterAverage, "Warum 1,7 Reize je Sekunde?", Lesson.TabDevice, "2", Preset(Sub(s)
                                                                                                    s.Rate = 2
                                                                                                    s.Impedance = 5
                                                                                                End Sub),
                InfoBlock.Para("Die Netzspannung schwingt 50-mal je Sekunde. Bei genau 2 Reizen je Sekunde fällt jeder Reiz auf dieselbe Stelle dieser Schwingung. Das Brummen kommt dann immer gleich und mittelt sich **nicht** weg."),
                InfoBlock.Para("Bei einer ungeraden Zahl wie **1,7** trifft jeder Reiz eine andere Stelle. Das Brummen verschwindet im Mittelwert."),
                InfoBlock.Bullet("Die DGKN empfiehlt 1 bis 2 Reize je Sekunde, zum Beispiel 1,7."),
                InfoBlock.Bullet("Gezählt wird hier jeder Wechsel. Manche Geräte zählen den ganzen Zyklus von Schwarz über Weiß zurück zu Schwarz. Dann ist die Zahl nur halb so groß."),
                InfoBlock.Bullet("Bei sehr schnellen Reizen laufen die Antworten ineinander. N75 und P100 sind dann nicht mehr zu trennen."),
                InfoBlock.Warning("Den Sperrfilter (50 Hz) nicht verwenden. Er verformt die Antwort. Besser die Störquelle suchen."),
                InfoBlock.TryIt("Wechseln Sie rechts die Reizfrequenz von 2,0 auf 1,7 und dann auf 8,3 je Sekunde.")))

            ' ---------- 2. Ableiten ----------
            L.Add(Make(ChapterRecord, "Drei Elektroden", Lesson.TabLead, "A", Preset(),
                InfoBlock.Para("Die Sehrinde liegt am Hinterkopf. Dort wird abgeleitet."),
                InfoBlock.Bullet("**Oz (−), aktiv:** in der Mitte über der Sehrinde, 3 bis 5 cm über dem Inion."),
                InfoBlock.Bullet("**Fz (+), Referenz:** vorn in der Mitte. Möglich sind auch die verbundenen Ohren."),
                InfoBlock.Bullet("**Cz, Erde:** auf dem Scheitel."),
                InfoBlock.Tip("Negativ zeigt nach oben. Die P100 ist **positiv**, sie schlägt also nach **unten** aus (DGKN). Manche Geräte und der internationale ISCEV-Standard zeigen es umgekehrt."),
                InfoBlock.Warning("Alle Übergangswiderstände unter 5 kΩ und möglichst gleich. Sonst lässt sich eine fehlende Antwort nicht sicher deuten."),
                InfoBlock.Para("Mit O1, Oz und O2 zugleich lassen sich ungewöhnliche Formen besser beurteilen. NeuroSim zeigt die Standardableitung mit einem Kanal."),
                InfoBlock.TryIt("Erhöhen Sie rechts den Übergangswiderstand auf über 5 kΩ. Was passiert mit der Kurve?")))

            L.Add(Make(ChapterRecord, "N75, P100 und N145", Lesson.TabDevice, "A", Preset(Sub(s) s.Markers = {New Double?() {Nothing, 122}, New Double?() {Nothing, Nothing}}),
                InfoBlock.Para("Das VEP hat drei Gipfel. Der Buchstabe nennt die Richtung, die Zahl die ungefähre Zeit in ms:"),
                InfoBlock.Bullet("**N75:** kleiner Ausschlag nach oben"),
                InfoBlock.Bullet("**P100:** großer Ausschlag nach unten, der wichtigste Gipfel"),
                InfoBlock.Bullet("**N145:** wieder nach oben"),
                InfoBlock.Para("Der Marker P100 gehört auf den **tiefsten Punkt**. Die Amplitude wird von N75 bis P100 gemessen."),
                InfoBlock.Tip("Ausgewertet werden Latenz, Amplitude und Form der P100, immer im Vergleich beider Augen."),
                InfoBlock.TryIt("Beim rechten Auge sitzt der Marker P100 zu spät. Ziehen Sie ihn auf den tiefsten Punkt. Genauer geht es mit den Tasten ← und →.")))

            L.Add(Make(ChapterRecord, "Filter: keine Kosmetik", Lesson.TabDevice, "A", Preset(Sub(s) s.HighCut = 30),
                InfoBlock.Para("Filter unterdrücken Störungen, verändern aber auch die Antwort. Die DGKN nennt für den Hochpass höchstens **0,5 Hz** und für den Tiefpass mindestens **100 Hz**."),
                InfoBlock.Para("Hier steht der Tiefpass auf 30 Hz. Die Kurve sieht schön glatt aus, aber die P100 ist nach hinten gerutscht."),
                InfoBlock.Warning("Eine schöne Kurve ist noch keine richtige Kurve. Filter nie verstellen, um das Bild zu verbessern, und nie zwischen Normwerten und Untersuchung wechseln."),
                InfoBlock.TryIt("Merken Sie sich die P100 und stellen Sie den Tiefpass auf 100 Hz. Um wie viele ms ändert sie sich?")))

            ' ---------- 3. Raum und Monitor ----------
            L.Add(Make(ChapterRoom, "Der Raum", Lesson.TabLead, "3", Preset(Sub(s) s.Room = VepRoom.Bright),
                InfoBlock.Para("Beim VEP gehört der Raum zum Messgerät. Licht im Raum fällt auf den Monitor und hellt die schwarzen Karos auf. Der Kontrast sinkt, die P100 kommt später und wird kleiner."),
                InfoBlock.Bullet("Leicht abgedunkelt, aber **nicht völlig dunkel** (DGKN)."),
                InfoBlock.Bullet("Bei jeder Untersuchung **gleich hell**. Tageslicht aussperren."),
                InfoBlock.Bullet("Ruhig. Kein zweiter Bildschirm im Blickfeld."),
                InfoBlock.Bullet("Aufrecht und bequem sitzen, Kopf angelehnt, damit der Nacken locker bleibt."),
                InfoBlock.TryIt("Dunkeln Sie den Raum rechts ab. Beobachten Sie das Bild und die P100.")))

            L.Add(Make(ChapterRoom, "Abstand und Karogröße", Lesson.TabLead, "2", Preset(Sub(s) s.DistanceCm = 65),
                InfoBlock.Para("Entscheidend ist nicht, wie groß ein Karo auf dem Monitor ist, sondern unter welchem **Winkel** das Auge es sieht. Er wird in Bogenminuten angegeben, 60 davon sind ein Grad."),
                InfoBlock.Tip("**Abstand = Kantenlänge geteilt durch tan(Sehwinkel).** Für 50 Bogenminuten: 1,5 cm geteilt durch 0,01455 ergibt rund 103 cm."),
                InfoBlock.Para("Als Standard nennt die DGKN 100 cm Abstand, Karos von 15 × 15 mm und ein Reizfeld von 15 × 12 Grad."),
                InfoBlock.Bullet("**Zu nah:** Die Karos wirken größer, die P100 kommt früher."),
                InfoBlock.Bullet("**Zu weit:** Die Karos wirken kleiner, die P100 kommt später."),
                InfoBlock.Bullet("**Kleine Karos (15 Bogenminuten)** prüfen vor allem die Stelle des schärfsten Sehens. Ihre P100 kommt später, sie haben eigene Grenzwerte."),
                InfoBlock.Warning("Den Abstand vom **Auge** zum Monitor messen, nicht von der Stuhllehne. Und während der Messung nachprüfen: Viele rutschen nach vorn."),
                InfoBlock.TryIt("Stellen Sie rechts den Abstand auf 100 cm. Wählen Sie dann 10 mm Kantenlänge und suchen Sie den passenden Abstand.")))

            L.Add(Make(ChapterRoom, "Kontrast und Helligkeit", Lesson.TabDevice, "2", Preset(Sub(s) s.Contrast = 40),
                InfoBlock.Para("Das Auge reagiert auf den Unterschied zwischen Schwarz und Weiß. Sinkt der **Kontrast**, kommt die P100 später und wird kleiner."),
                InfoBlock.Bullet("Kontrast und Helligkeit fest einstellen und die Einstellung sichern."),
                InfoBlock.Bullet("Automatische Helligkeit und dynamischen Kontrast ausschalten."),
                InfoBlock.Bullet("Regelmäßig prüfen, denn Monitore werden mit dem Alter dunkler."),
                InfoBlock.Tip("Der internationale ISCEV-Standard verlangt mindestens 80 % Kontrast und im Mittel etwa 50 cd/m² Leuchtdichte."),
                InfoBlock.TryIt("Drehen Sie den Kontrast langsam auf 100 %. Wie ändern sich Latenz und Amplitude?")))

            ' ---------- 4. Auge und Mitarbeit ----------
            L.Add(Make(ChapterPerson, "Jedes Auge für sich", Lesson.TabLead, "1", Preset(Sub(s)
                                                                                             s.Patched = False
                                                                                             s.Finding = VepFinding.Demyelination
                                                                                         End Sub),
                InfoBlock.Para("Jedes Auge wird **einzeln** gereizt, das andere ist vollständig abgedeckt. Nur so lassen sich beide Sehnerven vergleichen."),
                InfoBlock.Para("Hier fehlt die Augenklappe. Diese Person hatte rechts eine Sehnervenentzündung. Trotzdem sehen beide Kurven fast gleich aus, denn das gesunde linke Auge sieht immer mit."),
                InfoBlock.Tip("Hinter den Augen liegt die **Sehnervenkreuzung**. Dort wechselt etwa die Hälfte der Fasern die Seite. Ist nur ein Auge auffällig, spricht das für einen Schaden vor der Kreuzung, im Sehnerv oder im Auge. Für die Sehbahn dahinter reizt man nur ein halbes Bildfeld und leitet zusätzlich seitlich ab."),
                InfoBlock.Bullet("Die Klappe muss dicht sitzen. Beide Augen bleiben darunter offen."),
                InfoBlock.Bullet("Sie darf keine Elektrode und kein Kabel verschieben."),
                InfoBlock.Bullet("Vorher nach Augenkrankheiten fragen und die **Sehschärfe** beider Augen notieren. Sie soll mindestens 0,3 betragen (DGKN)."),
                InfoBlock.TryIt("Decken Sie rechts das andere Auge ab. Was wird jetzt sichtbar?")))

            L.Add(Make(ChapterPerson, "Brille und Pupille", Lesson.TabLead, "1", Preset(Sub(s) s.Glasses = False),
                InfoBlock.Para("Ein unscharfes Muster ist ein schwacher Reiz. Wer eine Brille braucht, trägt sie auch beim VEP."),
                InfoBlock.Bullet("Immer fragen: Brauchen Sie eine Brille oder Kontaktlinsen?"),
                InfoBlock.Bullet("Keine getönten Gläser oder Linsen, sie senken den Kontrast."),
                InfoBlock.Bullet("**Enge Pupillen:** P100 bis zu 12 ms später. **Weite Pupillen:** bis zu 10 ms früher (Milnik)."),
                InfoBlock.Warning("Nach Augentropfen, die die Pupille erweitern, die Untersuchung verschieben."),
                InfoBlock.TryIt("Setzen Sie der Person rechts die Brille auf. Prüfen Sie danach enge und weite Pupillen.")))

            L.Add(Make(ChapterPerson, "Der Blick auf den Fixpunkt", Lesson.TabLead, "1", Preset(Sub(s) s.Gaze = VepGaze.Wandering),
                InfoBlock.Para("Die Person muss die ganze Zeit auf den **Punkt in der Mitte** schauen. Schweift der Blick ab, kommt die P100 später, wird kleiner und ist jedes Mal anders. Wer vorbeischaut, hat gar keine Antwort."),
                InfoBlock.Bullet("So sitzen, dass Sie die Augen der Person ständig sehen."),
                InfoBlock.Bullet("Den Monitor auf **Augenhöhe** stellen. Wer nach unten schauen muss, bekommt eine umgekehrte Kurve."),
                InfoBlock.Bullet("Ansprechen, Musterwechsel mitzählen lassen, Pausen machen."),
                InfoBlock.Bullet("Wer den Punkt nicht halten kann, etwa ein Säugling, wird mit Blitzen gereizt. Das **Blitz-VEP** schwankt stark und zeigt nur grob, ob eine Antwort ankommt."),
                InfoBlock.Tip("Der häufigste Fehler beim VEP: Eine fehlende Antwort wird als Krankheit gedeutet, dabei hat die Person nicht hingeschaut (DGKN)."),
                InfoBlock.TryIt("Probieren Sie rechts alle vier Blickrichtungen aus und vergleichen Sie die Kurven.")))

            ' ---------- 5. Normwerte ----------
            L.Add(Make(ChapterNorm, "Warum jedes Labor eigene Normwerte braucht", Lesson.TabSignal, "2", Preset(Sub(s) s.LagCorrected = False),
                InfoBlock.Para("Raum, Monitor, Abstand, Karogröße und Filter sind in jedem Labor etwas anders. Alles verschiebt die P100. Ein Grenzwert aus dem Buch gilt deshalb nur unter den Bedingungen aus dem Buch."),
                InfoBlock.Para("In diesem Labor steht ein Flachbildschirm, der das Bild einige ms zu spät zeigt. Diese Person ist gesund, liegt aber mit beiden Augen schon nahe an der Grenze aus dem Lehrbuch."),
                InfoBlock.Tip("Die DGKN empfiehlt: veröffentlichte Normwerte auswählen, deren Bedingungen übernehmen und an **mindestens 10 gesunden Personen** nachprüfen. Weichen die Ergebnisse ab, braucht das Labor eine eigene, größere Gruppe."),
                InfoBlock.TryIt("Klicken Sie rechts auf »Normwerte ermitteln«. Wie ändern sich die Grenzwerte in der Tabelle?")))

            L.Add(Make(ChapterNorm, "Vom Mittelwert zur Grenze", Lesson.TabSignal, "2",
                Preset(Sub(s) s.Norm = VepSimulator.CollectNorm(s, 10)),
                InfoBlock.Para("Auch gesunde Menschen unterscheiden sich. Die **Standardabweichung (SD)** sagt, wie stark. Die Grenze liegt so weit über dem Mittelwert, dass fast alle Gesunden darunter bleiben."),
                InfoBlock.Tip("**Grenze = Mittelwert + 2,5 × Standardabweichung.** Beispiel: 102 + 2,5 × 4,8 = 114 ms."),
                InfoBlock.Bullet("Enge Grenze: Mehr Gesunde gelten fälschlich als auffällig."),
                InfoBlock.Bullet("Weite Grenze: Mehr Kranke werden übersehen."),
                InfoBlock.Bullet("Im höheren Alter kommt die P100 einige ms später. Die Gruppe soll im Alter zu den Untersuchten passen."),
                InfoBlock.Bullet("Kleine Gruppen schwanken stark. Für eigene Normwerte nennt Milnik mindestens 30 Personen."),
                InfoBlock.Warning("Eigene Normwerte gelten nur, solange nichts verändert wird. Neuer Monitor, anderer Abstand oder anderer Filter: neu messen."),
                InfoBlock.TryIt("Ermitteln Sie die Normwerte mit 10, 20 und 40 Personen und vergleichen Sie die Grenze. Ändern Sie danach im Reiter »Ableitung« den Abstand.")))

            ' ---------- 6. Befunde ----------
            L.Add(Make(ChapterFindings, "Nach einer Sehnervenentzündung", Lesson.TabSignal, "1", Preset(Sub(s) s.Finding = VepFinding.Demyelination),
                InfoBlock.Para("Bei einer Entzündung des Sehnervs leidet die Markscheide. Oft sieht die Person nach einigen Wochen wieder gut. Die Leitung bleibt aber häufig langsam."),
                InfoBlock.Bullet("Die P100 des betroffenen Auges kommt **deutlich zu spät**."),
                InfoBlock.Bullet("Die Form ist gut erhalten."),
                InfoBlock.Bullet("Der Seitenunterschied ist besonders empfindlich: Mehr als 8 ms sind auffällig, auch wenn beide Augen einzeln noch in der Norm liegen (Milnik)."),
                InfoBlock.Tip("Deshalb hilft das VEP bei der Frage nach **Multipler Sklerose**. Es zeigt auch alte Schäden, von denen die Person nichts bemerkt hat."),
                InfoBlock.Warning("Eine späte P100 beweist keine bestimmte Krankheit. Auch Augenleiden, Druck auf den Sehnerv oder Stoffwechselkrankheiten kommen infrage."),
                InfoBlock.TryIt("Vergleichen Sie beide Augen. Nehmen Sie dann im Reiter »Ableitung« die Augenklappe weg.")))

            L.Add(Make(ChapterFindings, "Keine Antwort", Lesson.TabSignal, "1", Preset(Sub(s) s.Finding = VepFinding.Loss),
                InfoBlock.Para("Vom rechten Auge ist keine Antwort zu sehen. Bevor man von einem Ausfall spricht, muss man einen Fehler ausschließen:"),
                InfoBlock.Bullet("Schaut die Person wirklich auf den Fixpunkt?"),
                InfoBlock.Bullet("Ist das richtige Auge abgedeckt? Läuft das Muster?"),
                InfoBlock.Bullet("Sitzen die Elektroden, stimmen die Widerstände?"),
                InfoBlock.Bullet("Wie gut ist die Sehschärfe dieses Auges?"),
                InfoBlock.Bullet("Kommt die Antwort vielleicht sehr spät? Analysezeit auf 500 ms stellen."),
                InfoBlock.Tip("Bei einer **akuten Sehnervenentzündung** fehlt die Antwort oft. Nach einigen Wochen kehrt sie meist verspätet zurück. Die DGKN rät deshalb, das VEP nicht im akuten Schub, sondern danach abzuleiten."),
                InfoBlock.TryIt("Stellen Sie im Reiter »Gerät« die Analysezeit auf 500 ms. Wählen Sie dann »Gesund« und im Reiter »Ableitung« den Blick »am Monitor vorbei«: Auch so verschwindet die Antwort, ganz ohne Krankheit.")))

            L.Add(Make(ChapterFindings, "Kleine Antwort, normale Latenz", Lesson.TabSignal, "1", Preset(Sub(s) s.Finding = VepFinding.AxonLoss),
                InfoBlock.Para("Gehen Fasern des Sehnervs verloren, bleibt weniger Antwort übrig. Die restlichen Fasern leiten normal schnell."),
                InfoBlock.Bullet("Die Latenz ist normal."),
                InfoBlock.Bullet("Die Amplitude ist um **mehr als die Hälfte** kleiner als auf der Gegenseite. Erst das gilt als auffällig (DGKN)."),
                InfoBlock.Warning("Amplituden schwanken stark, auch bei Gesunden. Vorher immer Sehschärfe, Brille, Blick und Elektroden prüfen."),
                InfoBlock.Tip("Merkhilfe: Späte Antwort spricht für die Markscheide, kleine Antwort für die Fasern."),
                InfoBlock.TryIt("Vergleichen Sie mit »Nach Sehnervenentzündung rechts«. Welche Zeilen der Tabelle sind jeweils rot?")))

            L.Add(Make(ChapterFindings, "Die W-Form", Lesson.TabLead, "R", Preset(Sub(s) s.Finding = VepFinding.WShape),
                InfoBlock.Para("Bei 3 bis 5 % der Gesunden hat die P100 zwei Gipfel. Die Kurve sieht aus wie ein **W**. Das ist keine Leitungsstörung."),
                InfoBlock.Bullet("**Auf beiden Seiten gleich:** Normvariante. Die Gipfel liegen höchstens 10 ms auseinander."),
                InfoBlock.Bullet("**Nur auf einer Seite:** immer verdächtig."),
                InfoBlock.Para("Oft ist die Referenz schuld: Auch unter Fz entsteht nach dem Reiz ein Potential. Die Differenz ergibt zwei Gipfel."),
                InfoBlock.Tip("Gemessen wird die Mitte zwischen beiden Gipfeln. Das Labor muss sich auf ein Verfahren festlegen. Kleinere Karos oder eine andere Referenz lösen die W-Form oft auf (Milnik)."),
                InfoBlock.TryIt("Wählen Sie rechts die verbundenen Ohren als Referenz.")))

            L.Add(Make(ChapterFindings, "Übungsfall: Erst die Untersuchung, dann der Befund", Lesson.TabLead, "2",
                Preset(Sub(s)
                           s.Finding = VepFinding.Demyelination
                           s.DistanceCm = 130
                           s.Glasses = False
                           s.Averages = 25
                       End Sub),
                InfoBlock.Para("Eine junge Person sah vor einem Jahr rechts einige Tage verschwommen. Jetzt kommen beide Antworten spät und sind unruhig. Sind wirklich beide Sehnerven krank?"),
                InfoBlock.Bullet("Stimmt der Abstand zur Karogröße?"),
                InfoBlock.Bullet("Sieht die Person das Muster scharf?"),
                InfoBlock.Bullet("Wurde oft genug gemittelt?"),
                InfoBlock.TryIt("Beheben Sie einen Fehler nach dem anderen. Unten steht, was noch nicht stimmt. Welches Auge bleibt auffällig?")))

            Return L
        End Function

    End Module

End Namespace
