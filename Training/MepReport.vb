Option Strict On

Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    ''' <summary>Macht aus den MEP Messwerte, vergleicht sie mit Grenzwerten und erklärt sie in Worten.</summary>
    Public Module MepReport

        ''' <summary>Kleinste normale Antwort in Prozent der Muskelantwort nach Reiz am Nerv (DGKN).</summary>
        Public Const AmplitudeLimit As Double = 20

        Public ReadOnly FindingNames As String() = {"Gesund", "Pyramidenbahn rechts verlangsamt", "Verlust von Bahnfasern rechts", "Enge im Halskanal, beidseits", "Wurzel oder Nerv rechts"}

        Private Function Num(value As Double, digits As Integer) As String
            Return NerveReport.Num(value, digits)
        End Function

        ''' <summary>Grenzwerte für 30 bis 59 Jahre nach Kloten (Mittelwert + 2 SD), Seitenunterschied nach DGKN.</summary>
        Public Function Limits(muscle As MepMuscle) As (Total As Double, Peripheral As Double, Central As Double, Side As Double)
            Return If(muscle = MepMuscle.Hand, (23.5, 17.2, 7.8, 2.0), (35.6, 18.9, 17.7, 3.5))
        End Function

        Public Function MuscleName(muscle As MepMuscle) As String
            Return If(muscle = MepMuscle.Hand, "M. interosseus dorsalis I", "M. tibialis anterior")
        End Function

        Private Function Pair(name As String, values As Double(), digits As Integer, unit As String, limitText As String, isBad As Func(Of Double, Boolean), judge As Boolean) As MeasuredValue
            Dim show = Function(v As Double) If(Double.IsNaN(v), "–", Num(v, digits))
            Dim row As New MeasuredValue With {.Name = name, .Value = $"{show(values(0))} / {show(values(1))} {unit}", .Limit = limitText}
            If judge AndAlso values.Any(Function(v) Not Double.IsNaN(v)) Then
                row.State = If(values.Any(Function(v) Not Double.IsNaN(v) AndAlso isBad(Math.Round(v, digits))), ValueState.Abnormal, ValueState.Normal)
            End If
            Return row
        End Function

        ''' <summary>Größte Antwort in Prozent der Muskelantwort nach Reiz am Nerv.</summary>
        Public Function AmplitudeRatio(r As MepResult, side As Integer) As Double
            Dim m = r.Sides(side)
            Return If(m.Measurable, 100 * m.Amplitude / m.NerveAmplitude, Double.NaN)
        End Function

        Public Function Rows(s As MepSettings, r As MepResult) As List(Of MeasuredValue)
            Dim limit = Limits(s.Muscle)
            Dim both = Function(f As Func(Of Integer, Double)) {f(0), f(1)}
            Dim upper = Function(v As Double) $"höchstens {Num(v, 1)} ms (Kloten)"
            ' Die Grenzwerte gelten für den leicht angespannten Muskel und den Reiz an der Wurzel
            Dim comparable = s.Contracted AndAlso Not s.FromFWave
            Dim central = both(Function(side) r.Central(s, side))
            Dim difference = Math.Abs(central(0) - central(1))
            Dim list As New List(Of MeasuredValue) From {
                Pair("Gesamtzeit KML, re / li", both(Function(side) r.Total(s, side)), 1, "ms", upper(limit.Total), Function(v) v > limit.Total, s.Contracted),
                Pair("Periphere Zeit PML, re / li", both(Function(side) r.Peripheral(s, side)), 1, "ms", If(s.FromFWave, "aus der F-Welle", upper(limit.Peripheral)), Function(v) v > limit.Peripheral, Not s.FromFWave),
                Pair("Zentrale Zeit ZML, re / li", central, 1, "ms", If(s.FromFWave, "eigene Normwerte nötig", upper(limit.Central)), Function(v) v > limit.Central, comparable)}
            Dim sideRow As New MeasuredValue With {.Name = "Seitenunterschied der ZML", .Value = If(Double.IsNaN(difference), "–", $"{Num(difference, 1)} ms"), .Limit = $"unter {Num(limit.Side, 1)} ms (DGKN)"}
            If Not Double.IsNaN(difference) Then sideRow.State = If(Math.Round(difference, 1) >= limit.Side, ValueState.Abnormal, ValueState.Normal)
            list.Add(sideRow)
            list.Add(Pair("Amplitude in % vom Nervenreiz, re / li", both(Function(side) AmplitudeRatio(r, side)), 0, "%", $"mindestens {Num(AmplitudeLimit, 0)} % (DGKN)", Function(v) v < AmplitudeLimit, s.Contracted))
            list.Add(New MeasuredValue With {.Name = "Antworten ab 50 µV, re / li", .Value = $"{r.Sides(0).Hits} / {r.Sides(1).Hits} von 10", .Limit = "Schwelle: 5 von 10, in Ruhe"})
            Return list
        End Function

        ''' <summary>Fehler bei Spule, Reizstärke und Mitarbeit, die man vor jeder Deutung beheben muss.</summary>
        Public Function TechnicalProblems(s As MepSettings, r As MepResult) As List(Of String)
            Dim list As New List(Of String)
            If Not s.OnTarget Then
                If s.Coil = MepCoil.Round Then
                    list.Add("Die **Mitte der Rundspule** liegt über dem Zielgebiet. Dort reizt sie am schwächsten. Die **Windung** gehört über das Zielgebiet.")
                ElseIf s.Muscle = MepMuscle.Hand Then
                    list.Add($"Die Spule liegt **mitten auf dem Kopf (Cz)**. Das Handfeld liegt seitlich davon. Für die {If(s.Side = 0, "rechte", "linke")} Hand gehört die Spulenmitte über **{If(s.Side = 0, "C3'", "C4'")}**.")
                Else
                    list.Add("Die Spule liegt **zu weit vorn**. Das Beinfeld liegt dicht neben der Mittellinie, 1 bis 2 cm hinter Cz.")
                End If
            End If
            If Not s.CurrentCorrect Then list.Add("Die Spule liegt **verkehrt herum**. Der Strom fließt in die ungünstige Richtung, die Antwort wird klein. Spule umdrehen.")
            If list.Count = 0 Then
                Dim relative = s.Intensity / MepSimulator.RestingThreshold(s, 1)
                If relative < 1.15 Then
                    list.Add($"Die **Reizstärke** liegt bei {Num(100 * relative, 0)} % der Ruheschwelle. Zum Messen sind 130 % üblich (DGKN).")
                ElseIf relative > 1.7 Then
                    list.Add($"Die **Reizstärke** liegt bei {Num(100 * relative, 0)} % der Ruheschwelle, das ist unnötig stark. Üblich sind 130 % (DGKN).")
                End If
            End If
            Dim auto = {Function(side As Integer) r.Sides(side).Onset, Function(side As Integer) r.Sides(side).RootOnset}
            For side As Integer = 0 To 1
                For marker = 0 To 1
                    If Not s.Markers(side)(marker).HasValue OrElse (marker = 0 AndAlso Not r.Sides(side).Measurable) Then Continue For
                    Dim off = s.Markers(side)(marker).Value - auto(marker)(side)
                    If Math.Abs(off) >= 1 Then list.Add($"{If(side = 0, "Rechts", "Links")}: Der **Marker** {If(marker = 0, "KML", "PML")} sitzt {Num(Math.Abs(off), 1)} ms zu {If(off > 0, "spät", "früh")}. Er gehört an den ersten Abgang von der Nulllinie.")
                Next
            Next
            Return list
        End Function

        ''' <summary>Laufende Erklärung unter der Lektion und im Simulator.</summary>
        Public Function Describe(s As MepSettings, r As MepResult) As List(Of InfoBlock)
            Dim blocks As New List(Of InfoBlock) From {InfoBlock.Heading("Das sehen Sie gerade")}
            Dim problems = TechnicalProblems(s, r)
            If problems.Count > 0 Then
                blocks.AddRange(problems.Select(Function(p) InfoBlock.Warning(p)))
                Return blocks
            End If
            If Not s.Contracted Then blocks.Add(InfoBlock.Tip("Der Muskel ist entspannt. Die Antwort kommt etwa 2 ms später und ist kleiner. Die Grenzwerte in der Tabelle gelten für den leicht angespannten Muskel, darum wird hier nicht bewertet."))
            If s.FromFWave Then blocks.Add(InfoBlock.Tip("Die periphere Zeit stammt aus der F-Welle. Sie ist etwas länger, die zentrale Zeit entsprechend kürzer. Dafür braucht man eigene Normwerte."))
            Dim bad = Rows(s, r).Where(Function(x) x.State = ValueState.Abnormal).ToList()
            If bad.Count > 0 Then
                blocks.Add(InfoBlock.Para("Auffällig: " & String.Join("; ", bad.Select(Function(x) $"{x.Name.Replace(", re / li", "")} ({x.Value})")) & "."))
            ElseIf s.Contracted Then
                blocks.Add(InfoBlock.Good("Spule und Reizstärke stimmen, alle Werte liegen innerhalb der Grenzwerte."))
            End If
            Dim meaning = Interpretation(s)
            If meaning <> "" Then blocks.Add(InfoBlock.Tip(meaning & NerveReport.ExampleNote))
            Return blocks
        End Function

        Private Function Interpretation(s As MepSettings) As String
            Select Case s.Finding
                Case MepFinding.SlowTract
                    Return "Rechts ist die zentrale Zeit deutlich verlängert, die periphere Zeit normal. Die **Pyramidenbahn** leitet zu langsam. Das passt zu einer Schädigung der Markscheide, zum Beispiel bei Multipler Sklerose."
                Case MepFinding.FibreLoss
                    Return "Die Antwort rechts ist sehr klein, die zentrale Zeit fast normal. Es fehlen **Fasern der Pyramidenbahn**. Das gibt es bei ALS oder nach einem Schlaganfall. Kleine Antworten sind nur sicher verwertbar, wenn Spulenlage, Anspannung und Reizstärke stimmen."
                Case MepFinding.NeckStenosis
                    Return "Die zentrale Zeit ist auf **beiden Seiten** verlängert. Das passt zu einer Enge im **Halskanal**. Ein Muskel, der oberhalb der Enge versorgt wird, hilft bei der Höhe."
                Case MepFinding.Peripheral
                    Return "Gesamtzeit und periphere Zeit sind rechts verlängert, die zentrale Zeit ist normal. Die Störung liegt **hinter dem Rückenmark**: Wurzel, Geflecht oder Nerv. Als Nächstes folgen Neurographie und EMG."
                Case Else
                    Return ""
            End Select
        End Function

    End Module

End Namespace
