
Imports System.Drawing
Imports System.Linq


Namespace ToolShapes




    Public Class SingleDToolShape
        Inherits ToolShape

        Public Sub New(
            diameter As Double,
            width As Double)

            MyBase.New(
                ToolShapeType.Single_D,
                CreateSingleDProfile(
                    diameter,
                    width))

        End Sub

        Private Shared Function CreateSingleDProfile(
            diameter As Double,
            width As Double) As IPath2D

            If diameter <= 0 Then
                Throw New ArgumentOutOfRangeException(
                    NameOf(diameter))
            End If

            If width <= 0 OrElse width > diameter Then
                Throw New ArgumentOutOfRangeException(
                    NameOf(width),
                    "Width must be greater than zero and cannot exceed the tool diameter.")
            End If

            Dim radius As Double = diameter / 2.0

            ' V24 convention:
            ' At zero degrees the flat is on the bottom.
            Dim flatY As Double = radius - width

            Dim halfChord As Double =
                Math.Sqrt(
                    Math.Max(
                        0.0,
                        radius * radius -
                        flatY * flatY))

            Dim startAngle As Double =
                Math.Atan2(flatY, halfChord)

            Dim endAngle As Double =
                Math.Atan2(flatY, -halfChord)

            If endAngle <= startAngle Then
                endAngle += 2.0 * Math.PI
            End If

            Dim startPoint As New PointF(
                CSng(halfChord),
                CSng(flatY))

            Dim endPoint As New PointF(
                CSng(-halfChord),
                CSng(flatY))

            Dim path As New Path2D()

            ' Circular portion, counterclockwise.
            path.Add(
                New ArcSegment2D(
                    New PointF(0.0F, 0.0F),
                    radius,
                    startAngle,
                    endAngle,
                    False))

            ' Bottom flat.
            path.Add(
                New LineSegment2D(
                    endPoint,
                    startPoint))

            Return path

        End Function

        Public ReadOnly Property Diameter As Double
            Get
                Dim arc As ArcSegment2D =
                    CuttingProfile.Segments.
                    OfType(Of ArcSegment2D)().
                    FirstOrDefault()

                If arc Is Nothing Then Return 0.0

                Return arc.Radius * 2.0
            End Get
        End Property

        Public ReadOnly Property Width As Double
            Get
                Dim box As RectangleF =
                    CuttingProfile.BoundingBox

                Return box.Height
            End Get
        End Property

        Public Overrides ReadOnly Property EffectiveDiameter As Double
            Get
                Return Diameter
            End Get
        End Property

        Public Overrides ReadOnly Property EffectiveRadius As Double
            Get
                Return Diameter / 2.0
            End Get
        End Property

        Public Overrides Function IsCompatibleWithFeature(
            feature As IGeometricFeature) As Boolean

            If feature Is Nothing Then Return False

            If feature.MinSlotWidth < EffectiveDiameter Then
                Return False
            End If

            Return True

        End Function

        Public Overrides Function CanCutInternalCorner(
            radius As Double) As Boolean

            Return radius >= EffectiveRadius

        End Function

        Public Overrides Function CanSlot(
            width As Double) As Boolean

            Return width >= EffectiveDiameter

        End Function

        Public Overrides Function GetProfileOffset() As Double

            Return EffectiveRadius

        End Function

        Public Overrides Function DecomposePath(
            inputPath As IPath2D) As IEnumerable(Of IToolMotion)

            Return ToolpathGenerator.OffsetPath(
                inputPath,
                GetProfileOffset())

        End Function

    End Class
End Namespace
