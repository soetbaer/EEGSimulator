Option Strict On

Imports System.Diagnostics
Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Services

Namespace UI

    ''' <summary>
    ''' Startseite beim Programmstart: je Lernbereich eine Karte, alle nebeneinander.
    ''' Darunter, immer sichtbar, die Schalter für Update-Suche und Startseite.
    ''' Liegt unter der Kopfzeile, bis ein Bereich gewählt ist.
    ''' </summary>
    ''' <remarks>
    ''' Die Karten rücken in niedrigen Fenstern zusammen (kleinere Kurve, engere Abstände). Erst wenn auch
    ''' das nicht reicht, wird gescrollt. Die Leiste mit den Schaltern bleibt dabei immer stehen.
    ''' </remarks>
    Public Class StartPage
        Inherits Panel

        ''' <summary>Der Benutzer hat einen Bereich gewählt (lessonMode: True = Lektionen, False = Simulator).</summary>
        Public Event AreaChosen(area As AreaPage, lessonMode As Boolean)

        ' Maße bei 100 % Bildschirmskalierung
        Private Const MaxWidth As Integer = 1080
        Private Const MinWidth As Integer = 780
        Private Const SideMargin As Integer = 24
        Private Const Gap As Integer = 20
        ' Text neben einem Schalter beginnt hier (Breite des Schalters + Abstand, siehe ToggleSwitch)
        Private Const ToggleTextIndent As Integer = 50

        Private ReadOnly _page As New Panel()
        Private ReadOnly _title As New Label()
        Private ReadOnly _intro As New Label()
        Private ReadOnly _cards As New List(Of StartCard)
        Private ReadOnly _settings As New Panel()
        Private ReadOnly _footer As New LinkLabel()
        Private ReadOnly _tglUpdate As New ToggleSwitch()
        Private ReadOnly _tglShow As New ToggleSwitch()
        Private ReadOnly _hintUpdate As New Label()
        Private ReadOnly _hintShow As New Label()
        Private ReadOnly _tips As New ToolTip() With {.AutoPopDelay = 15000, .InitialDelay = 400}

        Public Sub New(areas As IReadOnlyList(Of AreaPage))
            BackColor = Theme.AppBack
            Font = Theme.FontBase

            _page.Dock = DockStyle.Fill
            _page.AutoScroll = True
            _page.BackColor = Theme.AppBack
            SetupLabel(_title, "Was möchten Sie üben?", New Font("Segoe UI Semibold", 20.0F), Theme.TextDark)
            SetupLabel(_intro, "Lernen Sie Neurophysiologie an simulierten Kurven, ohne Risiko und ohne Patientendaten.", Theme.FontBase, Theme.TextMuted)
            _page.Controls.Add(_title)
            _page.Controls.Add(_intro)
            For Each area In areas
                Dim target = area
                Dim card As New StartCard(area)
                AddHandler card.Chosen, Sub(lessonMode) RaiseEvent AreaChosen(target, lessonMode)
                _cards.Add(card)
                _page.Controls.Add(card)
            Next

            BuildSettings()
            Controls.Add(_page)
            Controls.Add(_settings)
            ' auch wenn nur eine Bildlaufleiste erscheint und die Fläche dadurch schmaler wird
            AddHandler _page.ClientSizeChanged, Sub() PlaceCards()
        End Sub

        ''' <summary>Setzt den Fokus auf die Lektionen des zuletzt besuchten Bereichs, damit Enter dort weitermacht.</summary>
        Public Sub FocusDefault(area As AreaPage)
            _cards.First(Function(c) c.Area Is area).FocusLessons()
        End Sub

        ''' <summary>Vor jedem Anzeigen: Lernstand auf den Schaltflächen und Schalterstellungen (auch im Info-Dialog änderbar).</summary>
        Public Sub RefreshState()
            For Each c In _cards
                c.RefreshState()
            Next
            _tglUpdate.Checked = AppSettings.AutoUpdateCheck AndAlso Not Updater.DisabledByAdministrator
            _tglShow.Checked = AppSettings.ShowStartPage
        End Sub

        ''' <summary>Leiste am unteren Rand: zwei Schalter nebeneinander, darunter Version, Hinweis und der freiwillige Ko-fi-Link.</summary>
        Private Sub BuildSettings()
            _settings.Dock = DockStyle.Bottom
            _settings.BackColor = Theme.Card
            AddHandler _settings.Paint, Sub(s, e)
                                            Using p As New Pen(Theme.Border)
                                                e.Graphics.DrawLine(p, 0, 0, _settings.Width, 0)
                                            End Using
                                        End Sub

            Dim locked = Updater.DisabledByAdministrator
            _tglUpdate.Text = "Beim Start nach Updates suchen"
            _tglUpdate.Font = Theme.FontBold
            _tglUpdate.Checked = AppSettings.AutoUpdateCheck AndAlso Not locked
            _tglUpdate.Enabled = Not locked
            AddHandler _tglUpdate.CheckedChanged, Sub() AppSettings.AutoUpdateCheck = _tglUpdate.Checked
            _tips.SetToolTip(_tglUpdate, "Dazu wird höchstens einmal am Tag die neueste Versionsnummer bei GitHub abgefragt." & vbCrLf &
                                         "GitHub sieht dabei technisch bedingt die IP-Adresse dieses Rechners. Nutzungsdaten werden nicht übertragen.")
            SetupLabel(_hintUpdate, If(locked, "Vom Administrator abgeschaltet.",
                                       "Höchstens einmal am Tag bei GitHub. Es werden keine Nutzungsdaten übertragen."), Theme.FontSmall, Theme.TextMuted)

            _tglShow.Text = "Startseite beim Start anzeigen"
            _tglShow.Font = Theme.FontBold
            _tglShow.Checked = AppSettings.ShowStartPage
            AddHandler _tglShow.CheckedChanged, Sub() AppSettings.ShowStartPage = _tglShow.Checked
            SetupLabel(_hintShow, "Aus: NeuroSim öffnet direkt die letzte Lektion. Wieder einschalten im Info-Dialog (F1).", Theme.FontSmall, Theme.TextMuted)

            Const supportText As String = "Unterstützen"
            _footer.Text = $"{AppInfo.Name} {AppInfo.VersionText}  ·  © {AppInfo.CopyrightYear} {AppInfo.Developer}  ·  Nur für die Aus- und Weiterbildung, kein Medizinprodukt  ·  {supportText}"
            _footer.LinkArea = New LinkArea(_footer.Text.Length - supportText.Length, supportText.Length)
            _footer.LinkColor = Theme.AccentDark
            _footer.ActiveLinkColor = Theme.Accent
            _footer.LinkBehavior = LinkBehavior.HoverUnderline
            _footer.AccessibleName = $"{AppInfo.Name} unterstützen (Ko-fi, freiwillig)"
            AddHandler _footer.LinkClicked, Sub() AboutForm.OpenUrl(AppInfo.SupportUrl)
            _tips.SetToolTip(_footer, $"Freiwillig: {AppInfo.Name} über Ko-fi unterstützen. Öffnet {AppInfo.SupportUrl} im Browser.")
            _footer.Font = Theme.FontSmall
            _footer.ForeColor = Theme.TextMuted
            _footer.BackColor = Theme.Card

            _settings.Controls.AddRange({_tglUpdate, _hintUpdate, _tglShow, _hintShow, _footer})
        End Sub

        ''' <summary>Breite des Inhalts und linker Rand, für Karten und Schalter gleich.</summary>
        Private Function ContentSpan(available As Integer) As (Left As Integer, Width As Integer)
            Dim wide = Math.Max(Px(MinWidth), Math.Min(Px(MaxWidth), available - 2 * Px(SideMargin)))
            Return (Math.Max(Px(SideMargin), (available - wide) \ 2), wide)
        End Function

        Private _placing As Boolean

        Private Sub PlaceCards()
            If _placing OrElse _cards.Count = 0 OrElse _page.ClientSize.Height < 1 Then Return
            _placing = True
            Dim span = ContentSpan(_page.ClientSize.Width)
            Dim cardWidth = (span.Width - (_cards.Count - 1) * Px(Gap)) \ _cards.Count
            Dim titleSize = _title.GetPreferredSize(New Size(span.Width, 0))
            Dim introSize = _intro.GetPreferredSize(New Size(span.Width, 0))
            Dim headHeight = titleSize.Height + introSize.Height + Px(Gap)

            ' Kurve so hoch, wie der Platz es zulässt
            Dim fixedHeight = _cards.Max(Function(c) c.HeightWithoutCurve(cardWidth))
            Dim margin = Px(16)
            Dim curve = Math.Max(Px(44), Math.Min(Px(88), _page.ClientSize.Height - headHeight - fixedHeight - 2 * margin))
            Dim total = headHeight + fixedHeight + curve
            Dim top = Math.Max(margin, (_page.ClientSize.Height - total) \ 2)

            Dim offset = _page.AutoScrollPosition
            _title.SetBounds(span.Left + offset.X, top + offset.Y, span.Width, titleSize.Height)
            _intro.SetBounds(span.Left + Px(2) + offset.X, top + titleSize.Height + offset.Y, span.Width, introSize.Height)
            For i = 0 To _cards.Count - 1
                _cards(i).CurveHeight = curve
                _cards(i).SetBounds(span.Left + i * (cardWidth + Px(Gap)) + offset.X, top + headHeight + offset.Y, cardWidth, fixedHeight + curve)
            Next
            ' nur scrollen, wenn es wirklich nicht passt; sonst bleiben Bildlaufleisten aus dem ersten Aufbau stehen
            Dim min As New Size(Px(MinWidth) + 2 * Px(SideMargin), total + 2 * margin)
            If min.Width <= Width AndAlso min.Height <= Height - _settings.Height Then min = Size.Empty
            If _page.AutoScrollMinSize <> min Then _page.AutoScrollMinSize = min
            _page.AutoScroll = Not min.IsEmpty
            _placing = False
        End Sub

        ''' <summary>
        ''' Ordnet die Leiste unten an. Rechnet mit der Breite der ganzen Seite: Die Höhe muss feststehen, bevor die Leiste
        ''' angedockt wird. Sonst rutscht bei zweizeiligen Hinweisen die letzte Zeile aus dem Fenster.
        ''' </summary>
        Private Sub PlaceSettings()
            Dim span = ContentSpan(ClientSize.Width)
            Dim half = (span.Width - Px(Gap)) \ 2
            Dim indent = Px(ToggleTextIndent)
            Dim y = Px(10)
            Dim toggleHeight = Px(28)
            Dim hintHeight = Math.Max(_hintUpdate.GetPreferredSize(New Size(half - indent, 0)).Height,
                                      _hintShow.GetPreferredSize(New Size(half - indent, 0)).Height)
            Dim x = span.Left
            For Each pair In {(_tglUpdate, _hintUpdate), (_tglShow, _hintShow)}
                pair.Item1.SetBounds(x, y, half, toggleHeight)
                pair.Item2.SetBounds(x + indent, y + toggleHeight, half - indent, hintHeight)
                x += half + Px(Gap)
            Next
            y += toggleHeight + hintHeight + Px(10)
            Dim footerHeight = _footer.GetPreferredSize(New Size(span.Width, 0)).Height
            _footer.SetBounds(span.Left, y, span.Width, footerHeight)
            Dim all = y + footerHeight + Px(8)
            If _settings.Height <> all Then _settings.Height = all
        End Sub

        Protected Overrides Sub OnLayout(e As LayoutEventArgs)
            PlaceSettings()
            MyBase.OnLayout(e)
            PlaceCards()
        End Sub

        Private Function Px(value As Integer) As Integer
            Return CInt(value * DeviceDpi / 96.0F)
        End Function

        Private Shared Sub SetupLabel(l As Label, text As String, font As Font, color As Color)
            l.Text = text
            l.Font = font
            l.ForeColor = color
            l.AutoSize = False
            l.UseMnemonic = False
        End Sub

    End Class

    ''' <summary>
    ''' Karte eines Lernbereichs auf der Startseite: Beispielkurve, Name, Inhalt, Umfang und die beiden Wege hinein.
    ''' Die Schaltflächen stehen am unteren Rand, damit sie auf allen Karten auf einer Höhe liegen.
    ''' Fährt die Maus auf die Karte, bewegt sich die Kurve einmal: Das EEG läuft durch, eine Reizantwort wird neu ausgelöst.
    ''' </summary>
    Friend Class StartCard
        Inherits Panel

        ''' <summary>Gewählter Weg (True = Lektionen, False = Simulator).</summary>
        Public Event Chosen(lessonMode As Boolean)

        Private Const Inset As Integer = 18
        Private Const ButtonHeight As Integer = 38
        ''' <summary>Laufendes Signal: ms je Kartenbreite (halbe Geschwindigkeit, eine Karte zeigt eine Sekunde EEG).</summary>
        Private Const ScrollMs As Integer = 2000
        ''' <summary>Reizantwort: Dauer des Aufbaus in ms, stark verlangsamt.</summary>
        Private Const ResponseMs As Integer = 1500
        Private Const StimulusMs As Integer = 450

        Private ReadOnly _area As AreaPage
        Public ReadOnly Property Area As AreaPage
            Get
                Return _area
            End Get
        End Property
        Private Const CurvePoints As Integer = 220
        Private ReadOnly _curve As Single()
        Private ReadOnly _timer As New System.Windows.Forms.Timer() With {.Interval = 15}
        Private ReadOnly _clock As New Stopwatch()
        Private _hovered As Boolean
        Private ReadOnly _name As New Label()
        Private ReadOnly _summary As New Label()
        Private ReadOnly _extent As New Label()
        Private ReadOnly _btnLessons As FlatButton = FlatButton.Primary("Mit Lektion 1 beginnen")
        Private ReadOnly _btnFree As FlatButton = FlatButton.Secondary("Freier Simulator")

        ''' <summary>Höhe der Beispielkurve in Bildpunkten.</summary>
        Public Property CurveHeight As Integer = 80

        Public Sub New(area As AreaPage)
            _area = area
            _curve = area.PreviewCurve(CurvePoints)
            DoubleBuffered = True
            ResizeRedraw = True
            ' Die Ecken außerhalb der Rundung füllt OnPaintBackground mit der Farbe der Seite
            BackColor = Theme.Card

            _name.Text = area.Title
            _name.Font = Theme.FontTitle
            _name.ForeColor = Theme.TextDark
            _summary.Text = area.Summary
            _summary.Font = Theme.FontBase
            _summary.ForeColor = Theme.TextMuted
            _extent.Text = $"{area.LessonCount} Lektionen in {area.ChapterCount} Kapiteln"
            _extent.Font = Theme.FontSmall
            _extent.ForeColor = Theme.TextMuted

            _btnLessons.AccessibleDescription = $"{area.Title}: geführte Lektionen, Schritt für Schritt"
            AddHandler _btnLessons.Click, Sub() RaiseEvent Chosen(True)
            _btnFree.AccessibleDescription = $"{area.Title}: alle Regler frei, mit laufender Erklärung"
            AddHandler _btnFree.Click, Sub() RaiseEvent Chosen(False)
            Controls.AddRange({_name, _summary, _extent, _btnLessons, _btnFree})

            ' Beschriftungen und Schaltflächen gehören zur Karte: Der Wechsel dorthin zählt nicht als Verlassen
            For Each c In Controls.Cast(Of Control)().Append(Me)
                AddHandler c.MouseEnter, Sub() UpdateHover()
                AddHandler c.MouseLeave, Sub() UpdateHover()
            Next
            AddHandler _timer.Tick, Sub() ShowProgress()
        End Sub

        Private Sub UpdateHover()
            Dim inside = ClientRectangle.Contains(PointToClient(MousePosition))
            If inside AndAlso Not _hovered AndAlso Not _clock.IsRunning AndAlso Motion.Allowed Then
                _clock.Restart()
                _timer.Start()
            End If
            _hovered = inside
        End Sub

        Private Sub ShowProgress()
            If _clock.ElapsedMilliseconds >= If(_area.PreviewWidths > 1, ScrollMs * _area.PreviewWidths, ResponseMs) Then StopRun()
            Invalidate(New Rectangle(0, 0, Width, Px(Inset) + CurveHeight + Px(8)))
        End Sub

        Private Sub StopRun()
            _timer.Stop()
            _clock.Reset()
        End Sub

        ''' <summary>Beim Verlassen der Startseite anhalten, damit die Kurve danach wieder in Ruhe steht.</summary>
        Protected Overrides Sub OnVisibleChanged(e As EventArgs)
            MyBase.OnVisibleChanged(e)
            If Visible Then Return
            StopRun()
            _hovered = False
        End Sub

        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing Then _timer.Dispose()
            MyBase.Dispose(disposing)
        End Sub

        Public Sub FocusLessons()
            _btnLessons.Focus()
        End Sub

        Public Sub RefreshState()
            _btnLessons.Text = If(_area.LessonIndex = 0, "Mit Lektion 1 beginnen", $"Weiter mit {_area.LessonLabel}")
        End Sub

        ''' <summary>Platzbedarf bei dieser Breite, ohne die Kurve.</summary>
        Public Function HeightWithoutCurve(width As Integer) As Integer
            Dim room As New Size(width - 2 * Px(Inset), 0)
            Return Px(Inset) + Px(10) + _name.GetPreferredSize(room).Height + Px(4) + _summary.GetPreferredSize(room).Height +
                   Px(6) + _extent.GetPreferredSize(room).Height + Px(14) + 2 * Px(ButtonHeight) + Px(8) + Px(Inset)
        End Function

        Protected Overrides Sub OnLayout(e As LayoutEventArgs)
            MyBase.OnLayout(e)
            Dim x = Px(Inset), wide = Width - 2 * x
            If wide < 1 Then Return
            Dim room As New Size(wide, 0)
            Dim y = x + CurveHeight + Px(10)
            For Each entry In {(Label:=_name, Space:=4), (Label:=_summary, Space:=6), (Label:=_extent, Space:=0)}
                Dim h = entry.Label.GetPreferredSize(room).Height
                entry.Label.SetBounds(x, y, wide, h)
                y += h + Px(entry.Space)
            Next
            Dim buttonTop = Height - x - Px(ButtonHeight)
            _btnFree.SetBounds(x, buttonTop, wide, Px(ButtonHeight))
            _btnLessons.SetBounds(x, buttonTop - Px(8) - Px(ButtonHeight), wide, Px(ButtonHeight))
        End Sub

        Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
            Dim g = e.Graphics
            Dim sc = DeviceDpi / 96.0F
            g.Clear(Theme.AppBack)
            g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            Using path = Theme.RoundRect(New RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F), 12 * sc), b As New SolidBrush(BackColor), p As New Pen(Theme.Border)
                g.FillPath(b, path)
                g.DrawPath(p, path)
            End Using

            g.SetClip(New RectangleF(Px(Inset) - sc, 0, Width - 2 * Px(Inset) + 2 * sc, Height))
            Using p As New Pen(Theme.Accent, 2 * sc) With {.LineJoin = Drawing2D.LineJoin.Round}
                If Not _clock.IsRunning Then
                    g.DrawLines(p, CurveFrom(0))
                ElseIf _area.PreviewWidths > 1 Then
                    g.DrawLines(p, CurveFrom(_clock.ElapsedMilliseconds / CSng(ScrollMs) * CurvePoints))
                Else
                    DrawResponse(g, p, sc)
                End If
            End Using
            g.ResetClip()
        End Sub

        ''' <summary>Sichtbarer Ausschnitt der Kurve ab diesem Punkt (auch zwischen zwei Punkten), am Ende geht es vorn weiter.</summary>
        Private Function CurveFrom(start As Single) As PointF()
            Dim first = CInt(Math.Floor(start)), part = start - first
            Dim mid = Px(Inset) + CurveHeight / 2.0F, amp = CurveHeight * 0.45F
            Dim stepX = (Width - 2.0F * Px(Inset)) / (CurvePoints - 1)
            Return Enumerable.Range(0, CurvePoints + If(part > 0, 1, 0)).
                Select(Function(i) New PointF(Px(Inset) + (i - part) * stepX, mid - _curve((first + i) Mod _curve.Length) * amp)).ToArray()
        End Function

        ''' <summary>Reiz am linken Rand, danach baut sich die Antwort von links nach rechts auf. Die alte Kurve bleibt blass stehen.</summary>
        Private Sub DrawResponse(g As Graphics, p As Pen, sc As Single)
            Dim points = CurveFrom(0)
            Using pale As New Pen(Theme.GridMajor, 1.5F * sc) With {.LineJoin = Drawing2D.LineJoin.Round}
                g.DrawLines(pale, points)
            End Using
            Dim shown = Math.Min(points.Length, CInt(_clock.ElapsedMilliseconds * points.Length \ ResponseMs) + 2)
            g.DrawLines(p, points.Take(shown).ToArray())
            Dim head = points(shown - 1)
            Using b As New SolidBrush(Theme.Accent)
                g.FillEllipse(b, head.X - 4 * sc, head.Y - 4 * sc, 8 * sc, 8 * sc)
            End Using

            Dim fade = 1 - _clock.ElapsedMilliseconds / CSng(StimulusMs)
            If fade <= 0 Then Return
            Dim x = Px(Inset) + 10 * sc, y = Px(Inset) * 0.4F
            Dim bolt = {(4, 0), (-5, 13), (0, 13), (-3, 24), (7, 9), (1, 9)}.Select(Function(q) New PointF(x + q.Item1 * sc, y + q.Item2 * sc)).ToArray()
            Using b As New SolidBrush(Color.FromArgb(CInt(255 * Math.Min(1, fade * 2)), Theme.TipAccent))
                g.FillPolygon(b, bolt)
            End Using
        End Sub

        Private Function Px(value As Integer) As Integer
            Return CInt(value * DeviceDpi / 96.0F)
        End Function

    End Class

End Namespace
