Option Strict On

Imports NeuroSim.Dsp
Imports NeuroSim.Services
Imports NeuroSim.Simulation
Imports NeuroSim.Training
Imports Xunit

''' <summary>
''' Prüft die Zahlen, auf die sich die Lektionstexte stützen: Filter, Simulation, Update-Funktion.
''' </summary>
Public Class NeuroSimTests

    Private Const Fs As Double = EegSimulator.SampleRate
    Private Shared ReadOnly Sim As New EegSimulator()

    ' ---------- Filter ----------

    <Theory>
    <InlineData(2.0)>
    <InlineData(1.0)>
    <InlineData(0.3)>
    <InlineData(0.1)>
    <InlineData(0.03)>
    Public Sub LowCut_laesst_an_der_Grenzfrequenz_70_Prozent_durch(tc As Double)
        Dim s As New SimSettings With {.LowCutTc = tc}
        Dim chain = FilterChain.Create(s.LowCutHz, 0, False, Fs)
        Assert.InRange(chain.Magnitude(s.LowCutHz), 0.7, 0.715)
    End Sub

    <Fact>
    Public Sub Zeitkonstante_0_3_s_entspricht_0_53_Hz()
        Dim s As New SimSettings With {.LowCutTc = 0.3}
        Assert.InRange(s.LowCutHz, 0.525, 0.535)
    End Sub

    <Theory>
    <InlineData(100.0)>
    <InlineData(70.0)>
    <InlineData(35.0)>
    <InlineData(15.0)>
    Public Sub HiCut_laesst_an_der_Grenzfrequenz_70_Prozent_durch(f As Double)
        Dim chain = FilterChain.Create(0, f, False, Fs)
        Assert.InRange(chain.Magnitude(f), 0.7, 0.715)
    End Sub

    <Fact>
    Public Sub HiCut_70_Hz_hilft_kaum_gegen_50_Hz()
        Dim chain = FilterChain.Create(0, 70, False, Fs)
        Assert.True(chain.Magnitude(50) > 0.85)
    End Sub

    <Fact>
    Public Sub Kerbfilter_entfernt_50_Hz_und_schont_die_Umgebung()
        Dim chain = FilterChain.Create(0, 0, True, Fs)
        Assert.True(chain.Magnitude(50) < 0.01)
        Assert.True(chain.Magnitude(40) > 0.9)
        Assert.True(chain.Magnitude(10) > 0.99)
    End Sub

    ' ---------- Aussagen der Lektionen ----------

    <Fact>
    Public Sub HiCut_15_Hz_nimmt_dem_Spike_rund_40_Prozent_der_Hoehe()
        Dim rest = Explainer.MeasurePassThrough(Sim, SignalPart.Spikes, FilterChain.Create(0, 15, False, Fs))
        Assert.InRange(rest, 0.5, 0.68)
    End Sub

    <Fact>
    Public Sub HiCut_70_Hz_laesst_den_Spike_fast_unveraendert()
        Dim rest = Explainer.MeasurePassThrough(Sim, SignalPart.Spikes, FilterChain.Create(0, 70, False, Fs))
        Assert.True(rest > 0.9)
    End Sub

    <Fact>
    Public Sub LowCut_TC_0_03_s_laesst_vom_Delta_Herd_weniger_als_ein_Drittel()
        Dim s As New SimSettings With {.LowCutTc = 0.03}
        Dim rest = Explainer.MeasurePassThrough(Sim, SignalPart.Delta, FilterChain.Create(s.LowCutHz, 0, False, Fs))
        Assert.True(rest < 0.33)
    End Sub

    <Fact>
    Public Sub LowCut_TC_0_3_s_laesst_einen_Teil_des_Schwitzartefakts_stehen()
        Dim s As New SimSettings With {.LowCutTc = 0.3}
        Dim rest = Explainer.MeasurePassThrough(Sim, SignalPart.Sweat, FilterChain.Create(s.LowCutHz, 0, False, Fs))
        Assert.InRange(rest, 0.2, 0.7)
    End Sub

    ' ---------- Simulation ----------

    Private Shared Function MaxAbsDifference(a As Double(), b As Double()) As Double
        Dim m = 0.0
        For i = 0 To a.Length - 1
            m = Math.Max(m, Math.Abs(a(i) - b(i)))
        Next
        Return m
    End Function

    Private Shared Function MaxAbs(a As Double()) As Double
        Dim m = 0.0
        For i = CInt(5 * Fs) To a.Length - 1
            m = Math.Max(m, Math.Abs(a(i)))
        Next
        Return m
    End Function

    Private Shared Function Channel(montageId As String, label As String, parts As SignalPart(), Optional z As Double() = Nothing,
                                    Optional saltBridge As Boolean = False) As Double()
        Dim m = Montages.Get(montageId)
        Dim index = m.IndexOf(label)
        Assert.True(index >= 0, $"Kanal {label} fehlt in {montageId}")
        Return Sim.Mix(m, parts, z, saltBridge)(index)
    End Function

    Private Shared ReadOnly NothingOn As SignalPart() = Array.Empty(Of SignalPart)()

    <Fact>
    Public Sub Netzbrumm_haengt_vom_Impedanz_Unterschied_ab()
        Dim humOnly = New SignalPart() {SignalPart.Hum}

        ' gleiche Impedanzen: kein Brumm im Kanal
        Dim equal = Enumerable.Repeat(5.0, Head.Count).ToArray()
        Assert.True(MaxAbsDifference(Channel(Montages.Excerpt, "F3-C3", humOnly, equal), Channel(Montages.Excerpt, "F3-C3", NothingOn, equal)) < 0.000001)

        ' C3 schlecht: Brumm in F3-C3
        Dim unequal = CType(equal.Clone(), Double())
        unequal(Head.Index("C3")) = 25
        Assert.True(MaxAbsDifference(Channel(Montages.Excerpt, "F3-C3", humOnly, unequal), Channel(Montages.Excerpt, "F3-C3", NothingOn, unequal)) > 20)
    End Sub

    <Fact>
    Public Sub EKG_Filter_findet_die_Herzschlaege()
        Dim m = Montages.Get(Montages.Excerpt)
        Dim raw = Sim.Mix(m, New SignalPart() {SignalPart.Ecg})
        Dim peaks = EcgArtifactRemover.DetectRPeaks(raw(m.EcgChannel), Fs)
        Assert.InRange(peaks.Count, Sim.TrueBeats.Count - 2, Sim.TrueBeats.Count)
    End Sub

    ' ---------- Verschaltungen ----------

    <Fact>
    Public Sub Verschaltungen_haben_mindestens_18_Kanaele_und_das_EKG_zuletzt()
        For Each id In {Montages.Longitudinal, Montages.Transverse, Montages.Ear, Montages.Vertex, Montages.Average, Montages.Source}
            Dim m = Montages.Get(id)
            Assert.True(m.Channels.Count - 1 >= 18, id)
            Assert.Equal(m.Channels.Count - 1, m.EcgChannel)
        Next
    End Sub

    <Fact>
    Public Sub Laengsreihe_folgt_der_DGKN_Empfehlung()
        Dim labels = Montages.Get(Montages.Longitudinal).Channels.Select(Function(c) c.Label).ToArray()
        Assert.Equal({"Fp2-F8", "F8-T4", "T4-T6", "T6-O2", "Fp1-F7", "F7-T3", "T3-T5", "T5-O1",
                      "Fp2-F4", "F4-C4", "C4-P4", "P4-O2", "Fp1-F3", "F3-C3", "C3-P3", "P3-O1", "Fz-Cz", "Cz-Pz", "EKG"}, labels)
    End Sub

    <Fact>
    Public Sub Jeder_EEG_Kanal_ist_eine_Differenz()
        ' Die Gewichte jedes EEG-Kanals ergeben zusammen null: Was an allen Elektroden gleich ist, fällt heraus.
        For Each m In Montages.All
            For Each c In m.Channels
                If c.Kind = ChannelKind.Eeg Then Assert.True(Math.Abs(c.Weights.Sum()) < 0.000000001, $"{m.Id} {c.Label}")
            Next
        Next
    End Sub

    <Fact>
    Public Sub Bipolare_Reihe_zeigt_Phasenumkehr_bei_C3()
        Dim spikes = New SignalPart() {SignalPart.Spikes}
        Dim first = Array.IndexOf(Sim.PartSignal(SignalPart.Spikes), Sim.PartSignal(SignalPart.Spikes).Max())
        ' oberflächennegativer Herd unter C3: F3-C3 positiv (Ausschlag nach unten), C3-P3 negativ (nach oben)
        Assert.True(Channel(Montages.Longitudinal, "F3-C3", spikes)(first) > 80)
        Assert.True(Channel(Montages.Longitudinal, "C3-P3", spikes)(first) < -80)
        Assert.True(Channel(Montages.Transverse, "Cz-C3", spikes)(first) > 80)
        Assert.True(Channel(Montages.Transverse, "C3-T3", spikes)(first) < -80)
    End Sub

    <Fact>
    Public Sub Referenzableitung_zeigt_den_Herd_am_groessten_in_C3()
        Dim spikes = New SignalPart() {SignalPart.Spikes}
        Dim c3 = MaxAbs(Channel(Montages.Ear, "C3-A1", spikes))
        For Each other In {"F3-A1", "P3-A1", "T3-A1", "C4-A2"}
            Assert.True(c3 > 2 * MaxAbs(Channel(Montages.Ear, other, spikes)), other)
        Next
    End Sub

    <Fact>
    Public Sub Vertexreferenz_traegt_den_Herd_in_alle_Kanaele()
        ' Cz liegt im Feld des Herdes: rechts erscheint ein Ausschlag in Gegenrichtung, in der Ohrreferenz nicht
        Dim spikes = New SignalPart() {SignalPart.Spikes}
        Dim first = Array.IndexOf(Sim.PartSignal(SignalPart.Spikes), Sim.PartSignal(SignalPart.Spikes).Max())
        Assert.True(Channel(Montages.Vertex, "T4-Cz", spikes)(first) > 25)
        Assert.True(Math.Abs(Channel(Montages.Ear, "T4-A2", spikes)(first)) < 15)
    End Sub

    ''' <summary>Größter Ausschlag, den die Bausteine allein in einem Kanal erzeugen (ohne Grundrauschen).</summary>
    Private Shared Function Amplitude(montageId As String, label As String, parts As SignalPart()) As Double
        Return MaxAbsDifference(Channel(montageId, label, parts), Channel(montageId, label, NothingOn))
    End Function

    <Fact>
    Public Sub Quellenableitung_verkleinert_ausgebreitetes_Alpha()
        Dim alpha = New SignalPart() {SignalPart.Alpha}
        Assert.True(Amplitude(Montages.Source, "O1-Q", alpha) < 0.6 * Amplitude(Montages.Ear, "O1-A1", alpha))
        Assert.True(Amplitude(Montages.Source, "O1-Q", alpha) < 0.75 * Amplitude(Montages.Average, "O1-AV", alpha))
    End Sub

    <Fact>
    Public Sub Quellenableitung_zeigt_den_Herd_fast_nur_in_C3()
        Dim spikes = New SignalPart() {SignalPart.Spikes}
        Dim c3 = Amplitude(Montages.Source, "C3-Q", spikes)
        For Each other In {"F3-Q", "P3-Q", "T3-Q", "Cz-Q", "C4-Q"}
            Assert.True(Amplitude(Montages.Source, other, spikes) < 0.2 * c3, other)
        Next
    End Sub

    <Fact>
    Public Sub Ohrreferenz_holt_Alpha_in_die_Stirnkanaele()
        Dim alpha = New SignalPart() {SignalPart.Alpha}
        Assert.True(Amplitude(Montages.Ear, "Fp1-A1", alpha) > 3 * Amplitude(Montages.Longitudinal, "Fp1-F3", alpha))
    End Sub

    <Fact>
    Public Sub Durchschnittsreferenz_traegt_Blinzeln_in_alle_Kanaele()
        Dim blinks = New SignalPart() {SignalPart.Blinks}
        ' okzipital entsteht kein Blinzeln; in der Durchschnittsreferenz erscheint es dort trotzdem
        Assert.True(Amplitude(Montages.Average, "O1-AV", blinks) > 20)
        Assert.True(Amplitude(Montages.Ear, "O1-A1", blinks) < 20)
    End Sub

    <Fact>
    Public Sub EKG_Artefakt_ist_in_der_Ohrreferenz_groesser_als_in_der_Laengsreihe()
        Dim maxGain = Function(id As String) Montages.Get(id).Channels.Max(Function(c) Math.Abs(EegSimulator.EcgArtifactGain(c)))
        Assert.True(maxGain(Montages.Ear) > 2 * maxGain(Montages.Longitudinal))
    End Sub

    <Fact>
    Public Sub Gleichtakt_erscheint_nur_an_den_einzelnen_Eingaengen()
        Dim hum = New SignalPart() {SignalPart.Hum}
        Dim equal = Enumerable.Repeat(3.0, Head.Count).ToArray()
        ' am einzelnen Eingang rund 1000 µV Netzstörung, im Ausgang (Differenz) praktisch nichts
        Assert.True(MaxAbs(Channel(Montages.Amplifier, "P3 (1:20)", hum, equal)) > 800)
        Assert.True(MaxAbsDifference(Channel(Montages.Amplifier, "P3-O1", hum, equal), Channel(Montages.Amplifier, "P3-O1", NothingOn, equal)) < 0.000001)
    End Sub

    <Fact>
    Public Sub Gelbruecke_macht_den_Kanal_zwischen_den_Elektroden_flach()
        Dim parts = New SignalPart() {SignalPart.Alpha, SignalPart.Beta, SignalPart.Delta}
        Dim normal = MaxAbs(Channel(Montages.Longitudinal, "F3-C3", parts))
        Dim bridged = MaxAbs(Channel(Montages.Longitudinal, "F3-C3", parts, Nothing, True))
        Assert.True(bridged < 0.15 * normal)
    End Sub

    ' ---------- Lektionen ----------

    <Fact>
    Public Sub Lektionen_haben_gueltige_Voreinstellungen()
        Dim lessons = LessonCatalog.Create()
        Assert.Equal(36, lessons.Count)
        For Each les In lessons
            Assert.NotEqual("", les.Chapter)
            Assert.Contains(les.Preset.LowCutTc, LowCutOptions)
            Assert.Contains(les.Preset.HighCutHz, HighCutOptions)
            Assert.Contains(les.Preset.Sensitivity, SensitivityOptions)
            Assert.Equal(Head.Count, les.Preset.Impedances.Length)
            For Each z In les.Preset.Impedances
                Assert.Contains(z, ImpedanceOptions)
            Next
            Assert.Contains(les.Preset.MontageId, Montages.All.Select(Function(m) m.Id))
            Assert.InRange(les.Preset.SelectedChannel, 0, les.Preset.Montage.Channels.Count - 1)
            ' Alpha (Augen zu) und Augenblinzeln (Augen auf) nicht gemeinsam voreinstellen
            Assert.False(les.Preset.Parts.Contains(SignalPart.Alpha) AndAlso les.Preset.Parts.Contains(SignalPart.Blinks))
        Next
    End Sub

    ' ---------- Provokation und weitere Artefakte ----------

    ''' <summary>Effektivwert eines Kanals zwischen zwei Zeitpunkten (s).</summary>
    Private Shared Function Rms(x As Double(), fromSec As Double, toSec As Double) As Double
        Dim a = CInt(fromSec * Fs), b = CInt(toSec * Fs)
        Dim sum = 0.0
        For i = a To b - 1 : sum += x(i) * x(i) : Next
        Return Math.Sqrt(sum / (b - a))
    End Function

    Private Shared Function ChannelWith(montageId As String, label As String, parts As SignalPart(), p As Provocation) As Double()
        Dim m = Montages.Get(montageId)
        Dim index = m.IndexOf(label)
        Assert.True(index >= 0, $"Kanal {label} fehlt in {montageId}")
        Return Sim.Mix(m, parts, Nothing, False, p)(index)
    End Function

    ''' <summary>Anteil, den die Provokation allein in einem Kanal erzeugt (Differenz zu ohne Provokation).</summary>
    Private Shared Function ProvocationOnly(montageId As String, label As String, parts As SignalPart(), p As Provocation) As Double()
        Dim withP = ChannelWith(montageId, label, parts, p)
        Dim without = ChannelWith(montageId, label, parts, Provocation.None)
        Return withP.Zip(without, Function(a, b) a - b).ToArray()
    End Function

    <Fact>
    Public Sub Augen_auf_blockiert_den_Alpha_Rhythmus()
        Dim alpha = New SignalPart() {SignalPart.Alpha}
        Dim o1 = ChannelWith(Montages.Ear, "O1-A1", alpha, Provocation.EyesOpenClose)
        ' Augen zu (0–3,5 s) gegen Augen auf (4,2–6,8 s, nach dem Lidschlag), auf mehreren Seiten
        For page = 10 To 50 Step 10
            Assert.True(Rms(o1, page + 4.2, page + 6.8) < 0.45 * Rms(o1, page + 0.5, page + 3.4), $"Seite {page}")
        Next
    End Sub

    <Fact>
    Public Sub Augen_auf_und_zu_wird_markiert()
        Dim m = ProvocationPlan.Markers(Provocation.EyesOpenClose)
        Assert.Contains(m, Function(x) x.Text = "Augen auf" AndAlso Math.Abs(x.Time - 3.5) < 0.001)
        Assert.Contains(m, Function(x) x.Text = "Augen zu" AndAlso Math.Abs(x.Time - 7.0) < 0.001)
        Assert.True(ProvocationPlan.EyesOpen(15.0))
        Assert.False(ProvocationPlan.EyesOpen(18.0))
    End Sub

    <Fact>
    Public Sub HV_Build_up_waechst_und_bildet_sich_zurueck()
        Dim fz = ProvocationOnly(Montages.Ear, "Fz-A2", NothingOn, Provocation.HvBuildUp)
        Dim before = Rms(fz, 0, 2), peak = Rms(fz, 32, 42), after = Rms(fz, 58, 65)
        Assert.True(peak > 50, $"Höhepunkt {peak}")
        Assert.True(before < 0.05 * peak)
        Assert.True(after < 0.15 * peak)
        ' frontal betont
        Dim o1 = ProvocationOnly(Montages.Ear, "O1-A1", NothingOn, Provocation.HvBuildUp)
        Assert.True(Rms(o1, 32, 42) < 0.5 * peak)
    End Sub

    <Fact>
    Public Sub HV_Erwachsene_nur_leichte_Verlangsamung()
        Dim mild = ProvocationOnly(Montages.Ear, "Fz-A2", NothingOn, Provocation.HvNormal)
        Dim build = ProvocationOnly(Montages.Ear, "Fz-A2", NothingOn, Provocation.HvBuildUp)
        Assert.True(Rms(mild, 32, 42) < 0.25 * Rms(build, 32, 42))
    End Sub

    <Fact>
    Public Sub Absence_dauert_von_24_bis_33_s_und_ist_frontal_am_groessten()
        Dim fz = ProvocationOnly(Montages.Ear, "Fz-A2", NothingOn, Provocation.HvAbsence)
        Dim mild = ProvocationOnly(Montages.Ear, "Fz-A2", NothingOn, Provocation.HvNormal)
        Dim sw = fz.Zip(mild, Function(a, b) a - b).ToArray()
        Assert.True(Rms(sw, 25, 32) > 60)
        Assert.True(Rms(sw, 14, 23.5) < 1)
        Assert.True(Rms(sw, 34, 40) < 1)
        Dim o1 = ProvocationOnly(Montages.Ear, "O1-A1", NothingOn, Provocation.HvAbsence)
        Dim o1Mild = ProvocationOnly(Montages.Ear, "O1-A1", NothingOn, Provocation.HvNormal)
        Assert.True(Rms(o1.Zip(o1Mild, Function(a, b) a - b).ToArray(), 25, 32) < 0.6 * Rms(sw, 25, 32))
    End Sub

    <Fact>
    Public Sub Absence_hat_etwa_3_Komplexe_pro_Sekunde()
        Dim fz = ProvocationOnly(Montages.Ear, "Fz-A2", NothingOn, Provocation.HvAbsence)
        Dim mild = ProvocationOnly(Montages.Ear, "Fz-A2", NothingOn, Provocation.HvNormal)
        ' Spitzen zählen: oberflächennegativ, also Minima unter −100 µV mit Abstand
        Dim count = 0, last = -1000
        For i = CInt(ProvocationPlan.AbsenceStart * Fs) To CInt(ProvocationPlan.AbsenceEnd * Fs)
            Dim v = fz(i) - mild(i)
            If v < -100 AndAlso i - last > CInt(0.25 * Fs) Then count += 1 : last = i
        Next
        Dim perSecond = count / (ProvocationPlan.AbsenceEnd - ProvocationPlan.AbsenceStart)
        Assert.InRange(perSecond, 2.5, 3.6)
    End Sub

    <Fact>
    Public Sub Photic_Driving_ist_bei_10_Hz_am_staerksten_und_hinten()
        Dim o1 = ProvocationOnly(Montages.Ear, "O1-A1", NothingOn, Provocation.PhoticDriving)
        Dim at = Function(start As Double) Rms(o1, start + 1, start + 5)
        Dim hz2 = at(2), hz10 = at(22), hz25 = at(52)
        Assert.True(hz10 > 1.5 * hz2, $"10 Hz {hz10}, 2 Hz {hz2}")
        Assert.True(hz10 > 1.5 * hz25, $"10 Hz {hz10}, 25 Hz {hz25}")
        Assert.True(Rms(o1, 8, 11.9) < 0.5)                     ' Pause ohne Blitze
        Dim fz = ProvocationOnly(Montages.Ear, "Fz-A2", NothingOn, Provocation.PhoticDriving)
        Assert.True(Rms(fz, 23, 27) < 0.2 * hz10)
    End Sub

    <Fact>
    Public Sub Fotoparoxysmale_Reaktion_endet_kurz_nach_dem_Stopp()
        Dim trains = ProvocationPlan.Trains(Provocation.PhotoParoxysmal)
        Dim stopped = trains.First(Function(t) t.Hz = 15)
        Assert.Equal(ProvocationPlan.PprStimStop, stopped.Stop)
        Assert.True(stopped.Start < ProvocationPlan.PprStart AndAlso ProvocationPlan.PprStart < ProvocationPlan.PprStimStop)
        ' nach dem Abbruch geht es von oben weiter (60 Hz, dann absteigend)
        Assert.Equal(60.0, trains(4).Hz)
        Assert.True(trains(5).Hz < trains(4).Hz)
        Dim drivingOnly = ProvocationOnly(Montages.Ear, "Fz-A2", NothingOn, Provocation.PhoticDriving)
        Dim ppr = ProvocationOnly(Montages.Ear, "Fz-A2", NothingOn, Provocation.PhotoParoxysmal)
        Assert.True(Rms(ppr, 33, 34) > 50)
        Assert.True(Rms(ppr, 35, 41) < 1)
        Assert.True(Rms(drivingOnly, 33, 34) < 5)
    End Sub

    <Fact>
    Public Sub Fotomyogene_Reaktion_ist_vorne_und_endet_mit_der_Serie()
        Dim fp1 = ProvocationOnly(Montages.Excerpt, "Fp1-F3", NothingOn, Provocation.PhotoMyogenic)
        Dim drive = ProvocationOnly(Montages.Excerpt, "Fp1-F3", NothingOn, Provocation.PhoticDriving)
        Dim myo = fp1.Zip(drive, Function(a, b) a - b).ToArray()
        Assert.True(Rms(myo, 33, 37) > 3)
        Assert.True(Rms(myo, 37.2, 41.9) < 0.01)
        Assert.True(Rms(myo, 2, 7) < 0.01)                     ' 2-Hz-Serie: keine Reaktion
    End Sub

    <Fact>
    Public Sub Seitliche_Augenbewegung_ist_links_und_rechts_gegensinnig()
        Dim eye = New SignalPart() {SignalPart.EyeMovement}
        Dim f7 = Amplitude(Montages.Ear, "F7-A1", eye)
        Assert.True(f7 > 40)
        Dim left = Channel(Montages.Ear, "F7-A1", eye)
        Dim right = Channel(Montages.Ear, "F8-A2", eye)
        Dim corr = 0.0
        For i = 0 To left.Length - 1 : corr += left(i) * right(i) : Next
        Assert.True(corr < 0)
        ' Phasenumkehr bei F7 in der Längsreihe
        Dim gazeMax = Array.IndexOf(Sim.PartSignal(SignalPart.EyeMovement), Sim.PartSignal(SignalPart.EyeMovement).Max())
        Dim a = Channel(Montages.Longitudinal, "Fp1-F7", eye)(gazeMax), b = Channel(Montages.Longitudinal, "F7-T3", eye)(gazeMax)
        Assert.True(a * b < 0)
    End Sub

    <Fact>
    Public Sub Pulsartefakt_betrifft_nur_Kanaele_mit_T4()
        Dim pulse = New SignalPart() {SignalPart.Pulse}
        Assert.True(Amplitude(Montages.Longitudinal, "F8-T4", pulse) > 20)
        Assert.True(Amplitude(Montages.Longitudinal, "T4-T6", pulse) > 20)
        Assert.True(Amplitude(Montages.Longitudinal, "Fp2-F8", pulse) < 0.001)
        Assert.True(Amplitude(Montages.Longitudinal, "C4-P4", pulse) < 0.001)
    End Sub

    <Fact>
    Public Sub Kauen_ist_temporal_staerker_als_zentral()
        Dim chew = New SignalPart() {SignalPart.Chewing}
        Assert.True(Amplitude(Montages.Longitudinal, "F7-T3", chew) > 3 * Amplitude(Montages.Longitudinal, "C3-P3", chew))
    End Sub

    <Fact>
    Public Sub Kabelbewegung_betrifft_nur_die_bewegten_Elektroden()
        Dim cable = New SignalPart() {SignalPart.CableMove}
        Assert.True(Amplitude(Montages.Ear, "P3-A1", cable) > 50)
        Assert.True(Amplitude(Montages.Ear, "P4-A2", cable) < 0.001)
    End Sub

    <Fact>
    Public Sub Lektionen_mit_Provokation_oeffnen_den_Signal_Reiter()
        For Each les In LessonCatalog.Create().Where(Function(l) l.Preset.Provocation <> Provocation.None)
            Assert.Equal(Lesson.TabSignal, les.RightTab)
            Assert.Contains(les.Preset.Provocation, ProvocationOptions)
        Next
    End Sub

    <Fact>
    Public Sub Lektionen_verweisen_nur_auf_vorhandene_Reiter()
        Dim tabs = {"»Ableitung«", "»Gerät«", "»Signal«"}
        For Each les In LessonCatalog.Create()
            Assert.InRange(les.RightTab, Lesson.TabLead, Lesson.TabSignal)
            If les.ShowImpedances Then Assert.Equal(Lesson.TabLead, les.RightTab)
            For Each b In les.Blocks.Where(Function(x) x.Text IsNot Nothing)
                For Each part In b.Text.Split("Reiter ").Skip(1)
                    Assert.Contains(tabs, Function(t) part.StartsWith(t))
                Next
            Next
        Next
    End Sub

    <Fact>
    Public Sub Kapitel_stehen_in_einem_Stueck()
        ' Die Kapitelübersicht fasst aufeinanderfolgende Lektionen zusammen: Kein Kapitel darf zweimal beginnen.
        Dim chapters = LessonCatalog.Create().Select(Function(l) l.Chapter).ToList()
        Dim starts = Enumerable.Range(0, chapters.Count).Count(Function(i) i = 0 OrElse chapters(i) <> chapters(i - 1))
        Assert.Equal(6, starts)
        Assert.Equal(starts, chapters.Distinct().Count())
    End Sub

    ' ---------- Update-Funktion ----------

    <Fact>
    Public Sub Versionsnummer_wird_mit_und_ohne_v_gelesen()
        Assert.Equal(New Version(1, 2, 0), Updater.ParseVersion("v1.2.0"))
        Assert.Equal(New Version(1, 0, 1), Updater.ParseVersion("1.0.1"))
        Assert.Equal(New Version(2, 0, 0), Updater.ParseVersion("V2"))
        Assert.Null(Updater.ParseVersion("abc"))
    End Sub

    <Fact>
    Public Sub Neuestes_Release_wird_aus_der_Weiterleitung_gelesen()
        Dim info = Updater.ParseLatestLocation("https://github.com/soetbaer/EEGSimulator/releases/tag/1.0.1", New Version(1, 0, 0))
        Assert.True(info.IsNewer)
        Assert.Equal("https://github.com/soetbaer/EEGSimulator/releases/download/1.0.1/NeuroSim.exe", info.DownloadUrl)
        Assert.False(Updater.ParseLatestLocation("https://github.com/soetbaer/EEGSimulator/releases/tag/v1.0.1", New Version(1, 0, 1)).IsNewer)
    End Sub

    <Fact>
    Public Sub Weiterleitung_ohne_Release_oder_auf_fremde_Adresse_wird_abgelehnt()
        Assert.Null(Updater.ParseLatestLocation("https://github.com/soetbaer/EEGSimulator/releases", New Version(1, 0, 0)))
        Assert.Null(Updater.ParseLatestLocation("https://example.com/soetbaer/EEGSimulator/releases/tag/9.0.0", New Version(1, 0, 0)))
        Assert.Null(Updater.ParseLatestLocation("https://github.com/soetbaer/EEGSimulator/releases/tag/9.0.0/../../x", New Version(1, 0, 0)))
    End Sub

    <Fact>
    Public Sub Pruefsumme_wird_aus_der_sha256_Datei_gelesen()
        Dim hash = New String("a"c, 60) & "0F9b"
        Assert.Equal(hash.ToLowerInvariant(), Updater.ParseSha256(hash & "  NeuroSim.exe" & vbLf))
        Assert.Null(Updater.ParseSha256("keine Prüfsumme"))
        Assert.Null(Updater.ParseSha256(New String("z"c, 64)))
    End Sub

    ''' <summary>Liefert ohne Netzwerk immer dieselbe Antwort.</summary>
    Private NotInheritable Class FakeHandler
        Inherits Net.Http.HttpMessageHandler

        Private ReadOnly _data As Byte()
        Private ReadOnly _status As Net.HttpStatusCode

        Public Sub New(data As Byte(), Optional status As Net.HttpStatusCode = Net.HttpStatusCode.OK)
            _data = data
            _status = status
        End Sub

        Protected Overrides Function SendAsync(request As Net.Http.HttpRequestMessage, cancellationToken As Threading.CancellationToken) As Task(Of Net.Http.HttpResponseMessage)
            Return Task.FromResult(New Net.Http.HttpResponseMessage(_status) With {.Content = New Net.Http.ByteArrayContent(_data)})
        End Function
    End Class

    Private Shared Function FakeExe(Optional size As Integer = 1200000) As Byte()
        Dim data(size - 1) As Byte
        data(0) = CByte(AscW("M"c))
        data(1) = CByte(AscW("Z"c))
        Return data
    End Function

    Private Shared Function HashOf(data As Byte()) As String
        Return Convert.ToHexString(Security.Cryptography.SHA256.HashData(data))
    End Function

    ''' <summary>Führt den Download gegen eine vorgegebene Antwort aus. Rückgabe: Fehler (oder Nothing) und ob die Zieldatei existiert.</summary>
    Private Shared Async Function TryDownload(data As Byte(), sha As String, Optional status As Net.HttpStatusCode = Net.HttpStatusCode.OK,
                                              Optional cancelled As Boolean = False) As Task(Of (Fehler As Exception, DateiDa As Boolean))
        Dim target = IO.Path.Combine(IO.Path.GetTempPath(), "NeuroSim-Test-" & Guid.NewGuid().ToString("N"))
        Try
            Dim err As Exception = Nothing
            Using client As New Net.Http.HttpClient(New FakeHandler(data, status))
                Try
                    Await Updater.DownloadVerifiedAsync(client, "https://example.invalid/NeuroSim.exe", sha, target, Nothing, New Threading.CancellationToken(cancelled))
                Catch ex As Exception
                    err = ex
                End Try
            End Using
            Return (err, IO.File.Exists(target))
        Finally
            IO.File.Delete(target)
        End Try
    End Function

    <Fact>
    Public Async Function Download_mit_passender_Pruefsumme_wird_angenommen() As Task
        Dim data = FakeExe()
        Dim r = Await TryDownload(data, HashOf(data))
        Assert.Null(r.Fehler)
        Assert.True(r.DateiDa)
    End Function

    <Theory>
    <InlineData(Nothing)>
    <InlineData("")>
    <InlineData("keine Prüfsumme")>
    <InlineData("0000000000000000000000000000000000000000000000000000000000000000")>
    Public Async Function Download_ohne_oder_mit_falscher_Pruefsumme_wird_verworfen(sha As String) As Task
        Dim r = Await TryDownload(FakeExe(), sha)
        Assert.IsType(Of UpdateVerificationException)(r.Fehler)
        Assert.False(r.DateiDa)
    End Function

    <Fact>
    Public Async Function Download_unvollstaendig_oder_kein_Programm_wird_verworfen() As Task
        Dim small = FakeExe(1000)
        Dim r = Await TryDownload(small, HashOf(small))
        Assert.IsType(Of IO.InvalidDataException)(r.Fehler)
        Assert.False(r.DateiDa)
        Dim noExe(1199999) As Byte
        r = Await TryDownload(noExe, HashOf(noExe))
        Assert.IsType(Of IO.InvalidDataException)(r.Fehler)
        Assert.False(r.DateiDa)
    End Function

    <Fact>
    Public Async Function Download_Serverfehler_und_Abbruch_hinterlassen_keine_Datei() As Task
        Dim data = FakeExe()
        Dim r = Await TryDownload(data, HashOf(data), Net.HttpStatusCode.NotFound)
        Assert.IsType(Of Net.Http.HttpRequestException)(r.Fehler)
        Assert.False(r.DateiDa)
        r = Await TryDownload(data, HashOf(data), cancelled:=True)
        Assert.IsAssignableFrom(Of OperationCanceledException)(r.Fehler)
        Assert.False(r.DateiDa)
    End Function

    Private Const ReleasesJson As String =
        "[{""tag_name"":""1.0.3"",""draft"":false,""prerelease"":false,""body"":""Kurz gesagt.\r\n\r\n## Neu\r\n- **Neues Kapitel:** Text mit `Code`.\r\n\r\n## Installation\r\n`NeuroSim.exe` herunterladen.\r\n\r\n## Hinweis\r\nKein Medizinprodukt.""}," &
        "{""tag_name"":""1.0.4-beta"",""draft"":false,""prerelease"":true,""body"":""## Neu\n- Vorschau""}," &
        "{""tag_name"":""1.0.2"",""draft"":false,""prerelease"":false,""body"":""## Geändert\n- EKG mit eigener Größe""}," &
        "{""tag_name"":""1.0.1"",""draft"":false,""prerelease"":false,""body"":""## Behoben\n- Alt""}]"

    <Fact>
    Sub ReleaseBody_LaesstInstallationUndHinweisWeg()
        Dim lines = Updater.ParseReleaseBody(String.Join(vbCrLf, "Kurz.", "", "## Neu", "- **A:** b `c`", "## Installation", "herunterladen", "## Hinweis", "xyz"))
        Assert.Equal(3, lines.Count)
        Assert.Equal(NoteKind.Text, lines(0).Kind)
        Assert.Equal(NoteKind.Heading, lines(1).Kind)
        Assert.Equal("Neu", lines(1).Text)
        Assert.Equal(NoteKind.Bullet, lines(2).Kind)
        Assert.Equal("**A:** b c", lines(2).Text)
        Assert.Equal("A: b c", lines(2).PlainText)
    End Sub

    <Fact>
    Sub Versionshinweise_EineVersion_OhneVersionsUeberschrift()
        Dim lines = Updater.BuildNoteLines(ReleasesJson, New Version(1, 0, 2), New Version(1, 0, 3))
        Assert.DoesNotContain(lines, Function(l) l.Kind = NoteKind.Version)
        Assert.Equal("Kurz gesagt.", lines(0).Text)
        Assert.DoesNotContain(lines, Function(l) l.PlainText.Contains("herunterladen") OrElse l.PlainText.Contains("Medizinprodukt"))
    End Sub

    <Fact>
    Sub Versionshinweise_UebersprungeneVersionen_NeuesteZuerst()
        Dim lines = Updater.BuildNoteLines(ReleasesJson, New Version(1, 0, 1), New Version(1, 0, 3))
        Dim heads = lines.Where(Function(l) l.Kind = NoteKind.Version).Select(Function(l) l.Text).ToArray()
        Assert.Equal({"Version 1.0.3", "Version 1.0.2"}, heads)
        Assert.DoesNotContain(lines, Function(l) l.Text = "Vorschau" OrElse l.Text = "Alt")
        Dim text = Updater.NotesAsText(lines)
        Assert.Contains("• Neues Kapitel: Text mit Code.", text)
        Assert.Contains("• EKG mit eigener Größe", text)
    End Sub

    <Fact>
    Sub Versionshinweise_UngueltigeAntwort_Leer()
        Assert.Empty(Updater.BuildNoteLines("kein json", New Version(1, 0, 0), New Version(1, 0, 3)))
        Assert.Empty(Updater.BuildNoteLines("{""message"":""API rate limit exceeded""}", New Version(1, 0, 0), New Version(1, 0, 3)))
        Assert.Empty(Updater.BuildNoteLines("", New Version(1, 0, 0), New Version(1, 0, 3)))
    End Sub

    ' ---------- Neurographie ----------

    Private Shared Function NerveSet(id As NerveId, Optional sensory As Boolean = False, Optional finding As NerveFinding = NerveFinding.Healthy) As NerveSettings
        Dim s As New NerveSettings With {.NerveId = id, .Sensory = sensory, .Finding = finding}
        s.SetSupramaximal()
        Return s
    End Function

    Private Shared Function Abnormal(s As NerveSettings) As String()
        Return NerveReport.Rows(s, NerveSimulator.Compute(s)).Where(Function(r) r.State = ValueState.Abnormal).Select(Function(r) r.Name).ToArray()
    End Function

    <Fact>
    Public Sub Neurographie_gesunde_Nerven_liegen_im_Grenzbereich()
        For Each n In NerveCatalog.All
            For Each sensory In {False, True}
                If If(sensory, n.Sensory, n.Motor) Is Nothing Then Continue For
                Dim s = NerveSet(n.Id, sensory)
                Dim r = NerveSimulator.Compute(s)
                Assert.True(r.AllMeasurable, n.Name)
                Assert.Empty(Abnormal(s))
                Assert.Empty(NerveReport.TechnicalProblems(s, r))
            Next
        Next
    End Sub

    <Fact>
    Public Sub Neurographie_Werte_der_Leitlinien()
        Dim median = NerveCatalog.ById(NerveId.Median)
        Assert.Equal(65.0, median.Motor.DistalMm)
        Assert.Equal(4.2, median.Motor.LatencyLimit)
        Assert.Equal(46.9, median.Sensory.VelocityLimit)
        Assert.True(NerveCatalog.ById(NerveId.Ulnar).Motor.SegmentMm(1) > 100)
        Assert.Equal(18.0, NerveCatalog.ById(NerveId.Ulnar).Motor.SlowingLimit)
        Assert.Equal(10.0, NerveCatalog.ById(NerveId.Peroneal).Motor.SlowingLimit)
        Assert.True(NerveCatalog.ById(NerveId.Peroneal).Motor.SegmentMm(1) >= 100)
    End Sub

    <Fact>
    Public Sub Neurographie_ab_32_Grad_kein_technischer_Fehler_und_gesund()
        For Each n In NerveCatalog.All
            Dim s = NerveSet(n.Id, n.Motor Is Nothing)
            s.Temperature = 32
            Assert.Empty(NerveReport.TechnicalProblems(s, NerveSimulator.Compute(s)))
            Assert.Empty(Abnormal(s))
            s.Temperature = 31
            Assert.NotEmpty(NerveReport.TechnicalProblems(s, NerveSimulator.Compute(s)))
        Next
    End Sub

    <Fact>
    Public Sub Neurographie_geschaedigte_Markscheide_leitet_unter_30_Meter_je_Sekunde()
        For Each id In {NerveId.Median, NerveId.Ulnar, NerveId.Peroneal, NerveId.Tibial}
            Dim s = NerveSet(id, finding:=NerveFinding.Demyelination)
            Dim r = NerveSimulator.Compute(s)
            Assert.True(r.AllMeasurable)
            Assert.True(r.Velocity(s, 0) < 30)
        Next
    End Sub

    <Fact>
    Public Sub Neurographie_Beispielrechnung_im_Lektionstext()
        Dim s = NerveSet(NerveId.Median)
        Dim r = NerveSimulator.Compute(s)
        Assert.Equal("3,5", NerveReport.Num(r.Latency(s, 0), 1))
        Assert.Equal("7,7", NerveReport.Num(r.Latency(s, 1), 1))
        Assert.InRange(r.Velocity(s, 0), 54.5, 55.5)
    End Sub

    <Fact>
    Public Sub Neurographie_jeder_Befund_ist_auffaellig_ohne_technischen_Fehler()
        For Each n In NerveCatalog.All
            For Each f In NerveReport.FindingsFor(n).Where(Function(x) x <> NerveFinding.Healthy)
                Dim s = NerveSet(n.Id, n.Motor Is Nothing, f)
                s.Averages = 100
                If f = NerveFinding.Proximal Then
                    Assert.Empty(Abnormal(s))
                    s.FWave = True
                    Assert.Empty(NerveReport.TechnicalProblems(s, NerveSimulator.Compute(s)))
                End If
                Assert.True(Abnormal(s).Length > 0, $"{n.Name}: {f}")
            Next
        Next
    End Sub

    <Fact>
    Public Sub Neurographie_Ulnaris_vergleicht_Amplitude_unter_und_ueber_dem_Sulcus()
        Dim s = NerveSet(NerveId.Ulnar, finding:=NerveFinding.Entrapment)
        Dim r = NerveSimulator.Compute(s)
        Assert.Equal(100 * (1 - r.Traces(2).Amplitude / r.Traces(1).Amplitude), NerveReport.DropPercent(s, r), 6)
        Assert.Contains("Amplitudenabfall 2 bis 3", Abnormal(s))
        ' ein zu schwacher Reiz am Handgelenk darf den Vergleich nicht verändern
        Dim before = NerveReport.DropPercent(s, r)
        s.Currents(0) *= 0.6
        Assert.Equal(before, NerveReport.DropPercent(s, NerveSimulator.Compute(s)), 6)
    End Sub

    <Fact>
    Public Sub Neurographie_aktive_Elektrode_Minus_Referenz_Plus()
        For Each study In NerveCatalog.All.SelectMany(Function(n) {n.Motor, n.Sensory}).Where(Function(x) x IsNot Nothing)
            Assert.Equal("−", study.Points.Single(Function(p) p.Key = "A").Sign)
            Assert.Equal("+", study.Points.Single(Function(p) p.Key = "R").Sign)
            Assert.True(study.Points.Where(Function(p) p.IsStimulus OrElse p.Key = "E").All(Function(p) p.Sign = ""))
        Next
    End Sub

    <Fact>
    Public Sub Neurographie_Schema_Reizorte_von_distal_nach_proximal_im_Bild()
        For Each study In NerveCatalog.All.SelectMany(Function(n) {n.Motor, n.Sensory}).Where(Function(x) x IsNot Nothing)
            Assert.All(study.Points, Sub(p)
                                         Assert.InRange(p.X, 0.0F, 760.0F)
                                         Assert.InRange(p.Y, 0.0F, 200.0F)
                                     End Sub)
            ' Hand und Fuß liegen rechts: Referenz vor aktiver Elektrode, Erde dazwischen, Reizorte weiter links
            Dim at = Function(key As String) study.Points.Single(Function(p) p.Key = key).X
            Assert.True(at("R") > at("A") AndAlso at("A") > at("E") AndAlso at("E") > at("1"), study.Title)
            For i = 1 To study.Stimuli.Length - 1
                Assert.True(study.Stimuli(i).X < study.Stimuli(i - 1).X, study.Title)
            Next
        Next
    End Sub

    <Fact>
    Public Sub Neurographie_schwacher_Reiz_macht_Antwort_klein()
        Dim s = NerveSet(NerveId.Median)
        Dim full = NerveSimulator.Compute(s).Traces(0)
        Assert.Equal(1.0, full.Recruited, 6)
        s.Currents(0) *= 0.6
        Dim weak = NerveSimulator.Compute(s)
        Assert.True(weak.Traces(0).Amplitude < full.Amplitude * 0.8)
        Assert.NotEmpty(NerveReport.TechnicalProblems(s, weak))
    End Sub

    <Fact>
    Public Sub Neurographie_vertauschte_Pole_verlaengern_nur_die_Latenz()
        Dim s = NerveSet(NerveId.Median)
        Dim good = NerveSimulator.Compute(s)
        Dim dml = good.Latency(s, 0), speed = good.Velocity(s, 0)
        s.Swapped = True
        Dim bad = NerveSimulator.Compute(s)
        Assert.InRange(bad.Latency(s, 0) - dml, 0.3, 0.7)
        Assert.InRange(bad.Velocity(s, 0) - speed, -0.5, 0.5)
    End Sub

    <Fact>
    Public Sub Neurographie_Kaelte_senkt_Tempo_um_zwei_Meter_je_Sekunde_und_Grad()
        Dim s = NerveSet(NerveId.Median)
        Dim warm = NerveSimulator.Compute(s)
        Dim speed = warm.Velocity(s, 0), dml = warm.Latency(s, 0), size = warm.Traces(0).Amplitude
        s.Temperature = 28
        Dim cold = NerveSimulator.Compute(s)
        Assert.InRange(speed - cold.Velocity(s, 0), 11.5, 12.5)
        Assert.InRange(cold.Latency(s, 0) - dml, 1.0, 1.4)
        Assert.True(cold.Traces(0).Amplitude >= size)
    End Sub

    <Fact>
    Public Sub Neurographie_falscher_Marker_und_falsche_Strecke_werden_erkannt()
        Dim s = NerveSet(NerveId.Median)
        s.Markers(0) = 4.6
        Dim r = NerveSimulator.Compute(s)
        Assert.Equal(4.6, r.Latency(s, 0))
        Assert.Contains(NerveReport.TechnicalProblems(s, r), Function(p) p.Contains("Marker"))
        s.ClearMeasurement()
        s.MeasuredMm(1) = 95
        r = NerveSimulator.Compute(s)
        Assert.True(r.Velocity(s, 1) < 49)
        Assert.Contains(NerveReport.TechnicalProblems(s, r), Function(p) p.Contains("Strecke"))
    End Sub

    ' ---------- F-Welle ----------

    Private Shared ReadOnly FNerves As NerveId() = {NerveId.Median, NerveId.Ulnar, NerveId.Peroneal, NerveId.Tibial}

    Private Shared Function FSet(id As NerveId, Optional finding As NerveFinding = NerveFinding.Healthy) As NerveSettings
        Dim s = NerveSet(id, finding:=finding)
        s.FWave = True
        Return s
    End Function

    <Fact>
    Public Sub FWelle_gesund_liegt_im_Grenzbereich()
        Assert.True(NerveCatalog.All.Where(Function(n) n.F IsNot Nothing).Select(Function(n) n.Id).ToHashSet().SetEquals(FNerves))
        For Each id In FNerves
            For size = 0 To FWaveNorm.BodySizes.Length - 1
                For Each stimuli In {10, 20}
                    For Each temperature In {32, 34}
                        Dim s = FSet(id)
                        s.BodySize = size
                        s.Stimuli = stimuli
                        s.Temperature = temperature
                        Dim r = NerveSimulator.Compute(s)
                        Assert.Equal(stimuli, r.F.Sweeps.Length)
                        Assert.Empty(NerveReport.TechnicalProblems(s, r))
                        Assert.Empty(Abnormal(s))
                        Dim norm = s.Study.F
                        If temperature = 34 Then Assert.InRange(r.F.Shortest, norm.Latency(norm.Index(size)) - 0.5, norm.Latency(norm.Index(size)) + 1.5)
                    Next
                Next
            Next
        Next
    End Sub

    <Fact>
    Public Sub FWelle_ist_klein_und_wechselt_die_M_Antwort_nicht()
        Dim s = FSet(NerveId.Median)
        Dim r = NerveSimulator.Compute(s)
        Dim stepMs = r.WindowMs / NerveSimulator.SampleCount
        Dim late = r.F.Sweeps.Select(Function(x) x.Skip(CInt(NerveSimulator.FSplitMs / stepMs)).ToArray()).ToList()
        Assert.True(late.Max(Function(x) x.Max() - x.Min()) <= 0.1 * r.Traces(0).Amplitude)
        Assert.True(r.F.Latencies.Where(Function(x) Not Double.IsNaN(x)).Distinct().Count() > 3)
        Dim early = r.F.Sweeps.Select(Function(x) x.Take(CInt(NerveSimulator.FSplitMs / stepMs)).Max()).ToList()
        Assert.InRange(early.Max() - early.Min(), 0, 0.05 * r.Traces(0).Amplitude)
    End Sub

    <Fact>
    Public Sub FWelle_verdrehter_Reizblock_verlaengert_F_und_verkuerzt_M()
        Dim s = FSet(NerveId.Ulnar)
        Dim good = NerveSimulator.Compute(s)
        s.Swapped = True
        Dim bad = NerveSimulator.Compute(s)
        Assert.True(bad.Traces(0).Onset < good.Traces(0).Onset)
        Assert.True(bad.F.Shortest > good.F.Shortest)
        Assert.NotEmpty(NerveReport.TechnicalProblems(s, bad))
    End Sub

    <Fact>
    Public Sub FWelle_Engstelle_am_Handgelenk_laesst_F_minus_M_normal()
        Dim healthy = NerveSimulator.Compute(FSet(NerveId.Median))
        Dim tunnel = NerveSimulator.Compute(FSet(NerveId.Median, NerveFinding.Entrapment))
        Assert.True(tunnel.Traces(0).Onset > healthy.Traces(0).Onset + 0.5)
        Assert.InRange((tunnel.F.Shortest - tunnel.Traces(0).Onset) - (healthy.F.Shortest - healthy.Traces(0).Onset), -0.5, 0.5)
    End Sub

    <Fact>
    Public Sub FWelle_Proximal_und_Markscheide_verspaetet_oder_selten()
        For Each id In FNerves
            Assert.Contains("Kürzeste F-Latenz", Abnormal(FSet(id, NerveFinding.Demyelination)))
            Dim s = FSet(id, NerveFinding.Proximal)
            Assert.DoesNotContain(Abnormal(s), Function(n) n.Contains("M-Antwort"))
            Assert.NotEmpty(Abnormal(s))
        Next
    End Sub

    <Fact>
    Public Sub FWelle_Technikfehler_werden_erkannt()
        Dim check = Sub(edit As Action(Of NerveSettings), word As String)
                        Dim s = FSet(NerveId.Tibial)
                        edit(s)
                        Assert.Contains(NerveReport.TechnicalProblems(s, NerveSimulator.Compute(s)), Function(p) p.Contains(word))
                    End Sub
        check(Sub(s) s.Relaxed = False, "angespannt")
        check(Sub(s) s.FSweep = 5, "Zeitachse")
        check(Sub(s) s.Markers(1) = 41.5, "kürzesten")
        check(Sub(s) s.Markers(2) = 70, "längsten")
        check(Sub(s) s.Currents(0) *= 0.6, "submaximal")
        Dim none = FSet(NerveId.Tibial)
        none.Currents(0) = 0
        Assert.Equal(0, NerveSimulator.Compute(none).F.Count)
        Assert.NotEmpty(NerveReport.Rows(none, NerveSimulator.Compute(none)))
    End Sub

    <Fact>
    Public Sub Neurographie_Lektionen_sind_vollstaendig()
        Dim lessons = NerveLessons.Create()
        ' Kapitel stehen am Stück, sonst zählt die Übersicht sie doppelt
        Dim changes = Enumerable.Range(1, lessons.Count - 1).Count(Function(i) lessons(i).Chapter <> lessons(i - 1).Chapter)
        Assert.Equal(lessons.Select(Function(l) l.Chapter).Distinct().Count(), changes + 1)
        For Each l In lessons
            Assert.InRange(l.RightTab, 0, 2)
            Assert.NotEmpty(l.Blocks)
            Assert.True(l.Preset.Study.Points.Any(Function(p) p.Key = l.PointKey), l.Title)
            Assert.True(NerveReport.FindingsFor(l.Preset.Nerve).Contains(l.Preset.Finding), l.Title)
            Assert.NotEmpty(NerveReport.Describe(l.Preset, NerveSimulator.Compute(l.Preset)))
        Next
    End Sub

    ' ---------- VEP ----------

    Private Shared Function Vep(Optional edit As Action(Of VepSettings) = Nothing) As (S As VepSettings, R As VepResult)
        Dim s As New VepSettings()
        If edit IsNot Nothing Then edit(s)
        Return (s, VepSimulator.Compute(s))
    End Function

    <Fact>
    Public Sub Sehwinkel_und_Abstand_passen_zusammen()
        ' Milnik: 1,5 cm Kantenlänge und 50 Bogenminuten ergeben 103 cm
        For Each pair In {(Mm:=15.0, Cm:=103), (Mm:=13.0, Cm:=89), (Mm:=10.0, Cm:=69)}
            Assert.Equal(pair.Cm, CInt(New VepSettings With {.CheckMm = pair.Mm}.IdealDistanceCm))
        Next
        Assert.InRange(New VepSettings().CheckMinutes, 50, 53)
        Assert.InRange(New VepSettings With {.CheckMm = 4.4}.CheckMinutes, 14, 16)
    End Sub

    <Fact>
    Public Sub VEP_Standarduntersuchung_ist_unauffaellig()
        Dim v = Vep()
        Assert.Empty(VepReport.TechnicalProblems(v.S, v.R))
        Assert.Equal(6, VepReport.Rows(v.S, v.R).Count)
        Assert.DoesNotContain(VepReport.Rows(v.S, v.R), Function(x) x.State = ValueState.Abnormal)
        For eye = 0 To 1
            Assert.InRange(v.R.Latency(v.S, eye, 1), 97, 105)
            Assert.InRange(v.R.Latency(v.S, eye, 0), 68, 80)
            ' P100 ist positiv
            Assert.True(v.R.Eyes(eye).Mean(CInt(v.R.Latency(v.S, eye, 1) / VepSimulator.StepMs)) > 3)
        Next
    End Sub

    <Fact>
    Public Sub VEP_Bedingungen_verschieben_die_P100_in_die_richtige_Richtung()
        Dim normal = Vep()
        Dim shift = Function(edit As Action(Of VepSettings)) As Double
                        Dim v = Vep(edit)
                        Assert.NotEmpty(VepReport.TechnicalProblems(v.S, v.R))
                        Return v.R.Latency(v.S, 0, 1) - normal.R.Latency(normal.S, 0, 1)
                    End Function
        Assert.InRange(shift(Sub(s) s.DistanceCm = 65), -6, -1)
        Assert.InRange(shift(Sub(s) s.DistanceCm = 140), 1, 6)
        Assert.InRange(shift(Sub(s) s.Contrast = 40), 4, 10)
        Assert.InRange(shift(Sub(s) s.Room = VepRoom.Bright), 2, 9)
        Assert.InRange(shift(Sub(s) s.LagCorrected = False), 7, 12)
        Assert.InRange(shift(Sub(s) s.Glasses = False), 9, 13)
        Assert.InRange(shift(Sub(s) s.Pupil = VepPupil.Narrow), 6, 13)
        Assert.InRange(shift(Sub(s) s.Pupil = VepPupil.Wide), -11, -5)
        Assert.InRange(shift(Sub(s) s.Gaze = VepGaze.Wandering), 5, 20)
        Assert.InRange(shift(Sub(s) s.HighCut = 30), 2, 6)
    End Sub

    <Fact>
    Public Sub VEP_ohne_Antwort_bei_falschem_Blick_schnellem_Reiz_oder_fehlendem_Mitteln()
        For Each edit In New Action(Of VepSettings)() {Sub(s) s.Gaze = VepGaze.Away, Sub(s) s.Gaze = VepGaze.Low, Sub(s) s.Rate = 8.3, Sub(s) s.Averages = 1}
            Dim v = Vep(edit)
            Assert.False(v.R.AllMeasurable)
            Assert.NotEmpty(VepReport.TechnicalProblems(v.S, v.R))
            ' ein Fehler der Untersuchung ist kein Befund
            Assert.DoesNotContain(VepReport.Rows(v.S, v.R), Function(x) x.State = ValueState.Abnormal)
        Next
        ' zu tiefer Blick kehrt die Kurve um
        Dim normal = Vep().R.Eyes(0).Mean, low = Vep(Sub(s) s.Gaze = VepGaze.Low).R.Eyes(0).Mean
        Assert.True(normal(202) > 3 AndAlso low(202) < -3)
    End Sub

    <Fact>
    Public Sub VEP_ohne_Brille_verschwindet_die_Antwort_auf_kleine_Karos_fast()
        ' Kordek et al. 2022: 4 Dioptrien Unschärfe, 15 Bogenminuten: Amplitude 1,5 statt 11,1 µV
        Dim small = Sub(s As VepSettings)
                        s.CheckMm = 5
                        s.DistanceCm = 115
                    End Sub
        Assert.True(Vep(small).R.AllMeasurable)
        Assert.False(Vep(Sub(s)
                             small(s)
                             s.Glasses = False
                         End Sub).R.AllMeasurable)
    End Sub

    <Fact>
    Public Sub Neurographie_Reizstaerken_liegen_nahe_an_gemessenen_Mittelwerten()
        Dim strength = Function(id As NerveId, site As Integer, pulse As Double, sensory As Boolean) As Double
                           Return NerveSimulator.SupramaximalCurrent(New NerveSettings With {.NerveId = id, .Sensory = sensory, .PulseMs = pulse}, site)
                       End Function
        ' Parker et al. 2016 und Referenzstudie aus Korea (Ann Rehabil Med 2022)
        Assert.InRange(strength(NerveId.Median, 0, 0.2, False), 23, 28)
        Assert.InRange(strength(NerveId.Ulnar, 0, 0.2, False), 17, 21)
        Assert.InRange(strength(NerveId.Tibial, 0, 0.2, False), 52, 60)
        Assert.InRange(strength(NerveId.Tibial, 1, 0.2, False), 65, 73)
        Assert.InRange(strength(NerveId.Peroneal, 0, 0.1, False), 57, 66)
        Assert.InRange(strength(NerveId.Peroneal, 1, 0.1, False), 58, 67)
        Assert.InRange(strength(NerveId.Sural, 0, 0.1, True), 29, 35)
        Assert.InRange(strength(NerveId.Peroneal, 0, 0.1, True), 30, 36)
    End Sub

    <Fact>
    Public Sub Mitteln_macht_die_Durchgaenge_gleicher()
        Dim spread = Function(n As Integer) As Double
                         Dim e = Vep(Sub(s) s.Averages = n).R.Eyes(0)
                         Return Math.Sqrt(e.Runs(0).Select(Function(v, i) (v - e.Runs(1)(i)) ^ 2).Average())
                     End Function
        Assert.InRange(spread(25) / spread(100), 1.6, 2.4)
        Dim few = Vep(Sub(s) s.Averages = 25), many = Vep()
        Assert.True(VepReport.RunDifference(few.R) > VepReport.RunLimit)
        Assert.True(VepReport.RunDifference(many.R) <= VepReport.RunLimit)
    End Sub

    <Fact>
    Public Sub Netzbrummen_bleibt_nur_bei_geradem_Reiztakt()
        Assert.True(EvokedMath.LocksToMains(2))
        Assert.False(EvokedMath.LocksToMains(1.7))
    End Sub

    <Fact>
    Public Sub VEP_Befunde_zeigen_das_richtige_Muster()
        Dim abnormal = Function(finding As VepFinding) As String
                           Dim v = Vep(Sub(s) s.Finding = finding)
                           Assert.Empty(VepReport.TechnicalProblems(v.S, v.R))
                           Return String.Join("; ", VepReport.Rows(v.S, v.R).Where(Function(x) x.State = ValueState.Abnormal).Select(Function(x) x.Name))
                       End Function
        Assert.Equal("P100 rechtes Auge; Seitenunterschied der P100", abnormal(VepFinding.Demyelination))
        Assert.Equal("P100 rechtes Auge", abnormal(VepFinding.Loss))
        Assert.Equal("Seitenunterschied der Amplitude", abnormal(VepFinding.AxonLoss))
        Assert.Equal("", abnormal(VepFinding.WShape))
        ' ohne Augenklappe verdeckt das gesunde Auge den Schaden
        Dim open = Vep(Sub(s)
                           s.Finding = VepFinding.Demyelination
                           s.Patched = False
                       End Sub)
        Assert.True(open.R.Latency(open.S, 0, 1) < VepReport.LimitLarge)
        Assert.Contains(VepReport.TechnicalProblems(open.S, open.R), Function(t) t.Contains("nicht abgedeckt"))
    End Sub

    <Fact>
    Public Sub Eigene_Normwerte_gelten_nur_unter_ihren_Bedingungen()
        Dim s As New VepSettings With {.LagCorrected = False}
        s.Norm = VepSimulator.CollectNorm(s, 40)
        Assert.InRange(s.Norm.Mean, 107, 113)
        Assert.InRange(s.Norm.Sd, 3.5, 6)
        Assert.Equal(s.Norm.Mean + 2.5 * s.Norm.Sd, s.Norm.Limit, 6)
        Assert.Empty(VepReport.TechnicalProblems(s, VepSimulator.Compute(s)))
        ' die untersuchte Person ändert daran nichts, der Raum schon
        s.Finding = VepFinding.Demyelination
        Assert.Empty(VepReport.TechnicalProblems(s, VepSimulator.Compute(s)))
        s.DistanceCm = 90
        Assert.Contains(VepReport.TechnicalProblems(s, VepSimulator.Compute(s)), Function(t) t.Contains("eigenen Normwerte"))
    End Sub

    <Fact>
    Public Sub VEP_Marker_von_Hand_werden_geprueft()
        Dim v = Vep(Sub(s) s.Markers(0)(1) = 122)
        Assert.Contains(VepReport.TechnicalProblems(v.S, v.R), Function(t) t.Contains("P100") AndAlso t.Contains("zu spät"))
        Dim copy = v.S.Clone()
        copy.Markers(0)(1) = 100
        Assert.Equal(122.0, v.S.Markers(0)(1).Value)
    End Sub

    <Fact>
    Public Sub VEP_Lektionen_sind_vollstaendig()
        Dim lessons = VepLessons.Create()
        Dim changes = Enumerable.Range(1, lessons.Count - 1).Count(Function(i) lessons(i).Chapter <> lessons(i - 1).Chapter)
        Assert.Equal(lessons.Select(Function(l) l.Chapter).Distinct().Count(), changes + 1)
        For Each l In lessons
            Assert.InRange(l.RightTab, 0, 2)
            Assert.Contains(l.PointKey, "ARE123")
            Assert.NotEmpty(l.Blocks)
            Assert.NotEmpty(VepReport.Describe(l.Preset, VepSimulator.Compute(l.Preset)))
        Next
    End Sub

    Private Shared Function Sep(limb As SepLimb, Optional edit As Action(Of SepSettings) = Nothing) As (S As SepSettings, R As SepResult)
        Dim s As New SepSettings(limb) With {.Channels = 4}
        If edit IsNot Nothing Then edit(s)
        Return (s, SepSimulator.Compute(s))
    End Function

    <Theory>
    <InlineData(SepLimb.Arm)>
    <InlineData(SepLimb.Leg)>
    Public Sub SEP_gesund_ist_mit_jeder_Kanalzahl_unauffaellig(limb As SepLimb)
        For channels = 1 To 4
            Dim count = channels
            Dim v = Sep(limb, Sub(s) s.Channels = count)
            Assert.Equal(channels, v.S.Sites.Count())
            Assert.Empty(SepReport.TechnicalProblems(v.S, v.R))
            Assert.Empty(SepReport.Abnormalities(v.S, v.R))
            For Each site In v.S.Sites
                Assert.True(v.R.Traces(0)(site).Measurable AndAlso v.R.Traces(1)(site).Measurable)
            Next
        Next
        Dim all = Sep(limb)
        Dim times = {SepSite.Nerve, SepSite.Cord, SepSite.Neck, SepSite.Cortex}.Select(Function(site) all.R.Latency(all.S, 0, site)).ToArray()
        Assert.True(times.OrderBy(Function(t) t).SequenceEqual(times))
        Assert.InRange(times(3), If(limb = SepLimb.Arm, 18.5, 37.5), If(limb = SepLimb.Arm, 20.5, 40.5))
    End Sub

    <Theory>
    <InlineData(SepLimb.Arm, SepFinding.Roots, "Nerve,Cord,Neck,Cortex")>
    <InlineData(SepLimb.Arm, SepFinding.LowerCord, "Cord,Neck,Cortex")>
    <InlineData(SepLimb.Arm, SepFinding.UpperCord, "Neck,Cortex")>
    <InlineData(SepLimb.Arm, SepFinding.Brain, "Cortex")>
    <InlineData(SepLimb.Arm, SepFinding.Neuropathy, "Nerve,Cord,Neck,Cortex")>
    <InlineData(SepLimb.Leg, SepFinding.Roots, "Cord,Neck,Cortex")>
    <InlineData(SepLimb.Leg, SepFinding.LowerCord, "Neck,Cortex")>
    <InlineData(SepLimb.Leg, SepFinding.Brain, "Cortex")>
    <InlineData(SepLimb.Leg, SepFinding.Neuropathy, "Cord,Neck,Cortex")>
    Public Sub SEP_Befunde_zeigen_den_Ort_der_Stoerung(limb As SepLimb, finding As SepFinding, expected As String)
        For channels = 1 To 4
            Dim count = channels
            Dim v = Sep(limb, Sub(s)
                                  s.Channels = count
                                  s.Finding = finding
                              End Sub)
            Assert.Empty(SepReport.TechnicalProblems(v.S, v.R))
            ' einzelne Gipfel, ohne die Zeilen für die Abstände
            Dim peaks = SepReport.Abnormalities(v.S, v.R).Where(Function(t) Not t.StartsWith("Abstand")).ToList()
            For Each site In v.S.Sites
                Dim name = SepReport.PeakName(limb, site)
                Assert.True(peaks.Any(Function(t) t.StartsWith(name)) = expected.Split(","c).Contains(site.ToString()), $"{limb} {finding} {channels}: {name}; " & String.Join("; ", peaks))
            Next
            Assert.True(SepReport.Describe(v.S, v.R).Any(Function(b) b.Kind = NeuroSim.UI.BlockKind.Tip))
        Next
    End Sub

    <Fact>
    Public Sub SEP_Fehler_werden_erkannt_und_nicht_als_Befund_gewertet()
        For Each limb In {SepLimb.Arm, SepLimb.Leg}
            For Each edit In New Action(Of SepSettings)() {
                Sub(s) s.Strength = SepStrength.Weak, Sub(s) s.Strength = SepStrength.Strong, Sub(s) s.CathodeProximal = False, Sub(s) s.Scalp = SepScalp.SameSide,
                Sub(s) s.SkinTemperature = 28, Sub(s) s.Relaxed = False, Sub(s) s.Impedance = 15, Sub(s) s.Rate = 5, Sub(s) s.Rate = 9.7,
                Sub(s) s.Filter = SepFilter.LowCutTooHigh, Sub(s) s.Filter = SepFilter.HighCutTooLow, Sub(s) s.Averages = 1, Sub(s) s.Averages = 100}
                Dim v = Sep(limb, edit)
                Assert.NotEmpty(SepReport.TechnicalProblems(v.S, v.R))
                Assert.DoesNotContain(SepReport.Abnormalities(v.S, v.R), Function(t) t.Contains("fehlt"))
            Next
            ' Kälte verspätet die Gipfel, der Abstand zwischen Rückenmark und Hirnrinde bleibt
            Dim warm = Sep(limb), cold = Sep(limb, Sub(s) s.SkinTemperature = 28)
            Dim gap = Function(v As (S As SepSettings, R As SepResult)) v.R.Latency(v.S, 0, SepSite.Cortex) - v.R.Latency(v.S, 0, SepSite.Cord)
            Assert.True(cold.R.Latency(cold.S, 0, SepSite.Cortex) > warm.R.Latency(warm.S, 0, SepSite.Cortex) + 0.8)
            Assert.InRange(gap(cold) - gap(warm), -0.3, 0.3)
            Assert.True(Not Sep(limb, Sub(s) s.Averages = 1).R.Traces(0)(SepSite.Cortex).Measurable)
        Next
    End Sub

    <Theory>
    <InlineData(SepLimb.Arm)>
    <InlineData(SepLimb.Leg)>
    Public Sub SEP_Lektionen_sind_vollstaendig(limb As SepLimb)
        Dim lessons = If(limb = SepLimb.Arm, SepLessons.CreateArm(), SepLessons.CreateLeg())
        Dim changes = Enumerable.Range(1, lessons.Count - 1).Count(Function(i) lessons(i).Chapter <> lessons(i - 1).Chapter)
        Assert.Equal(lessons.Select(Function(l) l.Chapter).Distinct().Count(), changes + 1)
        ' für jede Kanalzahl ein eigenes Kapitel
        Assert.Equal(4, lessons.Select(Function(l) l.Preset.Channels).Distinct().Count())
        For Each l In lessons
            Assert.Equal(limb, l.Preset.Limb)
            Assert.InRange(l.RightTab, 0, 2)
            Assert.Contains(l.PointKey, l.Preset.Sites.Select(Function(x) x.ToString()).Concat({"R", "H", "B", "E", "S"}))
            Assert.NotEmpty(l.Blocks)
            Assert.NotEmpty(SepReport.Describe(l.Preset, SepSimulator.Compute(l.Preset)))
        Next
    End Sub

    Private Shared Function Aep(Optional edit As Action(Of AepSettings) = Nothing) As (S As AepSettings, R As AepResult)
        Dim s As New AepSettings()
        If edit IsNot Nothing Then edit(s)
        Return (s, AepSimulator.Compute(s))
    End Function

    <Fact>
    Public Sub AEP_Werte_und_Befunde_passen()
        Dim abnormal = Function(finding As AepFinding) As String
                           Dim v = Aep(Sub(s) s.Finding = finding)
                           Assert.Empty(AepReport.TechnicalProblems(v.S, v.R))
                           Return String.Join("; ", AepReport.Rows(v.S, v.R).Where(Function(x) x.State = ValueState.Abnormal).Select(Function(x) x.Name.Split(","c)(0)))
                       End Function
        Assert.Equal("", abnormal(AepFinding.Healthy))
        Assert.Equal("Welle I; Welle V", abnormal(AepFinding.Conductive).Replace("Welle III; ", ""))
        Assert.Contains("Welle I;", abnormal(AepFinding.HighTone))
        Assert.Contains("Abstand I–III", abnormal(AepFinding.Nerve))
        Assert.DoesNotContain("Abstand III–V", abnormal(AepFinding.Nerve))
        Assert.Contains("Abstand III–V", abnormal(AepFinding.Brainstem))
        Assert.DoesNotContain("Abstand I–III", abnormal(AepFinding.Brainstem))

        Dim healthy = Aep()
        Assert.All(healthy.R.Ears, Sub(e) Assert.DoesNotContain(e.Main.Peaks, Function(p) Double.IsNaN(p)))
        Dim pons = Aep(Sub(s) s.Finding = AepFinding.Pons), onlyFirst = Aep(Sub(s) s.Finding = AepFinding.OnlyFirst)
        For side As Integer = 0 To 1
            Assert.False(Double.IsNaN(pons.R.Peak(pons.S, side, 1)))
            Assert.True(Double.IsNaN(pons.R.Peak(pons.S, side, 2)))
            Assert.False(Double.IsNaN(onlyFirst.R.Peak(onlyFirst.S, side, 0)))
            Assert.True(Double.IsNaN(onlyFirst.R.Peak(onlyFirst.S, side, 1)))
        Next
    End Sub

    <Fact>
    Public Sub AEP_Reizstaerke_Vertaeubung_und_Technikfehler_wirken()
        Dim loud = Aep(), quiet = Aep(Sub(s) s.Intensity = 40), silent = Aep(Sub(s) s.Intensity = 0)
        Assert.True(quiet.R.Peak(quiet.S, 0, 2) > loud.R.Peak(loud.S, 0, 2) + 0.2)
        Assert.True(Double.IsNaN(silent.R.Peak(silent.S, 0, 2)))
        Assert.True(Aep(Sub(s) s.ShowsSpl = True).R.Ears(0).Sensation < 50)

        ' Beispielwerte von NeuroNavi bei 40 dB: I um 2,1 und V um 6,2 ms
        Assert.InRange(quiet.R.Peak(quiet.S, 0, 0), 1.9, 2.4)
        Assert.InRange(quiet.R.Peak(quiet.S, 0, 2), 5.9, 6.5)

        ' Taubes Ohr: Ohne Rauschen antwortet das andere, mit Rauschen niemand
        Dim deaf = Function(masking As Integer) Aep(Sub(s)
                                                        s.Finding = AepFinding.Deaf
                                                        s.Intensity = 90
                                                        s.MaskingBelow = masking
                                                    End Sub)
        Assert.True(deaf(0).R.Ears(0).Overheard)
        Assert.False(Double.IsNaN(deaf(0).R.Peak(deaf(0).S, 0, 2)))
        Assert.True(Double.IsNaN(deaf(30).R.Peak(deaf(30).S, 0, 2)))

        For Each edit In New Action(Of AepSettings)() {
            Sub(s) s.Intensity = 105, Sub(s) s.Intensity = 30, Sub(s) s.ShowsSpl = True, Sub(s) s.MaskingBelow = 0, Sub(s) s.Rate = 10, Sub(s) s.Rate = 31.3,
            Sub(s) s.Averages = 250, Sub(s) s.LowCut = 500, Sub(s) s.HighCut = 1000, Sub(s) s.Impedance = 12,
            Sub(s) s.Relaxed = False, Sub(s) s.CanalClear = False, Sub(s) s.HeadphonesCorrect = False, Sub(s) s.Markers(1)(2) = 6.6}
            Dim v = Aep(edit)
            Assert.Single(AepReport.TechnicalProblems(v.S, v.R))
        Next
    End Sub

    <Fact>
    Public Sub AEP_Lektionen_sind_vollstaendig()
        Dim lessons = AepLessons.Create()
        Assert.Equal(5, lessons.Select(Function(l) l.Chapter).Distinct().Count())
        For Each l In lessons
            Assert.NotEmpty(l.Blocks)
            Assert.InRange(l.RightTab, 0, 2)
            Assert.Contains(l.PointKey, New String() {"K", "A", "R", "E", "I", "III", "V"})
            Assert.NotEmpty(AepReport.Describe(l.Preset, AepSimulator.Compute(l.Preset)))
        Next
    End Sub

    Private Shared Function Mep(muscle As MepMuscle, Optional edit As Action(Of MepSettings) = Nothing) As (S As MepSettings, R As MepResult)
        Dim s = MepLessons.Create().First().Preset.Clone()
        s.Muscle = muscle
        s.Intensity = If(muscle = MepMuscle.Hand, 55, 75)
        s.WindowMs = If(muscle = MepMuscle.Hand, 50, 100)
        If edit IsNot Nothing Then edit(s)
        Return (s, MepSimulator.Compute(s))
    End Function

    <Theory>
    <InlineData(MepMuscle.Hand)>
    <InlineData(MepMuscle.Shin)>
    Public Sub MEP_Werte_und_Befunde_passen(muscle As MepMuscle)
        Dim abnormal = Function(finding As MepFinding) As String
                           Dim v = Mep(muscle, Sub(s) s.Finding = finding)
                           Assert.Empty(MepReport.TechnicalProblems(v.S, v.R))
                           Return String.Join("; ", MepReport.Rows(v.S, v.R).Where(Function(x) x.State = ValueState.Abnormal).Select(Function(x) x.Name.Split(","c)(0)))
                       End Function
        Assert.Equal("", abnormal(MepFinding.Healthy))
        Assert.Equal("Gesamtzeit KML; Zentrale Zeit ZML; Seitenunterschied der ZML", abnormal(MepFinding.SlowTract))
        Assert.Equal("Amplitude in % vom Nervenreiz", abnormal(MepFinding.FibreLoss))
        Assert.Equal("Gesamtzeit KML; Zentrale Zeit ZML", abnormal(MepFinding.NeckStenosis))
        Assert.Equal("Gesamtzeit KML; Periphere Zeit PML", abnormal(MepFinding.Peripheral))
    End Sub

    <Fact>
    Public Sub MEP_Spule_Reizstaerke_und_Anspannung_wirken()
        For Each muscle In {MepMuscle.Hand, MepMuscle.Shin}
            Dim normal = Mep(muscle), relaxed = Mep(muscle, Sub(s) s.Contracted = False)
            Assert.InRange(relaxed.R.Total(relaxed.S, 0) - normal.R.Total(normal.S, 0), 1, 3)
            Assert.True(relaxed.R.Sides(0).Amplitude < normal.R.Sides(0).Amplitude)
            For Each edit In New Action(Of MepSettings)() {Sub(s) s.OnTarget = False,
                Sub(s)
                    s.Coil = MepCoil.Round
                    s.OnTarget = False
                End Sub,
                Sub(s) s.CurrentCorrect = False, Sub(s) s.Intensity = 35}
                Dim v = Mep(muscle, edit)
                Assert.NotEmpty(MepReport.TechnicalProblems(v.S, v.R))
                Assert.True(Not v.R.Sides(0).Measurable OrElse v.R.Sides(0).Amplitude < normal.R.Sides(0).Amplitude)
            Next
            ' Ruheschwelle: etwa die Hälfte der Reize erreicht 50 µV
            Dim threshold = Mep(muscle, Sub(s)
                                            s.Contracted = False
                                            s.Intensity = CInt(MepSimulator.RestingThreshold(s, 1))
                                        End Sub)
            Assert.InRange(threshold.R.Sides(1).Hits, 3, 8)
            Assert.Equal(10, normal.R.Sides(0).Hits)
        Next
    End Sub

    <Fact>
    Public Sub MEP_Lektionen_sind_vollstaendig()
        For Each l In MepLessons.Create()
            Assert.InRange(l.RightTab, 0, 2)
            Assert.Contains(l.PointKey, "KWARE")
            Assert.NotEmpty(l.Blocks)
            Assert.NotEmpty(MepReport.Describe(l.Preset, MepSimulator.Compute(l.Preset)))
        Next
    End Sub

    <Fact>
    Public Sub EP_Einleitung_zeigt_jede_Art_erst_nach_genug_Mittelungen()
        For Each kind As EvokedKind In [Enum].GetValues(GetType(EvokedKind))
            Dim usual = EvokedIntroSimulator.Compute(New EvokedIntroSettings With {.Kind = kind, .Averages = EvokedIntroSimulator.UsualAverages(kind)})
            Assert.True(usual.IsClear, $"{kind}: {usual.Clarity}")
            If kind <> EvokedKind.Motor Then Assert.False(EvokedIntroSimulator.Compute(New EvokedIntroSettings With {.Kind = kind, .Averages = 1}).IsClear)
        Next
        For Each l In EvokedIntroLessons.Create()
            Assert.InRange(l.RightTab, 0, 2)
            Assert.Equal(l.Preset.Kind.ToString(), l.PointKey)
            Assert.NotEmpty(l.Blocks)
            Assert.NotEmpty(EvokedIntroReport.Describe(l.Preset, EvokedIntroSimulator.Compute(l.Preset)))
        Next
    End Sub

    ' ---------- Belege der Inhalte ----------

    <Fact>
    Public Sub Zitierte_Arbeiten_stehen_im_Quellenverzeichnis()
        Dim sources = NeuroSim.Services.LegalTexts.Sources
        For Each work In {"Peltola", "Kasteleijn-Nolst Trenité", "ANS/BSCN", "Nasreddine", "Coull", "Trinka", "First Aid for Seizures", "Rossini", "Ann Rehabil Med 2017", "Weise", "Kordek"}
            Assert.Contains(work, sources)
        Next
    End Sub

    <Fact>
    Public Sub Fotostimulation_stoppt_bei_jedem_epilepsietypischen_Potential()
        Dim warnings = LessonCatalog.Create().Where(Function(l) l.Title.StartsWith("Foto")).
            SelectMany(Function(l) l.Blocks).Where(Function(b) b.Kind = NeuroSim.UI.BlockKind.Warning AndAlso b.Text.Contains("stoppen")).ToList()
        Assert.Equal(2, warnings.Count)
        Assert.All(warnings, Sub(b) Assert.Contains("epilepsietypische Potentiale auftreten (DGKN)", b.Text))
    End Sub

    <Fact>
    Public Sub SEP_ab_32_Grad_kein_technischer_Fehler_und_gesund()
        For Each limb In {SepLimb.Arm, SepLimb.Leg}
            Dim v = Sep(limb, Sub(s) s.SkinTemperature = 32)
            Assert.Empty(SepReport.TechnicalProblems(v.S, v.R))
            Assert.Empty(SepReport.Abnormalities(v.S, v.R))
            Dim cold = Sep(limb, Sub(s) s.SkinTemperature = 31)
            Assert.Contains(SepReport.TechnicalProblems(cold.S, cold.R), Function(t) t.Contains("zu kalt"))
        Next
    End Sub

    <Fact>
    Public Sub AEP_Einleitung_zeigt_dieselben_Latenzen_wie_der_AEP_Bereich()
        Dim intro = EvokedIntroSimulator.PeaksOf(EvokedKind.Auditory)
        Dim text = String.Join(" ", AepLessons.Create().First(Function(l) l.Title.StartsWith("Fünf Wellen")).Blocks.Select(Function(b) b.Text))
        For Each peak In intro
            Assert.Contains($"um {peak.Item2.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("de-DE"))} ms", text)
        Next
    End Sub

End Class
