Imports WE_ENG_V25_0.Core.Models

Public Class BoltHoleCircleFeature
    Inherits MachiningFeature

    Public Property CenterX As Double

    Public Property CenterY As Double

    Public Property Radius As Double

    Public Property Count As Integer

    Public Property StartAngle As Double

    Public Property IncrementAngle As Double

    ' Legacy MM3 field. It records the requested rotating orientation,
    ' not whether the assigned station is physically auto-index capable.
    Public Property AutoIndex As Boolean

    Public Property KeepIndexAngle As Boolean
        Get
            Return AutoIndex
        End Get
        Set(value As Boolean)
            AutoIndex = value
        End Set
    End Property

    Public Property Tool As WE_ENG_V25_0.Core.Models.Tool

    Public Property Parameters As New HolePatternParameters

End Class