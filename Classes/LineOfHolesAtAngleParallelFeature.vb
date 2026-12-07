Imports WE_ENG_V25_0.Core.Models

Public Class LineOfHolesAtAngleParallelFeature
    Inherits MachiningFeature

    Public Property StartX As Double

    Public Property StartY As Double

    Public Property Count As Integer

    Public Property XSpacing As Double

    Public Property YSpacing As Double

    ' Compatibility for older callers using the former polar representation.
    ' Geometry and new MM3 records use only XSpacing and YSpacing.
    Private _zeroSpacingAngle As Double

    Public Property Spacing As Double
        Get
            Return Math.Sqrt(XSpacing * XSpacing + YSpacing * YSpacing)
        End Get
        Set(value As Double)
            Dim radians As Double = (Angle Mod 360.0) * Math.PI / 180.0
            XSpacing = value * Math.Cos(radians)
            YSpacing = value * Math.Sin(radians)
        End Set
    End Property

    Public Property Angle As Double
        Get
            If XSpacing = 0.0 AndAlso YSpacing = 0.0 Then Return _zeroSpacingAngle
            Return Math.Atan2(YSpacing, XSpacing) * 180.0 / Math.PI
        End Get
        Set(value As Double)
            Dim distance As Double = Spacing
            _zeroSpacingAngle = value
            Dim radians As Double = (value Mod 360.0) * Math.PI / 180.0
            XSpacing = distance * Math.Cos(radians)
            YSpacing = distance * Math.Sin(radians)
        End Set
    End Property

    Public Property Tool As WE_ENG_V25_0.Core.Models.Tool

    Public Property Parameters As New HolePatternParameters

End Class