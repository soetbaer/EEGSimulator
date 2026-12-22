Option Strict On

Namespace Simulation

    ''' <summary>
    ''' Provokationsmethoden während der Ableitung: Augen öffnen und schließen, Hyperventilation (HV)
    ''' und Fotostimulation (FS). Es läuft immer höchstens eine davon – wie in der echten Ableitung nacheinander.
    ''' </summary>
    Public Enum Provocation
        None
        ''' <summary>Augen öffnen und schließen im Wechsel (Berger-Effekt).</summary>
        EyesOpenClose
        ''' <summary>HV mit leichter, normaler Verlangsamung (typisch für Erwachsene).</summary>
        HvNormal
        ''' <summary>HV mit deutlicher, rhythmischer Verlangsamung (Build-up, typisch für Kinder und Jugendliche).</summary>
        HvBuildUp
        ''' <summary>HV löst eine Absence aus (generalisierte 3/s-Spike-Wave-Komplexe).</summary>
        HvAbsence
        ''' <summary>FS mit Photic Driving über dem Hinterkopf.</summary>
        PhoticDriving
        ''' <summary>FS mit fotoparoxysmaler Reaktion (generalisierte Entladung, Stimulation wird gestoppt).</summary>
        PhotoParoxysmal
        ''' <summary>FS mit fotomyogener Reaktion (Muskelzuckungen der Stirn im Takt der Blitze).</summary>
        PhotoMyogenic
    End Enum

    ''' <summary>Beschriftung im EEG an einer bestimmten Zeit (z. B. »Augen auf«, »HV Beginn«).</summary>
    Public Structure EegMarker
        Public ReadOnly Time As Double
        Public ReadOnly Text As String
        Public Sub New(timeSec As Double, label As String)
            Time = timeSec : Text = label
        End Sub
    End Structure

    ''' <summary>Eine Blitzserie der Fotostimulation: von Start bis Stop mit fester Frequenz.</summary>
    Public Structure StimTrain
        Public ReadOnly Start As Double
        Public ReadOnly [Stop] As Double
        Public ReadOnly Hz As Double
        Public Sub New(startSec As Double, stopSec As Double, frequency As Double)
            Start = startSec : [Stop] = stopSec : Hz = frequency
        End Sub

        ''' <summary>Zeitpunkte der einzelnen Blitze (s).</summary>
        Public Function Flashes() As List(Of Double)
            Dim r As New List(Of Double)
            Dim k = 0
            Do
                Dim t = Start + k / Hz
                If t >= [Stop] - 0.000001 Then Exit Do
                r.Add(t)
                k += 1
            Loop
            Return r
        End Function
    End Structure

    ''' <summary>
    ''' Zeitplan der Provokationen innerhalb der 65,5 s langen Aufnahme. In Wirklichkeit dauert die HV
    ''' mindestens 3 Minuten und die FS rund 2 Minuten; hier ist alles stark verkürzt, damit es auf wenige Seiten passt.
    ''' </summary>
    Public Module ProvocationPlan

        ' ---- Augen öffnen und schließen: auf jeder 10-s-Seite einmal ----
        Public Const EyesOpenAt As Double = 3.5
        Public Const EyesCloseAt As Double = 7.0

        ''' <summary>Sind die Augen zu diesem Zeitpunkt offen (nur bei EyesOpenClose)?</summary>
        Public Function EyesOpen(t As Double) As Boolean
            Dim inPage = t - Math.Floor(t / 10.0) * 10.0
            Return inPage >= EyesOpenAt AndAlso inPage < EyesCloseAt
        End Function

        ' ---- Hyperventilation ----
        Public Const HvStart As Double = 2.0
        Public Const HvEnd As Double = 42.0
        ''' <summary>Absence während der HV (nur bei HvAbsence).</summary>
        Public Const AbsenceStart As Double = 24.0
        Public Const AbsenceEnd As Double = 33.0
        ''' <summary>Zeitpunkt, zu dem ein Merkwort genannt wird (Testung der Reaktion während der Entladung).</summary>
        Public Const AbsenceWordAt As Double = 25.5
        Public Const AbsenceQuestionAt As Double = 35.0

        ' ---- Fotostimulation ----
        ''' <summary>Zeitpunkt, zu dem die fotoparoxysmale Reaktion einsetzt (in der 15-Hz-Serie).</summary>
        Public Const PprStart As Double = 32.9
        ''' <summary>Hier stoppt die MTF die Blitze sofort.</summary>
        Public Const PprStimStop As Double = 33.6
        Public Const PprEnd As Double = 34.3

        Public Function IsHv(p As Provocation) As Boolean
            Return p = Provocation.HvNormal OrElse p = Provocation.HvBuildUp OrElse p = Provocation.HvAbsence
        End Function

        Public Function IsPhotic(p As Provocation) As Boolean
            Return p = Provocation.PhoticDriving OrElse p = Provocation.PhotoParoxysmal OrElse p = Provocation.PhotoMyogenic
        End Function

        ''' <summary>
        ''' Blitzserien: je Seite eine Serie von 5 s (wie im europäischen Standardprotokoll) mit 5 s Pause.
        ''' Bei der fotoparoxysmalen Reaktion wird die 15-Hz-Serie sofort gestoppt, die Reihe abgebrochen und
        ''' von oben (60 Hz) absteigend fortgesetzt, um die obere Grenze zu finden.
        ''' </summary>
        Public Function Trains(p As Provocation) As IReadOnlyList(Of StimTrain)
            If Not IsPhotic(p) Then Return Array.Empty(Of StimTrain)()
            If p = Provocation.PhotoParoxysmal Then
                Return {New StimTrain(2, 7, 2), New StimTrain(12, 17, 8), New StimTrain(22, 27, 10),
                        New StimTrain(32, PprStimStop, 15), New StimTrain(42, 47, 60), New StimTrain(52, 57, 50)}
            End If
            Return {New StimTrain(2, 7, 2), New StimTrain(12, 17, 8), New StimTrain(22, 27, 10),
                    New StimTrain(32, 37, 15), New StimTrain(42, 47, 20), New StimTrain(52, 57, 25)}
        End Function

        ''' <summary>Beschriftungen, wie sie die MTF während der Ableitung setzt.</summary>
        Public Function Markers(p As Provocation) As IReadOnlyList(Of EegMarker)
            Dim r As New List(Of EegMarker)
            Select Case p
                Case Provocation.EyesOpenClose
                    For page = 0.0 To EegSimulator.Duration Step 10.0
                        If page + EyesOpenAt < EegSimulator.Duration Then r.Add(New EegMarker(page + EyesOpenAt, "Augen auf"))
                        If page + EyesCloseAt < EegSimulator.Duration Then r.Add(New EegMarker(page + EyesCloseAt, "Augen zu"))
                    Next
                Case Provocation.HvNormal, Provocation.HvBuildUp, Provocation.HvAbsence
                    r.Add(New EegMarker(HvStart, "HV Beginn"))
                    If p = Provocation.HvAbsence Then
                        r.Add(New EegMarker(AbsenceWordAt, "Merkwort »Pferd«"))
                        r.Add(New EegMarker(AbsenceQuestionAt, "Wort nicht erinnert"))
                    End If
                    r.Add(New EegMarker(HvEnd, "HV Ende"))
                Case Provocation.PhotoParoxysmal
                    r.Add(New EegMarker(PprStimStop, "FS gestoppt"))
            End Select
            Return r
        End Function

    End Module

End Namespace
