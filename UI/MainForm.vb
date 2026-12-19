Option Strict On

Imports System.Diagnostics
Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Dsp
Imports NeuroSim.Services
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    Public Class MainForm
        Inherits Form

        ' ---------- Daten ----------
        Private ReadOnly _sim As New EegSimulator()
        Private ReadOnly _lessons As List(Of Lesson) = LessonCatalog.Create()
        Private ReadOnly _edges As Double() = SpectrumAnalysis.LogEdges(SpectrumView.FMin, SpectrumView.FMax, 72)
        Private _settings As New SimSettings()
        Private _chain As FilterChain
        Private _raw As Double()()
        Private _filtered As Double()()
        Private _peaks As List(Of Integer)
        Private _ecgRemaining As Double?
        Private _lessonIndex As Integer
        Private _lessonMode As Boolean = True
        Private _suspend As Boolean
        Private _start As StartPage

        ' ---------- Steuerelemente ----------
        Private ReadOnly _eeg As New EegView()
        Private ReadOnly _spectrum As New SpectrumView()
        Private ReadOnly _info As New InfoCard()
        Private ReadOnly _cmbLesson As New ComboBox()
        Private ReadOnly _lblProgress As New Label()
        Private ReadOnly _navPanel As New TableLayoutPanel()
        Private _btnPrev As Button
        Private _btnNext As Button
        Private _btnReset As Button
        Private _btnModeLessons As FlatButton
        Private _btnModeFree As FlatButton

        Private ReadOnly _cmbLowCut As New ComboBox()
        Private ReadOnly _cmbHiCut As New ComboBox()
        Private ReadOnly _tglNotch As New ToggleSwitch()
        Private ReadOnly _tglEcg As New ToggleSwitch()
        Private ReadOnly _tglRaw As New ToggleSwitch()
        Private ReadOnly _tglRemoved As New ToggleSwitch()
        Private ReadOnly _lblSens As New Label()
        Private _btnSensMinus As Button
        Private _btnSensPlus As Button
        Private ReadOnly _partToggles As New Dictionary(Of SignalPart, ToggleSwitch)
        Private ReadOnly _imp As New ImpedanceView()
        Private ReadOnly _cmbMontage As New ComboBox()
        Private ReadOnly _lblMontage As New Label()
        Private ReadOnly _montageView As New MontageView()
        Private ReadOnly _tglBridge As New ToggleSwitch()
        Private ReadOnly _cmbProvocation As New ComboBox()
        Private ReadOnly _rightPages As New List(Of FlowLayoutPanel)
        Private ReadOnly _rightTabs As New List(Of Button)
        Private _impResetButton As Button

        Private _btnPlay As Button
        Private ReadOnly _lblTime As New Label()
        Private ReadOnly _tips As New ToolTip() With {.AutoPopDelay = 15000, .InitialDelay = 400}

        Private ReadOnly _timer As New System.Windows.Forms.Timer() With {.Interval = 15}
        Private ReadOnly _clock As New Stopwatch()
        Private _lastTick As Double
        Private _viewStart As Double

        Private Const WindowSec As Double = 10
        Private Shared ReadOnly RightTabNames As String() = {"Filter", "Verschaltung", "Impedanzen", "Signal"}
        Private Const ControlWidth As Integer = 272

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
            MinimumSize = New Size(1200, 760)
            StartPosition = FormStartPosition.CenterScreen
            WindowState = FormWindowState.Maximized
            KeyPreview = True

            Dim center = BuildCenter()
            Dim left = BuildLeft()
            Dim right = BuildRight()
            Dim header = BuildHeader()
            Controls.Add(center)
            Controls.Add(left)
            Controls.Add(right)
            Controls.Add(header)
            center.BringToFront()

            ResumeLayout(False)
            PerformLayout()

            ' Namen für Bildschirmleser
            _eeg.AccessibleName = "EEG-Kurven"
            _eeg.AccessibleDescription = "Simulierte EEG-Kurven in der gewählten Verschaltung, rechts über links, unten EKG. Klick auf einen Kanalnamen wählt ihn für die Frequenz-Ansicht. Klick auf die EKG-Kurve zeichnet das EKG größer, Rechtsklick kleiner."
            _spectrum.AccessibleName = "Frequenz-Ansicht"
            _imp.AccessibleName = "Impedanzen der Elektroden"
            _montageView.AccessibleName = "Kopfschema der Verschaltung"
            _cmbMontage.AccessibleName = "Verschaltung"
            _info.AccessibleName = "Erklärung"
            AddHandler _timer.Tick, AddressOf OnTick
            AddHandler _eeg.ChannelClicked, AddressOf OnChannelClicked
            AddHandler _eeg.EcgAmplitudeClicked, AddressOf OnEcgAmplitudeClicked

            SetMode(lessonMode:=True)

            ' Startseite über dem ganzen Fenster, bis ein Modus gewählt ist (abschaltbar)
            If AppSettings.ShowStartPage Then
                _start = New StartPage(_lessons.Count, _lessons.Select(Function(l) l.Chapter).Distinct().Count()) With {
                    .Location = Point.Empty, .Size = ClientSize}
                AddHandler _start.ModeChosen, AddressOf OnStartModeChosen
                Controls.Add(_start)
                _start.BringToFront()
            End If
        End Sub

        ' =====================================================================
        '  Aufbau der Oberfläche
        ' =====================================================================

        Private Function BuildHeader() As Control
            Dim header As New Panel With {.Dock = DockStyle.Top, .Height = 64, .BackColor = Theme.HeaderBack}

            Dim logo As New LogoMark With {.Size = New Size(44, 64), .Location = New Point(14, 0)}
            Dim title As New Label With {.Text = AppInfo.Name, .Font = Theme.FontAppTitle, .ForeColor = Theme.HeaderText,
                                         .AutoSize = True, .Location = New Point(64, 8)}
            Dim sub1 As New Label With {.Text = AppInfo.Tagline,
                                        .Font = Theme.FontSmall, .ForeColor = Theme.HeaderMuted, .AutoSize = True, .Location = New Point(66, 38)}

            Dim modes As New FlowLayoutPanel With {.Dock = DockStyle.Right, .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False,
                                                   .AutoSize = True, .Padding = New Padding(0, 13, 16, 0), .BackColor = Theme.HeaderBack}
            ' Moduswahl als ein zusammenhängender Umschalter (Segmente mit gemeinsamem Rahmen)
            Dim seg As New FlowLayoutPanel With {.FlowDirection = FlowDirection.LeftToRight, .WrapContents = False, .AutoSize = True,
                                                 .AutoSizeMode = AutoSizeMode.GrowAndShrink, .Padding = New Padding(1),
                                                 .Margin = New Padding(0), .BackColor = Theme.HeaderMuted}
            _btnModeLessons = MakeButton("Geführte Lektionen", Theme.Accent, Color.White)
            _btnModeLessons.Width = 176
            _btnModeLessons.Margin = New Padding(0, 0, 1, 0)
            _btnModeFree = MakeButton("Freier Simulator", Theme.HeaderBack, Color.White)
            _btnModeFree.Width = 160
            _btnModeFree.Margin = New Padding(0)
            _btnModeLessons.AccessibleRole = AccessibleRole.RadioButton
            _btnModeFree.AccessibleRole = AccessibleRole.RadioButton
            AddHandler _btnModeLessons.Click, Sub() SetMode(True)
            AddHandler _btnModeFree.Click, Sub() SetMode(False)
            seg.Controls.Add(_btnModeLessons)
            seg.Controls.Add(_btnModeFree)
            ' Info ist keine Moduswahl: deutlich abgesetzt, als schlichte Schaltfläche ohne Rahmen
            Dim btnInfo = MakeButton("Info", Theme.HeaderBack, Theme.HeaderText)
            btnInfo.Width = 72
            btnInfo.Height = 38
            btnInfo.Margin = New Padding(24, 0, 0, 0)
            btnInfo.AccessibleName = "Info über NeuroSim: Quellen, Haftungsausschluss, Lizenz, Updates"
            _tips.SetToolTip(btnInfo, "Über NeuroSim: Entwickler, Quellen, Haftungsausschluss, Lizenz und Updates (F1)")
            AddHandler btnInfo.Click, Sub() ShowInfo()
            modes.Controls.Add(seg)
            modes.Controls.Add(btnInfo)

            header.Controls.Add(modes)
            header.Controls.Add(logo)
            header.Controls.Add(title)
            header.Controls.Add(sub1)
            Return header
        End Function

        Private Function BuildLeft() As Control
            Dim left As New Panel With {.Dock = DockStyle.Left, .Width = 380, .BackColor = Theme.Card, .Padding = New Padding(0, 0, 1, 0)}

            ' Kapitelauswahl
            Dim top As New Panel With {.Dock = DockStyle.Top, .Height = 52, .Padding = New Padding(16, 12, 16, 6), .BackColor = Theme.Card}
            _cmbLesson.Dock = DockStyle.Fill
            _cmbLesson.DropDownStyle = ComboBoxStyle.DropDownList
            _cmbLesson.FlatStyle = FlatStyle.Standard
            _cmbLesson.Font = Theme.FontBold
            For i = 0 To _lessons.Count - 1
                _cmbLesson.Items.Add($"{i + 1}.  {_lessons(i).Title}")
            Next
            AddHandler _cmbLesson.SelectedIndexChanged, Sub()
                                                            If _suspend OrElse _cmbLesson.SelectedIndex < 0 Then Return
                                                            ApplyLesson(_cmbLesson.SelectedIndex)
                                                        End Sub
            top.Controls.Add(_cmbLesson)

            ' Navigation unten
            _navPanel.Dock = DockStyle.Bottom
            _navPanel.Height = 96
            _navPanel.ColumnCount = 3
            _navPanel.RowCount = 2
            _navPanel.Padding = New Padding(12, 6, 12, 12)
            _navPanel.BackColor = Theme.Card
            _navPanel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 36))
            _navPanel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 28))
            _navPanel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 36))
            _navPanel.RowStyles.Add(New RowStyle(SizeType.Absolute, 34))
            _navPanel.RowStyles.Add(New RowStyle(SizeType.Percent, 100))

            _btnReset = MakeButton("Lektion zurücksetzen (Ausgangszustand)", Theme.Card, Theme.AccentDark)
            _btnReset.Font = Theme.FontSmallBold
            _btnReset.Dock = DockStyle.Fill
            AddHandler _btnReset.Click, Sub() ApplyLesson(_lessonIndex)
            _navPanel.Controls.Add(_btnReset, 0, 0)
            _navPanel.SetColumnSpan(_btnReset, 3)

            _btnPrev = MakeButton("◄  Zurück", Theme.AccentLight, Theme.AccentDark)
            _btnPrev.Dock = DockStyle.Fill
            AddHandler _btnPrev.Click, Sub() ApplyLesson(_lessonIndex - 1)
            _btnNext = MakeButton("Weiter  ►", Theme.Accent, Color.White)
            _btnNext.Dock = DockStyle.Fill
            AddHandler _btnNext.Click, Sub()
                                           If _lessonIndex >= _lessons.Count - 1 Then SetMode(False) Else ApplyLesson(_lessonIndex + 1)
                                       End Sub
            _lblProgress.Dock = DockStyle.Fill
            _lblProgress.TextAlign = ContentAlignment.MiddleCenter
            _lblProgress.ForeColor = Theme.TextMuted
            _lblProgress.Font = Theme.FontBold
            _navPanel.Controls.Add(_btnPrev, 0, 1)
            _navPanel.Controls.Add(_lblProgress, 1, 1)
            _navPanel.Controls.Add(_btnNext, 2, 1)

            Dim sep As New Panel With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = Theme.Border}

            _info.Dock = DockStyle.Fill
            left.Controls.Add(_info)
            left.Controls.Add(sep)
            left.Controls.Add(_navPanel)
            left.Controls.Add(top)
            _info.BringToFront()

            Dim border As New Panel With {.Dock = DockStyle.Right, .Width = 1, .BackColor = Theme.Border}
            left.Controls.Add(border)
            Return left
        End Function

        Private Function BuildRight() As Control
            Dim right As New Panel With {.Dock = DockStyle.Right, .Width = 316, .BackColor = Theme.Card}
            Dim border As New Panel With {.Dock = DockStyle.Left, .Width = 1, .BackColor = Theme.Border}

            ' Reiter statt einer langen Liste: so passt jeder Bereich ohne Scrollen auf den Bildschirm
            For i = 0 To RightTabNames.Length - 1
                _rightPages.Add(New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.TopDown, .WrapContents = False,
                                                         .AutoScroll = True, .Padding = New Padding(18, 0, 8, 16), .BackColor = Theme.Card, .Visible = (i = 0)})
            Next
            ' Reiterleiste genau so breit wie der Inhalt darunter (gleiche linke und rechte Kante)
            Dim tabHost As New Panel With {.Dock = DockStyle.Top, .Height = 52, .BackColor = Theme.Card}
            Dim tabBar As New TableLayoutPanel With {.Location = New Point(18, 12), .Size = New Size(ControlWidth, 32), .ColumnCount = RightTabNames.Length,
                                                     .RowCount = 1, .Margin = New Padding(0), .BackColor = Theme.AccentLight}
            ' Spaltenbreiten im Verhältnis zur Textlänge
            Dim tabWeights = {50.0F, 94.0F, 88.0F, 60.0F}
            For i = 0 To RightTabNames.Length - 1
                Dim idx = i
                tabBar.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, tabWeights(i)))
                Dim tb = MakeButton(RightTabNames(i), Theme.AccentLight, Theme.AccentDark)
                tb.Dock = DockStyle.Fill
                tb.Font = Theme.FontSmallBold
                tb.Margin = New Padding(0)
                AddHandler tb.Click, Sub() ShowRightTab(idx)
                _rightTabs.Add(tb)
                tabBar.Controls.Add(tb, i, 0)
            Next
            tabHost.Controls.Add(tabBar)
            Dim flow = _rightPages(Lesson.TabFilter)

            ' ---- Filter ----
            AddSection(flow, "Filter")
            AddLabel(flow, "LowCut (FU)  ·  Zeitkonstante (TC)", "dämpft langsame Wellen (z. B. Schwitzen)")
            SetupCombo(_cmbLowCut, LowCutOptions.Select(Function(t) LowCutLabel(t)))
            flow.Controls.Add(_cmbLowCut)
            _tips.SetToolTip(_cmbLowCut, "Hochpass: Wellen, die langsamer als die Grenzfrequenz sind, werden abgeschwächt." & vbCrLf &
                                         "Kleinere Zeitkonstante = stärkerer Filter.  TC = 1 / (2 · π · FU)")

            AddLabel(flow, "HiCut (FO)", "dämpft schnelle Wellen (z. B. Muskel-EMG)")
            SetupCombo(_cmbHiCut, HighCutOptions.Select(Function(f) HighCutLabel(f)))
            flow.Controls.Add(_cmbHiCut)
            _tips.SetToolTip(_cmbHiCut, "Tiefpass: Wellen, die schneller als die Grenzfrequenz sind, werden abgeschwächt.")

            AddSpacer(flow, 8)
            SetupToggle(flow, _tglNotch, "50-Hz-Filter (Notch)", Color.Empty)
            _tips.SetToolTip(_tglNotch, "Kerbfilter: schneidet gezielt den Netzbrumm bei 50 Hz heraus.")
            SetupToggle(flow, _tglEcg, "EKG-Filter", Color.Empty)
            _tips.SetToolTip(_tglEcg, "Erkennt die Herzschläge im EKG-Kanal und zieht das gemittelte EKG-Artefakt aus jedem EEG-Kanal ab.")

            ' ---- Amplitude ----
            AddSection(flow, "Amplitude")
            AddLabel(flow, "Empfindlichkeit (EEG)", "kleinere Zahl = größere Kurven")
            Dim sensRow As New FlowLayoutPanel With {.FlowDirection = FlowDirection.LeftToRight, .WrapContents = False,
                                                     .Size = New Size(ControlWidth, 40), .Margin = New Padding(0, 2, 0, 4), .BackColor = Theme.Card}
            _btnSensMinus = MakeButton("−", Theme.AccentLight, Theme.AccentDark)
            _btnSensMinus.Size = New Size(52, 36)
            _btnSensMinus.Font = Theme.FontHeading
            _btnSensPlus = MakeButton("+", Theme.AccentLight, Theme.AccentDark)
            _btnSensPlus.Size = New Size(52, 36)
            _btnSensPlus.Font = Theme.FontHeading
            _lblSens.AutoSize = False
            _lblSens.Size = New Size(ControlWidth - 52 * 2 - 18, 36)
            _lblSens.TextAlign = ContentAlignment.MiddleCenter
            _lblSens.Font = Theme.FontHeading
            _lblSens.ForeColor = Theme.TextDark
            _btnSensMinus.Margin = New Padding(0)
            _btnSensPlus.Margin = New Padding(0)
            _lblSens.Margin = New Padding(4, 0, 4, 0)
            sensRow.Controls.Add(_btnSensMinus)
            sensRow.Controls.Add(_lblSens)
            sensRow.Controls.Add(_btnSensPlus)
            flow.Controls.Add(sensRow)
            _tips.SetToolTip(_btnSensMinus, "EEG-Kurven kleiner (größere µV/mm-Zahl). Tastatur: −. Das EKG bleibt gleich.")
            _tips.SetToolTip(_btnSensPlus, "EEG-Kurven größer (kleinere µV/mm-Zahl). Tastatur: +. Das EKG bleibt gleich.")
            AddHandler _btnSensMinus.Click, Sub() StepSensitivity(+1)
            AddHandler _btnSensPlus.Click, Sub() StepSensitivity(-1)

            ' ---- Anzeige ----
            AddSection(flow, "Anzeige")
            SetupToggle(flow, _tglRaw, "Rohsignal grau unterlegen", Theme.TraceRaw)
            SetupToggle(flow, _tglRemoved, "Entfernten Anteil rot zeigen", Theme.Removed)

            ' ---- Verschaltung ----
            flow = _rightPages(Lesson.TabMontage)
            AddSection(flow, "Verschaltung (Montage)")
            AddHint(flow, "Welche Elektroden werden in jedem Kanal miteinander verglichen?")
            SetupCombo(_cmbMontage, Montages.All.Select(Function(m) m.Name))
            flow.Controls.Add(_cmbMontage)
            _tips.SetToolTip(_cmbMontage, "Das EEG bleibt dasselbe – die Verschaltung ändert nur, welche Elektroden verglichen werden.")
            _lblMontage.Font = Theme.FontSmall
            _lblMontage.ForeColor = Theme.TextMuted
            _lblMontage.AutoSize = False
            _lblMontage.Size = New Size(ControlWidth, 50)
            _lblMontage.Margin = New Padding(0, 0, 0, 2)
            flow.Controls.Add(_lblMontage)
            _montageView.Size = New Size(ControlWidth, 270)
            _montageView.Margin = New Padding(0, 0, 0, 4)
            flow.Controls.Add(_montageView)
            AddHandler _cmbMontage.SelectedIndexChanged, AddressOf OnControlChanged

            ' ---- Impedanzen ----
            flow = _rightPages(Lesson.TabImpedance)
            AddSection(flow, "Impedanzen der Elektroden")
            flow.Controls.Add(New Label With {.Text = "Werte in kΩ. Klick: erhöhen, Rechtsklick: verringern. Tastatur: Pfeiltasten wählen die Elektrode, + und − ändern den Wert.",
                                              .Font = Theme.FontSmall, .ForeColor = Theme.TextMuted, .AutoSize = False,
                                              .Size = New Size(ControlWidth, 52), .Margin = New Padding(0, 0, 0, 2)})
            _imp.Size = New Size(ControlWidth, 290)
            _imp.Margin = New Padding(0, 0, 0, 4)
            flow.Controls.Add(_imp)
            SetupToggle(flow, _tglBridge, "Gelbrücke F3–C3 (zu niedrig)", ImpedanceView.ColTooLow)
            _tips.SetToolTip(_tglBridge, "Elektrodenpaste verbindet F3 und C3 leitend: Der Kanal F3-C3 wird fast flach.")
            Dim btnImpReset = MakeButton("Alle Impedanzen wieder gut", Theme.AccentLight, Theme.AccentDark)
            btnImpReset.Size = New Size(ControlWidth, 32)
            btnImpReset.Font = Theme.FontSmallBold
            btnImpReset.Margin = New Padding(0, 6, 0, 0)
            _impResetButton = btnImpReset
            flow.Controls.Add(btnImpReset)
            AddHandler btnImpReset.Click, Sub()
                                              _settings.Impedances = CType(EegSimulator.DefaultImpedances.Clone(), Double())
                                              _settings.SaltBridge = False
                                              ApplySettingsToControls()
                                          End Sub
            AddHandler _imp.ValuesChanged, AddressOf OnControlChanged
            AddHandler _tglBridge.CheckedChanged, AddressOf OnControlChanged

            ' ---- Provokation ----
            flow = _rightPages(Lesson.TabSignal)
            AddSection(flow, "Provokation")
            AddHint(flow, "Augen öffnen und schließen, Hyperventilation (HV) oder Fotostimulation (FS)")
            SetupCombo(_cmbProvocation, ProvocationOptions.Select(Function(p) ProvocationLabel(p)))
            _cmbProvocation.AccessibleName = "Provokation"
            flow.Controls.Add(_cmbProvocation)
            _tips.SetToolTip(_cmbProvocation, "Spielt eine Provokation in die Aufnahme ein. Beschriftungen und Blitze erscheinen oben im EEG." & vbCrLf &
                                               "Hinweis: HV und FS sind stark verkürzt (in Wirklichkeit mehrere Minuten).")
            AddHandler _cmbProvocation.SelectedIndexChanged, AddressOf OnControlChanged

            ' ---- Bausteine ----
            AddSection(flow, "Signal-Bausteine")
            AddHint(flow, "Was steckt im simulierten EEG? Einzeln ein- und ausschalten.")
            AddSubLabel(flow, "Hirnaktivität")
            For Each d In PartCatalog.All.Where(Function(x) x.IsBrain)
                AddPartToggle(flow, d)
            Next
            AddSubLabel(flow, "Artefakte (Störungen)")
            For Each d In PartCatalog.All.Where(Function(x) Not x.IsBrain)
                AddPartToggle(flow, d)
            Next

            ' Ereignisse
            AddHandler _cmbLowCut.SelectedIndexChanged, AddressOf OnControlChanged
            AddHandler _cmbHiCut.SelectedIndexChanged, AddressOf OnControlChanged
            AddHandler _tglNotch.CheckedChanged, AddressOf OnControlChanged
            AddHandler _tglEcg.CheckedChanged, AddressOf OnControlChanged
            AddHandler _tglRaw.CheckedChanged, AddressOf OnControlChanged
            AddHandler _tglRemoved.CheckedChanged, AddressOf OnControlChanged

            For Each pg In _rightPages
                right.Controls.Add(pg)
            Next
            right.Controls.Add(tabHost)
            right.Controls.Add(border)
            ShowRightTab(0)
            Return right
        End Function

        Private Function BuildCenter() As Control
            Dim center As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(14, 10, 14, 14), .BackColor = Theme.AppBack}

            ' Werkzeugleiste
            Dim bar As New FlowLayoutPanel With {.Dock = DockStyle.Top, .Height = 46, .FlowDirection = FlowDirection.LeftToRight,
                                                 .WrapContents = False, .BackColor = Theme.AppBack, .Padding = New Padding(0, 2, 0, 6)}
            Dim btnBack = MakeButton("◄◄  10 s", Theme.Card, Theme.TextDark)
            btnBack.Width = 96
            _btnPlay = MakeButton("►  Abspielen", Theme.Accent, Color.White)
            _btnPlay.Width = 140
            Dim btnFwd = MakeButton("10 s  ►►", Theme.Card, Theme.TextDark)
            btnFwd.Width = 96
            For Each b In {btnBack, _btnPlay, btnFwd}
                b.Height = 36
                b.Margin = New Padding(0, 0, 8, 0)
            Next
            btnBack.FlatAppearance.BorderSize = 1 : btnBack.FlatAppearance.BorderColor = Theme.Border
            btnFwd.FlatAppearance.BorderSize = 1 : btnFwd.FlatAppearance.BorderColor = Theme.Border
            AddHandler btnBack.Click, Sub() MoveView(-WindowSec)
            AddHandler btnFwd.Click, Sub() MoveView(WindowSec)
            AddHandler _btnPlay.Click, Sub() TogglePlay()
            _lblTime.AutoSize = True
            _lblTime.Margin = New Padding(10, 9, 0, 0)
            _lblTime.ForeColor = Theme.TextMuted
            _lblTime.Font = Theme.FontBold
            ' Bedienhinweis zweizeilig; passt er nicht ganz hinein, wird er ausgeblendet statt abgeschnitten
            ' (Bildschirmleser bekommen ihn über die Beschreibung der EEG-Kurven)
            Const hintText As String = "Klick auf Kanalnamen: Frequenz-Ansicht" & vbLf & "Klick auf EKG-Kurve: EKG-Größe"
            Dim lblHint As New Label With {.AutoSize = True, .Margin = New Padding(24, 2, 0, 0), .ForeColor = Theme.TextMuted, .Font = Theme.FontSmall,
                                           .Text = hintText}
            bar.Controls.AddRange({btnBack, _btnPlay, btnFwd, _lblTime, lblHint})
            Dim fitHint = Sub()
                              Dim used = 0
                              For Each c As Control In bar.Controls
                                  If c IsNot lblHint Then used += c.Width + c.Margin.Horizontal
                              Next
                              Dim need = lblHint.PreferredSize.Width + lblHint.Margin.Horizontal
                              lblHint.Visible = used + need <= bar.ClientSize.Width - bar.Padding.Horizontal
                          End Sub
            AddHandler bar.Resize, Sub() fitHint()
            AddHandler _lblTime.SizeChanged, Sub() fitHint()

            ' EEG-Karte
            Dim eegCard As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(1), .BackColor = Theme.Border}
            _eeg.Dock = DockStyle.Fill
            eegCard.Controls.Add(_eeg)

            ' Abstand + Spektrum-Karte
            Dim gap As New Panel With {.Dock = DockStyle.Bottom, .Height = 12, .BackColor = Theme.AppBack}
            Dim specCard As New Panel With {.Dock = DockStyle.Bottom, .Height = 250, .Padding = New Padding(1), .BackColor = Theme.Border}
            _spectrum.Dock = DockStyle.Fill
            specCard.Controls.Add(_spectrum)

            center.Controls.Add(eegCard)
            center.Controls.Add(gap)
            center.Controls.Add(specCard)
            center.Controls.Add(bar)
            eegCard.BringToFront()
            Return center
        End Function

        ' ---------- kleine Bau-Helfer ----------

        Private Shared Function MakeButton(text As String, back As Color, fore As Color) As FlatButton
            Dim b As New FlatButton With {.Text = text, .Font = Theme.FontBold, .Height = 36, .Width = 120}
            b.SetColors(back, fore)
            Return b
        End Function

        Private Shared Sub AddSection(flow As FlowLayoutPanel, text As String)
            Dim lbl As New Label With {.Text = text, .Font = Theme.FontHeading, .ForeColor = Theme.TextDark, .AutoSize = False,
                                       .Size = New Size(ControlWidth, 30), .TextAlign = ContentAlignment.BottomLeft, .Margin = New Padding(0, 16, 0, 0)}
            Dim line As New Panel With {.Size = New Size(ControlWidth, 1), .BackColor = Theme.Border, .Margin = New Padding(0, 3, 0, 6)}
            flow.Controls.Add(lbl)
            flow.Controls.Add(line)
        End Sub

        Private Shared Sub AddLabel(flow As FlowLayoutPanel, text As String, hint As String)
            flow.Controls.Add(New Label With {.Text = text, .Font = Theme.FontBold, .ForeColor = Theme.TextDark, .AutoSize = False,
                                              .Size = New Size(ControlWidth, 20), .Margin = New Padding(0, 6, 0, 0)})
            flow.Controls.Add(New Label With {.Text = hint, .Font = Theme.FontSmall, .ForeColor = Theme.TextMuted, .AutoSize = False,
                                              .Size = New Size(ControlWidth, 18), .Margin = New Padding(0, 0, 0, 3)})
        End Sub

        Private Shared Sub AddHint(flow As FlowLayoutPanel, text As String)
            flow.Controls.Add(New Label With {.Text = text, .Font = Theme.FontSmall, .ForeColor = Theme.TextMuted, .AutoSize = False,
                                              .Size = New Size(ControlWidth, 34), .Margin = New Padding(0, 0, 0, 2)})
        End Sub

        Private Shared Sub AddSubLabel(flow As FlowLayoutPanel, text As String)
            flow.Controls.Add(New Label With {.Text = text, .Font = Theme.FontSmallBold, .ForeColor = Theme.TextMuted, .AutoSize = False,
                                              .Size = New Size(ControlWidth, 20), .Margin = New Padding(0, 6, 0, 0)})
        End Sub

        Private Shared Sub AddSpacer(flow As FlowLayoutPanel, h As Integer)
            flow.Controls.Add(New Panel With {.Size = New Size(ControlWidth, h), .Margin = New Padding(0)})
        End Sub

        Private Shared Sub SetupCombo(cmb As ComboBox, items As IEnumerable(Of String))
            cmb.DropDownStyle = ComboBoxStyle.DropDownList
            cmb.FlatStyle = FlatStyle.Standard
            cmb.Font = Theme.FontBase
            cmb.Width = ControlWidth
            cmb.Margin = New Padding(0, 0, 0, 6)
            cmb.Items.AddRange(items.Cast(Of Object)().ToArray())
        End Sub

        Private Shared Sub SetupToggle(flow As FlowLayoutPanel, t As ToggleSwitch, text As String, dot As Color)
            t.Text = text
            t.DotColor = dot
            t.Size = New Size(ControlWidth, 30)
            t.Margin = New Padding(0, 1, 0, 1)
            flow.Controls.Add(t)
        End Sub

        Private Sub AddPartToggle(flow As FlowLayoutPanel, d As PartDescriptor)
            Dim t As New ToggleSwitch()
            SetupToggle(flow, t, d.Label, d.Color)
            t.OnColor = Theme.Teal
            _tips.SetToolTip(t, d.Hint)
            _partToggles(d.Part) = t
            AddHandler t.CheckedChanged, AddressOf OnControlChanged
        End Sub

        ' =====================================================================
        '  Modus & Lektionen
        ' =====================================================================

        Private Sub SetMode(lessonMode As Boolean)
            _lessonMode = lessonMode
            ' Segmente des Umschalters: das gewählte gefüllt, das andere dunkel im gemeinsamen Rahmen
            _btnModeLessons.SetColors(If(lessonMode, Theme.Accent, Theme.HeaderBack), Color.White)
            _btnModeFree.SetColors(If(lessonMode, Theme.HeaderBack, Theme.Accent), Color.White)
            _btnModeLessons.AccessibleDescription = If(lessonMode, "ausgewählt", "")
            _btnModeFree.AccessibleDescription = If(lessonMode, "", "ausgewählt")
            _navPanel.Visible = lessonMode
            _cmbLesson.Parent.Visible = lessonMode
            If lessonMode Then
                ApplyLesson(_lessonIndex)
            Else
                UpdateInfo(resetScroll:=True)
            End If
        End Sub

        ''' <summary>Zeigt einen Reiter der rechten Leiste: 0 = Einstellungen, 1 = Impedanzen, 2 = Signal.</summary>
        Private Sub ShowRightTab(index As Integer)
            For i = 0 To _rightPages.Count - 1
                _rightPages(i).Visible = (i = index)
                Dim sel = (i = index)
                _rightTabs(i).BackColor = If(sel, Theme.Accent, Theme.AccentLight)
                _rightTabs(i).ForeColor = If(sel, Color.White, Theme.AccentDark)
                _rightTabs(i).FlatAppearance.MouseOverBackColor = If(sel, Theme.Accent, Theme.Blend(Theme.AccentLight, Theme.Accent, 0.15))
                _rightTabs(i).AccessibleDescription = If(sel, "ausgewählt", "")
            Next
            _rightPages(index).BringToFront()
        End Sub

        Private Sub ApplyLesson(index As Integer)
            If index < 0 OrElse index >= _lessons.Count Then Return
            _lessonIndex = index
            _settings = _lessons(index).Preset.Clone()
            _suspend = True
            _cmbLesson.SelectedIndex = index
            _suspend = False
            _lblProgress.Text = $"{index + 1} / {_lessons.Count}"
            _lblProgress.AccessibleName = $"Lektion {index + 1} von {_lessons.Count}"
            _btnPrev.Enabled = index > 0
            _btnNext.Text = If(index < _lessons.Count - 1, "Weiter  ►", "Frei üben  ►")
            ' Jede Lektion beginnt auf der ersten Seite, die Schreiblinie steht.
            ResetView()
            ApplySettingsToControls()
            UpdateInfo(resetScroll:=True)
            ' rechte Leiste passend zur Lektion positionieren
            ShowRightTab(_lessons(index).RightTab)
        End Sub

        Private Sub ApplySettingsToControls()
            _suspend = True
            Try
                _cmbLowCut.SelectedIndex = Math.Max(0, Array.IndexOf(LowCutOptions, _settings.LowCutTc))
                _cmbHiCut.SelectedIndex = Math.Max(0, Array.IndexOf(HighCutOptions, _settings.HighCutHz))
                _tglNotch.Checked = _settings.Notch
                _tglEcg.Checked = _settings.EcgFilter
                _tglRaw.Checked = _settings.ShowRaw
                _tglRemoved.Checked = _settings.ShowRemoved
                _tglBridge.Checked = _settings.SaltBridge
                _cmbProvocation.SelectedIndex = Math.Max(0, Array.IndexOf(ProvocationOptions, _settings.Provocation))
                _cmbMontage.SelectedIndex = Math.Max(0, Array.FindIndex(Montages.All, Function(m) m.Id = _settings.MontageId))
                _imp.Values = _settings.Impedances
                _imp.SaltBridge = _settings.SaltBridge
                For Each kv In _partToggles
                    kv.Value.Checked = _settings.Parts.Contains(kv.Key)
                Next
            Finally
                _suspend = False
            End Try
            Recompute()
        End Sub

        Private Sub ReadSettingsFromControls()
            _settings.LowCutTc = LowCutOptions(Math.Max(0, _cmbLowCut.SelectedIndex))
            _settings.HighCutHz = HighCutOptions(Math.Max(0, _cmbHiCut.SelectedIndex))
            _settings.Notch = _tglNotch.Checked
            _settings.EcgFilter = _tglEcg.Checked
            _settings.ShowRaw = _tglRaw.Checked
            _settings.ShowRemoved = _tglRemoved.Checked
            _settings.Impedances = _imp.Values
            Dim newMontage = Montages.All(Math.Max(0, _cmbMontage.SelectedIndex))
            If newMontage.Id <> _settings.MontageId Then
                ' denselben Kanal behalten, wenn es ihn in der neuen Verschaltung gibt; sonst den ersten
                Dim oldLabel = _settings.Montage.Channels(Math.Min(_settings.SelectedChannel, _settings.Montage.Channels.Count - 1)).Label
                _settings.MontageId = newMontage.Id
                _settings.SelectedChannel = Math.Max(0, newMontage.IndexOf(oldLabel))
            End If
            _settings.SaltBridge = _tglBridge.Checked
            _settings.Provocation = ProvocationOptions(Math.Max(0, _cmbProvocation.SelectedIndex))
            _imp.SaltBridge = _settings.SaltBridge
            _settings.Parts.Clear()
            For Each kv In _partToggles
                If kv.Value.Checked Then _settings.Parts.Add(kv.Key)
            Next
        End Sub

        Private Sub OnControlChanged(sender As Object, e As EventArgs)
            If _suspend Then Return
            ReadSettingsFromControls()
            Recompute()
        End Sub

        Private Sub StepSensitivity(direction As Integer)
            Dim idx = Array.IndexOf(SensitivityOptions, _settings.Sensitivity)
            If idx < 0 Then idx = Array.IndexOf(SensitivityOptions, 7.0)
            idx = Math.Max(0, Math.Min(SensitivityOptions.Length - 1, idx + direction))
            _settings.Sensitivity = SensitivityOptions(idx)
            Recompute()
        End Sub

        ''' <summary>Klick auf die EKG-Kurve: Das EKG hat eine eigene Größe, unabhängig von der Amplitude des EEG.</summary>
        Private Sub OnEcgAmplitudeClicked(sender As Object, direction As Integer)
            Dim idx = Array.IndexOf(EcgSensitivityOptions, _settings.EcgSensitivity)
            If idx < 0 Then idx = Array.IndexOf(EcgSensitivityOptions, 70.0)
            ' größer zeichnen heißt: kleinere µV/mm-Zahl
            idx = Math.Max(0, Math.Min(EcgSensitivityOptions.Length - 1, idx - direction))
            _settings.EcgSensitivity = EcgSensitivityOptions(idx)
            _eeg.EcgSensitivity = _settings.EcgSensitivity
        End Sub

        Private Sub OnChannelClicked(sender As Object, ch As Integer)
            _settings.SelectedChannel = ch
            _eeg.SelectedChannel = ch
            _montageView.SelectedChannel = ch
            _eeg.Invalidate()
            UpdateSpectrum()
        End Sub

        ' =====================================================================
        '  Berechnung
        ' =====================================================================

        Private Sub Recompute()
            Dim fs = EegSimulator.SampleRate
            Dim montage = _settings.Montage
            _settings.SelectedChannel = Math.Max(0, Math.Min(montage.Channels.Count - 1, _settings.SelectedChannel))
            _raw = _sim.Mix(montage, _settings.Parts, _settings.Impedances, _settings.SaltBridge, _settings.Provocation)
            _chain = FilterChain.Create(_settings.LowCutHz, _settings.HighCutHz, _settings.Notch, fs)

            ' Die einzeln gezeigten Verstärkereingänge liegen VOR dem Verstärker und bleiben ungefiltert
            _filtered = New Double(_raw.Length - 1)() {}
            For c = 0 To _raw.Length - 1
                _filtered(c) = CType(_raw(c).Clone(), Double())
                If montage.Channels(c).Kind <> ChannelKind.SingleInput Then _chain.ProcessInPlace(_filtered(c))
            Next

            _peaks = Nothing
            _ecgRemaining = Nothing
            Dim ecgChannel = montage.EcgChannel
            If _settings.EcgFilter AndAlso ecgChannel >= 0 Then
                _peaks = EcgArtifactRemover.DetectRPeaks(_raw(ecgChannel), fs)
                ' gemessen wird in dem Kanal, in dem das EKG-Artefakt am stärksten ist
                Dim measure = -1, bestGain = 0.0
                For c = 0 To montage.Channels.Count - 1
                    Dim gain = Math.Abs(EegSimulator.EcgArtifactGain(montage.Channels(c)))
                    If gain > bestGain Then bestGain = gain : measure = c
                Next
                Dim beforeRemoval = If(measure >= 0, CType(_filtered(measure).Clone(), Double()), Nothing)
                For c = 0 To _raw.Length - 1
                    If montage.Channels(c).Kind = ChannelKind.Eeg Then EcgArtifactRemover.Remove(_filtered(c), _peaks, fs)
                Next
                If measure >= 0 AndAlso _settings.Parts.Contains(SignalPart.Ecg) AndAlso _peaks.Count >= 3 Then
                    _ecgRemaining = MeasureEcgRemaining(beforeRemoval, _filtered(measure), montage.Channels(measure))
                End If
            End If

            _lblSens.Text = SensLabel(_settings.Sensitivity)
            _btnSensPlus.Enabled = _settings.Sensitivity > SensitivityOptions.First()
            _btnSensMinus.Enabled = _settings.Sensitivity < SensitivityOptions.Last()

            _lblMontage.Text = montage.Summary
            _montageView.Montage = montage
            _montageView.SelectedChannel = _settings.SelectedChannel
            _imp.Montage = montage

            _eeg.Sensitivity = _settings.Sensitivity
            _eeg.EcgSensitivity = _settings.EcgSensitivity
            _eeg.WindowSeconds = WindowSec
            _eeg.StartSeconds = _viewStart
            _eeg.SweepActive = _sweep
            _eeg.PageStart = _pageStart
            _eeg.OldPageStart = _oldPageStart
            _eeg.SweepPos = _sweepPos
            _eeg.ShowRaw = _settings.ShowRaw
            _eeg.ShowRemoved = _settings.ShowRemoved
            _eeg.SelectedChannel = _settings.SelectedChannel
            _eeg.SetEvents(ProvocationPlan.Markers(_settings.Provocation), ProvocationPlan.Trains(_settings.Provocation))
            _eeg.SetData(montage.Channels, _raw, _filtered, fs, _peaks)
            UpdateTimeLabel()

            UpdateSpectrum()
            UpdateInfo(resetScroll:=False)
        End Sub

        ''' <summary>
        ''' Misst, wie viel vom EKG-Artefakt nach Filterkette + EKG-Filter übrig ist (0 … 1),
        ''' jeweils im Bereich ±30 ms um die tatsächlichen Herzschläge.
        ''' </summary>
        Private Function MeasureEcgRemaining(beforeRemoval As Double(), afterRemoval As Double(), channel As Derivation) As Double
            Dim fs = EegSimulator.SampleRate
            Dim rawArt = _sim.EcgArtifact(channel)
            Dim filtArt = CType(rawArt.Clone(), Double())
            _chain.ProcessInPlace(filtArt)
            Dim half = CInt(0.03 * fs)
            Dim a = 0.0, b = 0.0
            For Each p In _sim.TrueBeats
                For i = Math.Max(0, p - half) To Math.Min(rawArt.Length - 1, p + half)
                    Dim removed = beforeRemoval(i) - afterRemoval(i)
                    Dim rest = filtArt(i) - removed
                    a += rawArt(i) * rawArt(i)
                    b += rest * rest
                Next
            Next
            If a <= 0 Then Return 0
            Return Math.Min(1.0, Math.Sqrt(b / a))
        End Function

        Private Sub UpdateSpectrum()
            If _raw Is Nothing Then Return
            Dim ch = _settings.SelectedChannel
            Dim fs = EegSimulator.SampleRate
            Dim rawBars = SpectrumAnalysis.Bars(_raw(ch), fs, _edges)
            Dim filtBars = SpectrumAnalysis.Bars(_filtered(ch), fs, _edges)
            Dim chain = _chain
            _spectrum.ChannelName = _settings.Montage.Channels(ch).Label
            _spectrum.LowCutHz = _settings.LowCutHz
            _spectrum.HighCutHz = _settings.HighCutHz
            _spectrum.Notch = _settings.Notch
            _spectrum.SetData(_edges, rawBars, filtBars, Function(f As Double) chain.Magnitude(f))
        End Sub

        Private Sub UpdateInfo(resetScroll As Boolean)
            If _chain Is Nothing Then Return
            Dim blocks As New List(Of InfoBlock)
            If _lessonMode Then
                Dim les = _lessons(_lessonIndex)
                blocks.Add(InfoBlock.Subtitle(les.Chapter))
                blocks.Add(InfoBlock.Title(les.Title))
                blocks.AddRange(les.Blocks)
                blocks.Add(InfoBlock.Divider())
            Else
                blocks.Add(InfoBlock.Subtitle("Freier Simulator"))
                blocks.Add(InfoBlock.Title("Ausprobieren erwünscht!"))
                blocks.Add(InfoBlock.Para("Alle Regler sind frei. Stellen Sie rechts zusammen, was im EEG stecken soll, und probieren Sie die Filter aus. Hier erklärt die Anwendung laufend, was Ihre Einstellung bewirkt."))
            End If
            blocks.AddRange(Explainer.Describe(_settings, _chain, _sim, If(_peaks Is Nothing, 0, _peaks.Count), _ecgRemaining))
            _info.SetBlocks(blocks, resetScroll)
        End Sub

        ' =====================================================================
        '  Abspielen / Blättern
        ' =====================================================================

        ' Schreiblinie: Die Seite steht, die Linie läuft von links nach rechts und schreibt die
        ' nächste Seite über die alte – wie am EEG-Gerät.
        Private _sweep As Boolean           ' Schreiblinien-Darstellung aktiv (läuft oder pausiert)
        Private _pageStart As Double        ' Beginn der Seite, die gerade geschrieben wird
        Private _oldPageStart As Double = Double.NaN
        Private _sweepPos As Double         ' Position der Schreiblinie in der Seite (s)

        Private Shared Function NextPage(pageStart As Double) As Double
            Dim nxt = pageStart + WindowSec
            Return If(nxt >= EegSimulator.Duration, 0.0, nxt)
        End Function

        Private Sub TogglePlay()
            If _timer.Enabled Then
                _timer.Stop()
                _clock.Stop()
                _btnPlay.Text = "►  Abspielen"
            Else
                If Not _sweep Then
                    ' Die gezeigte Seite bleibt stehen, die Schreiblinie beginnt links mit der nächsten Seite
                    _sweep = True
                    _oldPageStart = _viewStart
                    _pageStart = NextPage(_viewStart)
                    _sweepPos = 0
                End If
                _clock.Restart()
                _lastTick = 0
                _timer.Start()
                _btnPlay.Text = "■  Anhalten"
            End If
            ApplySweepToView()
        End Sub

        Private Sub OnTick(sender As Object, e As EventArgs)
            Dim now = _clock.Elapsed.TotalSeconds
            Dim dt = Math.Min(0.5, now - _lastTick)
            _lastTick = now
            _sweepPos += dt
            ' Seitenende oder Ende der Aufnahme erreicht: nächste Seite beginnen
            If _sweepPos >= WindowSec OrElse _pageStart + _sweepPos >= EegSimulator.Duration Then
                _sweepPos = If(_sweepPos >= WindowSec, _sweepPos - WindowSec, 0.0)
                _oldPageStart = _pageStart
                _pageStart = NextPage(_pageStart)
            End If
            ApplySweepToView()
        End Sub

        Private Sub ApplySweepToView()
            _eeg.SweepActive = _sweep
            _eeg.PageStart = _pageStart
            _eeg.OldPageStart = _oldPageStart
            _eeg.SweepPos = _sweepPos
            _eeg.StartSeconds = _viewStart
            _eeg.Invalidate()
            UpdateTimeLabel()
        End Sub

        ' Blättern: hält die Schreiblinie an und zeigt eine stehende Seite.
        Private Sub MoveView(delta As Double)
            If _timer.Enabled Then TogglePlay()
            Dim base = If(_sweep, _pageStart, _viewStart)
            _sweep = False
            _oldPageStart = Double.NaN
            ' Seiten liegen immer auf vollen 10 s; die letzte Seite ist nur teilweise gefüllt
            Dim lastPage = Math.Floor((EegSimulator.Duration - 0.001) / WindowSec) * WindowSec
            _viewStart = Math.Max(0, Math.Min(lastPage, Math.Round((base + delta) / WindowSec) * WindowSec))
            ApplySweepToView()
        End Sub

        ' Zurück auf die erste Seite: hält die Schreiblinie an und zeigt 0–10 s.
        Private Sub ResetView()
            If _timer.Enabled Then TogglePlay()
            _sweep = False
            _oldPageStart = Double.NaN
            _sweepPos = 0
            _viewStart = 0
            ApplySweepToView()
        End Sub

        Private Sub UpdateTimeLabel()
            If _sweep Then
                _lblTime.Text = $"Schreibt bei {(_pageStart + _sweepPos).ToString("0.0", De)} s  von {EegSimulator.Duration.ToString("0", De)} s"
            Else
                Dim pageEnd = Math.Min(_viewStart + WindowSec, EegSimulator.Duration)
                _lblTime.Text = $"{_viewStart.ToString("0", De)} – {pageEnd.ToString("0", De)} s  von {EegSimulator.Duration.ToString("0", De)} s"
            End If
        End Sub

        Private Sub ShowInfo()
            Using dlg As New AboutForm()
                dlg.ShowDialog(Me)
            End Using
        End Sub

        ''' <summary>Nach dem ersten Anzeigen: Reste eines Updates wegräumen, dann Startseite zeigen oder still nach einer neuen Version suchen.</summary>
        Protected Overrides Sub OnShown(e As EventArgs)
            MyBase.OnShown(e)
            Updater.CleanupOldVersion()
            If _start IsNot Nothing Then
                ' Die Update-Suche wartet, bis auf der Startseite ein Modus gewählt ist:
                ' dort wird sie erst ein- oder ausgeschaltet.
                _start.FocusDefault()
                Return
            End If
            CheckForUpdatesOnStart()
        End Sub

        ''' <summary>Schließt die Startseite und öffnet den gewählten Modus.</summary>
        Private Sub OnStartModeChosen(lessonMode As Boolean)
            If _start Is Nothing Then Return
            Dim page = _start
            _start = Nothing
            Controls.Remove(page)
            page.Dispose()
            SetMode(lessonMode)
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
            ' Auf der Startseite wirken die Tastenkürzel des Simulators nicht
            If _start IsNot Nothing Then Return MyBase.ProcessCmdKey(msg, keyData)
            ' P = Abspielen/Anhalten, Pfeiltasten und Bild auf/ab = blättern (wenn kein Eingabefeld aktiv ist)
            If TypeOf ActiveControl Is ComboBox OrElse TypeOf ActiveControl Is ImpedanceView Then Return MyBase.ProcessCmdKey(msg, keyData)
            ' + und − ändern die Amplitude (auch mit Umschalttaste, z. B. + auf englischer Tastatur)
            If (keyData And (Keys.Control Or Keys.Alt)) = Keys.None Then
                Select Case keyData And Keys.KeyCode
                    Case Keys.Add, Keys.Oemplus : StepSensitivity(-1) : Return True
                    Case Keys.Subtract, Keys.OemMinus : StepSensitivity(+1) : Return True
                End Select
            End If
            Select Case keyData
                Case Keys.PageDown, Keys.Right : MoveView(WindowSec) : Return True
                Case Keys.PageUp, Keys.Left : MoveView(-WindowSec) : Return True
                Case Keys.P : TogglePlay() : Return True
            End Select
            Return MyBase.ProcessCmdKey(msg, keyData)
        End Function

        Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
            _timer.Stop()
            MyBase.OnFormClosed(e)
        End Sub

    End Class

End Namespace
