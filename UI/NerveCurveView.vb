Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    ''' <summary>
    ''' Reizantworten untereinander, eine Zeile je Reizort, negativ nach oben. Der Latenzmarker jeder Zeile
    ''' lässt sich mit der Maus ziehen oder mit den Pfeiltasten verschieben.
    ''' </summary>
    Public Class NerveCurveView
        Inherits Control

        ''' <summary>Skalenteile je Zeile (Höhe).</summary>
        Private Const DivisionsPerRow As Single = 4.5F

        Private _settings As NerveSettings
        Private _result As NerveResult
        Private _dragSite As Integer = -1

        Public Event SiteClicked(site As Integer)
        Public Event MarkerMoved(site As Integer, ms As Double)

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
            Return New RectangleF(150 * s, 8 * s, Math.Max(50, Width - 150 * s - 62 * s), Math.Max(40, Height - 8 * s - 28 * s))
        End Function

        Private Function RowHeight() As Single
            Return Plot().Height / _result.Traces.Length
        End Function

        Private Function XOf(ms As Double) As Single
            Dim p = Plot()
            Return p.Left + CSng(ms / _result.WindowMs) * p.Width
        End Function

        Private Function Gain() As Double
            Return If(_settings.Study.Sensory, _settings.SensoryGain, _settings.MotorGain)
        End Function

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            g.Clear(BackColor)
            If _result Is Nothing Then Return
            Dim s = Sc(), p = Plot(), rowH = RowHeight()
            Dim stimuli = _settings.Study.Stimuli

            Using b As New SolidBrush(Theme.LabelColumn)
                g.FillRectangle(b, 0, 0, p.Left, Height)
            End Using
            If stimuli.Length > 1 Then
                Using b As New SolidBrush(Theme.Selected)
                    g.FillRectangle(b, 0, p.Top + rowH * _settings.ActiveSite, Width, rowH)
                End Using
            End If

            ' ---- Zeitraster: zehn Teile ----
            For i = 0 To 10
                Dim x = p.Left + p.Width * i / 10
                Using pen As New Pen(If(i Mod 5 = 0, Theme.GridMajor, Theme.Border))
                    g.DrawLine(pen, x, p.Top, x, p.Bottom)
                End Using
                If i Mod 2 = 0 Then
                    Dim text = $"{NerveReport.Num(_result.WindowMs * i / 10, 0)}{If(i = 10, " ms", "")}"
                    TextRenderer.DrawText(g, text, Theme.FontSmall.ForScreen(Me), New Rectangle(CInt(x - 30 * s), CInt(p.Bottom + 5 * s), CInt(60 * s), CInt(18 * s)),
                                          Theme.TextMuted, TextFormatFlags.HorizontalCenter)
                End If
            Next

            For i = 0 To _result.Traces.Length - 1
                DrawRow(g, i, New RectangleF(p.Left, p.Top + rowH * i, p.Width, rowH), stimuli(i))
            Next
            TextRenderer.DrawText(g, "neg. ▲", Theme.FontSmall.ForScreen(Me), New Point(CInt(p.Right + 8 * s), CInt(p.Top)), Theme.TextMuted)

            If Focused Then
                Using pen As New Pen(Theme.Accent, 2 * s)
                    g.DrawRectangle(pen, s, s, Width - 2 * s, Height - 2 * s)
                End Using
            End If
        End Sub

        ''' <summary>Verstärkung als Text: 0,1 mV heißt im Labor 100 µV.</summary>
        Public Shared Function GainText(gain As Double, unit As String) As String
            If unit = "mV" AndAlso gain < 1 Then Return $"{NerveReport.Num(gain * 1000, 0)} µV"
            Return $"{NerveReport.Num(gain, 0)} {unit}"
        End Function

        Private Sub DrawRow(g As Graphics, site As Integer, row As RectangleF, stim As NervePoint)
            Dim s = Sc()
            Dim t = _result.Traces(site)
            Dim division = row.Height / DivisionsPerRow
            Dim baseY = row.Top + row.Height * 0.68F
            Dim unit = _settings.Study.AmplitudeUnit

            ' ---- Beschriftung ----
            Dim labelY = CInt(row.Top + 6 * s)
            TextRenderer.DrawText(g, $"{stim.Key}  {stim.Name}", Theme.FontChannel.ForScreen(Me), New Rectangle(CInt(8 * s), labelY, CInt(row.Left - 12 * s), CInt(18 * s)),
                                  Theme.TextDark, TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPadding)
            Dim lines = {$"{NerveReport.Num(_settings.Currents(site), 0)} mA", If(t.Measurable, $"{NerveReport.Num(t.Amplitude, 1)} {unit}", "nicht messbar")}
            If row.Height >= 62 * s Then
                For i = 0 To lines.Length - 1
                    TextRenderer.DrawText(g, lines(i), Theme.FontSmall.ForScreen(Me), New Point(CInt(8 * s), CInt(labelY + (20 + 17 * i) * s)), Theme.TextMuted, TextFormatFlags.NoPadding)
                Next
            ElseIf row.Height >= 35 * s Then
                TextRenderer.DrawText(g, String.Join(" · ", lines), Theme.FontSmall.ForScreen(Me), New Rectangle(CInt(8 * s), CInt(labelY + 18 * s), CInt(row.Left - 12 * s), CInt(16 * s)),
                                      Theme.TextMuted, TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPadding)
            End If

            ' ---- Kurve ----
            Dim clip = g.Save()
            g.SetClip(New RectangleF(row.Left, row.Top + s, row.Width, row.Height - 2 * s))
            Using pen As New Pen(Theme.GridMajor)
                g.DrawLine(pen, row.Left, baseY, row.Right, baseY)
            End Using
            Dim perUnit = CSng(division / Gain())
            Dim points = t.Samples.Select(Function(v, i) New PointF(row.Left + row.Width * i / t.Samples.Length,
                                                                    Math.Max(row.Top - 20, Math.Min(row.Bottom + 20, baseY - CSng(v) * perUnit)))).ToArray()
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using pen As New Pen(Theme.Trace, 1.6F * s) With {.LineJoin = LineJoin.Round}
                g.DrawLines(pen, points)
            End Using
            g.Restore(clip)

            ' ---- Eichung rechts ----
            Dim barX = row.Right + 12 * s
            Using pen As New Pen(Theme.TextDark, 1.6F * s)
                g.DrawLine(pen, barX, baseY - division, barX, baseY)
                g.DrawLine(pen, barX - 3 * s, baseY, barX + 3 * s, baseY)
                g.DrawLine(pen, barX - 3 * s, baseY - division, barX + 3 * s, baseY - division)
            End Using
            TextRenderer.DrawText(g, GainText(Gain(), unit), Theme.FontSmall.ForScreen(Me), New Point(CInt(barX + 3 * s), CInt(baseY - division / 2 - 8 * s)), Theme.TextDark, TextFormatFlags.NoPadding)

            ' ---- Marker ----
            If Not t.Measurable Then Return
            Dim ms = _result.Latency(_settings, site)
            Dim x = XOf(ms)
            Using pen As New Pen(Theme.MarkerLine, If(site = _settings.ActiveSite, 2.0F, 1.4F) * s) With {.DashStyle = DashStyle.Dash}
                g.DrawLine(pen, x, row.Top + 6 * s, x, row.Bottom - 6 * s)
            End Using
            ' Griff zum Ziehen
            Using b As New SolidBrush(Theme.MarkerLine)
                g.FillPolygon(b, {New PointF(x - 6 * s, row.Bottom - 2 * s), New PointF(x + 6 * s, row.Bottom - 2 * s), New PointF(x, row.Bottom - 11 * s)})
            End Using
            Dim label = $"{NerveReport.Num(ms, 1)} ms"
            Dim w = TextRenderer.MeasureText(label, Theme.FontSmallBold.ForScreen(Me), Size.Empty, TextFormatFlags.NoPadding).Width
            TextRenderer.DrawText(g, label, Theme.FontSmallBold.ForScreen(Me), New Point(CInt(x - w - 5 * s), CInt(row.Top + 5 * s)), Theme.AccentDark, TextFormatFlags.NoPadding)
        End Sub

        ' ---------- Maus und Tastatur ----------

        Private Function SiteAt(y As Integer) As Integer
            Return Math.Max(0, Math.Min(_result.Traces.Length - 1, CInt(Math.Floor((y - Plot().Top) / RowHeight()))))
        End Function

        Private Function NearMarker(site As Integer, x As Integer) As Boolean
            Return _result.Traces(site).Measurable AndAlso Math.Abs(XOf(_result.Latency(_settings, site)) - x) <= 9 * Sc()
        End Function

        Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
            MyBase.OnMouseDown(e)
            Focus()
            If _result Is Nothing OrElse e.Button <> MouseButtons.Left Then Return
            Dim site = SiteAt(e.Y)
            If NearMarker(site, e.X) Then _dragSite = site
            RaiseEvent SiteClicked(site)
        End Sub

        Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
            MyBase.OnMouseMove(e)
            If _result Is Nothing Then Return
            If _dragSite < 0 Then
                Cursor = If(NearMarker(SiteAt(e.Y), e.X), Cursors.SizeWE, Cursors.Default)
                Return
            End If
            Dim p = Plot()
            MoveMarker(_dragSite, (e.X - p.Left) / p.Width * _result.WindowMs)
        End Sub

        Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
            MyBase.OnMouseUp(e)
            _dragSite = -1
        End Sub

        Private Sub MoveMarker(site As Integer, ms As Double)
            ' Raster 0,05 ms
            Dim snapped = Math.Round(Math.Max(0, Math.Min(_result.WindowMs, ms)) * 20) / 20
            RaiseEvent MarkerMoved(site, snapped)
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
            Dim site = _settings.ActiveSite
            Select Case e.KeyCode
                Case Keys.Left, Keys.Right
                    If Not _result.Traces(site).Measurable Then Return
                    MoveMarker(site, _result.Latency(_settings, site) + If(e.KeyCode = Keys.Left, -0.05, 0.05))
                Case Keys.Up : If site > 0 Then RaiseEvent SiteClicked(site - 1)
                Case Keys.Down : If site < _result.Traces.Length - 1 Then RaiseEvent SiteClicked(site + 1)
                Case Else : Return
            End Select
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
