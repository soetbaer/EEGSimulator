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

    ''' <summary>Reizort, Elektrode oder Erde im Nervenschema (Koordinaten im Feld 760 × 124).</summary>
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
        ''' <summary>Latenz und Tempo stammen aus einer Leitlinie mit Beteiligung der DGKN statt aus dem Lehrbuch.</summary>
        Public Property GuidelineLimits As Boolean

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

    Public NotInheritable Class Nerve
        Public Property Id As NerveId
        Public Property Name As String = ""
        ''' <summary>Blick auf Arm oder Bein im Schema.</summary>
        Public Property View As String = ""
        Public Property IsArm As Boolean
        Public Property Motor As NerveStudy
        Public Property Sensory As NerveStudy
        ''' <summary>Typische Engstelle, leer wenn keine hinterlegt ist.</summary>
        Public Property LesionName As String = ""
        Public Property Lesion As LesionSite

        ''' <summary>Gewünschte Messung; gibt es sie an diesem Nerv nicht, die andere.</summary>
        Public Function Study(sensoryWanted As Boolean) As NerveStudy
            If sensoryWanted Then Return If(Sensory, Motor)
            Return If(Motor, Sensory)
        End Function
    End Class

    ''' <summary>
    ''' Die sechs Standardnerven. Orte und Beispielwerte nach Baum (Neurophysiologie in der Praxis, 2. Auflage).
    ''' Wo eine Leitlinie mit Beteiligung der DGKN Zahlen nennt, gelten diese: Karpaltunnelsyndrom (AWMF 005-003, 2022)
    ''' und Kubitaltunnelsyndrom (AWMF 005-009, 2017).
    ''' </summary>
    Public Module NerveCatalog

        Public Const SourceBook As String = "Baum"
        Public Const SourceGuideline As String = "Leitlinie"

        ''' <summary>Ab dieser Hauttemperatur gelten die Grenzwerte.</summary>
        Public Const NormalTemperature As Double = 34

        ''' <summary>Leitlinie Kubitaltunnel: So viel langsamer (m/s) als am Unterarm darf der Ellenbogenabschnitt höchstens sein.</summary>
        Public Const UlnarSlowingLimit As Double = 18

        Public ReadOnly All As Nerve() = {
            New Nerve With {
                .Id = NerveId.Median, .Name = "N. medianus", .View = "Arm, Beugeseite", .IsArm = True,
                .LesionName = "Karpaltunnelsyndrom", .Lesion = LesionSite.Distal,
                .Motor = New NerveStudy With {
                    .Title = "N. medianus, motorisch", .DistalMm = 65, .SegmentMm = {230, 120}, .HalfCurrent = {16, 20, 19},
                    .Latency = 3.5, .Velocity = 55, .Amplitude = 12, .LatencyLimit = 4.2, .GuidelineLimits = True, .VelocityLimit = 49, .AmplitudeLimit = 2.9,
                    .Points = {
                        P("1", "Handgelenk", 560, 63, "Beugeseite, zwischen den Sehnen von M. flexor carpi radialis und M. palmaris longus. Die Kathode liegt 6,5 cm von der Ableitelektrode entfernt."),
                        P("2", "Ellenbeuge", 330, 62, "Medial der Bizepssehne."),
                        P("3", "Oberarm", 170, 62, "Innenseite des Oberarms, unterhalb des M. biceps brachii. Der Nerv liegt hier oberflächlich."),
                        P("A", "Aktiv", 640, 80, "M. abductor pollicis brevis am Daumenballen, mitten auf dem Muskelbauch über der Endplattenregion."),
                        P("R", "Referenz", 684, 80, "Sehnenansatz am Daumengrundgelenk, 3 bis 4 cm distal der Ableitelektrode."),
                        P("E", "Erde", 600, 70, "Gehört zwischen Reiz- und Ableitelektrode.")}},
                .Sensory = New NerveStudy With {
                    .Title = "N. medianus, sensibel (antidrom)", .Sensory = True, .DistalMm = 140, .HalfCurrent = {9},
                    .Velocity = 55, .Amplitude = 12.1, .VelocityLimit = 46.9, .GuidelineLimits = True, .AmplitudeLimit = 2,
                    .Points = {
                        P("1", "Handgelenk", 560, 63, "Gleicher Ort wie motorisch, 13 bis 15 cm von der Ableitelektrode."),
                        P("A", "Aktiv", 690, 54, "Ringelektrode am Zeige- oder Mittelfinger."),
                        P("R", "Referenz", 722, 54, "Ringelektrode ein Fingerglied weiter distal."),
                        P("E", "Erde", 625, 60, "Gehört zwischen Reiz- und Ableitelektrode.")}}},
            New Nerve With {
                .Id = NerveId.Ulnar, .Name = "N. ulnaris", .View = "Arm, Beugeseite", .IsArm = True,
                .LesionName = "Sulcus-ulnaris-Syndrom", .Lesion = LesionSite.UpperSegment,
                .Motor = New NerveStudy With {
                    .Title = "N. ulnaris, motorisch", .DistalMm = 70, .SegmentMm = {200, 110}, .HalfCurrent = {16, 27, 20},
                    .Latency = 2.7, .Velocity = 58.1, .Amplitude = 12, .LatencyLimit = 3.5, .VelocityLimit = 48, .AmplitudeLimit = 2.5,
                    .Points = {
                        P("1", "Handgelenk", 560, 50, "Neben der Sehne des M. flexor carpi ulnaris, etwa 7 cm von der Ableitelektrode."),
                        P("2", "Unter dem Sulcus", 375, 50, "Knapp distal des Sulcus ulnaris am Ellenbogen. Der Nerv liegt tief: senkrecht drücken, bei Bedarf 0,5 ms Reizdauer."),
                        P("3", "Über dem Sulcus", 265, 46, "Innenseite des Oberarms, mehr als 10 cm von Reizort 2. Den N. medianus nicht mitreizen."),
                        P("A", "Aktiv", 636, 46, "M. abductor digiti minimi, 2 bis 3 cm distal des Handgelenks."),
                        P("R", "Referenz", 690, 44, "Kleinfingergrundgelenk."),
                        P("E", "Erde", 598, 50, "Gehört zwischen Reiz- und Ableitelektrode.")}},
                .Sensory = New NerveStudy With {
                    .Title = "N. ulnaris, sensibel (antidrom)", .Sensory = True, .DistalMm = 130, .HalfCurrent = {9},
                    .Velocity = 54.1, .Amplitude = 10, .VelocityLimit = 43.1, .AmplitudeLimit = 2,
                    .Points = {
                        P("1", "Handgelenk", 560, 50, "Radial der Sehne des M. flexor carpi ulnaris."),
                        P("A", "Aktiv", 690, 44, "Ringelektrode am Kleinfinger."),
                        P("R", "Referenz", 722, 48, "Ringelektrode am Fingerendglied."),
                        P("E", "Erde", 625, 48, "Gehört zwischen Reiz- und Ableitelektrode.")}}},
            New Nerve With {
                .Id = NerveId.Radial, .Name = "N. radialis", .View = "Arm, Streckseite", .IsArm = True,
                .LesionName = "Druckläsion am Oberarm", .Lesion = LesionSite.UpperSegment,
                .Motor = New NerveStudy With {
                    .Title = "N. radialis, motorisch", .DistalMm = 70, .SegmentMm = {180, 120}, .HalfCurrent = {26, 25, 22},
                    .Latency = 2.0, .Velocity = 68, .Amplitude = 6, .LatencyLimit = 2.6, .VelocityLimit = 50, .AmplitudeLimit = 2,
                    .Points = {
                        P("1", "Ellenbeuge außen", 350, 76, "Laterale Ellenbeuge, medial des M. brachioradialis. Kräftig senkrecht drücken, bei Bedarf 0,5 ms Reizdauer."),
                        P("2", "Oberarm außen", 200, 80, "Außenseite des mittleren Oberarmdrittels, direkt am Knochen."),
                        P("3", "Achsel", 60, 66, "In der Axilla."),
                        P("A", "Aktiv", 500, 66, "M. extensor indicis, zwei bis drei Fingerbreit über dem Handgelenk."),
                        P("R", "Referenz", 535, 50, "Über der Ulna."),
                        P("E", "Erde", 425, 72, "Gehört zwischen Reiz- und Ableitelektrode.")}},
                .Sensory = New NerveStudy With {
                    .Title = "N. radialis, sensibel (antidrom)", .Sensory = True, .DistalMm = 100, .HalfCurrent = {9},
                    .Velocity = 65.1, .Amplitude = 16.1, .VelocityLimit = 54.1, .AmplitudeLimit = 2.5,
                    .Points = {
                        P("1", "Unterarm", 500, 80, "Distales Unterarmdrittel, 8 bis 9 cm über dem Processus styloideus radii, an der Kante des Radius."),
                        P("A", "Aktiv", 632, 76, "Handrücken zwischen Daumen und Zeigefinger, 9 bis 10 cm vom Reizort."),
                        P("R", "Referenz", 700, 58, "Streckseite des Zeigefingers."),
                        P("E", "Erde", 568, 78, "Gehört zwischen Reiz- und Ableitelektrode.")}}},
            New Nerve With {
                .Id = NerveId.Peroneal, .Name = "N. peronaeus", .View = "Bein, Außenseite", .IsArm = False,
                .LesionName = "Druckläsion am Fibulaköpfchen", .Lesion = LesionSite.UpperSegment,
                .Motor = New NerveStudy With {
                    .Title = "N. peronaeus, motorisch", .DistalMm = 80, .SegmentMm = {310, 100}, .HalfCurrent = {18, 21, 26},
                    .Latency = 3.9, .Velocity = 46.5, .Amplitude = 9.3, .LatencyLimit = 5.0, .VelocityLimit = 41.2, .AmplitudeLimit = 2.1,
                    .Points = {
                        P("1", "Sprunggelenk", 592, 66, "Lateral der Sehne des M. tibialis anterior, etwa 8 cm von der Ableitelektrode."),
                        P("2", "Unter Fibulaköpfchen", 375, 66, "Distal des Fibulaköpfchens. Die Elektrode gegen den Knochen drücken."),
                        P("3", "Kniekehle außen", 285, 64, "Proximal des Fibulaköpfchens, mindestens 8 cm von Reizort 2, hier 10 cm. Oft ist mehr Reizstärke nötig."),
                        P("A", "Aktiv", 664, 60, "M. extensor digitorum brevis auf dem Fußrücken."),
                        P("R", "Referenz", 716, 62, "Kleinzehengrundgelenk."),
                        P("E", "Erde", 628, 64, "Gehört zwischen Reiz- und Ableitelektrode.")}},
                .Sensory = New NerveStudy With {
                    .Title = "N. peronaeus superficialis, sensibel (antidrom)", .Sensory = True, .DistalMm = 130, .HalfCurrent = {10},
                    .Velocity = 50.5, .Amplitude = 12, .VelocityLimit = 37.5, .AmplitudeLimit = 0,
                    .Points = {
                        P("1", "Unterschenkel", 470, 60, "10 bis 15 cm über dem Außenknöchel, vor dem M. peronaeus longus."),
                        P("A", "Aktiv", 612, 62, "Fußrücken, Übergang vom äußeren zum mittleren Drittel zwischen den Knöcheln."),
                        P("R", "Referenz", 650, 60, "2 bis 3 cm weiter distal."),
                        P("E", "Erde", 545, 62, "Gehört zwischen Reiz- und Ableitelektrode.")}}},
            New Nerve With {
                .Id = NerveId.Tibial, .Name = "N. tibialis", .View = "Bein, Innenseite", .IsArm = False,
                .LesionName = "Tarsaltunnelsyndrom", .Lesion = LesionSite.Distal,
                .Motor = New NerveStudy With {
                    .Title = "N. tibialis, motorisch", .DistalMm = 80, .SegmentMm = {400}, .HalfCurrent = {18, 32},
                    .Latency = 4.3, .Velocity = 47.5, .Amplitude = 15.1, .LatencyLimit = 5.1, .VelocityLimit = 40, .AmplitudeLimit = 2.9,
                    .Points = {
                        P("1", "Innenknöchel", 592, 80, "Hinter dem Malleolus medialis, etwa 8 cm von der Ableitelektrode."),
                        P("2", "Kniekehle", 325, 78, "Etwa mittig, bis 1 cm lateral. Der Nerv liegt tief: mehr Reizstärke, bei Bedarf 0,5 ms Reizdauer."),
                        P("A", "Aktiv", 660, 78, "M. abductor hallucis im Fußgewölbe. Bei positiver Vorwelle die Elektrode versetzen oder vom M. flexor hallucis brevis ableiten."),
                        P("R", "Referenz", 714, 72, "Großzehengrundgelenk."),
                        P("E", "Erde", 626, 84, "Gehört zwischen Reiz- und Ableitelektrode.")}}},
            New Nerve With {
                .Id = NerveId.Sural, .Name = "N. suralis", .View = "Bein, Außenseite hinten", .IsArm = False,
                .Sensory = New NerveStudy With {
                    .Title = "N. suralis, sensibel (antidrom)", .Sensory = True, .DistalMm = 150, .HalfCurrent = {10},
                    .Velocity = 51, .Amplitude = 20.9, .VelocityLimit = 40, .AmplitudeLimit = 4.5,
                    .Points = {
                        P("1", "Wade", 420, 80, "Unteres Drittel des Unterschenkels, 1 bis 2 cm lateral der Mittellinie, etwa 15 cm über der Ableitelektrode."),
                        P("A", "Aktiv", 584, 80, "Zwischen Außenknöchel und Achillessehne."),
                        P("R", "Referenz", 624, 84, "3 bis 4 cm weiter distal."),
                        P("E", "Erde", 505, 82, "Gehört zwischen Reiz- und Ableitelektrode.")}}}}

        Private Function P(key As String, name As String, x As Single, y As Single, text As String) As NervePoint
            Return New NervePoint(key, name, x, y, text)
        End Function

        Public Function ById(id As NerveId) As Nerve
            Return All.First(Function(n) n.Id = id)
        End Function

    End Module

End Namespace
