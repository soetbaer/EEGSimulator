Option Strict On

Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    ''' <summary>Abschnitt MEP: Spule, Muskelantworten nach Reiz an Kopf und Wurzel, Messwerte, Regler und Lektionen.</summary>
    Public Class MepPage
        Inherits EvokedPage(Of MepSettings)

        Private Shared ReadOnly Windows As Integer() = {50, 100, 200}
        Private Shared ReadOnly Gains As Double() = {0.05, 0.1, 0.5, 1, 2, 5}

        Private _result As MepResult
        Private ReadOnly _scene As New MepSceneView()
        Private ReadOnly _curves As New EvokedTraceView With {.UnitName = "mV"}

        Private ReadOnly _side As New SegmentBar({"Rechts", "Links"}, AccessibleRole.RadioButton, subtle:=True)
        Private ReadOnly _muscle As New SegmentBar({"Hand", "Unterschenkel"}, AccessibleRole.RadioButton, subtle:=True)
        Private ReadOnly _coil As New SegmentBar({"Schmetterling", "Rundspule"}, AccessibleRole.RadioButton, subtle:=True)
        Private ReadOnly _tglTarget As New ToggleSwitch()
        Private ReadOnly _tglCurrent As New ToggleSwitch()
        Private ReadOnly _tglContracted As New ToggleSwitch()
        Private ReadOnly _height As New SliderRow("Körpergröße", "cm", 150, 200)
        Private ReadOnly _intensity As New SliderRow("Leistung des Reizgeräts", "%", 20, 100)
        Private ReadOnly _lblThreshold As New Label()
        Private ReadOnly _cmbPeripheral As New ComboBox()
        Private ReadOnly _cmbWindow As New ComboBox()
        Private ReadOnly _cmbGain As New ComboBox()
        Private ReadOnly _cmbFinding As New ComboBox()

        Public Sub New()
            MyBase.New(MepLessons.Create())
            AddHandler _scene.PointClicked, AddressOf SelectPoint
            _curves.AccessibleDescription = "Oben fünf Reize über dem Kopf, unten zwei Reize über der Nervenwurzel, negativ nach oben. Pfeil links und rechts verschiebt den Marker."
            AddHandler _curves.TraceSelected, Sub(i) SelectPoint(If(i = 0, "K", "W"))
            AddHandler _curves.MarkerMoved, Sub(i, marker, ms)
                                                Settings.Markers(Settings.Side)(i) = ms
                                                Recompute(simulate:=False)
                                            End Sub
            BuildLeadTab()
            BuildDeviceTab()
            BuildSignalTab()
            BuildFrame(_scene, "Spule, Bahn und Muskel mit Elektroden", _curves, "Muskelantworten nach Reiz an Kopf und Wurzel", "Spulen, Elektroden und Erde")
        End Sub

        Protected Overrides ReadOnly Property FreeText As String =
            "Suchen Sie zuerst die Schwelle am entspannten Muskel. Stellen Sie dann 130 % davon ein, lassen Sie leicht anspannen und wählen Sie rechts einen Befund."

        ' =====================================================================
        '  Regler
        ' =====================================================================

        Private Sub BuildLeadTab()
            Dim flow = Options.Page(Lesson.TabLead)
            ControlPane.AddSection(flow, "Muskel")
            AddSegments(flow, _muscle, Sub(i) SetMuscle(CType(i, MepMuscle)))
            AddSegments(flow, _side, Sub(i) SelectSide(i))
            AddToggle(flow, _tglContracted, "Leicht angespannt (10 bis 20 %)", Sub(v) Settings.Contracted = v)
            ControlPane.AddSection(flow, "Spule am Kopf")
            AddSegments(flow, _coil, Sub(i)
                                         _coil.SelectedIndex = i
                                         Change(Sub() Settings.Coil = CType(i, MepCoil))
                                     End Sub)
            AddToggle(flow, _tglTarget, "Über dem Zielgebiet", Sub(v) Settings.OnTarget = v)
            AddToggle(flow, _tglCurrent, "Richtig herum aufgelegt", Sub(v) Settings.CurrentCorrect = v)
            ControlPane.AddSection(flow, "Person")
            AddSlider(flow, _height, Sub(v) Settings.HeightCm = v)
        End Sub

        Private Sub BuildDeviceTab()
            Dim flow = Options.Page(Lesson.TabDevice)
            ControlPane.AddSection(flow, "Reizstärke")
            AddSlider(flow, _intensity, Sub(v) Settings.Intensity = v)
            _lblThreshold.Font = Theme.FontSmall
            _lblThreshold.ForeColor = Theme.TextDark
            _lblThreshold.Size = New Size(ControlWidth, 52)
            flow.Controls.Add(_lblThreshold)
            ControlPane.AddSection(flow, "Periphere Zeit")
            AddCombo(flow, _cmbPeripheral, "Periphere Zeit", {"Spule über der Wurzel", "aus der F-Welle berechnet"}, Sub(i) Settings.FromFWave = (i = 1))
            ControlPane.AddSection(flow, "Aufzeichnung")
            ControlPane.AddLabel(flow, "Analysezeit", "Hand 50 ms, Bein 100 ms")
            AddCombo(flow, _cmbWindow, "Analysezeit", Windows.Select(Function(v) $"{v} ms"), Sub(i) Settings.WindowMs = Windows(i))
            AddGain(flow, _cmbGain, Gains.Select(Function(v) If(v < 0.5, $"{NerveReport.Num(v * 1000, 0)} µV je Skalenteil", $"{NerveReport.Num(v, If(v < 1, 1, 0))} mV je Skalenteil")), Sub(i) Settings.Gain = Gains(i))
            AddAutoMarkers(flow)
        End Sub

        Private Sub BuildSignalTab()
            Dim flow = Options.Page(Lesson.TabSignal)
            ControlPane.AddSection(flow, "Befund")
            ControlPane.AddHint(flow, "Wo ist die Leitung gestört?")
            AddCombo(flow, _cmbFinding, "Befund", MepReport.FindingNames, Sub(i)
                                                                               Settings.Finding = CType(i, MepFinding)
                                                                               Settings.HideLesion = False
                                                                           End Sub)
            flow.Controls.Add(New Label With {.Font = Theme.FontSmall, .ForeColor = Theme.TextDark, .Size = New Size(ControlWidth, 130), .Margin = New Padding(0, 10, 0, 0),
                              .Text = "So wird gerechnet:" & vbCrLf & vbCrLf & "Zentrale Zeit = Gesamtzeit − periphere Zeit" & vbCrLf & "ZML = KML − PML" & vbCrLf & vbCrLf & "Es zählt die kürzeste Zeit und die größte Antwort, nicht der Mittelwert."})
        End Sub

        Private Sub SetMuscle(muscle As MepMuscle)
            Change(Sub()
                       Settings.Muscle = muscle
                       Settings.WindowMs = If(muscle = MepMuscle.Hand, 50, 100)
                       Settings.Intensity = If(muscle = MepMuscle.Hand, 55, 73)
                       Settings.Gain = If(muscle = MepMuscle.Hand, 2, 1)
                   End Sub)
            Suspend = True
            ShowSettings()
            Suspend = False
        End Sub

        Private Sub SelectSide(side As Integer)
            Settings.Side = side
            _side.SelectedIndex = side
            Recompute(simulate:=False)
        End Sub

        Protected Overrides Sub ShowSettings()
            _side.SelectedIndex = Settings.Side
            _muscle.SelectedIndex = CInt(Settings.Muscle)
            _tglContracted.Checked = Settings.Contracted
            _coil.SelectedIndex = CInt(Settings.Coil)
            _tglTarget.Checked = Settings.OnTarget
            _tglCurrent.Checked = Settings.CurrentCorrect
            _height.Value = Settings.HeightCm
            _intensity.Value = Settings.Intensity
            _cmbPeripheral.SelectedIndex = If(Settings.FromFWave, 1, 0)
            _cmbWindow.SelectedIndex = Array.IndexOf(Windows, Settings.WindowMs)
            _cmbGain.SelectedIndex = Array.IndexOf(Gains, Settings.Gain)
            _cmbFinding.SelectedIndex = CInt(Settings.Finding)
        End Sub

        ' =====================================================================
        '  Berechnung und Anzeige
        ' =====================================================================

        Protected Overrides Function CloneOf(preset As MepSettings) As MepSettings
            Return preset.Clone()
        End Function

        Protected Overrides Sub ClearMarkers()
            Settings.ClearMarkers()
        End Sub

        Protected Overrides Sub Simulate()
            _result = MepSimulator.Compute(Settings)
        End Sub

        Protected Overrides Function ScenePoints() As ScenePoint()
            Return MepSceneView.PointsFor(Settings)
        End Function

        Protected Overrides Function Rows() As List(Of MeasuredValue)
            Return MepReport.Rows(Settings, _result)
        End Function

        Protected Overrides Function Describe() As List(Of InfoBlock)
            Return MepReport.Describe(Settings, _result)
        End Function

        Protected Overrides Sub Redraw(pointKey As String)
            _scene.SetState(Settings, pointKey)
            Dim m = _result.Sides(Settings.Side), limits = MepReport.Limits(Settings.Muscle)
            Dim gain = Settings.Gain
            _curves.SetTraces({
                New EvokedTrace With {
                    .Title = "Reiz am Kopf", .Notes = {$"{MepSimulator.TrialCount} einzelne Reize", $"{Settings.Intensity} % Leistung", If(Settings.Contracted, "angespannt", "entspannt")},
                    .Warning = If(m.Measurable, "", "keine sichere Antwort"), .Tint = EvokedArt.PathColor, .Runs = m.Trials, .Mean = m.Trials(0), .Gain = gain,
                    .Limit = If(Settings.Contracted, limits.Total, Double.NaN), .LimitName = "Grenze KML",
                    .Markers = {New EvokedMarker With {.Name = "KML", .Ms = _result.Total(Settings, Settings.Side), .LabelLeft = True}}},
                New EvokedTrace With {
                    .Title = "Reiz an der Wurzel", .Notes = {If(Settings.Muscle = MepMuscle.Hand, "HWK7", "LWK4/5"), If(Settings.FromFWave, "Zeit aus F-Welle", "gerade überschwellig"), "entspannt"},
                    .Tint = Theme.Teal, .Runs = m.RootTrials, .Mean = m.RootTrials(0), .Gain = Math.Max(1, gain),
                    .Limit = If(Settings.FromFWave, Double.NaN, limits.Peripheral), .LimitName = "Grenze PML",
                    .Markers = {New EvokedMarker With {.Name = "PML", .Ms = _result.Peripheral(Settings, Settings.Side), .LabelLeft = True}}}}, Settings.WindowMs, MepSimulator.StepMs)
            If pointKey = "K" OrElse pointKey = "W" Then _curves.SelectedTrace = If(pointKey = "K", 0, 1)
            _lblThreshold.Text = $"{m.Hits} von 10 Reizen lösen mindestens 50 µV aus." & vbCrLf & "Ruheschwelle: 5 von 10, Muskel entspannt." & vbCrLf & "Gemessen wird mit 130 % davon (DGKN)."
        End Sub

    End Class

End Namespace
