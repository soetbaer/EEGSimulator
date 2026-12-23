Option Strict On

Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    ''' <summary>Abschnitt VEP: Untersuchungsraum, Kurven beider Augen, Messwerte, Regler und Lektionen.</summary>
    Public Class VepPage
        Inherits EvokedPage(Of VepSettings)

        Private Shared ReadOnly CheckOptions As Double() = {15, 13, 10, 4.4}
        Private Shared ReadOnly AverageOptions As Integer() = {1, 10, 25, 50, 100, 200}
        Private Shared ReadOnly RateOptions As Double() = {1.7, 2, 8.3}
        Private Shared ReadOnly LowCuts As Double() = {0.5, 5}
        Private Shared ReadOnly HighCuts As Double() = {30, 100, 200}
        Private Shared ReadOnly Windows As Integer() = {250, 500}
        Private Shared ReadOnly Gains As Double() = {2, 5, 10, 20}
        Private Shared ReadOnly Groups As Integer() = {10, 20, 40}

        Private _result As VepResult
        Private ReadOnly _scene As New VepSceneView()
        Private ReadOnly _curves As New EvokedTraceView With {.SelectedMarker = 1}

        Private ReadOnly _eye As New SegmentBar({"Rechtes Auge", "Linkes Auge"}, AccessibleRole.RadioButton, subtle:=True)
        Private ReadOnly _cmbRoom As New ComboBox()
        Private ReadOnly _distance As New SliderRow("Abstand Auge bis Monitor", "cm", 60, 160)
        Private ReadOnly _cmbCheck As New ComboBox()
        Private ReadOnly _lblAngle As New Label()
        Private ReadOnly _tglPatch As New ToggleSwitch()
        Private ReadOnly _tglGlasses As New ToggleSwitch()
        Private ReadOnly _tglRelaxed As New ToggleSwitch()
        Private ReadOnly _cmbGaze As New ComboBox()
        Private ReadOnly _cmbPupil As New ComboBox()
        Private ReadOnly _cmbReference As New ComboBox()
        Private ReadOnly _impedance As New SliderRow("Übergangswiderstand", "kΩ", 1, 20)
        Private ReadOnly _contrast As New SliderRow("Kontrast", "%", 20, 100)
        Private ReadOnly _tglLag As New ToggleSwitch()
        Private ReadOnly _cmbRate As New ComboBox()
        Private ReadOnly _cmbAverages As New ComboBox()
        Private ReadOnly _cmbLow As New ComboBox()
        Private ReadOnly _cmbHigh As New ComboBox()
        Private ReadOnly _cmbWindow As New ComboBox()
        Private ReadOnly _cmbGain As New ComboBox()
        Private ReadOnly _cmbFinding As New ComboBox()
        Private ReadOnly _cmbGroup As New ComboBox()
        Private ReadOnly _btnNorm As FlatButton
        Private ReadOnly _btnBook As FlatButton
        Private ReadOnly _lblNorm As New Label()

        Public Sub New()
            MyBase.New(VepLessons.Create())
            _btnNorm = SmallButton("Normwerte ermitteln")
            _btnBook = SmallButton("Wieder Lehrbuchwerte verwenden")
            AddHandler _scene.PointClicked, AddressOf SelectPoint
            _curves.AccessibleDescription = "Je Auge zwei Durchgänge, negativ nach oben. Pfeil auf und ab wählt Auge und Marker, Pfeil links und rechts verschiebt den Marker."
            AddHandler _curves.TraceSelected, Sub(eye) SelectEye(eye)
            AddHandler _curves.MarkerMoved, Sub(eye, marker, ms)
                                                Settings.Markers(eye)(marker) = ms
                                                Recompute(simulate:=False)
                                            End Sub
            BuildLeadTab()
            BuildDeviceTab()
            BuildSignalTab()
            BuildFrame(_scene, "Untersuchungsraum mit Person, Elektroden und Monitor", _curves, "VEP beider Augen", "Elektroden, Auge, Monitor und Raum")
        End Sub

        Protected Overrides ReadOnly Property FreeText As String =
            "Richten Sie rechts Raum, Monitor und Gerät ein und wählen Sie einen Befund. Die Marker in den Kurven lassen sich ziehen. Hier steht laufend, ob die Untersuchung stimmt und was die Werte bedeuten."

        ' =====================================================================
        '  Regler
        ' =====================================================================

        ''' <summary>Reiter »Ableitung«: Raum, Monitor, Person, Elektroden.</summary>
        Private Sub BuildLeadTab()
            Dim flow = Options.Page(Lesson.TabLead)
            ControlPane.AddSection(flow, "Gemessenes Auge")
            AddSegments(flow, _eye, Sub(i) SelectEye(i))
            AddToggle(flow, _tglPatch, "Anderes Auge abgedeckt", Sub(v) Settings.Patched = v)
            AddToggle(flow, _tglGlasses, "Trägt die eigene Brille", Sub(v) Settings.Glasses = v)
            ControlPane.AddSubLabel(flow, "Blick")
            AddCombo(flow, _cmbGaze, "Blick", {"auf den Fixpunkt", "schweift ab, müde", "auf den unteren Rand", "am Monitor vorbei"}, Sub(i) Settings.Gaze = CType(i, VepGaze))
            ControlPane.AddSubLabel(flow, "Pupillen")
            AddCombo(flow, _cmbPupil, "Pupillen", {"normal weit", "eng", "weit (nach Augentropfen)"}, Sub(i) Settings.Pupil = CType(i, VepPupil))

            ControlPane.AddSection(flow, "Raum und Monitor")
            ControlPane.AddSubLabel(flow, "Licht im Raum")
            AddCombo(flow, _cmbRoom, "Licht im Raum", {"leicht abgedunkelt", "hell", "völlig dunkel"}, Sub(i) Settings.Room = CType(i, VepRoom))
            AddSlider(flow, _distance, Sub(v) Settings.DistanceCm = v)
            ControlPane.AddSubLabel(flow, "Kantenlänge eines Karos")
            AddCombo(flow, _cmbCheck, "Kantenlänge eines Karos", {"15 mm (Standard)", "13 mm", "10 mm", "4,4 mm (kleine Karos)"}, Sub(i) Settings.CheckMm = CheckOptions(i))
            _lblAngle.Font = Theme.FontSmall
            _lblAngle.Size = New Size(ControlWidth, 36)
            _lblAngle.Margin = New Padding(0, 0, 0, 2)
            flow.Controls.Add(_lblAngle)

            ControlPane.AddSection(flow, "Elektroden")
            ControlPane.AddSubLabel(flow, "Referenz (+)")
            AddCombo(flow, _cmbReference, "Referenz", {"Fz", "verbundene Ohren (A1 und A2)"}, Sub(i) Settings.EarReference = (i = 1))
            AddSlider(flow, _impedance, Sub(v) Settings.Impedance = v)
            AddToggle(flow, _tglRelaxed, "Nacken entspannt", Sub(v) Settings.Relaxed = v)
        End Sub

        ''' <summary>Reiter »Gerät«: Reiz, Mitteln, Filter, Anzeige.</summary>
        Private Sub BuildDeviceTab()
            Dim flow = Options.Page(Lesson.TabDevice)
            ControlPane.AddSection(flow, "Mitteln")
            ControlPane.AddLabel(flow, "Mittelungen je Durchgang", "DGKN: 50 bis 100")
            AddCombo(flow, _cmbAverages, "Mittelungen je Durchgang", AverageOptions.Select(Function(n) If(n = 1, "1 Reiz, nicht gemittelt", $"{n} Reize")), Sub(i) Settings.Averages = AverageOptions(i))
            ControlPane.AddSection(flow, "Reiz")
            ControlPane.AddLabel(flow, "Musterwechsel je Sekunde", "DGKN: 1 bis 2, ungerade Zahl")
            AddCombo(flow, _cmbRate, "Musterwechsel je Sekunde", RateOptions.Select(Function(r) NerveReport.Num(r, 1)), Sub(i) Settings.Rate = RateOptions(i))
            AddSlider(flow, _contrast, Sub(v) Settings.Contrast = v)
            AddToggle(flow, _tglLag, "Monitorverzug ausgeglichen", Sub(v) Settings.LagCorrected = v)

            ControlPane.AddSection(flow, "Aufzeichnung")
            ControlPane.AddLabel(flow, "Hochpass", "DGKN: höchstens 0,5 Hz")
            AddCombo(flow, _cmbLow, "Hochpass", LowCuts.Select(Function(v) $"{NerveReport.Num(v, If(v < 1, 1, 0))} Hz"), Sub(i) Settings.LowCut = LowCuts(i))
            ControlPane.AddLabel(flow, "Tiefpass", "DGKN: mindestens 100 Hz")
            AddCombo(flow, _cmbHigh, "Tiefpass", HighCuts.Select(Function(v) $"{NerveReport.Num(v, 0)} Hz"), Sub(i) Settings.HighCut = HighCuts(i))
            ControlPane.AddLabel(flow, "Analysezeit", "500 ms bei sehr später Antwort")
            AddCombo(flow, _cmbWindow, "Analysezeit", Windows.Select(Function(v) $"{v} ms"), Sub(i) Settings.WindowMs = Windows(i))
            AddGain(flow, _cmbGain, Gains.Select(Function(v) $"{v} µV je Skalenteil"), Sub(i) Settings.Gain = Gains(i))
            AddAutoMarkers(flow)
        End Sub

        ''' <summary>Reiter »Signal«: Befund und eigene Normwerte.</summary>
        Private Sub BuildSignalTab()
            Dim flow = Options.Page(Lesson.TabSignal)
            ControlPane.AddSection(flow, "Befund")
            ControlPane.AddHint(flow, "Wie geht es den Sehnerven der Person?")
            AddCombo(flow, _cmbFinding, "Befund", VepReport.FindingNames, Sub(i) Settings.Finding = CType(i, VepFinding))

            ControlPane.AddSection(flow, "Eigene Normwerte")
            ControlPane.AddHint(flow, "Misst gesunde Personen mit den jetzigen Einstellungen von Raum, Monitor und Gerät.")
            ControlPane.SetupCombo(_cmbGroup, Groups.Select(Function(n) $"{n} gesunde Personen"))
            _cmbGroup.AccessibleName = "Größe der Gruppe"
            flow.Controls.Add(_cmbGroup)
            flow.Controls.Add(_btnNorm)
            flow.Controls.Add(_btnBook)
            _lblNorm.Font = Theme.FontSmall
            _lblNorm.ForeColor = Theme.TextDark
            _lblNorm.Size = New Size(ControlWidth, 150)
            _lblNorm.Margin = New Padding(0, 4, 0, 0)
            flow.Controls.Add(_lblNorm)
            AddHandler _btnNorm.Click, Sub()
                                           Settings.Norm = VepSimulator.CollectNorm(Settings, Groups(_cmbGroup.SelectedIndex))
                                           Recompute(simulate:=False)
                                       End Sub
            AddHandler _btnBook.Click, Sub()
                                           Settings.Norm = Nothing
                                           Recompute(simulate:=False)
                                           _btnNorm.Focus()
                                       End Sub
        End Sub

        Private Sub SelectEye(eye As Integer)
            Settings.Eye = eye
            _eye.SelectedIndex = eye
            Recompute(simulate:=False)
        End Sub

        Protected Overrides Sub ShowSettings()
            _eye.SelectedIndex = Settings.Eye
            _tglPatch.Checked = Settings.Patched
            _tglGlasses.Checked = Settings.Glasses
            _tglRelaxed.Checked = Settings.Relaxed
            _tglLag.Checked = Settings.LagCorrected
            _cmbGaze.SelectedIndex = CInt(Settings.Gaze)
            _cmbPupil.SelectedIndex = CInt(Settings.Pupil)
            _cmbRoom.SelectedIndex = CInt(Settings.Room)
            _distance.Value = Settings.DistanceCm
            _cmbCheck.SelectedIndex = Array.IndexOf(CheckOptions, Settings.CheckMm)
            _cmbReference.SelectedIndex = If(Settings.EarReference, 1, 0)
            _impedance.Value = Settings.Impedance
            _contrast.Value = Settings.Contrast
            _cmbRate.SelectedIndex = Array.IndexOf(RateOptions, Settings.Rate)
            _cmbAverages.SelectedIndex = Array.IndexOf(AverageOptions, Settings.Averages)
            _cmbLow.SelectedIndex = Array.IndexOf(LowCuts, Settings.LowCut)
            _cmbHigh.SelectedIndex = Array.IndexOf(HighCuts, Settings.HighCut)
            _cmbWindow.SelectedIndex = Array.IndexOf(Windows, Settings.WindowMs)
            _cmbGain.SelectedIndex = Array.IndexOf(Gains, Settings.Gain)
            _cmbFinding.SelectedIndex = CInt(Settings.Finding)
            _cmbGroup.SelectedIndex = Array.IndexOf(Groups, 20)
        End Sub

        ' =====================================================================
        '  Berechnung und Anzeige
        ' =====================================================================

        Protected Overrides Function CloneOf(preset As VepSettings) As VepSettings
            Return preset.Clone()
        End Function

        Protected Overrides Sub ClearMarkers()
            Settings.ClearMarkers()
        End Sub

        Protected Overrides Sub Simulate()
            _result = VepSimulator.Compute(Settings)
        End Sub

        Protected Overrides Function ScenePoints() As ScenePoint()
            Return VepSceneView.PointsFor(Settings)
        End Function

        Protected Overrides Function Rows() As List(Of MeasuredValue)
            Return VepReport.Rows(Settings, _result)
        End Function

        Protected Overrides Function Describe() As List(Of InfoBlock)
            Return VepReport.Describe(Settings, _result)
        End Function

        Protected Overrides Sub Redraw(pointKey As String)
            _scene.SetState(Settings, pointKey)
            _curves.SetTraces({TraceOf(0), TraceOf(1)}, _result.WindowMs, VepSimulator.StepMs)
            _curves.SelectedTrace = Settings.Eye

            Dim fits = Math.Abs(Settings.CheckMinutes / Settings.TargetMinutes - 1) <= 0.1
            _lblAngle.Text = $"Sehwinkel eines Karos: {NerveReport.Num(Settings.CheckMinutes, 0)} Bogenminuten" & vbCrLf &
                             $"Für {NerveReport.Num(Settings.TargetMinutes, 0)} Bogenminuten: {NerveReport.Num(Settings.IdealDistanceCm, 0)} cm Abstand"
            _lblAngle.ForeColor = If(fits, Theme.GoodText, Theme.WarnText)

            _btnBook.Visible = Settings.Norm IsNot Nothing
            _lblNorm.Text = NormSummary()
        End Sub

        Private Function TraceOf(eye As Integer) As EvokedTrace
            Dim data = _result.Eyes(eye)
            Return New EvokedTrace With {
                .Title = If(eye = 0, "Rechtes Auge", "Linkes Auge"),
                .Notes = {If(Settings.Averages = 1, "nicht gemittelt", $"{Settings.Averages} Mittelungen"), "2 Durchgänge"},
                .Warning = If(data.Measurable, "", "P100 nicht erkennbar"),
                .Runs = data.Runs, .Mean = data.Mean, .Gain = Settings.Gain, .Baseline = 0.48F,
                .Limit = VepReport.P100Limit(Settings).Limit, .LimitName = If(eye = 1, "Grenze P100", ""),
                .Markers = {New EvokedMarker With {.Name = "N75", .Ms = _result.Latency(Settings, eye, 0), .LabelLeft = True},
                            New EvokedMarker With {.Name = "P100", .Ms = _result.Latency(Settings, eye, 1)}}}
        End Function

        Private Function NormSummary() As String
            Dim n = Settings.Norm
            If n Is Nothing Then Return "Zurzeit gelten Beispielwerte aus dem Lehrbuch."
            Dim num = Function(v As Double) NerveReport.Num(v, 1)
            Return String.Join(vbCrLf, {
                $"P100, {n.Persons} Personen",
                $"Mittelwert {num(n.Mean)} ms, SD {num(n.Sd)} ms",
                $"Grenze: {num(n.Mean)} + 2,5 × {num(n.Sd)} = {num(n.Limit)} ms",
                "",
                "Seitenunterschied",
                $"Mittelwert {num(n.SideMean)} ms, SD {num(n.SideSd)} ms",
                $"Grenze: {num(n.SideLimit)} ms"})
        End Function

    End Class

End Namespace
