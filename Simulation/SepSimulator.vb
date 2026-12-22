Option Strict On

Namespace Simulation

    Public Enum SepLimb
        Arm
        Leg
    End Enum

    ''' <summary>Ableitorte von der Hirnrinde bis zum Nerv. Beim Bein stehen sie für Cz', HWK2, LWK1 und LWK5.</summary>
    Public Enum SepSite
        ''' <summary>Hirnrinde: CP3/CP4 oder Cz'.</summary>
        Cortex
        ''' <summary>Übergang zum Hirnstamm: HWK2.</summary>
        Neck
        ''' <summary>Rückenmark: HWK7 oder LWK1.</summary>
        Cord
        ''' <summary>Nerven vor dem Rückenmark: Erb-Punkt oder LWK5.</summary>
        Nerve
    End Enum

    Public Enum SepStrength
        Weak
        Correct
        Strong
    End Enum

    ''' <summary>Lage der Elektrode über der Hirnrinde.</summary>
    Public Enum SepScalp
        Correct
        ''' <summary>Arm: über der falschen Kopfseite. Bein: 2 cm zur Seite des Reizes.</summary>
        SameSide
        ''' <summary>Bein: 2 cm zur Gegenseite.</summary>
        OtherSide
    End Enum

    Public Enum SepFilter
        Standard
        LowCutTooHigh
        HighCutTooLow
    End Enum

    ''' <summary>Wo die Leitung gestört ist.</summary>
    Public Enum SepFinding
        Healthy
        ''' <summary>Armgeflecht oder Nervenwurzeln der Cauda equina.</summary>
        Roots
        ''' <summary>Rückenmark: beim Arm unteres Halsmark, beim Bein zwischen LWK1 und HWK2.</summary>
        LowerCord
        ''' <summary>Oberes Halsmark, nur Arm.</summary>
        UpperCord
        ''' <summary>Hirnstamm, Thalamus oder Hirnrinde.</summary>
        Brain
        ''' <summary>Polyneuropathie, beide Seiten.</summary>
        Neuropathy
    End Enum

    Public NotInheritable Class SepSettings
        Public Property Limb As SepLimb
        ''' <summary>Gereizte Seite, deren Kurven zu sehen sind: 0 rechts, 1 links.</summary>
        Public Property Side As Integer
        ''' <summary>Zahl der Ableitkanäle, 1 bis 4.</summary>
        Public Property Channels As Integer = 4
        Public Property Strength As SepStrength = SepStrength.Correct
        ''' <summary>Kathode (−) zeigt zum Körper.</summary>
        Public Property CathodeProximal As Boolean = True
        Public Property Scalp As SepScalp = SepScalp.Correct
        ''' <summary>HWK7 gegen den vorderen Hals statt gegen Fz.</summary>
        Public Property FrontNeckReference As Boolean
        Public Property Relaxed As Boolean = True
        Public Property SkinTemperature As Integer = 34
        Public Property HeightCm As Integer = 175
        Public Property Impedance As Integer = 3
        Public Property Rate As Double = 4.7
        Public Property Averages As Integer
        Public Property Filter As SepFilter = SepFilter.Standard
        Public Property WindowMs As Integer
        ''' <summary>µV je Skalenteil.</summary>
        Public Property Gain As Double = 2
        Public Property Finding As SepFinding = SepFinding.Healthy
        ''' <summary>Übungsfall: Der Ort der Störung ist im Bild nicht markiert.</summary>
        Public Property HideLesion As Boolean
        ''' <summary>Von Hand gesetzte Gipfel je Seite und Ableitort.</summary>
        Public Property Markers As Double?()()

        Public Sub New(limb As SepLimb)
            Me.Limb = limb
            Averages = If(limb = SepLimb.Arm, 500, 1000)
            WindowMs = If(limb = SepLimb.Arm, 50, 100)
            ClearMarkers()
        End Sub

        ''' <summary>Abgeleitete Orte von oben nach unten. Je mehr Kanäle, desto genauer lässt sich der Ort eingrenzen.</summary>
        Public ReadOnly Property Sites As SepSite()
            Get
                Select Case Channels
                    Case 1 : Return {SepSite.Cortex}
                    Case 2 : Return {SepSite.Cortex, SepSite.Cord}
                    Case 3 : Return If(Limb = SepLimb.Arm, {SepSite.Cortex, SepSite.Cord, SepSite.Nerve}, {SepSite.Cortex, SepSite.Neck, SepSite.Cord})
                    Case Else : Return {SepSite.Cortex, SepSite.Neck, SepSite.Cord, SepSite.Nerve}
                End Select
            End Get
        End Property

        Public Sub ClearMarkers()
            Markers = {New Double?(3) {}, New Double?(3) {}}
        End Sub

        Public Function Clone() As SepSettings
            Dim c = DirectCast(MemberwiseClone(), SepSettings)
            c.Markers = Markers.Select(Function(m) DirectCast(m.Clone(), Double?())).ToArray()
            Return c
        End Function
    End Class

    ''' <summary>Antwort an einem Ableitort nach Reiz auf einer Seite.</summary>
    Public NotInheritable Class SepTrace
        Public Property Runs As Double()()
        Public Property Mean As Double()
        Public Property Measurable As Boolean
        ''' <summary>Automatisch gefundener Gipfel in ms.</summary>
        Public Property Peak As Double
        ''' <summary>Gipfel in jedem Durchgang für sich.</summary>
        Public Property RunPeaks As Double()
        ''' <summary>Höhe vom Gipfel zum folgenden Gegenausschlag in µV.</summary>
        Public Property Amplitude As Double
    End Class

    Public NotInheritable Class SepResult
        ''' <summary>Je Seite die vier Ableitorte (Index = <see cref="SepSite"/>).</summary>
        Public Property Traces As SepTrace()()

        ''' <summary>Latenz in ms; NaN, wenn keine Antwort zu erkennen ist.</summary>
        Public Function Latency(s As SepSettings, side As Integer, site As SepSite) As Double
            Dim t = Traces(side)(site)
            If Not t.Measurable Then Return Double.NaN
            Return If(s.Markers(side)(site), t.Peak)
        End Function

        Public Function Amplitude(side As Integer, site As SepSite) As Double
            Return If(Traces(side)(site).Measurable, Traces(side)(site).Amplitude, Double.NaN)
        End Function
    End Class

    ''' <summary>
    ''' Rechnet SEP nach Reiz am Handgelenk (N. medianus) oder Innenknöchel (N. tibialis) an bis zu vier Orten aus.
    ''' Latenzen einer gesunden Person nach Buchner und Riffel, Abhängigkeit von der Körpergröße nach den Tabellen im FND-Skript.
    ''' Ausmaß der Verzögerung bei Befunden, Kälte und Fehlern: vereinfachte Modellannahmen.
    ''' </summary>
    Public Module SepSimulator

        Public Const StepMs As Double = 0.1

        ' Reihenfolge wie SepSite: Hirnrinde, HWK2, Rückenmark, Nerv; Werte bei 175 cm
        Private ReadOnly ArmLatency As Double() = {19.4, 13.7, 13.5, 10.1}
        Private ReadOnly ArmPerCm As Double() = {0.077, 0.068, 0.07, 0.055}
        Private ReadOnly LegLatency As Double() = {38.8, 29.6, 22.2, 18.4}
        Private ReadOnly LegPerCm As Double() = {0.22, 0.2, 0.185, 0.17}

        Public Function Compute(s As SepSettings) As SepResult
            Return New SepResult With {.Traces = {ComputeSide(s, 0), ComputeSide(s, 1)}}
        End Function

        Private Function ComputeSide(s As SepSettings, side As Integer) As SepTrace()
            Return Enumerable.Range(0, 4).Select(Function(i) ComputeTrace(s, side, CType(i, SepSite))).ToArray()
        End Function

        ''' <summary>Verzögerung in ms und Rest der Amplitude an einem Ableitort durch den Befund.</summary>
        Private Function Lesion(s As SepSettings, side As Integer, site As SepSite) As (Delay As Double, Size As Double)
            Dim right = side = 0
            Dim values As (Double, Double)()
            If s.Limb = SepLimb.Arm Then
                Select Case s.Finding
                    Case SepFinding.Neuropathy : values = {(3.8, 0.7), (3.6, 0.5), (3.6, 0.5), (3.0, 0.4)}
                    Case SepFinding.Roots : values = {(2.0, 0.7), (1.5, 0.55), (1.4, 0.5), (0.4, 0.3)}
                    Case SepFinding.LowerCord : values = {(1.8, 0.7), (1.0, 0.5), (0, 0), (0, 1)}
                    Case SepFinding.UpperCord : values = {(2.6, 0.7), (1.8, 0.4), (0, 1), (0, 1)}
                    Case SepFinding.Brain : values = {(4.2, 0.7), (0, 1), (0, 1), (0, 1)}
                    Case Else : Return (0, 1)
                End Select
                If s.Finding <> SepFinding.Neuropathy AndAlso Not right Then Return (0, 1)
            Else
                Select Case s.Finding
                    Case SepFinding.Neuropathy : values = {(6.2, 0.65), (5.6, 0.6), (5.0, 0.45), (0, 0)}
                    Case SepFinding.Roots : values = {(2.8, 0.7), (2.3, 0.65), (1.9, 0.45), (0, 0)}
                    Case SepFinding.LowerCord, SepFinding.UpperCord
                        values = If(right, {(8.0, 0.6), (5.2, 0.55), (0.0, 1.0), (0.0, 1.0)}, {(6.4, 0.7), (4.4, 0.6), (0.0, 1.0), (0.0, 1.0)})
                    Case SepFinding.Brain : values = {(6.6, 0.7), (0, 1), (0, 1), (0, 1)}
                    Case Else : Return (0, 1)
                End Select
                If (s.Finding = SepFinding.Roots OrElse s.Finding = SepFinding.Brain) AndAlso Not right Then Return (0, 1)
            End If
            Return values(site)
        End Function

        ''' <summary>Wann der Gipfel an einem Ort kommt.</summary>
        Private Function PeakTime(s As SepSettings, side As Integer, site As SepSite) As Double
            Dim arm = s.Limb = SepLimb.Arm
            Dim t = If(arm, ArmLatency, LegLatency)(site) + If(arm, ArmPerCm, LegPerCm)(site) * (s.HeightCm - 175)
            t += {0.0, 0.1}(side)
            ' Kälte bremst nur den Nerv im Arm oder Bein, darum verschieben sich alle Gipfel gleich weit
            t += Math.Max(0, 34 - s.SkinTemperature) * If(arm, 0.18, 0.38)
            ' vertauschter Reizkopf: Der Reiz beginnt weiter vom Körper entfernt (Milnik)
            If Not s.CathodeProximal Then t += 0.8
            Return t + Lesion(s, side, site).Delay
        End Function

        Private Function Size(s As SepSettings, side As Integer, site As SepSite) As Double
            Dim a = Lesion(s, side, site).Size
            If s.Strength = SepStrength.Weak Then a *= 0.25
            If IsTooFast(s) AndAlso site <> SepSite.Nerve Then a *= 0.55
            If site = SepSite.Cortex Then
                If s.Limb = SepLimb.Arm Then
                    If s.Scalp <> SepScalp.Correct Then a *= 0.06
                Else
                    If s.Scalp = SepScalp.SameSide Then a *= 1.3
                    If s.Scalp = SepScalp.OtherSide Then a *= 0.55
                End If
            End If
            Return a
        End Function

        Public Function IsTooFast(s As SepSettings) As Boolean
            Return s.Rate > 5
        End Function

        ''' <summary>Antwort in µV, positiv = positiv an der aktiven Elektrode.</summary>
        Private Function Response(s As SepSettings, side As Integer, site As SepSite, t As Double) As Double
            Dim p = PeakTime(s, side, site), a = Size(s, side, site)
            If s.Limb = SepLimb.Arm Then
                Dim neck = PeakTime(s, side, SepSite.Neck)
                Dim farField = 0.6 * If(s.Strength = SepStrength.Weak, 0.25, 1) * Math.Min(1, Lesion(s, side, SepSite.Neck).Size)
                Select Case site
                    Case SepSite.Cortex
                        Return farField * Bell(t, neck + 0.6, 0.8) + a * (-1.9 * Bell(t, p, 1.35) + 2.3 * Bell(t, p + 5, 2.1) - 1.3 * Bell(t, p + 13, 3.6) + 0.8 * Bell(t, p + 24, 5))
                    Case SepSite.Neck
                        Return a * (-0.6 * Bell(t, p - 2.2, 0.8) - 2.0 * Bell(t, p, 0.95) + 0.9 * Bell(t, p + 3.6, 1.8))
                    Case SepSite.Cord
                        ' gegen Fz kommt das Fernfeld aus dem Hirnstamm hinzu, gegen den vorderen Hals nicht
                        Dim local = If(s.FrontNeckReference, 1.35, 1.0)
                        Dim v = a * local * (-0.55 * Bell(t, p - 2.1, 0.8) - 1.5 * Bell(t, p, 1.0) + 0.7 * Bell(t, p + 3.8, 2))
                        Return If(s.FrontNeckReference, v, v - 0.75 * farField * Bell(t, neck + 0.6, 0.9))
                    Case Else
                        Return a * (1.1 * Bell(t, p - 1.6, 0.6) - 3.1 * Bell(t, p, 0.7) + 0.9 * Bell(t, p + 1.7, 0.8))
                End Select
            End If
            Select Case site
                Case SepSite.Cortex
                    Return a * (-0.35 * Bell(t, p - 6, 2) + 1.7 * Bell(t, p, 2.3) - 1.6 * Bell(t, p + 10.5, 3.2) + 1.5 * Bell(t, p + 21, 4.2) - 0.9 * Bell(t, p + 36, 6))
                Case SepSite.Neck
                    Return a * (0.25 * Bell(t, p - 3, 1.2) - 0.95 * Bell(t, p, 1.4) + 0.4 * Bell(t, p + 5, 2.4))
                Case SepSite.Cord
                    Return a * (0.4 * Bell(t, p - 2.8, 1) - 1.3 * Bell(t, p, 1.25) + 0.6 * Bell(t, p + 4, 2))
                Case Else
                    Return a * (0.45 * Bell(t, p - 2.4, 0.9) - 0.95 * Bell(t, p, 1.1) + 0.35 * Bell(t, p + 3, 1.4))
            End Select
        End Function

        ''' <summary>Hauptausschlag: beim Bein ist die Antwort der Hirnrinde positiv (P40), sonst negativ.</summary>
        Public Function MainSign(limb As SepLimb, site As SepSite) As Integer
            Return If(limb = SepLimb.Leg AndAlso site = SepSite.Cortex, 1, -1)
        End Function

        Private Function Record(s As SepSettings, site As SepSite, source As Func(Of Double, Double)) As Double()
            Dim low = If(site = SepSite.Cortex, 5.0, 10.0), high = 2000.0
            If s.Filter = SepFilter.LowCutTooHigh Then low = 100
            If s.Filter = SepFilter.HighCutTooLow Then high = 100
            Return Filtered(source, s.WindowMs, StepMs, low, high)
        End Function

        Private Function MakeRun(s As SepSettings, side As Integer, site As SepSite, run As Integer) As Double()
            Dim root = Math.Sqrt(s.Averages), resist = 1 + Math.Max(0, s.Impedance - 5) / 6.0
            Dim eeg = {5.5, 3.0, 2.5, 2.5}(site) * resist / root
            Dim muscle = {0.8, 1.7, 1.7, 1.6}(site) * resist * If(s.Relaxed, 1, 9) / root
            Dim hum = 0.4 * s.Impedance * resist * If(LocksToMains(s.Rate), 1, 0.5 / root)
            Dim background = Noise(211 + 100 * CInt(s.Limb) + 20 * side + 4 * CInt(site) + run, eeg, muscle, hum)
            Dim artefact = If(s.Strength = SepStrength.Strong, 9, 6)
            Return Record(s, site, Function(t) Response(s, side, site, t) + background(t) + If(t < 0, 0, artefact * Math.Exp(-t / 0.5)))
        End Function

        Private Function ComputeTrace(s As SepSettings, side As Integer, site As SepSite) As SepTrace
            Dim sign = MainSign(s.Limb, site), arm = s.Limb = SepLimb.Arm
            Dim runs = {MakeRun(s, side, site, 0), MakeRun(s, side, site, 1)}
            Dim mean = runs(0).Select(Function(v, i) (v + runs(1)(i)) / 2).ToArray()
            Dim result As New SepTrace With {.Runs = runs, .Mean = mean}

            Dim clean = Record(s, site, Function(t) Response(s, side, site, t))
            Dim expected = PeakTime(s, side, site)
            Dim around = If(arm, 1.8, 3.5), after = If(arm, If(site = SepSite.Cortex, 8, 5), If(site = SepSite.Cortex, 14, 7))
            Dim peak = FindPeak(clean, StepMs, expected - around, expected + around, sign)
            Dim height = HeightAt(clean, peak, after, sign)
            Dim difference = Math.Sqrt(Enumerable.Range(0, mean.Length).Skip(CInt(5 / StepMs)).Average(Function(i) (mean(i) - clean(i)) ^ 2))
            ' Widersprechen sich die Durchgänge, hilft auch ein zufällig glattes Mittel nicht
            difference = Math.Max(difference, Math.Sqrt(runs(0).Skip(CInt(5 / StepMs)).Zip(runs(1).Skip(CInt(5 / StepMs)), Function(a, b) (a - b) ^ 2).Average()) / 2)
            result.Measurable = height >= 0.4 AndAlso height >= 3.2 * difference
            If Not result.Measurable Then Return result
            Dim search = If(arm, 1.0, 2.2)
            result.Peak = FindPeak(mean, StepMs, peak - search, peak + search, sign)
            result.RunPeaks = runs.Select(Function(r) FindPeak(r, StepMs, peak - search, peak + search, sign)).ToArray()
            result.Amplitude = HeightAt(mean, result.Peak, after, sign)
            Return result
        End Function

        ''' <summary>Vom Gipfel bis zum stärksten Gegenausschlag danach.</summary>
        Private Function HeightAt(samples As Double(), peak As Double, afterMs As Double, sign As Integer) As Double
            Dim opposite = FindPeak(samples, StepMs, peak, peak + afterMs, -sign)
            Return Math.Max(0, sign * (ValueAt(samples, StepMs, peak) - ValueAt(samples, StepMs, opposite)))
        End Function

    End Module

End Namespace
