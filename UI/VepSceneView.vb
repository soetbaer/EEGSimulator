Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.Windows.Forms
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    ''' <summary>Anklickbarer Punkt im Untersuchungsraum.</summary>
    Public NotInheritable Class VepPoint
        Public Property Key As String = ""
        Public Property Name As String = ""
        ''' <summary>Verstärkereingang: »−« aktiv, »+« Referenz, sonst leer.</summary>
        Public Property Sign As String = ""
        Public Property Text As String = ""
    End Class

    ''' <summary>
    ''' Untersuchungsraum beim VEP: Person mit Elektroden vor dem Monitor, daneben ihre Augen von vorn und das,
    ''' was sie sieht. Raumlicht, Abstand, Augenklappe, Brille, Pupille, Blick und Karos folgen den Einstellungen.
    ''' </summary>
    Public Class VepSceneView
        Inherits Control

        Private Const FieldWidth As Single = 760
        Private Const FieldHeight As Single = 250
        Private Const RoomWidth As Single = 424
        Private Const EyeX As Single = 139
        Private Const EyeY As Single = 84
        Private Const FaceLeft As Single = 440
        Private Const FaceTop As Single = 56
        Private Const ViewLeft As Single = 582

        ' ---------- Umrisse, eigene Zeichnung ----------
        Private Const HeadPath As String = "M44 178 C46 162 45 150 38 140 C24 126 17 106 18 86 C20 49 48 27 80 27 C105 27 120 41 122 64 C123 71 121 75 123 80 C127 89 134 97 137 103 C138 108 132 110 127 110 C126 114 130 116 130 120 C130 123 126 124 125 125 C129 127 129 131 126 134 C123 137 127 142 126 148 C124 157 112 158 103 156 C95 155 91 159 91 167 C91 176 93 183 96 190 L42 190 Z"
        Private Const HairPath As String = "M38 141 C24 126 17 106 18 86 C20 49 48 27 80 27 C101 27 115 37 120 54 C108 50 98 52 93 60 C90 66 92 76 88 86 C84 82 74 82 70 90 C68 97 70 105 66 112 C62 124 50 128 46 138 C44 142 41 144 38 141 Z"
        Private Const EarPath As String = "M72 88 C78 82 87 85 87 94 C87 102 81 105 79 112 C77 117 71 115 71 109 Z"
        Private Const EarFold As String = "M76 92 C80 90 83 93 82 97 C81 101 77 103 76 107"
        Private Const ShirtPath As String = "M-4 252 C-2 220 6 198 26 188 C34 184 40 181 43 174 C56 184 78 186 92 180 C100 190 116 198 122 214 C126 226 128 240 128 252 Z"
        Private Const ChairPath As String = "M-16 252 L-16 176 C-16 164 4 162 7 174 L18 252 Z"
        Private Const SideEye As String = "M107 85 C111 79 117 78 121 80 C120 87 115 90 107 85 Z"
        Private Const SideBrow As String = "M106 74 C111 69 117 69 121 72"
        Private Const Mouth As String = "M117 126 C120 126 122 125 125 125"
        Private Const Nostril As String = "M127 109 C124 109 122 107 123 104"
        Private Const SideGlasses As String = "M125 76 C132 76 133 92 125 93 C121 92 121 77 125 76 Z"

        Private Const FringePath As String = "M0 0 L126 0 L126 12 C104 4 88 20 60 14 C38 10 16 18 0 24 Z"
        Private Const NosePath As String = "M56 56 C57 70 53 82 50 90 C52 99 58 97 63 100 C68 97 74 99 76 90 C73 82 69 70 70 56"
        Private Const PatchPath As String = "M69 40 C80 34 106 34 117 42 C120 62 112 76 93 77 C74 76 66 62 69 40 Z"

        Private Shared ReadOnly Hair As Color = ColorTranslator.FromHtml("#B99A80")
        Private Shared ReadOnly HairEdge As Color = ColorTranslator.FromHtml("#9A7C63")
        Private Shared ReadOnly Shirt As Color = ColorTranslator.FromHtml("#9DB8D2")
        Private Shared ReadOnly ShirtEdge As Color = ColorTranslator.FromHtml("#7C9ABA")
        Private Shared ReadOnly Steel As Color = ColorTranslator.FromHtml("#8593A3")
        Private Shared ReadOnly SteelEdge As Color = ColorTranslator.FromHtml("#66758A")
        Private Shared ReadOnly Wood As Color = ColorTranslator.FromHtml("#B9A58F")
        Private Shared ReadOnly Iris As Color = ColorTranslator.FromHtml("#7A9CB8")
        Private Shared ReadOnly Dark As Color = ColorTranslator.FromHtml("#2B3645")

        Private _settings As VepSettings
        Private _selected As String = "A"

        Public Event PointClicked(key As String)

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.UserPaint Or ControlStyles.ResizeRedraw, True)
            BackColor = Theme.Card
            TabStop = False
        End Sub

        Public Shared Function PointsFor(s As VepSettings) As VepPoint()
            Return {
                New VepPoint With {.Key = "A", .Name = "Oz", .Sign = "−", .Text = "Mitte des Hinterkopfs über der Sehrinde, 3 bis 5 cm über dem Inion (tastbarer Knochenvorsprung). Übergangswiderstand unter 5 kΩ."},
                New VepPoint With {.Key = "R", .Name = If(s.EarReference, "Ohren", "Fz"), .Sign = "+",
                                   .Text = If(s.EarReference, "Beide Ohrläppchen (A1 und A2), miteinander verbunden. Hilft bei einer W-Form.", "Stirn in der Mitte, nach dem 10-20-System. Die übliche Referenz beim VEP.")},
                New VepPoint With {.Key = "E", .Name = "Cz (Erde)", .Text = "Scheitelmitte. Die Erde hält Störungen aus der Umgebung klein."},
                New VepPoint With {.Key = "1", .Name = "Auge", .Text = "Immer ein Auge messen, das andere vollständig abdecken. Brille auf, Blick auf den Fixpunkt. Die Augen ständig beobachten."},
                New VepPoint With {.Key = "2", .Name = "Monitor", .Text = "100 cm vor dem Auge, Fixpunkt auf Augenhöhe. Helligkeit und Kontrast fest einstellen und regelmäßig prüfen."},
                New VepPoint With {.Key = "3", .Name = "Raum", .Text = "Leicht abgedunkelt, nicht völlig dunkel und immer gleich. Ruhig, ohne zweiten Bildschirm im Blickfeld."}}
        End Function

        Public Sub SetState(s As VepSettings, selectedKey As String)
            _settings = s
            _selected = selectedKey
            Invalidate()
        End Sub

        Private Function Scaling() As (Factor As Single, Dx As Single, Dy As Single)
            Dim f = Math.Min(Width / FieldWidth, Height / FieldHeight)
            Return (f, (Width - FieldWidth * f) / 2, (Height - FieldHeight * f) / 2)
        End Function

        ''' <summary>Vorderseite des Monitors im Bild; der Abstand ist gerafft dargestellt.</summary>
        Private Function MonitorX() As Single
            Return EyeX + 46 + (_settings.DistanceCm - 60) * 1.75F
        End Function

        ''' <summary>Höhe der Monitormitte; zu tief, wenn die Person nach unten schaut.</summary>
        Private Function MonitorY() As Single
            Return EyeY + If(_settings.Gaze = VepGaze.Low, 34, 0)
        End Function

        Private Function Position(key As String) As PointF
            Select Case key
                Case "A" : Return New PointF(37, 113)
                Case "R" : Return If(_settings.EarReference, New PointF(94, 110), New PointF(124, 38))
                Case "E" : Return New PointF(90, 27)
                Case "1" : Return New PointF(FaceLeft + 63, FaceTop + 2)
                Case "2" : Return New PointF(MonitorX() + 5, MonitorY() - 55)
                Case Else : Return New PointF(RoomWidth - 20, 22)
            End Select
        End Function

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            g.Clear(BackColor)
            If _settings Is Nothing Then Return
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim sc = Scaling()
            Dim state = g.Save()
            g.TranslateTransform(sc.Dx, sc.Dy)
            g.ScaleTransform(sc.Factor, sc.Factor)
            DrawRoom(g)
            DrawFace(g)
            DrawView(g)
            g.Restore(state)
            DrawCaptions(g, sc)
            For Each q In PointsFor(_settings)
                DrawPoint(g, sc, q)
            Next
        End Sub

        ' ---------- Raum von der Seite ----------

        Private Sub DrawRoom(g As Graphics)
            Dim room = _settings.Room
            Dim wall = ColorTranslator.FromHtml(If(room = VepRoom.Bright, "#FFF9E3", If(room = VepRoom.Dark, "#39465A", "#D6DEE8")))
            Dim before = g.Save()
            Using path = Theme.RoundRect(New RectangleF(0, 0, RoomWidth, FieldHeight), 6), b As New SolidBrush(wall)
                g.FillPath(b, path)
                g.SetClip(path, CombineMode.Intersect)
            End Using

            ' Deckenlampe
            If room = VepRoom.Bright Then
                Using b As New SolidBrush(Color.FromArgb(110, 255, 226, 130))
                    g.FillPolygon(b, {New PointF(262, 14), New PointF(318, 14), New PointF(400, 250), New PointF(170, 250)})
                End Using
            End If
            SchemaArt.FillShape(g, "M262 0 L318 0 L322 12 L258 12 Z", If(room = VepRoom.Bright, Color.FromArgb(255, 214, 79), Steel), SteelEdge, 1)

            Dim person = g.Save()
            g.TranslateTransform(EyeX - 121, 0)
            SchemaArt.FillShape(g, ChairPath, Steel, SteelEdge, 1.4F)
            SchemaArt.FillShape(g, HeadPath, SchemaArt.Skin, SchemaArt.SkinEdge, 1.6F)
            SchemaArt.FillShape(g, HairPath, Hair, HairEdge, 1.2F)
            SchemaArt.FillShape(g, EarPath, SchemaArt.Skin, SchemaArt.SkinEdge, 1.2F)
            SchemaArt.DrawLine(g, EarFold, SchemaArt.SkinLine, 1.1F)
            SchemaArt.FillShape(g, ShirtPath, Shirt, ShirtEdge, 1.4F)
            SchemaArt.DrawLine(g, Mouth, ColorTranslator.FromHtml("#B9685A"), 1.2F)
            SchemaArt.DrawLine(g, Nostril, SchemaArt.SkinLine, 1.1F)
            SchemaArt.DrawLine(g, SideBrow, HairEdge, 2.2F)
            ' Von der Seite ist das rechte Auge zu sehen: Es ist abgedeckt, wenn das linke gemessen wird.
            If _settings.Patched AndAlso _settings.Eye = 1 Then
                SchemaArt.DrawLine(g, "M104 78 L70 66", Dark, 1.8F)
                SchemaArt.FillShape(g, "M103 76 C109 72 118 73 123 78 C125 86 121 95 112 95 C104 93 101 84 103 76 Z", Dark, Color.Black, 1)
            Else
                SchemaArt.FillShape(g, SideEye, Color.White, SchemaArt.SkinEdge, 1)
                Using b As New SolidBrush(Theme.TextDark)
                    g.FillEllipse(b, 116.0F, If(_settings.Gaze = VepGaze.Low, 81.5F, If(_settings.Gaze = VepGaze.Away, 78.5F, 80.0F)), 3.8F, 6.0F)
                End Using
            End If
            If _settings.Glasses Then
                SchemaArt.DrawLine(g, SideGlasses, Dark, 1.8F)
                SchemaArt.DrawLine(g, "M122 79 L79 87", Dark, 1.8F)
            End If
            If Not _settings.Relaxed Then
                SchemaArt.DrawLine(g, "M34 150 L22 144 M32 160 L18 158 M33 170 L20 174", Theme.WarnAccent, 2.2F)
            End If
            g.Restore(person)

            DrawMonitor(g)
            DrawGaze(g)
            DrawDistance(g, If(room = VepRoom.Dark, Color.White, Theme.TextDark))
            If room = VepRoom.Dark Then
                Using b As New SolidBrush(Color.FromArgb(70, 20, 28, 44))
                    g.FillRectangle(b, 0, 0, RoomWidth, FieldHeight)
                End Using
            End If
            g.Restore(before)
        End Sub

        Private Sub DrawMonitor(g As Graphics)
            Dim x = MonitorX(), y = MonitorY()
            Dim table = Math.Max(y + 96, 196)
            Using steelBrush As New SolidBrush(Steel), edgeBrush As New SolidBrush(SteelEdge), woodBrush As New SolidBrush(Wood), darkBrush As New SolidBrush(Dark)
                g.FillRectangle(steelBrush, x + 10, table + 7, 12, FieldHeight)
                g.FillRectangle(edgeBrush, x - 14, FieldHeight - 5, 60, 5)
                g.FillRectangle(woodBrush, x - 28, table, 88, 7)
                g.FillRectangle(edgeBrush, x + 8, y + 40, 7, table - y - 42)
                g.FillRectangle(darkBrush, x - 8, table - 5, 40, 5)
                g.FillRectangle(darkBrush, x, y - 47, 9, 94)
                Dim glow = CInt(150 + 105 * _settings.Contrast / 100.0)
                Using b As New SolidBrush(Color.FromArgb(glow, glow, 255))
                    g.FillRectangle(b, x - 2.5F, y - 44, 3, 88)
                End Using
            End Using
        End Sub

        ''' <summary>Sichtlinie zum Fixpunkt und die Ränder des Reizfeldes.</summary>
        Private Sub DrawGaze(g As Graphics)
            Dim x = MonitorX() - 3, y = MonitorY()
            Using thin As New Pen(Color.FromArgb(120, Theme.Accent), 0.8F), look As New Pen(If(_settings.Gaze = VepGaze.Center, Theme.Accent, Theme.WarnAccent), 1.8F) With {.DashStyle = DashStyle.Dash}
                g.DrawLine(thin, EyeX, EyeY, x, y - 44)
                g.DrawLine(thin, EyeX, EyeY, x, y + 44)
                Select Case _settings.Gaze
                    Case VepGaze.Center : g.DrawLine(look, EyeX, EyeY, x, y)
                    Case VepGaze.Low : g.DrawLine(look, EyeX, EyeY, x, y + 42)
                    Case VepGaze.Away : g.DrawLine(look, EyeX, EyeY, x, y - 62)
                    Case Else
                        For Each dy In {-26, 6, 30}
                            g.DrawLine(look, EyeX, EyeY, x, y + dy)
                        Next
                End Select
            End Using
        End Sub

        ''' <summary>Maßlinie vom Auge zum Monitor.</summary>
        Private Sub DrawDistance(g As Graphics, ink As Color)
            Dim y = 174.0F, x1 = EyeX, x2 = MonitorX() - 2
            Using p As New Pen(ink, 1.4F), faint As New Pen(Color.FromArgb(120, ink), 0.8F) With {.DashStyle = DashStyle.Dot}
                g.DrawLine(faint, x1, EyeY + 12, x1, y + 6)
                g.DrawLine(p, x1, y, x2, y)
                g.DrawLine(p, x1, y - 5, x1, y + 5)
                g.DrawLine(p, x2, y - 5, x2, y + 5)
            End Using
        End Sub

        ' ---------- Augen von vorn ----------

        Private Sub DrawFace(g As Graphics)
            Dim before = g.Save()
            g.TranslateTransform(FaceLeft, FaceTop)
            Using path = Theme.RoundRect(New RectangleF(0, 0, 126, 110), 6), b As New SolidBrush(SchemaArt.Skin)
                g.FillPath(b, path)
                g.SetClip(path, CombineMode.Intersect)
            End Using
            SchemaArt.FillShape(g, FringePath, Hair, HairEdge, 1)
            For Each x As Integer In {33, 93}
                DrawEye(g, x)
            Next
            SchemaArt.DrawLine(g, NosePath, SchemaArt.SkinLine, 1.6F)
            If _settings.Patched Then
                ' Gemessen wird rechts (im Bild links): Die Klappe liegt auf dem linken Auge, sonst gespiegelt.
                Dim patchState = g.Save()
                If _settings.Eye = 1 Then g.MultiplyTransform(New Matrix(-1, 0, 0, 1, 126, 0))
                SchemaArt.DrawLine(g, "M69 42 L0 26 M117 42 L127 40", Color.Black, 2.4F)
                SchemaArt.FillShape(g, PatchPath, Dark, Color.Black, 1.4F)
                g.Restore(patchState)
            End If
            If _settings.Glasses Then
                Using p As New Pen(Theme.TextMuted, 2.4F), glass As New SolidBrush(Color.FromArgb(26, Theme.Accent))
                    For Each x As Integer In {33, 93}
                        Using path = Theme.RoundRect(New RectangleF(x - 26, 36, 52, 43), 14)
                            g.FillPath(glass, path)
                            g.DrawPath(p, path)
                        End Using
                    Next
                    g.DrawArc(p, 58, 48, 10, 10, 180, 180)
                    g.DrawLine(p, 7, 50, 0, 48)
                    g.DrawLine(p, 119, 50, 126, 48)
                End Using
            End If
            g.Restore(before)
        End Sub

        Private Sub DrawEye(g As Graphics, x As Integer)
            Dim lid = FormattableString.Invariant($"M{x - 19} 57 C{x - 10} 44 {x + 10} 44 {x + 19} 57")
            Dim white = FormattableString.Invariant($"{lid} C{x + 10} 67 {x - 10} 67 {x - 19} 57 Z")
            SchemaArt.FillShape(g, white, Color.White, SchemaArt.SkinEdge, 1.4F)
            Dim dx = 0.0F, dy = 0.0F
            Select Case _settings.Gaze
                Case VepGaze.Low : dy = 5
                Case VepGaze.Away
                    dx = 8
                    dy = -3
                Case VepGaze.Wandering : dx = -5
            End Select
            Dim pupil = If(_settings.Pupil = VepPupil.Narrow, 1.7F, If(_settings.Pupil = VepPupil.Wide, 6.6F, 3.8F))
            Dim before = g.Save()
            Using path = SchemaArt.ParsePath(white), irisBrush As New SolidBrush(Iris), ring As New Pen(ColorTranslator.FromHtml("#4E6F8B"), 1.2F), black As New SolidBrush(Theme.Trace)
                g.SetClip(path, CombineMode.Intersect)
                g.FillEllipse(irisBrush, x + dx - 8.6F, 56 + dy - 8.6F, 17.2F, 17.2F)
                g.DrawEllipse(ring, x + dx - 8.6F, 56 + dy - 8.6F, 17.2F, 17.2F)
                g.FillEllipse(black, x + dx - pupil, 56 + dy - pupil, 2 * pupil, 2 * pupil)
                g.FillEllipse(Brushes.White, x + dx - 3.6F, 56 + dy - 4.8F, 2.8F, 2.8F)
            End Using
            g.Restore(before)
            SchemaArt.DrawLine(g, lid, ColorTranslator.FromHtml("#6B4F3D"), 2)
            SchemaArt.DrawLine(g, FormattableString.Invariant($"M{x - 20} 38 C{x - 10} 29 {x + 10} 29 {x + 20} 38"), HairEdge, 4)
        End Sub

        ' ---------- Was die Person sieht ----------

        ''' <summary>Schachbrett so groß, wie es aus dem gewählten Abstand erscheint, mit Kontrast und Unschärfe.</summary>
        Private Sub DrawView(g As Graphics)
            Const viewWidth As Integer = 172, viewHeight As Integer = 138
            ' erst in ein Bild zeichnen: So lässt sich ein unscharfes Bild durch Verkleinern nachahmen
            Dim detail = 3 * Math.Max(1, CInt(Math.Ceiling(Scaling().Factor)))
            Using image As New Bitmap(viewWidth * detail, viewHeight * detail)
                Using canvas = Graphics.FromImage(image)
                    canvas.Clear(ColorTranslator.FromHtml(If(_settings.Room = VepRoom.Bright, "#D8D2BE", If(_settings.Room = VepRoom.Dark, "#1B2330", "#5B6775"))))
                    canvas.ScaleTransform(detail, detail)
                    ' Reizfeld 300 × 220 mm, bei 100 cm 126 Einheiten breit
                    Dim unit = 126 / 300.0F * 100 / _settings.DistanceCm
                    Dim cell = CSng(_settings.CheckMm * unit)
                    Dim columns = CInt(Math.Round(300 / _settings.CheckMm)), lines = CInt(Math.Round(220 / _settings.CheckMm))
                    Dim left = (viewWidth - columns * cell) / 2, top = (viewHeight - lines * cell) / 2
                    Dim contrast = _settings.Contrast / 100.0 * If(_settings.Room = VepRoom.Bright, 0.6, 1)
                    Dim light = CInt(128 + 127 * contrast), shade = CInt(128 - 118 * contrast)
                    Using white As New SolidBrush(Color.FromArgb(light, light, light)), black As New SolidBrush(Color.FromArgb(shade, shade, shade))
                        For i = 0 To columns - 1
                            For j = 0 To lines - 1
                                canvas.FillRectangle(If((i + j) Mod 2 = 0, white, black), left + i * cell, top + j * cell, cell + 0.05F, cell + 0.05F)
                            Next
                        Next
                    End Using
                    Using b As New SolidBrush(Theme.WarnAccent)
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic
                        canvas.SmoothingMode = SmoothingMode.AntiAlias
                        canvas.FillEllipse(b, viewWidth / 2.0F - 3.5F, viewHeight / 2.0F - 3.5F, 7, 7)
                    End Using
                End Using
                Dim target As New Rectangle(CInt(ViewLeft), CInt(FaceTop - 14), viewWidth, viewHeight)
                If _settings.Glasses Then
                    g.DrawImage(image, target)
                Else
                    DrawBlurred(g, image, target)
                End If
            End Using
        End Sub

        ''' <summary>Unscharfes Bild: Mittelwert aus mehreren leicht verschobenen Bildern.</summary>
        Private Shared Sub DrawBlurred(g As Graphics, image As Bitmap, target As Rectangle)
            Const copies As Integer = 16
            Dim before = g.Save()
            g.SetClip(target, CombineMode.Intersect)
            For i = 0 To copies - 1
                ' Verschiebungen gleichmäßig über eine Scheibe verteilt; das i-te Bild zählt 1/(i+1)
                Dim radius = 2.6 * Math.Sqrt(i / CDbl(copies)), angle = i * 2.4
                Using attributes As New ImageAttributes()
                    attributes.SetColorMatrix(New ColorMatrix With {.Matrix33 = 1.0F / (i + 1)})
                    Dim x = CSng(target.X + radius * Math.Cos(angle)), y = CSng(target.Y + radius * Math.Sin(angle))
                    g.DrawImage(image, {New PointF(x, y), New PointF(x + target.Width, y), New PointF(x, y + target.Height)},
                                New RectangleF(0, 0, image.Width, image.Height), GraphicsUnit.Pixel, attributes)
                End Using
            Next
            g.Restore(before)
        End Sub

        ' ---------- Beschriftung und Punkte ----------

        Private Sub DrawCaptions(g As Graphics, sc As (Factor As Single, Dx As Single, Dy As Single))
            Dim px = DeviceDpi / 96.0F
            Dim ink = If(_settings.Room = VepRoom.Dark, Color.White, Theme.TextDark)
            Dim centred = Sub(text As String, font As Font, x As Single, y As Single, color As Color)
                              Dim size = TextRenderer.MeasureText(g, text, font, Drawing.Size.Empty, TextFormatFlags.NoPadding)
                              TextRenderer.DrawText(g, text, font, New Point(CInt(sc.Dx + x * sc.Factor - size.Width / 2.0F), CInt(sc.Dy + y * sc.Factor)), color, TextFormatFlags.NoPadding)
                          End Sub
            centred($"{_settings.DistanceCm} cm", Theme.FontSmallBold, (EyeX + MonitorX()) / 2, 177, ink)
            Dim faceMiddle = FaceLeft + 63, viewMiddle = ViewLeft + 86
            centred("rechts", Theme.FontSmall, FaceLeft + 26, FaceTop + 113, Theme.TextDark)
            centred("links", Theme.FontSmall, FaceLeft + 98, FaceTop + 113, Theme.TextDark)
            If sc.Factor * FieldHeight < 150 * px Then Return
            centred("Augen der Person", Theme.FontSmallBold, faceMiddle, 8, Theme.TextDark)
            centred(If(_settings.Patched, $"gemessen: {If(_settings.Eye = 0, "rechtes", "linkes")} Auge", "beide Augen offen"), Theme.FontSmall, faceMiddle, FaceTop + 132,
                    If(_settings.Patched, Theme.TextMuted, Theme.WarnText))
            centred("Das sieht die Person", Theme.FontSmallBold, viewMiddle, 8, Theme.TextDark)
            centred($"1 Karo = {NerveReport.Num(_settings.CheckMinutes, 0)} Bogenminuten", Theme.FontSmall, viewMiddle, FaceTop + 132, Theme.TextMuted)
        End Sub

        Private Sub DrawPoint(g As Graphics, sc As (Factor As Single, Dx As Single, Dy As Single), q As VepPoint)
            Dim px = DeviceDpi / 96.0F
            Dim pos = Position(q.Key)
            Dim c As New PointF(sc.Dx + pos.X * sc.Factor, sc.Dy + pos.Y * sc.Factor)
            Dim r = If(q.Key = _selected, 13.0F, 11.0F) * px * Math.Max(0.82F, Math.Min(1.0F, sc.Factor))
            Dim circle As New RectangleF(c.X - r, c.Y - r, 2 * r, 2 * r)
            Using b As New SolidBrush(NerveSchemaView.PointColor(q.Key)), ring As New Pen(If(q.Key = _selected, Theme.TextDark, Color.White), 2 * px)
                g.FillEllipse(b, circle)
                g.DrawEllipse(ring, circle)
            End Using
            TextRenderer.DrawText(g, q.Key, Theme.FontSmallBold, Rectangle.Round(circle), Color.White,
                                  TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding Or TextFormatFlags.NoClipping)
            If q.Sign = "" Then Return
            ' Verstärkereingang: Oz − links, Referenz + rechts neben dem Punkt
            Dim half = 5 * px, x = If(q.Sign = "−", c.X - r - 9 * px, c.X + r + 9 * px)
            For Each halo In {True, False}
                Dim rim = If(halo, 2 * px, 0)
                Using pen As New Pen(If(halo, Color.White, NerveSchemaView.PointColor(q.Key)), 3 * px + 2 * rim)
                    g.DrawLine(pen, x - half - rim, c.Y, x + half + rim, c.Y)
                    If q.Sign = "+" Then g.DrawLine(pen, x, c.Y - half - rim, x, c.Y + half + rim)
                End Using
            Next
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
            If _settings Is Nothing Then Return Nothing
            Dim sc = Scaling()
            Dim best As String = Nothing
            Dim bestDistance = 18.0 * DeviceDpi / 96
            For Each q In PointsFor(_settings)
                Dim pos = Position(q.Key)
                Dim d = Math.Sqrt((sc.Dx + pos.X * sc.Factor - at.X) ^ 2 + (sc.Dy + pos.Y * sc.Factor - at.Y) ^ 2)
                If d < bestDistance Then
                    bestDistance = d
                    best = q.Key
                End If
            Next
            Return best
        End Function

    End Class

End Namespace
