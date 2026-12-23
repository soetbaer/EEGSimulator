' Harmlose Testdatei: hinterlässt nur eine Notiz neben sich
Public Module M
    Public Sub Main()
        System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.Environment.ProcessPath), "gestartet.txt"), TAG)
    End Sub
    Private Const TAG As String = "ECHT"
End Module
