Option Strict On

Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    ''' <summary>Abschnitt AEP: Kopfhörer, Hörbahn, Wellen I bis V, Messwerte, Regler und Lektionen.</summary>
    Public Class AepPage
        Inherits EvokedPage(Of AepSettings)

        Private Shared ReadOnly Maskings As Integer() = {20, 30, 40, 0}
        Private Shared ReadOnly Rates As Double() = {10, 11.3, 14.7, 31.3}
        Private Shared ReadOnly AverageCounts As Integer() = {100, 250, 500, 1000, 2000, 4000}
        Private Shared ReadOnly LowCuts As Integer() = {10, 50, 100, 150, 200, 500}
        Private Shared ReadOnly HighCuts As Integer() = {1000, 3000, 5000}
        Private Shared ReadOnly Windows As Integer() = {10, 20}
        Private Shared ReadOnly Gains As Double() = {0.1, 0.2, 0.5, 1}

        Private _result As AepResult
        Private ReadOnly _scene As New AepSceneView()
        Private ReadOnly _curves As New EvokedTraceView With {.PositiveUp = True}

        Private ReadOnly _side As New SegmentBar({"Rechtes Ohr", "Linkes Ohr"}, AccessibleRole.RadioButton, subtle:=True)
        Private ReadOnly _cmbView As New ComboBox()
        Private ReadOnly _tglWaves As New ToggleSwitch()
        Private ReadOnly _tglCanal As New ToggleSwitch()
        Private ReadOnly _tglHeadphones As New ToggleSwitch()
        Private ReadOnly _tglRelaxed As New ToggleSwitch()
        Private ReadOnly _impedance As New SliderRow("Übergangswiderstand", "kΩ", 1, 20)
        Private ReadOnly _intensity As New SliderRow("Lautstärke", "dB", 0, 110)
        Private ReadOnly _scale As New SegmentBar({"dB HL", "dB SPL"}, AccessibleRole.RadioButton, subtle:=True)
        Private ReadOnly _lblHeard As New Label()
        Private ReadOnly _cmbPolarity As New ComboBox()
        Private ReadOnly _cmbMasking As New ComboBox()
        Private ReadOnly _cmbRate As New ComboBox()
        Private ReadOnly _cmbAverages As New ComboBox()
        Private ReadOnly _cmbLow As New ComboBox()
        Private ReadOnly _cmbHigh As New ComboBox()
        Private ReadOnly _cmbWindow As New ComboBox()
        Private ReadOnly _cmbGain As New ComboBox()
        Private ReadOnly _cmbFinding As New ComboBox()
        Private ReadOnly _cmbShape As New ComboBox()
        Private ReadOnly _temperature As New SliderRow("Körpertemperatur", "°C", 30, 39)

        Public Sub New()
            MyBase.New(AepLessons.Create())
            AddHandler _scene.PointClicked, AddressOf SelectPoint
            _curves.AccessibleDescription = "Kurven mit den Wellen I, III und V, positiv nach oben. Pfeil links und rechts verschiebt den Marker, Pfeil hoch und runter wechselt ihn."
            AddHandler _curves.TraceSelected, Sub(i) If Settings.View = AepView.BothEars Then SelectSide(i)
            AddHandler _curves.MarkerMoved, Sub(i, marker, ms)
                                                Settings.Markers(Settings.Side)(marker) = ms
                                                Recompute(simulate:=False)
                                            End Sub
            BuildLeadTab()
            BuildDeviceTab()
            BuildSignalTab()
            BuildFrame(_scene, "Kopfhörer, Elektroden und Hörbahn", _curves, "Akustisch evozierte Potentiale", "Kopfhörer, Elektroden und Stationen der Hörbahn")
        End Sub

        Protected Overrides ReadOnly Property FreeText As String =
            "Bestimmen Sie zuerst die Hörschwelle. Stellen Sie dann 60 bis 70 dB darüber ein und wählen Sie rechts unter »Signal« einen Befund."

        Protected Overrides ReadOnly Property MinCurveHeight As Integer
            Get
                Return If(Settings.View = AepView.Polarities, 225, 170)
            End Get
        End Property

        ' =====================================================================
        '  Regler
        ' =====================================================================

        Private Sub BuildLeadTab()
            Dim flow = Options.Page(Lesson.TabLead)
            ControlPane.AddSection(flow, "Gereiztes Ohr")
            AddSegments(flow, _side, Sub(i) SelectSide(i))
            ControlPane.AddSubLabel(flow, "Kurven zeigen")
            ControlPane.SetupCombo(_cmbView, {"beide Ohren", "Sog, Druck und Summe", "Reizseite und Gegenseite"})
            _cmbView.AccessibleName = "Kurven zeigen"
            flow.Controls.Add(_cmbView)
            AddHandler _cmbView.SelectedIndexChanged, Sub() Show(Sub() Settings.View = CType(_cmbView.SelectedIndex, AepView))
            ControlPane.SetupToggle(flow, _tglWaves, "Auch II und IV beschriften", Color.Empty)
            AddHandler _tglWaves.CheckedChanged, Sub() Show(Sub() Settings.ShowAllWaves = _tglWaves.Checked)
            ControlPane.AddSection(flow, "Vorbereitung")
            AddToggle(flow, _tglCanal, "Rechter Gehörgang frei", Sub(v) Settings.CanalClear = v)
            AddToggle(flow, _tglHeadphones, "Kopfhörer: Rot rechts", Sub(v) Settings.HeadphonesCorrect = v)
            AddToggle(flow, _tglRelaxed, "Liegt entspannt", Sub(v) Settings.Relaxed = v)
            AddSlider(flow, _impedance, Sub(v) Settings.Impedance = v)
        End Sub

        Private Sub BuildDeviceTab()
            Dim flow = Options.Page(Lesson.TabDevice)
            ControlPane.AddSection(flow, "Klick")
            AddSlider(flow, _intensity, Sub(v) Settings.Intensity = v)
            AddSegments(flow, _scale, Sub(i)
                                          _scale.SelectedIndex = i
                                          Change(Sub() Settings.ShowsSpl = (i = 1))
                                      End Sub)
            _lblHeard.Font = Theme.FontSmall
            _lblHeard.ForeColor = Theme.TextDark
            _lblHeard.Size = New Size(ControlWidth, 38)
            flow.Controls.Add(_lblHeard)
            ControlPane.AddSubLabel(flow, "Rauschen auf dem Gegenohr")
            AddCombo(flow, _cmbMasking, "Rauschen auf dem Gegenohr", Maskings.Select(Function(v) If(v = 0, "aus", $"{v} dB leiser als der Klick")), Sub(i) Settings.MaskingBelow = Maskings(i))
            ControlPane.AddSubLabel(flow, "Reizart")
            AddCombo(flow, _cmbPolarity, "Reizart", {"Druck und Sog, dann addiert", "abwechselnd Druck und Sog", "nur Sog", "nur Druck"}, Sub(i) Settings.Polarity = CType(i, AepPolarity))
            ControlPane.AddLabel(flow, "Reizfrequenz", "10 bis 15 je Sekunde")
            AddCombo(flow, _cmbRate, "Reizfrequenz", Rates.Select(Function(v) $"{NerveReport.Num(v, If(v = Math.Floor(v), 0, 1))} Klicks je Sekunde"), Sub(i) Settings.Rate = Rates(i))
            ControlPane.AddSection(flow, "Aufzeichnung")
            ControlPane.AddSubLabel(flow, "Mittelungen")
            AddCombo(flow, _cmbAverages, "Mittelungen", AverageCounts.Select(Function(v) $"{v}"), Sub(i) Settings.Averages = AverageCounts(i))
            ControlPane.AddSubLabel(flow, "Untere Grenzfrequenz")
            AddCombo(flow, _cmbLow, "Untere Grenzfrequenz", LowCuts.Select(Function(v) $"{v} Hz"), Sub(i) Settings.LowCut = LowCuts(i))
            ControlPane.AddSubLabel(flow, "Obere Grenzfrequenz")
            AddCombo(flow, _cmbHigh, "Obere Grenzfrequenz", HighCuts.Select(Function(v) $"{v} Hz"), Sub(i) Settings.HighCut = HighCuts(i))
            ControlPane.AddSubLabel(flow, "Analysezeit")
            AddCombo(flow, _cmbWindow, "Analysezeit", Windows.Select(Function(v) $"{v} ms"), Sub(i) Settings.WindowMs = Windows(i))
            AddGain(flow, _cmbGain, Gains.Select(Function(v) $"{NerveReport.Num(v, If(v < 1, 1, 0))} µV je Skalenteil"), Sub(i) Settings.Gain = Gains(i))
            AddAutoMarkers(flow)
        End Sub

        Private Sub BuildSignalTab()
            Dim flow = Options.Page(Lesson.TabSignal)
            ControlPane.AddSection(flow, "Befund")
            ControlPane.AddHint(flow, "Wo ist die Hörbahn gestört?")
            AddCombo(flow, _cmbFinding, "Befund", AepReport.FindingNames, Sub(i)
                                                                               Settings.Finding = CType(i, AepFinding)
                                                                               Settings.HideLesion = False
                                                                           End Sub)
            ControlPane.AddSection(flow, "Person")
            ControlPane.AddSubLabel(flow, "Form der Wellen, alle normal")
            AddCombo(flow, _cmbShape, "Form der Wellen", AepReport.ShapeNames, Sub(i) Settings.Shape = CType(i, AepVariant))
            AddSlider(flow, _temperature, Sub(v) Settings.Temperature = v)
        End Sub

        ''' <summary>Ändert nur die Darstellung, die Marker bleiben stehen.</summary>
        Private Overloads Sub Show(apply As Action)
            If Suspend Then Return
            apply()
            Recompute(simulate:=False)
        End Sub

        Private Sub SelectSide(side As Integer)
            Settings.Side = side
            _side.SelectedIndex = side
            Recompute(simulate:=False)
        End Sub

        Protected Overrides Sub ShowSettings()
            _side.SelectedIndex = Settings.Side
            _cmbView.SelectedIndex = CInt(Settings.View)
            _tglWaves.Checked = Settings.ShowAllWaves
            _tglCanal.Checked = Settings.CanalClear
            _tglHeadphones.Checked = Settings.HeadphonesCorrect
            _tglRelaxed.Checked = Settings.Relaxed
            _impedance.Value = Settings.Impedance
            _intensity.Value = Settings.Intensity
            _scale.SelectedIndex = If(Settings.ShowsSpl, 1, 0)
            _cmbMasking.SelectedIndex = Array.IndexOf(Maskings, Settings.MaskingBelow)
            _cmbPolarity.SelectedIndex = CInt(Settings.Polarity)
            _cmbRate.SelectedIndex = Array.IndexOf(Rates, Settings.Rate)
            _cmbAverages.SelectedIndex = Array.IndexOf(AverageCounts, Settings.Averages)
            _cmbLow.SelectedIndex = Array.IndexOf(LowCuts, Settings.LowCut)
            _cmbHigh.SelectedIndex = Array.IndexOf(HighCuts, Settings.HighCut)
            _cmbWindow.SelectedIndex = Array.IndexOf(Windows, Settings.WindowMs)
            _cmbGain.SelectedIndex = Array.IndexOf(Gains, Settings.Gain)
            _cmbFinding.SelectedIndex = CInt(Settings.Finding)
            _cmbShape.SelectedIndex = CInt(Settings.Shape)
            _temperature.Value = Settings.Temperature
        End Sub

        ' =====================================================================
        '  Berechnung und Anzeige
        ' =====================================================================

        Protected Overrides Function CloneOf(preset As AepSettings) As AepSettings
            Return preset.Clone()
        End Function

        Protected Overrides Sub ClearMarkers()
            Settings.ClearMarkers()
        End Sub

        Protected Overrides Sub Simulate()
            _result = AepSimulator.Compute(Settings)
        End Sub

        Protected Overrides Function ScenePoints() As ScenePoint()
            Return AepSceneView.PointsFor(Settings)
        End Function

        Protected Overrides Function Rows() As List(Of MeasuredValue)
            Return AepReport.Rows(Settings, _result)
        End Function

        Protected Overrides Function Describe() As List(Of InfoBlock)
            Return AepReport.Describe(Settings, _result)
        End Function

        Protected Overrides Sub Redraw(pointKey As String)
            _scene.SetState(Settings, _result, pointKey)
            Dim ear = _result.Ears(Settings.Side)
            Dim mastoids = {"M2", "M1"}
            Select Case Settings.View
                Case AepView.BothEars
                    _curves.SetTraces(Enumerable.Range(0, 2).Select(Function(i) MainTrace(i, {"Rechtes Ohr", "Linkes Ohr"}(i), mastoids(i) & " − Cz")).ToArray(), Settings.WindowMs, AepSimulator.StepMs)
                    _curves.SelectedTrace = Settings.Side
                Case AepView.Polarities
                    _curves.SetTraces({MainTrace(Settings.Side, If(Settings.Polarity = AepPolarity.Added, "Summe", "Auswertung"), mastoids(Settings.Side) & " − Cz"),
                                       PlainTrace(ear.Suction, "Sog", "Membran weg vom Ohr"), PlainTrace(ear.Pressure, "Druck", "Membran zum Ohr hin")}, Settings.WindowMs, AepSimulator.StepMs)
                Case Else
                    _curves.SetTraces({MainTrace(Settings.Side, "Reizseite", mastoids(Settings.Side) & " − Cz"),
                                       PlainTrace(ear.Opposite, "Gegenseite", mastoids(1 - Settings.Side) & " − Cz")}, Settings.WindowMs, AepSimulator.StepMs)
            End Select
            _lblHeard.Text = String.Join(vbCrLf, Enumerable.Range(0, 2).Select(
                Function(i)
                    Dim e = _result.Ears(i)
                    Return $"{If(i = 0, "Rechts", "Links")}: {If(e.Sensation < 0, "Klick nicht gehört", $"gehört, {e.Sensation} dB über der Schwelle")}"
                End Function))
        End Sub

        ''' <summary>Ausgewertete Kurve eines Ohrs mit verschiebbaren Markern I, III und V.</summary>
        Private Function MainTrace(side As Integer, title As String, lead As String) As EvokedTrace
            Dim t = _result.Ears(side).Main
            Dim markers = Enumerable.Range(0, 3).Select(Function(w) New EvokedMarker With {.Name = AepSimulator.WaveNames(2 * w), .Ms = _result.Peak(Settings, side, w)}).ToList()
            If Settings.ShowAllWaves Then markers.AddRange({1, 3}.Select(Function(w) New EvokedMarker With {.Name = AepSimulator.WaveNames(w), .Ms = t.Peaks(w), .Movable = False}))
            Return New EvokedTrace With {
                .Title = title, .Notes = {lead, $"{Settings.Intensity} dB {If(Settings.ShowsSpl, "SPL", "HL")}", $"2 × {Settings.Averages}"}, .Warning = If(Double.IsNaN(t.Peaks(4)), "Welle V fehlt", ""),
                .Runs = t.Runs, .Mean = t.Mean, .Gain = Settings.Gain, .Baseline = 0.62F, .Markers = markers.ToArray(),
                .Limit = AepReport.PeakLimits(2).Ms, .LimitName = "Grenze V"}
        End Function

        Private Function PlainTrace(t As AepTrace, title As String, note As String) As EvokedTrace
            Return New EvokedTrace With {
                .Title = title, .Notes = {note}, .Runs = t.Runs, .Mean = t.Mean, .Gain = Settings.Gain, .Baseline = 0.62F,
                .Markers = Enumerable.Range(0, 5).Where(Function(w) w Mod 2 = 0 OrElse Settings.ShowAllWaves).
                    Select(Function(w) New EvokedMarker With {.Name = AepSimulator.WaveNames(w), .Ms = t.Peaks(w), .Movable = False}).ToArray()}
        End Function

    End Class

End Namespace
