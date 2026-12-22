Option Strict On

Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Services

Namespace UI

    ''' <summary>
    ''' Startseite beim Programmstart: sagt in wenigen Zeilen, worum es geht, und zeigt je Lernbereich eine Karte.
    ''' Hier wird auch die automatische Update-Suche ein- oder ausgeschaltet.
    ''' Liegt als Fläche über dem ganzen Fenster, bis ein Bereich gewählt ist.
    ''' </summary>
    ''' <remarks>
    ''' Gestaltung: eine klare Hauptaktion (gefüllt) und eine Nebenaktion (getönt), Abstände im 8er-Raster,
    ''' alle Texte linksbündig an einer Kante, Schaltflächen mindestens 44 px hoch, beide Einstellungen als
    ''' Schalter, die den eingeschalteten Zustand beschreiben. Alle Texte wachsen in der Höhe mit, damit bei
    ''' großer Bildschirmskalierung nichts abgeschnitten wird.
    ''' </remarks>
    Public Class StartPage
        Inherits Panel

        ''' <summary>Der Benutzer hat einen Bereich gewählt (lessonMode: True = Lektionen, False = Simulator).</summary>
        Public Event AreaChosen(area As AreaPage, lessonMode As Boolean)

        Private Const CardWidth As Integer = 752
        Private Const PadX As Integer = 40
        Private Const Inner As Integer = CardWidth - 2 * PadX
        Private Const Gap As Integer = 16
        ' Text neben einem Schalter beginnt hier (Breite des Schalters + Abstand, siehe ToggleSwitch)
        Private Const ToggleTextIndent As Integer = 52

        Private ReadOnly _card As New Panel()
        Private ReadOnly _flow As New FlowLayoutPanel()
        Private ReadOnly _footer As New LinkLabel()
        Private ReadOnly _tglUpdate As New ToggleSwitch()
        Private ReadOnly _tglShow As New ToggleSwitch()
        Private ReadOnly _tips As New ToolTip() With {.AutoPopDelay = 15000, .InitialDelay = 400}
        Private ReadOnly _lessonButtons As New List(Of (Area As AreaPage, Button As Button))

        Public Sub New(areas As IReadOnlyList(Of AreaPage))
            ' Nicht angedockt, sondern über die ganze Fläche verankert: So liegt die Seite auch
            ' über Kopfzeile und Seitenleisten (angedockte Flächen teilen sich sonst den Platz).
            Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
            BackColor = Theme.AppBack
            AutoScroll = True
            Font = Theme.FontBase

            _card.BackColor = Theme.Card
            _card.Padding = New Padding(PadX, 32, PadX, 32)
            _card.AutoSize = True
            _card.AutoSizeMode = AutoSizeMode.GrowAndShrink
            AddHandler _card.Paint, Sub(s, e)
                                        Using p As New Pen(Theme.Border)
                                            e.Graphics.DrawRectangle(p, 0, 0, _card.Width - 1, _card.Height - 1)
                                        End Using
                                    End Sub

            _flow.FlowDirection = FlowDirection.TopDown
            _flow.WrapContents = False
            _flow.AutoSize = True
            _flow.AutoSizeMode = AutoSizeMode.GrowAndShrink
            _flow.BackColor = Theme.Card
            _flow.Margin = New Padding(0)
            _flow.Location = New Point(PadX, 32)
            ' hält die Karte auf voller Breite, auch wenn kein Inhalt so breit ist
            _flow.Controls.Add(New Panel With {.Size = New Size(Inner, 0), .Margin = New Padding(0)})

            ' ---- Kopf: Logo, Name, eine Zeile Erklärung ----
            Dim head As New TableLayoutPanel With {.ColumnCount = 2, .RowCount = 2, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                                                   .Margin = New Padding(0, 0, 0, 24), .BackColor = Theme.Card}
            head.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 80))
            head.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
            Dim logo As New LogoMark With {.BackColor = Theme.Card, .Size = New Size(64, 64), .Margin = New Padding(0, 0, 16, 0)}
            head.Controls.Add(logo, 0, 0)
            head.SetRowSpan(logo, 2)
            head.Controls.Add(New Label With {.Text = $"Willkommen bei {AppInfo.Name}", .Font = New Font("Segoe UI Semibold", 22.0F), .ForeColor = Theme.TextDark,
                                              .AutoSize = True, .Margin = New Padding(0)}, 1, 0)
            head.Controls.Add(New Label With {
                .Text = "Lernen Sie Neurophysiologie an simulierten Kurven – ohne Risiko und ohne Patientendaten.",
                .Font = Theme.FontBase, .ForeColor = Theme.TextMuted, .AutoSize = True, .MaximumSize = New Size(Inner - 80, 0),
                .Margin = New Padding(2, 4, 0, 0)}, 1, 1)
            _flow.Controls.Add(head)

            ' ---- Eine Karte je Lernbereich ----
            _flow.Controls.Add(New Label With {.Text = "Was möchten Sie üben?", .Font = Theme.FontHeading, .ForeColor = Theme.TextDark,
                                               .AutoSize = True, .Margin = New Padding(0, 0, 0, 8)})
            For Each area In areas
                _flow.Controls.Add(AreaCard(area))
            Next
            _flow.Controls.Add(New Panel With {.Size = New Size(Inner, 16), .Margin = New Padding(0)})

            ' ---- Einstellungen: zwei Schalter ----
            _flow.Controls.Add(New Panel With {.Size = New Size(Inner, 1), .BackColor = Theme.Border, .Margin = New Padding(0, 0, 0, Gap)})

            Dim locked = Updater.DisabledByAdministrator
            SetupToggle(_tglUpdate, "Beim Start nach Updates suchen")
            _tglUpdate.Checked = AppSettings.AutoUpdateCheck AndAlso Not locked
            _tglUpdate.Enabled = Not locked
            AddHandler _tglUpdate.CheckedChanged, Sub() AppSettings.AutoUpdateCheck = _tglUpdate.Checked
            _flow.Controls.Add(_tglUpdate)
            _flow.Controls.Add(ToggleHint(If(locked, "Vom Administrator abgeschaltet.",
                                                 "Höchstens einmal am Tag bei GitHub. Es werden keine Nutzungsdaten übertragen.")))
            _tips.SetToolTip(_tglUpdate, "Dazu wird höchstens einmal am Tag die neueste Versionsnummer bei GitHub abgefragt." & vbCrLf &
                                         "GitHub sieht dabei technisch bedingt die IP-Adresse dieses Rechners. Nutzungsdaten werden nicht übertragen.")

            SetupToggle(_tglShow, "Startseite beim Start anzeigen")
            _tglShow.Checked = AppSettings.ShowStartPage
            AddHandler _tglShow.CheckedChanged, Sub() AppSettings.ShowStartPage = _tglShow.Checked
            _flow.Controls.Add(_tglShow)
            Dim lastHint = ToggleHint("Aus: NeuroSim öffnet direkt Lektion 1. Wieder einschalten im Info-Dialog (F1).")
            lastHint.Margin = New Padding(ToggleTextIndent, 0, 0, 0)
            _flow.Controls.Add(lastHint)

            _card.Controls.Add(_flow)
            Controls.Add(_card)

            ' ---- Fußzeile unten links: Version, Hinweis und dezenter, freiwilliger Ko-fi-Link (öffnet nur den Browser) ----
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
            _footer.BackColor = Theme.AppBack
            _footer.AutoSize = True
            Controls.Add(_footer)

            AddHandler Me.Resize, Sub() PlaceContent()
            AddHandler _card.SizeChanged, Sub() PlaceContent()
            AddHandler _footer.SizeChanged, Sub() PlaceContent()
        End Sub

        ''' <summary>Setzt den Fokus auf die Lektionen des ersten Bereichs, damit Enter direkt startet.</summary>
        Public Sub FocusDefault()
            _lessonButtons(0).Button.Focus()
        End Sub

        ''' <summary>Vor jedem Anzeigen: Lernstand auf den Schaltflächen und Schalterstellungen (auch im Info-Dialog änderbar).</summary>
        Public Sub RefreshState()
            For Each entry In _lessonButtons
                entry.Button.Text = If(entry.Area.LessonIndex = 0, "Mit Lektion 1 beginnen", $"Weiter mit Lektion {entry.Area.LessonIndex + 1}")
            Next
            _tglUpdate.Checked = AppSettings.AutoUpdateCheck AndAlso Not Updater.DisabledByAdministrator
            _tglShow.Checked = AppSettings.ShowStartPage
        End Sub

        ''' <summary>Karte mittig, Fußzeile unten links; bei kleinem Fenster wird gescrollt.</summary>
        Private Sub PlaceContent()
            Dim margin = 16
            Dim footerSpace = _footer.Height + 2 * margin
            Dim x = Math.Max(margin, (ClientSize.Width - _card.Width) \ 2)
            Dim y = Math.Max(margin, (ClientSize.Height - footerSpace - _card.Height) \ 2)
            Dim loc As New Point(x + AutoScrollPosition.X, y + AutoScrollPosition.Y)
            If _card.Location <> loc Then _card.Location = loc
            Dim fy = Math.Max(y + _card.Height + margin, ClientSize.Height - _footer.Height - margin)
            Dim floc As New Point(margin + AutoScrollPosition.X, fy + AutoScrollPosition.Y)
            If _footer.Location <> floc Then _footer.Location = floc
            Dim min As New Size(Math.Max(_card.Width, _footer.Width) + 2 * margin, y + _card.Height + footerSpace)
            If AutoScrollMinSize <> min Then AutoScrollMinSize = min
        End Sub

        Protected Overrides Sub OnLayout(e As LayoutEventArgs)
            MyBase.OnLayout(e)
            PlaceContent()
        End Sub

        ' ---------- kleine Bau-Helfer ----------

        ''' <summary>Karte eines Bereichs: Name, Inhalt und Umfang, rechts eine Beispielkurve, darunter die beiden Wege.</summary>
        Private Function AreaCard(area As AreaPage) As Control
            Const pad As Integer = 20
            Const curveWidth As Integer = 220
            Const textWidth As Integer = Inner - 2 * pad - curveWidth - Gap
            Const buttonWidth As Integer = (Inner - 2 * pad - Gap) \ 2

            Dim card As New TableLayoutPanel With {.ColumnCount = 2, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                                                   .Margin = New Padding(0, 0, 0, Gap), .Padding = New Padding(pad), .BackColor = Theme.LabelColumn}
            card.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, textWidth + Gap))
            card.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, curveWidth))
            AddHandler card.Paint, Sub(s, e)
                                       Using p As New Pen(Theme.Border)
                                           e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1)
                                       End Using
                                   End Sub

            Dim text As New FlowLayoutPanel With {.FlowDirection = FlowDirection.TopDown, .WrapContents = False, .AutoSize = True,
                                                  .AutoSizeMode = AutoSizeMode.GrowAndShrink, .Margin = New Padding(0, 0, Gap, Gap), .BackColor = card.BackColor}
            text.Controls.Add(New Label With {.Text = area.Title, .Font = Theme.FontTitle, .ForeColor = Theme.TextDark, .AutoSize = True, .Margin = New Padding(0)})
            text.Controls.Add(New Label With {.Text = area.Summary, .Font = Theme.FontBase, .ForeColor = Theme.TextDark, .AutoSize = True,
                                              .MaximumSize = New Size(textWidth, 0), .Margin = New Padding(0, 4, 0, 0)})
            text.Controls.Add(New Label With {.Text = $"{area.LessonCount} Lektionen in {area.ChapterCount} Kapiteln", .Font = Theme.FontSmall,
                                              .ForeColor = Theme.TextMuted, .AutoSize = True, .Margin = New Padding(0, 8, 0, 0)})
            card.Controls.Add(text, 0, 0)

            Dim curve = area.PreviewCurve(curveWidth)
            Dim preview As New Panel With {.Dock = DockStyle.Fill, .Margin = New Padding(0, 0, 0, Gap), .BackColor = card.BackColor}
            AddHandler preview.Paint, Sub(s, e)
                                          Dim mid = preview.Height / 2.0F, amp = Math.Min(preview.Height * 0.4F, 36 * preview.DeviceDpi / 96.0F)
                                          Dim stepX = (preview.Width - 1.0F) / (curve.Length - 1)
                                          e.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                                          Using p As New Pen(Theme.Accent, 2 * preview.DeviceDpi / 96.0F)
                                              e.Graphics.DrawLines(p, curve.Select(Function(v, i) New PointF(i * stepX, mid - v * amp)).ToArray())
                                          End Using
                                      End Sub
            card.Controls.Add(preview, 1, 0)

            Dim btnLessons = MakeChoice("Mit Lektion 1 beginnen", primary:=True)
            btnLessons.Size = New Size(buttonWidth, 48)
            btnLessons.Margin = New Padding(0, 0, Gap, 0)
            btnLessons.AccessibleDescription = $"{area.Title}: geführte Lektionen, Schritt für Schritt"
            AddHandler btnLessons.Click, Sub() RaiseEvent AreaChosen(area, True)
            _lessonButtons.Add((area, btnLessons))
            Dim btnFree = MakeChoice("Freier Simulator", primary:=False)
            btnFree.Size = New Size(buttonWidth, 48)
            btnFree.Margin = New Padding(0)
            btnFree.AccessibleDescription = $"{area.Title}: alle Regler frei, mit laufender Erklärung"
            AddHandler btnFree.Click, Sub() RaiseEvent AreaChosen(area, False)
            Dim buttons As New FlowLayoutPanel With {.WrapContents = False, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                                                     .Margin = New Padding(0), .BackColor = card.BackColor}
            buttons.Controls.Add(btnLessons)
            buttons.Controls.Add(btnFree)
            card.Controls.Add(buttons, 0, 1)
            card.SetColumnSpan(buttons, 2)
            Return card
        End Function

        Private Shared Sub SetupToggle(t As ToggleSwitch, text As String)
            t.Text = text
            t.Font = Theme.FontBold
            t.Size = New Size(Inner, 32)
            t.Margin = New Padding(0)
        End Sub

        Private Shared Function ToggleHint(text As String) As Label
            Return New Label With {.Text = text, .Font = Theme.FontSmall, .ForeColor = Theme.TextMuted, .AutoSize = True,
                                   .MaximumSize = New Size(Inner - ToggleTextIndent, 0), .Margin = New Padding(ToggleTextIndent, 0, 0, Gap)}
        End Function

        Private Shared Function MakeChoice(text As String, primary As Boolean) As Button
            Dim b = If(primary, FlatButton.Primary(text), FlatButton.Secondary(text))
            b.Font = Theme.FontHeading
            Return b
        End Function

    End Class

End Namespace
