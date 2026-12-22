Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Globalization

Namespace UI

    ''' <summary>Zeichenhelfer und Hautfarben, die sich die Schemata aller Bereiche teilen.</summary>
    Public Module SchemaArt

        Public ReadOnly Skin As Color = ColorTranslator.FromHtml("#F6E3D6")
        Public ReadOnly SkinEdge As Color = ColorTranslator.FromHtml("#C9A58D")
        Public ReadOnly SkinLine As Color = ColorTranslator.FromHtml("#D3AE97")

        Public Sub FillShape(g As Graphics, data As String, fill As Color, edge As Color, width As Single)
            Using path = ParsePath(data), b As New SolidBrush(fill), p As New Pen(edge, width) With {.LineJoin = LineJoin.Round}
                g.FillPath(b, path)
                g.DrawPath(p, path)
            End Using
        End Sub

        Public Sub DrawLine(g As Graphics, data As String, color As Color, width As Single)
            Using path = ParsePath(data), p As New Pen(color, width) With {.LineJoin = LineJoin.Round, .StartCap = LineCap.Round, .EndCap = LineCap.Round}
                g.DrawPath(p, path)
            End Using
        End Sub

        ''' <summary>Liest einen Umriss aus den Befehlen M, L, C und Z.</summary>
        Public Function ParsePath(data As String) As GraphicsPath
            Dim path As New GraphicsPath()
            Dim here As PointF
            For Each part In data.Replace("M", "|M").Replace("L", "|L").Replace("C", "|C").Replace("Z", "|Z").Split("|"c, StringSplitOptions.RemoveEmptyEntries)
                Dim v = part.Substring(1).Split(" "c, StringSplitOptions.RemoveEmptyEntries).Select(Function(t) Single.Parse(t, CultureInfo.InvariantCulture)).ToArray()
                Select Case part(0)
                    Case "M"c
                        path.StartFigure()
                        here = New PointF(v(0), v(1))
                    Case "L"c
                        path.AddLine(here, New PointF(v(0), v(1)))
                        here = New PointF(v(0), v(1))
                    Case "C"c
                        path.AddBezier(here, New PointF(v(0), v(1)), New PointF(v(2), v(3)), New PointF(v(4), v(5)))
                        here = New PointF(v(4), v(5))
                    Case Else
                        path.CloseFigure()
                End Select
            Next
            Return path
        End Function

    End Module

End Namespace
