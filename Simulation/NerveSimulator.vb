Option Strict On

Namespace Simulation

    Public Enum NerveFinding
        Healthy
        ''' <summary>Typische Engstelle des gewählten Nervs (<see cref="Nerve.LesionName"/>).</summary>
        Entrapment
        AxonLoss
        Demyelination
    End Enum

    ''' <summary>Alles, was man in der Neurographie einstellen kann.</summary>
    Public NotInheritable Class NerveSettings
        Public Const MaxSites As Integer = 3

        Public Property NerveId As NerveId = NerveId.Median
        Public Property Sensory As Boolean
        ''' <summary>Gewählter Reizort (ab 0). Reizstärke und Marker beziehen sich auf ihn.</summary>
        Public Property ActiveSite As Integer
        ''' <summary>Reizstärke je Reizort in mA.</summary>
        Public Property Currents As Double() = {30, 35, 35}
        Public Property PulseMs As Double = 0.2
        ''' <summary>Kathode und Anode vertauscht: Die Kathode liegt dann vom Ableitort weg.</summary>
        Public Property Swapped As Boolean
        Public Property GroundBetween As Boolean = True
        ''' <summary>Hauttemperatur in °C.</summary>
        Public Property Temperature As Double = NerveCatalog.NormalTemperature
        Public Property Averages As Integer = 20
        Public Property Finding As NerveFinding = NerveFinding.Healthy
        ''' <summary>Verstärkung: mV bzw. µV je Skalenteil.</summary>
        Public Property MotorGain As Double = 5
        Public Property SensoryGain As Double = 10
        ''' <summary>Von Hand gesetzte Latenzmarker in ms; Nothing = automatisch.</summary>
        Public Property Markers As Double?() = {Nothing, Nothing, Nothing}
        ''' <summary>
        ''' Mit dem Maßband gemessene Strecken in mm; Nothing = genau gemessen.
        ''' Motorisch: Abstände der Reizorte. Sensibel: an Stelle 0 der Abstand Reiz bis Ableitung.
        ''' </summary>
        Public Property MeasuredMm As Double?() = {Nothing, Nothing}

        Public ReadOnly Property Nerve As Nerve
            Get
                Return NerveCatalog.ById(NerveId)
            End Get
        End Property

        Public ReadOnly Property Study As NerveStudy
            Get
                Return Nerve.Study(Sensory)
            End Get
        End Property

        ''' <summary>Wahre Strecke zum Index von <see cref="MeasuredMm"/>.</summary>
        Public Function TrueMm(index As Integer) As Double
            Return If(Study.Sensory, Study.DistalMm, Study.SegmentMm(index))
        End Function

        Public Function DistanceMm(index As Integer) As Double
            Return If(MeasuredMm(index), TrueMm(index))
        End Function

        ''' <summary>Alle Reizorte so stark reizen, dass sicher alle Fasern antworten.</summary>
        Public Sub SetSupramaximal()
            For i = 0 To Study.HalfCurrent.Length - 1
                Currents(i) = NerveSimulator.SupramaximalCurrent(Me, i)
            Next
        End Sub

        Public Sub ClearMeasurement()
            Array.Clear(Markers, 0, Markers.Length)
            Array.Clear(MeasuredMm, 0, MeasuredMm.Length)
        End Sub

        Public Function Clone() As NerveSettings
            Dim c = CType(MemberwiseClone(), NerveSettings)
            c.Currents = CType(Currents.Clone(), Double())
            c.Markers = CType(Markers.Clone(), Double?())
            c.MeasuredMm = CType(MeasuredMm.Clone(), Double?())
            Return c
        End Function
    End Class

    ''' <summary>Antwort auf den Reiz an einem Reizort.</summary>
    Public NotInheritable Class NerveTrace
        ''' <summary>Gezeigte Kurve mit Rauschen und Reizartefakt, negativ = nach oben, in mV bzw. µV.</summary>
        Public Property Samples As Double()
        ''' <summary>Wahrer Beginn der Antwort in ms.</summary>
        Public Property Onset As Double
        ''' <summary>Amplitude von Spitze zu Spitze ohne Rauschen.</summary>
        Public Property Amplitude As Double
        ''' <summary>Anteil der erregten Fasern (0 bis 1).</summary>
        Public Property Recruited As Double
        ''' <summary>Hebt sich die Antwort so weit vom Rauschen ab, dass man sie messen kann?</summary>
        Public Property Measurable As Boolean
        ''' <summary>So stark, dass der Strom sich ausbreitet und Nachbarnerven mitreizt.</summary>
        Public Property TooStrong As Boolean
    End Class

    Public NotInheritable Class NerveResult
        Public Property Traces As NerveTrace()
        Public Property WindowMs As Double

        ''' <summary>Latenz am Marker: von Hand gesetzt oder am wahren Beginn.</summary>
        Public Function Latency(s As NerveSettings, site As Integer) As Double
            Return If(s.Markers(site), Traces(site).Onset)
        End Function

        Public ReadOnly Property AllMeasurable As Boolean
            Get
                Return Traces.All(Function(t) t.Measurable)
            End Get
        End Property

        ''' <summary>Leitgeschwindigkeit in m/s: motorisch je Abschnitt, sensibel vom Reiz bis zur Ableitung. NaN, wenn nicht messbar.</summary>
        Public Function Velocity(s As NerveSettings, segment As Integer) As Double
            Dim ms As Double
            If s.Study.Sensory Then
                If Not Traces(0).Measurable Then Return Double.NaN
                ms = Latency(s, 0)
            Else
                If Not Traces(segment).Measurable OrElse Not Traces(segment + 1).Measurable Then Return Double.NaN
                ms = Latency(s, segment + 1) - Latency(s, segment)
            End If
            If ms <= 0.05 Then Return Double.NaN
            Return s.DistanceMm(segment) / ms
        End Function
    End Class

    ''' <summary>
    ''' Rechnet die Reizantworten eines Nervs aus. Der Nerv besteht aus Fasergruppen mit eigener Reizschwelle
    ''' und eigener Geschwindigkeit. Jede erregte Gruppe trägt eine kleine Welle bei, die Kurve ist ihre Summe.
    ''' So entstehen submaximale Antworten, breitere Kurven nach langer Strecke und Leitungsblöcke von selbst.
    ''' Alle Stärken und Streuungen sind Modellannahmen, nur Mittelwerte und Grenzwerte stammen aus den Quellen.
    ''' </summary>
    Public Module NerveSimulator

        Public Const SampleCount As Integer = 1200
        Private Const GroupCount As Integer = 40
        ''' <summary>Abstand zwischen Kathode und Anode am Reizblock in mm.</summary>
        Public Const ElectrodeGapMm As Double = 25
        Public Const MaxCurrent As Double = 100

        ''' <summary>Rauschen eines einzelnen Durchgangs: motorisch in mV, sensibel in µV.</summary>
        Private Const MotorNoise As Double = 0.02
        Private Const SensoryNoise As Double = 3

        ' Reizschwelle jeder Fasergruppe, −1 bis 1. Fest gemischt; die schnellsten Fasern antworten nicht zuerst.
        Private ReadOnly Thresholds As Double() = CreateThresholds()

        Private Function CreateThresholds() As Double()
            Dim order = Enumerable.Range(0, GroupCount).OrderBy(Function(i) (i * 17) Mod GroupCount + If(i < 6, GroupCount, 0)).ToList()
            Return Enumerable.Range(0, GroupCount).Select(Function(i) -1 + 2.0 * order.IndexOf(i) / (GroupCount - 1)).ToArray()
        End Function

        ''' <summary>Kürzere Reize brauchen mehr Strom, längere weniger (bezogen auf 0,2 ms).</summary>
        Private Function PulseFactor(pulseMs As Double) As Double
            Return (1 + 0.2 / pulseMs) / 2
        End Function

        Private Function HalfCurrent(s As NerveSettings, site As Integer) As Double
            Return s.Study.HalfCurrent(site) * PulseFactor(s.PulseMs)
        End Function

        ''' <summary>Reizstärke, ab der alle Fasern antworten.</summary>
        Public Function MaximalCurrent(s As NerveSettings, site As Integer) As Double
            Return HalfCurrent(s, site) * 1.4
        End Function

        ''' <summary>20 % über der maximalen Antwort (Leitwert der Quellen: 10 bis 30 %, meist 20 %).</summary>
        Public Function SupramaximalCurrent(s As NerveSettings, site As Integer) As Double
            Return Math.Min(MaxCurrent, Math.Ceiling(MaximalCurrent(s, site) * 1.2))
        End Function

        Private Function Weight(s As NerveSettings, site As Integer, group As Integer) As Double
            Dim half = HalfCurrent(s, site)
            If s.Currents(site) <= 0 Then Return 0
            Return 1 / (1 + Math.Exp(-(s.Currents(site) - half * (1 + 0.22 * Thresholds(group))) / (0.035 * half)))
        End Function

        ''' <summary>Anteil der Fasern, der den obersten Abschnitt nicht mehr durchläuft (Leitungsblock).</summary>
        Private Function BlockShare(s As NerveSettings) As Double
            If s.Finding <> NerveFinding.Entrapment OrElse s.Nerve.Lesion <> LesionSite.UpperSegment Then Return 0
            Return If(s.NerveId = NerveId.Ulnar, 0.4, 0.65)
        End Function

        Public Function Compute(s As NerveSettings) As NerveResult
            Dim study = s.Study
            Dim sites = study.HalfCurrent.Length
            Dim window = WindowFor(s)
            Dim traces(sites - 1) As NerveTrace
            Dim noise = If(study.Sensory, SensoryNoise / Math.Sqrt(Math.Max(1, s.Averages)), MotorNoise)
            Dim reference = PeakToPeak(Wave(New NerveSettings With {.NerveId = s.NerveId, .Sensory = s.Sensory,
                                                                    .Currents = {MaxCurrent, MaxCurrent, MaxCurrent}}, 0, 0.02, 30, ignoreSpread:=True))
            For k = 0 To sites - 1
                Dim site = k
                Dim unit = study.Amplitude / reference
                Dim clean = Wave(s, site, window / SampleCount, window)
                Dim t As New NerveTrace With {
                    .Onset = OnsetOf(s, site),
                    .Amplitude = PeakToPeak(Wave(s, site, 0.02, window)) * unit,
                    .Recruited = Enumerable.Range(0, GroupCount).Average(Function(j) Weight(s, site, j)),
                    .TooStrong = s.Currents(site) > HalfCurrent(s, site) * 2.6}
                t.Measurable = t.Amplitude >= 5 * noise
                Dim rnd As New Random(1000 * CInt(s.NerveId) + 10 * site + If(study.Sensory, 1, 0))
                Dim samples(SampleCount - 1) As Double
                Dim smooth = 0.0
                For i = 0 To SampleCount - 1
                    ' leicht geglättetes Rauschen mit Streuung 1
                    Dim g = Math.Sqrt(-2 * Math.Log(1 - rnd.NextDouble())) * Math.Cos(2 * Math.PI * rnd.NextDouble())
                    smooth = 0.6 * smooth + 0.8 * g
                    samples(i) = clean(i) * unit + noise * smooth + Artifact(s, site, i * window / SampleCount)
                Next
                t.Samples = samples
                traces(site) = t
            Next
            Return New NerveResult With {.Traces = traces, .WindowMs = window}
        End Function

        ''' <summary>Zeitfenster, in das auch die späteste Antwort ganz hineinpasst.</summary>
        Private Function WindowFor(s As NerveSettings) As Double
            Dim last = Enumerable.Range(0, s.Study.HalfCurrent.Length).Max(Function(i) OnsetOf(s, i))
            If s.Study.Sensory Then Return If(last + 4 <= 10, 10, 20)
            Return {20.0, 30.0, 50.0}.First(Function(w) w >= last + 9 OrElse w = 50)
        End Function

        Private Function Speed(s As NerveSettings, segment As Integer) As Double
            Dim study = s.Study
            Dim v = study.Velocity - 2.0 * (NerveCatalog.NormalTemperature - s.Temperature)
            Select Case s.Finding
                Case NerveFinding.AxonLoss : v -= 3
                Case NerveFinding.Demyelination : v *= 0.5
                Case NerveFinding.Entrapment
                    If study.Sensory Then
                        If s.Nerve.Lesion = LesionSite.Distal Then v -= 18
                    ElseIf s.Nerve.Lesion = LesionSite.UpperSegment AndAlso segment = study.SegmentMm.Length - 1 Then
                        v -= 26
                    End If
            End Select
            Return Math.Max(8, v)
        End Function

        ''' <summary>Ankunft der Erregung einer Fasergruppe (0 = schnellste) am Ableitort.</summary>
        Private Function Arrival(s As NerveSettings, site As Integer, group As Integer) As Double
            Dim study = s.Study
            Dim cold = NerveCatalog.NormalTemperature - s.Temperature
            Dim slow = Math.Pow(group / (GroupCount - 1.0), 1.6)
            Dim spread = If(s.Finding = NerveFinding.Demyelination, 0.28, If(study.Sensory, 0.2, 0.1))
            Dim t As Double
            If study.Sensory Then
                t = study.DistalMm / (Speed(s, 0) * (1 - spread * slow))
            Else
                t = study.Latency + 0.2 * cold + If(s.Finding = NerveFinding.Demyelination, 0.7 * study.Latency + 2.5 * slow, 0.7 * slow)
                If s.Finding = NerveFinding.Entrapment AndAlso s.Nerve.Lesion = LesionSite.Distal Then t += 2.4 + 0.8 * slow
                For seg = 0 To site - 1
                    t += study.SegmentMm(seg) / (Speed(s, seg) * (1 - spread * slow))
                Next
            End If
            ' vertauschte Pole: Die Kathode liegt um den Elektrodenabstand weiter weg
            If s.Swapped Then t += ElectrodeGapMm / Speed(s, Math.Max(0, site - 1))
            ' zu starker Strom erregt den Nerv schon ein Stück näher am Ableitort
            Dim over = s.Currents(site) / HalfCurrent(s, site) - 2.6
            If over > 0 Then t -= Math.Min(0.4, 0.25 * over)
            Return t
        End Function

        Private Function OnsetOf(s As NerveSettings, site As Integer) As Double
            For Each limit In {0.5, 0.1}
                Dim best = Double.MaxValue
                For j = 0 To GroupCount - 1
                    If Weight(s, site, j) >= limit AndAlso Not IsBlocked(s, site, j) Then best = Math.Min(best, Arrival(s, site, j))
                Next
                If best < Double.MaxValue Then Return best
            Next
            Return Arrival(s, site, 0)
        End Function

        Private Function IsBlocked(s As NerveSettings, site As Integer, group As Integer) As Boolean
            If s.Study.Sensory OrElse site < s.Study.SegmentMm.Length Then Return False
            ' die schnellste Gruppe bleibt immer übrig, sonst ließe sich der Abschnitt nicht messen
            Return group > 0 AndAlso (group * 13 Mod GroupCount) / CDbl(GroupCount) < BlockShare(s)
        End Function

        ''' <summary>Anteil der Fasern, der überhaupt noch da ist.</summary>
        Private Function Fibres(s As NerveSettings) As Double
            Select Case s.Finding
                Case NerveFinding.AxonLoss : Return 0.15
                Case NerveFinding.Entrapment
                    If s.Study.Sensory Then
                        ' ein reiner Block weiter oben lässt die sensible Antwort am gesunden unteren Stück unverändert
                        If s.Nerve.Lesion = LesionSite.Distal OrElse s.NerveId = NerveId.Ulnar Then Return 0.5
                        Return 1
                    End If
                    Return If(s.Nerve.Lesion = LesionSite.Distal, 0.7, 0.85)
            End Select
            Return 1
        End Function

        ''' <summary>Summe aller Fasergruppen ohne Rauschen, in willkürlicher Einheit, negative Spannung positiv gezählt.</summary>
        Private Function Wave(s As NerveSettings, site As Integer, stepMs As Double, lengthMs As Double, Optional ignoreSpread As Boolean = False) As Double()
            Dim n = CInt(Math.Round(lengthMs / stepMs))
            Dim result(n - 1) As Double
            Dim cold = NerveCatalog.NormalTemperature - s.Temperature
            Dim width = If(s.Study.Sensory, 1.0, 5.0) * (1 + 0.04 * cold)
            Dim share = Fibres(s) * (1 + 0.01 * cold) / GroupCount
            For j = 0 To GroupCount - 1
                Dim w = Weight(s, site, j)
                If w < 0.001 OrElse IsBlocked(s, site, j) Then Continue For
                Dim start = Arrival(s, site, j)
                ' die Bezugsgröße (100 mA) soll nicht vom Einfluss zu starker Reize abhängen; Form und Höhe bleiben gleich
                If ignoreSpread Then start += 0.4
                For i = Math.Max(0, CInt(Math.Ceiling(start / stepMs))) To Math.Min(n - 1, CInt(Math.Floor((start + 1.9 * width) / stepMs)))
                    Dim x = (i * stepMs - start) / width
                    result(i) += w * share * If(x < 1, Math.Sin(Math.PI * x), -0.4 * Math.Sin(Math.PI * (x - 1) / 0.9))
                Next
            Next
            Return result
        End Function

        Private Function PeakToPeak(values As Double()) As Double
            Return values.Max() - values.Min()
        End Function

        ''' <summary>Reizartefakt: Der Strom selbst erreicht die Ableitelektrode. Ohne Erde dazwischen ist es größer und klingt langsam ab.</summary>
        Private Function Artifact(s As NerveSettings, site As Integer, ms As Double) As Double
            Dim charge = s.Currents(site) * s.PulseMs / 6
            Dim size = If(s.Study.Sensory, 30.0, 3.0) * charge / (1 + site)
            Dim decay = 0.12
            If Not s.GroundBetween Then
                size *= If(s.Study.Sensory, 5, 2)
                decay = 1.1
            End If
            Return size * Math.Exp(-ms / decay)
        End Function

    End Module

End Namespace
