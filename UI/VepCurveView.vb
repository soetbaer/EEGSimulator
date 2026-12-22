Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    ''' <summary>
    ''' VEP beider Augen untereinander, negativ nach oben. Je Auge liegen zwei Durchgänge übereinander,
    ''' die Marker N75 und P100 lassen sich ziehen. Die rote Linie ist der Grenzwert der P100.
    ''' </summary>
    Public Class VepCurveView
        Inherits Control

        Private Shared ReadOnly MarkerNames As String() = {"N75", "P100"}

        Private _settings As VepSettings
        Private _result As VepResult
        Private _marker As Integer = 1
        Private _dragging As Boolean

        Public Event EyeClicked(eye As Integer)
        Public Event MarkerMoved(eye As Integer, marker As Integer, ms As Double)

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.UserPaint Or
                     ControlStyles.ResizeRedraw Or ControlStyles.Selectable, True)
            BackColor = Theme.Paper
            TabStop = True
        End Sub

        Public Sub SetData(settings As VepSettings, result As VepResult)
            _settings = settings
            _result = result
            Invalidate()
        End Sub

        Private Function Sc() As Single
            Return DeviceDpi / 96.0F
        End Function

        Private Function Plot() As RectangleF
            Dim s = Sc()
            Return New RectangleF(150 * s, 8 * s, Math.Max(50, Width - 150 * s - 62 * s), Math.Max(40, Height - 8 * s - 28 * s))
        End Function

        Private Function Band(eye As Integer) As RectangleF
            Dim p = Plot()
            Return New RectangleF(p.Left, p.Top + eye * p.Height / 2, p.Width, p.Height / 2)
        End Function

        Private Function XOf(ms As Double) As Single
            Dim p = Plot()
            Return p.Left + CSng(ms / _result.WindowMs) * p.Width
        End Function

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            g.Clear(BackColor)
            If _result Is Nothing Then Return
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
                    TextRenderer.DrawText(g, $"{NerveReport.Num(_result.WindowMs * i / 10, 0)}{If(i = 10, " ms", "")}", Theme.FontSmall,
                                          New Rectangle(CInt(x - 30 * s), CInt(p.Bottom + 5 * s), CInt(60 * s), CInt(18 * s)), Theme.TextMuted, TextFormatFlags.HorizontalCenter)
                End If
            Next

            ' ---- Grenzwert der P100 ----
            Dim limit = VepReport.P100Limit(_settings)
            Using pen As New Pen(Theme.WarnAccent, 1.4F * s) With {.DashStyle = DashStyle.Dot}
                g.DrawLine(pen, XOf(limit.Limit), p.Top, XOf(limit.Limit), p.Bottom)
            End Using
            TextRenderer.DrawText(g, "Grenze P100", Theme.FontSmall, New Point(CInt(XOf(limit.Limit) + 4 * s), CInt(p.Bottom - 17 * s)), Theme.WarnText, TextFormatFlags.NoPadding)

            For eye = 0 To 1
                DrawEye(g, s, eye)
            Next
            DrawCalibration(g, s, p)
            If Focused Then
                Using pen As New Pen(Theme.Accent, 2 * s)
                    g.DrawRectangle(pen, s, s, Width - 2 * s, Height - 2 * s)
                End Using
            End If
        End Sub

        ''' <summary>Höhe eines Skalenteils in Pixeln.</summary>
        Private Function Division() As Single
            Return Band(0).Height / 4.4F
        End Function

        Private Sub DrawEye(g As Graphics, s As Single, eye As Integer)
            Dim band = Me.Band(eye)
            Dim data = _result.Eyes(eye)
            Dim active = (eye = _settings.Eye)
            If active Then
                Using b As New SolidBrush(Theme.Selected)
                    g.FillRectangle(b, 0, band.Top, band.Left, band.Height)
                End Using
            End If
            If eye > 0 Then
                Using pen As New Pen(Theme.GridMajor)
                    g.DrawLine(pen, 0, band.Top, band.Right, band.Top)
                End Using
            End If

            ' ---- Beschriftung links ----
            Dim lines = {If(_settings.Averages = 1, "nicht gemittelt", $"{_settings.Averages} Mittelungen"), "2 Durchgänge", If(data.Measurable, "", "P100 nicht erkennbar")}
            TextRenderer.DrawText(g, If(eye = 0, "Rechtes Auge", "Linkes Auge"), Theme.FontChannel, New Point(CInt(8 * s), CInt(band.Top + 8 * s)), Theme.TextDark, TextFormatFlags.NoPadding)
            For i = 0 To lines.Length - 1
                Dim y = band.Top + (28 + 17 * i) * s
                If y + 16 * s > band.Bottom Then Exit For
                TextRenderer.DrawText(g, lines(i), Theme.FontSmall, New Point(CInt(8 * s), CInt(y)), If(i = 2, Theme.WarnText, Theme.TextMuted), TextFormatFlags.NoPadding)
            Next

            ' ---- Kurven: positiv nach unten ----
            Dim scale = Division() / _settings.Gain
            Dim baseY = band.Top + band.Height * 0.48F
            Dim clip = g.Save()
            g.SetClip(band)
            Using pen As New Pen(Theme.GridMajor)
                g.DrawLine(pen, band.Left, baseY, band.Right, baseY)
            End Using
            g.SmoothingMode = SmoothingMode.AntiAlias
            For run = 1 To 0 Step -1
                Dim samples = data.Runs(run)
                Using pen As New Pen(If(run = 0, Theme.Trace, Theme.Accent), 1.5F * s) With {.LineJoin = LineJoin.Round}
                    g.DrawLines(pen, samples.Select(Function(v, i) New PointF(band.Left + band.Width * i / samples.Length,
                                CSng(Math.Max(band.Top - 20, Math.Min(band.Bottom + 20, baseY + v * scale))))).ToArray())
                End Using
            Next
            g.Restore(clip)

            For marker = 0 To 1
                Dim ms = _result.Latency(_settings, eye, marker)
                If Double.IsNaN(ms) Then Continue For
                Dim x = XOf(ms), at = Math.Max(0, Math.Min(data.Mean.Length - 1, CInt(ms / VepSimulator.StepMs)))
                Dim y = CSng(Math.Max(band.Top + 4 * s, Math.Min(band.Bottom - 4 * s, baseY + data.Mean(at) * scale)))
                Dim selected = active AndAlso marker = _marker
                Using pen As New Pen(Theme.MarkerLine, If(selected, 2.0F, 1.4F) * s) With {.DashStyle = DashStyle.Dash}, b As New SolidBrush(Theme.MarkerLine)
                    g.DrawLine(pen, x, band.Top + 18 * s, x, band.Bottom)
                    g.FillEllipse(b, x - 4 * s, y - 4 * s, 8 * s, 8 * s)
                End Using
                Dim label = $"{MarkerNames(marker)} {NerveReport.Num(ms, 1)} ms"
                Dim w = TextRenderer.MeasureText(label, Theme.FontSmallBold, Size.Empty, TextFormatFlags.NoPadding).Width
                ' N75 links, P100 rechts vom Strich, damit sich die Schilder nicht überdecken
                TextRenderer.DrawText(g, label, Theme.FontSmallBold, New Point(CInt(If(marker = 0, x - w - 3 * s, x + 3 * s)), CInt(band.Top + 3 * s)), Theme.AccentDark, TextFormatFlags.NoPadding)
            Next
        End Sub

        Private Sub DrawCalibration(g As Graphics, s As Single, p As RectangleF)
            Dim barX = p.Right + 12 * s, barY = p.Top + p.Height / 2 + Division() / 2
            Using pen As New Pen(Theme.TextDark, 1.6F * s)
                g.DrawLine(pen, barX, barY - Division(), barX, barY)
                g.DrawLine(pen, barX - 3 * s, barY, barX + 3 * s, barY)
                g.DrawLine(pen, barX - 3 * s, barY - Division(), barX + 3 * s, barY - Division())
            End Using
            TextRenderer.DrawText(g, $"{NerveReport.Num(_settings.Gain, 0)} µV", Theme.FontSmall, New Point(CInt(barX + 5 * s), CInt(barY - Division() / 2 - 8 * s)), Theme.TextDark, TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, "neg. ▲", Theme.FontSmall, New Point(CInt(p.Right + 8 * s), CInt(p.Top)), Theme.TextMuted)
            TextRenderer.DrawText(g, "pos. ▼", Theme.FontSmall, New Point(CInt(p.Right + 8 * s), CInt(p.Bottom - 16 * s)), Theme.TextMuted)
        End Sub

        ' ---------- Maus und Tastatur ----------

        Private Function EyeAt(y As Integer) As Integer
            Return If(y < Band(1).Top, 0, 1)
        End Function

        Private Function MarkerAt(eye As Integer, x As Integer) As Integer
            Dim best = -1, distance = 9.0 * Sc()
            For marker = 0 To 1
                Dim ms = _result.Latency(_settings, eye, marker)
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
            If _result Is Nothing OrElse e.Button <> MouseButtons.Left Then Return
            Dim eye = EyeAt(e.Y), marker = MarkerAt(eye, e.X)
            If marker >= 0 Then _marker = marker
            _dragging = marker >= 0
            If eye <> _settings.Eye Then RaiseEvent EyeClicked(eye)
            Invalidate()
        End Sub

        Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
            MyBase.OnMouseMove(e)
            If _result Is Nothing Then Return
            If Not _dragging Then
                Cursor = If(MarkerAt(EyeAt(e.Y), e.X) >= 0, Cursors.SizeWE, Cursors.Default)
                Return
            End If
            Dim p = Plot()
            MoveMarker((e.X - p.Left) / p.Width * _result.WindowMs)
        End Sub

        Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
            MyBase.OnMouseUp(e)
            _dragging = False
        End Sub

        Private Sub MoveMarker(ms As Double)
            ' Raster 0,5 ms wie die Kurve
            RaiseEvent MarkerMoved(_settings.Eye, _marker, Math.Round(Math.Max(0, Math.Min(_result.WindowMs, ms)) * 2) / 2)
        End Sub

        Protected Overrides Function IsInputKey(keyData As Keys) As Boolean
            Select Case keyData
                Case Keys.Left, Keys.Right, Keys.Up, Keys.Down : Return True
            End Select
            Return MyBase.IsInputKey(keyData)
        End Function

        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            MyBase.OnKeyDown(e)
            If _result Is Nothing Then Return
            ' Reihenfolge der vier Marker: rechtes Auge N75, P100, linkes Auge N75, P100
            Dim position = 2 * _settings.Eye + _marker
            Select Case e.KeyCode
                Case Keys.Left, Keys.Right
                    Dim ms = _result.Latency(_settings, _settings.Eye, _marker)
                    If Double.IsNaN(ms) Then Return
                    MoveMarker(ms + If(e.KeyCode = Keys.Left, -0.5, 0.5))
                Case Keys.Up, Keys.Down
                    position = Math.Max(0, Math.Min(3, position + If(e.KeyCode = Keys.Up, -1, 1)))
                    _marker = position Mod 2
                    If position \ 2 <> _settings.Eye Then RaiseEvent EyeClicked(position \ 2)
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
