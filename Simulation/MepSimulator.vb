Option Strict On

Namespace Simulation

    Public Enum MepMuscle
        ''' <summary>M. interosseus dorsalis I an der Hand.</summary>
        Hand
        ''' <summary>M. tibialis anterior am Unterschenkel.</summary>
        Shin
    End Enum

    Public Enum MepCoil
        ''' <summary>Schmetterlingsspule: reizt unter ihrer Mitte.</summary>
        Butterfly
        ''' <summary>Rundspule: reizt unter ihrer Windung.</summary>
        Round
    End Enum

    Public Enum MepFinding
        Healthy
        ''' <summary>Pyramidenbahn rechts verlangsamt, z. B. Multiple Sklerose.</summary>
        SlowTract
        ''' <summary>Verlust von Bahnfasern rechts, z. B. ALS oder Schlaganfall.</summary>
        FibreLoss
        ''' <summary>Enge im Halskanal, beide Seiten.</summary>
        NeckStenosis
        ''' <summary>Schaden an Wurzel, Geflecht oder Nerv rechts.</summary>
        Peripheral
    End Enum

    Public NotInheritable Class MepSettings
        Public Property Muscle As MepMuscle = MepMuscle.Hand
        ''' <summary>Seite des Muskels: 0 rechts, 1 links. Gereizt wird die Hirnhälfte gegenüber.</summary>
        Public Property Side As Integer
        ''' <summary>Leistung in Prozent der größten Leistung des Reizgeräts.</summary>
        Public Property Intensity As Integer = 55
        Public Property Coil As MepCoil = MepCoil.Butterfly
        ''' <summary>
        ''' Der wirksame Teil der Spule liegt über dem Zielgebiet. Sonst sitzt die Schmetterlingsspule in der Mitte des Kopfes,
        ''' die Rundspule mit ihrer Mitte über dem Zielgebiet.
        ''' </summary>
        Public Property OnTarget As Boolean = True
        ''' <summary>Spule richtig herum, der Strom fließt in die wirksame Richtung.</summary>
        Public Property CurrentCorrect As Boolean = True
        ''' <summary>Muskel mit 10 bis 20 % der Kraft leicht angespannt.</summary>
        Public Property Contracted As Boolean = True
        ''' <summary>Periphere Zeit aus der F-Welle statt mit der Spule über der Wurzel.</summary>
        Public Property FromFWave As Boolean
        Public Property HeightCm As Integer = 175
        Public Property WindowMs As Integer = 50
        ''' <summary>mV je Skalenteil.</summary>
        Public Property Gain As Double = 2
        Public Property Finding As MepFinding = MepFinding.Healthy
        Public Property HideLesion As Boolean
        ''' <summary>Von Hand gesetzter Beginn je Seite: 0 = Reiz am Kopf, 1 = Reiz an der Wurzel.</summary>
        Public Property Markers As Double?()()

        Public Sub New()
            ClearMarkers()
        End Sub

        Public Sub ClearMarkers()
            Markers = {New Double?(1) {}, New Double?(1) {}}
        End Sub

        Public Function Clone() As MepSettings
            Dim c = DirectCast(MemberwiseClone(), MepSettings)
            c.Markers = Markers.Select(Function(m) DirectCast(m.Clone(), Double?())).ToArray()
            Return c
        End Function
    End Class

    ''' <summary>Antworten eines Muskels. Spannungen in mV, positiv = positiv an der aktiven Elektrode.</summary>
    Public NotInheritable Class MepSide
        ''' <summary>Fünf einzelne Reize über dem Kopf. MEP werden nicht gemittelt.</summary>
        Public Property Trials As Double()()
        ''' <summary>Zwei Reize über der Nervenwurzel.</summary>
        Public Property RootTrials As Double()()
        ''' <summary>So viele von zehn Reizen lösten mindestens 50 µV aus.</summary>
        Public Property Hits As Integer
        Public Property Measurable As Boolean
        ''' <summary>Kürzester Beginn aller Antworten in ms.</summary>
        Public Property Onset As Double
        Public Property RootOnset As Double
        ''' <summary>Größte Antwort von Spitze zu Spitze in mV.</summary>
        Public Property Amplitude As Double
        ''' <summary>Größtmögliche Muskelantwort nach elektrischem Reiz am Nerv in mV.</summary>
        Public Property NerveAmplitude As Double
    End Class

    Public NotInheritable Class MepResult
        Public Property Sides As MepSide()

        ''' <summary>Kortikomuskuläre Latenz (KML) in ms.</summary>
        Public Function Total(s As MepSettings, side As Integer) As Double
            If Not Sides(side).Measurable Then Return Double.NaN
            Return If(s.Markers(side)(0), Sides(side).Onset)
        End Function

        ''' <summary>Peripher-motorische Latenz (PML) in ms.</summary>
        Public Function Peripheral(s As MepSettings, side As Integer) As Double
            Return If(s.Markers(side)(1), Sides(side).RootOnset)
        End Function

        ''' <summary>Zentralmotorische Leitungszeit (ZML) = KML − PML.</summary>
        Public Function Central(s As MepSettings, side As Integer) As Double
            Return Total(s, side) - Peripheral(s, side)
        End Function
    End Class

    ''' <summary>
    ''' Rechnet motorisch evozierte Potentiale nach Magnetreiz über Kopf und Nervenwurzel aus.
    ''' Latenzen nach Kloten (in Milnik). Schwellen, Streuung und Ausmaß der Befunde sind Modellannahmen.
    ''' </summary>
    Public Module MepSimulator

        Public Const StepMs As Double = 0.1
        Public Const TrialCount As Integer = 5
        ''' <summary>So viel später kommt die Antwort, wenn der Muskel ganz entspannt ist.</summary>
        Private Const RelaxedDelay As Double = 2

        Public Function Compute(s As MepSettings) As MepResult
            Return New MepResult With {.Sides = {ComputeSide(s, 0), ComputeSide(s, 1)}}
        End Function

        ''' <summary>Ruheschwelle in Prozent bei richtiger Spulenlage.</summary>
        Public Function RestingThreshold(s As MepSettings, side As Integer) As Double
            Return If(s.Muscle = MepMuscle.Hand, 42, 56) * Lesion(s, side).Threshold
        End Function

        ''' <summary>Leistung im Verhältnis zur Ruheschwelle, wie sie am Zielgebiet ankommt.</summary>
        Public Function RelativeIntensity(s As MepSettings, side As Integer) As Double
            Return s.Intensity / RestingThreshold(s, side) * If(s.OnTarget, 1, 0.68) * If(s.CurrentCorrect, 1, 0.78)
        End Function

        Private Function Lesion(s As MepSettings, side As Integer) As (Central As Double, Peripheral As Double, Size As Double, Nerve As Double, Threshold As Double, Wide As Double)
            Dim hand = s.Muscle = MepMuscle.Hand
            If side = 1 AndAlso s.Finding <> MepFinding.NeckStenosis Then Return (0, 0, 1, 1, 1, 1)
            Select Case s.Finding
                Case MepFinding.SlowTract : Return (If(hand, 4.6, 7.5), 0, 0.5, 1, 1.1, 1.35)
                Case MepFinding.FibreLoss : Return (0.6, 0, 0.16, 0.85, 1.15, 1)
                Case MepFinding.NeckStenosis : Return (If(hand, 3.4, 6.0) + 0.4 * side, 0, 0.6, 1, 1.1, 1.2)
                Case MepFinding.Peripheral : Return (0, If(hand, 4.0, 7.0), 0.4, 0.4, 1, 1.1)
                Case Else : Return (0, 0, 1, 1, 1, 1)
            End Select
        End Function

        ''' <summary>Antwort eines Muskels, die bei <paramref name="onset"/> beginnt: erst negativ, dann positiv.</summary>
        Private Function Response(t As Double, onset As Double, size As Double, wide As Double) As Double
            If t <= onset OrElse size <= 0 Then Return 0
            Dim x = (t - onset) / wide
            Return size * (1 - Math.Exp(-x / 0.8)) * (-0.6 * Bell(x, 4, 1.8) + 0.45 * Bell(x, 9, 2.4))
        End Function

        Private Function ComputeSide(s As MepSettings, side As Integer) As MepSide
            Dim hand = s.Muscle = MepMuscle.Hand, damage = Lesion(s, side)
            Dim peripheral = If(hand, 14.5 + 0.055 * (s.HeightCm - 175), 14.9 + 0.09 * (s.HeightCm - 175)) + 0.2 * side + damage.Peripheral
            Dim central = If(hand, 6.2 + 0.01 * (s.HeightCm - 175), 14.3 + 0.05 * (s.HeightCm - 175)) + damage.Central
            Dim nerve = If(hand, 12.0, 6.0) * damage.Nerve
            Dim relative = RelativeIntensity(s, side)
            Dim rnd As New Random(900 + 50 * CInt(s.Muscle) + 7 * side)
            Dim gauss = Function() Math.Sqrt(-2 * Math.Log(1 - rnd.NextDouble())) * Math.Cos(2 * Math.PI * rnd.NextDouble())

            Dim sizes(9) As Double, onsets(9) As Double
            For i = 0 To 9
                ' Anspannung senkt die Schwelle und macht die Antwort größer und früher
                Dim drive = Math.Max(0, (relative * (1 + 0.05 * gauss()) / If(s.Contracted, 0.8, 1) - 0.98) / 0.35)
                sizes(i) = nerve * If(s.Contracted, 0.52, 0.34) * (1 - Math.Exp(-Math.Pow(drive, 1.5))) * damage.Size / damage.Nerve * (1 + 0.12 * gauss())
                If s.Finding = MepFinding.Peripheral AndAlso side = 0 Then sizes(i) = nerve * If(s.Contracted, 0.45, 0.3) * (1 - Math.Exp(-Math.Pow(drive, 1.5)))
                onsets(i) = peripheral + central + If(s.Contracted, 0, RelaxedDelay) + Math.Max(-0.3, 1.2 * (1.3 - relative)) + 0.5 * Math.Abs(gauss())
            Next
            Dim result As New MepSide With {.NerveAmplitude = nerve, .Hits = sizes.Count(Function(v) v >= 0.05)}
            result.Trials = Enumerable.Range(0, TrialCount).Select(Function(i) MakeTrial(s, side, i, onsets(i), sizes(i), damage.Wide)).ToArray()

            Dim shown = Enumerable.Range(0, TrialCount).Where(Function(i) sizes(i) >= If(s.Contracted, 0.25, 0.05)).ToArray()
            result.Measurable = shown.Length >= 3
            If result.Measurable Then
                result.Onset = Math.Round(shown.Min(Function(i) onsets(i)), 1)
                result.Amplitude = shown.Max(Function(i) sizes(i))
            End If

            ' Die F-Welle erfasst auch die Vorderhornzelle und das Stück im Wirbelkanal, darum ist diese Zeit länger
            result.RootOnset = Math.Round(peripheral + If(s.FromFWave, If(hand, 0.9, 3.2), 0), 1)
            result.RootTrials = Enumerable.Range(0, 2).Select(
                Function(i) Enumerable.Range(0, CInt(s.WindowMs / StepMs)).Select(
                    Function(k) Artefact(k * StepMs) + Response(k * StepMs, peripheral + 0.1 * i, nerve * (0.42 - 0.04 * i), damage.Nerve + (1 - damage.Nerve) * 1.3)).ToArray()).ToArray()
            Return result
        End Function

        Private Function Artefact(t As Double) As Double
            Return 5 * Math.Exp(-t / 0.35)
        End Function

        Private Function MakeTrial(s As MepSettings, side As Integer, trial As Integer, onset As Double, size As Double, wide As Double) As Double()
            Dim quiet = Noise(500 + 20 * side + trial, 0.002, 0.006, 0.002), active = Noise(700 + 20 * side + trial, 0.0, 0.11, 0)
            ' Nach der Antwort schweigt der angespannte Muskel: Innervationspause
            Dim pauseEnd = onset + 14 * wide + If(size > 0.05, 70 + 60 * Math.Min(1, size / 5), 0) + 6 * trial
            Dim samples(CInt(s.WindowMs / StepMs) - 1) As Double
            For i = 0 To samples.Length - 1
                Dim t = i * StepMs
                Dim v = Artefact(t) + quiet(t) + Response(t, onset, size, wide)
                If s.Contracted AndAlso (t < onset OrElse t > pauseEnd OrElse size <= 0.05) Then v += active(t)
                samples(i) = v
            Next
            Return samples
        End Function

    End Module

End Namespace
