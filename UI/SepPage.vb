Option Strict On

Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    ''' <summary>Abschnitt SEP für Arme oder Beine: Weg des Reizes, Kurven von 1 bis 4 Kanälen, Messwerte, Regler und Lektionen.</summary>
    Public Class SepPage
        Inherits EvokedPage(Of SepSettings)

        Private Shared ReadOnly AverageOptions As Integer() = {1, 25, 100, 250, 500, 1000, 2000}
        Private Shared ReadOnly RateOptions As Double() = {3.7, 4.7, 5, 11.3}
        Private Shared ReadOnly Windows As Integer() = {50, 100}
        Private Shared ReadOnly Gains As Double() = {0.5, 1, 2, 5, 10}

        Private ReadOnly _limb As SepLimb
        Private _result As SepResult
        Private ReadOnly _scene As New SepSceneView()
        Private ReadOnly _curves As New EvokedTraceView()

        Private ReadOnly _side As New SegmentBar({"Reiz rechts", "Reiz links"}, AccessibleRole.RadioButton, subtle:=True)
        Private ReadOnly _channels As New SegmentBar({"1", "2", "3", "4"}, AccessibleRole.RadioButton, subtle:=True)
        Private ReadOnly _lblChannels As New Label()
        Private ReadOnly _cmbScalp As New ComboBox()
        Private ReadOnly _tglFrontNeck As New ToggleSwitch()
        Private ReadOnly _impedance As New SliderRow("Übergangswiderstand", "kΩ", 1, 20)
        Private ReadOnly _tglRelaxed As New ToggleSwitch()
        Private ReadOnly _temperature As New SliderRow("Hauttemperatur", "°C", 26, 36)
        Private ReadOnly _height As New SliderRow("Körpergröße", "cm", 150, 200)
        Private ReadOnly _cmbStrength As New ComboBox()
        Private ReadOnly _tglCathode As New ToggleSwitch()
        Private ReadOnly _cmbRate As New ComboBox()
        Private ReadOnly _cmbAverages As New ComboBox()
        Private ReadOnly _cmbFilter As New ComboBox()
        Private ReadOnly _cmbWindow As New ComboBox()
        Private ReadOnly _cmbGain As New ComboBox()
        Private ReadOnly _cmbFinding As New ComboBox()

        Public Sub New(limb As SepLimb)
            MyBase.New(If(limb = SepLimb.Arm, SepLessons.CreateArm(), SepLessons.CreateLeg()))
            _limb = limb
            Dim arm = limb = SepLimb.Arm
            AddHandler _scene.PointClicked, AddressOf SelectPoint
            _curves.AccessibleDescription = "Je Kanal zwei Durchgänge, negativ nach oben. Pfeil auf und ab wählt den Kanal, Pfeil links und rechts verschiebt den Marker."
            AddHandler _curves.TraceSelected, Sub(i) SelectPoint(SepSceneView.KeyOf(Settings.Sites(i)))
            AddHandler _curves.MarkerMoved, Sub(i, marker, ms)
                                                Settings.Markers(Settings.Side)(Settings.Sites(i)) = ms
                                                Recompute(simulate:=False)
                                            End Sub
            BuildLeadTab(arm)
            BuildDeviceTab(arm)
            BuildSignalTab(arm)
            BuildFrame(_scene, "Weg des Reizes mit Elektroden und Kopf von oben", _curves, "SEP-Kurven der gewählten Kanäle", "Kanäle, Referenz, Erde und Reiz")
        End Sub

        Protected Overrides ReadOnly Property FreeText As String =
            "Wählen Sie rechts die Zahl der Kanäle und einen Befund. Beobachten Sie, welcher Kanal die Störung zuerst zeigt. Die Marker in den Kurven lassen sich ziehen."

        ' =====================================================================
        '  Regler
        ' =====================================================================

        ''' <summary>Reiter »Ableitung«: Seite, Kanäle, Elektroden, Person.</summary>
        Private Sub BuildLeadTab(arm As Boolean)
            Dim flow = Options.Page(Lesson.TabLead)
            ControlPane.AddSection(flow, "Kanäle")
            AddSegments(flow, _channels, Sub(i) SetChannels(i + 1))
            _lblChannels.Font = Theme.FontSmall
            _lblChannels.ForeColor = Theme.TextDark
            _lblChannels.Size = New Size(ControlWidth, 72)
            _lblChannels.Margin = New Padding(0, 4, 0, 0)
            flow.Controls.Add(_lblChannels)

            ControlPane.AddSection(flow, "Gereizte Seite")
            AddSegments(flow, _side, Sub(i) SelectSide(i))

            ControlPane.AddSection(flow, "Elektroden")
            ControlPane.AddSubLabel(flow, If(arm, "Elektrode über der Hirnrinde", "Elektrode hinter Cz"))
            AddCombo(flow, _cmbScalp, "Elektrode über der Hirnrinde", If(arm,
                {"gegenüber dem Reiz (richtig)", "auf der Seite des Reizes"},
                {"Mittellinie, CPz (richtig)", "2 cm zur Seite des Reizes", "2 cm zur Gegenseite"}), Sub(i) Settings.Scalp = CType(i, SepScalp))
            If arm Then AddToggle(flow, _tglFrontNeck, "HWK7 gegen vorderen Hals", Sub(v) Settings.FrontNeckReference = v)
            AddSlider(flow, _impedance, Sub(v) Settings.Impedance = v)

            ControlPane.AddSection(flow, "Person")
            AddToggle(flow, _tglRelaxed, "Liegt bequem und entspannt", Sub(v) Settings.Relaxed = v)
            AddSlider(flow, _temperature, Sub(v) Settings.SkinTemperature = v)
            AddSlider(flow, _height, Sub(v) Settings.HeightCm = v)
        End Sub

        ''' <summary>Reiter »Gerät«: Reiz, Mitteln, Filter, Anzeige.</summary>
        Private Sub BuildDeviceTab(arm As Boolean)
            Dim flow = Options.Page(Lesson.TabDevice)
            ControlPane.AddSection(flow, "Reiz")
            ControlPane.AddLabel(flow, "Reizstärke", "DGKN: 4 mA über der motorischen Schwelle")
            AddCombo(flow, _cmbStrength, "Reizstärke", {"zu schwach, nichts zuckt", If(arm, "richtig, der Daumen zuckt", "richtig, die Zehen beugen sich"), "zu stark"}, Sub(i) Settings.Strength = CType(i, SepStrength))
            AddToggle(flow, _tglCathode, "Kathode (−) zum Körper", Sub(v) Settings.CathodeProximal = v)
            ControlPane.AddLabel(flow, "Reize je Sekunde", "DGKN: 3 bis 5, ungerade Zahl")
            AddCombo(flow, _cmbRate, "Reize je Sekunde", RateOptions.Select(Function(r) NerveReport.Num(r, 1)), Sub(i) Settings.Rate = RateOptions(i))

            ControlPane.AddSection(flow, "Mitteln")
            ControlPane.AddLabel(flow, "Mittelungen je Durchgang", "DGKN: 250 bis 2000")
            AddCombo(flow, _cmbAverages, "Mittelungen je Durchgang", AverageOptions.Select(Function(n) If(n = 1, "1 Reiz, nicht gemittelt", $"{n} Reize")), Sub(i) Settings.Averages = AverageOptions(i))

            ControlPane.AddSection(flow, "Aufzeichnung")
            ControlPane.AddLabel(flow, "Filter", "Hirnrinde ab 5 Hz, Hals und Rücken ab 10 Hz")
            AddCombo(flow, _cmbFilter, "Filter", {"richtig, bis 2000 Hz", "Hochpass 100 Hz, zu hoch", "Tiefpass 100 Hz, zu niedrig"}, Sub(i) Settings.Filter = CType(i, SepFilter))
            ControlPane.AddLabel(flow, "Analysezeit", $"DGKN: {If(arm, "Arm 50 ms", "Bein 100 ms")}")
            AddCombo(flow, _cmbWindow, "Analysezeit", Windows.Select(Function(v) $"{v} ms"), Sub(i) Settings.WindowMs = Windows(i))
            AddGain(flow, _cmbGain, Gains.Select(Function(v) $"{NerveReport.Num(v, If(v < 1, 1, 0))} µV je Skalenteil"), Sub(i) Settings.Gain = Gains(i))
            AddAutoMarkers(flow)
        End Sub

        ''' <summary>Reiter »Signal«: Befund.</summary>
        Private Sub BuildSignalTab(arm As Boolean)
            Dim flow = Options.Page(Lesson.TabSignal)
            ControlPane.AddSection(flow, "Befund")
            ControlPane.AddHint(flow, "Wo ist die Leitung gestört?")
            Dim findings = SepReport.Findings(_limb)
            AddCombo(flow, _cmbFinding, "Befund", findings.Select(Function(f) f.Name), Sub(i)
                                                                                           Settings.Finding = findings(i).Finding
                                                                                           Settings.HideLesion = False
                                                                                       End Sub)
            Dim rule As New Label With {.Font = Theme.FontSmall, .ForeColor = Theme.TextDark, .Size = New Size(ControlWidth, 170), .Margin = New Padding(0, 10, 0, 0), .Text = If(arm,
                "So grenzen Sie den Ort ein:" & vbCrLf & vbCrLf & "Bis zu welchem Kanal ist alles normal? Die Störung liegt zwischen diesem Kanal und dem nächsten." & vbCrLf & vbCrLf & "Erb → HWK7 → HWK2 → Hirnrinde",
                "So grenzen Sie den Ort ein:" & vbCrLf & vbCrLf & "Bis zu welchem Kanal ist alles normal? Die Störung liegt zwischen diesem Kanal und dem nächsten." & vbCrLf & vbCrLf & "LWK5 → LWK1 → HWK2 → Hirnrinde")}
            flow.Controls.Add(rule)
        End Sub

        Private Sub SetChannels(count As Integer)
            Change(Sub() Settings.Channels = count)
            _channels.SelectedIndex = count - 1
        End Sub

        Private Sub SelectSide(side As Integer)
            Settings.Side = side
            _side.SelectedIndex = side
            Recompute(simulate:=False)
        End Sub

        Protected Overrides Sub ShowSettings()
            _side.SelectedIndex = Settings.Side
            _channels.SelectedIndex = Settings.Channels - 1
            _cmbScalp.SelectedIndex = CInt(Settings.Scalp)
            _tglFrontNeck.Checked = Settings.FrontNeckReference
            _impedance.Value = Settings.Impedance
            _tglRelaxed.Checked = Settings.Relaxed
            _temperature.Value = Settings.SkinTemperature
            _height.Value = Settings.HeightCm
            _cmbStrength.SelectedIndex = CInt(Settings.Strength)
            _tglCathode.Checked = Settings.CathodeProximal
            _cmbRate.SelectedIndex = Array.IndexOf(RateOptions, Settings.Rate)
            _cmbAverages.SelectedIndex = Array.IndexOf(AverageOptions, Settings.Averages)
            _cmbFilter.SelectedIndex = CInt(Settings.Filter)
            _cmbWindow.SelectedIndex = Array.IndexOf(Windows, Settings.WindowMs)
            _cmbGain.SelectedIndex = Array.IndexOf(Gains, Settings.Gain)
            _cmbFinding.SelectedIndex = Array.FindIndex(SepReport.Findings(_limb), Function(f) f.Finding = Settings.Finding)
        End Sub

        ' =====================================================================
        '  Berechnung und Anzeige
        ' =====================================================================

        Protected Overrides Function CloneOf(preset As SepSettings) As SepSettings
            Return preset.Clone()
        End Function

        Protected Overrides Sub ClearMarkers()
            Settings.ClearMarkers()
        End Sub

        Protected Overrides Sub Simulate()
            _result = SepSimulator.Compute(Settings)
        End Sub

        Protected Overrides Function ScenePoints() As ScenePoint()
            Return SepSceneView.PointsFor(Settings)
        End Function

        Protected Overrides Function Rows() As List(Of MeasuredValue)
            Return SepReport.Rows(Settings, _result)
        End Function

        ''' <summary>Je Kanal gut 45 Pixel.</summary>
        Protected Overrides ReadOnly Property MinCurveHeight As Integer
            Get
                Return Math.Max(150, 40 + 48 * Settings.Channels)
            End Get
        End Property

        Protected Overrides Function Describe() As List(Of InfoBlock)
            Return SepReport.Describe(Settings, _result)
        End Function

        Protected Overrides Sub Redraw(pointKey As String)
            _scene.SetState(Settings, pointKey)
            _curves.SetTraces(Settings.Sites.Select(Function(site, i) TraceOf(site, i)).ToArray(), Settings.WindowMs, SepSimulator.StepMs)
            Dim chosen = Array.FindIndex(Settings.Sites, Function(site) SepSceneView.KeyOf(site) = pointKey)
            If chosen >= 0 Then _curves.SelectedTrace = chosen
            _lblChannels.Text = String.Join(vbCrLf, Settings.Sites.Select(Function(site, i) $"{i + 1}:  {SepReport.SiteName(Settings, site)} (−) gegen {SepReport.ReferenceName(Settings, site)} (+)"))
        End Sub

        Private Function TraceOf(site As SepSite, index As Integer) As EvokedTrace
            Dim t = _result.Traces(Settings.Side)(site)
            Dim name = SepReport.PeakName(_limb, site)
            Return New EvokedTrace With {
                .Title = $"{index + 1}  {SepReport.SiteName(Settings, site)}–{SepReport.ReferenceName(Settings, site).Replace("Beckenkamm", "Becken").Replace("vorderer Hals", "Hals vorn")}",
                .Notes = {If(Settings.Averages = 1, "nicht gemittelt", $"{Settings.Averages} Mittelungen"), $"Reiz {If(Settings.Side = 0, "rechts", "links")}"},
                .Warning = If(t.Measurable, "", $"{name} nicht erkennbar"), .Tint = SepSceneView.SiteColor(site),
                .Runs = t.Runs, .Mean = t.Mean, .Gain = Settings.Gain * If(site = SepSite.Cortex, 1, If(_limb = SepLimb.Leg, 0.5, If(site = SepSite.Nerve, 2.5, 1))),
                .Baseline = If(site = SepSite.Cortex, 0.5F, 0.6F),
                .Limit = SepReport.Limit(_limb, site), .LimitName = "Grenze",
                .Markers = {New EvokedMarker With {.Name = name, .Ms = _result.Latency(Settings, Settings.Side, site), .LabelLeft = True}}}
        End Function

    End Class

End Namespace
