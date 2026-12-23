Option Strict On

Imports System.Windows.Forms

Namespace UI

    ''' <summary>
    ''' Ein Lernbereich (z. B. EEG). Das Hauptfenster ist nur der Rahmen: Jeder Bereich bringt seine Lektionen,
    ''' Kurven, Auswertung und Regler selbst mit. Aufbau in jedem Bereich gleich: links die Erklärung
    ''' (<see cref="LessonPane"/>), in der Mitte die Kurve, rechts die Regler (<see cref="ControlPane"/>).
    ''' </summary>
    Public MustInherit Class AreaPage
        Inherits Panel

        ''' <summary>Name des Bereichs in der Kopfzeile und auf der Startseite.</summary>
        Public MustOverride ReadOnly Property Title As String

        ''' <summary>Kurze Beschreibung für die Startseite: Was lernt man hier?</summary>
        Public MustOverride ReadOnly Property Summary As String

        Public MustOverride ReadOnly Property LessonCount As Integer
        Public MustOverride ReadOnly Property ChapterCount As Integer

        ''' <summary>Aktuelle Lektion (ab 0).</summary>
        Public MustOverride ReadOnly Property LessonIndex As Integer

        ''' <summary>Aktuelle Lektion für die Startseite, so nummeriert wie im Bereich selbst.</summary>
        Public Overridable ReadOnly Property LessonLabel As String
            Get
                Return $"Lektion {LessonIndex + 1}"
            End Get
        End Property

        ''' <summary>Öffnet den Bereich mit den Lektionen oder als freien Simulator.</summary>
        Public MustOverride Sub Open(lessonMode As Boolean)

        ''' <summary>Hält laufende Kurven an (beim Verlassen des Bereichs).</summary>
        Public MustOverride Sub Pause()

        Private _showLessons As Boolean = True
        Private _showControls As Boolean = True

        ''' <summary>Blendet die Erklärung (links) und die Regler (rechts) ein oder aus. Die Kurven nutzen den freien Platz.</summary>
        Public Sub ShowPanes(lessons As Boolean, controls As Boolean)
            _showLessons = lessons
            _showControls = controls
            ApplyPanes(Me)
        End Sub

        ''' <summary>Überträgt den Zustand auf alle Leisten unterhalb von <paramref name="root"/>, auch auf später aufgebaute Abschnitte.</summary>
        Protected Sub ApplyPanes(root As Control)
            For Each c As Control In root.Controls
                If TypeOf c Is LessonPane Then
                    c.Visible = _showLessons
                ElseIf TypeOf c Is ControlPane Then
                    c.Visible = _showControls
                Else
                    ApplyPanes(c)
                End If
            Next
        End Sub

        ''' <summary>Tastenkürzel des Bereichs. True, wenn die Taste verarbeitet wurde.</summary>
        Public MustOverride Function HandleKey(keyData As Keys, activeControl As Control) As Boolean

        ''' <summary>Beispielkurve für die Startseite, Werte von −1 bis 1 (positiv = nach oben).</summary>
        Public MustOverride Function PreviewCurve(points As Integer) As Single()

        ''' <summary>
        ''' Länge der Beispielkurve in Kartenbreiten. 1: Antwort auf einen Reiz, sie baut sich beim Überfahren neu auf.
        ''' Mehr: laufendes Signal, das beim Überfahren einmal durchläuft und am Ende nahtlos an den Anfang anschließt.
        ''' </summary>
        Public Overridable ReadOnly Property PreviewWidths As Integer = 1

    End Class

End Namespace
