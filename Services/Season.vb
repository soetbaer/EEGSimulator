Option Strict On

Namespace Services

    ''' <summary>Jahreszeitlicher Schmuck des Logos.</summary>
    Public Enum LogoSeason
        None
        Christmas
        Easter
    End Enum

    ''' <summary>Easter-Egg: In der Weihnachtszeit trägt das Logo eine Mütze, um Ostern herum Hasenohren.</summary>
    Public Module Season

        ''' <summary>Gilt für den ganzen Programmlauf, damit Fenster-Icon und Logo immer zusammenpassen.</summary>
        Public ReadOnly Current As LogoSeason = ForDate(Date.Today)

        ''' <summary>
        ''' Weihnachten: 1. Dezember bis 6. Januar. Ostern: 10 Tage vor bis 5 Tage nach Ostersonntag.
        ''' Alle Grenztage zählen mit.
        ''' </summary>
        Public Function ForDate(day As Date) As LogoSeason
            If day.Month = 12 OrElse (day.Month = 1 AndAlso day.Day <= 6) Then Return LogoSeason.Christmas
            Dim offset = (day.Date - EasterSunday(day.Year)).Days
            If offset >= -10 AndAlso offset <= 5 Then Return LogoSeason.Easter
            Return LogoSeason.None
        End Function

        ''' <summary>Ostersonntag im gregorianischen Kalender (Algorithmus von Meeus, Jones und Butcher).</summary>
        Public Function EasterSunday(year As Integer) As Date
            Dim a = year Mod 19
            Dim b = year \ 100
            Dim c = year Mod 100
            Dim d = b \ 4
            Dim e = b Mod 4
            Dim f = (b + 8) \ 25
            Dim g = (b - f + 1) \ 3
            Dim h = (19 * a + b - d - g + 15) Mod 30
            Dim i = c \ 4
            Dim k = c Mod 4
            Dim l = (32 + 2 * e + 2 * i - h - k) Mod 7
            Dim m = (a + 11 * h + 22 * l) \ 451
            Dim n = h + l - 7 * m + 114
            Return New Date(year, n \ 31, n Mod 31 + 1)
        End Function

    End Module

End Namespace
