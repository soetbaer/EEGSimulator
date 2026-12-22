Option Strict On

Imports NeuroSim.UI

Namespace Training

    ''' <summary>Lektion eines Abschnitts der evozierten Potentiale mit den dazu passenden Einstellungen.</summary>
    Public NotInheritable Class EvokedLesson(Of TSettings)
        Public Property Chapter As String = ""
        Public Property Title As String = ""
        Public Property Blocks As New List(Of InfoBlock)
        Public Property Preset As TSettings
        ''' <summary>Reiter der rechten Leiste (siehe <see cref="Lesson"/>).</summary>
        Public Property RightTab As Integer
        ''' <summary>Punkt im Bild, der zu Beginn erklärt wird.</summary>
        Public Property PointKey As String = "A"

        Public Shared Function Make(chapter As String, title As String, tab As Integer, point As String, preset As TSettings, ParamArray blocks As InfoBlock()) As EvokedLesson(Of TSettings)
            Return New EvokedLesson(Of TSettings) With {.Chapter = chapter, .Title = title, .RightTab = tab, .PointKey = point, .Preset = preset, .Blocks = blocks.ToList()}
        End Function
    End Class

End Namespace
