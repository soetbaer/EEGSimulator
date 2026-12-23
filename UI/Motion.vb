Option Strict On

Imports System.Runtime.InteropServices

Namespace UI

    ''' <summary>Liest, ob in Windows Animationen erwünscht sind (Einstellungen → Barrierefreiheit → Visuelle Effekte).</summary>
    Public Module Motion

        Private Const SpiGetClientAreaAnimation As UInteger = &H1042UI

        <DllImport("user32.dll", EntryPoint:="SystemParametersInfoW", SetLastError:=True)>
        Private Function SystemParametersInfo(action As UInteger, param As UInteger, ByRef value As Integer, winIni As UInteger) As Boolean
        End Function

        ''' <summary>False, wenn der Benutzer Animationen abgeschaltet hat. Schmuckanimationen bleiben dann aus.</summary>
        Public Function Allowed() As Boolean
            Dim value = 1
            Return Not SystemParametersInfo(SpiGetClientAreaAnimation, 0, value, 0) OrElse value <> 0
        End Function

    End Module

End Namespace
