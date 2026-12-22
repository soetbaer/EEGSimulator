Option Strict On

Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    ''' <summary>Einleitung: Was evozierte Potentiale sind, welche Arten es gibt und worauf bei allen zu achten ist.</summary>
    Public Class EvokedIntroPage
        Inherits EvokedPage(Of EvokedIntroSettings)

        Private Shared ReadOnly AverageOptions As Integer() = {1, 10, 50, 100, 500, 2000}

        Private _result As EvokedIntroResult
        Private ReadOnly _scene As New EvokedIntroSceneView()
        Private ReadOnly _curves As New EvokedTraceView()
        Private ReadOnly _kind As New SegmentBar(EvokedIntroSceneView.Names, AccessibleRole.RadioButton, subtle:=True)
        Private ReadOnly _facts As New Label()
        Private ReadOnly _cmbAverages As New ComboBox()
        Private ReadOnly _tglLocked As New ToggleSwitch()
        Private ReadOnly _tglRelaxed As New ToggleSwitch()
        Private ReadOnly _impedance As New SliderRow("Übergangswiderstand", "kΩ", 1, 20)

        Public Sub New()
            MyBase.New(EvokedIntroLessons.Create())
            AddHandler _scene.PointClicked, AddressOf SelectPoint
            _curves.AccessibleDescription = "Zwei Durchgänge des gewählten Verfahrens übereinander."

            Dim lead = Options.Page(Lesson.TabLead)
            ControlPane.AddSection(lead, "Verfahren")
            AddSegments(lead, _kind, Sub(i) SelectPoint(CType(i, EvokedKind).ToString()))
            _facts.Font = Theme.FontSmall
            _facts.ForeColor = Theme.TextDark
            _facts.Size = New Size(ControlWidth, 190)
            _facts.Margin = New Padding(0, 8, 0, 0)
            lead.Controls.Add(_facts)
            ControlPane.AddSection(lead, "Elektroden")
            AddSlider(lead, _impedance, Sub(v) Settings.Impedance = v)

            Dim device = Options.Page(Lesson.TabDevice)
            ControlPane.AddSection(device, "Mitteln")
            ControlPane.AddLabel(device, "Mittelungen je Durchgang", "wie viele Antworten übereinandergelegt werden")
            AddCombo(device, _cmbAverages, "Mittelungen je Durchgang", AverageOptions.Select(Function(n) If(n = 1, "1 Reiz, nicht gemittelt", $"{n} Reize")), Sub(i) Settings.Averages = AverageOptions(i))
            ControlPane.AddSection(device, "Reizfrequenz")
            AddToggle(device, _tglLocked, "Glatte Zahl, z. B. 5 je Sekunde", Sub(v) Settings.LockedToMains = v)

            Dim signal = Options.Page(Lesson.TabSignal)
            ControlPane.AddSection(signal, "Person")
            AddToggle(signal, _tglRelaxed, "Muskeln entspannt", Sub(v) Settings.Relaxed = v)

            Values.Headers = {"Verfahren", "Wichtigste Antwort", "Welche Bahn wird geprüft?"}
            Values.Footnote = "Zeiten: ungefähre Werte gesunder Erwachsener."
            BuildFrame(_scene, "Person mit Monitor, Kopfhörer, Nervenreiz und Magnetspule", _curves, "Beispielkurve", "Verfahren")
        End Sub

        Protected Overrides ReadOnly Property FreeText As String =
            "Wählen Sie ein Verfahren und verändern Sie Mittelungen, Widerstand und Entspannung. Beobachten Sie, wann die Antwort aus dem Rauschen auftaucht."

        ''' <summary>Jeder Punkt im Bild steht für ein Verfahren. Es beginnt mit seiner üblichen Zahl von Mittelungen.</summary>
        Protected Overrides Sub SelectPoint(key As String)
            Dim kind = DirectCast([Enum].Parse(GetType(EvokedKind), key), EvokedKind)
            If kind <> Settings.Kind Then
                Change(Sub()
                           Settings.Kind = kind
                           Settings.Averages = EvokedIntroSimulator.UsualAverages(kind)
                       End Sub)
                Suspend = True
                ShowSettings()
                Suspend = False
            End If
            MyBase.SelectPoint(key)
        End Sub

        Protected Overrides Sub ShowSettings()
            _kind.SelectedIndex = CInt(Settings.Kind)
            _cmbAverages.SelectedIndex = Array.IndexOf(AverageOptions, Settings.Averages)
            _tglLocked.Checked = Settings.LockedToMains
            _tglRelaxed.Checked = Settings.Relaxed
            _impedance.Value = Settings.Impedance
        End Sub

        Protected Overrides Function CloneOf(preset As EvokedIntroSettings) As EvokedIntroSettings
            Return preset.Clone()
        End Function

        Protected Overrides Sub ClearMarkers()
            ' hier gibt es keine verschiebbaren Marker
        End Sub

        Protected Overrides Sub Simulate()
            _result = EvokedIntroSimulator.Compute(Settings)
        End Sub

        Protected Overrides Function ScenePoints() As ScenePoint()
            Return EvokedIntroSceneView.AllPoints()
        End Function

        Protected Overrides Function Rows() As List(Of MeasuredValue)
            Return EvokedIntroReport.Rows()
        End Function

        Protected Overrides Function Describe() As List(Of InfoBlock)
            Return EvokedIntroReport.Describe(Settings, _result)
        End Function

        Protected Overrides Sub Redraw(pointKey As String)
            _scene.SetState(Settings.Kind)
            _curves.PositiveUp = Settings.Kind = EvokedKind.Auditory
            _curves.UnitName = If(Settings.Kind = EvokedKind.Motor, "mV", "µV")
            Dim motor = Settings.Kind = EvokedKind.Motor
            _curves.SetTraces({New EvokedTrace With {
                .Title = {"VEP, Oz–Fz", "AEP, Ohr–Cz", "SEP, CP3–Fz", "MEP, Hand"}(Settings.Kind),
                .Notes = {If(motor, "nicht gemittelt", If(Settings.Averages = 1, "1 Reiz", $"{Settings.Averages} Mittelungen")), If(motor, "2 Reize", "2 Durchgänge")},
                .Warning = If(_result.IsClear, "", "keine sichere Antwort"),
                .Runs = _result.Runs, .Mean = _result.Mean, .Gain = {5.0, 0.2, 2.0, 2.0}(Settings.Kind),
                .Markers = If(_result.IsClear, _result.Peaks.Select(Function(p, i) New EvokedMarker With {.Name = p.Name, .Ms = p.Ms, .Movable = False, .LabelLeft = i = 0}).ToArray(), Array.Empty(Of EvokedMarker)())}},
                _result.WindowMs, _result.StepMs)
            _facts.Text = EvokedIntroReport.Facts(Settings.Kind)
        End Sub

    End Class

End Namespace
