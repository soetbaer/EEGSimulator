Option Strict On

Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    ''' <summary>
    ''' Lektionen zu den SEP der Arme und Beine. Kern sind die Kapitel zu 1, 2, 3 und 4 Kanälen, jeweils mit
    ''' Warum, Wann, Wo und Wie. Zahlen nach der DGKN, sonst nach Stöhr, Milnik, Baum und dem FND-Skript 2022.
    ''' </summary>
    Public Module SepLessons

        Private Function Preset(limb As SepLimb, channels As Integer, Optional edit As Action(Of SepSettings) = Nothing) As SepSettings
            Dim s As New SepSettings(limb) With {.Channels = channels}
            If edit IsNot Nothing Then edit(s)
            Return s
        End Function

        Private Function KeyFor(site As SepSite) As String
            Return site.ToString()
        End Function

        Private Sub Add(list As List(Of EvokedLesson(Of SepSettings)), chapter As String, title As String, tab As Integer, point As String, preset As SepSettings, ParamArray blocks As InfoBlock())
            list.Add(EvokedLesson(Of SepSettings).Make(chapter, title, tab, point, preset, blocks))
        End Sub

        ' =====================================================================
        '  Arme
        ' =====================================================================

        Public Function CreateArm() As List(Of EvokedLesson(Of SepSettings))
            Dim L As New List(Of EvokedLesson(Of SepSettings))
            Const Arm As SepLimb = SepLimb.Arm

            Const C1 As String = "Vom Handgelenk zur Hirnrinde"
            Add(L, C1, "Der Weg des Reizes", Lesson.TabLead, "S", Preset(Arm, 4),
                InfoBlock.Para("Beim **SEP** (somatosensibel evoziertes Potential) reizt man einen Nerv mit kurzen Stromstößen und verfolgt, wann das Signal an den Stationen bis zum Gehirn ankommt."),
                InfoBlock.Bullet("**Armgeflecht** am Schlüsselbein, nach etwa 10 ms: N9"),
                InfoBlock.Bullet("**Halsmark**, nach etwa 13 ms: N13a"),
                InfoBlock.Bullet("**Übergang zum Hirnstamm**, kurz danach: N13b, auch N14 genannt"),
                InfoBlock.Bullet("**Hirnrinde** der Gegenseite, nach etwa 20 ms: N20"),
                InfoBlock.Para("Geprüft werden die **Hinterstränge**. Sie melden Berührung, Vibration und Lage. Schmerz und Temperatur laufen über andere Bahnen und werden vom SEP nicht erfasst."),
                InfoBlock.Tip("Das N steht für negativ, die Zahl für die ungefähre Zeit in ms. Negativ zeigt nach oben."),
                InfoBlock.TryIt("Klicken Sie die Punkte 4, 3, 2 und 1 der Reihe nach an. Die Farbe jedes Punkts finden Sie unten an seiner Kurve wieder."))
            Add(L, C1, "Wann hilft ein Arm-SEP?", Lesson.TabSignal, KeyFor(SepSite.Cortex), Preset(Arm, 4, Sub(s) s.Finding = SepFinding.Brain),
                InfoBlock.Para("Das Arm-SEP beantwortet zwei Fragen: **Ist die Gefühlsbahn gestört?** Und wenn ja: **Wo?** Es findet auch Störungen, die noch keine Beschwerden machen."),
                InfoBlock.Bullet("Verdacht auf Multiple Sklerose"),
                InfoBlock.Bullet("Enge im Halskanal, Schädigung des Halsmarks"),
                InfoBlock.Bullet("Schädigung des Armgeflechts, zum Beispiel nach einem Motorradunfall"),
                InfoBlock.Bullet("Unklare Gefühlsstörung am Arm"),
                InfoBlock.Bullet("Koma nach Sauerstoffmangel und Überwachung bei Operationen"),
                InfoBlock.Warning("Ein SEP nennt den **Ort**, nie die Krankheit. Ein normales SEP schließt eine Krankheit nicht aus."),
                InfoBlock.TryIt("Im Bild markiert der Blitz die Störung. Welche Kurve verändert sich, welche bleiben normal?"))

            Const C2 As String = "Reizen und ableiten"
            Add(L, C2, "Richtig reizen", Lesson.TabDevice, "S", Preset(Arm, 2, Sub(s) s.Strength = SepStrength.Weak),
                InfoBlock.Para("Standard ist der **N. medianus am Handgelenk**, zwischen den beiden tastbaren Sehnen in der Mitte. Bei passender Frage geht auch der N. ulnaris auf der Kleinfingerseite."),
                InfoBlock.Bullet("**Kathode (−) zum Körper**, Anode (+) zur Hand"),
                InfoBlock.Bullet("Rechteckreiz, 0,1 bis 0,2 ms lang"),
                InfoBlock.Bullet("**4 mA über der motorischen Schwelle:** Der Daumen zuckt deutlich (DGKN)."),
                InfoBlock.Bullet("Rein sensible Nerven: das 3- bis 4-Fache der Schwelle, bei der die Person den Reiz gerade spürt"),
                InfoBlock.Bullet("**3 bis 5 Reize je Sekunde**, eine ungerade Zahl wie 4,7. Sonst mittelt sich das Netzbrummen nicht weg."),
                InfoBlock.Warning("Zucken auch Ring- und Kleinfinger, wird der N. ulnaris mitgereizt. Reizkopf neu setzen oder Stärke senken."),
                InfoBlock.TryIt("Hier ist der Reiz zu schwach. Stellen Sie rechts die richtige Reizstärke ein. Drehen Sie danach den Reizkopf um und achten Sie auf die Latenz."))
            Add(L, C2, "Elektroden ausmessen", Lesson.TabLead, KeyFor(SepSite.Cortex), Preset(Arm, 4),
                InfoBlock.Para("Genaues Ausmessen ist wichtig, besonders im Seitenvergleich. Übergangswiderstand überall **unter 5 kΩ**."),
                InfoBlock.Bullet("**C3' und C4':** 2 bis 3 cm hinter C3 und C4. Das entspricht etwa CP3 und CP4."),
                InfoBlock.Bullet("**HWK2:** 4 bis 6 cm unter dem Inion"),
                InfoBlock.Bullet("**HWK7:** der Wirbel, der am Nacken am stärksten vorspringt"),
                InfoBlock.Bullet("**Erb-Punkt:** 2 bis 4 cm über der Mitte des Schlüsselbeins"),
                InfoBlock.Bullet("**Fz (+):** Referenz, vorn in der Mitte am Haaransatz"),
                InfoBlock.Bullet("**Erde:** zwischen Reiz und Ableitung, am Unterarm"),
                InfoBlock.Warning("Rechts reizen, **links** über der Hirnrinde ableiten. Die Bahn kreuzt im Hirnstamm zur Gegenseite."),
                InfoBlock.TryIt("Setzen Sie die Elektrode rechts auf die Seite des Reizes. Was bleibt von der N20 übrig?"))
            Add(L, C2, "Mitteln und wiederholen", Lesson.TabDevice, KeyFor(SepSite.Cord), Preset(Arm, 4, Sub(s) s.Averages = 100),
                InfoBlock.Para("Ein SEP ist nur wenige Mikrovolt groß, das EEG und die Muskeln sind viel größer. Deshalb wird gemittelt."),
                InfoBlock.Bullet("**250 bis 2000 Reize** je Durchgang (DGKN). Für die Hirnrinde genügt weniger, für den Nacken braucht man meist 500 bis 1000."),
                InfoBlock.Bullet("Jede Seite **mindestens zweimal**. Beide Durchgänge dürfen um höchstens **0,25 ms** und 20 % der Amplitude abweichen."),
                InfoBlock.Bullet("**Filter:** Hirnrinde höchstens 5 Hz bis mindestens 1000 Hz, Hals und Rücken unter 10 Hz bis mindestens 1000 Hz"),
                InfoBlock.Bullet("**Analysezeit:** 50 ms"),
                InfoBlock.TryIt("Mit 100 Reizen liegen die Durchgänge auseinander. Ab welcher Zahl sind sie reproduziert?"))
            Add(L, C2, "Vier Störungen, vier Muster", Lesson.TabLead, "S", Preset(Arm, 4, Sub(s) s.Relaxed = False),
                InfoBlock.Para("Bevor man an eine Krankheit denkt, muss die Untersuchung stimmen."),
                InfoBlock.Bullet("**Angespannte Muskeln:** schnelle Zacken, vor allem am Nacken. Halb aufgerichtet lagern, Kopf stützen, Mund leicht öffnen, Augen schließen."),
                InfoBlock.Bullet("**Kalte Haut:** Alles kommt später, die Abstände zwischen den Gipfeln kaum. Die Haut soll über 32 °C warm sein (DGKN), am besten 34 °C (FND)."),
                InfoBlock.Bullet("**Netzbrummen:** gleichmäßige Wellen im Abstand von 20 ms. Kabel, Widerstände und Reizfrequenz prüfen."),
                InfoBlock.Bullet("**Verpolter Reizkopf:** Alles kommt etwa 0,8 ms zu spät."),
                InfoBlock.Tip("Schmuck, Perücke, Creme und Schminke vorher entfernen, Handy ausschalten. Eine gute Erklärung entspannt mehr als jedes Medikament."),
                InfoBlock.TryIt("Entspannen Sie die Person. Senken Sie dann die Hauttemperatur auf 28 °C und vergleichen Sie Latenzen und Abstände in der Tabelle."))

            Const K1 As String = "1 Kanal: nur die Hirnrinde"
            Add(L, K1, "Warum und wann ein Kanal?", Lesson.TabLead, KeyFor(SepSite.Cortex), Preset(Arm, 1),
                InfoBlock.Para("**Warum?** Die N20 ist groß und leicht zu finden. Ein Kanal zeigt schnell, ob das Signal in der Hirnrinde ankommt."),
                InfoBlock.Para("**Wann?** Wenn nur diese Frage zählt oder wenn sich vom Rücken nichts ableiten lässt:"),
                InfoBlock.Bullet("Reiz im Gesicht (Trigeminus) oder an einem Hautstreifen (Dermatom): Hier gibt es keine brauchbare Antwort vom Rücken."),
                InfoBlock.Bullet("Seitenvergleich als grober Überblick"),
                InfoBlock.Warning("Für die übliche Untersuchung reicht das nicht. Die DGKN verlangt am Arm **mindestens zwei Kanäle** und empfiehlt vier."),
                InfoBlock.TryIt("Suchen Sie die N20 und die positive Welle danach, die P25. Die Höhe von N20 bis P25 ist die Amplitude."))
            Add(L, K1, "Wo und wie?", Lesson.TabLead, "R", Preset(Arm, 1, Sub(s) s.Side = 1),
                InfoBlock.Para("**Wo?** Aktive Elektrode (−) über der Hirnrinde gegenüber dem Reiz, Referenz (+) auf Fz."),
                InfoBlock.Bullet("Reiz rechts: **CP3 (C3') gegen Fz**"),
                InfoBlock.Bullet("Reiz links: **CP4 (C4') gegen Fz**"),
                InfoBlock.Para("**Wie?** Filter 5 bis 2000 Hz, 50 ms Analysezeit, mindestens zwei Durchgänge je Seite."),
                InfoBlock.Bullet("N20 höchstens **22,3 ms**"),
                InfoBlock.Bullet("Seitenunterschied höchstens **1,1 ms**"),
                InfoBlock.Bullet("Amplitude: auffällig, wenn eine Seite um mehr als die Hälfte kleiner ist"),
                InfoBlock.Tip("Die Grenzwerte stammen von Stöhr (Mittelwert plus 2,5 Standardabweichungen). Jedes Labor sollte sie mit eigenen Messungen prüfen."),
                InfoBlock.TryIt("Schalten Sie rechts die gereizte Seite um. Welche Kopfelektrode wird jetzt benutzt?"))
            Add(L, K1, "Was ein Kanal nicht zeigt", Lesson.TabSignal, KeyFor(SepSite.Cortex), Preset(Arm, 1, Sub(s) s.Finding = SepFinding.Roots),
                InfoBlock.Para("Die N20 kommt rechts zu spät. Mehr verrät diese Kurve nicht. Die Bremse kann im Arm, im Armgeflecht, im Halsmark oder im Gehirn sitzen."),
                InfoBlock.Para("Auch eine lange Strecke täuscht: Bei großen Menschen und kalter Haut kommt die N20 später, ohne dass etwas krank ist."),
                InfoBlock.TryIt("Wechseln Sie rechts zwischen den Befunden. Die N20 kommt immer zu spät, und Sie sehen nicht, warum. Schalten Sie dann im Reiter »Ableitung« weitere Kanäle dazu."))

            Const K2 As String = "2 Kanäle: dazu HWK7"
            Add(L, K2, "Warum und wann zwei Kanäle?", Lesson.TabLead, KeyFor(SepSite.Cord), Preset(Arm, 2),
                InfoBlock.Para("**Warum?** Der Kanal über HWK7 misst die Ankunft im Rückenmark, die **N13a**. Der Abstand von dort bis zur N20 zeigt allein die Leitung in Halsmark und Gehirn. Er heißt **zentrale Überleitungszeit**."),
                InfoBlock.Bullet("Armlänge und kalte Haut spielen für den Abstand kaum eine Rolle."),
                InfoBlock.Bullet("Arm (peripher) und Rückenmark mit Gehirn (zentral) lassen sich trennen."),
                InfoBlock.Para("**Wann?** Immer. Das ist das **Mindeste** nach der DGKN. Es genügt zum Beispiel bei Verdacht auf Multiple Sklerose, wenn vor allem die zentrale Überleitungszeit zählt."),
                InfoBlock.TryIt("Stellen Sie die Körpergröße auf 200 cm. Beide Gipfel wandern nach rechts. Was macht der Abstand N13a–N20?"))
            Add(L, K2, "Wo und wie?", Lesson.TabLead, KeyFor(SepSite.Cord), Preset(Arm, 2, Sub(s) s.Averages = 1000),
                InfoBlock.Para("**Wo?**"),
                InfoBlock.Bullet("Kanal 1: **CP3 oder CP4 gegen Fz**"),
                InfoBlock.Bullet("Kanal 2: **HWK7 gegen Fz**"),
                InfoBlock.Para("**Wie?** Die N13a ist nur 1 bis 2 µV groß und liegt mitten in den Nackenmuskeln. Deshalb gut lagern, 500 bis 1000 Reize mitteln und kleiner verstärken."),
                InfoBlock.Bullet("N13a höchstens **15,8 ms**, Seitenunterschied 0,7 ms"),
                InfoBlock.Bullet("Abstand N13a–N20 höchstens **7,25 ms**, Seitenunterschied 0,98 ms"),
                InfoBlock.Tip("Gegen Fz steckt in der Nackenkurve auch ein Teil aus dem Hirnstamm, das **Fernfeld**. Mit der Referenz am vorderen Hals bleibt nur die Antwort des Halsmarks. Beide Schaltungen sind nach der DGKN zulässig."),
                InfoBlock.TryIt("Schalten Sie rechts auf »HWK7 gegen vorderen Hals« und vergleichen Sie Form und Größe der N13a."))
            Add(L, K2, "Peripher oder zentral?", Lesson.TabSignal, KeyFor(SepSite.Cortex), Preset(Arm, 2, Sub(s) s.Finding = SepFinding.Brain),
                InfoBlock.Para("Zwei Kanäle reichen für die wichtigste Unterscheidung:"),
                InfoBlock.Bullet("**N13a normal, Abstand verlängert:** Die Störung liegt im Rückenmark oder Gehirn."),
                InfoBlock.Bullet("**N13a zu spät, Abstand normal:** Die Störung liegt davor, im Arm, im Armgeflecht oder in den Wurzeln."),
                InfoBlock.TryIt("Vergleichen Sie »Hirnstamm oder Großhirn« mit »Polyneuropathie«. Beide Male kommt die N20 zu spät. Welche Zeile der Tabelle trennt die Fälle?"))

            Const K3 As String = "3 Kanäle: dazu der Erb-Punkt"
            Add(L, K3, "Warum und wann drei Kanäle?", Lesson.TabLead, KeyFor(SepSite.Nerve), Preset(Arm, 3),
                InfoBlock.Para("**Warum?** Der Erb-Punkt ist der Kontrollposten am Schlüsselbein. Die **N9** zeigt, was durch den Arm überhaupt beim Armgeflecht ankommt."),
                InfoBlock.Bullet("Eine normale N9 beweist: Es wurde richtig gereizt, der Arm leitet gut."),
                InfoBlock.Bullet("Der Abstand N9–N13a prüft das Stück vom Armgeflecht bis zum Halsmark, also auch die Nervenwurzeln."),
                InfoBlock.Para("**Wann?** Bei Verdacht auf eine Schädigung des Armgeflechts oder der Nervenwurzeln, nach Unfällen, bei Polyneuropathie und immer dann, wenn der Nackenkanal auffällig ist."),
                InfoBlock.Tip("Für viele Fragen am Arm genügen die drei Kanäle Hirnrinde, HWK7 und Erb-Punkt (FND)."),
                InfoBlock.TryIt("Suchen Sie die N9. Vor dem Gipfel liegt ein kleiner Ausschlag nach unten: Das Signal läuft auf die Elektrode zu."))
            Add(L, K3, "Wo und wie?", Lesson.TabLead, KeyFor(SepSite.Nerve), Preset(Arm, 3),
                InfoBlock.Para("**Wo?** Zu CP3 oder CP4 und HWK7 kommt:"),
                InfoBlock.Bullet("Kanal 3: **Erb-Punkt gegen Fz**, auf der Seite des Reizes"),
                InfoBlock.Bullet("Die DGKN erlaubt als Referenz auch den Erb-Punkt der Gegenseite."),
                InfoBlock.Para("**Wie?** Arm bequem ablegen, Schulter locker fallen lassen. Die N9 ist kräftig und braucht wenige Mittelungen."),
                InfoBlock.Bullet("N9 höchstens **12,4 ms**, Seitenunterschied 0,74 ms"),
                InfoBlock.Bullet("Abstand N9–N13a höchstens **4,87 ms**, Seitenunterschied 0,61 ms"),
                InfoBlock.Warning("Die Amplitude hängt stark vom Sitz der Elektrode ab. **Beide Seiten genau gleich ausmessen**, sonst täuscht man ein krankes Armgeflecht vor. Vorher nach Schlüsselbeinbruch, Schwellung und Operationen fragen."),
                InfoBlock.TryIt("Klicken Sie im Bild auf Punkt 3 und lesen Sie den Ort nach."))
            Add(L, K3, "Armgeflecht oder Halsmark?", Lesson.TabSignal, KeyFor(SepSite.Nerve), Preset(Arm, 3, Sub(s) s.Finding = SepFinding.Roots),
                InfoBlock.Para("In beiden Fällen ist die Kurve über HWK7 gestört. Der Erb-Punkt trennt sie:"),
                InfoBlock.Bullet("**Armgeflecht:** Die N9 ist auf der kranken Seite viel kleiner."),
                InfoBlock.Bullet("**Unteres Halsmark:** Die N9 ist normal, die N13a fehlt oder ist verformt."),
                InfoBlock.Tip("Vergleichen Sie rechts und links. Mehr als 50 % Unterschied gilt als auffällig."),
                InfoBlock.TryIt("Wechseln Sie zu »Unteres Halsmark rechts«. Ein kleiner Rest bleibt über HWK7 stehen. Schalten Sie im Reiter »Ableitung« auf den vorderen Hals als Referenz."))

            Const K4 As String = "4 Kanäle: dazu HWK2"
            Add(L, K4, "Warum und wann vier Kanäle?", Lesson.TabLead, KeyFor(SepSite.Neck), Preset(Arm, 4),
                InfoBlock.Para("**Warum?** Drei Kanäle sagen: oberhalb des unteren Halsmarks. Der Kanal über HWK2 teilt diesen Abschnitt noch einmal. Die **N13b** zeigt, was am Hirnstamm ankommt."),
                InfoBlock.Bullet("N13b gestört: Die Störung liegt im **Halsmark**."),
                InfoBlock.Bullet("N13b normal, N20 gestört: Die Störung liegt **im Kopf**."),
                InfoBlock.Para("**Wann?** Vier Kanäle sind die **Empfehlung der DGKN** für den Arm. Besonders wichtig bei Enge im Halskanal, bei Verdacht auf eine Schädigung des Halsmarks und bei Störungen im Hirnstamm."),
                InfoBlock.TryIt("Schalten Sie rechts zwischen 1, 2, 3 und 4 Kanälen um. Welcher Abschnitt des Weges kommt jeweils dazu?"))
            Add(L, K4, "Wo und wie?", Lesson.TabLead, KeyFor(SepSite.Neck), Preset(Arm, 4),
                InfoBlock.Para("**Wo?** Die Schaltung der DGKN mit gemeinsamer Referenz:"),
                InfoBlock.Bullet("Kanal 1: **CP3 oder CP4 gegen Fz**"),
                InfoBlock.Bullet("Kanal 2: **HWK2 gegen Fz**"),
                InfoBlock.Bullet("Kanal 3: **HWK7 gegen Fz**"),
                InfoBlock.Bullet("Kanal 4: **Erb-Punkt gegen Fz**"),
                InfoBlock.Para("Gleichwertig ist die zweite Schaltung der DGKN: im Nacken HWK5 gegen den vorderen Hals, am Schlüsselbein Erb-Punkt gegen Fz oder gegen den Erb-Punkt der anderen Seite."),
                InfoBlock.Para("**Wie?** 500 bis 1000 Reize, je Seite zweimal. N13b höchstens **15,9 ms**, Abstand N13b–N20 höchstens **7,06 ms**."),
                InfoBlock.Warning("Einmal gewählt, bleibt die Schaltung im Labor immer gleich. Normwerte gelten nur für die Schaltung, mit der sie gemessen wurden."),
                InfoBlock.TryIt("Lesen Sie die Latenzen von unten nach oben: Kanal 4, 3, 2, 1. So läuft das Signal."))
            Add(L, K4, "Halsmark oder Gehirn?", Lesson.TabSignal, KeyFor(SepSite.Neck), Preset(Arm, 4, Sub(s) s.Finding = SepFinding.UpperCord),
                InfoBlock.Para("Am Erb-Punkt und über HWK7 ist alles normal. Über HWK2 kommt das Signal klein und zu spät an. Also liegt die Störung **zwischen HWK7 und HWK2**."),
                InfoBlock.Para("Ohne den vierten Kanal ließe sich das nicht von einer Störung im Gehirn unterscheiden."),
                InfoBlock.TryIt("Wechseln Sie zu »Hirnstamm oder Großhirn«. Schalten Sie danach auf drei Kanäle zurück und versuchen Sie, beide Befunde zu unterscheiden."))

            Const C7 As String = "Befunde erkennen"
            Add(L, C7, "Den Ort finden, Schritt für Schritt", Lesson.TabSignal, KeyFor(SepSite.Nerve), Preset(Arm, 4, Sub(s) s.Finding = SepFinding.LowerCord),
                InfoBlock.Para("Gehen Sie immer in dieser Reihenfolge vor:"),
                InfoBlock.Bullet("**1.** Stimmt die Untersuchung? Decken sich die Durchgänge?"),
                InfoBlock.Bullet("**2.** Erb-Punkt: Kommt das Signal am Armgeflecht an?"),
                InfoBlock.Bullet("**3.** HWK7: Erreicht es das Halsmark?"),
                InfoBlock.Bullet("**4.** HWK2: Erreicht es den Hirnstamm?"),
                InfoBlock.Bullet("**5.** Hirnrinde: Ist die N20 pünktlich und groß genug?"),
                InfoBlock.Tip("Die erste gestörte Station zeigt den Ort: Die Störung liegt zwischen ihr und der letzten normalen."),
                InfoBlock.Para("Späte Antworten sprechen für die **Markscheide**, kleine Antworten für verlorene **Fasern**. Das Gehirn kann kleine Signale teilweise wieder verstärken. Die N20 wirkt dann besser, als die Lage ist."),
                InfoBlock.TryIt("Prüfen Sie alle Befunde nach diesem Plan."))
            Add(L, C7, "Polyneuropathie", Lesson.TabSignal, KeyFor(SepSite.Nerve), Preset(Arm, 4, Sub(s) s.Finding = SepFinding.Neuropathy),
                InfoBlock.Para("Alle Gipfel kommen auf **beiden Seiten** zu spät und sind klein. Die Abstände zwischen den Gipfeln sind normal."),
                InfoBlock.Bullet("Rückenmark und Gehirn leiten also gut, die Nerven in den Armen schlecht."),
                InfoBlock.Bullet("Kalte Haut sieht ähnlich aus, macht die Antworten aber nicht klein. Zuerst die Temperatur prüfen."),
                InfoBlock.Tip("Nächster Schritt ist die **Neurographie**. Sie zeigt, welche Nerven betroffen sind und wie stark."),
                InfoBlock.TryIt("Decken Sie in Gedanken die Kanäle 2 bis 4 ab. Hätten Sie die Ursache allein an der N20 erkannt?"))
            Add(L, C7, "Fehlende N20 bei Koma", Lesson.TabLead, KeyFor(SepSite.Cortex), Preset(Arm, 4),
                InfoBlock.Para("Auf der Intensivstation hilft das Medianus-SEP bei der Frage, wie schwer das Gehirn nach einem Sauerstoffmangel geschädigt ist. Fehlt die N20 auf **beiden Seiten**, ist die Aussicht sehr schlecht."),
                InfoBlock.Bullet("Das gilt nur, wenn die Antworten am **Erb-Punkt und Nacken sicher vorhanden** sind. Sonst kann einfach der Reiz nicht angekommen sein."),
                InfoBlock.Bullet("Gemessen wird frühestens **24 Stunden** nach der Wiederbelebung und nur bei **normaler Körpertemperatur**, nicht während einer Kühlung (DGKN)."),
                InfoBlock.Bullet("Muskelunruhe stört. Die Person muss ausreichend entspannt sein."),
                InfoBlock.Warning("Das SEP ist nur **ein** Baustein. Über Prognose und Behandlung entscheiden Ärztinnen und Ärzte nach mehreren Befunden."),
                InfoBlock.TryIt("Stellen Sie im Reiter »Gerät« den Reiz zu schwach ein. Die N20 verschwindet, aber auch alle anderen Antworten sind kaum noch da. Genau deshalb braucht man die unteren Kanäle."))
            Add(L, C7, "Übungsfall: taube Finger rechts", Lesson.TabLead, KeyFor(SepSite.Cortex), Preset(Arm, 1, Sub(s)
                                                                                                                   s.Finding = SepFinding.LowerCord
                                                                                                                   s.HideLesion = True
                                                                                                                   s.SkinTemperature = 29
                                                                                                                   s.Averages = 100
                                                                                                               End Sub),
                InfoBlock.Para("Eine Person klagt über taube Finger rechts und unsicheren Griff. Abgeleitet wurde bisher nur ein Kanal."),
                InfoBlock.Bullet("Bringen Sie zuerst die Untersuchung in Ordnung. Unten steht, was fehlt."),
                InfoBlock.Bullet("Schalten Sie dann Kanal für Kanal dazu."),
                InfoBlock.Bullet("Vergleichen Sie rechts und links."),
                InfoBlock.TryIt("Legen Sie sich fest, bevor Sie die Erklärung lesen: Welche Station ist die erste gestörte?"))
            Return L
        End Function

        ' =====================================================================
        '  Beine
        ' =====================================================================

        Public Function CreateLeg() As List(Of EvokedLesson(Of SepSettings))
            Dim L As New List(Of EvokedLesson(Of SepSettings))
            Const Leg As SepLimb = SepLimb.Leg

            Const C1 As String = "Vom Knöchel zur Hirnrinde"
            Add(L, C1, "Der lange Weg", Lesson.TabLead, "S", Preset(Leg, 4),
                InfoBlock.Para("Beim Bein-SEP reizt man den **N. tibialis** hinter dem Innenknöchel. Das Signal läuft durch Bein, Cauda equina und das ganze Rückenmark bis in die Mitte der Hirnrinde."),
                InfoBlock.Bullet("**Cauda equina**, Höhe LWK5, nach etwa 18 ms: N18"),
                InfoBlock.Bullet("**Unteres Rückenmark**, Höhe LWK1, nach etwa 22 ms: N22"),
                InfoBlock.Bullet("**Übergang zum Hirnstamm**, HWK2, nach etwa 30 ms: N30"),
                InfoBlock.Bullet("**Hirnrinde**, nach etwa 40 ms: P40"),
                InfoBlock.Warning("Die P40 ist **positiv** und zeigt nach **unten**. Die Antworten von Rücken und Hals sind negativ und zeigen nach oben."),
                InfoBlock.TryIt("Klicken Sie die Punkte 4, 3, 2 und 1 an und folgen Sie der blauen Linie."))
            Add(L, C1, "Wann hilft ein Bein-SEP?", Lesson.TabSignal, KeyFor(SepSite.Cortex), Preset(Leg, 2, Sub(s) s.Finding = SepFinding.LowerCord),
                InfoBlock.Para("Nur das Bein-SEP prüft das **ganze Rückenmark**. Deshalb findet es manches, was am Arm verborgen bleibt."),
                InfoBlock.Bullet("Verdacht auf eine Schädigung von Hals- oder Brustmark, zum Beispiel durch eine Enge im Wirbelkanal"),
                InfoBlock.Bullet("Verdacht auf Multiple Sklerose. Der lange Weg macht Entzündungsherde wahrscheinlicher sichtbar."),
                InfoBlock.Bullet("Gangunsicherheit und Gefühlsstörung an den Beinen"),
                InfoBlock.Bullet("Mitbeurteilung bei Polyneuropathie und Cauda-Schädigung"),
                InfoBlock.Warning("Einen einzelnen Bandscheibenvorfall zeigt das Tibialis-SEP meist nicht. Der Nerv kommt aus mehreren Wurzeln, die gesunden springen ein."),
                InfoBlock.TryIt("Vergleichen Sie N22 und P40. Vor oder hinter LWK1: Wo muss die Störung liegen?"))

            Const C2 As String = "Reizen und ableiten"
            Add(L, C2, "Richtig reizen", Lesson.TabDevice, "S", Preset(Leg, 2, Sub(s) s.Strength = SepStrength.Weak),
                InfoBlock.Para("Der N. tibialis liegt zwischen Innenknöchel und Achillessehne."),
                InfoBlock.Bullet("**Kathode (−) zum Körper**, Reizkopf entlang des Nervs"),
                InfoBlock.Bullet("0,1 bis 0,2 ms, **4 mA über der motorischen Schwelle**: Die Zehen beugen sich sichtbar."),
                InfoBlock.Bullet("3 bis 5 Reize je Sekunde, ungerade Zahl"),
                InfoBlock.Bullet("**Erde** am Unterschenkel, zwischen Reiz und erster Ableitung"),
                InfoBlock.Tip("Bei geschwollenen Knöcheln oder schwerer Polyneuropathie geht auch der **N. suralis** hinter dem Außenknöchel. Er ist rein sensibel: 3- bis 4-fache Gefühlsschwelle, keine Zuckung. Die Grenzwerte hier gelten nur für den N. tibialis."),
                InfoBlock.TryIt("Stellen Sie die richtige Reizstärke ein. Vergleichen Sie, wie groß die N22 dann wird."))
            Add(L, C2, "Lagern und mitteln", Lesson.TabLead, KeyFor(SepSite.Cord), Preset(Leg, 4, Sub(s) s.Relaxed = False),
                InfoBlock.Para("Die Antworten vom Rücken sind kleiner als 1 bis 2 µV. Angespannte Rückenmuskeln verdecken sie sofort."),
                InfoBlock.Bullet("Bauch- oder Seitenlage, in Seitenlage den Rücken rund machen. Auch Rückenlage mit Kissen unter den Knien ist möglich."),
                InfoBlock.Bullet("Warm zudecken, Haut am Fuß über **32 °C** (DGKN), am besten 34 °C (FND)"),
                InfoBlock.Bullet("Hirnrinde ab etwa 400 Reize, Rücken 1000 bis 2000"),
                InfoBlock.Bullet("**100 ms** Analysezeit"),
                InfoBlock.Bullet("Zwei Durchgänge, Abweichung höchstens **0,5 ms** und 20 % der Amplitude"),
                InfoBlock.TryIt("Lassen Sie die Person entspannen. Probieren Sie danach 250 und 2000 Mittelungen."))
            Add(L, C2, "Große und kleine Menschen", Lesson.TabLead, KeyFor(SepSite.Cortex), Preset(Leg, 2, Sub(s) s.HeightCm = 200),
                InfoBlock.Para("Vom Knöchel zur Hirnrinde ist es bei großen Menschen viel weiter. Die P40 kommt dann später, ohne dass etwas krank ist."),
                InfoBlock.Bullet("**Abstände** zwischen den Gipfeln ändern sich viel weniger als die Latenzen selbst."),
                InfoBlock.Bullet("**Faustregel (Jörg):** P40 in ms geteilt durch die Körpergröße in m. Mehr als **25** ist auffällig. Gilt nur für Erwachsene."),
                InfoBlock.Bullet("Manche Labore benutzen Tabellen, in denen der Grenzwert mit der Körpergröße steigt."),
                InfoBlock.Tip("Körpergröße deshalb immer messen und im Befund angeben."),
                InfoBlock.TryIt("Diese gesunde Person ist 200 cm groß. Welche Zeilen sind rot, welche nicht? Stellen Sie dann 170 cm ein."))

            Const K1 As String = "1 Kanal: nur die Hirnrinde"
            Add(L, K1, "Warum und wann ein Kanal?", Lesson.TabLead, KeyFor(SepSite.Cortex), Preset(Leg, 1),
                InfoBlock.Para("**Warum?** Die P40 ist meist gut zu finden, auch wenn vom Rücken nichts abzuleiten ist."),
                InfoBlock.Para("**Wann?** Als Überblick im Seitenvergleich, bei Reizung eines Hautstreifens (Dermatom) und dann, wenn die Ableitung am Rücken nicht gelingt, etwa bei starkem Übergewicht oder Unruhe."),
                InfoBlock.Warning("Standard sind nach der DGKN **zwei Kanäle**. Eine späte P40 allein sagt nicht, ob Nerv, Rückenmark oder Gehirn bremst."),
                InfoBlock.Tip("Fehlt die Antwort am Rücken, hilft der **H-Reflex**: Er läuft fast über dieselben Fasern. Ist er normal, liegt die Verzögerung eher zentral (FND)."),
                InfoBlock.TryIt("Suchen Sie die P40. Danach folgen N50 und P60. Zusammen sehen sie aus wie ein **W**."))
            Add(L, K1, "Wo und wie?", Lesson.TabLead, KeyFor(SepSite.Cortex), Preset(Leg, 1),
                InfoBlock.Para("**Wo?** **CPz gegen Fz.** CPz (Cz') liegt 2 bis 3 cm hinter Cz auf der Mittellinie. Dort liegt das Beinfeld, tief in der Spalte zwischen den Hirnhälften."),
                InfoBlock.Para("**Wie?** Filter 5 bis 2000 Hz, 100 ms Analysezeit, mindestens zwei Durchgänge je Seite."),
                InfoBlock.Bullet("P40 höchstens **43,9 ms**"),
                InfoBlock.Bullet("Seitenunterschied höchstens **2,1 ms**"),
                InfoBlock.Bullet("Amplitude: auffällig ab 50 % Unterschied"),
                InfoBlock.Tip("Überraschend: Die P40 ist oft auf der Seite des **Reizes** größer, obwohl die Bahn kreuzt. Das Beinfeld liegt in der Spalte und strahlt schräg zur anderen Seite ab."),
                InfoBlock.TryIt("Verschieben Sie rechts die Elektrode um 2 cm zu jeder Seite. Wo ist die P40 am größten?"))
            Add(L, K1, "Was ein Kanal nicht zeigt", Lesson.TabSignal, KeyFor(SepSite.Cortex), Preset(Leg, 1, Sub(s) s.Finding = SepFinding.Neuropathy),
                InfoBlock.Para("Die P40 kommt auf beiden Seiten zu spät. Kranke Nerven, eine Enge im Halskanal oder kalte Füße: Alles sieht hier gleich aus."),
                InfoBlock.TryIt("Vergleichen Sie »Polyneuropathie« mit »Rückenmark (Hals oder Brust)«. Schalten Sie dann den zweiten Kanal dazu."))

            Const K2 As String = "2 Kanäle: dazu LWK1"
            Add(L, K2, "Warum und wann zwei Kanäle?", Lesson.TabLead, KeyFor(SepSite.Cord), Preset(Leg, 2),
                InfoBlock.Para("**Warum?** Über LWK1 kommt das Signal im Rückenmark an, das ist die **N22**. Der Abstand N22–P40 prüft nur noch Rückenmark und Gehirn."),
                InfoBlock.Bullet("**N22 zu spät, Abstand normal:** Nerv, Beingeflecht oder Cauda equina"),
                InfoBlock.Bullet("**N22 normal, Abstand verlängert:** Rückenmark oder Gehirn"),
                InfoBlock.Para("**Wann?** Immer. Das ist die **Standardableitung der DGKN** für das Bein."),
                InfoBlock.TryIt("Senken Sie die Hauttemperatur auf 28 °C. Beide Gipfel wandern, der Abstand bleibt fast gleich."))
            Add(L, K2, "Wo und wie?", Lesson.TabLead, KeyFor(SepSite.Cord), Preset(Leg, 2, Sub(s) s.Averages = 2000),
                InfoBlock.Para("**Wo?**"),
                InfoBlock.Bullet("Kanal 1: **CPz gegen Fz**"),
                InfoBlock.Bullet("Kanal 2: **LWK1 gegen Beckenkamm**"),
                InfoBlock.Para("LWK1 finden: Den Beckenkamm tasten, auf seiner Höhe liegt etwa der Dornfortsatz von LWK4. Von da drei Dornfortsätze nach oben zählen, etwa bis zur Höhe der untersten Rippen."),
                InfoBlock.Para("**Wie?** 1000 bis 2000 Reize, Filter unter 10 Hz bis mindestens 1000 Hz, Rücken entspannt."),
                InfoBlock.Bullet("N22 höchstens **25,8 ms**, Seitenunterschied 1,2 ms"),
                InfoBlock.Bullet("Abstand N22–P40 höchstens **21,3 ms**, Seitenunterschied 3,5 ms"),
                InfoBlock.Warning("Fehlt die N22 bei einer sonst normalen Untersuchung, erst die Technik prüfen: Lagerung, Reizstärke, Sitz der Elektrode."),
                InfoBlock.TryIt("Klicken Sie im Bild auf den Beckenkamm (B)."))
            Add(L, K2, "Peripher oder zentral?", Lesson.TabSignal, KeyFor(SepSite.Cord), Preset(Leg, 2, Sub(s) s.Finding = SepFinding.Neuropathy),
                InfoBlock.Para("Mit zwei Kanälen gelingt jetzt, was mit einem unmöglich war: Die N22 ist klein und spät, der Abstand zur P40 normal. Die Nerven sind krank, das Rückenmark leitet gut."),
                InfoBlock.TryIt("Wählen Sie »Rückenmark (Hals oder Brust)« und danach »Hirnstamm oder Großhirn«. Lassen sich diese beiden mit zwei Kanälen trennen?"))

            Const K3 As String = "3 Kanäle: dazu HWK2"
            Add(L, K3, "Warum und wann drei Kanäle?", Lesson.TabLead, KeyFor(SepSite.Neck), Preset(Leg, 3),
                InfoBlock.Para("**Warum?** Der Kanal über HWK2 liegt zwischen Rückenmark und Gehirn. Er trennt, was zwei Kanäle offenlassen."),
                InfoBlock.Bullet("**N30 gestört:** Die Störung liegt im Rückenmark, zwischen LWK1 und HWK2."),
                InfoBlock.Bullet("**N30 normal, P40 gestört:** Die Störung liegt im Kopf."),
                InfoBlock.Para("**Wann?** Wenn der Abstand N22–P40 verlängert ist und der Ort gesucht wird."),
                InfoBlock.Warning("Die N30 ist sehr klein. Stöhr rät davon ab, sie bei jeder Untersuchung abzuleiten. Fehlt sie allein, darf man daraus nichts schließen."),
                InfoBlock.TryIt("Suchen Sie die N30. Wie viele Mittelungen brauchen Sie, bis sie sicher zu sehen ist?"))
            Add(L, K3, "Wo und wie?", Lesson.TabLead, KeyFor(SepSite.Neck), Preset(Leg, 3, Sub(s) s.Averages = 2000),
                InfoBlock.Para("**Wo?** Zu CPz und LWK1 kommt:"),
                InfoBlock.Bullet("Kanal 2: **HWK2 gegen Fz**, 4 bis 6 cm unter dem Inion"),
                InfoBlock.Para("**Wie?** 1000 bis 2000 Reize. Nackenmuskeln lockern: Kopf in Mittelstellung, Kissen flach, Kiefer locker."),
                InfoBlock.Bullet("N30 höchstens **34,3 ms**, Seitenunterschied 1,9 ms"),
                InfoBlock.Bullet("Abstand N22–N30 höchstens **10,4 ms**, Seitenunterschied 2,4 ms"),
                InfoBlock.Bullet("Abstand N30–P40 höchstens **12,9 ms**, Seitenunterschied 2,8 ms"),
                InfoBlock.TryIt("Vergleichen Sie die beiden Teilabstände mit dem Gesamtabstand N22–P40."))
            Add(L, K3, "Rückenmark oder Gehirn?", Lesson.TabSignal, KeyFor(SepSite.Neck), Preset(Leg, 3, Sub(s) s.Finding = SepFinding.LowerCord),
                InfoBlock.Para("Über LWK1 ist alles normal. Schon über HWK2 kommt das Signal klein und zu spät an. Die Störung liegt also im **Rückenmark**."),
                InfoBlock.Para("In welcher Höhe, zeigt das Arm-SEP: Ist es normal, liegt die Störung eher im Brustmark. Ist auch der Arm gestört, eher im Halsmark."),
                InfoBlock.TryIt("Wechseln Sie zu »Hirnstamm oder Großhirn«. Welcher der beiden Teilabstände wird jetzt zu lang?"))

            Const K4 As String = "4 Kanäle: dazu LWK5"
            Add(L, K4, "Warum und wann vier Kanäle?", Lesson.TabLead, KeyFor(SepSite.Nerve), Preset(Leg, 4),
                InfoBlock.Para("**Warum?** Über LWK5 zieht das Signal durch die **Cauda equina**. Die N18 und der Abstand zur N22 helfen, eine Störung im untersten Rücken von einer im Bein zu trennen."),
                InfoBlock.Para("**Wann?** Bei Verdacht auf eine Schädigung der Cauda equina oder des Beingeflechts, wenn die N22 auffällig ist."),
                InfoBlock.Warning("Die N18 ist bei etwa 3 von 10 Gesunden nicht zu sehen. **Nur ein Seitenunterschied oder eine Verspätung zählt**, nie das beidseitige Fehlen."),
                InfoBlock.Tip("Für besondere Fragen kann man zusätzlich in der Kniekehle ableiten und so den Nerv im Bein prüfen."),
                InfoBlock.TryIt("Schalten Sie rechts zwischen 1 und 4 Kanälen um. Beachten Sie die Reihenfolge am Bein: erst LWK1, dann HWK2, zuletzt LWK5."))
            Add(L, K4, "Wo und wie?", Lesson.TabLead, KeyFor(SepSite.Nerve), Preset(Leg, 4, Sub(s) s.Averages = 2000),
                InfoBlock.Para("**Wo?**"),
                InfoBlock.Bullet("Kanal 1: **CPz gegen Fz**"),
                InfoBlock.Bullet("Kanal 2: **HWK2 gegen Fz**"),
                InfoBlock.Bullet("Kanal 3: **LWK1 gegen Beckenkamm**"),
                InfoBlock.Bullet("Kanal 4: **LWK5 gegen Beckenkamm**"),
                InfoBlock.Para("**Wie?** 2000 Reize, Rücken gerundet und entspannt."),
                InfoBlock.Bullet("N18 höchstens **21,4 ms**, Seitenunterschied 1,5 ms"),
                InfoBlock.Bullet("Abstand N18–N22 höchstens **6 ms**, Seitenunterschied 2,66 ms"),
                InfoBlock.TryIt("Lesen Sie die Latenzen von unten nach oben und rechnen Sie den Abstand N18–N22 aus."))
            Add(L, K4, "Cauda equina oder Polyneuropathie?", Lesson.TabSignal, KeyFor(SepSite.Nerve), Preset(Leg, 4, Sub(s) s.Finding = SepFinding.Roots),
                InfoBlock.Para("Beide stören das Signal, bevor es das Rückenmark erreicht. So trennt man sie:"),
                InfoBlock.Bullet("**Cauda equina:** oft einseitig oder ungleich. Die N18 fehlt oder ist verformt, die N22 klein und etwas spät."),
                InfoBlock.Bullet("**Polyneuropathie:** auf beiden Seiten gleich, alles deutlich spät und klein."),
                InfoBlock.Warning("Plötzliche Taubheit im Reithosengebiet mit Blasenstörung ist ein **Notfall**. Dann zählt das MRT, nicht das SEP."),
                InfoBlock.TryIt("Wechseln Sie zur »Polyneuropathie« und vergleichen Sie rechts mit links."))

            Const C7 As String = "Befunde erkennen"
            Add(L, C7, "Den Ort finden, Schritt für Schritt", Lesson.TabSignal, KeyFor(SepSite.Cord), Preset(Leg, 4, Sub(s) s.Finding = SepFinding.Brain),
                InfoBlock.Bullet("**1.** Stimmt die Untersuchung? Haut warm, Reiz stark genug, Durchgänge gleich?"),
                InfoBlock.Bullet("**2.** LWK1: Erreicht das Signal pünktlich das Rückenmark?"),
                InfoBlock.Bullet("**3.** HWK2: Kommt es durch das Rückenmark?"),
                InfoBlock.Bullet("**4.** Hirnrinde: Ist die P40 pünktlich, auch für die Körpergröße?"),
                InfoBlock.Bullet("**5.** Rechts und links vergleichen"),
                InfoBlock.Tip("Die erste gestörte Station zeigt den Ort. Bei Multipler Sklerose findet man oft mehrere. Deshalb leitet man Arm-SEP, Bein-SEP, VEP und MEP zusammen ab."),
                InfoBlock.TryIt("Prüfen Sie alle Befunde nach diesem Plan."))
            Add(L, C7, "Übungsfall: unsicherer Gang", Lesson.TabLead, KeyFor(SepSite.Cortex), Preset(Leg, 1, Sub(s)
                                                                                                                   s.Finding = SepFinding.LowerCord
                                                                                                                   s.HideLesion = True
                                                                                                                   s.HeightCm = 186
                                                                                                                   s.Relaxed = False
                                                                                                                   s.Rate = 5
                                                                                                               End Sub),
                InfoBlock.Para("Eine Person, 186 cm groß, geht seit Monaten unsicher und stolpert im Dunkeln. Die erste Messung ist unbrauchbar. Ist die P40 wirklich verspätet, und liegt das nur an der Größe?"),
                InfoBlock.Bullet("Beheben Sie zuerst die Fehler der Untersuchung."),
                InfoBlock.Bullet("Prüfen Sie die P40 im Verhältnis zur Körpergröße."),
                InfoBlock.Bullet("Schalten Sie Kanäle dazu, bis der Ort klar ist."),
                InfoBlock.TryIt("Welche Untersuchung würden Sie als Nächstes vorschlagen, um die Höhe im Rückenmark einzugrenzen?"))
            Return L
        End Function

    End Module

End Namespace
