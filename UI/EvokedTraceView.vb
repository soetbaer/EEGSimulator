Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    Public NotInheritable Class EvokedMarker
        Public Property Name As String = ""
        ''' <summary>Zeit in ms; NaN = nicht zu erkennen.</summary>
        Public Property Ms As Double
        ''' <summary>Schild links vom Strich statt rechts.</summary>
        Public Property LabelLeft As Boolean
        Public Property Movable As Boolean = True
    End Class

    ''' <summary>Eine Kurvenzeile: ein Kanal oder ein Auge, mit mehreren übereinandergelegten Durchgängen.</summary>
    Public NotInheritable Class EvokedTrace
        Public Property Title As String = ""
        ''' <summary>Zeilen unter dem Titel.</summary>
        Public Property Notes As String() = Array.Empty(Of String)()
        ''' <summary>Hinweis in Warnfarbe, z. B. »nicht erkennbar«.</summary>
        Public Property Warning As String = ""
        ''' <summary>Farbe des Ableitorts im Bild; leer = kein Farbfeld.</summary>
        Public Property Tint As Color = Color.Empty
        Public Property Runs As Double()() = Array.Empty(Of Double())()
        ''' <summary>Kurve, auf der die Punkte der Marker sitzen.</summary>
        Public Property Mean As Double() = Array.Empty(Of Double)()
        Public Property Markers As EvokedMarker() = Array.Empty(Of EvokedMarker)()
        ''' <summary>Spannung je Skalenteil in <see cref="EvokedTraceView.UnitName"/>.</summary>
        Public Property Gain As Double = 1
        ''' <summary>Lage der Nulllinie im Streifen, 0 = oben, 1 = unten.</summary>
        Public Property Baseline As Single = 0.5F
        ''' <summary>Grenzwert in ms; NaN = keiner.</summary>
        Public Property Limit As Double = Double.NaN
        Public Property LimitName As String = ""
    End Class

    ''' <summary>
    ''' Kurven evozierter Potentiale untereinander. Positive Werte zeigen nach unten, außer bei <see cref="PositiveUp"/> (AEP).
    ''' Marker lassen sich ziehen oder mit den Pfeiltasten verschieben. Die rote Linie ist der Grenzwert.
    ''' </summary>
    Public Class EvokedTraceView
        Inherits Control

        Private _traces As EvokedTrace() = Array.Empty(Of EvokedTrace)()
        Private _windowMs As Double = 1
        Private _stepMs As Double = 1
        Private _trace As Integer
        Private _marker As Integer
        Private _dragging As Boolean

        ''' <summary>Der Benutzer hat eine andere Kurvenzeile gewählt.</summary>
        Public Event TraceSelected(index As Integer)
        Public Event MarkerMoved(trace As Integer, marker As Integer, ms As Double)

        Public Property UnitName As String = "µV"
        Public Property PositiveUp As Boolean
        Public Property SelectedTrace As Integer
            Get
                Return _trace
            End Get
            Set(value As Integer)
                _trace = value
                Invalidate()
            End Set
        End Property
        ''' <summary>Marker, der zu Beginn gewählt ist.</summary>
        Public Property SelectedMarker As Integer
            Get
                Return _marker
            End Get
            Set(value As Integer)
                _marker = value
            End Set
        End Property

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.UserPaint Or
                     ControlStyles.ResizeRedraw Or ControlStyles.Selectable, True)
            BackColor = Theme.Paper
            TabStop = True
        End Sub

        Public Sub SetTraces(traces As EvokedTrace(), windowMs As Double, stepMs As Double)
            _traces = traces
            _windowMs = windowMs
            _stepMs = stepMs
            _trace = Math.Max(0, Math.Min(_trace, traces.Length - 1))
            _marker = Math.Max(0, Math.Min(_marker, traces(_trace).Markers.Length - 1))
            Invalidate()
        End Sub

        Private Function Sc() As Single
            Return DeviceDpi / 96.0F
        End Function

        Private Function Plot() As RectangleF
            Dim s = Sc()
            Return New RectangleF(150 * s, 8 * s, Math.Max(50, Width - 150 * s - 62 * s), Math.Max(40, Height - 8 * s - 28 * s))
        End Function

        Private Function Band(index As Integer) As RectangleF
            Dim p = Plot()
            Return New RectangleF(p.Left, p.Top + index * p.Height / _traces.Length, p.Width, p.Height / _traces.Length)
        End Function

        Private Function XOf(ms As Double) As Single
            Dim p = Plot()
            Return p.Left + CSng(ms / _windowMs) * p.Width
        End Function

        ''' <summary>Höhe eines Skalenteils in Pixeln.</summary>
        Private Function Division() As Single
            Return Band(0).Height / If(_traces.Length > 2, 3.0F, 4.4F)
        End Function

        ' ---------- Zeichnen ----------

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            g.Clear(BackColor)
            If _traces.Length = 0 Then Return
            Dim s = Sc(), p = Plot()
            Using b As New SolidBrush(Theme.LabelColumn)
                g.FillRectangle(b, 0, 0, p.Left, Height)
            End Using
            For i = 0 To 10
                Dim x = p.Left + p.Width * i / 10
                Using pen As New Pen(If(i Mod 5 = 0, Theme.GridMajor, Theme.Border))
                    g.DrawLine(pen, x, p.Top, x, p.Bottom)
                End Using
                If i Mod 2 = 0 Then
                    TextRenderer.DrawText(g, $"{NerveReport.Num(_windowMs * i / 10, 0)}{If(i = 10, " ms", "")}", Theme.FontSmall.ForScreen(Me),
                                          New Rectangle(CInt(x - 30 * s), CInt(p.Bottom + 5 * s), CInt(60 * s), CInt(18 * s)), Theme.TextMuted, TextFormatFlags.HorizontalCenter)
                End If
            Next
            For i = 0 To _traces.Length - 1
                DrawTrace(g, s, i)
            Next
            DrawCalibration(g, s, p)
            If Focused Then
                Using pen As New Pen(Theme.Accent, 2 * s)
                    g.DrawRectangle(pen, s, s, Width - 2 * s, Height - 2 * s)
                End Using
            End If
        End Sub

        Private Sub DrawTrace(g As Graphics, s As Single, index As Integer)
            Dim band = Me.Band(index), t = _traces(index)
            Dim active = index = _trace AndAlso _traces.Length > 1
            If active Then
                Using b As New SolidBrush(Theme.Selected)
                    g.FillRectangle(b, 0, band.Top, band.Left, band.Height)
                End Using
            End If
            If index > 0 Then
                Using pen As New Pen(Theme.GridMajor)
                    g.DrawLine(pen, 0, band.Top, band.Right, band.Top)
                End Using
            End If
            DrawNotes(g, s, band, t)

            If Not Double.IsNaN(t.Limit) Then
                Using pen As New Pen(Theme.WarnAccent, 1.4F * s) With {.DashStyle = DashStyle.Dot}
                    g.DrawLine(pen, XOf(t.Limit), band.Top, XOf(t.Limit), band.Bottom)
                End Using
            End If

            Dim scale = Division() / t.Gain * If(PositiveUp, -1, 1)
            Dim baseY = band.Top + band.Height * t.Baseline
            Dim clip = g.Save()
            g.SetClip(band)
            Using pen As New Pen(Theme.GridMajor)
                g.DrawLine(pen, band.Left, baseY, band.Right, baseY)
            End Using
            g.SmoothingMode = SmoothingMode.AntiAlias
            For run = t.Runs.Length - 1 To 0 Step -1
                Dim samples = t.Runs(run)
                Using pen As New Pen(If(run = 0, Theme.Trace, Theme.Accent), 1.5F * s) With {.LineJoin = LineJoin.Round}
                    g.DrawLines(pen, samples.Select(Function(v, i) New PointF(band.Left + CSng(band.Width * i * _stepMs / _windowMs),
                                CSng(Math.Max(band.Top - 20, Math.Min(band.Bottom + 20, baseY + v * scale))))).ToArray())
                End Using
            Next
            g.Restore(clip)
            ' Rechtes Ende des Schilds, das über die Grenzlinie ragt
            Dim tagEnd = 0
            For marker = 0 To t.Markers.Length - 1
                Dim m = t.Markers(marker)
                If Double.IsNaN(m.Ms) Then Continue For
                Dim x = XOf(m.Ms)
                Dim y = CSng(Math.Max(band.Top + 4 * s, Math.Min(band.Bottom - 4 * s, baseY + ValueAt(t.Mean, _stepMs, m.Ms) * scale)))
                Dim selected = active AndAlso marker = _marker
                Using pen As New Pen(Theme.MarkerLine, If(selected, 2.0F, 1.4F) * s) With {.DashStyle = DashStyle.Dash}, b As New SolidBrush(Theme.MarkerLine)
                    g.DrawLine(pen, x, band.Top + 18 * s, x, band.Bottom)
                    g.SmoothingMode = SmoothingMode.AntiAlias
                    g.FillEllipse(b, x - 4 * s, y - 4 * s, 8 * s, 8 * s)
                    g.SmoothingMode = SmoothingMode.Default
                End Using
                ' hinter dem Grenzwert steht das Schild rechts, links stünde es auf der Grenzlinie
                Dim toLeft = m.LabelLeft AndAlso Not m.Ms > t.Limit
                Dim label = If(IsNarrow(band), m.Name, LabelOf(m))
                Dim w = TextRenderer.MeasureText(label, Theme.FontSmallBold.ForScreen(Me), Size.Empty, TextFormatFlags.NoPadding).Width
                If Not toLeft AndAlso t.Markers.Any(Function(o) o.Ms > m.Ms AndAlso Not o.LabelLeft AndAlso XOf(o.Ms) < x + w) Then
                    ' Der nächste Gipfel ist zu nah für die Zeitangabe
                    label = m.Name
                    w = TextRenderer.MeasureText(label, Theme.FontSmallBold.ForScreen(Me), Size.Empty, TextFormatFlags.NoPadding).Width
                End If
                If Not toLeft AndAlso x < XOf(t.Limit) + 60 * s Then tagEnd = Math.Max(tagEnd, CInt(x + w + 8 * s))
                DrawTag(g, label, Theme.FontSmallBold.ForScreen(Me), CInt(If(toLeft, x - w - If(IsNarrow(band), 9, 3) * s, x + 3 * s)), CInt(band.Top + 3 * s), Theme.AccentDark)
            Next
            If Not Double.IsNaN(t.Limit) AndAlso t.LimitName <> "" Then
                ' oben oder unten, wo die Kurve gleich hinter dem Grenzwert nicht verläuft
                Dim after = t.Mean.Skip(CInt(t.Limit / _stepMs)).Take(CInt(_windowMs * 0.08 / _stepMs)).DefaultIfEmpty(0).Average() * scale
                Dim left = CInt(XOf(t.Limit) + 4 * s)
                TextRenderer.DrawText(g, t.LimitName, Theme.FontSmall.ForScreen(Me), New Point(If(after > 0, Math.Max(left, tagEnd), left), CInt(If(after > 0, band.Top + 3 * s, band.Bottom - 17 * s))), Theme.WarnText, TextFormatFlags.NoPadding)
            End If
        End Sub

        ''' <summary>In niedrigen Streifen stehen die Zeiten links in der Beschriftung statt auf der Kurve.</summary>
        Private Function IsNarrow(band As RectangleF) As Boolean
            Return band.Height < 60 * Sc()
        End Function

        Private Shared Function LabelOf(m As EvokedMarker) As String
            Return $"{m.Name} {NerveReport.Num(m.Ms, 1)} ms"
        End Function

        ''' <summary>Beschriftung auf hellem Grund, damit die Kurve sie nicht durchkreuzt.</summary>
        Private Sub DrawTag(g As Graphics, text As String, font As Font, x As Integer, y As Integer, color As Color)
            Dim size = TextRenderer.MeasureText(text, font, Drawing.Size.Empty, TextFormatFlags.NoPadding)
            Using b As New SolidBrush(Color.FromArgb(215, BackColor))
                g.FillRectangle(b, x - 1, y, size.Width + 2, size.Height)
            End Using
            TextRenderer.DrawText(g, text, font, New Point(x, y), color, TextFormatFlags.NoPadding)
        End Sub

        Private Sub DrawNotes(g As Graphics, s As Single, band As RectangleF, t As EvokedTrace)
            Dim left = 8 * s
            If Not t.Tint.IsEmpty Then
                Using b As New SolidBrush(t.Tint)
                    g.FillRectangle(b, 0, band.Top + 1, 4 * s, band.Height - 1)
                End Using
                left = 11 * s
            End If
            Dim y = band.Top + If(IsNarrow(band), 3, 8) * s
            TextRenderer.DrawText(g, t.Title, Theme.FontChannel.ForScreen(Me), New Point(CInt(left), CInt(y)), Theme.TextDark, TextFormatFlags.NoPadding)
            y += If(IsNarrow(band), 17, 20) * s
            Dim lines = t.Notes.Select(Function(n) (Text:=n, Color:=Theme.TextMuted)).ToList()
            If IsNarrow(band) Then lines.InsertRange(0, t.Markers.Where(Function(m) Not Double.IsNaN(m.Ms)).Select(Function(m) (LabelOf(m), Theme.AccentDark)))
            If t.Warning <> "" Then lines.Insert(0, (t.Warning, Theme.WarnText))
            For Each line In lines
                If y + 14 * s > band.Bottom Then Exit For
                TextRenderer.DrawText(g, line.Text, Theme.FontSmall.ForScreen(Me), New Point(CInt(left), CInt(y)), line.Color, TextFormatFlags.NoPadding)
                y += 16 * s
            Next
        End Sub

        Private Sub DrawCalibration(g As Graphics, s As Single, p As RectangleF)
            ' Haben die Kanäle verschiedene Maßstäbe, steht an jedem einer
            Dim bars = If(_traces.Select(Function(t) t.Gain).Distinct().Count() > 1, _traces.Length, 1)
            For i = 0 To bars - 1
                Dim middle = If(bars > 1, Band(i).Top + Band(i).Height / 2, p.Top + p.Height / 2)
                Dim barX = p.Right + 12 * s, barY = middle + Division() / 2
                Using pen As New Pen(Theme.TextDark, 1.6F * s)
                    g.DrawLine(pen, barX, barY - Division(), barX, barY)
                    g.DrawLine(pen, barX - 3 * s, barY, barX + 3 * s, barY)
                    g.DrawLine(pen, barX - 3 * s, barY - Division(), barX + 3 * s, barY - Division())
                End Using
                Dim gain = _traces(i).Gain
                TextRenderer.DrawText(g, $"{NerveReport.Num(gain, If(gain = Math.Floor(gain), 0, 1))} {UnitName}", Theme.FontSmall.ForScreen(Me), New Point(CInt(barX + 5 * s), CInt(barY - Division() / 2 - 8 * s)), Theme.TextDark, TextFormatFlags.NoPadding)
            Next
            TextRenderer.DrawText(g, If(PositiveUp, "pos. ▲", "neg. ▲"), Theme.FontSmall.ForScreen(Me), New Point(CInt(p.Right + 8 * s), CInt(p.Top)), Theme.TextMuted)
            TextRenderer.DrawText(g, If(PositiveUp, "neg. ▼", "pos. ▼"), Theme.FontSmall.ForScreen(Me), New Point(CInt(p.Right + 8 * s), CInt(p.Bottom - 16 * s)), Theme.TextMuted)
        End Sub

        ' ---------- Maus und Tastatur ----------

        Private Function TraceAt(y As Integer) As Integer
            Dim p = Plot()
            Return Math.Max(0, Math.Min(_traces.Length - 1, CInt(Math.Floor((y - p.Top) / p.Height * _traces.Length))))
        End Function

        Private Function MarkerAt(trace As Integer, x As Integer) As Integer
            Dim best = -1, distance = 9.0 * Sc()
            For i = 0 To _traces(trace).Markers.Length - 1
                Dim m = _traces(trace).Markers(i)
                If Double.IsNaN(m.Ms) OrElse Not m.Movable Then Continue For
                Dim d = Math.Abs(XOf(m.Ms) - x)
                If d <= distance Then
                    distance = d
                    best = i
                End If
            Next
            Return best
        End Function

        Private Sub Choose(trace As Integer)
            If trace = _trace Then Return
            _trace = trace
            RaiseEvent TraceSelected(trace)
        End Sub

        Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
            MyBase.OnMouseDown(e)
            Focus()
            If _traces.Length = 0 OrElse e.Button <> MouseButtons.Left Then Return
            Dim trace = TraceAt(e.Y), marker = MarkerAt(trace, e.X)
            If marker >= 0 Then _marker = marker
            _dragging = marker >= 0
            Choose(trace)
            Invalidate()
        End Sub

        Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
            MyBase.OnMouseMove(e)
            If _traces.Length = 0 Then Return
            If Not _dragging Then
                Cursor = If(MarkerAt(TraceAt(e.Y), e.X) >= 0, Cursors.SizeWE, Cursors.Default)
                Return
            End If
            Dim p = Plot()
            MoveMarker((e.X - p.Left) / p.Width * _windowMs)
        End Sub

        Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
            MyBase.OnMouseUp(e)
            _dragging = False
        End Sub

        Private Sub MoveMarker(ms As Double)
            ' Raster wie die Kurve
            RaiseEvent MarkerMoved(_trace, _marker, Math.Round(Math.Max(0, Math.Min(_windowMs, ms)) / _stepMs) * _stepMs)
        End Sub

        Protected Overrides Function IsInputKey(keyData As Keys) As Boolean
            Select Case keyData
                Case Keys.Left, Keys.Right, Keys.Up, Keys.Down : Return True
            End Select
            Return MyBase.IsInputKey(keyData)
        End Function

        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            MyBase.OnKeyDown(e)
            If _traces.Length = 0 Then Return
            Select Case e.KeyCode
                Case Keys.Left, Keys.Right
                    If _marker >= _traces(_trace).Markers.Length Then Return
                    Dim m = _traces(_trace).Markers(_marker)
                    If Double.IsNaN(m.Ms) OrElse Not m.Movable Then Return
                    MoveMarker(m.Ms + If(e.KeyCode = Keys.Left, -_stepMs, _stepMs))
                Case Keys.Up, Keys.Down
                    ' erst durch die Marker einer Kurve, dann zur nächsten
                    Dim forward = e.KeyCode = Keys.Down
                    Dim target = _marker + If(forward, 1, -1)
                    If target >= 0 AndAlso target < _traces(_trace).Markers.Length Then
                        _marker = target
                    ElseIf If(forward, _trace < _traces.Length - 1, _trace > 0) Then
                        Dim trace = _trace + If(forward, 1, -1)
                        _marker = If(forward, 0, Math.Max(0, _traces(trace).Markers.Length - 1))
                        Choose(trace)
                    End If
                Case Else : Return
            End Select
            Invalidate()
            e.Handled = True
        End Sub

        Protected Overrides Sub OnGotFocus(e As EventArgs)
            MyBase.OnGotFocus(e) : Invalidate()
        End Sub

        Protected Overrides Sub OnLostFocus(e As EventArgs)
            MyBase.OnLostFocus(e) : Invalidate()
        End Sub

    End Class

End Namespace
