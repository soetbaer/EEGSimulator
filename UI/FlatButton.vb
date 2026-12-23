Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Namespace UI

    ''' <summary>
    ''' Flache Schaltfläche mit abgerundeten Ecken im Stil der Anwendung. Zeigt bei Tastaturbedienung einen deutlichen
    ''' Fokusrahmen (der gepunktete Windows-Rahmen ist auf flachen, farbigen Flächen kaum zu sehen).
    ''' </summary>
    Public Class FlatButton
        Inherits Button

        Private _hover As Boolean
        Private _pressed As Boolean

        Public Sub New()
            FlatStyle = FlatStyle.Flat
            UseVisualStyleBackColor = False
            Cursor = Cursors.Hand
            TabStop = True
            FlatAppearance.BorderSize = 0
        End Sub

        ''' <summary>Färbt die Schaltfläche ein und setzt passende Farben für Maus darüber und gedrückt.</summary>
        Public Sub SetColors(back As Color, fore As Color)
            BackColor = back
            ForeColor = fore
            ' Kräftige Flächen werden dunkler statt heller, damit weiße Schrift darauf lesbar bleibt
            Dim light = back.GetBrightness()
            FlatAppearance.MouseOverBackColor = If(light > 0.6, Theme.Blend(back, Theme.Accent, 0.15),
                                                If(light < 0.25, Theme.Blend(back, Color.White, 0.15), Theme.Blend(back, Color.Black, 0.15)))
            FlatAppearance.MouseDownBackColor = Theme.Blend(back, Color.Black, If(light > 0.6, 0.12, 0.28))
        End Sub

        ''' <summary>Hauptaktion: gefüllt in der Akzentfarbe.</summary>
        Public Shared Function Primary(text As String) As FlatButton
            Dim b As New FlatButton With {.Text = text, .Font = Theme.FontBold, .Size = New Size(140, 36)}
            b.SetColors(Theme.Accent, Color.White)
            Return b
        End Function

        ''' <summary>Nebenaktion: hell getönt.</summary>
        Public Shared Function Secondary(text As String) As FlatButton
            Dim b As New FlatButton With {.Text = text, .Font = Theme.FontBold, .Size = New Size(140, 36)}
            b.SetColors(Theme.AccentLight, Theme.AccentDark)
            Return b
        End Function

        Protected Overrides Sub OnGotFocus(e As EventArgs)
            MyBase.OnGotFocus(e) : Invalidate()
        End Sub

        Protected Overrides Sub OnLostFocus(e As EventArgs)
            MyBase.OnLostFocus(e) : Invalidate()
        End Sub

        ' Der eingebaute gepunktete Rahmen wird durch den eigenen ersetzt
        Protected Overrides ReadOnly Property ShowFocusCues As Boolean
            Get
                Return False
            End Get
        End Property

        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            _hover = True : MyBase.OnMouseEnter(e) : Invalidate()
        End Sub

        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            _hover = False : MyBase.OnMouseLeave(e) : Invalidate()
        End Sub

        Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
            _pressed = (e.Button = MouseButtons.Left) : MyBase.OnMouseDown(e) : Invalidate()
        End Sub

        Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
            _pressed = False : MyBase.OnMouseUp(e) : Invalidate()
        End Sub

        ''' <summary>Zeichnet die Schaltfläche selbst, denn Windows kennt für flache Schaltflächen nur eckige Flächen.</summary>
        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            Dim sc = DeviceDpi / 96.0F
            Dim radius = Math.Min(8 * sc, Height * 0.22F)
            Dim fill = BackColor
            If Enabled AndAlso _pressed AndAlso _hover Then
                fill = FlatAppearance.MouseDownBackColor
            ElseIf Enabled AndAlso _hover Then
                fill = FlatAppearance.MouseOverBackColor
            End If
            If fill.IsEmpty Then fill = BackColor

            g.Clear(If(Parent Is Nothing, BackColor, Parent.BackColor))
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim line = FlatAppearance.BorderSize * sc
            ' mit Rand: Linie ganz innerhalb der Schaltfläche, sonst fehlt sie rechts und unten
            Dim area = If(line > 0, New RectangleF(line / 2 - 0.5F, line / 2 - 0.5F, Width - line, Height - line), New RectangleF(0, 0, Width, Height))
            g.PixelOffsetMode = If(line > 0, PixelOffsetMode.Default, PixelOffsetMode.HighQuality)
            Using path = Theme.RoundRect(area, radius), b As New SolidBrush(fill)
                g.FillPath(b, path)
                If line > 0 Then
                    Using p As New Pen(If(FlatAppearance.BorderColor.IsEmpty, ForeColor, FlatAppearance.BorderColor), line)
                        g.DrawPath(p, path)
                    End Using
                End If
            End Using

            DrawText(g, fill, sc)

            If Focused AndAlso MyBase.ShowFocusCues Then
                Dim w = 2 * sc
                ' auf dunklen Flächen weiß, auf hellen in der Akzentfarbe
                Dim col = If(BackColor.GetBrightness() < 0.55, Color.White, Theme.Accent)
                Dim ring As New RectangleF(w / 2 + 2 * sc, w / 2 + 2 * sc, Width - w - 4 * sc, Height - w - 4 * sc)
                Using p As New Pen(col, w), path = Theme.RoundRect(ring, Math.Max(2 * sc, radius - 3 * sc))
                    g.DrawPath(p, path)
                End Using
            End If
        End Sub

        Private Sub DrawText(g As Graphics, fill As Color, sc As Single)
            Dim left = (TextAlign = ContentAlignment.MiddleLeft)
            Dim flags = TextFormatFlags.WordBreak Or If(left, TextFormatFlags.Left, TextFormatFlags.HorizontalCenter)
            If Not UseMnemonic Then
                flags = flags Or TextFormatFlags.NoPrefix
            ElseIf Not ShowKeyboardCues Then
                flags = flags Or TextFormatFlags.HidePrefix
            End If
            Dim inset = CInt(If(left, 8, 3) * sc)
            Dim room As New Rectangle(Padding.Left + inset, Padding.Top, Math.Max(1, Width - Padding.Horizontal - 2 * inset), Math.Max(1, Height - Padding.Vertical))
            ' mehrzeiligen Text zentriert Windows nicht in der Höhe, deshalb erst messen
            Dim textHeight = TextRenderer.MeasureText(g, Text, Font, room.Size, flags).Height
            room.Y += Math.Max(0, (room.Height - textHeight) \ 2)
            TextRenderer.DrawText(g, Text, Font, room, If(Enabled, ForeColor, Theme.Blend(fill, ForeColor, 0.45)), flags)
        End Sub

    End Class

End Namespace
