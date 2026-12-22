Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports NeuroSim.Simulation

Namespace UI

    ''' <summary>Überblick: eine Person mit Monitor, Kopfhörer, Reiz am Handgelenk und Magnetspule. Der Weg des gewählten Verfahrens ist hervorgehoben.</summary>
    Public Class EvokedIntroSceneView
        Inherits EvokedSceneView

        Private Const PartWidth As Single = 505

        Private _kind As EvokedKind

        Public Shared ReadOnly Names As String() = {"VEP", "AEP", "SEP", "MEP"}

        Public Sub SetState(kind As EvokedKind)
            _kind = kind
            ShowPoints(AllPoints(), kind.ToString())
        End Sub

        Public Shared Function KindColor(kind As EvokedKind) As Color
            Select Case kind
                Case EvokedKind.Visual : Return ColorTranslator.FromHtml("#7B3FA0")
                Case EvokedKind.Auditory : Return ColorTranslator.FromHtml("#B3245F")
                Case EvokedKind.Somatosensory : Return Theme.Accent
                Case Else : Return Theme.StimTick
            End Select
        End Function

        Public Shared Function AllPoints() As ScenePoint()
            Return {
                New ScenePoint With {.Key = EvokedKind.Visual.ToString(), .Label = "V", .Name = "VEP", .Tint = KindColor(EvokedKind.Visual), .Text = "Visuell. Das Auge sieht ein Schachbrett, die Antwort entsteht in der Sehrinde am Hinterkopf. Geprüft wird die Sehbahn."},
                New ScenePoint With {.Key = EvokedKind.Auditory.ToString(), .Label = "A", .Name = "AEP", .Tint = KindColor(EvokedKind.Auditory), .Text = "Akustisch. Das Ohr hört Klicks, die Antwort entsteht im Hörnerv und im Hirnstamm. Geprüft wird die Hörbahn."},
                New ScenePoint With {.Key = EvokedKind.Somatosensory.ToString(), .Label = "S", .Name = "SEP", .Tint = KindColor(EvokedKind.Somatosensory), .Text = "Somatosensibel. Ein Nerv an Arm oder Bein wird elektrisch gereizt. Geprüft wird die Gefühlsbahn bis zur Hirnrinde."},
                New ScenePoint With {.Key = EvokedKind.Motor.ToString(), .Label = "M", .Name = "MEP", .Tint = KindColor(EvokedKind.Motor), .Text = "Motorisch. Eine Magnetspule reizt das Gehirn, die Antwort kommt vom Muskel. Geprüft wird die Bewegungsbahn."}}
        End Function

        Private Shared Function At(x As Single, y As Single) As PointF
            Return New PointF(x, y)
        End Function

        Protected Overrides Function Spots(key As String) As (Disc As PointF, Target As PointF)()
            Select Case key
                Case EvokedKind.Visual.ToString() : Return {(At(262, 92), At(238, 92))}
                Case EvokedKind.Auditory.ToString() : Return {(At(146, 128), At(88, 98))}
                Case EvokedKind.Somatosensory.ToString() : Return {(At(416, 176), At(393, 187))}
                Case Else : Return {(At(158, 20), At(126, 20))}
            End Select
        End Function

        Protected Overrides Sub DrawArt(g As Graphics)
            Dim before = g.Save()
            Using path = Theme.RoundRect(New RectangleF(-4, 0, PartWidth + 8, FieldHeight), 6), other = Theme.RoundRect(New RectangleF(PartWidth + 14, 0, FieldWidth - PartWidth - 14, FieldHeight), 6), b As New SolidBrush(EvokedArt.PanelBack)
                g.FillPath(b, path)
                g.FillPath(b, other)
                path.AddPath(other, False)
                g.SetClip(path, CombineMode.Intersect)
            End Using
            EvokedArt.DrawHeadSide(g)
            EvokedArt.DrawForwardArm(g, palmUp:=True)

            ' Reizgeräte: das gewählte kräftig, die anderen blass
            DrawMonitor(g)
            DrawHeadphone(g)
            EvokedArt.DrawStimulator(g, At(378, 206), At(398, 205), True, below:=False)
            Using path = Theme.RoundRect(New RectangleF(26, 14, 100, 11), 5), b As New SolidBrush(ColorTranslator.FromHtml("#3F5670"))
                g.FillPath(b, path)
            End Using

            Dim color = KindColor(_kind)
            For Each line In PathOf(_kind)
                SchemaArt.DrawLine(g, line, Drawing.Color.FromArgb(200, Drawing.Color.White), 5.5F)
                SchemaArt.DrawLine(g, line, color, 3)
            Next
            Dim target = {At(36, 74), At(66, 112), At(62, 45), At(414, 213)}(_kind)
            Using b As New SolidBrush(color)
                g.FillEllipse(b, target.X - 6, target.Y - 6, 12, 12)
                g.DrawEllipse(Pens.White, target.X - 6, target.Y - 6, 12, 12)
            End Using

            If _kind = EvokedKind.Motor Then DrawHand(g) Else DrawTop(g)
            g.Restore(before)
        End Sub

        Private Shared Function PathOf(kind As EvokedKind) As String()
            Select Case kind
                Case EvokedKind.Visual : Return {"M112 83 C98 80 86 76 74 74 C60 72 48 74 36 74"}
                Case EvokedKind.Auditory : Return {"M84 98 C78 104 72 108 66 112 C68 104 72 96 74 88"}
                Case EvokedKind.Somatosensory
                    Return {"M372 209 C350 214 330 214 312 215 C280 218 250 223 214 229 C176 235 140 233 112 227 C100 222 94 212 86 203 C76 194 66 186 52 180 C56 160 59 142 63 124 C66 112 70 104 73 96 C76 88 76 80 73 72 C70 62 66 54 62 45"}
                Case Else
                    Return {"M88 44 C86 56 82 66 78 76 C74 90 70 104 65 120 C60 140 58 160 54 178 C66 186 76 196 88 206 C96 218 104 225 116 228 C144 233 178 234 214 228 C250 222 280 218 312 216 C340 215 372 218 412 213"}
            End Select
        End Function

        Private Shared Sub DrawMonitor(g As Graphics)
            Using dark As New SolidBrush(Theme.HeaderBack), light As New SolidBrush(Color.White)
                g.FillRectangle(dark, 214, 56, 24, 56)
                g.FillRectangle(dark, 223, 112, 6, 12)
                g.FillRectangle(dark, 214, 124, 24, 4)
                For i = 0 To 2
                    For j = 0 To 6
                        If (i + j) Mod 2 = 0 Then g.FillRectangle(light, 217 + i * 6, 60 + j * 7, 6, 7)
                    Next
                Next
            End Using
        End Sub

        Private Shared Sub DrawHeadphone(g As Graphics)
            SchemaArt.DrawLine(g, "M82 86 C84 60 80 40 76 26", Theme.HeaderBack, 3)
            Using b As New SolidBrush(Theme.HeaderBack), ring As New Pen(Color.White, 1)
                g.FillEllipse(b, 73, 84, 16, 26)
                g.DrawEllipse(ring, 76, 88, 10, 18)
            End Using
        End Sub

        ''' <summary>Elektroden auf dem Kopf für das gewählte Verfahren.</summary>
        Private Sub DrawTop(g As Graphics)
            EvokedArt.DrawHeadTop(g)
            For Each e In ElectrodesOf(_kind)
                Dim color = If(e.Sign = "−", KindColor(_kind), Theme.TextMuted)
                Using b As New SolidBrush(color), sign As New Pen(Drawing.Color.White, 2.2F)
                    g.FillEllipse(b, e.At.X - 9, e.At.Y - 9, 18, 18)
                    g.DrawEllipse(Pens.White, e.At.X - 9, e.At.Y - 9, 18, 18)
                    g.DrawLine(sign, e.At.X - 4.5F, e.At.Y, e.At.X + 4.5F, e.At.Y)
                    If e.Sign = "+" Then g.DrawLine(sign, e.At.X, e.At.Y - 4.5F, e.At.X, e.At.Y + 4.5F)
                End Using
            Next
        End Sub

        Private Shared Function ElectrodesOf(kind As EvokedKind) As (Name As String, Sign As String, At As PointF)()
            Select Case kind
                Case EvokedKind.Visual : Return {("Oz", "−", EvokedArt.OnHead(0, 40)), ("Fz", "+", EvokedArt.OnHead(0, -20))}
                Case EvokedKind.Auditory : Return {("Mastoid", "−", EvokedArt.OnHead(48, 14)), ("Cz", "+", EvokedArt.OnHead(0, 0))}
                Case Else : Return {("CP3", "−", EvokedArt.OnHead(-20, 10)), ("Fz", "+", EvokedArt.OnHead(0, -20))}
            End Select
        End Function

        ''' <summary>Beim MEP liegen die Elektroden am Muskel: Handrücken in groß.</summary>
        Private Shared Sub DrawHand(g As Graphics)
            Dim state = g.Save()
            g.SetClip(New RectangleF(PartWidth + 14, 0, FieldWidth - PartWidth - 14, FieldHeight), CombineMode.Intersect)
            g.TranslateTransform(-26, 32)
            Dim hand = NerveDrawing.Create(NerveId.Radial, sensory:=True)
            g.TranslateTransform(548 - 440 * 1.02F, 0)
            g.ScaleTransform(1.02F, 1.02F)
            SchemaArt.FillShape(g, hand.Outline, SchemaArt.Skin, SchemaArt.SkinEdge, 1.6F)
            For Each line In hand.Details.Concat(hand.Nails)
                SchemaArt.DrawLine(g, line, SchemaArt.SkinLine, 1)
            Next
            SchemaArt.FillShape(g, "M510 40 C530 36 560 40 584 52 C588 58 580 62 568 60 C546 58 522 56 508 50 C504 46 506 42 510 40 Z", Color.FromArgb(120, 200, 90, 80), Color.FromArgb(150, 160, 60, 50), 1)
            For Each e In {(X:=544.0F, Y:=49.0F, Plus:=False), (X:=594.0F, Y:=56.0F, Plus:=True)}
                Using b As New SolidBrush(If(e.Plus, Theme.TextMuted, KindColor(EvokedKind.Motor))), sign As New Pen(Color.White, 2.2F)
                    g.FillEllipse(b, e.X - 9, e.Y - 9, 18, 18)
                    g.DrawEllipse(Pens.White, e.X - 9, e.Y - 9, 18, 18)
                    g.DrawLine(sign, e.X - 4.5F, e.Y, e.X + 4.5F, e.Y)
                    If e.Plus Then g.DrawLine(sign, e.X, e.Y - 4.5F, e.X, e.Y + 4.5F)
                End Using
            Next
            g.Restore(state)
        End Sub

        Protected Overrides Sub DrawTexts(g As Graphics)
            Dim color = KindColor(_kind)
            If HasRoomForText() Then
                Write(g, $"{Names(_kind)}: " & {"vom Auge zur Sehrinde", "vom Ohr durch den Hirnstamm", "vom Nerv zur Hirnrinde", "vom Gehirn zum Muskel"}(_kind), Theme.FontSmallBold, 252, 14, color)
                Write(g, {"Reiz: Schachbrett auf dem Monitor", "Reiz: Klicks im Kopfhörer", "Reiz: Strom an Hand oder Fuß", "Reiz: Magnetspule über dem Kopf"}(_kind), Theme.FontSmall, 252, 34, Theme.TextDark)
                Write(g, {"Antwort: Elektrode am Hinterkopf", "Antwort: Elektrode hinter dem Ohr", "Antwort: Elektroden am Kopf", "Antwort: Elektroden auf dem Muskel"}(_kind), Theme.FontSmall, 252, 52, Theme.TextDark)
            End If
            Write(g, If(_kind = EvokedKind.Motor, "Elektroden auf der Hand", "Elektroden von oben"), Theme.FontSmallBold, EvokedArt.TopX, 6, Theme.TextDark, centred:=True)
            If _kind = EvokedKind.Motor Then
                Write(g, "− Muskelbauch, + Sehne", Theme.FontSmall, EvokedArt.TopX, 224, Theme.TextMuted, centred:=True)
                Return
            End If
            For Each e In ElectrodesOf(_kind)
                Write(g, e.Name, Theme.FontSmallBold, e.At.X + If(_kind = EvokedKind.Auditory AndAlso e.Sign = "−", -58, 12), e.At.Y - 7, Theme.TextDark)
            Next
        End Sub

    End Class

End Namespace
