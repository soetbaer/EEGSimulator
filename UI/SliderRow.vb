Option Strict On

Imports System.Drawing
Imports System.Windows.Forms

Namespace UI

    ''' <summary>Regler mit Beschriftung links und aktuellem Wert rechts darüber.</summary>
    Public Class SliderRow
        Inherits Panel

        Private ReadOnly _name As New Label()
        Private ReadOnly _value As New Label()
        Private ReadOnly _track As New TrackBar()
        Private ReadOnly _unit As String
        Private _silent As Boolean

        ''' <summary>Der Benutzer hat den Wert geändert.</summary>
        Public Event ValueChanged As EventHandler

        Public Sub New(name As String, unit As String, minimum As Integer, maximum As Integer)
            _unit = unit
            Size = New Size(ControlPane.ControlWidth, 58)
            Margin = New Padding(0, 6, 0, 0)
            BackColor = Theme.Card
            _name.Text = name
            _name.Font = Theme.FontBold
            _name.ForeColor = Theme.TextDark
            _name.SetBounds(0, 0, 170, 22)
            _value.Font = Theme.FontBold
            _value.ForeColor = Theme.AccentDark
            _value.TextAlign = ContentAlignment.TopRight
            _value.SetBounds(170, 0, Width - 170, 22)
            _track.AutoSize = False
            _track.SetRange(minimum, maximum)
            _track.TickStyle = TickStyle.None
            _track.SmallChange = 1
            _track.LargeChange = 5
            _track.BackColor = Theme.Card
            _track.AccessibleName = $"{name} in {unit}"
            _track.SetBounds(-6, 24, Width + 12, 32)
            AddHandler _track.ValueChanged, Sub()
                                                ShowValue()
                                                If Not _silent Then RaiseEvent ValueChanged(Me, EventArgs.Empty)
                                            End Sub
            Controls.AddRange({_name, _value, _track})
            ShowValue()
        End Sub

        ''' <summary>Aktueller Wert. Setzen löst kein Ereignis aus.</summary>
        Public Property Value As Integer
            Get
                Return _track.Value
            End Get
            Set(v As Integer)
                _silent = True
                _track.Value = Math.Max(_track.Minimum, Math.Min(_track.Maximum, v))
                _silent = False
                ShowValue()
            End Set
        End Property

        Private Sub ShowValue()
            _value.Text = $"{_track.Value} {_unit}"
        End Sub

    End Class

End Namespace
