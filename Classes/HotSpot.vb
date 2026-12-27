Imports System.Drawing
Imports FabV25_WIN8.ToolShapes

Public Enum HotSpotType
    None = 0
    Endpoint = 1
    Midpoint = 2
    Center = 3
    Intersection = 4
    Quadrant = 5
End Enum

Public Class HotSpot

    Public Property Type As HotSpotType
    Public Property WorldPointD As PointD
    Public Property ScreenPoint As PointF
    Public Property Entity1 As GeoEntity
    Public Property Entity2 As GeoEntity

    Public Sub New()

        Type = HotSpotType.None
        WorldPointD = New PointD(0.0R, 0.0R)
        ScreenPoint = PointF.Empty
        Entity1 = Nothing
        Entity2 = Nothing

    End Sub

    Public Sub New(
        spotType As HotSpotType,
        worldPoint As PointD,
        entity1 As GeoEntity)

        Me.Type = spotType
        Me.WorldPointD = worldPoint
        Me.ScreenPoint = PointF.Empty
        Me.Entity1 = entity1
        Me.Entity2 = Nothing

    End Sub

    Public Sub New(
        spotType As HotSpotType,
        worldPoint As PointD,
        entity1 As GeoEntity,
        entity2 As GeoEntity)

        Me.Type = spotType
        Me.WorldPointD = worldPoint
        Me.ScreenPoint = PointF.Empty
        Me.Entity1 = entity1
        Me.Entity2 = entity2

    End Sub

End Class