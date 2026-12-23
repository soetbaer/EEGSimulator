Option Strict On

Imports System.Drawing
Imports System.Drawing.Drawing2D

Namespace UI

    ''' <summary>Farben und Schriften der Anwendung an einer Stelle.</summary>
    Public Module Theme

        ' Kontrastdesign in Windows eingeschaltet: Schrift, Linien und Schalter kräftiger. Wird beim Start gelesen.
        Private ReadOnly StrongContrast As Boolean = System.Windows.Forms.SystemInformation.HighContrast

        Private Function Pick(normal As String, strong As String) As Color
            Return ColorTranslator.FromHtml(If(StrongContrast, strong, normal))
        End Function

        ' Grundfarben
        Public ReadOnly HeaderBack As Color = ColorTranslator.FromHtml("#1B2838")
        Public ReadOnly HeaderText As Color = Color.White
        Public ReadOnly HeaderMuted As Color = Pick("#9FB3C8", "#FFFFFF")
        Public ReadOnly AppBack As Color = ColorTranslator.FromHtml("#EEF2F6")
        Public ReadOnly Card As Color = Color.White
        Public ReadOnly Border As Color = Pick("#D9E1EA", "#6B7A8C")
        Public ReadOnly TextDark As Color = Pick("#1F2D3D", "#0B1420")
        Public ReadOnly TextMuted As Color = Pick("#566475", "#2F3D4D")      ' Kontrast auf Weiß ≥ 4,5:1
        Public ReadOnly Accent As Color = Pick("#1A6FC0", "#0F4F8F")         ' weiße Schrift darauf ≥ 4,5:1
        Public ReadOnly AccentDark As Color = Pick("#155E9F", "#0B3D70")
        Public ReadOnly AccentLight As Color = ColorTranslator.FromHtml("#E3F0FC")
        Public ReadOnly Teal As Color = Pick("#0B8080", "#045757")
        Public ReadOnly TrackOff As Color = Pick("#C5CFDA", "#5A6878")

        ''' <summary>Ausgeschalteter Schalter: hebt sich mit mindestens 3:1 vom Weiß ab.</summary>
        Public ReadOnly SwitchOff As Color = Pick("#7D8B9B", "#4A5868")

        ' EEG-Papier
        Public ReadOnly Paper As Color = ColorTranslator.FromHtml("#FFFFFF")
        Public ReadOnly LabelColumn As Color = ColorTranslator.FromHtml("#F6F8FB")
        Public ReadOnly GridMinor As Color = Pick("#EEF2F7", "#CBD6E2")
        Public ReadOnly GridMajor As Color = Pick("#CBD6E2", "#7E8C9B")
        Public ReadOnly Trace As Color = Pick("#14233A", "#000000")
        Public ReadOnly TraceRaw As Color = Pick("#B9C4D0", "#7A8796")
        Public ReadOnly Removed As Color = Pick("#E5533D", "#B02A1C")
        Public ReadOnly Selected As Color = Pick("#FFF6DD", "#FFE48A")
        Public ReadOnly SpectrumBefore As Color = Pick("#C3CCD8", "#7E8C9B")

        ' Hinweis-Boxen
        Public ReadOnly TipBack As Color = ColorTranslator.FromHtml("#FFF7E0")
        Public ReadOnly TipAccent As Color = ColorTranslator.FromHtml("#E8A317")
        Public ReadOnly WarnBack As Color = ColorTranslator.FromHtml("#FDECEA")
        Public ReadOnly WarnAccent As Color = ColorTranslator.FromHtml("#D64535")
        Public ReadOnly GoodBack As Color = ColorTranslator.FromHtml("#E7F6EE")
        Public ReadOnly GoodAccent As Color = ColorTranslator.FromHtml("#22995A")
        Public ReadOnly TaskBack As Color = ColorTranslator.FromHtml("#E8F2FC")
        Public ReadOnly TaskAccent As Color = ColorTranslator.FromHtml("#1A6FC0")
        ' Beschriftungen der Hinweis-Boxen: dunkler als der Farbstreifen, damit sie lesbar bleiben
        Public ReadOnly TipText As Color = Pick("#8A5A00", "#5E3D00")
        Public ReadOnly WarnText As Color = Pick("#B02A1C", "#8A1A10")
        Public ReadOnly GoodText As Color = Pick("#1A7444", "#0E5230")
        Public ReadOnly TaskText As Color = Pick("#155E9F", "#0B3D70")

        ' Frequenzbänder / Bausteine
        Public ReadOnly ColDrift As Color = ColorTranslator.FromHtml("#9C7A5B")
        Public ReadOnly ColDelta As Color = ColorTranslator.FromHtml("#5B6CFF")
        Public ReadOnly ColTheta As Color = ColorTranslator.FromHtml("#17A589")
        Public ReadOnly ColAlpha As Color = ColorTranslator.FromHtml("#F0A202")
        Public ReadOnly ColBeta As Color = ColorTranslator.FromHtml("#A85CD6")
        Public ReadOnly ColFast As Color = ColorTranslator.FromHtml("#E5533D")
        Public ReadOnly ColSpike As Color = ColorTranslator.FromHtml("#C2185B")
        Public ReadOnly ColBlink As Color = ColorTranslator.FromHtml("#6D8299")
        Public ReadOnly ColHum As Color = ColorTranslator.FromHtml("#EC407A")
        Public ReadOnly ColEcg As Color = ColorTranslator.FromHtml("#D0021B")
        Public ReadOnly ColEyeMove As Color = ColorTranslator.FromHtml("#3F7CAC")
        Public ReadOnly ColChew As Color = ColorTranslator.FromHtml("#B5651D")
        Public ReadOnly ColPulse As Color = ColorTranslator.FromHtml("#8E44AD")
        Public ReadOnly ColCable As Color = ColorTranslator.FromHtml("#5D6D7E")
        ' Fotostimulation und Beschriftungen im EEG
        Public ReadOnly StimBand As Color = Color.FromArgb(48, 255, 200, 0)
        Public ReadOnly StimTick As Color = ColorTranslator.FromHtml("#B07D00")
        Public ReadOnly MarkerLine As Color = Pick("#1A6FC0", "#0F4F8F")

        ' Schriften
        Public ReadOnly FontBase As New Font("Segoe UI", 10.0F)
        Public ReadOnly FontBold As New Font("Segoe UI Semibold", 10.0F)
        Public ReadOnly FontSmall As New Font("Segoe UI", 8.75F)
        Public ReadOnly FontTiny As New Font("Segoe UI", 8.25F)
        Public ReadOnly FontSmallBold As New Font("Segoe UI Semibold", 8.75F)
        Public ReadOnly FontSection As New Font("Segoe UI Semibold", 9.0F)
        Public ReadOnly FontHeading As New Font("Segoe UI Semibold", 12.0F)
        Public ReadOnly FontTitle As New Font("Segoe UI Semibold", 15.0F)
        Public ReadOnly FontAppTitle As New Font("Segoe UI Semibold", 16.0F)
        Public ReadOnly FontChannel As New Font("Segoe UI Semibold", 9.0F)

        ' Mit dieser Auflösung rechnet Windows Punktgrößen in Pixel um. Sie steht seit der Anmeldung fest.
        Private ReadOnly SystemDpi As Single = ReadSystemDpi()
        Private ReadOnly _scaledFonts As New Dictionary(Of (Font, Integer), Font)

        Private Function ReadSystemDpi() As Single
            Using g = Graphics.FromHwnd(IntPtr.Zero)
                Return g.DpiY
            End Using
        End Function

        ''' <summary>
        ''' Schrift in der richtigen Größe für den Bildschirm, auf dem das Element gerade steht. Nötig für alles, was selbst
        ''' zeichnet oder misst: Wurde die Skalierung ohne neue Anmeldung geändert oder steht das Fenster auf einem zweiten
        ''' Bildschirm, passt Windows nur die Schriften der fertigen Bedienelemente an.
        ''' </summary>
        <Runtime.CompilerServices.Extension>
        Public Function ForScreen(font As Font, target As System.Windows.Forms.Control) As Font
            Dim dpi = target.DeviceDpi
            If Math.Abs(dpi - SystemDpi) < 1 Then Return font
            Dim scaled As Font = Nothing
            If Not _scaledFonts.TryGetValue((font, dpi), scaled) Then
                scaled = New Font(font.FontFamily, font.SizeInPoints * dpi / SystemDpi, font.Style)
                _scaledFonts((font, dpi)) = scaled
            End If
            Return scaled
        End Function

        Private _appIcon As Icon

        ''' <summary>Programm-Icon (in die EXE eingebettet, zur Weihnachts- und Osterzeit gezeichnet); Nothing, falls es nicht geladen werden kann.</summary>
        Public Function AppIcon() As Icon
            If _appIcon Is Nothing Then
                Try
                    If Services.Season.Current <> Services.LogoSeason.None Then
                        _appIcon = LogoMark.CreateIcon(Services.Season.Current)
                        Return _appIcon
                    End If
                    Using s = Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("NeuroSim.Icon.ico")
                        If s IsNot Nothing Then _appIcon = New Icon(s)
                    End Using
                Catch
                End Try
            End If
            Return _appIcon
        End Function

        Public Function RoundRect(r As RectangleF, radius As Single) As GraphicsPath
            Dim p As New GraphicsPath()
            Dim d = Math.Min(radius * 2, Math.Min(r.Width, r.Height))
            If d <= 0.5F Then
                p.AddRectangle(r)
                Return p
            End If
            p.AddArc(r.X, r.Y, d, d, 180, 90)
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90)
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90)
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90)
            p.CloseFigure()
            Return p
        End Function

        Public Function Blend(a As Color, b As Color, t As Double) As Color
            Return Color.FromArgb(
                CInt(a.R + (CInt(b.R) - a.R) * t),
                CInt(a.G + (CInt(b.G) - a.G) * t),
                CInt(a.B + (CInt(b.B) - a.B) * t))
        End Function

        ''' <summary>Farbe des EEG-Frequenzbandes zu einer Frequenz.</summary>
        Public Function BandColor(f As Double) As Color
            If f < 0.5 Then Return ColDrift
            If f < 4 Then Return ColDelta
            If f < 8 Then Return ColTheta
            If f < 13 Then Return ColAlpha
            If f < 30 Then Return ColBeta
            Return ColFast
        End Function

    End Module

End Namespace
