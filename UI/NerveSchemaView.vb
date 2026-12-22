Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.Windows.Forms
Imports NeuroSim.Simulation

Namespace UI

    ''' <summary>
    ''' Schema von Arm oder Bein mit Nerv, Reizorten (Ziffern), Ableitelektrode (A, −), Referenz (R, +) und Erde (E).
    ''' Am gewählten Reizort ist der Reizblock mit Kathode und Anode zu sehen.
    ''' </summary>
    Public Class NerveSchemaView
        Inherits Control

        Private Const FieldWidth As Single = 760
        Private Const FieldHeight As Single = 124

        ' eigene, vereinfachte Umrisse; Hand bzw. Fuß liegt rechts
        Private Const ArmOutline As String = "M20 34 C150 24 260 32 340 40 C440 44 520 46 590 40 C640 28 700 32 735 46 C745 52 742 62 730 63 L668 66 C700 78 700 92 682 92 C650 92 620 90 588 82 C500 92 420 98 330 96 C220 104 120 106 20 100 Z"
        Private Const LegOutline As String = "M20 22 C150 18 260 30 330 38 C400 32 450 36 596 52 L640 44 C690 40 736 50 738 66 C738 80 690 88 640 90 C620 102 598 98 588 88 C500 104 420 108 330 96 C230 106 120 112 20 112 Z"

        Private Shared ReadOnly Skin As Color = ColorTranslator.FromHtml("#F6E3D6")
        Private Shared ReadOnly SkinEdge As Color = ColorTranslator.FromHtml("#C9A58D")
        Private Shared ReadOnly NerveColor As Color = ColorTranslator.FromHtml("#E8A317")

        Private _nerve As Nerve
        Private _study As NerveStudy
        Private _site As Integer
        Private _selected As String = "1"
        Private _swapped As Boolean
        Private _ground As Boolean = True

        Public Event PointClicked(key As String)

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.UserPaint Or ControlStyles.ResizeRedraw, True)
            BackColor = Theme.Card
            TabStop = False
        End Sub

        Public Shared Function PointColor(key As String) As Color
            Select Case key
                Case "A" : Return Theme.WarnText
                Case "R" : Return Theme.TextMuted
                Case "E" : Return Theme.GoodText
                Case Else : Return Theme.Accent
            End Select
        End Function

        Public Sub SetState(s As NerveSettings, selectedKey As String)
            _nerve = s.Nerve
            _study = s.Study
            _site = s.ActiveSite
            _swapped = s.Swapped
            _ground = s.GroundBetween
            _selected = selectedKey
            Invalidate()
        End Sub

        Private Function Scaling() As (Factor As Single, Dx As Single, Dy As Single)
            Dim f = Math.Min(Width / FieldWidth, Height / FieldHeight)
            Return (f, (Width - FieldWidth * f) / 2, (Height - FieldHeight * f) / 2)
        End Function

        ''' <summary>Ort eines Punktes im Schema. Die falsch gesetzte Erde liegt oberhalb des Reizortes.</summary>
        Private Function Position(p As NervePoint) As PointF
            If p.Key = "E" AndAlso Not _ground Then
                Dim stim = _study.Stimuli(0)
                Return New PointF(stim.X - 75, stim.Y + 6)
            End If
            Return New PointF(p.X, p.Y)
        End Function

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            g.Clear(BackColor)
            If _study Is Nothing Then Return
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim sc = Scaling()
            Dim state = g.Save()
            g.TranslateTransform(sc.Dx, sc.Dy)
            g.ScaleTransform(sc.Factor, sc.Factor)
            Using outline = ParsePath(If(_nerve.IsArm, ArmOutline, LegOutline)), b As New SolidBrush(Skin), p As New Pen(SkinEdge, 1.5F)
                g.FillPath(b, outline)
                g.DrawPath(p, outline)
            End Using
            Dim way = _study.Points.Where(Function(q) q.IsStimulus OrElse q.Key = "A").OrderBy(Function(q) q.X).Select(Function(q) New PointF(q.X, q.Y)).ToList()
            ' motorisch kommt der Nerv von weiter oben, das zeigt ein Stück Nerv links vom obersten Reizort
            way.Insert(0, New PointF(Math.Max(22, way(0).X - 60), way(0).Y))
            Using p As New Pen(NerveColor, 4) With {.LineJoin = LineJoin.Round, .StartCap = LineCap.Round, .EndCap = LineCap.Round}
                g.DrawCurve(p, way.ToArray(), 0.3F)
            End Using
            DrawStimulator(g)
            g.Restore(state)

            Dim radius = 11 * DeviceDpi / 96.0F
            For Each q In _study.Points
                Dim pos = Position(q)
                Dim c As New PointF(sc.Dx + pos.X * sc.Factor, sc.Dy + pos.Y * sc.Factor)
                Dim r = If(q.Key = _selected, radius * 1.2F, radius)
                Dim circle As New RectangleF(c.X - r, c.Y - r, 2 * r, 2 * r)
                Using b As New SolidBrush(PointColor(q.Key)), ring As New Pen(If(q.Key = _selected, Theme.TextDark, Color.White), 2 * DeviceDpi / 96.0F)
                    g.FillEllipse(b, circle)
                    g.DrawEllipse(ring, circle)
                End Using
                TextRenderer.DrawText(g, q.Key, Theme.FontSmallBold, Rectangle.Round(circle), Color.White,
                                      TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding Or TextFormatFlags.NoClipping)
                If q.Sign <> "" Then
                    ' Verstärkereingang unter dem Punkt: Ableitung −, Referenz +
                    Dim px = DeviceDpi / 96.0F
                    Dim half = 6 * px, y = c.Y + r + 10 * px
                    Using pen As New Pen(PointColor(q.Key), 3 * px)
                        g.DrawLine(pen, c.X - half, y, c.X + half, y)
                        If q.Sign = "+" Then g.DrawLine(pen, c.X, y - half, c.X, y + half)
                    End Using
                End If
            Next
        End Sub

        ''' <summary>Reizblock am gewählten Reizort: Kathode (−) und Anode (+). Richtig zeigt die Kathode zur Ableitung.</summary>
        Private Sub DrawStimulator(g As Graphics)
            Dim p = _study.Stimuli(Math.Min(_site, _study.Stimuli.Length - 1))
            ' Die Kathode sitzt genau über dem Reizort. Verdreht liegt sie um den Polabstand weiter proximal (links).
            Dim block As New RectangleF(p.X - 56, p.Y - 36, 68, 19)
            Using path = Theme.RoundRect(block, 5), b As New SolidBrush(Theme.HeaderBack), pen As New Pen(Theme.HeaderBack, 2)
                g.FillPath(b, path)
                g.DrawLine(pen, p.X - 44, block.Bottom, p.X - 44, p.Y - 4)
                g.DrawLine(pen, p.X, block.Bottom, p.X, p.Y - 10)
            End Using
            Using f As New Font("Segoe UI Semibold", 13.0F, GraphicsUnit.Pixel), white As New SolidBrush(Color.White), sf As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                g.DrawString(If(_swapped, "−", "+"), f, white, New RectangleF(p.X - 56, block.Y, 24, 19), sf)
                g.DrawString(If(_swapped, "+", "−"), f, white, New RectangleF(p.X - 12, block.Y, 24, 19), sf)
            End Using
        End Sub

        Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
            MyBase.OnMouseDown(e)
            Dim key = HitTest(e.Location)
            If key IsNot Nothing Then RaiseEvent PointClicked(key)
        End Sub

        Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
            MyBase.OnMouseMove(e)
            Cursor = If(HitTest(e.Location) Is Nothing, Cursors.Default, Cursors.Hand)
        End Sub

        Private Function HitTest(at As Point) As String
            If _study Is Nothing Then Return Nothing
            Dim sc = Scaling()
            Dim best As String = Nothing
            Dim bestDistance = 18.0 * DeviceDpi / 96
            For Each q In _study.Points
                Dim pos = Position(q)
                Dim d = Math.Sqrt((sc.Dx + pos.X * sc.Factor - at.X) ^ 2 + (sc.Dy + pos.Y * sc.Factor - at.Y) ^ 2)
                If d < bestDistance Then
                    bestDistance = d
                    best = q.Key
                End If
            Next
            Return best
        End Function

        ''' <summary>Liest einen Umriss aus den Befehlen M, L, C und Z.</summary>
        Private Shared Function ParsePath(data As String) As GraphicsPath
            Dim path As New GraphicsPath()
            Dim here As PointF
            For Each part In data.Replace("M", "|M").Replace("L", "|L").Replace("C", "|C").Replace("Z", "|Z").Split("|"c, StringSplitOptions.RemoveEmptyEntries)
                Dim v = part.Substring(1).Split(" "c, StringSplitOptions.RemoveEmptyEntries).Select(Function(t) Single.Parse(t, CultureInfo.InvariantCulture)).ToArray()
                Select Case part(0)
                    Case "M"c
                        here = New PointF(v(0), v(1))
                    Case "L"c
                        path.AddLine(here, New PointF(v(0), v(1)))
                        here = New PointF(v(0), v(1))
                    Case "C"c
                        path.AddBezier(here, New PointF(v(0), v(1)), New PointF(v(2), v(3)), New PointF(v(4), v(5)))
                        here = New PointF(v(4), v(5))
                    Case Else
                        path.CloseFigure()
                End Select
            Next
            Return path
        End Function

    End Class

End Namespace
