Option Strict On

Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    ''' <summary>Übersicht der Verfahren und laufende Erklärung in der Einleitung.</summary>
    Public Module EvokedIntroReport

        Public Function Rows() As List(Of MeasuredValue)
            Return New List(Of MeasuredValue) From {
                New MeasuredValue With {.Name = "VEP, visuell", .Value = "P100, etwa 100 ms", .Limit = "Sehbahn"},
                New MeasuredValue With {.Name = "AEP, akustisch", .Value = "Wellen I bis V, 1,5 bis 6 ms", .Limit = "Hörnerv und Hirnstamm"},
                New MeasuredValue With {.Name = "SEP Arm, somatosensibel", .Value = "N20, etwa 20 ms", .Limit = "Gefühlsbahn, Halsmark und Gehirn"},
                New MeasuredValue With {.Name = "SEP Bein, somatosensibel", .Value = "P40, etwa 40 ms", .Limit = "Gefühlsbahn, ganzes Rückenmark"},
                New MeasuredValue With {.Name = "MEP, motorisch", .Value = "Hand etwa 21, Bein 30 ms", .Limit = "Bewegungsbahn"}}
        End Function

        ''' <summary>Steckbrief eines Verfahrens (Werte nach DGKN).</summary>
        Public Function Facts(kind As EvokedKind) As String
            Dim lines = {
                {"Reiz: Schachbrett, 1 bis 2 Wechsel je Sekunde", "Ableitung: Oz (−) gegen Fz (+)", "Mittelungen: 50 bis 100", "Analysezeit: 250 bis 500 ms", "Größe: um 10 µV", "Negativ zeigt nach oben."},
                {"Reiz: Klicks, 10 bis 15 je Sekunde", "Ableitung: Mastoid (−) gegen Cz (+)", "Mittelungen: um 2000", "Analysezeit: 10 ms", "Größe: unter 1 µV", "Ausnahme: Positiv am Scheitel zeigt nach oben."},
                {"Reiz: Strom am Nerv, 3 bis 5 je Sekunde", "Ableitung: 1 bis 4 Kanäle bis zur Hirnrinde", "Mittelungen: 250 bis 2000", "Analysezeit: Arm 50 ms, Bein 100 ms", "Größe: wenige µV", "Negativ zeigt nach oben."},
                {"Reiz: einzelne Magnetreize am Kopf", "Ableitung: Muskelbauch (−) gegen Sehne (+)", "Mittelungen: keine, mindestens 5 Reize", "Analysezeit: Hand 50 ms, Bein 100 ms", "Größe: einige mV", "Negativ zeigt nach oben."}}
            Return String.Join(vbCrLf & vbCrLf, Enumerable.Range(0, 6).Select(Function(i) lines(kind, i)))
        End Function

        Public Function Describe(s As EvokedIntroSettings, r As EvokedIntroResult) As List(Of InfoBlock)
            Dim blocks As New List(Of InfoBlock) From {InfoBlock.Heading("Das sehen Sie gerade")}
            Dim usual = EvokedIntroSimulator.UsualAverages(s.Kind)
            If s.Kind <> EvokedKind.Motor AndAlso s.Averages < usual Then
                blocks.Add(InfoBlock.Warning($"{If(s.Averages = 1, "Ein einzelner Reiz ist", $"{s.Averages} Mittelungen sind")} hier **zu wenig**. Üblich sind etwa {usual}."))
            End If
            If s.LockedToMains AndAlso s.Kind <> EvokedKind.Motor Then blocks.Add(InfoBlock.Warning("Der Reiz fällt immer auf dieselbe Stelle der **Netzspannung**. Das Brummen mittelt sich nicht weg."))
            If Not s.Relaxed Then blocks.Add(InfoBlock.Warning("Die **Muskeln** sind angespannt und überlagern die Antwort."))
            If s.Impedance > 5 Then blocks.Add(InfoBlock.Warning($"Der **Übergangswiderstand** ist mit {s.Impedance} kΩ zu hoch. Richtig sind weniger als 5 kΩ."))
            If r.IsClear Then
                blocks.Add(InfoBlock.Good("Die Antwort hebt sich klar vom Rauschen ab. Beide Durchgänge zeigen dieselben Gipfel."))
            Else
                blocks.Add(InfoBlock.Para("Die Antwort ist im Rauschen nicht sicher zu erkennen."))
            End If
            Return blocks
        End Function

    End Module

End Namespace
