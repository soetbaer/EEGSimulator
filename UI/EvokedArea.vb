Option Strict On

Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Services
Imports NeuroSim.Training

Namespace UI

    ''' <summary>
    ''' Bereich Evozierte Potentiale: Einleitung, VEP, AEP, SEP der Arme, SEP der Beine und MEP als eigene Abschnitte.
    ''' Jeder Abschnitt hat seine Kapitel, sein Bild und seine Regler und wird erst beim ersten Öffnen aufgebaut.
    ''' </summary>
    Public Class EvokedArea
        Inherits AreaPage

        Private NotInheritable Class Section
            Public Name As String
            ''' <summary>»Weiter« am Ende des vorigen Abschnitts.</summary>
            Public Link As String
            Public Titles As (Chapter As String, Title As String)()
            ''' <summary>Zuletzt geöffnete Lektion (ab 0), auch bevor der Abschnitt aufgebaut ist.</summary>
            Public LessonIndex As Integer
            Public Chapters As Integer
            Public Create As Func(Of EvokedSection)
            Public Page As EvokedSection
        End Class

        Private Const BarHeight As Integer = 36

        Private ReadOnly _sections As Section() = {
            NewSection("Einleitung", "", EvokedIntroLessons.Create(), Function() New EvokedIntroPage()),
            NewSection("VEP", "Zum VEP", VepLessons.Create(), Function() New VepPage()),
            NewSection("AEP", "Zum AEP", AepLessons.Create(), Function() New AepPage()),
            NewSection("SEP Arme", "SEP Arme", SepLessons.CreateArm(), Function() New SepPage(Simulation.SepLimb.Arm)),
            NewSection("SEP Beine", "SEP Beine", SepLessons.CreateLeg(), Function() New SepPage(Simulation.SepLimb.Leg)),
            NewSection("MEP", "Zum MEP", MepLessons.Create(), Function() New MepPage())}
        Private ReadOnly _tabs As SegmentBar
        Private ReadOnly _host As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.AppBack}
        ''' <summary>Offener Abschnitt; solange noch keiner aufgebaut ist, der zuletzt besuchte.</summary>
        Private _current As Integer

        ''' <summary>Name des Abschnitts in den Einstellungen, z. B. »Evozierte Potentiale/VEP«.</summary>
        Private Shared Function StoreName(section As String) As String
            Return $"Evozierte Potentiale/{section}"
        End Function

        Private Shared Function NewSection(Of T)(name As String, link As String, lessons As List(Of EvokedLesson(Of T)), create As Func(Of EvokedSection)) As Section
            Dim titles = lessons.Select(Function(l) (l.Chapter, l.Title)).ToArray()
            Return New Section With {.Name = name, .Link = link, .Create = create, .Titles = titles,
                                     .LessonIndex = AppSettings.LastLesson(StoreName(name), titles),
                                     .Chapters = titles.Select(Function(l) l.Chapter).Distinct().Count()}
        End Function

        Public Sub New()
            BackColor = Theme.AppBack
            _tabs = New SegmentBar(_sections.Select(Function(s) s.Name).ToArray(), AccessibleRole.PageTab) With {
                .Location = New Point(18, 8), .Size = New Size(820, BarHeight), .AccessibleName = "Abschnitte"}
            AddHandler _tabs.SegmentClicked, Sub(i) ShowSection(i)
            Dim bar As New Panel With {.Dock = DockStyle.Top, .Height = 52, .BackColor = Theme.Card}
            bar.Controls.Add(_tabs)
            bar.Controls.Add(New Panel With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = Theme.Border})
            _current = Math.Max(0, Array.FindIndex(_sections, Function(s) s.Name = AppSettings.LastEvokedSection))
            Controls.Add(_host)
            Controls.Add(bar)
            _host.BringToFront()
        End Sub

        ''' <summary>Zeigt einen Abschnitt so, wie er verlassen wurde.</summary>
        Private Sub ShowSection(index As Integer)
            Dim s = _sections(index)
            If s.Page Is Nothing Then
                s.Page = s.Create()
                ' Das Fenster vergrößert bei 125 oder 150 % nur, was beim Start schon da ist
                Dim zoom = _tabs.Height / CSng(BarHeight)
                If zoom <> 1 Then s.Page.Scale(New SizeF(zoom, zoom))
                s.Page.Dock = DockStyle.Fill
                If s.LessonIndex > 0 Then s.Page.ShowLesson(s.LessonIndex)
                AddHandler s.Page.LessonChanged, Sub(lesson)
                                                     s.LessonIndex = lesson
                                                     AppSettings.RememberLesson(StoreName(s.Name), s.Titles, lesson)
                                                 End Sub
                If index < _sections.Length - 1 Then
                    s.Page.Lessons.NextSection = _sections(index + 1).Link
                    AddHandler s.Page.Lessons.SectionFinished, Sub()
                                                                   ShowSection(index + 1)
                                                                   _sections(index + 1).Page.Open(lessonMode:=True)
                                                               End Sub
                End If
                ApplyPanes(s.Page)
                _host.Controls.Add(s.Page)
            End If
            If index <> _current Then AppSettings.LastEvokedSection = s.Name
            _current = index
            _tabs.SelectedIndex = index
            For Each other In _sections.Where(Function(x) x.Page IsNot Nothing)
                other.Page.Visible = other Is s
            Next
            s.Page.BringToFront()
        End Sub

        ''' <summary>Baut den zuletzt besuchten Abschnitt auf, sobald der Bereich zu sehen ist.</summary>
        Protected Overrides Sub OnVisibleChanged(e As EventArgs)
            MyBase.OnVisibleChanged(e)
            If Visible AndAlso _sections(_current).Page Is Nothing Then ShowSection(_current)
        End Sub

        ' =====================================================================
        '  Schnittstelle zum Rahmen
        ' =====================================================================

        Public Overrides ReadOnly Property Title As String = "Evozierte Potentiale"

        Public Overrides ReadOnly Property Summary As String =
            "VEP, AEP, SEP an Arm und Bein mit 1 bis 4 Kanälen und MEP: richtig reizen, ableiten und den Ort der Störung finden."

        Public Overrides ReadOnly Property LessonCount As Integer
            Get
                Return _sections.Sum(Function(s) s.Titles.Length)
            End Get
        End Property

        Public Overrides ReadOnly Property ChapterCount As Integer
            Get
                Return _sections.Sum(Function(s) s.Chapters)
            End Get
        End Property

        ''' <summary>Über alle Abschnitte durchgezählt.</summary>
        Public Overrides ReadOnly Property LessonIndex As Integer
            Get
                Return _sections.Take(_current).Sum(Function(s) s.Titles.Length) + _sections(_current).LessonIndex
            End Get
        End Property

        ''' <summary>Jeder Abschnitt zählt seine Lektionen selbst, z. B. »VEP, Lektion 2«.</summary>
        Public Overrides ReadOnly Property LessonLabel As String
            Get
                Return $"{_sections(_current).Name}, Lektion {_sections(_current).LessonIndex + 1}"
            End Get
        End Property

        Public Overrides Sub Open(lessonMode As Boolean)
            If _sections(_current).Page Is Nothing Then ShowSection(_current)
            ' Die Einleitung erklärt nur: Zum freien Üben geht es gleich zum ersten Verfahren
            If _current = 0 AndAlso Not lessonMode Then ShowSection(1)
            _sections(_current).Page.Open(lessonMode)
        End Sub

        Public Overrides Sub Pause()
            ' hier läuft nichts weiter
        End Sub

        Public Overrides Function HandleKey(keyData As Keys, activeControl As Control) As Boolean
            Return _sections(_current).Page IsNot Nothing AndAlso _sections(_current).Page.HandleKey(keyData)
        End Function

        ''' <summary>SEP der Hirnrinde nach Reiz am Handgelenk, negativ nach oben.</summary>
        Public Overrides Function PreviewCurve(points As Integer) As Single()
            Dim s As New Simulation.SepSettings(Simulation.SepLimb.Arm) With {.Averages = 2000}
            Dim trace = Simulation.SepSimulator.Compute(s).Traces(0)(Simulation.SepSite.Cortex).Mean.Skip(CInt(4 / Simulation.SepSimulator.StepMs)).ToArray()
            Dim peak = trace.Max(Function(v) Math.Abs(v))
            Return Enumerable.Range(0, points).Select(Function(i) CSng(-trace(i * trace.Length \ points) / peak)).ToArray()
        End Function

    End Class

End Namespace
