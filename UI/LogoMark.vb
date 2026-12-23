Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports NeuroSim.Services

Namespace UI

    ''' <summary>
    ''' NeuroSim-Logo: ein "N", das aus einer EEG-Kurve gezeichnet ist (wie Assets/logo.svg).
    ''' Je nach Jahreszeit trägt es eine Weihnachtsmütze oder Hasenohren (siehe Season).
    ''' </summary>
    Public Class LogoMark
        Inherits Control

        ' Punkte der Kurve im 256er-Raster der SVG-Vorlage
        Private Shared ReadOnly Shape As PointF() = {
            New PointF(30, 128), New PointF(66, 128), New PointF(82, 186), New PointF(96, 70),
            New PointF(160, 186), New PointF(174, 70), New PointF(190, 128), New PointF(226, 128)}

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.UserPaint Or ControlStyles.ResizeRedraw, True)
            BackColor = Theme.HeaderBack
            TabStop = False
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            g.Clear(BackColor)
            DrawLogo(g, New RectangleF(0, 0, Width, Height), Season.Current)
        End Sub

        ''' <summary>Zeichnet das Logo quadratisch und zentriert in das angegebene Rechteck.</summary>
        Public Shared Sub DrawLogo(g As Graphics, bounds As RectangleF, season As LogoSeason)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim d = Math.Min(bounds.Width, bounds.Height)
            If d < 4 Then Return
            Dim ox = bounds.Left + (bounds.Width - d) / 2
            Dim oy = bounds.Top + (bounds.Height - d) / 2
            If season = LogoSeason.None Then
                DrawTile(g, ox, oy, d)
                Return
            End If

            ' Das Logo wird etwas kleiner und rückt nach unten, damit der Schmuck ins selbe Quadrat passt
            Dim small = d * If(season = LogoSeason.Easter, 0.7F, 0.78F)
            Dim k = d / 256.0F
            If season = LogoSeason.Easter Then DrawBunnyEars(g, ox, oy, k)
            DrawTile(g, ox + (d - small) / 2, oy + d - small, small)
            If season = LogoSeason.Christmas Then DrawSantaHat(g, ox, oy, k)
        End Sub

        Private Shared Sub DrawTile(g As Graphics, ox As Single, oy As Single, d As Single)
            Dim k = d / 256.0F
            Dim tile As New RectangleF(ox + 8 * k, oy + 8 * k, 240 * k, 240 * k)
            Using path = Theme.RoundRect(tile, 56 * k),
                  bg As New LinearGradientBrush(tile, ColorTranslator.FromHtml("#24405C"), ColorTranslator.FromHtml("#14202E"), 45.0F)
                g.FillPath(bg, path)
            End Using

            Dim pts = Shape.Select(Function(p) New PointF(ox + p.X * k, oy + p.Y * k)).ToArray()
            Using wave As New LinearGradientBrush(New RectangleF(ox + 20 * k, oy, 216 * k, d),
                                                  ColorTranslator.FromHtml("#2EE6D6"), ColorTranslator.FromHtml("#4AA8FF"), 0.0F),
                  pen As New Pen(wave, Math.Max(1.5F, 19 * k))
                pen.StartCap = LineCap.Round : pen.EndCap = LineCap.Round : pen.LineJoin = LineJoin.Round
                g.DrawLines(pen, pts)
            End Using
        End Sub

        ''' <summary>Zwei Hasenohren, die hinter der Kachel hervorschauen; das rechte ist leicht nach außen geneigt.</summary>
        Private Shared Sub DrawBunnyEars(g As Graphics, ox As Single, oy As Single, k As Single)
            DrawEar(g, ox + 92 * k, oy + 66 * k, k, -10)
            DrawEar(g, ox + 164 * k, oy + 66 * k, k, 16)
        End Sub

        Private Shared Sub DrawEar(g As Graphics, cx As Single, cy As Single, k As Single, angle As Single)
            Dim state = g.Save()
            g.TranslateTransform(cx, cy)
            g.RotateTransform(angle)
            Using fur As New SolidBrush(ColorTranslator.FromHtml("#F4EFEA")),
                  inner As New SolidBrush(ColorTranslator.FromHtml("#F29BB2")),
                  edge As New Pen(ColorTranslator.FromHtml("#A89B92"), Math.Max(0.75F, 5 * k))
                g.FillEllipse(fur, -25 * k, -62 * k, 50 * k, 140 * k)
                g.DrawEllipse(edge, -25 * k, -62 * k, 50 * k, 140 * k)
                g.FillEllipse(inner, -12 * k, -44 * k, 24 * k, 112 * k)
            End Using
            g.Restore(state)
        End Sub

        ''' <summary>Weihnachtsmütze auf der Oberkante der Kachel, die Spitze fällt nach rechts.</summary>
        Private Shared Sub DrawSantaHat(g As Graphics, ox As Single, oy As Single, k As Single)
            Dim state = g.Save()
            g.TranslateTransform(ox, oy)
            g.ScaleTransform(k, k)
            Using cap As New GraphicsPath(),
                  red As New SolidBrush(ColorTranslator.FromHtml("#D92B2B")),
                  fur As New SolidBrush(ColorTranslator.FromHtml("#FAFAFA")),
                  fold As New Pen(ColorTranslator.FromHtml("#A51D1D"), 5),
                  edge As New Pen(ColorTranslator.FromHtml("#A9B4C0"), 4)
                cap.AddBezier(56, 72, 66, 20, 112, 2, 152, 8)
                cap.AddBezier(152, 8, 196, 14, 222, 40, 226, 78)
                cap.AddLine(226, 78, 196, 78)
                cap.CloseFigure()
                g.FillPath(red, cap)
                g.DrawBezier(fold, 138, 34, 168, 32, 192, 44, 206, 66)
                Using band = Theme.RoundRect(New RectangleF(42, 60, 162, 34), 17)
                    g.FillPath(fur, band)
                    g.DrawPath(edge, band)
                End Using
                g.FillEllipse(fur, 206, 66, 42, 42)
                g.DrawEllipse(edge, 206, 66, 42, 42)
            End Using
            g.Restore(state)
        End Sub

        ''' <summary>Baut das Fenster-Icon mit Schmuck in allen üblichen Größen (ICO mit PNG-Bildern).</summary>
        Public Shared Function CreateIcon(season As LogoSeason) As Icon
            Dim sizes = {16, 20, 24, 32, 40, 48, 64, 128, 256}
            Dim images As New List(Of Byte())
            For Each px In sizes
                Using bmp As New Bitmap(px, px, Imaging.PixelFormat.Format32bppArgb), png As New IO.MemoryStream()
                    Using g = Graphics.FromImage(bmp)
                        DrawLogo(g, New RectangleF(0, 0, px, px), season)
                    End Using
                    bmp.Save(png, Imaging.ImageFormat.Png)
                    images.Add(png.ToArray())
                End Using
            Next

            Using ico As New IO.MemoryStream(), w As New IO.BinaryWriter(ico)
                w.Write(0S) : w.Write(1S) : w.Write(CShort(sizes.Length))
                Dim offset = 6 + 16 * sizes.Length
                For i = 0 To sizes.Length - 1
                    Dim edge = CByte(sizes(i) Mod 256)      ' 0 steht im ICO-Format für 256
                    w.Write(edge) : w.Write(edge) : w.Write(CByte(0)) : w.Write(CByte(0))
                    w.Write(1S) : w.Write(32S)
                    w.Write(images(i).Length) : w.Write(offset)
                    offset += images(i).Length
                Next
                For Each bytes In images
                    w.Write(bytes)
                Next
                ico.Position = 0
                Return New Icon(ico)
            End Using
        End Function

    End Class

End Namespace
