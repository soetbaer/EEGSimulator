Imports System.IO
Imports System.Threading
Imports NeuroSim.Services
' Prüfstand: führt genau den Update-Code der Anwendung ohne Oberfläche aus
Public Module Harness
    Public Function Main(args As String()) As Integer
        If args.Length > 0 AndAlso args(0) = "xml" Then Return Xml(args(1))
        Try
            Dim info = Updater.CheckAsync().GetAwaiter().GetResult()
            If info Is Nothing Then Console.WriteLine("KEIN RELEASE") : Return 0
            If Not info.IsNewer Then Console.WriteLine("AKTUELL") : Return 0
            Dim r = Updater.DownloadAndInstallAsync(info, Nothing, CancellationToken.None).GetAwaiter().GetResult()
            Console.WriteLine("INSTALLIERT gestartet=" & r)
        Catch ex As Exception
            Console.WriteLine("ABGELEHNT " & ex.GetType().Name & ": " & ex.Message)
        End Try
        Return 0
    End Function
    Private Function Xml(f As String) As Integer
        Dim s As New SettingsStore(f, f & ".none")
        Dim t = Diagnostics.Stopwatch.StartNew()
        Dim v = If(s.GetText("LastArea"), "(nichts)")
        Console.WriteLine($"gelesen: {v.Length} Zeichen: {v.Substring(0, Math.Min(60, v.Length))} in {t.ElapsedMilliseconds} ms")
        s.SetText("LastArea", "neu")
        Console.WriteLine("nach Schreiben: " & s.GetText("LastArea"))
        Return 0
    End Function
End Module
