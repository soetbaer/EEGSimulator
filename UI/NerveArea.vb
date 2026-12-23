Option Strict On

Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Services
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    ''' <summary>Bereich Neurographie: Nervenschema, Reizantworten mit Markern, Messwerte, Regler und Lektionen.</summary>
    Public Class NerveArea
        Inherits AreaPage

        Private Shared ReadOnly PulseOptions As Double() = {0.1, 0.2, 0.5}
        Private Shared ReadOnly AverageOptions As Integer() = {1, 5, 20, 50, 100, 200}
        Private Shared ReadOnly MotorGains As Double() = {0.1, 1, 2, 5, 10}
        Private Shared ReadOnly SensoryGains As Double() = {2, 5, 10, 20}
        Private Shared ReadOnly FGains As Double() = {1, 2, 5, 10}
        Private Shared ReadOnly FSweeps As Integer() = {5, 10, 20}
        Private Shared ReadOnly FStimuli As Integer() = {10, 20}
        Private Const ControlWidth As Integer = ControlPane.ControlWidth

        ' ---------- Daten ----------
        Private ReadOnly _lessons As List(Of NerveLesson) = NerveLessons.Create()
        Private _settings As New NerveSettings()
        Private _result As NerveResult
        Private _pointKey As String = "1"
        Private ReadOnly _titles As (Chapter As String, Title As String)()
        Private _lessonIndex As Integer
        Private _lessonMode As Boolean = True
        Private _suspend As Boolean

        ' ---------- Steuerelemente ----------
        Private ReadOnly _left As LessonPane
        Private ReadOnly _right As New ControlPane()
        Private ReadOnly _schema As New NerveSchemaView()
        Private ReadOnly _points As New FlowLayoutPanel()
        Private ReadOnly _pointText As New Label()
        Private ReadOnly _curves As New NerveCurveView()
        Private ReadOnly _fwaves As New FWaveView()
        Private ReadOnly _values As New ValuesView()
        Private _valueCard As Panel
        Private _schemaCard As Panel
        Private _center As Panel
        Private _frame As Panel
        ''' <summary>Kleinste Höhe der Kurven bei 100 %.</summary>
        Private Const MinCurveHeight As Integer = 160

        Private ReadOnly _cmbNerve As New ComboBox()
        Private ReadOnly _study As New SegmentBar({"Motorisch", "Sensibel", "F-Welle"}, AccessibleRole.RadioButton, subtle:=True)
        Private ReadOnly _lblOnly As New Label()
        Private ReadOnly _temperature As New SliderRow("Hauttemperatur", "°C", 26, 36)
        Private ReadOnly _tglSwapped As New ToggleSwitch()
        Private ReadOnly _tglRelaxed As New ToggleSwitch()
        Private ReadOnly _tglAWave As New ToggleSwitch()
        Private ReadOnly _cmbSize As New ComboBox()
        Private ReadOnly _sizeControls As New List(Of Control)
        Private ReadOnly _distanceControls As New List(Of Control)
        Private ReadOnly _cmbStimuli As New ComboBox()
        Private ReadOnly _cmbSweep As New ComboBox()
        Private ReadOnly _fControls As New List(Of Control)
        Private ReadOnly _gainHint As New Label()
        Private ReadOnly _tglGround As New ToggleSwitch()
        Private ReadOnly _distances As SliderRow() = {New SliderRow("Strecke 1 bis 2", "mm", 50, 450), New SliderRow("Strecke 2 bis 3", "mm", 50, 450), New SliderRow("Reiz bis Ableitung", "mm", 60, 200)}
        Private ReadOnly _cmbSite As New ComboBox()
        Private ReadOnly _current As New SliderRow("Reizstärke", "mA", 0, CInt(NerveSimulator.MaxCurrent))
        Private ReadOnly _cmbPulse As New ComboBox()
        Private ReadOnly _cmbAverages As New ComboBox()
        Private ReadOnly _averageControls As New List(Of Control)
        Private ReadOnly _cmbGain As New ComboBox()
        Private ReadOnly _lblFilter As New Label()
        Private ReadOnly _cmbFinding As New ComboBox()
        Private ReadOnly _tips As New ToolTip() With {.AutoPopDelay = 15000, .InitialDelay = 400}

        Public Sub New()
            BackColor = Theme.AppBack
            _titles = _lessons.Select(Function(l) (l.Chapter, l.Title)).ToArray()
            _left = New LessonPane(_titles)
            _lessonIndex = AppSettings.LastLesson(Title, _titles)
            AddHandler _left.ModeChosen, Sub(lessonMode) SetMode(lessonMode)
            AddHandler _left.LessonChosen, Sub(index) ApplyLesson(index)
            Dim center = BuildCenter()
            BuildLeadTab()
            BuildDeviceTab()
            BuildSignalTab()
            Controls.Add(center)
            Controls.Add(_left)
            Controls.Add(_right)
            center.BringToFront()
            SetMode(lessonMode:=True)
        End Sub

        ' =====================================================================
        '  Schnittstelle zum Rahmen
        ' =====================================================================

        Public Overrides ReadOnly Property Title As String = "Neurographie"

        Public Overrides ReadOnly Property Summary As String =
            "Nerven an Arm und Bein reizen, ableiten und messen: Medianus, Ulnaris, Radialis, Peronaeus, Tibialis und Suralis."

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
            ' hier läuft nichts weiter
        End Sub

        Public Overrides Function HandleKey(keyData As Keys, activeControl As Control) As Boolean
            If keyData = Keys.Escape Then Return _left.CloseOverview()
            Return False
        End Function

        ''' <summary>Muskelantwort des N. medianus vom Handgelenk.</summary>
        Public Overrides Function PreviewCurve(points As Integer) As Single()
            Dim s = _lessons(0).Preset
            Dim trace = NerveSimulator.Compute(s).Traces(0).Samples
            Dim used = CInt(trace.Length * 0.8)
            Dim peak = trace.Skip(trace.Length \ 20).Max(Function(v) Math.Abs(v))
            Return Enumerable.Range(0, points).Select(Function(i) CSng(Math.Max(-1, Math.Min(1, trace(i * used \ points) / peak)))).ToArray()
        End Function

        ' =====================================================================
        '  Aufbau der Oberfläche
        ' =====================================================================

        Private Function BuildCenter() As Control
            _center = New Panel With {.Dock = DockStyle.Top, .Padding = New Padding(14, 12, 14, 14), .BackColor = Theme.AppBack}
            _frame = New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.AppBack, .AutoScroll = True}
            Dim center = _center

            ' ---- Schema mit den Punkten ----
            Dim schemaInner As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.Card, .Padding = New Padding(14, 8, 14, 6)}
            _schema.Dock = DockStyle.Fill
            _schema.AccessibleName = "Schema mit Reizorten, Ableitelektrode, Referenz und Erde"
            AddHandler _schema.PointClicked, AddressOf SelectPoint
            _points.Dock = DockStyle.Bottom
            _points.Height = 34
            _points.WrapContents = False
            _points.BackColor = Theme.Card
            _points.AccessibleName = "Reizorte und Elektroden"
            AddHandler _points.Resize, Sub() FitPointButtons()
            AddHandler _points.HandleCreated, Sub() FitPointButtons()
            AddHandler _points.DpiChangedAfterParent, Sub() FitPointButtons()
            _pointText.Dock = DockStyle.Bottom
            _pointText.Height = 40
            _pointText.Font = Theme.FontSmall
            _pointText.ForeColor = Theme.TextDark
            _pointText.Padding = New Padding(0, 4, 0, 0)
            AddHandler _pointText.TextChanged, Sub() PointBar.FitText(_pointText)
            ' Nicht am Resize des Textes selbst: Das liefe mitten im Andocken, und der Text bliebe an der alten Stelle liegen
            AddHandler schemaInner.Resize, Sub() PointBar.FitText(_pointText)
            schemaInner.Controls.Add(_schema)
            schemaInner.Controls.Add(_points)
            schemaInner.Controls.Add(_pointText)
            _schema.BringToFront()
            _schemaCard = Card(schemaInner, DockStyle.Top)

            ' ---- Kurven ----
            _curves.Dock = DockStyle.Fill
            _curves.AccessibleName = "Reizantworten"
            _curves.AccessibleDescription = "Eine Kurve je Reizort, negativ nach oben. Pfeil auf und ab wählt den Reizort, Pfeil links und rechts verschiebt den Latenzmarker."
            AddHandler _curves.SiteClicked, Sub(site) SelectSite(site)
            AddHandler _curves.MarkerMoved, Sub(site, ms)
                                                _settings.Markers(site) = ms
                                                Recompute(simulate:=False)
                                            End Sub
            _fwaves.Dock = DockStyle.Fill
            _fwaves.Visible = False
            _fwaves.AccessibleName = "F-Wellen"
            _fwaves.AccessibleDescription = "Alle Einzelreize untereinander, negativ nach oben. Pfeil auf und ab wählt den Marker, Pfeil links und rechts verschiebt ihn."
            AddHandler _fwaves.MarkerMoved, Sub(marker, ms)
                                                _settings.Markers(marker) = ms
                                                Recompute(simulate:=False)
                                            End Sub
            Dim curveCard = Card(_curves, DockStyle.Fill)
            curveCard.Controls.Add(_fwaves)

            ' ---- Messwerte ----
            _values.Dock = DockStyle.Fill
            _values.AccessibleName = "Messwerte"
            _valueCard = Card(_values, DockStyle.Bottom)

            center.Controls.Add(curveCard)
            center.Controls.Add(New Panel With {.Dock = DockStyle.Top, .Height = 12, .BackColor = Theme.AppBack})
            center.Controls.Add(_schemaCard)
            center.Controls.Add(New Panel With {.Dock = DockStyle.Bottom, .Height = 12, .BackColor = Theme.AppBack})
            center.Controls.Add(_valueCard)
            curveCard.BringToFront()

            AddHandler _frame.Resize, Sub() FitHeights()
            ' Anzeige beginnt oder die Skalierung wechselt: Beides ändert Höhen, ohne dass sich die Mitte selbst ändert
            AddHandler _frame.VisibleChanged, Sub() FitHeights()
            AddHandler _frame.DpiChangedAfterParent, Sub() FitHeights()
            _frame.Controls.Add(center)
            Return _frame
        End Function

        ''' <summary>
        ''' Teilt die Höhe auf Schema, Kurven und Messwerte auf. In niedrigen Fenstern rückt die Tabelle zusammen,
        ''' reicht der Platz auch dann nicht, lässt sich die Mitte verschieben.
        ''' </summary>
        ''' <remarks>
        ''' Muss bei jeder Größenänderung neu rechnen: Beim Start vergrößert Windows bei 125 oder 150 % auch Höhen,
        ''' die schon passend gesetzt waren. Die Tabelle verdeckte dadurch die Kurven.
        ''' </remarks>
        Private Sub FitHeights()
            If _frame Is Nothing Then Return
            Dim sc = DeviceDpi / 96.0F, room = _frame.Height
            _values.Compact = room < 600 * sc
            Dim table = CInt(_values.HeightFor(_values.RowCount) * sc)
            Dim schema = CInt(Math.Max(208 * sc, Math.Min(340 * sc, room * 0.35F)))
            _center.Height = Math.Max(room, schema + table + CInt((MinCurveHeight + 24) * sc) + _center.Padding.Vertical)
            _schemaCard.Height = schema
            _valueCard.Height = table
            _points.Height = CInt(34 * sc)
            PointBar.FitText(_pointText)
        End Sub

        Private Shared Function Card(content As Control, dock As DockStyle) As Panel
            Dim c As New Panel With {.Dock = dock, .Padding = New Padding(1), .BackColor = Theme.Border}
            c.Controls.Add(content)
            Return c
        End Function

        ''' <summary>Reiter »Ableitung«: Nerv, Messung, Temperatur, Elektroden, Strecke.</summary>
        Private Sub BuildLeadTab()
            Dim flow = _right.Page(Lesson.TabLead)
            ControlPane.AddSection(flow, "Nerv")
            ControlPane.SetupCombo(_cmbNerve, NerveCatalog.All.Select(Function(n) n.Name))
            _cmbNerve.AccessibleName = "Nerv"
            flow.Controls.Add(_cmbNerve)
            _study.Size = New Size(ControlWidth, 34)
            _study.Margin = New Padding(0, 2, 0, 2)
            flow.Controls.Add(_study)
            _lblOnly.Font = Theme.FontSmall
            _lblOnly.ForeColor = Theme.TextMuted
            _lblOnly.Size = New Size(ControlWidth, 20)
            _lblOnly.Margin = New Padding(0, 2, 0, 2)
            flow.Controls.Add(_lblOnly)
            Dim before = flow.Controls.Count
            ControlPane.AddLabel(flow, "Körpergröße", "Am Bein hängt die F-Latenz stark davon ab.")
            ControlPane.SetupCombo(_cmbSize, FWaveNorm.BodySizes)
            _cmbSize.AccessibleName = "Körpergröße"
            flow.Controls.Add(_cmbSize)
            _sizeControls.AddRange(flow.Controls.Cast(Of Control)().Skip(before))
            flow.Controls.Add(_temperature)
            ControlPane.SetupToggle(flow, _tglRelaxed, "Muskel entspannt", Color.Empty)
            ControlPane.AddSection(flow, "Elektroden")
            ControlPane.SetupToggle(flow, _tglGround, "Erde liegt richtig", NerveSchemaView.PointColor("E"))
            ControlPane.SetupToggle(flow, _tglSwapped, "Kathode und Anode vertauscht", NerveSchemaView.PointColor("1"))
            before = flow.Controls.Count
            ControlPane.AddSection(flow, "Gemessene Strecke")
            ControlPane.AddHint(flow, "Mit dem Maßband auf der Haut gemessen, von Kathode zu Kathode bzw. Kathode zu Ableitung.")
            _distanceControls.AddRange(flow.Controls.Cast(Of Control)().Skip(before))
            For Each d In _distances
                flow.Controls.Add(d)
            Next

            AddHandler _cmbNerve.SelectedIndexChanged, Sub()
                                                           If _suspend Then Return
                                                           ChangeStudy(NerveCatalog.All(_cmbNerve.SelectedIndex).Id, _settings.Sensory, _settings.FWave)
                                                       End Sub
            AddHandler _study.SegmentClicked, Sub(i) ChangeStudy(_settings.NerveId, sensory:=(i = 1), fwave:=(i = 2))
            AddHandler _cmbSize.SelectedIndexChanged, Sub()
                                                          If _suspend Then Return
                                                          _settings.BodySize = _cmbSize.SelectedIndex
                                                          _settings.ClearMeasurement()
                                                          Recompute()
                                                      End Sub
            AddHandler _tglRelaxed.CheckedChanged, Sub()
                                                       If _suspend Then Return
                                                       _settings.Relaxed = _tglRelaxed.Checked
                                                       Recompute()
                                                   End Sub
            AddHandler _temperature.ValueChanged, Sub()
                                                      _settings.Temperature = _temperature.Value
                                                      Recompute()
                                                  End Sub
            AddHandler _tglGround.CheckedChanged, Sub()
                                                      If _suspend Then Return
                                                      _settings.GroundBetween = _tglGround.Checked
                                                      Recompute()
                                                  End Sub
            AddHandler _tglSwapped.CheckedChanged, Sub()
                                                       If _suspend Then Return
                                                       _settings.Swapped = _tglSwapped.Checked
                                                       Recompute()
                                                   End Sub
            For i = 0 To _distances.Length - 1
                Dim row = _distances(i)
                Dim target = If(i = 2, 0, i)
                AddHandler row.ValueChanged, Sub()
                                                 _settings.MeasuredMm(target) = row.Value
                                                 Recompute(simulate:=False)
                                             End Sub
            Next
        End Sub

        ''' <summary>Reiter »Gerät«: Reiz, Verstärkung, Mitteln, Marker.</summary>
        Private Sub BuildDeviceTab()
            Dim flow = _right.Page(Lesson.TabDevice)
            ControlPane.AddSection(flow, "Reiz")
            ControlPane.AddLabel(flow, "Reizort", "Jeder Reizort hat seine eigene Reizstärke.")
            ControlPane.SetupCombo(_cmbSite, Array.Empty(Of String)())
            _cmbSite.AccessibleName = "Reizort"
            flow.Controls.Add(_cmbSite)
            flow.Controls.Add(_current)
            Dim btnMax = SmallButton("Alle Reizorte supramaximal")
            _tips.SetToolTip(btnMax, "Stellt überall die Reizstärke ein, die etwa 20 % über der maximalen Antwort liegt.")
            AddHandler btnMax.Click, Sub()
                                         _settings.SetSupramaximal()
                                         ApplySettings()
                                     End Sub
            flow.Controls.Add(btnMax)
            ControlPane.AddLabel(flow, "Reizdauer", "länger bei tief liegenden Nerven")
            ControlPane.SetupCombo(_cmbPulse, PulseOptions.Select(Function(p) $"{NerveReport.Num(p, 1)} ms"))
            _cmbPulse.AccessibleName = "Reizdauer"
            flow.Controls.Add(_cmbPulse)

            ControlPane.AddSection(flow, "Aufzeichnung")
            Dim first = flow.Controls.Count
            ControlPane.AddLabel(flow, "Zahl der Reize", "mindestens 10, einer alle 2 Sekunden")
            ControlPane.SetupCombo(_cmbStimuli, FStimuli.Select(Function(n) $"{n} Reize"))
            _cmbStimuli.AccessibleName = "Zahl der Reize"
            flow.Controls.Add(_cmbStimuli)
            ControlPane.AddLabel(flow, "Zeitachse", "DGKN: 10 ms je Skalenteil")
            ControlPane.SetupCombo(_cmbSweep, FSweeps.Select(Function(n) $"{n} ms je Skalenteil"))
            _cmbSweep.AccessibleName = "Zeitachse"
            flow.Controls.Add(_cmbSweep)
            _fControls.AddRange(flow.Controls.Cast(Of Control)().Skip(first))
            first = flow.Controls.Count
            ControlPane.AddLabel(flow, "Durchgänge mitteln", "mehr Durchgänge, weniger Rauschen")
            ControlPane.SetupCombo(_cmbAverages, AverageOptions.Select(Function(n) If(n = 1, "1 Durchgang", $"{n} Durchgänge")))
            _cmbAverages.AccessibleName = "Durchgänge mitteln"
            flow.Controls.Add(_cmbAverages)
            _averageControls.AddRange(flow.Controls.Cast(Of Control)().Skip(first))
            ControlPane.AddLabel(flow, "Verstärkung", "kleinere Zahl = größere Kurven")
            ControlPane.SetupCombo(_cmbGain, Array.Empty(Of String)())
            _cmbGain.AccessibleName = "Verstärkung"
            flow.Controls.Add(_cmbGain)
            _gainHint.Text = "Gilt für die M-Antwort links. Rechts der Trennlinie werden die F-Wellen zehnmal größer gezeigt (DGKN)."
            _gainHint.Font = Theme.FontSmall
            _gainHint.ForeColor = Theme.TextMuted
            _gainHint.Size = New Size(ControlWidth, 50)
            _gainHint.Margin = New Padding(0, 0, 0, 2)
            flow.Controls.Add(_gainHint)
            _fControls.Add(_gainHint)
            _lblFilter.Font = Theme.FontSmall
            _lblFilter.ForeColor = Theme.TextMuted
            _lblFilter.Size = New Size(ControlWidth, 20)
            _lblFilter.Margin = New Padding(0, 0, 0, 6)
            flow.Controls.Add(_lblFilter)
            Dim btnAuto = SmallButton("Marker automatisch setzen")
            AddHandler btnAuto.Click, Sub()
                                          Array.Clear(_settings.Markers, 0, _settings.Markers.Length)
                                          Recompute(simulate:=False)
                                      End Sub
            flow.Controls.Add(btnAuto)

            AddHandler _cmbSite.SelectedIndexChanged, Sub()
                                                          If Not _suspend Then SelectSite(_cmbSite.SelectedIndex)
                                                      End Sub
            AddHandler _current.ValueChanged, Sub()
                                                  _settings.Currents(_settings.ActiveSite) = _current.Value
                                                  Recompute()
                                              End Sub
            AddHandler _cmbStimuli.SelectedIndexChanged, Sub()
                                                             If _suspend Then Return
                                                             _settings.Stimuli = FStimuli(_cmbStimuli.SelectedIndex)
                                                             _settings.ClearMeasurement()
                                                             Recompute()
                                                         End Sub
            AddHandler _cmbSweep.SelectedIndexChanged, Sub()
                                                           If _suspend Then Return
                                                           _settings.FSweep = FSweeps(_cmbSweep.SelectedIndex)
                                                           Recompute()
                                                       End Sub
            AddHandler _cmbPulse.SelectedIndexChanged, Sub()
                                                           If _suspend Then Return
                                                           _settings.PulseMs = PulseOptions(_cmbPulse.SelectedIndex)
                                                           Recompute()
                                                       End Sub
            AddHandler _cmbAverages.SelectedIndexChanged, Sub()
                                                              If _suspend Then Return
                                                              _settings.Averages = AverageOptions(_cmbAverages.SelectedIndex)
                                                              Recompute()
                                                          End Sub
            AddHandler _cmbGain.SelectedIndexChanged, Sub()
                                                          If _suspend Then Return
                                                          If _settings.Study.F IsNot Nothing Then
                                                              _settings.FGain = FGains(_cmbGain.SelectedIndex)
                                                          ElseIf _settings.Study.Sensory Then
                                                              _settings.SensoryGain = SensoryGains(_cmbGain.SelectedIndex)
                                                          Else
                                                              _settings.MotorGain = MotorGains(_cmbGain.SelectedIndex)
                                                          End If
                                                          Recompute(simulate:=False)
                                                      End Sub
        End Sub

        ''' <summary>Reiter »Signal«: Befund.</summary>
        Private Sub BuildSignalTab()
            Dim flow = _right.Page(Lesson.TabSignal)
            ControlPane.AddSection(flow, "Befund")
            ControlPane.AddHint(flow, "Wie geht es dem Nerv? Die Auswahl passt zum gewählten Nerv.")
            ControlPane.SetupCombo(_cmbFinding, Array.Empty(Of String)())
            _cmbFinding.AccessibleName = "Befund"
            flow.Controls.Add(_cmbFinding)
            ControlPane.SetupToggle(flow, _tglAWave, "A-Welle (Axonreflex)", Color.Empty)
            AddHandler _tglAWave.CheckedChanged, Sub()
                                                     If _suspend Then Return
                                                     _settings.AWave = _tglAWave.Checked
                                                     Recompute()
                                                 End Sub
            AddHandler _cmbFinding.SelectedIndexChanged, Sub()
                                                             If _suspend Then Return
                                                             _settings.Finding = NerveReport.FindingsFor(_settings.Nerve)(_cmbFinding.SelectedIndex)
                                                             Array.Clear(_settings.Markers, 0, _settings.Markers.Length)
                                                             Recompute()
                                                         End Sub
        End Sub

        Private Shared Function SmallButton(text As String) As FlatButton
            Dim b = FlatButton.Secondary(text)
            b.Font = Theme.FontSmallBold
            b.Size = New Size(ControlWidth, 32)
            b.Margin = New Padding(0, 4, 0, 4)
            Return b
        End Function

        ' =====================================================================
        '  Modus, Lektionen, Auswahl
        ' =====================================================================

        Private Sub SetMode(lessonMode As Boolean)
            _lessonMode = lessonMode
            _left.SetMode(lessonMode)
            If lessonMode Then ApplyLesson(_lessonIndex) Else UpdateInfo(resetScroll:=True)
        End Sub

        Private Sub ApplyLesson(index As Integer)
            If index < 0 OrElse index >= _lessons.Count Then Return
            If index <> _lessonIndex Then AppSettings.RememberLesson(Title, _titles, index)
            _lessonIndex = index
            _settings = _lessons(index).Preset.Clone()
            _pointKey = _lessons(index).PointKey
            ' ein Reizort im Schema ist immer auch der gewählte Reizort
            Dim site = Array.FindIndex(_settings.Study.Stimuli, Function(p) p.Key = _pointKey)
            If site >= 0 Then _settings.ActiveSite = site
            _left.SetLesson(index)
            ApplySettings()
            UpdateInfo(resetScroll:=True)
            _right.ShowTab(_lessons(index).RightTab)
        End Sub

        ''' <summary>Neuer Nerv oder andere Messung: passende Reizstärke, frische Marker und Strecken. Technik und Befund bleiben.</summary>
        Private Sub ChangeStudy(id As NerveId, sensory As Boolean, fwave As Boolean)
            _settings.NerveId = id
            _settings.Sensory = sensory
            _settings.FWave = fwave AndAlso _settings.Nerve.F IsNot Nothing
            _settings.ActiveSite = 0
            If Not NerveReport.FindingsFor(_settings.Nerve).Contains(_settings.Finding) Then _settings.Finding = NerveFinding.Healthy
            _settings.SetSupramaximal()
            _settings.ClearMeasurement()
            _pointKey = "1"
            ApplySettings()
        End Sub

        Private Sub SelectSite(site As Integer)
            _settings.ActiveSite = site
            _pointKey = _settings.Study.Stimuli(site).Key
            ApplySettings(simulate:=False)
        End Sub

        Private Sub SelectPoint(key As String)
            If Char.IsDigit(key(0)) Then
                SelectSite(Array.FindIndex(_settings.Study.Stimuli, Function(p) p.Key = key))
            Else
                _pointKey = key
                ShowPoint()
            End If
        End Sub

        ''' <summary>Überträgt die Einstellungen in alle Regler und zeichnet neu.</summary>
        Private Sub ApplySettings(Optional simulate As Boolean = True)
            Dim study = _settings.Study
            Dim nerve = _settings.Nerve
            _suspend = True
            Try
                _cmbNerve.SelectedIndex = Array.FindIndex(NerveCatalog.All, Function(n) n.Id = _settings.NerveId)
                Dim isF = study.F IsNot Nothing
                Dim choices = {nerve.Motor IsNot Nothing, nerve.Sensory IsNot Nothing, nerve.F IsNot Nothing}
                _study.ShowSegments(choices)
                Dim hasChoice = choices.Count(Function(c) c) > 1
                _study.Visible = hasChoice
                _study.SelectedIndex = If(isF, 2, If(study.Sensory, 1, 0))
                _lblOnly.Visible = Not hasChoice
                _lblOnly.Text = "Rein sensibler Nerv, Messung antidrom."
                For Each c In _sizeControls
                    c.Visible = isF AndAlso study.F.DependsOnSize
                Next
                _cmbSize.SelectedIndex = _settings.BodySize
                _tglRelaxed.Visible = isF
                _tglRelaxed.Checked = _settings.Relaxed
                _tglAWave.Visible = isF
                _tglAWave.Checked = _settings.AWave
                For Each c In _distanceControls
                    c.Visible = Not isF
                Next
                For Each c In _fControls
                    c.Visible = isF
                Next
                _cmbStimuli.SelectedIndex = Math.Max(0, Array.IndexOf(FStimuli, _settings.Stimuli))
                _cmbSweep.SelectedIndex = Math.Max(0, Array.IndexOf(FSweeps, _settings.FSweep))
                _curves.Visible = Not isF
                _fwaves.Visible = isF
                _temperature.Value = CInt(_settings.Temperature)
                _tglGround.Checked = _settings.GroundBetween
                _tglSwapped.Checked = _settings.Swapped
                _distances(0).Visible = study.SegmentMm.Length > 0
                _distances(1).Visible = study.SegmentMm.Length > 1
                _distances(2).Visible = study.Sensory
                For i = 0 To study.SegmentMm.Length - 1
                    _distances(i).Value = CInt(_settings.DistanceMm(i))
                Next
                If study.Sensory Then _distances(2).Value = CInt(_settings.DistanceMm(0))

                Fill(_cmbSite, study.Stimuli.Select(Function(p) $"{p.Key}  {p.Name}"), _settings.ActiveSite)
                _cmbSite.Enabled = study.Stimuli.Length > 1
                _current.Value = CInt(_settings.Currents(_settings.ActiveSite))
                _cmbPulse.SelectedIndex = Math.Max(0, Array.IndexOf(PulseOptions, _settings.PulseMs))
                _cmbAverages.SelectedIndex = Math.Max(0, Array.IndexOf(AverageOptions, _settings.Averages))
                For Each c In _averageControls
                    c.Visible = study.Sensory
                Next
                Dim gains = If(isF, FGains, If(study.Sensory, SensoryGains, MotorGains))
                Fill(_cmbGain, gains.Select(Function(v) $"{NerveCurveView.GainText(v, study.AmplitudeUnit)} je Skalenteil"),
                     Array.IndexOf(gains, If(isF, _settings.FGain, If(study.Sensory, _settings.SensoryGain, _settings.MotorGain))))
                _lblFilter.Text = If(isF, "Filter nach DGKN: 100 Hz bis 10 kHz", If(study.Sensory, "Filter nach DGKN: 5 Hz bis 2 kHz", "Filter nach DGKN: 2 Hz bis 10 kHz"))
                Dim findings = NerveReport.FindingsFor(nerve)
                Fill(_cmbFinding, findings.Select(Function(f) NerveReport.FindingName(nerve, f)), Array.IndexOf(findings, _settings.Finding))
            Finally
                _suspend = False
            End Try
            BuildPointButtons()
            ShowPoint()
            Recompute(simulate)
        End Sub

        Private Shared Sub Fill(cmb As ComboBox, items As IEnumerable(Of String), selected As Integer)
            Dim list = items.Cast(Of Object)().ToArray()
            If Not cmb.Items.Cast(Of Object)().SequenceEqual(list) Then
                cmb.Items.Clear()
                cmb.Items.AddRange(list)
            End If
            cmb.SelectedIndex = Math.Max(0, selected)
        End Sub

        ' ---------- Punkte unter dem Schema ----------

        Private _pointStudy As NerveStudy

        Private Sub BuildPointButtons()
            If _pointStudy Is _settings.Study Then Return
            _pointStudy = _settings.Study
            _points.SuspendLayout()
            For Each old In _points.Controls.Cast(Of Control)().ToArray()
                old.Dispose()
            Next
            For Each p In _pointStudy.Points
                Dim key = p.Key
                Dim b As New FlatButton With {.Font = Theme.FontSmallBold, .Tag = p, .Margin = New Padding(0, 2, 6, 0), .AccessibleName = $"{p.Key}: {p.Name}{If(p.Sign = "", "", If(p.Sign = "+", ", Plus-Eingang", ", Minus-Eingang"))}"}
                b.FlatAppearance.BorderSize = 1
                AddHandler b.Click, Sub() SelectPoint(key)
                _points.Controls.Add(b)
            Next
            _points.ResumeLayout()
            FitPointButtons()
        End Sub

        ''' <summary>Mit Namen, wenn alle nebeneinanderpassen, sonst nur mit Ziffer oder Buchstabe.</summary>
        Private Sub FitPointButtons()
            Dim buttons = _points.Controls.Cast(Of Control)().ToList()
            If buttons.Count = 0 Then Return
            Dim sc = DeviceDpi / 96.0F
            Dim textOf = Function(b As Control, withName As Boolean) As String
                             Dim p = CType(b.Tag, NervePoint)
                             Return If(withName, $"{p.ShortLabel}  {p.Name}", p.ShortLabel)
                         End Function
            Dim widthOf = Function(text As String) TextRenderer.MeasureText(text, Theme.FontSmallBold.ForScreen(Me)).Width + CInt(14 * sc)
            Dim full = buttons.Sum(Function(b) widthOf(textOf(b, True)) + b.Margin.Horizontal) <= _points.ClientSize.Width
            For Each b In buttons
                b.Text = textOf(b, full)
                b.Size = New Size(Math.Max(CInt(40 * sc), widthOf(b.Text)), CInt(29 * sc))
            Next
        End Sub

        Private Sub ShowPoint()
            For Each b In _points.Controls.OfType(Of FlatButton)()
                Dim p = CType(b.Tag, NervePoint)
                Dim sel = (p.Key = _pointKey)
                Dim col = NerveSchemaView.PointColor(p.Key)
                b.SetColors(If(sel, col, Theme.Card), If(sel, Color.White, col))
                b.FlatAppearance.BorderColor = If(sel, col, Theme.TrackOff)
                b.AccessibleDescription = If(sel, "ausgewählt", "")
            Next
            Dim point = _settings.Study.Points.First(Function(p) p.Key = _pointKey)
            _pointText.Text = $"{If(point.IsStimulus, "Reizort " & point.Key & ", ", "")}{If(point.Key = "A", "Aktive Elektrode", point.Name)}{If(point.Sign = "", "", $" ({point.Sign})")}: {point.Text}"
            _schema.SetState(_settings, _pointKey)
        End Sub

        ' =====================================================================
        '  Berechnung
        ' =====================================================================

        Private Sub Recompute(Optional simulate As Boolean = True)
            If simulate OrElse _result Is Nothing Then _result = NerveSimulator.Compute(_settings)
            _schema.SetState(_settings, _pointKey)
            If _result.F Is Nothing Then _curves.SetData(_settings, _result) Else _fwaves.SetData(_settings, _result)
            Dim rows = NerveReport.Rows(_settings, _result)
            _values.SetRows(rows)
            FitHeights()
            UpdateInfo(resetScroll:=False)
        End Sub

        Private Sub UpdateInfo(resetScroll As Boolean)
            If _result Is Nothing Then Return
            Dim blocks As New List(Of InfoBlock)
            If _lessonMode Then
                Dim les = _lessons(_lessonIndex)
                blocks.Add(InfoBlock.Title(les.Title))
                blocks.AddRange(les.Blocks)
                blocks.Add(InfoBlock.Divider())
            Else
                blocks.Add(InfoBlock.Subtitle("Freier Simulator"))
                blocks.Add(InfoBlock.Title("Ausprobieren erwünscht!"))
                blocks.Add(InfoBlock.Para("Wählen Sie rechts Nerv, Reiz und Befund. Die Marker in den Kurven lassen sich ziehen. Hier steht laufend, ob die Technik stimmt und was die Werte bedeuten."))
            End If
            blocks.AddRange(NerveReport.Describe(_settings, _result))
            _left.SetBlocks(blocks, resetScroll)
        End Sub

    End Class

End Namespace
