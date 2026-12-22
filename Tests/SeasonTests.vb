Option Strict On

Imports NeuroSim.Services
Imports Xunit

''' <summary>Prüft, wann das Logo Mütze oder Hasenohren trägt.</summary>
Public Class SeasonTests

    <Theory>
    <InlineData(2000, 4, 23)>
    <InlineData(2024, 3, 31)>
    <InlineData(2025, 4, 20)>
    <InlineData(2026, 4, 5)>
    <InlineData(2027, 3, 28)>
    <InlineData(2028, 4, 16)>
    <InlineData(2038, 4, 25)>
    <InlineData(2049, 4, 18)>
    <InlineData(2285, 3, 22)>
    Public Sub Ostersonntag_stimmt(year As Integer, month As Integer, day As Integer)
        Assert.Equal(New Date(year, month, day), Season.EasterSunday(year))
    End Sub

    <Theory>
    <InlineData(2026, 11, 30, LogoSeason.None)>
    <InlineData(2026, 12, 1, LogoSeason.Christmas)>
    <InlineData(2026, 12, 31, LogoSeason.Christmas)>
    <InlineData(2027, 1, 1, LogoSeason.Christmas)>
    <InlineData(2027, 1, 6, LogoSeason.Christmas)>
    <InlineData(2027, 1, 7, LogoSeason.None)>
    <InlineData(2027, 3, 17, LogoSeason.None)>
    <InlineData(2027, 3, 18, LogoSeason.Easter)>
    <InlineData(2027, 3, 28, LogoSeason.Easter)>
    <InlineData(2027, 4, 2, LogoSeason.Easter)>
    <InlineData(2027, 4, 3, LogoSeason.None)>
    <InlineData(2027, 7, 1, LogoSeason.None)>
    Public Sub Schmuck_erscheint_nur_in_der_Saison(year As Integer, month As Integer, day As Integer, expected As LogoSeason)
        Assert.Equal(expected, Season.ForDate(New Date(year, month, day)))
    End Sub

    <Fact>
    Public Sub Uhrzeit_am_letzten_Tag_spielt_keine_Rolle()
        Assert.Equal(LogoSeason.Christmas, Season.ForDate(New Date(2027, 1, 6, 23, 59, 0)))
        Assert.Equal(LogoSeason.Easter, Season.ForDate(New Date(2027, 4, 2, 23, 59, 0)))
    End Sub

End Class
