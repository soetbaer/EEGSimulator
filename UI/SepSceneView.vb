Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports NeuroSim.Simulation
Imports NeuroSim.Training

Namespace UI

    ''' <summary>
    ''' Weg des Reizes beim SEP: gereizter Nerv, Bahn zur Hirnrinde und alle gewählten Ableitorte,
    ''' daneben der Kopf von oben. Jeder Kanal hat im Bild und an seiner Kurve dieselbe Farbe.
    ''' </summary>
    Public Class SepSceneView
        Inherits EvokedSceneView

        ''' <summary>Breite des linken Bildteils; links gereizt wird daran gespiegelt (Arm).</summary>
        Private Const PartWidth As Single = 505

        Private _settings As SepSettings

        Public Shared Function SiteColor(site As SepSite) As Color
            Select Case site
                Case SepSite.Cortex : Return ColorTranslator.FromHtml("#7B3FA0")
                Case SepSite.Neck : Return Theme.Teal
                Case SepSite.Cord : Return ColorTranslator.FromHtml("#A85410")
                Case Else : Return ColorTranslator.FromHtml("#B3245F")
            End Select
        End Function

        Public Sub SetState(s As SepSettings, selected As String)
            _settings = s
            ShowPoints(PointsFor(s), selected)
        End Sub

        ' ---------- Punkte ----------

        Public Shared Function KeyOf(site As SepSite) As String
            Return site.ToString()
        End Function

        Public Shared Function PointsFor(s As SepSettings) As ScenePoint()
            Dim list As New List(Of ScenePoint)
            Dim arm = s.Limb = SepLimb.Arm
            For i = 0 To s.Sites.Length - 1
                Dim site = s.Sites(i)
                list.Add(New ScenePoint With {.Key = KeyOf(site), .Label = $"{i + 1}", .Name = SepReport.SiteName(s, site), .Sign = "−", .Tint = SiteColor(site), .Text = SiteText(s, site)})
            Next
            list.Add(New ScenePoint With {.Key = "R", .Name = "Fz", .Sign = "+", .Text = If(arm,
                "Mitte der Stirn am Haaransatz. Gemeinsame Referenz für alle Kanäle, die gegen Fz geschaltet sind.",
                "Mitte der Stirn am Haaransatz. Referenz für die Kanäle an Kopf und Hals.")})
            If arm AndAlso s.FrontNeckReference AndAlso s.Channels >= 2 Then
                list.Add(New ScenePoint With {.Key = "H", .Name = "Vorderer Hals", .Sign = "+", .Text = "Vorn in der Mitte des Halses. Gegen diese Referenz bleibt nur die Antwort des Halsmarks übrig, das Fernfeld aus dem Hirnstamm fällt weg."})
            End If
            If Not arm AndAlso s.Channels >= 2 Then
                list.Add(New ScenePoint With {.Key = "B", .Name = "Beckenkamm", .Sign = "+", .Text = "Knochenrand seitlich am Becken. Referenz für die Kanäle am unteren Rücken."})
            End If
            list.Add(New ScenePoint With {.Key = "E", .Name = "Erde", .Text = $"Zwischen Reizort und erster Ableitung, hier am {If(arm, "Unterarm", "Unterschenkel")}. Sie macht den Reizeinbruch klein."})
            list.Add(New ScenePoint With {.Key = "S", .Name = "Reiz", .Tint = Theme.StimTick, .Text = If(arm,
                "N. medianus am Handgelenk. Kathode (−) zum Körper. Rechteckreiz 0,1 bis 0,2 ms, 4 mA über der motorischen Schwelle: Der Daumen zuckt sichtbar.",
                "N. tibialis hinter dem Innenknöchel. Kathode (−) zum Körper. Rechteckreiz 0,1 bis 0,2 ms, 4 mA über der motorischen Schwelle: Die Zehen beugen sich.")})
            Return list.ToArray()
        End Function

        Private Shared Function SiteText(s As SepSettings, site As SepSite) As String
            If s.Limb = SepLimb.Arm Then
                Select Case site
                    Case SepSite.Cortex : Return "2 bis 3 cm hinter C3 oder C4 (C3', C4'), auf der Seite gegenüber dem Reiz. Hier entsteht die N20."
                    Case SepSite.Neck : Return "Dornfortsatz des 2. Halswirbels, 4 bis 6 cm unter dem Inion. Die N13b (N14) zeigt, was im Hirnstamm ankommt."
                    Case SepSite.Cord : Return "Dornfortsatz des 7. Halswirbels, der am stärksten vorspringt. Die N13a entsteht im Hinterhorn des Halsmarks."
                    Case Else : Return "2 bis 4 cm über der Mitte des Schlüsselbeins, auf der Seite des Reizes. Die N9 zeigt, was durch den Arm bis zum Armgeflecht kommt."
                End Select
            End If
            Select Case site
                Case SepSite.Cortex : Return "2 bis 3 cm hinter Cz auf der Mittellinie (Cz'). Hier ist die P40 am größten, positiv und damit nach unten."
                Case SepSite.Neck : Return "Dornfortsatz des 2. Halswirbels, 4 bis 6 cm unter dem Inion. Die N30 ist klein, trennt aber Rückenmark und Gehirn."
                Case SepSite.Cord : Return "Dornfortsatz des 1. Lendenwirbels, etwa in Höhe der untersten Rippen. Die N22 zeigt die Ankunft im Rückenmark."
                Case Else : Return "Dornfortsatz des 5. Lendenwirbels, etwa in Höhe der Beckenkämme. Die N18 stammt aus der Cauda equina und fehlt auch bei vielen Gesunden."
            End Select
        End Function

        ' ---------- Orte ----------

        Private Shared Function At(x As Single, y As Single) As PointF
            Return New PointF(x, y)
        End Function

        ''' <summary>Links gereizt schaut die Person nach links: Der linke Bildteil ist gespiegelt.</summary>
        Private Function Flip(p As PointF) As PointF
            Return If(_settings.Side = 1, New PointF(PartWidth - p.X, p.Y), p)
        End Function

        ''' <summary>In der Rückenansicht liegt rechts oben, links unten.</summary>
        Private Function Swap(p As PointF) As PointF
            Return If(_settings.Side = 1, New PointF(p.X, 2 * EvokedArt.BodyAxis - p.Y), p)
        End Function

        ''' <summary>Ableitort über der Hirnrinde in der Ansicht von oben.</summary>
        Private Function ScalpSpot() As PointF
            If _settings.Limb = SepLimb.Arm Then
                Dim right = (_settings.Side = 0) = (_settings.Scalp = SepScalp.Correct)
                Return EvokedArt.OnHead(If(right, -20, 20), 10)
            End If
            Dim toStimulus = If(_settings.Side = 0, 1, -1)
            Return EvokedArt.OnHead(If(_settings.Scalp = SepScalp.SameSide, 6 * toStimulus, If(_settings.Scalp = SepScalp.OtherSide, -6 * toStimulus, 0)), 10)
        End Function

        Protected Overrides Function Spots(key As String) As (Disc As PointF, Target As PointF)()
            Dim top = Function(p As PointF) (p, p)
            If _settings.Limb = SepLimb.Arm Then
                Select Case key
                    Case KeyOf(SepSite.Cortex) : Return {(Flip(At(26, 24)), Flip(At(57, 30))), top(ScalpSpot())}
                    Case KeyOf(SepSite.Neck) : Return {(Flip(At(13, 132)), Flip(At(35, 137)))}
                    Case KeyOf(SepSite.Cord) : Return {(Flip(At(13, 172)), Flip(At(42, 181)))}
                    Case KeyOf(SepSite.Nerve) : Return {(Flip(At(132, 190)), Flip(At(90, 197)))}
                    Case "R" : Return {(Flip(At(130, 22)), Flip(At(104, 33))), top(EvokedArt.OnHead(0, -20))}
                    Case "H" : Return {(Flip(At(134, 164)), Flip(At(91, 171)))}
                    Case "E" : Return {(Flip(At(262, 184)), Flip(At(262, 209)))}
                    Case Else : Return {(Flip(At(416, 178)), Flip(At(393, 187)))}
                End Select
            End If
            Select Case key
                Case KeyOf(SepSite.Cortex) : Return {(At(20, 21), At(19, 95)), top(ScalpSpot())}
                Case KeyOf(SepSite.Neck) : Return {(At(70, 21), At(66, 95))}
                Case KeyOf(SepSite.Cord) : Return {(At(180, 21), At(184, 95))}
                Case KeyOf(SepSite.Nerve) : Return {(At(222, 21), At(216, 95))}
                Case "R" : Return {top(EvokedArt.OnHead(0, -20))}
                Case "B" : Return {(If(_settings.Side = 0, At(300, 184), At(262, 21)), Swap(At(222, 124)))}
                Case "E" : Return {(If(_settings.Side = 0, At(420, 21), At(300, 184)), Swap(At(420, 84)))}
                Case Else : Return {(At(500, 210), At(438, 194))}
            End Select
        End Function

        ' ---------- Zeichnung ----------

        Private Const ArmNerve As String = "M372 209 C350 214 330 214 312 215 C280 218 250 223 214 229 C176 235 140 233 112 227 C100 222 94 212 86 203 C76 194 66 186 52 180"
        Private Const ArmRise As String = "M52 180 C56 160 59 142 63 124 C66 112 70 104 73 96 C76 88 76 80 73 72 C70 62 66 54 62 45"
        Private Const LegNerve As String = "M488 91 C478 92 470 86 456 85 C440 84 420 86 390 85 C350 83 310 84 270 87 C250 89 234 93 218 95 L186 96"
        Private Const LegRise As String = "M186 96 L62 96 C48 96 36 92 22 95"

        Protected Overrides Sub DrawArt(g As Graphics)
            Dim before = g.Save()
            Using path = Theme.RoundRect(New RectangleF(-4, 0, PartWidth + 8, FieldHeight), 6), other = Theme.RoundRect(New RectangleF(PartWidth + 14, 0, FieldWidth - PartWidth - 14, FieldHeight), 6), b As New SolidBrush(EvokedArt.PanelBack)
                g.FillPath(b, path)
                g.FillPath(b, other)
                path.AddPath(other, False)
                g.SetClip(path, CombineMode.Intersect)
            End Using
            If _settings.Limb = SepLimb.Arm Then DrawArm(g) Else DrawLeg(g)
            EvokedArt.DrawHeadTop(g)
            DrawScalp(g)
            g.Restore(before)
        End Sub

        Private Sub DrawArm(g As Graphics)
            Dim before = g.Save()
            If _settings.Side = 1 Then g.MultiplyTransform(New Matrix(-1, 0, 0, 1, PartWidth, 0))
            EvokedArt.DrawHeadSide(g)
            EvokedArt.DrawForwardArm(g, palmUp:=True)
            If Not _settings.Relaxed Then SchemaArt.DrawLine(g, "M24 150 L12 146 M22 160 L9 160 M100 158 L112 164 M99 168 L110 176", Theme.WarnAccent, 2.2F)
            SchemaArt.DrawLine(g, ArmNerve, EvokedArt.PathColor, 2.4F)
            SchemaArt.DrawLine(g, ArmRise, EvokedArt.PathColor, 2.4F)
            For Each site As SepSite In _settings.Sites
                DrawOrigin(g, {At(62, 45), At(63, 124), At(52, 180), At(84, 201)}(site), SiteColor(site))
            Next
            EvokedArt.DrawStimulator(g, At(378, 206), At(398, 205), _settings.CathodeProximal, below:=False)
            For Each p In Lesions({At(96, 218), At(54, 172), At(60, 148), At(75, 88)}, {At(190, 230), At(320, 215)})
                EvokedArt.DrawLesion(g, p)
            Next
            g.Restore(before)
        End Sub

        Private Sub DrawLeg(g As Graphics)
            EvokedArt.DrawProne(g)
            Dim before = g.Save()
            If _settings.Side = 1 Then g.MultiplyTransform(New Matrix(1, 0, 0, -1, 0, 2 * EvokedArt.BodyAxis))
            SchemaArt.DrawLine(g, LegNerve, EvokedArt.PathColor, 2.4F)
            g.Restore(before)
            SchemaArt.DrawLine(g, LegRise, EvokedArt.PathColor, 2.4F)
            If Not _settings.Relaxed Then SchemaArt.DrawLine(g, "M150 78 L160 70 M150 114 L160 122 M204 80 L212 72 M204 112 L212 120", Theme.WarnAccent, 2.2F)
            For Each p In Lesions({At(203, 96), At(118, 96), At(118, 96), At(44, 95)}, {Swap(At(330, 84)), Swap(At(440, 85))})
                EvokedArt.DrawLesion(g, p)
            Next

            ' ---- Innenknöchel vergrößert ----
            Dim box As New RectangleF(326, 166, 174, 80)
            Dim ankle = Swap(At(488, 90))
            Using p As New Pen(Theme.TextMuted, 1) With {.DashStyle = DashStyle.Dot}
                g.DrawEllipse(p, ankle.X - 11, ankle.Y - 9, 22, 18)
                g.DrawLine(p, ankle.X, ankle.Y + 9, 470, box.Top)
            End Using
            Using path = Theme.RoundRect(box, 6), white As New SolidBrush(Color.White), edge As New Pen(Theme.Border)
                g.FillPath(white, path)
                g.DrawPath(edge, path)
                Dim inset = g.Save()
                g.SetClip(path, CombineMode.Intersect)
                Dim leg = NerveDrawing.Create(NerveId.Tibial, sensory:=False)
                g.TranslateTransform(box.Left - 189, box.Top - 6)
                g.ScaleTransform(0.5F, 0.5F)
                SchemaArt.FillShape(g, leg.Outline, SchemaArt.Skin, SchemaArt.SkinEdge, 2)
                For Each line In leg.Details
                    SchemaArt.DrawLine(g, line, SchemaArt.SkinLine, 1.6F)
                Next
                Using bone As New Pen(SchemaArt.SkinEdge, 1.6F) With {.DashStyle = DashStyle.Dash}
                    For Each r In leg.Bones
                        g.DrawEllipse(bone, r)
                    Next
                End Using
                For Each line In leg.Course
                    SchemaArt.DrawLine(g, line, EvokedArt.PathColor, 4)
                Next
                g.Restore(inset)
            End Using
            EvokedArt.DrawStimulator(g, At(362, 224), At(380, 229), _settings.CathodeProximal, below:=False)
        End Sub

        ''' <summary>Stelle, an der ein Gipfel entsteht, in der Farbe seines Kanals.</summary>
        Private Shared Sub DrawOrigin(g As Graphics, at As PointF, color As Color)
            Using b As New SolidBrush(color), ring As New Pen(Drawing.Color.White, 1.4F)
                g.FillEllipse(b, at.X - 5, at.Y - 5, 10, 10)
                g.DrawEllipse(ring, at.X - 5, at.Y - 5, 10, 10)
            End Using
        End Sub

        ''' <summary>Orte der Störung: Wurzeln, unteres und oberes Rückenmark, Gehirn, sonst entlang des Nervs.</summary>
        Private Function Lesions(places As PointF(), along As PointF()) As PointF()
            If _settings.HideLesion Then Return Array.Empty(Of PointF)()
            Select Case _settings.Finding
                Case SepFinding.Healthy : Return Array.Empty(Of PointF)()
                Case SepFinding.Neuropathy : Return along
                Case Else : Return {places(CInt(_settings.Finding) - 1)}
            End Select
        End Function

        ''' <summary>Hilfspunkte des 10-20-Systems und der Abstand der Elektrode dazu.</summary>
        Private Sub DrawScalp(g As Graphics)
            Dim spot = ScalpSpot()
            Using halo As New SolidBrush(Color.FromArgb(46, SiteColor(SepSite.Cortex)))
                g.FillEllipse(halo, spot.X - 21, spot.Y - 21, 42, 42)
            End Using
            Using b As New SolidBrush(Color.FromArgb(150, Theme.TextMuted))
                For Each p In {EvokedArt.OnHead(0, 0), EvokedArt.OnHead(-20, 0), EvokedArt.OnHead(20, 0), EvokedArt.OnHead(0, 20), EvokedArt.OnHead(0, 40)}
                    g.FillEllipse(b, p.X - 3, p.Y - 3, 6, 6)
                Next
            End Using
        End Sub

        ' ---------- Beschriftung ----------

        Protected Overrides Sub DrawTexts(g As Graphics)
            Dim arm = _settings.Limb = SepLimb.Arm
            Write(g, "Kopf von oben", Theme.FontSmallBold.ForScreen(Me), EvokedArt.TopX, 6, Theme.TextDark, centred:=True)
            Write(g, "links", Theme.FontSmall.ForScreen(Me), EvokedArt.TopX - 84, 222, Theme.TextMuted, centred:=True)
            Write(g, "rechts", Theme.FontSmall.ForScreen(Me), EvokedArt.TopX + 82, 222, Theme.TextMuted, centred:=True)
            If Not HasRoomForText() Then Return
            For Each mark In {(Text:="Cz", At:=EvokedArt.OnHead(0, 0)), (Text:="C3", At:=EvokedArt.OnHead(-20, 0)), (Text:="C4", At:=EvokedArt.OnHead(20, 0))}
                Write(g, mark.Text, Theme.FontSmall.ForScreen(Me), mark.At.X + 5, mark.At.Y - 17, Theme.TextMuted)
            Next

            Dim x = If(arm, If(_settings.Side = 0, 168.0F, 96.0F), 10.0F), y = If(arm, 40.0F, 172.0F)
            If arm Then Write(g, $"Reiz am {If(_settings.Side = 0, "rechten", "linken")} Arm", Theme.FontSmallBold.ForScreen(Me), x, 14, Theme.TextDark)
            Dim origins = If(arm,
                {"N20: Hirnrinde, Gyrus postcentralis", "N13b: Übergang zum Hirnstamm", "N13a: Hinterhorn im Halsmark", "N9: Armgeflecht"},
                {"P40: Hirnrinde, Beinfeld", "N30: Übergang zum Hirnstamm", "N22: Rückenmark in Höhe LWK1", "N18: Cauda equina"})
            For Each site As SepSite In _settings.Sites
                DrawKey(g, x, y, SiteColor(site))
                Write(g, origins(site), Theme.FontSmall.ForScreen(Me), x + 13, y, Theme.TextDark)
                y += If(arm, 21, 18)
            Next
            If Not arm Then Write(g, "Innenknöchel", Theme.FontSmall.ForScreen(Me), 332, 169, Theme.TextMuted)
            If arm AndAlso (_settings.Finding <> SepFinding.Healthy AndAlso Not _settings.HideLesion) Then Write(g, "Blitz: hier ist die Leitung gestört", Theme.FontSmall.ForScreen(Me), x + 13, y, Theme.WarnText)
        End Sub

    End Class

End Namespace
