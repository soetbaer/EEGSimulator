Option Strict On

Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    ''' <summary>Macht aus den VEP-Kurven Messwerte, vergleicht sie mit Grenzwerten und erklärt sie in Worten.</summary>
    Public Module VepReport

        Private Const NotMeasurable As String = "nicht messbar"
        Private Const OwnLab As String = "Ihr Labor"

        ' Beispielwerte
        Public Const LimitLarge As Double = 114
        Public Const LimitSmall As Double = 120
        Public Const SideLimit As Double = 8
        Public Const AmplitudeLimit As Double = 50
        Public Const RunLimit As Double = 3

        Public ReadOnly EyeNames As String() = {"rechtes Auge", "linkes Auge"}

        Private Function Num(value As Double, digits As Integer) As String
            Return NerveReport.Num(value, digits)
        End Function

        ''' <summary>Grenzwert der P100 und seine Herkunft.</summary>
        Public Function P100Limit(s As VepSettings) As (Limit As Double, Source As String)
            If s.Norm IsNot Nothing Then Return (Math.Round(s.Norm.Limit, 1), OwnLab)
            Return If(s.TargetMinutes < 30, (LimitSmall, "Lowitzsch"), (LimitLarge, "Milnik"))
        End Function

        Public Function LatencySideLimit(s As VepSettings) As (Limit As Double, Source As String)
            Return If(s.Norm IsNot Nothing, (Math.Round(s.Norm.SideLimit, 1), OwnLab), (SideLimit, "Milnik"))
        End Function

        ''' <summary>Um wie viel Prozent ist die kleinere Antwort kleiner als die größere?</summary>
        Public Function AmplitudeDifference(s As VepSettings, r As VepResult) As Double
            Dim a = r.Amplitude(s, 0), b = r.Amplitude(s, 1)
            Return 100 * (1 - Math.Min(a, b) / Math.Max(a, b))
        End Function

        Private Function Upper(name As String, value As Double, unit As String, digits As Integer, limit As Double, source As String) As MeasuredValue
            Dim row As New MeasuredValue With {.Name = name, .Value = NotMeasurable,
                                               .Limit = $"höchstens {Num(limit, If(limit = Math.Floor(limit), 0, 1))} {unit} ({source})"}
            If Double.IsNaN(value) Then Return row
            row.Value = $"{Num(value, digits)} {unit}"
            row.State = If(Math.Round(value, digits) > limit, ValueState.Abnormal, ValueState.Normal)
            Return row
        End Function

        Public Function Rows(s As VepSettings, r As VepResult) As List(Of MeasuredValue)
            Dim list As New List(Of MeasuredValue)
            Dim limit = P100Limit(s), side = LatencySideLimit(s)
            For eye = 0 To 1
                Dim row = Upper($"P100 {EyeNames(eye)}", r.Latency(s, eye, 1), "ms", 1, limit.Limit, limit.Source)
                ' keine Antwort trotz richtiger Technik ist selbst ein Befund
                If Not r.Eyes(eye).Measurable AndAlso TechnicalProblems(s, r).Count = 0 Then
                    row.Value = "keine Antwort"
                    row.State = ValueState.Abnormal
                End If
                list.Add(row)
            Next
            list.Add(Upper("Seitenunterschied der P100", Math.Abs(r.Latency(s, 0, 1) - r.Latency(s, 1, 1)), "ms", 1, side.Limit, side.Source))
            Dim sizes = Enumerable.Range(0, 2).Select(Function(eye) If(r.Eyes(eye).Measurable, Num(r.Amplitude(s, eye), 1), "–"))
            list.Add(New MeasuredValue With {.Name = "Amplitude N75–P100, re / li", .Value = $"{String.Join(" / ", sizes)} µV", .Limit = "im Seitenvergleich"})
            list.Add(Upper("Seitenunterschied der Amplitude", AmplitudeDifference(s, r), "%", 0, AmplitudeLimit, "DGKN"))
            list.Add(Upper("Abstand der Durchgänge", RunDifference(r), "ms", 1, RunLimit, "DGKN"))
            Return list
        End Function

        ''' <summary>Größter Unterschied der P100 zwischen den beiden Durchgängen eines Auges in ms.</summary>
        Public Function RunDifference(r As VepResult) As Double
            Dim eyes = r.Eyes.Where(Function(e) e.Measurable).ToArray()
            Return If(eyes.Length = 0, Double.NaN, eyes.Max(Function(e) Math.Abs(e.RunP100(0) - e.RunP100(1))))
        End Function

        ''' <summary>Fehler bei Raum, Monitor, Person und Gerät, die man vor jeder Deutung beheben muss.</summary>
        Public Function TechnicalProblems(s As VepSettings, r As VepResult) As List(Of String)
            Dim list As New List(Of String)
            If Not s.Patched Then list.Add("Das andere Auge ist **nicht abgedeckt**. Beide Augen antworten zugleich, ein Schaden auf einer Seite bleibt verborgen.")
            Select Case s.Gaze
                Case VepGaze.Wandering : list.Add("Der **Blick schweift ab**. Die P100 kommt später, wird kleiner und wechselt. Ansprechen, Pausen machen, Augen beobachten.")
                Case VepGaze.Low : list.Add("Die Person schaut auf den **unteren Rand**. Das Muster reizt dann die falsche Hälfte der Netzhaut, die Kurve kehrt sich um. Monitor auf Augenhöhe stellen.")
                Case VepGaze.Away : list.Add("Die Person **schaut am Monitor vorbei**. Ohne Blick auf den Fixpunkt gibt es keine Antwort.")
            End Select
            If Not s.Glasses Then list.Add("Der **Sehfehler ist nicht ausgeglichen**. Ohne Brille wird das Muster unscharf, die P100 kommt später und ist kleiner. Gezeigt sind 4 Dioptrien Unschärfe" & If(s.TargetMinutes < 30, ", bei kleinen Karos bleibt fast keine Antwort übrig", "") & ".")
            If s.Pupil = VepPupil.Narrow Then list.Add("Die **Pupillen sind eng**. Die P100 kann bis zu 12 ms später kommen. Messung verschieben.")
            If s.Pupil = VepPupil.Wide Then list.Add("Die **Pupillen sind weit**, zum Beispiel durch Augentropfen. Die P100 kann bis zu 10 ms früher kommen. Messung verschieben.")
            If s.Room = VepRoom.Bright Then list.Add("Der Raum ist **zu hell**. Das Licht hellt die dunklen Karos auf und senkt den Kontrast.")
            If s.Room = VepRoom.Dark Then list.Add("Der Raum ist **völlig dunkel**. Die DGKN empfiehlt gleichbleibendes, leicht gedämpftes Licht.")

            Dim ownValid = s.Norm IsNot Nothing AndAlso s.Norm.LabKey = s.LabKey
            If s.Norm IsNot Nothing AndAlso Not ownValid Then
                list.Add("Die **eigenen Normwerte** wurden unter anderen Bedingungen ermittelt. Bedingungen zurückstellen oder die Normwerte neu ermitteln.")
            End If
            If Not ownValid Then
                If Math.Abs(s.CheckMinutes / s.TargetMinutes - 1) > 0.1 Then
                    list.Add($"Der **Abstand passt nicht** zur Karogröße: Ein Karo erscheint unter {Num(s.CheckMinutes, 0)} statt {Num(s.TargetMinutes, 0)} Bogenminuten. Richtig wären {Num(s.IdealDistanceCm, 0)} cm.")
                End If
                If s.Contrast < 80 Then list.Add($"Der **Kontrast** des Monitors ist mit {s.Contrast} % zu gering. Die P100 kommt später und ist kleiner.")
                If Not s.LagCorrected Then list.Add("Der **Flachbildschirm** zeigt das Muster verspätet. Gerät und Bildschirm abgleichen oder eigene Normwerte ermitteln.")
            End If
            If Not s.Relaxed Then list.Add("Die **Nackenmuskeln** sind angespannt. Ihre Aktivität überlagert die Kurve. Kopf anlehnen lassen.")
            If s.Impedance > 5 Then list.Add($"Der **Übergangswiderstand** ist mit {s.Impedance} kΩ zu hoch (DGKN: unter 5 kΩ). Haut neu vorbereiten.")
            If VepSimulator.IsSteadyState(s) Then
                list.Add("Die **Reize folgen zu schnell**. Die Antworten laufen ineinander, N75 und P100 sind nicht mehr zu erkennen (DGKN: 1 bis 2 je Sekunde).")
            ElseIf EvokedMath.LocksToMains(s.Rate) Then
                list.Add($"Bei {Num(s.Rate, 1)} Reizen je Sekunde fällt jeder Reiz auf dieselbe Stelle der **Netzspannung**. Das 50-Hz-Brummen mittelt sich nicht weg. Besser 1,7 je Sekunde.")
            End If
            If s.LowCut > 0.5 Then list.Add($"Der **Hochpass** steht auf {Num(s.LowCut, 0)} Hz (DGKN: höchstens 0,5 Hz). Er verformt die Antwort.")
            If s.HighCut < 100 Then list.Add($"Der **Tiefpass** steht auf {Num(s.HighCut, 0)} Hz (DGKN: mindestens 100 Hz). Er glättet die Kurve, verschiebt aber die P100 nach hinten.")

            If s.Averages < 50 Then list.Add($"{If(s.Averages = 1, "Ein einzelner Reiz ist", $"{s.Averages} Mittelungen sind")} **zu wenig** (DGKN: 50 bis 100).")
            If list.Count = 0 Then
                Dim difference = RunDifference(r)
                If difference > RunLimit Then list.Add($"Die beiden Durchgänge liegen {Num(difference, 1)} ms auseinander, sie sind **nicht reproduziert** (DGKN: höchstens 3 ms). Mehr mitteln oder wiederholen.")
            End If
            For eye = 0 To 1
                If Not r.Eyes(eye).Measurable Then Continue For
                For marker = 0 To 1
                    If Not s.Markers(eye)(marker).HasValue Then Continue For
                    Dim off = s.Markers(eye)(marker).Value - If(marker = 0, r.Eyes(eye).N75, r.Eyes(eye).P100)
                    If Math.Abs(off) >= 3 Then
                        list.Add($"{If(eye = 0, "Rechtes", "Linkes")} Auge: Der **Marker** {If(marker = 0, "N75", "P100")} sitzt {Num(Math.Abs(off), 1)} ms zu {If(off > 0, "spät", "früh")}.")
                    End If
                Next
            Next
            Return list
        End Function

        ''' <summary>Laufende Erklärung unter der Lektion und im Simulator.</summary>
        Public Function Describe(s As VepSettings, r As VepResult) As List(Of InfoBlock)
            Dim blocks As New List(Of InfoBlock) From {InfoBlock.Heading("Das sehen Sie gerade")}
            Dim problems = TechnicalProblems(s, r)
            For Each p In problems
                blocks.Add(InfoBlock.Warning(p))
            Next
            If problems.Count > 0 Then
                blocks.Add(InfoBlock.Para("Zuerst die Untersuchung in Ordnung bringen, dann die Werte deuten."))
                Return blocks
            End If

            If s.Norm IsNot Nothing Then blocks.Add(InfoBlock.Tip(NormText(s.Norm)))
            Dim bad = Rows(s, r).Where(Function(x) x.State = ValueState.Abnormal).ToList()
            If bad.Count > 0 Then
                blocks.Add(InfoBlock.Para("Auffällig: " & String.Join(", ", bad.Select(Function(x) $"{x.Name} ({x.Value})")) & "."))
            Else
                blocks.Add(InfoBlock.Good("Die Untersuchung stimmt, die Durchgänge decken sich, alle Werte liegen innerhalb der Grenzwerte."))
            End If
            Dim meaning = Interpretation(s)
            If meaning <> "" Then blocks.Add(InfoBlock.Tip(meaning & If(s.Finding = VepFinding.WShape, "", NerveReport.ExampleNote)))
            Return blocks
        End Function

        ''' <summary>Eigene Normwerte in Worten.</summary>
        Public Function NormText(n As VepNorm) As String
            Return $"Eigene Normwerte aus {n.Persons} gesunden Personen: P100 im Mittel **{Num(n.Mean, 1)} ms**, Standardabweichung {Num(n.Sd, 1)} ms, Grenze **{Num(n.Limit, 1)} ms**."
        End Function

        Private Function Interpretation(s As VepSettings) As String
            Select Case s.Finding
                Case VepFinding.WShape
                    If s.EarReference Then Return "Mit den Ohren als Referenz hat die P100 nur noch einen Gipfel. Der Doppelgipfel kam von der Elektrode Fz."
                    Return "Die P100 hat auf beiden Seiten **zwei Gipfel (W-Form)**. Beidseits gleich ist das eine Normvariante. Gemessen wird hier die Mitte zwischen den Gipfeln. Versuchen Sie es mit den Ohren als Referenz."
                Case VepFinding.Demyelination
                    Return "Die P100 des rechten Auges kommt deutlich zu spät, die Form ist gut erhalten. Das passt zu einer geschädigten **Markscheide** des rechten Sehnervs, zum Beispiel nach einer Sehnervenentzündung."
                Case VepFinding.Loss
                    Return "Vom rechten Auge kommt keine Antwort, obwohl die Untersuchung stimmt. Das gibt es bei einer **akuten Sehnervenentzündung** oder sehr schlechter Sehschärfe. Vorher Blick, Abdeckung und Elektroden noch einmal prüfen und die Analysezeit auf 500 ms stellen."
                Case VepFinding.AxonLoss
                    Return "Die Antwort des rechten Auges ist viel kleiner, kommt aber pünktlich. Das passt zu einem **Verlust von Nervenfasern**. Auch eine Erkrankung des Auges selbst kann so aussehen."
                Case Else
                    Return ""
            End Select
        End Function

        Public ReadOnly FindingNames As String() = {"Gesund", "Gesund mit W-Form", "Nach Sehnervenentzündung rechts", "Akute Sehnervenentzündung rechts", "Verlust von Nervenfasern rechts"}

    End Module

End Namespace
