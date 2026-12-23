Option Strict On

Imports System.IO
Imports System.Xml
Imports System.Xml.Linq

Namespace Services

    ''' <summary>
    ''' Liest und schreibt die Einstellungen als XML. Aufbau wie bei .NET üblich: Schalter unter
    ''' <c>appSettings</c>, dazu unter <c>lessons</c> die zuletzt geöffnete Lektion je Bereich.
    ''' </summary>
    ''' <remarks>
    ''' Einstellungen dürfen den Betrieb nie stören: Fehlt die Datei, ist sie beschädigt oder gesperrt,
    ''' gelten die Standardwerte, ohne Fehlermeldung.
    ''' </remarks>
    Public NotInheritable Class SettingsStore

        Private ReadOnly _path As String
        Private ReadOnly _oldPath As String

        ''' <param name="path">XML-Datei mit den Einstellungen.</param>
        ''' <param name="oldPath">Textdatei früherer Versionen (Zeilen »Name=Wert«). Ihre Werte werden einmalig übernommen.</param>
        Public Sub New(path As String, oldPath As String)
            _path = path
            _oldPath = oldPath
        End Sub

        ' ---------- Schalter und Texte ----------

        ''' <summary>Gespeicherter Wert oder Nothing.</summary>
        Public Function GetText(key As String) As String
            Return CStr(FindEntry(Load(), "appSettings", "key", key)?.Attribute("value"))
        End Function

        Public Sub SetText(key As String, value As String)
            Change(Sub(root) GetOrAdd(root, "appSettings", "add", "key", key).SetAttributeValue("value", value))
        End Sub

        Public Function GetFlag(key As String, standard As Boolean) As Boolean
            Dim value As Boolean
            Return If(Boolean.TryParse(GetText(key), value), value, standard)
        End Function

        Public Sub SetFlag(key As String, value As Boolean)
            SetText(key, If(value, "true", "false"))
        End Sub

        ' ---------- Lektionen ----------

        ''' <summary>
        ''' Zuletzt geöffnete Lektion (ab 0). Gesucht wird nach Kapitel und Titel, damit der Stand auch stimmt, wenn
        ''' Lektionen dazukommen. Heißt sie inzwischen anders, zählt die Nummer. Passt beides nicht: Lektion 1.
        ''' </summary>
        Public Function GetLesson(area As String, lessons As IReadOnlyList(Of (Chapter As String, Title As String))) As Integer
            Dim entry = FindEntry(Load(), "lessons", "area", area)
            If entry Is Nothing Then Return 0
            Dim chapter = CStr(entry.Attribute("chapter")), title = CStr(entry.Attribute("title"))
            For i = 0 To lessons.Count - 1
                If lessons(i).Chapter = chapter AndAlso lessons(i).Title = title Then Return i
            Next
            Dim number As Integer
            If Integer.TryParse(CStr(entry.Attribute("number")), number) AndAlso number >= 1 AndAlso number <= lessons.Count Then Return number - 1
            Return 0
        End Function

        Public Sub SetLesson(area As String, lessons As IReadOnlyList(Of (Chapter As String, Title As String)), index As Integer)
            Change(Sub(root)
                       Dim entry = GetOrAdd(root, "lessons", "lesson", "area", area)
                       entry.SetAttributeValue("number", index + 1)
                       entry.SetAttributeValue("chapter", lessons(index).Chapter)
                       entry.SetAttributeValue("title", lessons(index).Title)
                   End Sub)
        End Sub

        ' ---------- Datei ----------

        Private Shared Function FindEntry(root As XElement, group As String, idName As String, id As String) As XElement
            Return root?.Element(group)?.Elements().FirstOrDefault(Function(e) CStr(e.Attribute(idName)) = id)
        End Function

        Private Shared Function GetOrAdd(root As XElement, group As String, name As String, idName As String, id As String) As XElement
            Dim entry = FindEntry(root, group, idName, id)
            If entry IsNot Nothing Then Return entry
            If root.Element(group) Is Nothing Then root.Add(New XElement(group))
            entry = New XElement(name, New XAttribute(idName, id))
            root.Element(group).Add(entry)
            Return entry
        End Function

        ''' <summary>Inhalt der Datei. Nothing, wenn sie gerade nicht lesbar ist, z. B. gesperrt.</summary>
        Private Function Load() As XElement
            Try
                If File.Exists(_path) Then
                    Dim root = ReadXml(_path)
                    If root.Name.LocalName = "configuration" Then Return root
                ElseIf File.Exists(_oldPath) Then
                    Return TakeOver()
                End If
            Catch ex As XmlException
                ' beschädigt: mit Standardwerten weiter, die nächste Änderung schreibt die Datei neu
            Catch
                Return Nothing
            End Try
            Return New XElement("configuration")
        End Function

        ''' <summary>
        ''' Liest nur schlichtes XML: keine DTD, also weder nachgeladene fremde Dateien oder Adressen noch Bausteine,
        ''' die sich beim Lesen vervielfachen. Unerwartet große Dateien gelten als beschädigt.
        ''' </summary>
        Private Shared Function ReadXml(path As String) As XElement
            Dim rules As New XmlReaderSettings With {.DtdProcessing = DtdProcessing.Prohibit, .XmlResolver = Nothing, .MaxCharactersInDocument = 100000}
            Using stream = File.OpenRead(path), reader = XmlReader.Create(stream, rules)
                Return XDocument.Load(reader).Root
            End Using
        End Function

        Private Sub Change(edit As Action(Of XElement))
            Dim root = Load()
            ' Was sich nicht lesen lässt, wird auch nicht überschrieben
            If root Is Nothing Then Return
            edit(root)
            Save(root)
        End Sub

        ''' <summary>Schreibt erst daneben und tauscht dann aus, damit nach einem Absturz nie eine halbe Datei bleibt.</summary>
        Private Function Save(root As XElement) As Boolean
            Dim draft = _path & ".new"
            Try
                Directory.CreateDirectory(Path.GetDirectoryName(_path))
                Dim doc As New XDocument(New XDeclaration("1.0", "utf-8", Nothing), New XElement(root))
                doc.Save(draft)
                File.Move(draft, _path, overwrite:=True)
                Return True
            Catch
                Return False
            End Try
        End Function

        ''' <summary>Übernimmt die Werte der alten Textdatei und löscht sie, sobald die neue Datei geschrieben ist.</summary>
        Private Function TakeOver() As XElement
            Dim root As New XElement("configuration")
            For Each line In File.ReadAllLines(_oldPath)
                Dim i = line.IndexOf("="c)
                If i < 1 Then Continue For
                Dim value = line.Substring(i + 1).Trim()
                If value = "1" Then value = "true"
                If value = "0" Then value = "false"
                GetOrAdd(root, "appSettings", "add", "key", line.Substring(0, i).Trim()).SetAttributeValue("value", value)
            Next
            If Save(root) Then
                Try
                    File.Delete(_oldPath)
                Catch
                    ' bleibt sie liegen, stört sie nicht: Ab jetzt gilt nur noch die neue Datei
                End Try
            End If
            Return root
        End Function

    End Class

    ''' <summary>Dauerhaft gespeicherte Einstellungen je Windows-Benutzer (%AppData%\NeuroSim\NeuroSim.config).</summary>
    Public Module AppSettings

        Private ReadOnly Folder As String =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppInfo.Name)
        Private ReadOnly Store As New SettingsStore(Path.Combine(Folder, AppInfo.Name & ".config"), Path.Combine(Folder, "settings.txt"))

        ''' <summary>Beim Start automatisch nach Updates suchen (Standard: nein, bis der Benutzer es auf der Startseite oder im Info-Dialog einschaltet).</summary>
        Public Property AutoUpdateCheck As Boolean
            Get
                Return Store.GetFlag("AutoUpdateCheck", False)
            End Get
            Set(value As Boolean)
                Store.SetFlag("AutoUpdateCheck", value)
            End Set
        End Property

        ''' <summary>Startseite beim Programmstart zeigen (Standard: ja). Aus = NeuroSim öffnet direkt die letzte Lektion.</summary>
        Public Property ShowStartPage As Boolean
            Get
                Return Store.GetFlag("ShowStartPage", True)
            End Get
            Set(value As Boolean)
                Store.SetFlag("ShowStartPage", value)
            End Set
        End Property

        Private Function Today() As String
            Return Date.Today.ToString("yyyy-MM-dd", Globalization.CultureInfo.InvariantCulture)
        End Function

        ''' <summary>Die automatische Suche läuft höchstens einmal am Tag.</summary>
        Public ReadOnly Property UpdateCheckDueToday As Boolean
            Get
                Return Store.GetText("LastUpdateCheck") <> Today()
            End Get
        End Property

        Public Sub MarkUpdateChecked()
            Store.SetText("LastUpdateCheck", Today())
        End Sub

        ''' <summary>Titel des zuletzt besuchten Bereichs.</summary>
        Public Property LastArea As String
            Get
                Return Store.GetText("LastArea")
            End Get
            Set(value As String)
                Store.SetText("LastArea", value)
            End Set
        End Property

        ''' <summary>Name des zuletzt besuchten Abschnitts der evozierten Potentiale.</summary>
        Public Property LastEvokedSection As String
            Get
                Return Store.GetText("LastEvokedSection")
            End Get
            Set(value As String)
                Store.SetText("LastEvokedSection", value)
            End Set
        End Property

        ''' <summary>Zuletzt geöffnete Lektion (ab 0) eines Bereichs oder Abschnitts.</summary>
        Public Function LastLesson(area As String, lessons As IReadOnlyList(Of (Chapter As String, Title As String))) As Integer
            Return Store.GetLesson(area, lessons)
        End Function

        Public Sub RememberLesson(area As String, lessons As IReadOnlyList(Of (Chapter As String, Title As String)), index As Integer)
            Store.SetLesson(area, lessons, index)
        End Sub

    End Module

End Namespace
