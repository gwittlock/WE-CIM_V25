
Public Class GeoArc
    Inherits GeoEntity

    Public Sub New()
        MyBase.New()
    End Sub

    Friend Sub New(existingID As Integer)
        MyBase.New(existingID)
    End Sub

    Public Property StartPoint As GeoPoint
    Public Property EndPoint As GeoPoint
    Public Property Center As GeoPoint
    Public Property Radius As Double
    Public Property StartAngle As Double
    Public Property EndAngle As Double
    Public Property IsClockwise As Boolean

    <System.ComponentModel.ReadOnlyAttribute(True)>
    Public ReadOnly Property SweepAngle As Double

        Get

            Dim sweep As Double =
                ToolShapes.Geometry2D.GetDirectedArcSweep(
                    StartAngle * Math.PI / 180.0,
                    EndAngle * Math.PI / 180.0,
                    IsClockwise)

            Return sweep * 180.0 / Math.PI

        End Get


    End Property

    <System.ComponentModel.ReadOnlyAttribute(True)>
    Public ReadOnly Property ArcLength As Double
        Get
            Return Radius * SweepAngle * Math.PI / 180.0
        End Get
    End Property

End Class
