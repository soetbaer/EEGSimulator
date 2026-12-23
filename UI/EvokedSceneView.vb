Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Namespace UI

    ''' <summary>
    ''' Grundlage der Bilder zu SEP, MEP und Einleitung: skaliertes Feld, Beschriftungen und anklickbare Punkte.
    ''' Ein Punkt steht neben seinem Ort und ist mit einer Linie verbunden, damit die Zeichnung sichtbar bleibt.
    ''' </summary>
    Public MustInherit Class EvokedSceneView
        Inherits Control

        Protected Const FieldWidth As Single = 760
        Protected Const FieldHeight As Single = 250

        Protected Property Points As ScenePoint() = Array.Empty(Of ScenePoint)()
        Private _selected As String = ""

        Public Event PointClicked(key As String)

        Protected Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.UserPaint Or ControlStyles.ResizeRedraw, True)
            BackColor = Theme.Card
            TabStop = False
        End Sub

        ''' <summary>Zeichnung im Feld 760 × 250.</summary>
        Protected MustOverride Sub DrawArt(g As Graphics)
        ''' <summary>Beschriftungen; Aufruf von <see cref="Write"/> mit Feldkoordinaten.</summary>
        Protected MustOverride Sub DrawTexts(g As Graphics)
        ''' <summary>Alle Stellen, an denen ein Punkt steht: Kreis und Ort, auf den er zeigt.</summary>
        Protected MustOverride Function Spots(key As String) As (Disc As PointF, Target As PointF)()

        Protected Sub ShowPoints(points As ScenePoint(), selected As String)
            Me.Points = points
            _selected = selected
            Invalidate()
        End Sub

        ''' <summary>Ist das Bild groß genug für Erklärungen neben der Zeichnung? Sonst genügen die Knöpfe darunter.</summary>
        Protected Function HasRoomForText() As Boolean
            Return Scaling().Factor >= 0.74F * DeviceDpi / 96
        End Function

        Private Function Scaling() As (Factor As Single, Dx As Single, Dy As Single)
            Dim f = Math.Min(Width / FieldWidth, Height / FieldHeight)
            Return (f, (Width - f * FieldWidth) / 2, (Height - f * FieldHeight) / 2)
        End Function

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            g.Clear(BackColor)
            If Points.Length = 0 Then Return
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim sc = Scaling()
            Dim state = g.Save()
            g.TranslateTransform(sc.Dx, sc.Dy)
            g.ScaleTransform(sc.Factor, sc.Factor)
            DrawArt(g)
            Using dark As New Pen(Theme.TextDark, 1), white As New Pen(Color.FromArgb(190, Color.White), 3)
                For Each p In Points
                    For Each spot In Spots(p.Key).Where(Function(x) x.Disc <> x.Target)
                        g.DrawLine(white, spot.Disc, spot.Target)
                        g.DrawLine(dark, spot.Disc, spot.Target)
                        Using b As New SolidBrush(p.Color)
                            g.FillEllipse(b, spot.Target.X - 3.6F, spot.Target.Y - 3.6F, 7.2F, 7.2F)
                            g.DrawEllipse(Pens.White, spot.Target.X - 3.6F, spot.Target.Y - 3.6F, 7.2F, 7.2F)
                        End Using
                    Next
                Next
            End Using
            g.Restore(state)
            DrawTexts(g)
            For Each p In Points
                For Each spot In Spots(p.Key)
                    DrawPoint(g, sc, p, spot.Disc)
                Next
            Next
        End Sub

        ''' <summary>Schreibt Text; <paramref name="centred"/> = um x zentriert, sonst ab x.</summary>
        Protected Sub Write(g As Graphics, text As String, font As Font, x As Single, y As Single, color As Color, Optional centred As Boolean = False)
            Dim sc = Scaling()
            Dim w = If(centred, TextRenderer.MeasureText(g, text, font, Size.Empty, TextFormatFlags.NoPadding).Width / 2.0F, 0)
            TextRenderer.DrawText(g, text, font, New Point(CInt(sc.Dx + x * sc.Factor - w), CInt(sc.Dy + y * sc.Factor)), color, TextFormatFlags.NoPadding)
        End Sub

        ''' <summary>Farbfeld einer Legende, mit der Zeile <see cref="Write"/> auf gleicher Höhe.</summary>
        Protected Sub DrawKey(g As Graphics, x As Single, y As Single, color As Color)
            Dim sc = Scaling(), px = DeviceDpi / 96.0F
            Using b As New SolidBrush(color)
                g.FillEllipse(b, sc.Dx + x * sc.Factor, sc.Dy + y * sc.Factor + 4 * px, 8 * px, 8 * px)
            End Using
        End Sub

        Private Sub DrawPoint(g As Graphics, sc As (Factor As Single, Dx As Single, Dy As Single), p As ScenePoint, disc As PointF)
            Dim px = DeviceDpi / 96.0F
            Dim c As New PointF(sc.Dx + disc.X * sc.Factor, sc.Dy + disc.Y * sc.Factor)
            Dim selected = p.Key = _selected
            Dim r = If(selected, 13.0F, 11.0F) * px * Math.Max(0.82F, Math.Min(1.0F, sc.Factor))
            ' in niedrigen Fenstern ragte das Zeichen am Punkt oben aus dem Bild
            If p.Sign <> "" Then c.Y = Math.Max(c.Y, r * 0.85F + 7.5F * px)
            Dim circle As New RectangleF(c.X - r, c.Y - r, 2 * r, 2 * r)
            Using b As New SolidBrush(p.Color), ring As New Pen(If(selected, Theme.TextDark, Color.White), 2 * px)
                g.FillEllipse(b, circle)
                g.DrawEllipse(ring, circle)
            End Using
            TextRenderer.DrawText(g, p.Caption, Theme.FontSmallBold.ForScreen(Me), Rectangle.Round(circle), Color.White,
                                  TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding Or TextFormatFlags.NoClipping)
            If p.Sign = "" Then Return
            ' Verstärkereingang als kleines Zeichen oben rechts am Punkt
            Dim badge As New PointF(c.X + r * 0.85F, c.Y - r * 0.85F), q = 6.5F * px, half = 3.4F * px
            Using white As New SolidBrush(Color.White), edge As New Pen(p.Color, 1.2F * px), sign As New Pen(p.Color, 1.9F * px)
                g.FillEllipse(white, badge.X - q, badge.Y - q, 2 * q, 2 * q)
                g.DrawEllipse(edge, badge.X - q, badge.Y - q, 2 * q, 2 * q)
                g.DrawLine(sign, badge.X - half, badge.Y, badge.X + half, badge.Y)
                If p.Sign = "+" Then g.DrawLine(sign, badge.X, badge.Y - half, badge.X, badge.Y + half)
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
            Dim sc = Scaling()
            Dim best As String = Nothing
            Dim bestDistance = 18.0 * DeviceDpi / 96
            For Each p In Points
                For Each spot In Spots(p.Key)
                    For Each q In {spot.Disc, spot.Target}
                        Dim d = Math.Sqrt((sc.Dx + q.X * sc.Factor - at.X) ^ 2 + (sc.Dy + q.Y * sc.Factor - at.Y) ^ 2)
                        If d < bestDistance Then
                            bestDistance = d
                            best = p.Key
                        End If
                    Next
                Next
            Next
            Return best
        End Function

    End Class

End Namespace
