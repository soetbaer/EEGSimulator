Option Strict On

Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    ''' <summary>Macht aus den AEP Messwerte, vergleicht sie mit Grenzwerten und erklärt sie in Worten.</summary>
    Public Module AepReport

        ''' <summary>Kleinstes normales Verhältnis der Höhen von V zu I (DGKN).</summary>
        Public Const RatioLimit As Double = 0.5
        ''' <summary>Lauter darf der Klick nicht sein (DGKN).</summary>
        Public Const LoudestAllowed As Integer = 100

        Public ReadOnly FindingNames As String() = {"Gesund", "Mittelohr rechts", "Innenohr rechts, hohe Töne", "Rechts taub", "Hörnerv rechts", "Hirnstamm, Reiz rechts", "Brücke, beide Seiten", "Nur noch Welle I"}
        Public ReadOnly ShapeNames As String() = {"Übliche Form", "IV und V verschmolzen", "Kleine Welle IV", "Kleine Welle V", "Doppelte Welle III"}

        ''' <summary>Größte normale Latenz und größter Seitenunterschied der Wellen I, III und V nach Pratt.</summary>
        Public ReadOnly PeakLimits As (Ms As Double, Side As Double)() = {(2.2, 0.3), (4.5, 0.4), (6.4, 0.5)}
        ''' <summary>Dasselbe für die Abstände I–III, III–V und I–V.</summary>
        Public ReadOnly GapLimits As (Ms As Double, Side As Double)() = {(2.5, 0.5), (2.4, 0.5), (4.5, 0.5)}

        Private Function Num(value As Double, digits As Integer) As String
            Return NerveReport.Num(value, digits)
        End Function

        Private Function Row(name As String, right As Double, left As Double, limit As (Ms As Double, Side As Double)) As MeasuredValue
            Dim show = Function(v As Double) If(Double.IsNaN(v), "–", Num(v, 2))
            Dim r As New MeasuredValue With {.Name = name & ", re / li", .Value = $"{show(right)} / {show(left)} ms",
                                             .Limit = $"bis {Num(limit.Ms, 1)}, Seite {Num(limit.Side, 1)} ms"}
            If Double.IsNaN(right) AndAlso Double.IsNaN(left) Then Return r
            ' Vergleiche mit NaN sind immer falsch, eine fehlende Welle wird also nicht bewertet
            r.State = If(right > limit.Ms OrElse left > limit.Ms OrElse Math.Round(Math.Abs(right - left), 2) > limit.Side, ValueState.Abnormal, ValueState.Normal)
            Return r
        End Function

        Public Function Rows(s As AepSettings, r As AepResult) As List(Of MeasuredValue)
            Dim peak = Function(side As Integer, wave As Integer) r.Peak(s, side, wave)
            Dim gap = Function(side As Integer, first As Integer, second As Integer) Math.Round(peak(side, second) - peak(side, first), 2)
            Dim list As New List(Of MeasuredValue) From {
                Row("Welle I", peak(0, 0), peak(1, 0), PeakLimits(0)),
                Row("Welle III", peak(0, 1), peak(1, 1), PeakLimits(1)),
                Row("Welle V", peak(0, 2), peak(1, 2), PeakLimits(2)),
                Row("Abstand I–III", gap(0, 0, 1), gap(1, 0, 1), GapLimits(0)),
                Row("Abstand III–V", gap(0, 1, 2), gap(1, 1, 2), GapLimits(1)),
                Row("Abstand I–V", gap(0, 0, 2), gap(1, 0, 2), GapLimits(2))}
            Dim ratios = r.Ears.Select(Function(e) e.Ratio).ToArray()
            Dim ratioText = Function(v As Double) If(Double.IsNaN(v), "–", Num(v, 1))
            Dim ratio As New MeasuredValue With {.Name = "Höhe V / I, re / li", .Value = $"{ratioText(ratios(0))} / {ratioText(ratios(1))}", .Limit = $"über {Num(RatioLimit, 1)}"}
            If ratios.Any(Function(v) Not Double.IsNaN(v)) Then ratio.State = If(ratios.Any(Function(v) v <= RatioLimit), ValueState.Abnormal, ValueState.Normal)
            list.Add(ratio)
            Return list
        End Function

        ''' <summary>Fehler bei Ohr, Reiz und Gerät, die man vor jeder Deutung beheben muss.</summary>
        Public Function TechnicalProblems(s As AepSettings, r As AepResult) As List(Of String)
            Dim list As New List(Of String)
            If s.Intensity > LoudestAllowed Then list.Add($"**Zu laut.** Über {LoudestAllowed} dB darf nie gereizt werden, das kann das Gehör schädigen.")
            If Not s.HeadphonesCorrect Then list.Add("Der **Kopfhörer sitzt verkehrt herum**. Der Klick kommt am falschen Ohr an, darum fehlt Welle I auf der Seite, die gerade gemessen wird. **Rot** gehört nach rechts, **Blau** nach links.")
            If Not s.CanalClear Then list.Add("Der **rechte Gehörgang ist verstopft**. Der Klick kommt zu leise an, alle Wellen verspäten sich. Erst das Ohr anschauen und frei machen lassen.")
            If s.MaskingBelow = 0 Then list.Add("Das **Gegenohr hört mit**. Über den Schädelknochen kommt der Klick leise auch dort an. Es braucht ein Rauschen.")
            Dim best = r.Ears.Max(Function(e) e.Sensation)
            If best < 50 Then
                list.Add($"Der Klick ist **zu leise**: nur {Math.Max(0, best)} dB über der Hörschwelle. Üblich sind 60 bis 70 dB darüber (DGKN).{If(s.ShowsSpl, " Achtung: Das Gerät zeigt dB SPL, davon gehen 24 dB ab.", "")}")
            End If
            If LocksToMains(s.Rate) Then
                list.Add($"**{Num(s.Rate, If(s.Rate = Math.Floor(s.Rate), 0, 1))} Klicks je Sekunde** passen genau in die Netzspannung mit 50 Hz. Das Brummen mittelt sich nicht heraus. Eine krumme Zahl wie 14,7 wählen.")
            ElseIf s.Rate > 15 Then
                list.Add("Die Klicks kommen **zu schnell**. Üblich sind 10 bis 15 je Sekunde, dafür gelten die Grenzwerte.")
            End If
            If Not s.Relaxed Then list.Add("Die Person ist **angespannt**. Nacken und Kiefer liefern Muskelpotentiale, die viel größer sind als die Wellen. Bequem lagern, Kopf stützen, Mund leicht öffnen.")
            If s.Impedance > 5 Then list.Add($"Der **Übergangswiderstand** liegt bei {s.Impedance} kΩ. Unter 5 kΩ und an allen Elektroden möglichst gleich.")
            If s.Averages < 1000 Then list.Add($"**{s.Averages} Mittelungen** sind zu wenig. Üblich sind 2000 (DGKN).")
            If s.LowCut > 200 Then list.Add($"Die **untere Grenzfrequenz** ist mit {s.LowCut} Hz zu hoch. Die Wellen werden flacher und kommen scheinbar zu früh. Erlaubt sind höchstens 100 bis 200 Hz (DGKN).")
            If s.HighCut < 3000 Then list.Add($"Die **obere Grenzfrequenz** ist mit {s.HighCut} Hz zu niedrig. Die Gipfel werden runder und kommen scheinbar zu spät. Richtig sind mindestens 3000 Hz.")
            For side As Integer = 0 To 1
                For wave = 0 To 2
                    Dim auto = r.Ears(side).Main.Peaks(2 * wave)
                    If Not s.Markers(side)(wave).HasValue OrElse Double.IsNaN(auto) Then Continue For
                    Dim off = s.Markers(side)(wave).Value - auto
                    If Math.Abs(off) > 0.15 Then list.Add($"{If(side = 0, "Rechts", "Links")}: Der **Marker {AepSimulator.WaveNames(2 * wave)}** sitzt {Num(Math.Abs(off), 1)} ms zu {If(off > 0, "spät", "früh")}. Er gehört auf den Gipfel.")
                Next
            Next
            Return list
        End Function

        ''' <summary>Laufende Erklärung unter der Lektion und im Simulator.</summary>
        Public Function Describe(s As AepSettings, r As AepResult) As List(Of InfoBlock)
            Dim blocks As New List(Of InfoBlock) From {InfoBlock.Heading("Das sehen Sie gerade")}
            blocks.AddRange(TechnicalProblems(s, r).Select(Function(p) InfoBlock.Warning(p)))
            For side As Integer = 0 To 1
                Dim e = r.Ears(side), name = If(side = 0, "Rechts", "Links")
                If e.Overheard Then
                    blocks.Add(InfoBlock.Warning($"{name}: Die späte, kleine Welle V stammt **nicht von diesem Ohr**. Es hört den Klick gar nicht. Mit Rauschen auf dem Gegenohr verschwindet sie."))
                ElseIf e.Sensation < 50 AndAlso r.Ears(1 - side).Sensation >= 50 Then
                    blocks.Add(InfoBlock.Tip($"{name} liegt der Klick nur **{Math.Max(0, e.Sensation)} dB über der Hörschwelle**. Wellen, die spät kommen oder fehlen, können allein daran liegen."))
                End If
            Next
            If blocks.Any(Function(b) b.Kind = BlockKind.Warning) Then Return blocks

            If s.Temperature < 36 Then blocks.Add(InfoBlock.Tip($"Bei **{s.Temperature} °C** Körpertemperatur leitet die Hörbahn langsamer, die Abstände wachsen auf beiden Seiten. Unter 34 °C ist die Wirkung deutlich. Vor einer Deutung die Temperatur notieren."))
            If s.Polarity = AepPolarity.Suction OrElse s.Polarity = AepPolarity.Pressure Then blocks.Add(InfoBlock.Tip($"Hier wird nur mit **{If(s.Polarity = AepPolarity.Suction, "Sog", "Druck")}** gereizt. Die Grenzwerte stammen aus Messungen mit Druck und Sog zusammen."))
            If s.LowCut < 50 Then blocks.Add(InfoBlock.Tip($"Die **untere Grenzfrequenz** von {s.LowCut} Hz ist erlaubt, lässt aber langsame Störungen durch. Schwankt die Nulllinie, hilft ein höherer Wert bis 100 Hz."))
            If s.Shape <> AepVariant.Usual Then blocks.Add(InfoBlock.Tip(ShapeText(s.Shape)))

            Dim bad = Rows(s, r).Where(Function(x) x.State = ValueState.Abnormal).ToList()
            Dim missing = Enumerable.Range(0, 2).SelectMany(Function(side) Enumerable.Range(0, 3).Where(Function(w) Double.IsNaN(r.Peak(s, side, w))).
                Select(Function(w) $"{AepSimulator.WaveNames(2 * w)} {If(side = 0, "rechts", "links")}")).ToList()
            If bad.Count > 0 Then blocks.Add(InfoBlock.Para("Auffällig: " & String.Join("; ", bad.Select(Function(x) $"{x.Name.Replace(", re / li", "")} ({x.Value})")) & "."))
            If missing.Count > 0 Then blocks.Add(InfoBlock.Para($"Nicht zu erkennen: Welle {String.Join(", ", missing)}."))
            If bad.Count = 0 AndAlso missing.Count = 0 Then blocks.Add(InfoBlock.Good("Die Wellen I, III und V sind auf beiden Seiten da, alle Werte liegen innerhalb der Grenzwerte."))
            Dim meaning = If(s.HideLesion, "", Interpretation(s.Finding))
            If meaning <> "" Then blocks.Add(InfoBlock.Tip(meaning))
            Return blocks
        End Function

        Private Function ShapeText(shape As AepVariant) As String
            Select Case shape
                Case AepVariant.Fused : Return "**IV und V** bilden einen gemeinsamen Gipfel. Das ist normal. Unter Sog trennen sie sich oft, auf der Gegenseite auch."
                Case AepVariant.SmallFour : Return "**Welle IV** ist kaum zu sehen. Das ist normal, für die Auswertung zählen I, III und V."
                Case AepVariant.SmallFive : Return "**Welle V** ist klein und sitzt an der Flanke von IV. Leicht setzt man den Marker auf IV. Sog und Druck getrennt anschauen."
                Case Else : Return "**Welle III** hat zwei Gipfel. Das kommt bei Gesunden vor. Die Ableitung von der Gegenseite hilft beim Zuordnen."
            End Select
        End Function

        Private Function Interpretation(finding As AepFinding) As String
            Select Case finding
                Case AepFinding.Conductive
                    Return "Rechts kommen **alle Wellen gleich viel später**, die Abstände sind normal. Der Klick kommt zu leise im Innenohr an: eine **Schallleitungsstörung**, zum Beispiel im Mittelohr. Hörnerv und Hirnstamm leiten normal."
                Case AepFinding.HighTone
                    Return "Rechts ist **Welle I verspätet**, Welle V fast normal. Der Abstand I–V wirkt dadurch zu kurz. Das passt zu einer **Innenohrschwerhörigkeit** für hohe Töne. Ein Hörtest klärt das."
                Case AepFinding.Deaf
                    Return "Rechts gibt es **gar keine Antwort**. Zuerst Technik prüfen: Kopfhörer, Lautstärke, Gehörgang. Bleibt es dabei, hört das Ohr nichts. Über den Hirnstamm sagt die Kurve dann nichts aus."
                Case AepFinding.Nerve
                    Return "Rechts ist **Welle I normal**, der Abstand **I–III verlängert**. Die Leitung ist zwischen Hörnerv und Brücke gestört. Das passt zu einem **Akustikusneurinom** im Kleinhirnbrückenwinkel. Die Kurve nennt nur den Ort, die Ursache zeigt das MRT."
                Case AepFinding.Brainstem
                    Return "Der Abstand **III–V ist verlängert**, I–III normal. Die Störung liegt **im Hirnstamm** zwischen Brücke und Mittelhirn, zum Beispiel bei Multipler Sklerose. Beide Seiten vergleichen, die Bahnen kreuzen."
                Case AepFinding.Pons
                    Return "Auf **beiden Seiten fehlen IV und V**, die Wellen I bis III sind da. Oberhalb der Brücke kommt nichts mehr an. Das passt zu einer Schädigung im oberen Hirnstamm."
                Case AepFinding.OnlyFirst
                    Return "Auf beiden Seiten ist nur **Welle I** übrig. Das Ohr hört den Klick, der Hirnstamm antwortet nicht. Eine einzelne Messung beweist noch keinen Hirnfunktionsausfall."
                Case Else
                    Return ""
            End Select
        End Function

    End Module

End Namespace
