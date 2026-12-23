Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports NeuroSim.Simulation

Namespace UI

    ''' <summary>
    ''' MEP: Spule über dem Kopf und über der Nervenwurzel, Bahn vom Bewegungsfeld bis zum Muskel mit Elektroden,
    ''' daneben der Kopf von oben mit Lage der Spule und Stromrichtung.
    ''' </summary>
    Public Class MepSceneView
        Inherits EvokedSceneView

        Private Const PartWidth As Single = 505

        Private _settings As MepSettings
        ''' <summary>Mittlerer Radius der Rundspule von oben.</summary>
        Private Const RoundRadius As Single = 26

        Public Sub SetState(s As MepSettings, selected As String)
            _settings = s
            ShowPoints(PointsFor(s), selected)
        End Sub

        ' ---------- Punkte ----------

        Public Shared Function PointsFor(s As MepSettings) As ScenePoint()
            Dim hand = s.Muscle = MepMuscle.Hand
            Return {
                New ScenePoint With {.Key = "K", .Name = "Spule am Kopf", .Tint = Theme.StimTick, .Text = If(hand,
                    $"{If(s.Coil = MepCoil.Butterfly, "Mitte", "Windung")} der Spule über {If(s.Side = 0, "C3'", "C4'")}, seitlich von Cz und gegenüber dem Muskel. Von dort die größte Antwort suchen.",
                    $"{If(s.Coil = MepCoil.Butterfly, "Mitte", "Windung")} der Spule auf der Mittellinie, 1 bis 2 cm hinter Cz (DGKN). Die Stromrichtung bestimmt, welche Hirnhälfte antwortet.")},
                New ScenePoint With {.Key = "W", .Name = "Spule an der Wurzel", .Tint = Theme.StimTick, .Text = If(hand,
                    "Über HWK7. Gerade über der Schwelle reizen, Muskel entspannt. Gemessen wird nur, wie lange der Weg von der Wurzel zum Muskel dauert.",
                    "Über LWK4 bis LWK5. Gerade über der Schwelle reizen, Muskel entspannt. Gemessen wird nur, wie lange der Weg von der Wurzel zum Muskel dauert.")},
                New ScenePoint With {.Key = "A", .Name = "Muskelbauch", .Sign = "−", .Text = If(hand,
                    "Auf dem M. interosseus dorsalis I, dem Muskel zwischen Daumen und Zeigefinger auf dem Handrücken.",
                    "Auf dem M. tibialis anterior, dem Muskel außen neben der Schienbeinkante, im oberen Drittel des Unterschenkels.")},
                New ScenePoint With {.Key = "R", .Name = "Sehne", .Sign = "+", .Text = If(hand,
                    "Über dem Grundgelenk des Zeigefingers.", "Über der Sehne vorn am Sprunggelenk.")},
                New ScenePoint With {.Key = "E", .Name = "Erde", .Text = $"Zwischen Reizort und Ableitung, hier am {If(hand, "Unterarm", "Knie")}."}}
        End Function

        ' ---------- Orte ----------

        Private Shared Function At(x As Single, y As Single) As PointF
            Return New PointF(x, y)
        End Function

        ''' <summary>Links schaut die Person nach links: Der linke Bildteil ist gespiegelt.</summary>
        Private Function Flip(p As PointF) As PointF
            Return If(_settings.Side = 1, New PointF(PartWidth - p.X, p.Y), p)
        End Function

        ' Das Bein ist mit 0,42 verkleinert eingefügt
        Private Const LegScale As Single = 0.42F
        Private Const LegLeft As Single = 218
        Private Const LegTop As Single = 112

        Private Shared Function OnLeg(x As Single, y As Single) As PointF
            Return New PointF(LegLeft + x * LegScale, LegTop + y * LegScale)
        End Function

        ''' <summary>Gereizte Hirnhälfte in der Ansicht von oben: -1 links, 1 rechts.</summary>
        Private Function Opposite() As Integer
            Return If(_settings.Side = 0, -1, 1)
        End Function

        ''' <summary>Zielgebiet in der Ansicht von oben: C3' oder C4' für die Hand, auf der Mittellinie hinter Cz für das Bein.</summary>
        Private Function TargetSpot() As PointF
            Return If(_settings.Muscle = MepMuscle.Hand, EvokedArt.OnHead(20 * Opposite(), 10), EvokedArt.OnHead(0, 6))
        End Function

        ''' <summary>Mitte der Spule in der Ansicht von oben.</summary>
        Private Function CoilCentre() As PointF
            Dim hand = _settings.Muscle = MepMuscle.Hand, target = TargetSpot()
            If _settings.Coil = MepCoil.Butterfly Then
                Return If(_settings.OnTarget, target, EvokedArt.OnHead(0, If(hand, 0, -20)))
            End If
            If Not _settings.OnTarget Then Return target
            Return If(hand, New PointF(target.X - Opposite() * RoundRadius, target.Y), New PointF(target.X, target.Y - RoundRadius))
        End Function

        Protected Overrides Function Spots(key As String) As (Disc As PointF, Target As PointF)()
            Dim hand = _settings.Muscle = MepMuscle.Hand
            Select Case key
                Case "K" : Return {(Flip(At(18, 24)), Flip(At(If(hand, 50, 56), 22))), (EvokedArt.OnHead(Opposite() * 44, -44), If(_settings.Coil = MepCoil.Butterfly, CoilCentre(), TargetSpot()))}
                Case "W" : Return {(Flip(At(13, 142)), Flip(At(If(hand, 27, 13), If(hand, 172, 225))))}
                Case "A" : Return {If(hand, (Flip(At(412, 176)), Flip(At(414, 213))), (Flip(At(305, 100)), Flip(OnLeg(258, 70))))}
                Case "R" : Return {If(hand, (Flip(At(448, 174)), Flip(At(440, 211))), (Flip(At(430, 112)), Flip(OnLeg(520, 84))))}
                Case Else : Return {If(hand, (Flip(At(300, 180)), Flip(At(300, 208))), (Flip(At(250, 100)), Flip(OnLeg(110, 52))))}
            End Select
        End Function

        ' ---------- Zeichnung ----------

        Protected Overrides Sub DrawArt(g As Graphics)
            Dim hand = _settings.Muscle = MepMuscle.Hand
            Dim before = g.Save()
            Using path = Theme.RoundRect(New RectangleF(-4, 0, PartWidth + 8, FieldHeight), 6), other = Theme.RoundRect(New RectangleF(PartWidth + 14, 0, FieldWidth - PartWidth - 14, FieldHeight), 6), b As New SolidBrush(EvokedArt.PanelBack)
                g.FillPath(b, path)
                g.FillPath(b, other)
                path.AddPath(other, False)
                g.SetClip(path, CombineMode.Intersect)
            End Using

            Dim body = g.Save()
            If _settings.Side = 1 Then g.MultiplyTransform(New Matrix(-1, 0, 0, 1, PartWidth, 0))
            ' Die Spule liegt auf der abgewandten Kopfseite, der Kopf verdeckt ihren unteren Rand
            Dim shift = If(_settings.OnTarget, 0, If(hand, 14, 30))
            EvokedArt.DrawSideCoil(g, At(If(hand, 66, 72) + shift, If(hand, 27, 22)), If(hand, -12, -6))
            EvokedArt.DrawHeadSide(g)
            If hand Then
                EvokedArt.DrawForwardArm(g, palmUp:=False)
                SchemaArt.FillShape(g, "M392 212 C402 208 418 208 432 211 C430 216 416 220 404 219 C396 218 391 216 392 212 Z", Color.FromArgb(120, 200, 90, 80), Color.FromArgb(150, 160, 60, 50), 1)
                SchemaArt.DrawLine(g, "M66 44 C70 56 76 66 77 76 C74 90 70 104 65 120 C60 140 58 160 54 178", EvokedArt.PathColor, 2.4F)
                SchemaArt.DrawLine(g, "M54 178 C66 186 76 196 88 206 C96 218 104 225 116 228 C144 233 178 234 214 228 C250 222 280 218 312 216 C340 215 372 218 404 214", Theme.Teal, 2.4F)
                For Each p In Lesions(At(58, 148), At(56, 166), At(102, 222))
                    EvokedArt.DrawLesion(g, p)
                Next
                DrawRootCoil(g, At(28, 180), 22, 78)
            Else
                SchemaArt.DrawLine(g, "M83 42 C81 56 79 66 77 76 C74 90 70 104 65 120 C60 140 58 160 54 178 C48 200 42 216 34 236", EvokedArt.PathColor, 2.4F)
                For Each p In Lesions(At(58, 148), At(56, 166), OnLeg(190, 108))
                    EvokedArt.DrawLesion(g, p)
                Next
                DrawRootCoil(g, At(10, 232), 18, 84)
                DrawLeg(g)
            End If
            g.Restore(body)

            EvokedArt.DrawHeadTop(g)
            DrawTopCoil(g)
            g.Restore(before)
        End Sub

        Private Sub DrawLeg(g As Graphics)
            Using dash As New Pen(Theme.Teal, 2) With {.DashStyle = DashStyle.Dash}
                g.DrawBezier(dash, At(36, 236), At(100, 246), At(170, 210), OnLeg(8, 132))
            End Using
            Dim state = g.Save()
            g.TranslateTransform(LegLeft, LegTop)
            g.ScaleTransform(LegScale, LegScale)
            Dim leg = NerveDrawing.Create(NerveId.Peroneal, sensory:=False)
            SchemaArt.FillShape(g, leg.Outline, SchemaArt.Skin, SchemaArt.SkinEdge, 2.6F)
            SchemaArt.FillShape(g, "M176 72 C230 60 320 66 392 80 C430 84 470 86 512 82 C470 92 430 92 392 92 C320 96 230 94 176 84 Z", Color.FromArgb(120, 200, 90, 80), Color.FromArgb(150, 160, 60, 50), 2)
            For Each line In leg.Details
                SchemaArt.DrawLine(g, line, SchemaArt.SkinLine, 2)
            Next
            SchemaArt.DrawLine(g, "M8 132 C50 134 100 136 140 130 C172 126 188 114 206 106 C226 98 240 92 258 84", Theme.Teal, 5)
            g.Restore(state)
        End Sub

        ''' <summary>Spule über der Wurzel, von der Kante gesehen.</summary>
        Private Shared Sub DrawRootCoil(g As Graphics, centre As PointF, radius As Single, angle As Single)
            Dim state = g.Save()
            g.TranslateTransform(centre.X, centre.Y)
            g.RotateTransform(angle)
            Using path = Theme.RoundRect(New RectangleF(-radius, -5, 2 * radius, 10), 5), b As New SolidBrush(ColorTranslator.FromHtml("#3F5670")), edge As New Pen(Theme.HeaderBack, 1)
                g.FillPath(b, path)
                g.DrawPath(edge, path)
            End Using
            Using copper As New SolidBrush(ColorTranslator.FromHtml("#E0A050"))
                For Each x As Single In {-radius * 0.78F, radius * 0.78F}
                    g.FillEllipse(copper, x - 3.2F, -3.2F, 6.4F, 6.4F)
                Next
            End Using
            g.Restore(state)
        End Sub

        ''' <summary>Zielgebiet, Spule und Stromrichtung, von oben gesehen.</summary>
        Private Sub DrawTopCoil(g As Graphics)
            Dim target = TargetSpot(), c = CoilCentre()
            Using b As New SolidBrush(Color.FromArgb(170, 200, 90, 80))
                g.FillEllipse(b, target.X - 11, target.Y - 10, 22, 20)
            End Using
            Using arrow As New Pen(If(_settings.CurrentCorrect, Theme.Accent, Theme.WarnAccent), 3) With {.CustomEndCap = New AdjustableArrowCap(3.4F, 3.6F)}
                If _settings.Coil = MepCoil.Butterfly Then
                    Dim along = CurrentDirection(), turn = If(_settings.CurrentCorrect, 1, -1)
                    EvokedArt.DrawButterfly(g, c, along, 15)
                    g.DrawLine(arrow, c.X - turn * along.X * 16, c.Y - turn * along.Y * 16, c.X + turn * along.X * 24, c.Y + turn * along.Y * 24)
                Else
                    DrawRound(g, c, arrow)
                End If
            End Using
            Using dot As New SolidBrush(Theme.TextDark)
                For Each p In {EvokedArt.OnHead(0, 0), EvokedArt.OnHead(-20, 10), EvokedArt.OnHead(20, 10)}
                    g.FillEllipse(dot, p.X - 2.6F, p.Y - 2.6F, 5.2F, 5.2F)
                Next
            End Using
        End Sub

        ''' <summary>Richtung des Stroms im Gehirn: Hand schräg nach vorn zur Mitte, Bein quer nach außen. Der Griff zeigt entgegengesetzt.</summary>
        Private Function CurrentDirection() As PointF
            Return If(_settings.Muscle = MepMuscle.Hand, New PointF(-Opposite() * 0.7071F, -0.7071F), New PointF(Opposite(), 0))
        End Function

        Private Sub DrawRound(g As Graphics, c As PointF, arrow As Pen)
            Const r As Single = RoundRadius
            Using ring As New Pen(Color.FromArgb(175, EvokedArt.CoilColor), 9), wire As New Pen(EvokedArt.Copper, 1.6F)
                g.DrawEllipse(ring, c.X - r, c.Y - r, 2 * r, 2 * r)
                g.DrawEllipse(wire, c.X - r, c.Y - r, 2 * r, 2 * r)
                g.DrawLine(ring, c.X - Opposite() * (r + 5), c.Y, c.X - Opposite() * (r + 28), c.Y)
            End Using
            ' rechter Muskel, linke Hirnhälfte: von oben gesehen gegen den Uhrzeigersinn, am Zielgebiet von vorn nach hinten
            Dim counterClockwise = (_settings.Side = 0) = _settings.CurrentCorrect
            Dim outer As New RectangleF(c.X - r - 11, c.Y - r - 11, 2 * r + 22, 2 * r + 22)
            Dim middle = If(_settings.Muscle = MepMuscle.Hand, If(Opposite() < 0, 180, 0), 90)
            g.DrawArc(arrow, outer, If(counterClockwise, middle + 36, middle - 36), If(counterClockwise, -72, 72))
        End Sub

        Private Function Lesions(tract As PointF, neck As PointF, nerve As PointF) As PointF()
            If _settings.HideLesion Then Return Array.Empty(Of PointF)()
            Select Case _settings.Finding
                Case MepFinding.SlowTract, MepFinding.FibreLoss : Return {At(77, 84)}
                Case MepFinding.NeckStenosis : Return {tract}
                Case MepFinding.Peripheral : Return {nerve}
                Case Else : Return Array.Empty(Of PointF)()
            End Select
        End Function

        ' ---------- Beschriftung ----------

        Protected Overrides Sub DrawTexts(g As Graphics)
            Dim hand = _settings.Muscle = MepMuscle.Hand
            Write(g, "Spule von oben", Theme.FontSmallBold.ForScreen(Me), EvokedArt.TopX, 6, Theme.TextDark, centred:=True)
            If HasRoomForText() Then Write(g, If(_settings.Coil = MepCoil.Butterfly, "Pfeil: Strom im Gehirn", "Pfeil: Strom in der Spule"), Theme.FontSmall.ForScreen(Me), EvokedArt.TopX, 23, Theme.TextMuted, centred:=True)
            Write(g, "links", Theme.FontSmall.ForScreen(Me), EvokedArt.TopX - 84, 222, Theme.TextMuted, centred:=True)
            Write(g, "rechts", Theme.FontSmall.ForScreen(Me), EvokedArt.TopX + 82, 222, Theme.TextMuted, centred:=True)
            Dim onRight = _settings.Side = 1
            Write(g, "Cz", Theme.FontSmallBold.ForScreen(Me), EvokedArt.TopX + If(hand, 5, If(_settings.Coil = MepCoil.Butterfly, 24, 42)), EvokedArt.TopY - If(hand, 18, 24), Theme.TextDark)
            If hand Then
                ' neben der Spule, auf der freien Seite unter dem Punkt
                Write(g, "C3'", Theme.FontSmallBold.ForScreen(Me), EvokedArt.TopX - If(onRight, 36, 70), EvokedArt.TopY + If(onRight, 22, -24), Theme.TextDark)
                Write(g, "C4'", Theme.FontSmallBold.ForScreen(Me), EvokedArt.TopX + If(onRight, 54, 24), EvokedArt.TopY + If(onRight, -24, 22), Theme.TextDark)
            End If
            If Not HasRoomForText() Then Return
            Dim x = If(_settings.Side = 0, 180.0F, 88.0F)
            Write(g, $"{If(_settings.Side = 0, "Rechter", "Linker")} {If(hand, "Handmuskel", "Schienbeinmuskel")}: {If(hand, If(_settings.Side = 0, "Reiz links bei C3'", "Reiz rechts bei C4'"), If(_settings.Side = 0, "linke Hirnhälfte", "rechte Hirnhälfte"))}", Theme.FontSmallBold.ForScreen(Me), x, 10, Theme.TextDark)
            DrawKey(g, x, 32, EvokedArt.PathColor)
            Write(g, "Pyramidenbahn: zentrale Zeit (ZML)", Theme.FontSmall.ForScreen(Me), x + 13, 32, Theme.TextDark)
            DrawKey(g, x, 51, Theme.Teal)
            Write(g, "Wurzel und Nerv: periphere Zeit (PML)", Theme.FontSmall.ForScreen(Me), x + 13, 51, Theme.TextDark)
            If _settings.Finding <> MepFinding.Healthy AndAlso Not _settings.HideLesion Then Write(g, "Blitz: hier ist die Leitung gestört", Theme.FontSmall.ForScreen(Me), x + 13, 70, Theme.WarnText)
        End Sub

    End Class

End Namespace
