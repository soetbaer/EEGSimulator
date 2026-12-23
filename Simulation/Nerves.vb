Option Strict On

Namespace Simulation

    Public Enum NerveId
        Median
        Ulnar
        Radial
        Peroneal
        Tibial
        Sural
    End Enum

    ''' <summary>Wo sitzt die typische Engstelle eines Nervs?</summary>
    Public Enum LesionSite
        None
        ''' <summary>Zwischen unterstem Reizort und Ableitung (z. B. Karpaltunnel).</summary>
        Distal
        ''' <summary>Im obersten gemessenen Abschnitt (z. B. Sulcus ulnaris).</summary>
        UpperSegment
    End Enum

    ''' <summary>Reizort, Elektrode oder Erde im Nervenschema (Koordinaten im Feld 760 × 200).</summary>
    Public NotInheritable Class NervePoint
        Public ReadOnly Property Key As String
        Public ReadOnly Property Name As String
        Public ReadOnly Property X As Single
        Public ReadOnly Property Y As Single
        ''' <summary>Genaue Ortsbeschreibung.</summary>
        Public ReadOnly Property Text As String

        Public Sub New(key As String, name As String, x As Single, y As Single, text As String)
            Me.Key = key
            Me.Name = name
            Me.X = x
            Me.Y = y
            Me.Text = text
        End Sub

        ''' <summary>Reizorte tragen Ziffern (1 = am weitesten distal), Elektroden Buchstaben.</summary>
        Public ReadOnly Property IsStimulus As Boolean
            Get
                Return Char.IsDigit(Key(0))
            End Get
        End Property

        ''' <summary>
        ''' Verstärkereingang der Elektrode: Ableitung (aktiv, different) −, Referenz (indifferent) +.
        ''' So zeigt eine negative Antwort nach oben. Leer bei Reizorten und Erde.
        ''' </summary>
        Public ReadOnly Property Sign As String
            Get
                Return If(Key = "A", "−", If(Key = "R", "+", ""))
            End Get
        End Property

        ''' <summary>Kürzel mit Vorzeichen, z. B. »A −«.</summary>
        Public ReadOnly Property ShortLabel As String
            Get
                Return If(Sign = "", Key, $"{Key} {Sign}")
            End Get
        End Property
    End Class

    ''' <summary>Eine Messung an einem Nerv, motorisch oder sensibel (antidrom), mit Beispielwerten und Grenzwerten.</summary>
    Public NotInheritable Class NerveStudy
        Public Property Title As String = ""
        Public Property Sensory As Boolean
        Public Property Points As NervePoint()
        ''' <summary>Abstand vom untersten Reizort (Kathode) zur Ableitelektrode in mm.</summary>
        Public Property DistalMm As Double
        ''' <summary>Abstände zwischen den Reizorten in mm (1 bis 2, 2 bis 3).</summary>
        Public Property SegmentMm As Double() = Array.Empty(Of Double)()
        ''' <summary>Mittlere Reizstärke in mA (bei 0,2 ms), die an jedem Reizort die Hälfte der Fasern erregt.</summary>
        Public Property HalfCurrent As Double()
        ''' <summary>Mittelwerte Gesunder: distale Latenz (ms, nur motorisch), Leitgeschwindigkeit (m/s), Amplitude (mV bzw. µV).</summary>
        Public Property Latency As Double
        Public Property Velocity As Double
        Public Property Amplitude As Double
        ''' <summary>Grenzwerte; 0 = kein fester Grenzwert.</summary>
        Public Property LatencyLimit As Double
        Public Property VelocityLimit As Double
        Public Property AmplitudeLimit As Double
        ''' <summary>Um so viel (m/s) darf der oberste Abschnitt höchstens langsamer sein als der darunter; 0 = kein Leitlinienwert.</summary>
        Public Property SlowingLimit As Double
        ''' <summary>Bezeichnung dieses Vergleichs in der Messwert-Tabelle.</summary>
        Public Property SlowingName As String = ""
        ''' <summary>Herkunft der Grenzwerte für die distale Latenz und (sensibel) die Leitgeschwindigkeit.</summary>
        Public Property MainSource As String = NerveCatalog.SourceBook
        ''' <summary>Nur bei der F-Wellen-Messung gesetzt: ihre Richtwerte.</summary>
        Public Property F As FWaveNorm

        Public ReadOnly Property Stimuli As NervePoint()
            Get
                Return Points.Where(Function(p) p.IsStimulus).ToArray()
            End Get
        End Property

        Public ReadOnly Property AmplitudeUnit As String
            Get
                Return If(Sensory, "µV", "mV")
            End Get
        End Property
    End Class

    ''' <summary>Richtwerte der F-Welle eines Nervs. Am Bein hängen sie von der Körpergröße ab.</summary>
    Public NotInheritable Class FWaveNorm
        ''' <summary>Größenklassen in cm, gültig für <see cref="Latency"/> und <see cref="LatencyLimit"/> am Bein.</summary>
        Public Shared ReadOnly BodySizes As String() = {"147 bis 160 cm", "163 bis 175 cm", "178 bis 193 cm"}

        ''' <summary>Mittelwert der F-Latenz Gesunder in ms, je Größenklasse oder ein Wert für alle.</summary>
        Public Property Latency As Double()
        Public Property LatencyLimit As Double()
        ''' <summary>Höchster unauffälliger Abstand zwischen kürzester und längster F-Latenz in ms.</summary>
        Public Property DispersionLimit As Double
        ''' <summary>Modellannahme: Anteil der Reize mit F-Welle bei Gesunden.</summary>
        Public Property Persistence As Double
        ''' <summary>Am N. peronaeus sind seltene oder fehlende F-Wellen kein sicherer Befund.</summary>
        Public Property PersistenceCounts As Boolean = True

        Public ReadOnly Property DependsOnSize As Boolean
            Get
                Return Latency.Length > 1
            End Get
        End Property

        Public Function Index(bodySize As Integer) As Integer
            Return If(DependsOnSize, bodySize, 0)
        End Function
    End Class

    Public NotInheritable Class Nerve
        Public Property Id As NerveId
        Public Property Name As String = ""
        ''' <summary>Blick auf Arm oder Bein im Schema.</summary>
        Public Property View As String = ""
        Public Property Motor As NerveStudy
        Public Property Sensory As NerveStudy
        ''' <summary>Typische Engstelle, leer wenn keine hinterlegt ist.</summary>
        Public Property LesionName As String = ""
        Public Property Lesion As LesionSite

        ''' <summary>Richtwerte der F-Welle; Nothing, wenn sie an diesem Nerv nicht gemessen wird.</summary>
        Public Property F As FWaveNorm

        Private _fStudy As NerveStudy

        ''' <summary>Messung der F-Welle: wie motorisch, aber nur vom untersten Reizort und mit der Kathode zum Rückenmark.</summary>
        Public ReadOnly Property FStudy As NerveStudy
            Get
                If F Is Nothing Then Return Nothing
                If _fStudy Is Nothing Then
                    _fStudy = New NerveStudy With {
                        .Title = $"{Name}, F-Welle", .F = F, .DistalMm = Motor.DistalMm, .HalfCurrent = {Motor.HalfCurrent(0)},
                        .Latency = Motor.Latency, .LatencyLimit = Motor.LatencyLimit, .MainSource = Motor.MainSource,
                        .Velocity = Motor.Velocity, .VelocityLimit = Motor.VelocityLimit,
                        .Amplitude = Motor.Amplitude, .AmplitudeLimit = Motor.AmplitudeLimit,
                        .Points = Motor.Points.Where(Function(p) p.Key = "1" OrElse Not p.IsStimulus).
                            Select(Function(p) If(p.Key = "1", New NervePoint(p.Key, p.Name, p.X, p.Y, "Gleicher Ort wie bei der motorischen Messung, aber mit gedrehtem Reizblock: Die Kathode (−) zeigt zum Rückenmark, die Anode (+) zur Ableitung."), p)).ToArray()}
                End If
                Return _fStudy
            End Get
        End Property

        ''' <summary>Gewünschte Messung; gibt es sie an diesem Nerv nicht, die andere.</summary>
        Public Function Study(sensoryWanted As Boolean) As NerveStudy
            If sensoryWanted Then Return If(Sensory, Motor)
            Return If(Motor, Sensory)
        End Function
    End Class

    ''' <summary>
    ''' Die sechs Standardnerven. Orte und Beispielwerte nach Baum (Neurophysiologie in der Praxis, 2. Auflage).
    ''' Wo eine Leitlinie Zahlen nennt, gelten diese: Karpaltunnelsyndrom (AWMF 005-003, 2022) und Kubitaltunnelsyndrom
    ''' (AWMF 005-009, 2017), beide mit Beteiligung der DGKN, sonst Leitlinien Klinische Neurophysiologie (im Auftrag der DGKN, 2014).
    ''' Die distale Latenz des N. radialis stammt von Milnik, weil sie zum gezeigten Reiz- und Ableitort passt.
    ''' </summary>
    Public Module NerveCatalog

        Public Const SourceBook As String = "Baum"
        Public Const SourceGuideline As String = "Leitlinie"

        Public Const SourceMilnik As String = "Milnik"

        ''' <summary>Hauttemperatur, für die die Grenzwerte gelten.</summary>
        Public Const NormalTemperature As Double = 34

        ''' <summary>Unter dieser Hauttemperatur soll nicht gemessen werden (DGKN: ideal sind 32 bis 34 °C).</summary>
        Public Const MinimumTemperature As Double = 32

        Public ReadOnly All As Nerve() = {
            New Nerve With {
                .Id = NerveId.Median, .Name = "N. medianus", .View = "Arm, Beugeseite",
                .LesionName = "Karpaltunnelsyndrom", .Lesion = LesionSite.Distal,
                .F = New FWaveNorm With {.Latency = {26.6}, .LatencyLimit = {31}, .DispersionLimit = 4, .Persistence = 0.85},
                .Motor = New NerveStudy With {
                    .Title = "N. medianus, motorisch", .DistalMm = 65, .SegmentMm = {230, 120}, .HalfCurrent = {15, 19, 18},
                    .Latency = 3.5, .Velocity = 55, .Amplitude = 12, .LatencyLimit = 4.2, .MainSource = SourceGuideline, .VelocityLimit = 49, .AmplitudeLimit = 2.9,
                    .Points = {
                        P("1", "Handgelenk", 430, 101, "Beugeseite, zwischen den Sehnen von M. flexor carpi radialis und M. palmaris longus. Die Kathode liegt 6,5 cm von der Ableitelektrode entfernt."),
                        P("2", "Ellenbeuge", 190, 86, "Medial der Bizepssehne."),
                        P("3", "Oberarm", 75, 77, "Innenseite des Oberarms, unterhalb des M. biceps brachii. Der Nerv liegt hier oberflächlich."),
                        P("A", "Aktiv", 513, 151, "M. abductor pollicis brevis am Daumenballen, mitten auf dem Muskelbauch über der Endplattenregion."),
                        P("R", "Referenz", 572, 173, "Sehnenansatz am Daumengrundgelenk, 3 bis 4 cm distal der Ableitelektrode."),
                        P("E", "Erde", 474, 101, "Gehört zwischen Reiz- und Ableitelektrode.")}},
                .Sensory = New NerveStudy With {
                    .Title = "N. medianus, sensibel (antidrom)", .Sensory = True, .DistalMm = 140, .HalfCurrent = {9},
                    .Velocity = 55, .Amplitude = 12.1, .VelocityLimit = 46.9, .MainSource = SourceGuideline, .AmplitudeLimit = 2,
                    .Points = {
                        P("1", "Handgelenk", 430, 101, "Gleicher Ort wie motorisch, 13 bis 15 cm von der Ableitelektrode."),
                        P("A", "Aktiv", 626, 139, "Ringelektrode am Zeige- oder Mittelfinger."),
                        P("R", "Referenz", 664, 143, "Ringelektrode ein Fingerglied weiter distal."),
                        P("E", "Erde", 520, 108, "Gehört zwischen Reiz- und Ableitelektrode.")}}},
            New Nerve With {
                .Id = NerveId.Ulnar, .Name = "N. ulnaris", .View = "Arm, Beugeseite",
                .LesionName = "Sulcus-ulnaris-Syndrom", .Lesion = LesionSite.UpperSegment,
                .F = New FWaveNorm With {.Latency = {27.0}, .LatencyLimit = {31}, .DispersionLimit = 4, .Persistence = 0.92},
                .Motor = New NerveStudy With {
                    .Title = "N. ulnaris, motorisch", .DistalMm = 70, .SegmentMm = {200, 110}, .HalfCurrent = {11, 19, 14},
                    .Latency = 2.7, .Velocity = 58.1, .Amplitude = 12, .LatencyLimit = 3.5, .VelocityLimit = 48, .AmplitudeLimit = 2.5,
                    .SlowingLimit = 18, .SlowingName = "Sulcus langsamer als Unterarm um",
                    .Points = {
                        P("1", "Handgelenk", 428, 75, "Neben der Sehne des M. flexor carpi ulnaris, etwa 7 cm von der Ableitelektrode."),
                        P("2", "Unter dem Sulcus", 232, 65, "5 bis 6 cm distal des Sulcus ulnaris am Ellenbogen. Der Nerv liegt tief: senkrecht drücken, bei Bedarf 0,5 ms Reizdauer."),
                        P("3", "Über dem Sulcus", 80, 64, "Innenseite des Oberarms, 5 bis 6 cm proximal des Sulcus und mehr als 10 cm von Reizort 2. Den N. medianus nicht mitreizen."),
                        P("A", "Aktiv", 526, 53, "M. abductor digiti minimi, 2 bis 3 cm distal des Handgelenks."),
                        P("R", "Referenz", 590, 50, "Kleinfingergrundgelenk."),
                        P("E", "Erde", 474, 74, "Gehört zwischen Reiz- und Ableitelektrode.")}},
                .Sensory = New NerveStudy With {
                    .Title = "N. ulnaris, sensibel (antidrom)", .Sensory = True, .DistalMm = 130, .HalfCurrent = {9},
                    .Velocity = 54.1, .Amplitude = 10, .VelocityLimit = 43.1, .AmplitudeLimit = 2,
                    .Points = {
                        P("1", "Handgelenk", 428, 75, "Radial der Sehne des M. flexor carpi ulnaris."),
                        P("A", "Aktiv", 611, 45, "Ringelektrode am Kleinfinger."),
                        P("R", "Referenz", 640, 38, "Ringelektrode am Fingerendglied."),
                        P("E", "Erde", 510, 68, "Gehört zwischen Reiz- und Ableitelektrode.")}}},
            New Nerve With {
                .Id = NerveId.Radial, .Name = "N. radialis", .View = "Arm, Streckseite",
                .LesionName = "Druckläsion am Oberarm", .Lesion = LesionSite.UpperSegment,
                .Motor = New NerveStudy With {
                    .Title = "N. radialis, motorisch", .DistalMm = 150, .SegmentMm = {180, 120}, .HalfCurrent = {36, 36, 36},
                    .Latency = 2.5, .Velocity = 68, .Amplitude = 6, .LatencyLimit = 3.1, .MainSource = SourceMilnik, .VelocityLimit = 50, .AmplitudeLimit = 2,
                    .Points = {
                        P("1", "Ellenbeuge außen", 212, 65, "Laterale Ellenbeuge, medial des M. brachioradialis. Kräftig senkrecht drücken, bei Bedarf 0,5 ms Reizdauer."),
                        P("2", "Oberarm außen", 110, 61, "Außenseite des mittleren Oberarmdrittels, direkt am Knochen."),
                        P("3", "Achsel", 30, 121, "In der Axilla."),
                        P("A", "Aktiv", 372, 113, "M. extensor indicis, zwei bis drei Fingerbreit über dem Handgelenk."),
                        P("R", "Referenz", 428, 130, "Über der Ulna."),
                        P("E", "Erde", 296, 91, "Gehört zwischen Reiz- und Ableitelektrode.")}},
                .Sensory = New NerveStudy With {
                    .Title = "N. radialis, sensibel (antidrom)", .Sensory = True, .DistalMm = 100, .HalfCurrent = {9},
                    .Velocity = 65.1, .Amplitude = 16.1, .VelocityLimit = 54.1, .AmplitudeLimit = 2.5,
                    .Points = {
                        P("1", "Unterarm", 345, 67, "Distales Unterarmdrittel, 8 bis 9 cm über dem Processus styloideus radii, an der Kante des Radius."),
                        P("A", "Aktiv", 536, 59, "Handrücken zwischen Daumen und Zeigefinger, 9 bis 10 cm vom Reizort."),
                        P("R", "Referenz", 622, 60, "Streckseite des Zeigefingers."),
                        P("E", "Erde", 440, 72, "Gehört zwischen Reiz- und Ableitelektrode.")}}},
            New Nerve With {
                .Id = NerveId.Peroneal, .Name = "N. peronaeus", .View = "Bein, Außenseite",
                .LesionName = "Druckläsion am Fibulaköpfchen", .Lesion = LesionSite.UpperSegment,
                .F = New FWaveNorm With {.Latency = {43.0, 45.0, 48.0}, .LatencyLimit = {53.5, 56.9, 60.1}, .DispersionLimit = 6, .Persistence = 0.6, .PersistenceCounts = False},
                .Motor = New NerveStudy With {
                    .Title = "N. peronaeus, motorisch", .DistalMm = 80, .SegmentMm = {310, 100}, .HalfCurrent = {22, 22, 26},
                    .Latency = 3.9, .Velocity = 46.5, .Amplitude = 9.3, .LatencyLimit = 5.0, .VelocityLimit = 41.2, .AmplitudeLimit = 2.1,
                    .SlowingLimit = 10, .SlowingName = "Fibulaköpfchen langsamer um",
                    .Points = {
                        P("1", "Sprunggelenk", 476, 92, "Lateral der Sehne des M. tibialis anterior, etwa 8 cm von der Ableitelektrode."),
                        P("2", "Unter Fibulaköpfchen", 206, 106, "Distal des Fibulaköpfchens. Die Elektrode gegen den Knochen drücken."),
                        P("3", "Kniekehle außen", 100, 134, "Proximal des Fibulaköpfchens, mindestens 10 cm von Reizort 2. Oft ist mehr Reizstärke nötig."),
                        P("A", "Aktiv", 540, 101, "M. extensor digitorum brevis auf dem Fußrücken."),
                        P("R", "Referenz", 606, 82, "Kleinzehengrundgelenk."),
                        P("E", "Erde", 511, 97, "Gehört zwischen Reiz- und Ableitelektrode.")}},
                .Sensory = New NerveStudy With {
                    .Title = "N. peronaeus superficialis, sensibel (antidrom)", .Sensory = True, .DistalMm = 130, .HalfCurrent = {11},
                    .Velocity = 50.5, .Amplitude = 12, .VelocityLimit = 37.5, .AmplitudeLimit = 0,
                    .Points = {
                        P("1", "Unterschenkel", 390, 104, "10 bis 15 cm über dem Außenknöchel, vor dem M. peronaeus longus."),
                        P("A", "Aktiv", 523, 86, "Fußrücken, Übergang vom äußeren zum mittleren Drittel zwischen den Knöcheln."),
                        P("R", "Referenz", 555, 76, "2 bis 3 cm weiter distal."),
                        P("E", "Erde", 468, 98, "Gehört zwischen Reiz- und Ableitelektrode.")}}},
            New Nerve With {
                .Id = NerveId.Tibial, .Name = "N. tibialis", .View = "Bein, Innenseite",
                .LesionName = "Tarsaltunnelsyndrom", .Lesion = LesionSite.Distal,
                .F = New FWaveNorm With {.Latency = {43.5, 47.0, 50.0}, .LatencyLimit = {55, 58, 65}, .DispersionLimit = 6, .Persistence = 0.96},
                .Motor = New NerveStudy With {
                    .Title = "N. tibialis, motorisch", .DistalMm = 80, .SegmentMm = {400}, .HalfCurrent = {33, 41},
                    .Latency = 4.3, .Velocity = 47.5, .Amplitude = 15.1, .LatencyLimit = 5.1, .VelocityLimit = 40, .AmplitudeLimit = 2.9,
                    .Points = {
                        P("1", "Innenknöchel", 481, 137, "Hinter dem Malleolus medialis, etwa 8 cm von der Ableitelektrode."),
                        P("2", "Kniekehle", 120, 139, "Etwa mittig, bis 1 cm lateral. Der Nerv liegt tief: mehr Reizstärke, bei Bedarf 0,5 ms Reizdauer."),
                        P("A", "Aktiv", 556, 113, "M. abductor hallucis im Fußgewölbe. Bei positiver Vorwelle die Elektrode versetzen oder vom M. flexor hallucis brevis ableiten."),
                        P("R", "Referenz", 608, 65, "Großzehengrundgelenk."),
                        P("E", "Erde", 518, 139, "Gehört zwischen Reiz- und Ableitelektrode.")}}},
            New Nerve With {
                .Id = NerveId.Sural, .Name = "N. suralis", .View = "Bein, Außenseite",
                .Sensory = New NerveStudy With {
                    .Title = "N. suralis, sensibel (antidrom)", .Sensory = True, .DistalMm = 150, .HalfCurrent = {11},
                    .Velocity = 51, .Amplitude = 20.9, .VelocityLimit = 40, .AmplitudeLimit = 4.5,
                    .Points = {
                        P("1", "Wade", 364, 143, "Unteres Drittel des Unterschenkels, 1 bis 2 cm lateral der Mittellinie, etwa 15 cm über der Ableitelektrode."),
                        P("A", "Aktiv", 492, 153, "Zwischen Außenknöchel und Achillessehne."),
                        P("R", "Referenz", 530, 151, "3 bis 4 cm weiter distal."),
                        P("E", "Erde", 436, 129, "Gehört zwischen Reiz- und Ableitelektrode.")}}}}

        Private Function P(key As String, name As String, x As Single, y As Single, text As String) As NervePoint
            Return New NervePoint(key, name, x, y, text)
        End Function

        Public Function ById(id As NerveId) As Nerve
            Return All.First(Function(n) n.Id = id)
        End Function

    End Module

End Namespace
