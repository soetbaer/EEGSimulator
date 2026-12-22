Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D

Namespace UI

    ''' <summary>
    ''' Eigene Zeichnungen für SEP, MEP und die Einleitung: Kopf von der Seite mit Gehirn und Rückenmark, ausgestreckter Arm,
    ''' liegende Person von hinten und Kopf von oben. Vereinfacht und nicht maßstäblich.
    ''' </summary>
    Public Module EvokedArt

        Private ReadOnly Hair As Color = ColorTranslator.FromHtml("#7A5A43")
        Private ReadOnly HairEdge As Color = ColorTranslator.FromHtml("#5C4231")
        Private ReadOnly Cloth As Color = ColorTranslator.FromHtml("#7FA3C7")
        Private ReadOnly ClothEdge As Color = ColorTranslator.FromHtml("#5B7FA3")
        Private ReadOnly Sheet As Color = ColorTranslator.FromHtml("#E3EAF2")
        Private ReadOnly SheetEdge As Color = ColorTranslator.FromHtml("#B4C0CE")
        Private ReadOnly Brain As Color = Color.FromArgb(205, 243, 185, 180)
        Private ReadOnly BrainEdge As Color = ColorTranslator.FromHtml("#B97A74")
        Private ReadOnly Marrow As Color = Color.FromArgb(225, 251, 233, 168)
        Private ReadOnly MarrowEdge As Color = ColorTranslator.FromHtml("#C2A24A")
        Public ReadOnly CoilColor As Color = ColorTranslator.FromHtml("#3F5670")
        Public ReadOnly Copper As Color = ColorTranslator.FromHtml("#F0B35F")
        Public ReadOnly PathColor As Color = ColorTranslator.FromHtml("#1A6FC0")
        Public ReadOnly PanelBack As Color = ColorTranslator.FromHtml("#F4F7FA")

        ' ---------- Kopf und Oberkörper von der Seite, Blick nach rechts ----------

        Private Const HeadPath As String = "M44 178 C46 162 45 150 38 140 C24 126 17 106 18 86 C20 49 48 27 80 27 C105 27 120 41 122 64 C123 71 121 75 123 80 C127 89 134 97 137 103 C138 108 132 110 127 110 C126 114 130 116 130 120 C130 123 126 124 125 125 C129 127 129 131 126 134 C123 137 127 142 126 148 C124 157 112 158 103 156 C95 155 91 159 91 167 C91 176 94 186 101 194 L120 214 L30 214 L30 190 C36 188 42 186 44 178 Z"
        Private Const HairPath As String = "M38 141 C24 126 17 106 18 86 C20 49 48 27 80 27 C101 27 115 37 120 54 C108 50 98 52 93 60 C90 66 92 76 88 86 C84 82 74 82 70 90 C68 97 70 105 66 112 C62 124 50 128 46 138 C44 142 41 144 38 141 Z"
        Private Const EarPath As String = "M72 88 C78 82 87 85 87 94 C87 102 81 105 79 112 C77 117 71 115 71 109 Z"
        Private Const TorsoPath As String = "M-6 256 C-6 228 0 206 16 197 C26 191 38 190 44 182 C54 194 76 200 96 190 C104 199 118 204 124 218 C128 230 130 242 130 256 Z"
        Private Const ShirtPath As String = "M-6 256 C-6 230 -1 210 12 200 C18 197 24 194 28 193 C34 208 50 219 70 218 C84 217 94 207 100 196 C108 202 119 206 124 218 C128 230 130 242 130 256 Z"
        Private Const BrainPath As String = "M30 88 C22 62 42 37 76 36 C100 36 115 49 116 65 C115 76 104 80 92 81 C84 83 78 90 66 93 C52 97 36 98 30 88 Z"
        Private Const CerebellumPath As String = "M36 98 C44 94 56 95 60 100 C60 109 50 114 42 111 C37 108 34 103 36 98 Z"
        Private Const StemPath As String = "M66 88 C74 86 80 88 80 92 C76 98 74 104 71 112 C68 126 64 142 62 160 C60 178 54 200 40 226 L33 223 C46 198 52 176 54 158 C56 140 58 122 61 110 C62 102 62 94 66 88 Z"

        ''' <summary>Kopf, Hals und Oberkörper mit Gehirn, Kleinhirn, Hirnstamm und Rückenmark.</summary>
        Public Sub DrawHeadSide(g As Graphics)
            SchemaArt.FillShape(g, HeadPath, SchemaArt.Skin, SchemaArt.SkinEdge, 1.6F)
            SchemaArt.FillShape(g, TorsoPath, SchemaArt.Skin, SchemaArt.SkinEdge, 1.4F)
            SchemaArt.FillShape(g, HairPath, Hair, HairEdge, 1.2F)
            SchemaArt.FillShape(g, BrainPath, Brain, BrainEdge, 1.2F)
            SchemaArt.DrawLine(g, "M52 42 C56 52 50 58 56 66 M98 43 C94 52 100 58 94 68 M36 66 C44 68 48 74 58 76", ColorTranslator.FromHtml("#CF928C"), 1)
            ' Zentralfurche: davor Bewegung, dahinter Gefühl
            SchemaArt.DrawLine(g, "M80 37 C76 46 80 52 74 60 C72 66 76 70 74 74", ColorTranslator.FromHtml("#8E4F49"), 1.3F)
            SchemaArt.FillShape(g, CerebellumPath, Color.FromArgb(205, 233, 192, 143), ColorTranslator.FromHtml("#B98A55"), 1)
            SchemaArt.FillShape(g, StemPath, Marrow, MarrowEdge, 1)
            SchemaArt.FillShape(g, EarPath, Color.FromArgb(150, SchemaArt.Skin), SchemaArt.SkinEdge, 1.2F)
            SchemaArt.FillShape(g, ShirtPath, Cloth, ClothEdge, 1.4F)
            SchemaArt.FillShape(g, "M107 85 C111 79 117 78 121 80 C120 87 115 90 107 85 Z", Color.White, SchemaArt.SkinEdge, 1)
            Using b As New SolidBrush(Theme.TextDark)
                g.FillEllipse(b, 115.7F, 80.0F, 3.8F, 6.0F)
            End Using
            SchemaArt.DrawLine(g, "M106 74 C111 69 117 69 121 72", HairEdge, 2.2F)
            SchemaArt.DrawLine(g, "M117 126 C120 126 122 125 125 125", ColorTranslator.FromHtml("#B9685A"), 1.2F)
        End Sub

        ''' <summary>Rechter Arm auf einem Kissen, Handfläche oben (<paramref name="palmUp"/>) oder Handrücken oben.</summary>
        Public Sub DrawForwardArm(g As Graphics, palmUp As Boolean)
            SchemaArt.FillShape(g, "M186 256 C186 246 200 240 216 242 L470 228 C486 226 492 234 490 244 L488 256 Z", Sheet, SheetEdge, 1.2F)
            SchemaArt.FillShape(g, "M30 236 C28 214 46 202 66 204 C84 206 92 214 104 218 C140 226 178 222 214 215 C252 208 300 205 352 206 C364 206 374 205 386 206 C398 204 410 205 422 206 C440 207 454 204 468 201 C476 200 478 207 471 210 C462 214 452 216 444 218 C432 224 414 229 398 229 C382 230 368 226 352 228 C306 236 262 246 222 248 C176 250 128 248 92 246 C70 248 34 250 30 236 Z", SchemaArt.Skin, SchemaArt.SkinEdge, 1.6F)
            SchemaArt.DrawLine(g, "M46 206 C38 214 36 226 40 236", SchemaArt.SkinLine, 1)
            SchemaArt.DrawLine(g, "M353 207 C357 213 357 222 353 228", SchemaArt.SkinLine, 1)
            If palmUp Then
                SchemaArt.FillShape(g, "M382 216 C392 208 404 205 416 204 C428 201 438 195 446 191 C454 188 458 195 451 199 C442 205 430 213 418 217 C406 223 394 225 385 224", SchemaArt.Skin, SchemaArt.SkinEdge, 1.3F)
                SchemaArt.DrawLine(g, "M430 213 C444 212 456 209 467 206", SchemaArt.SkinLine, 1)
            Else
                SchemaArt.FillShape(g, "M382 220 C392 226 402 231 414 232 C426 234 438 236 446 233 C452 230 449 225 442 225 C432 225 424 221 414 218", SchemaArt.Skin, SchemaArt.SkinEdge, 1.3F)
                SchemaArt.DrawLine(g, "M428 214 C444 213 456 209 467 206", SchemaArt.SkinLine, 1)
            End If
        End Sub

        ' ---------- Liegende Person von hinten, Kopf links ----------

        ''' <summary>Achse des Körpers; alle Seitenteile werden daran gespiegelt.</summary>
        Public Const BodyAxis As Single = 96

        Private Const HalfBody As String = "M66 84 C74 84 82 81 88 74 C92 64 96 56 106 54 C116 56 124 61 134 65 C156 68 176 71 198 71 C216 71 232 66 252 64 C270 62 284 64 298 66 C334 68 364 74 392 77 C412 74 440 74 462 81 C474 84 484 84 490 83 C500 80 510 82 512 86 C513 92 508 95 498 95 C480 96 470 95 460 95 C430 96 404 95 390 94 C350 95 310 95 284 96"
        Private Const HalfArm As String = "M98 58 C104 46 122 46 134 49 C164 53 188 51 214 49 C240 47 262 49 282 51 C294 49 308 50 318 54 C324 58 320 63 312 63 C298 65 286 63 276 62 C250 63 226 63 206 64 C176 66 152 68 134 68 C120 66 112 70 104 69 C98 68 95 63 98 58 Z"

        Public Sub DrawProne(g As Graphics)
            SchemaArt.FillShape(g, "M10 30 L508 30 C516 30 520 34 520 42 L520 150 C520 158 516 162 508 162 L10 162 C2 162 -2 158 -2 150 L-2 42 C-2 34 2 30 10 30 Z", Sheet, SheetEdge, 1.2F)
            SchemaArt.FillShape(g, "M4 52 C22 46 58 46 74 52 C78 78 78 114 74 140 C58 146 22 146 4 140 C0 114 0 78 4 52 Z", Color.White, SheetEdge, 1)
            For half = 0 To 1
                Dim before = g.Save()
                If half = 1 Then g.MultiplyTransform(New Matrix(1, 0, 0, -1, 0, 2 * BodyAxis))
                Using path = SchemaArt.ParsePath(HalfBody & " L66 96 Z"), b As New SolidBrush(SchemaArt.Skin)
                    g.FillPath(b, path)
                End Using
                SchemaArt.DrawLine(g, HalfBody, SchemaArt.SkinEdge, 1.6F)
                SchemaArt.FillShape(g, HalfArm, SchemaArt.Skin, SchemaArt.SkinEdge, 1.4F)
                SchemaArt.DrawLine(g, "M114 79 C126 75 140 78 148 86 C138 88 122 88 114 79", SchemaArt.SkinLine, 1.1F)
                SchemaArt.DrawLine(g, "M388 78 C392 83 392 89 388 93 M484 85 C488 88 488 91 484 94", SchemaArt.SkinLine, 1.1F)
                SchemaArt.FillShape(g, "M36 71 C36 64 48 63 49 70 Z", SchemaArt.Skin, SchemaArt.SkinEdge, 1)
                g.Restore(before)
            Next
            SchemaArt.FillShape(g, "M224 68 C234 66 242 65 252 64 C270 62 284 64 300 66 C303 76 303 86 302 95 L286 96 L302 97 C303 106 303 116 300 126 C284 128 270 130 252 128 C242 127 234 126 224 124 C221 112 221 80 224 68 Z", Cloth, ClothEdge, 1.3F)
            SchemaArt.DrawLine(g, "M300 96 L246 96", ClothEdge, 1.2F)
            SchemaArt.FillShape(g, "M12 96 C12 78 24 70 42 70 C56 70 64 76 68 85 L68 107 C64 116 56 122 42 122 C24 122 12 114 12 96 Z", SchemaArt.Skin, SchemaArt.SkinEdge, 1.4F)
            SchemaArt.FillShape(g, "M12 96 C12 78 24 70 42 70 C54 70 60 74 63 81 C60 88 60 104 63 111 C60 118 54 122 42 122 C24 122 12 114 12 96 Z", Hair, HairEdge, 1.2F)
            ' Rückenmark bis LWK1, darunter die Cauda equina
            SchemaArt.FillShape(g, "M58 93.6 L176 94 L188 96 L176 98 L58 98.4 Z", Marrow, MarrowEdge, 0.9F)
            SchemaArt.DrawLine(g, "M186 95.4 L222 93 M186 96 L224 96 M186 96.6 L222 99", MarrowEdge, 0.9F)
        End Sub

        ' ---------- Kopf von oben, Nase oben ----------

        Public Const TopX As Single = 645
        Public Const TopY As Single = 140

        ''' <summary>Ort auf dem Kopf in Prozent der Strecken Nasion–Inion und Ohr–Ohr, gemessen ab Cz.</summary>
        Public Function OnHead(lateral As Single, backward As Single) As PointF
            Return New PointF(TopX + lateral * 1.5F, TopY + backward * 1.8F)
        End Function

        Public Sub DrawHeadTop(g As Graphics)
            SchemaArt.FillShape(g, FormattableString.Invariant($"M{TopX - 10} {TopY - 86} C{TopX - 6} {TopY - 100} {TopX + 6} {TopY - 100} {TopX + 10} {TopY - 86} Z"), SchemaArt.Skin, SchemaArt.SkinEdge, 1.4F)
            For Each side As Integer In {-1, 1}
                SchemaArt.FillShape(g, FormattableString.Invariant($"M{TopX + side * 74} {TopY - 12} C{TopX + side * 86} {TopY - 18} {TopX + side * 88} {TopY + 14} {TopX + side * 74} {TopY + 14} Z"), SchemaArt.Skin, SchemaArt.SkinEdge, 1.4F)
            Next
            SchemaArt.FillShape(g, FormattableString.Invariant($"M{TopX} {TopY - 90} C{TopX + 48} {TopY - 90} {TopX + 76} {TopY - 48} {TopX + 75} {TopY + 2} C{TopX + 74} {TopY + 56} {TopX + 46} {TopY + 92} {TopX} {TopY + 92} C{TopX - 46} {TopY + 92} {TopX - 74} {TopY + 56} {TopX - 75} {TopY + 2} C{TopX - 76} {TopY - 48} {TopX - 48} {TopY - 90} {TopX} {TopY - 90} Z"), SchemaArt.Skin, SchemaArt.SkinEdge, 1.6F)
            Using thin As New Pen(SchemaArt.SkinLine, 1) With {.DashStyle = DashStyle.Dash}
                g.DrawLine(thin, TopX, TopY - 90, TopX, TopY + 92)
                g.DrawLine(thin, TopX - 75, TopY, TopX + 75, TopY)
            End Using
        End Sub

        ' ---------- Zeichen ----------

        ''' <summary>Reizblock wie in der Neurographie: links steht das Zeichen von <paramref name="first"/>.</summary>
        Public Sub DrawStimulator(g As Graphics, first As PointF, second As PointF, firstIsCathode As Boolean, below As Boolean)
            Dim side = If(below, 1, -1)
            Dim block As New RectangleF(Math.Min(first.X, second.X) - 9, If(below, Math.Max(first.Y, second.Y) + 10, Math.Min(first.Y, second.Y) - 27), Math.Abs(second.X - first.X) + 18, 17)
            Dim edge = If(below, block.Top, block.Bottom)
            Using path = Theme.RoundRect(block, 5), b As New SolidBrush(Theme.HeaderBack), pen As New Pen(Theme.HeaderBack, 2)
                g.FillPath(b, path)
                g.DrawLine(pen, first.X, edge, first.X, first.Y)
                g.DrawLine(pen, second.X, edge, second.X, second.Y)
            End Using
            Using pen As New Pen(Color.White, 1.8F)
                For Each contact In {(X:=first.X, Plus:=Not firstIsCathode), (X:=second.X, Plus:=firstIsCathode)}
                    Dim y = block.Y + block.Height / 2
                    g.DrawLine(pen, contact.X - 4, y, contact.X + 4, y)
                    If contact.Plus Then g.DrawLine(pen, contact.X, y - 4, contact.X, y + 4)
                Next
            End Using
        End Sub

        ''' <summary>Schmetterlingsspule von oben. <paramref name="along"/> zeigt vom Griff weg, die Ringe liegen quer dazu.</summary>
        Public Sub DrawButterfly(g As Graphics, centre As PointF, along As PointF, radius As Single)
            Dim wing As New PointF(-along.Y, along.X)
            Using ring As New Pen(Color.FromArgb(185, CoilColor), 7), wire As New Pen(Copper, 1.5F), grip As New Pen(CoilColor, 8) With {.StartCap = LineCap.Round, .EndCap = LineCap.Round}
                g.DrawLine(grip, centre.X - along.X * 10, centre.Y - along.Y * 10, centre.X - along.X * (radius + 32), centre.Y - along.Y * (radius + 32))
                For Each side As Integer In {-1, 1}
                    Dim box As New RectangleF(centre.X + side * wing.X * radius - radius, centre.Y + side * wing.Y * radius - radius, 2 * radius, 2 * radius)
                    g.DrawEllipse(ring, box)
                    g.DrawEllipse(wire, box)
                Next
            End Using
        End Sub

        ''' <summary>Spule am Kopf von der Seite: flache Platte mit Griff nach hinten.</summary>
        Public Sub DrawSideCoil(g As Graphics, centre As PointF, angle As Single)
            Dim state = g.Save()
            g.TranslateTransform(centre.X, centre.Y)
            g.RotateTransform(angle)
            Using plate = Theme.RoundRect(New RectangleF(-26, -15, 52, 26), 10), b As New SolidBrush(CoilColor), edge As New Pen(Theme.HeaderBack, 1), wire As New Pen(Copper, 1.5F), grip As New Pen(CoilColor, 8) With {.StartCap = LineCap.Round, .EndCap = LineCap.Round}
                g.DrawLine(grip, -22, -6, -46, 2)
                g.FillPath(b, plate)
                g.DrawPath(edge, plate)
                g.DrawArc(wire, -20, -11, 40, 26, 180, 180)
            End Using
            g.Restore(state)
        End Sub

        ''' <summary>Roter Blitz an der gestörten Stelle.</summary>
        Public Sub DrawLesion(g As Graphics, at As PointF)
            Using b As New SolidBrush(Color.FromArgb(70, Theme.WarnAccent))
                g.FillEllipse(b, at.X - 12, at.Y - 12, 24, 24)
            End Using
            Dim bolt = {New PointF(at.X + 3, at.Y - 11), New PointF(at.X - 6, at.Y + 1), New PointF(at.X - 0.5F, at.Y + 1), New PointF(at.X - 3, at.Y + 11), New PointF(at.X + 6, at.Y - 2), New PointF(at.X + 0.5F, at.Y - 2)}
            Using b As New SolidBrush(Theme.WarnAccent), edge As New Pen(Color.White, 1)
                g.FillPolygon(b, bolt)
                g.DrawPolygon(edge, bolt)
            End Using
        End Sub

    End Module

End Namespace
