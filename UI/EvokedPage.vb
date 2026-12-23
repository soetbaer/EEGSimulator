Option Strict On

Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Training

Namespace UI

    ''' <summary>Abschnitt im Bereich Evozierte Potentiale, z. B. VEP. Die Lektionsleiste führt am Ende zum nächsten Abschnitt.</summary>
    Public MustInherit Class EvokedSection
        Inherits Panel

        Public MustOverride ReadOnly Property Lessons As LessonPane
        ''' <summary>Aktuelle Lektion des Abschnitts (ab 0).</summary>
        Public MustOverride ReadOnly Property LessonIndex As Integer
        Public MustOverride Sub Open(lessonMode As Boolean)
        ''' <summary>Öffnet eine Lektion (ab 0).</summary>
        Public MustOverride Sub ShowLesson(index As Integer)
        ''' <summary>Eine andere Lektion ist offen.</summary>
        Public Event LessonChanged(index As Integer)

        Protected Sub OnLessonChanged(index As Integer)
            RaiseEvent LessonChanged(index)
        End Sub

        ''' <summary>True, wenn die Taste verarbeitet wurde.</summary>
        Public MustOverride Function HandleKey(keyData As Keys) As Boolean
    End Class

    ''' <summary>
    ''' Gemeinsamer Aufbau eines Abschnitts der evozierten Potentiale: links die Lektionen, in der Mitte Bild,
    ''' Kurven und Messwerte, rechts die Regler. Was darin zu sehen ist, liefert der Abschnitt selbst.
    ''' </summary>
    Public MustInherit Class EvokedPage(Of TSettings)
        Inherits EvokedSection

        Protected Const ControlWidth As Integer = ControlPane.ControlWidth

        Private ReadOnly _lessons As List(Of EvokedLesson(Of TSettings))
        Private ReadOnly _left As LessonPane
        Private ReadOnly _points As New PointBar()
        Private _valueCard As Panel
        Private _sceneCard As Panel
        ''' <summary>Bild, Kurven und Tabelle; in niedrigen Fenstern höher als der Rahmen und dann verschiebbar.</summary>
        Private _center As Panel
        Private _frame As Panel
        Private _pointKey As String
        Private _lessonIndex As Integer
        Private _lessonMode As Boolean = True

        ''' <summary>Rechte Leiste, in die der Abschnitt seine Regler einfügt.</summary>
        Protected ReadOnly Property Options As New ControlPane()
        ''' <summary>Tabelle unter den Kurven.</summary>
        Protected ReadOnly Property Values As New ValuesView()
        Protected Property Settings As TSettings
        ''' <summary>True, solange die Regler nur gestellt werden, ohne dass der Benutzer etwas ändert.</summary>
        Protected Property Suspend As Boolean

        ' ---------- Was der Abschnitt liefert ----------
        Protected MustOverride Function CloneOf(preset As TSettings) As TSettings
        ''' <summary>Stellt alle Regler auf die Einstellungen.</summary>
        Protected MustOverride Sub ShowSettings()
        Protected MustOverride Sub ClearMarkers()
        ''' <summary>Rechnet die Kurven neu.</summary>
        Protected MustOverride Sub Simulate()
        ''' <summary>Zeichnet Bild, Kurven und Beschriftungen neu.</summary>
        Protected MustOverride Sub Redraw(pointKey As String)
        Protected MustOverride Function ScenePoints() As ScenePoint()
        Protected MustOverride Function Rows() As List(Of MeasuredValue)
        Protected MustOverride Function Describe() As List(Of InfoBlock)
        ''' <summary>Einleitung im freien Simulator.</summary>
        Protected MustOverride ReadOnly Property FreeText As String

        Protected Sub New(lessons As List(Of EvokedLesson(Of TSettings)))
            _lessons = lessons
            _pointKey = lessons(0).PointKey
            Settings = CloneOf(lessons(0).Preset)
            BackColor = Theme.AppBack
            _left = New LessonPane(lessons.Select(Function(l) (l.Chapter, l.Title)))
            AddHandler _left.ModeChosen, Sub(lessonMode) SetMode(lessonMode)
            AddHandler _left.LessonChosen, Sub(index) ApplyLesson(index)
            AddHandler _points.PointSelected, Sub(key) SelectPoint(key)
        End Sub

        ' =====================================================================
        '  Schnittstelle zum Rahmen
        ' =====================================================================

        Public NotOverridable Overrides ReadOnly Property LessonIndex As Integer
            Get
                Return _lessonIndex
            End Get
        End Property

        Public NotOverridable Overrides ReadOnly Property Lessons As LessonPane
            Get
                Return _left
            End Get
        End Property

        Public NotOverridable Overrides Sub Open(lessonMode As Boolean)
            SetMode(lessonMode)
        End Sub

        Public NotOverridable Overrides Sub ShowLesson(index As Integer)
            ApplyLesson(index)
        End Sub

        Public NotOverridable Overrides Function HandleKey(keyData As Keys) As Boolean
            Return keyData = Keys.Escape AndAlso _left.CloseOverview()
        End Function

        ' =====================================================================
        '  Aufbau der Oberfläche
        ' =====================================================================

        ''' <summary>Setzt Bild und Kurven zusammen. Aufrufen, wenn alle Regler eingefügt sind.</summary>
        Protected Sub BuildFrame(scene As Control, sceneName As String, curves As Control, curvesName As String, pointsName As String)
            Dim center As New Panel With {.Dock = DockStyle.Top, .Padding = New Padding(14, 12, 14, 14), .BackColor = Theme.AppBack}
            Dim frame As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.AppBack, .AutoScroll = True}

            Dim inner As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.Card, .Padding = New Padding(10, 8, 10, 6)}
            scene.Dock = DockStyle.Fill
            scene.AccessibleName = sceneName
            _points.AccessibleName = pointsName
            inner.Controls.Add(scene)
            inner.Controls.Add(_points)
            scene.BringToFront()
            _sceneCard = Card(inner, DockStyle.Top)

            curves.Dock = DockStyle.Fill
            curves.AccessibleName = curvesName
            Dim curveCard = Card(curves, DockStyle.Fill)

            Values.Dock = DockStyle.Fill
            Values.AccessibleName = "Messwerte"
            _valueCard = Card(Values, DockStyle.Bottom)

            center.Controls.Add(curveCard)
            center.Controls.Add(New Panel With {.Dock = DockStyle.Top, .Height = 12, .BackColor = Theme.AppBack})
            center.Controls.Add(_sceneCard)
            center.Controls.Add(New Panel With {.Dock = DockStyle.Bottom, .Height = 12, .BackColor = Theme.AppBack})
            center.Controls.Add(_valueCard)
            curveCard.BringToFront()

            AddHandler frame.Resize, Sub() FitHeights()
            ' Anzeige beginnt oder die Skalierung wechselt: Beides ändert Höhen, ohne dass sich die Mitte selbst ändert
            AddHandler frame.VisibleChanged, Sub() FitHeights()
            AddHandler frame.DpiChangedAfterParent, Sub() FitHeights()
            _center = center
            _frame = frame
            frame.Controls.Add(center)
            Controls.Add(frame)
            Controls.Add(_left)
            Controls.Add(Options)
            frame.BringToFront()
            SetMode(lessonMode:=True)
        End Sub

        Private Shared Function Card(content As Control, dock As DockStyle) As Panel
            Dim c As New Panel With {.Dock = dock, .Padding = New Padding(1), .BackColor = Theme.Border}
            c.Controls.Add(content)
            Return c
        End Function

        Protected Shared Function SmallButton(text As String) As FlatButton
            Dim b = FlatButton.Secondary(text)
            b.Font = Theme.FontSmallBold
            b.Size = New Size(ControlWidth, 32)
            b.Margin = New Padding(0, 4, 0, 4)
            Return b
        End Function

        ''' <summary>Auswahlliste, die ihre Wahl sofort in die Einstellungen schreibt.</summary>
        Protected Sub AddCombo(flow As FlowLayoutPanel, cmb As ComboBox, name As String, items As IEnumerable(Of String), apply As Action(Of Integer))
            ControlPane.SetupCombo(cmb, items)
            cmb.AccessibleName = name
            flow.Controls.Add(cmb)
            AddHandler cmb.SelectedIndexChanged, Sub() Change(Sub() apply(cmb.SelectedIndex))
        End Sub

        Protected Sub AddToggle(flow As FlowLayoutPanel, t As ToggleSwitch, text As String, apply As Action(Of Boolean))
            ControlPane.SetupToggle(flow, t, text, Color.Empty)
            AddHandler t.CheckedChanged, Sub() Change(Sub() apply(t.Checked))
        End Sub

        Protected Sub AddSlider(flow As FlowLayoutPanel, slider As SliderRow, apply As Action(Of Integer))
            flow.Controls.Add(slider)
            AddHandler slider.ValueChanged, Sub() Change(Sub() apply(slider.Value))
        End Sub

        Protected Sub AddSegments(flow As FlowLayoutPanel, bar As SegmentBar, apply As Action(Of Integer))
            bar.Size = New Size(ControlWidth, 34)
            bar.Margin = New Padding(0, 2, 0, 2)
            flow.Controls.Add(bar)
            AddHandler bar.SegmentClicked, Sub(i) apply(i)
        End Sub

        ''' <summary>Verstärkung: ändert nur die Darstellung, die Marker bleiben stehen.</summary>
        Protected Sub AddGain(flow As FlowLayoutPanel, cmb As ComboBox, gains As IEnumerable(Of String), apply As Action(Of Integer))
            ControlPane.AddLabel(flow, "Verstärkung", "kleinere Zahl = größere Kurven")
            ControlPane.SetupCombo(cmb, gains)
            cmb.AccessibleName = "Verstärkung"
            flow.Controls.Add(cmb)
            AddHandler cmb.SelectedIndexChanged, Sub()
                                                     If Suspend Then Return
                                                     apply(cmb.SelectedIndex)
                                                     Recompute(simulate:=False)
                                                 End Sub
        End Sub

        Protected Sub AddAutoMarkers(flow As FlowLayoutPanel)
            Dim b = SmallButton("Marker automatisch setzen")
            AddHandler b.Click, Sub()
                                    ClearMarkers()
                                    Recompute(simulate:=False)
                                End Sub
            flow.Controls.Add(b)
        End Sub

        ''' <summary>Übernimmt eine Änderung des Benutzers. Von Hand gesetzte Marker gelten nur für die alte Kurve.</summary>
        Protected Sub Change(apply As Action)
            If Suspend Then Return
            apply()
            ClearMarkers()
            Recompute()
        End Sub

        ' =====================================================================
        '  Modus, Lektionen, Berechnung
        ' =====================================================================

        Private Sub SetMode(lessonMode As Boolean)
            _lessonMode = lessonMode
            _left.SetMode(lessonMode)
            If lessonMode Then ApplyLesson(_lessonIndex) Else UpdateInfo(resetScroll:=True)
        End Sub

        Private Sub ApplyLesson(index As Integer)
            If index < 0 OrElse index >= _lessons.Count Then Return
            Dim changed = index <> _lessonIndex
            _lessonIndex = index
            Settings = CloneOf(_lessons(index).Preset)
            _pointKey = _lessons(index).PointKey
            _left.SetLesson(index)
            Suspend = True
            Try
                ShowSettings()
            Finally
                Suspend = False
            End Try
            Recompute()
            UpdateInfo(resetScroll:=True)
            Options.ShowTab(_lessons(index).RightTab)
            If changed Then OnLessonChanged(index)
        End Sub

        Protected Overridable Sub SelectPoint(key As String)
            _pointKey = key
            ShowPoint()
        End Sub

        Private Sub ShowPoint()
            Dim points = ScenePoints()
            ' Der gewählte Punkt kann mit seinem Kanal verschwunden sein
            If Not points.Any(Function(p) p.Key = _pointKey) Then _pointKey = points(0).Key
            _points.SetPoints(points, _pointKey)
            Redraw(_pointKey)
        End Sub

        Protected Sub Recompute(Optional simulate As Boolean = True)
            If simulate Then Me.Simulate()
            ShowPoint()
            Values.SetRows(Rows())
            FitHeights()
            UpdateInfo(resetScroll:=False)
        End Sub

        ''' <summary>Kleinste Höhe der Kurven bei 100 %, damit jede Zeile lesbar bleibt.</summary>
        Protected Overridable ReadOnly Property MinCurveHeight As Integer = 150

        ''' <summary>
        ''' Teilt die Höhe auf Bild, Kurven und Tabelle auf. In niedrigen Fenstern oder bei vielen Werten rückt die Tabelle zusammen,
        ''' reicht der Platz auch dann nicht, lässt sich die Mitte verschieben.
        ''' </summary>
        Private Sub FitHeights()
            If _center Is Nothing Then Return
            Dim sc = DeviceDpi / 96.0F, room = _frame.Height
            Values.Compact = room < 680 * sc OrElse Values.RowCount > 6
            Dim table = CInt(Values.HeightFor(Values.RowCount) * sc)
            Dim scene = CInt(Math.Max(210 * sc, Math.Min(380 * sc, room * 0.38F)))
            _center.Height = Math.Max(room, scene + table + CInt((MinCurveHeight + 24) * sc) + _center.Padding.Vertical)
            _sceneCard.Height = scene
            _valueCard.Height = table
        End Sub

        Private Sub UpdateInfo(resetScroll As Boolean)
            Dim blocks As New List(Of InfoBlock)
            If _lessonMode Then
                blocks.Add(InfoBlock.Title(_lessons(_lessonIndex).Title))
                blocks.AddRange(_lessons(_lessonIndex).Blocks)
                blocks.Add(InfoBlock.Divider())
            Else
                blocks.Add(InfoBlock.Subtitle("Freier Simulator"))
                blocks.Add(InfoBlock.Title("Ausprobieren erwünscht!"))
                blocks.Add(InfoBlock.Para(FreeText))
            End If
            blocks.AddRange(Describe())
            _left.SetBlocks(blocks, resetScroll)
        End Sub

    End Class

End Namespace
