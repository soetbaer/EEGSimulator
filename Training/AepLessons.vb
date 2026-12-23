Option Strict On

Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    ''' <summary>
    ''' Lektionen zu den AEP: Wellen und Stationen, Vorbereitung, Reiz, Gerät und Auswertung, Befunde.
    ''' Untersuchung nach der DGKN, Grenzwerte nach Pratt wie in der SOP der DGKN, Ergänzungen nach Milnik und Baum.
    ''' </summary>
    Public Module AepLessons

        Private Function Preset(Optional edit As Action(Of AepSettings) = Nothing) As AepSettings
            Dim s As New AepSettings()
            If edit IsNot Nothing Then edit(s)
            Return s
        End Function

        Public Function Create() As List(Of EvokedLesson(Of AepSettings))
            Dim L As New List(Of EvokedLesson(Of AepSettings))
            Dim add = Sub(chapter As String, title As String, tab As Integer, point As String, preset As AepSettings, blocks As InfoBlock())
                          L.Add(EvokedLesson(Of AepSettings).Make(chapter, title, tab, point, preset, blocks))
                      End Sub

            Const C1 As String = "Vom Klick zur Kurve"
            add(C1, "Was sind AEP?", Lesson.TabLead, "K", Preset(), {
                InfoBlock.Para("**AEP** heißt akustisch evozierte Potentiale. Ein Ohr hört kurze Klicks. Elektroden am Kopf zeichnen auf, wie das Signal durch Hörnerv und Hirnstamm läuft."),
                InfoBlock.Bullet("Alles geschieht in den ersten **10 Millisekunden**."),
                InfoBlock.Bullet("Die Antwort ist kleiner als **1 Mikrovolt**. Darum braucht es rund 2000 Klicks je Ohr."),
                InfoBlock.Bullet("Die Person muss nichts tun. Es geht auch im Schlaf und im Koma."),
                InfoBlock.Para("Diese frühen Antworten heißen auch **FAEP** oder **BERA**. Spätere Antworten aus der Hirnrinde gibt es ebenfalls, sie spielen hier keine Rolle."),
                InfoBlock.Tip("Bei den AEP zeigt **positiv nach oben**. Das ist die Ausnahme unter den evozierten Potentialen."),
                InfoBlock.TryIt("Klicken Sie im Bild auf die Punkte I, III und V und folgen Sie dem Weg vom Ohr zum Mittelhirn.")})
            add(C1, "Fünf Wellen, fünf Stationen", Lesson.TabLead, "I", Preset(Sub(s) s.ShowAllWaves = True), {
                InfoBlock.Para("Man zählt die Gipfel mit römischen Zahlen. Jede Welle steht für eine Station der Hörbahn:"),
                InfoBlock.Bullet("**I:** Hörnerv nahe der Schnecke, um 1,6 ms"),
                InfoBlock.Bullet("**II:** Eintritt des Hörnervs in den Hirnstamm"),
                InfoBlock.Bullet("**III:** unterer Teil der Brücke, um 3,8 ms"),
                InfoBlock.Bullet("**IV und V:** Weg durch die obere Brücke bis zum Mittelhirn, V um 5,7 ms (Mittelwerte bei 70 dB, Milnik)"),
                InfoBlock.Para("Für die Auswertung zählen **I, III und V**. II und IV fehlen auch bei vielen Gesunden."),
                InfoBlock.Tip("Die Zuordnung ist vereinfacht. An den späteren Wellen sind mehrere Orte beteiligt, und ab der Brücke läuft das Signal auf beiden Seiten."),
                InfoBlock.TryIt("Schalten Sie rechts »Auch II und IV beschriften« aus und wieder ein.")})
            add(C1, "Wann hilft ein AEP?", Lesson.TabSignal, "III", Preset(Sub(s) s.Finding = AepFinding.Nerve), {
                InfoBlock.Bullet("**Hörnerv:** einseitige Schwerhörigkeit, Ohrgeräusch oder Schwindel, Verdacht auf Akustikusneurinom"),
                InfoBlock.Bullet("**Hirnstamm:** zum Beispiel Multiple Sklerose"),
                InfoBlock.Bullet("**Koma:** Arbeitet der Hirnstamm noch? Wie entwickelt er sich?"),
                InfoBlock.Bullet("**Hören ohne Mithilfe prüfen:** bei Säuglingen und Menschen, die keine Auskunft geben können"),
                InfoBlock.Bullet("**Im Operationssaal:** den Hörnerv überwachen"),
                InfoBlock.Tip("Das **MRT** hat vieles davon übernommen, denn es zeigt die Ursache. Das AEP zeigt, ob die Bahn arbeitet."),
                InfoBlock.TryIt("Sehen Sie rechts unter »Befund« nach, wo die Hörbahn gestört sein kann. Der Blitz im Bild wandert mit.")})

            Const C2 As String = "Vorbereiten"
            add(C2, "Zuerst das Ohr", Lesson.TabLead, "K", Preset(Sub(s) s.CanalClear = False), {
                InfoBlock.Para("Vor der Messung klären, was das Ohr überhaupt hört:"),
                InfoBlock.Bullet("**Hineinschauen:** Ohrenschmalz verschließt oft den Gehörgang."),
                InfoBlock.Bullet("**Fragen:** Schwerhörig? Seit wann, auf welcher Seite? Gibt es einen Hörtest?"),
                InfoBlock.Bullet("**Nie reizen, solange ein Hörgerät oder Cochlea-Implantat getragen wird** (DGKN). Vorher ablegen lassen, beim Implantat erst ärztlich klären."),
                InfoBlock.Bullet("Brille, Ohrringe und Haarspangen ablegen."),
                InfoBlock.Para("Hier steckt Ohrenschmalz im rechten Gehörgang. Der Klick kommt leiser an. Alle Wellen verspäten sich gleich stark und werden kleiner, die **Abstände** bleiben gleich."),
                InfoBlock.TryIt("Machen Sie rechts den Gehörgang frei und vergleichen Sie Welle I und Welle V.")})
            add(C2, "Elektroden kleben", Lesson.TabLead, "A", Preset(), {
                InfoBlock.Bullet("**Aktiv (−):** Mastoid, der Knochen hinter dem gereizten Ohr. Das Ohrläppchen geht auch."),
                InfoBlock.Bullet("**Referenz (+):** Cz auf dem Scheitel"),
                InfoBlock.Bullet("**Erde:** Fz auf der Stirn"),
                InfoBlock.Bullet("Übergangswiderstand unter **5 kΩ**, an allen Elektroden möglichst gleich"),
                InfoBlock.Tip("Am besten gleich **beide** Mastoide kleben. Dann braucht man für das zweite Ohr nichts umzustecken und kann die Gegenseite mit aufzeichnen."),
                InfoBlock.Para("Am Hinterkopf aufpassen: Wer auf der Elektrode liegt, erzeugt Störungen. Kabel nach oben wegführen."),
                InfoBlock.TryIt("Wechseln Sie das Ohr. Welche Elektrode wandert, welche bleibt?")})
            add(C2, "Liegen, dösen, schlafen", Lesson.TabLead, "A", Preset(Sub(s) s.Relaxed = False), {
                InfoBlock.Para("Muskeln in Nacken und Kiefer liefern ein Vielfaches der Hörantwort. Entspannung ist hier wichtiger als bei jeder anderen EP-Untersuchung."),
                InfoBlock.Bullet("Bequem liegen, Kopf und Knie stützen, Decke anbieten"),
                InfoBlock.Bullet("Raum ruhig und abgedunkelt"),
                InfoBlock.Bullet("Mund leicht öffnen, nicht schlucken oder kauen"),
                InfoBlock.Bullet("Einschlafen ist **erlaubt**. Schlaf verändert die frühen AEP kaum."),
                InfoBlock.Tip("Ein Zacken nach etwa 10 ms kann vom kleinen Muskel hinter dem Ohr kommen. Er gehört nicht zur Hörbahn."),
                InfoBlock.TryIt("Schalten Sie rechts »Liegt entspannt« ein und beobachten Sie, wie die beiden Durchgänge zusammenfinden.")})
            add(C2, "Rot ist rechts", Lesson.TabLead, "K", Preset(Sub(s) s.HeadphonesCorrect = False), {
                InfoBlock.Para("Der Kopfhörer hat eine **rote Seite für rechts** und eine **blaue für links**. Hier sitzt er verkehrt herum."),
                InfoBlock.Bullet("Der Klick kommt am falschen Ohr an, die Elektrode liegt aber am anderen."),
                InfoBlock.Bullet("**Welle I fehlt**, weil sie nur am gereizten Ohr deutlich zu sehen ist. V ist trotzdem da."),
                InfoBlock.Bullet("Kranke und gesunde Seite würden im Bericht vertauscht."),
                InfoBlock.Bullet("Der Schall soll genau in den Gehörgang gehen. Die Muschel darf nicht auf der Elektrode drücken, der Bügel **Cz nicht verschieben**."),
                InfoBlock.Tip("Vor dem Start einen Klick geben und fragen: **Auf welchem Ohr hören Sie es?** Nur Kopfhörer verwenden, die zum Gerät gehören. Andere sind anders laut."),
                InfoBlock.TryIt("Setzen Sie den Kopfhörer rechts richtig auf. Welche Welle erscheint?")})

            Const C3 As String = "Der richtige Reiz"
            add(C3, "Die Hörschwelle bestimmen", Lesson.TabDevice, "K", Preset(Sub(s) s.Intensity = 20), {
                InfoBlock.Para("Die **Hörschwelle** ist der leiseste Klick, den die Person gerade noch hört. Man bestimmt sie für jedes Ohr einzeln."),
                InfoBlock.Bullet("Leise beginnen und in Schritten von **5 dB** lauter werden, bis die Person den Klick hört."),
                InfoBlock.Bullet("Dann wieder leiser, bis er verschwindet."),
                InfoBlock.Bullet("Einige Male wiederholen und den Wert für rechts und links **aufschreiben**."),
                InfoBlock.Tip("Klicks hören sich wie ein schnelles Knattern an. Vorher kurz vorführen, dann weiß die Person, worauf sie achten soll."),
                InfoBlock.TryIt("Unter dem Regler steht, ob der Klick gehört wird. Finden Sie die Schwelle. Stellen Sie danach unter »Signal« »Mittelohr rechts« ein und suchen Sie noch einmal.")})
            add(C3, "60 bis 70 dB über der Schwelle", Lesson.TabDevice, "V", Preset(Sub(s) s.Intensity = 40), {
                InfoBlock.Para("Gereizt wird mit **60 bis 70 dB über der eigenen Hörschwelle** (DGKN). Bei gesundem Gehör sind das um 70 dB."),
                InfoBlock.Bullet("**Leiser:** Die Wellen werden kleiner und kommen später. I und III verschwinden zuerst, V zuletzt."),
                InfoBlock.Bullet("**Schlechtes Ohr:** entsprechend lauter, damit überall genug ankommt."),
                InfoBlock.Warning("Nie lauter als **100 dB** (DGKN), sonst droht ein Hörschaden. Viele Labore hören schon bei 90 dB auf."),
                InfoBlock.TryIt("Ziehen Sie den Regler langsam von 40 auf 70 dB. Beobachten Sie die Latenz von Welle V.")})
            add(C3, "dB ist nicht gleich dB", Lesson.TabDevice, "K", Preset(Sub(s) s.ShowsSpl = True), {
                InfoBlock.Para("Geräte zeigen die Lautstärke verschieden an. Das führt leicht zu falschen Einstellungen."),
                InfoBlock.Bullet("**dB HL** zählt ab der Hörschwelle gesunder Menschen. 0 dB HL hören junge Gesunde gerade noch."),
                InfoBlock.Bullet("**dB SPL** ist der Schalldruck. Er liegt beim Klick etwa **24 dB** höher."),
                InfoBlock.Bullet("**dB SL** zählt ab der Schwelle der Person, die gerade vor Ihnen liegt."),
                InfoBlock.Para("Hier stehen 70 dB **SPL** auf dem Gerät. Das sind nur 46 dB HL, also zu wenig."),
                InfoBlock.TryIt("Welche Zahl braucht es in dB SPL, damit 70 dB HL ankommen? Der Regler verrät es unter der Skala.")})
            add(C3, "Sog und Druck", Lesson.TabDevice, "K", Preset(Sub(s) s.View = AepView.Polarities), {
                InfoBlock.Para("Beim Klick bewegt sich die Membran im Kopfhörer kurz zum Ohr hin (**Druck**) oder vom Ohr weg (**Sog**). Beides hört sich gleich an."),
                InfoBlock.Bullet("Der Kopfhörer strahlt eine elektrische Störung ab. Sie dreht sich mit der Reizart um."),
                InfoBlock.Bullet("**Addiert** man Sog und Druck, hebt sie sich auf. Übrig bleibt die Hörantwort."),
                InfoBlock.Bullet("Unter **Sog** sind Welle I und die Trennung von IV und V oft deutlicher."),
                InfoBlock.Para("Am besten zeichnet man Sog und Druck **getrennt** auf und addiert danach (DGKN). Abwechselnd reizen geht auch. Dann sieht man die Unterschiede aber nicht mehr."),
                InfoBlock.TryIt("Vergleichen Sie den Anfang der drei Kurven. In welcher ist die Störung verschwunden?")})
            add(C3, "Das andere Ohr hört mit", Lesson.TabDevice, "K", Preset(Sub(s)
                                                                                 s.Finding = AepFinding.Deaf
                                                                                 s.Intensity = 90
                                                                                 s.MaskingBelow = 0
                                                                             End Sub), {
                InfoBlock.Para("Der Schädelknochen leitet den Klick zum anderen Ohr, je nach Kopfhörer verschieden stark abgeschwächt. Ist das gereizte Ohr taub, antwortet das andere."),
                InfoBlock.Bullet("Man sieht eine **späte, kleine Welle V** und hält das taube Ohr für schwerhörig."),
                InfoBlock.Bullet("**Rauschen** auf dem Gegenohr verdeckt den Klick. Man nennt das vertäuben."),
                InfoBlock.Bullet("Das Rauschen ist **leiser als der Klick**: mindestens 20 dB (DGKN), in vielen Laboren 30 bis 40 dB."),
                InfoBlock.Bullet("Immer nur **ein Ohr** reizen. Bei beiden zugleich addieren sich die Antworten, und eine kranke Seite fällt nicht auf."),
                InfoBlock.TryIt("Hier ist das rechte Ohr taub und das Rauschen aus. Schalten Sie es ein. Was bleibt von der Antwort?")})
            add(C3, "Wie viele Klicks je Sekunde?", Lesson.TabDevice, "K", Preset(Sub(s) s.Rate = 10), {
                InfoBlock.Para("Üblich sind **10 bis 15 Klicks je Sekunde**. Wichtig ist eine **krumme** Zahl, zum Beispiel 14,7."),
                InfoBlock.Bullet("Bei 10 je Sekunde trifft jeder Klick auf dieselbe Stelle der 50-Hz-Schwingung im Stromnetz. Das Brummen mittelt sich nicht heraus."),
                InfoBlock.Bullet("**Schneller** spart Zeit, doch die Wellen werden kleiner und kommen etwas später. Die Grenzwerte passen dann nicht mehr."),
                InfoBlock.TryIt("Wählen Sie 14,7. Probieren Sie danach 31,3 und achten Sie auf Welle V.")})

            Const C4 As String = "Aufzeichnen und auswerten"
            add(C4, "Filter und Analysezeit", Lesson.TabDevice, "A", Preset(Sub(s) s.HighCut = 1000), {
                InfoBlock.Para("Die Wellen sind schnell und schmal. Der Filter muss sie durchlassen."),
                InfoBlock.Bullet("Untere Grenzfrequenz **höchstens 100 bis 200 Hz**"),
                InfoBlock.Bullet("Obere Grenzfrequenz mindestens **3000 Hz**"),
                InfoBlock.Bullet("Analysezeit **10 ms**, bei Kälte, Säuglingen oder starker Verzögerung **20 ms**"),
                InfoBlock.Bullet("Kein Netzfilter"),
                InfoBlock.Para("Hier ist die obere Grenze mit 1000 Hz zu niedrig. Die Gipfel sind runder und etwas verspätet, obwohl die Person gesund ist."),
                InfoBlock.TryIt("Notieren Sie Welle V, stellen Sie 3000 Hz ein und vergleichen Sie. Wer Filter ändert, braucht andere Normwerte.")})
            add(C4, "2000 Klicks, zweimal", Lesson.TabDevice, "A", Preset(Sub(s) s.Averages = 250), {
                InfoBlock.Para("Bei so kleinen Antworten hilft nur Geduld. Üblich sind **2000 Mittelungen**, und das **mindestens zweimal**."),
                InfoBlock.Bullet("Beide Durchgänge übereinanderlegen. Nur was sich wiederholt, ist eine Welle."),
                InfoBlock.Bullet("Die Latenzen sollen auf **0,1 ms** genau passen, die Höhen auf **20 %** (DGKN)."),
                InfoBlock.Bullet("Vier Mal so viele Klicks halbieren das Rauschen."),
                InfoBlock.TryIt("Erhöhen Sie Schritt für Schritt von 250 auf 2000. Ab wann erkennen Sie I, III und V sicher?")})
            add(C4, "Marker setzen", Lesson.TabDevice, "V", Preset(), {
                InfoBlock.Para("Beim Suchen hilft eine feste Reihenfolge:"),
                InfoBlock.Bullet("Zuerst **Welle V**: der große Gipfel um 5,7 ms, danach fällt die Kurve steil ab."),
                InfoBlock.Bullet("Dann **Welle I**: der erste klare Gipfel nach der Störung vom Reiz."),
                InfoBlock.Bullet("**Welle III** liegt ungefähr in der Mitte zwischen beiden."),
                InfoBlock.Para("Danach misst man die Abstände. Obere Grenzen (Pratt, SOP der DGKN):"),
                InfoBlock.Bullet("**I–III 2,5 ms**, **III–V 2,4 ms**, **I–V 4,5 ms**, Seitenunterschied je 0,5 ms"),
                InfoBlock.Bullet("Welle V soll mehr als **halb so hoch** sein wie Welle I."),
                InfoBlock.Tip("Die Abstände sind wichtiger als die einzelnen Latenzen, weil sie kaum von der Lautstärke abhängen. Eigene Normwerte des Labors gehen immer vor."),
                InfoBlock.TryIt("Ziehen Sie den Marker V in der Kurve zur Seite und beobachten Sie die Tabelle.")})
            add(C4, "Normal, aber anders", Lesson.TabSignal, "V", Preset(Sub(s)
                                                                             s.Shape = AepVariant.Fused
                                                                             s.View = AepView.Polarities
                                                                             s.ShowAllWaves = True
                                                                         End Sub), {
                InfoBlock.Para("Die Form ist bei Gesunden sehr verschieden. Diese Bilder sind **normal**:"),
                InfoBlock.Bullet("IV und V verschmelzen zu **einem** Gipfel."),
                InfoBlock.Bullet("IV ist kaum zu sehen."),
                InfoBlock.Bullet("V ist nur eine kleine Schulter neben IV."),
                InfoBlock.Bullet("III hat zwei Gipfel."),
                InfoBlock.Para("Unklar? Sog und Druck einzeln ansehen, die Gegenseite dazunehmen oder etwas leiser reizen. V bleibt dabei am längsten."),
                InfoBlock.TryIt("Wählen Sie rechts die Formen nacheinander aus. Finden Sie jedes Mal Welle V?")})
            add(C4, "Die Gegenseite hilft", Lesson.TabLead, "A", Preset(Sub(s)
                                                                            s.View = AepView.BothMastoids
                                                                            s.ShowAllWaves = True
                                                                        End Sub), {
                InfoBlock.Para("Man reizt ein Ohr und leitet an **beiden** Mastoiden gleichzeitig ab. Das kostet keine Zeit."),
                InfoBlock.Bullet("**Welle I** gibt es nur auf der Reizseite. So findet man sie sicher."),
                InfoBlock.Bullet("**IV und V** liegen auf der Gegenseite weiter auseinander."),
                InfoBlock.Bullet("**Welle III** ist auf der Gegenseite meist kleiner."),
                InfoBlock.Tip("Gemessen und mit Grenzwerten verglichen wird immer die **Reizseite**."),
                InfoBlock.TryIt("Vergleichen Sie beide Kurven bei 1,6 ms. Wo ist Welle I?")})

            Const C5 As String = "Befunde erkennen"
            add(C5, "Der Klick kommt zu leise an", Lesson.TabSignal, "K", Preset(Sub(s) s.Finding = AepFinding.Conductive), {
                InfoBlock.Para("Bei einer **Schallleitungsstörung** ist das Mittelohr oder der Gehörgang krank, etwa durch Flüssigkeit hinter dem Trommelfell."),
                InfoBlock.Bullet("**Alle** Wellen sind gleich viel verspätet, die Abstände normal."),
                InfoBlock.Bullet("Die Kurve sieht aus wie bei einem Gesunden, der zu leise gereizt wurde."),
                InfoBlock.Bullet("Mit lauterem Klick werden die Latenzen normal."),
                InfoBlock.TryIt("Lesen Sie rechts unter »Gerät«, wie weit der Klick über der Schwelle liegt. Stellen Sie so ein, dass rechts 60 dB ankommen.")})
            add(C5, "Innenohr: hohe Töne fehlen", Lesson.TabSignal, "I", Preset(Sub(s) s.Finding = AepFinding.HighTone), {
                InfoBlock.Para("Lärm und Alter schädigen zuerst das Hören **hoher Töne**. Der Klick reizt vor allem diesen Bereich."),
                InfoBlock.Bullet("**Welle I** ist klein und verspätet, manchmal fehlt sie."),
                InfoBlock.Bullet("**Welle V** kommt fast pünktlich. Der Abstand I–V wirkt dadurch **kürzer**, nicht länger."),
                InfoBlock.Warning("Ein verkürzter Abstand I–V kann eine Verzögerung am Hörnerv verstecken. Immer den Hörtest dazunehmen."),
                InfoBlock.TryIt("Vergleichen Sie den Abstand I–V rechts und links in der Tabelle.")})
            add(C5, "Tumor am Hörnerv", Lesson.TabSignal, "I", Preset(Sub(s) s.Finding = AepFinding.Nerve), {
                InfoBlock.Para("Das **Akustikusneurinom** (Vestibularisschwannom) ist gutartig und wächst zwischen Innenohr und Brücke. Es drückt auf den Hörnerv."),
                InfoBlock.Bullet("Welle I ist normal, der Abstand **I–III verlängert**."),
                InfoBlock.Bullet("Bei starkem Druck bleibt nur Welle I oder gar keine Welle übrig."),
                InfoBlock.Bullet("Entscheidend ist der **Seitenvergleich**."),
                InfoBlock.Warning("Ein **normales AEP schließt** einen kleinen Tumor **nicht aus**. Bei Verdacht gehört das MRT dazu."),
                InfoBlock.TryIt("Folgen Sie im Bild dem Weg vom Punkt I zu III. Wo sitzt die Störung?")})
            add(C5, "Störung im Hirnstamm", Lesson.TabSignal, "V", Preset(Sub(s) s.Finding = AepFinding.Brainstem), {
                InfoBlock.Para("Jetzt ist der Abstand **I–III normal** und **III–V verlängert**. Die Störung liegt zwischen Brücke und Mittelhirn."),
                InfoBlock.Bullet("Häufige Ursachen sind Multiple Sklerose, Durchblutungsstörung und Tumor."),
                InfoBlock.Bullet("Bei Multipler Sklerose sind die Wellen oft auch kleiner oder von Mal zu Mal verschieden."),
                InfoBlock.Bullet("Weil die Bahnen kreuzen, verrät das AEP die **Höhe** der Störung gut, die Seite nur mit Vorsicht."),
                InfoBlock.Warning("Fehlt **Welle I**, lässt sich über den Hirnstamm nichts sagen. Vielleicht kam der Klick gar nicht an."),
                InfoBlock.TryIt("Wechseln Sie zwischen »Hirnstamm« und »Hörnerv«. Welche Zeile der Tabelle unterscheidet die beiden?")})
            add(C5, "Kälte bremst", Lesson.TabSignal, "V", Preset(Sub(s) s.Temperature = 32), {
                InfoBlock.Para("Kein anderer Einfluss verändert die AEP so stark wie die **Körpertemperatur** (DGKN)."),
                InfoBlock.Bullet("Je kälter der Körper, desto länger werden Latenzen und Abstände, auf beiden Seiten gleich."),
                InfoBlock.Bullet("Ganz erlöschen die Wellen erst bei schwerer Unterkühlung unter 20 °C (DGKN)."),
                InfoBlock.Bullet("Das betrifft gekühlte Menschen auf der Intensivstation und im Operationssaal."),
                InfoBlock.Tip("Die Temperatur gehört auf jedes AEP aus der Intensivstation. Müdigkeit und Schlaf ändern dagegen kaum etwas."),
                InfoBlock.TryIt("Erwärmen Sie die Person auf 37 °C. Ab wann liegt I–V wieder in der Grenze?")})
            add(C5, "Koma und Hirnfunktionsausfall", Lesson.TabSignal, "I", Preset(Sub(s) s.Finding = AepFinding.OnlyFirst), {
                InfoBlock.Para("Bei schwerer Hirnschädigung zeigt das AEP, ob der **Hirnstamm** arbeitet. Beruhigungsmittel stören es viel weniger als das EEG."),
                InfoBlock.Bullet("Schreitet die Schädigung von oben nach unten fort, verschwinden erst **V und IV**, dann **III**, zuletzt **II und I**."),
                InfoBlock.Bullet("Der **schrittweise Verlust** in mehreren Messungen kann den endgültigen Ausfall ergänzend belegen. Das gilt nur, wenn alle klinischen Zeichen erfüllt sind."),
                InfoBlock.Warning("**Eine einzelne Messung beweist nichts.** Fehlen von Anfang an alle Wellen, können Taubheit, Verletzung des Ohrs, Kälte oder ein Fehler der Technik schuld sein."),
                InfoBlock.Bullet("Welle I zeigt, dass der Klick angekommen ist. Reizstärke, Rauschen und Ablauf schreibt die Richtlinie vor. Die Deutung ist immer ärztlich."),
                InfoBlock.TryIt("Vergleichen Sie »Brücke, beide Seiten« mit »Nur noch Welle I«. Welche Messung käme zuerst?")})
            add(C5, "Hören messen ohne zu fragen", Lesson.TabDevice, "V", Preset(Sub(s)
                                                                                    s.Finding = AepFinding.Conductive
                                                                                    s.Intensity = 60
                                                                                End Sub), {
                InfoBlock.Para("Welle V bleibt bis nahe an die Hörschwelle sichtbar. So kann man das Gehör prüfen, ohne dass jemand antworten muss."),
                InfoBlock.Bullet("Von laut nach leise messen und Welle V verfolgen."),
                InfoBlock.Bullet("Der leiseste Klick, bei dem Welle V noch da ist, zeigt die **objektive Hörschwelle** (Milnik)."),
                InfoBlock.Bullet("Nahe der Schwelle jede Messung **wiederholen**, sonst hält man Rauschen für Welle V."),
                InfoBlock.Bullet("Der Klick prüft vor allem hohe Töne. Tiefe Töne braucht man gesondert."),
                InfoBlock.Tip("Geprüft wird nur der Weg bis zum Mittelhirn. Ist die **Hörrinde** geschädigt, kann jemand trotz normaler Kurve nichts hören. Für Säuglinge gelten eigene Werte."),
                InfoBlock.TryIt("Regeln Sie in Schritten von 10 dB leiser. Auf welcher Seite verschwindet Welle V zuerst?")})
            add(C5, "Übungsfall: Schwindel und Ohrgeräusch", Lesson.TabLead, "K", Preset(Sub(s)
                                                                                             s.Finding = AepFinding.Nerve
                                                                                             s.HideLesion = True
                                                                                             s.CanalClear = False
                                                                                             s.MaskingBelow = 0
                                                                                             s.Relaxed = False
                                                                                             s.Averages = 500
                                                                                             s.Rate = 10
                                                                                         End Sub), {
                InfoBlock.Para("Eine Person hört seit Monaten rechts schlechter, dazu kommen Schwindel und ein Pfeifen im Ohr. Die erste Messung ist nicht zu gebrauchen."),
                InfoBlock.Bullet("Haben Sie ins Ohr geschaut?"),
                InfoBlock.Bullet("Liegt die Person entspannt?"),
                InfoBlock.Bullet("Hört das andere Ohr mit?"),
                InfoBlock.Bullet("Stimmen Reizfrequenz und Zahl der Mittelungen?"),
                InfoBlock.TryIt("Beheben Sie die Fehler. Lesen Sie dann I–III und III–V ab: Wo liegt die Störung, und welche Untersuchung folgt?")})
            Return L
        End Function

    End Module

End Namespace
