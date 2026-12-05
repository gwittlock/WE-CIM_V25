Imports System.Drawing
Imports FabV25_WIN8.DxfGeometryHelpers.ImportedEntity

Public MustInherit Class CadEntity
    Implements isSelectable

    Public Property LayerName As String
    Public Property Color As Color
    Public Property GeometryType As EntityType

    Public Property IsSelected As Boolean Implements isSelectable.IsSelected
    Public Property IsHovered As Boolean Implements isSelectable.IsHovered

    Public MustOverride Sub Translate(dx As Double, dy As Double)

    Public Enum EntityType
        Line = 0
        Circle = 1
        Arc = 2
        Polyline = 3
        Rectangle = 4
        Point = 5
    End Enum


    Public Class CadLine
        Inherits CadEntity

        Public Property StartPoint As PointD
        Public Property EndPoint As PointD

        Public Sub New()

            GeometryType = GeometryTypeEnum.Line

        End Sub

        Public Overrides Sub Translate(
            dx As Double,
            dy As Double)

            StartPoint = New PointD(
                StartPoint.X + dx,
                StartPoint.Y + dy)

            EndPoint = New PointD(
                EndPoint.X + dx,
                EndPoint.Y + dy)

        End Sub

    End Class


    Public Class CadCircle
        Inherits CadEntity

        Public Property Center As PointD
        Public Property Radius As Double

        Public Sub New()

            GeometryType = GeometryTypeEnum.Circle

        End Sub

        Public Overrides Sub Translate(
            dx As Double,
            dy As Double)

            Center = New PointD(
                Center.X + dx,
                Center.Y + dy)

        End Sub

    End Class


    Public Class CadArc
        Inherits CadEntity

        Public Property Center As PointD
        Public Property Radius As Double
        Public Property StartAngle As Double
        Public Property EndAngle As Double
        Public Property IsClockwise As Boolean

        Public Sub New()

            GeometryType = GeometryTypeEnum.Arc

        End Sub

        Public Overrides Sub Translate(
            dx As Double,
            dy As Double)

            Center = New PointD(
                Center.X + dx,
                Center.Y + dy)

        End Sub

    End Class

End Class