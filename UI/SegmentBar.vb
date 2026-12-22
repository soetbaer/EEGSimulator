Option Strict On

Imports System.Drawing
Imports System.Windows.Forms

Namespace UI

    ''' <summary>
    ''' Umschalter aus gleich breiten Segmenten, von denen genau eines gewählt ist.
    ''' Kräftig (gefüllt) für Reiter und Moduswahl, dezent (weißes Feld) für eine Auswahl innerhalb eines Reiters.
    ''' </summary>
    Public Class SegmentBar
        Inherits TableLayoutPanel

        Private ReadOnly _buttons As New List(Of FlatButton)
        Private ReadOnly _subtle As Boolean
        Private _selected As Integer = -1

        ''' <summary>Der Benutzer hat ein Segment angeklickt.</summary>
        Public Event SegmentClicked(index As Integer)

        Public Sub New(names As String(), role As AccessibleRole, Optional subtle As Boolean = False)
            _subtle = subtle
            ColumnCount = names.Length
            RowCount = 1
            Margin = New Padding(0)
            Padding = New Padding(3)
            BackColor = Theme.AccentLight
            For i = 0 To names.Length - 1
                Dim idx = i
                ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F / names.Length))
                Dim b As New FlatButton With {.Text = names(i), .Font = Theme.FontSmallBold, .Dock = DockStyle.Fill,
                                              .Margin = New Padding(0), .AccessibleRole = role}
                AddHandler b.Click, Sub() RaiseEvent SegmentClicked(idx)
                _buttons.Add(b)
                Controls.Add(b, i, 0)
            Next
            SelectedIndex = 0
        End Sub

        ''' <summary>Heller Hintergrund mit abgerundeten Ecken; außen scheint die Fläche darunter durch.</summary>
        Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
            e.Graphics.Clear(If(Parent Is Nothing, BackColor, Parent.BackColor))
            e.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            e.Graphics.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
            Using path = Theme.RoundRect(New RectangleF(0, 0, Width, Height), 8 * DeviceDpi / 96.0F), b As New SolidBrush(BackColor)
                e.Graphics.FillPath(b, path)
            End Using
        End Sub

        ''' <summary>Blendet Segmente aus, die gerade nicht zur Wahl stehen; die übrigen teilen sich die Breite.</summary>
        Public Sub ShowSegments(ParamArray visible As Boolean())
            SuspendLayout()
            For i = 0 To _buttons.Count - 1
                _buttons(i).Visible = visible(i)
                ColumnStyles(i).SizeType = If(visible(i), SizeType.Percent, SizeType.Absolute)
                ColumnStyles(i).Width = If(visible(i), 100.0F, 0)
            Next
            ResumeLayout()
        End Sub

        Public Property SelectedIndex As Integer
            Get
                Return _selected
            End Get
            Set(value As Integer)
                _selected = value
                For i = 0 To _buttons.Count - 1
                    Dim b = _buttons(i)
                    If i = value Then
                        b.SetColors(If(_subtle, Theme.Card, Theme.Accent), If(_subtle, Theme.AccentDark, Color.White))
                        b.FlatAppearance.MouseOverBackColor = b.BackColor
                        b.AccessibleDescription = "ausgewählt"
                    Else
                        b.SetColors(Theme.AccentLight, Theme.AccentDark)
                        b.AccessibleDescription = ""
                    End If
                Next
            End Set
        End Property

    End Class

End Namespace
