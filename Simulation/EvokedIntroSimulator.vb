Option Strict On

Namespace Simulation

    ''' <summary>Arten evozierter Potentiale.</summary>
    Public Enum EvokedKind
        Visual
        Auditory
        Somatosensory
        Motor
    End Enum

    Public NotInheritable Class EvokedIntroSettings
        Public Property Kind As EvokedKind = EvokedKind.Somatosensory
        Public Property Averages As Integer = 500
        Public Property Relaxed As Boolean = True
        Public Property Impedance As Integer = 3
        ''' <summary>Der Reiz fällt immer auf dieselbe Stelle der Netzspannung.</summary>
        Public Property LockedToMains As Boolean

        Public Function Clone() As EvokedIntroSettings
            Return DirectCast(MemberwiseClone(), EvokedIntroSettings)
        End Function
    End Class

    Public NotInheritable Class EvokedIntroResult
        Public Property Runs As Double()()
        Public Property Mean As Double()
        Public Property WindowMs As Double
        Public Property StepMs As Double
        Public Property Peaks As (Name As String, Ms As Double)()
        ''' <summary>Höhe der Antwort im Verhältnis zum Rauschen.</summary>
        Public Property Clarity As Double

        ''' <summary>Hebt sich die Antwort sicher vom Rauschen ab?</summary>
        Public ReadOnly Property IsClear As Boolean
            Get
                Return Clarity >= 3.5
            End Get
        End Property
    End Class

    ''' <summary>Einfache Musterkurven der vier Verfahren für die Einleitung. VEP, SEP und MEP rechnen ihre Abschnitte genauer.</summary>
    Public Module EvokedIntroSimulator

        Public Function WindowOf(kind As EvokedKind) As Double
            Return {250.0, 10.0, 50.0, 50.0}(kind)
        End Function

        ''' <summary>Übliche Zahl der Mittelungen; MEP werden nicht gemittelt.</summary>
        Public Function UsualAverages(kind As EvokedKind) As Integer
            Return {100, 2000, 500, 1}(kind)
        End Function

        Public Function PeaksOf(kind As EvokedKind) As (Name As String, Ms As Double)()
            Select Case kind
                Case EvokedKind.Visual : Return {("N75", 74), ("P100", 101), ("N145", 145)}
                Case EvokedKind.Auditory : Return {("I", 1.7), ("III", 3.9), ("V", 5.7)}
                Case EvokedKind.Somatosensory : Return {("N20", 19.4), ("P25", 24.4)}
                Case Else : Return {("Beginn", 21)}
            End Select
        End Function

        ''' <summary>Antwort in µV (MEP in mV), positiv = positiv an der aktiven Elektrode; AEP positiv am Scheitel.</summary>
        Private Function Response(kind As EvokedKind, t As Double) As Double
            Select Case kind
                Case EvokedKind.Visual
                    Return -3.6 * Bell(t, 74, 8) + 7.4 * Bell(t, 101, 10.5) - 4.6 * Bell(t, 145, 17) + 1.8 * Bell(t, 201, 26)
                Case EvokedKind.Auditory
                    Return 0.22 * Bell(t, 1.7, 0.2) + 0.12 * Bell(t, 2.8, 0.22) + 0.24 * Bell(t, 3.9, 0.24) + 0.24 * Bell(t, 5.1, 0.26) + 0.38 * Bell(t, 5.7, 0.28) - 0.24 * Bell(t, 6.7, 0.5)
                Case EvokedKind.Somatosensory
                    Return 0.5 * Bell(t, 14.3, 0.8) - 1.9 * Bell(t, 19.4, 1.35) + 2.3 * Bell(t, 24.4, 2.1) - 1.3 * Bell(t, 32.4, 3.6)
                Case Else
                    If t <= 21 Then Return 0
                    Return 5.5 * (1 - Math.Exp(-(t - 21) / 0.8)) * (-0.6 * Bell(t, 25, 1.8) + 0.45 * Bell(t, 30, 2.4))
            End Select
        End Function

        Public Function Compute(s As EvokedIntroSettings) As EvokedIntroResult
            Dim window = WindowOf(s.Kind), stepMs = window / 500
            Dim count = If(s.Kind = EvokedKind.Motor, 1, s.Averages)
            Dim root = Math.Sqrt(count), resist = 1 + Math.Max(0, s.Impedance - 5) / 6.0
            Dim eeg = {6.5, 0.0, 5.5, 0.0}(s.Kind) * resist / root
            Dim muscle = {0.8, 1.3, 1.6, 0.02}(s.Kind) * resist * If(s.Relaxed, 1, 8) / root
            Dim hum = {0.4, 0.05, 0.4, 0.004}(s.Kind) * s.Impedance * resist * If(s.LockedToMains, 1, 0.5 / root)
            Dim run = Function(seed As Integer) As Double()
                          Dim background = Noise(seed, eeg, muscle, hum)
                          ' beim AEP zählen nur schnelle Störungen, das Zeitfenster ist sehr kurz
                          Dim speed = If(s.Kind = EvokedKind.Auditory, 6, 1)
                          Return Enumerable.Range(0, 500).Select(Function(i) Response(s.Kind, i * stepMs) + background(i * stepMs * speed)).ToArray()
                      End Function
            Dim runs = {run(31 + 10 * CInt(s.Kind)), run(32 + 10 * CInt(s.Kind))}
            Dim mean = runs(0).Select(Function(v, i) (v + runs(1)(i)) / 2).ToArray()
            Dim size = {11.0, 0.6, 4.2, 5.8}(s.Kind)
            Dim rest = Math.Sqrt(eeg * eeg + muscle * muscle + hum * hum / 2)
            Return New EvokedIntroResult With {.Runs = runs, .Mean = mean, .WindowMs = window, .StepMs = stepMs, .Peaks = PeaksOf(s.Kind), .Clarity = size / rest / 2}
        End Function

    End Module

End Namespace
