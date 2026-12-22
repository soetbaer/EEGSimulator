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

        Private Shared ReadOnly Skin As Color = ColorTranslator.FromHtml("#F6E3D6")
        Private Shared ReadOnly SkinEdge As Color = ColorTranslator.FromHtml("#C9A58D")
        Private Shared ReadOnly SkinLine As Color = ColorTranslator.FromHtml("#D3AE97")
        Private Shared ReadOnly Pale As Color = ColorTranslator.FromHtml("#FCF3EC")
        Private Shared ReadOnly NerveColor As Color = ColorTranslator.FromHtml("#E8A317")
        Private Shared ReadOnly MuscleColor As Color = ColorTranslator.FromHtml("#DE9A8C")
        Private Shared ReadOnly MuscleEdge As Color = ColorTranslator.FromHtml("#B9685A")

        Private _nerve As Nerve
        Private _study As NerveStudy
        Private _drawing As NerveDrawing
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
            If _study IsNot s.Study Then _drawing = NerveDrawing.Create(s.NerveId, s.Study.Sensory)
            _nerve = s.Nerve
            _study = s.Study
            _site = s.ActiveSite
            _swapped = s.Swapped
            _ground = s.GroundBetween
            _selected = selectedKey
            Invalidate()
        End Sub

        Private Function Scaling() As (Factor As Single, Dx As Single, Dy As Single)
            Dim f = Math.Min(Width / NerveDrawing.FieldWidth, Height / NerveDrawing.FieldHeight)
            ' rechtsbündig, damit links oben Platz für den Titel bleibt
            Return (f, Width - NerveDrawing.FieldWidth * f, (Height - NerveDrawing.FieldHeight * f) / 2)
        End Function

        ''' <summary>Ort eines Punktes im Schema. Die falsch gesetzte Erde liegt oberhalb des Reizortes.</summary>
        Private Function Position(p As NervePoint) As PointF
            If p.Key = "E" AndAlso Not _ground Then
                Dim stim = _study.Stimuli(0)
                Return New PointF(stim.X - 60, If(stim.Y > 125, stim.Y - 24, stim.Y + 24))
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
            DrawLimb(g)
            DrawStimulator(g)
            g.Restore(state)
            DrawCaptions(g)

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
                    If y + half > Height Then y = c.Y - r - 10 * px
                    ' weißer Rand, damit das Zeichen auch auf Muskel und Nerv zu lesen ist
                    For Each halo In {True, False}
                        Dim rim = If(halo, 2 * px, 0)
                        Using pen As New Pen(If(halo, Color.White, PointColor(q.Key)), 3 * px + 2 * rim)
                            g.DrawLine(pen, c.X - half - rim, y, c.X + half + rim, y)
                            If q.Sign = "+" Then g.DrawLine(pen, c.X, y - half - rim, c.X, y + half + rim)
                        End Using
                    Next
                End If
            Next
        End Sub

        ''' <summary>Arm oder Bein mit Knochenpunkten, Muskel und Nerv.</summary>
        Private Sub DrawLimb(g As Graphics)
            FillShape(g, _drawing.Outline, Skin, SkinEdge, 1.6F)
            Using b As New SolidBrush(Pale), p As New Pen(SkinEdge, 1)
                For Each bone In _drawing.Bones
                    g.FillEllipse(b, bone)
                    g.DrawEllipse(p, bone)
                Next
            End Using
            For Each line In _drawing.Details
                DrawLine(g, line, SkinLine, 1.3F)
            Next
            For Each nail In _drawing.Nails
                FillShape(g, nail, Pale, SkinEdge, 1)
            Next
            If _drawing.Muscle <> "" Then FillShape(g, _drawing.Muscle, MuscleColor, MuscleEdge, 1.2F)
            For i = 0 To _drawing.Course.Length - 1
                DrawLine(g, _drawing.Course(i), NerveColor, If(i = 0, 4.0F, 2.4F))
            Next
        End Sub

        Private Shared Sub FillShape(g As Graphics, data As String, fill As Color, edge As Color, width As Single)
            Using path = ParsePath(data), b As New SolidBrush(fill), p As New Pen(edge, width) With {.LineJoin = LineJoin.Round}
                g.FillPath(b, path)
                g.DrawPath(p, path)
            End Using
        End Sub

        Private Shared Sub DrawLine(g As Graphics, data As String, color As Color, width As Single)
            Using path = ParsePath(data), p As New Pen(color, width) With {.LineJoin = LineJoin.Round, .StartCap = LineCap.Round, .EndCap = LineCap.Round}
                g.DrawPath(p, path)
            End Using
        End Sub

        ''' <summary>Titel oben links und Legende unten links, dort lässt die Zeichnung Platz.</summary>
        Private Sub DrawCaptions(g As Graphics)
            Dim px = DeviceDpi / 96.0F
            TextRenderer.DrawText(g, _study.Title, Theme.FontHeading, New Point(0, CInt(2 * px)), Theme.TextDark, TextFormatFlags.NoPadding)
            If Height >= 140 * px Then
                ' in niedrigen Fenstern reicht die Zeichnung bis an den Titel heran, dann entfällt die Ansicht
                Dim titleWidth = TextRenderer.MeasureText(g, _study.Title, Theme.FontHeading, Size.Empty, TextFormatFlags.NoPadding).Width
                TextRenderer.DrawText(g, _nerve.View, Theme.FontSmall, New Point(CInt(titleWidth + 10 * px), CInt(6 * px)), Theme.TextMuted, TextFormatFlags.NoPadding)
            End If

            Dim y = Height - 9 * px
            Dim x = 2 * px
            Using p As New Pen(NerveColor, 4 * px)
                g.DrawLine(p, x, y, x + 18 * px, y)
            End Using
            x = Legend(g, "Nerv", x + 24 * px, y, px)
            If _drawing.Muscle = "" Then Return
            Dim box As New RectangleF(x + 12 * px, y - 5 * px, 16 * px, 10 * px)
            Using b As New SolidBrush(MuscleColor), p As New Pen(MuscleEdge, px)
                g.FillRectangle(b, box)
                g.DrawRectangle(p, box.X, box.Y, box.Width, box.Height)
            End Using
            Legend(g, _drawing.MuscleName, box.Right + 6 * px, y, px)
        End Sub

        Private Shared Function Legend(g As Graphics, text As String, x As Single, y As Single, px As Single) As Single
            Dim size = TextRenderer.MeasureText(g, text, Theme.FontSmall, Drawing.Size.Empty, TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, text, Theme.FontSmall, New Point(CInt(x), CInt(y - size.Height / 2.0F)), Theme.TextDark, TextFormatFlags.NoPadding)
            Return x + size.Width
        End Function

        ''' <summary>Reizblock am gewählten Reizort: Kathode (−) und Anode (+). Richtig zeigt die Kathode zur Ableitung.</summary>
        Private Sub DrawStimulator(g As Graphics)
            Dim p = _study.Stimuli(Math.Min(_site, _study.Stimuli.Length - 1))
            ' Die Kathode sitzt genau am Reizort. Verdreht liegt sie um den Polabstand weiter proximal (links).
            ' Am unteren Rand des Beins liegt der Block darunter, sonst verdeckt er den Knöchel.
            Dim below = p.Y > 125
            ' Bei der F-Welle ist der Block gedreht: Der zweite Pol liegt distal (rechts).
            ' Sie liegen in der Zeichnung enger, damit die Erde frei bleibt.
            Dim other = If(_study.F Is Nothing, -44, 25)
            Dim block As New RectangleF(Math.Min(0, other) + p.X - 12, If(below, p.Y + 19, p.Y - 38), Math.Abs(other) + 24, 19)
            Dim edge = If(below, block.Top, block.Bottom)
            Dim side = If(below, 1, -1)
            Using path = Theme.RoundRect(block, 5), b As New SolidBrush(Theme.HeaderBack), pen As New Pen(Theme.HeaderBack, 2)
                g.FillPath(b, path)
                g.DrawLine(pen, p.X + other, edge, p.X + other, p.Y + side * 4)
                g.DrawLine(pen, p.X, edge, p.X, p.Y + side * 10)
            End Using
            Using f As New Font("Segoe UI Semibold", 13.0F, GraphicsUnit.Pixel), white As New SolidBrush(Color.White), sf As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                g.DrawString(If(_swapped, "−", "+"), f, white, New RectangleF(p.X + other - 12, block.Y, 24, 19), sf)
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
