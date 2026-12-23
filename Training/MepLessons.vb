Option Strict On

Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    ''' <summary>
    ''' Lektionen zu den MEP: Prinzip und Sicherheit, Spule und Schwelle, zentrale und periphere Zeit, Befunde.
    ''' Zahlen nach der DGKN (Anleitung A 7), sonst nach Milnik (Kloten) und Baum.
    ''' </summary>
    Public Module MepLessons

        Private Function Preset(Optional edit As Action(Of MepSettings) = Nothing) As MepSettings
            Dim s As New MepSettings()
            If edit IsNot Nothing Then edit(s)
            Return s
        End Function

        Private Sub AsLeg(s As MepSettings)
            s.Muscle = MepMuscle.Shin
            s.Intensity = 73
            s.WindowMs = 100
            s.Gain = 1
        End Sub

        Public Function Create() As List(Of EvokedLesson(Of MepSettings))
            Dim L As New List(Of EvokedLesson(Of MepSettings))
            Dim add = Sub(chapter As String, title As String, tab As Integer, point As String, preset As MepSettings, blocks As InfoBlock())
                          L.Add(EvokedLesson(Of MepSettings).Make(chapter, title, tab, point, preset, blocks))
                      End Sub

            Const C1 As String = "Vom Gehirn zum Muskel"
            add(C1, "Was ist ein MEP?", Lesson.TabLead, "K", Preset(), {
                InfoBlock.Para("VEP, AEP und SEP messen, was im Gehirn **ankommt**. Das **MEP** (motorisch evoziertes Potential) misst den umgekehrten Weg: Man reizt das Bewegungsfeld im Gehirn und leitet die Antwort am Muskel ab."),
                InfoBlock.Bullet("Eine **Magnetspule** am Kopf erzeugt kurz ein starkes Magnetfeld. Es dringt schmerzlos durch den Schädel und löst im Gehirn einen kleinen Strom aus."),
                InfoBlock.Bullet("Das Signal läuft über die **Pyramidenbahn** zum Rückenmark, von dort über Wurzel und Nerv zum Muskel."),
                InfoBlock.Bullet("Die Antwort ist mehrere **Millivolt** groß. Mitteln ist nicht nötig."),
                InfoBlock.Tip("Geprüft wird die Bewegungsbahn. Das SEP prüft die Gefühlsbahn. Beide ergänzen sich."),
                InfoBlock.TryIt("Klicken Sie im Bild auf die Punkte und folgen Sie der Bahn: erst blau im Gehirn und Rückenmark, dann grün im Nerv.")})
            add(C1, "Wer darf nicht untersucht werden?", Lesson.TabLead, "K", Preset(), {
                InfoBlock.Para("Vor jedem MEP wird **gefragt und aufgeklärt**. Das starke Magnetfeld kann Geräte stören und Metall erwärmen oder bewegen."),
                InfoBlock.Warning("**Nicht untersuchen** (DGKN) bei: Herzschrittmacher oder Defibrillator, Cochlea-Implantat, Medikamentenpumpe, Shunt, Metallteilen oder Gefäßclips im Kopf oder Auge, instabilem Bruch der Wirbelsäule, akut erhöhter Anfallsbereitschaft."),
                InfoBlock.Warning("**Nur nach ärztlicher Entscheidung** bei: Schwangerschaft, Epilepsie oder früherem Anfall, tiefer Hirnstimulation oder anderem Neurostimulator, früherer schwerer Kopfverletzung (DGKN), Hirntumor (Milnik). Das DGKN-Buch von 2014 zählt die Schwangerschaft zu den Gegenanzeigen, das Update von 2021 verlangt eine strenge Abwägung."),
                InfoBlock.Bullet("Hörgeräte, Handy, Uhr und Karten mit Magnetstreifen ablegen, auch die eigenen."),
                InfoBlock.Bullet("Die Spule knallt laut, über 120 dB. **Gehörschutz** für beide."),
                InfoBlock.Bullet("Selten kommt es zu Ohnmacht oder einem Anfall. Die Person nie allein lassen und wissen, was dann zu tun ist."),
                InfoBlock.TryIt("Üben Sie die Fragen laut: Haben Sie einen Schrittmacher oder ein anderes Gerät im Körper? Metall im Kopf oder Auge? Hatten Sie je einen Krampfanfall? Könnten Sie schwanger sein? Haben Sie einen Bruch an der Wirbelsäule?")})
            add(C1, "Wann hilft ein MEP?", Lesson.TabSignal, "K", Preset(Sub(s) s.Finding = MepFinding.SlowTract), {
                InfoBlock.Para("Immer dann, wenn die Bewegungsbahn verdächtig ist:"),
                InfoBlock.Bullet("Multiple Sklerose"),
                InfoBlock.Bullet("Enge im Halskanal mit Schädigung des Rückenmarks"),
                InfoBlock.Bullet("ALS und andere Erkrankungen der motorischen Nervenzellen"),
                InfoBlock.Bullet("Schlaganfall: Ist die Bahn noch erhalten?"),
                InfoBlock.Bullet("Lähmung des Gesichts"),
                InfoBlock.Bullet("Lähmung ohne erkennbare Ursache: Ein normales MEP zeigt, dass die Bahn leitet."),
                InfoBlock.TryIt("Vergleichen Sie rechts und links in der Tabelle. Welcher Teil des Weges ist zu langsam?")})

            Const C2 As String = "Spule, Muskel, Schwelle"
            add(C2, "Elektroden auf Hand und Unterschenkel", Lesson.TabLead, "A", Preset(), {
                InfoBlock.Para("Aktive Elektrode (−) auf den **Muskelbauch**, Referenz (+) auf die **Sehne**. Die Erde liegt zwischen Reizort und Ableitung."),
                InfoBlock.Bullet("**Hand:** M. interosseus dorsalis I zwischen Daumen und Zeigefinger, auch Daumenballen (APB) oder Kleinfingerballen (ADM)"),
                InfoBlock.Bullet("**Bein:** M. tibialis anterior neben der Schienbeinkante, auch M. abductor hallucis am Fuß"),
                InfoBlock.Bullet("Filter etwa 1 Hz bis 2 kHz, kein Netzfilter"),
                InfoBlock.Bullet("Verstärkung 1 bis 2 mV je Skalenteil, für die Schwelle 50 bis 100 µV"),
                InfoBlock.TryIt("Wechseln Sie rechts zwischen Hand und Unterschenkel. Wie viel später kommt die Antwort am Bein?")})
            add(C2, "Die Spule richtig auflegen", Lesson.TabLead, "K", Preset(Sub(s) s.OnTarget = False), {
                InfoBlock.Para("Gereizt wird immer die Hirnhälfte **gegenüber** dem Muskel. Das Handfeld liegt seitlich von Cz, das Beinfeld in der Mitte:"),
                InfoBlock.Bullet("**Rechte Hand:** Spulenmitte über **C3'**, links von Cz"),
                InfoBlock.Bullet("**Linke Hand:** Spulenmitte über **C4'**, rechts von Cz"),
                InfoBlock.Bullet("**Bein:** auf der **Mittellinie**, 1 bis 2 cm hinter Cz (DGKN). Welche Hirnhälfte antwortet, bestimmt hier die Stromrichtung: quer von Ohr zu Ohr. Baum setzt die Schmetterlingsspule etwas zur Gegenseite versetzt auf."),
                InfoBlock.Para("Das ist der Startpunkt. Von dort verschiebt man die Spule in kleinen Schritten, bis die Antwort am größten ist, und markiert die Stelle."),
                InfoBlock.Bullet("Der **Griff** zeigt für die Hand etwa 45° schräg nach hinten außen. So fließt der Strom im Gehirn nach vorn."),
                InfoBlock.TryIt("Hier liegt die Spule mitten auf dem Kopf. Schieben Sie sie über das Zielgebiet. Wechseln Sie dann die Seite: Wohin wandert die Spule?")})
            add(C2, "Schmetterling oder Rundspule?", Lesson.TabLead, "K", Preset(Sub(s) s.Coil = MepCoil.Round), {
                InfoBlock.Para("Das Zielgebiet bleibt bei beiden gleich. Verschieden ist, **welcher Teil der Spule** darüber liegt."),
                InfoBlock.Bullet("**Schmetterlingsspule:** reizt genau unter ihrer **Mitte**, dort wo sich beide Ringe treffen. Sie trifft eine kleine Stelle."),
                InfoBlock.Bullet("**Rundspule:** reizt unter ihrer **Windung**, in der Mitte am schwächsten (DGKN). Liegt die Windung über C3', dann liegt die Mitte etwa bei Cz. Sie trifft ein größeres Gebiet und verzeiht kleine Fehler."),
                InfoBlock.Bullet("Die Rundspule hat zwei Seiten. Von oben gesehen reizt Strom gegen den Uhrzeigersinn die linke, im Uhrzeigersinn die rechte Hirnhälfte."),
                InfoBlock.Tip("Bei Geräten mit biphasischem Reiz spielt die Seite kaum eine Rolle (Milnik). Die Anleitung des Geräts sagt, was gilt."),
                InfoBlock.TryIt("Wechseln Sie rechts die Spule und achten Sie auf den roten Fleck: Er bleibt an derselben Stelle.")})
            add(C2, "Die Ruheschwelle suchen", Lesson.TabDevice, "K", Preset(Sub(s)
                                                                                  s.Contracted = False
                                                                                  s.Intensity = 36
                                                                                  s.Gain = 0.1
                                                                              End Sub), {
                InfoBlock.Para("Jeder Mensch braucht eine andere Reizstärke. Darum sucht man zuerst die **Ruheschwelle**: die kleinste Leistung, bei der etwa **jeder zweite Reiz** eine Antwort von mindestens **50 µV** auslöst."),
                InfoBlock.Bullet("Muskel völlig entspannt"),
                InfoBlock.Bullet("Mit einer sicheren Antwort beginnen und in Schritten von 5 % senken"),
                InfoBlock.Bullet("Gemessen wird danach mit **130 %** der Ruheschwelle (DGKN). Manche Bücher nennen 120 %."),
                InfoBlock.Tip("Ein Unterschied der Schwelle von mehr als 20 % zwischen rechts und links ist auffällig."),
                InfoBlock.TryIt("Stellen Sie die Leistung so ein, dass etwa 5 von 10 Reizen treffen. Rechnen Sie dann 130 % davon aus.")})
            add(C2, "Leicht anspannen", Lesson.TabLead, "A", Preset(Sub(s) s.Contracted = False), {
                InfoBlock.Para("Spannt die Person den Muskel leicht an, sind die Nervenzellen im Rückenmark schon bereit. Das heißt **Vorinnervation** oder Bahnung."),
                InfoBlock.Bullet("Die Antwort kommt etwa **2 ms früher** (Berlit), nach Milnik bis zu 4 ms."),
                InfoBlock.Bullet("Sie wird **größer**."),
                InfoBlock.Bullet("Die Schwelle sinkt."),
                InfoBlock.Para("Es genügen **10 bis 20 %** der größten Kraft: Daumen und Zeigefinger leicht spreizen, den Fuß leicht anheben. Alle Grenzwerte hier gelten für diesen Zustand."),
                InfoBlock.TryIt("Schalten Sie die Anspannung ein und aus. Vergleichen Sie Beginn und Größe.")})
            add(C2, "Fünf Reize, nicht mitteln", Lesson.TabDevice, "K", Preset(Sub(s) s.WindowMs = 200), {
                InfoBlock.Para("Jede Antwort sieht etwas anders aus. Ein Mittelwert würde sie verwischen. Deshalb legt man **mindestens fünf** Antworten übereinander."),
                InfoBlock.Bullet("Es zählt der **früheste Beginn**: der erste Abgang von der Nulllinie."),
                InfoBlock.Bullet("Es zählt die **größte** Amplitude von Spitze zu Spitze."),
                InfoBlock.Para("Nach der Antwort ist der angespannte Muskel für kurze Zeit still. Das ist die **Innervationspause**. Sie wird mit stärkerem Reiz länger, an der Hand bis etwa 200 oder 300 ms (IFCN)."),
                InfoBlock.TryIt("Suchen Sie die Pause in den oberen Kurven. Erhöhen Sie die Leistung und beobachten Sie ihr Ende.")})

            Const C3 As String = "Zentrale und periphere Zeit"
            add(C3, "Der zweite Reiz: an der Wurzel", Lesson.TabDevice, "W", Preset(), {
                InfoBlock.Para("Die Gesamtzeit vom Kopf zum Muskel (**KML**) sagt noch nicht, wo es klemmt. Deshalb reizt man ein zweites Mal, an der **Nervenwurzel**."),
                InfoBlock.Bullet("Hand: Spulenmitte über **HWK7**. Bein: über **LWK4 bis LWK5**"),
                InfoBlock.Bullet("Muskel entspannt, Reiz nur knapp über der Schwelle"),
                InfoBlock.Bullet("Das ergibt die periphere Zeit (**PML**)."),
                InfoBlock.Para("**Zentrale Zeit (ZML) = KML − PML**"),
                InfoBlock.Warning("Von der Antwort nach dem Wurzelreiz zählt nur die Zeit. Die Größe sagt nichts aus."),
                InfoBlock.TryIt("Rechnen Sie die zentrale Zeit selbst aus und vergleichen Sie mit der Tabelle.")})
            add(C3, "Der andere Weg: die F-Welle", Lesson.TabDevice, "W", Preset(Sub(s) s.FromFWave = True), {
                InfoBlock.Para("Die Spule reizt die Wurzel erst dort, wo sie den Wirbelkanal verlässt. Das kurze Stück davor zählt dann zur zentralen Zeit, am Arm etwa 1 ms, am Bein 3 bis 4 ms."),
                InfoBlock.Para("Mit der **F-Welle** aus der Neurographie erfasst man den ganzen peripheren Weg:"),
                InfoBlock.Para("**PML = (F-Latenz + distale Latenz − 1) / 2**"),
                InfoBlock.Bullet("Die 1 steht für die Umkehr in der Nervenzelle, etwa 1 ms."),
                InfoBlock.Bullet("Sinnvoll, wenn die Wurzeln selbst krank sein könnten."),
                InfoBlock.Warning("Beide Wege ergeben verschiedene Zahlen. Grenzwerte gelten nur für den Weg, mit dem sie gemessen wurden."),
                InfoBlock.TryIt("Wechseln Sie rechts zwischen beiden Verfahren, auch am Unterschenkel.")})
            add(C3, "Am Bein messen", Lesson.TabLead, "K", Preset(Sub(s) AsLeg(s)), {
                InfoBlock.Para("Am Bein ist der Weg durch das ganze Rückenmark dabei. Das Bein-MEP findet deshalb auch Schäden im Brustmark."),
                InfoBlock.Bullet("Das Beinfeld liegt tief in der Spalte zwischen den Hirnhälften. Man braucht **mehr Leistung**."),
                InfoBlock.Bullet("Analysezeit **100 ms**"),
                InfoBlock.Bullet("Grenzwerte M. tibialis anterior: Gesamtzeit **35,6 ms**, periphere Zeit **18,9 ms**, zentrale Zeit **17,7 ms** (30 bis 59 Jahre, Kloten)"),
                InfoBlock.Bullet("Seitenunterschied der zentralen Zeit unter **3,5 ms**, an der Hand unter **2 ms** (DGKN)"),
                InfoBlock.Tip("Alter und Körpergröße verlängern die Zeiten. Jedes Labor braucht passende Normwerte."),
                InfoBlock.TryIt("Verändern Sie die Körpergröße. Welche der drei Zeiten hängt am wenigsten davon ab?")})

            Const C4 As String = "Befunde erkennen"
            add(C4, "Bahn zu langsam", Lesson.TabSignal, "K", Preset(Sub(s) s.Finding = MepFinding.SlowTract), {
                InfoBlock.Para("Die Gesamtzeit rechts ist lang, die periphere Zeit normal. Also bremst die **Pyramidenbahn**."),
                InfoBlock.Bullet("Die Antwort ist breiter und zackiger, weil die Fasern verschieden schnell leiten."),
                InfoBlock.Bullet("Das spricht für die **Markscheide**, zum Beispiel bei Multipler Sklerose."),
                InfoBlock.Tip("Auch ohne Lähmung kann das MEP auffällig sein. Das hilft, stumme Herde zu finden."),
                InfoBlock.TryIt("Vergleichen Sie mit »Enge im Halskanal, beidseits«. Welche Zeile der Tabelle unterscheidet die beiden?")})
            add(C4, "Zu kleine Antwort", Lesson.TabSignal, "A", Preset(Sub(s) s.Finding = MepFinding.FibreLoss), {
                InfoBlock.Para("Die Antwort kommt fast pünktlich, ist aber sehr klein. Es fehlen **Fasern**."),
                InfoBlock.Bullet("Verglichen wird mit der Muskelantwort nach elektrischem Reiz am Nerv. Das MEP soll **mindestens 20 %** davon erreichen (DGKN)."),
                InfoBlock.Bullet("Das gibt es bei ALS und nach einem Schlaganfall. Oft ist auch die Schwelle erhöht."),
                InfoBlock.Warning("Kleine Antworten haben viele harmlose Gründe: Spule verrutscht, Reiz zu schwach, Muskel nicht angespannt. Erst prüfen, dann deuten."),
                InfoBlock.TryIt("Stellen Sie »Gesund« ein und verschieben Sie die Spule. Auch so wird die Antwort klein.")})
            add(C4, "Zentral oder peripher?", Lesson.TabSignal, "W", Preset(Sub(s) s.Finding = MepFinding.Peripheral), {
                InfoBlock.Para("Diesmal sind Gesamtzeit **und** periphere Zeit verlängert. Zieht man beide voneinander ab, bleibt eine normale zentrale Zeit."),
                InfoBlock.Para("Die Pyramidenbahn ist gesund. Die Störung liegt in Wurzel, Geflecht oder Nerv."),
                InfoBlock.Tip("Ohne den Reiz an der Wurzel hätte man hier fälschlich an das Gehirn gedacht."),
                InfoBlock.TryIt("Welche Untersuchung kommt als Nächstes? Tipp: Sie steht oben in der Kopfzeile.")})
            add(C4, "Übungsfall: schwache Beine", Lesson.TabLead, "K", Preset(Sub(s)
                                                                                      AsLeg(s)
                                                                                      s.Finding = MepFinding.NeckStenosis
                                                                                      s.HideLesion = True
                                                                                      s.CurrentCorrect = False
                                                                                      s.Contracted = False
                                                                                      s.Intensity = 60
                                                                                  End Sub), {
                InfoBlock.Para("Eine Person hat steife, schwache Beine und ungeschickte Hände. Bisher kam kaum eine Antwort zustande."),
                InfoBlock.Bullet("Liegt die Spule richtig herum?"),
                InfoBlock.Bullet("Ist der Muskel leicht angespannt?"),
                InfoBlock.Bullet("Reicht die Reizstärke?"),
                InfoBlock.Bullet("Ist eine Seite betroffen oder sind es beide?"),
                InfoBlock.TryIt("Beheben Sie die Fehler und messen Sie dann auch die Hand. Wo muss die Störung liegen, wenn Arme und Beine betroffen sind?")})
            Return L
        End Function

    End Module

End Namespace
