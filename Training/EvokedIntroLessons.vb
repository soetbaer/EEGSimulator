Option Strict On

Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    ''' <summary>Einleitung zu den evozierten Potentialen: Was sind sie, welche Arten gibt es, worauf ist zu achten? Zahlen nach der DGKN.</summary>
    Public Module EvokedIntroLessons

        Private Function Preset(kind As EvokedKind, Optional edit As Action(Of EvokedIntroSettings) = Nothing) As EvokedIntroSettings
            Dim s As New EvokedIntroSettings With {.Kind = kind, .Averages = EvokedIntroSimulator.UsualAverages(kind)}
            If edit IsNot Nothing Then edit(s)
            Return s
        End Function

        Public Function Create() As List(Of EvokedLesson(Of EvokedIntroSettings))
            Dim L As New List(Of EvokedLesson(Of EvokedIntroSettings))
            Dim add = Sub(chapter As String, title As String, tab As Integer, preset As EvokedIntroSettings, blocks As InfoBlock())
                          L.Add(EvokedLesson(Of EvokedIntroSettings).Make(chapter, title, tab, preset.Kind.ToString(), preset, blocks))
                      End Sub

            Const C1 As String = "Was sind evozierte Potentiale?"
            add(C1, "Reiz und Antwort", Lesson.TabLead, Preset(EvokedKind.Somatosensory), {
                InfoBlock.Para("Das EEG zeigt, was das Gehirn von sich aus tut. Bei **evozierten Potentialen (EP)** gibt man einen Reiz und misst die Antwort darauf. Evoziert heißt **hervorgerufen**."),
                InfoBlock.Bullet("Der Reiz kommt immer gleich: ein Lichtmuster, ein Klick, ein kurzer Strom oder ein Magnetimpuls."),
                InfoBlock.Bullet("Die Antwort kommt immer nach derselben Zeit."),
                InfoBlock.Bullet("Kommt sie zu spät, leitet die Bahn zu langsam. Ist sie zu klein oder fehlt sie, sind Fasern ausgefallen oder blockiert."),
                InfoBlock.Tip("EP messen die **Leitung**. Ein Bild wie das MRT zeigt die Form. Beides ergänzt sich."),
                InfoBlock.TryIt("Klicken Sie im Bild auf V, A, S und M. Jeder Buchstabe steht für eine Art von EP.")})
            add(C1, "Warum mitteln?", Lesson.TabDevice, Preset(EvokedKind.Somatosensory, Sub(s) s.Averages = 1), {
                InfoBlock.Para("Die Antwort ist oft nur wenige Mikrovolt groß. Das EEG und die Muskeln sind viel größer. Nach einem Reiz sieht man nichts."),
                InfoBlock.Para("Das Gerät reizt viele Male und legt alle Abschnitte übereinander. Die Antwort kommt immer zur selben Zeit und **bleibt**. Das Rauschen ist jedes Mal anders und **hebt sich auf**."),
                InfoBlock.Bullet("Viermal so viele Reize halbieren das Rauschen."),
                InfoBlock.Bullet("Je kleiner die Antwort, desto mehr Reize: VEP 50 bis 100, SEP 250 bis 2000, AEP um 2000."),
                InfoBlock.Bullet("MEP sind groß genug und werden **nicht** gemittelt."),
                InfoBlock.TryIt("Erhöhen Sie rechts die Mittelungen Schritt für Schritt. Ab wann erkennen Sie die N20?")})
            add(C1, "Eine Kurve lesen", Lesson.TabLead, Preset(EvokedKind.Visual), {
                InfoBlock.Bullet("**Polung:** Negativ zeigt nach **oben**, positiv nach unten. Einzige Ausnahme sind die AEP."),
                InfoBlock.Bullet("**Name:** N oder P für die Richtung, dahinter die ungefähre Zeit in ms. P100 heißt: positiv, nach etwa 100 ms."),
                InfoBlock.Bullet("**Latenz:** Zeit vom Reiz bis zum Gipfel. Der wichtigste Wert."),
                InfoBlock.Bullet("**Amplitude:** Höhe, meist von einem Gipfel zum nächsten. Sie schwankt stark, deshalb vor allem rechts und links vergleichen."),
                InfoBlock.Bullet("**Abstand der Gipfel:** Zeit zwischen zwei Stationen. Er zeigt, wo die Leitung langsam ist, und hängt weniger von Körpergröße und Hauttemperatur ab als die Latenz. Eine Auskühlung des ganzen Körpers verlängert auch ihn."),
                InfoBlock.Tip("Merkhilfe: **Spät** spricht für die Markscheide, **klein** für verlorene Fasern."),
                InfoBlock.TryIt("Finden Sie in der Kurve N75, P100 und N145. Welche zeigen nach oben?")})

            Const C2 As String = "Welche Arten gibt es?"
            add(C2, "VEP: über das Auge", Lesson.TabLead, Preset(EvokedKind.Visual), {
                InfoBlock.Para("**Visuell evozierte Potentiale** prüfen die Sehbahn vom Auge bis zur Sehrinde. Die Person schaut auf ein Schachbrett, dessen Felder die Farbe wechseln."),
                InfoBlock.Bullet("Jedes Auge einzeln, die P100 kommt nach etwa 100 ms."),
                InfoBlock.Bullet("Häufigster Grund: Verdacht auf **Sehnervenentzündung** oder Multiple Sklerose"),
                InfoBlock.Bullet("Besonders wichtig: Raum, Monitor, Abstand, Brille und Mitarbeit"),
                InfoBlock.TryIt("Mehr dazu im Abschnitt **VEP** oben in der Leiste.")})
            add(C2, "AEP: über das Ohr", Lesson.TabLead, Preset(EvokedKind.Auditory), {
                InfoBlock.Para("**Akustisch evozierte Potentiale** prüfen Hörnerv und Hirnstamm. Über einen Kopfhörer hört ein Ohr viele Klicks, das andere ein Rauschen."),
                InfoBlock.Bullet("In den ersten 10 ms kommen bis zu fünf kleine Wellen, **I bis V**."),
                InfoBlock.Bullet("Welle I entsteht im Hörnerv, die Wellen III und V im Hirnstamm."),
                InfoBlock.Bullet("Die Wellen sind kleiner als 1 µV. Man braucht etwa **2000 Klicks**."),
                InfoBlock.Bullet("Positiv zeigt hier nach **oben**. Das ist die Ausnahme."),
                InfoBlock.Tip("Vorher das Gehör prüfen: Ohrenschmalz oder Schwerhörigkeit verändern die Kurve."),
                InfoBlock.TryIt("Stellen Sie im Reiter »Gerät« nur 100 Mittelungen ein. Welche Welle bleibt am längsten sichtbar? Mehr dazu im Abschnitt **AEP** oben in der Leiste.")})
            add(C2, "SEP: über einen Nerv", Lesson.TabLead, Preset(EvokedKind.Somatosensory), {
                InfoBlock.Para("**Somatosensibel evozierte Potentiale** prüfen die Gefühlsbahn. Man reizt einen Nerv am Handgelenk oder am Innenknöchel mit kurzen Stromstößen."),
                InfoBlock.Bullet("**Arm:** N20 nach etwa 20 ms"),
                InfoBlock.Bullet("**Bein:** P40 nach etwa 40 ms. Der Weg führt durch das ganze Rückenmark."),
                InfoBlock.Bullet("Mit **1 bis 4 Kanälen** verfolgt man das Signal Station für Station. Je mehr Kanäle, desto genauer findet man den Ort einer Störung."),
                InfoBlock.TryIt("Mehr dazu in den Abschnitten **SEP Arme** und **SEP Beine**.")})
            add(C2, "MEP: vom Gehirn zum Muskel", Lesson.TabLead, Preset(EvokedKind.Motor), {
                InfoBlock.Para("**Motorisch evozierte Potentiale** gehen den umgekehrten Weg. Eine Magnetspule reizt das Gehirn, die Antwort misst man am Muskel."),
                InfoBlock.Bullet("Geprüft wird die **Pyramidenbahn**."),
                InfoBlock.Bullet("Die Antwort ist mehrere Millivolt groß, tausendmal größer als ein SEP."),
                InfoBlock.Warning("Wegen des starken Magnetfelds gibt es **Gegenanzeigen**, zum Beispiel Herzschrittmacher und Metall im Kopf. Bei Epilepsie und Schwangerschaft entscheidet die Ärztin oder der Arzt (DGKN)."),
                InfoBlock.TryIt("Mehr dazu im Abschnitt **MEP**.")})

            Const C3 As String = "Worauf ist zu achten?"
            add(C3, "Die Person vorbereiten", Lesson.TabSignal, Preset(EvokedKind.Somatosensory, Sub(s) s.Relaxed = False), {
                InfoBlock.Para("Muskeln sind der häufigste Störer. Eine entspannte Person ist die halbe Untersuchung."),
                InfoBlock.Bullet("**Erklären**, was passiert und wie es sich anfühlt. Angst spannt an."),
                InfoBlock.Bullet("**Fragen:** Beschwerden, Vorerkrankungen, Implantate, Medikamente, Sehhilfe, Gehör"),
                InfoBlock.Bullet("**Bequem lagern**, Kopf stützen, warmer und ruhiger Raum, vorher zur Toilette"),
                InfoBlock.Bullet("Schmuck, Creme und Haarspray stören, Handy aus"),
                InfoBlock.Bullet("**Körpergröße** messen. Beim SEP an Arm und Bein auch die Hauttemperatur: über 32 °C (DGKN), am besten 34 °C (FND)."),
                InfoBlock.TryIt("Schalten Sie rechts »Muskeln entspannt« ein.")})
            add(C3, "Elektroden und Widerstand", Lesson.TabLead, Preset(EvokedKind.Visual, Sub(s) s.Impedance = 16), {
                InfoBlock.Para("Bei so kleinen Signalen zählt jede Elektrode."),
                InfoBlock.Bullet("**Ausmessen** nach dem 10-20-System, nicht schätzen. Rechts und links genau gleich."),
                InfoBlock.Bullet("Übergangswiderstand **unter 5 kΩ** und an allen Elektroden ähnlich"),
                InfoBlock.Bullet("Aktive Elektrode (**−**) dort, wo die Antwort entsteht, Referenz (**+**) abseits davon"),
                InfoBlock.Bullet("Kabel kurz und gebündelt, weg von Netzkabeln"),
                InfoBlock.TryIt("Senken Sie den Widerstand rechts auf 3 kΩ und beobachten Sie das Rauschen.")})
            add(C3, "Zweimal messen", Lesson.TabDevice, Preset(EvokedKind.Visual, Sub(s) s.Averages = 10), {
                InfoBlock.Para("Rauschen kann zufällig wie eine Antwort aussehen. Darum wird **jede Messung mindestens einmal wiederholt**. Beide Kurven legt man übereinander."),
                InfoBlock.Bullet("Decken sich die Gipfel, ist die Antwort **reproduziert**."),
                InfoBlock.Bullet("Weichen sie ab: Störung suchen, mehr mitteln, wiederholen."),
                InfoBlock.Bullet("Die erlaubte Abweichung ist je nach Verfahren verschieden und steht in den Abschnitten."),
                InfoBlock.TryIt("Welche Ausschläge kommen in beiden Kurven vor, welche nur in einer? Erhöhen Sie dann die Mittelungen.")})
            add(C3, "Reizfrequenz und Netzbrummen", Lesson.TabDevice, Preset(EvokedKind.Somatosensory, Sub(s) s.LockedToMains = True), {
                InfoBlock.Para("Die Netzspannung schwingt 50-mal je Sekunde. Reizt man genau 5-mal je Sekunde, trifft jeder Reiz dieselbe Stelle dieser Schwingung. Das Brummen kommt dann immer gleich und mittelt sich nicht weg."),
                InfoBlock.Para("Deshalb nimmt man **ungerade Zahlen** wie 1,7 oder 4,7."),
                InfoBlock.Warning("Den Netzfilter bei EP möglichst **nicht** benutzen. Er verformt die Antwort und verschiebt die Gipfel."),
                InfoBlock.TryIt("Schalten Sie die glatte Zahl rechts aus.")})
            add(C3, "Normwerte", Lesson.TabLead, Preset(EvokedKind.Visual), {
                InfoBlock.Para("Ob eine Zeit normal ist, hängt auch von Gerät, Raum und Verfahren ab. Werte aus Büchern sind nur Beispiele."),
                InfoBlock.Bullet("Jedes Labor sollte **eigene Normwerte** haben oder fremde mit eigenen Messungen prüfen."),
                InfoBlock.Bullet("Grenze meist: Mittelwert plus 2 bis 2,5 Standardabweichungen"),
                InfoBlock.Bullet("**Alter** und **Körpergröße** beachten. Bei Kindern reifen die Bahnen noch, sie brauchen eigene Werte."),
                InfoBlock.Bullet("Ändert sich Gerät, Monitor oder Filter, muss man die Normwerte prüfen."),
                InfoBlock.Tip("Der **Seitenvergleich** ist oft empfindlicher als der Grenzwert: Die gesunde Seite ist die beste Norm."),
                InfoBlock.TryIt("Im Abschnitt VEP können Sie eigene Normwerte ermitteln.")})
            add(C3, "Was EP können und was nicht", Lesson.TabLead, Preset(EvokedKind.Somatosensory), {
                InfoBlock.Bullet("**Können:** zeigen, dass eine Bahn gestört ist, auch ohne Beschwerden"),
                InfoBlock.Bullet("**Können:** den Ort eingrenzen und den Verlauf beobachten"),
                InfoBlock.Bullet("**Können nicht:** die Krankheit nennen. Multiple Sklerose, Druck oder Durchblutungsstörung können gleich aussehen."),
                InfoBlock.Bullet("**Können nicht:** eine Krankheit ausschließen. Ein kleiner Herd neben der Bahn bleibt unsichtbar."),
                InfoBlock.Para("Darum braucht jede EP-Untersuchung eine **klare Frage**: Welche Bahn, welche Seite, welcher Verdacht? Danach richtet sich, was und mit wie vielen Kanälen man ableitet."),
                InfoBlock.TryIt("Weiter geht es mit dem VEP. Sie können oben auch direkt zu einem anderen Abschnitt springen.")})
            Return L
        End Function

    End Module

End Namespace
