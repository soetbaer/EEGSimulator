Option Strict On

Imports System.Drawing
Imports System.Windows.Forms

Namespace UI

    ''' <summary>Anklickbarer Punkt in einem Bild der evozierten Potentiale, z. B. eine Elektrode.</summary>
    Public NotInheritable Class ScenePoint
        Public Property Key As String = ""
        ''' <summary>Kurze Beschriftung im Punkt; leer = <see cref="Key"/>.</summary>
        Public Property Label As String = ""
        Public Property Name As String = ""
        ''' <summary>Verstärkereingang: »−« aktiv, »+« Referenz, sonst leer.</summary>
        Public Property Sign As String = ""
        Public Property Text As String = ""
        ''' <summary>Eigene Farbe; leer = Farbe nach dem Schlüssel.</summary>
        Public Property Tint As Color = Color.Empty

        Public ReadOnly Property Caption As String
            Get
                Return If(Label = "", Key, Label)
            End Get
        End Property

        Public ReadOnly Property Color As Color
            Get
                Return If(Tint.IsEmpty, NerveSchemaView.PointColor(Key), Tint)
            End Get
        End Property
    End Class

    ''' <summary>Schaltflächen der Punkte unter einem Bild und die Erklärung des gewählten Punkts.</summary>
    Public Class PointBar
        Inherits Panel

        Private ReadOnly _buttons As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .WrapContents = False, .BackColor = Theme.Card}
        Private ReadOnly _text As New Label With {.Dock = DockStyle.Bottom, .Height = 40, .Font = Theme.FontSmall, .ForeColor = Theme.TextDark, .Padding = New Padding(0, 4, 0, 0)}
        Private _points As ScenePoint() = Array.Empty(Of ScenePoint)()

        Public Event PointSelected(key As String)

        Public Sub New()
            Dock = DockStyle.Bottom
            Height = 74
            BackColor = Theme.Card
            Controls.Add(_buttons)
            Controls.Add(_text)
            _buttons.BringToFront()
            AddHandler _buttons.Resize, Sub() FitButtons()
            AddHandler _buttons.HandleCreated, Sub() FitButtons()
            AddHandler _buttons.DpiChangedAfterParent, Sub() FitButtons()
            AddHandler _text.TextChanged, Sub() FitHeight()
            AddHandler Resize, Sub() FitHeight()
        End Sub

        Public Sub SetPoints(points As ScenePoint(), selected As String)
            If Not points.Select(Function(p) p.Key).SequenceEqual(_points.Select(Function(p) p.Key)) Then Rebuild(points)
            _points = points
            FitButtons()
            For i = 0 To points.Length - 1
                Dim b = DirectCast(_buttons.Controls(i), FlatButton), sel = points(i).Key = selected
                b.SetColors(If(sel, points(i).Color, Theme.Card), If(sel, Color.White, points(i).Color))
                b.FlatAppearance.BorderColor = If(sel, points(i).Color, Theme.TrackOff)
                b.AccessibleDescription = If(sel, "ausgewählt", "")
            Next
            Dim point = points.First(Function(p) p.Key = selected)
            Dim role = If(point.Sign = "−", "Aktive Elektrode ", If(point.Sign = "+", "Referenz ", ""))
            _text.Text = $"{role}{point.Name}{If(point.Sign = "", "", $" ({point.Sign})")}: {point.Text}"
        End Sub

        ''' <summary>
        ''' Passt die Höhe dem Text an. Ändert sie sich, während das Fenster gerade neu angeordnet wird, ordnet sich die
        ''' Karte danach noch einmal: Sonst bliebe das Bild auf den Schaltflächen liegen.
        ''' </summary>
        Private Sub FitHeight()
            Dim h = CInt(34 * DeviceDpi / 96.0F) + FitText(_text)
            If Height = h Then Return
            Height = h
            If IsHandleCreated Then BeginInvoke(Sub() Parent?.PerformLayout())
        End Sub

        ''' <summary>Zwei Zeilen hoch, in schmalen Fenstern so hoch wie der Text. Gibt die Höhe zurück.</summary>
        Public Shared Function FitText(label As Label) As Integer
            Dim sc = label.DeviceDpi / 96.0F
            Dim needed = label.GetPreferredSize(New Size(Math.Max(1, label.Width), 0)).Height
            Dim h = Math.Max(CInt(40 * sc), needed)
            If label.Height <> h Then label.Height = h
            Return h
        End Function

        Private Sub Rebuild(points As ScenePoint())
            _buttons.SuspendLayout()
            For Each old In _buttons.Controls.Cast(Of Control)().ToArray()
                old.Dispose()
            Next
            For Each p In points
                Dim key = p.Key
                Dim b As New FlatButton With {.Font = Theme.FontSmallBold, .Margin = New Padding(0, 2, 6, 0)}
                b.FlatAppearance.BorderSize = 1
                AddHandler b.Click, Sub() RaiseEvent PointSelected(key)
                _buttons.Controls.Add(b)
            Next
            _buttons.ResumeLayout()
        End Sub

        ''' <summary>Mit Namen, wenn alle nebeneinanderpassen, sonst nur mit Ziffer oder Buchstabe.</summary>
        Private Sub FitButtons()
            If _points.Length = 0 OrElse _buttons.Controls.Count <> _points.Length Then Return
            Dim sc = DeviceDpi / 96.0F
            Dim textOf = Function(p As ScenePoint, withName As Boolean) As String
                             Dim label = p.Caption & If(p.Sign = "", "", $" ({p.Sign})")
                             Return If(withName, $"{label}  {p.Name}", label)
                         End Function
            Dim widthOf = Function(text As String) TextRenderer.MeasureText(text, Theme.FontSmallBold.ForScreen(Me)).Width + CInt(14 * sc)
            Dim full = _points.Sum(Function(p) widthOf(textOf(p, True)) + 6 * sc) <= _buttons.ClientSize.Width
            For i = 0 To _points.Length - 1
                Dim b = _buttons.Controls(i), p = _points(i)
                b.Text = textOf(p, full)
                b.AccessibleName = $"{p.Caption}: {p.Name}{If(p.Sign = "", "", If(p.Sign = "+", ", Plus-Eingang", ", Minus-Eingang"))}"
                b.Size = New Size(Math.Max(CInt(40 * sc), widthOf(b.Text)), CInt(29 * sc))
            Next
        End Sub

    End Class

End Namespace
