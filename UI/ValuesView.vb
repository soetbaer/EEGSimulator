Option Strict On

Imports System.Drawing
Imports System.Windows.Forms
Imports NeuroSim.Training

Namespace UI

    ''' <summary>Tabelle der Messwerte mit Grenzwert. Auffälliges ist rot und zusätzlich beschriftet.</summary>
    Public Class ValuesView
        Inherits Control

        Private _compact As Boolean

        ''' <summary>Für niedrige Fenster: engere Zeilen, keine Fußnote.</summary>
        Public Property Compact As Boolean
            Get
                Return _compact
            End Get
            Set(value As Boolean)
                If value = _compact Then Return
                _compact = value
                Invalidate()
            End Set
        End Property

        ''' <summary>Überschriften der drei Spalten.</summary>
        Public Property Headers As String() = {"Messwert", "Gemessen", "Grenzwert (Beispiel)"}
        Public Property Footnote As String = "Leitlinie: DGKN oder AWMF mit DGKN. Im Alltag gelten die Grenzwerte des eigenen Labors."

        Private _rows As New List(Of MeasuredValue)

        Public ReadOnly Property RowCount As Integer
            Get
                Return _rows.Count
            End Get
        End Property

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.UserPaint Or ControlStyles.ResizeRedraw, True)
            BackColor = Theme.Card
            TabStop = False
        End Sub

        Private Function RowPixels() As Integer
            Return If(_compact, 19, 24)
        End Function

        ''' <summary>Höhe (bei 96 dpi) für Kopfzeile, die Werte und die Fußnote.</summary>
        Public Function HeightFor(rowCount As Integer) As Integer
            Return 8 + RowPixels() * (rowCount + If(_compact, 1, 2))
        End Function

        Public Sub SetRows(rows As List(Of MeasuredValue))
            _rows = rows
            AccessibleDescription = String.Join("; ", rows.Select(Function(r) $"{r.Name}: {r.Value}{If(r.State = ValueState.Abnormal, " (auffällig)", "")}, {Headers(2)} {r.Limit}"))
            Invalidate()
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            g.Clear(BackColor)
            Dim s = DeviceDpi / 96.0F
            Dim h = RowPixels() * s
            Dim left = 14 * s, total = Width - 2 * left
            Dim cols = {left, left + total * 0.4F, left + total * 0.66F, left + total}
            Dim y = 6 * s
            Const Flags As TextFormatFlags = TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPadding
            Dim cell = Function(col As Integer) New Rectangle(CInt(cols(col)), CInt(y), CInt(cols(col + 1) - cols(col) - 6 * s), CInt(h))

            TextRenderer.DrawText(g, Headers(0), Theme.FontSmallBold, cell(0), Theme.TextMuted, Flags)
            TextRenderer.DrawText(g, Headers(1), Theme.FontSmallBold, cell(1), Theme.TextMuted, Flags)
            TextRenderer.DrawText(g, Headers(2), Theme.FontSmallBold, cell(2), Theme.TextMuted, Flags)
            y += h
            For Each r In _rows
                Using p As New Pen(Theme.Border)
                    g.DrawLine(p, left, y, left + total, y)
                End Using
                Dim bad = (r.State = ValueState.Abnormal)
                TextRenderer.DrawText(g, r.Name, Theme.FontSmall, cell(0), Theme.TextDark, Flags)
                TextRenderer.DrawText(g, r.Value & If(bad, "  auffällig", ""), Theme.FontSmallBold, cell(1), If(bad, Theme.WarnText, Theme.TextDark), Flags)
                TextRenderer.DrawText(g, r.Limit, Theme.FontSmall, cell(2), Theme.TextMuted, Flags)
                y += h
            Next
            If _compact Then Return
            TextRenderer.DrawText(g, Footnote, Theme.FontSmall,
                                  New Rectangle(CInt(left), CInt(y), CInt(total), CInt(h)), Theme.TextMuted, Flags)
        End Sub

    End Class

End Namespace
