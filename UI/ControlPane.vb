Option Strict On

Imports System.Drawing
Imports System.Windows.Forms

Namespace UI

    ''' <summary>
    ''' Rechte Leiste mit den Reglern. Die drei Reiter sind in jedem Bereich gleich:
    ''' Ableitung (Wo leite ich ab?), Gerät (Wie stelle ich ein?), Signal (Was steckt drin?).
    ''' </summary>
    Public Class ControlPane
        Inherits Panel

        Public Const ControlWidth As Integer = 272

        Private Shared ReadOnly TabNames As String() = {"Ableitung", "Gerät", "Signal"}
        Private Shared ReadOnly Questions As String() = {"Wo leite ich ab?", "Wie stelle ich das Gerät ein?", "Was steckt im Signal?"}

        Private ReadOnly _pages As New List(Of FlowLayoutPanel)
        Private ReadOnly _tabs As New SegmentBar(TabNames, AccessibleRole.PageTab)

        Public Sub New()
            Dock = DockStyle.Right
            Width = 316
            BackColor = Theme.Card
            For i = 0 To TabNames.Length - 1
                Dim page As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.TopDown, .WrapContents = False,
                                                      .AutoScroll = True, .Padding = New Padding(18, 0, 8, 16), .BackColor = Theme.Card, .Visible = (i = 0)}
                page.Controls.Add(New Label With {.Text = Questions(i), .Font = Theme.FontBase, .ForeColor = Theme.TextMuted, .AutoSize = False,
                                                  .Size = New Size(ControlWidth, 24), .TextAlign = ContentAlignment.MiddleLeft, .Margin = New Padding(0)})
                _pages.Add(page)
                Controls.Add(page)
            Next
            ' Reiterleiste genau so breit wie der Inhalt darunter (gleiche linke und rechte Kante)
            Dim tabHost As New Panel With {.Dock = DockStyle.Top, .Height = 52, .BackColor = Theme.Card}
            _tabs.Location = New Point(18, 12)
            _tabs.Size = New Size(ControlWidth, 34)
            AddHandler _tabs.SegmentClicked, Sub(i) ShowTab(i)
            tabHost.Controls.Add(_tabs)
            Controls.Add(tabHost)
            Controls.Add(New Panel With {.Dock = DockStyle.Left, .Width = 1, .BackColor = Theme.Border})
        End Sub

        ''' <summary>Seite eines Reiters, in die der Bereich seine Regler einfügt.</summary>
        Public ReadOnly Property Page(index As Integer) As FlowLayoutPanel
            Get
                Return _pages(index)
            End Get
        End Property

        Public Sub ShowTab(index As Integer)
            For i = 0 To _pages.Count - 1
                _pages(i).Visible = (i = index)
            Next
            _pages(index).BringToFront()
            _tabs.SelectedIndex = index
        End Sub

        ' ---------- kleine Bau-Helfer ----------

        Public Shared Sub AddSection(flow As FlowLayoutPanel, text As String)
            Dim lbl As New Label With {.Text = text, .Font = Theme.FontHeading, .ForeColor = Theme.TextDark, .AutoSize = False,
                                       .Size = New Size(ControlWidth, 30), .TextAlign = ContentAlignment.BottomLeft, .Margin = New Padding(0, 16, 0, 0)}
            Dim line As New Panel With {.Size = New Size(ControlWidth, 1), .BackColor = Theme.Border, .Margin = New Padding(0, 3, 0, 6)}
            flow.Controls.Add(lbl)
            flow.Controls.Add(line)
        End Sub

        Public Shared Sub AddLabel(flow As FlowLayoutPanel, text As String, hint As String)
            flow.Controls.Add(New Label With {.Text = text, .Font = Theme.FontBold, .ForeColor = Theme.TextDark, .AutoSize = False,
                                              .Size = New Size(ControlWidth, 20), .Margin = New Padding(0, 6, 0, 0)})
            flow.Controls.Add(New Label With {.Text = hint, .Font = Theme.FontSmall, .ForeColor = Theme.TextMuted, .AutoSize = False,
                                              .Size = New Size(ControlWidth, 18), .Margin = New Padding(0, 0, 0, 3)})
        End Sub

        Public Shared Sub AddHint(flow As FlowLayoutPanel, text As String)
            ' wächst mit dem Text, damit nichts abgeschnitten wird
            flow.Controls.Add(New Label With {.Text = text, .Font = Theme.FontSmall, .ForeColor = Theme.TextMuted, .AutoSize = True,
                                              .MaximumSize = New Size(ControlWidth, 0), .Margin = New Padding(0, 0, 0, 5)})
        End Sub

        Public Shared Sub AddSubLabel(flow As FlowLayoutPanel, text As String)
            flow.Controls.Add(New Label With {.Text = text, .Font = Theme.FontSmallBold, .ForeColor = Theme.TextMuted, .AutoSize = False,
                                              .Size = New Size(ControlWidth, 20), .Margin = New Padding(0, 6, 0, 0)})
        End Sub

        Public Shared Sub AddSpacer(flow As FlowLayoutPanel, h As Integer)
            flow.Controls.Add(New Panel With {.Size = New Size(ControlWidth, h), .Margin = New Padding(0)})
        End Sub

        Public Shared Sub SetupCombo(cmb As ComboBox, items As IEnumerable(Of String))
            cmb.DropDownStyle = ComboBoxStyle.DropDownList
            cmb.FlatStyle = FlatStyle.Standard
            cmb.Font = Theme.FontBase
            cmb.Width = ControlWidth
            cmb.Margin = New Padding(0, 0, 0, 6)
            cmb.Items.AddRange(items.Cast(Of Object)().ToArray())
        End Sub

        Public Shared Sub SetupToggle(flow As FlowLayoutPanel, t As ToggleSwitch, text As String, dot As Color)
            t.Text = text
            t.DotColor = dot
            t.Size = New Size(ControlWidth, 30)
            t.Margin = New Padding(0, 1, 0, 1)
            flow.Controls.Add(t)
        End Sub

    End Class

End Namespace
