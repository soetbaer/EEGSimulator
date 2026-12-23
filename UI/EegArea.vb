Option Strict On

Imports System.Diagnostics
Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Dsp
Imports NeuroSim.Services
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    ''' <summary>Bereich EEG: Kurven, Frequenz-Ansicht, Regler und die Lektionen aus dem <see cref="LessonCatalog"/>.</summary>
    Public Class EegArea
        Inherits AreaPage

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
        Private ReadOnly _titles As (Chapter As String, Title As String)()
        Private _lessonIndex As Integer
        Private _lessonMode As Boolean = True
        Private _suspend As Boolean

        ' ---------- Steuerelemente ----------
        Private ReadOnly _eeg As New EegView()
        Private ReadOnly _spectrum As New SpectrumView()
        Private ReadOnly _left As LessonPane
        Private ReadOnly _right As New ControlPane()
        Private ReadOnly _cmbLowCut As New ComboBox()
        Private ReadOnly _cmbHiCut As New ComboBox()
        Private ReadOnly _tglNotch As New ToggleSwitch()
        Private ReadOnly _tglEcg As New ToggleSwitch()
        Private ReadOnly _tglRaw As New ToggleSwitch()
        Private ReadOnly _tglRemoved As New ToggleSwitch()
        Private ReadOnly _lblSens As New Label()
        Private _btnSensMinus As Button
        Private _btnSensPlus As Button
        Private ReadOnly _lblEcg As New Label()
        Private _btnEcgMinus As Button
        Private _btnEcgPlus As Button
        Private ReadOnly _partToggles As New Dictionary(Of SignalPart, ToggleSwitch)
        Private ReadOnly _imp As New ImpedanceView()
        Private ReadOnly _cmbMontage As New ComboBox()
        Private ReadOnly _lblMontage As New Label()
        Private ReadOnly _montageView As New MontageView()
        Private ReadOnly _tglBridge As New ToggleSwitch()
        Private ReadOnly _cmbProvocation As New ComboBox()
        ' Reiter »Ableitung«: zeigt entweder die Verschaltung oder die Impedanzen
        Private ReadOnly _leadSwitch As New SegmentBar({"Verschaltung", "Impedanzen"}, AccessibleRole.RadioButton, subtle:=True)
        Private ReadOnly _leadMontage As New List(Of Control)
        Private ReadOnly _leadImpedance As New List(Of Control)

        Private _btnPlay As Button
        Private ReadOnly _lblTime As New Label()
        Private ReadOnly _tips As New ToolTip() With {.AutoPopDelay = 15000, .InitialDelay = 400}

        Private ReadOnly _timer As New System.Windows.Forms.Timer() With {.Interval = 15}
        Private ReadOnly _clock As New Stopwatch()
        Private _lastTick As Double
        Private _viewStart As Double

        Private Const WindowSec As Double = 10
        Private Const ControlWidth As Integer = ControlPane.ControlWidth

        Public Sub New()
            BackColor = Theme.AppBack
            _titles = _lessons.Select(Function(l) (l.Chapter, l.Title)).ToArray()
            _left = New LessonPane(_titles)
            _lessonIndex = AppSettings.LastLesson(Title, _titles)
            AddHandler _left.ModeChosen, Sub(lessonMode) SetMode(lessonMode)
            AddHandler _left.LessonChosen, Sub(index) ApplyLesson(index)

            Dim center = BuildCenter()
            BuildRight()
            Controls.Add(center)
            Controls.Add(_left)
            Controls.Add(_right)
            center.BringToFront()

            ' Namen für Bildschirmleser
            _eeg.AccessibleName = "EEG-Kurven"
            _eeg.AccessibleDescription = "Simulierte EEG-Kurven in der gewählten Verschaltung, rechts über links, unten EKG. Pfeil auf und ab oder ein Klick auf den Kanalnamen wählt den Kanal für die Frequenz-Ansicht. Klick auf die EKG-Kurve zeichnet das EKG größer, Rechtsklick kleiner."
            _spectrum.AccessibleName = "Frequenz-Ansicht"
            _imp.AccessibleName = "Impedanzen der Elektroden"
            _montageView.AccessibleName = "Kopfschema der Verschaltung"
            _cmbMontage.AccessibleName = "Verschaltung"
            AddHandler _timer.Tick, AddressOf OnTick
            AddHandler _eeg.ChannelClicked, AddressOf OnChannelClicked
            AddHandler _eeg.EcgAmplitudeClicked, AddressOf OnEcgAmplitudeClicked

            SetMode(lessonMode:=True)
        End Sub

        ' =====================================================================
        '  Schnittstelle zum Rahmen
        ' =====================================================================

        Public Overrides ReadOnly Property Title As String = "EEG"

        Public Overrides ReadOnly Property Summary As String =
            "Wie Verstärker, Verschaltungen, Filter und Impedanzen das EEG verändern. Dazu Artefakte, Hyperventilation und Fotostimulation."

        Public Overrides ReadOnly Property LessonCount As Integer
            Get
                Return _lessons.Count
            End Get
        End Property

        Public Overrides ReadOnly Property ChapterCount As Integer
            Get
                Return _left.ChapterCount
            End Get
        End Property

        Public Overrides ReadOnly Property LessonIndex As Integer
            Get
                Return _lessonIndex
            End Get
        End Property

        Public Overrides Sub Open(lessonMode As Boolean)
            SetMode(lessonMode)
        End Sub

        Public Overrides Sub Pause()
            If _timer.Enabled Then TogglePlay()
        End Sub

        ''' <summary>Eine Sekunde Alpha-Rhythmus aus Lektion 1 (P3-O1), negativ nach oben wie im EEG.</summary>
        Public Overrides ReadOnly Property PreviewWidths As Integer = 2

        Public Overrides Function PreviewCurve(points As Integer) As Single()
            Dim s = _lessons(0).Preset
            Dim ch = _sim.Mix(s.Montage, s.Parts, s.Impedances, s.SaltBridge, s.Provocation)(s.SelectedChannel)
            ' eine Kartenbreite zeigt eine Sekunde; die erste Sekunde dient nur zum Überblenden am Ende
            Dim rate = CInt(EegSimulator.SampleRate), total = points * PreviewWidths, blend = points \ 4
            Dim value = Function(i As Integer) -CSng(ch(rate + CInt(Math.Floor(i * rate / points))))
            Dim curve = Enumerable.Range(0, total).Select(
                Function(i)
                    Dim part = Math.Max(0.0F, CSng(i - (total - blend)) / blend)
                    Return If(part = 0, value(i), value(i) * (1 - part) + value(i - total) * part)
                End Function).ToArray()
            Dim peak = Math.Max(0.001F, curve.Max(Function(v) Math.Abs(v)))
            Return curve.Select(Function(v) v / peak).ToArray()
        End Function

        Public Overrides Function HandleKey(keyData As Keys, activeControl As Control) As Boolean
            If keyData = Keys.Escape Then Return _left.CloseOverview()
            ' P = Abspielen/Anhalten, Pfeiltasten und Bild auf/ab = blättern (wenn kein Eingabefeld aktiv ist)
            If TypeOf activeControl Is ComboBox OrElse TypeOf activeControl Is ImpedanceView Then Return False
            ' im Erklärtext blättern Bild auf/ab den Text
            If TypeOf activeControl Is InfoCard AndAlso (keyData = Keys.PageDown OrElse keyData = Keys.PageUp) Then Return False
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
            Return False
        End Function

        ' =====================================================================
        '  Aufbau der Oberfläche
        ' =====================================================================

        Private Sub BuildRight()
            BuildLeadTab()
            BuildDeviceTab()
            BuildSignalTab()

            ' Ereignisse
            AddHandler _cmbLowCut.SelectedIndexChanged, AddressOf OnControlChanged
            AddHandler _cmbHiCut.SelectedIndexChanged, AddressOf OnControlChanged
            AddHandler _tglNotch.CheckedChanged, AddressOf OnControlChanged
            AddHandler _tglEcg.CheckedChanged, AddressOf OnControlChanged
            AddHandler _tglRaw.CheckedChanged, AddressOf OnControlChanged
            AddHandler _tglRemoved.CheckedChanged, AddressOf OnControlChanged
        End Sub

        ''' <summary>Reiter »Ableitung«: Verschaltung oder Impedanzen, umschaltbar, damit alles ohne Scrollen passt.</summary>
        Private Sub BuildLeadTab()
            Dim flow = _right.Page(Lesson.TabLead)
            _leadSwitch.Size = New Size(ControlWidth, 34)
            _leadSwitch.Margin = New Padding(0, 6, 0, 0)
            AddHandler _leadSwitch.SegmentClicked, Sub(i) ShowLeadView(impedance:=(i = 1))
            flow.Controls.Add(_leadSwitch)

            ' ---- Verschaltung ----
            Dim first = flow.Controls.Count
            ControlPane.AddSection(flow, "Verschaltung (Montage)")
            ControlPane.AddHint(flow, "Welche Elektroden werden in jedem Kanal miteinander verglichen?")
            ControlPane.SetupCombo(_cmbMontage, Montages.All.Select(Function(m) m.Name))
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
            _leadMontage.AddRange(flow.Controls.Cast(Of Control)().Skip(first))

            ' ---- Impedanzen ----
            first = flow.Controls.Count
            ControlPane.AddSection(flow, "Impedanzen der Elektroden")
            flow.Controls.Add(New Label With {.Text = "Werte in kΩ. Klick: erhöhen, Rechtsklick: verringern. Tastatur: Pfeiltasten wählen die Elektrode, + und − ändern den Wert.",
                                              .Font = Theme.FontSmall, .ForeColor = Theme.TextMuted, .AutoSize = False,
                                              .Size = New Size(ControlWidth, 52), .Margin = New Padding(0, 0, 0, 2)})
            _imp.Size = New Size(ControlWidth, 290)
            _imp.Margin = New Padding(0, 0, 0, 4)
            flow.Controls.Add(_imp)
            ControlPane.SetupToggle(flow, _tglBridge, "Gelbrücke F3–C3 (zu niedrig)", ImpedanceView.ColTooLow)
            _tips.SetToolTip(_tglBridge, "Elektrodenpaste verbindet F3 und C3 leitend: Der Kanal F3-C3 wird fast flach.")
            Dim btnImpReset = MakeButton("Alle Impedanzen wieder gut", Theme.AccentLight, Theme.AccentDark)
            btnImpReset.Size = New Size(ControlWidth, 32)
            btnImpReset.Font = Theme.FontSmallBold
            btnImpReset.Margin = New Padding(0, 6, 0, 0)
            flow.Controls.Add(btnImpReset)
            AddHandler btnImpReset.Click, Sub()
                                              _settings.Impedances = CType(EegSimulator.DefaultImpedances.Clone(), Double())
                                              _settings.SaltBridge = False
                                              ApplySettingsToControls()
                                          End Sub
            AddHandler _imp.ValuesChanged, AddressOf OnControlChanged
            AddHandler _tglBridge.CheckedChanged, AddressOf OnControlChanged
            _leadImpedance.AddRange(flow.Controls.Cast(Of Control)().Skip(first))
            ShowLeadView(impedance:=False)
        End Sub

        Private Sub ShowLeadView(impedance As Boolean)
            Dim flow = _right.Page(Lesson.TabLead)
            flow.SuspendLayout()
            For Each c In _leadMontage
                c.Visible = Not impedance
            Next
            For Each c In _leadImpedance
                c.Visible = impedance
            Next
            flow.ResumeLayout()
            _leadSwitch.SelectedIndex = If(impedance, 1, 0)
        End Sub

        ''' <summary>Reiter »Gerät«: Filter, Amplitude, Anzeige.</summary>
        Private Sub BuildDeviceTab()
            Dim flow = _right.Page(Lesson.TabDevice)

            ' ---- Filter ----
            ControlPane.AddSection(flow, "Filter")
            ControlPane.AddLabel(flow, "LowCut (FU)  ·  Zeitkonstante (TC)", "dämpft langsame Wellen (z. B. Schwitzen)")
            ControlPane.SetupCombo(_cmbLowCut, LowCutOptions.Select(Function(t) LowCutLabel(t)))
            flow.Controls.Add(_cmbLowCut)
            _tips.SetToolTip(_cmbLowCut, "Hochpass: Wellen, die langsamer als die Grenzfrequenz sind, werden abgeschwächt." & vbCrLf &
                                         "Kleinere Zeitkonstante = stärkerer Filter.  TC = 1 / (2 · π · FU)")

            ControlPane.AddLabel(flow, "HiCut (FO)", "dämpft schnelle Wellen (z. B. Muskel-EMG)")
            ControlPane.SetupCombo(_cmbHiCut, HighCutOptions.Select(Function(f) HighCutLabel(f)))
            flow.Controls.Add(_cmbHiCut)
            _tips.SetToolTip(_cmbHiCut, "Tiefpass: Wellen, die schneller als die Grenzfrequenz sind, werden abgeschwächt.")

            ControlPane.AddSpacer(flow, 8)
            ControlPane.SetupToggle(flow, _tglNotch, "50-Hz-Filter (Notch)", Color.Empty)
            _tips.SetToolTip(_tglNotch, "Kerbfilter: schneidet gezielt den Netzbrumm bei 50 Hz heraus.")
            ControlPane.SetupToggle(flow, _tglEcg, "EKG-Filter", Color.Empty)
            _tips.SetToolTip(_tglEcg, "Erkennt die Herzschläge im EKG-Kanal und zieht das gemittelte EKG-Artefakt aus jedem EEG-Kanal ab.")

            ' ---- Amplitude ----
            ControlPane.AddSection(flow, "Amplitude")
            ControlPane.AddLabel(flow, "Empfindlichkeit (EEG)", "kleinere Zahl = größere Kurven")
            AddStepper(flow, _btnSensMinus, _lblSens, _btnSensPlus)
            _tips.SetToolTip(_btnSensMinus, "EEG-Kurven kleiner (größere µV/mm-Zahl). Tastatur: −. Das EKG bleibt gleich.")
            _tips.SetToolTip(_btnSensPlus, "EEG-Kurven größer (kleinere µV/mm-Zahl). Tastatur: +. Das EKG bleibt gleich.")
            AddHandler _btnSensMinus.Click, Sub() StepSensitivity(+1)
            AddHandler _btnSensPlus.Click, Sub() StepSensitivity(-1)
            _btnSensMinus.AccessibleName = "EEG-Kurven kleiner"
            _btnSensPlus.AccessibleName = "EEG-Kurven größer"

            ControlPane.AddLabel(flow, "Empfindlichkeit (EKG)", "unabhängig vom EEG")
            AddStepper(flow, _btnEcgMinus, _lblEcg, _btnEcgPlus)
            _btnEcgMinus.AccessibleName = "EKG-Kurve kleiner"
            _btnEcgPlus.AccessibleName = "EKG-Kurve größer"
            _tips.SetToolTip(_btnEcgMinus, "EKG-Kurve kleiner (größere µV/mm-Zahl). Auch per Rechtsklick auf die EKG-Kurve.")
            _tips.SetToolTip(_btnEcgPlus, "EKG-Kurve größer (kleinere µV/mm-Zahl). Auch per Klick auf die EKG-Kurve.")
            AddHandler _btnEcgMinus.Click, Sub() OnEcgAmplitudeClicked(Me, -1)
            AddHandler _btnEcgPlus.Click, Sub() OnEcgAmplitudeClicked(Me, 1)

            ' ---- Anzeige ----
            ControlPane.AddSection(flow, "Anzeige")
            ControlPane.SetupToggle(flow, _tglRaw, "Rohsignal grau unterlegen", Theme.TraceRaw)
            ControlPane.SetupToggle(flow, _tglRemoved, "Entfernten Anteil rot zeigen", Theme.Removed)
        End Sub

        ''' <summary>Zeile aus −, aktuellem Wert und +.</summary>
        Private Shared Sub AddStepper(flow As FlowLayoutPanel, ByRef minus As Button, value As Label, ByRef plus As Button)
            Dim row As New FlowLayoutPanel With {.FlowDirection = FlowDirection.LeftToRight, .WrapContents = False,
                                                 .Size = New Size(ControlWidth, 40), .Margin = New Padding(0, 2, 0, 4), .BackColor = Theme.Card}
            minus = MakeButton("−", Theme.AccentLight, Theme.AccentDark)
            plus = MakeButton("+", Theme.AccentLight, Theme.AccentDark)
            For Each b In {minus, plus}
                b.Size = New Size(52, 36)
                b.Font = Theme.FontHeading
                b.Margin = New Padding(0)
            Next
            value.AutoSize = False
            value.Size = New Size(ControlWidth - 52 * 2 - 18, 36)
            value.TextAlign = ContentAlignment.MiddleCenter
            value.Font = Theme.FontHeading
            value.ForeColor = Theme.TextDark
            value.Margin = New Padding(4, 0, 4, 0)
            row.Controls.AddRange({minus, value, plus})
            flow.Controls.Add(row)
        End Sub

        ''' <summary>Reiter »Signal«: Provokation, Hirnaktivität, Artefakte.</summary>
        Private Sub BuildSignalTab()
            Dim flow = _right.Page(Lesson.TabSignal)

            ' ---- Provokation ----
            ControlPane.AddSection(flow, "Provokation")
            ControlPane.AddHint(flow, "Augen öffnen und schließen, Hyperventilation (HV) oder Fotostimulation (FS)")
            ControlPane.SetupCombo(_cmbProvocation, ProvocationOptions.Select(Function(p) ProvocationLabel(p)))
            _cmbProvocation.AccessibleName = "Provokation"
            flow.Controls.Add(_cmbProvocation)
            _tips.SetToolTip(_cmbProvocation, "Spielt eine Provokation in die Aufnahme ein. Beschriftungen und Blitze erscheinen oben im EEG." & vbCrLf &
                                               "Hinweis: HV und FS sind stark verkürzt (in Wirklichkeit mehrere Minuten).")
            AddHandler _cmbProvocation.SelectedIndexChanged, AddressOf OnControlChanged

            ' ---- Bausteine ----
            ControlPane.AddSection(flow, "Signal-Bausteine")
            ControlPane.AddHint(flow, "Was steckt im simulierten EEG? Einzeln ein- und ausschalten.")
            ControlPane.AddSubLabel(flow, "Hirnaktivität")
            For Each d In PartCatalog.All.Where(Function(x) x.IsBrain)
                AddPartToggle(flow, d)
            Next
            ControlPane.AddSubLabel(flow, "Artefakte (Störungen)")
            For Each d In PartCatalog.All.Where(Function(x) Not x.IsBrain)
                AddPartToggle(flow, d)
            Next
        End Sub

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
            Const hintText As String = "Klick auf Kanalnamen: Frequenz-Ansicht" & vbLf & "Klick auf EKG-Kurve: größer, Rechtsklick: kleiner"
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
            AddHandler bar.Resize, Sub()
                                       ' reicht der Platz nicht, entfällt »von 66 s«
                                       _timeRoom = bar.ClientSize.Width - bar.Padding.Horizontal - _lblTime.Left
                                       UpdateTimeLabel()
                                       fitHint()
                                   End Sub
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

            ' Bei niedrigem Fenster gibt die Frequenz-Ansicht Höhe an die EEG-Kurven ab
            AddHandler center.Resize, Sub()
                                          Dim full = CInt(250 * DeviceDpi / 96.0F)
                                          specCard.Height = Math.Max(full * 2 \ 3, Math.Min(full, center.Height * 32 \ 100))
                                      End Sub

            center.Controls.Add(eegCard)
            center.Controls.Add(gap)
            center.Controls.Add(specCard)
            center.Controls.Add(bar)
            eegCard.BringToFront()
            Return center
        End Function

        Private Shared Function MakeButton(text As String, back As Color, fore As Color) As FlatButton
            Dim b As New FlatButton With {.Text = text, .Font = Theme.FontBold, .Height = 36, .Width = 120}
            b.SetColors(back, fore)
            Return b
        End Function

        Private Sub AddPartToggle(flow As FlowLayoutPanel, d As PartDescriptor)
            Dim t As New ToggleSwitch()
            ControlPane.SetupToggle(flow, t, d.Label, d.Color)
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
            _left.SetMode(lessonMode)
            If lessonMode Then
                ApplyLesson(_lessonIndex)
            Else
                UpdateInfo(resetScroll:=True)
            End If
        End Sub

        Private Sub ApplyLesson(index As Integer)
            If index < 0 OrElse index >= _lessons.Count Then Return
            If index <> _lessonIndex Then AppSettings.RememberLesson(Title, _titles, index)
            _lessonIndex = index
            _settings = _lessons(index).Preset.Clone()
            _left.SetLesson(index)
            ' Jede Lektion beginnt auf der ersten Seite, die Schreiblinie steht.
            ResetView()
            ApplySettingsToControls()
            UpdateInfo(resetScroll:=True)
            ' rechte Leiste passend zur Lektion
            ShowLeadView(_lessons(index).ShowImpedances)
            _right.ShowTab(_lessons(index).RightTab)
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
            ShowEcgSensitivity()
        End Sub

        Private Sub ShowEcgSensitivity()
            Dim hasEcg = _settings.Montage.EcgChannel >= 0
            _lblEcg.Text = SensLabel(_settings.EcgSensitivity)
            _btnEcgPlus.Enabled = hasEcg AndAlso _settings.EcgSensitivity > EcgSensitivityOptions.First()
            _btnEcgMinus.Enabled = hasEcg AndAlso _settings.EcgSensitivity < EcgSensitivityOptions.Last()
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

            ShowEcgSensitivity()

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
                blocks.Add(InfoBlock.Title(les.Title))
                blocks.AddRange(les.Blocks)
                blocks.Add(InfoBlock.Divider())
            Else
                blocks.Add(InfoBlock.Subtitle("Freier Simulator"))
                blocks.Add(InfoBlock.Title("Ausprobieren erwünscht!"))
                blocks.Add(InfoBlock.Para("Alle Regler sind frei. Stellen Sie rechts zusammen, was im EEG stecken soll, und probieren Sie die Filter aus. Hier erklärt die Anwendung laufend, was Ihre Einstellung bewirkt."))
            End If
            blocks.AddRange(Explainer.Describe(_settings, _chain, _sim, If(_peaks Is Nothing, 0, _peaks.Count), _ecgRemaining))
            _left.SetBlocks(blocks, resetScroll)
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

        Private _timeRoom As Integer = Integer.MaxValue

        Private Sub UpdateTimeLabel()
            Dim total = $"  von {EegSimulator.Duration.ToString("0", De)} s"
            Dim position As String
            If _sweep Then
                position = $"Schreibt bei {(_pageStart + _sweepPos).ToString("0.0", De)} s"
            Else
                Dim pageEnd = Math.Min(_viewStart + WindowSec, EegSimulator.Duration)
                position = $"{_viewStart.ToString("0", De)} – {pageEnd.ToString("0", De)} s"
            End If
            Dim fits = TextRenderer.MeasureText(position & total, _lblTime.Font).Width <= _timeRoom
            _lblTime.Text = If(fits, position & total, position)
        End Sub

        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing Then _timer.Dispose()
            MyBase.Dispose(disposing)
        End Sub

    End Class

End Namespace
