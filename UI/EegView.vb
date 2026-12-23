Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports NeuroSim.Simulation

Namespace UI

    ''' <summary>Zeichnet die EEG-Kurven wie auf einem EEG-Monitor (mit Sekundenraster und Eichbalken).</summary>
    Public Class EegView
        Inherits Control

        Public Event ChannelClicked As EventHandler(Of Integer)
        ''' <summary>Klick auf die EKG-Kurve: +1 = größer zeichnen, −1 = kleiner zeichnen.</summary>
        Public Event EcgAmplitudeClicked As EventHandler(Of Integer)

        Private _raw As Double()()
        Private _filtered As Double()()
        Private _channels As IList(Of Derivation) = Array.Empty(Of Derivation)()
        Private _peaks As IReadOnlyList(Of Integer)
        Private _fs As Double = 500
        Private _markers As IReadOnlyList(Of EegMarker) = Array.Empty(Of EegMarker)()
        Private _trains As IReadOnlyList(Of StimTrain) = Array.Empty(Of StimTrain)()

        Public Property Sensitivity As Double = 7          ' µV/mm
        Public Property WindowSeconds As Double = 10
        Public Property StartSeconds As Double
        Public Property ShowRaw As Boolean
        Public Property ShowRemoved As Boolean
        Private _selectedChannel As Integer
        Private _ecgSensitivity As Double = 70

        Public Property SelectedChannel As Integer
            Get
                Return _selectedChannel
            End Get
            Set(value As Integer)
                If value = _selectedChannel Then Return
                _selectedChannel = value
                Touch()
            End Set
        End Property

        ''' <summary>Empfindlichkeit des EKG-Kanals in µV/mm – unabhängig von der Amplitude der EEG-Kanäle.</summary>
        Public Property EcgSensitivity As Double
            Get
                Return _ecgSensitivity
            End Get
            Set(value As Double)
                If value = _ecgSensitivity Then Return
                _ecgSensitivity = value
                Touch()
            End Set
        End Property

        ' ---- Zwischenspeicher: Hintergrund und fertig gezeichnete Seiten ----
        ' Beim Abspielen ändert sich nur die Lage der Schreiblinie. Hintergrund und Kurven werden deshalb
        ' einmal in Bilder gezeichnet und danach nur noch zusammengesetzt – das hält die Bewegung flüssig.
        Private _version As Integer
        Private _back As Bitmap
        Private _backVersion As Integer = -1

        Private NotInheritable Class PageLayer
            Public Bmp As Bitmap
            Public Origin As Double
            Public Version As Integer
        End Class
        Private ReadOnly _pages As New List(Of PageLayer)

        ''' <summary>Daten oder Einstellungen haben sich geändert: Zwischenspeicher verwerfen und neu zeichnen.</summary>
        Private Sub Touch()
            _version += 1
            Invalidate()
        End Sub

        ' ---- Schreiblinie (wie am EEG-Gerät): die Seite steht, eine Linie läuft von links nach rechts
        '      und schreibt die neue Kurve über die alte Seite ----
        ''' <summary>Schreiblinien-Darstellung aktiv (sonst: stehende Seite ab StartSeconds).</summary>
        Public Property SweepActive As Boolean
        ''' <summary>Beginn der Seite, die gerade geschrieben wird (s).</summary>
        Public Property PageStart As Double
        ''' <summary>Beginn der vorherigen Seite, die rechts der Schreiblinie noch steht (s); NaN = keine.</summary>
        Public Property OldPageStart As Double = Double.NaN
        ''' <summary>Position der Schreiblinie innerhalb der Seite (s).</summary>
        Public Property SweepPos As Double
        ''' <summary>Lücke vor der Schreiblinie, in der die alte Kurve schon gelöscht ist (s).</summary>
        Private Const SweepGap As Double = 0.1

        ''' <summary>Ein Kurvenabschnitt: Zeit "From" bis "To", gezeichnet relativ zum Seitenanfang "Origin".</summary>
        Private Structure Segment
            Public Origin As Double
            Public From As Double
            Public [To] As Double
        End Structure

        ''' <summary>Zeile des EKG-Kanals oder −1.</summary>
        Private Function EcgRow() As Integer
            For c = 0 To _channels.Count - 1
                If _channels(c).Kind = ChannelKind.Ecg Then Return c
            Next
            Return -1
        End Function

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or
                     ControlStyles.UserPaint Or ControlStyles.ResizeRedraw Or ControlStyles.Selectable, True)
            TabStop = True
            BackColor = Theme.Paper
        End Sub

        ''' <summary>Kanäle in der Reihenfolge der Verschaltung (von oben nach unten) mit Roh- und gefiltertem Signal.</summary>
        Public Sub SetData(channels As IList(Of Derivation), raw As Double()(), filtered As Double()(), fs As Double, peaks As IReadOnlyList(Of Integer))
            _channels = channels : _raw = raw : _filtered = filtered : _fs = fs : _peaks = peaks
            Touch()
        End Sub

        ''' <summary>Beschriftungen (z. B. »Augen auf«, »HV Beginn«) und Blitzserien der Fotostimulation.</summary>
        Public Sub SetEvents(markers As IReadOnlyList(Of EegMarker), trains As IReadOnlyList(Of StimTrain))
            _markers = If(markers, Array.Empty(Of EegMarker)())
            _trains = If(trains, Array.Empty(Of StimTrain)())
            Touch()
        End Sub

        Private ReadOnly Property Sc As Single
            Get
                Return DeviceDpi / 96.0F
            End Get
        End Property

        Private Function PlotRect() As RectangleF
            Dim lw = 96 * Sc
            ' oben ein eigener Streifen für die Legende, damit sie keine Kurven verdeckt
            Return New RectangleF(lw, 28 * Sc, Width - lw - 78 * Sc, Height - 28 * Sc - 24 * Sc)
        End Function

        Private Function RowAt(y As Integer) As Integer
            If _filtered Is Nothing Then Return -1
            Dim plot = PlotRect()
            Dim row = CInt(Math.Floor((y - plot.Top) / (plot.Height / _filtered.Length)))
            Return If(row >= 0 AndAlso row < _filtered.Length, row, -1)
        End Function

        ''' <summary>Liegt der Punkt auf der EKG-Kurve (nicht auf dem Kanalnamen)?</summary>
        Private Function IsOnEcgTrace(p As Point) As Boolean
            Dim row = RowAt(p.Y)
            Return row >= 0 AndAlso _channels(row).Kind = ChannelKind.Ecg AndAlso p.X >= PlotRect().Left AndAlso p.X <= PlotRect().Right
        End Function

        Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
            MyBase.OnMouseMove(e)
            Cursor = If(e.X < PlotRect().Left OrElse IsOnEcgTrace(e.Location), Cursors.Hand, Cursors.Default)
        End Sub

        Protected Overrides Sub OnMouseClick(e As MouseEventArgs)
            MyBase.OnMouseClick(e)
            Focus()
            Dim row = RowAt(e.Y)
            If row < 0 Then Return
            If IsOnEcgTrace(e.Location) Then
                ' Linksklick: EKG größer, Rechtsklick: kleiner
                RaiseEvent EcgAmplitudeClicked(Me, If(e.Button = MouseButtons.Right, -1, 1))
            ElseIf e.Button = MouseButtons.Left Then
                RaiseEvent ChannelClicked(Me, row)
            End If
        End Sub

        ''' <summary>Pfeil auf und ab wählen den Kanal, sie sollen nicht den Fokus weiterschieben.</summary>
        Protected Overrides Function IsInputKey(keyData As Keys) As Boolean
            Return keyData = Keys.Up OrElse keyData = Keys.Down OrElse MyBase.IsInputKey(keyData)
        End Function

        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            MyBase.OnKeyDown(e)
            If _filtered Is Nothing OrElse (e.KeyCode <> Keys.Up AndAlso e.KeyCode <> Keys.Down) Then Return
            Dim row = SelectedChannel + If(e.KeyCode = Keys.Down, 1, -1)
            If row >= 0 AndAlso row < _filtered.Length Then RaiseEvent ChannelClicked(Me, row)
            e.Handled = True
        End Sub

        Protected Overrides Sub OnGotFocus(e As EventArgs)
            MyBase.OnGotFocus(e) : Invalidate()
        End Sub

        Protected Overrides Sub OnLostFocus(e As EventArgs)
            MyBase.OnLostFocus(e) : Invalidate()
        End Sub

        ''' <summary>Rahmen um den Namen des gewählten Kanals, solange die Kurven den Fokus haben.</summary>
        Private Sub DrawFocus(g As Graphics, plot As RectangleF)
            If Not Focused OrElse SelectedChannel < 0 OrElse SelectedChannel >= _filtered.Length Then Return
            Dim rowH = plot.Height / _filtered.Length
            Dim r As New RectangleF(3 * Sc, plot.Top + rowH * SelectedChannel + 2 * Sc, plot.Left - 6 * Sc, rowH - 4 * Sc)
            Using p As New Pen(Theme.Accent, 2 * Sc), path = Theme.RoundRect(r, 4 * Sc)
                g.DrawPath(p, path)
            End Using
        End Sub

        Protected Overrides Sub OnResize(e As EventArgs)
            _version += 1
            MyBase.OnResize(e)
        End Sub

        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing Then
                If _back IsNot Nothing Then _back.Dispose()
                For Each pg In _pages : pg.Bmp.Dispose() : Next
                _pages.Clear()
            End If
            MyBase.Dispose(disposing)
        End Sub

        Private Function SubLabelOf(ch As Derivation) As String
            If ch.Kind = ChannelKind.Ecg Then Return $"{EcgSensitivity:0} µV/mm"
            Return ch.SubLabel
        End Function

        ''' <summary>Bildpunkte je µV für einen Kanal. Das EKG hat eine eigene Empfindlichkeit.</summary>
        Private Function PixelsPerMicrovolt(ch As Derivation) As Single
            Dim pxPerMm = DeviceDpi / 25.4F
            If ch.Kind = ChannelKind.Ecg Then Return pxPerMm / CSng(EcgSensitivity)
            Return pxPerMm / CSng(Sensitivity) / CSng(ch.ScaleDivisor)
        End Function

        ''' <summary>Hintergrund ohne Schrift: Papier, Kanalspalte, markierter Kanal, Raster.</summary>
        Private Function Background() As Bitmap
            If _back IsNot Nothing AndAlso _backVersion = _version AndAlso _back.Size = Size Then Return _back
            If _back IsNot Nothing Then _back.Dispose()
            _back = New Bitmap(Math.Max(1, Width), Math.Max(1, Height), Imaging.PixelFormat.Format32bppRgb)
            _backVersion = _version
            Using g = Graphics.FromImage(_back)
                g.Clear(Theme.Paper)
                Dim plot = PlotRect()
                Dim nCh = _filtered.Length
                Dim rowH = plot.Height / nCh
                Dim secPx = plot.Width / CSng(WindowSeconds)

                ' Kanal-Spalte
                Using b As New SolidBrush(Theme.LabelColumn)
                    g.FillRectangle(b, 0, 0, plot.Left, Height)
                End Using
                If SelectedChannel >= 0 AndAlso SelectedChannel < nCh Then
                    Using b As New SolidBrush(Theme.Selected)
                        g.FillRectangle(b, 0, plot.Top + rowH * SelectedChannel, Width, rowH)
                    End Using
                End If

                ' Raster: 0,2 s fein, 1 s kräftig (die Seiten beginnen immer auf vollen Sekunden)
                Using pMinor As New Pen(Theme.GridMinor, 1), pMajor As New Pen(Theme.GridMajor, 1)
                    For k = 0 To CInt(Math.Round(WindowSeconds * 5))
                        Dim x = plot.Left + CSng(k / 5.0 * secPx)
                        g.DrawLine(If(k Mod 5 = 0, pMajor, pMinor), x, plot.Top, x, plot.Bottom)
                    Next
                    For c = 1 To nCh - 1
                        Dim y = plot.Top + rowH * c
                        g.DrawLine(pMinor, 0, y, Width, y)
                    Next
                End Using

                Using pLine As New Pen(Theme.Border, 1)
                    g.DrawLine(pLine, plot.Left, 0, plot.Left, Height)
                End Using

            End Using
            Return _back
        End Function

        ''' <summary>
        ''' Beschriftung: Kanalnamen, Eichbalken, Legende. Sie wird bei jedem Zeichnen direkt auf den Bildschirm
        ''' geschrieben – in ein zwischengespeichertes Bild gezeichnete Schrift verliert die Kantenglättung.
        ''' </summary>
        Private Sub DrawLabels(g As Graphics, plot As RectangleF)
            Dim nCh = _filtered.Length
            Dim rowH = plot.Height / nCh
            ' Kanalnamen (bei vielen Kanälen kleinere Schrift, zweite Zeile nur wenn Platz ist)
            Dim nameFont = If(rowH < 26 * Sc, Theme.FontSmallBold.ForScreen(Me), Theme.FontChannel.ForScreen(Me))
            Dim h1 = TextRenderer.MeasureText("X", nameFont).Height
            Dim h2 = TextRenderer.MeasureText("X", Theme.FontSmall.ForScreen(Me)).Height
            For c = 0 To nCh - 1
                Dim r As New Rectangle(CInt(10 * Sc), CInt(plot.Top + rowH * c), CInt(plot.Left - 14 * Sc), CInt(rowH))
                Dim ch = _channels(c)
                Dim col = If(c = SelectedChannel, Theme.AccentDark, Theme.TextDark)
                Dim subText = SubLabelOf(ch)
                If subText <> "" AndAlso rowH >= h1 + h2 Then
                    Dim y0 = r.Y + (r.Height - h1 - h2) \ 2
                    TextRenderer.DrawText(g, ch.Label, nameFont, New Point(r.X, y0), col)
                    TextRenderer.DrawText(g, subText, Theme.FontSmall.ForScreen(Me), New Point(r.X, y0 + h1), Theme.TextMuted)
                Else
                    TextRenderer.DrawText(g, ch.Label, nameFont, r, col, TextFormatFlags.VerticalCenter Or TextFormatFlags.Left)
                End If
            Next
            Dim oldMode = g.SmoothingMode
            g.SmoothingMode = SmoothingMode.AntiAlias
            DrawFocus(g, plot)
            DrawCalibration(g, plot, DeviceDpi / 25.4F)
            DrawLegend(g, plot)
            g.SmoothingMode = oldMode
        End Sub

        ''' <summary>Kurven einer ganzen Seite ab "origin" auf durchsichtigem Grund.</summary>
        Private Function Page(origin As Double) As Bitmap
            _pages.RemoveAll(Function(pg)
                                 Dim stale = pg.Version <> _version OrElse pg.Bmp.Size <> Size
                                 If stale Then pg.Bmp.Dispose()
                                 Return stale
                             End Function)
            Dim hit = _pages.Find(Function(pg) pg.Origin = origin)
            If hit IsNot Nothing Then Return hit.Bmp
            ' höchstens zwei Seiten merken: die, die geschrieben wird, und die alte daneben
            While _pages.Count >= 2
                _pages(0).Bmp.Dispose()
                _pages.RemoveAt(0)
            End While

            Dim bmp As New Bitmap(Math.Max(1, Width), Math.Max(1, Height), Imaging.PixelFormat.Format32bppPArgb)
            Using g = Graphics.FromImage(bmp)
                g.Clear(Color.Transparent)
                g.SmoothingMode = SmoothingMode.AntiAlias
                Dim plot = PlotRect()
                Dim nCh = _filtered.Length
                Dim rowH = plot.Height / nCh
                Dim secPx = plot.Width / CSng(WindowSeconds)
                Dim seg As New Segment With {.Origin = origin, .From = origin, .To = origin + WindowSeconds}
                g.SetClip(New RectangleF(plot.Left + 1, plot.Top, plot.Width, plot.Height))
                DrawEventBands(g, plot, seg)
                Using pRaw As New Pen(Theme.TraceRaw, 1.4F * Sc),
                      pTrace As New Pen(Theme.Trace, 1.15F * Sc),
                      pRem As New Pen(Color.FromArgb(215, Theme.Removed), 1.15F * Sc)
                    pRaw.LineJoin = LineJoin.Round : pTrace.LineJoin = LineJoin.Round : pRem.LineJoin = LineJoin.Round
                    For c = 0 To nCh - 1
                        Dim cy = plot.Top + rowH * (c + 0.5F)
                        Dim pxPerUv = PixelsPerMicrovolt(_channels(c))
                        If ShowRaw Then DrawTrace(g, _raw(c), Nothing, plot, cy, pxPerUv, pRaw, seg)
                        DrawTrace(g, _filtered(c), Nothing, plot, cy, pxPerUv, pTrace, seg)
                        If ShowRemoved Then DrawTrace(g, _raw(c), _filtered(c), plot, cy, pxPerUv, pRem, seg)
                    Next
                End Using

                ' erkannte Herzschläge (EKG-Filter)
                Dim ecgRowIndex = EcgRow()
                If _peaks IsNot Nothing AndAlso ecgRowIndex >= 0 Then
                    Using b As New SolidBrush(Theme.ColEcg)
                        Dim yTop = plot.Top + rowH * ecgRowIndex + 3 * Sc
                        Dim t5 = 5 * Sc
                        For Each p In _peaks
                            Dim t = p / _fs
                            If t < seg.From OrElse t > seg.To Then Continue For
                            Dim x = plot.Left + CSng((t - origin) * secPx)
                            g.FillPolygon(b, {New PointF(x - t5, yTop), New PointF(x + t5, yTop), New PointF(x, yTop + t5 * 1.4F)})
                        Next
                    End Using
                End If
            End Using
            _pages.Add(New PageLayer With {.Bmp = bmp, .Origin = origin, .Version = _version})
            Return bmp
        End Function

        ''' <summary>
        ''' Blitzserien als gelber Streifen mit einem Strich je Blitz (bei sehr schnellen Serien nur der Streifen),
        ''' Beschriftungen als senkrechte gestrichelte Linie. Die Schrift dazu zeichnet DrawEventLabels.
        ''' </summary>
        Private Sub DrawEventBands(g As Graphics, plot As RectangleF, seg As Segment)
            Dim secPx = plot.Width / CSng(WindowSeconds)
            Dim xOf = Function(t As Double) plot.Left + CSng((t - seg.Origin) * secPx)
            Using band As New SolidBrush(Theme.StimBand), tick As New Pen(Theme.StimTick, 1.2F * Sc)
                For Each tr In _trains
                    If tr.Stop <= seg.From OrElse tr.Start >= seg.To Then Continue For
                    Dim x0 = xOf(Math.Max(tr.Start, seg.From)), x1 = xOf(Math.Min(tr.Stop, seg.To))
                    g.FillRectangle(band, x0, plot.Top, x1 - x0, plot.Height)
                    If tr.Hz <= 25 Then
                        For Each f In tr.Flashes()
                            If f < seg.From OrElse f > seg.To Then Continue For
                            Dim x = xOf(f)
                            g.DrawLine(tick, x, plot.Top, x, plot.Top + 7 * Sc)
                        Next
                    Else
                        g.FillRectangle(Brushes.Goldenrod, x0, plot.Top, x1 - x0, 3 * Sc)
                    End If
                Next
            End Using
            Using p As New Pen(Color.FromArgb(170, Theme.MarkerLine), 1.2F * Sc) With {.DashStyle = DashStyle.Dash}
                For Each m In _markers
                    If m.Time < seg.From OrElse m.Time > seg.To Then Continue For
                    Dim x = xOf(m.Time)
                    g.DrawLine(p, x, plot.Top, x, plot.Bottom)
                Next
            End Using
        End Sub

        ''' <summary>Schrift zu Blitzserien (»FS 10 Hz«) und Beschriftungen zwischen zwei Stellen der Seite (s ab Seitenanfang).</summary>
        Private Sub DrawEventLabels(g As Graphics, plot As RectangleF, origin As Double, fromSec As Double, toSec As Double)
            If _trains.Count = 0 AndAlso _markers.Count = 0 Then Return
            Dim secPx = plot.Width / CSng(WindowSeconds)
            Dim items As New List(Of (Double, String, Color))
            For Each tr In _trains
                items.Add((tr.Start, $"FS {tr.Hz.ToString("0", Training.FilterText.De)} Hz", Theme.StimTick))
            Next
            For Each m In _markers
                items.Add((m.Time, m.Text, Theme.MarkerLine))
            Next
            Dim legendX = LegendLeft(plot)
            For Each it In items
                Dim rel = it.Item1 - origin
                If rel < fromSec - 0.000001 OrElse rel > toSec + 0.000001 OrElse rel > WindowSeconds Then Continue For
                Dim x = plot.Left + CSng(rel * secPx)
                Dim sz = TextRenderer.MeasureText(it.Item2, Theme.FontSmallBold.ForScreen(Me))
                Dim r As New Rectangle(CInt(x), 0, sz.Width + CInt(6 * Sc), sz.Height + CInt(2 * Sc))
                ' im Streifen über den Kurven, damit nichts verdeckt wird; nur wenn dort die Legende steht, knapp darunter
                r.Y = CInt((plot.Top - r.Height) / 2)
                If r.Right > legendX - 4 * Sc Then r.Y = CInt(plot.Top + 9 * Sc)
                If r.Right > plot.Right Then r.X = CInt(plot.Right) - r.Width
                Using b As New SolidBrush(Color.FromArgb(235, Color.White)), pen As New Pen(it.Item3)
                    g.FillRectangle(b, r)
                    g.DrawRectangle(pen, r)
                End Using
                TextRenderer.DrawText(g, it.Item2, Theme.FontSmallBold.ForScreen(Me), r, it.Item3, TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
            Next
        End Sub

        ''' <summary>Zeitachse: Sekundenangaben einer Seite zwischen zwei Stellen der Seite (in s ab Seitenanfang).</summary>
        Private Sub DrawTimeLabels(g As Graphics, plot As RectangleF, origin As Double, fromSec As Double, toSec As Double)
            Dim secPx = plot.Width / CSng(WindowSeconds)
            Dim dataEnd = _filtered(0).Length / _fs
            For k = 0 To CInt(Math.Round(WindowSeconds))
                If k < fromSec - 0.000001 OrElse k > toSec + 0.000001 Then Continue For
                Dim t = origin + k
                ' hinter dem Ende der Aufnahme (letzte, nur teilweise gefüllte Seite) keine Zeitangabe
                If t > dataEnd + 0.000001 Then Continue For
                Dim lbl = $"{CInt(Math.Round(t))} s"
                Dim x = plot.Left + CSng(k * secPx)
                Dim sz = TextRenderer.MeasureText(lbl, Theme.FontSmall.ForScreen(Me))
                TextRenderer.DrawText(g, lbl, Theme.FontSmall.ForScreen(Me), New Point(CInt(x - sz.Width / 2), CInt(plot.Bottom + 4 * Sc)), Theme.TextMuted)
            Next
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            If _filtered Is Nothing Then
                g.Clear(Theme.Paper)
                Return
            End If
            Dim plot = PlotRect()
            If plot.Width < 40 OrElse plot.Height < 40 Then
                g.Clear(Theme.Paper)
                Return
            End If
            Dim secPx = plot.Width / CSng(WindowSeconds)

            g.DrawImageUnscaled(Background(), 0, 0)
            DrawLabels(g, plot)

            If Not SweepActive Then
                g.DrawImageUnscaled(Page(StartSeconds), 0, 0)
                DrawTimeLabels(g, plot, StartSeconds, 0, WindowSeconds)
                DrawEventLabels(g, plot, StartSeconds, 0, WindowSeconds)
                Return
            End If

            ' Schreiblinie: links von ihr die neue Seite, rechts (nach einer kleinen Lücke) noch die alte
            Dim sx = plot.Left + CSng(SweepPos * secPx)
            Dim oldClip = g.Clip
            g.SetClip(New RectangleF(plot.Left, plot.Top, Math.Max(0, sx - plot.Left), plot.Height))
            g.DrawImageUnscaled(Page(PageStart), 0, 0)
            Dim hasOld = Not Double.IsNaN(OldPageStart) AndAlso SweepPos + SweepGap < WindowSeconds
            If hasOld Then
                Dim gx = plot.Left + CSng((SweepPos + SweepGap) * secPx)
                g.SetClip(New RectangleF(gx, plot.Top, Math.Max(0, plot.Right - gx + 1), plot.Height))
                g.DrawImageUnscaled(Page(OldPageStart), 0, 0)
            End If
            g.Clip = oldClip

            DrawTimeLabels(g, plot, PageStart, 0, SweepPos)
            DrawEventLabels(g, plot, PageStart, 0, SweepPos)
            If Not Double.IsNaN(OldPageStart) Then
                DrawTimeLabels(g, plot, OldPageStart, SweepPos + 0.000002, WindowSeconds)
                DrawEventLabels(g, plot, OldPageStart, SweepPos + SweepGap, WindowSeconds)
            End If

            g.SmoothingMode = SmoothingMode.AntiAlias
            Using glow As New Pen(Color.FromArgb(45, Theme.Accent), 7 * Sc), pen As New Pen(Theme.Accent, 2 * Sc)
                g.DrawLine(glow, sx, plot.Top, sx, plot.Bottom)
                g.DrawLine(pen, sx, plot.Top, sx, plot.Bottom)
            End Using
        End Sub

        ''' <summary>Zeichnet eine Kurve; bei mehr Abtastwerten als Pixeln mit Min/Max-Verdichtung.</summary>
        Private Sub DrawTrace(g As Graphics, a As Double(), b As Double(), plot As RectangleF, cy As Single, pxPerUv As Single, pen As Pen, seg As Segment)
            Dim n = a.Length
            Dim secPx = plot.Width / WindowSeconds
            If seg.To <= seg.From Then Return
            Dim i0 = Math.Max(0, CInt(Math.Floor(seg.From * _fs)))
            Dim i1 = Math.Min(n - 1, CInt(Math.Floor(seg.To * _fs)))
            If i1 <= i0 Then Return
            Dim limit = plot.Height * 3
            Dim yOf = Function(idx As Integer) As Single
                          Dim v = a(idx)
                          If b IsNot Nothing Then v -= b(idx)
                          Dim y = cy + CSng(v) * pxPerUv      ' EEG-Konvention: negativ nach oben
                          Return Math.Max(-limit, Math.Min(limit + plot.Bottom, y))
                      End Function
            Dim xOf = Function(idx As Integer) As Single
                          Return plot.Left + CSng((idx / _fs - seg.Origin) * secPx)
                      End Function

            Dim xStart = xOf(i0)
            Dim cols = Math.Max(1, CInt(Math.Ceiling(xOf(i1) - xStart)))
            Dim samplesPerPx = (i1 - i0) / CDbl(cols)
            Dim pts As New List(Of PointF)(cols * 2 + 4)
            If samplesPerPx <= 2.0 Then
                For i = i0 To i1
                    pts.Add(New PointF(xOf(i), yOf(i)))
                Next
            Else
                Dim idx = i0
                For col = 0 To cols - 1
                    Dim lastIdx = Math.Min(i1, i0 + CInt((col + 1) * samplesPerPx))
                    If lastIdx < idx Then Continue For
                    Dim minI = idx, maxI = idx
                    Dim minY = yOf(idx), maxY = minY
                    For i = idx + 1 To lastIdx
                        Dim y = yOf(i)
                        If y < minY Then minY = y : minI = i
                        If y > maxY Then maxY = y : maxI = i
                    Next
                    Dim x = xStart + col
                    If minI <= maxI Then
                        pts.Add(New PointF(x, minY)) : pts.Add(New PointF(x + 0.5F, maxY))
                    Else
                        pts.Add(New PointF(x, maxY)) : pts.Add(New PointF(x + 0.5F, minY))
                    End If
                    idx = lastIdx + 1
                    If idx > i1 Then Exit For
                Next
            End If
            If pts.Count >= 2 Then g.DrawLines(pen, pts.ToArray())
        End Sub

        Private Sub DrawCalibration(g As Graphics, plot As RectangleF, pxPerMm As Single)
            ' Eichbalken: wählt einen runden Wert, der etwa 8–15 mm hoch ist
            Dim candidates = {10, 20, 50, 70, 100, 200, 500, 1000}
            Dim uv = candidates.First(Function(v) v / Sensitivity >= 7 OrElse v = 1000)
            Dim h = CSng(uv / Sensitivity) * pxPerMm
            Dim x = plot.Right + 16 * Sc
            Dim yb = plot.Bottom - 8 * Sc
            Using p As New Pen(Theme.Trace, 2 * Sc)
                g.DrawLine(p, x, yb, x, yb - h)
                g.DrawLine(p, x - 4 * Sc, yb, x + 4 * Sc, yb)
                g.DrawLine(p, x - 4 * Sc, yb - h, x + 4 * Sc, yb - h)
            End Using
            TextRenderer.DrawText(g, $"{uv} µV", Theme.FontSmallBold.ForScreen(Me), New Point(CInt(x + 8 * Sc), CInt(yb - h / 2 - 8 * Sc)), Theme.Trace)
            TextRenderer.DrawText(g, "Eichung", Theme.FontSmall.ForScreen(Me), New Point(CInt(x - 8 * Sc), CInt(yb - h - 22 * Sc)), Theme.TextMuted)
            TextRenderer.DrawText(g, "neg. ▲", Theme.FontSmall.ForScreen(Me), New Point(CInt(x - 8 * Sc), CInt(plot.Top + 2 * Sc)), Theme.TextMuted)
        End Sub

        Private Function LegendItems() As List(Of (String, Color))
            Dim items As New List(Of (String, Color))
            items.Add(("EEG (gefiltert)", Theme.Trace))
            If ShowRaw Then items.Add(("Rohsignal (ungefiltert)", Theme.TraceRaw))
            If ShowRemoved Then items.Add(("vom Filter entfernt", Theme.Removed))
            If _peaks IsNot Nothing Then items.Add(("erkannter Herzschlag", Theme.ColEcg))
            If _trains.Count > 0 Then items.Add(("Blitze (Fotostimulation)", Theme.StimTick))
            Return items
        End Function

        Private Function LegendWidths(items As List(Of (String, Color))) As List(Of Integer)
            Return items.Select(Function(it) TextRenderer.MeasureText(it.Item1, Theme.FontSmall.ForScreen(Me)).Width + CInt(28 * Sc)).ToList()
        End Function

        ''' <summary>Linke Kante der Legende im oberen Streifen.</summary>
        Private Function LegendLeft(plot As RectangleF) As Single
            Return plot.Right - (LegendWidths(LegendItems()).Sum() + CInt(10 * Sc))
        End Function

        Private Sub DrawLegend(g As Graphics, plot As RectangleF)
            Dim items = LegendItems()
            Dim widths = LegendWidths(items)
            Dim total = widths.Sum() + CInt(10 * Sc)
            Dim x = plot.Right - total
            Dim h = 20 * Sc
            Dim y = (plot.Top - h) / 2
            Using b As New SolidBrush(Color.FromArgb(230, Color.White)), p As New Pen(Theme.Border)
                Dim r As New RectangleF(x, y, total, h)
                Using path = Theme.RoundRect(r, 5 * Sc)
                    g.FillPath(b, path)
                    g.DrawPath(p, path)
                End Using
            End Using
            Dim cx = x + 8 * Sc
            For i = 0 To items.Count - 1
                Using pen As New Pen(items(i).Item2, 2.5F * Sc)
                    g.DrawLine(pen, cx, y + h / 2, cx + 14 * Sc, y + h / 2)
                End Using
                TextRenderer.DrawText(g, items(i).Item1, Theme.FontSmall.ForScreen(Me),
                                      New Rectangle(CInt(cx + 18 * Sc), CInt(y), widths(i), CInt(h)), Theme.TextDark,
                                      TextFormatFlags.VerticalCenter Or TextFormatFlags.Left Or TextFormatFlags.NoPadding)
                cx += widths(i)
            Next
        End Sub

    End Class

End Namespace
