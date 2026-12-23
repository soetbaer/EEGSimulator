Option Strict On

Namespace Simulation

    Public Enum VepFinding
        Healthy
        ''' <summary>Doppelgipfel der P100 als Normvariante, Ursache ist die Referenz Fz.</summary>
        WShape
        ''' <summary>Geschädigte Markscheide des rechten Sehnervs (nach Sehnervenentzündung).</summary>
        Demyelination
        ''' <summary>Keine Antwort vom rechten Auge (akute Sehnervenentzündung).</summary>
        Loss
        ''' <summary>Weniger Fasern im rechten Sehnerv.</summary>
        AxonLoss
    End Enum

    Public Enum VepRoom
        Dimmed
        Bright
        Dark
    End Enum

    Public Enum VepGaze
        Center
        Wandering
        ''' <summary>Der Fixpunkt liegt zu tief, die Person schaut auf den unteren Rand.</summary>
        Low
        Away
    End Enum

    Public Enum VepPupil
        Normal
        Narrow
        Wide
    End Enum

    ''' <summary>Alles, was man beim VEP einstellen kann. Augen: 0 = rechts, 1 = links.</summary>
    Public NotInheritable Class VepSettings

        ''' <summary>Auge, dessen Zeile gewählt ist und das im Bild gerade gereizt wird.</summary>
        Public Property Eye As Integer

        ' ---------- Raum und Monitor ----------
        Public Property Room As VepRoom = VepRoom.Dimmed
        Public Property DistanceCm As Integer = 100
        ''' <summary>Kantenlänge eines Karos in mm.</summary>
        Public Property CheckMm As Double = 15
        Public Property Contrast As Integer = 100
        ''' <summary>Ist die Verzögerung des Flachbildschirms im Gerät ausgeglichen?</summary>
        Public Property LagCorrected As Boolean = True

        ' ---------- Person ----------
        ''' <summary>Das andere Auge ist abgedeckt.</summary>
        Public Property Patched As Boolean = True
        ''' <summary>Sehfehler durch Brille oder klare Kontaktlinsen ausgeglichen.</summary>
        Public Property Glasses As Boolean = True
        Public Property Gaze As VepGaze = VepGaze.Center
        Public Property Pupil As VepPupil = VepPupil.Normal
        Public Property Relaxed As Boolean = True

        ' ---------- Elektroden und Gerät ----------
        ''' <summary>Referenz an den verbundenen Ohren statt an Fz.</summary>
        Public Property EarReference As Boolean
        Public Property Impedance As Integer = 3
        Public Property Averages As Integer = 100
        ''' <summary>Musterwechsel je Sekunde.</summary>
        Public Property Rate As Double = 1.7
        Public Property LowCut As Double = 0.5
        Public Property HighCut As Double = 100
        Public Property WindowMs As Integer = 250
        ''' <summary>Verstärkung in µV je Skalenteil.</summary>
        Public Property Gain As Double = 5

        Public Property Finding As VepFinding = VepFinding.Healthy
        ''' <summary>Von Hand gesetzte Marker (N75, P100 je Auge) in ms; Nothing = automatisch.</summary>
        Public Property Markers As Double?()() = {New Double?(1) {}, New Double?(1) {}}
        ''' <summary>Eigene Normwerte; Nothing = Beispielwerte aus dem Lehrbuch.</summary>
        Public Property Norm As VepNorm

        ''' <summary>Sehwinkel eines Karos in Bogenminuten.</summary>
        Public ReadOnly Property CheckMinutes As Double
            Get
                Return Math.Atan(CheckMm / (10.0 * DistanceCm)) * 180 / Math.PI * 60
            End Get
        End Property

        ''' <summary>Gewünschter Sehwinkel: kleine Karos 15, sonst 50 Bogenminuten.</summary>
        Public ReadOnly Property TargetMinutes As Double
            Get
                Return If(CheckMm < 8, 15, 50)
            End Get
        End Property

        ''' <summary>Abstand in cm, bei dem die Karos unter dem gewünschten Sehwinkel erscheinen.</summary>
        Public ReadOnly Property IdealDistanceCm As Double
            Get
                Return CheckMm / 10 / Math.Tan(TargetMinutes / 60 * Math.PI / 180)
            End Get
        End Property

        ''' <summary>Bedingungen des Labors, unter denen Normwerte gelten.</summary>
        Public ReadOnly Property LabKey As String
            Get
                Return FormattableString.Invariant($"{Room}|{DistanceCm}|{CheckMm}|{Contrast}|{LagCorrected}|{Rate}|{LowCut}|{HighCut}|{EarReference}")
            End Get
        End Property

        Public Sub ClearMarkers()
            Markers = {New Double?(1) {}, New Double?(1) {}}
        End Sub

        Public Function Clone() As VepSettings
            Dim c = DirectCast(MemberwiseClone(), VepSettings)
            c.Markers = Markers.Select(Function(m) DirectCast(m.Clone(), Double?())).ToArray()
            Return c
        End Function
    End Class

    ''' <summary>Normwerte des eigenen Labors aus einer Gruppe gesunder Personen.</summary>
    Public NotInheritable Class VepNorm
        ''' <summary>Grenze = Mittelwert + 2,5 Standardabweichungen (Milnik; die DGKN nennt 2 bis 2,5).</summary>
        Public Const Deviations As Double = 2.5

        Public Property Persons As Integer
        Public Property Mean As Double
        Public Property Sd As Double
        Public Property SideMean As Double
        Public Property SideSd As Double
        Public Property LabKey As String = ""

        Public ReadOnly Property Limit As Double
            Get
                Return Mean + Deviations * Sd
            End Get
        End Property

        Public ReadOnly Property SideLimit As Double
            Get
                Return SideMean + Deviations * SideSd
            End Get
        End Property
    End Class

    ''' <summary>Messung eines Auges. Spannungen in µV, positive Werte = positiv an Oz.</summary>
    Public NotInheritable Class VepEye
        ''' <summary>Zwei gemittelte Durchgänge.</summary>
        Public Property Runs As Double()()
        Public Property Mean As Double()
        Public Property Measurable As Boolean
        ''' <summary>Automatisch gefundene Gipfel in ms.</summary>
        Public Property N75 As Double
        Public Property P100 As Double
        ''' <summary>P100 in jedem Durchgang für sich.</summary>
        Public Property RunP100 As Double()
        Public Property RunAmplitude As Double()
    End Class

    Public NotInheritable Class VepResult
        Public Property Eyes As VepEye()
        Public Property WindowMs As Double

        Public ReadOnly Property AllMeasurable As Boolean
            Get
                Return Eyes.All(Function(e) e.Measurable)
            End Get
        End Property

        ''' <summary>Marker 0 = N75, 1 = P100; NaN, wenn keine Antwort zu erkennen ist.</summary>
        Public Function Latency(s As VepSettings, eye As Integer, marker As Integer) As Double
            Dim e = Eyes(eye)
            If Not e.Measurable Then Return Double.NaN
            Return If(s.Markers(eye)(marker), If(marker = 0, e.N75, e.P100))
        End Function

        ''' <summary>Höhe von N75 bis P100 in µV, an den Markern abgelesen.</summary>
        Public Function Amplitude(s As VepSettings, eye As Integer) As Double
            If Not Eyes(eye).Measurable Then Return Double.NaN
            Return VepSimulator.PeakToPeak(Eyes(eye).Mean, Latency(s, eye, 0), Latency(s, eye, 1))
        End Function
    End Class

    ''' <summary>
    ''' Rechnet VEP nach Schachbrett-Musterumkehr aus. Die Antwort besteht aus N75, P100 und N145 und liegt im
    ''' EEG-Rauschen, das mit der Wurzel aus der Zahl der Mittelungen kleiner wird.
    ''' </summary>
    Public Module VepSimulator

        Public Const StepMs As Double = 0.5
        ''' <summary>Vorlauf, damit die Filter eingeschwungen sind.</summary>
        Private Const LeadMs As Double = 400
        ''' <summary>P100 der simulierten Person vor dem Filter, rechtes und linkes Auge.</summary>
        Private ReadOnly BaseP100 As Double() = {100.0, 101.2}
        Private Const EegRms As Double = 6.5
        ''' <summary>So viel später erscheint das Bild auf einem Flachbildschirm.</summary>
        Public Const ScreenLagMs As Double = 9

        ''' <summary>Schwankung der P100 zwischen gesunden Personen (Lowitzsch) und zwischen den Augen.</summary>
        Private Const PersonSd As Double = 4.8

        Public Function Compute(s As VepSettings) As VepResult
            Return New VepResult With {.WindowMs = s.WindowMs, .Eyes = {ComputeEye(s, 0), ComputeEye(s, 1)}}
        End Function

        ''' <summary>Verschiebung der P100 durch Untersuchungsbedingungen in ms.</summary>
        Private Function Shift(s As VepSettings) As Double
            Dim t = 4.7 * Math.Log(50 / Math.Max(8, Math.Min(120, s.CheckMinutes)), 2)
            ' Belegt ist nur die Richtung (DGKN, Milnik), das Ausmaß ist ein Beispielwert
            t += 4.5 * Math.Log(1 / VisibleContrast(s), 2)
            If Not s.LagCorrected Then t += ScreenLagMs
            If Not s.Glasses Then t += Blur(s).Delay
            If s.Pupil = VepPupil.Narrow Then t += 10
            If s.Pupil = VepPupil.Wide Then t -= 8
            If s.Gaze = VepGaze.Wandering Then t += 12
            Return t
        End Function

        ''' <summary>
        ''' Fehlende Brille bei 4 Dioptrien Unschärfe (Kordek et al. 2022): Karos von 60 Bogenminuten 115 → 126 ms und
        ''' 11,5 → 6,9 µV, Karos von 15 Bogenminuten 120 → 175 ms und 11,1 → 1,5 µV.
        ''' </summary>
        Private Function Blur(s As VepSettings) As (Delay As Double, Size As Double)
            Return If(s.TargetMinutes < 30, (55.0, 0.14), (11.0, 0.6))
        End Function

        ''' <summary>Kontrast, der beim Auge ankommt. Licht im Raum hellt die dunklen Karos auf.</summary>
        Private Function VisibleContrast(s As VepSettings) As Double
            Return Math.Max(0.1, s.Contrast / 100.0 * If(s.Room = VepRoom.Bright, 0.5, 1))
        End Function

        Private Function Size(s As VepSettings) As Double
            Dim a = Math.Sqrt(VisibleContrast(s))
            If Not s.Glasses Then a *= Blur(s).Size
            If s.Pupil = VepPupil.Narrow Then a *= 0.8
            Select Case s.Gaze
                Case VepGaze.Wandering : a *= 0.5
                Case VepGaze.Away : a = 0
                Case VepGaze.Low : a *= -0.8
            End Select
            ' schnelle Reize lassen der Sehrinde keine Zeit zur Erholung
            If IsSteadyState(s) Then a *= 0.6
            Return a
        End Function

        ''' <summary>Folgen die Reize so schnell, dass die Antworten ineinanderlaufen?</summary>
        Public Function IsSteadyState(s As VepSettings) As Boolean
            Return s.Rate > 3.5
        End Function

        Private Function Bell(t As Double, centre As Double, width As Double) As Double
            Dim x = (t - centre) / width
            Return Math.Exp(-0.5 * x * x)
        End Function

        ''' <summary>Antwort eines Auges auf einen Musterwechsel in µV, positiv = positiv an Oz.</summary>
        Private Function Response(s As VepSettings, eye As Integer, t As Double, jitter As Double) As Double
            Dim latency = BaseP100(eye) + Shift(s) + jitter
            Dim amp = Size(s), wide = 1.0
            If eye = 0 Then
                Select Case s.Finding
                    Case VepFinding.Demyelination
                        latency += 34
                        amp *= 0.8
                        wide = 1.2
                    Case VepFinding.Loss : Return 0
                    Case VepFinding.AxonLoss : amp *= 0.33
                End Select
            End If
            Dim v = -3.5 * Bell(t, latency - 27, 8 * wide) + 7.2 * Bell(t, latency, 10.5 * wide) - 4.6 * Bell(t, latency + 44, 17 * wide) + 1.8 * Bell(t, latency + 100, 26)
            If s.Finding = VepFinding.WShape AndAlso Not s.EarReference Then v -= 5 * Bell(t, latency - 0.3, 1.8)
            If s.EarReference Then v *= 0.8
            Return v * amp
        End Function

        ''' <summary>Was an Oz ankommt: ein Auge allein oder, ohne Augenklappe, beide zusammen.</summary>
        Private Function Signal(s As VepSettings, eye As Integer, t As Double, jitter As Double) As Double
            If s.Patched Then Return Response(s, eye, t, jitter)
            Return 0.62 * (Response(s, 0, t, jitter) + Response(s, 1, t, jitter))
        End Function

        Private Function ComputeEye(s As VepSettings, eye As Integer) As VepEye
            Dim clean = Filtered(s, Function(t) Repeated(s, eye, t, 0))
            Dim runs = {MakeRun(s, eye, 0), MakeRun(s, eye, 1)}
            Dim mean = runs(0).Select(Function(v, i) (v + runs(1)(i)) / 2).ToArray()
            Dim result As New VepEye With {.Runs = runs, .Mean = mean}

            Dim split = s.Finding = VepFinding.WShape AndAlso Not s.EarReference
            Dim centre = FindPeak(clean, 80, Math.Min(210, s.WindowMs - 20), 1, split)
            Dim valley = FindPeak(clean, Math.Max(35, centre - 50), centre - 8, -1, False)
            Dim height = PeakToPeak(clean, valley, centre)
            Dim noise = EegRms * ImpedanceNoise(s) / Math.Sqrt(2 * s.Averages) + If(s.Relaxed, 0, 14 / Math.Sqrt(2 * s.Averages))
            result.Measurable = Not IsSteadyState(s) AndAlso s.Gaze <> VepGaze.Low AndAlso height >= 1.5 AndAlso height >= 2.2 * noise
            If Not result.Measurable Then Return result
            result.P100 = FindPeak(mean, centre - 14, centre + 14, 1, split)
            result.N75 = FindPeak(mean, valley - 10, valley + 10, -1, False)
            result.RunP100 = runs.Select(Function(r) FindPeak(r, centre - 14, centre + 14, 1, split)).ToArray()
            result.RunAmplitude = runs.Select(Function(r, i) PeakToPeak(r, result.N75, result.RunP100(i))).ToArray()
            Return result
        End Function

        ''' <summary>Jeder Musterwechsel löst eine Antwort aus; bei schnellen Reizen überlagern sie sich.</summary>
        Private Function Repeated(s As VepSettings, eye As Integer, t As Double, jitter As Double) As Double
            Dim period = 1000 / s.Rate
            Dim sum = 0.0
            For k = -1 To CInt(Math.Ceiling(500 / period))
                sum += Signal(s, eye, t + k * period, jitter)
            Next
            Return sum
        End Function

        Private Function ImpedanceNoise(s As VepSettings) As Double
            Return 1 + Math.Max(0, s.Impedance - 5) / 6.0
        End Function

        Private Function MakeRun(s As VepSettings, eye As Integer, run As Integer) As Double()
            Dim rnd As New Random(71 + 10 * eye + run)
            Dim root = Math.Sqrt(s.Averages)
            ' unruhiger Blick und völlige Dunkelheit machen die Antworten wechselhaft
            Dim jitter = If(run = 0, -1, 1) * (If(s.Gaze = VepGaze.Wandering, 3.5, 0) + If(s.Room = VepRoom.Dark, 2.2, 0))
            Dim waves = Enumerable.Range(0, 9).Select(Function(i) (Hz:=NoiseHz(i) * (0.95 + 0.1 * rnd.NextDouble()), Phase:=2 * Math.PI * rnd.NextDouble(), Part:=If(i < 3, 0.45, If(i < 6, 0.65, 0.3)))).ToArray()
            Dim eeg = EegRms * ImpedanceNoise(s) / root * Math.Sqrt(2 / (3 * (0.45 * 0.45 + 0.65 * 0.65 + 0.3 * 0.3)))
            ' 50 Hz: mittelt sich weg, außer der Reiz fällt immer auf dieselbe Stelle der Netzspannung
            Dim hum = 0.35 * s.Impedance * (1 + Math.Max(0, s.Impedance - 5) / 3.0) * If(LocksToMains(s.Rate), 1, 0.6 / root)
            Dim phase = 2 * Math.PI * rnd.NextDouble()
            Dim muscle = If(s.Relaxed, 0.6, 45) / root
            Return Filtered(s, Function(t)
                                   Dim v = Repeated(s, eye, t, jitter)
                                   For Each w In waves
                                       v += eeg * w.Part * Math.Sin(2 * Math.PI * w.Hz * t / 1000 + w.Phase)
                                   Next
                                   v += hum * Math.Sin(2 * Math.PI * 50 * t / 1000 + phase)
                                   Return v + muscle * (rnd.NextDouble() + rnd.NextDouble() + rnd.NextDouble() - 1.5) * 2
                               End Function)
        End Function

        ''' <summary>Frequenzen des EEG-Rauschens: langsam, Alpha, Beta.</summary>
        Private Function NoiseHz(i As Integer) As Double
            Return {2.0, 3.6, 5.5, 8.7, 9.8, 10.9, 15.0, 19.0, 24.0}(i)
        End Function

        ''' <summary>Hoch- und Tiefpass erster Ordnung (6 dB je Oktave) wie im Gerät.</summary>
        Private Function Filtered(s As VepSettings, source As Func(Of Double, Double)) As Double()
            Dim lead = CInt(LeadMs / StepMs), count = CInt(s.WindowMs / StepMs)
            Dim samples(count - 1) As Double
            Dim high = Math.Exp(-2 * Math.PI * s.HighCut * StepMs / 1000), low = Math.Exp(-2 * Math.PI * s.LowCut * StepMs / 1000)
            Dim fast = 0.0, slow = 0.0
            For i = 0 To lead + count - 1
                Dim v = source((i - lead) * StepMs)
                fast = high * fast + (1 - high) * v
                slow = low * slow + (1 - low) * fast
                If i >= lead Then samples(i - lead) = fast - slow
            Next
            Return samples
        End Function

        ''' <summary>
        ''' Höchster (<paramref name="sign"/> = 1) oder tiefster (−1) Punkt zwischen zwei Zeiten, leicht geglättet.
        ''' Bei einer W-Form (<paramref name="split"/>) die Mitte zwischen beiden Gipfeln.
        ''' </summary>
        Private Function FindPeak(samples As Double(), fromMs As Double, toMs As Double, sign As Integer, split As Boolean) As Double
            Dim first = Math.Max(4, CInt(fromMs / StepMs)), last = Math.Min(samples.Length - 5, CInt(toMs / StepMs))
            Dim smooth = Function(i As Integer) sign * Enumerable.Range(i - 4, 9).Average(Function(k) samples(k))
            Dim best = first
            For i = first To last
                If smooth(i) > smooth(best) Then best = i
            Next
            If split Then
                ' zweiter Gipfel 6 bis 13 ms daneben
                Dim other = -1
                For i = Math.Max(first, best - 26) To Math.Min(last, best + 26)
                    If Math.Abs(i - best) >= 12 AndAlso smooth(i) > smooth(i - 1) AndAlso smooth(i) >= smooth(i + 1) AndAlso (other < 0 OrElse smooth(i) > smooth(other)) Then other = i
                Next
                If other >= 0 Then Return (best + other) / 2.0 * StepMs
            End If
            Return best * StepMs
        End Function

        ''' <summary>Unterschied zwischen dem tiefsten Punkt um N75 und dem höchsten um P100.</summary>
        Public Function PeakToPeak(samples As Double(), n75 As Double, p100 As Double) As Double
            Dim around = Function(ms As Double) samples.Skip(Math.Max(0, CInt((ms - 7) / StepMs))).Take(CInt(14 / StepMs) + 1).DefaultIfEmpty(0)
            Return Math.Max(0, around(p100).Max() - around(n75).Min())
        End Function

        ' ---------- Eigene Normwerte ----------

        ''' <summary>
        ''' Misst eine Gruppe gesunder Personen unter den eingestellten Bedingungen des Labors.
        ''' Abdeckung, Sehhilfe, Blick und Pupille sind dabei richtig.
        ''' </summary>
        Public Function CollectNorm(s As VepSettings, persons As Integer) As VepNorm
            Dim lab = s.Clone()
            lab.Finding = VepFinding.Healthy
            lab.Patched = True
            lab.Glasses = True
            lab.Gaze = VepGaze.Center
            lab.Pupil = VepPupil.Normal
            Dim middle = FindPeak(Filtered(lab, Function(t) Repeated(lab, 0, t, 0)), 80, 210, 1, False)
            Dim rnd As New Random(48 + persons)
            Dim gauss = Function() Math.Sqrt(-2 * Math.Log(1 - rnd.NextDouble())) * Math.Cos(2 * Math.PI * rnd.NextDouble())
            Dim values(persons - 1) As Double, sides(persons - 1) As Double
            For i = 0 To persons - 1
                values(i) = Math.Round(middle + PersonSd * gauss(), 1)
                sides(i) = Math.Round(Math.Abs(2.4 * gauss()), 1)
            Next
            Return New VepNorm With {.Persons = persons, .Mean = values.Average(), .Sd = Deviation(values), .SideMean = sides.Average(), .SideSd = Deviation(sides), .LabKey = s.LabKey}
        End Function

        Private Function Deviation(values As Double()) As Double
            Dim mean = values.Average()
            Return Math.Sqrt(values.Sum(Function(v) (v - mean) * (v - mean)) / (values.Length - 1))
        End Function

    End Module

End Namespace
