Option Strict On

Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    ''' <summary>Bereich Evozierte Potentiale, bisher VEP: Untersuchungsraum, Kurven beider Augen, Messwerte, Regler und Lektionen.</summary>
    Public Class EvokedArea
        Inherits AreaPage

        Private Shared ReadOnly CheckOptions As Double() = {15, 13, 10, 4.4}
        Private Shared ReadOnly AverageOptions As Integer() = {1, 10, 25, 50, 100, 200}
        Private Shared ReadOnly RateOptions As Double() = {1.7, 2, 8.3}
        Private Shared ReadOnly LowCuts As Double() = {0.5, 5}
        Private Shared ReadOnly HighCuts As Double() = {30, 100, 200}
        Private Shared ReadOnly Windows As Integer() = {250, 500}
        Private Shared ReadOnly Gains As Double() = {2, 5, 10, 20}
        Private Shared ReadOnly Groups As Integer() = {10, 20, 40}
        Private Const ControlWidth As Integer = ControlPane.ControlWidth

        ' ---------- Daten ----------
        Private ReadOnly _lessons As List(Of VepLesson) = VepLessons.Create()
        Private _settings As New VepSettings()
        Private _result As VepResult
        Private _pointKey As String = "A"
        Private _lessonIndex As Integer
        Private _lessonMode As Boolean = True
        Private _suspend As Boolean

        ' ---------- Steuerelemente ----------
        Private ReadOnly _left As LessonPane
        Private ReadOnly _right As New ControlPane()
        Private ReadOnly _scene As New VepSceneView()
        Private ReadOnly _points As New FlowLayoutPanel()
        Private ReadOnly _pointText As New Label()
        Private ReadOnly _curves As New VepCurveView()
        Private ReadOnly _values As New ValuesView()
        Private _valueCard As Panel
        Private _center As Control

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
            BackColor = Theme.AppBack
            _btnNorm = SmallButton("Normwerte ermitteln")
            _btnBook = SmallButton("Wieder Lehrbuchwerte verwenden")
            _left = New LessonPane(_lessons.Select(Function(l) (l.Chapter, l.Title)))
            AddHandler _left.ModeChosen, Sub(lessonMode) SetMode(lessonMode)
            AddHandler _left.LessonChosen, Sub(index) ApplyLesson(index)
            _center = BuildCenter()
            BuildLeadTab()
            BuildDeviceTab()
            BuildSignalTab()
            Controls.Add(_center)
            Controls.Add(_left)
            Controls.Add(_right)
            _center.BringToFront()
            SetMode(lessonMode:=True)
        End Sub

        ' =====================================================================
        '  Schnittstelle zum Rahmen
        ' =====================================================================

        Public Overrides ReadOnly Property Title As String = "Evozierte Potentiale"

        Public Overrides ReadOnly Property Summary As String =
            "VEP ableiten: Raum, Monitor und Abstand einrichten, Augen einzeln messen, eigene Normwerte ermitteln."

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

        ''' <summary>Gemitteltes VEP, negativ nach oben.</summary>
        Public Overrides Function PreviewCurve(points As Integer) As Single()
            Dim trace = VepSimulator.Compute(New VepSettings With {.Averages = 200}).Eyes(0).Mean
            Dim peak = trace.Max(Function(v) Math.Abs(v))
            Return Enumerable.Range(0, points).Select(Function(i) CSng(-trace(i * trace.Length \ points) / peak)).ToArray()
        End Function

        ' =====================================================================
        '  Aufbau der Oberfläche
        ' =====================================================================

        Private Function BuildCenter() As Control
            Dim center As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(14, 12, 14, 14), .BackColor = Theme.AppBack}

            ' ---- Untersuchungsraum mit den Punkten ----
            Dim inner As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.Card, .Padding = New Padding(10, 8, 10, 6)}
            _scene.Dock = DockStyle.Fill
            _scene.AccessibleName = "Untersuchungsraum mit Person, Elektroden und Monitor"
            AddHandler _scene.PointClicked, AddressOf SelectPoint
            _points.Dock = DockStyle.Bottom
            _points.Height = 34
            _points.WrapContents = False
            _points.BackColor = Theme.Card
            _points.AccessibleName = "Elektroden, Auge, Monitor und Raum"
            AddHandler _points.Resize, Sub() FitPointButtons()
            _pointText.Dock = DockStyle.Bottom
            _pointText.Height = 40
            _pointText.Font = Theme.FontSmall
            _pointText.ForeColor = Theme.TextDark
            _pointText.Padding = New Padding(0, 4, 0, 0)
            For Each p In VepSceneView.PointsFor(_settings)
                Dim key = p.Key
                Dim b As New FlatButton With {.Font = Theme.FontSmallBold, .Tag = key, .Margin = New Padding(0, 2, 6, 0)}
                b.FlatAppearance.BorderSize = 1
                AddHandler b.Click, Sub() SelectPoint(key)
                _points.Controls.Add(b)
            Next
            inner.Controls.Add(_scene)
            inner.Controls.Add(_points)
            inner.Controls.Add(_pointText)
            _scene.BringToFront()
            Dim sceneCard = Card(inner, DockStyle.Top)

            ' ---- Kurven ----
            _curves.Dock = DockStyle.Fill
            _curves.AccessibleName = "VEP beider Augen"
            _curves.AccessibleDescription = "Je Auge zwei Durchgänge, negativ nach oben. Pfeil auf und ab wählt Auge und Marker, Pfeil links und rechts verschiebt den Marker."
            AddHandler _curves.EyeClicked, Sub(eye) SelectEye(eye)
            AddHandler _curves.MarkerMoved, Sub(eye, marker, ms)
                                                _settings.Markers(eye)(marker) = ms
                                                Recompute(simulate:=False)
                                            End Sub
            Dim curveCard = Card(_curves, DockStyle.Fill)

            ' ---- Messwerte ----
            _values.Dock = DockStyle.Fill
            _values.AccessibleName = "Messwerte"
            _valueCard = Card(_values, DockStyle.Bottom)

            center.Controls.Add(curveCard)
            center.Controls.Add(New Panel With {.Dock = DockStyle.Top, .Height = 12, .BackColor = Theme.AppBack})
            center.Controls.Add(sceneCard)
            center.Controls.Add(New Panel With {.Dock = DockStyle.Bottom, .Height = 12, .BackColor = Theme.AppBack})
            center.Controls.Add(_valueCard)
            curveCard.BringToFront()

            ' Das Bild gibt bei niedrigem Fenster Höhe an die Kurven ab
            AddHandler center.Resize, Sub()
                                          Dim sc = DeviceDpi / 96.0F
                                          sceneCard.Height = CInt(Math.Max(210 * sc, Math.Min(360 * sc, center.Height * 0.4F)))
                                          If _center IsNot Nothing Then FitValues()
                                      End Sub
            Return center
        End Function

        Private Shared Function Card(content As Control, dock As DockStyle) As Panel
            Dim c As New Panel With {.Dock = dock, .Padding = New Padding(1), .BackColor = Theme.Border}
            c.Controls.Add(content)
            Return c
        End Function

        Private Shared Function SmallButton(text As String) As FlatButton
            Dim b = FlatButton.Secondary(text)
            b.Font = Theme.FontSmallBold
            b.Size = New Size(ControlWidth, 32)
            b.Margin = New Padding(0, 4, 0, 4)
            Return b
        End Function

        ''' <summary>Auswahlliste, die ihre Wahl sofort in die Einstellungen schreibt.</summary>
        Private Sub AddCombo(flow As FlowLayoutPanel, cmb As ComboBox, name As String, items As IEnumerable(Of String), apply As Action(Of Integer))
            ControlPane.SetupCombo(cmb, items)
            cmb.AccessibleName = name
            flow.Controls.Add(cmb)
            AddHandler cmb.SelectedIndexChanged, Sub() Change(Sub() apply(cmb.SelectedIndex))
        End Sub

        Private Sub AddToggle(flow As FlowLayoutPanel, t As ToggleSwitch, text As String, apply As Action(Of Boolean))
            ControlPane.SetupToggle(flow, t, text, Color.Empty)
            AddHandler t.CheckedChanged, Sub() Change(Sub() apply(t.Checked))
        End Sub

        ''' <summary>Übernimmt eine Änderung des Benutzers. Von Hand gesetzte Marker gelten nur für die alte Kurve.</summary>
        Private Sub Change(apply As Action)
            If _suspend Then Return
            apply()
            _settings.ClearMarkers()
            Recompute()
        End Sub

        ''' <summary>Reiter »Ableitung«: Raum, Monitor, Person, Elektroden.</summary>
        Private Sub BuildLeadTab()
            Dim flow = _right.Page(Lesson.TabLead)
            ControlPane.AddSection(flow, "Gemessenes Auge")
            _eye.Size = New Size(ControlWidth, 34)
            _eye.Margin = New Padding(0, 2, 0, 2)
            flow.Controls.Add(_eye)
            AddHandler _eye.SegmentClicked, Sub(i) SelectEye(i)
            AddToggle(flow, _tglPatch, "Anderes Auge abgedeckt", Sub(v) _settings.Patched = v)
            AddToggle(flow, _tglGlasses, "Trägt die eigene Brille", Sub(v) _settings.Glasses = v)
            ControlPane.AddSubLabel(flow, "Blick")
            AddCombo(flow, _cmbGaze, "Blick", {"auf den Fixpunkt", "schweift ab, müde", "auf den unteren Rand", "am Monitor vorbei"}, Sub(i) _settings.Gaze = CType(i, VepGaze))
            ControlPane.AddSubLabel(flow, "Pupillen")
            AddCombo(flow, _cmbPupil, "Pupillen", {"normal weit", "eng", "weit (nach Augentropfen)"}, Sub(i) _settings.Pupil = CType(i, VepPupil))

            ControlPane.AddSection(flow, "Raum und Monitor")
            ControlPane.AddSubLabel(flow, "Licht im Raum")
            AddCombo(flow, _cmbRoom, "Licht im Raum", {"leicht abgedunkelt", "hell", "völlig dunkel"}, Sub(i) _settings.Room = CType(i, VepRoom))
            flow.Controls.Add(_distance)
            AddHandler _distance.ValueChanged, Sub() Change(Sub() _settings.DistanceCm = _distance.Value)
            ControlPane.AddSubLabel(flow, "Kantenlänge eines Karos")
            AddCombo(flow, _cmbCheck, "Kantenlänge eines Karos", {"15 mm (Standard)", "13 mm", "10 mm", "4,4 mm (kleine Karos)"}, Sub(i) _settings.CheckMm = CheckOptions(i))
            _lblAngle.Font = Theme.FontSmall
            _lblAngle.Size = New Size(ControlWidth, 36)
            _lblAngle.Margin = New Padding(0, 0, 0, 2)
            flow.Controls.Add(_lblAngle)

            ControlPane.AddSection(flow, "Elektroden")
            ControlPane.AddSubLabel(flow, "Referenz (+)")
            AddCombo(flow, _cmbReference, "Referenz", {"Fz", "verbundene Ohren (A1 und A2)"}, Sub(i) _settings.EarReference = (i = 1))
            flow.Controls.Add(_impedance)
            AddHandler _impedance.ValueChanged, Sub() Change(Sub() _settings.Impedance = _impedance.Value)
            AddToggle(flow, _tglRelaxed, "Nacken entspannt", Sub(v) _settings.Relaxed = v)
        End Sub

        ''' <summary>Reiter »Gerät«: Reiz, Mitteln, Filter, Anzeige.</summary>
        Private Sub BuildDeviceTab()
            Dim flow = _right.Page(Lesson.TabDevice)
            ControlPane.AddSection(flow, "Mitteln")
            ControlPane.AddLabel(flow, "Mittelungen je Durchgang", "DGKN: 50 bis 100")
            AddCombo(flow, _cmbAverages, "Mittelungen je Durchgang", AverageOptions.Select(Function(n) If(n = 1, "1 Reiz, nicht gemittelt", $"{n} Reize")), Sub(i) _settings.Averages = AverageOptions(i))
            ControlPane.AddSection(flow, "Reiz")
            ControlPane.AddLabel(flow, "Musterwechsel je Sekunde", "DGKN: 1 bis 2, ungerade Zahl")
            AddCombo(flow, _cmbRate, "Musterwechsel je Sekunde", RateOptions.Select(Function(r) NerveReport.Num(r, 1)), Sub(i) _settings.Rate = RateOptions(i))
            flow.Controls.Add(_contrast)
            AddHandler _contrast.ValueChanged, Sub() Change(Sub() _settings.Contrast = _contrast.Value)
            AddToggle(flow, _tglLag, "Monitorverzug ausgeglichen", Sub(v) _settings.LagCorrected = v)

            ControlPane.AddSection(flow, "Aufzeichnung")
            ControlPane.AddLabel(flow, "Hochpass", "DGKN: höchstens 0,5 Hz")
            AddCombo(flow, _cmbLow, "Hochpass", LowCuts.Select(Function(v) $"{NerveReport.Num(v, If(v < 1, 1, 0))} Hz"), Sub(i) _settings.LowCut = LowCuts(i))
            ControlPane.AddLabel(flow, "Tiefpass", "DGKN: mindestens 100 Hz")
            AddCombo(flow, _cmbHigh, "Tiefpass", HighCuts.Select(Function(v) $"{NerveReport.Num(v, 0)} Hz"), Sub(i) _settings.HighCut = HighCuts(i))
            ControlPane.AddLabel(flow, "Analysezeit", "500 ms bei sehr später Antwort")
            AddCombo(flow, _cmbWindow, "Analysezeit", Windows.Select(Function(v) $"{v} ms"), Sub(i) _settings.WindowMs = Windows(i))
            ControlPane.AddLabel(flow, "Verstärkung", "kleinere Zahl = größere Kurven")
            ControlPane.SetupCombo(_cmbGain, Gains.Select(Function(v) $"{v} µV je Skalenteil"))
            _cmbGain.AccessibleName = "Verstärkung"
            flow.Controls.Add(_cmbGain)
            AddHandler _cmbGain.SelectedIndexChanged, Sub()
                                                          If _suspend Then Return
                                                          _settings.Gain = Gains(_cmbGain.SelectedIndex)
                                                          Recompute(simulate:=False)
                                                      End Sub
            Dim btnAuto = SmallButton("Marker automatisch setzen")
            AddHandler btnAuto.Click, Sub()
                                          _settings.ClearMarkers()
                                          Recompute(simulate:=False)
                                      End Sub
            flow.Controls.Add(btnAuto)
        End Sub

        ''' <summary>Reiter »Signal«: Befund und eigene Normwerte.</summary>
        Private Sub BuildSignalTab()
            Dim flow = _right.Page(Lesson.TabSignal)
            ControlPane.AddSection(flow, "Befund")
            ControlPane.AddHint(flow, "Wie geht es den Sehnerven der Person?")
            AddCombo(flow, _cmbFinding, "Befund", VepReport.FindingNames, Sub(i) _settings.Finding = CType(i, VepFinding))

            ControlPane.AddSection(flow, "Eigene Normwerte")
            ControlPane.AddHint(flow, "Misst gesunde Personen mit den jetzigen Einstellungen von Raum, Monitor und Gerät.")
            ControlPane.SetupCombo(_cmbGroup, Groups.Select(Function(n) $"{n} gesunde Personen"))
            _cmbGroup.AccessibleName = "Größe der Gruppe"
            _cmbGroup.SelectedIndex = 1
            flow.Controls.Add(_cmbGroup)
            flow.Controls.Add(_btnNorm)
            flow.Controls.Add(_btnBook)
            _lblNorm.Font = Theme.FontSmall
            _lblNorm.ForeColor = Theme.TextDark
            _lblNorm.Size = New Size(ControlWidth, 150)
            _lblNorm.Margin = New Padding(0, 4, 0, 0)
            flow.Controls.Add(_lblNorm)
            AddHandler _btnNorm.Click, Sub()
                                           _settings.Norm = VepSimulator.CollectNorm(_settings, Groups(_cmbGroup.SelectedIndex))
                                           Recompute(simulate:=False)
                                       End Sub
            AddHandler _btnBook.Click, Sub()
                                           _settings.Norm = Nothing
                                           Recompute(simulate:=False)
                                           _btnNorm.Focus()
                                       End Sub
        End Sub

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
            _lessonIndex = index
            _settings = _lessons(index).Preset.Clone()
            _pointKey = _lessons(index).PointKey
            _left.SetLesson(index)
            ApplySettings()
            UpdateInfo(resetScroll:=True)
            _right.ShowTab(_lessons(index).RightTab)
        End Sub

        Private Sub SelectEye(eye As Integer)
            _settings.Eye = eye
            _eye.SelectedIndex = eye
            Recompute(simulate:=False)
        End Sub

        Private Sub SelectPoint(key As String)
            _pointKey = key
            ShowPoint()
        End Sub

        ''' <summary>Überträgt die Einstellungen in alle Regler und zeichnet neu.</summary>
        Private Sub ApplySettings()
            _suspend = True
            Try
                _eye.SelectedIndex = _settings.Eye
                _tglPatch.Checked = _settings.Patched
                _tglGlasses.Checked = _settings.Glasses
                _tglRelaxed.Checked = _settings.Relaxed
                _tglLag.Checked = _settings.LagCorrected
                _cmbGaze.SelectedIndex = CInt(_settings.Gaze)
                _cmbPupil.SelectedIndex = CInt(_settings.Pupil)
                _cmbRoom.SelectedIndex = CInt(_settings.Room)
                _distance.Value = _settings.DistanceCm
                _cmbCheck.SelectedIndex = Array.IndexOf(CheckOptions, _settings.CheckMm)
                _cmbReference.SelectedIndex = If(_settings.EarReference, 1, 0)
                _impedance.Value = _settings.Impedance
                _contrast.Value = _settings.Contrast
                _cmbRate.SelectedIndex = Array.IndexOf(RateOptions, _settings.Rate)
                _cmbAverages.SelectedIndex = Array.IndexOf(AverageOptions, _settings.Averages)
                _cmbLow.SelectedIndex = Array.IndexOf(LowCuts, _settings.LowCut)
                _cmbHigh.SelectedIndex = Array.IndexOf(HighCuts, _settings.HighCut)
                _cmbWindow.SelectedIndex = Array.IndexOf(Windows, _settings.WindowMs)
                _cmbGain.SelectedIndex = Array.IndexOf(Gains, _settings.Gain)
                _cmbFinding.SelectedIndex = CInt(_settings.Finding)
            Finally
                _suspend = False
            End Try
            Recompute()
        End Sub

        ' ---------- Punkte unter dem Bild ----------

        ''' <summary>Mit Namen, wenn alle nebeneinanderpassen, sonst nur mit Ziffer oder Buchstabe.</summary>
        Private Sub FitPointButtons()
            Dim sc = DeviceDpi / 96.0F
            Dim points = VepSceneView.PointsFor(_settings)
            Dim buttons = _points.Controls.Cast(Of Control)().ToList()
            Dim textOf = Function(i As Integer, withName As Boolean) As String
                             Dim p = points(i)
                             Dim label = p.Key & If(p.Sign = "", "", $" ({p.Sign})")
                             Return If(withName, $"{label}  {p.Name}", label)
                         End Function
            Dim widthOf = Function(text As String) TextRenderer.MeasureText(text, Theme.FontSmallBold).Width + CInt(14 * sc)
            Dim full = Enumerable.Range(0, points.Length).Sum(Function(i) widthOf(textOf(i, True)) + buttons(i).Margin.Horizontal) <= _points.ClientSize.Width
            For i = 0 To points.Length - 1
                buttons(i).Text = textOf(i, full)
                buttons(i).AccessibleName = $"{points(i).Key}: {points(i).Name}{If(points(i).Sign = "", "", If(points(i).Sign = "+", ", Plus-Eingang", ", Minus-Eingang"))}"
                buttons(i).Size = New Size(Math.Max(CInt(40 * sc), widthOf(buttons(i).Text)), CInt(29 * sc))
            Next
        End Sub

        Private Sub ShowPoint()
            FitPointButtons()
            For Each b In _points.Controls.OfType(Of FlatButton)()
                Dim key = CStr(b.Tag)
                Dim sel = (key = _pointKey)
                Dim col = NerveSchemaView.PointColor(key)
                b.SetColors(If(sel, col, Theme.Card), If(sel, Color.White, col))
                b.FlatAppearance.BorderColor = If(sel, col, Theme.TrackOff)
                b.AccessibleDescription = If(sel, "ausgewählt", "")
            Next
            Dim point = VepSceneView.PointsFor(_settings).First(Function(p) p.Key = _pointKey)
            Dim role = If(point.Key = "A", "Aktive Elektrode ", If(point.Key = "R", "Referenz ", ""))
            _pointText.Text = $"{role}{point.Name}{If(point.Sign = "", "", $" ({point.Sign})")}: {point.Text}"
            _scene.SetState(_settings, _pointKey)
        End Sub

        ' =====================================================================
        '  Berechnung
        ' =====================================================================

        Private Sub Recompute(Optional simulate As Boolean = True)
            If simulate OrElse _result Is Nothing Then _result = VepSimulator.Compute(_settings)
            ShowPoint()
            _curves.SetData(_settings, _result)
            Dim rows = VepReport.Rows(_settings, _result)
            _values.SetRows(rows)
            FitValues()

            Dim fits = Math.Abs(_settings.CheckMinutes / _settings.TargetMinutes - 1) <= 0.1
            _lblAngle.Text = $"Sehwinkel eines Karos: {NerveReport.Num(_settings.CheckMinutes, 0)} Bogenminuten" & vbCrLf &
                             $"Für {NerveReport.Num(_settings.TargetMinutes, 0)} Bogenminuten: {NerveReport.Num(_settings.IdealDistanceCm, 0)} cm Abstand"
            _lblAngle.ForeColor = If(fits, Theme.GoodText, Theme.WarnText)

            _btnBook.Visible = _settings.Norm IsNot Nothing
            _lblNorm.Text = NormSummary()
            UpdateInfo(resetScroll:=False)
        End Sub

        ''' <summary>In niedrigen Fenstern rückt die Tabelle zusammen, damit die Kurven lesbar bleiben.</summary>
        Private Sub FitValues()
            Dim sc = DeviceDpi / 96.0F
            _values.Compact = _center.Height < 680 * sc
            Dim h = CInt(_values.HeightFor(VepReport.RowCount) * sc)
            If _valueCard.Height <> h Then _valueCard.Height = h
        End Sub

        Private Function NormSummary() As String
            Dim n = _settings.Norm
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
                blocks.Add(InfoBlock.Para("Richten Sie rechts Raum, Monitor und Gerät ein und wählen Sie einen Befund. Die Marker in den Kurven lassen sich ziehen. Hier steht laufend, ob die Untersuchung stimmt und was die Werte bedeuten."))
            End If
            blocks.AddRange(VepReport.Describe(_settings, _result))
            _left.SetBlocks(blocks, resetScroll)
        End Sub

    End Class

End Namespace
