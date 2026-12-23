Option Strict On

Imports System.IO
Imports System.Xml.Linq
Imports NeuroSim.Services
Imports NeuroSim.Training
Imports Xunit

''' <summary>Prüft die gespeicherten Einstellungen, jeder Test in einem eigenen Ordner.</summary>
Public Class SettingsTests
    Implements IDisposable

    Private ReadOnly _folder As String = Directory.CreateTempSubdirectory("NeuroSimTest").FullName
    Private ReadOnly _file As String = Path.Combine(_folder, "NeuroSim.config")
    Private ReadOnly _old As String = Path.Combine(_folder, "settings.txt")

    Private Shared ReadOnly Lessons As (Chapter As String, Title As String)() = {("A", "eins"), ("A", "Wo und wie?"), ("B", "Wo und wie?"), ("B", "vier")}

    Private Function Store() As SettingsStore
        Return New SettingsStore(_file, _old)
    End Function

    Public Sub Dispose() Implements IDisposable.Dispose
        Directory.Delete(_folder, recursive:=True)
    End Sub

    <Fact>
    Public Sub Ohne_Datei_gelten_die_Standardwerte()
        Assert.True(Store().GetFlag("ShowStartPage", True))
        Assert.False(Store().GetFlag("AutoUpdateCheck", False))
        Assert.Null(Store().GetText("LastArea"))
        Assert.Equal(0, Store().GetLesson("EEG", Lessons))
        Assert.False(File.Exists(_file))
    End Sub

    <Fact>
    Public Sub Werte_ueberstehen_einen_Neustart()
        Store().SetFlag("ShowStartPage", False)
        Store().SetText("LastArea", "Evozierte Potentiale")
        Store().SetLesson("EEG", Lessons, 2)
        Store().SetLesson("EEG", Lessons, 3)
        Store().SetLesson("Neurographie", Lessons, 1)
        Assert.False(Store().GetFlag("ShowStartPage", True))
        Assert.Equal("Evozierte Potentiale", Store().GetText("LastArea"))
        Assert.Equal(3, Store().GetLesson("EEG", Lessons))
        Assert.Equal(1, Store().GetLesson("Neurographie", Lessons))
        Dim root = XDocument.Load(_file).Root
        Assert.Equal("configuration", root.Name.LocalName)
        Assert.Equal(2, root.Element("lessons").Elements("lesson").Count())
        Assert.Single(Directory.GetFiles(_folder))
    End Sub

    <Fact>
    Public Sub Alte_Textdatei_wird_uebernommen()
        File.WriteAllLines(_old, New String() {"ShowStartPage=0", "AutoUpdateCheck=1", "LastUpdateCheck=2026-12-23"})
        Assert.False(Store().GetFlag("ShowStartPage", True))
        Assert.True(File.Exists(_file))
        Assert.False(File.Exists(_old))
        Assert.True(Store().GetFlag("AutoUpdateCheck", False))
        Assert.Equal("2026-12-23", Store().GetText("LastUpdateCheck"))
    End Sub

    <Fact>
    Public Sub Neue_Lektionen_verschieben_den_Stand_nicht()
        Store().SetLesson("EEG", Lessons, 2)
        Dim longer = Lessons.Prepend(("A", "neu")).ToArray()
        Assert.Equal(3, Store().GetLesson("EEG", longer))
    End Sub

    <Fact>
    Public Sub Umbenannte_Lektion_wird_ueber_die_Nummer_gefunden()
        Store().SetLesson("EEG", Lessons, 3)
        Dim renamed = Lessons.Take(3).Append(("B", "vier, neu benannt")).ToArray()
        Assert.Equal(3, Store().GetLesson("EEG", renamed))
        Assert.Equal(0, Store().GetLesson("EEG", Lessons.Take(2).ToArray()))
    End Sub

    <Theory>
    <InlineData("")>
    <InlineData("<configuration><appSettings>")>
    <InlineData("<andere/>")>
    <InlineData("<!DOCTYPE configuration [<!ENTITY a 'false'>]><configuration><appSettings><add key='ShowStartPage' value='&a;'/></appSettings></configuration>")>
    <InlineData("<configuration><appSettings><add/></appSettings><lessons><lesson area='EEG' number='x'/></lessons></configuration>")>
    Public Sub Beschaedigte_Datei_stoert_nicht(content As String)
        File.WriteAllText(_file, content)
        Assert.True(Store().GetFlag("ShowStartPage", True))
        Assert.Equal(0, Store().GetLesson("EEG", Lessons))
        Store().SetLesson("EEG", Lessons, 1)
        Assert.Equal(1, Store().GetLesson("EEG", Lessons))
    End Sub

    <Fact>
    Public Sub Riesige_Datei_gilt_als_beschaedigt()
        File.WriteAllText(_file, "<configuration><appSettings><add key='ShowStartPage' value='false'/></appSettings><!--" & New String("x"c, 200000) & "--></configuration>")
        Assert.True(Store().GetFlag("ShowStartPage", True))
    End Sub

    <Fact>
    Public Sub Gesperrte_Datei_wird_nicht_ueberschrieben()
        Store().SetFlag("ShowStartPage", False)
        Using File.Open(_file, FileMode.Open, FileAccess.Read, FileShare.None)
            Assert.True(Store().GetFlag("ShowStartPage", True))
            Store().SetLesson("EEG", Lessons, 1)
        End Using
        Assert.False(Store().GetFlag("ShowStartPage", True))
        Assert.Equal(0, Store().GetLesson("EEG", Lessons))
    End Sub

    ''' <summary>Der Stand wird über Kapitel und Titel wiedergefunden, das Paar muss also eindeutig sein.</summary>
    <Fact>
    Public Sub Kapitel_und_Titel_sind_je_Bereich_eindeutig()
        CheckUnique(LessonCatalog.Create().Select(Function(l) (l.Chapter, l.Title)))
        CheckUnique(NerveLessons.Create().Select(Function(l) (l.Chapter, l.Title)))
        CheckUnique(EvokedIntroLessons.Create().Select(Function(l) (l.Chapter, l.Title)))
        CheckUnique(VepLessons.Create().Select(Function(l) (l.Chapter, l.Title)))
        CheckUnique(AepLessons.Create().Select(Function(l) (l.Chapter, l.Title)))
        CheckUnique(SepLessons.CreateArm().Select(Function(l) (l.Chapter, l.Title)))
        CheckUnique(SepLessons.CreateLeg().Select(Function(l) (l.Chapter, l.Title)))
        CheckUnique(MepLessons.Create().Select(Function(l) (l.Chapter, l.Title)))
    End Sub

    Private Shared Sub CheckUnique(titles As IEnumerable(Of (String, String)))
        Dim all = titles.ToArray()
        Assert.Equal(all.Length, all.Distinct().Count())
    End Sub

End Class
