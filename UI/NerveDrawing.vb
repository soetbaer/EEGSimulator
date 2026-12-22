Option Strict On

Imports System.Drawing
Imports NeuroSim.Simulation

Namespace UI

    ''' <summary>
    ''' Eigene, vereinfachte Zeichnungen für das Nervenschema: Umriss mit Falten und Nägeln, tastbare Knochenpunkte,
    ''' Verlauf des Nervs und der Muskel, von dem abgeleitet wird. Alle Koordinaten im Feld 760 × 200,
    ''' passend zu den Punkten in <see cref="NerveCatalog"/>. Nicht maßstäblich: Hand und Fuß sind größer gezeichnet.
    ''' </summary>
    Public NotInheritable Class NerveDrawing

        Public Const FieldWidth As Single = 760
        Public Const FieldHeight As Single = 200

        Public Property Outline As String = ""
        ''' <summary>Hautfalten, Finger- und Zehengelenke, Sehnen.</summary>
        Public Property Details As String() = Array.Empty(Of String)()
        Public Property Nails As String() = Array.Empty(Of String)()
        ''' <summary>Tastbare Knochenpunkte, z. B. Epikondylus, Fibulaköpfchen, Knöchel.</summary>
        Public Property Bones As RectangleF() = Array.Empty(Of RectangleF)()
        ''' <summary>Zuerst der Stamm des Nervs, danach seine Äste.</summary>
        Public Property Course As String() = Array.Empty(Of String)()
        Public Property Muscle As String = ""
        Public Property MuscleName As String = ""

        Private Shared Function Bone(x As Single, y As Single, rx As Single, ry As Single) As RectangleF
            Return New RectangleF(x - rx, y - ry, 2 * rx, 2 * ry)
        End Function

        ''' <summary>Rechter Arm von der Beugeseite, Daumen unten.</summary>
        Private Shared Function ArmPalmar() As NerveDrawing
            Return New NerveDrawing With {
                .Outline = "M8 54 C70 48 130 53 180 50 C215 43 255 44 295 50 C350 58 400 65 452 64 C474 62 488 46 516 41 C540 37 562 40 584 39 L640 27 C657 24 663 45 647 49 L597 62 C592 64 593 67 598 67 L676 58 C693 57 694 81 678 83 L605 90 C600 91 600 94 605 94 L692 93 C709 94 709 118 692 118 L604 119 C599 119 599 122 604 123 L676 131 C692 134 690 156 674 155 L596 147 C580 145 566 146 558 151 C553 155 556 159 562 161 L614 173 C631 178 627 200 609 197 L548 186 C512 178 482 153 452 137 C400 143 345 152 290 158 C245 162 215 158 185 152 C130 157 70 155 8 150 Z",
                .Details = {
                    "M450 66 C455 90 455 112 450 135",
                    "M457 66 C462 90 462 112 457 137",
                    "M562 146 C530 140 505 122 474 108",
                    "M592 74 C572 84 560 104 562 146",
                    "M584 48 C570 62 562 80 568 100",
                    "M597 44 L601 59",
                    "M619 35 L624 53",
                    "M611 68 L613 87",
                    "M643 64 L646 84",
                    "M612 96 L612 116",
                    "M652 95 L652 116",
                    "M610 125 L607 146",
                    "M643 129 L640 150",
                    "M566 164 L560 186",
                    "M592 170 L587 191"}}
        End Function

        ''' <summary>Rechter Arm von der Streckseite, Daumen oben.</summary>
        Private Shared Function ArmDorsal() As NerveDrawing
            Return New NerveDrawing With {
                .Outline = "M8 146 C70 152 130 147 180 150 C215 157 255 156 295 150 C350 142 400 135 452 136 C474 138 488 154 516 159 C540 163 562 160 584 161 L640 173 C657 176 663 155 647 151 L597 138 C592 136 593 133 598 133 L676 142 C693 143 694 119 678 117 L605 110 C600 109 600 106 605 106 L692 107 C709 106 709 82 692 82 L604 81 C599 81 599 78 604 77 L676 69 C692 66 690 44 674 45 L596 53 C580 55 566 54 558 49 C553 45 556 41 562 39 L614 27 C631 22 627 0 609 3 L548 14 C512 22 482 47 452 63 C400 57 345 48 290 42 C245 38 215 42 185 48 C130 43 70 45 8 50 Z",
                .Details = {
                    "M470 120 C510 134 545 145 582 150",
                    "M470 110 C515 118 555 123 600 124",
                    "M470 100 C515 98 555 95 600 94",
                    "M470 90 C515 82 555 72 596 66",
                    "M462 72 C500 54 530 36 562 26",
                    "M612 164 C616 159 617 154 616 148",
                    "M637 134 C640 129 641 123 640 118",
                    "M646 103 C649 98 649 90 646 85",
                    "M636 71 C638 65 637 57 634 52",
                    "M585 30 C587 24 586 17 583 12"},
                .Nails = {
                    "M642 169 L651 170 C656 166 656 158 651 155 L645 154 C641 158 640 165 642 169 Z",
                    "M676 138 L684 138 C689 134 689 125 684 121 L677 121 C673 126 673 133 676 138 Z",
                    "M691 103 L699 102 C703 98 703 90 699 86 L691 86 C687 91 687 98 691 103 Z",
                    "M676 65 L682 63 C686 59 685 52 680 49 L673 49 C670 54 671 61 676 65 Z",
                    "M611 23 L618 21 C622 17 620 9 615 7 L607 8 C605 13 607 19 611 23 Z"}}
        End Function

        ''' <summary>Bein von außen, Knie links, Kleinzehe vorn.</summary>
        Private Shared Function LegLateral() As NerveDrawing
            Return New NerveDrawing With {
                .Outline = "M8 52 C45 49 70 50 88 47 C104 40 128 41 138 50 C146 54 156 57 170 57 C270 58 380 68 466 78 C488 80 502 76 518 66 C560 46 610 34 652 22 C664 19 674 20 678 26 C686 23 696 28 696 36 C704 36 710 43 708 50 C715 53 718 61 713 67 C718 73 716 83 706 87 C694 92 686 97 676 105 C650 122 624 134 604 150 C588 164 578 180 562 190 C544 199 517 191 508 172 C502 154 484 143 462 139 C400 142 340 172 262 172 C210 172 172 158 138 152 C95 154 50 160 8 162 Z",
                .Details = {
                    "M678 26 C668 30 660 36 654 42",
                    "M696 36 C684 40 674 46 666 52",
                    "M708 50 C696 53 684 59 674 65",
                    "M713 67 C700 69 688 74 678 81",
                    "M470 132 C486 136 498 144 508 158",
                    "M120 146 C132 138 142 132 156 130"},
                .Nails = {
                    "M700 72 C706 70 711 73 710 78 C707 82 701 82 699 79 Z",
                    "M697 54 C702 52 707 54 706 58 C703 61 697 62 695 59 Z",
                    "M686 39 C691 37 695 39 694 43 C691 46 686 46 684 44 Z"}}
        End Function

        ''' <summary>Bein von innen, Knie links, Großzehe vorn.</summary>
        Private Shared Function LegMedial() As NerveDrawing
            Return New NerveDrawing With {
                .Outline = "M8 52 C45 49 70 50 88 47 C104 40 128 41 138 50 C146 54 156 57 170 57 C270 58 380 68 466 78 C488 80 502 76 518 66 C560 48 604 40 640 28 C662 19 688 10 704 18 C722 28 722 52 704 62 C694 68 688 74 684 84 C680 98 664 104 650 106 C630 112 612 132 598 152 C586 168 578 182 562 190 C544 199 517 191 508 172 C502 154 484 143 462 139 C400 142 340 172 262 172 C210 172 172 158 138 152 C95 154 50 160 8 162 Z",
                .Details = {
                    "M676 24 C672 38 674 54 682 66",
                    "M642 36 C634 50 636 70 646 86",
                    "M470 132 C486 136 498 144 508 158",
                    "M120 146 C132 138 142 132 156 130"},
                .Nails = {
                    "M692 20 C702 18 712 26 713 36 C706 34 696 30 692 20 Z"}}
        End Function

        Public Shared Function Create(id As NerveId, sensory As Boolean) As NerveDrawing
            Dim d As NerveDrawing
            Select Case id
                Case NerveId.Median
                    d = ArmPalmar()
                    d.Bones = {Bone(188, 58, 9, 7)}
                    If sensory Then
                        d.Course = {
                            "M8 76 C70 76 130 80 190 86 C270 95 370 102 452 100 C468 100 482 101 494 104",
                            "M494 104 C530 116 565 134 600 137 L668 144",
                            "M494 104 C530 104 565 106 606 106 L690 106",
                            "M490 106 C515 124 545 160 570 170 L606 184",
                            "M494 104 C530 98 565 86 602 82"}
                    Else
                        d.Course = {
                            "M8 76 C70 76 130 80 190 86 C270 95 370 102 452 100 C468 100 482 101 494 104",
                            "M486 102 C500 108 508 120 512 142",
                            "M494 104 C530 116 565 134 600 137 L668 144",
                            "M494 104 C530 104 565 106 606 106 L690 106",
                            "M490 106 C515 124 545 160 570 170 L606 184",
                            "M494 104 C530 98 565 86 602 82"}
                        d.Muscle = "M470 122 C488 124 520 142 548 166 C545 178 535 178 522 174 C498 164 478 146 466 134 C464 126 466 122 470 122 Z"
                        d.MuscleName = "M. abductor pollicis brevis"
                    End If
                Case NerveId.Ulnar
                    d = ArmPalmar()
                    d.Bones = {Bone(188, 64, 10, 8)}
                    If sensory Then
                        d.Course = {
                            "M8 66 C60 66 110 62 160 56 C185 50 208 57 232 65 C290 76 370 77 440 75 C456 75 466 75 476 74",
                            "M476 74 C515 68 555 54 590 50 L638 38",
                            "M476 74 C520 76 560 74 602 72"}
                    Else
                        d.Course = {
                            "M8 66 C60 66 110 62 160 56 C185 50 208 57 232 65 C290 76 370 77 440 75 C456 75 466 75 476 74",
                            "M476 74 C492 72 506 64 520 54",
                            "M476 74 C515 68 555 54 590 50 L638 38",
                            "M476 74 C520 76 560 74 602 72"}
                        d.Muscle = "M470 58 C484 48 505 44 530 43 C552 42 570 42 584 44 C586 52 580 58 566 60 C535 64 500 70 476 70 C468 68 466 62 470 58 Z"
                        d.MuscleName = "M. abductor digiti minimi"
                    End If
                Case NerveId.Radial
                    d = ArmDorsal()
                    d.Bones = {Bone(188, 74, 9, 7), Bone(446, 122, 8, 8)}
                    If sensory Then
                        d.Course = {
                            "M8 132 C40 120 70 72 110 61 C150 52 190 54 214 66",
                            "M214 66 C280 62 360 64 440 72 C480 74 510 66 536 59",
                            "M500 69 C530 55 560 36 590 26",
                            "M536 59 C565 58 600 62 640 58",
                            "M518 64 C550 76 575 90 600 92"}
                    Else
                        d.Course = {
                            "M8 132 C40 120 70 72 110 61 C150 52 190 54 214 66",
                            "M214 66 C250 86 305 96 370 112",
                            "M214 66 C280 62 360 64 440 72"}
                        d.Muscle = "M318 116 C345 106 385 104 425 108 C428 114 424 118 414 119 C380 124 345 128 322 126 C314 124 314 118 318 116 Z"
                        d.MuscleName = "M. extensor indicis"
                    End If
                Case NerveId.Peroneal
                    d = LegLateral()
                    d.Bones = {Bone(160, 104, 13, 11), Bone(502, 118, 16, 12)}
                    If sensory Then
                        d.Course = {
                            "M8 132 C50 134 100 136 140 130 C172 126 188 114 206 106",
                            "M206 106 C280 118 340 114 390 104 C440 96 490 92 530 80 C570 66 610 56 652 44",
                            "M530 80 C570 74 610 70 660 64"}
                    Else
                        d.Course = {
                            "M8 132 C50 134 100 136 140 130 C172 126 188 114 206 106",
                            "M206 106 C300 92 400 92 486 88 C510 86 540 90 572 92",
                            "M206 106 C300 116 390 106 470 98"}
                        d.Muscle = "M528 108 C548 90 585 74 622 66 C630 70 626 78 614 84 C590 98 560 112 536 116 C528 116 526 112 528 108 Z"
                        d.MuscleName = "M. extensor digitorum brevis"
                    End If
                Case NerveId.Tibial
                    d = LegMedial()
                    d.Bones = {Bone(502, 108, 16, 13)}
                    d.Course = {
                        "M8 134 C60 136 100 139 150 139 C240 138 340 120 420 122 C470 126 490 134 512 142 C530 148 540 148 556 142",
                        "M556 142 C590 136 620 106 650 95 C672 88 686 76 696 56",
                        "M556 142 C580 134 600 128 620 120"}
                    d.Muscle = "M534 164 C556 146 590 122 624 100 C640 90 654 84 660 88 C660 96 648 104 632 114 C606 134 584 160 562 174 C546 180 530 174 534 164 Z"
                    d.MuscleName = "M. abductor hallucis"
                Case Else
                    d = LegLateral()
                    d.Bones = {Bone(160, 104, 13, 11), Bone(502, 118, 16, 12)}
                    d.Course = {
                        "M8 132 C60 132 110 134 150 142 C230 160 310 152 370 142 C430 132 470 134 506 146 C530 154 550 148 580 132 C615 114 652 104 688 90"}
            End Select
            Return d
        End Function

    End Class

End Namespace
