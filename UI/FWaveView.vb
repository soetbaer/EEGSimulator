Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    ''' <summary>
    ''' F-Wellen-Messung: alle Einzelreize untereinander, negativ nach oben. Links die M-Antwort, rechts von
    ''' <see cref="NerveSimulator.FSplitMs"/> zehnfach vergrößert die F-Wellen. Drei Marker: M, kürzeste und längste F-Latenz.
    ''' </summary>
    Public Class FWaveView
        Inherits Control

        Private Shared ReadOnly MarkerNames As String() = {"M", "F kurz", "F lang"}

        Private _settings As NerveSettings
        Private _result As NerveResult
        Private _marker As Integer = 1
        Private _drag As Integer = -1

        Public Event MarkerMoved(marker As Integer, ms As Double)

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.UserPaint Or
                     ControlStyles.ResizeRedraw Or ControlStyles.Selectable, True)
            BackColor = Theme.Paper
            TabStop = True
        End Sub

        Public Sub SetData(settings As NerveSettings, result As NerveResult)
            _settings = settings
            _result = result
            Invalidate()
        End Sub

        Private Function Sc() As Single
            Return DeviceDpi / 96.0F
        End Function

        Private Function Plot() As RectangleF
            Dim s = Sc()
            Return New RectangleF(150 * s, 24 * s, Math.Max(50, Width - 150 * s - 62 * s), Math.Max(40, Height - 24 * s - 28 * s))
        End Function

        Private Function XOf(ms As Double) As Single
            Dim p = Plot()
            Return p.Left + CSng(ms / _result.WindowMs) * p.Width
        End Function

        ''' <summary>Stelle eines Markers; NaN, wenn es dort nichts zu messen gibt.</summary>
        Private Function MarkerMs(marker As Integer) As Double
            If marker = 0 Then Return If(_result.Traces(0).Measurable, _result.Latency(_settings, 0), Double.NaN)
            Return _result.F.Latency(_settings, marker)
        End Function

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            g.Clear(BackColor)
            If _result Is Nothing OrElse _result.F Is Nothing Then Return
            Dim s = Sc(), p = Plot()
            Dim splitX = XOf(NerveSimulator.FSplitMs)
            Dim sweeps = _result.F.Sweeps

            Using b As New SolidBrush(Theme.LabelColumn)
                g.FillRectangle(b, 0, 0, p.Left, Height)
            End Using
            Using b As New SolidBrush(Color.FromArgb(120, Theme.LabelColumn))
                g.FillRectangle(b, p.Left, p.Top, splitX - p.Left, p.Height)
            End Using

            ' ---- Zeitraster ----
            For i = 0 To 10
                Dim x = p.Left + p.Width * i / 10
                Using pen As New Pen(If(i Mod 5 = 0, Theme.GridMajor, Theme.Border))
                    g.DrawLine(pen, x, p.Top, x, p.Bottom)
                End Using
                If i Mod 2 = 0 Then
                    TextRenderer.DrawText(g, $"{NerveReport.Num(_result.WindowMs * i / 10, 0)}{If(i = 10, " ms", "")}", Theme.FontSmall.ForScreen(Me),
                                          New Rectangle(CInt(x - 30 * s), CInt(p.Bottom + 5 * s), CInt(60 * s), CInt(18 * s)), Theme.TextMuted, TextFormatFlags.HorizontalCenter)
                End If
            Next

            DrawLabels(g, s, p)

            ' ---- Kurven: ein Skalenteil ist überall gleich hoch, nur seine Bedeutung wechselt an der Trennlinie ----
            Dim rowH = (p.Height - 14 * s) / sweeps.Length
            Dim division = Math.Max(7 * s, p.Height / 13)
            Dim perMv = CSng(division / _settings.FGain)
            Dim splitIndex = CInt(NerveSimulator.FSplitMs / _result.WindowMs * NerveSimulator.SampleCount)
            Dim clip = g.Save()
            g.SetClip(p)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using pen As New Pen(Theme.Trace, 1.3F * s) With {.LineJoin = LineJoin.Round}
                For k = 0 To sweeps.Length - 1
                    Dim baseY = p.Top + rowH * (k + 0.7F)
                    Dim data = sweeps(k)
                    Dim at = Function(i As Integer, scale As Single) New PointF(p.Left + p.Width * i / data.Length, Math.Max(p.Top - 20, Math.Min(p.Bottom + 20, baseY - CSng(data(i)) * scale)))
                    g.DrawLines(pen, Enumerable.Range(0, splitIndex).Select(Function(i) at(i, perMv)).ToArray())
                    g.DrawLines(pen, Enumerable.Range(splitIndex, data.Length - splitIndex).Select(Function(i) at(i, perMv * 10)).ToArray())
                Next
            End Using
            g.Restore(clip)
            Using pen As New Pen(Theme.TextMuted, 1.4F * s)
                g.DrawLine(pen, splitX, p.Top, splitX, p.Bottom)
            End Using

            ' ---- Eichung rechts, gültig für die F-Wellen ----
            Dim barX = p.Right + 12 * s, barY = p.Top + p.Height / 2 + division / 2
            Using pen As New Pen(Theme.TextDark, 1.6F * s)
                g.DrawLine(pen, barX, barY - division, barX, barY)
                g.DrawLine(pen, barX - 3 * s, barY, barX + 3 * s, barY)
                g.DrawLine(pen, barX - 3 * s, barY - division, barX + 3 * s, barY - division)
            End Using
            TextRenderer.DrawText(g, NerveCurveView.GainText(_settings.FGain / 10, "mV"), Theme.FontSmall.ForScreen(Me), New Point(CInt(barX + 3 * s), CInt(barY - division / 2 - 8 * s)), Theme.TextDark, TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, "neg. ▲", Theme.FontSmall.ForScreen(Me), New Point(CInt(p.Right + 8 * s), CInt(p.Top)), Theme.TextMuted)

            Dim free = 0.0F
            For marker = 0 To 2
                free = DrawMarker(g, s, p, marker, free)
            Next
            If Focused Then
                Using pen As New Pen(Theme.Accent, 2 * s)
                    g.DrawRectangle(pen, s, s, Width - 2 * s, Height - 2 * s)
                End Using
            End If
        End Sub

        Private Sub DrawLabels(g As Graphics, s As Single, p As RectangleF)
            Dim f = _result.F
            Dim lines = {$"{NerveReport.Num(_settings.Currents(0), 0)} mA, {f.Latencies.Length} Reize",
                         $"M-Antwort: {NerveCurveView.GainText(_settings.FGain, "mV")}",
                         $"F-Wellen: {NerveCurveView.GainText(_settings.FGain / 10, "mV")}",
                         If(f.Readable, $"{f.Count} F-Wellen", "nicht lesbar")}
            Dim stim = _settings.Study.Stimuli(0)
            TextRenderer.DrawText(g, $"{stim.Key}  {stim.Name}", Theme.FontChannel.ForScreen(Me), New Rectangle(CInt(8 * s), CInt(8 * s), CInt(p.Left - 12 * s), CInt(18 * s)),
                                  Theme.TextDark, TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPadding)
            For i = 0 To lines.Length - 1
                Dim y = (28 + 17 * i) * s
                If y + 16 * s > Height Then Exit For
                TextRenderer.DrawText(g, lines(i), Theme.FontSmall.ForScreen(Me), New Point(CInt(8 * s), CInt(y)), Theme.TextMuted, TextFormatFlags.NoPadding)
            Next
        End Sub

        ''' <summary>Zeichnet Strich und Schild. Das Schild beginnt frühestens bei <paramref name="free"/>; zurück kommt der nächste freie Platz.</summary>
        Private Function DrawMarker(g As Graphics, s As Single, p As RectangleF, marker As Integer, free As Single) As Single
            Dim ms = MarkerMs(marker)
            If Double.IsNaN(ms) OrElse (marker = 2 AndAlso _result.F.Count < 2) Then Return free
            Dim x = XOf(ms)
            Using pen As New Pen(Theme.MarkerLine, If(marker = _marker, 2.0F, 1.4F) * s) With {.DashStyle = DashStyle.Dash}
                g.DrawLine(pen, x, p.Top, x, p.Bottom)
            End Using
            Using b As New SolidBrush(Theme.MarkerLine)
                g.FillPolygon(b, {New PointF(x - 6 * s, p.Bottom + 3 * s), New PointF(x + 6 * s, p.Bottom + 3 * s), New PointF(x, p.Bottom - 7 * s)})
            End Using
            Dim label = $"{MarkerNames(marker)} {NerveReport.Num(ms, 1)} ms"
            Dim w = TextRenderer.MeasureText(label, Theme.FontSmallBold.ForScreen(Me), Size.Empty, TextFormatFlags.NoPadding).Width
            ' M am linken Rand, kürzeste links, längste rechts vom Strich, damit sich die Schilder nicht überdecken
            Dim left = If(marker = 1, x - w - 2 * s, If(marker = 0, Math.Max(p.Left, x - w / 2.0F), x + 2 * s))
            left = Math.Min(Math.Max(left, free), Width - w - 2 * s)
            TextRenderer.DrawText(g, label, Theme.FontSmallBold.ForScreen(Me), New Point(CInt(left), CInt(p.Top - 18 * s)), Theme.AccentDark, TextFormatFlags.NoPadding)
            Return left + w + 8 * s
        End Function

        ' ---------- Maus und Tastatur ----------

        Private Function MarkerAt(x As Integer) As Integer
            Dim best = -1, distance = 9.0 * Sc()
            For marker = 0 To 2
                Dim ms = MarkerMs(marker)
                If Double.IsNaN(ms) Then Continue For
                Dim d = Math.Abs(XOf(ms) - x)
                If d <= distance Then
                    distance = d
                    best = marker
                End If
            Next
            Return best
        End Function

        Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
            MyBase.OnMouseDown(e)
            Focus()
            If _result?.F Is Nothing OrElse e.Button <> MouseButtons.Left Then Return
            _drag = MarkerAt(e.X)
            If _drag >= 0 Then _marker = _drag
            Invalidate()
        End Sub

        Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
            MyBase.OnMouseMove(e)
            If _result?.F Is Nothing Then Return
            If _drag < 0 Then
                Cursor = If(MarkerAt(e.X) >= 0, Cursors.SizeWE, Cursors.Default)
                Return
            End If
            Dim p = Plot()
            MoveMarker(_drag, (e.X - p.Left) / p.Width * _result.WindowMs)
        End Sub

        Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
            MyBase.OnMouseUp(e)
            _drag = -1
        End Sub

        Private Sub MoveMarker(marker As Integer, ms As Double)
            ' Raster 0,1 ms
            RaiseEvent MarkerMoved(marker, Math.Round(Math.Max(0, Math.Min(_result.WindowMs, ms)) * 10) / 10)
        End Sub

        Protected Overrides Function IsInputKey(keyData As Keys) As Boolean
            Select Case keyData
                Case Keys.Left, Keys.Right, Keys.Up, Keys.Down : Return True
            End Select
            Return MyBase.IsInputKey(keyData)
        End Function

        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            MyBase.OnKeyDown(e)
            If _result?.F Is Nothing Then Return
            Select Case e.KeyCode
                Case Keys.Left, Keys.Right
                    Dim ms = MarkerMs(_marker)
                    If Double.IsNaN(ms) Then Return
                    MoveMarker(_marker, ms + If(e.KeyCode = Keys.Left, -0.1, 0.1))
                Case Keys.Up : _marker = Math.Max(0, _marker - 1)
                Case Keys.Down : _marker = Math.Min(2, _marker + 1)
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
