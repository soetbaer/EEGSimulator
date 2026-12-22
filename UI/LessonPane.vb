Option Strict On

Imports System.Drawing
Imports System.Windows.Forms

Namespace UI

    ''' <summary>
    ''' Linke Leiste: Umschalter Lektionen/Simulator, aufklappbare Kapitelübersicht, Erklärung und Navigation.
    ''' Kennt nur Kapitel und Titel der Lektionen, nicht deren Inhalt – so nutzen sie alle Bereiche gemeinsam.
    ''' </summary>
    Public Class LessonPane
        Inherits Panel

        Private NotInheritable Class ChapterEntry
            Public Name As String
            Public Header As FlatButton
            Public IsOpen As Boolean
            Public ReadOnly Lessons As New List(Of Integer)
        End Class

        Private Const ContentWidth As Integer = 343

        Private ReadOnly _chapterOf As New List(Of Integer)
        Private ReadOnly _chapters As New List(Of ChapterEntry)
        Private ReadOnly _lessonButtons As New List(Of FlatButton)
        Private ReadOnly _modes As New SegmentBar({"Lektionen", "Simulator"}, AccessibleRole.RadioButton)
        Private ReadOnly _chapterHost As New Panel()
        Private ReadOnly _btnChapter As New FlatButton()
        Private ReadOnly _overview As New FlowLayoutPanel()
        Private ReadOnly _info As New InfoCard()
        Private ReadOnly _nav As New TableLayoutPanel()
        Private ReadOnly _lblProgress As New Label()
        Private ReadOnly _btnPrev As FlatButton = FlatButton.Secondary("◄  Zurück")
        Private ReadOnly _btnNext As FlatButton = FlatButton.Primary("Weiter  ►")
        Private _index As Integer
        Private _overviewOpen As Boolean

        ''' <summary>Der Benutzer wechselt zwischen Lektionen (True) und Simulator (False).</summary>
        Public Event ModeChosen(lessonMode As Boolean)
        ''' <summary>Der Benutzer öffnet eine Lektion oder setzt die aktuelle zurück.</summary>
        Public Event LessonChosen(index As Integer)
        ''' <summary>»Weiter« in der letzten Lektion, wenn ein weiterer Abschnitt folgt.</summary>
        Public Event SectionFinished()

        ''' <summary>Beschriftung von »Weiter« in der letzten Lektion, wenn ein Abschnitt folgt, z. B. »Zum VEP«.</summary>
        Public Property NextSection As String = ""

        Public Sub New(lessons As IEnumerable(Of (Chapter As String, Title As String)))
            Dock = DockStyle.Left
            Width = 380
            BackColor = Theme.Card

            ' ---- Lektionen oder Simulator ----
            Dim modeHost As New Panel With {.Dock = DockStyle.Top, .Height = 52, .BackColor = Theme.Card}
            _modes.Location = New Point(18, 12)
            _modes.Size = New Size(ContentWidth, 34)
            AddHandler _modes.SegmentClicked, Sub(i) RaiseEvent ModeChosen(i = 0)
            modeHost.Controls.Add(_modes)

            ' ---- Kapitel: öffnet die Übersicht ----
            _chapterHost.Dock = DockStyle.Top
            _chapterHost.Height = 48
            _chapterHost.BackColor = Theme.Card
            _btnChapter.SetColors(Theme.Card, Theme.AccentDark)
            _btnChapter.Font = Theme.FontBold
            _btnChapter.TextAlign = ContentAlignment.MiddleLeft
            _btnChapter.Padding = New Padding(6, 0, 6, 0)
            _btnChapter.AutoEllipsis = True
            _btnChapter.FlatAppearance.BorderSize = 1
            _btnChapter.FlatAppearance.BorderColor = Theme.TrackOff
            _btnChapter.Location = New Point(18, 6)
            _btnChapter.Size = New Size(ContentWidth, 38)
            AddHandler _btnChapter.Click, Sub() ShowOverview(Not _overviewOpen)
            _chapterHost.Controls.Add(_btnChapter)

            ' ---- Kapitelübersicht: liegt an der Stelle der Erklärung ----
            _overview.Dock = DockStyle.Fill
            _overview.FlowDirection = FlowDirection.TopDown
            _overview.WrapContents = False
            _overview.AutoScroll = True
            _overview.Padding = New Padding(18, 4, 0, 12)
            _overview.BackColor = Theme.Card
            _overview.Visible = False
            _overview.AccessibleName = "Kapitelübersicht"
            For Each item In lessons
                If _chapters.Count = 0 OrElse _chapters.Last().Name <> item.Chapter Then AddChapter(item.Chapter)
                AddLesson(item.Title)
            Next

            BuildNavigation()

            _info.Dock = DockStyle.Fill
            _info.AccessibleName = "Erklärung"
            Controls.Add(_info)
            Controls.Add(_overview)
            Controls.Add(New Panel With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = Theme.Border})
            Controls.Add(_nav)
            Controls.Add(_chapterHost)
            Controls.Add(modeHost)
            Controls.Add(New Panel With {.Dock = DockStyle.Right, .Width = 1, .BackColor = Theme.Border})
        End Sub

        Private Sub AddChapter(name As String)
            Dim no = _chapters.Count
            Dim entry As New ChapterEntry With {.Name = name, .Header = New FlatButton()}
            entry.Header.SetColors(Theme.Card, Theme.TextDark)
            entry.Header.Font = Theme.FontBold
            entry.Header.TextAlign = ContentAlignment.MiddleLeft
            entry.Header.Size = New Size(326, 40)
            entry.Header.Margin = New Padding(0, 2, 0, 0)
            AddHandler entry.Header.Click, Sub() Expand(no, Not entry.IsOpen)
            _chapters.Add(entry)
            _overview.Controls.Add(entry.Header)
        End Sub

        Private Sub AddLesson(title As String)
            Dim index = _lessonButtons.Count
            ' zwei Zeilen hoch, damit auch lange Titel ganz zu lesen sind
            Dim b As New FlatButton With {.Text = $"{index + 1}.  {title}", .Font = Theme.FontBase, .TextAlign = ContentAlignment.MiddleLeft,
                                          .Size = New Size(302, 44), .Margin = New Padding(24, 0, 0, 0), .Visible = False, .UseMnemonic = False}
            AddHandler b.Click, Sub()
                                    Choose(index)
                                    _btnChapter.Focus()
                                End Sub
            _chapters.Last().Lessons.Add(index)
            _chapterOf.Add(_chapters.Count - 1)
            _lessonButtons.Add(b)
            _overview.Controls.Add(b)
        End Sub

        Private Sub BuildNavigation()
            _nav.Dock = DockStyle.Bottom
            _nav.Height = 96
            _nav.ColumnCount = 3
            _nav.RowCount = 2
            _nav.Padding = New Padding(12, 6, 12, 12)
            _nav.BackColor = Theme.Card
            _nav.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 36))
            _nav.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 28))
            _nav.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 36))
            _nav.RowStyles.Add(New RowStyle(SizeType.Absolute, 34))
            _nav.RowStyles.Add(New RowStyle(SizeType.Percent, 100))

            Dim btnReset As New FlatButton With {.Text = "Lektion zurücksetzen (Ausgangszustand)", .Font = Theme.FontSmallBold, .Dock = DockStyle.Fill}
            btnReset.SetColors(Theme.Card, Theme.AccentDark)
            AddHandler btnReset.Click, Sub() Choose(_index)
            _nav.Controls.Add(btnReset, 0, 0)
            _nav.SetColumnSpan(btnReset, 3)

            _btnPrev.Dock = DockStyle.Fill
            AddHandler _btnPrev.Click, Sub() Choose(_index - 1)
            _btnNext.Dock = DockStyle.Fill
            AddHandler _btnNext.Click, Sub()
                                           If _index < _lessonButtons.Count - 1 Then
                                               Choose(_index + 1)
                                           ElseIf NextSection <> "" Then
                                               RaiseEvent SectionFinished()
                                           Else
                                               RaiseEvent ModeChosen(False)
                                           End If
                                       End Sub
            _lblProgress.Dock = DockStyle.Fill
            _lblProgress.TextAlign = ContentAlignment.MiddleCenter
            _lblProgress.ForeColor = Theme.TextMuted
            _lblProgress.Font = Theme.FontBold
            _nav.Controls.Add(_btnPrev, 0, 1)
            _nav.Controls.Add(_lblProgress, 1, 1)
            _nav.Controls.Add(_btnNext, 2, 1)
        End Sub

        Private Sub Choose(index As Integer)
            ShowOverview(False)
            RaiseEvent LessonChosen(index)
        End Sub

        Public ReadOnly Property ChapterCount As Integer
            Get
                Return _chapters.Count
            End Get
        End Property

        Public Sub SetMode(lessonMode As Boolean)
            _modes.SelectedIndex = If(lessonMode, 0, 1)
            _nav.Visible = lessonMode
            _chapterHost.Visible = lessonMode
            ShowOverview(False)
        End Sub

        ''' <summary>Zeigt an, welche Lektion offen ist.</summary>
        Public Sub SetLesson(index As Integer)
            _index = index
            For i = 0 To _lessonButtons.Count - 1
                Dim sel = (i = index)
                _lessonButtons(i).SetColors(If(sel, Theme.AccentLight, Theme.Card), If(sel, Theme.AccentDark, Theme.TextDark))
                _lessonButtons(i).AccessibleDescription = If(sel, "aktuelle Lektion", "")
            Next
            _lblProgress.Text = $"{index + 1} / {_lessonButtons.Count}"
            _lblProgress.AccessibleName = $"Lektion {index + 1} von {_lessonButtons.Count}"
            _btnPrev.Enabled = index > 0
            _btnNext.Text = If(index < _lessonButtons.Count - 1, "Weiter  ►", If(NextSection = "", "Frei üben  ►", $"{NextSection}  ►"))
            UpdateChapterButton()
        End Sub

        Public Sub SetBlocks(blocks As IEnumerable(Of InfoBlock), resetScroll As Boolean)
            _info.SetBlocks(blocks, resetScroll)
        End Sub

        ''' <summary>Schließt die Kapitelübersicht. True, wenn sie offen war.</summary>
        Public Function CloseOverview() As Boolean
            If Not _overviewOpen Then Return False
            ShowOverview(False)
            _btnChapter.Focus()
            Return True
        End Function

        Private Sub ShowOverview(open As Boolean)
            _overviewOpen = open
            If open Then
                ' nur das aktuelle Kapitel ist aufgeklappt
                For c = 0 To _chapters.Count - 1
                    Expand(c, c = _chapterOf(_index))
                Next
            End If
            _overview.Visible = open
            _info.Visible = Not open
            If open Then _overview.BringToFront() Else _info.BringToFront()
            UpdateChapterButton()
            If open Then _lessonButtons(_index).Focus()
        End Sub

        Private Sub Expand(chapter As Integer, open As Boolean)
            Dim c = _chapters(chapter)
            c.IsOpen = open
            _overview.SuspendLayout()
            For Each i In c.Lessons
                _lessonButtons(i).Visible = open
            Next
            c.Header.Text = $"{If(open, "▼", "►")}  {chapter + 1}. {c.Name}"
            c.Header.AccessibleName = $"Kapitel {chapter + 1}: {c.Name}, {c.Lessons.Count} Lektionen"
            c.Header.AccessibleDescription = If(open, "aufgeklappt", "zugeklappt")
            _overview.ResumeLayout()
        End Sub

        Private Sub UpdateChapterButton()
            If _chapters.Count = 0 Then Return
            Dim no = _chapterOf(_index)
            _btnChapter.Text = If(_overviewOpen, "▲  Übersicht schließen", $"▼  Kapitel {no + 1}: {_chapters(no).Name}")
            _btnChapter.AccessibleName = If(_overviewOpen, "Kapitelübersicht schließen", $"Kapitel {no + 1}: {_chapters(no).Name}. Kapitelübersicht öffnen")
        End Sub

    End Class

End Namespace
