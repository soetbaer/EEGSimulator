Option Strict On

Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Services

Namespace UI

    ''' <summary>
    ''' Hauptfenster: nur der Rahmen aus Kopfzeile, Startseite und dem gewählten Bereich.
    ''' Kurven, Regler und Lektionen gehören zum jeweiligen Bereich (<see cref="AreaPage"/>).
    ''' </summary>
    Public Class MainForm
        Inherits Form

        ''' <summary>Alle Lernbereiche in der Reihenfolge der Kopfzeile. Ein neuer Bereich wird nur hier eingetragen.</summary>
        Private ReadOnly _areas As AreaPage() = {New EegArea(), New NerveArea(), New EvokedArea()}
        Private ReadOnly _areaButtons As New List(Of FlatButton)
        Private ReadOnly _header As Panel
        Private ReadOnly _start As StartPage
        Private ReadOnly _btnHome As FlatButton = HeaderButton("Startseite", 112)
        Private ReadOnly _tips As New ToolTip() With {.AutoPopDelay = 15000, .InitialDelay = 400}
        Private _current As AreaPage

        Public Sub New()
            SuspendLayout()
            AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            AutoScaleMode = AutoScaleMode.Dpi
            Text = $"{AppInfo.Name} – {AppInfo.Tagline}"
            Dim appIco = Theme.AppIcon()
            If appIco IsNot Nothing Then Icon = appIco
            Font = Theme.FontBase
            BackColor = Theme.AppBack
            Size = New Size(1500, 920)
            MinimumSize = New Size(1180, 660)
            StartPosition = FormStartPosition.CenterScreen
            WindowState = FormWindowState.Maximized
            KeyPreview = True

            _header = BuildHeader()
            For Each area In _areas
                area.Dock = DockStyle.Fill
                Controls.Add(area)
            Next
            Controls.Add(_header)
            ShowArea(_areas(0))

            ResumeLayout(False)
            PerformLayout()

            ' Startseite unter der Kopfzeile, bis ein Bereich gewählt ist (abschaltbar).
            ' Sie bleibt bestehen und wird nur ein- und ausgeblendet, damit die Bildschirmskalierung stimmt.
            _start = New StartPage(_areas) With {.Dock = DockStyle.Fill, .Visible = False}
            AddHandler _start.AreaChosen, AddressOf OnAreaChosen
            Controls.Add(_start)
            _start.BringToFront()
            If AppSettings.ShowStartPage Then ShowStartPage()
        End Sub

        Private Function BuildHeader() As Panel
            Dim header As New Panel With {.Dock = DockStyle.Top, .Height = 64, .BackColor = Theme.HeaderBack}

            Dim nav As New FlowLayoutPanel With {.Dock = DockStyle.Left, .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False,
                                                 .AutoSize = True, .Padding = New Padding(14, 0, 0, 0), .BackColor = Theme.HeaderBack}
            nav.Controls.Add(New LogoMark With {.Size = New Size(44, 64), .Margin = New Padding(0)})
            nav.Controls.Add(New Label With {.Text = AppInfo.Name, .Font = Theme.FontAppTitle, .ForeColor = Theme.HeaderText, .AutoSize = True,
                                             .Margin = New Padding(4, 16, 28, 0)})
            AddHandler _btnHome.Click, Sub() ShowStartPage()
            nav.Controls.Add(_btnHome)
            For Each area In _areas
                Dim target = area
                Dim b = HeaderButton(area.Title, Math.Max(96, 40 + 9 * area.Title.Length))
                b.AccessibleRole = AccessibleRole.PageTab
                AddHandler b.Click, Sub() SwitchTo(target)
                _areaButtons.Add(b)
                nav.Controls.Add(b)
            Next

            Dim side As New FlowLayoutPanel With {.Dock = DockStyle.Right, .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False,
                                                  .AutoSize = True, .Padding = New Padding(0, 0, 10, 0), .BackColor = Theme.HeaderBack}
            Dim btnInfo = HeaderButton("Info", 72)
            btnInfo.AccessibleName = "Info über NeuroSim: Quellen, Haftungsausschluss, Lizenz, Updates"
            _tips.SetToolTip(btnInfo, "Über NeuroSim: Entwickler, Quellen, Haftungsausschluss, Lizenz und Updates (F1)")
            AddHandler btnInfo.Click, Sub() ShowInfo()
            side.Controls.Add(btnInfo)

            header.Controls.Add(nav)
            header.Controls.Add(side)
            Return header
        End Function

        Private Shared Function HeaderButton(text As String, width As Integer) As FlatButton
            Dim b As New FlatButton With {.Text = text, .Font = Theme.FontBold, .Size = New Size(width, 38), .Margin = New Padding(0, 13, 6, 0)}
            b.SetColors(Theme.HeaderBack, Theme.HeaderText)
            Return b
        End Function

        ''' <summary>Zeigt einen Bereich; der bisherige hält seine Kurven an.</summary>
        Private Sub ShowArea(area As AreaPage)
            If _current IsNot Nothing AndAlso _current IsNot area Then _current.Pause()
            _current = area
            For Each a In _areas
                a.Visible = (a Is area)
            Next
            MarkHeader(_areaButtons(Array.IndexOf(_areas, area)))
            area.BringToFront()
        End Sub

        ''' <summary>Hebt in der Kopfzeile hervor, was gerade zu sehen ist.</summary>
        Private Sub MarkHeader(shown As FlatButton)
            For Each b In _areaButtons.Append(_btnHome)
                b.SetColors(If(b Is shown, Theme.Accent, Theme.HeaderBack), Theme.HeaderText)
                b.AccessibleDescription = If(b Is shown, "ausgewählt", "")
            Next
        End Sub

        ''' <summary>Wechsel über die Kopfzeile: Der Bereich zeigt sich so, wie er verlassen wurde.</summary>
        Private Sub SwitchTo(area As AreaPage)
            Dim fromStart = _start.Visible
            ShowArea(area)
            _start.Visible = False
            If fromStart Then CheckForUpdatesOnStart()
        End Sub

        Private Sub ShowStartPage()
            _current.Pause()
            _start.RefreshState()
            _start.Visible = True
            _start.BringToFront()
            ' verdeckte Bedienelemente sollen mit der Tabulatortaste nicht erreichbar sein
            _current.Visible = False
            MarkHeader(_btnHome)
            If IsHandleCreated Then _start.FocusDefault()
        End Sub

        ''' <summary>Schließt die Startseite und öffnet den gewählten Bereich.</summary>
        Private Sub OnAreaChosen(area As AreaPage, lessonMode As Boolean)
            ShowArea(area)
            area.Open(lessonMode)
            _start.Visible = False
            CheckForUpdatesOnStart()
        End Sub

        Private Sub ShowInfo()
            Using dlg As New AboutForm()
                dlg.ShowDialog(Me)
            End Using
            ' Schalter der Startseite können im Info-Dialog umgestellt worden sein
            If _start.Visible Then _start.RefreshState()
        End Sub

        ''' <summary>Nach dem ersten Anzeigen: Reste eines Updates wegräumen, dann Startseite zeigen oder still nach einer neuen Version suchen.</summary>
        Protected Overrides Sub OnShown(e As EventArgs)
            MyBase.OnShown(e)
            Updater.CleanupOldVersion()
            If _start.Visible Then
                ' Die Update-Suche wartet, bis auf der Startseite ein Bereich gewählt ist:
                ' dort wird sie erst ein- oder ausgeschaltet.
                _start.FocusDefault()
                Return
            End If
            CheckForUpdatesOnStart()
        End Sub

        ''' <summary>Sucht still nach einer neuen Version, wenn der Benutzer das eingeschaltet hat (höchstens einmal am Tag).</summary>
        Private Async Sub CheckForUpdatesOnStart()
            ' ohne Zustimmung (Startseite oder Info-Dialog) keine Anfrage an GitHub
            If Updater.DisabledByAdministrator Then Return
            If Not AppSettings.AutoUpdateCheck OrElse Not AppSettings.UpdateCheckDueToday Then Return
            Try
                Dim info = Await Updater.CheckAsync()
                AppSettings.MarkUpdateChecked()
                If info IsNot Nothing AndAlso info.IsNewer AndAlso Not IsDisposed Then UpdatePrompt.ShowFor(Me, info)
            Catch
                ' kein Netz oder GitHub nicht erreichbar: beim Start nicht stören
            End Try
        End Sub

        Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
            If keyData = Keys.F1 Then
                ShowInfo()
                Return True
            End If
            ' Auf der Startseite wirken die Tastenkürzel der Bereiche nicht
            If Not _start.Visible AndAlso _current.HandleKey(keyData, ActiveControl) Then Return True
            Return MyBase.ProcessCmdKey(msg, keyData)
        End Function

        Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
            _current.Pause()
            MyBase.OnFormClosed(e)
        End Sub

    End Class

End Namespace
