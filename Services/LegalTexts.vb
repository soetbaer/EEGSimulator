Option Strict On

Imports System.IO
Imports System.Reflection

Namespace Services

    ''' <summary>Texte für den Info-Dialog: Quellen, Haftungsausschluss, Lizenz.</summary>
    Public Module LegalTexts

        Private ReadOnly NL As String = Environment.NewLine

        Public ReadOnly Property About As String
            Get
                Return String.Join(NL, {
                    $"{AppInfo.Name} ist eine interaktive Schulungsanwendung für Medizinische Technologinnen und Technologen für Funktionsdiagnostik (MTF) und weiteres Fachpersonal in der Neurophysiologie. Sie zeigt an simulierten EEG-Kurven, wie der Verstärker arbeitet und wie sich Verschaltungen, LowCut, HiCut, Amplitude, 50-Hz-Filter, EKG-Filter und Elektrodenimpedanzen auswirken. Im Bereich Neurographie zeigt sie, wie man sechs Standardnerven an Arm und Bein reizt, ableitet und misst, auch mit der F-Welle. Im Bereich Evozierte Potentiale erklärt sie VEP, AEP, SEP an Arm und Bein mit ein bis vier Kanälen und MEP.",
                    "",
                    $"Entwickler: {AppInfo.Developer}",
                    $"Copyright © {AppInfo.CopyrightYear} {AppInfo.Developer}",
                    "",
                    $"{AppInfo.Name} ist freie Software und kostenlos. Jeder darf sie nutzen, weitergeben und verändern – unter den Bedingungen der {AppInfo.LicenseName}. Der Quellcode ist öffentlich:",
                    AppInfo.RepoUrl,
                    "",
                    $"Wer die Weiterentwicklung unterstützen möchte, kann das über Ko-fi tun – ganz freiwillig. {AppInfo.Name} bleibt in jedem Fall kostenlos und voll nutzbar:",
                    AppInfo.SupportUrl})
            End Get
        End Property

        Public ReadOnly Property Disclaimer As String
            Get
                Return String.Join(NL, {
                    "HAFTUNGSAUSSCHLUSS UND NUTZUNGSHINWEISE",
                    "",
                    "1. Zweck",
                    $"{AppInfo.Name} dient ausschließlich der Aus-, Fort- und Weiterbildung. Alle dargestellten Kurven sind künstlich erzeugt (simuliert) und didaktisch vereinfacht. Es werden keine Patientendaten verarbeitet.",
                    "",
                    "2. Kein Medizinprodukt",
                    $"{AppInfo.Name} ist kein Medizinprodukt im Sinne der Verordnung (EU) 2017/745 (MDR) und nicht für die Diagnose, Befundung, Therapie oder Überwachung von Patientinnen und Patienten bestimmt. Die Anwendung darf nicht als Grundlage für medizinische Entscheidungen verwendet werden.",
                    "",
                    "3. Kein Ersatz für Einweisung, Leitlinien und Fachaufsicht",
                    "Die Anwendung ersetzt weder die Einweisung in das jeweilige Gerät noch die Gebrauchsanweisung des Herstellers, die geltenden Leitlinien und Empfehlungen der Fachgesellschaften, hausinterne Standards oder die Anleitung und Aufsicht durch ärztliches und fachlich verantwortliches Personal. Filterverhalten, Grenzwerte und Bezeichnungen können sich von Gerät zu Gerät unterscheiden.",
                    "",
                    "4. Inhalte ohne Gewähr",
                    "Alle Inhalte wurden nach bestem Wissen und Gewissen anhand der im Reiter »Quellen« genannten Unterlagen zusammengestellt. Eine Gewähr für Richtigkeit, Vollständigkeit und Aktualität wird nicht übernommen. Fachliche Empfehlungen ändern sich; maßgeblich sind stets die aktuellen Originalquellen. Teile der Simulation beruhen auf Modellannahmen und Beispielwerten.",
                    "",
                    "5. Gewährleistung und Haftung",
                    $"{AppInfo.Name} wird unentgeltlich und »wie besehen« zur Verfügung gestellt, ohne jede ausdrückliche oder stillschweigende Gewährleistung, insbesondere ohne Zusicherung der Eignung für einen bestimmten Zweck. Die Nutzung erfolgt auf eigene Verantwortung. Eine Haftung des Entwicklers für Schäden, die aus der Nutzung oder Nichtnutzbarkeit der Anwendung oder aus dem Vertrauen auf ihre Inhalte entstehen, ist ausgeschlossen, soweit dies gesetzlich zulässig ist. Unberührt bleibt die Haftung für Vorsatz und grobe Fahrlässigkeit, für arglistig verschwiegene Mängel sowie nach zwingenden gesetzlichen Vorschriften. Ergänzend gelten die Abschnitte 15 bis 17 der GNU General Public License, Version 3 (siehe Reiter »Lizenz«).",
                    "",
                    "6. Quellen und Namensnennungen",
                    "Die Nennung von Fachgesellschaften, Leitlinien, Büchern und Autoren dient allein der Quellenangabe. Es besteht keine Verbindung zu den genannten Organisationen, Verlagen oder Personen, und die Anwendung wurde von ihnen weder geprüft noch empfohlen. Genannte Produkt- und Firmennamen können Marken ihrer jeweiligen Inhaber sein.",
                    "",
                    "7. Update-Funktion und Datenschutz",
                    $"{AppInfo.Name} überträgt keine personenbezogenen Daten und keine Nutzungsdaten. Nach Updates wird nur gesucht, wenn Sie die automatische Suche auf der Startseite oder im Reiter »Über« eingeschaltet haben oder die Suche selbst auslösen. Dabei wird eine Anfrage an die Server von GitHub (GitHub, Inc.) gesendet, automatisch höchstens einmal am Tag; technisch bedingt wird die IP-Adresse des Rechners an GitHub übermittelt. Die automatische Suche ist anfangs aus und lässt sich jederzeit ein- und ausschalten. Lokal, in der Datei NeuroSim.config im Benutzerprofil, werden nur gespeichert: diese Auswahl, ob die Startseite angezeigt wird, das Datum der letzten Suche und die zuletzt geöffneten Lektionen. Administratoren können die Update-Funktion ganz abschalten (siehe README im Quellcode-Repository)."})
            End Get
        End Property

        Public ReadOnly Property Sources As String
            Get
                Return String.Join(NL, {
                    "QUELLEN",
                    "",
                    "Die Inhalte und die Simulation stützen sich auf folgende Unterlagen:",
                    "",
                    "Empfehlungen und Leitlinien",
                    "• Deutsche Gesellschaft für Klinische Neurophysiologie und Funktionelle Bildgebung (DGKN): Empfehlungen für die Durchführung von EEG-Ableitungen in Klinik und Praxis bei Erwachsenen. Überarbeitete Fassung, Oktober 2024.",
                    "• DGKN: Empfehlungen für die Durchführung von EEG-Ableitungen in Klinik und Praxis bei Kindern. Überarbeitete Fassung, Oktober 2024.",
                    "• DGKN: Empfehlung zu EEG-Ableiteprogrammen. Überarbeitete Fassung, Oktober 2024.",
                    "• American Clinical Neurophysiology Society (ACNS): Guideline 1 – Minimum Technical Requirements for Performing Clinical Electroencephalography. J Clin Neurophysiol 2016; 33: 303–307.",
                    "• Nuwer MR et al.: IFCN standards for digital recording of clinical EEG. Electroencephalogr Clin Neurophysiol 1998; 106: 259–261.",
                    "• ACNS: Guideline 3 – A Proposal for Standard Montages to Be Used in Clinical EEG. J Clin Neurophysiol 2016; 33: 312–316.",
                    "• Peltola ME et al.: Routine and sleep EEG: Minimum recording standards of the International Federation of Clinical Neurophysiology and the International League Against Epilepsy. Clin Neurophysiol 2023; 147: 108–120. Hyperventilation, Fotostimulation, Testung bei Anfällen.",
                    "• Kasteleijn-Nolst Trenité D et al.: Methodology of photic stimulation revisited: updated European algorithm for visual stimulation in the EEG laboratory. Epilepsia 2012; 53: 16–24.",
                    "• Association of Neurophysiological Scientists, British Society for Clinical Neurophysiology (ANS/BSCN): Guidelines for Hyperventilation during EEG Recordings. 2013.",
                    "• Trinka E et al.: A definition and classification of status epilepticus – Report of the ILAE Task Force on Classification of Status Epilepticus. Epilepsia 2015; 56: 1515–1523.",
                    "• Erste Hilfe bei Anfällen: Centers for Disease Control and Prevention (CDC), First Aid for Seizures; Schweizerische Epilepsie-Liga, Erste-Hilfe-Poster.",
                    "• Rossini PM et al.: Non-invasive electrical and magnetic stimulation of the brain, spinal cord, roots and peripheral nerves. Report from an IFCN Committee. Clin Neurophysiol 2015; 126: 1071–1107. MEP: Innervationspause.",
                    "• Kane N et al.: A revised glossary of terms most commonly used by clinical electroencephalographers and updated proposal for the report format of the EEG findings. Clin Neurophysiol Pract 2017; 2: 170–185.",
                    "• S3-Leitlinie Diagnostik und Therapie des Karpaltunnelsyndroms. AWMF-Register 005-003, 2022, mit Beteiligung der DGKN. Grenzwerte des N. medianus: distale motorische Latenz, sensible Leitgeschwindigkeit.",
                    "• S3-Leitlinie Diagnostik und Therapie des Kubitaltunnelsyndroms. AWMF-Register 005-009, 2017, mit Beteiligung der DGKN. Die Gültigkeit ist abgelaufen. Kriterien für den Abschnitt am Ellenbogen.",
                    "• Stålberg E et al.: Standards for quantification of EMG and neurography. Clin Neurophysiol 2019; 130: 1688–1729.",
                    "• Weise D, Groiss SJ, Klinker F et al.: Evozierte Potenziale – Reminder und Update. Klin Neurophysiol 2021; 52: 195–211 (Richtlinie der DGKN). Evozierte Potentiale: Raum, Sehschärfe, Normwerte, Reiz- und Ableitparameter.",
                    "• Šuštar Habjan M et al.: ISCEV standard for clinical visual evoked potentials (2025 update). Doc Ophthalmol 2025; 151: 97–112. Kontrast und Leuchtdichte des Monitors.",
                    "",
                    "Lehrbücher und Übersichten",
                    "• Bischoff C, Straube A (Hrsg.): Leitlinien Klinische Neurophysiologie. Kohlhammer, Stuttgart 2014 – insbesondere Baier H: Ableitung und technische Grundlagen; Rosenow F: Das normale EEG und seine Grundrhythmusvarianten bei Erwachsenen; Bischoff C: Elektroneurographie; Kapitel A-5: Evozierte Potenziale (VEP, SEP, AEP); Kapitel A-7: Motorisch evozierte Potenziale; Kapitel zu den Engpasssyndromen.",
                    "• Kutluay E, Kalamangalam GP: Montages for noninvasive EEG recording. J Clin Neurophysiol 2019; 36: 330–336.",
                    "• Beniczky S, Schomer DL: Electroencephalography: basic biophysical and technological aspects important for clinical applications. Epileptic Disord 2020; 22.",
                    "• Baum A-K: Neurophysiologie in der Praxis. 2. Auflage, Kohlhammer, Stuttgart 2013. Neurographie: Reiz- und Ableitorte, Beispielwerte und Grenzwerte (auch der F-Welle), soweit die Leitlinien keine nennen.",
                    "• Milnik V: Elektrophysiologie in der Praxis. 2. Auflage, Elsevier, München 2012. Neurographie: Technik, Fehlerquellen, distale Latenz des N. radialis, Streuung und Häufigkeit der F-Welle. VEP: Grenzwerte, Abstand und Sehwinkel, Einflüsse auf die P100 (bei Kontrast nur die Richtung), W-Form. AEP: Latenz und Reizstärke, Vertäubung. SEP: Wirkung des vertauschten Reizkopfs. MEP: Grenzwerte nach Kloten.",
                    "• Wöhrle JC: Elektroneurografische Techniken (NLG). In: Berlit P (Hrsg.): Klinische Neurologie. Springer 2020. Zum Vergleich der Grenzwerte, MEP: frühere Antwort bei Anspannung.",
                    "• FND-Kurs 2022: Skripte Evozierte Potentiale. VEP: Streuung bei Gesunden (nach Lowitzsch 1990), Verzug von Flachbildschirmen. SEP: Mittelwerte (nach Buchner und Riffel), Grenzwerte (nach Stöhr), Einfluss der Körpergröße, Deutung mehrerer Kanäle. AEP: Grenzwerte der Wellen I und III, Ursprung der Wellen, Befundmuster.",
                    "• SOP Akustisch evozierte Potenziale. Klin Neurophysiol 2019; 50: 96–106. Grenzwerte (nach Pratt 1999), Hörschwelle, Deutung.",
                    "• Nihon Kohden: NeuroNavi, elektronische Hilfe zum EP/EMG-Messsystem. Neurographie: Reiz- und Ableitorte, Kabel, Sperrfilter. VEP, AEP, SEP und MEP: zum Vergleich von Elektroden, Reiz und Einstellungen.",
                    "",
                    "Einzelarbeiten",
                    "• Kappenman ES, Luck SJ: The effects of electrode impedance on data quality and statistical significance in ERP recordings. Psychophysiology 2010; 47: 888–904.",
                    "• Ferree TC, Luu P, Russell GS, Tucker DM: Scalp electrode impedance, infection risk, and EEG data quality. Clin Neurophysiol 2001; 112: 536–544.",
                    "• Nakamura M, Shibasaki H: Elimination of EKG artifacts from EEG records: a new method of non-cephalic referential EEG recording. Electroencephalogr Clin Neurophysiol 1987; 66: 88–92.",
                    "• Hjorth B: An on-line transformation of EEG scalp potentials into orthogonal source derivations. Electroencephalogr Clin Neurophysiol 1975; 39: 526–530.",
                    "• Metting van Rijn AC, Peper A, Grimbergen CA: High-quality recording of bioelectric events. Part 1: Interference reduction, theory and practice. Med Biol Eng Comput 1990; 28: 389–397.",
                    "• Usakli AB: Improvement of EEG signal acquisition: an electrical aspect for state of the art of front end. Comput Intell Neurosci 2010; 2010: 630649.",
                    "• Huhta JC, Webster JG: 60-Hz interference in electrocardiography. IEEE Trans Biomed Eng 1973; 20: 91–101.",
                    "• Muthukumaraswamy SD: High-frequency brain activity and muscle artifacts in MEG/EEG: a review and recommendations. Front Hum Neurosci 2013; 7: 138.",
                    "• Goncharova II et al.: EMG contamination of EEG: spectral and topographical characteristics. Clin Neurophysiol 2003; 114: 1580–1593.",
                    "• Kordek D, Voda P, Young LK, Kremláček J: Effect of dioptric blur on pattern-reversal and motion-onset VEPs as used in clinical research. Transl Vis Sci Technol 2022; 11(12): 7. VEP: Wirkung der fehlenden Brille.",
                    "• Kim JY et al.: Referenzwerte der Neurographie am Bein bei gesunden Erwachsenen in Korea. Ann Rehabil Med 2022; 46: 9–23, Tabelle S4. Neurographie: Reizstärken am Bein.",
                    "• Parker V et al.: Supramaximal stimulus intensity as a diagnostic tool in chronic demyelinating neuropathy. 2016, doi:10.1155/2016/6796270. Neurographie: Reizstärken am Handgelenk.",
                    "• Kiernan MC, Lin CS-Y, Burke D: Differences in activity-dependent hyperpolarization in human sensory and motor axons. J Physiol 2004; 558: 341–349. Neurographie: Reizdauer und Reizstärke.",
                    "• Optimal Radial Motor Nerve Conduction Study Using Ultrasound in Healthy Adults. Ann Rehabil Med 2017; 41: 290 ff. Neurographie: Reizstärke des N. radialis.",
                    "• Nasreddine W et al.: Hyperventilation-induced high-amplitude rhythmic slowing: a mimicker of absence seizures in children. Epilepsy Behav 2020; 103: 106510.",
                    "• Acharya JN, Acharya VJ: Hyperventilation-induced EEG slowing with altered awareness: Non-epileptic, epileptic or both? Clin Neurophysiol Pract 2021; 6: 189–190.",
                    "• Coull BM, Pedley TA: Intermittent photic stimulation. Clinical usefulness of non-convulsive responses. Electroencephalogr Clin Neurophysiol 1978; 44: 353–363.",
                    "• Kim CB et al.: Changes in surface electromyography signal according to severity in patients with carpal tunnel syndrome. J Electrodiagn Neuromuscul Dis 2020; 22: 15–22. Karpaltunnelsyndrom: Größenordnung der Verlangsamung.",
                    "",
                    "Weitere Unterlagen",
                    "• Krase H: Artefakte bei evozierten Potentialen (Merkblatt; Hautvorbereitung und technische Störquellen).",
                    "",
                    "Hinweise",
                    "• Die Stärke der Netzeinstreuung je Kiloohm, die Schwellen für Kontakt-Unruhe und Elektroden-Pops sowie die Wirkung der Gelbrücke sind Modellannahmen der Simulation und keine Messwerte.",
                    "• Die Verschaltungen folgen den Tabellen der DGKN-Empfehlung zu EEG-Ableiteprogrammen (jeweils die typische Variante). Die Quellenableitung ist dort nicht aufgeführt; die verwendeten Nachbarelektroden und gleichen Gewichte sind eine Annahme, Geräte rechnen unterschiedlich.",
                    "• Wie sich Hirnaktivität und Artefakte über die Elektroden verteilen (z. B. das Feld des Herdes unter C3, Alpha an den Ohren, das EKG-Artefakt) sowie die Größe der Gleichtaktstörung an den Verstärkereingängen sind Modellannahmen und keine Messwerte.",
                    "• Die Flankensteilheit der Filter ist geräteabhängig. Simuliert werden ein Hochpass 1. Ordnung (LowCut), ein Tiefpass 2. Ordnung (HiCut) und ein Kerbfilter bei 50 Hz.",
                    "• Neurographie: die Reizstärken sind an gemessene Mittelwerte angelehnt; wo es keine gab (Ellenbeuge, Oberarm, sensible Armnerven), sind sie Beispielwerte. Streuung der Fasergeschwindigkeiten, Größe des Reizartefakts und Ausmaß der gezeigten Befunde sind Modellannahmen. Die Grenzwerte sind Beispiele für Erwachsene. Im Alltag gelten die Grenzwerte des eigenen Labors. Das Schema von Arm und Bein ist nicht maßstäblich.",
                    "• VEP: Form der Antwort, Rauschen und das Ausmaß, in dem Raum, Monitor, Auge und Befund die Kurve verändern, sind Modellannahmen nach den Angaben der Quellen. Die Grenzwerte sind Beispiele, jedes Labor braucht eigene. Die Zeichnung ist nicht maßstäblich.",
                    "• AEP: Form der Wellen, Rauschen, Hörschwellen, Übertragung durch den Knochen, Wirkung von Kälte und das Ausmaß der Befunde sind Modellannahmen. Die Grenzwerte sind Beispiele für Erwachsene, jedes Labor braucht eigene. Die Hörbahn ist vereinfacht und nicht maßstäblich gezeichnet.",
                    "• SEP und MEP: Form der Antworten, Rauschen, Reizschwellen, Wirkung von Kälte und das Ausmaß der Befunde sind Modellannahmen. Die Grenzwerte sind Beispiele für Erwachsene, jedes Labor braucht eigene. Die Zeichnungen sind nicht maßstäblich.",
                    "• Einzelheiten zum didaktischen Konzept und zum Simulationsmodell stehen in der Datei KONZEPT.md im Quellcode-Repository."})
            End Get
        End Property

        Public ReadOnly Property LicenseIntro As String
            Get
                Return String.Join(NL, {
                    $"{AppInfo.Name} – {AppInfo.Tagline}",
                    $"Copyright © {AppInfo.CopyrightYear} {AppInfo.Developer}",
                    "",
                    "Dieses Programm ist freie Software. Sie können es unter den Bedingungen der GNU General Public License, wie von der Free Software Foundation veröffentlicht, weitergeben und/oder verändern – entweder gemäß Version 3 der Lizenz oder (nach Ihrer Wahl) jeder späteren Version.",
                    "",
                    "Dieses Programm wird in der Hoffnung verbreitet, dass es nützlich ist, aber OHNE JEDE GEWÄHRLEISTUNG – sogar ohne die stillschweigende Gewährleistung der MARKTFÄHIGKEIT oder der EIGNUNG FÜR EINEN BESTIMMTEN ZWECK. Einzelheiten stehen in der GNU General Public License.",
                    "",
                    "Rechtlich maßgeblich ist der folgende englische Originaltext der Lizenz:",
                    "",
                    "────────────────────────────────────────",
                    ""})
            End Get
        End Property

        ''' <summary>Vollständiger Lizenztext (in die EXE eingebettet).</summary>
        Public ReadOnly Property LicenseText As String
            Get
                Try
                    Using s = Assembly.GetExecutingAssembly().GetManifestResourceStream("NeuroSim.LICENSE.txt")
                        If s IsNot Nothing Then
                            Using r As New StreamReader(s)
                                Return r.ReadToEnd().Replace(vbCrLf, vbLf).Replace(vbLf, NL)
                            End Using
                        End If
                    End Using
                Catch
                End Try
                Return "Der Lizenztext liegt dem Programm als Datei LICENSE bei und ist unter https://www.gnu.org/licenses/gpl-3.0.html abrufbar."
            End Get
        End Property

    End Module

End Namespace
