Imports System.Drawing
Imports FabV25_WIN8.DxfGeometryHelpers
Imports FabV25_WIN8

Public Class CadPoint
    Inherits CadEntity

    Public Property Position As PointD

    Public Sub New(pos As PointD)

        Me.Position = pos
        Me.GeometryType =
            DxfGeometryHelpers.GeometryTypeEnum.Point

    End Sub

    Public Overrides Sub Translate(
        dx As Double,
        dy As Double)

        Position = New PointD(
            Position.X + dx,
            Position.Y + dy)

    End Sub

    Public Function HitTest(
        pt As PointF,
        tolerance As Single) As Boolean

        Return Distance(pt, Position) <= CDbl(tolerance)

    End Function

    Public Function GetLayer() As String

        Return Me.LayerName

    End Function

    Public Function GetTool() As String
    End Function

    Private Function Distance(
        a As PointF,
        b As PointD) As Double

        Dim dx As Double = CDbl(a.X) - b.X
        Dim dy As Double = CDbl(a.Y) - b.Y

        Return Math.Sqrt(dx * dx + dy * dy)

    End Function

End Class