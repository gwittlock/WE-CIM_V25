Imports System.Drawing

Namespace ToolShapes

#Region "Enums"

    Public Enum PathSegmentType
        Line
        Arc
    End Enum

    Public Enum ProfileContainmentResult
        Outside
        Inside
        Intersecting
        Touching
        Invalid
    End Enum

    Public Enum SegmentIntersectionResult
        None
        Crossing
        Touching
        Overlapping
    End Enum

    Public Enum ToolMotionType
        Rapid
        LinearCut
        ArcCut
    End Enum

    Public Enum FeatureType
        Profile
        Pocket
        Slot
        Drill
        Engrave
    End Enum

    Public Enum ToolShapeType
        Round
        Square
        Rectangle
        Obround
        Diamond
        CornerRadius
        Single_D
        Double_D
        Trapezoid
        Keyhole
        Hexagon
        Custom
    End Enum

#End Region

#Region "Path Geometry"

    Public Interface IPathSegment
        ReadOnly Property SegmentType As PathSegmentType
        ReadOnly Property StartPoint As PointF
        ReadOnly Property EndPoint As PointF
        ReadOnly Property StartPointD As PointD
        ReadOnly Property EndPointD As PointD
        ReadOnly Property Length As Double
    End Interface

    Public Class LineSegment2D
        Implements IPathSegment

        ' Authoritative model coordinates. PointF accessors are temporary
        ' compatibility projections for callers not yet migrated.
        Public ReadOnly Property StartPointD As PointD Implements IPathSegment.StartPointD
        Public ReadOnly Property EndPointD As PointD Implements IPathSegment.EndPointD

        Public ReadOnly Property StartPoint As PointF Implements IPathSegment.StartPoint
            Get
                Return StartPointD.ToPointF()
            End Get
        End Property

        Public ReadOnly Property EndPoint As PointF Implements IPathSegment.EndPoint
            Get
                Return EndPointD.ToPointF()
            End Get
        End Property

        Public Sub New(startPt As PointF, endPt As PointF)
            Me.New(New PointD(startPt.X, startPt.Y),
                   New PointD(endPt.X, endPt.Y))
        End Sub

        Public Sub New(startPt As PointD, endPt As PointD)
            StartPointD = startPt
            EndPointD = endPt
        End Sub

        Public ReadOnly Property SegmentType As PathSegmentType Implements IPathSegment.SegmentType
            Get
                Return PathSegmentType.Line
            End Get
        End Property

        Public ReadOnly Property Length As Double Implements IPathSegment.Length
            Get
                Return Math.Sqrt(
                    (EndPointD.X - StartPointD.X) ^ 2 +
                    (EndPointD.Y - StartPointD.Y) ^ 2
                )
            End Get
        End Property
    End Class
    Public Class ArcSegment2D
        Implements IPathSegment

        Public ReadOnly Property CenterD As PointD

        Public ReadOnly Property Center As PointF
            Get
                Return CenterD.ToPointF()
            End Get
        End Property
        Public ReadOnly Property Radius As Double
        Public ReadOnly Property StartAngle As Double
        Public ReadOnly Property EndAngle As Double
        Public ReadOnly Property IsClockwise As Boolean

        ' Authoritative model coordinates. PointF accessors are temporary
        ' compatibility projections for callers not yet migrated.
        Public ReadOnly Property StartPointD As PointD Implements IPathSegment.StartPointD
        Public ReadOnly Property EndPointD As PointD Implements IPathSegment.EndPointD

        Public ReadOnly Property StartPoint As PointF Implements IPathSegment.StartPoint
            Get
                Return StartPointD.ToPointF()
            End Get
        End Property

        Public ReadOnly Property EndPoint As PointF Implements IPathSegment.EndPoint
            Get
                Return EndPointD.ToPointF()
            End Get
        End Property

        Public Sub New(
        center As PointF,
        radius As Double,
        startAngle As Double,
        endAngle As Double,
        isClockwise As Boolean
    )

            Me.New(New PointD(center.X, center.Y),
                   radius, startAngle, endAngle, isClockwise)
        End Sub

        Public Sub New(
            center As PointD,
            radius As Double,
            startAngle As Double,
            endAngle As Double,
            isClockwise As Boolean)

            Me.CenterD = center
            Me.Radius = radius
            Me.StartAngle = startAngle
            Me.EndAngle = endAngle
            Me.IsClockwise = isClockwise

            StartPointD = Geometry2D.PointOnCircleD(
            center,
            radius,
            startAngle)

            EndPointD = Geometry2D.PointOnCircleD(
            center,
            radius,
            endAngle)

        End Sub

        Public ReadOnly Property SegmentType As PathSegmentType _
        Implements IPathSegment.SegmentType

            Get
                Return PathSegmentType.Arc
            End Get

        End Property

        Public ReadOnly Property Length As Double _
    Implements IPathSegment.Length

            Get

                Dim sweep As Double =
            Geometry2D.GetDirectedArcSweep(
                StartAngle,
                EndAngle,
                IsClockwise)

                Return sweep * Radius

            End Get

        End Property

    End Class

    Public Interface IPath2D
        ReadOnly Property Segments As IEnumerable(Of IPathSegment)
        ReadOnly Property IsClosed As Boolean
        ReadOnly Property BoundingBox As RectangleF
        ReadOnly Property BoundingBoxD As RectangleD
    End Interface

    Public Class Path2D
        Implements IPath2D

        Private ReadOnly _segments As New List(Of IPathSegment)

        Public Sub Add(segment As IPathSegment)
            _segments.Add(segment)
        End Sub

        Public Sub RemoveLast()
            If _segments.Count > 0 Then
                _segments.RemoveAt(_segments.Count - 1)
            End If
        End Sub
        Public Sub Clear()
            _segments.Clear()
        End Sub

        Public ReadOnly Property Segments As IEnumerable(Of IPathSegment) _
            Implements IPath2D.Segments
            Get
                Return _segments
            End Get
        End Property

        Public ReadOnly Property IsClosed As Boolean _
    Implements IPath2D.IsClosed

            Get
                If _segments.Count = 0 Then
                    Return False
                End If

                Const tolerance As Double = 0.000001

                ' Start of the current contour.
                Dim contourStart As PointD =
            _segments(0).StartPointD

                ' End of the previous segment.
                Dim previousEnd As PointD =
            _segments(0).EndPointD

                For index As Integer = 1 To _segments.Count - 1

                    Dim current As IPathSegment =
                _segments(index)

                    If PointsEqual(
                previousEnd,
                current.StartPointD,
                tolerance) Then

                        ' Continue the current contour.
                        previousEnd = current.EndPointD

                    Else

                        ' A new contour is starting.
                        ' The previous contour must already be closed.
                        If Not PointsEqual(
                    previousEnd,
                    contourStart,
                    tolerance) Then

                            Return False
                        End If

                        ' Start the new contour.
                        contourStart = current.StartPointD
                        previousEnd = current.EndPointD

                    End If

                Next

                ' The final contour must also be closed.
                Return PointsEqual(
            previousEnd,
            contourStart,
            tolerance)

            End Get
        End Property

        Public ReadOnly Property BoundingBox As RectangleF _
            Implements IPath2D.BoundingBox
            Get
                Return Geometry2D.ComputeBoundingBox(_segments)
            End Get
        End Property

        Public ReadOnly Property BoundingBoxD As RectangleD _
            Implements IPath2D.BoundingBoxD
            Get
                Return Geometry2D.ComputeBoundingBoxD(_segments)
            End Get
        End Property

        Private Shared Function PointsEqual(
    p1 As PointD,
    p2 As PointD,
    tolerance As Double) As Boolean

            Dim dx As Double =
                CDbl(p1.X) - CDbl(p2.X)

            Dim dy As Double =
                CDbl(p1.Y) - CDbl(p2.Y)

            Return Math.Sqrt(
                dx * dx +
                dy * dy) <= tolerance

        End Function
    End Class

#End Region

#Region "Tool Motion"

    Public Interface IToolMotion
        ReadOnly Property MotionType As ToolMotionType
        ReadOnly Property FeedRate As Double
        ReadOnly Property Geometry As Object
    End Interface

    Public Class LinearToolMotion
        Implements IToolMotion

        Public ReadOnly Property StartPoint As PointF
        Public ReadOnly Property EndPoint As PointF

        Public ReadOnly Property FeedRate As Double _
            Implements IToolMotion.FeedRate

        Public Sub New(startPt As PointF, endPt As PointF, feed As Double)
            StartPoint = startPt
            EndPoint = endPt
            FeedRate = feed
        End Sub

        Public ReadOnly Property MotionType As ToolMotionType _
            Implements IToolMotion.MotionType
            Get
                Return ToolMotionType.LinearCut
            End Get
        End Property

        Public ReadOnly Property Geometry As Object _
            Implements IToolMotion.Geometry
            Get
                Return Me
            End Get
        End Property
    End Class

#End Region

#Region "Features"

    Public Interface IGeometricFeature
        ReadOnly Property FeatureType As FeatureType
        ReadOnly Property SourcePath As IPath2D
        ReadOnly Property MinCornerRadius As Double
        ReadOnly Property MinSlotWidth As Double
        ReadOnly Property IsClosed As Boolean
        ReadOnly Property Area As Double
    End Interface

#End Region


#Region "Tool Shapes"

    Public MustInherit Class ToolShape

        Public ReadOnly Property ShapeType As ToolShapeType

        ''' <summary>
        ''' Authoritative 2D geometry of the physical tool.
        ''' The geometry is defined in the tool's local coordinate system,
        ''' with (0,0) as the tool reference center.
        ''' The geometry may contain one or more open or closed contours.
        ''' </summary>
        Public ReadOnly Property CuttingProfile As IPath2D

        Public Overridable ReadOnly Property DisplayName As String

        Public MustOverride ReadOnly Property EffectiveDiameter As Double
        Public MustOverride ReadOnly Property EffectiveRadius As Double

        Public Overridable Function IsCompatibleWithFeature(
        feature As IGeometricFeature) As Boolean

            Return True

        End Function

        Public Overridable ReadOnly Property MinInternalCornerRadius As Double
            Get
                Return EffectiveRadius
            End Get
        End Property

        Public MustOverride Function CanCutInternalCorner(
        radius As Double) As Boolean

        Public MustOverride Function CanSlot(
        width As Double) As Boolean

        Public MustOverride Function GetProfileOffset() As Double

        Public MustOverride Function DecomposePath(
        inputPath As IPath2D) As IEnumerable(Of IToolMotion)

        Protected Sub New(
    shapeType As ToolShapeType,
    cuttingProfile As IPath2D)

            If cuttingProfile Is Nothing Then
                Throw New ArgumentNullException(NameOf(cuttingProfile))
            End If

            Me.ShapeType = shapeType
            Me.CuttingProfile = cuttingProfile
        End Sub

    End Class
#End Region
#Region "ToolShape Compatibility Overrides"

    Public Class RoundToolShape
        Inherits ToolShape

        Public Sub New(diameter As Double)

            MyBase.New(
            ToolShapeType.Round,
            CreateCircularProfile(diameter / 2.0))

        End Sub

        Private Shared Function CreateCircularProfile(
        radius As Double) As IPath2D

            If radius <= 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(radius))
            End If

            Dim path As New Path2D()

            ' A complete circle is represented as one 360-degree arc.
            path.Add(
            New ArcSegment2D(
                New PointD(0.0F, 0.0F),
                radius,
                0.0,
                Math.PI * 2.0,
                False))

            Return path

        End Function

        Public ReadOnly Property Diameter As Double
            Get
                Return CuttingProfile.BoundingBoxD.Width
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

            If feature Is Nothing Then
                Return False
            End If

            ' Cannot cut internal corners smaller than tool radius.
            If feature.MinCornerRadius < EffectiveRadius Then
                Return False
            End If

            ' Cannot slot narrower than tool diameter.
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

    Public Class SquareToolShape
        Inherits ToolShape

        Public Sub New(
    size As Double,
    cornerRadius As Double)

            MyBase.New(
        ToolShapeType.Square,
        CreateSquareProfile(size, cornerRadius))

        End Sub
        Private Shared Function CreateSquareProfile(
    size As Double,
    cornerRadius As Double) As IPath2D

            If size <= 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(size))
            End If

            If cornerRadius < 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(cornerRadius))
            End If

            If cornerRadius > size / 2.0 Then
                Throw New ArgumentOutOfRangeException(
            NameOf(cornerRadius),
            "Corner radius cannot exceed half the square size.")
            End If

            Dim half As Double = size / 2.0
            Dim path As New Path2D()

            ' ---------------------------------------------------------
            ' Sharp-corner square
            ' ---------------------------------------------------------
            If cornerRadius = 0 Then

                ' Bottom
                path.Add(
            New LineSegment2D(
                New PointD(-half, -half),
                New PointD(half, -half)))

                ' Right
                path.Add(
            New LineSegment2D(
                New PointD(half, -half),
                New PointD(half, half)))

                ' Top
                path.Add(
            New LineSegment2D(
                New PointD(half, half),
                New PointD(-half, half)))

                ' Left
                path.Add(
            New LineSegment2D(
                New PointD(-half, half),
                New PointD(-half, -half)))

                Return path

            End If

            ' ---------------------------------------------------------
            ' Rounded-corner square
            ' ---------------------------------------------------------

            Dim r As Double = cornerRadius

            ' Bottom
            path.Add(
        New LineSegment2D(
            New PointD(-half + r, -half),
            New PointD(half - r, -half)))

            ' Bottom-right corner
            path.Add(
        New ArcSegment2D(
            New PointD(half - r, -half + r),
            r,
            -Math.PI / 2.0,
            0.0,
            False))

            ' Right
            path.Add(
        New LineSegment2D(
            New PointD(half, -half + r),
            New PointD(half, half - r)))

            ' Top-right corner
            path.Add(
        New ArcSegment2D(
            New PointD(half - r, half - r),
            r,
            0.0,
            Math.PI / 2.0,
            False))

            ' Top
            path.Add(
        New LineSegment2D(
            New PointD(half - r, half),
            New PointD(-half + r, half)))

            ' Top-left corner
            path.Add(
        New ArcSegment2D(
            New PointD(-half + r, half - r),
            r,
            Math.PI / 2.0,
            Math.PI,
            False))

            ' Left
            path.Add(
        New LineSegment2D(
            New PointD(-half, half - r),
            New PointD(-half, -half + r)))

            ' Bottom-left corner
            path.Add(
        New ArcSegment2D(
            New PointD(-half + r, -half + r),
            r,
            Math.PI,
            3.0 * Math.PI / 2.0,
            False))

            Return path

        End Function

        Public ReadOnly Property Size As Double
            Get
                Return CuttingProfile.BoundingBoxD.Width
            End Get
        End Property

        Public Overrides ReadOnly Property EffectiveDiameter As Double
            Get
                ' For a non-round tool this represents the minimum
                ' effective cutting width used by the selector.
                Return Size
            End Get
        End Property

        Public Overrides ReadOnly Property EffectiveRadius As Double
            Get
                Return Size / 2.0
            End Get
        End Property

        Public Overrides Function IsCompatibleWithFeature(
        feature As IGeometricFeature) As Boolean

            If feature Is Nothing Then
                Return False
            End If

            ' Square tools cannot enter a slot narrower than the square.
            If feature.MinSlotWidth < Size Then
                Return False
            End If

            Return True

        End Function

        Public Overrides Function CanCutInternalCorner(
        radius As Double) As Boolean

            ' A square tool can reach a sharp internal corner.
            Return True

        End Function

        Public Overrides Function CanSlot(
        width As Double) As Boolean

            Return width >= Size

        End Function

        Public Overrides Function GetProfileOffset() As Double

            Return Size / 2.0

        End Function

        Public Overrides Function DecomposePath(
        inputPath As IPath2D) As IEnumerable(Of IToolMotion)

            Return ToolpathGenerator.OffsetPath(
            inputPath,
            GetProfileOffset())

        End Function

    End Class

    Public Class RectangularToolShape
        Inherits ToolShape

        Public Sub New(
    width As Double,
    height As Double,
    cornerRadius As Double)

            MyBase.New(
        ToolShapeType.Rectangle,
        CreateRectangleProfile(
            width,
            height,
            cornerRadius))

        End Sub

        Private Shared Function CreateRectangleProfile(
    width As Double,
    height As Double,
    cornerRadius As Double) As IPath2D

            If width <= 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(width))
            End If

            If height <= 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(height))
            End If

            If cornerRadius < 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(cornerRadius))
            End If

            If cornerRadius > Math.Min(width, height) / 2.0 Then
                Throw New ArgumentOutOfRangeException(
            NameOf(cornerRadius),
            "Corner radius cannot exceed half the smaller rectangle dimension.")
            End If

            Dim halfWidth As Double = width / 2.0
            Dim halfHeight As Double = height / 2.0

            Dim path As New Path2D()

            ' ---------------------------------------------------------
            ' Sharp-corner rectangle
            ' ---------------------------------------------------------
            If cornerRadius = 0 Then

                ' Bottom
                path.Add(
            New LineSegment2D(
                New PointD(-halfWidth, -halfHeight),
                New PointD(halfWidth, -halfHeight)))

                ' Right
                path.Add(
            New LineSegment2D(
                New PointD(halfWidth, -halfHeight),
                New PointD(halfWidth, halfHeight)))

                ' Top
                path.Add(
            New LineSegment2D(
                New PointD(halfWidth, halfHeight),
                New PointD(-halfWidth, halfHeight)))

                ' Left
                path.Add(
            New LineSegment2D(
                New PointD(-halfWidth, halfHeight),
                New PointD(-halfWidth, -halfHeight)))

                Return path

            End If

            ' ---------------------------------------------------------
            ' Rounded-corner rectangle
            ' ---------------------------------------------------------

            Dim r As Double = cornerRadius

            ' Bottom
            path.Add(
        New LineSegment2D(
            New PointD(-halfWidth + r, -halfHeight),
            New PointD(halfWidth - r, -halfHeight)))

            ' Bottom-right
            path.Add(
        New ArcSegment2D(
            New PointD(halfWidth - r, -halfHeight + r),
            r,
            -Math.PI / 2.0,
            0.0,
            False))

            ' Right
            path.Add(
        New LineSegment2D(
            New PointD(halfWidth, -halfHeight + r),
            New PointD(halfWidth, halfHeight - r)))

            ' Top-right
            path.Add(
        New ArcSegment2D(
            New PointD(halfWidth - r, halfHeight - r),
            r,
            0.0,
            Math.PI / 2.0,
            False))

            ' Top
            path.Add(
        New LineSegment2D(
            New PointD(halfWidth - r, halfHeight),
            New PointD(-halfWidth + r, halfHeight)))

            ' Top-left
            path.Add(
        New ArcSegment2D(
            New PointD(-halfWidth + r, halfHeight - r),
            r,
            Math.PI / 2.0,
            Math.PI,
            False))

            ' Left
            path.Add(
        New LineSegment2D(
            New PointD(-halfWidth, halfHeight - r),
            New PointD(-halfWidth, -halfHeight + r)))

            ' Bottom-left
            path.Add(
        New ArcSegment2D(
            New PointD(-halfWidth + r, -halfHeight + r),
            r,
            Math.PI,
            3.0 * Math.PI / 2.0,
            False))

            Return path

        End Function

        Public ReadOnly Property Width As Double
            Get
                Return CuttingProfile.BoundingBoxD.Width
            End Get
        End Property

        Public ReadOnly Property Height As Double
            Get
                Return CuttingProfile.BoundingBoxD.Height
            End Get
        End Property

        Public Overrides ReadOnly Property EffectiveDiameter As Double
            Get
                ' For a rectangular tool, use the smaller cutting dimension
                ' as the effective width for tool-selection purposes.
                Return Math.Min(Width, Height)
            End Get
        End Property

        Public Overrides ReadOnly Property EffectiveRadius As Double
            Get
                Return EffectiveDiameter / 2.0
            End Get
        End Property

        Public Overrides Function IsCompatibleWithFeature(
        feature As IGeometricFeature) As Boolean

            If feature Is Nothing Then
                Return False
            End If

            If feature.MinSlotWidth < EffectiveDiameter Then
                Return False
            End If

            Return True

        End Function

        Public Overrides Function CanCutInternalCorner(
        radius As Double) As Boolean

            ' Rectangular tool has square corners.
            Return True

        End Function

        Public Overrides Function CanSlot(
        width As Double) As Boolean

            Return width >= EffectiveDiameter

        End Function

        Public Overrides Function GetProfileOffset() As Double

            Return EffectiveDiameter / 2.0

        End Function

        Public Overrides Function DecomposePath(
        inputPath As IPath2D) As IEnumerable(Of IToolMotion)

            Return ToolpathGenerator.OffsetPath(
            inputPath,
            GetProfileOffset())

        End Function

    End Class
    'Public Class CornerRadiusToolShape
    '    Inherits ToolShape

    '    Public Sub New(
    '    diameter As Double,
    '    cornerRadius As Double)
    '        MyBase.New(
    '        ToolShapeType.CornerRadius,
    '        CreateCornerRadiusProfile(
    '            diameter,
    '            cornerRadius))

    '    End Sub

    '    Private Shared Function CreateCornerRadiusProfile(
    '    diameter As Double,
    '    cornerRadius As Double) As IPath2D

    '        If diameter <= 0 Then
    '            Throw New ArgumentOutOfRangeException(NameOf(diameter))
    '        End If

    '        If cornerRadius < 0 Then
    '            Throw New ArgumentOutOfRangeException(NameOf(cornerRadius))
    '        End If

    '        ' Temporary compatibility constructor.
    '        '
    '        ' This creates a square tool profile with the supplied
    '        ' corner radius applied equally to all four corners.
    '        '
    '        ' The profile itself remains authoritative. The next
    '        ' refinement will allow the four corner radii to differ.

    '        Dim half As Double = diameter / 2.0

    '        If cornerRadius > half Then
    '            Throw New ArgumentException(
    '            "Corner radius cannot exceed half the tool diameter.",
    '            NameOf(cornerRadius))
    '        End If

    '        Dim path As New Path2D()

    '        If cornerRadius = 0 Then

    '            path.Add(
    '            New LineSegment2D(
    '                New PointF(CSng(-half), CSng(-half)),
    '                New PointF(CSng(half), CSng(-half))))

    '            path.Add(
    '            New LineSegment2D(
    '                New PointF(CSng(half), CSng(-half)),
    '                New PointF(CSng(half), CSng(half))))

    '            path.Add(
    '            New LineSegment2D(
    '                New PointF(CSng(half), CSng(half)),
    '                New PointF(CSng(-half), CSng(half))))

    '            path.Add(
    '            New LineSegment2D(
    '                New PointF(CSng(-half), CSng(half)),
    '                New PointF(CSng(-half), CSng(-half))))

    '            Return path

    '        End If

    '        ' Bottom edge
    '        path.Add(
    '        New LineSegment2D(
    '            New PointF(
    '                CSng(-half + cornerRadius),
    '                CSng(-half)),
    '            New PointF(
    '                CSng(half - cornerRadius),
    '                CSng(-half))))

    '        ' Bottom-right corner
    '        path.Add(
    '        New ArcSegment2D(
    '            New PointF(
    '                CSng(half - cornerRadius),
    '                CSng(-half + cornerRadius)),
    '            cornerRadius,
    '            -Math.PI / 2.0,
    '            0.0,
    '            False))

    '        ' Right edge
    '        path.Add(
    '        New LineSegment2D(
    '            New PointF(
    '                CSng(half),
    '                CSng(-half + cornerRadius)),
    '            New PointF(
    '                CSng(half),
    '                CSng(half - cornerRadius))))

    '        ' Top-right corner
    '        path.Add(
    '        New ArcSegment2D(
    '            New PointF(
    '                CSng(half - cornerRadius),
    '                CSng(half - cornerRadius)),
    '            cornerRadius,
    '            0.0,
    '            Math.PI / 2.0,
    '            False))

    '        ' Top edge
    '        path.Add(
    '        New LineSegment2D(
    '            New PointF(
    '                CSng(half - cornerRadius),
    '                CSng(half)),
    '            New PointF(
    '                CSng(-half + cornerRadius),
    '                CSng(half))))

    '        ' Top-left corner
    '        path.Add(
    '        New ArcSegment2D(
    '            New PointF(
    '                CSng(-half + cornerRadius),
    '                CSng(half - cornerRadius)),
    '            cornerRadius,
    '            Math.PI / 2.0,
    '            Math.PI,
    '            False))

    '        ' Left edge
    '        path.Add(
    '        New LineSegment2D(
    '            New PointF(
    '                CSng(-half),
    '                CSng(half - cornerRadius)),
    '            New PointF(
    '                CSng(-half),
    '                CSng(-half + cornerRadius))))

    '        ' Bottom-left corner
    '        path.Add(
    '        New ArcSegment2D(
    '            New PointF(
    '                CSng(-half + cornerRadius),
    '                CSng(-half + cornerRadius)),
    '            cornerRadius,
    '            Math.PI,
    '            3.0 * Math.PI / 2.0,
    '            False))

    '        Return path

    '    End Function

    '    Public ReadOnly Property Diameter As Double
    '        Get
    '            Return Math.Min(
    '            CuttingProfile.BoundingBox.Width,
    '            CuttingProfile.BoundingBox.Height)
    '        End Get
    '    End Property

    '    Public ReadOnly Property CornerRadius As Double
    '        Get
    '            ' Temporary convenience value.
    '            '
    '            ' The actual corner radii are represented by the
    '            ' ArcSegment2D objects in CuttingProfile.
    '            For Each segment As IPathSegment In CuttingProfile.Segments

    '                Dim arc As ArcSegment2D =
    '                TryCast(segment, ArcSegment2D)

    '                If arc IsNot Nothing Then
    '                    Return arc.Radius
    '                End If

    '            Next

    '            Return 0.0

    '        End Get
    '    End Property

    '    Public Overrides ReadOnly Property EffectiveDiameter As Double
    '        Get
    '            Return Diameter
    '        End Get
    '    End Property

    '    Public Overrides ReadOnly Property EffectiveRadius As Double
    '        Get
    '            Return Diameter / 2.0
    '        End Get
    '    End Property

    '    Public Overrides Function IsCompatibleWithFeature(
    '    feature As IGeometricFeature) As Boolean

    '        If feature Is Nothing Then
    '            Return False
    '        End If

    '        If feature.MinCornerRadius < CornerRadius Then
    '            Return False
    '        End If

    '        If feature.MinSlotWidth < EffectiveDiameter Then
    '            Return False
    '        End If

    '        Return True

    '    End Function

    '    Public Overrides Function CanCutInternalCorner(
    '    radius As Double) As Boolean

    '        Return radius >= CornerRadius

    '    End Function

    '    Public Overrides Function CanSlot(
    '    width As Double) As Boolean

    '        Return width >= EffectiveDiameter

    '    End Function

    '    Public Overrides Function GetProfileOffset() As Double

    '        Return EffectiveRadius

    '    End Function

    '    Public Overrides Function DecomposePath(
    '    inputPath As IPath2D) As IEnumerable(Of IToolMotion)

    '        Return ToolpathGenerator.OffsetPath(
    '        inputPath,
    '        GetProfileOffset())

    '    End Function

    'End Class
#End Region

    Public Class ObroundToolShape
        Inherits ToolShape

        Public Sub New(
        width As Double,
        length As Double)

            MyBase.New(
            ToolShapeType.Obround,
            CreateObroundProfile(width, length))

        End Sub

        Private Shared Function CreateObroundProfile(
        width As Double,
        length As Double) As IPath2D

            If width <= 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(width))
            End If

            If length <= 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(length))
            End If

            If length < width Then
                Throw New ArgumentException(
                "Obround length cannot be less than its width.",
                NameOf(length))
            End If

            Dim radius As Double = width / 2.0
            Dim halfLength As Double = length / 2.0

            ' Distance from the center to each semicircle center.
            Dim halfStraight As Double =
            halfLength - radius

            Dim path As New Path2D()

            ' Top straight segment.
            path.Add(
            New LineSegment2D(
                New PointD(
                    -halfStraight,
                    radius),
                New PointD(
                    halfStraight,
                    radius)))

            ' Right semicircle.
            path.Add(
            New ArcSegment2D(
                New PointD(
                    halfStraight,
                    0.0F),
                radius,
                Math.PI / 2.0,
                -Math.PI / 2.0,
                True))

            ' Bottom straight segment.
            path.Add(
            New LineSegment2D(
                New PointD(
                    halfStraight,
                    -radius),
                New PointD(
                    -halfStraight,
                    -radius)))

            ' Left semicircle.
            path.Add(
    New ArcSegment2D(
        New PointD(
            -halfStraight,
            0.0F),
        radius,
        -Math.PI / 2.0,
        -3.0 * Math.PI / 2.0,
        True))
            Return path

        End Function

        Public ReadOnly Property Width As Double
            Get
                Return CuttingProfile.BoundingBoxD.Height
            End Get
        End Property

        Public ReadOnly Property Length As Double
            Get
                Return CuttingProfile.BoundingBoxD.Width
            End Get
        End Property
        Public Overrides ReadOnly Property EffectiveDiameter As Double
            Get
                Return Width
            End Get
        End Property

        Public Overrides ReadOnly Property EffectiveRadius As Double
            Get
                Return Width / 2.0
            End Get
        End Property

        Public Overrides Function IsCompatibleWithFeature(
        feature As IGeometricFeature) As Boolean

            If feature Is Nothing Then
                Return False
            End If

            If feature.MinSlotWidth < Width Then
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

    Public Class DiamondToolShape
        Inherits ToolShape

        Public Sub New(
    width As Double,
    height As Double,
    cornerRadius As Double)

            MyBase.New(
        ToolShapeType.Diamond,
        CreateDiamondProfile(
            width,
            height,
            cornerRadius))

        End Sub
        Private Shared Function CreateDiamondProfile(
    width As Double,
    length As Double,
    cornerRadius As Double) As IPath2D

            If Double.IsNaN(width) OrElse
       Double.IsInfinity(width) OrElse
       width <= 0.0 Then

                Throw New ArgumentOutOfRangeException(NameOf(width))
            End If

            If Double.IsNaN(length) OrElse
       Double.IsInfinity(length) OrElse
       length <= 0.0 Then

                Throw New ArgumentOutOfRangeException(NameOf(length))
            End If

            If Double.IsNaN(cornerRadius) OrElse
       Double.IsInfinity(cornerRadius) OrElse
       cornerRadius < 0.0 Then

                Throw New ArgumentOutOfRangeException(NameOf(cornerRadius))
            End If

            ' Length is along X.
            ' Width is along Y.
            Dim halfLength As Double = length / 2.0
            Dim halfWidth As Double = width / 2.0

            Dim path As New Path2D()

            ' ---------------------------------------------------------
            ' Sharp-corner diamond
            ' ---------------------------------------------------------
            If cornerRadius = 0.0 Then

                Dim top As New PointD(
            0.0F, halfWidth)

                Dim right As New PointD(
            halfLength, 0.0F)

                Dim bottom As New PointD(
            0.0F, -halfWidth)

                Dim left As New PointD(
            -halfLength, 0.0F)

                path.Add(New LineSegment2D(top, right))
                path.Add(New LineSegment2D(right, bottom))
                path.Add(New LineSegment2D(bottom, left))
                path.Add(New LineSegment2D(left, top))

                Return path

            End If

            ' ---------------------------------------------------------
            ' Rounded-corner diamond
            '
            ' Length and width represent the actual overall
            ' dimensions, measured outside radius to outside radius.
            ' ---------------------------------------------------------

            If cornerRadius >= Math.Min(halfLength, halfWidth) Then

                Throw New ArgumentOutOfRangeException(
            NameOf(cornerRadius),
            "Corner radius is too large for the diamond dimensions.")

            End If

            ' Distance from the tool origin to the arc centers.
            Dim centerX As Double = halfLength - cornerRadius
            Dim centerY As Double = halfWidth - cornerRadius

            ' Angle of the common tangent normal.
            Dim angle As Double =
        Math.Atan2(centerX, centerY)

            ' ---------------------------------------------------------
            ' Construct the four clockwise corner arcs.
            ' ---------------------------------------------------------

            Dim topArc As New ArcSegment2D(
        New PointD(0.0F, centerY),
        cornerRadius,
        Math.PI - angle,
        angle,
        True)

            Dim rightArc As New ArcSegment2D(
        New PointD(centerX, 0.0F),
        cornerRadius,
        angle,
        -angle,
        True)

            Dim bottomArc As New ArcSegment2D(
        New PointD(0.0F, -centerY),
        cornerRadius,
        -angle,
        -Math.PI + angle,
        True)

            Dim leftArc As New ArcSegment2D(
        New PointD(-centerX, 0.0F),
        cornerRadius,
        -Math.PI + angle,
        -Math.PI - angle,
        True)

            ' ---------------------------------------------------------
            ' Build the closed clockwise profile.
            ' Use the actual arc endpoints for the tangent lines.
            ' ---------------------------------------------------------

            path.Add(New LineSegment2D(
        leftArc.EndPointD,
        topArc.StartPointD))

            path.Add(topArc)

            path.Add(New LineSegment2D(
        topArc.EndPointD,
        rightArc.StartPointD))

            path.Add(rightArc)

            path.Add(New LineSegment2D(
        rightArc.EndPointD,
        bottomArc.StartPointD))

            path.Add(bottomArc)

            path.Add(New LineSegment2D(
        bottomArc.EndPointD,
        leftArc.StartPointD))

            path.Add(leftArc)

            Return path

        End Function
        Public ReadOnly Property Width As Double
            Get
                Return CuttingProfile.BoundingBoxD.Height
            End Get
        End Property

        Public ReadOnly Property Length As Double
            Get
                Return CuttingProfile.BoundingBoxD.Width
            End Get
        End Property

        Public Overrides ReadOnly Property EffectiveDiameter As Double
            Get
                Return Math.Min(Width, Length)
            End Get
        End Property

        Public Overrides ReadOnly Property EffectiveRadius As Double
            Get
                Return EffectiveDiameter / 2.0
            End Get
        End Property

        Public Overrides Function IsCompatibleWithFeature(
        feature As IGeometricFeature) As Boolean

            If feature Is Nothing Then
                Return False
            End If

            If feature.MinSlotWidth < EffectiveDiameter Then
                Return False
            End If

            Return True

        End Function

        Public Overrides Function CanCutInternalCorner(
        radius As Double) As Boolean

            ' The diamond has four straight-sided corners.
            Return True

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

    ' Stage 3: Exercise the production constructors directly.
    ' This is a test-only tolerance; it does not change AutoTool settings.
    Public Module ToolShapePrecisionTests

            Public Sub TestStage3ToolShapes()

                Debug.WriteLine("===== STAGE 3 TOOL SHAPE PRECISION TEST =====")

                Dim passed As Integer = 0
                Dim failed As Integer = 0

                Dim check As Action(Of String, Boolean) =
                Sub(description, success)
                    If success Then
                        passed += 1
                    Else
                        failed += 1
                    End If
                    Debug.WriteLine($"{If(success, "PASS", "FAIL")} | {description}")
                End Sub

                ' Deliberately use dimensions that cannot be represented
                ' accurately as Single values.
                Dim r As Double = 0.250123456
                Dim web As Double = 0.250234567
                Dim overall As Double = 1.500345678
                Dim corner As New CornerRadiusToolShape(r, web, overall)

                CheckProfile("Corner radius", corner, 16, 4, overall, overall, False, check)
                CheckNear("Corner radius - radius property", r, corner.Radius, check)
                CheckNear("Corner radius - overall width property", overall, corner.Width, check)
                CheckNear("Corner radius - physical web", web,
                      corner.CuttingProfile.Segments.First().Length, check)

                Dim diameter As Double = 0.750123456
                Dim singleWidth As Double = 0.437512345
                Dim singleD As New SingleDToolShape(diameter, singleWidth)

                CheckProfile("Single D", singleD, 2, 1, diameter, singleWidth, False, check)
                CheckNear("Single D - diameter property", diameter, singleD.Diameter, check)
                CheckNear("Single D - width property", singleWidth, singleD.Width, check)
                Dim flat As LineSegment2D = singleD.CuttingProfile.Segments.OfType(Of LineSegment2D)().Single()
                CheckNear("Single D - bottom flat Y", diameter / 2.0 - singleWidth, flat.StartPointD.Y, check)
                CheckNear("Single D - horizontal flat", flat.StartPointD.Y, flat.EndPointD.Y, check)

                Dim doubleDiameter As Double = 0.640123456
                Dim doubleWidth As Double = 0.375234567
                Dim doubleD As New DoubleDToolShape(doubleDiameter, doubleWidth)

                CheckProfile("Double D", doubleD, 4, 2, doubleDiameter, doubleWidth, False, check)
                CheckNear("Double D - diameter property", doubleDiameter, doubleD.Diameter, check)
                CheckNear("Double D - width property", doubleWidth, doubleD.Width, check)
                Dim flats = doubleD.CuttingProfile.Segments.OfType(Of LineSegment2D)().ToList()
                CheckNear("Double D - upper flat", doubleWidth / 2.0, flats(0).StartPointD.Y, check)
                CheckNear("Double D - lower flat", -doubleWidth / 2.0, flats(1).StartPointD.Y, check)

                Dim across As Double = 0.750234567
                Dim hexShape As New HexagonToolShape(across)

                CheckProfile("Hexagon", hexShape, 6, 0, 2.0 * across / Math.Sqrt(3.0), across, False, check)
                CheckNear("Hexagon - across flats property", across, hexShape.AcrossFlats, check)
                CheckNear("Hexagon - side length", across / Math.Sqrt(3.0), hexShape.SideLength, check)
                For Each side As IPathSegment In hexShape.CuttingProfile.Segments
                    CheckNear("Hexagon - equal side", across / Math.Sqrt(3.0), side.Length, check)
                Next

                Dim keyLength As Double = 1.343123456
                Dim major As Double = 0.250234567
                Dim minor As Double = 0.093345678
                Dim keyShape As New KeyholeToolShape(keyLength, major, minor)

                CheckProfile("Keyhole", keyShape, 4, 2, keyLength, major, True, check)
                CheckNear("Keyhole - length property", keyLength, keyShape.Length, check)
                CheckNear("Keyhole - major diameter", major, keyShape.MajorDiameter, check)
                CheckNear("Keyhole - minor diameter", minor, keyShape.MinorDiameter, check)
                Dim keyArcs = keyShape.CuttingProfile.Segments.OfType(Of ArcSegment2D)().ToList()
                check("Keyhole - major end is on left", keyArcs(1).CenterD.X < keyArcs(0).CenterD.X)
                CheckNear("Keyhole - small end semicircle", Math.PI * minor / 2.0, keyArcs(0).Length, check)

                Dim trapLength As Double = 2.000123456
                Dim trapWidth As Double = 1.000234567
                Dim trapAngle As Double = 60.0
                Dim sharp As New TrapezoidToolShape(trapLength, trapWidth, trapAngle, 0.0)

                CheckProfile("Sharp trapezoid", sharp, 4, 0, trapLength, trapWidth, False, check)
                CheckNear("Sharp trapezoid - length property", trapLength, sharp.Length, check)
                CheckNear("Sharp trapezoid - width property", trapWidth, sharp.Width, check)
                CheckNear("Sharp trapezoid - angle property", trapAngle, sharp.Angle, check)

                Dim fillet As Double = 0.050123456
                Dim rounded As New TrapezoidToolShape(trapLength, trapWidth, trapAngle, fillet)

                ' Existing trapezoid convention: length is the virtual sharp
                ' base dimension, not the finished rounded bounding-box width.
                Dim finishedLength As Double = trapLength -
                2.0 * fillet * (1.0 / Math.Tan(trapAngle * Math.PI / 360.0) - 1.0)

                CheckProfile("Rounded trapezoid", rounded, 8, 4, finishedLength, trapWidth, False, check)
                CheckNear("Rounded trapezoid - length property", finishedLength, rounded.Length, check)
                CheckNear("Rounded trapezoid - width property", trapWidth, rounded.Width, check)
                CheckNear("Rounded trapezoid - angle property", trapAngle, rounded.Angle, check)

                For Each arc As ArcSegment2D In rounded.CuttingProfile.Segments.OfType(Of ArcSegment2D)()
                    CheckNear("Rounded trapezoid - fillet radius", fillet, arc.Radius, check)
                    check("Rounded trapezoid - minor arc", arc.Length < Math.PI * fillet)
                Next

                Debug.WriteLine("------------------------------------")
                Debug.WriteLine($"Passed: {passed}")
                Debug.WriteLine($"Failed: {failed}")
                Debug.WriteLine("====================================")

            End Sub

            Private Sub CheckProfile(
            description As String,
            shape As ToolShape,
            segmentCount As Integer,
            arcCount As Integer,
            expectedX As Double,
            expectedY As Double,
            clockwise As Boolean,
            check As Action(Of String, Boolean))

                Dim profile As IPath2D = shape.CuttingProfile
                Dim segments As List(Of IPathSegment) = profile.Segments.ToList()

                check(description & " - closed", profile.IsClosed)
                check(description & " - segment count", segments.Count = segmentCount)
                Dim arcs = segments.OfType(Of ArcSegment2D)().ToList()
                check(description & " - arc count", arcs.Count = arcCount)
                CheckNear(description & " - X extent", expectedX, profile.BoundingBoxD.Width, check)
                CheckNear(description & " - Y extent", expectedY, profile.BoundingBoxD.Height, check)

                For i As Integer = 0 To segments.Count - 1
                    Dim a As IPathSegment = segments(i)
                    Dim b As IPathSegment = segments((i + 1) Mod segments.Count)
                    Dim dx As Double = a.EndPointD.X - b.StartPointD.X
                    Dim dy As Double = a.EndPointD.Y - b.StartPointD.Y

                    CheckNear($"{description} - junction {i}", 0.0, Math.Sqrt(dx * dx + dy * dy), check)
                    check($"{description} - segment {i} positive length",
                      a.Length > 0.0 AndAlso Not Double.IsInfinity(a.Length))
                Next

                For Each arc As ArcSegment2D In arcs
                    check(description & " - arc direction", arc.IsClockwise = clockwise)
                Next

            End Sub

            Private Sub CheckNear(
            description As String,
            expected As Double,
            actual As Double,
            check As Action(Of String, Boolean))

                Const testTolerance As Double = 0.0000000001
                check($"{description} | Expected={expected:F12} | Actual={actual:F12}",
                  Math.Abs(expected - actual) <= testTolerance)

            End Sub

        End Module




#Region "Geometry2D (Stub)"

    Public NotInheritable Class Geometry2D

        Private Sub New()
        End Sub

        Public Shared Function PointOnCircle(
            center As PointF,
            radius As Double,
            angleRad As Double
        ) As PointF

            Return PointOnCircleD(
                New PointD(center.X, center.Y),
                radius, angleRad).ToPointF()

        End Function

        Public Shared Function PointOnCircleD(
            center As PointD,
            radius As Double,
            angleRad As Double
        ) As PointD

            Return New PointD(
                center.X + radius * Math.Cos(angleRad),
                center.Y + radius * Math.Sin(angleRad))

        End Function

        Public Shared Function ComputeBoundingBox(
            segments As IEnumerable(Of IPathSegment)) As RectangleF

            Return ComputeBoundingBoxD(segments).ToRectangleF()

        End Function

        Public Shared Function ComputeBoundingBoxD(
    segments As IEnumerable(Of IPathSegment)) As RectangleD

            If segments Is Nothing Then
                Return RectangleD.Empty
            End If

            Dim segmentList As List(Of IPathSegment) =
        segments.ToList()

            If segmentList.Count = 0 Then
                Return RectangleD.Empty
            End If

            Dim minX As Double = Double.MaxValue
            Dim minY As Double = Double.MaxValue
            Dim maxX As Double = Double.MinValue
            Dim maxY As Double = Double.MinValue

            For Each segment As IPathSegment In segmentList

                If segment Is Nothing Then
                    Continue For
                End If

                minX = Math.Min(minX, segment.StartPointD.X)
                minY = Math.Min(minY, segment.StartPointD.Y)
                maxX = Math.Max(maxX, segment.StartPointD.X)
                maxY = Math.Max(maxY, segment.StartPointD.Y)

                minX = Math.Min(minX, segment.EndPointD.X)
                minY = Math.Min(minY, segment.EndPointD.Y)
                maxX = Math.Max(maxX, segment.EndPointD.X)
                maxY = Math.Max(maxY, segment.EndPointD.Y)

                ' Arcs can extend beyond their endpoints.
                Dim arc As ArcSegment2D =
            TryCast(segment, ArcSegment2D)

                If arc Is Nothing Then
                    Continue For
                End If

                ' Check the four cardinal points on the circle.
                Dim angles() As Double = {
            0.0,
            Math.PI / 2.0,
            Math.PI,
            3.0 * Math.PI / 2.0
        }

                For Each angle As Double In angles

                    If IsAngleOnArc(
                angle,
                arc.StartAngle,
                arc.EndAngle,
                arc.IsClockwise) Then

                        Dim p As PointD =
                    PointOnCircleD(
                        arc.CenterD,
                        arc.Radius,
                        angle)

                        minX = Math.Min(minX, p.X)
                        minY = Math.Min(minY, p.Y)
                        maxX = Math.Max(maxX, p.X)
                        maxY = Math.Max(maxY, p.Y)

                    End If

                Next

            Next

            If minX = Double.MaxValue Then
                Return RectangleD.Empty
            End If

            Return New RectangleD(
        minX,
        minY,
        maxX - minX,
        maxY - minY)

        End Function


        Public Shared Function ComputeTransformedBoundingBox(
    segments As IEnumerable(Of IPathSegment),
    centerX As Double,
    centerY As Double,
    angleDegrees As Double) As RectangleF

            If segments Is Nothing Then
                Return RectangleF.Empty
            End If

            Dim angleRadians As Double =
        angleDegrees * Math.PI / 180.0

            Dim cosA As Double = Math.Cos(angleRadians)
            Dim sinA As Double = Math.Sin(angleRadians)

            Dim transformedSegments As New List(Of IPathSegment)

            For Each segment As IPathSegment In segments

                If segment Is Nothing Then Continue For

                If TypeOf segment Is LineSegment2D Then

                    Dim x1 As Double =
                segment.StartPointD.X * cosA -
                segment.StartPointD.Y * sinA + centerX

                    Dim y1 As Double =
                segment.StartPointD.X * sinA +
                segment.StartPointD.Y * cosA + centerY

                    Dim x2 As Double =
                segment.EndPointD.X * cosA -
                segment.EndPointD.Y * sinA + centerX

                    Dim y2 As Double =
                segment.EndPointD.X * sinA +
                segment.EndPointD.Y * cosA + centerY

                    transformedSegments.Add(
                New LineSegment2D(
                    New PointD(x1, y1),
                    New PointD(x2, y2)))

                ElseIf TypeOf segment Is ArcSegment2D Then

                    Dim arc As ArcSegment2D =
                DirectCast(segment, ArcSegment2D)

                    Dim x As Double =
                arc.CenterD.X * cosA -
                arc.CenterD.Y * sinA + centerX

                    Dim y As Double =
                arc.CenterD.X * sinA +
                arc.CenterD.Y * cosA + centerY

                    transformedSegments.Add(
                New ArcSegment2D(
                    New PointD(x, y),
                    arc.Radius,
                    arc.StartAngle + angleRadians,
                    arc.EndAngle + angleRadians,
                    arc.IsClockwise))

                End If

            Next

            Return ComputeBoundingBox(transformedSegments)

        End Function
        Public Shared Function GetLinearNibbleHitPositions(
    startPoint As PointF,
    endPoint As PointF,
    cuttingLength As Double,
    overlap As Double) As List(Of PointF)

            Dim hits As New List(Of PointF)

            If Double.IsNaN(cuttingLength) OrElse
       Double.IsInfinity(cuttingLength) OrElse
       cuttingLength <= 0.0 Then

                Throw New ArgumentOutOfRangeException(
            NameOf(cuttingLength))

            End If

            If Double.IsNaN(overlap) OrElse
       Double.IsInfinity(overlap) OrElse
       overlap < 0.0 OrElse
       overlap >= cuttingLength Then

                Throw New ArgumentOutOfRangeException(
            NameOf(overlap))

            End If

            If Single.IsNaN(startPoint.X) OrElse
       Single.IsInfinity(startPoint.X) OrElse
       Single.IsNaN(startPoint.Y) OrElse
       Single.IsInfinity(startPoint.Y) Then

                Throw New ArgumentOutOfRangeException(
            NameOf(startPoint))

            End If

            If Single.IsNaN(endPoint.X) OrElse
       Single.IsInfinity(endPoint.X) OrElse
       Single.IsNaN(endPoint.Y) OrElse
       Single.IsInfinity(endPoint.Y) Then

                Throw New ArgumentOutOfRangeException(
            NameOf(endPoint))

            End If

            Dim dx As Double =
        CDbl(endPoint.X) - CDbl(startPoint.X)

            Dim dy As Double =
        CDbl(endPoint.Y) - CDbl(startPoint.Y)

            Dim length As Double =
        Math.Sqrt(dx * dx + dy * dy)

            If length = 0.0 Then

                hits.Add(startPoint)
                Return hits

            End If

            Dim maximumSpacing As Double =
        cuttingLength - overlap

            Dim requiredIntervals As Double =
        Math.Ceiling(length / maximumSpacing)

            If Double.IsNaN(requiredIntervals) OrElse
       Double.IsInfinity(requiredIntervals) OrElse
       requiredIntervals < 1.0 OrElse
       requiredIntervals >= Integer.MaxValue Then

                Throw New InvalidOperationException(
            "Invalid linear nibble interval count.")

            End If

            Dim intervalCount As Integer =
        CInt(requiredIntervals)

            ' Preserve the exact starting endpoint.
            hits.Add(startPoint)

            ' Generate evenly distributed intermediate hits.
            For i As Integer = 1 To intervalCount - 1

                Dim fraction As Double =
            CDbl(i) / CDbl(intervalCount)

                hits.Add(
            New PointF(
                CSng(startPoint.X + dx * fraction),
                CSng(startPoint.Y + dy * fraction)))

            Next

            ' Preserve the exact ending endpoint.
            hits.Add(endPoint)

            Return hits

        End Function

        Public Shared Function IsAngleOnArc(
    angle As Double,
    startAngle As Double,
    endAngle As Double,
    isClockwise As Boolean) As Boolean

            Const TwoPi As Double = Math.PI * 2.0

            Const AngularTolerance As Double = 0.000000000001

            If Double.IsNaN(angle) OrElse
       Double.IsInfinity(angle) Then

                Return False

            End If

            Dim sweep As Double =
        GetDirectedArcSweep(
            startAngle,
            endAngle,
            isClockwise)

            If Double.IsNaN(sweep) Then
                Return False
            End If

            ' A full circle includes every finite angle.
            If sweep >= TwoPi Then
                Return True
            End If

            ' Normalize the angles.
            angle = angle Mod TwoPi
            If angle < 0.0 Then angle += TwoPi

            startAngle = startAngle Mod TwoPi
            If startAngle < 0.0 Then startAngle += TwoPi

            Dim fromStart As Double

            If isClockwise Then
                fromStart = startAngle - angle
            Else
                fromStart = angle - startAngle
            End If

            If fromStart < 0.0 Then
                fromStart += TwoPi
            End If

            ' Correct numerical rounding at the start angle.
            If fromStart >= TwoPi - AngularTolerance Then
                fromStart = 0.0
            End If

            ' Include the end angle within numerical precision.
            Return fromStart <= sweep + AngularTolerance

        End Function
        Public Shared Function IsPointInsidePath(
            path As IPath2D,
            testPoint As PointF) As Boolean

            Return IsPointInsidePath(path, New PointD(testPoint.X, testPoint.Y))

        End Function

        Public Shared Function IsPointInsidePath(
            path As IPath2D,
            testPoint As PointD) As Boolean

            If path Is Nothing OrElse
               Not path.IsClosed Then
                Return False
            End If

            Dim intersections As Integer = 0

            For Each segment As IPathSegment In path.Segments

                If segment Is Nothing Then
                    Continue For
                End If

                Select Case segment.SegmentType

                    Case PathSegmentType.Line

                        Dim line As LineSegment2D =
                            TryCast(segment, LineSegment2D)

                        If line Is Nothing Then Continue For

                        If RayIntersectsLine(
                            testPoint,
                            line.StartPointD,
                            line.EndPointD) Then

                            intersections += 1

                        End If

                    Case PathSegmentType.Arc

                        Dim arc As ArcSegment2D =
                            TryCast(segment, ArcSegment2D)

                        If arc Is Nothing Then Continue For

                        intersections +=
                            CountRayArcIntersections(
                                testPoint,
                                arc)

                End Select

            Next

            Return (intersections Mod 2) = 1

        End Function

        Private Shared Function RayIntersectsLine(
    testPoint As PointD,
    p1 As PointD,
    p2 As PointD) As Boolean

            ' Horizontal ray extending to +X.
            If p1.Y = p2.Y Then
                Return False
            End If

            ' The test point must lie between the segment's Y values.
            If testPoint.Y < Math.Min(p1.Y, p2.Y) OrElse
               testPoint.Y >= Math.Max(p1.Y, p2.Y) Then
                Return False
            End If

            Dim xIntersection As Double =
                p1.X +
                (testPoint.Y - p1.Y) *
                (p2.X - p1.X) /
                (p2.Y - p1.Y)

            Return xIntersection > testPoint.X

        End Function
        Private Shared Function CountRayArcIntersections(
    testPoint As PointD,
    arc As ArcSegment2D) As Integer

            If arc Is Nothing OrElse arc.Radius <= 0.0 Then
                Return 0
            End If

            Const TwoPi As Double = Math.PI * 2.0

            Dim direction As Double =
        If(arc.IsClockwise, -1.0, 1.0)

            Dim sweep As Double =
    GetDirectedArcSweep(
        arc.StartAngle,
        arc.EndAngle,
        arc.IsClockwise)

            If Double.IsNaN(sweep) OrElse
   sweep <= 0.0 Then

                Return 0

            End If
            Dim breaks As New List(Of Double) From {
        0.0,
        sweep
    }

            ' Divide the arc at its Y extrema.
            Dim extrema() As Double = {
        Math.PI / 2.0,
        3.0 * Math.PI / 2.0
    }

            For Each angle As Double In extrema

                Dim offset As Double =
            direction * (angle - arc.StartAngle)

                offset = offset Mod TwoPi

                If offset < 0.0 Then
                    offset += TwoPi
                End If

                If offset > 0.0 AndAlso offset < sweep Then
                    breaks.Add(offset)
                End If

            Next

            breaks.Sort()

            Dim count As Integer = 0

            For i As Integer = 0 To breaks.Count - 2

                Dim a1 As Double =
            arc.StartAngle + direction * breaks(i)

                Dim a2 As Double =
            arc.StartAngle + direction * breaks(i + 1)

                Dim p1 As PointD =
            PointOnCircleD(arc.CenterD, arc.Radius, a1)

                Dim p2 As PointD =
            PointOnCircleD(arc.CenterD, arc.Radius, a2)

                If i = 0 Then
                    p1 = arc.StartPointD
                End If

                If i = breaks.Count - 2 Then
                    p2 = arc.EndPointD
                End If

                ' Apply the same endpoint convention
                ' used by RayIntersectsLine().
                If testPoint.Y < Math.Min(p1.Y, p2.Y) OrElse
           testPoint.Y >= Math.Max(p1.Y, p2.Y) Then

                    Continue For

                End If

                Dim dy As Double =
            CDbl(testPoint.Y) - CDbl(arc.CenterD.Y)

                Dim value As Double =
            arc.Radius * arc.Radius - dy * dy

                Dim dx As Double =
            Math.Sqrt(Math.Max(0.0, value))

                ' Each monotonic section occupies either
                ' the left or right half of the circle.
                Dim middleAngle As Double =
            (a1 + a2) / 2.0

                Dim xIntersection As Double =
            CDbl(arc.CenterD.X) +
            If(Math.Cos(middleAngle) >= 0.0, dx, -dx)

                ' Use the stored endpoint when the ray
                ' passes through that endpoint.
                If testPoint.Y = p1.Y Then

                    xIntersection = p1.X

                ElseIf testPoint.Y = p2.Y Then

                    xIntersection = p2.X

                End If

                If xIntersection > testPoint.X Then
                    count += 1
                End If

            Next

            Return count

        End Function

        Public Shared Function IsPathInsidePath(
            innerPath As IPath2D,
            outerPath As IPath2D) As Boolean

            If innerPath Is Nothing OrElse
               outerPath Is Nothing Then
                Return False
            End If

            If Not innerPath.IsClosed OrElse
               Not outerPath.IsClosed Then
                Return False
            End If

            Dim firstSegment As IPathSegment =
                innerPath.Segments.FirstOrDefault()

            If firstSegment Is Nothing Then
                Return False
            End If

            Dim testPoint As PointD =
                firstSegment.StartPointD

            Return IsPointInsidePath(
                outerPath,
                testPoint)

        End Function


        Public Shared Function ClassifyProfileContainment(
    innerPath As IPath2D,
    outerPath As IPath2D) As ProfileContainmentResult

            Const tolerance As Double = 0.000001

            If innerPath Is Nothing OrElse
       outerPath Is Nothing Then

                Return ProfileContainmentResult.Invalid

            End If

            If Not innerPath.IsClosed OrElse
       Not outerPath.IsClosed Then

                Return ProfileContainmentResult.Invalid

            End If

            Dim innerSegments = innerPath.Segments.ToList()
            Dim outerSegments = outerPath.Segments.ToList()

            If innerSegments.Count = 0 OrElse
       outerSegments.Count = 0 Then

                Return ProfileContainmentResult.Invalid

            End If

            ' Validate supported segment types.
            For Each segment As IPathSegment In
        innerSegments.Concat(outerSegments)

                If TypeOf segment Is LineSegment2D Then

                    Continue For

                ElseIf TypeOf segment Is ArcSegment2D Then

                    Dim arc As ArcSegment2D =
                DirectCast(segment, ArcSegment2D)

                    If arc.Radius <= 0.0 Then
                        Return ProfileContainmentResult.Invalid
                    End If

                Else

                    Return ProfileContainmentResult.Invalid

                End If

            Next

            ' Check every inner boundary segment against
            ' every outer boundary segment.
            For Each innerSegment As IPathSegment In innerSegments

                For Each outerSegment As IPathSegment In outerSegments

                    If SegmentsIntersect(
                innerSegment,
                outerSegment,
                tolerance) Then

                        Return ProfileContainmentResult.Intersecting

                    End If

                Next

            Next

            ' With no boundary intersections, determine
            ' which side of the outer boundary we occupy.
            Dim testPoint As PointD =
        innerSegments(0).StartPointD

            If IsPointInsidePath(outerPath, testPoint) Then

                Return ProfileContainmentResult.Inside

            End If

            Return ProfileContainmentResult.Outside

        End Function

        Public Shared Function TryGetSupportingLineIntersection(
    aStartX As Double,
    aStartY As Double,
    aEndX As Double,
    aEndY As Double,
    bStartX As Double,
    bStartY As Double,
    bEndX As Double,
    bEndY As Double,
    ByRef intersectionX As Double,
    ByRef intersectionY As Double) As Boolean

            intersectionX = 0.0
            intersectionY = 0.0

            Const minimumLength As Double = 0.000000000001
            Const parallelTolerance As Double = 0.000000000001

            Dim ax As Double = aEndX - aStartX
            Dim ay As Double = aEndY - aStartY

            Dim bx As Double = bEndX - bStartX
            Dim by As Double = bEndY - bStartY

            Dim lengthA As Double =
        Math.Sqrt(ax * ax + ay * ay)

            Dim lengthB As Double =
        Math.Sqrt(bx * bx + by * by)

            ' Reject invalid or degenerate lines.
            If Double.IsNaN(lengthA) OrElse
       Double.IsNaN(lengthB) OrElse
       Double.IsInfinity(lengthA) OrElse
       Double.IsInfinity(lengthB) OrElse
       lengthA <= minimumLength OrElse
       lengthB <= minimumLength Then

                Return False

            End If

            ' Normalize the supporting line directions.
            ax /= lengthA
            ay /= lengthA

            bx /= lengthB
            by /= lengthB

            Dim denominator As Double =
        ax * by - ay * bx

            ' Reject invalid, parallel or nearly
            ' parallel supporting lines.
            If Double.IsNaN(denominator) OrElse
       Double.IsInfinity(denominator) OrElse
       Math.Abs(denominator) <= parallelTolerance Then

                Return False

            End If

            Dim dx As Double = bStartX - aStartX
            Dim dy As Double = bStartY - aStartY

            Dim distanceA As Double =
        (dx * by - dy * bx) / denominator

            If Double.IsNaN(distanceA) OrElse
       Double.IsInfinity(distanceA) Then

                Return False

            End If

            Dim candidateX As Double =
        aStartX + distanceA * ax

            Dim candidateY As Double =
        aStartY + distanceA * ay

            ' Reject invalid intersection coordinates.
            If Double.IsNaN(candidateX) OrElse
       Double.IsNaN(candidateY) OrElse
       Double.IsInfinity(candidateX) OrElse
       Double.IsInfinity(candidateY) Then

                Return False

            End If

            intersectionX = candidateX
            intersectionY = candidateY

            Return True

        End Function

        Public Shared Function TryGetLineTrimLength(
    movingPoint As PointF,
    fixedPoint As PointF,
    targetX As Double,
    targetY As Double,
    ByRef remainingLength As Double) As Boolean

            remainingLength = 0.0

            Const tolerance As Double = 0.000001

            Dim dx As Double =
        CDbl(movingPoint.X) - fixedPoint.X

            Dim dy As Double =
        CDbl(movingPoint.Y) - fixedPoint.Y

            Dim originalLength As Double =
        Math.Sqrt(dx * dx + dy * dy)

            If Double.IsNaN(originalLength) OrElse
       Double.IsInfinity(originalLength) OrElse
       originalLength <= tolerance Then Return False

            If Double.IsNaN(targetX) OrElse
       Double.IsInfinity(targetX) OrElse
       Double.IsNaN(targetY) OrElse
       Double.IsInfinity(targetY) Then Return False

            Dim ux As Double = dx / originalLength
            Dim uy As Double = dy / originalLength

            Dim tx As Double = targetX - fixedPoint.X
            Dim ty As Double = targetY - fixedPoint.Y

            Dim projectedLength As Double =
        tx * ux + ty * uy

            Dim perpendicularDistance As Double =
        Math.Abs(tx * uy - ty * ux)

            If perpendicularDistance > tolerance Then
                Return False
            End If

            ' Reject collapse or reversal.
            If projectedLength <= tolerance Then
                Return False
            End If

            ' Reject extension.
            If projectedLength > originalLength + tolerance Then
                Return False
            End If

            remainingLength = projectedLength

            Return True

        End Function

        Public Shared Function TryGetCombinedLineTrimLength(
    originalStart As PointF,
    originalEnd As PointF,
    proposedStartX As Double,
    proposedStartY As Double,
    proposedEndX As Double,
    proposedEndY As Double,
    ByRef remainingLength As Double) As Boolean

            remainingLength = 0.0

            Const tolerance As Double = 0.000001

            Dim startTrimLength As Double
            Dim endTrimLength As Double

            ' Validate the proposed Start correction.
            If Not TryGetLineTrimLength(
        originalStart,
        originalEnd,
        proposedStartX,
        proposedStartY,
        startTrimLength) Then

                Return False

            End If

            ' Validate the proposed End correction.
            If Not TryGetLineTrimLength(
        originalEnd,
        originalStart,
        proposedEndX,
        proposedEndY,
        endTrimLength) Then

                Return False

            End If

            Dim originalDX As Double =
        CDbl(originalEnd.X) - originalStart.X

            Dim originalDY As Double =
        CDbl(originalEnd.Y) - originalStart.Y

            Dim originalLength As Double =
        Math.Sqrt(originalDX * originalDX +
                  originalDY * originalDY)

            Dim proposedDX As Double =
        proposedEndX - proposedStartX

            Dim proposedDY As Double =
        proposedEndY - proposedStartY

            Dim proposedLength As Double =
        Math.Sqrt(proposedDX * proposedDX +
                  proposedDY * proposedDY)

            If Double.IsNaN(proposedLength) OrElse
       Double.IsInfinity(proposedLength) Then

                Return False

            End If

            If proposedLength <= tolerance Then Return False

            If proposedLength > originalLength + tolerance Then
                Return False
            End If

            Dim projectedLength As Double =
        (originalDX * proposedDX +
         originalDY * proposedDY) / originalLength

            ' Reject combined collapse or reversal.
            If projectedLength <= tolerance Then Return False

            remainingLength = proposedLength

            Return True

        End Function

        Public Shared Sub TestCombinedLineTrimLength()

            Dim tests = {
        (Name:="Unchanged Line",
         SX:=0.0, SY:=0.0, EX:=1.0, EY:=0.0,
         Expected:=True, Length:=1.0),
        (Name:="Start Trim Only",
         SX:=0.25, SY:=0.0, EX:=1.0, EY:=0.0,
         Expected:=True, Length:=0.75),
        (Name:="End Trim Only",
         SX:=0.0, SY:=0.0, EX:=0.75, EY:=0.0,
         Expected:=True, Length:=0.75),
        (Name:="Valid Both-End Trim",
         SX:=0.25, SY:=0.0, EX:=0.75, EY:=0.0,
         Expected:=True, Length:=0.5),
        (Name:="Combined Collapse",
         SX:=0.5, SY:=0.0, EX:=0.5, EY:=0.0,
         Expected:=False, Length:=0.0),
        (Name:="Combined Reversal",
         SX:=0.75, SY:=0.0, EX:=0.25, EY:=0.0,
         Expected:=False, Length:=0.0),
        (Name:="Combined Near Collapse",
         SX:=0.5, SY:=0.0, EX:=0.5000001, EY:=0.0,
         Expected:=False, Length:=0.0),
        (Name:="Start Extension",
         SX:=-0.1, SY:=0.0, EX:=0.75, EY:=0.0,
         Expected:=False, Length:=0.0),
        (Name:="End Extension",
         SX:=0.25, SY:=0.0, EX:=1.1, EY:=0.0,
         Expected:=False, Length:=0.0),
        (Name:="Start Off Supporting Line",
         SX:=0.25, SY:=0.01, EX:=0.75, EY:=0.0,
         Expected:=False, Length:=0.0),
        (Name:="End Off Supporting Line",
         SX:=0.25, SY:=0.0, EX:=0.75, EY:=0.01,
         Expected:=False, Length:=0.0),
        (Name:="Invalid NaN",
         SX:=Double.NaN, SY:=0.0, EX:=0.75, EY:=0.0,
         Expected:=False, Length:=0.0),
        (Name:="Invalid Infinity",
         SX:=0.25, SY:=0.0,
         EX:=Double.PositiveInfinity, EY:=0.0,
         Expected:=False, Length:=0.0)
    }

            Dim passed As Integer = 0

            Debug.WriteLine("===== COMBINED LINE TRIM TESTS =====")

            For Each test In tests

                Dim remainingLength As Double

                Dim valid As Boolean =
            TryGetCombinedLineTrimLength(
                New PointF(0.0F, 0.0F),
                New PointF(1.0F, 0.0F),
                test.SX,
                test.SY,
                test.EX,
                test.EY,
                remainingLength)

                Dim success As Boolean =
            valid = test.Expected AndAlso
            Math.Abs(remainingLength - test.Length) <= 0.000001

                If success Then passed += 1

                Debug.WriteLine(
            $"{test.Name}: {If(success, "PASS", "FAIL")}" &
            $" | Valid={valid}" &
            $" | Length={remainingLength:F6}")

            Next

            Debug.WriteLine($"Passed: {passed}/{tests.Length}")
            Debug.WriteLine($"Failed: {tests.Length - passed}")

        End Sub

        Public Shared Sub TestCombinedLineTrimDirections()

            Dim tests = {
        (Name:="Reversed Horizontal",
         OriginalStart:=New PointF(1.0F, 0.0F),
         OriginalEnd:=New PointF(0.0F, 0.0F),
         SX:=0.75, SY:=0.0, EX:=0.25, EY:=0.0,
         Expected:=True, Length:=0.5),
        (Name:="Vertical",
         OriginalStart:=New PointF(0.0F, 0.0F),
         OriginalEnd:=New PointF(0.0F, 4.0F),
         SX:=0.0, SY:=0.5, EX:=0.0, EY:=3.5,
         Expected:=True, Length:=3.0),
        (Name:="Reversed Vertical",
         OriginalStart:=New PointF(0.0F, 4.0F),
         OriginalEnd:=New PointF(0.0F, 0.0F),
         SX:=0.0, SY:=3.5, EX:=0.0, EY:=0.5,
         Expected:=True, Length:=3.0),
        (Name:="Diagonal",
         OriginalStart:=New PointF(0.0F, 0.0F),
         OriginalEnd:=New PointF(3.0F, 4.0F),
         SX:=0.75, SY:=1.0, EX:=2.25, EY:=3.0,
         Expected:=True, Length:=2.5),
        (Name:="Reversed Diagonal",
         OriginalStart:=New PointF(3.0F, 4.0F),
         OriginalEnd:=New PointF(0.0F, 0.0F),
         SX:=2.25, SY:=3.0, EX:=0.75, EY:=1.0,
         Expected:=True, Length:=2.5),
        (Name:="Diagonal Combined Collapse",
         OriginalStart:=New PointF(0.0F, 0.0F),
         OriginalEnd:=New PointF(3.0F, 4.0F),
         SX:=1.5, SY:=2.0, EX:=1.5, EY:=2.0,
         Expected:=False, Length:=0.0),
        (Name:="Diagonal Combined Reversal",
         OriginalStart:=New PointF(0.0F, 0.0F),
         OriginalEnd:=New PointF(3.0F, 4.0F),
         SX:=2.25, SY:=3.0, EX:=0.75, EY:=1.0,
         Expected:=False, Length:=0.0),
        (Name:="Degenerate Original Line",
         OriginalStart:=New PointF(1.0F, 1.0F),
         OriginalEnd:=New PointF(1.0F, 1.0F),
         SX:=1.0, SY:=1.0, EX:=1.0, EY:=1.0,
         Expected:=False, Length:=0.0)
    }

            Dim passed As Integer = 0

            Debug.WriteLine(
        "===== DIRECTIONAL COMBINED TRIM TESTS =====")

            For Each test In tests

                Dim remainingLength As Double

                Dim valid As Boolean =
            TryGetCombinedLineTrimLength(
                test.OriginalStart,
                test.OriginalEnd,
                test.SX,
                test.SY,
                test.EX,
                test.EY,
                remainingLength)

                Dim success As Boolean =
            valid = test.Expected AndAlso
            Math.Abs(remainingLength - test.Length) <= 0.000001

                If success Then passed += 1

                Debug.WriteLine(
            $"{test.Name}: {If(success, "PASS", "FAIL")}" &
            $" | Valid={valid}" &
            $" | Length={remainingLength:F6}")

            Next

            Debug.WriteLine($"Passed: {passed}/{tests.Length}")
            Debug.WriteLine($"Failed: {tests.Length - passed}")

        End Sub
        Public Shared Sub TestLineTrimLength()

            Dim fixedPoint As New PointF(0.0F, 0.0F)
            Dim movingPoint As New PointF(1.0F, 0.0F)

            Dim tests = {
        New With {.Name = "Valid Trim",
                  .X = 0.75R, .Y = 0.0R,
                  .Expected = True, .Length = 0.75R},
        New With {.Name = "Unchanged Endpoint",
                  .X = 1.0R, .Y = 0.0R,
                  .Expected = True, .Length = 1.0R},
        New With {.Name = "Collapse",
                  .X = 0.0R, .Y = 0.0R,
                  .Expected = False, .Length = 0.0R},
        New With {.Name = "Reversal",
                  .X = -0.25R, .Y = 0.0R,
                  .Expected = False, .Length = 0.0R},
        New With {.Name = "Extension",
                  .X = 1.25R, .Y = 0.0R,
                  .Expected = False, .Length = 0.0R},
        New With {.Name = "Off Supporting Line",
                  .X = 0.75R, .Y = 0.01R,
                  .Expected = False, .Length = 0.0R},
        New With {.Name = "Invalid NaN",
                  .X = Double.NaN, .Y = 0.0R,
                  .Expected = False, .Length = 0.0R},
        New With {.Name = "Invalid Infinity",
                  .X = Double.PositiveInfinity, .Y = 0.0R,
                  .Expected = False, .Length = 0.0R}
    }

            Dim passed As Integer = 0

            Debug.WriteLine("===== LINE TRIM TESTS =====")

            For Each test In tests

                Dim remainingLength As Double

                Dim result As Boolean =
            TryGetLineTrimLength(
                movingPoint,
                fixedPoint,
                test.X,
                test.Y,
                remainingLength)

                Dim success As Boolean =
            result = test.Expected AndAlso
            Math.Abs(remainingLength - test.Length) <= 0.000001

                If success Then passed += 1

                Debug.WriteLine(
            $"{test.Name}: {If(success, "PASS", "FAIL")}" &
            $" | Valid={result}" &
            $" | Length={remainingLength:F6}")

            Next



            Dim additionalTests = {
    New With {
        .Name = "Reversed Line",
        .Fixed = New PointF(1.0F, 0.0F),
        .Moving = New PointF(0.0F, 0.0F),
        .X = 0.25R, .Y = 0.0R,
        .Expected = True, .Length = 0.75R},
    New With {
        .Name = "Vertical Line",
        .Fixed = New PointF(2.0F, 1.0F),
        .Moving = New PointF(2.0F, 5.0F),
        .X = 2.0R, .Y = 4.0R,
        .Expected = True, .Length = 3.0R},
    New With {
        .Name = "Diagonal Line",
        .Fixed = New PointF(1.0F, 1.0F),
        .Moving = New PointF(4.0F, 5.0F),
        .X = 2.5R, .Y = 3.0R,
        .Expected = True, .Length = 2.5R},
    New With {
        .Name = "Degenerate Line",
        .Fixed = New PointF(1.0F, 1.0F),
        .Moving = New PointF(1.0F, 1.0F),
        .X = 1.0R, .Y = 1.0R,
        .Expected = False, .Length = 0.0R},
    New With {
        .Name = "Near Collapse",
        .Fixed = New PointF(0.0F, 0.0F),
        .Moving = New PointF(1.0F, 0.0F),
        .X = 0.0000005R, .Y = 0.0R,
        .Expected = False, .Length = 0.0R},
    New With {
        .Name = "Extension Beyond Tolerance",
        .Fixed = New PointF(0.0F, 0.0F),
        .Moving = New PointF(1.0F, 0.0F),
        .X = 1.000002R, .Y = 0.0R,
        .Expected = False, .Length = 0.0R}
}

            For Each test In additionalTests

                Dim remainingLength As Double

                Dim result As Boolean =
        TryGetLineTrimLength(
            test.Moving,
            test.Fixed,
            test.X,
            test.Y,
            remainingLength)

                Dim success As Boolean =
        result = test.Expected AndAlso
        Math.Abs(remainingLength - test.Length) <= 0.000001

                If success Then passed += 1

                Debug.WriteLine(
        $"{test.Name}: {If(success, "PASS", "FAIL")}" &
        $" | Valid={result}" &
        $" | Length={remainingLength:F6}")

            Next

            Dim totalTests As Integer =
    tests.Length + additionalTests.Length

            Debug.WriteLine($"Passed: {passed}/{totalTests}")
            Debug.WriteLine($"Failed: {totalTests - passed}")

        End Sub

        Public Shared Sub TestSupportingLineIntersection()

            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Const tolerance As Double = 0.000000001

            Dim check As Action(Of String,
                           Double, Double, Double, Double,
                           Double, Double, Double, Double,
                           Boolean, Double, Double) =
        Sub(description,
            ax1, ay1, ax2, ay2,
            bx1, by1, bx2, by2,
            expected, expectedX, expectedY)

            Dim x As Double
            Dim y As Double

            Dim actual As Boolean =
                TryGetSupportingLineIntersection(
                    ax1, ay1, ax2, ay2,
                    bx1, by1, bx2, by2,
                    x, y)

            Dim success As Boolean = actual = expected

            If success AndAlso expected Then

                success =
                    Math.Abs(x - expectedX) <= tolerance AndAlso
                    Math.Abs(y - expectedY) <= tolerance

            End If

            If success Then
                passed += 1
            Else
                failed += 1
            End If

            Debug.WriteLine(
                $"{If(success, "PASS", "FAIL")} | " &
                $"{description} | " &
                $"Intersection={actual} | " &
                $"X={x:F6} | Y={y:F6}")

        End Sub

            Debug.WriteLine("")
            Debug.WriteLine("===== SUPPORTING LINE INTERSECTION TEST =====")

            check("Perpendicular lines",
          0, 0, 10, 0,
          5, -5, 5, 5,
          True, 5, 0)

            check("Diagonal lines",
          0, 0, 10, 10,
          0, 10, 10, 0,
          True, 5, 5)

            check("Intersection beyond endpoints",
          0, 0, 4, 0,
          5, 1, 5, 4,
          True, 5, 0)

            check("Reversed line directions",
          4, 0, 0, 0,
          5, 4, 5, 1,
          True, 5, 0)

            check("Shared endpoint",
          0, 0, 5, 0,
          5, 0, 5, 5,
          True, 5, 0)

            check("Parallel lines",
          0, 0, 10, 0,
          0, 1, 10, 1,
          False, 0, 0)

            check("Collinear lines",
          0, 0, 10, 0,
          5, 0, 15, 0,
          False, 0, 0)

            check("Nearly parallel lines",
          0, 0, 10, 0,
          0, 1, 10, 1.000000000001,
          False, 0, 0)

            check("Degenerate line A",
          0, 0, 0, 0,
          5, 0, 5, 5,
          False, 0, 0)

            check("Degenerate line B",
          0, 0, 10, 0,
          5, 5, 5, 5,
          False, 0, 0)

            check("Invalid coordinate - NaN",
          Double.NaN, 0, 10, 0,
          5, 0, 5, 5,
          False, 0, 0)

            check("Invalid coordinate - Infinity",
          0, 0, Double.PositiveInfinity, 0,
          5, 0, 5, 5,
          False, 0, 0)

            check("Round punch concave corner 159 to 161",
          7.855, 6.683, 7.855, 5.574,
          7.73, 5.699, 8.125, 5.699,
          True, 7.855, 5.699)

            Debug.WriteLine("------------------------------------")
            Debug.WriteLine($"Passed: {passed}")
            Debug.WriteLine($"Failed: {failed}")
            Debug.WriteLine("====================================")

        End Sub

        Private Shared Function LineSegmentsIntersect(
            a As LineSegment2D,
            b As LineSegment2D) As Boolean

            If a Is Nothing OrElse b Is Nothing Then
                Return False
            End If

            Const tolerance As Double = 0.0000001

            Dim ax As Double = a.EndPointD.X - a.StartPointD.X
            Dim ay As Double = a.EndPointD.Y - a.StartPointD.Y

            Dim bx As Double = b.EndPointD.X - b.StartPointD.X
            Dim by As Double = b.EndPointD.Y - b.StartPointD.Y

            Dim cx As Double = b.StartPointD.X - a.StartPointD.X
            Dim cy As Double = b.StartPointD.Y - a.StartPointD.Y

            Dim denominator As Double = ax * by - ay * bx

            If Math.Abs(denominator) <= tolerance Then

                ' Parallel lines may also be collinear.
                Dim cross As Double = cx * ay - cy * ax

                If Math.Abs(cross) > tolerance Then
                    Return False
                End If

                ' Collinear lines: check whether their
                ' projected intervals overlap or touch.
                Dim aMin As Double
                Dim aMax As Double
                Dim bMin As Double
                Dim bMax As Double

                If Math.Abs(ax) >= Math.Abs(ay) Then

                    aMin = Math.Min(a.StartPointD.X, a.EndPointD.X)
                    aMax = Math.Max(a.StartPointD.X, a.EndPointD.X)

                    bMin = Math.Min(b.StartPointD.X, b.EndPointD.X)
                    bMax = Math.Max(b.StartPointD.X, b.EndPointD.X)

                Else

                    aMin = Math.Min(a.StartPointD.Y, a.EndPointD.Y)
                    aMax = Math.Max(a.StartPointD.Y, a.EndPointD.Y)

                    bMin = Math.Min(b.StartPointD.Y, b.EndPointD.Y)
                    bMax = Math.Max(b.StartPointD.Y, b.EndPointD.Y)

                End If

                Return aMax >= bMin - tolerance AndAlso
           bMax >= aMin - tolerance

            End If

            Dim t As Double = (cx * by - cy * bx) / denominator
            Dim u As Double = (cx * ay - cy * ax) / denominator

            Return t >= -tolerance AndAlso
                   t <= 1.0 + tolerance AndAlso
                   u >= -tolerance AndAlso
                   u <= 1.0 + tolerance

        End Function

        Public Shared Sub TestPointContainment()

            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Dim check As Action(Of String, IPath2D, PointF, Boolean) =
                Sub(testName, path, testPoint, expected)

                    Dim actual As Boolean =
                        IsPointInsidePath(path, testPoint)

                    Dim success As Boolean =
                        path.IsClosed AndAlso actual = expected

                    If success Then
                        passed += 1
                    Else
                        failed += 1
                    End If

                    Debug.WriteLine(
                        If(success, "PASS", "FAIL") &
                        " | " & testName &
                        " | Closed=" & path.IsClosed.ToString() &
                        " | Expected=" & expected.ToString() &
                        " | Actual=" & actual.ToString())

                End Sub

            '-----------------------------------------
            ' Rectangle
            '-----------------------------------------
            Dim rectangle As New Path2D

            rectangle.Add(New LineSegment2D(
                New PointF(0, 0), New PointF(10, 0)))

            rectangle.Add(New LineSegment2D(
                New PointF(10, 0), New PointF(10, 6)))

            rectangle.Add(New LineSegment2D(
                New PointF(10, 6), New PointF(0, 6)))

            rectangle.Add(New LineSegment2D(
                New PointF(0, 6), New PointF(0, 0)))

            check("Rectangle - Inside",
                  rectangle, New PointF(5, 3), True)

            check("Rectangle - Outside",
                  rectangle, New PointF(12, 3), False)

            '-----------------------------------------
            ' Full circle - CCW
            '-----------------------------------------
            Dim circleCCW As New Path2D

            circleCCW.Add(New ArcSegment2D(
                New PointF(5, 5),
                3.0,
                0.0,
                Math.PI * 2.0,
                False))

            check("Circle CCW - Inside",
                  circleCCW, New PointF(5, 5), True)

            check("Circle CCW - Outside",
                  circleCCW, New PointF(9, 5), False)

            check("Circle CCW - Two crossings",
                  circleCCW, New PointF(0, 5), False)

            check("Circle CCW - Upper tangent",
                  circleCCW, New PointF(0, 8), False)

            check("Circle CCW - Lower tangent",
                  circleCCW, New PointF(0, 2), False)

            '-----------------------------------------
            ' Full circle - CW
            '-----------------------------------------
            Dim circleCW As New Path2D

            circleCW.Add(New ArcSegment2D(
                New PointF(5, 5),
                3.0,
                Math.PI * 2.0,
                0.0,
                True))

            check("Circle CW - Inside",
                  circleCW, New PointF(5, 5), True)

            check("Circle CW - Outside",
                  circleCW, New PointF(0, 5), False)

            '-----------------------------------------
            ' Mixed Line-Arc profile
            '-----------------------------------------
            Dim mixed As New Path2D

            mixed.Add(New LineSegment2D(
                New PointF(0, 0), New PointF(5, 0)))

            mixed.Add(New ArcSegment2D(
                New PointF(5, 2),
                2.0,
                -Math.PI / 2.0,
                Math.PI / 2.0,
                False))

            mixed.Add(New LineSegment2D(
                New PointF(5, 4), New PointF(0, 4)))

            mixed.Add(New LineSegment2D(
                New PointF(0, 4), New PointF(0, 0)))

            check("Mixed - Inside rectangular portion",
                  mixed, New PointF(2, 2), True)

            check("Mixed - Inside curved portion",
                  mixed, New PointF(6, 2), True)

            check("Mixed - Outside",
                  mixed, New PointF(8, 2), False)

            check("Mixed - Upper tangent",
                  mixed, New PointF(-1, 4), False)

            check("Mixed - Lower tangent",
                  mixed, New PointF(-1, 0), False)

            '-----------------------------------------
            ' Shared Line-Arc endpoints
            '-----------------------------------------
            Dim halfCircle As New Path2D

            halfCircle.Add(New LineSegment2D(
                New PointF(2, 5), New PointF(8, 5)))

            halfCircle.Add(New ArcSegment2D(
                New PointF(5, 5),
                3.0,
                0.0,
                Math.PI,
                False))

            check("Half circle - Inside",
                  halfCircle, New PointF(5, 6), True)

            check("Half circle - Outside",
                  halfCircle, New PointF(5, 4), False)

            check("Half circle - Shared endpoints",
                  halfCircle, New PointF(0, 5), False)

            '-----------------------------------------
            ' Circle constructed from two arcs
            '-----------------------------------------
            Dim twoArcs As New Path2D

            twoArcs.Add(New ArcSegment2D(
                New PointF(5, 5),
                3.0,
                0.0,
                Math.PI,
                False))

            twoArcs.Add(New ArcSegment2D(
                New PointF(5, 5),
                3.0,
                Math.PI,
                Math.PI * 2.0,
                False))

            check("Two arcs - Shared endpoint inside",
                  twoArcs, New PointF(5, 5), True)

            check("Two arcs - Shared endpoints outside",
                  twoArcs, New PointF(0, 5), False)

            '-----------------------------------------
            ' Arc crossing zero degrees
            '-----------------------------------------
            Dim wraparound As New Path2D

            wraparound.Add(New ArcSegment2D(
                New PointF(5, 5),
                3.0,
                3.0 * Math.PI / 2.0,
                Math.PI / 2.0,
                False))

            wraparound.Add(New LineSegment2D(
                New PointF(5, 8), New PointF(5, 2)))

            check("Wraparound - Inside",
                  wraparound, New PointF(6, 5), True)

            check("Wraparound - Outside",
                  wraparound, New PointF(4, 5), False)

            '-----------------------------------------
            ' Results
            '-----------------------------------------
            Debug.WriteLine(
                "====================================")

            Debug.WriteLine(
                "POINT CONTAINMENT TEST RESULTS")

            Debug.WriteLine("Passed: " & passed)
            Debug.WriteLine("Failed: " & failed)

            Debug.WriteLine(
                "====================================")

        End Sub

        Public Shared Function GetDirectedArcSweep(
    startAngle As Double,
    endAngle As Double,
    isClockwise As Boolean) As Double

            Const TwoPi As Double = Math.PI * 2.0
            Const FullCircleTolerance As Double = 0.000001

            If Double.IsNaN(startAngle) OrElse
       Double.IsNaN(endAngle) OrElse
       Double.IsInfinity(startAngle) OrElse
       Double.IsInfinity(endAngle) Then

                Return Double.NaN

            End If

            Dim originalSweep As Double =
        Math.Abs(endAngle - startAngle)

            If Double.IsInfinity(originalSweep) Then
                Return Double.NaN
            End If

            ' Preserve the existing full-circle convention.
            If originalSweep >= TwoPi - FullCircleTolerance Then
                Return TwoPi
            End If

            Dim sweep As Double

            If isClockwise Then
                sweep = (startAngle - endAngle) Mod TwoPi
            Else
                sweep = (endAngle - startAngle) Mod TwoPi
            End If

            If sweep < 0.0 Then
                sweep += TwoPi
            End If

            Return sweep

        End Function

        Public Shared Sub TestDirectedArcSweep()

            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Const tolerance As Double = 0.000000001

            Dim check As Action(Of String, Boolean) =
        Sub(description, success)

            If success Then
                passed += 1
                Debug.WriteLine("PASS | " & description)
            Else
                failed += 1
                Debug.WriteLine("FAIL | " & description)
            End If

        End Sub

            Dim checkSweep As Action(
        Of String, Double, Double, Boolean, Double) =
        Sub(description, startDeg, endDeg, clockwise, expectedDeg)

            Dim actual As Double =
                GetDirectedArcSweep(
                    startDeg * Math.PI / 180.0,
                    endDeg * Math.PI / 180.0,
                    clockwise)

            Dim expected As Double =
                expectedDeg * Math.PI / 180.0

            check(description,
                  Math.Abs(actual - expected) <= tolerance)

        End Sub

            Debug.WriteLine("")
            Debug.WriteLine("===== DIRECTED ARC SWEEP TEST =====")

            '-----------------------------------------
            ' Standard and reversed directions.
            '-----------------------------------------

            checkSweep("CCW quarter circle", 0, 90, False, 90)
            checkSweep("CW quarter circle", 90, 0, True, 90)

            checkSweep("CCW major arc", 90, 0, False, 270)
            checkSweep("CW major arc", 0, 90, True, 270)

            '-----------------------------------------
            ' Crossing zero degrees.
            '-----------------------------------------

            checkSweep("CCW wraparound", 350, 10, False, 20)
            checkSweep("CW wraparound", 10, 350, True, 20)

            checkSweep("CCW major wraparound", 10, 350, False, 340)
            checkSweep("CW major wraparound", 350, 10, True, 340)

            '-----------------------------------------
            ' Full circles.
            '-----------------------------------------

            checkSweep("CCW full circle", 0, 360, False, 360)
            checkSweep("CW full circle", 360, 0, True, 360)

            checkSweep("CCW shifted full circle", 45, 405, False, 360)
            checkSweep("CW shifted full circle", 405, 45, True, 360)

            '-----------------------------------------
            ' Zero sweep.
            '-----------------------------------------

            checkSweep("CCW zero sweep", 0, 0, False, 0)
            checkSweep("CW zero sweep", 0, 0, True, 0)
            checkSweep("Shifted zero sweep", 90, 90, False, 0)

            '-----------------------------------------
            ' Non-normalized angles.
            '-----------------------------------------

            checkSweep("CCW negative start", -90, 0, False, 90)
            checkSweep("CW negative end", 0, -90, True, 90)

            checkSweep("CCW angles above 360", 370, 400, False, 30)
            checkSweep("CW angles above 360", 400, 370, True, 30)

            '-----------------------------------------
            ' Existing full-circle convention.
            '-----------------------------------------

            checkSweep("Multiple revolutions treated as full circle",
               0, 720, False, 360)

            '-----------------------------------------
            ' Invalid angular values.
            '-----------------------------------------

            check("NaN start angle",
          Double.IsNaN(
              GetDirectedArcSweep(Double.NaN, 0, False)))

            check("NaN end angle",
          Double.IsNaN(
              GetDirectedArcSweep(0, Double.NaN, False)))

            check("Positive infinite start angle",
          Double.IsNaN(
              GetDirectedArcSweep(
                  Double.PositiveInfinity, 0, False)))

            check("Negative infinite end angle",
          Double.IsNaN(
              GetDirectedArcSweep(
                  0, Double.NegativeInfinity, True)))

            check("Angular difference overflow",
          Double.IsNaN(
              GetDirectedArcSweep(
                  -Double.MaxValue,
                  Double.MaxValue,
                  False)))

            Debug.WriteLine("------------------------------------")
            Debug.WriteLine("Passed: " & passed)
            Debug.WriteLine("Failed: " & failed)
            Debug.WriteLine("====================================")

        End Sub

        Private Shared Function CoincidentArcsIntersect(
    arcA As ArcSegment2D,
    arcB As ArcSegment2D,
    tolerance As Double) As Boolean

            If arcA Is Nothing OrElse
               arcB Is Nothing Then

                Return False

            End If

            If arcA.Radius <= 0.0 OrElse
               arcB.Radius <= 0.0 Then

                Return False

            End If

            Dim dx As Double =
                CDbl(arcB.CenterD.X) - CDbl(arcA.CenterD.X)

            Dim dy As Double =
                CDbl(arcB.CenterD.Y) - CDbl(arcA.CenterD.Y)

            Dim centerDistance As Double =
                Math.Sqrt((dx * dx) + (dy * dy))

            ' Arcs must share the same supporting circle.
            If centerDistance > tolerance Then
                Return False
            End If

            If Math.Abs(arcA.Radius - arcB.Radius) > tolerance Then
                Return False
            End If

            ' Determine whether either arc contains an
            ' angular endpoint belonging to the other arc.
            Return IsAngleOnArc(
                arcB.StartAngle,
                arcA.StartAngle,
                arcA.EndAngle,
                arcA.IsClockwise) OrElse
                   IsAngleOnArc(
                arcB.EndAngle,
                arcA.StartAngle,
                arcA.EndAngle,
                arcA.IsClockwise) OrElse
                   IsAngleOnArc(
                arcA.StartAngle,
                arcB.StartAngle,
                arcB.EndAngle,
                arcB.IsClockwise) OrElse
                   IsAngleOnArc(
                arcA.EndAngle,
                arcB.StartAngle,
                arcB.EndAngle,
                arcB.IsClockwise)

        End Function

        Public Shared Function SegmentsIntersect(
    segmentA As IPathSegment,
    segmentB As IPathSegment,
    tolerance As Double) As Boolean

            If segmentA Is Nothing OrElse
               segmentB Is Nothing Then

                Return False

            End If

            Dim lineA As LineSegment2D =
                TryCast(segmentA, LineSegment2D)

            Dim lineB As LineSegment2D =
                TryCast(segmentB, LineSegment2D)

            Dim arcA As ArcSegment2D =
                TryCast(segmentA, ArcSegment2D)

            Dim arcB As ArcSegment2D =
                TryCast(segmentB, ArcSegment2D)

            Dim points As List(Of PointD) = Nothing
            Dim uA As List(Of Double) = Nothing
            Dim uB As List(Of Double) = Nothing

            ' Line / Line
            If lineA IsNot Nothing AndAlso
               lineB IsNot Nothing Then

                Return LineSegmentsIntersect(lineA, lineB)

            End If

            ' Line / Arc
            If lineA IsNot Nothing AndAlso
               arcB IsNot Nothing Then

                Return ConvexHullGeometry.TestIntersectArcLineD(
                    arcB,
                    lineA,
                    tolerance,
                    points,
                    uB,
                    uA)

            End If

            ' Arc / Line
            If arcA IsNot Nothing AndAlso
               lineB IsNot Nothing Then

                Return ConvexHullGeometry.TestIntersectArcLineD(
                    arcA,
                    lineB,
                    tolerance,
                    points,
                    uA,
                    uB)

            End If

            ' Arc / Arc
            If arcA IsNot Nothing AndAlso
               arcB IsNot Nothing Then

                If CoincidentArcsIntersect(
                    arcA,
                    arcB,
                    tolerance) Then

                    Return True

                End If

                Return ConvexHullGeometry.TestIntersectArcArcD(
                    arcA,
                    arcB,
                    tolerance,
                    points,
                    uA,
                    uB)

            End If

            Return False

        End Function

        Public Shared Sub TestProfileContainment()

            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Dim check As Action(Of String,
                                   IPath2D,
                                   IPath2D,
                                   ProfileContainmentResult) =
                Sub(description, inner, outer, expected)

                    Dim actual As ProfileContainmentResult =
                        ClassifyProfileContainment(inner, outer)

                    Dim success As Boolean =
                        actual = expected

                    If success Then
                        passed += 1
                    Else
                        failed += 1
                    End If

                    Debug.WriteLine(
                        $"{If(success, "PASS", "FAIL")} | " &
                        $"{description} | " &
                        $"Expected={expected} | Actual={actual}")

                End Sub

            Dim rectangle As Func(Of Single, Single,
                                      Single, Single, Path2D) =
                Function(x, y, width, height)

                    Dim path As New Path2D

                    Dim p1 As New PointF(x, y)
                    Dim p2 As New PointF(x + width, y)
                    Dim p3 As New PointF(x + width, y + height)
                    Dim p4 As New PointF(x, y + height)

                    path.Add(New LineSegment2D(p1, p2))
                    path.Add(New LineSegment2D(p2, p3))
                    path.Add(New LineSegment2D(p3, p4))
                    path.Add(New LineSegment2D(p4, p1))

                    Return path

                End Function

            Dim circle As Func(Of Single, Single,
                                   Double, Path2D) =
                Function(x, y, radius)

                    Dim path As New Path2D

                    path.Add(
                        New ArcSegment2D(
                            New PointF(x, y),
                            radius,
                            0.0,
                            Math.PI * 2.0,
                            False))

                    Return path

                End Function

            Dim outerRectangle As Path2D =
                rectangle(0, 0, 10, 10)

            Dim outerCircle As Path2D =
                circle(5, 5, 5)

            Debug.WriteLine("")
            Debug.WriteLine("===== PROFILE CONTAINMENT TEST =====")

            ' --------------------------------------------------
            ' Rectangle / Rectangle
            ' --------------------------------------------------

            check("Rectangle inside rectangle",
                  rectangle(2, 2, 3, 3),
                  outerRectangle,
                  ProfileContainmentResult.Inside)

            check("Rectangle outside rectangle",
                  rectangle(12, 2, 3, 3),
                  outerRectangle,
                  ProfileContainmentResult.Outside)

            check("Rectangles crossing",
                  rectangle(8, 2, 4, 4),
                  outerRectangle,
                  ProfileContainmentResult.Intersecting)

            check("Rectangles sharing edge",
                  rectangle(2, 0, 3, 3),
                  outerRectangle,
                  ProfileContainmentResult.Intersecting)

            check("Rectangles sharing corner",
                  rectangle(10, 10, 2, 2),
                  outerRectangle,
                  ProfileContainmentResult.Intersecting)

            check("Identical rectangles",
                  rectangle(0, 0, 10, 10),
                  outerRectangle,
                  ProfileContainmentResult.Intersecting)

            ' --------------------------------------------------
            ' Circle / Rectangle
            ' --------------------------------------------------

            check("Circle inside rectangle",
                  circle(5, 5, 2),
                  outerRectangle,
                  ProfileContainmentResult.Inside)

            check("Circle outside rectangle",
                  circle(15, 5, 2),
                  outerRectangle,
                  ProfileContainmentResult.Outside)

            check("Circle crossing rectangle",
                  circle(9, 5, 2),
                  outerRectangle,
                  ProfileContainmentResult.Intersecting)

            check("Circle internally tangent to rectangle",
                  circle(2, 5, 2),
                  outerRectangle,
                  ProfileContainmentResult.Intersecting)

            check("Circle externally tangent to rectangle",
                  circle(12, 5, 2),
                  outerRectangle,
                  ProfileContainmentResult.Intersecting)

            ' --------------------------------------------------
            ' Rectangle / Circle
            ' --------------------------------------------------

            check("Rectangle inside circle",
                  rectangle(4, 4, 2, 2),
                  outerCircle,
                  ProfileContainmentResult.Inside)

            check("Rectangle outside circle",
                  rectangle(12, 12, 2, 2),
                  outerCircle,
                  ProfileContainmentResult.Outside)

            check("Rectangle crossing circle",
                  rectangle(8, 4, 4, 2),
                  outerCircle,
                  ProfileContainmentResult.Intersecting)

            ' --------------------------------------------------
            ' Circle / Circle
            ' --------------------------------------------------

            check("Concentric smaller circle",
                  circle(5, 5, 2),
                  outerCircle,
                  ProfileContainmentResult.Inside)

            check("Nonconcentric smaller circle",
                  circle(6, 5, 2),
                  outerCircle,
                  ProfileContainmentResult.Inside)

            check("Separated circles",
                  circle(15, 5, 2),
                  outerCircle,
                  ProfileContainmentResult.Outside)

            check("Crossing circles",
                  circle(9, 5, 3),
                  outerCircle,
                  ProfileContainmentResult.Intersecting)

            check("Internally tangent circles",
                  circle(8, 5, 2),
                  outerCircle,
                  ProfileContainmentResult.Intersecting)

            check("Externally tangent circles",
                  circle(12, 5, 2),
                  outerCircle,
                  ProfileContainmentResult.Intersecting)

            check("Coincident circles",
                  circle(5, 5, 5),
                  outerCircle,
                  ProfileContainmentResult.Intersecting)

            check("Inner candidate surrounds outer circle",
                  circle(5, 5, 8),
                  outerCircle,
                  ProfileContainmentResult.Outside)

            ' --------------------------------------------------
            ' Invalid paths
            ' --------------------------------------------------

            Dim openPath As New Path2D

            openPath.Add(
                New LineSegment2D(
                    New PointF(1, 1),
                    New PointF(3, 3)))

            check("Open inner path",
                  openPath,
                  outerRectangle,
                  ProfileContainmentResult.Invalid)

            check("Missing inner path",
                  Nothing,
                  outerRectangle,
                  ProfileContainmentResult.Invalid)

            check("Missing outer path",
                  outerRectangle,
                  Nothing,
                  ProfileContainmentResult.Invalid)


            ' --------------------------------------------------
            ' Mixed Line / Arc profiles
            ' --------------------------------------------------

            Dim mixedPath As New Path2D

            mixedPath.Add(
    New LineSegment2D(
        New PointF(0, 0),
        New PointF(6, 0)))

            mixedPath.Add(
    New ArcSegment2D(
        New PointF(6, 4),
        4.0,
        -Math.PI / 2.0,
        Math.PI / 2.0,
        False))

            mixedPath.Add(
    New LineSegment2D(
        New PointF(6, 8),
        New PointF(0, 8)))

            mixedPath.Add(
    New LineSegment2D(
        New PointF(0, 8),
        New PointF(0, 0)))

            check("Rectangle inside straight portion",
      rectangle(1, 2, 2, 2),
      mixedPath,
      ProfileContainmentResult.Inside)

            check("Rectangle inside curved portion",
      rectangle(7, 3, 1, 2),
      mixedPath,
      ProfileContainmentResult.Inside)

            check("Rectangle outside curved portion",
      rectangle(11, 0.5, 2, 1.5),
      mixedPath,
      ProfileContainmentResult.Outside)

            check("Rectangle crossing curved boundary",
      rectangle(9, 3.5, 2, 1),
      mixedPath,
      ProfileContainmentResult.Intersecting)

            check("Rectangle crossing lower arc quadrant",
      rectangle(8, 0.5, 2, 2),
      mixedPath,
      ProfileContainmentResult.Intersecting)

            check("Rectangle crossing upper arc quadrant",
      rectangle(8, 5.5, 2, 2),
      mixedPath,
      ProfileContainmentResult.Intersecting)

            check("Rectangle tangent to curved boundary",
      rectangle(10, 3, 2, 2),
      mixedPath,
      ProfileContainmentResult.Intersecting)

            check("Circle inside curved portion",
      circle(7, 4, 1),
      mixedPath,
      ProfileContainmentResult.Inside)

            check("Circle crossing curved boundary",
      circle(9, 4, 2),
      mixedPath,
      ProfileContainmentResult.Intersecting)

            check("Circle internally tangent to curved boundary",
      circle(8, 4, 2),
      mixedPath,
      ProfileContainmentResult.Intersecting)

            check("Circle externally tangent to curved boundary",
      circle(12, 4, 2),
      mixedPath,
      ProfileContainmentResult.Intersecting)

            check("Circle outside curved boundary",
      circle(12, 4, 1),
      mixedPath,
      ProfileContainmentResult.Outside)

            check("Circle coincident with partial arc",
      circle(6, 4, 4),
      mixedPath,
      ProfileContainmentResult.Intersecting)

            ' --------------------------------------------------
            ' Arc direction and angular wraparound
            ' --------------------------------------------------

            Dim wrapPath As New Path2D

            wrapPath.Add(
    New LineSegment2D(
        New PointF(0, 0),
        New PointF(6, 0)))

            wrapPath.Add(
    New ArcSegment2D(
        New PointF(6, 4),
        4.0,
        3.0 * Math.PI / 2.0,
        Math.PI / 2.0,
        False))

            wrapPath.Add(
    New LineSegment2D(
        New PointF(6, 8),
        New PointF(0, 8)))

            wrapPath.Add(
    New LineSegment2D(
        New PointF(0, 8),
        New PointF(0, 0)))

            check("CCW wraparound - inside",
      rectangle(7, 3, 1, 2),
      wrapPath,
      ProfileContainmentResult.Inside)

            check("CCW wraparound - lower crossing",
      rectangle(8, 0.5, 2, 2),
      wrapPath,
      ProfileContainmentResult.Intersecting)

            check("CCW wraparound - upper crossing",
      rectangle(8, 5.5, 2, 2),
      wrapPath,
      ProfileContainmentResult.Intersecting)

            check("CCW wraparound - outside",
      circle(12, 4, 1),
      wrapPath,
      ProfileContainmentResult.Outside)

            ' --------------------------------------------------
            ' Same physical profile, reversed clockwise
            ' --------------------------------------------------

            Dim cwPath As New Path2D

            cwPath.Add(
    New LineSegment2D(
        New PointF(0, 0),
        New PointF(0, 8)))

            cwPath.Add(
    New LineSegment2D(
        New PointF(0, 8),
        New PointF(6, 8)))

            cwPath.Add(
    New ArcSegment2D(
        New PointF(6, 4),
        4.0,
        Math.PI / 2.0,
        3.0 * Math.PI / 2.0,
        True))

            cwPath.Add(
    New LineSegment2D(
        New PointF(6, 0),
        New PointF(0, 0)))

            check("CW wraparound - inside",
      rectangle(7, 3, 1, 2),
      cwPath,
      ProfileContainmentResult.Inside)

            check("CW wraparound - lower crossing",
      rectangle(8, 0.5, 2, 2),
      cwPath,
      ProfileContainmentResult.Intersecting)

            check("CW wraparound - upper crossing",
      rectangle(8, 5.5, 2, 2),
      cwPath,
      ProfileContainmentResult.Intersecting)

            check("CW wraparound - outside",
      circle(12, 4, 1),
      cwPath,
      ProfileContainmentResult.Outside)

            check("CW wraparound - tangent circle",
      circle(12, 4, 2),
      cwPath,
      ProfileContainmentResult.Intersecting)

            check("Identical profiles with reversed direction",
      cwPath,
      mixedPath,
      ProfileContainmentResult.Intersecting)

            ' --------------------------------------------------
            ' Direct segment intersection tests
            ' --------------------------------------------------

            Dim checkSegments As Action(Of String,
                              IPathSegment,
                              IPathSegment,
                              Boolean) =
    Sub(description, segmentA, segmentB, expected)

        Dim actual As Boolean =
            SegmentsIntersect(
                segmentA,
                segmentB,
                0.000001)

        Dim success As Boolean =
            actual = expected

        If success Then
            passed += 1
        Else
            failed += 1
        End If

        Debug.WriteLine(
            $"{If(success, "PASS", "FAIL")} | " &
            $"{description} | " &
            $"Expected={expected} | Actual={actual}")

    End Sub

            Dim makeArc As Func(Of Double, Double,
                        Double, Boolean, ArcSegment2D) =
    Function(radius, startDegrees, endDegrees, clockwise)

        Return New ArcSegment2D(
            New PointF(5, 5),
            radius,
            startDegrees * Math.PI / 180.0,
            endDegrees * Math.PI / 180.0,
            clockwise)

    End Function

            checkSegments("Coincident partial arcs",
              makeArc(4, 0, 90, False),
              makeArc(4, 0, 90, False),
              True)

            checkSegments("Overlapping partial arcs",
              makeArc(4, 0, 90, False),
              makeArc(4, 45, 135, False),
              True)

            checkSegments("Partial arc contained in another arc",
              makeArc(4, 0, 180, False),
              makeArc(4, 45, 90, False),
              True)

            checkSegments("Partial arcs sharing endpoint",
              makeArc(4, 0, 90, False),
              makeArc(4, 90, 180, False),
              True)

            checkSegments("Disjoint arcs on same circle",
              makeArc(4, 0, 90, False),
              makeArc(4, 180, 270, False),
              False)

            checkSegments("Concentric arcs with different radii",
              makeArc(4, 0, 90, False),
              makeArc(3, 0, 90, False),
              False)

            checkSegments("Overlapping arcs across zero degrees",
              makeArc(4, 350, 30, False),
              makeArc(4, 10, 60, False),
              True)

            checkSegments("Coincident arcs with opposite directions",
              makeArc(4, 350, 30, False),
              makeArc(4, 30, 350, True),
              True)

            checkSegments("Disjoint wraparound arcs",
              makeArc(4, 350, 30, False),
              makeArc(4, 90, 180, False),
              False)

            checkSegments("Arcs sharing zero-degree endpoint",
              makeArc(4, 270, 360, False),
              makeArc(4, 0, 90, False),
              True)


            Debug.WriteLine("------------------------------------")
            Debug.WriteLine($"Passed: {passed}")
            Debug.WriteLine($"Failed: {failed}")
            Debug.WriteLine("====================================")

        End Sub

        Public Shared Sub TestArcProperties()

            Debug.WriteLine("===== ARC PROPERTY TEST =====")

            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Const tolerance As Double = 0.000000001
            Const radius As Double = 5.0

            Dim check As Action(Of String, Double, Double) =
                Sub(description, expected, actual)

                    Dim success As Boolean =
                        Math.Abs(expected - actual) <= tolerance

                    If success Then
                        passed += 1
                    Else
                        failed += 1
                    End If

                    Debug.WriteLine(
                        $"{If(success, "PASS", "FAIL")} | " &
                        $"{description} | " &
                        $"Expected={expected:F10} | " &
                        $"Actual={actual:F10}")

                End Sub

            Dim checkArc As Action(Of String,
                                      Double,
                                      Double,
                                      Boolean,
                                      Double) =
                Sub(description,
                    startDegrees,
                    endDegrees,
                    clockwise,
                    expectedSweep)

                    Dim geoArc As New GeoArc With {
                        .Radius = radius,
                        .StartAngle = startDegrees,
                        .EndAngle = endDegrees,
                        .IsClockwise = clockwise
                    }

                    Dim pathArc As New ArcSegment2D(
                        New PointF(0.0F, 0.0F),
                        radius,
                        startDegrees * Math.PI / 180.0,
                        endDegrees * Math.PI / 180.0,
                        clockwise)

                    Dim expectedLength As Double =
                        radius * expectedSweep * Math.PI / 180.0

                    check(
                        description & " - GeoArc sweep",
                        expectedSweep,
                        geoArc.SweepAngle)

                    check(
                        description & " - GeoArc length",
                        expectedLength,
                        geoArc.ArcLength)

                    check(
                        description & " - ArcSegment2D length",
                        expectedLength,
                        pathArc.Length)

                    check(
                        description & " - Length agreement",
                        geoArc.ArcLength,
                        pathArc.Length)

                End Sub

            checkArc("CCW quarter circle", 0, 90, False, 90)
            checkArc("CW quarter circle", 90, 0, True, 90)

            checkArc("CCW major arc", 90, 0, False, 270)
            checkArc("CW major arc", 0, 90, True, 270)

            checkArc("CCW wraparound", 350, 10, False, 20)
            checkArc("CW wraparound", 10, 350, True, 20)

            checkArc("CCW full circle", 0, 360, False, 360)
            checkArc("CW full circle", 360, 0, True, 360)

            checkArc("CCW shifted full circle", 45, 405, False, 360)
            checkArc("CW shifted full circle", 405, 45, True, 360)

            checkArc("CCW zero sweep", 0, 0, False, 0)
            checkArc("CW zero sweep", 0, 0, True, 0)

            checkArc("Shifted zero sweep", 90, 90, False, 0)

            checkArc("CCW negative start", -30, 30, False, 60)
            checkArc("CW negative end", 30, -30, True, 60)

            checkArc("CCW above 360", 370, 400, False, 30)
            checkArc("CW above 360", 400, 370, True, 30)

            checkArc("Multiple revolutions", 0, 720, False, 360)

            Debug.WriteLine("------------------------------------")
            Debug.WriteLine($"Passed: {passed}")
            Debug.WriteLine($"Failed: {failed}")
            Debug.WriteLine("====================================")

        End Sub

        Public Shared Sub TestArcAngularMembership()

            Debug.WriteLine("===== ARC ANGULAR MEMBERSHIP TEST =====")

            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Dim check As Action(Of String,
                                   Double,
                                   Double,
                                   Double,
                                   Boolean,
                                   Boolean) =
                Sub(description,
                    angle,
                    startAngle,
                    endAngle,
                    clockwise,
                    expected)

                    Dim actual As Boolean =
                        IsAngleOnArc(
                            angle * Math.PI / 180.0,
                            startAngle * Math.PI / 180.0,
                            endAngle * Math.PI / 180.0,
                            clockwise)

                    Dim success As Boolean = actual = expected

                    If success Then
                        passed += 1
                    Else
                        failed += 1
                    End If

                    Debug.WriteLine(
                        $"{If(success, "PASS", "FAIL")} | " &
                        $"{description} | " &
                        $"Expected={expected} | Actual={actual}")

                End Sub

            '----------------------------------------
            ' CCW quarter circle
            '----------------------------------------
            check("CCW start", 0, 0, 90, False, True)
            check("CCW end", 90, 0, 90, False, True)
            check("CCW interior", 45, 0, 90, False, True)
            check("CCW exterior", 180, 0, 90, False, False)
            check("CCW before start", -0.001, 0, 90, False, False)
            check("CCW beyond end", 90.001, 0, 90, False, False)

            '----------------------------------------
            ' CW quarter circle
            '----------------------------------------
            check("CW start", 90, 90, 0, True, True)
            check("CW end", 0, 90, 0, True, True)
            check("CW interior", 45, 90, 0, True, True)
            check("CW exterior", 180, 90, 0, True, False)
            check("CW before start", 90.001, 90, 0, True, False)
            check("CW beyond end", -0.001, 90, 0, True, False)

            '----------------------------------------
            ' Wraparound arcs
            '----------------------------------------
            check("CCW wrap start", 350, 350, 10, False, True)
            check("CCW wrap end", 10, 350, 10, False, True)
            check("CCW wrap interior", 0, 350, 10, False, True)
            check("CCW wrap exterior", 180, 350, 10, False, False)

            check("CW wrap start", 10, 10, 350, True, True)
            check("CW wrap end", 350, 10, 350, True, True)
            check("CW wrap interior", 0, 10, 350, True, True)
            check("CW wrap exterior", 180, 10, 350, True, False)

            '----------------------------------------
            ' Major arcs
            '----------------------------------------
            check("CCW major interior", 180, 90, 0, False, True)
            check("CCW major exterior", 45, 90, 0, False, False)

            check("CW major interior", 180, 0, 90, True, True)
            check("CW major exterior", 45, 0, 90, True, False)

            '----------------------------------------
            ' Shifted and equivalent angles
            '----------------------------------------
            check("Negative start", -30, -30, 30, False, True)
            check("Negative start arc end", 30, -30, 30, False, True)

            check("Negative end", -30, 30, -30, True, True)

            check("Shifted CCW start", 370, 370, 400, False, True)
            check("Shifted CCW end", 400, 370, 400, False, True)

            check("Shifted CW start", 400, 400, 370, True, True)
            check("Shifted CW end", 370, 400, 370, True, True)

            check("Equivalent CCW start", 10, 370, 400, False, True)
            check("Equivalent CCW end", 40, 370, 400, False, True)

            check("Equivalent CW start", 40, 400, 370, True, True)
            check("Equivalent CW end", 10, 400, 370, True, True)

            check("Equivalent negative angle", -350, 10, 40, False, True)
            check("Equivalent positive angle", 400, 10, 40, False, True)

            '----------------------------------------
            ' Full circles
            '----------------------------------------
            check("CCW full circle", 180, 0, 360, False, True)
            check("CW full circle", 180, 360, 0, True, True)
            check("Shifted full circle", 15, 45, 405, False, True)
            check("Negative full circle angle", -720, 0, 360, False, True)

            '----------------------------------------
            ' Zero sweep
            '----------------------------------------
            check("Zero sweep matching angle", 90, 90, 90, False, True)
            check("Zero sweep different angle", 91, 90, 90, False, False)
            check("Zero sweep equivalent angle", 450, 90, 90, False, True)
            check("CW zero sweep matching angle", 90, 90, 90, True, True)
            check("CW zero sweep different angle", 89, 90, 90, True, False)

            '----------------------------------------
            ' Invalid angles
            '----------------------------------------
            check("NaN candidate", Double.NaN, 0, 90, False, False)
            check("Infinite candidate", Double.PositiveInfinity, 0, 90, False, False)
            check("NaN start", 45, Double.NaN, 90, False, False)
            check("NaN end", 45, 0, Double.NaN, False, False)
            check("Infinite start", 45, Double.PositiveInfinity, 90, False, False)
            check("Infinite end", 45, 0, Double.NegativeInfinity, False, False)
            check("Full circle NaN candidate", Double.NaN, 0, 360, False, False)
            check("Full circle infinite candidate", Double.PositiveInfinity, 0, 360, False, False)

            Debug.WriteLine("------------------------------------")
            Debug.WriteLine($"Passed: {passed}")
            Debug.WriteLine($"Failed: {failed}")
            Debug.WriteLine("====================================")

        End Sub

        Public Shared Function GetSupportingLineCircleIntersections(
    lineStartX As Double,
    lineStartY As Double,
    lineEndX As Double,
    lineEndY As Double,
    centerX As Double,
    centerY As Double,
    radius As Double) As List(Of (X As Double, Y As Double))

            Dim result As New List(Of (X As Double, Y As Double))

            If radius <= 0.0 OrElse
               Double.IsNaN(radius) OrElse
               Double.IsInfinity(radius) Then

                Return result

            End If

            Const minimumLength As Double = 0.000000000001

            Dim dx As Double = lineEndX - lineStartX
            Dim dy As Double = lineEndY - lineStartY

            Dim length As Double =
                Math.Sqrt(dx * dx + dy * dy)

            If length <= minimumLength OrElse
               Double.IsNaN(length) OrElse
               Double.IsInfinity(length) Then

                Return result

            End If

            ' Unit vector along the supporting line.
            Dim ux As Double = dx / length
            Dim uy As Double = dy / length

            ' Vector from line origin to circle center.
            Dim cx As Double = centerX - lineStartX
            Dim cy As Double = centerY - lineStartY

            ' Project the circle center onto the line.
            Dim projection As Double =
                cx * ux + cy * uy

            If Double.IsNaN(projection) OrElse
               Double.IsInfinity(projection) Then

                Return result

            End If

            Dim closestX As Double =
                lineStartX + projection * ux

            Dim closestY As Double =
                lineStartY + projection * uy

            ' Perpendicular distance to the supporting line.
            Dim distance As Double =
                Math.Abs(cx * uy - cy * ux)

            If Double.IsNaN(distance) OrElse
               Double.IsInfinity(distance) Then

                Return result

            End If

            ' Do not manufacture an intersection when
            ' the supporting line lies outside the circle.
            If distance > radius Then
                Return result
            End If

            ' Distance from the projection to either
            ' theoretical intersection.
            Dim offsetSquared As Double =
                (radius - distance) *
                (radius + distance)

            If Double.IsNaN(offsetSquared) OrElse
               Double.IsInfinity(offsetSquared) OrElse
               offsetSquared < 0.0 Then

                Return result

            End If

            Dim offset As Double =
                Math.Sqrt(offsetSquared)

            ' First intersection.
            Dim x1 As Double = closestX + offset * ux
            Dim y1 As Double = closestY + offset * uy

            If Double.IsNaN(x1) OrElse
               Double.IsNaN(y1) OrElse
               Double.IsInfinity(x1) OrElse
               Double.IsInfinity(y1) Then

                Return result

            End If

            result.Add((x1, y1))

            ' A tangent produces only one intersection.
            ' Preserve distinct intersections for
            ' subsequent solution generation.
            If offset > 0.0 Then

                Dim x2 As Double = closestX - offset * ux
                Dim y2 As Double = closestY - offset * uy

                If Double.IsNaN(x2) OrElse
                   Double.IsNaN(y2) OrElse
                   Double.IsInfinity(x2) OrElse
                   Double.IsInfinity(y2) Then

                    result.Clear()
                    Return result

                End If

                ' Avoid duplicate coordinates caused
                ' by floating-point representation.
                If x2 <> x1 OrElse y2 <> y1 Then

                    result.Add((x2, y2))

                End If

            End If

            Return result

        End Function

        Public Shared Function GetSupportingCircleIntersections(
            centerAX As Double,
            centerAY As Double,
            radiusA As Double,
            centerBX As Double,
            centerBY As Double,
            radiusB As Double) As List(Of (X As Double, Y As Double))

            Dim result As New List(Of (X As Double, Y As Double))

            If radiusA <= 0.0 OrElse
               radiusB <= 0.0 OrElse
               Double.IsNaN(radiusA) OrElse
               Double.IsNaN(radiusB) OrElse
               Double.IsInfinity(radiusA) OrElse
               Double.IsInfinity(radiusB) Then

                Return result

            End If

            Const minimumDistance As Double = 0.000000000001

            Dim dx As Double = centerBX - centerAX
            Dim dy As Double = centerBY - centerAY

            Dim distance As Double =
                Math.Sqrt(dx * dx + dy * dy)

            If distance <= minimumDistance OrElse
               Double.IsNaN(distance) OrElse
               Double.IsInfinity(distance) Then

                Return result

            End If

            ' Circles are externally separated.
            If distance > radiusA + radiusB Then
                Return result
            End If

            ' One circle is completely inside the other.
            If distance < Math.Abs(radiusA - radiusB) Then
                Return result
            End If

            ' Unit vector from center A toward center B.
            Dim ux As Double = dx / distance
            Dim uy As Double = dy / distance

            ' Distance from center A to the common chord.
            Dim a As Double =
                ((radiusA - radiusB) *
                 (radiusA + radiusB) +
                 distance * distance) /
                (2.0 * distance)

            If Double.IsNaN(a) OrElse
               Double.IsInfinity(a) Then

                Return result

            End If

            ' Squared half-length of the common chord.
            Dim hSquared As Double =
                (radiusA - a) * (radiusA + a)

            If hSquared < 0.0 OrElse
               Double.IsNaN(hSquared) OrElse
               Double.IsInfinity(hSquared) Then

                Return result

            End If

            Dim h As Double = Math.Sqrt(hSquared)

            ' Midpoint of the common chord.
            Dim chordX As Double = centerAX + a * ux
            Dim chordY As Double = centerAY + a * uy

            ' First intersection.
            Dim x1 As Double = chordX - h * uy
            Dim y1 As Double = chordY + h * ux

            If Double.IsNaN(x1) OrElse
               Double.IsNaN(y1) OrElse
               Double.IsInfinity(x1) OrElse
               Double.IsInfinity(y1) Then

                Return result

            End If

            result.Add((x1, y1))

            ' Tangent circles produce one intersection.
            If h > 0.0 Then

                Dim x2 As Double = chordX + h * uy
                Dim y2 As Double = chordY - h * ux

                If Double.IsNaN(x2) OrElse
                   Double.IsNaN(y2) OrElse
                   Double.IsInfinity(x2) OrElse
                   Double.IsInfinity(y2) Then

                    result.Clear()
                    Return result

                End If

                If x2 <> x1 OrElse y2 <> y1 Then
                    result.Add((x2, y2))
                End If

            End If

            Return result

        End Function

        Public Shared Sub TestSupportingIntersections()

            Debug.WriteLine(
                "===== SUPPORTING INTERSECTION TEST =====")

            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Const tolerance As Double = 0.000000001

            Dim check As Action(Of String, Boolean) =
                Sub(description, success)

                    If success Then
                        passed += 1
                    Else
                        failed += 1
                    End If

                    Debug.WriteLine(
                        $"{If(success, "PASS", "FAIL")} | {description}")

                End Sub

            Dim containsPoint As Func(
                Of List(Of (X As Double, Y As Double)),
                Double, Double, Boolean) =
                Function(points, x, y)

                    Return points.Any(
                        Function(p)
                            Return Math.Abs(p.X - x) <= tolerance AndAlso
                                   Math.Abs(p.Y - y) <= tolerance
                        End Function)

                End Function

            Dim hits As List(Of (X As Double, Y As Double))

            '========================================
            ' LINE / CIRCLE
            '========================================

            hits = GetSupportingLineCircleIntersections(
                -10, 0, 10, 0, 0, 0, 5)

            check("Line/Circle - Two intersections",
                  hits.Count = 2)

            check("Line/Circle - Correct coordinates",
                  containsPoint(hits, -5, 0) AndAlso
                  containsPoint(hits, 5, 0))

            hits = GetSupportingLineCircleIntersections(
                0, -10, 0, 10, 0, 0, 5)

            check("Line/Circle - Vertical line",
                  hits.Count = 2 AndAlso
                  containsPoint(hits, 0, -5) AndAlso
                  containsPoint(hits, 0, 5))

            hits = GetSupportingLineCircleIntersections(
                -10, 5, 10, 5, 0, 0, 5)

            check("Line/Circle - Tangent",
                  hits.Count = 1 AndAlso
                  containsPoint(hits, 0, 5))

            hits = GetSupportingLineCircleIntersections(
                -10, 6, 10, 6, 0, 0, 5)

            check("Line/Circle - No intersection",
                  hits.Count = 0)

            hits = GetSupportingLineCircleIntersections(
                10, 0, 20, 0, 0, 0, 5)

            check("Line/Circle - Supporting line extension",
                  hits.Count = 2 AndAlso
                  containsPoint(hits, -5, 0) AndAlso
                  containsPoint(hits, 5, 0))

            hits = GetSupportingLineCircleIntersections(
                10, 0, -10, 0, 0, 0, 5)

            check("Line/Circle - Reversed line",
                  hits.Count = 2 AndAlso
                  containsPoint(hits, -5, 0) AndAlso
                  containsPoint(hits, 5, 0))

            hits = GetSupportingLineCircleIntersections(
                0, 0, 0, 0, 0, 0, 5)

            check("Line/Circle - Zero-length line rejected",
                  hits.Count = 0)

            hits = GetSupportingLineCircleIntersections(
                -10, 0, 10, 0, 0, 0, 0)

            check("Line/Circle - Zero radius rejected",
                  hits.Count = 0)

            hits = GetSupportingLineCircleIntersections(
                -10, 0, 10, 0, 0, 0, -5)

            check("Line/Circle - Negative radius rejected",
                  hits.Count = 0)

            hits = GetSupportingLineCircleIntersections(
                Double.NaN, 0, 10, 0, 0, 0, 5)

            check("Line/Circle - Invalid coordinate rejected",
                  hits.Count = 0)

            hits = GetSupportingLineCircleIntersections(
                -10, 5.0000001, 10, 5.0000001, 0, 0, 5)

            check("Line/Circle - Near tangent outside rejected",
                  hits.Count = 0)

            hits = GetSupportingLineCircleIntersections(
                999990, 1000000,
                1000010, 1000000,
                1000000, 1000000, 5)

            check("Line/Circle - Translated coordinates",
                  hits.Count = 2 AndAlso
                  containsPoint(hits, 999995, 1000000) AndAlso
                  containsPoint(hits, 1000005, 1000000))

            '========================================
            ' CIRCLE / CIRCLE
            '========================================

            hits = GetSupportingCircleIntersections(
                0, 0, 5, 6, 0, 5)

            check("Circle/Circle - Two intersections",
                  hits.Count = 2)

            check("Circle/Circle - Correct coordinates",
                  containsPoint(hits, 3, -4) AndAlso
                  containsPoint(hits, 3, 4))

            hits = GetSupportingCircleIntersections(
                0, 0, 5, 10, 0, 5)

            check("Circle/Circle - External tangent",
                  hits.Count = 1 AndAlso
                  containsPoint(hits, 5, 0))

            hits = GetSupportingCircleIntersections(
                0, 0, 5, 3, 0, 2)

            check("Circle/Circle - Internal tangent",
                  hits.Count = 1 AndAlso
                  containsPoint(hits, 5, 0))

            hits = GetSupportingCircleIntersections(
                0, 0, 5, 11, 0, 5)

            check("Circle/Circle - Separated circles",
                  hits.Count = 0)

            hits = GetSupportingCircleIntersections(
                0, 0, 5, 1, 0, 2)

            check("Circle/Circle - Contained circle",
                  hits.Count = 0)

            hits = GetSupportingCircleIntersections(
                0, 0, 5, 0, 0, 2)

            check("Circle/Circle - Concentric circles",
                  hits.Count = 0)

            hits = GetSupportingCircleIntersections(
                0, 0, 5, 0, 0, 5)

            check("Circle/Circle - Coincident circles",
                  hits.Count = 0)

            hits = GetSupportingCircleIntersections(
                6, 0, 5, 0, 0, 5)

            check("Circle/Circle - Reversed input order",
                  hits.Count = 2 AndAlso
                  containsPoint(hits, 3, -4) AndAlso
                  containsPoint(hits, 3, 4))

            hits = GetSupportingCircleIntersections(
                0, 0, 0, 6, 0, 5)

            check("Circle/Circle - Zero radius rejected",
                  hits.Count = 0)

            hits = GetSupportingCircleIntersections(
                0, 0, 5, 6, 0, -5)

            check("Circle/Circle - Negative radius rejected",
                  hits.Count = 0)

            hits = GetSupportingCircleIntersections(
                0, 0, 5, Double.PositiveInfinity, 0, 5)

            check("Circle/Circle - Invalid coordinate rejected",
                  hits.Count = 0)

            hits = GetSupportingCircleIntersections(
                0, 0, 5, 10.0000001, 0, 5)

            check("Circle/Circle - Near tangent outside rejected",
                  hits.Count = 0)

            hits = GetSupportingCircleIntersections(
                1000000, 1000000, 5,
                1000006, 1000000, 5)

            check("Circle/Circle - Translated coordinates",
                  hits.Count = 2 AndAlso
                  containsPoint(hits, 1000003, 999996) AndAlso
                  containsPoint(hits, 1000003, 1000004))

            Debug.WriteLine("------------------------------------")
            Debug.WriteLine($"Passed: {passed}")
            Debug.WriteLine($"Failed: {failed}")
            Debug.WriteLine("====================================")

        End Sub

        Public Shared Sub TestTrimExtendLineEndpoint()

            Debug.WriteLine(
        "===== TRIM EXTEND LINE ENDPOINT TEST =====")

            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Dim check As Action(Of String, Boolean) =
        Sub(description, success)

            If success Then
                passed += 1
            Else
                failed += 1
            End If

            Debug.WriteLine(
                $"{If(success, "PASS", "FAIL")} | {description}")

        End Sub

            '========================================
            ' HORIZONTAL LINE
            '========================================

            check("Horizontal - Trim start",
          CanTrimExtendLineEndpoint(
              0, 0, 10, 0, 3, 0, True))

            check("Horizontal - Trim end",
          CanTrimExtendLineEndpoint(
              0, 0, 10, 0, 7, 0, False))

            check("Horizontal - Extend start",
          CanTrimExtendLineEndpoint(
              0, 0, 10, 0, -5, 0, True))

            check("Horizontal - Extend end",
          CanTrimExtendLineEndpoint(
              0, 0, 10, 0, 15, 0, False))

            '========================================
            ' VERTICAL LINE
            '========================================

            check("Vertical - Trim start",
          CanTrimExtendLineEndpoint(
              0, 0, 0, 10, 0, 3, True))

            check("Vertical - Trim end",
          CanTrimExtendLineEndpoint(
              0, 0, 0, 10, 0, 7, False))

            check("Vertical - Extend start",
          CanTrimExtendLineEndpoint(
              0, 0, 0, 10, 0, -5, True))

            check("Vertical - Extend end",
          CanTrimExtendLineEndpoint(
              0, 0, 0, 10, 0, 15, False))

            '========================================
            ' ANGLED LINE
            '========================================

            check("Angled - Trim start",
          CanTrimExtendLineEndpoint(
              0, 0, 10, 10, 3, 3, True))

            check("Angled - Trim end",
          CanTrimExtendLineEndpoint(
              0, 0, 10, 10, 7, 7, False))

            check("Angled - Extend start",
          CanTrimExtendLineEndpoint(
              0, 0, 10, 10, -5, -5, True))

            check("Angled - Extend end",
          CanTrimExtendLineEndpoint(
              0, 0, 10, 10, 15, 15, False))

            '========================================
            ' REVERSED LINE
            '========================================

            check("Reversed - Trim start",
          CanTrimExtendLineEndpoint(
              10, 0, 0, 0, 7, 0, True))

            check("Reversed - Trim end",
          CanTrimExtendLineEndpoint(
              10, 0, 0, 0, 3, 0, False))

            check("Reversed - Extend start",
          CanTrimExtendLineEndpoint(
              10, 0, 0, 0, 15, 0, True))

            check("Reversed - Extend end",
          CanTrimExtendLineEndpoint(
              10, 0, 0, 0, -5, 0, False))

            '========================================
            ' INVALID SOLUTIONS
            '========================================

            check("Collapse start rejected",
          Not CanTrimExtendLineEndpoint(
              0, 0, 10, 0, 10, 0, True))

            check("Collapse end rejected",
          Not CanTrimExtendLineEndpoint(
              0, 0, 10, 0, 0, 0, False))

            check("Reverse start rejected",
          Not CanTrimExtendLineEndpoint(
              0, 0, 10, 0, 15, 0, True))

            check("Reverse end rejected",
          Not CanTrimExtendLineEndpoint(
              0, 0, 10, 0, -5, 0, False))

            check("Start angle change rejected",
          Not CanTrimExtendLineEndpoint(
              0, 0, 10, 0, 3, 1, True))

            check("End angle change rejected",
          Not CanTrimExtendLineEndpoint(
              0, 0, 10, 0, 7, 1, False))

            check("Original zero-length line rejected",
          Not CanTrimExtendLineEndpoint(
              0, 0, 0, 0, 10, 0, False))

            check("NaN coordinate rejected",
          Not CanTrimExtendLineEndpoint(
              0, 0, 10, 0, Double.NaN, 0, False))

            check("Infinite coordinate rejected",
          Not CanTrimExtendLineEndpoint(
              0, 0, 10, 0,
              Double.PositiveInfinity, 0, False))

            '========================================
            ' ADDITIONAL VALID SOLUTIONS
            '========================================

            check("Large extension permitted",
          CanTrimExtendLineEndpoint(
              0, 0, 10, 0, 10000, 0, False))

            check("Translated coordinates preserved",
          CanTrimExtendLineEndpoint(
              1000000, 1000000,
              1000010, 1000010,
              1000020, 1000020, False))

            check("Unchanged start geometrically valid",
          CanTrimExtendLineEndpoint(
              0, 0, 10, 0, 0, 0, True))

            check("Unchanged end geometrically valid",
          CanTrimExtendLineEndpoint(
              0, 0, 10, 0, 10, 0, False))

            Debug.WriteLine("------------------------------------")
            Debug.WriteLine($"Passed: {passed}")
            Debug.WriteLine($"Failed: {failed}")
            Debug.WriteLine("====================================")

        End Sub

        Public Shared Sub TestTrimExtendArcEndpoint()

            Debug.WriteLine(
        "===== TRIM EXTEND ARC ENDPOINT TEST =====")

            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Const tolerance As Double = 0.000000001

            Dim rad As Double = Math.PI / 180.0

            Dim check As Action(Of String, Boolean) =
        Sub(description, success)

            If success Then
                passed += 1
            Else
                failed += 1
            End If

            Debug.WriteLine(
                $"{If(success, "PASS", "FAIL")} | {description}")

        End Sub

            Dim checkArc As Action(
        Of String, Double, Double, Boolean,
        Double, Boolean, Double) =
        Sub(description, startDeg, endDeg,
            clockwise, targetDeg, moveStart,
            expectedSweepDeg)

            Dim proposedAngle As Double

            Dim targetX As Double =
                5.0 * Math.Cos(targetDeg * rad)

            Dim targetY As Double =
                5.0 * Math.Sin(targetDeg * rad)

            Dim success As Boolean =
                TryGetTrimExtendArcEndpointAngle(
                    0, 0, 5,
                    startDeg * rad,
                    endDeg * rad,
                    clockwise,
                    targetX, targetY,
                    moveStart,
                    proposedAngle)

            If success Then

                Dim actualSweep As Double =
                    GetDirectedArcSweep(
                        If(moveStart,
                           proposedAngle,
                           startDeg * rad),
                        If(moveStart,
                           endDeg * rad,
                           proposedAngle),
                        clockwise)

                Dim actualX As Double =
                    5.0 * Math.Cos(proposedAngle)

                Dim actualY As Double =
                    5.0 * Math.Sin(proposedAngle)

                success =
                    Math.Abs(actualSweep -
                             expectedSweepDeg * rad) <= tolerance AndAlso
                    Math.Abs(actualX - targetX) <= tolerance AndAlso
                    Math.Abs(actualY - targetY) <= tolerance

            End If

            check(description, success)

        End Sub

            '========================================
            ' COUNTERCLOCKWISE ARCS
            '========================================

            checkArc("CCW - Trim start",
             0, 90, False, 30, True, 60)

            checkArc("CCW - Trim end",
             0, 90, False, 60, False, 60)

            checkArc("CCW - Extend start",
             0, 90, False, -45, True, 135)

            checkArc("CCW - Extend end",
             0, 90, False, 135, False, 135)

            checkArc("CCW - Extend start beyond 180",
             0, 90, False, -180, True, 270)

            checkArc("CCW - Extend end beyond 180",
             0, 90, False, 270, False, 270)

            '========================================
            ' CLOCKWISE ARCS
            '========================================

            checkArc("CW - Trim start",
             90, 0, True, 60, True, 60)

            checkArc("CW - Trim end",
             90, 0, True, 30, False, 60)

            checkArc("CW - Extend start",
             90, 0, True, 135, True, 135)

            checkArc("CW - Extend end",
             90, 0, True, -45, False, 135)

            checkArc("CW - Extend start beyond 180",
             90, 0, True, 270, True, 270)

            checkArc("CW - Extend end beyond 180",
             90, 0, True, -180, False, 270)

            '========================================
            ' ZERO-DEGREE CROSSINGS
            '========================================

            checkArc("CCW - Wraparound trim start",
             350, 30, False, 10, True, 20)

            checkArc("CCW - Wraparound extend end",
             350, 30, False, 60, False, 70)

            checkArc("CW - Wraparound trim start",
             30, 350, True, 10, True, 20)

            checkArc("CW - Wraparound extend end",
             30, 350, True, 320, False, 70)

            '========================================
            ' EXISTING ANGLE REPRESENTATIONS
            '========================================

            checkArc("CCW - Negative start angle",
             -30, 60, False, -60, True, 120)

            checkArc("CW - Negative end angle",
             60, -30, True, -60, False, 120)

            checkArc("CCW - Angles above 360",
             360, 450, False, 480, False, 120)

            checkArc("CW - Angles above 360",
             450, 360, True, 480, True, 120)

            checkArc("CCW - Unchanged start",
             0, 90, False, 0, True, 90)

            checkArc("CCW - Unchanged end",
             0, 90, False, 90, False, 90)

            '========================================
            ' INVALID SOLUTIONS
            '========================================

            Dim angle As Double

            check("CCW - Collapse start rejected",
          Not TryGetTrimExtendArcEndpointAngle(
              0, 0, 5, 0, Math.PI / 2,
              False, 0, 5, True, angle))

            check("CCW - Collapse end rejected",
          Not TryGetTrimExtendArcEndpointAngle(
              0, 0, 5, 0, Math.PI / 2,
              False, 5, 0, False, angle))

            check("CW - Collapse start rejected",
          Not TryGetTrimExtendArcEndpointAngle(
              0, 0, 5, Math.PI / 2, 0,
              True, 5, 0, True, angle))

            check("CW - Collapse end rejected",
          Not TryGetTrimExtendArcEndpointAngle(
              0, 0, 5, Math.PI / 2, 0,
              True, 0, 5, False, angle))

            check("Target outside supporting circle rejected",
          Not TryGetTrimExtendArcEndpointAngle(
              0, 0, 5, 0, Math.PI / 2,
              False, 6, 0, False, angle))

            check("Target inside supporting circle rejected",
          Not TryGetTrimExtendArcEndpointAngle(
              0, 0, 5, 0, Math.PI / 2,
              False, 4, 0, False, angle))

            check("Target at center rejected",
          Not TryGetTrimExtendArcEndpointAngle(
              0, 0, 5, 0, Math.PI / 2,
              False, 0, 0, False, angle))

            check("Zero radius rejected",
          Not TryGetTrimExtendArcEndpointAngle(
              0, 0, 0, 0, Math.PI / 2,
              False, 0, 5, False, angle))

            check("Negative radius rejected",
          Not TryGetTrimExtendArcEndpointAngle(
              0, 0, -5, 0, Math.PI / 2,
              False, 0, 5, False, angle))

            check("Original zero-sweep arc rejected",
          Not TryGetTrimExtendArcEndpointAngle(
              0, 0, 5, 0, 0,
              False, 0, 5, False, angle))

            check("Original full-circle arc rejected",
          Not TryGetTrimExtendArcEndpointAngle(
              0, 0, 5, 0, 2 * Math.PI,
              False, 0, 5, False, angle))

            check("NaN coordinate rejected",
          Not TryGetTrimExtendArcEndpointAngle(
              0, 0, 5, 0, Math.PI / 2,
              False, Double.NaN, 5, False, angle))

            check("Infinite coordinate rejected",
          Not TryGetTrimExtendArcEndpointAngle(
              0, 0, 5, 0, Math.PI / 2,
              False, Double.PositiveInfinity,
              5, False, angle))

            '========================================
            ' TRANSLATED GEOMETRY
            '========================================

            Dim translatedSuccess As Boolean =
        TryGetTrimExtendArcEndpointAngle(
            1000000, 1000000, 5,
            0, Math.PI / 2,
            False,
            999995, 1000000,
            False, angle)

            check("Translated arc - Extend end",
          translatedSuccess AndAlso
          Math.Abs(angle - Math.PI) <= tolerance)

            Debug.WriteLine("------------------------------------")
            Debug.WriteLine($"Passed: {passed}")
            Debug.WriteLine($"Failed: {failed}")
            Debug.WriteLine("====================================")

        End Sub

        Public Shared Sub TestTrimExtendLineSolutions()

            Debug.WriteLine(
        "===== TRIM EXTEND LINE SOLUTIONS TEST =====")

            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Const tolerance As Double = 0.000000001

            Dim check As Action(Of String, Boolean) =
        Sub(description, success)

            If success Then
                passed += 1
            Else
                failed += 1
            End If

            Debug.WriteLine(
                $"{If(success, "PASS", "FAIL")} | {description}")

        End Sub

            Dim solutions As List(
        Of (StartX As Double,
            StartY As Double,
            EndX As Double,
            EndY As Double))

            Dim hits As New List(Of (X As Double, Y As Double))

            '========================================
            ' NO INTERSECTIONS
            '========================================

            solutions =
        GetTrimExtendLineSolutions(
            0, 0, 10, 0, Nothing)

            check("Missing intersections - One solution",
          solutions.Count = 1)

            solutions =
        GetTrimExtendLineSolutions(
            0, 0, 10, 0, hits)

            check("Empty intersections - One solution",
          solutions.Count = 1)

            '========================================
            ' SINGLE INTERIOR INTERSECTION
            '========================================

            hits.Clear()
            hits.Add((4.0, 0.0))

            solutions =
        GetTrimExtendLineSolutions(
            0, 0, 10, 0, hits)

            check("Interior intersection - Three solutions",
          solutions.Count = 3)

            check("Original geometry is first solution",
          solutions.Count >= 1 AndAlso
          solutions(0).StartX = 0 AndAlso
          solutions(0).StartY = 0 AndAlso
          solutions(0).EndX = 10 AndAlso
          solutions(0).EndY = 0)

            check("Trim start coordinates",
          solutions.Count >= 2 AndAlso
          solutions(1).StartX = 4 AndAlso
          solutions(1).StartY = 0 AndAlso
          solutions(1).EndX = 10 AndAlso
          solutions(1).EndY = 0)

            check("Trim end coordinates",
          solutions.Count >= 3 AndAlso
          solutions(2).StartX = 0 AndAlso
          solutions(2).StartY = 0 AndAlso
          solutions(2).EndX = 4 AndAlso
          solutions(2).EndY = 0)

            '========================================
            ' EXTERIOR INTERSECTIONS
            '========================================

            hits.Clear()
            hits.Add((-5.0, 0.0))

            solutions =
        GetTrimExtendLineSolutions(
            0, 0, 10, 0, hits)

            check("Exterior before start - Two solutions",
          solutions.Count = 2)

            check("Extend start coordinates",
          solutions.Count >= 2 AndAlso
          solutions(1).StartX = -5 AndAlso
          solutions(1).EndX = 10)

            hits.Clear()
            hits.Add((15.0, 0.0))

            solutions =
        GetTrimExtendLineSolutions(
            0, 0, 10, 0, hits)

            check("Exterior beyond end - Two solutions",
          solutions.Count = 2)

            check("Extend end coordinates",
          solutions.Count >= 2 AndAlso
          solutions(1).StartX = 0 AndAlso
          solutions(1).EndX = 15)

            '========================================
            ' EXISTING ENDPOINTS
            '========================================

            hits.Clear()
            hits.Add((0.0, 0.0))

            solutions =
        GetTrimExtendLineSolutions(
            0, 0, 10, 0, hits)

            check("Existing start - No duplicate or collapse",
          solutions.Count = 1)

            hits.Clear()
            hits.Add((10.0, 0.0))

            solutions =
        GetTrimExtendLineSolutions(
            0, 0, 10, 0, hits)

            check("Existing end - No duplicate or collapse",
          solutions.Count = 1)

            '========================================
            ' TWO INTERIOR INTERSECTIONS
            '========================================

            hits.Clear()
            hits.Add((3.0, 0.0))
            hits.Add((7.0, 0.0))

            solutions =
        GetTrimExtendLineSolutions(
            0, 0, 10, 0, hits)

            check("Two interior intersections - Five solutions",
          solutions.Count = 5)

            check("First intersection - Trim start",
          solutions.Count >= 2 AndAlso
          solutions(1).StartX = 3 AndAlso
          solutions(1).EndX = 10)

            check("First intersection - Trim end",
          solutions.Count >= 3 AndAlso
          solutions(2).StartX = 0 AndAlso
          solutions(2).EndX = 3)

            check("Second intersection - Trim start",
          solutions.Count >= 4 AndAlso
          solutions(3).StartX = 7 AndAlso
          solutions(3).EndX = 10)

            check("Second intersection - Trim end",
          solutions.Count >= 5 AndAlso
          solutions(4).StartX = 0 AndAlso
          solutions(4).EndX = 7)

            check("All solutions retain an original endpoint",
          solutions.All(
              Function(s)
                  Return (s.StartX = 0 AndAlso
                          s.StartY = 0) OrElse
                         (s.EndX = 10 AndAlso
                          s.EndY = 0)
              End Function))

            '========================================
            ' DUPLICATE INTERSECTIONS
            '========================================

            hits.Clear()
            hits.Add((4.0, 0.0))
            hits.Add((4.0, 0.0))
            hits.Add((4.0 + tolerance / 2.0, 0.0))

            solutions =
        GetTrimExtendLineSolutions(
            0, 0, 10, 0, hits)

            check("Duplicate intersections eliminated",
          solutions.Count = 3)

            '========================================
            ' INVALID INTERSECTIONS
            '========================================

            hits.Clear()
            hits.Add((4.0, 1.0))
            hits.Add((Double.NaN, 0.0))
            hits.Add((Double.PositiveInfinity, 0.0))

            solutions =
        GetTrimExtendLineSolutions(
            0, 0, 10, 0, hits)

            check("Invalid intersections rejected",
          solutions.Count = 1)

            hits.Add((4.0, 0.0))

            solutions =
        GetTrimExtendLineSolutions(
            0, 0, 10, 0, hits)

            check("Valid intersection survives invalid candidates",
          solutions.Count = 3)

            '========================================
            ' REVERSED LINE
            '========================================

            hits.Clear()
            hits.Add((4.0, 0.0))

            solutions =
        GetTrimExtendLineSolutions(
            10, 0, 0, 0, hits)

            check("Reversed line - Three solutions",
          solutions.Count = 3)

            check("Reversed line - Direction preserved",
          solutions.All(
              Function(s) s.StartX > s.EndX))

            '========================================
            ' VERTICAL LINE
            '========================================

            hits.Clear()
            hits.Add((0.0, 4.0))

            solutions =
        GetTrimExtendLineSolutions(
            0, 0, 0, 10, hits)

            check("Vertical line - Three solutions",
          solutions.Count = 3)

            check("Vertical line - Direction preserved",
          solutions.All(
              Function(s)
                  Return s.StartX = 0 AndAlso
                         s.EndX = 0 AndAlso
                         s.EndY > s.StartY
              End Function))

            '========================================
            ' TRANSLATED GEOMETRY
            '========================================

            hits.Clear()
            hits.Add((1000004.0, 1000004.0))

            solutions =
        GetTrimExtendLineSolutions(
            1000000, 1000000,
            1000010, 1000010,
            hits)

            check("Translated line - Three solutions",
          solutions.Count = 3)

            check("Translated line - Precision preserved",
          solutions.Count >= 3 AndAlso
          solutions(1).StartX = 1000004 AndAlso
          solutions(1).StartY = 1000004 AndAlso
          solutions(2).EndX = 1000004 AndAlso
          solutions(2).EndY = 1000004)

            Debug.WriteLine("------------------------------------")
            Debug.WriteLine($"Passed: {passed}")
            Debug.WriteLine($"Failed: {failed}")
            Debug.WriteLine("====================================")

        End Sub

        Public Shared Sub TestTrimExtendArcSolutions()

            Debug.WriteLine(
        "===== TRIM EXTEND ARC SOLUTIONS TEST =====")

            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Const tolerance As Double = 0.000000001

            Dim rad As Double = Math.PI / 180.0

            Dim check As Action(Of String, Boolean) =
        Sub(description, success)

            If success Then
                passed += 1
            Else
                failed += 1
            End If

            Debug.WriteLine(
                $"{If(success, "PASS", "FAIL")} | {description}")

        End Sub

            Dim pointAt As Func(
        Of Double, (X As Double, Y As Double)) =
        Function(degrees)
            Return (5.0 * Math.Cos(degrees * rad),
                    5.0 * Math.Sin(degrees * rad))
        End Function

            Dim solutions As List(
        Of (StartAngle As Double,
            EndAngle As Double))

            Dim hits As New List(Of (X As Double, Y As Double))

            '========================================
            ' NO INTERSECTIONS
            '========================================

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 0, 90 * rad,
            False, Nothing)

            check("Missing intersections - One solution",
          solutions.Count = 1)

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 0, 90 * rad,
            False, hits)

            check("Empty intersections - One solution",
          solutions.Count = 1)

            '========================================
            ' CCW INTERIOR INTERSECTION
            '========================================

            hits.Clear()
            hits.Add(pointAt(30))

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 0, 90 * rad,
            False, hits)

            check("CCW interior - Three solutions",
          solutions.Count = 3)

            check("Original arc is first solution",
          solutions.Count >= 1 AndAlso
          solutions(0).StartAngle = 0 AndAlso
          solutions(0).EndAngle = 90 * rad)

            check("CCW trim start",
          solutions.Count >= 2 AndAlso
          Math.Abs(solutions(1).StartAngle -
                   30 * rad) <= tolerance AndAlso
          solutions(1).EndAngle = 90 * rad)

            check("CCW trim end",
          solutions.Count >= 3 AndAlso
          solutions(2).StartAngle = 0 AndAlso
          Math.Abs(solutions(2).EndAngle -
                   30 * rad) <= tolerance)

            '========================================
            ' CW INTERIOR INTERSECTION
            '========================================

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 90 * rad, 0,
            True, hits)

            check("CW interior - Three solutions",
          solutions.Count = 3)

            check("CW trim start",
          solutions.Count >= 2 AndAlso
          Math.Abs(solutions(1).StartAngle -
                   30 * rad) <= tolerance AndAlso
          solutions(1).EndAngle = 0)

            check("CW trim end",
          solutions.Count >= 3 AndAlso
          solutions(2).StartAngle = 90 * rad AndAlso
          Math.Abs(solutions(2).EndAngle -
                   30 * rad) <= tolerance)

            '========================================
            ' EXTERIOR INTERSECTION
            '========================================

            hits.Clear()
            hits.Add(pointAt(180))

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 0, 90 * rad,
            False, hits)

            check("CCW exterior - Three solutions",
          solutions.Count = 3)

            check("CCW exterior - Start extension sweep",
          solutions.Count >= 2 AndAlso
          Math.Abs(
              GetDirectedArcSweep(
                  solutions(1).StartAngle,
                  solutions(1).EndAngle,
                  False) - 270 * rad) <= tolerance)

            check("CCW exterior - End extension sweep",
          solutions.Count >= 3 AndAlso
          Math.Abs(
              GetDirectedArcSweep(
                  solutions(2).StartAngle,
                  solutions(2).EndAngle,
                  False) - 180 * rad) <= tolerance)

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 90 * rad, 0,
            True, hits)

            check("CW exterior - Three solutions",
          solutions.Count = 3)

            check("CW exterior - Start extension sweep",
          solutions.Count >= 2 AndAlso
          Math.Abs(
              GetDirectedArcSweep(
                  solutions(1).StartAngle,
                  solutions(1).EndAngle,
                  True) - 180 * rad) <= tolerance)

            check("CW exterior - End extension sweep",
          solutions.Count >= 3 AndAlso
          Math.Abs(
              GetDirectedArcSweep(
                  solutions(2).StartAngle,
                  solutions(2).EndAngle,
                  True) - 270 * rad) <= tolerance)

            '========================================
            ' EXISTING ENDPOINTS
            '========================================

            hits.Clear()
            hits.Add(pointAt(0))

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 0, 90 * rad,
            False, hits)

            check("Existing start - One solution",
          solutions.Count = 1)

            hits.Clear()
            hits.Add(pointAt(90))

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 0, 90 * rad,
            False, hits)

            check("Existing end - One solution",
          solutions.Count = 1)

            '========================================
            ' TWO INTERSECTIONS
            '========================================

            hits.Clear()
            hits.Add(pointAt(30))
            hits.Add(pointAt(60))

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 0, 90 * rad,
            False, hits)

            check("Two intersections - Five solutions",
          solutions.Count = 5)

            check("First intersection - Trim start",
          solutions.Count >= 2 AndAlso
          Math.Abs(solutions(1).StartAngle -
                   30 * rad) <= tolerance)

            check("First intersection - Trim end",
          solutions.Count >= 3 AndAlso
          Math.Abs(solutions(2).EndAngle -
                   30 * rad) <= tolerance)

            check("Second intersection - Trim start",
          solutions.Count >= 4 AndAlso
          Math.Abs(solutions(3).StartAngle -
                   60 * rad) <= tolerance)

            check("Second intersection - Trim end",
          solutions.Count >= 5 AndAlso
          Math.Abs(solutions(4).EndAngle -
                   60 * rad) <= tolerance)

            check("All solutions retain an original endpoint",
          solutions.All(
              Function(s)
                  Return s.StartAngle = 0 OrElse
                         s.EndAngle = 90 * rad
              End Function))

            '========================================
            ' DUPLICATE INTERSECTIONS
            '========================================

            hits.Clear()
            hits.Add(pointAt(30))
            hits.Add(pointAt(30))
            hits.Add(pointAt(390))
            hits.Add(pointAt(-330))

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 0, 90 * rad,
            False, hits)

            check("Equivalent angular intersections eliminated",
          solutions.Count = 3)

            '========================================
            ' ZERO-DEGREE CROSSINGS
            '========================================

            hits.Clear()
            hits.Add(pointAt(0))

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 350 * rad, 30 * rad,
            False, hits)

            check("CCW wraparound - Three solutions",
          solutions.Count = 3)

            check("CCW wraparound - Trim start sweep",
          solutions.Count >= 2 AndAlso
          Math.Abs(
              GetDirectedArcSweep(
                  solutions(1).StartAngle,
                  solutions(1).EndAngle,
                  False) - 30 * rad) <= tolerance)

            check("CCW wraparound - Trim end sweep",
          solutions.Count >= 3 AndAlso
          Math.Abs(
              GetDirectedArcSweep(
                  solutions(2).StartAngle,
                  solutions(2).EndAngle,
                  False) - 10 * rad) <= tolerance)

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 30 * rad, 350 * rad,
            True, hits)

            check("CW wraparound - Three solutions",
          solutions.Count = 3)

            check("CW wraparound - Trim start sweep",
          solutions.Count >= 2 AndAlso
          Math.Abs(
              GetDirectedArcSweep(
                  solutions(1).StartAngle,
                  solutions(1).EndAngle,
                  True) - 10 * rad) <= tolerance)

            check("CW wraparound - Trim end sweep",
          solutions.Count >= 3 AndAlso
          Math.Abs(
              GetDirectedArcSweep(
                  solutions(2).StartAngle,
                  solutions(2).EndAngle,
                  True) - 30 * rad) <= tolerance)

            '========================================
            ' INVALID INTERSECTIONS
            '========================================

            hits.Clear()
            hits.Add((6.0, 0.0))
            hits.Add((4.0, 0.0))
            hits.Add((0.0, 0.0))
            hits.Add((Double.NaN, 0.0))
            hits.Add((Double.PositiveInfinity, 0.0))

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 0, 90 * rad,
            False, hits)

            check("Invalid intersections rejected",
          solutions.Count = 1)

            hits.Add(pointAt(45))

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 0, 90 * rad,
            False, hits)

            check("Valid intersection survives invalid candidates",
          solutions.Count = 3)

            '========================================
            ' SHIFTED ANGLE REPRESENTATION
            '========================================

            hits.Clear()
            hits.Add(pointAt(0))

            solutions =
        GetTrimExtendArcSolutions(
            0, 0, 5, 360 * rad, 450 * rad,
            False, hits)

            check("Shifted original endpoint - One solution",
          solutions.Count = 1)

            check("Original angle representation preserved",
          solutions.Count >= 1 AndAlso
          solutions(0).StartAngle = 360 * rad AndAlso
          solutions(0).EndAngle = 450 * rad)

            '========================================
            ' TRANSLATED GEOMETRY
            '========================================

            hits.Clear()
            hits.Add((999995.0, 1000000.0))

            solutions =
        GetTrimExtendArcSolutions(
            1000000, 1000000, 5,
            0, 90 * rad,
            False, hits)

            check("Translated arc - Three solutions",
          solutions.Count = 3)

            check("Translated arc - Start extension sweep",
          solutions.Count >= 2 AndAlso
          Math.Abs(
              GetDirectedArcSweep(
                  solutions(1).StartAngle,
                  solutions(1).EndAngle,
                  False) - 270 * rad) <= tolerance)

            check("Translated arc - End extension sweep",
          solutions.Count >= 3 AndAlso
          Math.Abs(
              GetDirectedArcSweep(
                  solutions(2).StartAngle,
                  solutions(2).EndAngle,
                  False) - 180 * rad) <= tolerance)

            Debug.WriteLine("------------------------------------")
            Debug.WriteLine($"Passed: {passed}")
            Debug.WriteLine($"Failed: {failed}")
            Debug.WriteLine("====================================")

        End Sub

        Public Shared Function CanTrimExtendLineEndpoint(
    startX As Double,
    startY As Double,
    endX As Double,
    endY As Double,
    targetX As Double,
    targetY As Double,
    moveStart As Boolean) As Boolean

            Const minimumLength As Double = 0.000000000001
            Const angularTolerance As Double = 0.000000000001

            Dim coordinates As Double() = {
                startX, startY,
                endX, endY,
                targetX, targetY
            }

            For Each value As Double In coordinates

                If Double.IsNaN(value) OrElse
                   Double.IsInfinity(value) Then

                    Return False

                End If

            Next

            ' Original line direction.
            Dim oldDX As Double = endX - startX
            Dim oldDY As Double = endY - startY

            Dim oldLength As Double =
                Math.Sqrt(oldDX * oldDX + oldDY * oldDY)

            If oldLength <= minimumLength OrElse
               Double.IsNaN(oldLength) OrElse
               Double.IsInfinity(oldLength) Then

                Return False

            End If

            ' Proposed line direction.
            Dim newDX As Double
            Dim newDY As Double

            If moveStart Then

                newDX = endX - targetX
                newDY = endY - targetY

            Else

                newDX = targetX - startX
                newDY = targetY - startY

            End If

            Dim newLength As Double =
                Math.Sqrt(newDX * newDX + newDY * newDY)

            ' Do not allow the line to collapse.
            If newLength <= minimumLength OrElse
               Double.IsNaN(newLength) OrElse
               Double.IsInfinity(newLength) Then

                Return False

            End If

            ' Normalize both direction vectors.
            Dim oldUX As Double = oldDX / oldLength
            Dim oldUY As Double = oldDY / oldLength

            Dim newUX As Double = newDX / newLength
            Dim newUY As Double = newDY / newLength

            Dim dot As Double =
                oldUX * newUX + oldUY * newUY

            Dim cross As Double =
                oldUX * newUY - oldUY * newUX

            ' Do not allow the line direction to reverse.
            If dot <= 0.0 Then
                Return False
            End If

            ' Preserve the original line angle.
            If Math.Abs(cross) > angularTolerance Then
                Return False
            End If

            Return True

        End Function

        Public Shared Function GetTrimExtendLineSolutions(
    startX As Double,
    startY As Double,
    endX As Double,
    endY As Double,
    intersections As IEnumerable(Of (X As Double, Y As Double))) _
    As List(Of (StartX As Double,
                StartY As Double,
                EndX As Double,
                EndY As Double))

            Const tolerance As Double = 0.000000001

            Dim solutions As New List(
        Of (StartX As Double,
            StartY As Double,
            EndX As Double,
            EndY As Double))

            ' Solution 1 is always the original geometry.
            solutions.Add((startX, startY, endX, endY))

            If intersections Is Nothing Then
                Return solutions
            End If

            For Each hit In intersections

                '====================================
                ' MOVE START ENDPOINT
                '====================================

                If CanTrimExtendLineEndpoint(
            startX, startY,
            endX, endY,
            hit.X, hit.Y,
            True) Then

                    Dim duplicate As Boolean =
                solutions.Any(
                    Function(s)
                        Return Math.Abs(s.StartX - hit.X) <= tolerance AndAlso
                               Math.Abs(s.StartY - hit.Y) <= tolerance AndAlso
                               Math.Abs(s.EndX - endX) <= tolerance AndAlso
                               Math.Abs(s.EndY - endY) <= tolerance
                    End Function)

                    If Not duplicate Then

                        solutions.Add(
                    (hit.X, hit.Y, endX, endY))

                    End If

                End If

                '====================================
                ' MOVE END ENDPOINT
                '====================================

                If CanTrimExtendLineEndpoint(
            startX, startY,
            endX, endY,
            hit.X, hit.Y,
            False) Then

                    Dim duplicate As Boolean =
                solutions.Any(
                    Function(s)
                        Return Math.Abs(s.StartX - startX) <= tolerance AndAlso
                               Math.Abs(s.StartY - startY) <= tolerance AndAlso
                               Math.Abs(s.EndX - hit.X) <= tolerance AndAlso
                               Math.Abs(s.EndY - hit.Y) <= tolerance
                    End Function)

                    If Not duplicate Then

                        solutions.Add(
                    (startX, startY, hit.X, hit.Y))

                    End If

                End If

            Next

            Return solutions

        End Function

        Public Shared Function GetTrimExtendArcSolutions(
    centerX As Double,
    centerY As Double,
    radius As Double,
    startAngle As Double,
    endAngle As Double,
    isClockwise As Boolean,
    intersections As IEnumerable(Of (X As Double, Y As Double))) _
    As List(Of (StartAngle As Double,
                EndAngle As Double))

            Const tolerance As Double = 0.000000000001

            Dim solutions As New List(
        Of (StartAngle As Double,
            EndAngle As Double))

            ' Solution 1 is always the original geometry.
            solutions.Add((startAngle, endAngle))

            If intersections Is Nothing Then
                Return solutions
            End If

            Dim fullCircle As Double = 2.0 * Math.PI

            ' Compare geometrically equivalent angles.
            Dim sameAngle As Func(Of Double, Double, Boolean) =
        Function(a, b)

            Dim delta As Double =
                (a - b) Mod fullCircle

            If delta > Math.PI Then
                delta -= fullCircle
            ElseIf delta < -Math.PI Then
                delta += fullCircle
            End If

            Return Math.Abs(delta) <= tolerance

        End Function

            For Each hit In intersections

                Dim proposedAngle As Double

                '====================================
                ' MOVE START ENDPOINT
                '====================================

                If TryGetTrimExtendArcEndpointAngle(
            centerX, centerY,
            radius,
            startAngle, endAngle,
            isClockwise,
            hit.X, hit.Y,
            True,
            proposedAngle) Then

                    Dim duplicate As Boolean =
                solutions.Any(
                    Function(s)
                        Return sameAngle(
                            s.StartAngle, proposedAngle) AndAlso
                               sameAngle(
                            s.EndAngle, endAngle)
                    End Function)

                    If Not duplicate Then

                        solutions.Add(
                    (proposedAngle, endAngle))

                    End If

                End If

                '====================================
                ' MOVE END ENDPOINT
                '====================================

                If TryGetTrimExtendArcEndpointAngle(
            centerX, centerY,
            radius,
            startAngle, endAngle,
            isClockwise,
            hit.X, hit.Y,
            False,
            proposedAngle) Then

                    Dim duplicate As Boolean =
                solutions.Any(
                    Function(s)
                        Return sameAngle(
                            s.StartAngle, startAngle) AndAlso
                               sameAngle(
                            s.EndAngle, proposedAngle)
                    End Function)

                    If Not duplicate Then

                        solutions.Add(
                    (startAngle, proposedAngle))

                    End If

                End If

            Next

            Return solutions

        End Function


        Public Shared Function TryGetTrimExtendArcEndpointAngle(
    centerX As Double,
    centerY As Double,
    radius As Double,
    startAngle As Double,
    endAngle As Double,
    isClockwise As Boolean,
    targetX As Double,
    targetY As Double,
    moveStart As Boolean,
    ByRef proposedAngle As Double) As Boolean

            Const radialTolerance As Double = 0.000000001
            Const angularTolerance As Double = 0.000000000001

            Dim fullCircle As Double = 2.0 * Math.PI

            proposedAngle = Double.NaN

            Dim values As Double() = {
                centerX, centerY,
                radius,
                startAngle, endAngle,
                targetX, targetY
            }

            For Each value As Double In values

                If Double.IsNaN(value) OrElse
                   Double.IsInfinity(value) Then

                    Return False

                End If

            Next

            If radius <= 0.0 Then
                Return False
            End If

            ' Validate the original arc.
            Dim originalSweep As Double =
                GetDirectedArcSweep(
                    startAngle,
                    endAngle,
                    isClockwise)

            If Double.IsNaN(originalSweep) OrElse
               Double.IsInfinity(originalSweep) OrElse
               originalSweep <= angularTolerance OrElse
               originalSweep >= fullCircle - angularTolerance Then

                Return False

            End If

            ' Verify that the target lies on the supporting circle.
            Dim dx As Double = targetX - centerX
            Dim dy As Double = targetY - centerY

            Dim targetRadius As Double =
                Math.Sqrt(dx * dx + dy * dy)

            If Double.IsNaN(targetRadius) OrElse
               Double.IsInfinity(targetRadius) OrElse
               targetRadius <= 0.0 Then

                Return False

            End If

            If Math.Abs(targetRadius - radius) > radialTolerance Then
                Return False
            End If

            Dim targetAngle As Double = Math.Atan2(dy, dx)

            ' Preserve the stationary endpoint.
            Dim stationaryAngle As Double =
                If(moveStart, endAngle, startAngle)

            Dim normalizedStationary As Double =
                stationaryAngle Mod fullCircle

            Dim proposedSweep As Double

            If moveStart Then

                proposedSweep =
                    If(isClockwise,
                       targetAngle - normalizedStationary,
                       normalizedStationary - targetAngle)

            Else

                proposedSweep =
                    If(isClockwise,
                       normalizedStationary - targetAngle,
                       targetAngle - normalizedStationary)

            End If

            proposedSweep = proposedSweep Mod fullCircle

            If proposedSweep < 0.0 Then
                proposedSweep += fullCircle
            End If

            ' Reject collapsed arcs and full circles.
            If proposedSweep <= angularTolerance OrElse
               proposedSweep >= fullCircle - angularTolerance Then

                Return False

            End If

            ' Express the proposed angle relative to the
            ' original stationary endpoint.
            Dim candidateAngle As Double

            If moveStart Then

                candidateAngle =
                    If(isClockwise,
                       stationaryAngle + proposedSweep,
                       stationaryAngle - proposedSweep)

            Else

                candidateAngle =
                    If(isClockwise,
                       stationaryAngle - proposedSweep,
                       stationaryAngle + proposedSweep)

            End If

            ' Verify compatibility with our existing arc mathematics.
            Dim verifiedSweep As Double =
                GetDirectedArcSweep(
                    If(moveStart, candidateAngle, startAngle),
                    If(moveStart, endAngle, candidateAngle),
                    isClockwise)

            If Double.IsNaN(verifiedSweep) OrElse
               Double.IsInfinity(verifiedSweep) OrElse
               verifiedSweep <= angularTolerance OrElse
               verifiedSweep >= fullCircle - angularTolerance OrElse
               Math.Abs(verifiedSweep - proposedSweep) >
                   angularTolerance Then

                Return False

            End If

            proposedAngle = candidateAngle

            Return True

        End Function


    End Class







#End Region

End Namespace
