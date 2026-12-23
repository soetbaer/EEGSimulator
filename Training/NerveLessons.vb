Option Strict On

Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    Public NotInheritable Class NerveLesson
        Public Property Chapter As String = ""
        Public Property Title As String = ""
        Public Property Blocks As New List(Of InfoBlock)
        Public Property Preset As NerveSettings
        ''' <summary>Reiter der rechten Leiste (siehe <see cref="Lesson"/>).</summary>
        Public Property RightTab As Integer
        ''' <summary>Punkt im Nervenschema, der zu Beginn erklärt wird.</summary>
        Public Property PointKey As String = "1"
    End Class

    ''' <summary>
    ''' Lektionen zur Neurographie: erst das Handwerk (reizen, ableiten, messen), dann die sechs Standardnerven
    ''' und die F-Welle, zuletzt die Befunde. Zahlen nach Leitlinien der DGKN oder mit ihrer Beteiligung, sonst nach Lehrbuch (Baum, Milnik).
    ''' </summary>
    Public Module NerveLessons

        Public Const ChapterBasics As String = "Grundlagen"
        Public Const ChapterStimulus As String = "Reizen und Ableiten"
        Public Const ChapterMeasure As String = "Messen"
        Public Const ChapterArm As String = "Nerven am Arm"
        Public Const ChapterLeg As String = "Nerven am Bein"
        Public Const ChapterFWave As String = "F-Welle"
        Public Const ChapterFindings As String = "Befunde erkennen"

        ''' <summary>Fehlerfreie Messung an einem Nerv, überall supramaximal gereizt.</summary>
        Private Function Good(id As NerveId, Optional sensory As Boolean = False, Optional finding As NerveFinding = NerveFinding.Healthy) As NerveSettings
            Dim s As New NerveSettings With {.NerveId = id, .Sensory = sensory, .Finding = finding}
            s.SetSupramaximal()
            Return s
        End Function

        Private Function GoodF(id As NerveId, Optional finding As NerveFinding = NerveFinding.Healthy) As NerveSettings
            Return Change(Good(id, finding:=finding), Sub(s) s.FWave = True)
        End Function

        Private Function Change(s As NerveSettings, edit As Action(Of NerveSettings)) As NerveSettings
            edit(s)
            Return s
        End Function

        Private Function Make(chapter As String, title As String, tab As Integer, point As String, preset As NerveSettings, ParamArray blocks As InfoBlock()) As NerveLesson
            Return New NerveLesson With {.Chapter = chapter, .Title = title, .RightTab = tab, .PointKey = point, .Preset = preset, .Blocks = blocks.ToList()}
        End Function

        Public Function Create() As List(Of NerveLesson)
            Dim L As New List(Of NerveLesson)

            ' ---------- 1. Grundlagen ----------
            L.Add(Make(ChapterBasics, "Was misst die Neurographie?", Lesson.TabLead, "1", Good(NerveId.Median),
                InfoBlock.Para("Die Neurographie prüft, wie gut ein Nerv in Arm oder Bein leitet. Ein kurzer Stromreiz auf der Haut erregt den Nerv, eine Elektrode zeichnet die Antwort auf."),
                InfoBlock.Bullet("**Motorisch:** Gereizt wird der Nerv, abgeleitet wird vom Muskel. Die Antwort ist einige Millivolt (mV) groß."),
                InfoBlock.Bullet("**Sensibel:** Gereizt und abgeleitet wird am Nerv selbst. Die Antwort ist rund tausendmal kleiner, nur einige Mikrovolt (µV)."),
                InfoBlock.Para("Oben sehen Sie den Arm mit dem N. medianus (gelb) und dem Muskel, von dem abgeleitet wird (rot). In der Mitte steht je Reizort eine Kurve, negativ nach oben. Unten stehen die Messwerte."),
                InfoBlock.Tip("Zwei Fragen beantwortet jede Kurve: **Wie schnell** kommt die Antwort? Das zeigt den Zustand der Markscheide. **Wie groß** ist sie? Das zeigt grob, wie viele Fasern arbeiten."),
                InfoBlock.TryIt("Klicken Sie im Schema nacheinander auf die Punkte 1, 2, 3, A, R und E. Darunter steht jeweils der genaue Ort.")))

            L.Add(Make(ChapterBasics, "Vom Reiz zur Leitgeschwindigkeit", Lesson.TabLead, "2", Good(NerveId.Median),
                InfoBlock.Para("Die Zeit vom Reiz bis zum Beginn der Antwort heißt **Latenz**. Je weiter weg man reizt, desto länger ist sie. Deshalb wandert die Kurve von Reizort 1 bis 3 nach rechts."),
                InfoBlock.Bullet("Die Latenz vom untersten Reizort heißt **distale motorische Latenz (DML)**. Sie enthält auch die Übertragung vom Nerv auf den Muskel."),
                InfoBlock.Bullet("Deshalb lässt sich aus der DML allein keine Leitgeschwindigkeit berechnen. Man braucht zwei Reizorte."),
                InfoBlock.Tip("**Leitgeschwindigkeit = Strecke geteilt durch Zeitunterschied.** Hier: 230 mm zwischen Handgelenk und Ellenbeuge, 7,7 − 3,5 = 4,2 ms. Das ergibt rund 55 m/s."),
                InfoBlock.TryIt("Lesen Sie die Latenzen an Reizort 2 und 3 ab und rechnen Sie den Abschnitt am Oberarm selbst aus. Die Strecke beträgt 120 mm. Unten in der Tabelle steht das Ergebnis.")))

            ' ---------- 2. Reizen und Ableiten ----------
            L.Add(Make(ChapterStimulus, "Die Elektroden an den richtigen Ort", Lesson.TabLead, "A", Good(NerveId.Median),
                InfoBlock.Para("Bei der motorischen Messung liegen drei Elektroden auf der Haut:"),
                InfoBlock.Bullet("**A, Aktiv (−):** die Ableitelektrode, mitten auf dem Muskelbauch. Dort tritt der Nerv in den Muskel ein (Endplattenregion)."),
                InfoBlock.Bullet("**R, Referenz (+):** über einer elektrisch ruhigen Stelle, also Sehne oder Knochen."),
                InfoBlock.Bullet("**E, Erde:** zwischen Reiz- und Ableitelektrode."),
                InfoBlock.Tip("Die aktive Elektrode gehört an den **Minus-Eingang** des Verstärkers, die Referenz an den **Plus-Eingang**. Dann zeigt die negative Antwort nach oben. Sind beide vertauscht, steht die Kurve auf dem Kopf."),
                InfoBlock.Warning("Beginnt die Kurve mit einem Ausschlag nach unten (positive Vorwelle), liegt die Ableitelektrode meist nicht über der Endplattenregion. Dann die Elektrode versetzen."),
                InfoBlock.Tip("Der Abstand zwischen Reizort 1 und Ableitelektrode ist festgelegt, sonst passt der Grenzwert der DML nicht. Am N. medianus nennt die S3-Leitlinie zum Karpaltunnelsyndrom 6,5 cm, ältere Quellen nennen 7 cm."),
                InfoBlock.TryIt("Wählen Sie rechts einen anderen Nerv und suchen Sie im Schema A, R und E.")))

            L.Add(Make(ChapterStimulus, "Supramaximal reizen", Lesson.TabDevice, "1", Change(Good(NerveId.Median), Sub(s) s.Currents(0) = 14),
                InfoBlock.Para("Ein schwacher Reiz erregt nur einen Teil der Nervenfasern. Die Antwort bleibt klein, und oft fehlen gerade schnelle Fasern. Dann ist auch die Latenz zu lang."),
                InfoBlock.Para("Man steigert die Reizstärke, bis die Antwort nicht mehr wächst. Danach gibt man noch etwa 20 % dazu. Das heißt **supramaximal**."),
                InfoBlock.Tip("Wie viel Strom nötig ist, unterscheidet sich stark. In Studien waren es im Mittel am Handgelenk 25 mA (N. medianus) und 19 mA (N. ulnaris), beim N. tibialis am Knöchel 56 und in der Kniekehle 69 mA (Parker 2016, Referenzstudie aus Korea 2022). Daran orientiert sich NeuroSim. Entscheidend ist immer die Kurve, nicht die Zahl."),
                InfoBlock.Warning("Ein zu schwacher Reiz sieht aus wie ein kranker Nerv. Ein viel zu starker Reiz erregt Nachbarnerven mit und verkürzt die Latenz."),
                InfoBlock.Warning("Nie in unmittelbarer Nähe eines **Herzschrittmachers** reizen (DGKN). Auch bei einem zentralen Venenkatheter nicht nahe der Einstichstelle reizen. Im Zweifel erst ärztlich klären."),
                InfoBlock.TryIt("Erhöhen Sie rechts im Reiter »Gerät« die Reizstärke an Reizort 1 langsam. Ab wann wird die Kurve nicht mehr größer? Drehen Sie danach auf über 45 mA und beobachten Sie die DML.")))

            L.Add(Make(ChapterStimulus, "Kathode und Anode", Lesson.TabLead, "1", Change(Good(NerveId.Median), Sub(s) s.Swapped = True),
                InfoBlock.Para("Der Reizblock hat zwei Pole. Erregt wird der Nerv unter der **Kathode (−)**. Sie zeigt immer zur Ableitelektrode: bei der motorischen Messung und bei der antidromen sensiblen Messung also nach distal."),
                InfoBlock.Para("Hier ist der Block verdreht. Die Kathode liegt um den Abstand der beiden Pole weiter weg, der Strom erregt den Nerv später. Die DML ist dadurch falsch zu lang."),
                InfoBlock.Tip("Sind alle Reizorte gleich verdreht, stimmt die Leitgeschwindigkeit trotzdem. Der Fehler hebt sich in der Differenz auf. An der DML und an der sensiblen Messung fällt er auf."),
                InfoBlock.TryIt("Schalten Sie rechts »Kathode und Anode vertauscht« aus und wieder ein. Vergleichen Sie im Schema die Zeichen + und − und in der Tabelle die DML.")))

            L.Add(Make(ChapterStimulus, "Tief liegende Nerven", Lesson.TabDevice, "2",
                Change(Good(NerveId.Ulnar), Sub(s) s.Currents(1) = 19),
                InfoBlock.Para("Unter dem Sulcus ulnaris liegt der N. ulnaris tief. Die Reizstärke, die am Handgelenk leicht reicht, ist hier zu schwach. Die Antwort an Reizort 2 ist kleiner als an Reizort 1 und 3."),
                InfoBlock.Bullet("Die Reizelektrode senkrecht und kräftig andrücken."),
                InfoBlock.Bullet("Die Reizstärke erhöhen."),
                InfoBlock.Bullet("Die Reizdauer von 0,2 auf 0,5 ms verlängern. Dann reicht weniger Strom."),
                InfoBlock.Warning("Ein submaximaler Reiz an nur einem Reizort täuscht einen Leitungsblock vor. Vor diesem Befund immer die Reizstärke prüfen."),
                InfoBlock.TryIt("Lassen Sie die Reizstärke an Reizort 2 gleich und stellen Sie die Reizdauer auf 0,5 ms. Beobachten Sie die Kurve. Denselben Versuch können Sie am N. tibialis in der Kniekehle machen.")))

            L.Add(Make(ChapterStimulus, "Erde und Reizartefakt", Lesson.TabLead, "E", Change(Good(NerveId.Median, sensory:=True), Sub(s) s.GroundBetween = False),
                InfoBlock.Para("Ein Teil des Reizstroms gelangt direkt zur Ableitelektrode. Das ist das **Reizartefakt** ganz links in der Kurve. Bei der kleinen sensiblen Antwort kann es den Beginn verdecken."),
                InfoBlock.Para("Hier liegt die Erde nicht zwischen Reiz und Ableitung. Das Artefakt klingt langsam ab, die Grundlinie ist schief."),
                InfoBlock.Bullet("Die Erde zwischen Reiz- und Ableitelektrode kleben."),
                InfoBlock.Bullet("Die Haut reinigen und trocknen. Feuchte Haut leitet den Strom an der Oberfläche weiter."),
                InfoBlock.Bullet("Die Anode leicht um die Kathode drehen, bis die Grundlinie gerade ist."),
                InfoBlock.Bullet("Reizkabel und Ableitkabel nicht kreuzen."),
                InfoBlock.Warning("Den 50-Hz-Filter (Sperrfilter) ausgeschaltet lassen. Er verformt die Antwort. Besser die Störquelle suchen."),
                InfoBlock.TryIt("Schalten Sie rechts »Erde liegt richtig« ein. Jetzt ist der Beginn der Antwort klar zu sehen.")))

            ' ---------- 3. Messen ----------
            L.Add(Make(ChapterMeasure, "Den Latenzmarker setzen", Lesson.TabDevice, "1",
                Change(Good(NerveId.Median), Sub(s) s.Markers = {4.6, 7.0, Nothing}),
                InfoBlock.Para("Der Marker gehört an den **Beginn** der Antwort: dort, wo die Kurve die Grundlinie zum ersten Mal verlässt. Das Gerät schlägt eine Stelle vor. Prüfen müssen Sie. Die DGKN empfiehlt dafür immer dieselbe hohe Verstärkung von **100 µV je Skalenteil**, denn dann ist der Beginn gut zu sehen."),
                InfoBlock.Para("Hier sitzen zwei Marker falsch: an Reizort 1 zu spät, an Reizort 2 zu früh. Die DML ist deshalb zu lang, und die Leitgeschwindigkeiten sind unglaubwürdig."),
                InfoBlock.Tip("Die **Amplitude** wird hier von der höchsten zur tiefsten Spitze gemessen. Manche Labore messen nur von der Grundlinie zur negativen Spitze. Grenzwerte gelten nur für dieselbe Messweise."),
                InfoBlock.TryIt("Ziehen Sie die Marker mit der Maus an den Beginn der Kurve. Genauer geht es mit den Tasten ← und →. Stellen Sie dafür rechts die Verstärkung auf 100 µV. Zum Vergleich gibt es »Marker automatisch setzen«.")))

            L.Add(Make(ChapterMeasure, "Die Strecke genau messen", Lesson.TabLead, "2",
                Change(Good(NerveId.Median), Sub(s) s.MeasuredMm = {230, 95}),
                InfoBlock.Para("Die Strecke zwischen zwei Reizorten messen Sie mit dem Maßband, von Kathode zu Kathode. Ein Fehler geht direkt in die Leitgeschwindigkeit ein."),
                InfoBlock.Para("Hier wurde der obere Abschnitt mit 9,5 statt 12 cm gemessen. Der gesunde Nerv wirkt plötzlich zu langsam."),
                InfoBlock.Bullet("Reizorte mit einem Hautstift markieren."),
                InfoBlock.Bullet("Zwischen zwei Reizorten möglichst mindestens 10 cm Abstand lassen. Je kürzer die Strecke, desto stärker wirkt jeder Messfehler."),
                InfoBlock.Bullet("Am Ellenbogen immer dieselbe Gelenkstellung verwenden wie bei den Grenzwerten des Labors."),
                InfoBlock.TryIt("Stellen Sie rechts die Strecke 2 bis 3 auf 120 mm. Prüfen Sie dann, wie stark sich 1 cm Fehler auf den langen Abschnitt 1 bis 2 auswirkt.")))

            L.Add(Make(ChapterMeasure, "Kalte Haut täuscht einen Befund vor", Lesson.TabLead, "1", Change(Good(NerveId.Median), Sub(s) s.Temperature = 28),
                InfoBlock.Para("Kalte Nerven leiten langsamer. Je Grad unter 34 °C sinkt die Leitgeschwindigkeit um etwa 1 bis 2,5 m/s, und die DML wird rund 0,2 ms länger. NeuroSim rechnet mit 2 m/s je Grad."),
                InfoBlock.Para("Diese Hand hat 28 °C. Der gesunde Nerv sieht krank aus."),
                InfoBlock.Warning("Die Hauttemperatur bei jeder Untersuchung messen. Die DGKN nennt **32 bis 34 °C** als ideal, die Grenzwerte gelten für 34 °C. Eine kalte Hand vorher erwärmen."),
                InfoBlock.Tip("Bei Kälte ist die Antwort breiter und eher etwas größer. Bei einem Verlust von Nervenfasern wäre sie kleiner."),
                InfoBlock.TryIt("Erwärmen Sie die Hand rechts Grad für Grad auf 34 °C. Bei welcher Temperatur sind alle Werte wieder im Grenzbereich?")))

            ' ---------- 4. Arm ----------
            L.Add(Make(ChapterArm, "N. medianus, motorisch", Lesson.TabLead, "1", Good(NerveId.Median),
                InfoBlock.Para("Der N. medianus ist der am häufigsten untersuchte Armnerv, meist wegen der Frage nach einem Karpaltunnelsyndrom."),
                InfoBlock.Bullet("**Ableitung:** M. abductor pollicis brevis am Daumenballen."),
                InfoBlock.Bullet("**Reizort 1:** Handgelenk, zwischen den Sehnen von M. flexor carpi radialis und M. palmaris longus."),
                InfoBlock.Bullet("**Reizort 2:** Ellenbeuge, medial der Bizepssehne."),
                InfoBlock.Bullet("**Reizort 3:** Innenseite des Oberarms."),
                InfoBlock.Tip("Der richtige Muskel zuckt sichtbar: Der Daumen bewegt sich von der Handfläche weg. Zuckt der Kleinfingerballen, reizen Sie den N. ulnaris mit."),
                InfoBlock.TryIt("Klicken Sie im Schema jeden Punkt an und zeigen Sie die Stelle am eigenen Arm.")))

            L.Add(Make(ChapterArm, "N. medianus, sensibel: Mitteln hilft", Lesson.TabDevice, "A", Change(Good(NerveId.Median, sensory:=True), Sub(s) s.Averages = 1),
                InfoBlock.Para("Gereizt wird am Handgelenk, abgeleitet mit Ringelektroden am Zeige- oder Mittelfinger. Das ist die **antidrome** Technik, gegen die natürliche Richtung. **Orthodrom** heißt umgekehrt: am Finger reizen, am Handgelenk ableiten."),
                InfoBlock.Para("Die Antwort ist so klein, dass sie bei einem einzelnen Reiz im Rauschen untergeht. Das Gerät reizt deshalb mehrmals und bildet den Mittelwert. Üblich sind etwa 20 Durchgänge, bei kleinen Antworten mehr."),
                InfoBlock.Tip("Bei der sensiblen Messung genügt ein Reizort. Kein Muskel ist beteiligt, also gilt: Leitgeschwindigkeit = Abstand geteilt durch Latenz."),
                InfoBlock.Warning("Antidrom kann eine Muskelantwort die Kurve überlagern. Sie kommt später und ist breiter als die Antwort des Nervs."),
                InfoBlock.TryIt("Erhöhen Sie rechts im Reiter »Gerät« die Zahl der Durchgänge von 1 auf 5 und dann auf 20.")))

            L.Add(Make(ChapterArm, "N. ulnaris", Lesson.TabLead, "2", Good(NerveId.Ulnar),
                InfoBlock.Para("Der N. ulnaris zieht am Ellenbogen durch den Sulcus ulnaris. Dort ist er leicht zu verletzen. Deshalb wird unter und über dem Sulcus gereizt."),
                InfoBlock.Bullet("**Ableitung:** M. abductor digiti minimi am Kleinfingerballen."),
                InfoBlock.Bullet("**Reizort 1:** Handgelenk, neben der Sehne des M. flexor carpi ulnaris."),
                InfoBlock.Bullet("**Reizort 2:** 5 bis 6 cm unter dem Sulcus."),
                InfoBlock.Bullet("**Reizort 3:** 5 bis 6 cm über dem Sulcus, Innenseite des Oberarms."),
                InfoBlock.Tip("Die Leitlinie zum Kubitaltunnelsyndrom verlangt für den Abschnitt am Ellenbogen **mehr als 10 cm** Abstand und dieselbe Gelenkstellung wie bei den Grenzwerten. Die DGKN nennt einen um 100 bis 130° gebeugten Ellenbogen."),
                InfoBlock.Warning("Am Oberarm liegen N. ulnaris und N. medianus nah beieinander. Zu viel Strom reizt beide."),
                InfoBlock.TryIt("Wechseln Sie rechts auf »Sensibel«. Die Ringelektroden sitzen jetzt am Kleinfinger.")))

            L.Add(Make(ChapterArm, "N. radialis", Lesson.TabLead, "1", Good(NerveId.Radial),
                InfoBlock.Para("Der N. radialis streckt Hand und Finger. Typisch ist die Frage nach einer Fallhand."),
                InfoBlock.Bullet("**Ableitung:** M. extensor indicis an der Streckseite des Unterarms."),
                InfoBlock.Bullet("**Reizort 1:** laterale Ellenbeuge, medial des M. brachioradialis."),
                InfoBlock.Bullet("**Reizort 2:** Außenseite des mittleren Oberarmdrittels."),
                InfoBlock.Bullet("**Reizort 3:** Achsel."),
                InfoBlock.Tip("Beim sensiblen N. radialis liegt die Ableitelektrode auf dem Handrücken zwischen Daumen und Zeigefinger. Der Nerv lässt sich dort oft über der Sehne tasten."),
                InfoBlock.Warning("Die Amplitude hängt hier besonders stark vom Ort der Elektrode ab. Eine kleine positive Vorwelle ist hier oft nicht zu vermeiden. Die Lehrbücher nennen sehr verschiedene Werte. Vergleichen Sie mit der Gegenseite und mit den Werten Ihres Labors."),
                InfoBlock.TryIt("Reizen Sie an Reizort 1 mit wenig Strom und verlängern Sie dann die Reizdauer. Auch hier liegt der Nerv tief.")))

            ' ---------- 5. Bein ----------
            L.Add(Make(ChapterLeg, "N. peronaeus", Lesson.TabLead, "2", Good(NerveId.Peroneal),
                InfoBlock.Para("Der N. peronaeus (auch N. fibularis) hebt Fuß und Zehen. Am Fibulaköpfchen liegt er direkt auf dem Knochen und ist leicht zu drücken, zum Beispiel durch übereinandergeschlagene Beine oder einen Gips."),
                InfoBlock.Bullet("**Ableitung:** M. extensor digitorum brevis auf dem Fußrücken."),
                InfoBlock.Bullet("**Reizort 1:** Sprunggelenk, lateral der Sehne des M. tibialis anterior."),
                InfoBlock.Bullet("**Reizort 2:** unterhalb des Fibulaköpfchens."),
                InfoBlock.Bullet("**Reizort 3:** Kniekehle außen, oberhalb des Fibulaköpfchens, mindestens 10 cm von Reizort 2 (DGKN)."),
                InfoBlock.Tip("Sensibel misst man den N. peronaeus superficialis am Fußrücken. Seine Amplitude beurteilt man im Seitenvergleich."),
                InfoBlock.TryIt("Vergleichen Sie die Leitgeschwindigkeit mit der am Arm. Am Bein sind die Werte auch bei Gesunden niedriger.")))

            L.Add(Make(ChapterLeg, "N. tibialis", Lesson.TabDevice, "2",
                Change(Good(NerveId.Tibial), Sub(s) s.Currents(1) = 42),
                InfoBlock.Para("Der N. tibialis versorgt die Fußsohle. Er wird hinter dem Innenknöchel und in der Kniekehle gereizt."),
                InfoBlock.Bullet("**Ableitung:** M. abductor hallucis im Fußgewölbe."),
                InfoBlock.Bullet("**Reizort 1:** hinter dem Innenknöchel (Malleolus medialis)."),
                InfoBlock.Bullet("**Reizort 2:** Kniekehle, etwa mittig bis 1 cm lateral."),
                InfoBlock.Warning("In der Kniekehle liegt der Nerv tief. Hier ist der Reiz noch zu schwach, die Antwort wirkt wie ein Leitungsblock."),
                InfoBlock.TryIt("Erhöhen Sie an Reizort 2 die Reizstärke oder verlängern Sie die Reizdauer, bis die Amplitude nicht mehr wächst.")))

            L.Add(Make(ChapterLeg, "N. suralis", Lesson.TabLead, "A", Good(NerveId.Sural),
                InfoBlock.Para("Der N. suralis ist ein rein sensibler Hautnerv am Außenrand des Fußes. Er ist einer der wichtigsten Nerven bei der Frage nach einer Polyneuropathie, weil diese oft an den längsten Nerven beginnt."),
                InfoBlock.Bullet("**Ableitung:** zwischen Außenknöchel und Achillessehne."),
                InfoBlock.Bullet("**Reizort:** Wade, unteres Drittel, 1 bis 2 cm lateral der Mittellinie, etwa 15 cm über der Ableitelektrode."),
                InfoBlock.Tip("Es zuckt kein Muskel. Ob Sie richtig liegen, erkennen Sie nur an der Kurve und daran, dass die Person ein Kribbeln am Fußaußenrand spürt."),
                InfoBlock.Warning("Kalte Füße sind häufig. Vor der Messung die Temperatur prüfen und den Fuß erwärmen."),
                InfoBlock.Tip("Mit dem Alter werden die Werte kleiner. Die Grenzwerte hier gelten unter 40 Jahren. Über 60 Jahren nennt Baum 38,1 m/s und 3,5 µV. Fehlt die Antwort bei geschwollenen oder sehr kräftigen Beinen, ist das allein kein Befund."),
                InfoBlock.TryIt("Kühlen Sie den Fuß rechts auf 28 °C. Bei welchem Wert wird die Leitgeschwindigkeit auffällig?")))

            ' ---------- 6. F-Welle ----------
            L.Add(Make(ChapterFWave, "Was ist die F-Welle?", Lesson.TabLead, "1", GoodF(NerveId.Median),
                InfoBlock.Para("Ein Reiz am Handgelenk läuft in beide Richtungen. Nach unten zum Muskel: Das gibt die **M-Antwort**. Und nach oben zum Rückenmark. Dort antworten einige wenige Nervenzellen und schicken die Erregung zurück. Kurz darauf zuckt der Muskel ein zweites Mal, ganz schwach. Das ist die **F-Welle**."),
                InfoBlock.Bullet("Sie ist klein: höchstens 5 bis 10 % der M-Antwort (DGKN)."),
                InfoBlock.Bullet("Sie kommt spät: am Arm im Mittel nach rund 27 ms, am Bein je nach Körpergröße nach rund 43 bis 50 ms (Baum)."),
                InfoBlock.Bullet("Sie wechselt: Bei jedem Reiz antworten andere Zellen. Latenz und Form ändern sich, manchmal bleibt sie aus."),
                InfoBlock.Tip("Die F-Welle ist kein Reflex, sie braucht nur motorische Fasern. Sie prüft den **ganzen Weg** bis zum Rückenmark, auch den Teil nahe der Wurzel, den man mit den üblichen Reizorten nicht erreicht."),
                InfoBlock.Para("In der Mitte stehen alle zehn Reize untereinander. Links der Trennlinie sehen Sie die M-Antworten, rechts zehnmal größer die F-Wellen."),
                InfoBlock.TryIt("Vergleichen Sie die zehn Zeilen: Die M-Antwort ist immer gleich, die F-Welle nicht. In welchen Zeilen fehlt sie?")))

            L.Add(Make(ChapterFWave, "F-Wellen richtig ableiten", Lesson.TabLead, "1", Change(GoodF(NerveId.Ulnar), Sub(s) s.Swapped = True),
                InfoBlock.Para("Die Elektroden kleben wie bei der motorischen Messung. Gereizt wird ganz distal, also an Reizort 1. Anders ist der Reizblock: Die **Kathode (−) zeigt jetzt zum Rückenmark**."),
                InfoBlock.Bullet("**Supramaximal** reizen, mindestens 10-mal, einer alle 2 Sekunden."),
                InfoBlock.Bullet("**Zeitachse** 10 ms je Skalenteil, für die F-Welle ein Zehntel der Verstärkung der M-Antwort (DGKN)."),
                InfoBlock.Bullet("**Filter** 100 Hz bis 10 kHz (DGKN)."),
                InfoBlock.Para("Hier liegt der Block noch wie bei der motorischen Messung. Der Weg zum Rückenmark wird dadurch um den Abstand der Pole länger."),
                InfoBlock.Warning("Ist die M-Antwort kleiner als 2 mV, sind keine F-Wellen zu erwarten (Baum). Ein zu schwacher Reiz lässt sie ebenfalls verschwinden."),
                InfoBlock.TryIt("Schalten Sie rechts »Kathode und Anode vertauscht« aus. Beobachten Sie im Schema die Zeichen + und − und in der Tabelle die kürzeste F-Latenz. Senken Sie dann im Reiter »Gerät« die Reizstärke.")))

            L.Add(Make(ChapterFWave, "Latenz, Streuung und Häufigkeit", Lesson.TabDevice, "1",
                Change(GoodF(NerveId.Tibial), Sub(s) s.Markers = {Nothing, 41.5, Nothing}),
                InfoBlock.Para("Eine einzelne F-Welle sagt wenig. Ausgewertet wird die ganze Serie:"),
                InfoBlock.Bullet("**Kürzeste F-Latenz:** die schnellsten Fasern. Der wichtigste Wert."),
                InfoBlock.Bullet("**F minus M:** ohne den Weg vom Reizort zum Muskel. So stört eine Engstelle am Handgelenk oder Knöchel nicht."),
                InfoBlock.Bullet("**Chronodispersion:** längste minus kürzeste F-Latenz. Unauffällig sind am Arm bis 4 ms, am Bein bis 6 ms (Milnik)."),
                InfoBlock.Bullet("**Persistenz:** Wie viele Reize lösen eine F-Welle aus? Üblich sind über 50 % (Milnik). Am N. peronaeus ist sie oft niedriger, dort ist auch eine fehlende F-Welle kein sicherer Befund (Baum)."),
                InfoBlock.Tip("Je länger der Weg, desto später die F-Welle. Am Bein gelten die Grenzwerte deshalb je **Körpergröße**. Immer auch die Gegenseite messen."),
                InfoBlock.TryIt("Der Marker für die kürzeste F-Latenz sitzt zu früh, neben jeder Welle. Ziehen Sie ihn an den Beginn der ersten F-Welle. Ändern Sie dann im Reiter »Ableitung« die Körpergröße.")))

            L.Add(Make(ChapterFWave, "Störer: Anspannung und A-Welle", Lesson.TabLead, "A",
                Change(GoodF(NerveId.Median), Sub(s)
                                                  s.Relaxed = False
                                                  s.AWave = True
                                              End Sub),
                InfoBlock.Para("Hier ist die Hand angespannt. Die Muskelaktivität ist so groß wie die F-Wellen, nichts lässt sich sicher ablesen."),
                InfoBlock.Bullet("Die Hand bequem ablegen und um Entspannung bitten."),
                InfoBlock.Bullet("Langsam reizen und den Reiz ankündigen."),
                InfoBlock.Para("Ist der Muskel entspannt, bleibt noch etwas übrig: eine kleine Welle, die bei jedem Reiz an **genau derselben Stelle** steht. Das ist eine **A-Welle** (Axonreflex). Sie liegt meist zwischen M-Antwort und F-Welle."),
                InfoBlock.Tip("F-Welle: wechselt von Reiz zu Reiz. A-Welle: immer gleich. Setzen Sie den Marker der kürzesten F-Latenz nie auf eine A-Welle."),
                InfoBlock.Warning("A-Wellen sind ein empfindlicher, aber unspezifischer Hinweis auf eine entzündliche Polyneuropathie (DGKN). Sie gehören in den Bericht."),
                InfoBlock.TryIt("Schalten Sie rechts »Muskel entspannt« ein und suchen Sie die A-Welle. Im Reiter »Signal« lässt sie sich ausschalten.")))

            ' ---------- 7. Befunde ----------
            L.Add(Make(ChapterFindings, "Karpaltunnelsyndrom", Lesson.TabSignal, "1", Good(NerveId.Median, finding:=NerveFinding.Entrapment),
                InfoBlock.Para("Im Karpaltunnel am Handgelenk wird der N. medianus eingeengt. Die Markscheide leidet zuerst, die Leitung wird dort langsam."),
                InfoBlock.Bullet("**Motorisch:** Die DML ist verlängert. Am Unterarm leitet der Nerv normal."),
                InfoBlock.Bullet("**Sensibel:** Die Leitgeschwindigkeit zwischen Handgelenk und Finger ist verlangsamt. Das fällt oft früher auf als die motorische Störung."),
                InfoBlock.Tip("Die Leitlinie nennt als auffällig: DML über 4,2 ms bei 6,5 cm Abstand und eine sensible Leitgeschwindigkeit unter 46,9 m/s (34 °C, unter 60 Jahren)."),
                InfoBlock.Warning("Immer auch den N. ulnaris derselben Hand messen. Ist er ebenfalls langsam, spricht das gegen eine reine Engstelle im Karpaltunnel. Auffällig ist nach DGKN, wenn die DML des N. medianus mehr als 1,0 ms länger oder seine sensible Leitgeschwindigkeit mehr als 8 m/s niedriger ist als am N. ulnaris."),
                InfoBlock.TryIt("Wechseln Sie im Reiter »Ableitung« auf »Sensibel«. Vergleichen Sie danach im Reiter »Signal« mit »Gesund«.")))

            L.Add(Make(ChapterFindings, "Sulcus-ulnaris-Syndrom", Lesson.TabSignal, "3",
                Good(NerveId.Ulnar, finding:=NerveFinding.Entrapment),
                InfoBlock.Para("Am Ellenbogen wird der N. ulnaris im Sulcus oder im Kubitaltunnel gedrückt. Gestört ist nur der kurze Abschnitt zwischen Reizort 2 und 3."),
                InfoBlock.Bullet("Handgelenk und Unterarm sind unauffällig."),
                InfoBlock.Bullet("Über den Ellenbogen leitet der Nerv deutlich langsamer."),
                InfoBlock.Bullet("Die Antwort von oberhalb ist kleiner als die von unterhalb."),
                InfoBlock.Tip("Die Leitlinie zum Kubitaltunnelsyndrom wertet als auffällig: am Ellenbogen mehr als **18 m/s langsamer** als am Unterarm, oder von unter nach über dem Sulcus ein Abfall der Amplitude um mindestens **20 %**. Ihre Gültigkeit ist abgelaufen, eine neuere Fassung geht vor."),
                InfoBlock.Warning("Der Grenzwert ist bewusst hoch, weil Messfehler auf der kurzen Strecke häufig sind. Eine kleine Antwort von oben kann auch an einer Nervenverbindung am Unterarm liegen (Martin-Gruber-Anastomose). Zum Ausschluss reizt man zusätzlich den N. medianus am Ellenbogen und leitet weiter vom Kleinfingerballen ab."),
                InfoBlock.TryIt("Vergleichen Sie die Kurven von Reizort 2 und 3. Verkürzen Sie dann im Reiter »Ableitung« die Strecke 2 bis 3 um 1 cm: Wie stark ändert sich der Wert?")))

            L.Add(Make(ChapterFindings, "Leitungsblock am Fibulaköpfchen", Lesson.TabSignal, "3",
                Good(NerveId.Peroneal, finding:=NerveFinding.Entrapment),
                InfoBlock.Para("Nach längerem Druck auf das Fibulaköpfchen hängt der Fuß. Die Nervenfasern leben noch, aber viele leiten über die Druckstelle nicht mehr weiter. Das heißt **Leitungsblock**."),
                InfoBlock.Bullet("Von unterhalb gereizt ist die Antwort fast normal."),
                InfoBlock.Bullet("Von oberhalb gereizt ist sie viel kleiner, und der Abschnitt ist mehr als 10 m/s langsamer als der Unterschenkel."),
                InfoBlock.Tip("Fällt die Amplitude zwischen zwei Reizorten um mehr als die Hälfte ab, spricht das nach DGKN für einen Leitungsblock. Die Aussicht auf Erholung ist meist gut, solange die Fasern erhalten sind. Wie viele Fasern untergegangen sind, zeigt nach 5 bis 7 Tagen die Amplitude am Sprunggelenk im Vergleich mit der Gegenseite."),
                InfoBlock.Warning("Vorher ausschließen: Reizstärke in der Kniekehle zu gering, Reizelektrode neben dem Nerv."),
                InfoBlock.TryIt("Senken Sie im Reiter »Gerät« die Reizstärke an Reizort 3. Sie sehen: Ein schwacher Reiz macht dasselbe Bild noch schlimmer. Stellen Sie dann »Gesund« ein und wiederholen Sie es.")))

            L.Add(Make(ChapterFindings, "Verlust von Nervenfasern", Lesson.TabSignal, "1", Good(NerveId.Peroneal, finding:=NerveFinding.AxonLoss),
                InfoBlock.Para("Gehen Nervenfasern (Axone) zugrunde, tragen weniger Fasern zur Antwort bei. Die übrigen leiten fast normal schnell."),
                InfoBlock.Bullet("Die Amplitude ist an **allen** Reizorten klein."),
                InfoBlock.Bullet("Latenz und Leitgeschwindigkeit sind normal oder nur wenig verändert. Bei schwerem Faserverlust kann das Tempo auf etwa 80 % des unteren Grenzwerts sinken."),
                InfoBlock.Tip("Beim Leitungsblock ist nur die Antwort von oberhalb klein, beim Faserverlust sind alle klein."),
                InfoBlock.Warning("Kleine Antworten haben auch harmlose Ursachen: zu schwacher Reiz, falsch sitzende Elektrode, geschwollene Haut. Erst die Technik prüfen."),
                InfoBlock.TryIt("Messen Sie auch den N. suralis: Nerv wechseln, im Reiter »Signal« »Verlust von Nervenfasern« wählen. Reichen 20 Durchgänge für die kleine Antwort?")))

            L.Add(Make(ChapterFindings, "Geschädigte Markscheiden", Lesson.TabSignal, "1", Good(NerveId.Median, finding:=NerveFinding.Demyelination),
                InfoBlock.Para("Bei manchen Polyneuropathien ist die Markscheide auf ganzer Länge geschädigt (Demyelinisierung). Dann leitet der ganze Nerv langsam."),
                InfoBlock.Bullet("DML verlängert, Leitgeschwindigkeit in **allen** Abschnitten niedrig, nach DGKN in der Regel unter 30 m/s."),
                InfoBlock.Bullet("Die Fasern sind unterschiedlich schnell. Die Antwort wird breit und flacher, je weiter oben man reizt. Das heißt **zeitliche Dispersion**."),
                InfoBlock.Tip("Engstelle: ein Abschnitt langsam. Demyelinisierung: alle Abschnitte langsam."),
                InfoBlock.Warning("Auch Dispersion senkt die Amplitude. Bevor man von einem Leitungsblock spricht, muss man die Breite der Antwort ansehen."),
                InfoBlock.TryIt("Vergleichen Sie die Breite der drei Kurven. Stellen Sie dann »Gesund« ein: Die drei Antworten sehen fast gleich aus.")))

            L.Add(Make(ChapterFindings, "Schädigung nahe der Wurzel", Lesson.TabSignal, "1", GoodF(NerveId.Median, NerveFinding.Proximal),
                InfoBlock.Para("Beim **Guillain-Barré-Syndrom (GBS)** entzünden sich die Nerven oft zuerst nahe der Wurzel. Dort liegt kein Reizort. Die übliche Messung an Arm und Bein kann in den ersten Tagen normal sein."),
                InfoBlock.Bullet("M-Antwort und DML sind normal."),
                InfoBlock.Bullet("Die F-Wellen kommen **zu spät** (Leitung verlangsamt) oder **zu selten** (Leitungsblock)."),
                InfoBlock.Tip("Bei Verdacht auf ein GBS gehören F-Welle und A-Welle deshalb zur Untersuchung dazu (DGKN, bei Kindern ausdrücklich genannt)."),
                InfoBlock.Warning("Beim Bandscheibenvorfall mit Druck auf eine einzelne Wurzel hilft die F-Welle nicht weiter (DGKN). Der Muskel wird aus mehreren Wurzeln versorgt, die gesunden liefern weiter normale F-Wellen."),
                InfoBlock.TryIt("Wechseln Sie im Reiter »Ableitung« auf »Motorisch«: Alle Werte sind normal. Vergleichen Sie danach die F-Wellen mit »Geschädigte Markscheiden«.")))

            L.Add(Make(ChapterFindings, "Übungsfall: Erst die Technik, dann der Befund", Lesson.TabDevice, "1",
                Change(Good(NerveId.Median, finding:=NerveFinding.Entrapment), Sub(s)
                                                                                 s.Temperature = 30
                                                                                 s.Currents(1) = 20
                                                                                 s.Markers = {Nothing, 12.8, Nothing}
                                                                             End Sub),
                InfoBlock.Para("Eine Person kommt mit nächtlichem Kribbeln in der Hand. Die Messung sieht schlimm aus: Fast alles scheint verlangsamt. Mehrere Fehler sind versteckt."),
                InfoBlock.Bullet("Stimmt die Hauttemperatur?"),
                InfoBlock.Bullet("Sind alle Reizorte supramaximal gereizt?"),
                InfoBlock.Bullet("Sitzen alle Marker am Beginn der Antwort?"),
                InfoBlock.TryIt("Beheben Sie einen Fehler nach dem anderen. Unten steht jeweils, was noch nicht stimmt. Welcher Befund bleibt übrig, wenn die Technik in Ordnung ist? Messen Sie zur Bestätigung auch sensibel und zum Vergleich den N. ulnaris.")))

            Return L
        End Function

    End Module

End Namespace
