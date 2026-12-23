Option Strict On

Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    ''' <summary>Macht aus den SEP-Kurven Messwerte, vergleicht sie mit Grenzwerten und erklärt sie in Worten.</summary>
    Public Module SepReport

        ' Obere Grenzwerte nach Stöhr (Mittelwert + 2,5 SD), Reihenfolge wie SepSite: Hirnrinde, HWK2, Rückenmark, Nerv
        Private ReadOnly ArmLimits As Double() = {22.3, 15.9, 15.8, 12.4}
        Private ReadOnly ArmSides As Double() = {1.1, 0.74, 0.7, 0.74}
        Private ReadOnly LegLimits As Double() = {43.9, 34.3, 25.8, 21.4}
        Private ReadOnly LegSides As Double() = {2.1, 1.9, 1.2, 1.5}

        Private ReadOnly ArmPeaks As String() = {"N20", "N13b", "N13a", "N9"}
        Private ReadOnly LegPeaks As String() = {"P40", "N30", "N22", "N18"}
        Private ReadOnly ArmSites As String() = {"CP3/CP4", "HWK2", "HWK7", "Erb"}
        Private ReadOnly LegSites As String() = {"CPz", "HWK2", "LWK1", "LWK5"}

        Public Const AmplitudeLimit As Double = 50
        ''' <summary>P40 in ms geteilt durch die Körpergröße in m (Jörg).</summary>
        Public Const HeightRatioLimit As Double = 25

        Public ReadOnly ArmFindings As (Name As String, Finding As SepFinding)() = {
            ("Gesund", SepFinding.Healthy), ("Armgeflecht rechts", SepFinding.Roots), ("Unteres Halsmark rechts", SepFinding.LowerCord),
            ("Oberes Halsmark rechts", SepFinding.UpperCord), ("Hirnstamm oder Großhirn", SepFinding.Brain), ("Polyneuropathie", SepFinding.Neuropathy)}
        Public ReadOnly LegFindings As (Name As String, Finding As SepFinding)() = {
            ("Gesund", SepFinding.Healthy), ("Cauda equina rechts", SepFinding.Roots), ("Rückenmark (Hals oder Brust)", SepFinding.LowerCord),
            ("Hirnstamm oder Großhirn", SepFinding.Brain), ("Polyneuropathie", SepFinding.Neuropathy)}

        Private Function Num(value As Double, digits As Integer) As String
            Return NerveReport.Num(value, digits)
        End Function

        Public Function Findings(limb As SepLimb) As (Name As String, Finding As SepFinding)()
            Return If(limb = SepLimb.Arm, ArmFindings, LegFindings)
        End Function

        Public Function PeakName(limb As SepLimb, site As SepSite) As String
            Return If(limb = SepLimb.Arm, ArmPeaks, LegPeaks)(site)
        End Function

        ''' <summary>Name des Ableitorts; über der Hirnrinde des Arms die Seite, die zum Reiz gehört.</summary>
        Public Function SiteName(s As SepSettings, site As SepSite) As String
            If s.Limb = SepLimb.Arm AndAlso site = SepSite.Cortex Then Return If((s.Side = 0) = (s.Scalp = SepScalp.Correct), "CP3", "CP4")
            Return If(s.Limb = SepLimb.Arm, ArmSites, LegSites)(site)
        End Function

        ''' <summary>Referenz (+) des Kanals.</summary>
        Public Function ReferenceName(s As SepSettings, site As SepSite) As String
            If s.Limb = SepLimb.Leg AndAlso site >= SepSite.Cord Then Return "Beckenkamm"
            If s.Limb = SepLimb.Arm AndAlso site = SepSite.Cord AndAlso s.FrontNeckReference Then Return "vorderer Hals"
            Return "Fz"
        End Function

        Public Function Limit(limb As SepLimb, site As SepSite) As Double
            Return If(limb = SepLimb.Arm, ArmLimits, LegLimits)(site)
        End Function

        Public Function SideLimit(limb As SepLimb, site As SepSite) As Double
            Return If(limb = SepLimb.Arm, ArmSides, LegSides)(site)
        End Function

        ''' <summary>Abstände zwischen den Gipfeln, die sich mit den gewählten Kanälen berechnen lassen.</summary>
        Public Function Intervals(s As SepSettings) As List(Of (From As SepSite, [To] As SepSite, Limit As Double, SideLimit As Double))
            Dim list As New List(Of (SepSite, SepSite, Double, Double))
            Dim arm = s.Limb = SepLimb.Arm
            If arm Then
                If s.Channels >= 3 Then list.Add((SepSite.Nerve, SepSite.Cord, 4.87, 0.61))
                If s.Channels >= 2 Then list.Add((SepSite.Cord, SepSite.Cortex, 7.25, 0.98))
                If s.Channels >= 4 Then list.Add((SepSite.Neck, SepSite.Cortex, 7.06, 1.02))
            Else
                If s.Channels = 2 OrElse s.Channels >= 3 Then list.Add((SepSite.Cord, SepSite.Cortex, 21.3, 3.5))
                If s.Channels >= 4 Then list.Add((SepSite.Nerve, SepSite.Cord, 6.0, 2.66))
                If s.Channels >= 3 Then
                    list.Add((SepSite.Cord, SepSite.Neck, 10.4, 2.41))
                    list.Add((SepSite.Neck, SepSite.Cortex, 12.9, 2.82))
                End If
            End If
            Return list
        End Function

        Private Structure Check
            Public Row As MeasuredValue
            Public Problems As List(Of String)
        End Structure

        ''' <summary>Zeile »rechts / links (Differenz)« mit Prüfung gegen Grenzwert und erlaubten Seitenunterschied.</summary>
        Private Function Compare(name As String, right As Double, left As Double, unitLimit As Double, sideLimit As Double, missingIsBad As Boolean) As Check
            Dim c As New Check With {.Problems = New List(Of String), .Row = New MeasuredValue With {
                .Name = name & ", re / li", .Limit = $"höchstens {Num(unitLimit, 1)}, Seite {Num(sideLimit, If(sideLimit < 1, 2, 1))} ms (Stöhr)"}}
            Dim show = Function(v As Double) If(Double.IsNaN(v), If(name.StartsWith("Abstand"), "–", "fehlt"), Num(v, 1))
            Dim bad = False
            For side As Integer = 0 To 1
                Dim v = {right, left}(side), sideName = {"rechts", "links"}(side)
                If Double.IsNaN(v) Then
                    If missingIsBad Then
                        bad = True
                        c.Problems.Add($"{name} fehlt {sideName}")
                    End If
                Else
                    c.Row.State = If(c.Row.State = ValueState.Abnormal, c.Row.State, ValueState.Normal)
                    If Math.Round(v, 1) > unitLimit Then
                        bad = True
                        c.Problems.Add($"{name} {sideName} zu spät ({Num(v, 1)} ms)")
                    End If
                End If
            Next
            Dim difference = Math.Abs(right - left)
            If Not Double.IsNaN(difference) AndAlso Math.Round(difference, 1) > Math.Round(sideLimit + 0.001, 1) Then
                bad = True
                c.Problems.Add($"{name}: Seitenunterschied {Num(difference, 1)} ms")
            End If
            c.Row.Value = $"{show(right)} / {show(left)}{If(Double.IsNaN(right) AndAlso Double.IsNaN(left), "", " ms")}"
            If bad Then c.Row.State = ValueState.Abnormal
            Return c
        End Function

        Private Function Checks(s As SepSettings, r As SepResult) As List(Of Check)
            Dim list As New List(Of Check)
            Dim sound = TechnicalProblems(s, r).Count = 0
            Dim latency = Function(side As Integer, site As SepSite) Math.Round(r.Latency(s, side, site), 1)
            For Each site In s.Sites
                ' N18 über LWK5 fehlt auch bei vielen Gesunden
                Dim counts = sound AndAlso Not (s.Limb = SepLimb.Leg AndAlso site = SepSite.Nerve)
                list.Add(Compare($"{PeakName(s.Limb, site)} {SiteName(s, site)}", latency(0, site), latency(1, site), Limit(s.Limb, site), SideLimit(s.Limb, site), counts))
            Next
            For Each i In Intervals(s)
                list.Add(Compare($"Abstand {PeakName(s.Limb, i.From)}–{PeakName(s.Limb, i.To)}", latency(0, i.To) - latency(0, i.From), latency(1, i.To) - latency(1, i.From), i.Limit, i.SideLimit, False))
            Next
            If s.Limb = SepLimb.Leg Then
                Dim ratios = Enumerable.Range(0, 2).Select(Function(side) Math.Round(latency(side, SepSite.Cortex) / (s.HeightCm / 100.0), 1)).ToArray()
                Dim c As New Check With {.Problems = New List(Of String), .Row = New MeasuredValue With {
                    .Name = "P40 je Meter Größe, re / li", .Limit = $"höchstens {Num(HeightRatioLimit, 0)} (Jörg)",
                    .Value = $"{If(Double.IsNaN(ratios(0)), "–", Num(ratios(0), 1))} / {If(Double.IsNaN(ratios(1)), "–", Num(ratios(1), 1))}"}}
                If ratios.Any(Function(v) v > HeightRatioLimit) Then
                    c.Row.State = ValueState.Abnormal
                    c.Problems.Add("P40 auch für die Körpergröße zu spät")
                End If
                list.Add(c)
            End If
            For Each site In s.Sites.Where(Function(x) x = SepSite.Cortex OrElse (x = SepSite.Nerve AndAlso s.Limb = SepLimb.Arm))
                list.Add(AmplitudeCheck(s, r, site))
            Next
            Return list
        End Function

        Private Function AmplitudeCheck(s As SepSettings, r As SepResult, site As SepSite) As Check
            Dim a = r.Amplitude(0, site), b = r.Amplitude(1, site)
            Dim show = Function(v As Double) If(Double.IsNaN(v), "–", Num(v, 1))
            Dim c As New Check With {.Problems = New List(Of String), .Row = New MeasuredValue With {
                .Name = $"Amplitude {PeakName(s.Limb, site)}, re / li", .Value = $"{show(a)} / {show(b)} µV", .Limit = $"Seite höchstens {Num(AmplitudeLimit, 0)} %"}}
            If Double.IsNaN(a) OrElse Double.IsNaN(b) Then Return c
            Dim difference = 100 * (1 - Math.Min(a, b) / Math.Max(a, b))
            c.Row.State = If(difference > AmplitudeLimit, ValueState.Abnormal, ValueState.Normal)
            If difference > AmplitudeLimit Then c.Problems.Add($"{PeakName(s.Limb, site)} {If(a < b, "rechts", "links")} um {Num(difference, 0)} % kleiner")
            Return c
        End Function

        Public Function Rows(s As SepSettings, r As SepResult) As List(Of MeasuredValue)
            Return Checks(s, r).Select(Function(c) c.Row).ToList()
        End Function

        ''' <summary>Alle Überschreitungen in Worten.</summary>
        Public Function Abnormalities(s As SepSettings, r As SepResult) As List(Of String)
            Return Checks(s, r).SelectMany(Function(c) c.Problems).ToList()
        End Function

        ''' <summary>Erlaubter Abstand der Latenz zwischen zwei Durchgängen in ms (DGKN).</summary>
        Public Function RunLimit(limb As SepLimb) As Double
            Return If(limb = SepLimb.Arm, 0.25, 0.5)
        End Function

        ''' <summary>Größter Unterschied der Latenz zwischen beiden Durchgängen in ms, über alle Kanäle und Seiten.</summary>
        Public Function RunDifference(s As SepSettings, r As SepResult) As Double
            Return r.Traces.SelectMany(Function(side) s.Sites.Select(Function(x) side(x))).Where(Function(t) t.Measurable).
                Select(Function(t) Math.Abs(t.RunPeaks(0) - t.RunPeaks(1))).DefaultIfEmpty(0).Max()
        End Function

        ''' <summary>Fehler bei Person, Reiz und Gerät, die man vor jeder Deutung beheben muss.</summary>
        Public Function TechnicalProblems(s As SepSettings, r As SepResult) As List(Of String)
            Dim list As New List(Of String)
            Dim arm = s.Limb = SepLimb.Arm
            If s.Strength = SepStrength.Weak Then list.Add($"Der **Reiz ist zu schwach**. {If(arm, "Der Daumen", "Die Zehen")} zuckt{If(arm, "", "en")} nicht. Richtig sind 4 mA über der motorischen Schwelle (DGKN).")
            If s.Strength = SepStrength.Strong Then list.Add(If(arm, "Der **Reiz ist zu stark**. Der N. ulnaris wird mitgereizt, auch die anderen Finger zucken. Das verfälscht den Vergleich.", "Der **Reiz ist zu stark**. Er tut weh, die Person verspannt sich."))
            If Not s.CathodeProximal Then list.Add("Der **Reizkopf ist verpolt**. Die Kathode (−) muss zum Körper zeigen. Alle Gipfel kommen etwa 0,8 ms zu spät (Milnik).")
            If s.Scalp <> SepScalp.Correct Then
                If arm Then
                    list.Add("Die Elektrode über der Hirnrinde sitzt auf der **Seite des Reizes**. Der Arm meldet sich in der gegenüberliegenden Hirnhälfte.")
                Else
                    list.Add($"Die Elektrode sitzt 2 cm neben der Mittellinie. Die P40 ist dort {If(s.Scalp = SepScalp.SameSide, "größer", "kleiner")}. Vergleichen darf man nur Kurven vom gleichen Ort, Standard ist CPz (Cz').")
                End If
            End If
            If s.SkinTemperature < 32 Then list.Add($"Die **Haut ist mit {s.SkinTemperature} °C zu kalt**. Alle Gipfel verspäten sich, die Abstände dazwischen kaum. Sie soll über 32 °C warm sein (DGKN), am besten 34 °C.")
            If Not s.Relaxed Then list.Add("Die **Muskeln sind angespannt**. Ihre Aktivität überlagert vor allem die Kanäle an Hals und Rücken. Bequem lagern, Kiefer lockern, Augen schließen lassen.")
            If s.Impedance > 5 Then list.Add($"Der **Übergangswiderstand** ist mit {s.Impedance} kΩ zu hoch (DGKN: unter 5 kΩ). Haut neu vorbereiten.")
            If SepSimulator.IsTooFast(s) Then list.Add("Die **Reize folgen zu schnell**. Die Antworten von Rückenmark und Hirnrinde werden kleiner (DGKN: 3 bis 5 je Sekunde).")
            If LocksToMains(s.Rate) Then list.Add($"Bei {Num(s.Rate, 0)} Reizen je Sekunde fällt jeder Reiz auf dieselbe Stelle der **Netzspannung**. Das Brummen mittelt sich nicht weg. Besser 4,7 je Sekunde.")
            If s.Filter = SepFilter.LowCutTooHigh Then list.Add("Der **Hochpass** steht auf 100 Hz (DGKN: Hirnrinde höchstens 5 Hz, Rücken und Hals unter 10 Hz). Er verkleinert und verformt die Antworten.")
            If s.Filter = SepFilter.HighCutTooLow Then list.Add("Der **Tiefpass** steht auf 100 Hz (DGKN: mindestens 1000 Hz). Er macht die Gipfel klein, breit und spät.")
            If s.Averages < 250 Then list.Add($"{If(s.Averages = 1, "Ein einzelner Reiz ist", $"{s.Averages} Mittelungen sind")} **zu wenig** (DGKN: 250 bis 2000).")
            If list.Count = 0 Then
                Dim difference = RunDifference(s, r)
                If Math.Round(difference, 2) > RunLimit(s.Limb) Then list.Add($"Die beiden Durchgänge liegen bis zu {Num(difference, 1)} ms auseinander, sie sind **nicht reproduziert** (DGKN: höchstens {Num(RunLimit(s.Limb), If(arm, 2, 1))} ms). Mehr mitteln oder wiederholen.")
            End If
            For side As Integer = 0 To 1
                For Each site In s.Sites
                    Dim hand = s.Markers(side)(site), trace = r.Traces(side)(site)
                    If Not hand.HasValue OrElse Not trace.Measurable Then Continue For
                    Dim off = hand.Value - trace.Peak
                    If Math.Abs(off) >= If(arm, 0.6, 1.2) Then list.Add($"Reiz {If(side = 0, "rechts", "links")}: Der **Marker** {PeakName(s.Limb, site)} sitzt {Num(Math.Abs(off), 1)} ms zu {If(off > 0, "spät", "früh")}.")
                Next
            Next
            Return list
        End Function

        ''' <summary>Laufende Erklärung unter der Lektion und im Simulator.</summary>
        Public Function Describe(s As SepSettings, r As SepResult) As List(Of InfoBlock)
            Dim blocks As New List(Of InfoBlock) From {InfoBlock.Heading("Das sehen Sie gerade")}
            Dim problems = TechnicalProblems(s, r)
            If problems.Count > 0 Then
                blocks.AddRange(problems.Select(Function(p) InfoBlock.Warning(p)))
                blocks.Add(InfoBlock.Para("Zuerst die Untersuchung in Ordnung bringen, dann die Werte deuten."))
                Return blocks
            End If
            Dim bad = Abnormalities(s, r)
            If bad.Count = 0 Then
                blocks.Add(InfoBlock.Good("Die Untersuchung stimmt, die Durchgänge decken sich, alle Werte liegen innerhalb der Grenzwerte."))
            Else
                blocks.Add(InfoBlock.Para("Auffällig: " & String.Join("; ", bad) & "."))
            End If
            Dim meaning = Interpretation(s)
            If meaning <> "" Then blocks.Add(InfoBlock.Tip(meaning & NerveReport.ExampleNote))
            If s.Limb = SepLimb.Leg AndAlso s.HeightCm > 185 AndAlso s.Finding = SepFinding.Healthy Then
                blocks.Add(InfoBlock.Tip($"Die Person ist {s.HeightCm} cm groß, der Weg ist lang. Entscheidend sind hier die Abstände zwischen den Gipfeln und die P40 im Verhältnis zur Körpergröße."))
            End If
            Return blocks
        End Function

        ''' <summary>Was die gewählten Kanäle über den Ort der Störung sagen, und was nicht.</summary>
        Private Function Interpretation(s As SepSettings) As String
            If s.Finding = SepFinding.Healthy Then Return ""
            Dim arm = s.Limb = SepLimb.Arm
            Dim peak = PeakName(s.Limb, SepSite.Cortex)
            If s.Channels = 1 Then Return $"Die {peak} kommt zu spät. **Wo** die Leitung gestört ist, zeigt ein einzelner Kanal nicht: Nerv, Rückenmark und Gehirn kommen gleichermaßen infrage. Schalten Sie einen Kanal dazu."
            Select Case s.Finding
                Case SepFinding.Roots
                    If arm Then
                        If s.Channels = 2 Then Return "Schon über HWK7 ist die Antwort spät und klein. Die Störung liegt also **vor oder im unteren Halsmark**. Ob im Arm, im Armgeflecht oder in den Wurzeln, klärt erst der Erb-Punkt."
                        Return "Die Antwort am Erb-Punkt ist rechts viel kleiner, dahinter ist alles klein und verspätet. Das passt zu einer Schädigung des **Armgeflechts**. Vorher prüfen, ob die Erb-Elektroden auf beiden Seiten gleich sitzen."
                    End If
                    Return $"Schon über LWK1 ist die Antwort klein und spät, der Weg zum Gehirn dauert normal lang. Die Störung liegt **vor dem Rückenmark**. {If(s.Channels = 4, "Über LWK5 fehlt sie rechts. Das passt zur **Cauda equina**. Allein beweist das Fehlen der N18 aber nichts, sie fehlt auch bei vielen Gesunden.", "Nerv, Beingeflecht und Cauda equina kommen infrage.")}"
                Case SepFinding.LowerCord, SepFinding.UpperCord
                    If Not arm Then
                        If s.Channels = 2 Then Return "Die N22 ist normal, der Weg von LWK1 zur Hirnrinde dauert zu lang. Die Störung liegt **oberhalb von LWK1**: im Rückenmark oder im Gehirn. Ein Kanal über HWK2 trennt beides."
                        Return "Bis LWK1 ist alles normal, schon die N30 über HWK2 ist klein und spät. Die Störung liegt im **Rückenmark** zwischen LWK1 und HWK2, zum Beispiel bei einer Enge im Halskanal."
                    End If
                    If s.Finding = SepFinding.LowerCord Then
                        Dim far = If(s.FrontNeckReference, "", " Der kleine Rest nach etwa 14 ms stammt aus dem Hirnstamm und gelangt über Fz in die Kurve. Mit der Referenz am vorderen Hals verschwindet er.")
                        If s.Channels = 2 Then Return "Die N13a fehlt rechts. Die Störung liegt **im unteren Halsmark oder davor**. Der Erb-Punkt zeigt, ob die Erregung überhaupt dort ankommt." & far
                        Return "Am Erb-Punkt ist alles normal, die N13a über HWK7 fehlt. Die Störung liegt im **unteren Halsmark** oder in mehreren Nervenwurzeln." & far
                    End If
                    If s.Channels < 4 Then Return "Über HWK7 ist alles normal, danach dauert der Weg zu lang. Die Störung liegt **oberhalb des unteren Halsmarks**. Ob im oberen Halsmark oder im Gehirn, klärt HWK2."
                    Return "Die N13a über HWK7 ist normal, die N13b über HWK2 ist klein und spät. Die Störung liegt im **oberen Halsmark**."
                Case SepFinding.Brain
                    If arm Then
                        If s.Channels < 4 Then Return "Bis HWK7 ist alles normal, nur die N20 kommt rechts zu spät. Die Störung liegt **oberhalb des unteren Halsmarks**. Ob im oberen Halsmark oder im Gehirn, klärt HWK2."
                        Return "Bis HWK2 ist alles normal, nur die N20 kommt zu spät. Die Störung liegt **im Kopf**: Hirnstamm, Thalamus oder Bahn zur Hirnrinde. Das gibt es zum Beispiel bei Multipler Sklerose."
                    End If
                    If s.Channels = 2 Then Return "Die N22 ist normal, der Weg von LWK1 zur Hirnrinde dauert zu lang. Die Störung liegt **oberhalb von LWK1**: im Rückenmark oder im Gehirn. Ein Kanal über HWK2 trennt beides."
                    Return "Bis HWK2 ist alles normal, nur die P40 kommt zu spät. Die Störung liegt **im Kopf**. Das gibt es zum Beispiel bei Multipler Sklerose."
                Case Else
                    If arm AndAlso s.Channels = 2 Then Return "Alles kommt auf beiden Seiten zu spät, der Abstand N13a–N20 ist aber normal. Gehirn und Halsmark leiten also gut, die Bremse sitzt **vor dem Rückenmark**."
                    Return "Alles kommt auf beiden Seiten zu spät und ist klein, die Abstände zwischen den Gipfeln sind normal. Das passt zu einer **Polyneuropathie**: Die Nerven in Arm und Bein leiten schlecht, Rückenmark und Gehirn gut. Als Nächstes folgt die Neurographie."
            End Select
        End Function

    End Module

End Namespace
