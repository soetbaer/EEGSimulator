Option Strict On

Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    Public Enum ValueState
        ''' <summary>Kein Grenzwert oder nicht messbar.</summary>
        Neutral
        Normal
        Abnormal
    End Enum

    ''' <summary>Eine Zeile der Messwert-Tabelle.</summary>
    Public NotInheritable Class MeasuredValue
        Public Property Name As String = ""
        Public Property Value As String = ""
        Public Property Limit As String = ""
        Public Property State As ValueState
    End Class

    ''' <summary>Macht aus den Kurven Messwerte, vergleicht sie mit den Grenzwerten und erklärt sie in Worten.</summary>
    Public Module NerveReport

        Private Const NotMeasurable As String = "nicht messbar"
        ''' <summary>Steht hinter jeder Deutung eines eingestellten Befunds: Das Muster ist belegt, das Ausmaß ist erfunden.</summary>
        Public Const ExampleNote As String = " Das Muster ist typisch, das Ausmaß ist ein Übungsbeispiel. Echte Befunde sind verschieden stark ausgeprägt."

        Public Function Num(value As Double, digits As Integer) As String
            Return value.ToString("F" & digits, De)
        End Function

        Private Function Row(name As String, value As Double, unit As String, digits As Integer, limit As Double, isMinimum As Boolean, source As String) As MeasuredValue
            Dim r As New MeasuredValue With {.Name = name}
            If limit > 0 Then
                r.Limit = $"{If(isMinimum, "mindestens", "höchstens")} {Num(limit, If(limit = Math.Floor(limit) AndAlso digits = 0, 0, 1))} {unit} ({source})"
            Else
                r.Limit = "im Seitenvergleich"
            End If
            If Double.IsNaN(value) Then
                r.Value = NotMeasurable
                Return r
            End If
            r.Value = $"{Num(value, digits)} {unit}"
            If limit > 0 Then
                ' verglichen wird, was dasteht: gerundet
                Dim shown = Math.Round(value, If(digits = 0, 1, digits))
                r.State = If(If(isMinimum, shown < limit, shown > limit), ValueState.Abnormal, ValueState.Normal)
            End If
            Return r
        End Function

        Public Function Rows(s As NerveSettings, result As NerveResult) As List(Of MeasuredValue)
            Dim study = s.Study
            Dim list As New List(Of MeasuredValue)
            Dim first = result.Traces(0)
            Dim amplitude = If(first.Measurable, first.Amplitude, Double.NaN)
            If result.F IsNot Nothing Then Return FRows(s, result, amplitude)
            If study.Sensory Then
                list.Add(Row("Latenz", If(first.Measurable, result.Latency(s, 0), Double.NaN), "ms", 1, 0, False, ""))
                list(0).Limit = "hängt vom Abstand ab"
                list.Add(Row("Sensible Leitgeschwindigkeit", result.Velocity(s, 0), "m/s", 1, study.VelocityLimit, True, study.MainSource))
                list.Add(Row("Amplitude", amplitude, "µV", 1, study.AmplitudeLimit, True, NerveCatalog.SourceBook))
                Return list
            End If

            list.Add(Row("Distale motorische Latenz (DML)", If(first.Measurable, result.Latency(s, 0), Double.NaN), "ms", 1, study.LatencyLimit, False, study.MainSource))
            list.Add(Row("Amplitude an Reizort 1", amplitude, "mV", 1, study.AmplitudeLimit, True, NerveCatalog.SourceBook))
            For seg = 0 To study.SegmentMm.Length - 1
                list.Add(Row($"Leitgeschwindigkeit {seg + 1} bis {seg + 2}", result.Velocity(s, seg), "m/s", 1, study.VelocityLimit, True, NerveCatalog.SourceBook))
            Next
            If study.SlowingLimit > 0 Then
                list.Add(Row(study.SlowingName, Math.Max(0, result.Velocity(s, 0) - result.Velocity(s, 1)), "m/s", 1,
                             study.SlowingLimit, False, NerveCatalog.SourceGuideline))
            End If
            list.Add(AmplitudeDrop(s, result))
            Return list
        End Function

        Private Function FRows(s As NerveSettings, result As NerveResult, amplitude As Double) As List(Of MeasuredValue)
            Dim study = s.Study, f = result.F
            Dim ofLeg = If(study.F.DependsOnSize, $", {FWaveNorm.BodySizes(s.BodySize).Substring(4)}", "")
            Dim shortest = f.Latency(s, 1), m = If(result.Traces(0).Measurable, result.Latency(s, 0), Double.NaN)
            Dim list As New List(Of MeasuredValue) From {
                Row("DML der M-Antwort", m, "ms", 1, study.LatencyLimit, False, study.MainSource),
                Row("Amplitude der M-Antwort", amplitude, "mV", 1, study.AmplitudeLimit, True, NerveCatalog.SourceBook),
                Row("Kürzeste F-Latenz", shortest, "ms", 1, study.F.LatencyLimit(study.F.Index(s.BodySize)), False, NerveCatalog.SourceBook & ofLeg),
                Row("F minus M", shortest - m, "ms", 1, 0, False, ""),
                Row("Chronodispersion", If(f.Count > 1, f.Latency(s, 2) - shortest, Double.NaN), "ms", 1, study.F.DispersionLimit, False, NerveCatalog.SourceMilnik)}
            list(3).Limit = "ohne festen Grenzwert"
            If f.Readable AndAlso f.Count = 0 Then list(2).Value = "keine F-Welle"

            Dim persistence As New MeasuredValue With {.Name = "Persistenz", .Limit = $"über 50 % ({NerveCatalog.SourceMilnik})", .Value = NotMeasurable}
            If f.Readable Then
                persistence.Value = $"{f.Count} von {f.Latencies.Length}, {Num(f.Persistence, 0)} %"
                persistence.State = If(f.Persistence > 50, ValueState.Normal, ValueState.Abnormal)
            End If
            If Not study.F.PersistenceCounts Then
                persistence.Limit = $"hier kein sicherer Befund ({NerveCatalog.SourceBook})"
                persistence.State = ValueState.Neutral
            End If
            list.Add(persistence)
            Return list
        End Function

        ''' <summary>
        ''' Um wie viel Prozent ist die Antwort am obersten Reizort kleiner als am Vergleichsort?
        ''' Verglichen wird mit dem untersten Reizort, am N. ulnaris nach der Leitlinie mit dem Reizort unter dem Sulcus.
        ''' </summary>
        Public Function DropPercent(s As NerveSettings, result As NerveResult) As Double
            Dim lower = result.Traces(DropReference(s)), upper = result.Traces.Last()
            If Not lower.Measurable OrElse Not upper.Measurable Then Return Double.NaN
            Return Math.Max(0, 100 * (1 - upper.Amplitude / lower.Amplitude))
        End Function

        Private Function DropReference(s As NerveSettings) As Integer
            Return If(s.NerveId = NerveId.Ulnar, 1, 0)
        End Function

        Private Function AmplitudeDrop(s As NerveSettings, result As NerveResult) As MeasuredValue
            Dim drop = DropPercent(s, result)
            Dim ulnar = (s.NerveId = NerveId.Ulnar)
            ' Leitlinien: am Ellenbogen auffällig ab 20 %, sonst spricht erst ein Abfall über 50 % für einen Leitungsblock
            Dim limit = If(ulnar, 20, 50)
            Dim r As New MeasuredValue With {.Name = $"Amplitudenabfall {DropReference(s) + 1} bis {s.Study.Stimuli.Length}", .Limit = $"{If(ulnar, "unter", "höchstens")} {limit} % ({NerveCatalog.SourceGuideline})"}
            If Double.IsNaN(drop) Then
                r.Value = NotMeasurable
            Else
                r.Value = $"{Num(drop, 0)} %"
                r.State = If(If(ulnar, Math.Round(drop) >= limit, Math.Round(drop) > limit), ValueState.Abnormal, ValueState.Normal)
            End If
            Return r
        End Function

        ''' <summary>Technische Fehler, die man vor jeder Deutung beheben muss.</summary>
        Public Function TechnicalProblems(s As NerveSettings, result As NerveResult) As List(Of String)
            Dim list As New List(Of String)
            Dim study = s.Study
            For i = 0 To result.Traces.Length - 1
                Dim t = result.Traces(i)
                Dim site = If(result.Traces.Length = 1, "", $"Reizort {i + 1}: ")
                If t.Recruited < 0.03 Then
                    list.Add($"{site}Der Reiz ist zu schwach. Es kommt keine Antwort.")
                ElseIf t.Recruited < 0.985 Then
                    list.Add($"{site}Der Reiz ist **submaximal**, erst {Num(t.Recruited * 100, 0)} % der Fasern antworten. Amplitude und Latenz sind noch nicht verwertbar.")
                ElseIf t.TooStrong Then
                    list.Add($"{site}Der Reiz ist unnötig stark. Der Strom breitet sich aus, die Latenz wird zu kurz und Nachbarnerven werden mitgereizt.")
                End If
            Next
            If s.Swapped AndAlso result.F IsNot Nothing Then
                list.Add("**Der Reizblock liegt wie bei der motorischen Messung.** Für die F-Welle gehört die Kathode (−) nach proximal. So wird die F-Latenz zu lang und die DML zu kurz.")
            ElseIf s.Swapped Then
                list.Add($"**Kathode und Anode sind vertauscht.** Der Strom erregt den Nerv etwa {Num(NerveSimulator.ElectrodeGapMm / 10, 1)} cm weiter weg, die Latenz ist zu lang.")
            End If
            If Not s.GroundBetween Then list.Add("Die **Erde** liegt nicht zwischen Reiz- und Ableitelektrode. Das Reizartefakt ist groß und verbiegt die Grundlinie.")
            If s.Temperature < NerveCatalog.MinimumTemperature Then
                list.Add($"Die Haut ist mit {Num(s.Temperature, 0)} °C **zu kalt**. Kälte verlängert die Latenz und senkt die Leitgeschwindigkeit. Erst erwärmen, am besten auf 34 °C.")
            End If
            If study.Sensory AndAlso result.Traces(0).Recruited > 0.5 AndAlso Not result.Traces(0).Measurable Then
                list.Add("Die Antwort geht im **Rauschen** unter. Mehr Durchgänge mitteln.")
            End If
            For i = 0 To result.Traces.Length - 1
                If s.Markers(i).HasValue AndAlso result.Traces(i).Measurable Then
                    Dim off = s.Markers(i).Value - result.Traces(i).Onset
                    If Math.Abs(off) >= If(study.Sensory, 0.15, 0.3) Then
                        list.Add($"{If(result.Traces.Length = 1, "Der", $"Reizort {i + 1}: Der")} **Marker** sitzt {Num(Math.Abs(off), 1)} ms zu {If(off > 0, "spät", "früh")}.")
                    End If
                End If
            Next
            If result.F IsNot Nothing Then AddFProblems(s, result.F, list)
            For i = 0 To If(study.Sensory, 0, study.SegmentMm.Length - 1)
                Dim off = s.DistanceMm(i) - s.TrueMm(i)
                If Math.Abs(off) >= 5 Then
                    list.Add($"Die **Strecke** {If(study.Sensory, "zur Ableitung", $"{i + 1} bis {i + 2}")} ist {Num(Math.Abs(off) / 10, 1)} cm zu {If(off > 0, "lang", "kurz")} gemessen.")
                End If
            Next
            Return list
        End Function

        Private Sub AddFProblems(s As NerveSettings, f As FWaveResult, list As List(Of String))
            If Not s.Relaxed Then list.Add("Der **Muskel ist angespannt**. Seine Aktivität überdeckt die F-Wellen. Um Entspannung bitten und höchstens alle 2 Sekunden reizen.")
            If f.CutOff Then list.Add("Die Zeitachse ist **zu kurz**. Späte F-Wellen liegen außerhalb des Fensters. Mehr ms je Skalenteil wählen.")
            If Not f.Measurable Then Return
            For marker = 1 To 2
                Dim off = f.Latency(s, marker) - If(marker = 1, f.Shortest, f.Longest)
                If Math.Abs(off) >= 0.5 Then
                    list.Add($"Der **Marker** der {If(marker = 1, "kürzesten", "längsten")} F-Latenz sitzt {Num(Math.Abs(off), 1)} ms zu {If(off > 0, "spät", "früh")}.")
                End If
            Next
        End Sub

        ''' <summary>Laufende Erklärung unter der Lektion und im Simulator.</summary>
        Public Function Describe(s As NerveSettings, result As NerveResult) As List(Of InfoBlock)
            Dim blocks As New List(Of InfoBlock) From {InfoBlock.Heading("Das sehen Sie gerade")}
            Dim problems = TechnicalProblems(s, result)
            For Each p In problems
                blocks.Add(InfoBlock.Warning(p))
            Next
            If problems.Count > 0 Then
                blocks.Add(InfoBlock.Para("Zuerst die Technik in Ordnung bringen, dann die Werte deuten."))
                Return blocks
            End If

            If s.Temperature < NerveCatalog.NormalTemperature Then
                blocks.Add(InfoBlock.Tip($"Die Haut hat {Num(s.Temperature, 0)} °C. Das ist noch in Ordnung (DGKN: ideal 32 bis 34 °C), die Grenzwerte gelten aber für 34 °C. " &
                                         "Bei einem knapp auffälligen Wert erwärmen und neu messen."))
            End If

            If result.F IsNot Nothing AndAlso s.AWave Then
                blocks.Add(InfoBlock.Tip("Zwischen M-Antwort und F-Wellen steht bei jedem Reiz dieselbe kleine Welle an derselben Stelle: die **A-Welle**. Sie zählt nicht als F-Welle."))
            End If

            Dim bad = Rows(s, result).Where(Function(r) r.State = ValueState.Abnormal).ToList()
            If bad.Count = 0 Then
                If s.Finding = NerveFinding.Healthy Then
                    blocks.Add(InfoBlock.Good("Die Technik stimmt, alle Werte liegen innerhalb der Grenzwerte."))
                Else
                    blocks.Add(InfoBlock.Para($"Eingestellt ist »{FindingName(s.Nerve, s.Finding)}«, doch bei dieser Messung liegen alle Werte innerhalb der Grenzwerte. " &
                                              NextStep(s, result)))
                End If
                Return blocks
            End If
            blocks.Add(InfoBlock.Para("Auffällig: " & String.Join(", ", bad.Select(Function(r) $"{r.Name} ({r.Value})")) & "."))
            blocks.Add(InfoBlock.Tip(If(result.F Is Nothing, Interpretation(s), FInterpretation(s)) & If(s.Finding = NerveFinding.Healthy, "", ExampleNote)))
            Return blocks
        End Function

        ''' <summary>Was hilft weiter, wenn diese Messung einen eingestellten Befund nicht zeigt?</summary>
        Private Function NextStep(s As NerveSettings, result As NerveResult) As String
            If result.F IsNot Nothing Then Return "Messen Sie auch die einzelnen Abschnitte motorisch."
            If s.Finding = NerveFinding.Proximal Then Return "Die Schädigung liegt oberhalb aller Reizorte. Messen Sie die F-Welle."
            Return "Vergleichen Sie die Gegenseite und messen Sie auch " & If(s.Study.Sensory, "motorisch.", "sensibel.")
        End Function

        Private Function FInterpretation(s As NerveSettings) As String
            Select Case s.Finding
                Case NerveFinding.Proximal
                    Return "Die M-Antwort ist normal, die F-Wellen kommen spät oder selten. Die Störung liegt oberhalb des Reizortes. Sind auch die Abschnitte an Arm oder Bein normal, spricht das für eine Schädigung **nahe der Nervenwurzel**."
                Case NerveFinding.Demyelination
                    Return "Der ganze Weg zum Rückenmark und zurück ist verlangsamt, die F-Latenzen streuen stark. Das passt zu einer Schädigung der **Markscheide**."
                Case NerveFinding.AxonLoss
                    Return "Die M-Antwort ist klein, und F-Wellen sind selten oder fehlen. Das passt zu einem **Verlust von Nervenfasern**. Bei einer M-Antwort unter 2 mV sind nach Baum keine F-Wellen zu erwarten."
                Case NerveFinding.Entrapment
                    If s.Nerve.Lesion = LesionSite.Distal Then Return $"Die F-Latenz ist nur um so viel länger wie die DML. »F minus M« bleibt normal, die Engstelle liegt also unterhalb des Reizortes: **{s.Nerve.LesionName}**."
                    Return "Der Weg der F-Welle führt auch über die Engstelle. Wo genau sie liegt, zeigt erst die motorische Messung der einzelnen Abschnitte."
                Case Else
                    Return "Der Nerv selbst ist gesund. Prüfen Sie Marker und Technik noch einmal."
            End Select
        End Function

        Private Function Interpretation(s As NerveSettings) As String
            Select Case s.Finding
                Case NerveFinding.AxonLoss
                    Return "Die Antwort ist klein, das Tempo fast normal. Das passt zu einem **Verlust von Nervenfasern**."
                Case NerveFinding.Demyelination
                    Return "Der ganze Nerv leitet langsam, die Antwort ist verbreitert. Das passt zu einer Schädigung der **Markscheide**."
                Case NerveFinding.Entrapment
                    If s.Nerve.Lesion = LesionSite.Distal Then
                        Return If(s.Study.Sensory, "Die sensible Leitung über der Engstelle ist verlangsamt.",
                                                   "Nur das unterste Stück ist verlangsamt, weiter oben leitet der Nerv normal.") & $" Das passt zur Engstelle: **{s.Nerve.LesionName}**."
                    End If
                    If s.Study.Sensory Then Return "Das Tempo am unteren Stück ist normal, die Amplitude aber klein. Fasern sind untergegangen, der Ort der Schädigung liegt weiter oben."
                    Return $"Nur der oberste Abschnitt ist langsam und die Amplitude fällt dort ab. Dazwischen liegt die Schädigung: **{s.Nerve.LesionName}**."
                Case Else
                    Return "Der Nerv selbst ist gesund. Prüfen Sie Marker, Strecke und Technik noch einmal."
            End Select
        End Function

        Public Function FindingName(n As Nerve, f As NerveFinding) As String
            Select Case f
                Case NerveFinding.Entrapment : Return n.LesionName
                Case NerveFinding.AxonLoss : Return "Verlust von Nervenfasern"
                Case NerveFinding.Demyelination : Return "Geschädigte Markscheiden"
                Case NerveFinding.Proximal : Return "Schädigung nahe der Wurzel"
                Case Else : Return "Gesund"
            End Select
        End Function

        ''' <summary>Befunde, die es am gewählten Nerv gibt.</summary>
        Public Function FindingsFor(n As Nerve) As NerveFinding()
            Return {NerveFinding.Healthy, NerveFinding.Entrapment, NerveFinding.AxonLoss, NerveFinding.Demyelination, NerveFinding.Proximal}.
                Where(Function(f) (f <> NerveFinding.Entrapment OrElse n.Lesion <> LesionSite.None) AndAlso (f <> NerveFinding.Proximal OrElse n.F IsNot Nothing)).ToArray()
        End Function

    End Module

End Namespace
