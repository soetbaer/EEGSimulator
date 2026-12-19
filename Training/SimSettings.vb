Option Strict On

Imports System.Drawing
Imports System.Globalization
Imports NeuroSim.Simulation
Imports NeuroSim.UI

Namespace Training

    ''' <summary>Alle Einstellungen, die der Benutzer verändern kann.</summary>
    Public NotInheritable Class SimSettings
        Public Property LowCutTc As Double = 0.3        ' Zeitkonstante in s; 0 = aus
        Public Property HighCutHz As Double = 70        ' 0 = aus
        Public Property Notch As Boolean
        Public Property EcgFilter As Boolean
        Public Property Sensitivity As Double = 7       ' µV/mm, nur EEG-Kanäle
        ''' <summary>Empfindlichkeit des EKG-Kanals in µV/mm, unabhängig von der Amplitude des EEG.</summary>
        Public Property EcgSensitivity As Double = 70
        Public Property Parts As New HashSet(Of SignalPart)
        Public Property ShowRaw As Boolean
        Public Property ShowRemoved As Boolean
        ''' <summary>Gewählte Verschaltung (Montage), siehe Montages.</summary>
        Public Property MontageId As String = Montages.Excerpt
        ''' <summary>Index des gewählten Kanals in der aktuellen Verschaltung (für die Frequenz-Ansicht).</summary>
        Public Property SelectedChannel As Integer = 7
        ''' <summary>Elektrodenimpedanzen in kΩ (Reihenfolge wie Head.Names).</summary>
        Public Property Impedances As Double() = CType(EegSimulator.DefaultImpedances.Clone(), Double())
        ''' <summary>Gelbrücke zwischen F3 und C3 (zu niedrige Impedanz).</summary>
        Public Property SaltBridge As Boolean
        ''' <summary>Provokation: Augen öffnen und schließen, Hyperventilation oder Fotostimulation.</summary>
        Public Property Provocation As Provocation = Provocation.None

        Public ReadOnly Property LowCutHz As Double
            Get
                Return If(LowCutTc > 0, 1.0 / (2.0 * Math.PI * LowCutTc), 0.0)
            End Get
        End Property

        ''' <summary>Setzt die Impedanz einer Elektrode (für Lektions-Voreinstellungen).</summary>
        Public Function WithImpedance(electrodeName As String, kOhm As Double) As SimSettings
            Impedances(Head.Index(electrodeName)) = kOhm
            Return Me
        End Function

        Public ReadOnly Property Montage As Montage
            Get
                Return Montages.Get(MontageId)
            End Get
        End Property

        ''' <summary>Wählt Verschaltung und Kanal (nach Beschriftung, z. B. "P3-O1").</summary>
        Public Function WithMontage(montageId As String, channelLabel As String) As SimSettings
            Me.MontageId = montageId
            SelectedChannel = Math.Max(0, Montage.IndexOf(channelLabel))
            Return Me
        End Function

        ''' <summary>Wählt die Provokation (für Lektions-Voreinstellungen).</summary>
        Public Function WithProvocation(p As Provocation) As SimSettings
            Provocation = p
            Return Me
        End Function

        Public Function Clone() As SimSettings
            Dim c = DirectCast(MemberwiseClone(), SimSettings)
            c.Parts = New HashSet(Of SignalPart)(Parts)
            c.Impedances = CType(Impedances.Clone(), Double())
            Return c
        End Function
    End Class

    ''' <summary>Auswahllisten und deutschsprachige Beschriftungen.</summary>
    Public Module FilterText

        Public ReadOnly De As CultureInfo = CultureInfo.GetCultureInfo("de-DE")

        ''' <summary>Zeitkonstanten (s). 0 = aus.</summary>
        Public ReadOnly LowCutOptions As Double() = {0, 2.0, 1.0, 0.3, 0.1, 0.03}
        ''' <summary>HiCut in Hz. 0 = aus.</summary>
        Public ReadOnly HighCutOptions As Double() = {0, 100, 70, 50, 35, 30, 20, 15}
        ''' <summary>Empfindlichkeit in µV/mm.</summary>
        Public ReadOnly SensitivityOptions As Double() = {2, 3, 5, 7, 10, 15, 20, 30, 50, 70, 100}
        ''' <summary>Empfindlichkeit des EKG-Kanals in µV/mm (Klick auf die EKG-Kurve).</summary>
        Public ReadOnly EcgSensitivityOptions As Double() = {20, 30, 50, 70, 100, 150, 200, 300}
        ''' <summary>Wählbare Elektrodenimpedanzen in kΩ.</summary>
        Public ReadOnly ImpedanceOptions As Double() = {2, 3, 5, 10, 15, 25, 50}

        Public Function Hz(f As Double) As String
            If f < 1 Then Return f.ToString("0.00", De)
            If f < 10 Then Return f.ToString("0.0", De)
            Return f.ToString("0", De)
        End Function

        Public Function Tc(t As Double) As String
            Return t.ToString("0.0##", De)
        End Function

        Public Function LowCutLabel(tcSec As Double) As String
            If tcSec <= 0 Then Return "Aus  (kein LowCut)"
            Dim f = 1.0 / (2 * Math.PI * tcSec)
            Return $"{Hz(f)} Hz   ·   TC {Tc(tcSec)} s"
        End Function

        Public Function HighCutLabel(f As Double) As String
            If f <= 0 Then Return "Aus  (kein HiCut)"
            Return $"{Hz(f)} Hz"
        End Function

        Public Function SensLabel(s As Double) As String
            Return $"{s.ToString("0", De)} µV/mm"
        End Function

        ''' <summary>Auswahl der Provokation in der Reihenfolge der Auswahlliste.</summary>
        Public ReadOnly ProvocationOptions As Provocation() = {
            Provocation.None, Provocation.EyesOpenClose,
            Provocation.HvNormal, Provocation.HvBuildUp, Provocation.HvAbsence,
            Provocation.PhoticDriving, Provocation.PhotoParoxysmal, Provocation.PhotoMyogenic}

        Public Function ProvocationLabel(p As Provocation) As String
            Select Case p
                Case Provocation.EyesOpenClose : Return "Augen öffnen und schließen"
                Case Provocation.HvNormal : Return "HV: leichte Verlangsamung"
                Case Provocation.HvBuildUp : Return "HV: deutliche Verlangsamung"
                Case Provocation.HvAbsence : Return "HV: Absence"
                Case Provocation.PhoticDriving : Return "FS: Photic Driving"
                Case Provocation.PhotoParoxysmal : Return "FS: fotoparoxysmale Reaktion"
                Case Provocation.PhotoMyogenic : Return "FS: fotomyogene Reaktion"
                Case Else : Return "Keine (Ruhe-EEG)"
            End Select
        End Function

    End Module

    ''' <summary>Beschreibung eines Signal-Bausteins für Oberfläche und Erklärungen.</summary>
    Public NotInheritable Class PartDescriptor
        Public Property Part As SignalPart
        Public Property Label As String
        Public Property Color As Color
        Public Property IsBrain As Boolean
        Public Property TypicalHz As Double
        Public Property Hint As String
    End Class

    Public Module PartCatalog

        Public ReadOnly All As PartDescriptor() = {
            New PartDescriptor With {.Part = SignalPart.Delta, .Label = "Delta-Herd (1–3 Hz)", .Color = Theme.ColDelta, .IsBrain = True, .TypicalHz = 1.5,
                .Hint = "Langsame Wellen links zentral, am größten unter C3 – z. B. bei einer Läsion."},
            New PartDescriptor With {.Part = SignalPart.Theta, .Label = "Theta (6 Hz)", .Color = Theme.ColTheta, .IsBrain = True, .TypicalHz = 6,
                .Hint = "Zwischenwellen, z. B. bei Müdigkeit."},
            New PartDescriptor With {.Part = SignalPart.Alpha, .Label = "Alpha (10 Hz)", .Color = Theme.ColAlpha, .IsBrain = True, .TypicalHz = 10,
                .Hint = "Grundrhythmus bei geschlossenen Augen, hinten betont."},
            New PartDescriptor With {.Part = SignalPart.Beta, .Label = "Beta (20 Hz)", .Color = Theme.ColBeta, .IsBrain = True, .TypicalHz = 20,
                .Hint = "Schnelle, niedrige Wellen, frontozentral betont."},
            New PartDescriptor With {.Part = SignalPart.Spikes, .Label = "Spikes (spitze Potentiale)", .Color = Theme.ColSpike, .IsBrain = True, .TypicalHz = 25,
                .Hint = "Oberflächennegative Spike-Wave-Komplexe, Herd unter C3 (in bipolaren Reihen Phasenumkehr bei C3)."},
            New PartDescriptor With {.Part = SignalPart.Blinks, .Label = "Augenblinzeln", .Color = Theme.ColBlink, .IsBrain = False, .TypicalHz = 1.0,
                .Hint = "Fp1 und Fp2 werden positiv: in der Längsreihe große Ausschläge nach unten in den vordersten Kanälen. Tritt bei offenen Augen auf."},
            New PartDescriptor With {.Part = SignalPart.Sweat, .Label = "Schwitzartefakt / Drift", .Color = Theme.ColDrift, .IsBrain = False, .TypicalHz = 0.25,
                .Hint = "Sehr langsames Wandern der Grundlinie (unter 0,5 Hz)."},
            New PartDescriptor With {.Part = SignalPart.Emg, .Label = "Muskelartefakt (EMG)", .Color = Theme.ColFast, .IsBrain = False, .TypicalHz = 70,
                .Hint = "Schnelles »Gekritzel« durch Muskelanspannung, frontal und temporal."},
            New PartDescriptor With {.Part = SignalPart.Hum, .Label = "50-Hz-Einstreuung (Netz)", .Color = Theme.ColHum, .IsBrain = False, .TypicalHz = 50,
                .Hint = "Netzstörung aus der Umgebung. Wie stark sie im EEG erscheint, hängt von den Impedanzen ab."},
            New PartDescriptor With {.Part = SignalPart.Ecg, .Label = "EKG-Artefakt", .Color = Theme.ColEcg, .IsBrain = False, .TypicalHz = 12,
                .Hint = "Kleine Zacken im Takt des Herzschlags. In dieser Simulation in der Ohrreferenz am größten."},
            New PartDescriptor With {.Part = SignalPart.EyeMovement, .Label = "Augenbewegungen (seitlich)", .Color = Theme.ColEyeMove, .IsBrain = False, .TypicalHz = 0.5,
                .Hint = "Blick nach links und rechts: F7 und F8 schlagen gegensinnig aus (Hornhaut-Netzhaut-Dipol)."},
            New PartDescriptor With {.Part = SignalPart.Chewing, .Label = "Kauen", .Color = Theme.ColChew, .IsBrain = False, .TypicalHz = 60,
                .Hint = "Rhythmische Muskelschübe etwa 1- bis 2-mal pro Sekunde, temporal am stärksten."},
            New PartDescriptor With {.Part = SignalPart.Pulse, .Label = "Pulsartefakt (T4)", .Color = Theme.ColPulse, .IsBrain = False, .TypicalHz = 1.2,
                .Hint = "T4 liegt über einer Schlagader: langsame Wellen im Takt des Herzschlags, etwas nach der R-Zacke."},
            New PartDescriptor With {.Part = SignalPart.CableMove, .Label = "Kabelbewegung", .Color = Theme.ColCable, .IsBrain = False, .TypicalHz = 1.5,
                .Hint = "Die Kabel von P3, O1 und T5 werden bewegt: kurze Phasen mit großen, unregelmäßigen Ausschlägen."}
        }

        Public Function [Get](p As SignalPart) As PartDescriptor
            Return All.First(Function(d) d.Part = p)
        End Function

    End Module

End Namespace
