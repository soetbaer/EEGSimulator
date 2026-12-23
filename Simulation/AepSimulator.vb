Option Strict On

Namespace Simulation

    Public Enum AepPolarity
        ''' <summary>Druck und Sog getrennt gemittelt und danach addiert (DGKN).</summary>
        Added
        ''' <summary>Druck und Sog im Wechsel.</summary>
        Alternating
        ''' <summary>Nur Sog, die Membran bewegt sich vom Trommelfell weg.</summary>
        Suction
        ''' <summary>Nur Druck, die Membran bewegt sich zum Trommelfell hin.</summary>
        Pressure
    End Enum

    Public Enum AepView
        BothEars
        ''' <summary>Gewähltes Ohr: Sog, Druck und Summe untereinander.</summary>
        Polarities
        ''' <summary>Gewähltes Ohr: Ableitung auf der Reizseite und auf der Gegenseite.</summary>
        BothMastoids
    End Enum

    ''' <summary>Normale Formen der Wellen, die leicht für einen Befund gehalten werden.</summary>
    Public Enum AepVariant
        Usual
        ''' <summary>IV und V zu einem Gipfel verschmolzen.</summary>
        Fused
        SmallFour
        SmallFive
        DoubleThree
    End Enum

    Public Enum AepFinding
        Healthy
        ''' <summary>Schallleitungsstörung rechts, z. B. im Mittelohr.</summary>
        Conductive
        ''' <summary>Innenohrschwerhörigkeit für hohe Töne rechts.</summary>
        HighTone
        ''' <summary>Rechtes Ohr taub.</summary>
        Deaf
        ''' <summary>Hörnerv rechts verlangsamt, z. B. Akustikusneurinom.</summary>
        Nerve
        ''' <summary>Hirnstamm: Reiz rechts zwischen III und V verlangsamt, z. B. Multiple Sklerose.</summary>
        Brainstem
        ''' <summary>Brücke beidseits: IV und V fehlen.</summary>
        Pons
        ''' <summary>Nur noch Welle I auf beiden Seiten.</summary>
        OnlyFirst
    End Enum

    Public NotInheritable Class AepSettings
        ''' <summary>Gewähltes Ohr: 0 rechts, 1 links.</summary>
        Public Property Side As Integer
        Public Property View As AepView = AepView.BothEars
        ''' <summary>Reizstärke, wie sie das Gerät anzeigt.</summary>
        Public Property Intensity As Integer = 70
        ''' <summary>Das Gerät zeigt dB SPL statt dB HL.</summary>
        Public Property ShowsSpl As Boolean
        ''' <summary>So viele dB liegt das Rauschen auf dem Gegenohr unter dem Klick; 0 = kein Rauschen.</summary>
        Public Property MaskingBelow As Integer = 30
        Public Property Polarity As AepPolarity = AepPolarity.Added
        ''' <summary>Klicks je Sekunde.</summary>
        Public Property Rate As Double = 14.7
        Public Property Averages As Integer = 2000
        Public Property LowCut As Integer = 100
        Public Property HighCut As Integer = 3000
        Public Property WindowMs As Integer = 10
        ''' <summary>µV je Skalenteil.</summary>
        Public Property Gain As Double = 0.2
        ''' <summary>Übergangswiderstand in kΩ.</summary>
        Public Property Impedance As Integer = 3
        Public Property Relaxed As Boolean = True
        ''' <summary>Rechter Gehörgang frei, sonst von Ohrenschmalz verschlossen.</summary>
        Public Property CanalClear As Boolean = True
        ''' <summary>Rote Hörmuschel rechts, blaue links.</summary>
        Public Property HeadphonesCorrect As Boolean = True
        ''' <summary>Körperkerntemperatur in °C.</summary>
        Public Property Temperature As Integer = 37
        ''' <summary>Auch die Wellen II und IV beschriften.</summary>
        Public Property ShowAllWaves As Boolean
        Public Property Shape As AepVariant = AepVariant.Usual
        Public Property Finding As AepFinding = AepFinding.Healthy
        Public Property HideLesion As Boolean
        ''' <summary>Von Hand gesetzte Gipfel je Ohr: Wellen I, III, V.</summary>
        Public Property Markers As Double?()()

        Public Sub New()
            ClearMarkers()
        End Sub

        Public Sub ClearMarkers()
            Markers = {New Double?(2) {}, New Double?(2) {}}
        End Sub

        Public Function Clone() As AepSettings
            Dim c = DirectCast(MemberwiseClone(), AepSettings)
            c.Markers = Markers.Select(Function(m) DirectCast(m.Clone(), Double?())).ToArray()
            Return c
        End Function

        ''' <summary>Reizstärke in dB HL. 0 dB HL entsprechen etwa 24 dB SPL.</summary>
        Public ReadOnly Property HearingLevel As Integer
            Get
                Return If(ShowsSpl, Intensity - AepSimulator.SplOffset, Intensity)
            End Get
        End Property
    End Class

    ''' <summary>Eine Ableitung: zwei Durchgänge und ihr Mittel. Positive Werte = positiv am Scheitel.</summary>
    Public NotInheritable Class AepTrace
        Public Property Runs As Double()()
        Public Property Mean As Double()
        ''' <summary>Gipfel der Wellen I bis V in ms; NaN = nicht zu erkennen.</summary>
        Public Property Peaks As Double()
    End Class

    ''' <summary>Alles, was der Reiz eines Ohrs ergibt.</summary>
    Public NotInheritable Class AepEar
        ''' <summary>Auswertung: Mastoid der Reizseite mit der eingestellten Reizart.</summary>
        Public Property Main As AepTrace
        Public Property Suction As AepTrace
        Public Property Pressure As AepTrace
        ''' <summary>Mastoid der Gegenseite.</summary>
        Public Property Opposite As AepTrace
        ''' <summary>Hörschwelle in dB HL.</summary>
        Public Property Threshold As Integer
        ''' <summary>Reiz über der Hörschwelle in dB.</summary>
        Public Property Sensation As Integer
        ''' <summary>Höhe von Welle V im Verhältnis zu Welle I.</summary>
        Public Property Ratio As Double
        ''' <summary>Die Antwort stammt vom anderen Ohr, das den Klick über den Knochen mithört.</summary>
        Public Property Overheard As Boolean
    End Class

    Public NotInheritable Class AepResult
        ''' <summary>Reiz über die Hörmuschel für rechts und links.</summary>
        Public Property Ears As AepEar()

        ''' <summary>Gipfel in ms; <paramref name="wave"/> 0 = I, 1 = III, 2 = V.</summary>
        Public Function Peak(s As AepSettings, side As Integer, wave As Integer) As Double
            Dim auto = Ears(side).Main.Peaks(2 * wave)
            Return If(Double.IsNaN(auto), auto, If(s.Markers(side)(wave), auto))
        End Function
    End Class

    ''' <summary>
    ''' Rechnet frühe akustisch evozierte Potentiale aus. Latenzen und ihre Änderung mit der Lautstärke nach Maurer (in Milnik),
    ''' Wirkung von Sog, Druck und Gegenseite nach Milnik und FND-Skript. Amplituden, Rauschen, Hörschwellen
    ''' und Ausmaß der Befunde sind Modellannahmen.
    ''' </summary>
    Public Module AepSimulator

        Public Const StepMs As Double = 0.02
        Public Const SplOffset As Integer = 24
        ''' <summary>Um so viel leiser kommt der Klick über den Schädelknochen am anderen Ohr an.</summary>
        Private Const CrossLoss As Integer = 50
        Public ReadOnly WaveNames As String() = {"I", "II", "III", "IV", "V"}

        Private Structure Wave
            Public Ms As Double
            Public Size As Double
            Public Width As Double
        End Structure

        Public Function Compute(s As AepSettings) As AepResult
            Return New AepResult With {.Ears = {ComputeEar(s, 0), ComputeEar(s, 1)}}
        End Function

        ''' <summary>Hörschwelle eines Ohrs in dB HL.</summary>
        Public Function ThresholdOf(s As AepSettings, ear As Integer) As Integer
            Dim loss = 0
            If ear = 0 Then
                Select Case s.Finding
                    Case AepFinding.Conductive : loss = 35
                    Case AepFinding.HighTone : loss = 10
                    Case AepFinding.Deaf : loss = 115
                End Select
                If Not s.CanalClear Then loss += 35
            End If
            Return 5 + loss
        End Function

        ''' <summary>Verspätung in ms und Rest der Höhe je Welle durch den Befund.</summary>
        Private Function Lesion(s As AepSettings, ear As Integer) As (Delay As Double(), Size As Double())
            Dim none = ({0.0, 0, 0, 0, 0}, {1.0, 1, 1, 1, 1})
            Select Case s.Finding
                Case AepFinding.Pons : Return ({0, 0.05, 0.2, 0, 0}, {1, 1, 0.75, 0, 0})
                Case AepFinding.OnlyFirst : Return ({0.05, 0, 0, 0, 0}, {1, 0, 0, 0, 0})
            End Select
            If ear = 1 Then Return none
            Select Case s.Finding
                Case AepFinding.HighTone : Return ({0.55, 0.4, 0.35, 0.2, 0.15}, {0.6, 0.6, 0.85, 0.9, 0.95})
                Case AepFinding.Nerve : Return ({0, 0.35, 0.75, 0.9, 0.95}, {0.95, 0.35, 0.7, 0.5, 0.6})
                Case AepFinding.Brainstem : Return ({0, 0, 0.05, 0.55, 0.95}, {1, 1, 0.95, 0.4, 0.5})
                Case Else : Return none
            End Select
        End Function

        ''' <summary>Wellen eines Ohrs, abgeleitet am Mastoid derselben (<paramref name="ipsi"/>) oder der anderen Seite.</summary>
        Private Function WavesOf(s As AepSettings, ear As Integer, level As Double, ipsi As Boolean, pressure As Boolean) As Wave()
            Dim sensation = level - ThresholdOf(s, ear), damage = Lesion(s, ear)
            ' 0,1 ms je 10 dB bis 60 dB hinab (Maurer), darunter nimmt die Verspätung schneller zu
            Dim x = sensation + 5
            Dim late = (70 - x) * 0.01 + 0.0625 * Math.Pow(Math.Max(0, 60 - x) / 10, 2)
            Dim cold = 37 - s.Temperature
            Dim ms = {1.6, 2.73, 3.83, 5.03, 5.7}
            Dim size = {0.24, 0.12, 0.24, 0.2, 0.4}
            Dim width = {0.18, 0.2, 0.22, 0.17, 0.22}
            Dim least = {20, 35, 20, 35, 8}
            Dim waves(4) As Wave
            For i = 0 To 4
                Dim central = ms(i) - ms(0)
                waves(i).Ms = ms(i) + late + damage.Delay(i) + cold * (0.03 + 0.045 * central)
                waves(i).Size = size(i) * damage.Size(i) * Math.Max(0, 1 - Math.Exp(-(sensation - least(i)) / 14))
                waves(i).Width = width(i)
            Next
            If ear = 1 Then
                For i = 0 To 4
                    waves(i).Ms += 0.03
                Next
            End If

            Select Case s.Shape
                Case AepVariant.Fused
                    waves(3).Ms += 0.3 : waves(3).Size *= 0.9
                Case AepVariant.SmallFour : waves(3).Size *= 0.25
                Case AepVariant.SmallFive
                    waves(3).Size *= 1.7 : waves(4).Size *= 0.42
            End Select
            ' Sog trennt IV und V besser, Druck hebt I und V und verschmilzt IV und V
            If pressure Then
                waves(0).Ms += 0.04 : waves(0).Size *= 1.15
                waves(3).Ms += 0.05 : waves(3).Size *= 0.75
                waves(4).Size *= 1.12
            Else
                waves(0).Ms -= 0.04 : waves(0).Size *= 0.85
                waves(3).Ms -= 0.08
                waves(4).Ms += 0.03 : waves(4).Size *= 0.9
            End If
            If Not ipsi Then
                waves(0).Size = 0
                waves(1).Size *= 1.25 : waves(1).Ms += 0.1
                waves(2).Size *= 0.75 : waves(2).Ms -= 0.05
                waves(3).Ms -= 0.08
                waves(4).Ms += 0.1
            End If
            If s.Shape = AepVariant.DoubleThree Then
                Dim third = waves(2)
                waves(2).Ms -= 0.16 : waves(2).Width = 0.11 : waves(2).Size *= 0.95
                Return waves.Append(New Wave With {.Ms = third.Ms + 0.22, .Size = third.Size * 0.8, .Width = 0.11}).ToArray()
            End If
            Return waves
        End Function

        Private Function Sum(waves As Wave(), t As Double) As Double
            Dim v = 0.0
            For Each w In waves
                v += w.Size * Bell(t, w.Ms, w.Width)
            Next
            ' nach Welle V fällt die Kurve unter die Nulllinie
            Return v - 0.45 * waves(4).Size * Bell(t, waves(4).Ms + 0.95, 0.42)
        End Function

        Private Function Filtered(s As AepSettings, source As Func(Of Double, Double)) As Double()
            Return EvokedMath.Filtered(source, s.WindowMs, StepMs, s.LowCut, s.HighCut)
        End Function

        Private Function MakeNoise(s As AepSettings, seed As Integer) As Func(Of Double, Double)
            Dim root = Math.Sqrt(s.Averages), resist = 1 + Math.Max(0, s.Impedance - 5) / 6.0
            Dim fast = Noise(seed, 1.5 * resist / root, 1.7 * resist * If(s.Relaxed, 1, 6) / root, 0)
            Dim hum = 0.15 * s.Impedance * resist * If(LocksToMains(s.Rate), 1, 0.5 / root), phase = seed * 1.7
            ' Im kurzen Zeitfenster stören vor allem schnelle Muskelpotentiale, daher ist die Zeit gestaucht
            Return Function(t) fast(t * 6) + hum * (Math.Sin(2 * Math.PI * 0.05 * t + phase) + 0.3 * Math.Sin(2 * Math.PI * 0.15 * t + phase))
        End Function

        Private Function Average(a As Double(), b As Double()) As Double()
            Return a.Select(Function(v, i) (v + b(i)) / 2).ToArray()
        End Function

        Private Function ComputeEar(s As AepSettings, side As Integer) As AepEar
            Dim reached = If(s.HeadphonesCorrect, side, 1 - side), other = 1 - reached
            Dim level = s.HearingLevel
            Dim result As New AepEar With {.Threshold = ThresholdOf(s, reached)}
            result.Sensation = level - result.Threshold

            ' Ohne Rauschen hört das andere Ohr den Klick über den Knochen mit
            Dim crossed = If(s.MaskingBelow = 0, level - CrossLoss, -100)
            Dim source = Function(ipsiMastoid As Boolean, pressure As Boolean) As Func(Of Double, Double)
                             Dim own = WavesOf(s, reached, level, ipsiMastoid = (reached = side), pressure)
                             Dim over = WavesOf(s, other, crossed, ipsiMastoid = (other = side), pressure)
                             Dim sign = If(pressure, -1, 1)
                             Dim loud = 0.35 * Math.Pow(10, (level - 70) / 40.0)
                             Return Function(t)
                                        If t < 0 Then Return 0
                                        Dim v = Sum(own, t) + Sum(over, t) + sign * loud * Bell(t, 0.25, 0.13)
                                        ' Muskel hinter dem Ohr: großer Ausschlag nach gut 10 ms
                                        If Not s.Relaxed Then v += 1.4 * Bell(t, 13, 1)
                                        Return v
                                    End Function
                         End Function

            Dim record = Function(mode As AepPolarity, ipsiMastoid As Boolean) As AepTrace
                             Dim offset = 40 * side + 10 * CInt(mode) + If(ipsiMastoid, 0, 5)
                             Dim suck = Filtered(s, source(ipsiMastoid, False)), push = Filtered(s, source(ipsiMastoid, True))
                             Dim clean = If(mode = AepPolarity.Suction, suck, If(mode = AepPolarity.Pressure, push, Average(suck, push)))
                             Dim runs = Enumerable.Range(0, 2).Select(
                                 Function(r)
                                     Dim background = Filtered(s, MakeNoise(s, 300 + offset + r))
                                     Return clean.Select(Function(v, i) v + background(i)).ToArray()
                                 End Function).ToArray()
                             Return Measure(s, runs, clean, WavesOf(s, reached, level, ipsiMastoid = (reached = side), mode = AepPolarity.Pressure),
                                            WavesOf(s, other, crossed, ipsiMastoid = (other = side), mode = AepPolarity.Pressure))
                         End Function

            result.Suction = record(AepPolarity.Suction, True)
            result.Pressure = record(AepPolarity.Pressure, True)
            Select Case s.Polarity
                Case AepPolarity.Suction : result.Main = result.Suction
                Case AepPolarity.Pressure : result.Main = result.Pressure
                Case AepPolarity.Alternating : result.Main = record(AepPolarity.Alternating, True)
                Case Else
                    Dim runs = {Average(result.Suction.Runs(0), result.Pressure.Runs(0)), Average(result.Suction.Runs(1), result.Pressure.Runs(1))}
                    Dim clean = Average(Filtered(s, source(True, False)), Filtered(s, source(True, True)))
                    result.Main = Measure(s, runs, clean, WavesOf(s, reached, level, reached = side, False), WavesOf(s, other, crossed, other = side, False))
            End Select
            result.Opposite = record(If(s.Polarity = AepPolarity.Added, AepPolarity.Alternating, s.Polarity), False)

            Dim first = result.Main.Peaks(0), fifth = result.Main.Peaks(4)
            result.Ratio = If(Double.IsNaN(first) OrElse Double.IsNaN(fifth), Double.NaN,
                              HeightAfter(result.Main.Mean, fifth, 1.4) / HeightAfter(result.Main.Mean, first, 0.7))
            result.Overheard = Not Double.IsNaN(fifth) AndAlso result.Sensation < 10
            Return result
        End Function

        ''' <summary>Vom Gipfel bis zum tiefsten Punkt danach.</summary>
        Private Function HeightAfter(samples As Double(), peak As Double, afterMs As Double) As Double
            Dim low = FindPeak(samples, StepMs, peak, peak + afterMs, -1)
            Return Math.Max(0.001, ValueAt(samples, StepMs, peak) - ValueAt(samples, StepMs, low))
        End Function

        ''' <summary>Sucht jede Welle dort, wo sie zu erwarten ist, und nur, wenn sie sich vom Rauschen abhebt.</summary>
        Private Function Measure(s As AepSettings, runs As Double()(), clean As Double(), own As Wave(), over As Wave()) As AepTrace
            Dim mean = Average(runs(0), runs(1))
            Dim skip = CInt(1 / StepMs)
            Dim rest = Math.Sqrt(mean.Skip(skip).Zip(clean.Skip(skip), Function(a, b) (a - b) ^ 2).Average())
            rest = Math.Max(rest, Math.Sqrt(runs(0).Skip(skip).Zip(runs(1).Skip(skip), Function(a, b) (a - b) ^ 2).Average()) / 2)
            Dim peaks(4) As Double
            For i = 0 To 4
                Dim w = If(own(i).Size >= over(i).Size, own(i), over(i))
                peaks(i) = Double.NaN
                If w.Size < Math.Max(0.04, 3 * rest) OrElse w.Ms > s.WindowMs - 0.3 Then Continue For
                Dim expected = FindPeak(clean, StepMs, w.Ms - 0.25, w.Ms + 0.35, 1)
                ' Verschmolzene Wellen haben keinen eigenen Gipfel
                If ValueAt(clean, StepMs, expected) <= ValueAt(clean, StepMs, expected - 0.12) OrElse ValueAt(clean, StepMs, expected) <= ValueAt(clean, StepMs, expected + 0.12) Then Continue For
                peaks(i) = Math.Round(FindPeak(mean, StepMs, expected - 0.12, expected + 0.12, 1), 2)
            Next
            If Not Double.IsNaN(peaks(3)) AndAlso Not Double.IsNaN(peaks(4)) AndAlso peaks(4) - peaks(3) < 0.2 Then peaks(3) = Double.NaN
            Return New AepTrace With {.Runs = runs, .Mean = mean, .Peaks = peaks}
        End Function

    End Module

End Namespace
