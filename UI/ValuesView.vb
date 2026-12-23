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

        ''' <summary>Spaltenkanten: 40, 26 und 34 %. Passt ein Text so nicht hinein, richten sich die Breiten nach dem Inhalt.</summary>
        Private Function ColumnEdges(left As Single, total As Single, gap As Single) As Single()
            Dim need = {Headers(0), Headers(1), Headers(2)}.Select(Function(h) WidthOf(h, Theme.FontSmallBold.ForScreen(Me)) + gap).ToArray()
            For Each r In _rows
                need(0) = Math.Max(need(0), WidthOf(r.Name, Theme.FontSmall.ForScreen(Me)) + gap)
                need(1) = Math.Max(need(1), WidthOf(ValueText(r), Theme.FontSmallBold.ForScreen(Me)) + gap)
                need(2) = Math.Max(need(2), WidthOf(r.Limit, Theme.FontSmall.ForScreen(Me)) + gap)
            Next
            Dim widths = {total * 0.4F, total * 0.26F, total * 0.34F}
            If Enumerable.Range(0, 3).Any(Function(i) need(i) > widths(i)) Then
                ' wird es eng, rücken zuerst die Spalten zusammen
                If need.Sum() > total Then need = need.Select(Function(n) n - gap / 2).ToArray()
                Dim spare = total - need.Sum()
                ' zu wenig Platz für alles: jede Spalte gibt anteilig ab
                widths = need.Select(Function(n) If(spare >= 0, n + spare / 3, n * total / need.Sum())).ToArray()
            End If
            Return {left, left + widths(0), left + widths(0) + widths(1), left + total}
        End Function

        Private Shared Function WidthOf(text As String, font As Font) As Single
            Return TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.NoPadding).Width
        End Function

        Private Shared Function ValueText(r As MeasuredValue) As String
            Return r.Value & If(r.State = ValueState.Abnormal, "  auffällig", "")
        End Function

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            g.Clear(BackColor)
            Dim s = DeviceDpi / 96.0F
            Dim h = RowPixels() * s
            Dim left = 14 * s, total = Width - 2 * left
            Dim cols = ColumnEdges(left, total, 14 * s)
            Dim y = 6 * s
            Const Flags As TextFormatFlags = TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPadding
            Dim cell = Function(col As Integer) New Rectangle(CInt(cols(col)), CInt(y), CInt(cols(col + 1) - cols(col) - 6 * s), CInt(h))

            TextRenderer.DrawText(g, Headers(0), Theme.FontSmallBold.ForScreen(Me), cell(0), Theme.TextMuted, Flags)
            TextRenderer.DrawText(g, Headers(1), Theme.FontSmallBold.ForScreen(Me), cell(1), Theme.TextMuted, Flags)
            TextRenderer.DrawText(g, Headers(2), Theme.FontSmallBold.ForScreen(Me), cell(2), Theme.TextMuted, Flags)
            y += h
            For Each r In _rows
                Using p As New Pen(Theme.Border)
                    g.DrawLine(p, left, y, left + total, y)
                End Using
                Dim bad = (r.State = ValueState.Abnormal)
                TextRenderer.DrawText(g, r.Name, Theme.FontSmall.ForScreen(Me), cell(0), Theme.TextDark, Flags)
                TextRenderer.DrawText(g, ValueText(r), Theme.FontSmallBold.ForScreen(Me), cell(1), If(bad, Theme.WarnText, Theme.TextDark), Flags)
                TextRenderer.DrawText(g, r.Limit, Theme.FontSmall.ForScreen(Me), cell(2), Theme.TextMuted, Flags)
                y += h
            Next
            If _compact Then Return
            TextRenderer.DrawText(g, Footnote, Theme.FontSmall.ForScreen(Me),
                                  New Rectangle(CInt(left), CInt(y), CInt(total), CInt(h)), Theme.TextMuted, Flags)
        End Sub

    End Class

End Namespace
