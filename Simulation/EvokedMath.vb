Option Strict On

Namespace Simulation

    ''' <summary>Rechenhelfer für gemittelte Antworten (SEP, MEP, Einleitung). Positive Werte = positiv an der aktiven Elektrode.</summary>
    Public Module EvokedMath

        ''' <summary>Vorlauf, damit die Filter eingeschwungen sind.</summary>
        Private Const LeadMs As Double = 80

        Public Function Bell(t As Double, centre As Double, width As Double) As Double
            Dim x = (t - centre) / width
            Return Math.Exp(-0.5 * x * x)
        End Function

        ''' <summary>Fällt der Reiz immer auf dieselbe Stelle der Netzspannung (50 Hz)?</summary>
        Public Function LocksToMains(rate As Double) As Boolean
            Dim periods = 50 / rate
            Return Math.Abs(periods - Math.Round(periods)) < 0.02
        End Function

        ''' <summary>Hoch- und Tiefpass erster Ordnung (6 dB je Oktave) wie im Gerät.</summary>
        Public Function Filtered(source As Func(Of Double, Double), windowMs As Double, stepMs As Double, lowCut As Double, highCut As Double) As Double()
            Dim lead = CInt(LeadMs / stepMs), count = CInt(windowMs / stepMs)
            Dim samples(count - 1) As Double
            Dim high = Math.Exp(-2 * Math.PI * highCut * stepMs / 1000), low = Math.Exp(-2 * Math.PI * lowCut * stepMs / 1000)
            Dim fast = 0.0, slow = 0.0
            For i = 0 To lead + count - 1
                fast = high * fast + (1 - high) * source((i - lead) * stepMs)
                slow = low * slow + (1 - low) * fast
                If i >= lead Then samples(i - lead) = fast - slow
            Next
            Return samples
        End Function

        ''' <summary>
        ''' Rauschen eines gemittelten Durchgangs: EEG (langsam) und Muskeln (schnell), jeweils Effektivwert in µV,
        ''' dazu Netzbrummen als Scheitelwert.
        ''' </summary>
        Public Function Noise(seed As Integer, eeg As Double, muscle As Double, hum As Double) As Func(Of Double, Double)
            Dim rnd As New Random(seed)
            Dim make = Function(hz As Double()) hz.Select(Function(f) (Hz:=f * (0.9 + 0.2 * rnd.NextDouble()), Phase:=2 * Math.PI * rnd.NextDouble())).ToArray()
            Dim slow = make({2.5, 4.5, 7, 9.5, 10.5, 14, 19, 26})
            Dim fast = make({45, 70, 95, 130, 170, 230, 310, 420})
            Dim mains = 2 * Math.PI * rnd.NextDouble()
            Dim part = Math.Sqrt(2.0 / 8)
            Return Function(t)
                       Dim v = hum * Math.Sin(2 * Math.PI * 50 * t / 1000 + mains)
                       For Each w In slow
                           v += eeg * part * Math.Sin(2 * Math.PI * w.Hz * t / 1000 + w.Phase)
                       Next
                       For Each w In fast
                           v += muscle * part * Math.Sin(2 * Math.PI * w.Hz * t / 1000 + w.Phase)
                       Next
                       Return v
                   End Function
        End Function

        ''' <summary>Stärkster Ausschlag zwischen zwei Zeiten in ms, 1 = positiv, −1 = negativ, leicht geglättet.</summary>
        Public Function FindPeak(samples As Double(), stepMs As Double, fromMs As Double, toMs As Double, sign As Integer) As Double
            Const reach As Integer = 3
            Dim first = Math.Max(reach, CInt(fromMs / stepMs)), last = Math.Min(samples.Length - 1 - reach, CInt(toMs / stepMs))
            Dim best = first, top = Double.MinValue
            For i = first To last
                Dim sum = 0.0
                For k = -reach To reach
                    sum += samples(i + k)
                Next
                If sign * sum > top Then
                    top = sign * sum
                    best = i
                End If
            Next
            Return best * stepMs
        End Function

        ''' <summary>Wert der Kurve zu einer Zeit in ms.</summary>
        Public Function ValueAt(samples As Double(), stepMs As Double, ms As Double) As Double
            Return samples(Math.Max(0, Math.Min(samples.Length - 1, CInt(ms / stepMs))))
        End Function

    End Module

End Namespace
