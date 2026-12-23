Option Strict On

Imports System.Drawing
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows.Forms
Imports NeuroSim.UI
Imports Xunit

''' <summary>Prüft Teile der Oberfläche ohne sichtbares Fenster.</summary>
Public Class UiTests

    ''' <summary>Fenster brauchen einen eigenen Thread im STA-Modus.</summary>
    Private Shared Sub OnUiThread(test As Action)
        Dim failure As ExceptionDispatchInfo = Nothing
        Dim t As New Thread(Sub()
                                Try
                                    test()
                                Catch ex As Exception
                                    failure = ExceptionDispatchInfo.Capture(ex)
                                End Try
                            End Sub)
        t.SetApartmentState(ApartmentState.STA)
        t.Start()
        t.Join()
        failure?.Throw()
    End Sub

    <Theory>
    <InlineData(820, 460)>
    <InlineData(944, 441)>
    <InlineData(1100, 560)>
    <InlineData(1500, 850)>
    Public Sub Leiste_der_Startseite_bleibt_im_Fenster(width As Integer, height As Integer)
        OnUiThread(Sub()
                       Using host As New Form(), page As New StartPage(New AreaPage() {New EegArea(), New NerveArea(), New EvokedArea()})
                           host.ClientSize = New Size(1500, 850)
                           page.Dock = DockStyle.Fill
                           host.Controls.Add(page)
                           host.CreateControl()
                           host.ClientSize = New Size(width, height)
                           host.PerformLayout()
                           Dim bar = page.Controls.Cast(Of Control)().Single(Function(c) c.Dock = DockStyle.Bottom)
                           Assert.True(bar.Bottom <= page.ClientSize.Height, $"Leiste endet bei {bar.Bottom}, Seite bei {page.ClientSize.Height}")
                           For Each c As Control In bar.Controls
                               Assert.True(c.Bottom <= bar.ClientSize.Height, $"»{c.Text}« ragt aus der Leiste")
                           Next
                       End Using
                   End Sub)
    End Sub

    <Fact>
    Public Sub Zahl_und_Einheit_bleiben_zusammen()
        Dim gap = ChrW(160)
        Assert.Equal($"mindestens 34{gap}°C, 10{gap}ms und 5{gap}% von 3 Kanälen", InfoCard.KeepUnits("mindestens 34 °C, 10 ms und 5 % von 3 Kanälen"))
        Assert.Equal("2 mal, 3 sichere Antworten", InfoCard.KeepUnits("2 mal, 3 sichere Antworten"))
    End Sub

End Class
