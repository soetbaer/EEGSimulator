Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports NeuroSim.Simulation

Namespace UI

    ''' <summary>
    ''' Bild zum AEP: links der Kopf von der gereizten Seite mit Kopfhörer und Elektroden, in der Mitte die Hörbahn von hinten
    ''' mit den Orten der Wellen, rechts die Elektroden von oben. Wellen, die fehlen, sind in der Hörbahn grau.
    ''' </summary>
    Public Class AepSceneView
        Inherits EvokedSceneView

        Private Const SideWidth As Single = 150
        ' Hörbahn: Mitte, obere Kante und Maßstab; gezeichnet wird mit x = 0 in der Mitte, positiv = rechtes Ohr
        Private Const AxisX As Single = 338
        Private Const AxisY As Single = 26
        Private Const Zoom As Single = 0.88

        Private Shared ReadOnly Bone As Color = ColorTranslator.FromHtml("#EFE4C8")
        Private Shared ReadOnly BoneEdge As Color = ColorTranslator.FromHtml("#BFAE84")
        Private Shared ReadOnly RightCup As Color = ColorTranslator.FromHtml("#C93A32")
        Private Shared ReadOnly LeftCup As Color = ColorTranslator.FromHtml("#2B63B8")

        Private _settings As AepSettings
        ''' <summary>Welche der Wellen I bis V beim gewählten Ohr zu erkennen sind.</summary>
        Private _seen As Boolean() = {True, True, True, True, True}

        Public Shared Function WaveColor(wave As Integer) As Color
            Select Case wave
                Case 0, 1 : Return Theme.Teal
                Case 2 : Return Theme.Accent
                Case Else : Return ColorTranslator.FromHtml("#7B3FA0")
            End Select
        End Function

        Public Sub SetState(s As AepSettings, result As AepResult, selected As String)
            _settings = s
            _seen = result.Ears(s.Side).Main.Peaks.Select(Function(p) Not Double.IsNaN(p)).ToArray()
            ' II und IV fehlen oft auch bei Gesunden: Ihr Ort gilt als erreicht, wenn die nächste Station antwortet
            _seen(1) = _seen(1) OrElse _seen(2)
            _seen(3) = _seen(3) OrElse _seen(4)
            ShowPoints(PointsFor(s), selected)
        End Sub

        Public Shared Function PointsFor(s As AepSettings) As ScenePoint()
            Dim mastoid = If(s.Side = 0, "M2", "M1")
            Return {
                New ScenePoint With {.Key = "K", .Name = "Kopfhörer", .Text = $"Klicks von 0,1 ms Dauer auf {If(s.Side = 0, "dem rechten", "dem linken")} Ohr, {If(s.MaskingBelow > 0, $"Rauschen auf dem anderen, {s.MaskingBelow} dB leiser", "das andere Ohr bleibt ohne Rauschen")}. Rot rechts, Blau links."},
                New ScenePoint With {.Key = "A", .Name = "Mastoid", .Sign = "−", .Text = $"{mastoid}, der Knochen hinter dem gereizten Ohr, auch das Ohrläppchen ist möglich. Tief genug kleben, damit die Hörmuschel nicht drückt."},
                New ScenePoint With {.Key = "R", .Name = "Cz", .Sign = "+", .Text = "Scheitel, Schnittpunkt der Mittellinien. Gegen diese Elektrode wird das Mastoid geschaltet."},
                New ScenePoint With {.Key = "E", .Name = "Erde", .Text = "Fz auf der Mitte der Stirn am Haaransatz (DGKN)."},
                New ScenePoint With {.Key = "I", .Name = "Hörnerv", .Tint = WaveColor(0), .Text = "Welle I entsteht im Hörnerv nahe der Schnecke. Sie zeigt, dass der Klick im Innenohr angekommen ist. Welle II folgt am Eintritt in den Hirnstamm."},
                New ScenePoint With {.Key = "III", .Name = "Brücke", .Tint = WaveColor(2), .Text = "Welle III entsteht im unteren Teil der Brücke. Ab hier läuft das Signal auf beiden Seiten weiter, der größere Teil kreuzt."},
                New ScenePoint With {.Key = "V", .Name = "Mittelhirn", .Tint = WaveColor(4), .Text = "Die Wellen IV und V entstehen auf dem Weg zum Mittelhirn. Welle V ist meist die größte und bleibt bei leisem Klick am längsten."}}
        End Function

        Private Shared Function At(x As Single, y As Single) As PointF
            Return New PointF(x, y)
        End Function

        ''' <summary>Linkes Bild: beim linken Ohr gespiegelt.</summary>
        Private Function Flip(x As Single, y As Single) As PointF
            Return New PointF(If(_settings.Side = 0, x, SideWidth - x), y)
        End Function

        Private Shared Function OnPath(x As Single, y As Single) As PointF
            Return New PointF(AxisX + x * Zoom, AxisY + y * Zoom)
        End Function

        ''' <summary>Seite des Ohrs, das den Klick wirklich hört: 1 rechts, −1 links.</summary>
        Private Function Heard() As Integer
            Return If((_settings.Side = 0) = _settings.HeadphonesCorrect, 1, -1)
        End Function

        Protected Overrides Function Spots(key As String) As (Disc As PointF, Target As PointF)()
            Dim side = If(_settings.Side = 0, 1, -1), h = Heard()
            Dim mastoid = Function(d As Integer) EvokedArt.OnHead(d * 47, 15)
            Select Case key
                Case "K" : Return {(OnPath(h * 151, 208), OnPath(h * 156, 172))}
                Case "A"
                    Dim own = {(Flip(16, 152), Flip(63, 116)), (mastoid(side), mastoid(side))}
                    Return If(_settings.View = AepView.BothMastoids, own.Append((mastoid(-side), mastoid(-side))).ToArray(), own)
                Case "R" : Return {(Flip(28, 32), Flip(72, 28)), (EvokedArt.OnHead(0, 0), EvokedArt.OnHead(0, 0))}
                Case "E" : Return {(Flip(136, 20), Flip(107, 37)), (EvokedArt.OnHead(0, -30), EvokedArt.OnHead(0, -30))}
                Case "I" : Return {(OnPath(h * 96, 218), OnPath(h * 56, 163))}
                Case "III" : Return {(OnPath(-h * 96, 218), OnPath(-h * 21, 150))}
                Case Else : Return {(OnPath(-h * 78, 62), OnPath(-h * 12, 107))}
            End Select
        End Function

        ' ---------- Zeichnung ----------

        Protected Overrides Sub DrawArt(g As Graphics)
            Dim before = g.Save()
            Using clip As New GraphicsPath(), b As New SolidBrush(EvokedArt.PanelBack)
                For Each part In {New RectangleF(-4, 0, SideWidth + 8, FieldHeight), New RectangleF(162, 0, 344, FieldHeight), New RectangleF(516, 0, FieldWidth - 516, FieldHeight)}
                    Using path = Theme.RoundRect(part, 6)
                        g.FillPath(b, path)
                        clip.AddPath(path, False)
                    End Using
                Next
                g.SetClip(clip, CombineMode.Intersect)
            End Using
            DrawSide(g)
            Dim middle = g.Save()
            g.TranslateTransform(AxisX, AxisY)
            g.ScaleTransform(Zoom, Zoom)
            DrawPathway(g)
            g.Restore(middle)
            EvokedArt.DrawHeadTop(g)
            g.Restore(before)
        End Sub

        ''' <summary>Farbe der Hörmuschel auf einem Ohr: 1 rechts, −1 links.</summary>
        Private Function CupColor(ear As Integer) As Color
            Return If((ear = 1) = _settings.HeadphonesCorrect, RightCup, LeftCup)
        End Function

        Private Sub DrawSide(g As Graphics)
            Dim before = g.Save()
            If _settings.Side = 1 Then g.MultiplyTransform(New Matrix(-1, 0, 0, 1, SideWidth, 0))
            EvokedArt.DrawHeadSide(g)
            SchemaArt.DrawLine(g, "M81 88 C84 62 86 42 84 25", Theme.HeaderBack, 4)
            Using shell As New SolidBrush(Theme.HeaderBack), cup As New SolidBrush(CupColor(If(_settings.Side = 0, 1, -1))), ring As New Pen(Color.White, 1)
                g.FillEllipse(shell, 69, 81, 23, 32)
                g.FillEllipse(cup, 73, 86, 15, 22)
                g.DrawEllipse(ring, 73, 86, 15, 22)
            End Using
            g.Restore(before)
        End Sub

        ''' <summary>Zeichnet eine Hälfte und ihr Spiegelbild. Der Parameter ist die Seite: 1 rechts, −1 links.</summary>
        Private Shared Sub Both(g As Graphics, draw As Action(Of Integer))
            For Each side As Integer In {1, -1}
                Dim before = g.Save()
                If side = -1 Then g.MultiplyTransform(New Matrix(-1, 0, 0, 1, 0, 0))
                draw(side)
                g.Restore(before)
            Next
        End Sub

        Private Sub DrawPathway(g As Graphics)
            Const Outline As String = "M0 10 C60 10 110 36 121 84 C125 106 122 132 117 152 C111 182 96 200 74 212 C70 226 70 240 72 260"
            Both(g, Sub(side)
                        Using skin As New SolidBrush(SchemaArt.Skin), path = SchemaArt.ParsePath(Outline & " L-1 260 L-1 10 Z")
                            g.FillPath(skin, path)
                        End Using
                    End Sub)
            Both(g, Sub(side)
                        SchemaArt.DrawLine(g, Outline, SchemaArt.SkinEdge, 1.6F)
                        SchemaArt.FillShape(g, "M118 140 C122 126 141 122 146 137 C150 151 141 164 135 175 C130 183 120 178 118 168 Z", SchemaArt.Skin, SchemaArt.SkinEdge, 1.4F)
                        SchemaArt.DrawLine(g, "M126 140 C132 132 141 135 140 146 C139 156 133 162 130 169", SchemaArt.SkinLine, 1.2F)
                        ' Schädelknochen, unten das Felsenbein mit dem Ohr
                        SchemaArt.DrawLine(g, "M0 20 C52 20 98 42 109 86 C112 106 110 124 104 140", Bone, 5)
                        SchemaArt.FillShape(g, "M48 156 C58 142 92 134 117 143 L117 173 C96 182 62 182 48 170 Z", Bone, BoneEdge, 1.1F)
                        SchemaArt.FillShape(g, "M2 27 C40 23 84 40 96 78 C101 98 96 116 80 123 C64 128 50 118 42 105 C34 98 22 97 14 92 C7 88 2 84 2 78 Z", Color.FromArgb(205, 243, 185, 180), ColorTranslator.FromHtml("#B97A74"), 1.1F)
                        SchemaArt.DrawLine(g, "M26 30 C30 42 22 48 28 60 M56 38 C54 50 64 54 60 66 M82 58 C74 64 78 74 70 80 M92 92 C80 90 70 96 60 90 M88 112 C78 106 68 110 60 106", ColorTranslator.FromHtml("#CF928C"), 1)
                    End Sub)
            ' Hirnstamm: Mittelhirn, Brücke, verlängertes Mark
            SchemaArt.FillShape(g, "M-15 96 C-6 92 6 92 15 96 C25 100 27 110 25 119 C41 123 49 134 47 149 C45 163 33 169 25 174 C23 192 18 208 15 222 L14 262 L-14 262 L-15 222 C-18 208 -23 192 -25 174 C-33 169 -45 163 -47 149 C-49 134 -41 123 -25 119 C-27 110 -25 100 -15 96 Z", ColorTranslator.FromHtml("#FBEFC0"), ColorTranslator.FromHtml("#C2A24A"), 1.2F)
            SchemaArt.DrawLine(g, "M-25 119 C-10 125 10 125 25 119 M-25 174 C-10 169 10 169 25 174", ColorTranslator.FromHtml("#D9C27A"), 1.1F)
            Both(g, Sub(side) DrawEar(g, side))
            DrawStations(g)
            If Not _settings.HideLesion Then
                For Each p In Lesions()
                    EvokedArt.DrawLesion(g, p)
                Next
            End If
            Both(g, Sub(side) DrawCup(g, side))
        End Sub

        Private Sub DrawEar(g As Graphics, side As Integer)
            ' Gehörgang, Trommelfell, Gehörknöchelchen, Schnecke, Hörnerv
            SchemaArt.FillShape(g, "M128 150 C116 151 108 154 99 153 L98 165 C108 165 118 164 128 164 Z", Color.White, BoneEdge, 1)
            If side = 1 AndAlso Not _settings.CanalClear Then SchemaArt.FillShape(g, "M120 151 C114 151 110 153 106 153 L106 164 C111 165 116 164 120 164 Z", ColorTranslator.FromHtml("#B9812B"), ColorTranslator.FromHtml("#7E5617"), 1)
            SchemaArt.FillShape(g, "M98 152 L88 153 L88 166 L98 166 Z", Color.White, BoneEdge, 0.8F)
            SchemaArt.DrawLine(g, "M98 151 L97 167", ColorTranslator.FromHtml("#B9685A"), 2.2F)
            SchemaArt.DrawLine(g, "M97 159 L94 155 L91 158 L87 159", ColorTranslator.FromHtml("#7A6A45"), 1.8F)
            SchemaArt.DrawLine(g, "M67 161 C56 163 46 165 36 167", ColorTranslator.FromHtml("#D9B94E"), 6)
            Using fill As New SolidBrush(ColorTranslator.FromHtml("#CFE1F1")), pen As New Pen(ColorTranslator.FromHtml("#5B7FA3"), 1.2F)
                g.FillEllipse(fill, 66, 148, 21, 21)
                g.DrawEllipse(pen, 66, 148, 21, 21)
                g.DrawArc(pen, 70, 152, 13, 13, 200, 300)
                g.DrawArc(pen, 73.5F, 155.5F, 6, 6, 60, 280)
            End Using
        End Sub

        ''' <summary>Weg vom Hörnerv zum Mittelhirn: Der größere Teil kreuzt in der Brücke.</summary>
        Private Sub DrawStations(g As Graphics)
            Dim before = g.Save()
            If Heard() = -1 Then g.MultiplyTransform(New Matrix(-1, 0, 0, 1, 0, 0))
            Dim parts = {(Data:="M67 161 C56 163 46 165 34 167", Wave:=0, Width:=3.2F),
                         (Data:="M34 167 C26 160 24 156 21 150", Wave:=2, Width:=1.6F), (Data:="M34 167 C18 160 0 152 -21 150", Wave:=2, Width:=3.2F),
                         (Data:="M21 150 C25 140 25 132 23 126 C21 118 16 112 12 107", Wave:=4, Width:=1.6F), (Data:="M-21 150 C-25 140 -25 132 -23 126 C-21 118 -16 112 -12 107", Wave:=4, Width:=3.2F)}
            For Each p In parts
                SchemaArt.DrawLine(g, p.Data, Color.FromArgb(200, Color.White), p.Width + 2.4F)
                SchemaArt.DrawLine(g, p.Data, If(_seen(p.Wave), WaveColor(p.Wave), Theme.TrackOff), p.Width)
            Next
            For Each s In {(At:=At(34, 167), Wave:=1), (At:=At(21, 150), Wave:=2), (At:=At(23, 128), Wave:=3), (At:=At(-23, 128), Wave:=3), (At:=At(12, 107), Wave:=4)}
                Using b As New SolidBrush(If(_seen(s.Wave), WaveColor(s.Wave), Theme.TrackOff))
                    g.FillEllipse(b, s.At.X - 4, s.At.Y - 4, 8, 8)
                    g.DrawEllipse(Pens.White, s.At.X - 4, s.At.Y - 4, 8, 8)
                End Using
            Next
            g.Restore(before)
        End Sub

        Private Sub DrawCup(g As Graphics, side As Integer)
            SchemaArt.DrawLine(g, "M158 140 C162 60 100 -8 0 -8", Theme.HeaderBack, 5)
            Using shell = Theme.RoundRect(New RectangleF(150, 132, 15, 50), 5), dark As New SolidBrush(Theme.HeaderBack), cup As New SolidBrush(CupColor(side))
                g.FillPath(dark, shell)
                g.FillRectangle(cup, 154, 138, 7, 38)
            End Using
            If side = Heard() Then
                ' Klick: kurze Schallwellen zum Ohr
                Using pen As New Pen(Theme.StimTick, 2.2F)
                    For i = 0 To 2
                        g.DrawArc(pen, 124 + i * 7, 146 - i * 2, 14, 22 + i * 4, 120, 120)
                    Next
                End Using
            ElseIf _settings.MaskingBelow > 0 Then
                SchemaArt.DrawLine(g, "M147 146 L143 149 L147 151 L142 154 L147 156 L143 159 L147 162 L142 165 L147 168", Theme.TextMuted, 1.6F)
            End If
        End Sub

        Private Function Lesions() As PointF()
            Select Case _settings.Finding
                Case AepFinding.Conductive : Return {At(92, 159)}
                Case AepFinding.HighTone, AepFinding.Deaf : Return {At(76, 158)}
                Case AepFinding.Nerve : Return {At(46, 165)}
                Case AepFinding.Brainstem : Return {At(-24, 134)}
                Case AepFinding.Pons : Return {At(-23, 134), At(23, 134)}
                Case AepFinding.OnlyFirst : Return {At(0, 152)}
                Case Else : Return Array.Empty(Of PointF)()
            End Select
        End Function

        Protected Overrides Sub DrawTexts(g As Graphics)
            Write(g, "Elektroden von oben", Theme.FontSmallBold.ForScreen(Me), EvokedArt.TopX, 6, Theme.TextDark, centred:=True)
            Write(g, "links", Theme.FontSmall.ForScreen(Me), EvokedArt.TopX - 84, 222, Theme.TextMuted, centred:=True)
            Write(g, "rechts", Theme.FontSmall.ForScreen(Me), EvokedArt.TopX + 82, 222, Theme.TextMuted, centred:=True)
            Write(g, "Hörbahn", Theme.FontSmallBold.ForScreen(Me), 168, 5, Theme.TextDark)
            If Not HasRoomForText() Then Return
            Write(g, "von hinten", Theme.FontSmall.ForScreen(Me), 168, 21, Theme.TextMuted)
            Write(g, "links", Theme.FontSmall.ForScreen(Me), 170, 228, Theme.TextMuted)
            Write(g, "rechts", Theme.FontSmall.ForScreen(Me), 484, 228, Theme.TextMuted, centred:=True)
        End Sub

    End Class

End Namespace
