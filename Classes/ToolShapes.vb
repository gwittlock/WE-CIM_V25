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

		Public Const ConnectivityTolerance As Double = 0.000001R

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

				Const tolerance As Double = ConnectivityTolerance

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

		Public Shared Function PointsEqual(
	p1 As PointD,
	p2 As PointD,
	Optional tolerance As Double = ConnectivityTolerance) As Boolean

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

		Public Shared Function TryGetLineSplitPoint(
	startX As Double,
	startY As Double,
	endX As Double,
	endY As Double,
	distanceFromStart As Double,
	ByRef splitX As Double,
	ByRef splitY As Double) As Boolean

			splitX = 0.0
			splitY = 0.0

			Const tolerance As Double = 0.000000000001

			Dim dx As Double = endX - startX
			Dim dy As Double = endY - startY

			Dim length As Double =
				Math.Sqrt(dx * dx + dy * dy)

			' Reject invalid or degenerate geometry.
			If Double.IsNaN(length) OrElse
			   Double.IsInfinity(length) OrElse
			   length <= tolerance Then

				Return False

			End If

			' Reject invalid split distances.
			If Double.IsNaN(distanceFromStart) OrElse
			   Double.IsInfinity(distanceFromStart) Then

				Return False

			End If

			' Both resulting lines must have nonzero length.
			If distanceFromStart <= tolerance OrElse
			   length - distanceFromStart <= tolerance Then

				Return False

			End If

			Dim fraction As Double =
				distanceFromStart / length

			Dim candidateX As Double =
				startX + dx * fraction

			Dim candidateY As Double =
				startY + dy * fraction

			If Double.IsNaN(candidateX) OrElse
			   Double.IsInfinity(candidateX) OrElse
			   Double.IsNaN(candidateY) OrElse
			   Double.IsInfinity(candidateY) Then

				Return False

			End If

			' Reject a split that rounds to either endpoint.
			If (candidateX = startX AndAlso
				candidateY = startY) OrElse
			   (candidateX = endX AndAlso
				candidateY = endY) Then

				Return False

			End If

			splitX = candidateX
			splitY = candidateY

			Return True

		End Function

		Public Shared Function TryGetArcSplitPoint(
	centerX As Double,
	centerY As Double,
	radius As Double,
	startAngle As Double,
	endAngle As Double,
	isClockwise As Boolean,
	distanceFromStart As Double,
	ByRef splitX As Double,
	ByRef splitY As Double) As Boolean

			splitX = 0.0
			splitY = 0.0

			Const tolerance As Double = 0.000000000001

			' Validate the center and radius.
			If Double.IsNaN(centerX) OrElse
			   Double.IsInfinity(centerX) OrElse
			   Double.IsNaN(centerY) OrElse
			   Double.IsInfinity(centerY) OrElse
			   Double.IsNaN(radius) OrElse
			   Double.IsInfinity(radius) OrElse
			   radius <= 0.0 Then

				Return False

			End If

			' Determine the original directed sweep.
			Dim sweep As Double =
				GetDirectedArcSweep(
					startAngle,
					endAngle,
					isClockwise)

			If Double.IsNaN(sweep) OrElse
			   Double.IsInfinity(sweep) OrElse
			   sweep <= tolerance Then

				Return False

			End If

			Dim length As Double =
				radius * sweep

			If Double.IsNaN(length) OrElse
			   Double.IsInfinity(length) OrElse
			   length <= tolerance Then

				Return False

			End If

			' Validate the requested distance.
			If Double.IsNaN(distanceFromStart) OrElse
			   Double.IsInfinity(distanceFromStart) Then

				Return False

			End If

			If distanceFromStart <= tolerance OrElse
			   length - distanceFromStart <= tolerance Then

				Return False

			End If

			' Convert linear travel into angular travel.
			Dim angularDistance As Double =
				distanceFromStart / radius

			If angularDistance <= tolerance OrElse
			   sweep - angularDistance <= tolerance Then

				Return False

			End If

			Dim direction As Double =
				If(isClockwise, -1.0, 1.0)

			Dim splitAngle As Double =
				startAngle + direction * angularDistance

			Dim center As New PointD(centerX, centerY)

			Dim candidate As PointD =
				PointOnCircleD(
					center,
					radius,
					splitAngle)

			If Double.IsNaN(candidate.X) OrElse
			   Double.IsInfinity(candidate.X) OrElse
			   Double.IsNaN(candidate.Y) OrElse
			   Double.IsInfinity(candidate.Y) Then

				Return False

			End If

			Dim originalStart As PointD =
				PointOnCircleD(center, radius, startAngle)

			Dim originalEnd As PointD =
				PointOnCircleD(center, radius, endAngle)

			' Reject a split that rounds to either endpoint.
			If (candidate.X = originalStart.X AndAlso
				candidate.Y = originalStart.Y) OrElse
			   (candidate.X = originalEnd.X AndAlso
				candidate.Y = originalEnd.Y) Then

				Return False

			End If

			splitX = candidate.X
			splitY = candidate.Y

			Return True

		End Function

		Public Shared Sub TestLineSplitPoint()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Const tolerance As Double = 0.000000001

			Dim check As Action(Of String,
								   Double, Double,
								   Double, Double,
								   Double, Boolean,
								   Double, Double) =
				Sub(description,
					sx, sy, ex, ey,
					distance, expected,
					expectedX, expectedY)

					Dim x As Double
					Dim y As Double

					Dim actual As Boolean =
						TryGetLineSplitPoint(
							sx, sy,
							ex, ey,
							distance,
							x, y)

					Dim success As Boolean =
						actual = expected

					If success Then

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
						$"Valid={actual} | " &
						$"X={x:F6} | Y={y:F6}")

				End Sub

			Debug.WriteLine("")
			Debug.WriteLine("===== LINE SPLIT POINT TESTS =====")

			' Horizontal lines.
			check("Horizontal midpoint",
				  0, 0, 10, 0, 5, True, 5, 0)

			check("Horizontal from start",
				  0, 0, 10, 0, 2, True, 2, 0)

			check("Horizontal from end",
				  0, 0, 10, 0, 8, True, 8, 0)

			check("Reversed horizontal",
				  10, 0, 0, 0, 2, True, 8, 0)

			' Vertical lines.
			check("Vertical midpoint",
				  2, 0, 2, 10, 5, True, 2, 5)

			check("Reversed vertical",
				  2, 10, 2, 0, 3, True, 2, 7)

			' Diagonal lines.
			check("Diagonal midpoint",
				  0, 0, 6, 8, 5, True, 3, 4)

			check("Diagonal from start",
				  0, 0, 6, 8, 2.5, True, 1.5, 2)

			check("Reversed diagonal",
				  6, 8, 0, 0, 2.5, True, 4.5, 6)

			check("Negative coordinates",
				  -6, -8, 0, 0, 5, True, -3, -4)

			check("Translated diagonal",
				  10, 20, 16, 28, 5, True, 13, 24)

			' Invalid distances.
			check("Zero distance",
				  0, 0, 10, 0, 0, False, 0, 0)

			check("Negative distance",
				  0, 0, 10, 0, -1, False, 0, 0)

			check("Distance equals length",
				  0, 0, 10, 0, 10, False, 0, 0)

			check("Distance exceeds length",
				  0, 0, 10, 0, 11, False, 0, 0)

			' Degenerate geometry.
			check("Zero length line",
				  2, 2, 2, 2, 1, False, 0, 0)

			check("Near zero length line",
				  0, 0, 0.0000000000001, 0,
				  0.00000000000005, False, 0, 0)

			' Numerical endpoint protection.
			check("Too close to start",
				  0, 0, 10, 0,
				  0.0000000000001, False, 0, 0)

			check("Too close to end",
				  0, 0, 10, 0,
				  10.0 - 0.0000000000001, False, 0, 0)

			check("Valid short split",
				  0, 0, 10, 0,
				  0.000001, True, 0.000001, 0)

			' Invalid numerical values.
			check("NaN distance",
				  0, 0, 10, 0,
				  Double.NaN, False, 0, 0)

			check("Infinite distance",
				  0, 0, 10, 0,
				  Double.PositiveInfinity, False, 0, 0)

			check("NaN coordinate",
				  Double.NaN, 0, 10, 0,
				  5, False, 0, 0)

			check("Infinite coordinate",
				  0, 0, Double.PositiveInfinity, 0,
				  5, False, 0, 0)

			Debug.WriteLine("---------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("=================================")

		End Sub

		Public Shared Sub TestArcSplitPoint()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Const tolerance As Double = 0.000000001
			Const DegToRad As Double = Math.PI / 180.0
			Const TwoPi As Double = Math.PI * 2.0

			Dim check As Action(Of String,
								   Double, Double, Double,
								   Double, Double, Boolean,
								   Double, Boolean,
								   Double, Double) =
				Sub(description,
					cx, cy, radius,
					startDeg, endDeg, clockwise,
					distance, expected,
					expectedX, expectedY)

					Dim x As Double
					Dim y As Double

					Dim actual As Boolean =
						TryGetArcSplitPoint(
							cx, cy, radius,
							startDeg * DegToRad,
							endDeg * DegToRad,
							clockwise,
							distance,
							x, y)

					Dim success As Boolean =
						actual = expected

					If success Then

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
						$"Valid={actual} | " &
						$"X={x:F9} | Y={y:F9}")

				End Sub

			Debug.WriteLine("")
			Debug.WriteLine("===== ARC SPLIT POINT TESTS =====")

			Dim diagonal As Double = Math.Sqrt(2.0)

			'-----------------------------------------
			' Standard arcs.
			'-----------------------------------------

			check("CCW quarter arc midpoint",
				  0, 0, 2, 0, 90, False,
				  Math.PI / 2.0, True,
				  diagonal, diagonal)

			check("CW quarter arc midpoint",
				  0, 0, 2, 90, 0, True,
				  Math.PI / 2.0, True,
				  diagonal, diagonal)

			check("CCW semicircle midpoint",
				  0, 0, 2, 0, 180, False,
				  Math.PI, True, 0, 2)

			check("CW semicircle midpoint",
				  0, 0, 2, 0, 180, True,
				  Math.PI, True, 0, -2)

			'-----------------------------------------
			' Major arcs.
			'-----------------------------------------

			check("CCW major arc midpoint",
				  0, 0, 2, 90, 0, False,
				  1.5 * Math.PI, True,
				  -diagonal, -diagonal)

			check("CW major arc midpoint",
				  0, 0, 2, 0, 90, True,
				  1.5 * Math.PI, True,
				  -diagonal, -diagonal)

			'-----------------------------------------
			' Distance from Start and End.
			'-----------------------------------------

			check("CCW distance from start",
				  0, 0, 2, 0, 180, False,
				  Math.PI / 2.0, True,
				  diagonal, diagonal)

			check("CCW distance from end",
				  0, 0, 2, 0, 180, False,
				  1.5 * Math.PI, True,
				  -diagonal, diagonal)

			check("CW distance from start",
				  0, 0, 2, 0, 180, True,
				  Math.PI / 2.0, True,
				  diagonal, -diagonal)

			check("CW distance from end",
				  0, 0, 2, 0, 180, True,
				  1.5 * Math.PI, True,
				  -diagonal, -diagonal)

			'-----------------------------------------
			' Zero-degree crossings.
			'-----------------------------------------

			check("CCW wraparound midpoint",
				  0, 0, 2, 350, 10, False,
				  20 * DegToRad, True, 2, 0)

			check("CW wraparound midpoint",
				  0, 0, 2, 10, 350, True,
				  20 * DegToRad, True, 2, 0)

			check("CCW negative start angle",
				  0, 0, 2, -45, 45, False,
				  Math.PI / 2.0, True, 2, 0)

			check("CW negative end angle",
				  0, 0, 2, 45, -45, True,
				  Math.PI / 2.0, True, 2, 0)

			check("CCW angles above 360",
				  0, 0, 2, 360, 450, False,
				  Math.PI / 2.0, True,
				  diagonal, diagonal)

			'-----------------------------------------
			' Translated geometry.
			'-----------------------------------------

			check("Translated arc",
				  10, 20, 2, 0, 180, False,
				  Math.PI, True, 10, 22)

			check("Negative center coordinates",
				  -10, -20, 2, 0, 180, True,
				  Math.PI, True, -10, -22)

			'-----------------------------------------
			' Full circles.
			'-----------------------------------------

			check("CCW circle midpoint",
				  0, 0, 2, 0, 360, False,
				  TwoPi, True, -2, 0)

			check("CW circle midpoint",
				  0, 0, 2, 360, 0, True,
				  TwoPi, True, -2, 0)

			check("CCW circle from start",
				  0, 0, 2, 0, 360, False,
				  Math.PI, True, 0, 2)

			check("CW circle from start",
				  0, 0, 2, 360, 0, True,
				  Math.PI, True, 0, -2)

			check("CCW circle from end",
				  0, 0, 2, 0, 360, False,
				  3.0 * Math.PI, True, 0, -2)

			check("CW circle from end",
				  0, 0, 2, 360, 0, True,
				  3.0 * Math.PI, True, 0, 2)

			check("Shifted CCW circle midpoint",
				  0, 0, 2, 90, 450, False,
				  TwoPi, True, 0, -2)

			check("Shifted CW circle midpoint",
				  0, 0, 2, 450, 90, True,
				  TwoPi, True, 0, -2)

			'-----------------------------------------
			' Invalid distances.
			'-----------------------------------------

			check("Zero distance",
				  0, 0, 2, 0, 90, False,
				  0, False, 0, 0)

			check("Negative distance",
				  0, 0, 2, 0, 90, False,
				  -1, False, 0, 0)

			check("Distance equals arc length",
				  0, 0, 2, 0, 90, False,
				  Math.PI, False, 0, 0)

			check("Distance exceeds arc length",
				  0, 0, 2, 0, 90, False,
				  4, False, 0, 0)

			check("Distance equals circumference",
				  0, 0, 2, 0, 360, False,
				  4.0 * Math.PI, False, 0, 0)

			'-----------------------------------------
			' Degenerate geometry.
			'-----------------------------------------

			check("Zero radius",
				  0, 0, 0, 0, 90, False,
				  1, False, 0, 0)

			check("Negative radius",
				  0, 0, -2, 0, 90, False,
				  1, False, 0, 0)

			check("Zero CCW sweep",
				  0, 0, 2, 90, 90, False,
				  1, False, 0, 0)

			check("Zero CW sweep",
				  0, 0, 2, 90, 90, True,
				  1, False, 0, 0)

			'-----------------------------------------
			' Numerical endpoint protection.
			'-----------------------------------------

			check("Too close to arc start",
				  0, 0, 2, 0, 90, False,
				  0.0000000000001, False, 0, 0)

			check("Too close to arc end",
				  0, 0, 2, 0, 90, False,
				  Math.PI - 0.0000000000001,
				  False, 0, 0)

			check("Valid short arc split",
				  0, 0, 2, 0, 90, False,
				  0.000001, True,
				  2.0 * Math.Cos(0.0000005),
				  2.0 * Math.Sin(0.0000005))

			'-----------------------------------------
			' Invalid numerical values.
			'-----------------------------------------

			check("NaN distance",
				  0, 0, 2, 0, 90, False,
				  Double.NaN, False, 0, 0)

			check("Infinite distance",
				  0, 0, 2, 0, 90, False,
				  Double.PositiveInfinity, False, 0, 0)

			check("NaN radius",
				  0, 0, Double.NaN, 0, 90, False,
				  1, False, 0, 0)

			check("Infinite radius",
				  0, 0, Double.PositiveInfinity,
				  0, 90, False,
				  1, False, 0, 0)

			check("NaN center",
				  Double.NaN, 0, 2, 0, 90, False,
				  1, False, 0, 0)

			check("Infinite center",
				  0, Double.PositiveInfinity,
				  2, 0, 90, False,
				  1, False, 0, 0)

			check("NaN start angle",
				  0, 0, 2, Double.NaN, 90, False,
				  1, False, 0, 0)

			check("Infinite end angle",
				  0, 0, 2, 0,
				  Double.PositiveInfinity, False,
				  1, False, 0, 0)

			Debug.WriteLine("---------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("=================================")

		End Sub

		Public Shared Function TryGetLineNearPointSplit(
	startX As Double,
	startY As Double,
	endX As Double,
	endY As Double,
	nearX As Double,
	nearY As Double,
	ByRef splitX As Double,
	ByRef splitY As Double) As Boolean

			splitX = 0.0
			splitY = 0.0

			Const tolerance As Double = 0.000000000001

			' Validate the operator-entered Near Point.
			If Double.IsNaN(nearX) OrElse
			   Double.IsInfinity(nearX) OrElse
			   Double.IsNaN(nearY) OrElse
			   Double.IsInfinity(nearY) Then

				Return False

			End If

			' Calculate the original line direction.
			Dim dx As Double = endX - startX
			Dim dy As Double = endY - startY

			Dim length As Double =
				Math.Sqrt(dx * dx + dy * dy)

			' Reject invalid or degenerate geometry.
			If Double.IsNaN(length) OrElse
			   Double.IsInfinity(length) OrElse
			   length <= tolerance Then

				Return False

			End If

			' Normalize the original line direction.
			Dim ux As Double = dx / length
			Dim uy As Double = dy / length

			' Calculate the vector from the original
			' start point to the Near Point.
			Dim vx As Double = nearX - startX
			Dim vy As Double = nearY - startY

			' Project the Near Point onto the supporting line.
			Dim distanceFromStart As Double =
				vx * ux + vy * uy

			' Reuse the existing Split Point calculation
			' and its endpoint and numerical validation.
			Return TryGetLineSplitPoint(
				startX,
				startY,
				endX,
				endY,
				distanceFromStart,
				splitX,
				splitY)

		End Function

		Public Shared Sub TestLineNearPointSplit()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Const tolerance As Double = 0.000000001

			Dim check As Action(Of String,
								   Double, Double,
								   Double, Double,
								   Double, Double,
								   Boolean, Double, Double) =
				Sub(description,
					sx, sy, ex, ey,
					nearX, nearY,
					expected, expectedX, expectedY)

					Dim x As Double
					Dim y As Double

					Dim actual As Boolean =
						TryGetLineNearPointSplit(
							sx, sy,
							ex, ey,
							nearX, nearY,
							x, y)

					Dim success As Boolean =
						actual = expected

					If success Then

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
						$"Valid={actual} | " &
						$"X={x:F9} | Y={y:F9}")

				End Sub

			Debug.WriteLine("")
			Debug.WriteLine("===== LINE NEAR POINT SPLIT TESTS =====")

			'-----------------------------------------
			' Horizontal lines.
			'-----------------------------------------

			check("Near point above horizontal line",
				  0, 0, 10, 0,
				  4, 3, True, 4, 0)

			check("Near point below horizontal line",
				  0, 0, 10, 0,
				  7, -3, True, 7, 0)

			check("Reversed horizontal line",
				  10, 0, 0, 0,
				  4, 3, True, 4, 0)

			check("Near point already on horizontal line",
				  0, 0, 10, 0,
				  6, 0, True, 6, 0)

			'-----------------------------------------
			' Vertical lines.
			'-----------------------------------------

			check("Near point left of vertical line",
				  2, 0, 2, 10,
				  -3, 4, True, 2, 4)

			check("Near point right of vertical line",
				  2, 0, 2, 10,
				  7, 6, True, 2, 6)

			check("Reversed vertical line",
				  2, 10, 2, 0,
				  7, 6, True, 2, 6)

			'-----------------------------------------
			' Diagonal lines.
			'-----------------------------------------

			check("Diagonal projection",
				  0, 0, 10, 10,
				  6, 2, True, 4, 4)

			check("Reversed diagonal projection",
				  10, 10, 0, 0,
				  6, 2, True, 4, 4)

			check("Negative slope diagonal",
				  0, 10, 10, 0,
				  6, 6, True, 5, 5)

			check("Three-four-five projection",
				  0, 0, 6, 8,
				  7, 1, True, 3, 4)

			check("Translated diagonal",
				  10, 20, 16, 28,
				  17, 21, True, 13, 24)

			check("Negative coordinates",
				  -10, -10, 0, 0,
				  -6, -2, True, -4, -4)

			'-----------------------------------------
			' Projection outside original line.
			'-----------------------------------------

			check("Projection before start",
				  0, 0, 10, 0,
				  -2, 3, False, 0, 0)

			check("Projection beyond end",
				  0, 0, 10, 0,
				  12, 3, False, 0, 0)

			check("Reversed line before start",
				  10, 0, 0, 0,
				  12, 3, False, 0, 0)

			check("Reversed line beyond end",
				  10, 0, 0, 0,
				  -2, 3, False, 0, 0)

			check("Diagonal projection outside line",
				  0, 0, 10, 10,
				  12, 14, False, 0, 0)

			'-----------------------------------------
			' Endpoint protection.
			'-----------------------------------------

			check("Near point exactly at start",
				  0, 0, 10, 0,
				  0, 0, False, 0, 0)

			check("Near point exactly at end",
				  0, 0, 10, 0,
				  10, 0, False, 0, 0)

			check("Projection onto start",
				  0, 0, 10, 0,
				  0, 5, False, 0, 0)

			check("Projection onto end",
				  0, 0, 10, 0,
				  10, -5, False, 0, 0)

			check("Projection too close to start",
				  0, 0, 10, 0,
				  0.0000000000001, 5,
				  False, 0, 0)

			check("Projection too close to end",
				  0, 0, 10, 0,
				  10.0 - 0.0000000000001, 5,
				  False, 0, 0)

			check("Valid short split",
				  0, 0, 10, 0,
				  0.000001, 5,
				  True, 0.000001, 0)

			'-----------------------------------------
			' Degenerate geometry.
			'-----------------------------------------

			check("Zero length line",
				  2, 2, 2, 2,
				  4, 5, False, 0, 0)

			check("Near zero length line",
				  0, 0, 0.0000000000001, 0,
				  0.00000000000005, 1,
				  False, 0, 0)

			'-----------------------------------------
			' Invalid numerical values.
			'-----------------------------------------

			check("NaN Near Point X",
				  0, 0, 10, 0,
				  Double.NaN, 5, False, 0, 0)

			check("NaN Near Point Y",
				  0, 0, 10, 0,
				  5, Double.NaN, False, 0, 0)

			check("Infinite Near Point X",
				  0, 0, 10, 0,
				  Double.PositiveInfinity, 5,
				  False, 0, 0)

			check("Infinite Near Point Y",
				  0, 0, 10, 0,
				  5, Double.NegativeInfinity,
				  False, 0, 0)

			check("NaN original geometry",
				  Double.NaN, 0, 10, 0,
				  5, 5, False, 0, 0)

			check("Infinite original geometry",
				  0, 0, Double.PositiveInfinity, 0,
				  5, 5, False, 0, 0)

			'-----------------------------------------
			' Distant Near Points.
			'-----------------------------------------

			check("Distant perpendicular Near Point",
				  0, 0, 10, 0,
				  5, 1000000, True, 5, 0)

			check("Distant Near Point outside line",
				  0, 0, 10, 0,
				  15, 1000000, False, 0, 0)

			Debug.WriteLine("-------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("=====================================")

		End Sub

		Public Shared Function TryGetArcNearPointSplit(
	centerX As Double,
	centerY As Double,
	radius As Double,
	startAngle As Double,
	endAngle As Double,
	isClockwise As Boolean,
	nearX As Double,
	nearY As Double,
	ByRef splitX As Double,
	ByRef splitY As Double) As Boolean

			splitX = 0.0
			splitY = 0.0

			Const tolerance As Double = 0.000000000001
			Const TwoPi As Double = Math.PI * 2.0

			' Validate the original circular geometry.
			If Double.IsNaN(centerX) OrElse
			   Double.IsInfinity(centerX) OrElse
			   Double.IsNaN(centerY) OrElse
			   Double.IsInfinity(centerY) OrElse
			   Double.IsNaN(radius) OrElse
			   Double.IsInfinity(radius) OrElse
			   radius <= 0.0 Then

				Return False

			End If

			' Validate the operator-entered Near Point.
			If Double.IsNaN(nearX) OrElse
			   Double.IsInfinity(nearX) OrElse
			   Double.IsNaN(nearY) OrElse
			   Double.IsInfinity(nearY) Then

				Return False

			End If

			' Determine the original directed sweep.
			Dim sweep As Double =
				GetDirectedArcSweep(
					startAngle,
					endAngle,
					isClockwise)

			If Double.IsNaN(sweep) OrElse
			   Double.IsInfinity(sweep) OrElse
			   sweep <= tolerance Then

				Return False

			End If

			' Calculate the vector from the center
			' to the operator-entered Near Point.
			Dim dx As Double = nearX - centerX
			Dim dy As Double = nearY - centerY

			If Double.IsNaN(dx) OrElse
			   Double.IsInfinity(dx) OrElse
			   Double.IsNaN(dy) OrElse
			   Double.IsInfinity(dy) Then

				Return False

			End If

			' A Near Point at the center has no
			' unique radial projection.
			If dx = 0.0 AndAlso dy = 0.0 Then
				Return False
			End If

			' Determine the radial projection angle.
			Dim nearAngle As Double =
				Math.Atan2(dy, dx)

			' Normalize the original start angle.
			Dim normalizedStart As Double =
				startAngle Mod TwoPi

			If normalizedStart < 0.0 Then
				normalizedStart += TwoPi
			End If

			' Calculate angular travel from the original
			' start in the original direction.
			Dim angularDistance As Double

			If isClockwise Then

				angularDistance =
					normalizedStart - nearAngle

			Else

				angularDistance =
					nearAngle - normalizedStart

			End If

			angularDistance = angularDistance Mod TwoPi

			If angularDistance < 0.0 Then
				angularDistance += TwoPi
			End If

			' Reject projections outside the actual arc
			' or onto either endpoint.
			If angularDistance <= tolerance OrElse
			   sweep - angularDistance <= tolerance Then

				Return False

			End If

			' Convert angular travel into linear travel.
			Dim distanceFromStart As Double =
				radius * angularDistance

			' Reuse the existing Arc Split Point calculation
			' and its numerical validation.
			Return TryGetArcSplitPoint(
				centerX,
				centerY,
				radius,
				startAngle,
				endAngle,
				isClockwise,
				distanceFromStart,
				splitX,
				splitY)

		End Function

		Public Shared Sub TestArcNearPointSplit()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Const tolerance As Double = 0.000000001
			Const DegToRad As Double = Math.PI / 180.0

			Dim diagonal As Double = Math.Sqrt(2.0)

			Dim check As Action(Of String,
								   Double, Double, Double,
								   Double, Double, Boolean,
								   Double, Double,
								   Boolean, Double, Double) =
				Sub(description,
					cx, cy, radius,
					startDeg, endDeg, clockwise,
					nearX, nearY,
					expected, expectedX, expectedY)

					Dim x As Double
					Dim y As Double

					Dim actual As Boolean =
						TryGetArcNearPointSplit(
							cx, cy, radius,
							startDeg * DegToRad,
							endDeg * DegToRad,
							clockwise,
							nearX, nearY,
							x, y)

					Dim success As Boolean =
						actual = expected

					If success Then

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
						$"Valid={actual} | " &
						$"X={x:F9} | Y={y:F9}")

				End Sub

			Debug.WriteLine("")
			Debug.WriteLine("===== ARC NEAR POINT SPLIT TESTS =====")

			'-----------------------------------------
			' Standard arcs.
			'-----------------------------------------

			check("CCW quarter arc",
				  0, 0, 2, 0, 90, False,
				  5, 5, True, diagonal, diagonal)

			check("CW quarter arc",
				  0, 0, 2, 90, 0, True,
				  5, 5, True, diagonal, diagonal)

			check("CCW semicircle",
				  0, 0, 2, 0, 180, False,
				  0, 5, True, 0, 2)

			check("CW semicircle",
				  0, 0, 2, 0, 180, True,
				  0, -5, True, 0, -2)

			'-----------------------------------------
			' Near Point radial position.
			'-----------------------------------------

			check("Near Point inside radius",
				  0, 0, 2, 0, 90, False,
				  0.5, 0.5, True, diagonal, diagonal)

			check("Near Point outside radius",
				  0, 0, 2, 0, 90, False,
				  10, 10, True, diagonal, diagonal)

			check("Near Point already on arc",
				  0, 0, 2, 0, 90, False,
				  diagonal, diagonal,
				  True, diagonal, diagonal)

			check("Distant radial Near Point",
				  0, 0, 2, 0, 90, False,
				  1000000, 1000000,
				  True, diagonal, diagonal)

			'-----------------------------------------
			' Major arcs.
			'-----------------------------------------

			check("CCW major arc",
				  0, 0, 2, 90, 0, False,
				  -5, -5, True, -diagonal, -diagonal)

			check("CW major arc",
				  0, 0, 2, 0, 90, True,
				  -5, -5, True, -diagonal, -diagonal)

			check("CCW major arc excluded quadrant",
				  0, 0, 2, 90, 0, False,
				  5, 5, False, 0, 0)

			check("CW major arc excluded quadrant",
				  0, 0, 2, 0, 90, True,
				  5, 5, False, 0, 0)

			'-----------------------------------------
			' Zero-degree crossings and shifted angles.
			'-----------------------------------------

			check("CCW wraparound",
				  0, 0, 2, 350, 10, False,
				  5, 0, True, 2, 0)

			check("CW wraparound",
				  0, 0, 2, 10, 350, True,
				  5, 0, True, 2, 0)

			check("CCW negative start",
				  0, 0, 2, -45, 45, False,
				  5, 0, True, 2, 0)

			check("CW negative end",
				  0, 0, 2, 45, -45, True,
				  5, 0, True, 2, 0)

			check("CCW shifted arc",
				  0, 0, 2, 360, 450, False,
				  5, 5, True, diagonal, diagonal)

			check("CW shifted arc",
				  0, 0, 2, 450, 360, True,
				  5, 5, True, diagonal, diagonal)

			'-----------------------------------------
			' Translated geometry.
			'-----------------------------------------

			check("Translated CCW arc",
				  10, 20, 2, 0, 180, False,
				  10, 30, True, 10, 22)

			check("Translated CW arc",
				  -10, -20, 2, 0, 180, True,
				  -10, -30, True, -10, -22)

			'-----------------------------------------
			' Full circles.
			'-----------------------------------------

			check("CCW circle upper quadrant",
				  0, 0, 2, 0, 360, False,
				  0, 5, True, 0, 2)

			check("CCW circle lower quadrant",
				  0, 0, 2, 0, 360, False,
				  0, -5, True, 0, -2)

			check("CW circle upper quadrant",
				  0, 0, 2, 360, 0, True,
				  0, 5, True, 0, 2)

			check("CW circle lower quadrant",
				  0, 0, 2, 360, 0, True,
				  0, -5, True, 0, -2)

			check("CCW circle opposite start",
				  0, 0, 2, 0, 360, False,
				  -5, 0, True, -2, 0)

			check("CW circle opposite start",
				  0, 0, 2, 360, 0, True,
				  -5, 0, True, -2, 0)

			check("CCW shifted full circle",
				  0, 0, 2, 90, 450, False,
				  0, -5, True, 0, -2)

			check("CW shifted full circle",
				  0, 0, 2, 450, 90, True,
				  0, -5, True, 0, -2)

			'-----------------------------------------
			' Projection outside original arc.
			'-----------------------------------------

			check("CCW projection before start",
				  0, 0, 2, 0, 90, False,
				  5, -5, False, 0, 0)

			check("CCW projection beyond end",
				  0, 0, 2, 0, 90, False,
				  -5, 5, False, 0, 0)

			check("CW projection before start",
				  0, 0, 2, 90, 0, True,
				  -5, 5, False, 0, 0)

			check("CW projection beyond end",
				  0, 0, 2, 90, 0, True,
				  5, -5, False, 0, 0)

			'-----------------------------------------
			' Endpoint protection.
			'-----------------------------------------

			check("CCW projection onto start",
				  0, 0, 2, 0, 90, False,
				  5, 0, False, 0, 0)

			check("CCW projection onto end",
				  0, 0, 2, 0, 90, False,
				  0, 5, False, 0, 0)

			check("CW projection onto start",
				  0, 0, 2, 90, 0, True,
				  0, 5, False, 0, 0)

			check("CW projection onto end",
				  0, 0, 2, 90, 0, True,
				  5, 0, False, 0, 0)

			check("CCW circle projection onto start",
				  0, 0, 2, 0, 360, False,
				  5, 0, False, 0, 0)

			check("CW circle projection onto start",
				  0, 0, 2, 360, 0, True,
				  5, 0, False, 0, 0)

			check("Projection too close to start",
				  0, 0, 2, 0, 90, False,
				  1, 0.0000000000001,
				  False, 0, 0)

			check("Projection too close to end",
				  0, 0, 2, 0, 90, False,
				  0.0000000000001, 1,
				  False, 0, 0)

			check("Valid short angular split",
				  0, 0, 2, 0, 90, False,
				  Math.Cos(0.000001),
				  Math.Sin(0.000001),
				  True,
				  2 * Math.Cos(0.000001),
				  2 * Math.Sin(0.000001))

			'-----------------------------------------
			' Ambiguous center projections.
			'-----------------------------------------

			check("Near Point at arc center",
				  0, 0, 2, 0, 90, False,
				  0, 0, False, 0, 0)

			check("Near Point at circle center",
				  0, 0, 2, 0, 360, False,
				  0, 0, False, 0, 0)

			check("Near Point at translated center",
				  10, 20, 2, 0, 360, False,
				  10, 20, False, 0, 0)

			'-----------------------------------------
			' Degenerate geometry.
			'-----------------------------------------

			check("Zero radius",
				  0, 0, 0, 0, 90, False,
				  5, 5, False, 0, 0)

			check("Negative radius",
				  0, 0, -2, 0, 90, False,
				  5, 5, False, 0, 0)

			check("CCW zero sweep",
				  0, 0, 2, 45, 45, False,
				  5, 5, False, 0, 0)

			check("CW zero sweep",
				  0, 0, 2, 45, 45, True,
				  5, 5, False, 0, 0)

			'-----------------------------------------
			' Invalid numerical values.
			'-----------------------------------------

			check("NaN Near Point X",
				  0, 0, 2, 0, 90, False,
				  Double.NaN, 5, False, 0, 0)

			check("NaN Near Point Y",
				  0, 0, 2, 0, 90, False,
				  5, Double.NaN, False, 0, 0)

			check("Infinite Near Point X",
				  0, 0, 2, 0, 90, False,
				  Double.PositiveInfinity, 5,
				  False, 0, 0)

			check("Infinite Near Point Y",
				  0, 0, 2, 0, 90, False,
				  5, Double.NegativeInfinity,
				  False, 0, 0)

			check("NaN radius",
				  0, 0, Double.NaN, 0, 90, False,
				  5, 5, False, 0, 0)

			check("Infinite radius",
				  0, 0, Double.PositiveInfinity,
				  0, 90, False,
				  5, 5, False, 0, 0)

			check("NaN center X",
				  Double.NaN, 0, 2, 0, 90, False,
				  5, 5, False, 0, 0)

			check("Infinite center Y",
				  0, Double.PositiveInfinity,
				  2, 0, 90, False,
				  5, 5, False, 0, 0)

			check("NaN start angle",
				  0, 0, 2, Double.NaN, 90, False,
				  5, 5, False, 0, 0)

			check("Infinite end angle",
				  0, 0, 2, 0,
				  Double.PositiveInfinity, False,
				  5, 5, False, 0, 0)

			Debug.WriteLine("-------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("=====================================")

		End Sub

		Public Shared Function IsPointOnSplitLine(
	startX As Double,
	startY As Double,
	endX As Double,
	endY As Double,
	pointX As Double,
	pointY As Double,
	Optional includeEndpoints As Boolean = True) As Boolean

			Const tolerance As Double = 0.000000000001

			' Validate the candidate intersection.
			If Double.IsNaN(pointX) OrElse
			   Double.IsInfinity(pointX) OrElse
			   Double.IsNaN(pointY) OrElse
			   Double.IsInfinity(pointY) Then

				Return False

			End If

			' Calculate the original line length.
			Dim dx As Double = endX - startX
			Dim dy As Double = endY - startY

			Dim length As Double =
				Math.Sqrt(dx * dx + dy * dy)

			' Reject invalid or degenerate geometry.
			If Double.IsNaN(length) OrElse
			   Double.IsInfinity(length) OrElse
			   length <= tolerance Then

				Return False

			End If

			' Normalize the original line direction.
			Dim ux As Double = dx / length
			Dim uy As Double = dy / length

			' Calculate the vector from the original
			' Start to the candidate intersection.
			Dim vx As Double = pointX - startX
			Dim vy As Double = pointY - startY

			' Calculate distance along the original line.
			Dim distanceFromStart As Double =
				vx * ux + vy * uy

			' Calculate perpendicular distance from
			' the supporting line.
			Dim perpendicularDistance As Double =
				Math.Abs(vx * uy - vy * ux)

			If Double.IsNaN(distanceFromStart) OrElse
			   Double.IsInfinity(distanceFromStart) OrElse
			   Double.IsNaN(perpendicularDistance) OrElse
			   Double.IsInfinity(perpendicularDistance) Then

				Return False

			End If

			' Reject points that are not on the
			' original supporting line.
			If perpendicularDistance > tolerance Then
				Return False
			End If

			If includeEndpoints Then

				' Intersector validation.
				Return distanceFromStart >= -tolerance AndAlso
					   distanceFromStart <= length + tolerance

			Else

				' Target validation.
				Return distanceFromStart > tolerance AndAlso
					   length - distanceFromStart > tolerance

			End If

		End Function

		Public Shared Sub TestSplitLineBoundary()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim check As Action(Of String,
								   Double, Double,
								   Double, Double,
								   Double, Double,
								   Boolean, Boolean) =
				Sub(description,
					sx, sy, ex, ey,
					px, py,
					includeEndpoints, expected)

					Dim actual As Boolean =
						IsPointOnSplitLine(
							sx, sy,
							ex, ey,
							px, py,
							includeEndpoints)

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
						$"IncludeEndpoints={includeEndpoints} | " &
						$"Expected={expected} | Actual={actual}")

				End Sub

			Debug.WriteLine("")
			Debug.WriteLine("===== SPLIT LINE BOUNDARY TESTS =====")

			'-----------------------------------------
			' Horizontal lines.
			'-----------------------------------------

			check("Horizontal target interior",
				  0, 0, 10, 0,
				  5, 0, False, True)

			check("Horizontal intersector interior",
				  0, 0, 10, 0,
				  5, 0, True, True)

			check("Reversed horizontal target",
				  10, 0, 0, 0,
				  5, 0, False, True)

			check("Reversed horizontal intersector",
				  10, 0, 0, 0,
				  5, 0, True, True)

			'-----------------------------------------
			' Vertical lines.
			'-----------------------------------------

			check("Vertical target interior",
				  2, 0, 2, 10,
				  2, 5, False, True)

			check("Vertical intersector interior",
				  2, 0, 2, 10,
				  2, 5, True, True)

			check("Reversed vertical target",
				  2, 10, 2, 0,
				  2, 5, False, True)

			check("Reversed vertical intersector",
				  2, 10, 2, 0,
				  2, 5, True, True)

			'-----------------------------------------
			' Diagonal and translated lines.
			'-----------------------------------------

			check("Positive slope diagonal",
				  0, 0, 10, 10,
				  4, 4, False, True)

			check("Negative slope diagonal",
				  0, 10, 10, 0,
				  4, 6, False, True)

			check("Reversed diagonal",
				  10, 10, 0, 0,
				  4, 4, False, True)

			check("Three-four-five diagonal",
				  0, 0, 6, 8,
				  3, 4, False, True)

			check("Translated diagonal",
				  10, 20, 16, 28,
				  13, 24, False, True)

			check("Negative coordinate diagonal",
				  -10, -10, 0, 0,
				  -4, -4, False, True)

			check("Large translated diagonal",
				  1000000, 2000000,
				  1000006, 2000008,
				  1000003, 2000004,
				  False, True)

			'-----------------------------------------
			' Target endpoint protection.
			'-----------------------------------------

			check("Target Start endpoint",
				  0, 0, 10, 0,
				  0, 0, False, False)

			check("Target End endpoint",
				  0, 0, 10, 0,
				  10, 0, False, False)

			check("Reversed target Start endpoint",
				  10, 0, 0, 0,
				  10, 0, False, False)

			check("Reversed target End endpoint",
				  10, 0, 0, 0,
				  0, 0, False, False)

			check("Diagonal target Start endpoint",
				  0, 0, 6, 8,
				  0, 0, False, False)

			check("Diagonal target End endpoint",
				  0, 0, 6, 8,
				  6, 8, False, False)

			'-----------------------------------------
			' Intersector endpoint acceptance.
			'-----------------------------------------

			check("Intersector Start endpoint",
				  0, 0, 10, 0,
				  0, 0, True, True)

			check("Intersector End endpoint",
				  0, 0, 10, 0,
				  10, 0, True, True)

			check("Reversed intersector Start endpoint",
				  10, 0, 0, 0,
				  10, 0, True, True)

			check("Reversed intersector End endpoint",
				  10, 0, 0, 0,
				  0, 0, True, True)

			check("Diagonal intersector Start endpoint",
				  0, 0, 6, 8,
				  0, 0, True, True)

			check("Diagonal intersector End endpoint",
				  0, 0, 6, 8,
				  6, 8, True, True)

			'-----------------------------------------
			' Supporting line extensions.
			'-----------------------------------------

			check("Target before Start",
				  0, 0, 10, 0,
				  -1, 0, False, False)

			check("Target beyond End",
				  0, 0, 10, 0,
				  11, 0, False, False)

			check("Intersector before Start",
				  0, 0, 10, 0,
				  -1, 0, True, False)

			check("Intersector beyond End",
				  0, 0, 10, 0,
				  11, 0, True, False)

			check("Reversed intersector extension",
				  10, 0, 0, 0,
				  11, 0, True, False)

			check("Diagonal intersector extension",
				  0, 0, 6, 8,
				  9, 12, True, False)

			'-----------------------------------------
			' Points off supporting line.
			'-----------------------------------------

			check("Point above horizontal target",
				  0, 0, 10, 0,
				  5, 1, False, False)

			check("Point below horizontal intersector",
				  0, 0, 10, 0,
				  5, -1, True, False)

			check("Point off vertical line",
				  2, 0, 2, 10,
				  3, 5, True, False)

			check("Point off diagonal line",
				  0, 0, 10, 10,
				  4, 5, False, False)

			'-----------------------------------------
			' Numerical tolerance.
			'-----------------------------------------

			check("Target too close to Start",
				  0, 0, 10, 0,
				  0.0000000000001, 0,
				  False, False)

			check("Target too close to End",
				  0, 0, 10, 0,
				  10.0 - 0.0000000000001, 0,
				  False, False)

			check("Valid short target split",
				  0, 0, 10, 0,
				  0.000001, 0,
				  False, True)

			check("Intersector Start numerical rounding",
				  0, 0, 10, 0,
				  -0.0000000000001, 0,
				  True, True)

			check("Intersector End numerical rounding",
				  0, 0, 10, 0,
				  10.0 + 0.0000000000001, 0,
				  True, True)

			check("Intersector outside endpoint tolerance",
				  0, 0, 10, 0,
				  -0.000000001, 0,
				  True, False)

			check("Within perpendicular tolerance",
				  0, 0, 10, 0,
				  5, 0.0000000000001,
				  False, True)

			check("Outside perpendicular tolerance",
				  0, 0, 10, 0,
				  5, 0.000000001,
				  False, False)

			'-----------------------------------------
			' Degenerate geometry.
			'-----------------------------------------

			check("Zero length target",
				  2, 2, 2, 2,
				  2, 2, False, False)

			check("Zero length intersector",
				  2, 2, 2, 2,
				  2, 2, True, False)

			check("Near zero length line",
				  0, 0, 0.0000000000001, 0,
				  0.00000000000005, 0,
				  True, False)

			'-----------------------------------------
			' Invalid numerical values.
			'-----------------------------------------

			check("NaN candidate X",
				  0, 0, 10, 0,
				  Double.NaN, 0,
				  True, False)

			check("NaN candidate Y",
				  0, 0, 10, 0,
				  5, Double.NaN,
				  True, False)

			check("Infinite candidate X",
				  0, 0, 10, 0,
				  Double.PositiveInfinity, 0,
				  True, False)

			check("Infinite candidate Y",
				  0, 0, 10, 0,
				  5, Double.NegativeInfinity,
				  True, False)

			check("NaN original geometry",
				  Double.NaN, 0, 10, 0,
				  5, 0, True, False)

			check("Infinite original geometry",
				  0, 0, Double.PositiveInfinity, 0,
				  5, 0, True, False)

			Debug.WriteLine("-------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("=====================================")

		End Sub

		Public Shared Function IsPointOnSplitArc(
	centerX As Double,
	centerY As Double,
	radius As Double,
	startAngle As Double,
	endAngle As Double,
	isClockwise As Boolean,
	pointX As Double,
	pointY As Double,
	Optional includeEndpoints As Boolean = True) As Boolean

			Const tolerance As Double = 0.000000000001
			Const TwoPi As Double = Math.PI * 2.0

			' Validate the original circular geometry.
			If Double.IsNaN(centerX) OrElse
			   Double.IsInfinity(centerX) OrElse
			   Double.IsNaN(centerY) OrElse
			   Double.IsInfinity(centerY) OrElse
			   Double.IsNaN(radius) OrElse
			   Double.IsInfinity(radius) OrElse
			   radius <= 0.0 Then

				Return False

			End If

			' Validate the candidate intersection.
			If Double.IsNaN(pointX) OrElse
			   Double.IsInfinity(pointX) OrElse
			   Double.IsNaN(pointY) OrElse
			   Double.IsInfinity(pointY) Then

				Return False

			End If

			' Determine the original directed sweep.
			Dim sweep As Double =
				GetDirectedArcSweep(
					startAngle,
					endAngle,
					isClockwise)

			If Double.IsNaN(sweep) OrElse
			   Double.IsInfinity(sweep) OrElse
			   sweep <= tolerance Then

				Return False

			End If

			' Reject degenerate circular geometry.
			Dim length As Double = radius * sweep

			If Double.IsNaN(length) OrElse
			   Double.IsInfinity(length) OrElse
			   length <= tolerance Then

				Return False

			End If

			' Calculate the vector from the original
			' center to the candidate intersection.
			Dim dx As Double = pointX - centerX
			Dim dy As Double = pointY - centerY

			Dim radialDistance As Double =
				Math.Sqrt(dx * dx + dy * dy)

			If Double.IsNaN(radialDistance) OrElse
			   Double.IsInfinity(radialDistance) OrElse
			   radialDistance <= 0.0 Then

				Return False

			End If

			' Reject points that do not lie on the
			' original supporting circle.
			If Math.Abs(radialDistance - radius) >
			   tolerance Then

				Return False

			End If

			' A full circle has no angular boundary.
			' Retain intersections at its starting
			' position for subsequent split processing.
			If sweep >= TwoPi - tolerance Then
				Return True
			End If

			' Determine the candidate intersection angle.
			Dim pointAngle As Double =
				Math.Atan2(dy, dx)

			' Normalize the original start angle.
			Dim normalizedStart As Double =
				startAngle Mod TwoPi

			If normalizedStart < 0.0 Then
				normalizedStart += TwoPi
			End If

			' Calculate angular travel from the original
			' Start in the original direction.
			Dim angularDistance As Double

			If isClockwise Then

				angularDistance =
					normalizedStart - pointAngle

			Else

				angularDistance =
					pointAngle - normalizedStart

			End If

			angularDistance = angularDistance Mod TwoPi

			If angularDistance < 0.0 Then
				angularDistance += TwoPi
			End If

			' Determine whether the candidate is at
			' either original endpoint.
			Dim atStart As Boolean =
				angularDistance <= tolerance OrElse
				TwoPi - angularDistance <= tolerance

			Dim atEnd As Boolean =
				Math.Abs(sweep - angularDistance) <= tolerance

			If atStart OrElse atEnd Then
				Return includeEndpoints
			End If

			' Reject candidates outside the actual sweep.
			If angularDistance >= sweep Then
				Return False
			End If

			If Not includeEndpoints Then

				' Protect against zero-length or
				' numerically insignificant split geometry.
				Dim distanceFromStart As Double =
					radius * angularDistance

				Dim distanceFromEnd As Double =
					radius * (sweep - angularDistance)

				If distanceFromStart <= tolerance OrElse
				   distanceFromEnd <= tolerance Then

					Return False

				End If

			End If

			Return True

		End Function

		Public Shared Sub TestSplitArcBoundary()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Const DegToRad As Double = Math.PI / 180.0

			Dim diagonal As Double = Math.Sqrt(2.0)

			Dim check As Action(Of String,
								   Double, Double, Double,
								   Double, Double, Boolean,
								   Double, Double,
								   Boolean, Boolean) =
				Sub(description,
					cx, cy, radius,
					startDeg, endDeg, clockwise,
					px, py,
					includeEndpoints, expected)

					Dim actual As Boolean =
						IsPointOnSplitArc(
							cx, cy, radius,
							startDeg * DegToRad,
							endDeg * DegToRad,
							clockwise,
							px, py,
							includeEndpoints)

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
						$"IncludeEndpoints={includeEndpoints} | " &
						$"Expected={expected} | Actual={actual}")

				End Sub

			Debug.WriteLine("")
			Debug.WriteLine("===== SPLIT ARC BOUNDARY TESTS =====")

			'-----------------------------------------
			' Standard arcs.
			'-----------------------------------------

			check("CCW quarter arc target",
				  0, 0, 2, 0, 90, False,
				  diagonal, diagonal, False, True)

			check("CCW quarter arc intersector",
				  0, 0, 2, 0, 90, False,
				  diagonal, diagonal, True, True)

			check("CW quarter arc target",
				  0, 0, 2, 90, 0, True,
				  diagonal, diagonal, False, True)

			check("CW quarter arc intersector",
				  0, 0, 2, 90, 0, True,
				  diagonal, diagonal, True, True)

			check("CCW semicircle target",
				  0, 0, 2, 0, 180, False,
				  0, 2, False, True)

			check("CW semicircle target",
				  0, 0, 2, 0, 180, True,
				  0, -2, False, True)

			'-----------------------------------------
			' Major arcs.
			'-----------------------------------------

			check("CCW major arc interior",
				  0, 0, 2, 90, 0, False,
				  -diagonal, -diagonal, False, True)

			check("CW major arc interior",
				  0, 0, 2, 0, 90, True,
				  -diagonal, -diagonal, False, True)

			check("CCW major arc excluded quadrant",
				  0, 0, 2, 90, 0, False,
				  diagonal, diagonal, True, False)

			check("CW major arc excluded quadrant",
				  0, 0, 2, 0, 90, True,
				  diagonal, diagonal, True, False)

			'-----------------------------------------
			' Zero-degree crossings and shifted angles.
			'-----------------------------------------

			check("CCW wraparound interior",
				  0, 0, 2, 350, 10, False,
				  2, 0, False, True)

			check("CW wraparound interior",
				  0, 0, 2, 10, 350, True,
				  2, 0, False, True)

			check("CCW negative start",
				  0, 0, 2, -45, 45, False,
				  2, 0, False, True)

			check("CW negative end",
				  0, 0, 2, 45, -45, True,
				  2, 0, False, True)

			check("CCW shifted arc",
				  0, 0, 2, 360, 450, False,
				  diagonal, diagonal, False, True)

			check("CW shifted arc",
				  0, 0, 2, 450, 360, True,
				  diagonal, diagonal, False, True)

			check("CCW wraparound outside sweep",
				  0, 0, 2, 350, 10, False,
				  -2, 0, True, False)

			check("CW wraparound outside sweep",
				  0, 0, 2, 10, 350, True,
				  -2, 0, True, False)

			'-----------------------------------------
			' Translated geometry.
			'-----------------------------------------

			check("Translated CCW arc",
				  10, 20, 2, 0, 180, False,
				  10, 22, False, True)

			check("Translated CW arc",
				  -10, -20, 2, 0, 180, True,
				  -10, -22, False, True)

			check("Large translated arc",
				  1000000, 2000000,
				  2, 0, 180, False,
				  1000000, 2000002,
				  False, True)

			'-----------------------------------------
			' Target endpoint protection.
			'-----------------------------------------

			check("CCW target Start",
				  0, 0, 2, 0, 90, False,
				  2, 0, False, False)

			check("CCW target End",
				  0, 0, 2, 0, 90, False,
				  0, 2, False, False)

			check("CW target Start",
				  0, 0, 2, 90, 0, True,
				  0, 2, False, False)

			check("CW target End",
				  0, 0, 2, 90, 0, True,
				  2, 0, False, False)

			check("CCW wraparound target Start",
				  0, 0, 2, 350, 10, False,
				  2 * Math.Cos(350 * DegToRad),
				  2 * Math.Sin(350 * DegToRad),
				  False, False)

			check("CW wraparound target End",
				  0, 0, 2, 10, 350, True,
				  2 * Math.Cos(350 * DegToRad),
				  2 * Math.Sin(350 * DegToRad),
				  False, False)

			'-----------------------------------------
			' Intersector endpoint acceptance.
			'-----------------------------------------

			check("CCW intersector Start",
				  0, 0, 2, 0, 90, False,
				  2, 0, True, True)

			check("CCW intersector End",
				  0, 0, 2, 0, 90, False,
				  0, 2, True, True)

			check("CW intersector Start",
				  0, 0, 2, 90, 0, True,
				  0, 2, True, True)

			check("CW intersector End",
				  0, 0, 2, 90, 0, True,
				  2, 0, True, True)

			check("CCW wraparound intersector Start",
				  0, 0, 2, 350, 10, False,
				  2 * Math.Cos(350 * DegToRad),
				  2 * Math.Sin(350 * DegToRad),
				  True, True)

			check("CW wraparound intersector End",
				  0, 0, 2, 10, 350, True,
				  2 * Math.Cos(350 * DegToRad),
				  2 * Math.Sin(350 * DegToRad),
				  True, True)

			'-----------------------------------------
			' Full-circle candidate retention.
			'-----------------------------------------

			check("CCW circle target at 3 o'clock",
				  0, 0, 2, 0, 360, False,
				  2, 0, False, True)

			check("CW circle target at 3 o'clock",
				  0, 0, 2, 360, 0, True,
				  2, 0, False, True)

			check("CCW circle intersector at 3 o'clock",
				  0, 0, 2, 0, 360, False,
				  2, 0, True, True)

			check("CW circle intersector at 3 o'clock",
				  0, 0, 2, 360, 0, True,
				  2, 0, True, True)

			check("CCW circle upper quadrant",
				  0, 0, 2, 0, 360, False,
				  0, 2, False, True)

			check("CCW circle lower quadrant",
				  0, 0, 2, 0, 360, False,
				  0, -2, False, True)

			check("CW circle upper quadrant",
				  0, 0, 2, 360, 0, True,
				  0, 2, False, True)

			check("CW circle lower quadrant",
				  0, 0, 2, 360, 0, True,
				  0, -2, False, True)

			check("CCW circle opposite Start",
				  0, 0, 2, 0, 360, False,
				  -2, 0, False, True)

			check("CW circle opposite Start",
				  0, 0, 2, 360, 0, True,
				  -2, 0, False, True)

			check("CCW shifted circle at Start",
				  0, 0, 2, 90, 450, False,
				  0, 2, False, True)

			check("CW shifted circle at Start",
				  0, 0, 2, 450, 90, True,
				  0, 2, False, True)

			'-----------------------------------------
			' Outside actual arc boundaries.
			'-----------------------------------------

			check("CCW target before Start",
				  0, 0, 2, 0, 90, False,
				  diagonal, -diagonal, False, False)

			check("CCW target beyond End",
				  0, 0, 2, 0, 90, False,
				  -diagonal, diagonal, False, False)

			check("CW intersector before Start",
				  0, 0, 2, 90, 0, True,
				  -diagonal, diagonal, True, False)

			check("CW intersector beyond End",
				  0, 0, 2, 90, 0, True,
				  diagonal, -diagonal, True, False)

			'-----------------------------------------
			' Radial boundary validation.
			'-----------------------------------------

			check("Arc point inside radius",
				  0, 0, 2, 0, 180, False,
				  0, 1, False, False)

			check("Arc point outside radius",
				  0, 0, 2, 0, 180, False,
				  0, 3, True, False)

			check("Circle point inside radius",
				  0, 0, 2, 0, 360, False,
				  1, 0, False, False)

			check("Circle point outside radius",
				  0, 0, 2, 0, 360, False,
				  3, 0, True, False)

			check("Point at arc center",
				  0, 0, 2, 0, 90, False,
				  0, 0, True, False)

			check("Point at circle center",
				  0, 0, 2, 0, 360, False,
				  0, 0, False, False)

			'-----------------------------------------
			' Numerical tolerance.
			'-----------------------------------------

			check("Target too close to Start",
				  0, 0, 2, 0, 90, False,
				  2 * Math.Cos(0.0000000000001),
				  2 * Math.Sin(0.0000000000001),
				  False, False)

			check("Target too close to End",
				  0, 0, 2, 0, 90, False,
				  2 * Math.Cos(Math.PI / 2 - 0.0000000000001),
				  2 * Math.Sin(Math.PI / 2 - 0.0000000000001),
				  False, False)

			check("Valid short angular split",
				  0, 0, 2, 0, 90, False,
				  2 * Math.Cos(0.000001),
				  2 * Math.Sin(0.000001),
				  False, True)

			check("Intersector Start numerical rounding",
				  0, 0, 2, 0, 90, False,
				  2 * Math.Cos(-0.0000000000001),
				  2 * Math.Sin(-0.0000000000001),
				  True, True)

			check("Intersector End numerical rounding",
				  0, 0, 2, 0, 90, False,
				  2 * Math.Cos(Math.PI / 2 + 0.0000000000001),
				  2 * Math.Sin(Math.PI / 2 + 0.0000000000001),
				  True, True)

			check("Within radial tolerance",
				  0, 0, 2, 0, 180, False,
				  0, 2 + 0.0000000000001,
				  False, True)

			check("Outside radial tolerance",
				  0, 0, 2, 0, 180, False,
				  0, 2 + 0.000000001,
				  False, False)

			check("Outside angular tolerance",
				  0, 0, 2, 0, 90, False,
				  2 * Math.Cos(-0.000000001),
				  2 * Math.Sin(-0.000000001),
				  True, False)

			check("Target insufficient linear travel",
				  0, 0, 0.001, 0, 90, False,
				  0.001 * Math.Cos(0.0000000001),
				  0.001 * Math.Sin(0.0000000001),
				  False, False)

			'-----------------------------------------
			' Degenerate geometry.
			'-----------------------------------------

			check("Zero radius",
				  0, 0, 0, 0, 90, False,
				  0, 0, True, False)

			check("Negative radius",
				  0, 0, -2, 0, 90, False,
				  0, 2, True, False)

			check("CCW zero sweep",
				  0, 0, 2, 45, 45, False,
				  diagonal, diagonal, True, False)

			check("CW zero sweep",
				  0, 0, 2, 45, 45, True,
				  diagonal, diagonal, True, False)

			check("Numerically insignificant arc length",
				  0, 0, 0.0000000000001, 0, 90, False,
				  0, 0.0000000000001, True, False)

			'-----------------------------------------
			' Invalid numerical values.
			'-----------------------------------------

			check("NaN candidate X",
				  0, 0, 2, 0, 90, False,
				  Double.NaN, 0, True, False)

			check("NaN candidate Y",
				  0, 0, 2, 0, 90, False,
				  0, Double.NaN, True, False)

			check("Infinite candidate X",
				  0, 0, 2, 0, 90, False,
				  Double.PositiveInfinity, 0,
				  True, False)

			check("Infinite candidate Y",
				  0, 0, 2, 0, 90, False,
				  0, Double.NegativeInfinity,
				  True, False)

			check("NaN radius",
				  0, 0, Double.NaN, 0, 90, False,
				  0, 2, True, False)

			check("Infinite radius",
				  0, 0, Double.PositiveInfinity,
				  0, 90, False,
				  0, 2, True, False)

			check("NaN center X",
				  Double.NaN, 0, 2, 0, 90, False,
				  0, 2, True, False)

			check("Infinite center Y",
				  0, Double.PositiveInfinity,
				  2, 0, 90, False,
				  0, 2, True, False)

			check("NaN Start angle",
				  0, 0, 2, Double.NaN, 90, False,
				  0, 2, True, False)

			check("Infinite End angle",
				  0, 0, 2, 0,
				  Double.PositiveInfinity, False,
				  0, 2, True, False)

			Debug.WriteLine("-------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("=====================================")

		End Sub
		Public Shared Function TryGetLineLineSplitPoint(
	targetStartX As Double,
	targetStartY As Double,
	targetEndX As Double,
	targetEndY As Double,
	intersectorStartX As Double,
	intersectorStartY As Double,
	intersectorEndX As Double,
	intersectorEndY As Double,
	ByRef splitX As Double,
	ByRef splitY As Double) As Boolean

			splitX = 0.0
			splitY = 0.0

			' Use the original target Start as the
			' temporary local coordinate origin.
			Dim originX As Double = targetStartX
			Dim originY As Double = targetStartY

			' Translate the target into local coordinates.
			Dim localTargetEndX As Double =
		targetEndX - originX

			Dim localTargetEndY As Double =
		targetEndY - originY

			' Translate the intersector into the same
			' local coordinate system.
			Dim localIntersectorStartX As Double =
		intersectorStartX - originX

			Dim localIntersectorStartY As Double =
		intersectorStartY - originY

			Dim localIntersectorEndX As Double =
		intersectorEndX - originX

			Dim localIntersectorEndY As Double =
		intersectorEndY - originY

			Dim candidateX As Double
			Dim candidateY As Double

			' Calculate the supporting intersection
			' entirely in local coordinates.
			If Not TryGetSupportingLineIntersection(
		0.0,
		0.0,
		localTargetEndX,
		localTargetEndY,
		localIntersectorStartX,
		localIntersectorStartY,
		localIntersectorEndX,
		localIntersectorEndY,
		candidateX,
		candidateY) Then

				Return False

			End If

			' Validate the actual target boundaries
			' before translating back to world coordinates.
			If Not IsPointOnSplitLine(
		0.0,
		0.0,
		localTargetEndX,
		localTargetEndY,
		candidateX,
		candidateY,
		includeEndpoints:=False) Then

				Return False

			End If

			' Validate the actual intersector boundaries
			' in the same local coordinate system.
			If Not IsPointOnSplitLine(
		localIntersectorStartX,
		localIntersectorStartY,
		localIntersectorEndX,
		localIntersectorEndY,
		candidateX,
		candidateY,
		includeEndpoints:=True) Then

				Return False

			End If

			' Translate the validated intersection
			' back into world coordinates.
			Dim worldX As Double =
		originX + candidateX

			Dim worldY As Double =
		originY + candidateY

			' Reject invalid world coordinates.
			If Double.IsNaN(worldX) OrElse
	   Double.IsInfinity(worldX) OrElse
	   Double.IsNaN(worldY) OrElse
	   Double.IsInfinity(worldY) Then

				Return False

			End If

			' Ensure translation into world coordinates
			' has not collapsed the intersection onto
			' either original target endpoint.
			If (worldX = targetStartX AndAlso
		worldY = targetStartY) OrElse
	   (worldX = targetEndX AndAlso
		worldY = targetEndY) Then

				Return False

			End If

			splitX = worldX
			splitY = worldY

			Return True

		End Function

		Public Shared Sub TestLineLineSplitPoint()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Const tolerance As Double = 0.000000001

			Dim check As Action(Of String,
								   Double, Double,
								   Double, Double,
								   Double, Double,
								   Double, Double,
								   Boolean,
								   Double, Double) =
				Sub(description,
					tsx, tsy, tex, tey,
					isx, isy, iex, iey,
					expected, expectedX, expectedY)

					Dim splitX As Double = 999.0
					Dim splitY As Double = 999.0

					Dim actual As Boolean =
						TryGetLineLineSplitPoint(
							tsx, tsy, tex, tey,
							isx, isy, iex, iey,
							splitX, splitY)

					Dim success As Boolean =
						actual = expected AndAlso
						Math.Abs(splitX - expectedX) <= tolerance AndAlso
						Math.Abs(splitY - expectedY) <= tolerance

					If success Then
						passed += 1
					Else
						failed += 1
					End If

					Debug.WriteLine(
						$"{If(success, "PASS", "FAIL")} | " &
						$"{description} | " &
						$"Valid={actual} | " &
						$"X={splitX:F12} | Y={splitY:F12}")

				End Sub

			Debug.WriteLine("")
			Debug.WriteLine("===== LINE / LINE SPLIT INTERSECTION TESTS =====")

			'-----------------------------------------
			' Standard intersections.
			'-----------------------------------------

			check("Horizontal target / vertical intersector",
				  0, 0, 10, 0,
				  5, -5, 5, 5,
				  True, 5, 0)

			check("Vertical target / horizontal intersector",
				  5, -5, 5, 5,
				  0, 0, 10, 0,
				  True, 5, 0)

			check("Crossing diagonals",
				  0, 0, 10, 10,
				  0, 10, 10, 0,
				  True, 5, 5)

			check("Non-perpendicular intersection",
				  0, 0, 10, 0,
				  2, -2, 8, 4,
				  True, 4, 0)

			check("Intersection at world origin",
				  -5, 0, 5, 0,
				  0, -5, 0, 5,
				  True, 0, 0)

			check("Non-cardinal fractional intersection",
				  0, 0, 10, 10,
				  0, 1, 10, -9,
				  True, 0.5, 0.5)

			'-----------------------------------------
			' Original line direction.
			'-----------------------------------------

			check("Reversed target",
				  10, 0, 0, 0,
				  5, -5, 5, 5,
				  True, 5, 0)

			check("Reversed intersector",
				  0, 0, 10, 0,
				  5, 5, 5, -5,
				  True, 5, 0)

			check("Both lines reversed",
				  10, 0, 0, 0,
				  5, 5, 5, -5,
				  True, 5, 0)

			check("Both diagonal lines reversed",
				  10, 10, 0, 0,
				  10, 0, 0, 10,
				  True, 5, 5)

			'-----------------------------------------
			' Translated geometry.
			'-----------------------------------------

			check("Translated intersection",
				  10, 20, 20, 20,
				  15, 15, 15, 25,
				  True, 15, 20)

			check("Negative coordinate intersection",
				  -20, -10, -10, -10,
				  -15, -15, -15, -5,
				  True, -15, -10)

			check("Large translated cardinal intersection",
				  1000000, 2000000,
				  1000010, 2000000,
				  1000005, 1999995,
				  1000005, 2000005,
				  True, 1000005, 2000000)

			check("Large translated diagonal intersection",
				  1000000, 2000000,
				  1000010, 2000010,
				  1000000, 2000010,
				  1000010, 2000000,
				  True, 1000005, 2000005)

			check("Large translated fractional intersection",
				  1000000, 2000000,
				  1000010, 2000010,
				  1000000, 2000001,
				  1000010, 1999991,
				  True, 1000000.5, 2000000.5)

			check("Large translated nonbinary intersection",
				  1000000, 2000000,
				  1000003, 2000003,
				  1000000, 2000001,
				  1000003, 1999995,
				  True,
				  1000000.0 + 1.0 / 3.0,
				  2000000.0 + 1.0 / 3.0)

			'-----------------------------------------
			' Intersector endpoint acceptance.
			'-----------------------------------------

			check("Intersector Start on target interior",
				  0, 0, 10, 0,
				  5, 0, 5, 5,
				  True, 5, 0)

			check("Intersector End on target interior",
				  0, 0, 10, 0,
				  5, -5, 5, 0,
				  True, 5, 0)

			check("Diagonal intersector Start",
				  0, 0, 10, 0,
				  5, 0, 10, 5,
				  True, 5, 0)

			check("Diagonal intersector End",
				  0, 0, 10, 0,
				  0, -5, 5, 0,
				  True, 5, 0)

			'-----------------------------------------
			' Target endpoint protection.
			'-----------------------------------------

			check("Intersection at target Start",
				  0, 0, 10, 0,
				  0, -5, 0, 5,
				  False, 0, 0)

			check("Intersection at target End",
				  0, 0, 10, 0,
				  10, -5, 10, 5,
				  False, 0, 0)

			check("Shared Start endpoints",
				  0, 0, 10, 0,
				  0, 0, 0, 5,
				  False, 0, 0)

			check("Shared End endpoints",
				  0, 0, 10, 0,
				  10, -5, 10, 0,
				  False, 0, 0)

			check("Reversed target endpoint",
				  10, 0, 0, 0,
				  10, -5, 10, 5,
				  False, 0, 0)

			'-----------------------------------------
			' Supporting line extensions.
			'-----------------------------------------

			check("Intersection before target Start",
				  0, 0, 10, 0,
				  -5, -5, -5, 5,
				  False, 0, 0)

			check("Intersection beyond target End",
				  0, 0, 10, 0,
				  15, -5, 15, 5,
				  False, 0, 0)

			check("Intersection before intersector Start",
				  0, 0, 10, 0,
				  5, 2, 5, 5,
				  False, 0, 0)

			check("Intersection beyond intersector End",
				  0, 0, 10, 0,
				  5, -5, 5, -2,
				  False, 0, 0)

			check("Intersection outside both lines",
				  0, 0, 10, 0,
				  15, 2, 15, 5,
				  False, 0, 0)

			'-----------------------------------------
			' Parallel and overlapping geometry.
			'-----------------------------------------

			check("Parallel horizontal lines",
				  0, 0, 10, 0,
				  0, 5, 10, 5,
				  False, 0, 0)

			check("Parallel diagonal lines",
				  0, 0, 10, 10,
				  0, 5, 10, 15,
				  False, 0, 0)

			check("Identical lines",
				  0, 0, 10, 0,
				  0, 0, 10, 0,
				  False, 0, 0)

			check("Identical reversed lines",
				  0, 0, 10, 0,
				  10, 0, 0, 0,
				  False, 0, 0)

			check("Partially overlapping lines",
				  0, 0, 10, 0,
				  5, 0, 15, 0,
				  False, 0, 0)

			check("Contained collinear intersector",
				  0, 0, 10, 0,
				  2, 0, 8, 0,
				  False, 0, 0)

			check("Separated collinear lines",
				  0, 0, 10, 0,
				  15, 0, 20, 0,
				  False, 0, 0)

			check("Collinear endpoint contact",
				  0, 0, 10, 0,
				  10, 0, 20, 0,
				  False, 0, 0)

			'-----------------------------------------
			' Numerical tolerance.
			'-----------------------------------------

			check("Intersection too close to target Start",
				  0, 0, 10, 0,
				  0.0000000000001, -5, 0.0000000000001, 5,
				  False, 0, 0)

			check("Intersection too close to target End",
				  0, 0, 10, 0,
				  10.0 - 0.0000000000001, -5,
				  10.0 - 0.0000000000001, 5,
				  False, 0, 0)

			check("Valid short target split",
				  0, 0, 10, 0,
				  0.000001, -5, 0.000001, 5,
				  True, 0.000001, 0)

			check("Near-parallel lines",
				  0, 0, 10, 0,
				  0, -0.0000000000001,
				  10, 0.0000000000001,
				  False, 0, 0)

			'-----------------------------------------
			' Degenerate geometry.
			'-----------------------------------------

			check("Zero-length target",
				  5, 0, 5, 0,
				  5, -5, 5, 5,
				  False, 0, 0)

			check("Zero-length intersector",
				  0, 0, 10, 0,
				  5, 0, 5, 0,
				  False, 0, 0)

			check("Both lines zero length",
				  5, 0, 5, 0,
				  5, 0, 5, 0,
				  False, 0, 0)

			check("Numerically insignificant target",
				  0, 0, 0.0000000000001, 0,
				  0.00000000000005, -5, 0.00000000000005, 5,
				  False, 0, 0)

			'-----------------------------------------
			' Invalid numerical values.
			'-----------------------------------------

			check("NaN target Start X",
				  Double.NaN, 0, 10, 0,
				  5, -5, 5, 5,
				  False, 0, 0)

			check("NaN target End Y",
				  0, 0, 10, Double.NaN,
				  5, -5, 5, 5,
				  False, 0, 0)

			check("Infinite target coordinate",
				  0, 0, Double.PositiveInfinity, 0,
				  5, -5, 5, 5,
				  False, 0, 0)

			check("NaN intersector coordinate",
				  0, 0, 10, 0,
				  Double.NaN, -5, 5, 5,
				  False, 0, 0)

			check("Infinite intersector coordinate",
				  0, 0, 10, 0,
				  5, -5, 5, Double.PositiveInfinity,
				  False, 0, 0)

			check("Negative infinite intersector coordinate",
				  0, 0, 10, 0,
				  5, Double.NegativeInfinity, 5, 5,
				  False, 0, 0)

			Debug.WriteLine("-------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("=====================================")

		End Sub

		Public Shared Function GetLineArcSplitPoints(
			lineStartX As Double,
			lineStartY As Double,
			lineEndX As Double,
			lineEndY As Double,
			centerX As Double,
			centerY As Double,
			radius As Double,
			startAngle As Double,
			endAngle As Double,
			isClockwise As Boolean,
			lineIsTarget As Boolean) As List(Of (X As Double, Y As Double))

			Dim result As New List(Of (X As Double, Y As Double))

			' Use the circle center as the temporary
			' local coordinate origin.
			Dim originX As Double = centerX
			Dim originY As Double = centerY

			' Translate the line into local coordinates.
			Dim localLineStartX As Double =
				lineStartX - originX

			Dim localLineStartY As Double =
				lineStartY - originY

			Dim localLineEndX As Double =
				lineEndX - originX

			Dim localLineEndY As Double =
				lineEndY - originY

			' Calculate the supporting intersections
			' entirely in local coordinates.
			Dim candidates As List(Of (X As Double, Y As Double)) =
				GetSupportingLineCircleIntersections(
					localLineStartX,
					localLineStartY,
					localLineEndX,
					localLineEndY,
					0.0,
					0.0,
					radius)

			For Each candidate In candidates

				' Validate the actual line boundaries.
				'
				' Target: exclude endpoints.
				' Intersector: include endpoints.
				If Not IsPointOnSplitLine(
					localLineStartX,
					localLineStartY,
					localLineEndX,
					localLineEndY,
					candidate.X,
					candidate.Y,
					includeEndpoints:=Not lineIsTarget) Then

					Continue For

				End If

				' Validate the actual arc boundaries.
				'
				' Target: exclude partial arc endpoints.
				' Intersector: include endpoints.
				'
				' Full-circle intersections are retained
				' for subsequent circle split processing.
				If Not IsPointOnSplitArc(
					0.0,
					0.0,
					radius,
					startAngle,
					endAngle,
					isClockwise,
					candidate.X,
					candidate.Y,
					includeEndpoints:=lineIsTarget) Then

					Continue For

				End If

				' Translate the validated intersection
				' back into world coordinates.
				Dim worldX As Double =
					originX + candidate.X

				Dim worldY As Double =
					originY + candidate.Y

				If Double.IsNaN(worldX) OrElse
				   Double.IsInfinity(worldX) OrElse
				   Double.IsNaN(worldY) OrElse
				   Double.IsInfinity(worldY) Then

					result.Clear()
					Return result

				End If

				' Protect the target line against endpoint
				' collapse during world coordinate translation.
				If lineIsTarget Then

					If (worldX = lineStartX AndAlso
						worldY = lineStartY) OrElse
					   (worldX = lineEndX AndAlso
						worldY = lineEndY) Then

						result.Clear()
						Return result

					End If

				Else

					' Protect partial arc target endpoints.
					' Full circles are handled separately.
					Dim sweep As Double =
						GetDirectedArcSweep(
							startAngle,
							endAngle,
							isClockwise)

					If sweep < 2.0 * Math.PI - 0.000000000001 Then

						Dim arcStart As PointD =
							PointOnCircleD(
								New PointD(centerX, centerY),
								radius,
								startAngle)

						Dim arcEnd As PointD =
							PointOnCircleD(
								New PointD(centerX, centerY),
								radius,
								endAngle)

						If (worldX = arcStart.X AndAlso
							worldY = arcStart.Y) OrElse
						   (worldX = arcEnd.X AndAlso
							worldY = arcEnd.Y) Then

							result.Clear()
							Return result

						End If

					End If

				End If

				' Reject distinct local intersections that
				' collapse into identical world coordinates.
				If result.Any(
					Function(p) p.X = worldX AndAlso
								p.Y = worldY) Then

					result.Clear()
					Return result

				End If

				result.Add((worldX, worldY))

			Next

			Return result

		End Function

		Public Shared Sub TestLineArcSplitPoints()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Const tolerance As Double = 0.000000001
			Const twoPi As Double = 2.0 * Math.PI

			Dim check As Action(Of String,
								   Double, Double,
								   Double, Double,
								   Double, Double,
								   Double,
								   Double, Double,
								   Boolean, Boolean,
								   (X As Double, Y As Double)()) =
				Sub(description,
					lsx, lsy, lex, ley,
					cx, cy, radius,
					sa, ea, clockwise, lineIsTarget,
					expected)

					Dim actual =
						GetLineArcSplitPoints(
							lsx, lsy,
							lex, ley,
							cx, cy,
							radius,
							sa, ea,
							clockwise,
							lineIsTarget)

					Dim success As Boolean =
						actual.Count = expected.Length

					If success Then

						' Match each expected intersection
						' without depending on result order.
						Dim unmatched = actual.ToList()

						For Each expectedPoint In expected

							Dim matchIndex As Integer =
								unmatched.FindIndex(
									Function(p)
										Return Math.Abs(
											p.X - expectedPoint.X) <= tolerance AndAlso
											Math.Abs(
											p.Y - expectedPoint.Y) <= tolerance
									End Function)

							If matchIndex < 0 Then

								success = False
								Exit For

							End If

							unmatched.RemoveAt(matchIndex)

						Next

					End If

					If success Then
						passed += 1
					Else
						failed += 1
					End If

					Debug.WriteLine(
						$"{If(success, "PASS", "FAIL")} | " &
						$"{description} | " &
						$"Expected={expected.Length} | " &
						$"Actual={actual.Count}")

					If Not success Then

						For Each p In actual

							Debug.WriteLine(
								$"    Actual X={p.X:F12} Y={p.Y:F12}")

						Next

					End If

				End Sub

			Dim none As (X As Double, Y As Double)() =
				New(X As Double, Y As Double)() {}

			Debug.WriteLine("")
			Debug.WriteLine(
				"===== LINE / ARC SPLIT INTERSECTION TESTS =====")

			'-----------------------------------------
			' Line target / Circle intersector.
			'-----------------------------------------

			check("Horizontal secant",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  {(-5.0, 0.0), (5.0, 0.0)})

			check("Vertical secant",
				  0, -10, 0, 10,
				  0, 0, 5,
				  0, twoPi, False, True,
				  {(0.0, -5.0), (0.0, 5.0)})

			check("Reversed horizontal secant",
				  10, 0, -10, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  {(-5.0, 0.0), (5.0, 0.0)})

			check("Clockwise circle intersector",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  twoPi, 0, True, True,
				  {(-5.0, 0.0), (5.0, 0.0)})

			check("Upper tangent",
				  -10, 5, 10, 5,
				  0, 0, 5,
				  0, twoPi, False, True,
				  {(0.0, 5.0)})

			check("Lower tangent",
				  -10, -5, 10, -5,
				  0, 0, 5,
				  0, twoPi, False, True,
				  {(0.0, -5.0)})

			check("Line outside circle",
				  -10, 6, 10, 6,
				  0, 0, 5,
				  0, twoPi, False, True,
				  none)

			check("Line entirely inside circle",
				  -2, 0, 2, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  none)

			check("One intersection on actual line",
				  -10, 0, 0, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  {(-5.0, 0.0)})

			check("Both intersections outside actual line",
				  6, 0, 10, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  none)

			'-----------------------------------------
			' Line target / Arc intersector.
			'-----------------------------------------

			check("Right semicircle",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  -Math.PI / 2, Math.PI / 2,
				  False, True,
				  {(5.0, 0.0)})

			check("Left semicircle",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  Math.PI / 2, 3 * Math.PI / 2,
				  False, True,
				  {(-5.0, 0.0)})

			check("Clockwise right semicircle",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  Math.PI / 2, -Math.PI / 2,
				  True, True,
				  {(5.0, 0.0)})

			check("Arc excludes both intersections",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  Math.PI / 4, 3 * Math.PI / 4,
				  False, True,
				  none)

			check("Arc intersector Start accepted",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  0, Math.PI / 2,
				  False, True,
				  {(5.0, 0.0)})

			check("Arc intersector End accepted",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  Math.PI / 2, Math.PI,
				  False, True,
				  {(-5.0, 0.0)})

			check("Both arc intersector endpoints accepted",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  0, Math.PI,
				  False, True,
				  {(-5.0, 0.0), (5.0, 0.0)})

			check("Tangent within actual arc",
				  -10, 5, 10, 5,
				  0, 0, 5,
				  0, Math.PI,
				  False, True,
				  {(0.0, 5.0)})

			check("Tangent outside actual arc",
				  -10, -5, 10, -5,
				  0, 0, 5,
				  0, Math.PI,
				  False, True,
				  none)

			check("Major arc contains both intersections",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  -Math.PI / 4, 5 * Math.PI / 4,
				  False, True,
				  {(-5.0, 0.0), (5.0, 0.0)})

			'-----------------------------------------
			' Line target endpoint protection.
			'-----------------------------------------

			check("Intersection at line Start",
				  5, 0, 10, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  none)

			check("Intersection at line End",
				  -10, 0, -5, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  none)

			check("Both intersections at line endpoints",
				  -5, 0, 5, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  none)

			check("One endpoint and one interior intersection",
				  -5, 0, 10, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  {(5.0, 0.0)})

			check("Reversed endpoint and interior intersection",
				  10, 0, -5, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  {(5.0, 0.0)})

			check("Tangent at target line endpoint",
				  0, 5, 10, 5,
				  0, 0, 5,
				  0, twoPi, False, True,
				  none)

			'-----------------------------------------
			' Arc target / Line intersector.
			'-----------------------------------------

			check("Right arc target interior",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  -Math.PI / 2, Math.PI / 2,
				  False, False,
				  {(5.0, 0.0)})

			check("Left arc target interior",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  Math.PI / 2, 3 * Math.PI / 2,
				  False, False,
				  {(-5.0, 0.0)})

			check("Clockwise arc target interior",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  Math.PI / 2, -Math.PI / 2,
				  True, False,
				  {(5.0, 0.0)})

			check("Arc target Start rejected",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  0, Math.PI / 2,
				  False, False,
				  none)

			check("Arc target End rejected",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  Math.PI / 2, Math.PI,
				  False, False,
				  none)

			check("Both arc target endpoints rejected",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  0, Math.PI,
				  False, False,
				  none)

			check("Arc target tangent interior",
				  -10, 5, 10, 5,
				  0, 0, 5,
				  0, Math.PI,
				  False, False,
				  {(0.0, 5.0)})

			check("Arc target tangent at endpoint",
				  -10, 5, 10, 5,
				  0, 0, 5,
				  0, Math.PI / 2,
				  False, False,
				  none)

			check("Major arc target two intersections",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  -Math.PI / 4, 5 * Math.PI / 4,
				  False, False,
				  {(-5.0, 0.0), (5.0, 0.0)})

			check("Arc target one endpoint and one interior",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  0, 3 * Math.PI / 2,
				  False, False,
				  {(-5.0, 0.0)})

			'-----------------------------------------
			' Line intersector endpoint acceptance.
			'-----------------------------------------

			check("Line intersector Start accepted",
				  5, 0, 10, 0,
				  0, 0, 5,
				  -Math.PI / 2, Math.PI / 2,
				  False, False,
				  {(5.0, 0.0)})

			check("Line intersector End accepted",
				  10, 0, 5, 0,
				  0, 0, 5,
				  -Math.PI / 2, Math.PI / 2,
				  False, False,
				  {(5.0, 0.0)})

			check("Line intersector extension rejected",
				  6, 0, 10, 0,
				  0, 0, 5,
				  -Math.PI / 2, Math.PI / 2,
				  False, False,
				  none)

			check("Tangent at line intersector Start",
				  0, 5, 10, 5,
				  0, 0, 5,
				  0, Math.PI,
				  False, False,
				  {(0.0, 5.0)})

			'-----------------------------------------
			' Circle target / Line intersector.
			'-----------------------------------------

			check("Circle target horizontal secant",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  0, twoPi, False, False,
				  {(-5.0, 0.0), (5.0, 0.0)})

			check("Circle target vertical secant",
				  0, -10, 0, 10,
				  0, 0, 5,
				  0, twoPi, False, False,
				  {(0.0, -5.0), (0.0, 5.0)})

			check("Clockwise circle target",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  twoPi, 0, True, False,
				  {(-5.0, 0.0), (5.0, 0.0)})

			check("Circle target tangent away from seam",
				  -10, 5, 10, 5,
				  0, 0, 5,
				  0, twoPi, False, False,
				  {(0.0, 5.0)})

			check("Circle target tangent at seam retained",
				  5, -10, 5, 10,
				  0, 0, 5,
				  0, twoPi, False, False,
				  {(5.0, 0.0)})

			check("Circle target both line endpoints",
				  -5, 0, 5, 0,
				  0, 0, 5,
				  0, twoPi, False, False,
				  {(-5.0, 0.0), (5.0, 0.0)})

			check("Circle target one line endpoint",
				  5, 0, 10, 0,
				  0, 0, 5,
				  0, twoPi, False, False,
				  {(5.0, 0.0)})

			check("Circle target no intersection",
				  -10, 6, 10, 6,
				  0, 0, 5,
				  0, twoPi, False, False,
				  none)

			'-----------------------------------------
			' Non-cardinal intersections.
			'-----------------------------------------

			Dim diagonal As Double = 5.0 / Math.Sqrt(2.0)

			check("Diagonal line through circle",
				  -10, -10, 10, 10,
				  0, 0, 5,
				  0, twoPi, False, True,
				  {(-diagonal, -diagonal),
				   (diagonal, diagonal)})

			check("Offset secant with exact intersections",
				  -10, 3, 10, 3,
				  0, 0, 5,
				  0, twoPi, False, True,
				  {(-4.0, 3.0), (4.0, 3.0)})

			Dim fractional As Double = Math.Sqrt(21.0)

			check("Offset secant with fractional intersections",
				  -10, 2, 10, 2,
				  0, 0, 5,
				  0, twoPi, False, True,
				  {(-fractional, 2.0),
				   (fractional, 2.0)})

			check("Quarter arc fractional intersection",
				  -10, 2, 10, 2,
				  0, 0, 5,
				  0, Math.PI / 2,
				  False, False,
				  {(fractional, 2.0)})

			'-----------------------------------------
			' Translated geometry.
			'-----------------------------------------

			check("Translated circle secant",
				  90, 200, 110, 200,
				  100, 200, 5,
				  0, twoPi, False, True,
				  {(95.0, 200.0), (105.0, 200.0)})

			check("Negative translated circle secant",
				  -110, -200, -90, -200,
				  -100, -200, 5,
				  0, twoPi, False, True,
				  {(-105.0, -200.0), (-95.0, -200.0)})

			check("Large translated fractional secant",
				  999990, 2000002,
				  1000010, 2000002,
				  1000000, 2000000, 5,
				  0, twoPi, False, True,
				  {(1000000.0 - fractional, 2000002.0),
				   (1000000.0 + fractional, 2000002.0)})

			check("Large translated diagonal secant",
				  999990, 1999990,
				  1000010, 2000010,
				  1000000, 2000000, 5,
				  0, twoPi, False, True,
				  {(1000000.0 - diagonal,
					2000000.0 - diagonal),
				   (1000000.0 + diagonal,
					2000000.0 + diagonal)})

			check("Large translated partial arc target",
				  999990, 2000002,
				  1000010, 2000002,
				  1000000, 2000000, 5,
				  0, Math.PI / 2,
				  False, False,
				  {(1000000.0 + fractional, 2000002.0)})

			check("Large translated tangent",
				  999990, 2000005,
				  1000010, 2000005,
				  1000000, 2000000, 5,
				  0, twoPi, False, False,
				  {(1000000.0, 2000005.0)})

			'-----------------------------------------
			' World coordinate precision protection.
			'-----------------------------------------

			check("Distinct circle intersections collapse in world",
				  1.0E+16 - 10.0, 0,
				  1.0E+16 + 10.0, 0,
				  1.0E+16, 0, 0.25,
				  0, twoPi, False, False,
				  none)

			check("Intersection collapses onto target line Start",
				  1.0E+16, 0,
				  1.0E+16 + 10.0, 0,
				  1.0E+16, 0, 0.25,
				  0, twoPi, False, True,
				  none)

			check("Intersection collapses onto target line End",
				  1.0E+16 - 10.0, 0,
				  1.0E+16, 0,
				  1.0E+16, 0, 0.25,
				  0, twoPi, False, True,
				  none)

			'-----------------------------------------
			' Numerical tolerance.
			'-----------------------------------------

			check("Line just outside circle",
				  -10, 5.0 + 0.000000001,
				  10, 5.0 + 0.000000001,
				  0, 0, 5,
				  0, twoPi, False, True,
				  none)

			check("Intersection too close to line Start",
				  5.0 - 0.0000000000001, 0, 10, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  none)

			check("Valid short line split",
				  5.0 - 0.000001, 0, 10, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  {(5.0, 0.0)})

			'-----------------------------------------
			' Degenerate geometry.
			'-----------------------------------------

			check("Zero-length line",
				  5, 0, 5, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  none)

			check("Numerically insignificant line",
				  0, 0, 0.0000000000001, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  none)

			check("Zero radius",
				  -10, 0, 10, 0,
				  0, 0, 0,
				  0, twoPi, False, True,
				  none)

			check("Negative radius",
				  -10, 0, 10, 0,
				  0, 0, -5,
				  0, twoPi, False, True,
				  none)

			check("Zero arc sweep",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  0, 0, False, True,
				  none)

			'-----------------------------------------
			' Invalid numerical values.
			'-----------------------------------------

			check("NaN line coordinate",
				  Double.NaN, 0, 10, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  none)

			check("Infinite line coordinate",
				  -10, 0, Double.PositiveInfinity, 0,
				  0, 0, 5,
				  0, twoPi, False, True,
				  none)

			check("NaN center coordinate",
				  -10, 0, 10, 0,
				  Double.NaN, 0, 5,
				  0, twoPi, False, True,
				  none)

			check("Infinite center coordinate",
				  -10, 0, 10, 0,
				  0, Double.PositiveInfinity, 5,
				  0, twoPi, False, True,
				  none)

			check("NaN radius",
				  -10, 0, 10, 0,
				  0, 0, Double.NaN,
				  0, twoPi, False, True,
				  none)

			check("Infinite radius",
				  -10, 0, 10, 0,
				  0, 0, Double.PositiveInfinity,
				  0, twoPi, False, True,
				  none)

			check("NaN arc Start angle",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  Double.NaN, Math.PI,
				  False, False,
				  none)

			check("Infinite arc End angle",
				  -10, 0, 10, 0,
				  0, 0, 5,
				  0, Double.PositiveInfinity,
				  False, False,
				  none)

			Debug.WriteLine("-------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("=====================================")

		End Sub

		Public Shared Function GetArcArcSplitPoints(
			centerAX As Double,
			centerAY As Double,
			radiusA As Double,
			startAngleA As Double,
			endAngleA As Double,
			isClockwiseA As Boolean,
			centerBX As Double,
			centerBY As Double,
			radiusB As Double,
			startAngleB As Double,
			endAngleB As Double,
			isClockwiseB As Boolean) As List(Of (X As Double, Y As Double))

			Dim result As New List(Of (X As Double, Y As Double))

			Const tolerance As Double = 0.000000000001
			Const twoPi As Double = 2.0 * Math.PI

			' Use the target center as the temporary
			' local coordinate origin.
			Dim originX As Double = centerAX
			Dim originY As Double = centerAY

			' Translate the intersector center into
			' the target's local coordinate system.
			Dim localCenterBX As Double =
				centerBX - originX

			Dim localCenterBY As Double =
				centerBY - originY

			' Calculate the supporting circle intersections
			' entirely in local coordinates.
			Dim candidates As List(Of (X As Double, Y As Double)) =
				GetSupportingCircleIntersections(
					0.0,
					0.0,
					radiusA,
					localCenterBX,
					localCenterBY,
					radiusB)

			If candidates.Count = 0 Then
				Return result
			End If

			' Determine whether the target is a partial
			' arc or a full circle.
			Dim targetSweep As Double =
				GetDirectedArcSweep(
					startAngleA,
					endAngleA,
					isClockwiseA)

			If Double.IsNaN(targetSweep) OrElse
			   Double.IsInfinity(targetSweep) OrElse
			   targetSweep <= tolerance Then

				Return result

			End If

			Dim targetIsCircle As Boolean =
				targetSweep >= twoPi - tolerance

			For Each candidate In candidates

				' Validate the actual target boundaries.
				'
				' Partial arc endpoints are excluded.
				' Full-circle intersections are retained
				' for subsequent circle split processing.
				If Not IsPointOnSplitArc(
					0.0,
					0.0,
					radiusA,
					startAngleA,
					endAngleA,
					isClockwiseA,
					candidate.X,
					candidate.Y,
					includeEndpoints:=False) Then

					Continue For

				End If

				' Validate the actual intersector boundaries.
				'
				' Intersector endpoints are permitted.
				If Not IsPointOnSplitArc(
					localCenterBX,
					localCenterBY,
					radiusB,
					startAngleB,
					endAngleB,
					isClockwiseB,
					candidate.X,
					candidate.Y,
					includeEndpoints:=True) Then

					Continue For

				End If

				' Translate the validated intersection
				' back into world coordinates.
				Dim worldX As Double =
					originX + candidate.X

				Dim worldY As Double =
					originY + candidate.Y

				' Reject invalid world coordinates.
				If Double.IsNaN(worldX) OrElse
				   Double.IsInfinity(worldX) OrElse
				   Double.IsNaN(worldY) OrElse
				   Double.IsInfinity(worldY) Then

					result.Clear()
					Return result

				End If

				' Protect partial arc target endpoints
				' against world coordinate precision collapse.
				If Not targetIsCircle Then

					Dim arcStart As PointD =
						PointOnCircleD(
							New PointD(centerAX, centerAY),
							radiusA,
							startAngleA)

					Dim arcEnd As PointD =
						PointOnCircleD(
							New PointD(centerAX, centerAY),
							radiusA,
							endAngleA)

					If (worldX = arcStart.X AndAlso
						worldY = arcStart.Y) OrElse
					   (worldX = arcEnd.X AndAlso
						worldY = arcEnd.Y) Then

						result.Clear()
						Return result

					End If

				End If

				' Reject distinct local intersections that
				' collapse into identical world coordinates.
				If result.Any(
					Function(p) p.X = worldX AndAlso
								p.Y = worldY) Then

					result.Clear()
					Return result

				End If

				result.Add((worldX, worldY))

			Next

			Return result

		End Function

		Public Shared Sub TestArcArcSplitPoints()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Const tolerance As Double = 0.000000001
			Const twoPi As Double = 2.0 * Math.PI

			Dim check As Action(Of String,
								   Double, Double, Double,
								   Double, Double, Boolean,
								   Double, Double, Double,
								   Double, Double, Boolean,
								   (X As Double, Y As Double)()) =
				Sub(description,
					ax, ay, ar, asa, aea, acw,
					bx, by, br, bsa, bea, bcw,
					expected)

					Dim actual =
						GetArcArcSplitPoints(
							ax, ay, ar, asa, aea, acw,
							bx, by, br, bsa, bea, bcw)

					Dim success As Boolean =
						actual.Count = expected.Length

					If success Then

						Dim unmatched = actual.ToList()

						For Each expectedPoint In expected

							Dim matchIndex As Integer =
								unmatched.FindIndex(
									Function(p)
										Return Math.Abs(
											p.X - expectedPoint.X) <= tolerance AndAlso
											Math.Abs(
											p.Y - expectedPoint.Y) <= tolerance
									End Function)

							If matchIndex < 0 Then

								success = False
								Exit For

							End If

							unmatched.RemoveAt(matchIndex)

						Next

					End If

					If success Then
						passed += 1
					Else
						failed += 1
					End If

					Debug.WriteLine(
						$"{If(success, "PASS", "FAIL")} | " &
						$"{description} | " &
						$"Expected={expected.Length} | " &
						$"Actual={actual.Count}")

					If Not success Then

						For Each p In actual

							Debug.WriteLine(
								$"    Actual X={p.X:F12} Y={p.Y:F12}")

						Next

					End If

				End Sub

			Dim none As (X As Double, Y As Double)() =
				New(X As Double, Y As Double)() {}

			Dim upperAngle As Double = Math.Atan2(4.0, 3.0)
			Dim lowerAngle As Double = -upperAngle

			Dim intersectorUpperAngle As Double =
				Math.Atan2(4.0, -3.0)

			Dim intersectorLowerAngle As Double =
				-intersectorUpperAngle

			Debug.WriteLine("")
			Debug.WriteLine(
				"===== ARC / ARC SPLIT INTERSECTION TESTS =====")

			'-----------------------------------------
			' Circle target / Circle intersector.
			'-----------------------------------------

			check("Horizontal circle secant",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, 0, twoPi, False,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("Vertical circle secant",
				  0, 0, 5, 0, twoPi, False,
				  0, 6, 5, 0, twoPi, False,
				  {(-4.0, 3.0), (4.0, 3.0)})

			check("Reversed circle positions",
				  6, 0, 5, 0, twoPi, False,
				  0, 0, 5, 0, twoPi, False,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("Clockwise target circle",
				  0, 0, 5, twoPi, 0, True,
				  6, 0, 5, 0, twoPi, False,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("Clockwise intersector circle",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, twoPi, 0, True,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("Unequal radii secant",
				  0, 0, 5, 0, twoPi, False,
				  3, 0, 4, 0, twoPi, False,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("External tangency at target seam",
				  0, 0, 5, 0, twoPi, False,
				  10, 0, 5, 0, twoPi, False,
				  {(5.0, 0.0)})

			check("External tangency away from seam",
				  0, 0, 5, 0, twoPi, False,
				  0, 10, 5, 0, twoPi, False,
				  {(0.0, 5.0)})

			check("Internal tangency",
				  0, 0, 5, 0, twoPi, False,
				  3, 0, 2, 0, twoPi, False,
				  {(5.0, 0.0)})

			check("Internal tangency reversed",
				  3, 0, 2, 0, twoPi, False,
				  0, 0, 5, 0, twoPi, False,
				  {(5.0, 0.0)})

			check("Externally separated circles",
				  0, 0, 5, 0, twoPi, False,
				  11, 0, 5, 0, twoPi, False,
				  none)

			check("Completely contained circle",
				  0, 0, 5, 0, twoPi, False,
				  1, 0, 2, 0, twoPi, False,
				  none)

			'-----------------------------------------
			' Arc target / Circle intersector.
			'-----------------------------------------

			check("Upper semicircle target",
				  0, 0, 5, 0, Math.PI, False,
				  6, 0, 5, 0, twoPi, False,
				  {(3.0, 4.0)})

			check("Lower semicircle target",
				  0, 0, 5, Math.PI, twoPi, False,
				  6, 0, 5, 0, twoPi, False,
				  {(3.0, -4.0)})

			check("Right semicircle target",
				  0, 0, 5, -Math.PI / 2, Math.PI / 2, False,
				  6, 0, 5, 0, twoPi, False,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("Clockwise upper semicircle target",
				  0, 0, 5, Math.PI, 0, True,
				  6, 0, 5, 0, twoPi, False,
				  {(3.0, 4.0)})

			check("Target arc excludes both candidates",
				  0, 0, 5, Math.PI / 2, 3 * Math.PI / 2, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("Target arc Start rejected",
				  0, 0, 5, upperAngle, Math.PI, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("Target arc End rejected",
				  0, 0, 5, 0, upperAngle, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("Both target arc endpoints rejected",
				  0, 0, 5, lowerAngle, upperAngle, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("One target endpoint and one interior",
				  0, 0, 5, lowerAngle, Math.PI / 2, False,
				  6, 0, 5, 0, twoPi, False,
				  {(3.0, 4.0)})

			check("Target arc interior tangency",
				  0, 0, 5, 0, Math.PI, False,
				  0, 10, 5, 0, twoPi, False,
				  {(0.0, 5.0)})

			check("Target arc endpoint tangency rejected",
				  0, 0, 5, 0, Math.PI / 2, False,
				  0, 10, 5, 0, twoPi, False,
				  none)

			check("Tangency outside target arc",
				  0, 0, 5, Math.PI, twoPi, False,
				  0, 10, 5, 0, twoPi, False,
				  none)

			'-----------------------------------------
			' Circle target / Arc intersector.
			'-----------------------------------------

			check("Upper intersector semicircle",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, 0, Math.PI, False,
				  {(3.0, 4.0)})

			check("Lower intersector semicircle",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, Math.PI, twoPi, False,
				  {(3.0, -4.0)})

			check("Left intersector semicircle",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, Math.PI / 2, 3 * Math.PI / 2, False,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("Clockwise intersector semicircle",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, Math.PI, 0, True,
				  {(3.0, 4.0)})

			check("Intersector arc excludes both candidates",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, -Math.PI / 2, Math.PI / 2, False,
				  none)

			check("Intersector arc Start accepted",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, intersectorUpperAngle, Math.PI, False,
				  {(3.0, 4.0)})

			check("Intersector arc End accepted",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, 0, intersectorUpperAngle, False,
				  {(3.0, 4.0)})

			check("Both intersector arc endpoints accepted",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5,
				  intersectorUpperAngle,
				  intersectorLowerAngle,
				  False,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("Intersector endpoint tangency accepted",
				  0, 0, 5, 0, twoPi, False,
				  10, 0, 5, 0, Math.PI, False,
				  {(5.0, 0.0)})

			check("Tangency outside intersector arc",
				  0, 0, 5, 0, twoPi, False,
				  10, 0, 5, -Math.PI / 2, Math.PI / 2, False,
				  none)

			'-----------------------------------------
			' Arc target / Arc intersector.
			'-----------------------------------------

			check("Both upper semicircles",
				  0, 0, 5, 0, Math.PI, False,
				  6, 0, 5, 0, Math.PI, False,
				  {(3.0, 4.0)})

			check("Both lower semicircles",
				  0, 0, 5, Math.PI, twoPi, False,
				  6, 0, 5, Math.PI, twoPi, False,
				  {(3.0, -4.0)})

			check("Opposite semicircles",
				  0, 0, 5, 0, Math.PI, False,
				  6, 0, 5, Math.PI, twoPi, False,
				  none)

			check("Both arcs contain two intersections",
				  0, 0, 5, -Math.PI / 2, Math.PI / 2, False,
				  6, 0, 5, Math.PI / 2, 3 * Math.PI / 2, False,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("Both arcs clockwise",
				  0, 0, 5, Math.PI / 2, -Math.PI / 2, True,
				  6, 0, 5, 3 * Math.PI / 2, Math.PI / 2, True,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("Mixed arc directions",
				  0, 0, 5, -Math.PI / 2, Math.PI / 2, False,
				  6, 0, 5, 3 * Math.PI / 2, Math.PI / 2, True,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("Target interior and intersector endpoint",
				  0, 0, 5, 0, Math.PI, False,
				  6, 0, 5, intersectorUpperAngle, Math.PI, False,
				  {(3.0, 4.0)})

			check("Target endpoint and intersector interior",
				  0, 0, 5, upperAngle, Math.PI, False,
				  6, 0, 5, 0, Math.PI, False,
				  none)

			check("Shared endpoints rejected",
				  0, 0, 5, lowerAngle, upperAngle, False,
				  6, 0, 5,
				  intersectorUpperAngle,
				  intersectorLowerAngle,
				  False,
				  none)

			check("Interior tangency on both arcs",
				  0, 0, 5, -Math.PI / 2, Math.PI / 2, False,
				  10, 0, 5, Math.PI / 2, 3 * Math.PI / 2, False,
				  {(5.0, 0.0)})

			'-----------------------------------------
			' Coincident and concentric geometry.
			'-----------------------------------------

			check("Identical circles",
				  0, 0, 5, 0, twoPi, False,
				  0, 0, 5, 0, twoPi, False,
				  none)

			check("Identical circles opposite directions",
				  0, 0, 5, 0, twoPi, False,
				  0, 0, 5, twoPi, 0, True,
				  none)

			check("Concentric unequal circles",
				  0, 0, 5, 0, twoPi, False,
				  0, 0, 3, 0, twoPi, False,
				  none)

			check("Coincident partial arcs",
				  0, 0, 5, 0, Math.PI, False,
				  0, 0, 5, 0, Math.PI, False,
				  none)

			check("Overlapping partial arcs",
				  0, 0, 5, 0, Math.PI, False,
				  0, 0, 5, Math.PI / 2, 3 * Math.PI / 2, False,
				  none)

			check("Disjoint arcs on same circle",
				  0, 0, 5, 0, Math.PI / 4, False,
				  0, 0, 5, Math.PI, 5 * Math.PI / 4, False,
				  none)

			check("Nearly concentric circles rejected",
				  0, 0, 5, 0, twoPi, False,
				  0.0000000000001, 0, 5, 0, twoPi, False,
				  none)

			'-----------------------------------------
			' Zero crossing and shifted angles.
			'-----------------------------------------

			check("CCW target crossing zero",
				  0, 0, 5, 3 * Math.PI / 2, Math.PI / 2, False,
				  6, 0, 5, 0, twoPi, False,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("CW target crossing zero",
				  0, 0, 5, Math.PI / 2, 3 * Math.PI / 2, True,
				  6, 0, 5, 0, twoPi, False,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("Shifted target arc angles",
				  0, 0, 5, twoPi, twoPi + Math.PI, False,
				  6, 0, 5, 0, twoPi, False,
				  {(3.0, 4.0)})

			check("Shifted intersector arc angles",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, twoPi, twoPi + Math.PI, False,
				  {(3.0, 4.0)})

			check("Shifted full-circle target",
				  0, 0, 5, Math.PI / 4, twoPi + Math.PI / 4, False,
				  6, 0, 5, 0, twoPi, False,
				  {(3.0, 4.0), (3.0, -4.0)})

			check("Shifted clockwise full-circle intersector",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, twoPi + Math.PI / 4, Math.PI / 4, True,
				  {(3.0, 4.0), (3.0, -4.0)})

			'-----------------------------------------
			' Non-cardinal and translated geometry.
			'-----------------------------------------

			Dim fractional As Double = Math.Sqrt(21.0)

			check("Fractional circle intersections",
				  0, 0, 5, 0, twoPi, False,
				  4, 0, 5, 0, twoPi, False,
				  {(2.0, fractional), (2.0, -fractional)})

			check("Translated circle intersections",
				  100, 200, 5, 0, twoPi, False,
				  106, 200, 5, 0, twoPi, False,
				  {(103.0, 204.0), (103.0, 196.0)})

			check("Negative translated intersections",
				  -100, -200, 5, 0, twoPi, False,
				  -94, -200, 5, 0, twoPi, False,
				  {(-97.0, -196.0), (-97.0, -204.0)})

			check("Large translated fractional intersections",
				  1000000, 2000000, 5, 0, twoPi, False,
				  1000004, 2000000, 5, 0, twoPi, False,
				  {(1000002.0, 2000000.0 + fractional),
				   (1000002.0, 2000000.0 - fractional)})

			check("Large translated partial arc target",
				  1000000, 2000000, 5, 0, Math.PI, False,
				  1000004, 2000000, 5, 0, twoPi, False,
				  {(1000002.0, 2000000.0 + fractional)})

			check("Large translated partial arc intersector",
				  1000000, 2000000, 5, 0, twoPi, False,
				  1000004, 2000000, 5, 0, Math.PI, False,
				  {(1000002.0, 2000000.0 + fractional)})

			check("Large translated tangency",
				  1000000, 2000000, 5, 0, twoPi, False,
				  1000010, 2000000, 5, 0, twoPi, False,
				  {(1000005.0, 2000000.0)})

			'-----------------------------------------
			' World coordinate precision protection.
			'-----------------------------------------

			check("Distinct intersections collapse in world",
				  0, 1.0E+16, 0.25, 0, twoPi, False,
				  0.25, 1.0E+16, 0.25, 0, twoPi, False,
				  none)

			check("Intersection collapses onto target Start",
				  1.0E+16, 0, 0.25, 0, Math.PI, False,
				  1.0E+16, 0.25, 0.25, 0, twoPi, False,
				  none)

			'-----------------------------------------
			' Numerical tolerance.
			'-----------------------------------------

			check("Circles just externally separated",
				  0, 0, 5, 0, twoPi, False,
				  10.0 + 0.000000001, 0, 5, 0, twoPi, False,
				  none)

			check("Circle just inside internal tangency",
				  0, 0, 5, 0, twoPi, False,
				  3.0 - 0.000000001, 0, 2, 0, twoPi, False,
				  none)

			check("Target intersection too close to Start",
				  0, 0, 5, upperAngle - 0.0000000000001, Math.PI, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("Valid short target arc split",
				  0, 0, 5, upperAngle - 0.000001, Math.PI, False,
				  6, 0, 5, 0, twoPi, False,
				  {(3.0, 4.0)})

			'-----------------------------------------
			' Degenerate geometry.
			'-----------------------------------------

			check("Zero target radius",
				  0, 0, 0, 0, twoPi, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("Negative target radius",
				  0, 0, -5, 0, twoPi, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("Zero intersector radius",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 0, 0, twoPi, False,
				  none)

			check("Negative intersector radius",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, -5, 0, twoPi, False,
				  none)

			check("Zero target arc sweep",
				  0, 0, 5, 0, 0, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("Zero intersector arc sweep",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, 0, 0, False,
				  none)

			'-----------------------------------------
			' Invalid numerical values.
			'-----------------------------------------

			check("NaN target center",
				  Double.NaN, 0, 5, 0, twoPi, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("Infinite target center",
				  0, Double.PositiveInfinity, 5, 0, twoPi, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("NaN intersector center",
				  0, 0, 5, 0, twoPi, False,
				  Double.NaN, 0, 5, 0, twoPi, False,
				  none)

			check("Infinite intersector center",
				  0, 0, 5, 0, twoPi, False,
				  6, Double.PositiveInfinity, 5, 0, twoPi, False,
				  none)

			check("NaN target radius",
				  0, 0, Double.NaN, 0, twoPi, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("Infinite target radius",
				  0, 0, Double.PositiveInfinity, 0, twoPi, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("NaN intersector radius",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, Double.NaN, 0, twoPi, False,
				  none)

			check("Infinite intersector radius",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, Double.PositiveInfinity, 0, twoPi, False,
				  none)

			check("NaN target Start angle",
				  0, 0, 5, Double.NaN, Math.PI, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("Infinite target End angle",
				  0, 0, 5, 0, Double.PositiveInfinity, False,
				  6, 0, 5, 0, twoPi, False,
				  none)

			check("NaN intersector Start angle",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, Double.NaN, Math.PI, False,
				  none)

			check("Infinite intersector End angle",
				  0, 0, 5, 0, twoPi, False,
				  6, 0, 5, 0, Double.PositiveInfinity, False,
				  none)

			Debug.WriteLine("-------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("=====================================")

		End Sub

		Public Shared Function GetArcSplitParameter(
			centerX As Double,
			centerY As Double,
			startAngle As Double,
			endAngle As Double,
			isClockwise As Boolean,
			pointX As Double,
			pointY As Double) As Double

			Const tolerance As Double = 0.000000000001
			Const TwoPi As Double = Math.PI * 2.0

			' Determine the original directed sweep.
			Dim sweep As Double =
				GetDirectedArcSweep(
					startAngle,
					endAngle,
					isClockwise)

			If Double.IsNaN(sweep) OrElse
			   Double.IsInfinity(sweep) OrElse
			   sweep <= tolerance Then

				Return Double.NaN

			End If

			' Calculate the vector from the center
			' to the previously validated split location.
			Dim dx As Double = pointX - centerX
			Dim dy As Double = pointY - centerY

			If Double.IsNaN(dx) OrElse
			   Double.IsInfinity(dx) OrElse
			   Double.IsNaN(dy) OrElse
			   Double.IsInfinity(dy) Then

				Return Double.NaN

			End If

			If dx = 0.0 AndAlso dy = 0.0 Then
				Return Double.NaN
			End If

			' Determine the split location angle.
			Dim pointAngle As Double =
				Math.Atan2(dy, dx)

			' Normalize the original start angle.
			Dim normalizedStart As Double =
				startAngle Mod TwoPi

			If normalizedStart < 0.0 Then
				normalizedStart += TwoPi
			End If

			' Calculate angular travel in the
			' original direction of travel.
			Dim angularDistance As Double

			If isClockwise Then

				angularDistance =
					normalizedStart - pointAngle

			Else

				angularDistance =
					pointAngle - normalizedStart

			End If

			angularDistance = angularDistance Mod TwoPi

			If angularDistance < 0.0 Then
				angularDistance += TwoPi
			End If

			' Return the normalized travel parameter.
			Return angularDistance / sweep

		End Function

		Public Shared Sub TestArcSplitParameter()

			Debug.WriteLine("===== ARC SPLIT PARAMETER TEST =====")

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Const tolerance As Double = 0.000000000001
			Const radius As Double = 5.0
			Const deg As Double = Math.PI / 180.0

			Dim check As Action(Of String, Double, Double) =
				Sub(description, expected, actual)

					Dim success As Boolean

					If Double.IsNaN(expected) Then
						success = Double.IsNaN(actual)
					Else
						success =
							Math.Abs(expected - actual) <= tolerance
					End If

					If success Then
						passed += 1
					Else
						failed += 1
					End If

					Debug.WriteLine(
						$"{If(success, "PASS", "FAIL")} | " &
						$"{description} | " &
						$"Expected={expected:F14} | " &
						$"Actual={actual:F14}")

				End Sub

			Dim checkPoint As Action(Of String,
										Double,
										Double,
										Boolean,
										Double,
										Double) =
				Sub(description,
					startDegrees,
					endDegrees,
					clockwise,
					pointDegrees,
					expected)

					Dim point As PointD =
						PointOnCircleD(
							New PointD(0.0, 0.0),
							radius,
							pointDegrees * deg)

					check(
						description,
						expected,
						GetArcSplitParameter(
							0.0,
							0.0,
							startDegrees * deg,
							endDegrees * deg,
							clockwise,
							point.X,
							point.Y))

				End Sub

			'----------------------------------------
			' CCW partial arcs
			'----------------------------------------
			checkPoint("CCW start", 0, 90, False, 0, 0)
			checkPoint("CCW quarter", 0, 90, False, 22.5, 0.25)
			checkPoint("CCW midpoint", 0, 90, False, 45, 0.5)
			checkPoint("CCW three quarters", 0, 90, False, 67.5, 0.75)
			checkPoint("CCW end", 0, 90, False, 90, 1)

			'----------------------------------------
			' CW partial arcs
			'----------------------------------------
			checkPoint("CW start", 90, 0, True, 90, 0)
			checkPoint("CW quarter", 90, 0, True, 67.5, 0.25)
			checkPoint("CW midpoint", 90, 0, True, 45, 0.5)
			checkPoint("CW three quarters", 90, 0, True, 22.5, 0.75)
			checkPoint("CW end", 90, 0, True, 0, 1)

			'----------------------------------------
			' Major arcs
			'----------------------------------------
			checkPoint("CCW major quarter", 90, 0, False, 157.5, 0.25)
			checkPoint("CCW major midpoint", 90, 0, False, 225, 0.5)
			checkPoint("CCW major three quarters", 90, 0, False, 292.5, 0.75)

			checkPoint("CW major quarter", 0, 90, True, -67.5, 0.25)
			checkPoint("CW major midpoint", 0, 90, True, -135, 0.5)
			checkPoint("CW major three quarters", 0, 90, True, -202.5, 0.75)

			'----------------------------------------
			' Zero crossings
			'----------------------------------------
			checkPoint("CCW wrap quarter", 350, 10, False, 355, 0.25)
			checkPoint("CCW wrap midpoint", 350, 10, False, 0, 0.5)
			checkPoint("CCW wrap three quarters", 350, 10, False, 5, 0.75)

			checkPoint("CW wrap quarter", 10, 350, True, 5, 0.25)
			checkPoint("CW wrap midpoint", 10, 350, True, 0, 0.5)
			checkPoint("CW wrap three quarters", 10, 350, True, 355, 0.75)

			'----------------------------------------
			' Negative and shifted angles
			'----------------------------------------
			checkPoint("CCW negative start", -30, 30, False, 0, 0.5)
			checkPoint("CW negative end", 30, -30, True, 0, 0.5)
			checkPoint("CCW shifted arc", 370, 400, False, 385, 0.5)
			checkPoint("CW shifted arc", 400, 370, True, 385, 0.5)

			'----------------------------------------
			' Full circles
			'----------------------------------------
			checkPoint("CCW circle start", 0, 360, False, 0, 0)
			checkPoint("CCW circle quarter", 0, 360, False, 90, 0.25)
			checkPoint("CCW circle midpoint", 0, 360, False, 180, 0.5)
			checkPoint("CCW circle three quarters", 0, 360, False, 270, 0.75)

			checkPoint("CW circle start", 360, 0, True, 0, 0)
			checkPoint("CW circle quarter", 360, 0, True, 270, 0.25)
			checkPoint("CW circle midpoint", 360, 0, True, 180, 0.5)
			checkPoint("CW circle three quarters", 360, 0, True, 90, 0.75)

			checkPoint("CCW shifted circle quarter", 45, 405, False, 135, 0.25)
			checkPoint("CCW shifted circle midpoint", 45, 405, False, 225, 0.5)
			checkPoint("CW shifted circle quarter", 405, 45, True, 315, 0.25)
			checkPoint("CW shifted circle midpoint", 405, 45, True, 225, 0.5)

			'----------------------------------------
			' Parameters outside partial arcs
			' No clamping to the original sweep.
			'----------------------------------------
			checkPoint("CCW outside arc", 0, 90, False, 180, 2)
			checkPoint("CW outside arc", 90, 0, True, -90, 2)
			checkPoint("CCW before start", 0, 90, False, 270, 3)
			checkPoint("CW before start", 90, 0, True, 180, 3)

			'----------------------------------------
			' Near-endpoint precision
			' No snapping to Start or End.
			'----------------------------------------
			checkPoint(
				"CCW near start",
				0, 90, False,
				0.000001,
				0.000001 / 90.0)

			checkPoint(
				"CCW near end",
				0, 90, False,
				89.999999,
				89.999999 / 90.0)

			checkPoint(
				"CW near start",
				90, 0, True,
				89.999999,
				0.000001 / 90.0)

			checkPoint(
				"CW near end",
				90, 0, True,
				0.000001,
				89.999999 / 90.0)

			'----------------------------------------
			' Translated coordinates
			'----------------------------------------
			check(
				"Translated CCW quarter",
				0.25,
				GetArcSplitParameter(
					1000000.0, 2000000.0,
					0, 2.0 * Math.PI,
					False,
					1000000.0, 2000005.0))

			check(
				"Translated CW quarter",
				0.25,
				GetArcSplitParameter(
					1000000.0, 2000000.0,
					2.0 * Math.PI, 0,
					True,
					1000000.0, 1999995.0))

			check(
				"Translated CCW midpoint",
				0.5,
				GetArcSplitParameter(
					1000000.0, 2000000.0,
					0, Math.PI,
					False,
					1000000.0, 2000005.0))

			check(
				"Translated CW midpoint",
				0.5,
				GetArcSplitParameter(
					1000000.0, 2000000.0,
					Math.PI, 0,
					True,
					1000000.0, 2000005.0))

			'----------------------------------------
			' Invalid inputs
			'----------------------------------------
			check(
				"Candidate at center",
				Double.NaN,
				GetArcSplitParameter(
					0, 0, 0, Math.PI, False, 0, 0))

			check(
				"CCW zero sweep",
				Double.NaN,
				GetArcSplitParameter(
					0, 0, 0, 0, False, 5, 0))

			check(
				"CW zero sweep",
				Double.NaN,
				GetArcSplitParameter(
					0, 0, 0, 0, True, 5, 0))

			check(
				"Invalid center X",
				Double.NaN,
				GetArcSplitParameter(
					Double.NaN, 0, 0, Math.PI, False, 5, 0))

			check(
				"Invalid center Y",
				Double.NaN,
				GetArcSplitParameter(
					0, Double.PositiveInfinity,
					0, Math.PI, False, 5, 0))

			check(
				"Invalid point X",
				Double.NaN,
				GetArcSplitParameter(
					0, 0, 0, Math.PI, False, Double.NaN, 0))

			check(
				"Invalid point Y",
				Double.NaN,
				GetArcSplitParameter(
					0, 0, 0, Math.PI,
					False, 5, Double.PositiveInfinity))

			check(
				"Invalid start angle",
				Double.NaN,
				GetArcSplitParameter(
					0, 0, Double.NaN, Math.PI, False, 5, 0))

			check(
				"Invalid end angle",
				Double.NaN,
				GetArcSplitParameter(
					0, 0, 0, Double.PositiveInfinity, False, 5, 0))

			Debug.WriteLine("------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("====================================")

		End Sub

		Public Shared Function GetLineSplitParameter(
	startX As Double,
	startY As Double,
	endX As Double,
	endY As Double,
	pointX As Double,
	pointY As Double) As Double

			Const tolerance As Double = 0.000000000001

			' Calculate the original line direction.
			Dim dx As Double = endX - startX
			Dim dy As Double = endY - startY

			Dim length As Double =
				Math.Sqrt(dx * dx + dy * dy)

			' Reject invalid or degenerate geometry.
			If Double.IsNaN(length) OrElse
			   Double.IsInfinity(length) OrElse
			   length <= tolerance Then

				Return Double.NaN

			End If

			' Calculate the vector from the original
			' Start to the previously validated split location.
			Dim vx As Double = pointX - startX
			Dim vy As Double = pointY - startY

			If Double.IsNaN(vx) OrElse
			   Double.IsInfinity(vx) OrElse
			   Double.IsNaN(vy) OrElse
			   Double.IsInfinity(vy) Then

				Return Double.NaN

			End If

			' Normalize the original line direction.
			Dim ux As Double = dx / length
			Dim uy As Double = dy / length

			' Calculate travel along the original line.
			Dim distanceFromStart As Double =
				vx * ux + vy * uy

			If Double.IsNaN(distanceFromStart) OrElse
			   Double.IsInfinity(distanceFromStart) Then

				Return Double.NaN

			End If

			' Return the normalized travel parameter.
			Dim parameter As Double =
				distanceFromStart / length

			If Double.IsNaN(parameter) OrElse
			   Double.IsInfinity(parameter) Then

				Return Double.NaN

			End If

			Return parameter

		End Function

		Public Shared Sub TestLineSplitParameter()

			Debug.WriteLine("===== LINE SPLIT PARAMETER TEST =====")

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Const tolerance As Double = 0.000000000001

			Dim check As Action(Of String, Double, Double) =
				Sub(description, expected, actual)

					Dim success As Boolean

					If Double.IsNaN(expected) Then
						success = Double.IsNaN(actual)
					Else
						success =
							Math.Abs(expected - actual) <= tolerance
					End If

					If success Then
						passed += 1
					Else
						failed += 1
					End If

					Debug.WriteLine(
						$"{If(success, "PASS", "FAIL")} | " &
						$"{description} | " &
						$"Expected={expected:F14} | " &
						$"Actual={actual:F14}")

				End Sub

			Dim checkPoint As Action(Of String,
										Double, Double,
										Double, Double,
										Double, Double,
										Double) =
				Sub(description,
					startX, startY,
					endX, endY,
					pointX, pointY,
					expected)

					check(
						description,
						expected,
						GetLineSplitParameter(
							startX, startY,
							endX, endY,
							pointX, pointY))

				End Sub

			'----------------------------------------
			' Horizontal forward
			'----------------------------------------
			checkPoint("Horizontal start", 0, 0, 10, 0, 0, 0, 0)
			checkPoint("Horizontal quarter", 0, 0, 10, 0, 2.5, 0, 0.25)
			checkPoint("Horizontal midpoint", 0, 0, 10, 0, 5, 0, 0.5)
			checkPoint("Horizontal three quarters", 0, 0, 10, 0, 7.5, 0, 0.75)
			checkPoint("Horizontal end", 0, 0, 10, 0, 10, 0, 1)

			'----------------------------------------
			' Horizontal reversed
			'----------------------------------------
			checkPoint("Reversed horizontal start", 10, 0, 0, 0, 10, 0, 0)
			checkPoint("Reversed horizontal quarter", 10, 0, 0, 0, 7.5, 0, 0.25)
			checkPoint("Reversed horizontal midpoint", 10, 0, 0, 0, 5, 0, 0.5)
			checkPoint("Reversed horizontal three quarters", 10, 0, 0, 0, 2.5, 0, 0.75)
			checkPoint("Reversed horizontal end", 10, 0, 0, 0, 0, 0, 1)

			'----------------------------------------
			' Vertical forward
			'----------------------------------------
			checkPoint("Vertical start", 0, 0, 0, 10, 0, 0, 0)
			checkPoint("Vertical quarter", 0, 0, 0, 10, 0, 2.5, 0.25)
			checkPoint("Vertical midpoint", 0, 0, 0, 10, 0, 5, 0.5)
			checkPoint("Vertical three quarters", 0, 0, 0, 10, 0, 7.5, 0.75)
			checkPoint("Vertical end", 0, 0, 0, 10, 0, 10, 1)

			'----------------------------------------
			' Vertical reversed
			'----------------------------------------
			checkPoint("Reversed vertical start", 0, 10, 0, 0, 0, 10, 0)
			checkPoint("Reversed vertical quarter", 0, 10, 0, 0, 0, 7.5, 0.25)
			checkPoint("Reversed vertical midpoint", 0, 10, 0, 0, 0, 5, 0.5)
			checkPoint("Reversed vertical three quarters", 0, 10, 0, 0, 0, 2.5, 0.75)
			checkPoint("Reversed vertical end", 0, 10, 0, 0, 0, 0, 1)

			'----------------------------------------
			' Diagonal directions
			'----------------------------------------
			checkPoint("Positive diagonal quarter", 0, 0, 8, 4, 2, 1, 0.25)
			checkPoint("Positive diagonal midpoint", 0, 0, 8, 4, 4, 2, 0.5)
			checkPoint("Positive diagonal three quarters", 0, 0, 8, 4, 6, 3, 0.75)

			checkPoint("Reversed diagonal quarter", 8, 4, 0, 0, 6, 3, 0.25)
			checkPoint("Reversed diagonal midpoint", 8, 4, 0, 0, 4, 2, 0.5)
			checkPoint("Reversed diagonal three quarters", 8, 4, 0, 0, 2, 1, 0.75)

			checkPoint("Negative slope quarter", 0, 8, 4, 0, 1, 6, 0.25)
			checkPoint("Negative slope midpoint", 0, 8, 4, 0, 2, 4, 0.5)
			checkPoint("Negative slope three quarters", 0, 8, 4, 0, 3, 2, 0.75)

			checkPoint("Reversed negative slope quarter", 4, 0, 0, 8, 3, 2, 0.25)
			checkPoint("Reversed negative slope midpoint", 4, 0, 0, 8, 2, 4, 0.5)
			checkPoint("Reversed negative slope three quarters", 4, 0, 0, 8, 1, 6, 0.75)

			'----------------------------------------
			' Negative coordinates
			'----------------------------------------
			checkPoint("Negative coordinates quarter", -10, -10, -2, -6, -8, -9, 0.25)
			checkPoint("Negative coordinates midpoint", -10, -10, -2, -6, -6, -8, 0.5)
			checkPoint("Negative coordinates three quarters", -10, -10, -2, -6, -4, -7, 0.75)

			'----------------------------------------
			' Outside original line boundaries
			' No parameter clamping.
			'----------------------------------------
			checkPoint("Before start", 0, 0, 10, 0, -5, 0, -0.5)
			checkPoint("Beyond end", 0, 0, 10, 0, 15, 0, 1.5)
			checkPoint("Reversed before start", 10, 0, 0, 0, 15, 0, -0.5)
			checkPoint("Reversed beyond end", 10, 0, 0, 0, -5, 0, 1.5)

			'----------------------------------------
			' Near-endpoint precision
			' No endpoint snapping.
			'----------------------------------------
			checkPoint("Near start", 0, 0, 1, 0, 0.00000001, 0, 0.00000001)
			checkPoint("Near end", 0, 0, 1, 0, 0.99999999, 0, 0.99999999)
			checkPoint("Reversed near start", 1, 0, 0, 0, 0.99999999, 0, 0.00000001)
			checkPoint("Reversed near end", 1, 0, 0, 0, 0.00000001, 0, 0.99999999)

			'----------------------------------------
			' Translated coordinates
			'----------------------------------------
			checkPoint(
				"Translated horizontal quarter",
				1000000, 2000000,
				1000010, 2000000,
				1000002.5, 2000000,
				0.25)

			checkPoint(
				"Translated vertical midpoint",
				1000000, 2000000,
				1000000, 2000010,
				1000000, 2000005,
				0.5)

			checkPoint(
				"Translated diagonal three quarters",
				1000000, 2000000,
				1000008, 2000004,
				1000006, 2000003,
				0.75)

			checkPoint(
				"Translated reversed diagonal quarter",
				1000008, 2000004,
				1000000, 2000000,
				1000006, 2000003,
				0.25)

			'----------------------------------------
			' Projection without boundary validation
			'----------------------------------------
			checkPoint("Off-line horizontal projection", 0, 0, 10, 0, 2.5, 3, 0.25)
			checkPoint("Off-line vertical projection", 0, 0, 0, 10, 3, 5, 0.5)
			checkPoint("Off-line diagonal projection", 0, 0, 10, 10, 2, 8, 0.5)

			'----------------------------------------
			' Degenerate geometry
			'----------------------------------------
			checkPoint("Zero-length line", 0, 0, 0, 0, 0, 0, Double.NaN)

			checkPoint(
				"Length below tolerance",
				0, 0, 0.0000000000001, 0,
				0, 0, Double.NaN)

			checkPoint(
				"Length at tolerance",
				0, 0, tolerance, 0,
				0, 0, Double.NaN)

			checkPoint(
				"Length above tolerance",
				0, 0, tolerance * 2, 0,
				tolerance, 0, 0.5)

			'----------------------------------------
			' Invalid inputs
			'----------------------------------------
			checkPoint("Invalid start X", Double.NaN, 0, 10, 0, 5, 0, Double.NaN)
			checkPoint("Invalid start Y", 0, Double.PositiveInfinity, 10, 0, 5, 0, Double.NaN)
			checkPoint("Invalid end X", 0, 0, Double.NaN, 0, 5, 0, Double.NaN)
			checkPoint("Invalid end Y", 0, 0, 10, Double.NegativeInfinity, 5, 0, Double.NaN)
			checkPoint("Invalid point X", 0, 0, 10, 0, Double.NaN, 0, Double.NaN)
			checkPoint("Invalid point Y", 0, 0, 10, 0, 5, Double.PositiveInfinity, Double.NaN)

			checkPoint(
				"Line vector overflow",
				-Double.MaxValue, 0,
				Double.MaxValue, 0,
				0, 0, Double.NaN)

			checkPoint(
	"Line length calculation overflow",
	0, 0,
	1.0E+200, 0,
	5, 0, Double.NaN)

			Debug.WriteLine("------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("====================================")

		End Sub

		Public Shared Function TryOrderSplitLocations(
	splitLocations As List(Of (X As Double, Y As Double)),
	getParameter As Func(Of Double, Double, Double),
	ByRef orderedLocations As List(Of (X As Double, Y As Double))) As Boolean

			orderedLocations =
				New List(Of (X As Double, Y As Double))

			If splitLocations Is Nothing OrElse
			   getParameter Is Nothing Then

				Return False

			End If

			If splitLocations.Count = 0 Then
				Return False
			End If

			Dim parameterizedLocations As New List(Of (
				X As Double,
				Y As Double,
				Parameter As Double))

			For Each location In splitLocations

				If Double.IsNaN(location.X) OrElse
				   Double.IsInfinity(location.X) OrElse
				   Double.IsNaN(location.Y) OrElse
				   Double.IsInfinity(location.Y) Then

					Return False

				End If

				Dim parameter As Double =
					getParameter(location.X, location.Y)

				If Double.IsNaN(parameter) OrElse
				   Double.IsInfinity(parameter) Then

					Return False

				End If

				parameterizedLocations.Add(
					(location.X, location.Y, parameter))

			Next

			' Order locations in the original
			' direction of target geometry travel.
			parameterizedLocations.Sort(
				Function(a, b)
					Return a.Parameter.CompareTo(b.Parameter)
				End Function)

			' Reject locations that cannot be
			' uniquely ordered.
			For i As Integer = 1 To parameterizedLocations.Count - 1

				If parameterizedLocations(i).Parameter <=
				   parameterizedLocations(i - 1).Parameter Then

					Return False

				End If

			Next

			' Preserve the original split coordinates.
			For Each location In parameterizedLocations

				orderedLocations.Add(
					(location.X, location.Y))

			Next

			Return True

		End Function

		Public Shared Sub TestSplitLocationOrdering()

			Debug.WriteLine("===== SPLIT LOCATION ORDERING TEST =====")

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim check As Action(Of String, Boolean) =
	Sub(description, testPassed)

		If testPassed Then
			passed += 1
		Else
			failed += 1
		End If

		Debug.WriteLine(
			$"{If(testPassed, "PASS", "FAIL")} | " &
			description)

	End Sub

			Dim forwardLine As Func(Of Double, Double, Double) =
				Function(x, y)
					Return GetLineSplitParameter(
						0, 0, 10, 0, x, y)
				End Function

			Dim reversedLine As Func(Of Double, Double, Double) =
				Function(x, y)
					Return GetLineSplitParameter(
						10, 0, 0, 0, x, y)
				End Function

			Dim ordered As List(Of (X As Double, Y As Double)) =
				Nothing

			Dim success As Boolean

			'----------------------------------------
			' Forward line ordering
			'----------------------------------------
			Dim locations As New List(Of (X As Double, Y As Double)) From {
				(7.5, 0.0),
				(2.5, 0.0),
				(5.0, 0.0)
			}

			success = TryOrderSplitLocations(
				locations, forwardLine, ordered)

			check("Forward line accepted", success)
			check("Forward line count", ordered.Count = 3)

			check(
				"Forward line order",
				ordered.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						(2.5, 0.0),
						(5.0, 0.0),
						(7.5, 0.0)
					}))

			check(
				"Original input order preserved",
				locations.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						(7.5, 0.0),
						(2.5, 0.0),
						(5.0, 0.0)
					}))

			check(
				"Independent output collection",
				ordered IsNot locations)

			'----------------------------------------
			' Reversed line ordering
			'----------------------------------------
			success = TryOrderSplitLocations(
				locations, reversedLine, ordered)

			check("Reversed line accepted", success)
			check("Reversed line count", ordered.Count = 3)

			check(
				"Reversed line order",
				ordered.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						(7.5, 0.0),
						(5.0, 0.0),
						(2.5, 0.0)
					}))

			'----------------------------------------
			' Single split location
			'----------------------------------------
			Dim singleLocation As New List(Of (
				X As Double, Y As Double)) From {
					(5.0, 0.0)
				}

			success = TryOrderSplitLocations(
				singleLocation, forwardLine, ordered)

			check("Single location accepted", success)
			check("Single location count", ordered.Count = 1)

			check(
				"Single location coordinates preserved",
				ordered.SequenceEqual(singleLocation))

			'----------------------------------------
			' Already ordered locations
			'----------------------------------------
			Dim sortedLocations As New List(Of (
				X As Double, Y As Double)) From {
					(2.5, 0.0),
					(5.0, 0.0),
					(7.5, 0.0)
				}

			success = TryOrderSplitLocations(
				sortedLocations, forwardLine, ordered)

			check("Already ordered input accepted", success)

			check(
				"Already ordered coordinates preserved",
				ordered.SequenceEqual(sortedLocations))

			'----------------------------------------
			' Diagonal line
			'----------------------------------------
			Dim diagonalLocations As New List(Of (
				X As Double, Y As Double)) From {
					(6.0, 3.0),
					(2.0, 1.0),
					(4.0, 2.0)
				}

			success = TryOrderSplitLocations(
				diagonalLocations,
				Function(x, y)
					Return GetLineSplitParameter(
						0, 0, 8, 4, x, y)
				End Function,
				ordered)

			check("Diagonal line accepted", success)

			check(
				"Diagonal line order",
				ordered.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						(2.0, 1.0),
						(4.0, 2.0),
						(6.0, 3.0)
					}))

			'----------------------------------------
			' Circular test locations
			'----------------------------------------
			Const deg As Double = Math.PI / 180.0

			Dim circlePoint As Func(Of Double,
				(X As Double, Y As Double)) =
				Function(angleDegrees)

					Dim p As PointD =
						PointOnCircleD(
							New PointD(0, 0),
							5.0,
							angleDegrees * deg)

					Return (p.X, p.Y)

				End Function

			Dim p30 = circlePoint(30)
			Dim p60 = circlePoint(60)
			Dim p90 = circlePoint(90)

			Dim arcLocations As New List(Of (
				X As Double, Y As Double)) From {
					p90, p30, p60
				}

			'----------------------------------------
			' CCW partial arc
			'----------------------------------------
			success = TryOrderSplitLocations(
				arcLocations,
				Function(x, y)
					Return GetArcSplitParameter(
						0, 0, 0, 120 * deg,
						False, x, y)
				End Function,
				ordered)

			check("CCW arc accepted", success)

			check(
				"CCW arc order",
				ordered.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p30, p60, p90
					}))

			'----------------------------------------
			' CW partial arc
			'----------------------------------------
			success = TryOrderSplitLocations(
				arcLocations,
				Function(x, y)
					Return GetArcSplitParameter(
						0, 0, 120 * deg, 0,
						True, x, y)
				End Function,
				ordered)

			check("CW arc accepted", success)

			check(
				"CW arc order",
				ordered.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p90, p60, p30
					}))

			check(
				"Original arc input preserved",
				arcLocations.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p90, p30, p60
					}))

			'----------------------------------------
			' Arc zero crossings
			'----------------------------------------
			Dim p355 = circlePoint(355)
			Dim p0 = circlePoint(0)
			Dim p5 = circlePoint(5)

			Dim wrapLocations As New List(Of (
				X As Double, Y As Double)) From {
					p0, p5, p355
				}

			success = TryOrderSplitLocations(
				wrapLocations,
				Function(x, y)
					Return GetArcSplitParameter(
						0, 0, 350 * deg, 10 * deg,
						False, x, y)
				End Function,
				ordered)

			check("CCW wraparound accepted", success)

			check(
				"CCW wraparound order",
				ordered.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p355, p0, p5
					}))

			success = TryOrderSplitLocations(
				wrapLocations,
				Function(x, y)
					Return GetArcSplitParameter(
						0, 0, 10 * deg, 350 * deg,
						True, x, y)
				End Function,
				ordered)

			check("CW wraparound accepted", success)

			check(
				"CW wraparound order",
				ordered.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p5, p0, p355
					}))

			'----------------------------------------
			' Full-circle ordering
			'----------------------------------------
			Dim p180 = circlePoint(180)
			Dim p270 = circlePoint(270)

			Dim circleLocations As New List(Of (
				X As Double, Y As Double)) From {
					p180, p270, p90
				}

			success = TryOrderSplitLocations(
				circleLocations,
				Function(x, y)
					Return GetArcSplitParameter(
						0, 0, 0, 2 * Math.PI,
						False, x, y)
				End Function,
				ordered)

			check("CCW circle accepted", success)

			check(
				"CCW circle order",
				ordered.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p90, p180, p270
					}))

			success = TryOrderSplitLocations(
				circleLocations,
				Function(x, y)
					Return GetArcSplitParameter(
						0, 0, 2 * Math.PI, 0,
						True, x, y)
				End Function,
				ordered)

			check("CW circle accepted", success)

			check(
				"CW circle order",
				ordered.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p270, p180, p90
					}))

			'----------------------------------------
			' Translated coordinates
			'----------------------------------------
			Dim translatedLocations As New List(Of (
				X As Double, Y As Double)) From {
					(1000007.5, 2000000.0),
					(1000002.5, 2000000.0)
				}

			success = TryOrderSplitLocations(
				translatedLocations,
				Function(x, y)
					Return GetLineSplitParameter(
						1000000, 2000000,
						1000010, 2000000,
						x, y)
				End Function,
				ordered)

			check("Translated line accepted", success)

			check(
				"Translated coordinates preserved",
				ordered.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						(1000002.5, 2000000.0),
						(1000007.5, 2000000.0)
					}))

			'----------------------------------------
			' Closely spaced distinct parameters
			'----------------------------------------
			Dim closeLocations As New List(Of (
				X As Double, Y As Double)) From {
					(0.5000000001, 0.0),
					(0.5, 0.0)
				}

			success = TryOrderSplitLocations(
				closeLocations,
				Function(x, y)
					Return GetLineSplitParameter(
						0, 0, 1, 0, x, y)
				End Function,
				ordered)

			check("Distinct close parameters accepted", success)

			check(
				"Distinct close coordinates preserved",
				ordered.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						(0.5, 0.0),
						(0.5000000001, 0.0)
					}))

			'----------------------------------------
			' Duplicate locations
			'----------------------------------------
			Dim duplicates As New List(Of (
				X As Double, Y As Double)) From {
					(5.0, 0.0),
					(5.0, 0.0)
				}

			success = TryOrderSplitLocations(
				duplicates, forwardLine, ordered)

			check("Duplicate locations rejected", Not success)
			check("Duplicate rejection output empty", ordered.Count = 0)
			check("Duplicate input preserved", duplicates.Count = 2)

			'----------------------------------------
			' Different coordinates with same parameter
			'----------------------------------------
			Dim equalParameters As New List(Of (
				X As Double, Y As Double)) From {
					(5.0, 1.0),
					(5.0, 2.0)
				}

			success = TryOrderSplitLocations(
				equalParameters, forwardLine, ordered)

			check("Equal parameters rejected", Not success)
			check("Equal parameter output empty", ordered.Count = 0)

			'----------------------------------------
			' Invalid input collection
			'----------------------------------------
			success = TryOrderSplitLocations(
				Nothing, forwardLine, ordered)

			check("Missing collection rejected", Not success)
			check("Missing collection output empty", ordered.Count = 0)

			success = TryOrderSplitLocations(
				New List(Of (X As Double, Y As Double)),
				forwardLine, ordered)

			check("Empty collection rejected", Not success)
			check("Empty collection output empty", ordered.Count = 0)

			success = TryOrderSplitLocations(
				locations, Nothing, ordered)

			check("Missing parameter function rejected", Not success)
			check("Missing function output empty", ordered.Count = 0)

			'----------------------------------------
			' Invalid coordinates
			'----------------------------------------
			Dim invalidLocations As New List(Of (
				X As Double, Y As Double)) From {
					(2.5, 0.0),
					(Double.NaN, 0.0)
				}

			success = TryOrderSplitLocations(
				invalidLocations, forwardLine, ordered)

			check("NaN coordinate rejected", Not success)
			check("NaN rejection output empty", ordered.Count = 0)

			invalidLocations(1) =
				(5.0, Double.PositiveInfinity)

			success = TryOrderSplitLocations(
				invalidLocations, forwardLine, ordered)

			check("Infinite coordinate rejected", Not success)
			check("Infinite rejection output empty", ordered.Count = 0)

			'----------------------------------------
			' Invalid calculated parameters
			'----------------------------------------
			success = TryOrderSplitLocations(
				locations,
				Function(x, y) Double.NaN,
				ordered)

			check("NaN parameter rejected", Not success)
			check("NaN parameter output empty", ordered.Count = 0)

			success = TryOrderSplitLocations(
				locations,
				Function(x, y) Double.PositiveInfinity,
				ordered)

			check("Infinite parameter rejected", Not success)
			check("Infinite parameter output empty", ordered.Count = 0)

			'----------------------------------------
			' Atomic rejection of later invalid parameter
			'----------------------------------------
			success = TryOrderSplitLocations(
				locations,
				Function(x, y)
					If x = 5.0 Then Return Double.NaN
					Return forwardLine(x, y)
				End Function,
				ordered)

			check("Later invalid parameter rejected", Not success)
			check("No partial ordered output", ordered.Count = 0)

			Debug.WriteLine("------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("====================================")

		End Sub

		Public Shared Function TryPrepareCircleSplitLocations(
			centerX As Double,
			centerY As Double,
			radius As Double,
			isClockwise As Boolean,
			splitLocations As List(Of (X As Double, Y As Double)),
			ByRef preparedLocations As List(Of (X As Double, Y As Double))) As Boolean

			preparedLocations =
				New List(Of (X As Double, Y As Double))

			Const tolerance As Double = 0.000000000001
			Const TwoPi As Double = Math.PI * 2.0

			' Validate the original Circle.
			If Double.IsNaN(centerX) OrElse
			   Double.IsInfinity(centerX) OrElse
			   Double.IsNaN(centerY) OrElse
			   Double.IsInfinity(centerY) OrElse
			   Double.IsNaN(radius) OrElse
			   Double.IsInfinity(radius) OrElse
			   radius <= tolerance Then

				Return False

			End If

			If splitLocations Is Nothing Then Return False

			If splitLocations.Count < 1 OrElse
			   splitLocations.Count > 2 Then

				Return False

			End If

			' Establish the agreed 3 o'clock reference.
			Dim referenceX As Double = centerX + radius
			Dim referenceY As Double = centerY

			If Double.IsNaN(referenceX) OrElse
			   Double.IsInfinity(referenceX) OrElse
			   referenceX = centerX Then

				Return False

			End If

			Dim candidates As New List(Of (
				X As Double,
				Y As Double))(splitLocations)

			' A single calculated location requires
			' the original Circle reference point.
			If candidates.Count = 1 Then

				Dim candidate = candidates(0)

				Dim parameter As Double =
					GetArcSplitParameter(
						centerX,
						centerY,
						0.0,
						TwoPi,
						isClockwise,
						candidate.X,
						candidate.Y)

				If Double.IsNaN(parameter) OrElse
				   Double.IsInfinity(parameter) Then

					Return False

				End If

				Dim angularDistance As Double =
					Math.Min(parameter, 1.0 - parameter) * TwoPi

				' A location coincident with the reference
				' cannot produce two independent arcs.
				If angularDistance <= tolerance Then
					Return False
				End If

				candidates.Add((referenceX, referenceY))

			End If

			' Two calculated locations require no
			' additional reference point.
			Dim ordered As List(Of (
				X As Double,
				Y As Double)) = Nothing

			If Not TryOrderSplitLocations(
				candidates,
				Function(x, y)
					Return GetArcSplitParameter(
						centerX,
						centerY,
						0.0,
						TwoPi,
						isClockwise,
						x,
						y)
				End Function,
				ordered) Then

				Return False

			End If

			If ordered.Count <> 2 Then Return False

			preparedLocations = ordered

			Return True

		End Function

		Public Shared Sub TestCircleSplitLocationProcessing()

			Debug.WriteLine(
				"===== CIRCLE SPLIT LOCATION PROCESSING TEST =====")

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim check As Action(Of String, Boolean) =
				Sub(description, testPassed)

					If testPassed Then
						passed += 1
					Else
						failed += 1
					End If

					Debug.WriteLine(
						$"{If(testPassed, "PASS", "FAIL")} | " &
						description)

				End Sub

			Dim prepared As List(Of (X As Double, Y As Double)) =
				Nothing

			Dim success As Boolean

			Dim p0 As (X As Double, Y As Double) = (5.0, 0.0)
			Dim p90 As (X As Double, Y As Double) = (0.0, 5.0)
			Dim p180 As (X As Double, Y As Double) = (-5.0, 0.0)
			Dim p270 As (X As Double, Y As Double) = (0.0, -5.0)

			'----------------------------------------
			' Midpoint - CCW
			'----------------------------------------
			Dim locations As New List(Of (
				X As Double, Y As Double)) From {
					p180
				}

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("CCW midpoint accepted", success)
			check("CCW midpoint boundary count", prepared.Count = 2)

			check(
				"CCW midpoint boundary order",
				prepared.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p0, p180
					}))

			check(
				"Midpoint input collection preserved",
				locations.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p180
					}))

			check(
				"Independent prepared collection",
				prepared IsNot locations)

			'----------------------------------------
			' Midpoint - CW
			'----------------------------------------
			success = TryPrepareCircleSplitLocations(
				0, 0, 5, True, locations, prepared)

			check("CW midpoint accepted", success)

			check(
				"CW midpoint boundary order",
				prepared.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p0, p180
					}))

			'----------------------------------------
			' Single location - 12 o'clock
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					p90
				}

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("CCW single upper location accepted", success)

			check(
				"CCW single upper location boundaries",
				prepared.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p0, p90
					}))

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, True, locations, prepared)

			check("CW single upper location accepted", success)

			check(
				"CW single upper location boundaries",
				prepared.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p0, p90
					}))

			'----------------------------------------
			' Single location - 6 o'clock
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					p270
				}

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("CCW single lower location accepted", success)

			check(
				"CCW single lower location boundaries",
				prepared.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p0, p270
					}))

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, True, locations, prepared)

			check("CW single lower location accepted", success)

			check(
				"CW single lower location boundaries",
				prepared.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p0, p270
					}))

			'----------------------------------------
			' Single location at 3 o'clock
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					p0
				}

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("CCW reference-only location rejected", Not success)
			check("CCW reference-only output empty", prepared.Count = 0)

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, True, locations, prepared)

			check("CW reference-only location rejected", Not success)
			check("CW reference-only output empty", prepared.Count = 0)

			'----------------------------------------
			' Two distinct intersections
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					p270, p90
				}

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("CCW two intersections accepted", success)
			check("CCW two intersections boundary count", prepared.Count = 2)

			check(
				"CCW two intersections ordered",
				prepared.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p90, p270
					}))

			check(
				"CCW no additional reference location",
				Not prepared.Contains(p0))

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, True, locations, prepared)

			check("CW two intersections accepted", success)
			check("CW two intersections boundary count", prepared.Count = 2)

			check(
				"CW two intersections ordered",
				prepared.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p270, p90
					}))

			check(
				"CW no additional reference location",
				Not prepared.Contains(p0))

			check(
				"Two-intersection input preserved",
				locations.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p270, p90
					}))

			'----------------------------------------
			' Two intersections including 3 o'clock
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					p180, p0
				}

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("CCW two intersections including reference", success)

			check(
				"CCW existing reference retained once",
				prepared.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p0, p180
					}))

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, True, locations, prepared)

			check("CW two intersections including reference", success)

			check(
				"CW existing reference retained once",
				prepared.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p0, p180
					}))

			'----------------------------------------
			' Duplicate intersections
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					p90, p90
				}

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("Duplicate intersections rejected", Not success)
			check("Duplicate intersection output empty", prepared.Count = 0)
			check("Duplicate input preserved", locations.Count = 2)

			'----------------------------------------
			' Near-reference numerical tolerance
			'----------------------------------------
			Dim nearReference As PointD =
				PointOnCircleD(
					New PointD(0, 0),
					5.0,
					0.0000000000001)

			locations =
				New List(Of (X As Double, Y As Double)) From {
					(nearReference.X, nearReference.Y)
				}

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("CCW near-reference location rejected", Not success)
			check("CCW near-reference output empty", prepared.Count = 0)

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, True, locations, prepared)

			check("CW near-reference location rejected", Not success)
			check("CW near-reference output empty", prepared.Count = 0)

			'----------------------------------------
			' Distinct location near reference
			'----------------------------------------
			Dim distinctNearReference As PointD =
				PointOnCircleD(
					New PointD(0, 0),
					5.0,
					0.00000001)

			locations =
				New List(Of (X As Double, Y As Double)) From {
					(distinctNearReference.X,
					 distinctNearReference.Y)
				}

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("Distinct near-reference location accepted", success)

			check(
				"Distinct near-reference coordinates preserved",
				prepared.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						p0,
						(distinctNearReference.X,
						 distinctNearReference.Y)
					}))

			'----------------------------------------
			' Translated Circle
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					(1000000.0, 2000005.0)
				}

			success = TryPrepareCircleSplitLocations(
				1000000, 2000000, 5,
				False, locations, prepared)

			check("Translated Circle accepted", success)

			check(
				"Translated Circle reference correct",
				prepared.SequenceEqual(
					New List(Of (X As Double, Y As Double)) From {
						(1000005.0, 2000000.0),
						(1000000.0, 2000005.0)
					}))

			'----------------------------------------
			' Invalid location collections
			'----------------------------------------
			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, Nothing, prepared)

			check("Missing location collection rejected", Not success)
			check("Missing collection output empty", prepared.Count = 0)

			locations.Clear()

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("Empty location collection rejected", Not success)
			check("Empty collection output empty", prepared.Count = 0)

			locations.Add(p90)
			locations.Add(p180)
			locations.Add(p270)

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("More than two locations rejected", Not success)
			check("Excess locations output empty", prepared.Count = 0)

			'----------------------------------------
			' Invalid Circle geometry
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					p90
				}

			success = TryPrepareCircleSplitLocations(
				0, 0, 0, False, locations, prepared)

			check("Zero radius rejected", Not success)

			success = TryPrepareCircleSplitLocations(
				0, 0, -5, False, locations, prepared)

			check("Negative radius rejected", Not success)

			success = TryPrepareCircleSplitLocations(
				0, 0, Double.NaN, False, locations, prepared)

			check("NaN radius rejected", Not success)

			success = TryPrepareCircleSplitLocations(
				0, 0, Double.PositiveInfinity,
				False, locations, prepared)

			check("Infinite radius rejected", Not success)

			success = TryPrepareCircleSplitLocations(
				Double.NaN, 0, 5, False, locations, prepared)

			check("NaN center X rejected", Not success)

			success = TryPrepareCircleSplitLocations(
				0, Double.PositiveInfinity, 5,
				False, locations, prepared)

			check("Infinite center Y rejected", Not success)

			success = TryPrepareCircleSplitLocations(
				0, 0, 0.0000000000001,
				False, locations, prepared)

			check("Degenerate radius rejected", Not success)

			success = TryPrepareCircleSplitLocations(
				Double.MaxValue, 0, Double.MaxValue,
				False, locations, prepared)

			check("Reference coordinate overflow rejected", Not success)

			success = TryPrepareCircleSplitLocations(
				1.0E+16, 0, 0.1,
				False, locations, prepared)

			check("Reference precision collapse rejected", Not success)
			check("Invalid Circle output empty", prepared.Count = 0)

			'----------------------------------------
			' Invalid calculated locations
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					(Double.NaN, 5.0)
				}

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("NaN location rejected", Not success)
			check("NaN location output empty", prepared.Count = 0)

			locations(0) = (0.0, Double.PositiveInfinity)

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("Infinite location rejected", Not success)
			check("Infinite location output empty", prepared.Count = 0)

			locations(0) = (0.0, 0.0)

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("Circle center location rejected", Not success)
			check("Circle center location output empty", prepared.Count = 0)

			'----------------------------------------
			' Atomic rejection
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					p90,
					(Double.NaN, 0.0)
				}

			success = TryPrepareCircleSplitLocations(
				0, 0, 5, False, locations, prepared)

			check("Later invalid location rejected", Not success)
			check("No partial prepared output", prepared.Count = 0)
			check("Rejected input collection preserved", locations.Count = 2)

			Debug.WriteLine("------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("====================================")

		End Sub

		Public Shared Function TryBuildLineSplitSegments(
			startX As Double,
			startY As Double,
			endX As Double,
			endY As Double,
			orderedLocations As List(Of (X As Double, Y As Double)),
			ByRef splitSegments As List(Of LineSegment2D)) As Boolean

			splitSegments = New List(Of LineSegment2D)

			Const tolerance As Double = 0.000000000001

			Const machineEpsilon As Double = 0.00000000000000022204460492503131

			If orderedLocations Is Nothing Then Return False
			If orderedLocations.Count = 0 Then Return False

			'----------------------------------------
			' Validate original Line.
			'----------------------------------------
			Dim dx As Double = endX - startX
			Dim dy As Double = endY - startY

			Dim originalLength As Double =
				Math.Sqrt(dx * dx + dy * dy)

			If Double.IsNaN(originalLength) OrElse
			   Double.IsInfinity(originalLength) OrElse
			   originalLength <= tolerance Then

				Return False

			End If

			Dim ux As Double = dx / originalLength
			Dim uy As Double = dy / originalLength

			'----------------------------------------
			' Validate ordered split locations.
			'----------------------------------------
			Dim previousParameter As Double = 0.0

			Dim points As New List(Of PointD) From {
				New PointD(startX, startY)
			}

			For Each location In orderedLocations

				Dim parameter As Double =
					GetLineSplitParameter(
						startX,
						startY,
						endX,
						endY,
						location.X,
						location.Y)

				If Double.IsNaN(parameter) OrElse
				   Double.IsInfinity(parameter) Then

					Return False

				End If

				' Locations must be strictly ordered
				' and interior to the original Line.
				If parameter <= previousParameter OrElse
				   parameter >= 1.0 Then

					Return False

				End If

				points.Add(
					New PointD(location.X, location.Y))

				previousParameter = parameter

			Next

			points.Add(New PointD(endX, endY))

			'----------------------------------------
			' Construct temporary resulting segments.
			'----------------------------------------
			Dim candidates As New List(Of LineSegment2D)

			Dim combinedLength As Double = 0.0

			For i As Integer = 0 To points.Count - 2

				Dim segment As New LineSegment2D(
					points(i),
					points(i + 1))

				Dim segmentLength As Double = segment.Length

				If Double.IsNaN(segmentLength) OrElse
				   Double.IsInfinity(segmentLength) OrElse
				   segmentLength <= tolerance Then

					Return False

				End If

				'------------------------------------
				' Verify original direction and angle.
				'------------------------------------
				Dim segmentDX As Double =
					segment.EndPointD.X - segment.StartPointD.X

				Dim segmentDY As Double =
					segment.EndPointD.Y - segment.StartPointD.Y

				Dim segmentUX As Double =
					segmentDX / segmentLength

				Dim segmentUY As Double =
					segmentDY / segmentLength

				Dim dotProduct As Double =
					ux * segmentUX + uy * segmentUY

				Dim crossProduct As Double =
					ux * segmentUY - uy * segmentUX

				' Reject reversed segments.
				If dotProduct <= 0.0 Then Return False

				' Account for Double-precision coordinate rounding.
				Dim coordinateScaleX As Double =
	Math.Max(
		Math.Abs(segment.StartPointD.X),
		Math.Abs(segment.EndPointD.X))

				Dim coordinateScaleY As Double =
	Math.Max(
		Math.Abs(segment.StartPointD.Y),
		Math.Abs(segment.EndPointD.Y))

				Dim coordinateErrorX As Double =
	coordinateScaleX * machineEpsilon

				Dim coordinateErrorY As Double =
	coordinateScaleY * machineEpsilon

				Dim perpendicularError As Double =
				Math.Abs(uy) * coordinateErrorX +
				Math.Abs(ux) * coordinateErrorY

				Dim angularTolerance As Double =
	tolerance + perpendicularError / segmentLength

				' Reject changes in Line angle beyond
				' the representational precision of the coordinates.
				If Math.Abs(crossProduct) > angularTolerance Then
					Return False
				End If
				combinedLength += segmentLength

				candidates.Add(segment)

			Next

			'----------------------------------------
			' Verify combined length.
			'----------------------------------------
			If Double.IsNaN(combinedLength) OrElse
			   Double.IsInfinity(combinedLength) Then

				Return False

			End If

			Dim lengthTolerance As Double =
				tolerance * Math.Max(1.0, originalLength)

			If Math.Abs(combinedLength - originalLength) >
			   lengthTolerance Then

				Return False

			End If

			'----------------------------------------
			' Publish the complete validated solution.
			'----------------------------------------
			splitSegments = candidates

			Return True

		End Function


		Public Shared Function TryBuildArcSplitSegments(
	centerX As Double,
	centerY As Double,
	radius As Double,
	startAngle As Double,
	endAngle As Double,
	isClockwise As Boolean,
	orderedLocations As List(Of (X As Double, Y As Double)),
	ByRef splitSegments As List(Of ArcSegment2D)) As Boolean

			splitSegments = New List(Of ArcSegment2D)

			Const tolerance As Double = 0.000000000001
			Const machineEpsilon As Double = 0.00000000000000022204460492503131
			Const twoPi As Double = 2.0 * Math.PI

			If orderedLocations Is Nothing Then Return False
			If orderedLocations.Count = 0 Then Return False

			'----------------------------------------
			' Validate original Arc.
			'----------------------------------------
			If Double.IsNaN(centerX) OrElse
	   Double.IsInfinity(centerX) OrElse
	   Double.IsNaN(centerY) OrElse
	   Double.IsInfinity(centerY) OrElse
	   Double.IsNaN(radius) OrElse
	   Double.IsInfinity(radius) OrElse
	   radius <= 0.0 Then

				Return False

			End If

			Dim originalSweep As Double =
		GetDirectedArcSweep(
			startAngle,
			endAngle,
			isClockwise)

			If Double.IsNaN(originalSweep) OrElse
	   Double.IsInfinity(originalSweep) OrElse
	   originalSweep <= tolerance OrElse
	   originalSweep >= twoPi - tolerance Then

				Return False

			End If

			Dim originalLength As Double =
		originalSweep * radius

			If Double.IsNaN(originalLength) OrElse
	   Double.IsInfinity(originalLength) OrElse
	   originalLength <= tolerance Then

				Return False

			End If

			Dim center As New PointD(centerX, centerY)

			Dim direction As Double =
		If(isClockwise, -1.0, 1.0)

			'----------------------------------------
			' Validate ordered split locations.
			'----------------------------------------
			Dim previousParameter As Double = 0.0

			Dim angles As New List(Of Double) From {
		startAngle
	}

			Dim parameters As New List(Of Double) From {
		0.0
	}

			For Each location In orderedLocations

				Dim dx As Double = location.X - centerX
				Dim dy As Double = location.Y - centerY

				Dim radialDistance As Double =
			Math.Sqrt(dx * dx + dy * dy)

				If Double.IsNaN(radialDistance) OrElse
		   Double.IsInfinity(radialDistance) OrElse
		   radialDistance <= 0.0 Then

					Return False

				End If

				'------------------------------------
				' Account for world-coordinate
				' representational precision.
				'------------------------------------
				Dim coordinateScaleX As Double =
			Math.Max(
				Math.Abs(centerX),
				Math.Abs(location.X))

				Dim coordinateScaleY As Double =
			Math.Max(
				Math.Abs(centerY),
				Math.Abs(location.Y))

				Dim coordinateErrorX As Double =
			coordinateScaleX * machineEpsilon

				Dim coordinateErrorY As Double =
			coordinateScaleY * machineEpsilon

				Dim radialTolerance As Double =
			tolerance * Math.Max(1.0, radius) +
			coordinateErrorX +
			coordinateErrorY

				If Math.Abs(radialDistance - radius) >
		   radialTolerance Then

					Return False

				End If

				Dim parameter As Double =
			GetArcSplitParameter(
				centerX,
				centerY,
				startAngle,
				endAngle,
				isClockwise,
				location.X,
				location.Y)

				If Double.IsNaN(parameter) OrElse
		   Double.IsInfinity(parameter) Then

					Return False

				End If

				' Locations must be strictly ordered
				' and interior to the original Arc.
				If parameter <= previousParameter OrElse
		   parameter >= 1.0 Then

					Return False

				End If

				Dim splitAngle As Double =
			startAngle +
			direction * parameter * originalSweep

				If Double.IsNaN(splitAngle) OrElse
		   Double.IsInfinity(splitAngle) Then

					Return False

				End If

				angles.Add(splitAngle)
				parameters.Add(parameter)

				previousParameter = parameter

			Next

			angles.Add(endAngle)
			parameters.Add(1.0)

			'----------------------------------------
			' Construct temporary resulting Arcs.
			'----------------------------------------
			Dim candidates As New List(Of ArcSegment2D)

			Dim combinedSweep As Double = 0.0
			Dim combinedLength As Double = 0.0

			For i As Integer = 0 To angles.Count - 2

				Dim expectedSweep As Double =
			(parameters(i + 1) - parameters(i)) *
			originalSweep

				If expectedSweep <= tolerance Then
					Return False
				End If

				Dim segment As New ArcSegment2D(
			center,
			radius,
			angles(i),
			angles(i + 1),
			isClockwise)

				Dim segmentSweep As Double =
			GetDirectedArcSweep(
				segment.StartAngle,
				segment.EndAngle,
				segment.IsClockwise)

				If Double.IsNaN(segmentSweep) OrElse
		   Double.IsInfinity(segmentSweep) OrElse
		   segmentSweep <= tolerance OrElse
		   segmentSweep >= twoPi - tolerance Then

					Return False

				End If

				'------------------------------------
				' Verify actual directed sweep.
				'------------------------------------
				Dim sweepTolerance As Double =
			tolerance * Math.Max(1.0, expectedSweep)

				If Math.Abs(segmentSweep - expectedSweep) >
		   sweepTolerance Then

					Return False

				End If

				Dim segmentLength As Double =
			segment.Length

				If Double.IsNaN(segmentLength) OrElse
		   Double.IsInfinity(segmentLength) OrElse
		   segmentLength <= tolerance Then

					Return False

				End If

				'------------------------------------
				' Verify representable endpoints.
				'------------------------------------
				If Double.IsNaN(segment.StartPointD.X) OrElse
		   Double.IsInfinity(segment.StartPointD.X) OrElse
		   Double.IsNaN(segment.StartPointD.Y) OrElse
		   Double.IsInfinity(segment.StartPointD.Y) OrElse
		   Double.IsNaN(segment.EndPointD.X) OrElse
		   Double.IsInfinity(segment.EndPointD.X) OrElse
		   Double.IsNaN(segment.EndPointD.Y) OrElse
		   Double.IsInfinity(segment.EndPointD.Y) Then

					Return False

				End If

				If segment.StartPointD.X = segment.EndPointD.X AndAlso
		   segment.StartPointD.Y = segment.EndPointD.Y Then

					Return False

				End If

				'------------------------------------
				' Verify shared segment boundary.
				'------------------------------------
				If candidates.Count > 0 Then

					Dim previousSegment As ArcSegment2D =
				candidates(candidates.Count - 1)

					If previousSegment.EndPointD.X <>
			   segment.StartPointD.X OrElse
			   previousSegment.EndPointD.Y <>
			   segment.StartPointD.Y Then

						Return False

					End If

				End If

				combinedSweep += segmentSweep
				combinedLength += segmentLength

				candidates.Add(segment)

			Next

			'----------------------------------------
			' Verify combined sweep and length.
			'----------------------------------------
			If Double.IsNaN(combinedSweep) OrElse
	   Double.IsInfinity(combinedSweep) OrElse
	   Double.IsNaN(combinedLength) OrElse
	   Double.IsInfinity(combinedLength) Then

				Return False

			End If

			Dim combinedSweepTolerance As Double =
		tolerance * Math.Max(1.0, originalSweep)

			If Math.Abs(combinedSweep - originalSweep) >
	   combinedSweepTolerance Then

				Return False

			End If

			Dim lengthTolerance As Double =
		tolerance * Math.Max(1.0, originalLength)

			If Math.Abs(combinedLength - originalLength) >
	   lengthTolerance Then

				Return False

			End If

			'----------------------------------------
			' Publish the complete validated solution.
			'----------------------------------------
			splitSegments = candidates

			Return True

		End Function


		Public Shared Function TryBuildCircleSplitSegments(
	centerX As Double,
	centerY As Double,
	radius As Double,
	isClockwise As Boolean,
	orderedLocations As List(Of (X As Double, Y As Double)),
	ByRef splitSegments As List(Of ArcSegment2D)) As Boolean

			splitSegments = New List(Of ArcSegment2D)

			Const tolerance As Double = 0.000000000001
			Const machineEpsilon As Double = 0.00000000000000022204460492503131
			Const twoPi As Double = 2.0 * Math.PI

			'----------------------------------------
			' Validate original Circle.
			'----------------------------------------
			If orderedLocations Is Nothing Then Return False
			If orderedLocations.Count <> 2 Then Return False

			If Double.IsNaN(centerX) OrElse
	   Double.IsInfinity(centerX) OrElse
	   Double.IsNaN(centerY) OrElse
	   Double.IsInfinity(centerY) OrElse
	   Double.IsNaN(radius) OrElse
	   Double.IsInfinity(radius) OrElse
	   radius <= tolerance Then

				Return False

			End If

			Dim originalLength As Double =
		twoPi * radius

			If Double.IsNaN(originalLength) OrElse
	   Double.IsInfinity(originalLength) Then

				Return False

			End If

			Dim center As New PointD(centerX, centerY)

			Dim direction As Double =
		If(isClockwise, -1.0, 1.0)

			Dim parameters As New List(Of Double)
			Dim angles As New List(Of Double)

			'----------------------------------------
			' Validate both split locations.
			'----------------------------------------
			For Each location In orderedLocations

				Dim dx As Double = location.X - centerX
				Dim dy As Double = location.Y - centerY

				Dim radialDistance As Double =
			Math.Sqrt(dx * dx + dy * dy)

				If Double.IsNaN(radialDistance) OrElse
		   Double.IsInfinity(radialDistance) OrElse
		   radialDistance <= 0.0 Then

					Return False

				End If

				Dim coordinateScaleX As Double =
			Math.Max(
				Math.Abs(centerX),
				Math.Abs(location.X))

				Dim coordinateScaleY As Double =
			Math.Max(
				Math.Abs(centerY),
				Math.Abs(location.Y))

				Dim coordinateErrorX As Double =
			coordinateScaleX * machineEpsilon

				Dim coordinateErrorY As Double =
			coordinateScaleY * machineEpsilon

				Dim radialTolerance As Double =
			tolerance * Math.Max(1.0, radius) +
			coordinateErrorX +
			coordinateErrorY

				If Math.Abs(radialDistance - radius) >
		   radialTolerance Then

					Return False

				End If

				Dim parameter As Double =
			GetArcSplitParameter(
				centerX,
				centerY,
				0.0,
				twoPi,
				isClockwise,
				location.X,
				location.Y)

				If Double.IsNaN(parameter) OrElse
		   Double.IsInfinity(parameter) OrElse
		   parameter < 0.0 OrElse
		   parameter >= 1.0 Then

					Return False

				End If

				Dim angle As Double =
			direction * parameter * twoPi

				parameters.Add(parameter)
				angles.Add(angle)

			Next

			'----------------------------------------
			' Validate directed split order.
			'----------------------------------------
			If parameters(1) <= parameters(0) Then
				Return False
			End If

			Dim expectedSweep1 As Double =
		(parameters(1) - parameters(0)) * twoPi

			Dim expectedSweep2 As Double =
		twoPi - expectedSweep1

			If expectedSweep1 <= tolerance OrElse
	   expectedSweep2 <= tolerance Then

				Return False

			End If

			'----------------------------------------
			' Construct both temporary Arcs.
			'
			' Reuse identical angular boundaries
			' to preserve exact shared endpoints.
			'----------------------------------------
			Dim arc1 As New ArcSegment2D(
		center,
		radius,
		angles(0),
		angles(1),
		isClockwise)

			Dim arc2 As New ArcSegment2D(
		center,
		radius,
		angles(1),
		angles(0),
		isClockwise)

			Dim candidates As New List(Of ArcSegment2D) From {
		arc1,
		arc2
	}

			Dim expectedSweeps As Double() = {
		expectedSweep1,
		expectedSweep2
	}

			Dim combinedSweep As Double = 0.0
			Dim combinedLength As Double = 0.0

			'----------------------------------------
			' Validate both resulting Arcs.
			'----------------------------------------
			For i As Integer = 0 To candidates.Count - 1

				Dim segment As ArcSegment2D =
			candidates(i)

				Dim segmentSweep As Double =
			GetDirectedArcSweep(
				segment.StartAngle,
				segment.EndAngle,
				segment.IsClockwise)

				If Double.IsNaN(segmentSweep) OrElse
		   Double.IsInfinity(segmentSweep) OrElse
		   segmentSweep <= tolerance OrElse
		   segmentSweep >= twoPi - tolerance Then

					Return False

				End If

				Dim sweepTolerance As Double =
			tolerance *
			Math.Max(1.0, expectedSweeps(i))

				If Math.Abs(
			segmentSweep - expectedSweeps(i)) >
			sweepTolerance Then

					Return False

				End If

				Dim segmentLength As Double =
			segment.Length

				If Double.IsNaN(segmentLength) OrElse
		   Double.IsInfinity(segmentLength) OrElse
		   segmentLength <= tolerance Then

					Return False

				End If

				'------------------------------------
				' Validate representable endpoints.
				'------------------------------------
				If Double.IsNaN(segment.StartPointD.X) OrElse
		   Double.IsInfinity(segment.StartPointD.X) OrElse
		   Double.IsNaN(segment.StartPointD.Y) OrElse
		   Double.IsInfinity(segment.StartPointD.Y) OrElse
		   Double.IsNaN(segment.EndPointD.X) OrElse
		   Double.IsInfinity(segment.EndPointD.X) OrElse
		   Double.IsNaN(segment.EndPointD.Y) OrElse
		   Double.IsInfinity(segment.EndPointD.Y) Then

					Return False

				End If

				If segment.StartPointD.X =
		   segment.EndPointD.X AndAlso
		   segment.StartPointD.Y =
		   segment.EndPointD.Y Then

					Return False

				End If

				combinedSweep += segmentSweep
				combinedLength += segmentLength

			Next

			'----------------------------------------
			' Verify first shared boundary.
			'----------------------------------------
			If arc1.EndPointD.X <> arc2.StartPointD.X OrElse
	   arc1.EndPointD.Y <> arc2.StartPointD.Y Then

				Return False

			End If

			'----------------------------------------
			' Verify closing shared boundary.
			'----------------------------------------
			If arc2.EndPointD.X <> arc1.StartPointD.X OrElse
	   arc2.EndPointD.Y <> arc1.StartPointD.Y Then

				Return False

			End If

			'----------------------------------------
			' Verify complete Circle preservation.
			'----------------------------------------
			If Double.IsNaN(combinedSweep) OrElse
	   Double.IsInfinity(combinedSweep) OrElse
	   Double.IsNaN(combinedLength) OrElse
	   Double.IsInfinity(combinedLength) Then

				Return False

			End If

			If Math.Abs(combinedSweep - twoPi) >
	   tolerance * twoPi Then

				Return False

			End If

			Dim lengthTolerance As Double =
		tolerance * Math.Max(1.0, originalLength)

			If Math.Abs(combinedLength - originalLength) >
	   lengthTolerance Then

				Return False

			End If

			'----------------------------------------
			' Publish complete validated solution.
			'----------------------------------------
			splitSegments = candidates

			Return True

		End Function


		Public Shared Sub TestLineSplitSegmentConstruction()

			Debug.WriteLine(
				"===== LINE SPLIT SEGMENT CONSTRUCTION TEST =====")

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Const tolerance As Double = 0.000000000001

			Dim check As Action(Of String, Boolean) =
				Sub(description, testPassed)

					If testPassed Then
						passed += 1
					Else
						failed += 1
					End If

					Debug.WriteLine(
						$"{If(testPassed, "PASS", "FAIL")} | " &
						description)

				End Sub

			Dim segments As List(Of LineSegment2D) = Nothing
			Dim success As Boolean

			'----------------------------------------
			' Horizontal Line - single split
			'----------------------------------------
			Dim locations As New List(Of (
				X As Double, Y As Double)) From {
					(4.0, 0.0)
				}

			success = TryBuildLineSplitSegments(
				0, 0, 10, 0, locations, segments)

			check("Horizontal split accepted", success)
			check("Horizontal segment count", segments.Count = 2)

			If segments.Count = 2 Then

				check("Original start X preserved",
					  segments(0).StartPointD.X = 0)

				check("Original start Y preserved",
					  segments(0).StartPointD.Y = 0)

				check("First segment end X",
					  segments(0).EndPointD.X = 4)

				check("First segment end Y",
					  segments(0).EndPointD.Y = 0)

				check("Second segment start X",
					  segments(1).StartPointD.X = 4)

				check("Second segment start Y",
					  segments(1).StartPointD.Y = 0)

				check("Original end X preserved",
					  segments(1).EndPointD.X = 10)

				check("Original end Y preserved",
					  segments(1).EndPointD.Y = 0)

				check("First segment length",
					  Math.Abs(segments(0).Length - 4) <= tolerance)

				check("Second segment length",
					  Math.Abs(segments(1).Length - 6) <= tolerance)

				check("Combined horizontal length",
					  Math.Abs(segments.Sum(Function(s) s.Length) -
							   10) <= tolerance)

				check("Horizontal junction X exact",
					  segments(0).EndPointD.X =
					  segments(1).StartPointD.X)

				check("Horizontal junction Y exact",
					  segments(0).EndPointD.Y =
					  segments(1).StartPointD.Y)

			End If

			check("Original split collection count preserved",
				  locations.Count = 1)

			check("Original split coordinates preserved",
				  locations(0).X = 4 AndAlso
				  locations(0).Y = 0)

			'----------------------------------------
			' Horizontal Line - two splits
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					(2.0, 0.0),
					(7.0, 0.0)
				}

			success = TryBuildLineSplitSegments(
				0, 0, 10, 0, locations, segments)

			check("Two split locations accepted", success)
			check("Three resulting segments", segments.Count = 3)

			If segments.Count = 3 Then

				check("First resulting length",
					  Math.Abs(segments(0).Length - 2) <= tolerance)

				check("Middle resulting length",
					  Math.Abs(segments(1).Length - 5) <= tolerance)

				check("Last resulting length",
					  Math.Abs(segments(2).Length - 3) <= tolerance)

				check("Three-segment combined length",
					  Math.Abs(segments.Sum(Function(s) s.Length) -
							   10) <= tolerance)

				check("First junction exact",
					  segments(0).EndPointD.X =
					  segments(1).StartPointD.X AndAlso
					  segments(0).EndPointD.Y =
					  segments(1).StartPointD.Y)

				check("Second junction exact",
					  segments(1).EndPointD.X =
					  segments(2).StartPointD.X AndAlso
					  segments(1).EndPointD.Y =
					  segments(2).StartPointD.Y)

			End If

			'----------------------------------------
			' Reversed horizontal Line
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					(7.0, 0.0),
					(2.0, 0.0)
				}

			success = TryBuildLineSplitSegments(
				10, 0, 0, 0, locations, segments)

			check("Reversed horizontal split accepted", success)
			check("Reversed segment count", segments.Count = 3)

			If segments.Count = 3 Then

				check("Reversed original start preserved",
					  segments(0).StartPointD.X = 10)

				check("Reversed original end preserved",
					  segments(2).EndPointD.X = 0)

				check("All reversed directions preserved",
					  segments.All(
						  Function(s) s.EndPointD.X <
									  s.StartPointD.X))

				check("Reversed combined length",
					  Math.Abs(segments.Sum(Function(s) s.Length) -
							   10) <= tolerance)

			End If

			'----------------------------------------
			' Vertical Line
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 3.0)
				}

			success = TryBuildLineSplitSegments(
				5, 0, 5, 10, locations, segments)

			check("Vertical split accepted", success)
			check("Vertical segment count", segments.Count = 2)

			If segments.Count = 2 Then

				check("Vertical X coordinates preserved",
					  segments.All(
						  Function(s) s.StartPointD.X = 5 AndAlso
									  s.EndPointD.X = 5))

				check("Vertical direction preserved",
					  segments.All(
						  Function(s) s.EndPointD.Y >
									  s.StartPointD.Y))

				check("Vertical combined length",
					  Math.Abs(segments.Sum(Function(s) s.Length) -
							   10) <= tolerance)

			End If

			'----------------------------------------
			' Diagonal Line
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					(3.0, 4.0)
				}

			success = TryBuildLineSplitSegments(
				0, 0, 6, 8, locations, segments)

			check("Diagonal split accepted", success)
			check("Diagonal segment count", segments.Count = 2)

			If segments.Count = 2 Then

				check("Diagonal first length",
					  Math.Abs(segments(0).Length - 5) <= tolerance)

				check("Diagonal second length",
					  Math.Abs(segments(1).Length - 5) <= tolerance)

				check("Diagonal combined length",
					  Math.Abs(segments.Sum(Function(s) s.Length) -
							   10) <= tolerance)

				check("Diagonal direction and slope preserved",
					  segments.All(
						  Function(s)
							  Dim dx As Double =
								  s.EndPointD.X - s.StartPointD.X

							  Dim dy As Double =
								  s.EndPointD.Y - s.StartPointD.Y

							  Return dx > 0 AndAlso
									 dy > 0 AndAlso
									 Math.Abs(dy / dx -
											  4.0 / 3.0) <= tolerance
						  End Function))

			End If

			'----------------------------------------
			' Translated Line - exact coordinates
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					(1000003.0, 2000004.0)
				}

			success = TryBuildLineSplitSegments(
				1000000, 2000000,
				1000006, 2000008,
				locations, segments)

			check("Translated diagonal accepted", success)
			check("Translated diagonal segment count",
				  segments.Count = 2)

			If segments.Count = 2 Then

				check("Translated split X preserved",
					  segments(0).EndPointD.X = 1000003)

				check("Translated split Y preserved",
					  segments(0).EndPointD.Y = 2000004)

				check("Translated combined length",
					  Math.Abs(segments.Sum(Function(s) s.Length) -
							   10) <= tolerance)

			End If

			'----------------------------------------
			' Translated nonbinary intersection
			'----------------------------------------
			Dim splitX As Double
			Dim splitY As Double

			Dim intersectionValid As Boolean =
				TryGetLineLineSplitPoint(
					1000000, 2000000,
					1000003, 2000003,
					1000000, 2000001,
					1000003, 1999995,
					splitX, splitY)

			check("Translated nonbinary intersection calculated",
				  intersectionValid)

			locations =
				New List(Of (X As Double, Y As Double)) From {
					(splitX, splitY)
				}

			success = TryBuildLineSplitSegments(
				1000000, 2000000,
				1000003, 2000003,
				locations, segments)

			check("Translated nonbinary split accepted", success)

			check("Translated nonbinary segment count",
				  segments.Count = 2)

			If segments.Count = 2 Then

				check("Translated nonbinary split X preserved",
					  segments(0).EndPointD.X = splitX)

				check("Translated nonbinary split Y preserved",
					  segments(0).EndPointD.Y = splitY)

				check("Translated nonbinary combined length",
					  Math.Abs(segments.Sum(Function(s) s.Length) -
							   Math.Sqrt(18.0)) <=
							   tolerance * Math.Sqrt(18.0))

			End If

			'----------------------------------------
			' Distinct closely spaced split locations
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0),
					(5.00000001, 0.0)
				}

			success = TryBuildLineSplitSegments(
				0, 0, 10, 0, locations, segments)

			check("Close distinct locations accepted", success)
			check("Close distinct segment count", segments.Count = 3)

			If segments.Count = 3 Then

				check("Small middle segment preserved",
					  segments(1).Length > tolerance AndAlso
					  segments(1).Length < 0.000001)

				check("Close distinct combined length",
					  Math.Abs(segments.Sum(Function(s) s.Length) -
							   10) <= tolerance)

			End If

			'----------------------------------------
			' Invalid split locations
			'----------------------------------------
			Dim reject As Action(Of String,
				List(Of (X As Double, Y As Double))) =
				Sub(description, testLocations)

					Dim rejected As Boolean =
						Not TryBuildLineSplitSegments(
							0, 0, 10, 0,
							testLocations, segments)

					check(description, rejected)

					check(description & " - output empty",
						  segments.Count = 0)

				End Sub

			reject(
				"Missing location collection rejected",
				Nothing)

			reject(
				"Empty location collection rejected",
				New List(Of (X As Double, Y As Double)))

			reject(
				"Unordered locations rejected",
				New List(Of (X As Double, Y As Double)) From {
					(7.0, 0.0),
					(2.0, 0.0)
				})

			reject(
				"Duplicate locations rejected",
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0),
					(5.0, 0.0)
				})

			reject(
				"Original start location rejected",
				New List(Of (X As Double, Y As Double)) From {
					(0.0, 0.0)
				})

			reject(
				"Original end location rejected",
				New List(Of (X As Double, Y As Double)) From {
					(10.0, 0.0)
				})

			reject(
				"Location before start rejected",
				New List(Of (X As Double, Y As Double)) From {
					(-1.0, 0.0)
				})

			reject(
				"Location beyond end rejected",
				New List(Of (X As Double, Y As Double)) From {
					(11.0, 0.0)
				})

			reject(
				"Off-Line location rejected",
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.01)
				})

			reject(
				"Degenerate first segment rejected",
				New List(Of (X As Double, Y As Double)) From {
					(0.0000000000001, 0.0)
				})

			reject(
				"Degenerate last segment rejected",
				New List(Of (X As Double, Y As Double)) From {
					(10.0 - 0.0000000000001, 0.0)
				})

			reject(
				"Degenerate middle segment rejected",
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0),
					(5.0000000000001, 0.0)
				})

			reject(
				"NaN split X rejected",
				New List(Of (X As Double, Y As Double)) From {
					(Double.NaN, 0.0)
				})

			reject(
				"Infinite split Y rejected",
				New List(Of (X As Double, Y As Double)) From {
					(5.0, Double.PositiveInfinity)
				})

			reject(
				"Invalid later segment rejects entire solution",
				New List(Of (X As Double, Y As Double)) From {
					(2.0, 0.0),
					(7.0, 0.01)
				})

			'----------------------------------------
			' Invalid original Line geometry
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0)
				}

			success = TryBuildLineSplitSegments(
				0, 0, 0, 0, locations, segments)

			check("Zero-length original Line rejected", Not success)
			check("Zero-length original output empty",
				  segments.Count = 0)

			success = TryBuildLineSplitSegments(
				0, 0, 0.0000000000001, 0,
				locations, segments)

			check("Degenerate original Line rejected", Not success)
			check("Degenerate original output empty",
				  segments.Count = 0)

			success = TryBuildLineSplitSegments(
				Double.NaN, 0, 10, 0,
				locations, segments)

			check("NaN original coordinate rejected", Not success)
			check("NaN original output empty",
				  segments.Count = 0)

			success = TryBuildLineSplitSegments(
				0, 0, Double.PositiveInfinity, 0,
				locations, segments)

			check("Infinite original coordinate rejected", Not success)
			check("Infinite original output empty",
				  segments.Count = 0)

			success = TryBuildLineSplitSegments(
				-Double.MaxValue, 0,
				Double.MaxValue, 0,
				locations, segments)

			check("Original coordinate overflow rejected", Not success)
			check("Original coordinate overflow output empty",
				  segments.Count = 0)

			'----------------------------------------
			' Recovery after rejected solution
			'----------------------------------------
			success = TryBuildLineSplitSegments(
				0, 0, 10, 0, locations, segments)

			check("Valid solution after rejection accepted", success)
			check("Recovery segment count", segments.Count = 2)

			Debug.WriteLine("------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("====================================")

		End Sub

		Public Shared Sub TestLineSplitConstructionPrecision()

			Debug.WriteLine(
				"===== LINE SPLIT CONSTRUCTION PRECISION TEST =====")

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Const tolerance As Double = 0.000000000001

			Dim check As Action(Of String, Boolean) =
				Sub(description, testPassed)

					If testPassed Then
						passed += 1
					Else
						failed += 1
					End If

					Debug.WriteLine(
						$"{If(testPassed, "PASS", "FAIL")} | " &
						description)

				End Sub

			Dim segments As List(Of LineSegment2D) = Nothing
			Dim success As Boolean

			'----------------------------------------
			' Translated horizontal Line with closely
			' spaced valid split locations.
			'----------------------------------------
			Dim locations As New List(Of (
				X As Double, Y As Double)) From {
					(1000005.0, 2000000.0),
					(1000005.00000001, 2000000.0)
				}

			success = TryBuildLineSplitSegments(
				1000000, 2000000,
				1000010, 2000000,
				locations, segments)

			check("Translated close horizontal splits accepted",
				  success)

			check("Translated close horizontal segment count",
				  segments.Count = 3)

			If segments.Count = 3 Then

				check("Translated small segment remains positive",
					  segments(1).Length > tolerance)

				check("Translated small segment remains small",
					  segments(1).Length < 0.000001)

				check("Translated horizontal direction preserved",
					  segments.All(
						  Function(s)
							  Return s.EndPointD.X >
									 s.StartPointD.X AndAlso
									 s.StartPointD.Y = 2000000 AndAlso
									 s.EndPointD.Y = 2000000
						  End Function))

				check("Translated horizontal combined length",
					  Math.Abs(
						  segments.Sum(Function(s) s.Length) -
						  10.0) <= tolerance)

			End If

			'----------------------------------------
			' Translated diagonal Line with closely
			' spaced valid split locations.
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					(1000005.0, 2000005.0),
					(1000005.00000001, 2000005.00000001)
				}

			success = TryBuildLineSplitSegments(
				1000000, 2000000,
				1000010, 2000010,
				locations, segments)

			check("Translated close diagonal splits accepted",
				  success)

			check("Translated close diagonal segment count",
				  segments.Count = 3)

			If segments.Count = 3 Then

				check("Translated diagonal small segment positive",
					  segments(1).Length > tolerance)

				check("Translated diagonal small segment preserved",
					  segments(1).Length < 0.000001)

				check("Translated diagonal combined length",
					  Math.Abs(
						  segments.Sum(Function(s) s.Length) -
						  Math.Sqrt(200.0)) <=
						  tolerance * Math.Sqrt(200.0))

				check("Translated diagonal junctions preserved",
					  segments(0).EndPointD.X =
					  segments(1).StartPointD.X AndAlso
					  segments(0).EndPointD.Y =
					  segments(1).StartPointD.Y AndAlso
					  segments(1).EndPointD.X =
					  segments(2).StartPointD.X AndAlso
					  segments(1).EndPointD.Y =
					  segments(2).StartPointD.Y)

			End If

			'----------------------------------------
			' Negative translated nonbinary
			' intersection.
			'----------------------------------------
			Dim splitX As Double
			Dim splitY As Double

			Dim intersectionValid As Boolean =
				TryGetLineLineSplitPoint(
					-1000000, -2000000,
					-1000003, -2000003,
					-1000000, -2000001,
					-1000003, -1999995,
					splitX, splitY)

			check("Negative translated intersection calculated",
				  intersectionValid)

			locations =
				New List(Of (X As Double, Y As Double)) From {
					(splitX, splitY)
				}

			success = TryBuildLineSplitSegments(
				-1000000, -2000000,
				-1000003, -2000003,
				locations, segments)

			check("Negative translated split accepted", success)

			check("Negative translated segment count",
				  segments.Count = 2)

			If segments.Count = 2 Then

				check("Negative translated direction preserved",
					  segments.All(
						  Function(s)
							  Return s.EndPointD.X <
									 s.StartPointD.X AndAlso
									 s.EndPointD.Y <
									 s.StartPointD.Y
						  End Function))

				check("Negative translated split coordinates preserved",
					  segments(0).EndPointD.X = splitX AndAlso
					  segments(0).EndPointD.Y = splitY)

				check("Negative translated combined length",
					  Math.Abs(
						  segments.Sum(Function(s) s.Length) -
						  Math.Sqrt(18.0)) <=
						  tolerance * Math.Sqrt(18.0))

			End If

			'----------------------------------------
			' Reverse the original translated Line.
			'----------------------------------------
			intersectionValid =
				TryGetLineLineSplitPoint(
					1000003, 2000003,
					1000000, 2000000,
					1000000, 2000001,
					1000003, 1999995,
					splitX, splitY)

			check("Reversed translated intersection calculated",
				  intersectionValid)

			locations =
				New List(Of (X As Double, Y As Double)) From {
					(splitX, splitY)
				}

			success = TryBuildLineSplitSegments(
				1000003, 2000003,
				1000000, 2000000,
				locations, segments)

			check("Reversed translated split accepted", success)

			check("Reversed translated segment count",
				  segments.Count = 2)

			If segments.Count = 2 Then

				check("Reversed translated direction preserved",
					  segments.All(
						  Function(s)
							  Return s.EndPointD.X <
									 s.StartPointD.X AndAlso
									 s.EndPointD.Y <
									 s.StartPointD.Y
						  End Function))

				check("Reversed translated original start preserved",
					  segments(0).StartPointD.X = 1000003 AndAlso
					  segments(0).StartPointD.Y = 2000003)

				check("Reversed translated original end preserved",
					  segments(1).EndPointD.X = 1000000 AndAlso
					  segments(1).EndPointD.Y = 2000000)

			End If

			'----------------------------------------
			' Invalid translated split locations.
			'----------------------------------------
			Dim reject As Action(Of String,
				List(Of (X As Double, Y As Double))) =
				Sub(description, testLocations)

					Dim rejected As Boolean =
						Not TryBuildLineSplitSegments(
							1000000, 2000000,
							1000010, 2000000,
							testLocations, segments)

					check(description, rejected)

					check(description & " - output empty",
						  segments.Count = 0)

				End Sub

			reject(
				"Translated off-Line location rejected",
				New List(Of (X As Double, Y As Double)) From {
					(1000005.0, 2000000.00001)
				})

			reject(
				"Translated small off-Line deviation rejected",
				New List(Of (X As Double, Y As Double)) From {
					(1000005.0, 2000000.00000001)
				})

			reject(
				"Translated near-start off-Line location rejected",
				New List(Of (X As Double, Y As Double)) From {
					(1000000.00000001, 2000000.00000001)
				})

			reject(
				"Translated near-end off-Line location rejected",
				New List(Of (X As Double, Y As Double)) From {
					(1000010.0 - 0.00000001,
					 2000000.00000001)
				})

			reject(
				"Translated invalid later location rejected",
				New List(Of (X As Double, Y As Double)) From {
					(1000002.0, 2000000.0),
					(1000007.0, 2000000.00000001)
				})

			reject(
				"Translated invalid short middle segment rejected",
				New List(Of (X As Double, Y As Double)) From {
					(1000005.0, 2000000.0),
					(1000005.00000001, 2000000.00000001)
				})

			reject(
				"Translated coordinate collapse rejected",
				New List(Of (X As Double, Y As Double)) From {
					(1000000.0 + 0.000000000001,
					 2000000.0)
				})

			'----------------------------------------
			' Recovery following invalid solutions.
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					(1000005.0, 2000000.0)
				}

			success = TryBuildLineSplitSegments(
				1000000, 2000000,
				1000010, 2000000,
				locations, segments)

			check("Translated valid solution after rejection",
				  success)

			check("Translated recovery segment count",
				  segments.Count = 2)

			Debug.WriteLine("------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("====================================")

		End Sub

		Public Shared Sub TestArcSplitSegmentConstruction()

			Debug.WriteLine(
				"===== ARC SPLIT SEGMENT CONSTRUCTION TEST =====")

			Const tolerance As Double = 0.000000000001
			Const twoPi As Double = 2.0 * Math.PI

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim check As Action(Of String, Boolean) =
				Sub(description, testPassed)

					If testPassed Then
						passed += 1
					Else
						failed += 1
					End If

					Debug.WriteLine(
						$"{If(testPassed, "PASS", "FAIL")} | " &
						description)

				End Sub

			Dim radians As Func(Of Double, Double) =
				Function(degrees)
					Return degrees * Math.PI / 180.0
				End Function

			'----------------------------------------
			' Reusable valid Arc construction test.
			'----------------------------------------
			Dim testArc As Action(Of String,
				Double, Double, Double,
				Double, Double, Boolean, Double()) =
				Sub(description,
					centerX, centerY, radius,
					startAngle, endAngle, clockwise,
					splitParameters)

					Dim center As New PointD(centerX, centerY)

					Dim originalSweep As Double =
						GetDirectedArcSweep(
							startAngle,
							endAngle,
							clockwise)

					Dim originalLength As Double =
						originalSweep * radius

					Dim direction As Double =
						If(clockwise, -1.0, 1.0)

					Dim locations As New List(Of (
						X As Double, Y As Double))

					For Each parameter In splitParameters

						Dim angle As Double =
							startAngle +
							direction * originalSweep * parameter

						Dim pt As PointD =
							PointOnCircleD(center, radius, angle)

						locations.Add((pt.X, pt.Y))

					Next

					Dim segments As List(Of ArcSegment2D) = Nothing

					Dim success As Boolean =
						TryBuildArcSplitSegments(
							centerX,
							centerY,
							radius,
							startAngle,
							endAngle,
							clockwise,
							locations,
							segments)

					Dim expectedCount As Integer =
						splitParameters.Length + 1

					check(description & " - accepted",
						  success)

					check(description & " - segment count",
						  segments.Count = expectedCount)

					If segments.Count <> expectedCount Then Return

					check(description & " - centers preserved",
						  segments.All(
							  Function(s)
								  Return s.CenterD.X = centerX AndAlso
										 s.CenterD.Y = centerY
							  End Function))

					check(description & " - radii preserved",
						  segments.All(
							  Function(s) s.Radius = radius))

					check(description & " - direction preserved",
						  segments.All(
							  Function(s)
								  Return s.IsClockwise = clockwise
							  End Function))

					check(description & " - positive lengths",
						  segments.All(
							  Function(s) s.Length > tolerance))

					Dim originalStart As PointD =
						PointOnCircleD(center, radius, startAngle)

					Dim originalEnd As PointD =
						PointOnCircleD(center, radius, endAngle)

					check(description & " - original start preserved",
						  segments(0).StartPointD.X =
						  originalStart.X AndAlso
						  segments(0).StartPointD.Y =
						  originalStart.Y)

					check(description & " - original end preserved",
						  segments(segments.Count - 1).EndPointD.X =
						  originalEnd.X AndAlso
						  segments(segments.Count - 1).EndPointD.Y =
						  originalEnd.Y)

					Dim combinedSweep As Double =
						segments.Sum(
							Function(s)
								Return GetDirectedArcSweep(
									s.StartAngle,
									s.EndAngle,
									s.IsClockwise)
							End Function)

					check(description & " - combined sweep preserved",
						  Math.Abs(combinedSweep - originalSweep) <=
						  tolerance * Math.Max(1.0, originalSweep))

					check(description & " - combined length preserved",
						  Math.Abs(
							  segments.Sum(Function(s) s.Length) -
							  originalLength) <=
						  tolerance * Math.Max(1.0, originalLength))

					Dim sharedAngles As Boolean = True
					Dim sharedEndpoints As Boolean = True
					Dim splitLocationsPreserved As Boolean = True
					Dim individualSweepsPreserved As Boolean = True

					Const machineEpsilon As Double =
						0.00000000000000022204460492503131

					Dim previousParameter As Double = 0.0

					For i As Integer = 0 To segments.Count - 1

						Dim nextParameter As Double =
							If(i < splitParameters.Length,
							   splitParameters.ElementAtOrDefault(i),
							   1.0)

						Dim expectedSweep As Double =
							(nextParameter - previousParameter) *
							originalSweep

						Dim actualSweep As Double =
							GetDirectedArcSweep(
								segments(i).StartAngle,
								segments(i).EndAngle,
								segments(i).IsClockwise)

						Dim coordinateError As Double =
							machineEpsilon *
							(Math.Abs(centerX) +
							 Math.Abs(centerY) +
							 2.0 * radius)

						Dim sweepTolerance As Double =
							tolerance * Math.Max(1.0, expectedSweep) +
							coordinateError / radius

						If Math.Abs(actualSweep - expectedSweep) >
						   sweepTolerance Then

							individualSweepsPreserved = False

						End If

						previousParameter = nextParameter

						If i >= segments.Count - 1 Then Continue For

						If segments(i).EndAngle <>
						   segments(i + 1).StartAngle Then

							sharedAngles = False

						End If

						If segments(i).EndPointD.X <>
						   segments(i + 1).StartPointD.X OrElse
						   segments(i).EndPointD.Y <>
						   segments(i + 1).StartPointD.Y Then

							sharedEndpoints = False

						End If

						Dim dx As Double =
							segments(i).EndPointD.X - locations(i).X

						Dim dy As Double =
							segments(i).EndPointD.Y - locations(i).Y

						Dim locationError As Double =
							Math.Sqrt(dx * dx + dy * dy)

						Dim locationTolerance As Double =
							tolerance * Math.Max(1.0, radius) +
							coordinateError

						If locationError > locationTolerance Then

							splitLocationsPreserved = False

						End If

					Next

					check(description & " - shared angles preserved",
						  sharedAngles)

					check(description & " - shared endpoints preserved",
						  sharedEndpoints)

					check(description & " - split locations preserved",
						  splitLocationsPreserved)

					check(description & " - individual sweeps preserved",
						  individualSweepsPreserved)

				End Sub

			'----------------------------------------
			' Valid Arc construction cases.
			'----------------------------------------
			testArc(
				"CCW quarter Arc",
				0, 0, 5,
				radians(0), radians(90),
				False, New Double() {0.5})

			testArc(
				"CW quarter Arc",
				0, 0, 5,
				radians(90), radians(0),
				True, New Double() {0.5})

			testArc(
				"CCW major Arc",
				0, 0, 5,
				radians(0), radians(270),
				False, New Double() {0.25})

			testArc(
				"CW major Arc",
				0, 0, 5,
				radians(270), radians(0),
				True, New Double() {0.25})

			testArc(
				"CCW zero crossing",
				0, 0, 5,
				radians(350), radians(10),
				False, New Double() {0.5})

			testArc(
				"CW zero crossing",
				0, 0, 5,
				radians(10), radians(350),
				True, New Double() {0.5})

			testArc(
				"CCW two split locations",
				0, 0, 5,
				radians(0), radians(270),
				False, New Double() {0.25, 0.75})

			testArc(
				"CW two split locations",
				0, 0, 5,
				radians(270), radians(0),
				True, New Double() {0.25, 0.75})

			testArc(
				"CCW negative start angle",
				0, 0, 5,
				radians(-30), radians(60),
				False, New Double() {0.5})

			testArc(
				"CW negative end angle",
				0, 0, 5,
				radians(60), radians(-30),
				True, New Double() {0.5})

			testArc(
				"CCW shifted angles",
				0, 0, 5,
				radians(390), radians(480),
				False, New Double() {0.5})

			testArc(
				"CW shifted angles",
				0, 0, 5,
				radians(480), radians(390),
				True, New Double() {0.5})

			testArc(
				"Positive translated Arc",
				1000000, 2000000, 5,
				radians(0), radians(90),
				False, New Double() {0.333333333333333})

			testArc(
				"Negative translated Arc",
				-1000000, -2000000, 5,
				radians(90), radians(0),
				True, New Double() {0.333333333333333})

			testArc(
				"Closely spaced split locations",
				0, 0, 5,
				radians(0), radians(180),
				False, New Double() {0.5, 0.50000001})

			testArc(
				"Small radius Arc",
				0, 0, 0.0001,
				radians(0), radians(90),
				False, New Double() {0.5})

			testArc(
				"Large radius Arc",
				0, 0, 1000000,
				radians(0), radians(90),
				False, New Double() {0.5})

			testArc(
				"Near-full-circle partial Arc",
				0, 0, 5,
				radians(0), radians(359.999),
				False, New Double() {0.5})

			'----------------------------------------
			' Invalid split locations.
			'----------------------------------------
			Dim rejectedSegments As List(Of ArcSegment2D) = Nothing

			Dim reject As Action(Of String,
				List(Of (X As Double, Y As Double))) =
				Sub(description, testLocations)

					Dim rejected As Boolean =
						Not TryBuildArcSplitSegments(
							0, 0, 5,
							0, Math.PI / 2.0,
							False,
							testLocations,
							rejectedSegments)

					check(description, rejected)

					check(description & " - output empty",
						  rejectedSegments.Count = 0)

				End Sub

			Dim p30 As PointD =
				PointOnCircleD(
					New PointD(0, 0), 5, radians(30))

			Dim p60 As PointD =
				PointOnCircleD(
					New PointD(0, 0), 5, radians(60))

			Dim p90 As PointD =
				PointOnCircleD(
					New PointD(0, 0), 5, radians(90))

			reject("Missing split locations", Nothing)

			reject(
				"Empty split locations",
				New List(Of (X As Double, Y As Double)))

			reject(
				"Original start location rejected",
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0)
				})

			reject(
				"Original end location rejected",
				New List(Of (X As Double, Y As Double)) From {
					(p90.X, p90.Y)
				})

			reject(
				"Location outside directed sweep rejected",
				New List(Of (X As Double, Y As Double)) From {
					(-5.0, 0.0)
				})

			reject(
				"Location at center rejected",
				New List(Of (X As Double, Y As Double)) From {
					(0.0, 0.0)
				})

			reject(
				"Location inside radius rejected",
				New List(Of (X As Double, Y As Double)) From {
					(p30.X * 0.99, p30.Y * 0.99)
				})

			reject(
				"Location outside radius rejected",
				New List(Of (X As Double, Y As Double)) From {
					(p30.X * 1.01, p30.Y * 1.01)
				})

			reject(
				"Duplicate split locations rejected",
				New List(Of (X As Double, Y As Double)) From {
					(p30.X, p30.Y),
					(p30.X, p30.Y)
				})

			reject(
				"Reversed split order rejected",
				New List(Of (X As Double, Y As Double)) From {
					(p60.X, p60.Y),
					(p30.X, p30.Y)
				})

			reject(
				"NaN split X rejected",
				New List(Of (X As Double, Y As Double)) From {
					(Double.NaN, p30.Y)
				})

			reject(
				"NaN split Y rejected",
				New List(Of (X As Double, Y As Double)) From {
					(p30.X, Double.NaN)
				})

			reject(
				"Infinite split X rejected",
				New List(Of (X As Double, Y As Double)) From {
					(Double.PositiveInfinity, p30.Y)
				})

			reject(
				"Infinite split Y rejected",
				New List(Of (X As Double, Y As Double)) From {
					(p30.X, Double.NegativeInfinity)
				})

			reject(
				"Invalid later split location rejected",
				New List(Of (X As Double, Y As Double)) From {
					(p30.X, p30.Y),
					(p60.X * 1.01, p60.Y * 1.01)
				})

			'----------------------------------------
			' Invalid original Arc geometry.
			'----------------------------------------
			Dim validLocations As New List(Of (
				X As Double, Y As Double)) From {
					(p30.X, p30.Y)
				}

			Dim rejectOriginal As Action(Of String,
				Double, Double, Double, Double, Double, Boolean) =
				Sub(description,
					centerX, centerY, radius,
					startAngle, endAngle, clockwise)

					Dim rejected As Boolean =
						Not TryBuildArcSplitSegments(
							centerX,
							centerY,
							radius,
							startAngle,
							endAngle,
							clockwise,
							validLocations,
							rejectedSegments)

					check(description, rejected)

					check(description & " - output empty",
						  rejectedSegments.Count = 0)

				End Sub

			rejectOriginal(
				"Zero radius rejected",
				0, 0, 0, 0, Math.PI / 2.0, False)

			rejectOriginal(
				"Negative radius rejected",
				0, 0, -5, 0, Math.PI / 2.0, False)

			rejectOriginal(
				"NaN radius rejected",
				0, 0, Double.NaN, 0, Math.PI / 2.0, False)

			rejectOriginal(
				"Infinite radius rejected",
				0, 0, Double.PositiveInfinity,
				0, Math.PI / 2.0, False)

			rejectOriginal(
				"NaN center X rejected",
				Double.NaN, 0, 5,
				0, Math.PI / 2.0, False)

			rejectOriginal(
				"Infinite center Y rejected",
				0, Double.PositiveInfinity, 5,
				0, Math.PI / 2.0, False)

			rejectOriginal(
				"NaN start angle rejected",
				0, 0, 5,
				Double.NaN, Math.PI / 2.0, False)

			rejectOriginal(
				"Infinite end angle rejected",
				0, 0, 5,
				0, Double.PositiveInfinity, False)

			rejectOriginal(
				"Zero sweep rejected",
				0, 0, 5, 0, 0, False)

			rejectOriginal(
				"CCW full circle rejected",
				0, 0, 5, 0, twoPi, False)

			rejectOriginal(
				"CW full circle rejected",
				0, 0, 5, twoPi, 0, True)

			rejectOriginal(
				"Shifted full circle rejected",
				0, 0, 5,
				radians(45), radians(405), False)

			'----------------------------------------
			' Recovery following rejected solutions.
			'----------------------------------------
			Dim recoverySuccess As Boolean =
				TryBuildArcSplitSegments(
					0, 0, 5,
					0, Math.PI / 2.0,
					False,
					validLocations,
					rejectedSegments)

			check("Valid Arc accepted after rejection",
				  recoverySuccess)

			check("Recovery segment count",
				  rejectedSegments.Count = 2)

			Debug.WriteLine("------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("====================================")

		End Sub

		Public Shared Sub TestArcSplitConstructionPrecision()

			Debug.WriteLine(
				"===== ARC SPLIT CONSTRUCTION PRECISION TEST =====")

			Const tolerance As Double = 0.000000000001
			Const twoPi As Double = 2.0 * Math.PI

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim check As Action(Of String, Boolean) =
				Sub(description, testPassed)

					If testPassed Then
						passed += 1
					Else
						failed += 1
					End If

					Debug.WriteLine(
						$"{If(testPassed, "PASS", "FAIL")} | " &
						description)

				End Sub

			Dim segments As List(Of ArcSegment2D) = Nothing
			Dim success As Boolean

			Dim center As New PointD(1000000, 2000000)

			'----------------------------------------
			' Translated closely spaced CCW splits.
			'----------------------------------------
			Dim p1 As PointD =
				PointOnCircleD(center, 5.0, Math.PI / 4.0)

			Dim p2 As PointD =
				PointOnCircleD(
					center, 5.0,
					Math.PI / 4.0 + 0.00000001)

			Dim locations As New List(Of (
				X As Double, Y As Double)) From {
					(p1.X, p1.Y),
					(p2.X, p2.Y)
				}

			success = TryBuildArcSplitSegments(
				center.X, center.Y, 5.0,
				0, Math.PI / 2.0, False,
				locations, segments)

			check("Translated close CCW splits accepted",
				  success)

			check("Translated close CCW segment count",
				  segments.Count = 3)

			If segments.Count = 3 Then

				check("Translated CCW short Arc positive",
					  segments(1).Length > tolerance)

				check("Translated CCW short Arc preserved",
					  segments(1).Length < 0.000001)

				check("Translated CCW direction preserved",
					  segments.All(
						  Function(s) Not s.IsClockwise))

				check("Translated CCW combined length",
					  Math.Abs(
						  segments.Sum(Function(s) s.Length) -
						  5.0 * Math.PI / 2.0) <=
						  tolerance * 5.0 * Math.PI / 2.0)

				check("Translated CCW shared endpoints",
					  segments(0).EndPointD.X =
					  segments(1).StartPointD.X AndAlso
					  segments(0).EndPointD.Y =
					  segments(1).StartPointD.Y AndAlso
					  segments(1).EndPointD.X =
					  segments(2).StartPointD.X AndAlso
					  segments(1).EndPointD.Y =
					  segments(2).StartPointD.Y)

			End If

			'----------------------------------------
			' Reverse the same translated Arc.
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					(p2.X, p2.Y),
					(p1.X, p1.Y)
				}

			success = TryBuildArcSplitSegments(
				center.X, center.Y, 5.0,
				Math.PI / 2.0, 0, True,
				locations, segments)

			check("Translated close CW splits accepted",
				  success)

			check("Translated close CW segment count",
				  segments.Count = 3)

			If segments.Count = 3 Then

				check("Translated CW short Arc positive",
					  segments(1).Length > tolerance)

				check("Translated CW short Arc preserved",
					  segments(1).Length < 0.000001)

				check("Translated CW direction preserved",
					  segments.All(
						  Function(s) s.IsClockwise))

				check("Translated CW combined length",
					  Math.Abs(
						  segments.Sum(Function(s) s.Length) -
						  5.0 * Math.PI / 2.0) <=
						  tolerance * 5.0 * Math.PI / 2.0)

				check("Translated CW shared endpoints",
					  segments(0).EndPointD.X =
					  segments(1).StartPointD.X AndAlso
					  segments(0).EndPointD.Y =
					  segments(1).StartPointD.Y AndAlso
					  segments(1).EndPointD.X =
					  segments(2).StartPointD.X AndAlso
					  segments(1).EndPointD.Y =
					  segments(2).StartPointD.Y)

			End If

			'----------------------------------------
			' Reusable atomic rejection test.
			'----------------------------------------
			Dim reject As Action(Of String,
				Double, Double, Double,
				Double, Double, Boolean,
				List(Of (X As Double, Y As Double))) =
				Sub(description,
					centerX, centerY, radius,
					startAngle, endAngle, clockwise,
					testLocations)

					Dim rejected As Boolean =
						Not TryBuildArcSplitSegments(
							centerX, centerY, radius,
							startAngle, endAngle, clockwise,
							testLocations, segments)

					check(description, rejected)

					check(description & " - output empty",
						  segments.Count = 0)

				End Sub

			'----------------------------------------
			' Translated off-radius locations.
			'----------------------------------------
			Dim outsidePoint As PointD =
				PointOnCircleD(
					center, 5.00000001, Math.PI / 4.0)

			Dim insidePoint As PointD =
				PointOnCircleD(
					center, 4.99999999, Math.PI / 4.0)

			reject(
				"Translated outside-radius location rejected",
				center.X, center.Y, 5.0,
				0, Math.PI / 2.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(outsidePoint.X, outsidePoint.Y)
				})

			reject(
				"Translated inside-radius location rejected",
				center.X, center.Y, 5.0,
				0, Math.PI / 2.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(insidePoint.X, insidePoint.Y)
				})

			Dim validFirst As PointD =
				PointOnCircleD(
					center, 5.0, Math.PI / 6.0)

			Dim invalidSecond As PointD =
				PointOnCircleD(
					center, 5.00000001, Math.PI / 3.0)

			reject(
				"Translated invalid later location rejected",
				center.X, center.Y, 5.0,
				0, Math.PI / 2.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(validFirst.X, validFirst.Y),
					(invalidSecond.X, invalidSecond.Y)
				})

			'----------------------------------------
			' Coordinate precision collapse.
			'----------------------------------------
			Dim collapsedPoint As PointD =
				PointOnCircleD(
					center, 5.0, 0.0000000000001)

			reject(
				"Translated split collapses to start",
				center.X, center.Y, 5.0,
				0, Math.PI / 2.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(collapsedPoint.X, collapsedPoint.Y)
				})

			collapsedPoint =
				PointOnCircleD(
					center, 5.0,
					Math.PI / 2.0 - 0.0000000000001)

			reject(
				"Translated split collapses to end",
				center.X, center.Y, 5.0,
				0, Math.PI / 2.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(collapsedPoint.X, collapsedPoint.Y)
				})

			Dim largeCenter As New PointD(
				1.0E+16,
				1.0E+16)

			collapsedPoint =
				PointOnCircleD(
					largeCenter, 0.1, Math.PI / 4.0)

			reject(
				"Unrepresentable Arc geometry rejected",
				largeCenter.X, largeCenter.Y, 0.1,
				0, Math.PI / 2.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(collapsedPoint.X, collapsedPoint.Y)
				})

			'----------------------------------------
			' Near-full-circle resulting Arcs.
			'----------------------------------------
			center = New PointD(0, 0)

			Dim originalSweep As Double =
				twoPi - 0.000002

			Dim splitAngle As Double =
				originalSweep - 0.0000001

			Dim nearFullPoint As PointD =
				PointOnCircleD(center, 5.0, splitAngle)

			locations =
				New List(Of (X As Double, Y As Double)) From {
					(nearFullPoint.X, nearFullPoint.Y)
				}

			success = TryBuildArcSplitSegments(
				0, 0, 5.0,
				0, originalSweep, False,
				locations, segments)

			check("Near-full CCW resulting Arc accepted",
				  success)

			check("Near-full CCW segment count",
				  segments.Count = 2)

			If segments.Count = 2 Then

				Dim firstSweep As Double =
					GetDirectedArcSweep(
						segments(0).StartAngle,
						segments(0).EndAngle,
						segments(0).IsClockwise)

				check("Near-full CCW Arc remains partial",
					  firstSweep < twoPi)

				check("Near-full CCW short remainder preserved",
					  Math.Abs(
						  segments(1).Length -
						  0.0000005) <= tolerance)

				check("Near-full CCW combined length",
					  Math.Abs(
						  segments.Sum(Function(s) s.Length) -
						  originalSweep * 5.0) <=
						  tolerance * originalSweep * 5.0)

			End If

			'----------------------------------------
			' Reverse near-full-circle construction.
			'----------------------------------------
			success = TryBuildArcSplitSegments(
				0, 0, 5.0,
				originalSweep, 0, True,
				locations, segments)

			check("Near-full CW resulting Arc accepted",
				  success)

			check("Near-full CW segment count",
				  segments.Count = 2)

			If segments.Count = 2 Then

				Dim secondSweep As Double =
					GetDirectedArcSweep(
						segments(1).StartAngle,
						segments(1).EndAngle,
						segments(1).IsClockwise)

				check("Near-full CW Arc remains partial",
					  secondSweep < twoPi)

				check("Near-full CW short remainder preserved",
					  Math.Abs(
						  segments(0).Length -
						  0.0000005) <= tolerance)

				check("Near-full CW combined length",
					  Math.Abs(
						  segments.Sum(Function(s) s.Length) -
						  originalSweep * 5.0) <=
						  tolerance * originalSweep * 5.0)

			End If

			'----------------------------------------
			' Full-circle interpretation conflict.
			'
			' Original Arc has a valid partial sweep.
			' The unwrapped split angle would cause
			' the resulting major Arc to be treated
			' as a full circle by GetDirectedArcSweep.
			'----------------------------------------
			Dim wrappedStart As Double = 0.0000005
			Dim wrappedEnd As Double = 0.00000025

			Dim wrappedSplit As PointD =
				PointOnCircleD(
					center, 5.0, 0.000000125)

			reject(
				"CCW full-circle interpretation conflict rejected",
				0, 0, 5.0,
				wrappedStart, wrappedEnd, False,
				New List(Of (X As Double, Y As Double)) From {
					(wrappedSplit.X, wrappedSplit.Y)
				})

			'----------------------------------------
			' Extremely small resulting sweeps.
			'----------------------------------------
			Dim tinyPoint As PointD =
				PointOnCircleD(
					center, 5.0, 0.0000000000001)

			reject(
				"Sub-tolerance starting sweep rejected",
				0, 0, 5.0,
				0, Math.PI / 2.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(tinyPoint.X, tinyPoint.Y)
				})

			tinyPoint =
				PointOnCircleD(
					center, 5.0,
					Math.PI / 2.0 - 0.0000000000001)

			reject(
				"Sub-tolerance ending sweep rejected",
				0, 0, 5.0,
				0, Math.PI / 2.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(tinyPoint.X, tinyPoint.Y)
				})

			p1 =
				PointOnCircleD(
					center, 5.0, Math.PI / 4.0)

			p2 =
				PointOnCircleD(
					center, 5.0,
					Math.PI / 4.0 + 0.0000000000001)

			reject(
				"Sub-tolerance middle sweep rejected",
				0, 0, 5.0,
				0, Math.PI / 2.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(p1.X, p1.Y),
					(p2.X, p2.Y)
				})

			'----------------------------------------
			' Invalid final segment after earlier
			' temporary segments have been built.
			'----------------------------------------
			p1 =
				PointOnCircleD(
					center, 5.0, Math.PI / 6.0)

			p2 =
				PointOnCircleD(
					center, 5.0,
					Math.PI / 2.0 - 0.0000000000001)

			reject(
				"Invalid final Arc rejects entire solution",
				0, 0, 5.0,
				0, Math.PI / 2.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(p1.X, p1.Y),
					(p2.X, p2.Y)
				})

			'----------------------------------------
			' Recovery following rejected solutions.
			'----------------------------------------
			locations =
				New List(Of (X As Double, Y As Double)) From {
					(p1.X, p1.Y)
				}

			success = TryBuildArcSplitSegments(
				0, 0, 5.0,
				0, Math.PI / 2.0, False,
				locations, segments)

			check("Valid Arc accepted after precision rejection",
				  success)

			check("Precision recovery segment count",
				  segments.Count = 2)

			Debug.WriteLine("------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("====================================")

		End Sub

		Public Shared Sub TestCircleSplitSegmentConstruction()

			Debug.WriteLine(
				"===== CIRCLE SPLIT SEGMENT CONSTRUCTION TEST =====")

			Const tolerance As Double = 0.000000000001
			Const twoPi As Double = 2.0 * Math.PI
			Const machineEpsilon As Double = 0.00000000000000022204460492503131

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim check As Action(Of String, Boolean) =
				Sub(description, testPassed)

					If testPassed Then
						passed += 1
					Else
						failed += 1
					End If

					Debug.WriteLine(
						$"{If(testPassed, "PASS", "FAIL")} | " &
						description)

				End Sub

			Dim radians As Func(Of Double, Double) =
				Function(degrees)
					Return degrees * Math.PI / 180.0
				End Function

			'----------------------------------------
			' Reusable valid Circle construction test.
			'----------------------------------------
			Dim testCircle As Action(Of String,
				Double, Double, Double, Boolean,
				Double(), Double) =
				Sub(description,
					centerX, centerY, radius, clockwise,
					splitAngles, expectedFirstSweep)

					Dim center As New PointD(centerX, centerY)

					Dim locations As New List(Of (
						X As Double, Y As Double))

					For Each angle In splitAngles

						Dim pt As PointD =
							PointOnCircleD(
								center,
								radius,
								radians(angle))

						locations.Add((pt.X, pt.Y))

					Next

					Dim preparedLocations As List(Of (
						X As Double, Y As Double)) = Nothing

					Dim prepared As Boolean =
						TryPrepareCircleSplitLocations(
							centerX,
							centerY,
							radius,
							clockwise,
							locations,
							preparedLocations)

					check(description & " - locations prepared",
						  prepared)

					check(description & " - prepared location count",
						  preparedLocations.Count = 2)

					Dim segments As List(Of ArcSegment2D) = Nothing

					Dim success As Boolean =
						TryBuildCircleSplitSegments(
							centerX,
							centerY,
							radius,
							clockwise,
							preparedLocations,
							segments)

					check(description & " - construction accepted",
						  success)

					check(description & " - exactly two Arcs",
						  segments.Count = 2)

					If segments.Count <> 2 Then Return

					Dim arc1 As ArcSegment2D = segments(0)
					Dim arc2 As ArcSegment2D = segments(1)

					check(description & " - centers preserved",
						  segments.All(
							  Function(s)
								  Return s.CenterD.X = centerX AndAlso
										 s.CenterD.Y = centerY
							  End Function))

					check(description & " - radii preserved",
						  segments.All(
							  Function(s) s.Radius = radius))

					check(description & " - direction preserved",
						  segments.All(
							  Function(s)
								  Return s.IsClockwise = clockwise
							  End Function))

					check(description & " - positive Arc lengths",
						  segments.All(
							  Function(s) s.Length > tolerance))

					Dim sweep1 As Double =
						GetDirectedArcSweep(
							arc1.StartAngle,
							arc1.EndAngle,
							arc1.IsClockwise)

					Dim sweep2 As Double =
						GetDirectedArcSweep(
							arc2.StartAngle,
							arc2.EndAngle,
							arc2.IsClockwise)

					check(description & " - both Arcs partial",
						  sweep1 > tolerance AndAlso
						  sweep1 < twoPi AndAlso
						  sweep2 > tolerance AndAlso
						  sweep2 < twoPi)

					Dim coordinateError As Double =
						machineEpsilon *
						(Math.Abs(centerX) +
						 Math.Abs(centerY) +
						 2.0 * radius)

					Dim sweepTolerance As Double =
						tolerance * twoPi +
						2.0 * coordinateError / radius

					check(description & " - first sweep preserved",
						  Math.Abs(
							  sweep1 -
							  radians(expectedFirstSweep)) <=
						  sweepTolerance)

					check(description & " - complementary sweep preserved",
						  Math.Abs(
							  sweep2 -
							  (twoPi - radians(expectedFirstSweep))) <=
						  sweepTolerance)

					check(description & " - combined sweep preserved",
						  Math.Abs(sweep1 + sweep2 - twoPi) <=
						  tolerance * twoPi)

					Dim circumference As Double =
						twoPi * radius

					check(description & " - circumference preserved",
						  Math.Abs(
							  arc1.Length + arc2.Length -
							  circumference) <=
						  tolerance * Math.Max(1.0, circumference))

					check(description & " - first shared angle",
						  arc1.EndAngle = arc2.StartAngle)

					check(description & " - closing shared angle",
						  arc2.EndAngle = arc1.StartAngle)

					check(description & " - first shared endpoint",
						  arc1.EndPointD.X = arc2.StartPointD.X AndAlso
						  arc1.EndPointD.Y = arc2.StartPointD.Y)

					check(description & " - closing shared endpoint",
						  arc2.EndPointD.X = arc1.StartPointD.X AndAlso
						  arc2.EndPointD.Y = arc1.StartPointD.Y)

					Dim locationTolerance As Double =
						tolerance * Math.Max(1.0, radius) +
						coordinateError

					Dim dx1 As Double =
						arc1.StartPointD.X - preparedLocations(0).X

					Dim dy1 As Double =
						arc1.StartPointD.Y - preparedLocations(0).Y

					Dim dx2 As Double =
						arc1.EndPointD.X - preparedLocations(1).X

					Dim dy2 As Double =
						arc1.EndPointD.Y - preparedLocations(1).Y

					check(description & " - first split location preserved",
						  Math.Sqrt(dx1 * dx1 + dy1 * dy1) <=
						  locationTolerance)

					check(description & " - second split location preserved",
						  Math.Sqrt(dx2 * dx2 + dy2 * dy2) <=
						  locationTolerance)

					check(description & " - distinct split endpoints",
						  arc1.StartPointD.X <> arc1.EndPointD.X OrElse
						  arc1.StartPointD.Y <> arc1.EndPointD.Y)

				End Sub

			'----------------------------------------
			' Scenario 1: Midpoint.
			'----------------------------------------
			testCircle(
				"CCW midpoint",
				0, 0, 5.0, False,
				New Double() {180.0},
				180.0)

			testCircle(
				"CW midpoint",
				0, 0, 5.0, True,
				New Double() {180.0},
				180.0)

			'----------------------------------------
			' Scenario 2: One calculated location.
			'----------------------------------------
			testCircle(
				"CCW one location at 90 degrees",
				0, 0, 5.0, False,
				New Double() {90.0},
				90.0)

			testCircle(
				"CW one location at 90 degrees",
				0, 0, 5.0, True,
				New Double() {90.0},
				270.0)

			testCircle(
				"CCW one location at 270 degrees",
				0, 0, 5.0, False,
				New Double() {270.0},
				270.0)

			testCircle(
				"CW one location at 270 degrees",
				0, 0, 5.0, True,
				New Double() {270.0},
				90.0)

			testCircle(
				"CCW arbitrary single location",
				0, 0, 5.0, False,
				New Double() {37.0},
				37.0)

			testCircle(
				"CW arbitrary single location",
				0, 0, 5.0, True,
				New Double() {37.0},
				323.0)

			'----------------------------------------
			' Scenario 3: Two calculated locations.
			' Neither location is at 3 o'clock.
			'----------------------------------------
			testCircle(
				"CCW two intersections",
				0, 0, 5.0, False,
				New Double() {120.0, 240.0},
				120.0)

			testCircle(
				"CW two intersections",
				0, 0, 5.0, True,
				New Double() {120.0, 240.0},
				120.0)

			testCircle(
				"CCW unsorted intersections",
				0, 0, 5.0, False,
				New Double() {240.0, 120.0},
				120.0)

			testCircle(
				"CW unsorted intersections",
				0, 0, 5.0, True,
				New Double() {240.0, 120.0},
				120.0)

			testCircle(
				"CCW intersections straddle reference",
				0, 0, 5.0, False,
				New Double() {30.0, 330.0},
				300.0)

			testCircle(
				"CW intersections straddle reference",
				0, 0, 5.0, True,
				New Double() {30.0, 330.0},
				300.0)

			'----------------------------------------
			' Two intersections including 3 o'clock.
			'----------------------------------------
			testCircle(
				"CCW intersection at reference",
				0, 0, 5.0, False,
				New Double() {0.0, 90.0},
				90.0)

			testCircle(
				"CW intersection at reference",
				0, 0, 5.0, True,
				New Double() {0.0, 90.0},
				270.0)

			'----------------------------------------
			' Translated geometry and radius variation.
			'----------------------------------------
			testCircle(
				"Positive translated Circle",
				1000000, 2000000, 5.0, False,
				New Double() {37.0, 213.0},
				176.0)

			testCircle(
				"Negative translated Circle",
				-1000000, -2000000, 5.0, True,
				New Double() {37.0, 213.0},
				176.0)

			testCircle(
				"Small radius Circle",
				0, 0, 0.0001, False,
				New Double() {180.0},
				180.0)

			testCircle(
				"Large radius Circle",
				0, 0, 1000000, True,
				New Double() {180.0},
				180.0)

			'----------------------------------------
			' Invalid construction input.
			'----------------------------------------
			Dim rejectedSegments As List(Of ArcSegment2D) = Nothing

			Dim reject As Action(Of String,
				Double, Double, Double, Boolean,
				List(Of (X As Double, Y As Double))) =
				Sub(description,
					centerX, centerY, radius, clockwise,
					testLocations)

					Dim rejected As Boolean =
						Not TryBuildCircleSplitSegments(
							centerX,
							centerY,
							radius,
							clockwise,
							testLocations,
							rejectedSegments)

					check(description, rejected)

					check(description & " - output empty",
						  rejectedSegments.Count = 0)

				End Sub

			Dim validLocations As New List(Of (
				X As Double, Y As Double)) From {
					(5.0, 0.0),
					(0.0, 5.0)
				}

			reject(
				"Missing locations rejected",
				0, 0, 5.0, False,
				Nothing)

			reject(
				"Empty locations rejected",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)))

			reject(
				"Single location rejected by construction",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0)
				})

			reject(
				"Three locations rejected",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0),
					(0.0, 5.0),
					(-5.0, 0.0)
				})

			reject(
				"Duplicate locations rejected",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0),
					(5.0, 0.0)
				})

			reject(
				"Reversed location order rejected",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(0.0, 5.0),
					(5.0, 0.0)
				})

			reject(
				"Location at center rejected",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0),
					(0.0, 0.0)
				})

			reject(
				"Inside-radius location rejected",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0),
					(0.0, 4.99)
				})

			reject(
				"Outside-radius location rejected",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0),
					(0.0, 5.01)
				})

			reject(
				"NaN location X rejected",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0),
					(Double.NaN, 5.0)
				})

			reject(
				"NaN location Y rejected",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0),
					(0.0, Double.NaN)
				})

			reject(
				"Infinite location X rejected",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0),
					(Double.PositiveInfinity, 5.0)
				})

			reject(
				"Infinite location Y rejected",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0),
					(0.0, Double.NegativeInfinity)
				})

			'----------------------------------------
			' Invalid original Circle geometry.
			'----------------------------------------
			reject(
				"Zero radius rejected",
				0, 0, 0.0, False,
				validLocations)

			reject(
				"Negative radius rejected",
				0, 0, -5.0, False,
				validLocations)

			reject(
				"NaN radius rejected",
				0, 0, Double.NaN, False,
				validLocations)

			reject(
				"Infinite radius rejected",
				0, 0, Double.PositiveInfinity, False,
				validLocations)

			reject(
				"NaN center X rejected",
				Double.NaN, 0, 5.0, False,
				validLocations)

			reject(
				"Infinite center Y rejected",
				0, Double.PositiveInfinity, 5.0, False,
				validLocations)

			reject(
				"Sub-tolerance radius rejected",
				0, 0, 0.0000000000001, False,
				validLocations)

			'----------------------------------------
			' Single intersection at 3 o'clock.
			' Verify rejection during preparation.
			'----------------------------------------
			Dim referenceOnly As New List(Of (
				X As Double, Y As Double)) From {
					(5.0, 0.0)
				}

			Dim preparedLocationsResult As List(Of (
				X As Double, Y As Double)) = Nothing

			Dim preparationSuccess As Boolean =
				TryPrepareCircleSplitLocations(
					0, 0, 5.0, False,
					referenceOnly,
					preparedLocationsResult)

			check("CCW single reference intersection rejected",
				  Not preparationSuccess)

			check("CCW rejected preparation output empty",
				  preparedLocationsResult.Count = 0)

			preparationSuccess =
				TryPrepareCircleSplitLocations(
					0, 0, 5.0, True,
					referenceOnly,
					preparedLocationsResult)

			check("CW single reference intersection rejected",
				  Not preparationSuccess)

			check("CW rejected preparation output empty",
				  preparedLocationsResult.Count = 0)

			'----------------------------------------
			' Recovery following rejected solutions.
			'----------------------------------------
			Dim recoverySuccess As Boolean =
				TryBuildCircleSplitSegments(
					0, 0, 5.0, False,
					validLocations,
					rejectedSegments)

			check("Valid Circle accepted after rejection",
				  recoverySuccess)

			check("Recovery produces exactly two Arcs",
				  rejectedSegments.Count = 2)

			Debug.WriteLine("------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("====================================")

		End Sub

		Public Shared Sub TestCircleSplitConstructionPrecision()

			Debug.WriteLine(
				"===== CIRCLE SPLIT CONSTRUCTION PRECISION TEST =====")

			Const tolerance As Double = 0.000000000001
			Const twoPi As Double = 2.0 * Math.PI

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim check As Action(Of String, Boolean) =
				Sub(description, testPassed)

					If testPassed Then
						passed += 1
					Else
						failed += 1
					End If

					Debug.WriteLine(
						$"{If(testPassed, "PASS", "FAIL")} | " &
						description)

				End Sub

			'----------------------------------------
			' Generate a location using a directed
			' Circle parameter.
			'----------------------------------------
			Dim getLocation As Func(Of Double, Double,
				Double, Boolean, Double,
				(X As Double, Y As Double)) =
				Function(centerX, centerY, radius,
						 clockwise, parameter)

					Dim direction As Double =
						If(clockwise, -1.0, 1.0)

					Dim angle As Double =
						direction * parameter * twoPi

					Dim pt As PointD =
						PointOnCircleD(
							New PointD(centerX, centerY),
							radius,
							angle)

					Return (pt.X, pt.Y)

				End Function

			'----------------------------------------
			' Valid precision construction.
			'----------------------------------------
			Dim testPrecision As Action(Of String,
				Double, Double, Double, Boolean,
				Double, Double) =
				Sub(description,
					centerX, centerY, radius, clockwise,
					parameter1, parameter2)

					Dim locations As New List(Of (
						X As Double, Y As Double)) From {
							getLocation(
								centerX, centerY, radius,
								clockwise, parameter1),
							getLocation(
								centerX, centerY, radius,
								clockwise, parameter2)
						}

					Dim segments As List(Of ArcSegment2D) = Nothing

					Dim success As Boolean =
						TryBuildCircleSplitSegments(
							centerX,
							centerY,
							radius,
							clockwise,
							locations,
							segments)

					check(description & " - construction accepted",
						  success)

					check(description & " - exactly two Arcs",
						  segments.Count = 2)

					If segments.Count <> 2 Then Return

					Dim arc1 As ArcSegment2D = segments(0)
					Dim arc2 As ArcSegment2D = segments(1)

					check(description & " - positive lengths",
						  arc1.Length > tolerance AndAlso
						  arc2.Length > tolerance)

					check(description & " - center and radius preserved",
						  segments.All(
							  Function(s)
								  Return s.CenterD.X = centerX AndAlso
										 s.CenterD.Y = centerY AndAlso
										 s.Radius = radius
							  End Function))

					check(description & " - direction preserved",
						  segments.All(
							  Function(s)
								  Return s.IsClockwise = clockwise
							  End Function))

					Dim sweep1 As Double =
						GetDirectedArcSweep(
							arc1.StartAngle,
							arc1.EndAngle,
							arc1.IsClockwise)

					Dim sweep2 As Double =
						GetDirectedArcSweep(
							arc2.StartAngle,
							arc2.EndAngle,
							arc2.IsClockwise)

					check(description & " - both Arcs partial",
						  sweep1 > tolerance AndAlso
						  sweep1 < twoPi AndAlso
						  sweep2 > tolerance AndAlso
						  sweep2 < twoPi)

					check(description & " - combined sweep preserved",
						  Math.Abs(sweep1 + sweep2 - twoPi) <=
						  tolerance * twoPi)

					Dim circumference As Double =
						twoPi * radius

					check(description & " - circumference preserved",
						  Math.Abs(
							  arc1.Length + arc2.Length -
							  circumference) <=
						  tolerance * Math.Max(1.0, circumference))

					check(description & " - first shared endpoint",
						  arc1.EndPointD.X = arc2.StartPointD.X AndAlso
						  arc1.EndPointD.Y = arc2.StartPointD.Y)

					check(description & " - closing shared endpoint",
						  arc2.EndPointD.X = arc1.StartPointD.X AndAlso
						  arc2.EndPointD.Y = arc1.StartPointD.Y)

					check(description & " - distinct boundaries",
						  arc1.StartPointD.X <> arc1.EndPointD.X OrElse
						  arc1.StartPointD.Y <> arc1.EndPointD.Y)

					Dim actualParameter1 As Double =
						GetArcSplitParameter(
							centerX, centerY,
							0.0, twoPi, clockwise,
							locations(0).X,
							locations(0).Y)

					Dim actualParameter2 As Double =
						GetArcSplitParameter(
							centerX, centerY,
							0.0, twoPi, clockwise,
							locations(1).X,
							locations(1).Y)

					Dim expectedSweep As Double =
						(actualParameter2 - actualParameter1) *
						twoPi

					check(description & " - first sweep preserved",
						  Math.Abs(sweep1 - expectedSweep) <=
						  tolerance * Math.Max(1.0, expectedSweep))

				End Sub

			'----------------------------------------
			' Closely spaced split locations.
			'----------------------------------------
			testPrecision(
				"CCW closely spaced locations",
				0, 0, 5.0, False,
				0.25, 0.25000001)

			testPrecision(
				"CW closely spaced locations",
				0, 0, 5.0, True,
				0.25, 0.25000001)

			'----------------------------------------
			' Closely spaced translated geometry.
			'----------------------------------------
			testPrecision(
				"CCW positive translated close locations",
				1000000, 2000000, 5.0, False,
				0.25, 0.25000001)

			testPrecision(
				"CW positive translated close locations",
				1000000, 2000000, 5.0, True,
				0.25, 0.25000001)

			testPrecision(
				"CCW negative translated close locations",
				-1000000, -2000000, 5.0, False,
				0.25, 0.25000001)

			testPrecision(
				"CW negative translated close locations",
				-1000000, -2000000, 5.0, True,
				0.25, 0.25000001)

			'----------------------------------------
			' Near-full Circle with representable
			' angular separation.
			'----------------------------------------
			testPrecision(
				"CCW near-full resulting Arc",
				0, 0, 5.0, False,
				0.0, 0.999999)

			testPrecision(
				"CW near-full resulting Arc",
				0, 0, 5.0, True,
				0.0, 0.999999)

			'----------------------------------------
			' Rejection helper.
			'
			' Seed the output to verify that rejection
			' clears any previous solution.
			'----------------------------------------
			Dim reject As Action(Of String,
				Double, Double, Double, Boolean,
				List(Of (X As Double, Y As Double))) =
				Sub(description,
					centerX, centerY, radius, clockwise,
					locations)

					Dim segments As New List(Of ArcSegment2D) From {
						New ArcSegment2D(
							New PointD(0.0, 0.0),
							5.0,
							0.0,
							Math.PI,
							False)
						}

					Dim success As Boolean =
						TryBuildCircleSplitSegments(
							centerX,
							centerY,
							radius,
							clockwise,
							locations,
							segments)

					check(description & " - rejected",
						  Not success)

					check(description & " - output empty",
						  segments.Count = 0)

				End Sub

			'----------------------------------------
			' Translated off-radius locations.
			'----------------------------------------
			reject(
				"Translated outside-radius location",
				1000000, 2000000, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(1000005.0, 2000000.0),
					(1000000.0, 2000005.00001)
				})

			reject(
				"Translated inside-radius location",
				1000000, 2000000, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(1000005.0, 2000000.0),
					(1000000.0, 2000004.99999)
				})

			reject(
				"Translated small radial error",
				1000000, 2000000, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(1000005.0, 2000000.0),
					(1000000.0, 2000005.00000001)
				})

			'----------------------------------------
			' Coordinate precision collapse.
			'----------------------------------------
			Dim collapsedCenterX As Double = 1000000000000.0
			Dim collapsedCenterY As Double = 1000000000000.0
			Dim collapsedRadius As Double = 5.0

			Dim collapsedLocation1 =
				getLocation(
					collapsedCenterX,
					collapsedCenterY,
					collapsedRadius,
					False,
					0.25)

			Dim collapsedLocation2 =
				getLocation(
					collapsedCenterX,
					collapsedCenterY,
					collapsedRadius,
					False,
					0.250000000001)

			check("Translated CCW boundaries collapse",
				  collapsedLocation1.X = collapsedLocation2.X AndAlso
				  collapsedLocation1.Y = collapsedLocation2.Y)

			reject(
				"Translated CCW coordinate collapse",
				collapsedCenterX,
				collapsedCenterY,
				collapsedRadius,
				False,
				New List(Of (X As Double, Y As Double)) From {
					collapsedLocation1,
					collapsedLocation2
				})

			collapsedLocation1 =
				getLocation(
					collapsedCenterX,
					collapsedCenterY,
					collapsedRadius,
					True,
					0.25)

			collapsedLocation2 =
				getLocation(
					collapsedCenterX,
					collapsedCenterY,
					collapsedRadius,
					True,
					0.250000000001)

			check("Translated CW boundaries collapse",
				  collapsedLocation1.X = collapsedLocation2.X AndAlso
				  collapsedLocation1.Y = collapsedLocation2.Y)

			reject(
				"Translated CW coordinate collapse",
				collapsedCenterX,
				collapsedCenterY,
				collapsedRadius,
				True,
				New List(Of (X As Double, Y As Double)) From {
					collapsedLocation1,
					collapsedLocation2
				})

			'----------------------------------------
			' Sub-tolerance resulting Arc sweep.
			'----------------------------------------
			reject(
				"CCW sub-tolerance sweep",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					getLocation(0, 0, 5.0, False, 0.25),
					getLocation(0, 0, 5.0, False,
								0.25000000000001)
				})

			reject(
				"CW sub-tolerance sweep",
				0, 0, 5.0, True,
				New List(Of (X As Double, Y As Double)) From {
					getLocation(0, 0, 5.0, True, 0.25),
					getLocation(0, 0, 5.0, True,
								0.25000000000001)
				})

			'----------------------------------------
			' Full-circle interpretation conflict.
			'
			' Preserve the existing conservative
			' rejection policy.
			'----------------------------------------
			reject(
				"CCW full-circle interpretation conflict",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					getLocation(0, 0, 5.0, False, 0.0),
					getLocation(0, 0, 5.0, False, 0.99999999)
				})

			reject(
				"CW full-circle interpretation conflict",
				0, 0, 5.0, True,
				New List(Of (X As Double, Y As Double)) From {
					getLocation(0, 0, 5.0, True, 0.0),
					getLocation(0, 0, 5.0, True, 0.99999999)
				})

			'----------------------------------------
			' Atomic rejection of invalid second
			' location.
			'----------------------------------------
			reject(
				"Invalid second boundary",
				0, 0, 5.0, False,
				New List(Of (X As Double, Y As Double)) From {
					(5.0, 0.0),
					(0.0, 5.001)
				})

			'----------------------------------------
			' Recovery following rejected solutions.
			'----------------------------------------
			Dim recoverySegments As List(Of ArcSegment2D) = Nothing

			Dim recoverySuccess As Boolean =
				TryBuildCircleSplitSegments(
					0, 0, 5.0, False,
					New List(Of (X As Double, Y As Double)) From {
						(5.0, 0.0),
						(-5.0, 0.0)
					},
					recoverySegments)

			check("Valid Circle accepted after rejection",
				  recoverySuccess)

			check("Recovery produces exactly two Arcs",
				  recoverySegments.Count = 2)

			Debug.WriteLine("------------------------------------")
			Debug.WriteLine($"Passed: {passed}")
			Debug.WriteLine($"Failed: {failed}")
			Debug.WriteLine("====================================")

		End Sub

		Private Shared Function IsValidFilletPoint(
	point As PointD) As Boolean

			Return Not Double.IsNaN(point.X) AndAlso
				   Not Double.IsInfinity(point.X) AndAlso
				   Not Double.IsNaN(point.Y) AndAlso
				   Not Double.IsInfinity(point.Y)

		End Function

		Private Shared Function IsValidFilletRadius(
	radius As Double) As Boolean

			Return Not Double.IsNaN(radius) AndAlso
				   Not Double.IsInfinity(radius) AndAlso
				   radius > 0.0R

		End Function

		Private Shared Function TryGetFilletLineDirection(
	startPoint As PointD,
	endPoint As PointD,
	ByRef direction As PointD) As Boolean

			direction = New PointD(0.0R, 0.0R)

			If Not IsValidFilletPoint(startPoint) OrElse
			   Not IsValidFilletPoint(endPoint) Then Return False

			Dim dx As Double = endPoint.X - startPoint.X
			Dim dy As Double = endPoint.Y - startPoint.Y

			Dim scale As Double =
				Math.Max(Math.Abs(dx), Math.Abs(dy))

			If Double.IsNaN(scale) OrElse
			   Double.IsInfinity(scale) OrElse
			   scale <= 0.0R Then Return False

			dx /= scale
			dy /= scale

			Dim length As Double =
				Math.Sqrt(dx * dx + dy * dy)

			If Double.IsNaN(length) OrElse
			   Double.IsInfinity(length) OrElse
			   length <= 0.0R Then Return False

			direction = New PointD(
				dx / length,
				dy / length)

			Return IsValidFilletPoint(direction)

		End Function

		Private Shared Function TryGetFilletLineIntersection(
	firstStart As PointD,
	firstDirection As PointD,
	secondStart As PointD,
	secondDirection As PointD,
	ByRef intersection As PointD) As Boolean

			Const parallelTolerance As Double = 0.000000000001R

			intersection = New PointD(0.0R, 0.0R)

			If Not IsValidFilletPoint(firstStart) OrElse
			   Not IsValidFilletPoint(firstDirection) OrElse
			   Not IsValidFilletPoint(secondStart) OrElse
			   Not IsValidFilletPoint(secondDirection) Then Return False

			'--------------------------------------------
			' Calculate the cross product.
			'--------------------------------------------

			Dim cross As Double =
				firstDirection.X * secondDirection.Y -
				firstDirection.Y * secondDirection.X

			If Double.IsNaN(cross) OrElse
			   Double.IsInfinity(cross) OrElse
			   Math.Abs(cross) <= parallelTolerance Then Return False

			'--------------------------------------------
			' Calculate the displacement between lines.
			'--------------------------------------------

			Dim dx As Double = secondStart.X - firstStart.X
			Dim dy As Double = secondStart.Y - firstStart.Y

			'--------------------------------------------
			' Calculate the intersection parameter.
			'--------------------------------------------

			Dim t As Double =
				(dx * secondDirection.Y -
				 dy * secondDirection.X) / cross

			If Double.IsNaN(t) OrElse
			   Double.IsInfinity(t) Then Return False

			'--------------------------------------------
			' Calculate the theoretical intersection.
			'--------------------------------------------

			Dim candidate As New PointD(
				firstStart.X + t * firstDirection.X,
				firstStart.Y + t * firstDirection.Y)

			If Not IsValidFilletPoint(candidate) Then Return False

			intersection = candidate

			Return True

		End Function

		Private Shared Function TryGetFilletRetainedDirection(
	intersection As PointD,
	lineDirection As PointD,
	pickPoint As PointD,
	ByRef retainedDirection As PointD) As Boolean

			Const pickTolerance As Double = 0.000000000001R

			retainedDirection = New PointD(0.0R, 0.0R)

			If Not IsValidFilletPoint(intersection) OrElse
			   Not IsValidFilletPoint(lineDirection) OrElse
			   Not IsValidFilletPoint(pickPoint) Then Return False

			'--------------------------------------------
			' Calculate displacement from intersection
			' to the operator's graphical pick.
			'--------------------------------------------

			Dim dx As Double = pickPoint.X - intersection.X
			Dim dy As Double = pickPoint.Y - intersection.Y

			'--------------------------------------------
			' Project the pick onto the supporting line.
			'--------------------------------------------

			Dim projection As Double =
				dx * lineDirection.X +
				dy * lineDirection.Y

			If Double.IsNaN(projection) OrElse
			   Double.IsInfinity(projection) Then Return False

			'--------------------------------------------
			' Reject an ambiguous pick at the intersection.
			'--------------------------------------------

			If Math.Abs(projection) <= pickTolerance Then Return False

			'--------------------------------------------
			' Determine the retained direction.
			'--------------------------------------------

			If projection > 0.0R Then

				retainedDirection = lineDirection

			Else

				retainedDirection = New PointD(
					-lineDirection.X,
					-lineDirection.Y)

			End If

			Return True

		End Function

		Private Shared Function TryGetFilletIncludedAngle(
	firstDirection As PointD,
	secondDirection As PointD,
	ByRef includedAngle As Double) As Boolean

			Const angularTolerance As Double = 0.000000000001R

			includedAngle = 0.0R

			If Not IsValidFilletPoint(firstDirection) OrElse
			   Not IsValidFilletPoint(secondDirection) Then Return False

			'--------------------------------------------
			' Calculate the dot product.
			'--------------------------------------------

			Dim dot As Double =
				firstDirection.X * secondDirection.X +
				firstDirection.Y * secondDirection.Y

			'--------------------------------------------
			' Calculate the cross product.
			'--------------------------------------------

			Dim cross As Double =
				firstDirection.X * secondDirection.Y -
				firstDirection.Y * secondDirection.X

			If Double.IsNaN(dot) OrElse
			   Double.IsInfinity(dot) OrElse
			   Double.IsNaN(cross) OrElse
			   Double.IsInfinity(cross) Then Return False

			'--------------------------------------------
			' Calculate the included angle in radians.
			'--------------------------------------------

			Dim angle As Double =
				Math.Atan2(Math.Abs(cross), dot)

			If Double.IsNaN(angle) OrElse
			   Double.IsInfinity(angle) Then Return False

			'--------------------------------------------
			' Reject degenerate angular configurations.
			'--------------------------------------------

			If angle <= angularTolerance OrElse
			   angle >= Math.PI - angularTolerance Then Return False

			includedAngle = angle

			Return True

		End Function

		Private Shared Function TryGetFilletTangentDistance(
			includedAngle As Double,
			radius As Double,
			ByRef tangentDistance As Double) As Boolean

			Const angularTolerance As Double = 0.000000000001R

			tangentDistance = 0.0R

			If Not IsValidFilletRadius(radius) Then Return False

			If Double.IsNaN(includedAngle) OrElse
			   Double.IsInfinity(includedAngle) Then Return False

			If includedAngle <= angularTolerance OrElse
			   includedAngle >= Math.PI - angularTolerance Then Return False

			'--------------------------------------------
			' Calculate the tangent of the half angle.
			'--------------------------------------------

			Dim halfAngle As Double = includedAngle / 2.0R

			Dim halfAngleTangent As Double =
				Math.Tan(halfAngle)

			If Double.IsNaN(halfAngleTangent) OrElse
			   Double.IsInfinity(halfAngleTangent) OrElse
			   halfAngleTangent <= 0.0R Then Return False

			'--------------------------------------------
			' Calculate the tangent distance.
			'--------------------------------------------

			Dim distance As Double =
				radius / halfAngleTangent

			If Double.IsNaN(distance) OrElse
			   Double.IsInfinity(distance) OrElse
			   distance <= 0.0R Then Return False

			tangentDistance = distance

			Return True

		End Function

		Private Shared Function TryGetFilletTangentPoints(
			intersection As PointD,
			firstDirection As PointD,
			secondDirection As PointD,
			tangentDistance As Double,
			ByRef firstTangent As PointD,
			ByRef secondTangent As PointD) As Boolean

			firstTangent = New PointD(0.0R, 0.0R)
			secondTangent = New PointD(0.0R, 0.0R)

			If Not IsValidFilletPoint(intersection) OrElse
			   Not IsValidFilletPoint(firstDirection) OrElse
			   Not IsValidFilletPoint(secondDirection) Then Return False

			If Double.IsNaN(tangentDistance) OrElse
			   Double.IsInfinity(tangentDistance) OrElse
			   tangentDistance <= 0.0R Then Return False

			'--------------------------------------------
			' Calculate the first tangent point.
			'--------------------------------------------

			Dim candidate1 As New PointD(
				intersection.X + tangentDistance * firstDirection.X,
				intersection.Y + tangentDistance * firstDirection.Y)

			'--------------------------------------------
			' Calculate the second tangent point.
			'--------------------------------------------

			Dim candidate2 As New PointD(
				intersection.X + tangentDistance * secondDirection.X,
				intersection.Y + tangentDistance * secondDirection.Y)

			'--------------------------------------------
			' Validate calculated coordinates.
			'--------------------------------------------

			If Not IsValidFilletPoint(candidate1) OrElse
			   Not IsValidFilletPoint(candidate2) Then Return False

			'--------------------------------------------
			' Reject collapsed tangent points.
			'--------------------------------------------

			If candidate1.X = intersection.X AndAlso
			   candidate1.Y = intersection.Y Then Return False

			If candidate2.X = intersection.X AndAlso
			   candidate2.Y = intersection.Y Then Return False

			If candidate1.X = candidate2.X AndAlso
			   candidate1.Y = candidate2.Y Then Return False

			'--------------------------------------------
			' Return validated tangent points.
			'--------------------------------------------

			firstTangent = candidate1
			secondTangent = candidate2

			Return True

		End Function

		Private Shared Function TryGetFilletCenter(
			intersection As PointD,
			firstDirection As PointD,
			secondDirection As PointD,
			includedAngle As Double,
			radius As Double,
			ByRef center As PointD) As Boolean

			Const angularTolerance As Double = 0.000000000001R

			center = New PointD(0.0R, 0.0R)

			If Not IsValidFilletPoint(intersection) OrElse
			   Not IsValidFilletPoint(firstDirection) OrElse
			   Not IsValidFilletPoint(secondDirection) Then Return False

			If Not IsValidFilletRadius(radius) Then Return False

			If Double.IsNaN(includedAngle) OrElse
			   Double.IsInfinity(includedAngle) Then Return False

			If includedAngle <= angularTolerance OrElse
			   includedAngle >= Math.PI - angularTolerance Then Return False

			'--------------------------------------------
			' Calculate the angle bisector.
			'--------------------------------------------

			Dim bisector As New PointD(
				firstDirection.X + secondDirection.X,
				firstDirection.Y + secondDirection.Y)

			Dim bisectorDirection As PointD

			If Not TryGetFilletLineDirection(
				New PointD(0.0R, 0.0R),
				bisector,
				bisectorDirection) Then Return False

			'--------------------------------------------
			' Calculate the center distance.
			'--------------------------------------------

			Dim halfAngleSine As Double =
				Math.Sin(includedAngle / 2.0R)

			If Double.IsNaN(halfAngleSine) OrElse
			   Double.IsInfinity(halfAngleSine) OrElse
			   halfAngleSine <= 0.0R Then Return False

			Dim centerDistance As Double =
				radius / halfAngleSine

			If Double.IsNaN(centerDistance) OrElse
			   Double.IsInfinity(centerDistance) OrElse
			   centerDistance <= 0.0R Then Return False

			'--------------------------------------------
			' Calculate the Fillet arc center.
			'--------------------------------------------

			Dim candidate As New PointD(
				intersection.X +
				centerDistance * bisectorDirection.X,
				intersection.Y +
				centerDistance * bisectorDirection.Y)

			If Not IsValidFilletPoint(candidate) Then Return False

			If candidate.X = intersection.X AndAlso
			   candidate.Y = intersection.Y Then Return False

			center = candidate

			Return True

		End Function

		Private Shared Function IsValidFilletLineTangency(
			tangentPoint As PointD,
			center As PointD,
			lineDirection As PointD,
			radius As Double) As Boolean

			Const relativeTolerance As Double = 0.000000001R
			Const angularTolerance As Double = 0.000000001R

			If Not IsValidFilletPoint(tangentPoint) OrElse
			   Not IsValidFilletPoint(center) OrElse
			   Not IsValidFilletPoint(lineDirection) Then Return False

			If Not IsValidFilletRadius(radius) Then Return False

			'--------------------------------------------
			' Calculate the radial displacement.
			'--------------------------------------------

			Dim dx As Double = tangentPoint.X - center.X
			Dim dy As Double = tangentPoint.Y - center.Y

			'--------------------------------------------
			' Normalize relative to the requested radius.
			'--------------------------------------------

			Dim nx As Double = dx / radius
			Dim ny As Double = dy / radius

			If Double.IsNaN(nx) OrElse
			   Double.IsInfinity(nx) OrElse
			   Double.IsNaN(ny) OrElse
			   Double.IsInfinity(ny) Then Return False

			'--------------------------------------------
			' Validate the calculated radial distance.
			'--------------------------------------------

			Dim normalizedLength As Double =
				Math.Sqrt(nx * nx + ny * ny)

			If Double.IsNaN(normalizedLength) OrElse
			   Double.IsInfinity(normalizedLength) Then Return False

			If Math.Abs(normalizedLength - 1.0R) >
				relativeTolerance Then Return False

			'--------------------------------------------
			' Validate perpendicularity between the
			' radial vector and the supporting line.
			'--------------------------------------------

			Dim dot As Double =
				nx * lineDirection.X +
				ny * lineDirection.Y

			If Double.IsNaN(dot) OrElse
			   Double.IsInfinity(dot) Then Return False

			If Math.Abs(dot) > angularTolerance Then Return False

			Return True

		End Function

		Private Shared Function TryGetFilletArcAngles(
			center As PointD,
			firstTangent As PointD,
			secondTangent As PointD,
			ByRef startAngle As Double,
			ByRef endAngle As Double,
			ByRef isClockwise As Boolean) As Boolean

			Const angularTolerance As Double = 0.000000000001R
			Const twoPi As Double = 2.0R * Math.PI

			startAngle = 0.0R
			endAngle = 0.0R
			isClockwise = False

			If Not IsValidFilletPoint(center) OrElse
			   Not IsValidFilletPoint(firstTangent) OrElse
			   Not IsValidFilletPoint(secondTangent) Then Return False

			'--------------------------------------------
			' Calculate normalized radial vectors.
			'--------------------------------------------

			Dim firstRadial As PointD
			Dim secondRadial As PointD

			If Not TryGetFilletLineDirection(
				center,
				firstTangent,
				firstRadial) Then Return False

			If Not TryGetFilletLineDirection(
				center,
				secondTangent,
				secondRadial) Then Return False

			'--------------------------------------------
			' Calculate the signed angular displacement.
			'--------------------------------------------

			Dim cross As Double =
				firstRadial.X * secondRadial.Y -
				firstRadial.Y * secondRadial.X

			Dim dot As Double =
				firstRadial.X * secondRadial.X +
				firstRadial.Y * secondRadial.Y

			Dim signedSweep As Double =
				Math.Atan2(cross, dot)

			If Double.IsNaN(signedSweep) OrElse
			   Double.IsInfinity(signedSweep) Then Return False

			'--------------------------------------------
			' Reject degenerate arc configurations.
			'--------------------------------------------

			Dim sweep As Double = Math.Abs(signedSweep)

			If sweep <= angularTolerance OrElse
			   sweep >= Math.PI - angularTolerance Then Return False

			'--------------------------------------------
			' Calculate start and end angles.
			'--------------------------------------------

			Dim candidateStart As Double =
				Math.Atan2(firstRadial.Y, firstRadial.X)

			Dim candidateEnd As Double =
				Math.Atan2(secondRadial.Y, secondRadial.X)

			'--------------------------------------------
			' Normalize angles to 0 through 2 PI.
			'--------------------------------------------

			If candidateStart < 0.0R Then
				candidateStart += twoPi
			End If

			If candidateEnd < 0.0R Then
				candidateEnd += twoPi
			End If

			If candidateStart >= twoPi Then
				candidateStart -= twoPi
			End If

			If candidateEnd >= twoPi Then
				candidateEnd -= twoPi
			End If

			'--------------------------------------------
			' Validate the normalized directed sweep.
			'--------------------------------------------

			Dim candidateClockwise As Boolean =
				signedSweep < 0.0R

			Dim directedSweep As Double =
				Geometry2D.GetDirectedArcSweep(
					candidateStart,
					candidateEnd,
					candidateClockwise)

			If Double.IsNaN(directedSweep) OrElse
			   Double.IsInfinity(directedSweep) Then Return False

			If Math.Abs(directedSweep - sweep) >
				angularTolerance Then Return False

			'--------------------------------------------
			' Return the validated arc parameters.
			'--------------------------------------------

			startAngle = candidateStart
			endAngle = candidateEnd
			isClockwise = candidateClockwise

			Return True

		End Function

		Private Shared Function TryGetFilletReplacementLine(
			originalStart As PointD,
			originalEnd As PointD,
			retainedDirection As PointD,
			tangentPoint As PointD,
			ByRef replacementStart As PointD,
			ByRef replacementEnd As PointD) As Boolean

			Const angularTolerance As Double = 0.000000001R

			replacementStart = originalStart
			replacementEnd = originalEnd

			If Not IsValidFilletPoint(retainedDirection) OrElse
			   Not IsValidFilletPoint(tangentPoint) Then Return False

			'--------------------------------------------
			' Calculate the original line direction.
			'--------------------------------------------

			Dim originalDirection As PointD

			If Not TryGetFilletLineDirection(
				originalStart,
				originalEnd,
				originalDirection) Then Return False

			'--------------------------------------------
			' Determine which endpoint must be retained.
			'--------------------------------------------

			Dim dot As Double =
				originalDirection.X * retainedDirection.X +
				originalDirection.Y * retainedDirection.Y

			If Double.IsNaN(dot) OrElse
			   Double.IsInfinity(dot) Then Return False

			If Math.Abs(Math.Abs(dot) - 1.0R) >
				angularTolerance Then Return False

			Dim candidateStart As PointD = originalStart
			Dim candidateEnd As PointD = originalEnd

			If dot > 0.0R Then

				candidateStart = tangentPoint

			Else

				candidateEnd = tangentPoint

			End If

			'--------------------------------------------
			' Calculate the replacement line direction.
			' Reject collapsed lines.
			'--------------------------------------------

			Dim replacementDirection As PointD

			If Not TryGetFilletLineDirection(
				candidateStart,
				candidateEnd,
				replacementDirection) Then Return False

			'--------------------------------------------
			' Validate preservation of line orientation.
			'--------------------------------------------

			Dim directionDot As Double =
				originalDirection.X * replacementDirection.X +
				originalDirection.Y * replacementDirection.Y

			Dim directionCross As Double =
				originalDirection.X * replacementDirection.Y -
				originalDirection.Y * replacementDirection.X

			If Double.IsNaN(directionDot) OrElse
			   Double.IsInfinity(directionDot) OrElse
			   Double.IsNaN(directionCross) OrElse
			   Double.IsInfinity(directionCross) Then Return False

			If directionDot <= 0.0R Then Return False

			If Math.Abs(directionCross) >
				angularTolerance Then Return False

			'--------------------------------------------
			' Return the validated replacement endpoints.
			'--------------------------------------------

			replacementStart = candidateStart
			replacementEnd = candidateEnd

			Return True

		End Function

		Private Shared Function IsValidFilletSupportingLinePoint(
			lineStart As PointD,
			lineEnd As PointD,
			candidatePoint As PointD,
			distanceTolerance As Double) As Boolean

			If Not IsValidFilletPoint(candidatePoint) Then Return False

			If Double.IsNaN(distanceTolerance) OrElse
			   Double.IsInfinity(distanceTolerance) OrElse
			   distanceTolerance < 0.0R Then Return False

			'--------------------------------------------
			' Calculate the original line direction.
			'--------------------------------------------

			Dim lineDirection As PointD

			If Not TryGetFilletLineDirection(
				lineStart,
				lineEnd,
				lineDirection) Then Return False

			'--------------------------------------------
			' Calculate displacement from the original
			' line StartPoint to the candidate point.
			'--------------------------------------------

			Dim dx As Double = candidatePoint.X - lineStart.X
			Dim dy As Double = candidatePoint.Y - lineStart.Y

			'--------------------------------------------
			' Calculate perpendicular distance from the
			' candidate to the infinite supporting line.
			'--------------------------------------------

			Dim perpendicularDistance As Double =
				Math.Abs(
					dx * lineDirection.Y -
					dy * lineDirection.X)

			If Double.IsNaN(perpendicularDistance) OrElse
			   Double.IsInfinity(perpendicularDistance) Then Return False

			'--------------------------------------------
			' Validate supporting line coincidence.
			'--------------------------------------------

			Return perpendicularDistance <= distanceTolerance

		End Function

		Private Shared Function IsValidFilletRetainedEndpoint(
			tangentPoint As PointD,
			retainedEndpoint As PointD,
			retainedDirection As PointD) As Boolean

			If Not IsValidFilletPoint(tangentPoint) OrElse
			   Not IsValidFilletPoint(retainedEndpoint) OrElse
			   Not IsValidFilletPoint(retainedDirection) Then Return False

			'--------------------------------------------
			' Calculate displacement from the tangent
			' point to the unchanged line endpoint.
			'--------------------------------------------

			Dim dx As Double =
				retainedEndpoint.X - tangentPoint.X

			Dim dy As Double =
				retainedEndpoint.Y - tangentPoint.Y

			'--------------------------------------------
			' Project displacement onto the retained
			' direction.
			'--------------------------------------------

			Dim projection As Double =
				dx * retainedDirection.X +
				dy * retainedDirection.Y

			If Double.IsNaN(projection) OrElse
			   Double.IsInfinity(projection) Then Return False

			'--------------------------------------------
			' Reject collapsed or reversed geometry.
			'--------------------------------------------

			Return projection > 0.0R

		End Function

		Public Shared Function TryCalculateLineLineFillet(
			firstStart As PointD,
			firstEnd As PointD,
			firstPick As PointD,
			secondStart As PointD,
			secondEnd As PointD,
			secondPick As PointD,
			radius As Double,
			ByRef firstReplacementStart As PointD,
			ByRef firstReplacementEnd As PointD,
			ByRef secondReplacementStart As PointD,
			ByRef secondReplacementEnd As PointD,
			ByRef filletCenter As PointD,
			ByRef filletStartAngle As Double,
			ByRef filletEndAngle As Double,
			ByRef filletIsClockwise As Boolean) As Boolean

			Const distanceTolerance As Double = 0.000000001R

			'--------------------------------------------
			' Initialize output parameters.
			'--------------------------------------------

			firstReplacementStart = firstStart
			firstReplacementEnd = firstEnd

			secondReplacementStart = secondStart
			secondReplacementEnd = secondEnd

			filletCenter = New PointD(0.0R, 0.0R)
			filletStartAngle = 0.0R
			filletEndAngle = 0.0R
			filletIsClockwise = False

			'--------------------------------------------
			' Validate radius and graphical picks.
			'--------------------------------------------

			If Not IsValidFilletRadius(radius) Then Return False

			If Not IsValidFilletPoint(firstPick) OrElse
			   Not IsValidFilletPoint(secondPick) Then Return False

			'--------------------------------------------
			' Calculate original line directions.
			'--------------------------------------------

			Dim firstDirection As PointD
			Dim secondDirection As PointD

			If Not TryGetFilletLineDirection(
				firstStart,
				firstEnd,
				firstDirection) Then Return False

			If Not TryGetFilletLineDirection(
				secondStart,
				secondEnd,
				secondDirection) Then Return False

			'--------------------------------------------
			' Calculate theoretical intersection.
			'--------------------------------------------

			Dim intersection As PointD

			If Not TryGetFilletLineIntersection(
				firstStart,
				firstDirection,
				secondStart,
				secondDirection,
				intersection) Then Return False

			'--------------------------------------------
			' Determine operator-selected retained sides.
			'--------------------------------------------

			Dim firstRetainedDirection As PointD
			Dim secondRetainedDirection As PointD

			If Not TryGetFilletRetainedDirection(
				intersection,
				firstDirection,
				firstPick,
				firstRetainedDirection) Then Return False

			If Not TryGetFilletRetainedDirection(
				intersection,
				secondDirection,
				secondPick,
				secondRetainedDirection) Then Return False

			'--------------------------------------------
			' Calculate included angle.
			'--------------------------------------------

			Dim includedAngle As Double

			If Not TryGetFilletIncludedAngle(
				firstRetainedDirection,
				secondRetainedDirection,
				includedAngle) Then Return False

			'--------------------------------------------
			' Calculate tangent distance.
			'--------------------------------------------

			Dim tangentDistance As Double

			If Not TryGetFilletTangentDistance(
				includedAngle,
				radius,
				tangentDistance) Then Return False

			'--------------------------------------------
			' Calculate tangent points.
			'--------------------------------------------

			Dim firstTangent As PointD
			Dim secondTangent As PointD

			If Not TryGetFilletTangentPoints(
				intersection,
				firstRetainedDirection,
				secondRetainedDirection,
				tangentDistance,
				firstTangent,
				secondTangent) Then Return False

			'--------------------------------------------
			' Calculate Fillet center.
			'--------------------------------------------

			Dim candidateCenter As PointD

			If Not TryGetFilletCenter(
				intersection,
				firstRetainedDirection,
				secondRetainedDirection,
				includedAngle,
				radius,
				candidateCenter) Then Return False

			'--------------------------------------------
			' Validate radius and tangency.
			'--------------------------------------------

			If Not IsValidFilletLineTangency(
				firstTangent,
				candidateCenter,
				firstDirection,
				radius) Then Return False

			If Not IsValidFilletLineTangency(
				secondTangent,
				candidateCenter,
				secondDirection,
				radius) Then Return False

			'--------------------------------------------
			' Validate supporting line coincidence.
			'--------------------------------------------

			If Not IsValidFilletSupportingLinePoint(
				firstStart,
				firstEnd,
				firstTangent,
				distanceTolerance) Then Return False

			If Not IsValidFilletSupportingLinePoint(
				secondStart,
				secondEnd,
				secondTangent,
				distanceTolerance) Then Return False

			'--------------------------------------------
			' Calculate Fillet arc parameters.
			'--------------------------------------------

			Dim candidateStartAngle As Double
			Dim candidateEndAngle As Double
			Dim candidateClockwise As Boolean

			If Not TryGetFilletArcAngles(
				candidateCenter,
				firstTangent,
				secondTangent,
				candidateStartAngle,
				candidateEndAngle,
				candidateClockwise) Then Return False

			'--------------------------------------------
			' Calculate replacement line endpoints.
			'--------------------------------------------

			Dim candidateFirstStart As PointD
			Dim candidateFirstEnd As PointD

			Dim candidateSecondStart As PointD
			Dim candidateSecondEnd As PointD

			If Not TryGetFilletReplacementLine(
				firstStart,
				firstEnd,
				firstRetainedDirection,
				firstTangent,
				candidateFirstStart,
				candidateFirstEnd) Then Return False

			If Not TryGetFilletReplacementLine(
				secondStart,
				secondEnd,
				secondRetainedDirection,
				secondTangent,
				candidateSecondStart,
				candidateSecondEnd) Then Return False

			'--------------------------------------------
			' Determine unchanged endpoints.
			'--------------------------------------------

			Dim firstDot As Double =
				firstDirection.X * firstRetainedDirection.X +
				firstDirection.Y * firstRetainedDirection.Y

			Dim secondDot As Double =
				secondDirection.X * secondRetainedDirection.X +
				secondDirection.Y * secondRetainedDirection.Y

			Dim firstRetainedEndpoint As PointD =
				If(firstDot > 0.0R, firstEnd, firstStart)

			Dim secondRetainedEndpoint As PointD =
				If(secondDot > 0.0R, secondEnd, secondStart)

			'--------------------------------------------
			' Validate retained endpoint regions.
			'--------------------------------------------

			If Not IsValidFilletRetainedEndpoint(
				firstTangent,
				firstRetainedEndpoint,
				firstRetainedDirection) Then Return False

			If Not IsValidFilletRetainedEndpoint(
				secondTangent,
				secondRetainedEndpoint,
				secondRetainedDirection) Then Return False

			'--------------------------------------------
			' All geometric validations passed.
			' Return the complete Fillet candidate.
			'--------------------------------------------

			firstReplacementStart = candidateFirstStart
			firstReplacementEnd = candidateFirstEnd

			secondReplacementStart = candidateSecondStart
			secondReplacementEnd = candidateSecondEnd

			filletCenter = candidateCenter
			filletStartAngle = candidateStartAngle
			filletEndAngle = candidateEndAngle
			filletIsClockwise = candidateClockwise

			Return True

		End Function

		Private Shared Function IsValidFilletCircleTangency(
	originalCenter As PointD,
	originalRadius As Double,
	filletCenter As PointD,
	filletRadius As Double,
	tangentPoint As PointD,
	isInternal As Boolean
) As Boolean

			Const tolerance As Double = 0.000000001R

			If Not IsValidFilletPoint(originalCenter) OrElse
	   Not IsValidFilletPoint(filletCenter) OrElse
	   Not IsValidFilletPoint(tangentPoint) Then Return False

			If Not IsValidFilletRadius(originalRadius) OrElse
	   Not IsValidFilletRadius(filletRadius) Then Return False

			'--------------------------------------------------
			' Normalize the original circle radial vector.
			'--------------------------------------------------

			Dim originalX As Double =
		(tangentPoint.X - originalCenter.X) / originalRadius

			Dim originalY As Double =
		(tangentPoint.Y - originalCenter.Y) / originalRadius

			'--------------------------------------------------
			' Normalize the Fillet circle radial vector.
			'--------------------------------------------------

			Dim filletX As Double =
		(tangentPoint.X - filletCenter.X) / filletRadius

			Dim filletY As Double =
		(tangentPoint.Y - filletCenter.Y) / filletRadius

			If Not IsValidFilletPoint(
		New PointD(originalX, originalY)) OrElse
	   Not IsValidFilletPoint(
		New PointD(filletX, filletY)) Then Return False

			'--------------------------------------------------
			' Validate both radial distances.
			'--------------------------------------------------

			Dim originalLength As Double =
		Math.Sqrt(
			originalX * originalX +
			originalY * originalY)

			Dim filletLength As Double =
		Math.Sqrt(
			filletX * filletX +
			filletY * filletY)

			If Math.Abs(originalLength - 1.0R) >
		tolerance Then Return False

			If Math.Abs(filletLength - 1.0R) >
		tolerance Then Return False

			'--------------------------------------------------
			' Tangent circles must have collinear radial vectors.
			'--------------------------------------------------

			Dim cross As Double =
		originalX * filletY -
		originalY * filletX

			Dim dot As Double =
		originalX * filletX +
		originalY * filletY

			If Math.Abs(cross) > tolerance Then Return False

			'--------------------------------------------------
			' Internal tangency has matching radial directions.
			' External tangency has opposing radial directions.
			'--------------------------------------------------

			Dim expectedDot As Double =
		If(isInternal, 1.0R, -1.0R)

			If Math.Abs(dot - expectedDot) >
		tolerance Then Return False

			Return True

		End Function


		Private Shared Function GetLineArcFilletCandidates(
	lineStart As PointD,
	lineEnd As PointD,
	arcCenter As PointD,
	arcRadius As Double,
	filletRadius As Double
) As List(Of (
	Center As PointD,
	LineTangent As PointD,
	ArcTangent As PointD,
	IsInternal As Boolean))

			Const distanceTolerance As Double = 0.000000001R
			Const angularTolerance As Double = 0.000000000001R

			Dim candidates As New List(Of (
		Center As PointD,
		LineTangent As PointD,
		ArcTangent As PointD,
		IsInternal As Boolean))

			'--------------------------------------------------
			' Validate original supporting geometry.
			'--------------------------------------------------

			If Not IsValidFilletPoint(arcCenter) Then
				Return candidates
			End If

			If Not IsValidFilletRadius(arcRadius) OrElse
	   Not IsValidFilletRadius(filletRadius) Then

				Return candidates

			End If

			Dim lineDirection As PointD

			If Not TryGetFilletLineDirection(
		lineStart,
		lineEnd,
		lineDirection) Then

				Return candidates

			End If

			'--------------------------------------------------
			' Establish the perpendicular line direction.
			'--------------------------------------------------

			Dim normal As New PointD(
		-lineDirection.Y,
		lineDirection.X)

			'--------------------------------------------------
			' Calculate the signed perpendicular distance
			' from the original line to the arc center.
			'--------------------------------------------------

			Dim centerNormal As Double =
		(arcCenter.X - lineStart.X) * normal.X +
		(arcCenter.Y - lineStart.Y) * normal.Y

			If Double.IsNaN(centerNormal) OrElse
	   Double.IsInfinity(centerNormal) Then

				Return candidates

			End If

			'--------------------------------------------------
			' Evaluate both external and internal tangency.
			'--------------------------------------------------

			For Each isInternal As Boolean In
		New Boolean() {False, True}

				Dim locusRadius As Double =
			If(isInternal,
			   Math.Abs(arcRadius - filletRadius),
			   arcRadius + filletRadius)

				' Equal-radius internal tangency would produce
				' coincident supporting circles.

				If Not IsValidFilletRadius(locusRadius) Then
					Continue For
				End If

				'----------------------------------------------
				' Evaluate both sides of the supporting line.
				'----------------------------------------------

				For Each side As Double In
			New Double() {1.0R, -1.0R}

					Dim lineOffset As Double =
				side * filletRadius

					'------------------------------------------
					' Calculate intersections in local line
					' coordinates using our existing supporting
					' line/circle intersection function.
					'------------------------------------------

					Dim intersections =
				GetSupportingLineCircleIntersections(
					0.0R,
					lineOffset,
					1.0R,
					lineOffset,
					0.0R,
					centerNormal,
					locusRadius)

					For Each intersection In intersections

						'--------------------------------------
						' Transform the candidate center back
						' into world coordinates.
						'--------------------------------------

						Dim normalDisplacement As Double =
					lineOffset - centerNormal

						Dim candidateCenter As New PointD(
					arcCenter.X +
						intersection.X * lineDirection.X +
						normalDisplacement * normal.X,
					arcCenter.Y +
						intersection.X * lineDirection.Y +
						normalDisplacement * normal.Y)

						If Not IsValidFilletPoint(
					candidateCenter) Then Continue For

						'--------------------------------------
						' Calculate the line tangent point.
						'--------------------------------------

						Dim lineTangent As New PointD(
					candidateCenter.X -
						lineOffset * normal.X,
					candidateCenter.Y -
						lineOffset * normal.Y)

						'--------------------------------------
						' Establish the direction between
						' the two supporting circle centers.
						'--------------------------------------

						Dim radialDirection As PointD

						If Not TryGetFilletLineDirection(
					arcCenter,
					candidateCenter,
					radialDirection) Then Continue For

						'--------------------------------------
						' When the Fillet circle contains the
						' original circle, the tangent point
						' lies opposite the center direction.
						'--------------------------------------

						Dim radialSign As Double =
					If(isInternal AndAlso
					   filletRadius > arcRadius,
					   -1.0R,
					   1.0R)

						Dim arcTangent As New PointD(
					arcCenter.X +
						radialSign * arcRadius *
						radialDirection.X,
					arcCenter.Y +
						radialSign * arcRadius *
						radialDirection.Y)

						'--------------------------------------
						' Validate line coincidence.
						'--------------------------------------

						If Not IsValidFilletSupportingLinePoint(
					lineStart,
					lineEnd,
					lineTangent,
					distanceTolerance) Then Continue For

						'--------------------------------------
						' Validate line tangency.
						'--------------------------------------

						If Not IsValidFilletLineTangency(
					lineTangent,
					candidateCenter,
					lineDirection,
					filletRadius) Then Continue For

						'--------------------------------------
						' Validate circle tangency.
						'--------------------------------------

						If Not IsValidFilletCircleTangency(
					arcCenter,
					arcRadius,
					candidateCenter,
					filletRadius,
					arcTangent,
					isInternal) Then Continue For

						'--------------------------------------
						' Reject coincident tangent points.
						' These cannot construct a valid
						' Fillet arc.
						'--------------------------------------

						Dim chordX As Double =
					(arcTangent.X - lineTangent.X) /
					filletRadius

						Dim chordY As Double =
					(arcTangent.Y - lineTangent.Y) /
					filletRadius

						If Not IsValidFilletPoint(
					New PointD(chordX, chordY)) Then
							Continue For
						End If

						If Math.Sqrt(
					chordX * chordX +
					chordY * chordY) <=
					angularTolerance Then Continue For

						'--------------------------------------
						' Preserve distinct geometric solutions.
						' Do not choose a preferred solution.
						'--------------------------------------

						candidates.Add(
					(candidateCenter,
					 lineTangent,
					 arcTangent,
					 isInternal))

					Next

				Next

			Next

			Return candidates

		End Function


		Private Shared Sub AssertLineArcFilletCandidate(
	candidates As List(Of (
		Center As PointD,
		LineTangent As PointD,
		ArcTangent As PointD,
		IsInternal As Boolean)),
	expectedCenter As PointD,
	expectedLineTangent As PointD,
	expectedArcTangent As PointD,
	expectedInternal As Boolean,
	description As String,
	ByRef passed As Integer,
	ByRef failed As Integer
)

			Dim matches As Integer = 0

			For Each candidate In candidates

				If candidate.IsInternal = expectedInternal AndAlso
		   FilletTestPointsEqual(
			   candidate.Center,
			   expectedCenter) AndAlso
		   FilletTestPointsEqual(
			   candidate.LineTangent,
			   expectedLineTangent) AndAlso
		   FilletTestPointsEqual(
			   candidate.ArcTangent,
			   expectedArcTangent) Then

					matches += 1

				End If

			Next

			AssertFilletRegression(
		matches = 1,
		description,
		passed,
		failed)

		End Sub


		Public Shared Sub TestFilletLineArcCandidates()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim lineStart As New PointD(-20.0R, 0.0R)
			Dim lineEnd As New PointD(20.0R, 0.0R)
			Dim arcCenter As New PointD(0.0R, 0.0R)

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			System.Diagnostics.Debug.WriteLine(
		"FILLET LINE/ARC - CANDIDATE CONSTRUCTION")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			'==================================================
			' CASE A
			' External and internal tangency.
			' Original radius is larger than Fillet radius.
			' Expected: eight distinct candidates.
			'==================================================

			Dim candidates =
		GetLineArcFilletCandidates(
			lineStart,
			lineEnd,
			arcCenter,
			5.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 8,
		"A - Eight candidates",
		passed,
		failed)

			For Each side As Double In
		New Double() {1.0R, -1.0R}

				For Each direction As Double In
			New Double() {1.0R, -1.0R}

					Dim externalX As Double =
				direction * Math.Sqrt(35.0R)

					AssertLineArcFilletCandidate(
				candidates,
				New PointD(externalX, side),
				New PointD(externalX, 0.0R),
				New PointD(
					externalX * 5.0R / 6.0R,
					side * 5.0R / 6.0R),
				False,
				"A - External candidate",
				passed,
				failed)

					Dim internalX As Double =
				direction * Math.Sqrt(15.0R)

					AssertLineArcFilletCandidate(
				candidates,
				New PointD(internalX, side),
				New PointD(internalX, 0.0R),
				New PointD(
					internalX * 5.0R / 4.0R,
					side * 5.0R / 4.0R),
				True,
				"A - Internal candidate",
				passed,
				failed)

				Next

			Next

			'==================================================
			' CASE B
			' Fillet radius is larger than the original radius.
			' Expected: four distinct candidates.
			'==================================================

			candidates =
		GetLineArcFilletCandidates(
			lineStart,
			lineEnd,
			New PointD(0.0R, 3.0R),
			2.0R,
			5.0R)

			AssertFilletRegression(
		candidates.Count = 4,
		"B - Four candidates",
		passed,
		failed)

			For Each direction As Double In
		New Double() {1.0R, -1.0R}

				Dim externalX As Double =
			direction * Math.Sqrt(45.0R)

				AssertLineArcFilletCandidate(
			candidates,
			New PointD(externalX, 5.0R),
			New PointD(externalX, 0.0R),
			New PointD(
				externalX * 2.0R / 7.0R,
				3.0R + 4.0R / 7.0R),
			False,
			"B - External candidate",
			passed,
			failed)

				Dim internalX As Double =
			direction * Math.Sqrt(5.0R)

				AssertLineArcFilletCandidate(
			candidates,
			New PointD(internalX, 5.0R),
			New PointD(internalX, 0.0R),
			New PointD(
				-internalX * 2.0R / 3.0R,
				3.0R - 4.0R / 3.0R),
			True,
			"B - Larger internal Fillet",
			passed,
			failed)

			Next

			'==================================================
			' CASE C
			' Single supporting-locus intersection.
			' Distinct antipodal tangent points.
			'==================================================

			candidates =
		GetLineArcFilletCandidates(
			lineStart,
			lineEnd,
			New PointD(0.0R, 7.0R),
			5.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 1,
		"C - Single candidate",
		passed,
		failed)

			AssertLineArcFilletCandidate(
		candidates,
		New PointD(0.0R, 1.0R),
		New PointD(0.0R, 0.0R),
		New PointD(0.0R, 2.0R),
		False,
		"C - Antipodal tangent points",
		passed,
		failed)

			'==================================================
			' CASE D
			' Equal radii.
			' External tangency remains available.
			'==================================================

			candidates =
		GetLineArcFilletCandidates(
			lineStart,
			lineEnd,
			arcCenter,
			5.0R,
			5.0R)

			AssertFilletRegression(
		candidates.Count = 4,
		"D - Equal-radius candidates",
		passed,
		failed)

			'==================================================
			' CASE E
			' Reject coincident tangent points while preserving
			' other valid candidates.
			'==================================================

			candidates =
		GetLineArcFilletCandidates(
			lineStart,
			lineEnd,
			New PointD(0.0R, 5.0R),
			5.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 2,
		"E - Coincident tangent point rejection",
		passed,
		failed)

			'==================================================
			' CASE F
			' No possible tangent construction.
			'==================================================

			candidates =
		GetLineArcFilletCandidates(
			lineStart,
			lineEnd,
			New PointD(0.0R, 20.0R),
			2.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 0,
		"F - No geometric solution",
		passed,
		failed)

			'==================================================
			' CASE G
			' Invalid supporting line.
			'==================================================

			candidates =
		GetLineArcFilletCandidates(
			lineStart,
			lineStart,
			arcCenter,
			5.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 0,
		"G - Degenerate line",
		passed,
		failed)

			'==================================================
			' CASE H
			' Invalid original arc radius.
			'==================================================

			candidates =
		GetLineArcFilletCandidates(
			lineStart,
			lineEnd,
			arcCenter,
			0.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 0,
		"H - Invalid original radius",
		passed,
		failed)

			'==================================================
			' CASE I
			' Invalid Fillet radius.
			'==================================================

			candidates =
		GetLineArcFilletCandidates(
			lineStart,
			lineEnd,
			arcCenter,
			5.0R,
			-1.0R)

			AssertFilletRegression(
		candidates.Count = 0,
		"I - Invalid Fillet radius",
		passed,
		failed)

			'==================================================
			' CASE J
			' Translated and rotated supporting geometry.
			'==================================================

			candidates =
		GetLineArcFilletCandidates(
			New PointD(10.0R, 0.0R),
			New PointD(10.0R, 40.0R),
			New PointD(10.0R, 20.0R),
			5.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 8,
		"J - Translated/rotated candidates",
		passed,
		failed)

			AssertLineArcFilletCandidate(
		candidates,
		New PointD(
			9.0R,
			20.0R + Math.Sqrt(35.0R)),
		New PointD(
			10.0R,
			20.0R + Math.Sqrt(35.0R)),
		New PointD(
			10.0R - 5.0R / 6.0R,
			20.0R + Math.Sqrt(35.0R) * 5.0R / 6.0R),
		False,
		"J - Transformed tangent geometry",
		passed,
		failed)

			System.Diagnostics.Debug.WriteLine(
		"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
		$"LINE/ARC CANDIDATES PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
		$"LINE/ARC CANDIDATES FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
		$"LINE/ARC CANDIDATES TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

		End Sub

		Private Shared Function GetFilletMixedAngularTravel(
	fromAngle As Double,
	toAngle As Double,
	isClockwise As Boolean
) As Double

			Const twoPi As Double = 2.0R * Math.PI
			Const tolerance As Double = 0.000000000001R

			Dim travel As Double =
		If(isClockwise,
		   fromAngle - toAngle,
		   toAngle - fromAngle)

			travel = travel Mod twoPi

			If travel < 0.0R Then travel += twoPi

			If travel >= twoPi - tolerance Then
				travel = 0.0R
			End If

			Return travel

		End Function


		Private Shared Function GetFilletMixedProjection(
	origin As PointD,
	target As PointD,
	direction As PointD
) As Double

			Return (target.X - origin.X) * direction.X +
		   (target.Y - origin.Y) * direction.Y

		End Function


		Private Shared Function GetFilletMixedTangentDirection(
	radial As PointD,
	isClockwise As Boolean
) As PointD

			If isClockwise Then

				Return New PointD(
			radial.Y,
			-radial.X)

			End If

			Return New PointD(
		-radial.Y,
		radial.X)

		End Function


		Private Shared Function TryGetFilletMixedPickAngle(
	arcCenter As PointD,
	arcStartAngle As Double,
	arcEndAngle As Double,
	arcIsClockwise As Boolean,
	arcPick As PointD,
	ByRef pickAngle As Double
) As Boolean

			Const tolerance As Double = 0.000000000001R

			pickAngle = 0.0R

			Dim pickDirection As PointD

			If Not TryGetFilletLineDirection(
		arcCenter,
		arcPick,
		pickDirection) Then Return False

			Dim candidateAngle As Double =
		Math.Atan2(
			pickDirection.Y,
			pickDirection.X)

			'--------------------------------------------------
			' The graphical pick is projected onto the
			' original supporting circle.
			'--------------------------------------------------

			If IsAngleOnArc(
		candidateAngle,
		arcStartAngle,
		arcEndAngle,
		arcIsClockwise) Then

				pickAngle = candidateAngle

				Return True

			End If

			'--------------------------------------------------
			' A graphical hit near an arc endpoint may project
			' slightly outside the original arc.
			'
			' Resolve to the closest original endpoint.
			' Reject an equally distant endpoint selection.
			'--------------------------------------------------

			Dim startDistance As Double =
		Math.Abs(
			Math.Atan2(
				Math.Sin(candidateAngle - arcStartAngle),
				Math.Cos(candidateAngle - arcStartAngle)))

			Dim endDistance As Double =
		Math.Abs(
			Math.Atan2(
				Math.Sin(candidateAngle - arcEndAngle),
				Math.Cos(candidateAngle - arcEndAngle)))

			If Math.Abs(startDistance - endDistance) <=
		tolerance Then Return False

			pickAngle =
		If(startDistance < endDistance,
		   arcStartAngle,
		   arcEndAngle)

			Return True

		End Function


		Private Shared Function IsLineArcFilletConnectionSelected(
	junctions As List(Of (X As Double, Y As Double)),
	linePick As PointD,
	lineTangent As PointD,
	lineRetainedEndpoint As PointD,
	lineRetainedDirection As PointD,
	arcCenter As PointD,
	arcPickAngle As Double,
	arcTangentAngle As Double,
	arcRetainedAngle As Double,
	arcRetainedClockwise As Boolean
) As Boolean

			Const distanceTolerance As Double = 0.000000000001R
			Const angularTolerance As Double = 0.000000000001R

			'==================================================
			' DISCONNECTED SUPPORTING GEOMETRY
			'
			' No original geometric junction exists.
			' Require the graphical picks to identify the
			' retained portions of the candidate connection.
			'==================================================

			If junctions.Count = 0 Then

				Dim linePickDistance As Double =
			GetFilletMixedProjection(
				lineTangent,
				linePick,
				lineRetainedDirection)

				If Double.IsNaN(linePickDistance) OrElse
		   Double.IsInfinity(linePickDistance) OrElse
		   linePickDistance <= distanceTolerance Then

					Return False

				End If

				Dim arcRetainedSweep As Double =
			GetFilletMixedAngularTravel(
				arcTangentAngle,
				arcRetainedAngle,
				arcRetainedClockwise)

				Dim arcPickTravel As Double =
			GetFilletMixedAngularTravel(
				arcTangentAngle,
				arcPickAngle,
				arcRetainedClockwise)

				Return arcPickTravel > angularTolerance AndAlso
			   arcPickTravel <=
				   arcRetainedSweep + angularTolerance

			End If

			'==================================================
			' INTERSECTING SUPPORTING GEOMETRY
			'
			' Evaluate the original theoretical junctions.
			' The graphical picks determine the retained sides.
			'
			' Picks do not have to remain on the replacement
			' geometry after trimming.
			'==================================================

			For junctionIndex As Integer = 0 To junctions.Count - 1

				Dim junction As New PointD(
			junctions(junctionIndex).X,
			junctions(junctionIndex).Y)

				'----------------------------------------------
				' Establish line positions relative to the
				' original geometric junction.
				'----------------------------------------------

				Dim linePickDistance As Double =
			GetFilletMixedProjection(
				junction,
				linePick,
				lineRetainedDirection)

				Dim lineTangentDistance As Double =
			GetFilletMixedProjection(
				junction,
				lineTangent,
				lineRetainedDirection)

				Dim lineKeepDistance As Double =
			GetFilletMixedProjection(
				junction,
				lineRetainedEndpoint,
				lineRetainedDirection)

				If Double.IsNaN(linePickDistance) OrElse
		   Double.IsInfinity(linePickDistance) OrElse
		   Double.IsNaN(lineTangentDistance) OrElse
		   Double.IsInfinity(lineTangentDistance) OrElse
		   Double.IsNaN(lineKeepDistance) OrElse
		   Double.IsInfinity(lineKeepDistance) Then

					Continue For

				End If

				' The pick and tangent must lie on the
				' operator-selected side of the junction.

				If linePickDistance <= distanceTolerance Then
					Continue For
				End If

				If lineTangentDistance < -distanceTolerance Then
					Continue For
				End If

				If lineKeepDistance <=
			lineTangentDistance + distanceTolerance Then

					Continue For

				End If

				'----------------------------------------------
				' Establish angular positions relative to the
				' original geometric junction.
				'----------------------------------------------

				Dim junctionAngle As Double =
			Math.Atan2(
				junction.Y - arcCenter.Y,
				junction.X - arcCenter.X)

				Dim arcPickTravel As Double =
			GetFilletMixedAngularTravel(
				junctionAngle,
				arcPickAngle,
				arcRetainedClockwise)

				Dim arcTangentTravel As Double =
			GetFilletMixedAngularTravel(
				junctionAngle,
				arcTangentAngle,
				arcRetainedClockwise)

				Dim arcKeepTravel As Double =
			GetFilletMixedAngularTravel(
				junctionAngle,
				arcRetainedAngle,
				arcRetainedClockwise)

				If arcPickTravel <= angularTolerance Then
					Continue For
				End If

				If arcPickTravel >
			arcKeepTravel + angularTolerance Then

					Continue For

				End If

				If arcTangentTravel >=
			arcKeepTravel - angularTolerance Then

					Continue For

				End If

				'----------------------------------------------
				' Prevent a different original junction from
				' being crossed while interpreting either pick.
				'----------------------------------------------

				Dim blocked As Boolean = False

				For otherIndex As Integer = 0 To junctions.Count - 1

					If otherIndex = junctionIndex Then
						Continue For
					End If

					Dim otherJunction As New PointD(
				junctions(otherIndex).X,
				junctions(otherIndex).Y)

					Dim otherLineDistance As Double =
				GetFilletMixedProjection(
					junction,
					otherJunction,
					lineRetainedDirection)

					If otherLineDistance > distanceTolerance AndAlso
			   otherLineDistance <=
				   Math.Max(
					   linePickDistance,
					   lineTangentDistance) +
				   distanceTolerance Then

						blocked = True

						Exit For

					End If

					Dim otherAngle As Double =
				Math.Atan2(
					otherJunction.Y - arcCenter.Y,
					otherJunction.X - arcCenter.X)

					Dim otherArcTravel As Double =
				GetFilletMixedAngularTravel(
					junctionAngle,
					otherAngle,
					arcRetainedClockwise)

					If otherArcTravel > angularTolerance AndAlso
			   otherArcTravel <=
				   Math.Max(
					   arcPickTravel,
					   arcTangentTravel) +
				   angularTolerance Then

						blocked = True

						Exit For

					End If

				Next

				If Not blocked Then Return True

			Next

			Return False

		End Function


		Private Shared Function TryGetLineArcFilletDirectedAngles(
	filletCenter As PointD,
	lineTangent As PointD,
	arcTangent As PointD,
	lineRetainedDirection As PointD,
	originalArcCenter As PointD,
	arcRetainedClockwise As Boolean,
	ByRef filletStartAngle As Double,
	ByRef filletEndAngle As Double,
	ByRef filletIsClockwise As Boolean
) As Boolean

			Const angularTolerance As Double = 0.000000000001R
			Const directionTolerance As Double = 0.000000001R
			Const twoPi As Double = 2.0R * Math.PI

			filletStartAngle = 0.0R
			filletEndAngle = 0.0R
			filletIsClockwise = False

			'--------------------------------------------------
			' Establish the radial vectors of both Fillet
			' tangent points.
			'--------------------------------------------------

			Dim lineRadial As PointD
			Dim arcRadial As PointD
			Dim originalArcRadial As PointD

			If Not TryGetFilletLineDirection(
		filletCenter,
		lineTangent,
		lineRadial) Then Return False

			If Not TryGetFilletLineDirection(
		filletCenter,
		arcTangent,
		arcRadial) Then Return False

			If Not TryGetFilletLineDirection(
		originalArcCenter,
		arcTangent,
		originalArcRadial) Then Return False

			'--------------------------------------------------
			' Traversal approaches the Fillet along the line.
			' This is opposite the retained line direction.
			'--------------------------------------------------

			Dim incoming As New PointD(
		-lineRetainedDirection.X,
		-lineRetainedDirection.Y)

			Dim counterclockwiseDirection As PointD =
		GetFilletMixedTangentDirection(
			lineRadial,
			False)

			Dim directionDot As Double =
		incoming.X * counterclockwiseDirection.X +
		incoming.Y * counterclockwiseDirection.Y

			If Math.Abs(Math.Abs(directionDot) - 1.0R) >
		directionTolerance Then Return False

			Dim candidateClockwise As Boolean =
		directionDot < 0.0R

			'--------------------------------------------------
			' Confirm continuous directional tangency from
			' the Fillet into the retained original arc.
			'--------------------------------------------------

			Dim filletOutgoing As PointD =
		GetFilletMixedTangentDirection(
			arcRadial,
			candidateClockwise)

			Dim originalOutgoing As PointD =
		GetFilletMixedTangentDirection(
			originalArcRadial,
			arcRetainedClockwise)

			Dim outgoingDot As Double =
		filletOutgoing.X * originalOutgoing.X +
		filletOutgoing.Y * originalOutgoing.Y

			Dim outgoingCross As Double =
		filletOutgoing.X * originalOutgoing.Y -
		filletOutgoing.Y * originalOutgoing.X

			If Math.Abs(outgoingDot - 1.0R) >
		directionTolerance Then Return False

			If Math.Abs(outgoingCross) >
		directionTolerance Then Return False

			'--------------------------------------------------
			' Calculate the directed Fillet sweep.
			'--------------------------------------------------

			Dim candidateStart As Double =
		Math.Atan2(
			lineRadial.Y,
			lineRadial.X)

			Dim tangentEndAngle As Double =
		Math.Atan2(
			arcRadial.Y,
			arcRadial.X)

			If candidateStart < 0.0R Then
				candidateStart += twoPi
			End If

			Dim candidateSweep As Double =
		GetFilletMixedAngularTravel(
			candidateStart,
			tangentEndAngle,
			candidateClockwise)

			If candidateSweep <= angularTolerance OrElse
	   candidateSweep >= twoPi - angularTolerance Then

				Return False

			End If

			'--------------------------------------------------
			' Represent the endpoint relative to the start
			' angle, preserving the directed sweep.
			'--------------------------------------------------

			Dim candidateEnd As Double =
		If(candidateClockwise,
		   candidateStart - candidateSweep,
		   candidateStart + candidateSweep)

			Dim verifiedSweep As Double =
		GetDirectedArcSweep(
			candidateStart,
			candidateEnd,
			candidateClockwise)

			If Double.IsNaN(verifiedSweep) OrElse
	   Math.Abs(verifiedSweep - candidateSweep) >
		   angularTolerance Then Return False

			If verifiedSweep >= twoPi Then Return False

			filletStartAngle = candidateStart
			filletEndAngle = candidateEnd
			filletIsClockwise = candidateClockwise

			Return True

		End Function

		Private Shared Function IsFilletJunctionOnFiniteLine(
	junction As PointD,
	lineStart As PointD,
	lineEnd As PointD
) As Boolean

			Const tolerance As Double = 0.000000001R

			Dim direction As PointD

			If Not TryGetFilletLineDirection(
		lineStart,
		lineEnd,
		direction) Then Return False

			If Not IsValidFilletSupportingLinePoint(
		lineStart,
		lineEnd,
		junction,
		tolerance) Then Return False

			Dim lineLength As Double =
		GetFilletMixedProjection(
			lineStart,
			lineEnd,
			direction)

			Dim junctionPosition As Double =
		GetFilletMixedProjection(
			lineStart,
			junction,
			direction)

			If Double.IsNaN(lineLength) OrElse
	   Double.IsInfinity(lineLength) OrElse
	   Double.IsNaN(junctionPosition) OrElse
	   Double.IsInfinity(junctionPosition) Then

				Return False

			End If

			Return junctionPosition >= -tolerance AndAlso
		   junctionPosition <= lineLength + tolerance

		End Function


		Private Shared Function IsFilletJunctionOnFiniteArc(
	junction As PointD,
	arcCenter As PointD,
	arcStartAngle As Double,
	arcEndAngle As Double,
	arcClockwise As Boolean
) As Boolean

			If Not IsValidFilletPoint(junction) OrElse
	   Not IsValidFilletPoint(arcCenter) Then Return False

			Dim junctionAngle As Double =
		Math.Atan2(
			junction.Y - arcCenter.Y,
			junction.X - arcCenter.X)

			Return IsAngleOnArc(
		junctionAngle,
		arcStartAngle,
		arcEndAngle,
		arcClockwise)

		End Function


		Private Shared Function GetFilletApplicableJunctions(
	junctions As List(Of (X As Double, Y As Double)),
	firstContains As Func(Of PointD, Boolean),
	secondContains As Func(Of PointD, Boolean)
) As List(Of (X As Double, Y As Double))

			Dim finiteJunctions As New List(Of (
		X As Double,
		Y As Double))

			'==================================================
			' Identify intersections that exist on both
			' original finite geometry entities.
			'==================================================

			For Each junction In junctions

				Dim junctionPoint As New PointD(
			junction.X,
			junction.Y)

				If firstContains(junctionPoint) AndAlso
		   secondContains(junctionPoint) Then

					finiteJunctions.Add(junction)

				End If

			Next

			'==================================================
			' Actual finite-geometry intersections take
			' precedence over theoretical intersections.
			'==================================================

			If finiteJunctions.Count > 0 Then

				Return finiteJunctions

			End If

			'==================================================
			' No actual finite-geometry intersection exists.
			'
			' Preserve theoretical junctions for permitted
			' Trim/Extend construction.
			'==================================================

			Return junctions

		End Function


		Public Shared Function TryCalculateLineArcFillet(
	lineStart As PointD,
	lineEnd As PointD,
	linePick As PointD,
	arcCenter As PointD,
	arcRadius As Double,
	arcStartAngle As Double,
	arcEndAngle As Double,
	arcIsClockwise As Boolean,
	arcPick As PointD,
	radius As Double,
	ByRef lineReplacementStart As PointD,
	ByRef lineReplacementEnd As PointD,
	ByRef arcReplacementStartAngle As Double,
	ByRef arcReplacementEndAngle As Double,
	ByRef filletCenter As PointD,
	ByRef filletStartAngle As Double,
	ByRef filletEndAngle As Double,
	ByRef filletIsClockwise As Boolean
) As Boolean

			Const angularTolerance As Double = 0.000000000001R
			Const distanceTolerance As Double = 0.000000000001R
			Const twoPi As Double = 2.0R * Math.PI

			'==================================================
			' Initialize all outputs.
			'
			' No output geometry is changed unless exactly
			' one valid solution has been established.
			'==================================================

			lineReplacementStart = lineStart
			lineReplacementEnd = lineEnd

			arcReplacementStartAngle = arcStartAngle
			arcReplacementEndAngle = arcEndAngle

			filletCenter = New PointD(0.0R, 0.0R)
			filletStartAngle = 0.0R
			filletEndAngle = 0.0R
			filletIsClockwise = False

			'==================================================
			' Validate original geometry.
			'==================================================

			If Not IsValidFilletRadius(radius) OrElse
	   Not IsValidFilletRadius(arcRadius) Then Return False

			If Not IsValidFilletPoint(linePick) OrElse
	   Not IsValidFilletPoint(arcPick) OrElse
	   Not IsValidFilletPoint(arcCenter) Then Return False

			Dim lineDirection As PointD

			If Not TryGetFilletLineDirection(
		lineStart,
		lineEnd,
		lineDirection) Then Return False

			Dim originalArcSweep As Double =
		GetDirectedArcSweep(
			arcStartAngle,
			arcEndAngle,
			arcIsClockwise)

			If Double.IsNaN(originalArcSweep) OrElse
	   Double.IsInfinity(originalArcSweep) OrElse
	   originalArcSweep <= angularTolerance OrElse
	   originalArcSweep >= twoPi - angularTolerance Then

				Return False

			End If

			'==================================================
			' Establish the actual graphical arc pick.
			'==================================================

			Dim arcPickAngle As Double

			If Not TryGetFilletMixedPickAngle(
		arcCenter,
		arcStartAngle,
		arcEndAngle,
		arcIsClockwise,
		arcPick,
		arcPickAngle) Then Return False

			'==================================================
			' Calculate original supporting intersections.
			'==================================================

			Dim junctions =
			GetSupportingLineCircleIntersections(
				lineStart.X,
				lineStart.Y,
				lineEnd.X,
				lineEnd.Y,
				arcCenter.X,
				arcCenter.Y,
				arcRadius)

			'==================================================
			' Prefer actual finite-geometry intersections.
			'==================================================

			junctions = GetFilletApplicableJunctions(
				junctions,
				Function(point As PointD) IsFilletJunctionOnFiniteLine(point, lineStart, lineEnd),
				Function(point As PointD) IsFilletJunctionOnFiniteArc(point, arcCenter, arcStartAngle, arcEndAngle, arcIsClockwise))

			'--------------------------------------------------
			' Do not interpret a numerical intersection failure
			' as disconnected supporting geometry.
			'--------------------------------------------------

			Dim supportingDistance As Double =
		Math.Abs(
			(arcCenter.X - lineStart.X) * lineDirection.Y -
			(arcCenter.Y - lineStart.Y) * lineDirection.X)

			If Double.IsNaN(supportingDistance) OrElse
	   Double.IsInfinity(supportingDistance) Then Return False

			If junctions.Count = 0 AndAlso
	   supportingDistance <= arcRadius Then Return False

			'--------------------------------------------------
			' Reject graphical picks located at an original
			' geometric junction.
			'--------------------------------------------------

			For Each junction In junctions

				Dim junctionPoint As New PointD(
			junction.X,
			junction.Y)

				Dim linePickPosition As Double =
			GetFilletMixedProjection(
				junctionPoint,
				linePick,
				lineDirection)

				If Math.Abs(linePickPosition) <=
			distanceTolerance Then Return False

				Dim junctionAngle As Double =
			Math.Atan2(
				junction.Y - arcCenter.Y,
				junction.X - arcCenter.X)

				Dim angularDifference As Double =
			Math.Atan2(
				Math.Sin(arcPickAngle - junctionAngle),
				Math.Cos(arcPickAngle - junctionAngle))

				If Math.Abs(angularDifference) <=
			angularTolerance Then Return False

			Next

			'==================================================
			' Generate all geometric Fillet candidates.
			'==================================================

			Dim candidates =
		GetLineArcFilletCandidates(
			lineStart,
			lineEnd,
			arcCenter,
			arcRadius,
			radius)

			If candidates.Count = 0 Then Return False

			'==================================================
			' Store the accepted solution locally until
			' uniqueness has been established.
			'==================================================

			Dim solutionCount As Integer = 0

			Dim acceptedLineStart As PointD
			Dim acceptedLineEnd As PointD

			Dim acceptedArcStart As Double
			Dim acceptedArcEnd As Double

			Dim acceptedCenter As PointD
			Dim acceptedFilletStart As Double
			Dim acceptedFilletEnd As Double
			Dim acceptedFilletClockwise As Boolean

			'==================================================
			' Evaluate every candidate and endpoint connection.
			'==================================================

			For Each candidate In candidates

				Dim arcTangentAngle As Double =
			Math.Atan2(
				candidate.ArcTangent.Y - arcCenter.Y,
				candidate.ArcTangent.X - arcCenter.X)

				For Each retainLineEnd As Boolean In
			New Boolean() {False, True}

					Dim lineRetainedDirection As PointD =
				If(retainLineEnd,
				   lineDirection,
				   New PointD(
					   -lineDirection.X,
					   -lineDirection.Y))

					Dim lineRetainedEndpoint As PointD =
				If(retainLineEnd,
				   lineEnd,
				   lineStart)

					'------------------------------------------
					' Preserve the original line orientation.
					' Reject collapsed or reversed lines.
					'------------------------------------------

					Dim proposedLineStart As PointD
					Dim proposedLineEnd As PointD

					If Not TryGetFilletReplacementLine(
				lineStart,
				lineEnd,
				lineRetainedDirection,
				candidate.LineTangent,
				proposedLineStart,
				proposedLineEnd) Then Continue For

					If Not IsValidFilletRetainedEndpoint(
				candidate.LineTangent,
				lineRetainedEndpoint,
				lineRetainedDirection) Then Continue For

					For Each moveArcStart As Boolean In
				New Boolean() {False, True}

						'--------------------------------------
						' Establish retained arc traversal.
						'
						' The stored original arc direction
						' itself will never be changed.
						'--------------------------------------

						Dim arcRetainedAngle As Double =
					If(moveArcStart,
					   arcEndAngle,
					   arcStartAngle)

						Dim arcRetainedClockwise As Boolean =
					If(moveArcStart,
					   arcIsClockwise,
					   Not arcIsClockwise)

						'--------------------------------------
						' Validate the selected retained sides.
						'--------------------------------------

						If Not IsLineArcFilletConnectionSelected(
					junctions,
					linePick,
					candidate.LineTangent,
					lineRetainedEndpoint,
					lineRetainedDirection,
					arcCenter,
					arcPickAngle,
					arcTangentAngle,
					arcRetainedAngle,
					arcRetainedClockwise) Then Continue For

						'--------------------------------------
						' Calculate the replacement arc using
						' the existing Trim/Extend helper.
						'--------------------------------------

						Dim proposedAngle As Double

						If Not TryGetTrimExtendArcEndpointAngle(
					arcCenter.X,
					arcCenter.Y,
					arcRadius,
					arcStartAngle,
					arcEndAngle,
					arcIsClockwise,
					candidate.ArcTangent.X,
					candidate.ArcTangent.Y,
					moveArcStart,
					proposedAngle) Then Continue For

						Dim proposedArcStart As Double =
					If(moveArcStart,
					   proposedAngle,
					   arcStartAngle)

						Dim proposedArcEnd As Double =
					If(moveArcStart,
					   arcEndAngle,
					   proposedAngle)

						'--------------------------------------
						' Validate the replacement arc sweep.
						'--------------------------------------

						Dim proposedArcSweep As Double =
					GetDirectedArcSweep(
						proposedArcStart,
						proposedArcEnd,
						arcIsClockwise)

						If Double.IsNaN(proposedArcSweep) OrElse
				   proposedArcSweep <= angularTolerance OrElse
				   proposedArcSweep >=
					   twoPi - angularTolerance Then

							Continue For

						End If

						'--------------------------------------
						' Establish continuous Fillet traversal
						' from the line into the original arc.
						'--------------------------------------

						Dim proposedFilletStart As Double
						Dim proposedFilletEnd As Double
						Dim proposedFilletClockwise As Boolean

						If Not TryGetLineArcFilletDirectedAngles(
					candidate.Center,
					candidate.LineTangent,
					candidate.ArcTangent,
					lineRetainedDirection,
					arcCenter,
					arcRetainedClockwise,
					proposedFilletStart,
					proposedFilletEnd,
					proposedFilletClockwise) Then Continue For

						'--------------------------------------
						' Reject ambiguous solutions.
						'
						' Do not rank or automatically choose
						' among valid geometric alternatives.
						'--------------------------------------

						solutionCount += 1

						If solutionCount > 1 Then Return False

						acceptedLineStart = proposedLineStart
						acceptedLineEnd = proposedLineEnd

						acceptedArcStart = proposedArcStart
						acceptedArcEnd = proposedArcEnd

						acceptedCenter = candidate.Center

						acceptedFilletStart = proposedFilletStart
						acceptedFilletEnd = proposedFilletEnd

						acceptedFilletClockwise =
					proposedFilletClockwise

					Next

				Next

			Next

			'==================================================
			' Exactly one solution must exist.
			'==================================================

			If solutionCount <> 1 Then Return False

			lineReplacementStart = acceptedLineStart
			lineReplacementEnd = acceptedLineEnd

			arcReplacementStartAngle = acceptedArcStart
			arcReplacementEndAngle = acceptedArcEnd

			filletCenter = acceptedCenter
			filletStartAngle = acceptedFilletStart
			filletEndAngle = acceptedFilletEnd
			filletIsClockwise = acceptedFilletClockwise

			Return True

		End Function


		Public Shared Function TryCalculateArcLineFillet(
	arcCenter As PointD,
	arcRadius As Double,
	arcStartAngle As Double,
	arcEndAngle As Double,
	arcIsClockwise As Boolean,
	arcPick As PointD,
	lineStart As PointD,
	lineEnd As PointD,
	linePick As PointD,
	radius As Double,
	ByRef arcReplacementStartAngle As Double,
	ByRef arcReplacementEndAngle As Double,
	ByRef lineReplacementStart As PointD,
	ByRef lineReplacementEnd As PointD,
	ByRef filletCenter As PointD,
	ByRef filletStartAngle As Double,
	ByRef filletEndAngle As Double,
	ByRef filletIsClockwise As Boolean
) As Boolean

			'==================================================
			' Use the identical geometric calculation engine.
			'==================================================

			If Not TryCalculateLineArcFillet(
		lineStart,
		lineEnd,
		linePick,
		arcCenter,
		arcRadius,
		arcStartAngle,
		arcEndAngle,
		arcIsClockwise,
		arcPick,
		radius,
		lineReplacementStart,
		lineReplacementEnd,
		arcReplacementStartAngle,
		arcReplacementEndAngle,
		filletCenter,
		filletStartAngle,
		filletEndAngle,
		filletIsClockwise) Then Return False

			'==================================================
			' Reverse only the new Fillet traversal.
			'
			' The replacement line and original arc retain
			' their original stored orientations.
			'==================================================

			Dim temporaryAngle As Double =
		filletStartAngle

			filletStartAngle = filletEndAngle
			filletEndAngle = temporaryAngle

			filletIsClockwise = Not filletIsClockwise

			Return True

		End Function


		Public Shared Sub TestFilletLineArcCalculation()

			Const tolerance As Double = 0.000000001R

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim arcCenter As New PointD(0.0R, 3.0R)

			Const arcRadius As Double = 5.0R
			Const radius As Double = 1.0R

			Dim junctionAngle As Double =
		Math.Atan2(-3.0R, 4.0R)

			Dim expectedX As Double =
		Math.Sqrt(32.0R)

			Dim expectedCenter As New PointD(
		expectedX,
		1.0R)

			Dim expectedLineTangent As New PointD(
		expectedX,
		0.0R)

			Dim expectedArcTangent As New PointD(
		expectedX * 5.0R / 6.0R,
		3.0R - 10.0R / 6.0R)

			Dim expectedArcAngle As Double =
		Math.Atan2(
			expectedArcTangent.Y - arcCenter.Y,
			expectedArcTangent.X - arcCenter.X)

			Dim arcFarAngle As Double =
		Math.PI / 2.0R

			Dim lineFar As New PointD(12.0R, 0.0R)

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			System.Diagnostics.Debug.WriteLine(
		"FILLET LINE/ARC - GEOMETRIC CALCULATION")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			'==================================================
			' Validate Trim/Extend, endpoint orientation,
			' and both selection orders.
			'==================================================

			For Each extend As Boolean In
		New Boolean() {False, True}

				Dim lineNear As New PointD(
			If(extend, 6.5R, 4.0R),
			0.0R)

				Dim arcNearAngle As Double =
			If(extend,
			   -10.0R * Math.PI / 180.0R,
			   junctionAngle)

				' In the Trim case both picks deliberately
				' lie on geometry that will be removed.

				Dim linePick As New PointD(
			If(extend, 8.0R, 4.5R),
			0.0R)

				Dim arcPick As PointD =
			PointOnCircleD(
				arcCenter,
				arcRadius,
				If(extend,
				   45.0R,
				   -30.0R) * Math.PI / 180.0R)

				For Each reversed As Boolean In
			New Boolean() {False, True}

					Dim testName As String =
				$"{If(extend, "Extend", "Trim")} - " &
				$"{If(reversed, "Reversed", "Original")}"

					Dim lineStart As PointD =
				If(reversed, lineFar, lineNear)

					Dim lineEnd As PointD =
				If(reversed, lineNear, lineFar)

					Dim arcStart As Double =
				If(reversed, arcFarAngle, arcNearAngle)

					Dim arcEnd As Double =
				If(reversed, arcNearAngle, arcFarAngle)

					Dim lineReplacementStart As PointD
					Dim lineReplacementEnd As PointD

					Dim arcReplacementStart As Double
					Dim arcReplacementEnd As Double

					Dim center As PointD
					Dim filletStart As Double
					Dim filletEnd As Double
					Dim clockwise As Boolean

					Dim result As Boolean =
				TryCalculateLineArcFillet(
					lineStart,
					lineEnd,
					linePick,
					arcCenter,
					arcRadius,
					arcStart,
					arcEnd,
					reversed,
					arcPick,
					radius,
					lineReplacementStart,
					lineReplacementEnd,
					arcReplacementStart,
					arcReplacementEnd,
					center,
					filletStart,
					filletEnd,
					clockwise)

					AssertFilletRegression(
				result,
				testName & " - Construction accepted",
				passed,
				failed)

					If Not result Then Continue For

					AssertFilletRegression(
				FilletTestPointsEqual(
					lineReplacementStart,
					If(reversed,
					   lineFar,
					   expectedLineTangent)) AndAlso
				FilletTestPointsEqual(
					lineReplacementEnd,
					If(reversed,
					   expectedLineTangent,
					   lineFar)),
				testName & " - Replacement line",
				passed,
				failed)

					AssertFilletRegression(
				FilletTestAnglesEqual(
					arcReplacementStart,
					If(reversed,
					   arcFarAngle,
					   expectedArcAngle)) AndAlso
				FilletTestAnglesEqual(
					arcReplacementEnd,
					If(reversed,
					   expectedArcAngle,
					   arcFarAngle)),
				testName & " - Replacement arc",
				passed,
				failed)

					AssertFilletRegression(
				FilletTestPointsEqual(
					center,
					expectedCenter),
				testName & " - Fillet center",
				passed,
				failed)

					AssertFilletRegression(
				FilletTestPointsEqual(
					PointOnCircleD(
						center,
						radius,
						filletStart),
					expectedLineTangent) AndAlso
				FilletTestPointsEqual(
					PointOnCircleD(
						center,
						radius,
						filletEnd),
					expectedArcTangent) AndAlso
				clockwise,
				testName & " - Directed Fillet continuity",
				passed,
				failed)

					'------------------------------------------
					' Repeat with reversed selection order.
					'------------------------------------------

					Dim reverseLineStart As PointD
					Dim reverseLineEnd As PointD

					Dim reverseArcStart As Double
					Dim reverseArcEnd As Double

					Dim reverseCenter As PointD
					Dim reverseFilletStart As Double
					Dim reverseFilletEnd As Double
					Dim reverseClockwise As Boolean

					result =
				TryCalculateArcLineFillet(
					arcCenter,
					arcRadius,
					arcStart,
					arcEnd,
					reversed,
					arcPick,
					lineStart,
					lineEnd,
					linePick,
					radius,
					reverseArcStart,
					reverseArcEnd,
					reverseLineStart,
					reverseLineEnd,
					reverseCenter,
					reverseFilletStart,
					reverseFilletEnd,
					reverseClockwise)

					AssertFilletRegression(
				result,
				testName & " - Arc/Line accepted",
				passed,
				failed)

					AssertFilletRegression(
				result AndAlso
				FilletTestPointsEqual(
					reverseLineStart,
					lineReplacementStart) AndAlso
				FilletTestPointsEqual(
					reverseLineEnd,
					lineReplacementEnd) AndAlso
				FilletTestAnglesEqual(
					reverseArcStart,
					arcReplacementStart) AndAlso
				FilletTestAnglesEqual(
					reverseArcEnd,
					arcReplacementEnd) AndAlso
				FilletTestPointsEqual(
					reverseCenter,
					center) AndAlso
				FilletTestAnglesEqual(
					reverseFilletStart,
					filletEnd) AndAlso
				FilletTestAnglesEqual(
					reverseFilletEnd,
					filletStart) AndAlso
				reverseClockwise = Not clockwise,
				testName & " - Selection order invariance",
				passed,
				failed)

				Next

			Next

			'==================================================
			' Disconnected supporting geometry.
			' A unique semicircular Fillet connection.
			'==================================================

			Dim replacementStart As PointD
			Dim replacementEnd As PointD

			Dim replacementArcStart As Double
			Dim replacementArcEnd As Double

			Dim newCenter As PointD
			Dim newStart As Double
			Dim newEnd As Double
			Dim newClockwise As Boolean

			Dim disconnectedCenter As New PointD(0.0R, 7.0R)

			Dim disconnectedResult As Boolean =
		TryCalculateLineArcFillet(
			New PointD(-10.0R, 0.0R),
			New PointD(-2.0R, 0.0R),
			New PointD(-5.0R, 0.0R),
			disconnectedCenter,
			5.0R,
			Math.PI,
			250.0R * Math.PI / 180.0R,
			False,
			PointOnCircleD(
				disconnectedCenter,
				5.0R,
				220.0R * Math.PI / 180.0R),
			1.0R,
			replacementStart,
			replacementEnd,
			replacementArcStart,
			replacementArcEnd,
			newCenter,
			newStart,
			newEnd,
			newClockwise)

			AssertFilletRegression(
		disconnectedResult AndAlso
		FilletTestPointsEqual(
			replacementStart,
			New PointD(-10.0R, 0.0R)) AndAlso
		FilletTestPointsEqual(
			replacementEnd,
			New PointD(0.0R, 0.0R)) AndAlso
		FilletTestPointsEqual(
			newCenter,
			New PointD(0.0R, 1.0R)) AndAlso
		FilletTestAnglesEqual(
			replacementArcEnd,
			1.5R * Math.PI) AndAlso
		Math.Abs(
			GetDirectedArcSweep(
				newStart,
				newEnd,
				newClockwise) -
			Math.PI) <= tolerance,
		"Disconnected - Semicircular connection",
		passed,
		failed)

			'==================================================
			' Reject a graphical pick located at the original
			' geometric junction and verify output integrity.
			'==================================================

			Dim rejectedStart As New PointD(4.0R, 0.0R)
			Dim rejectedEnd As New PointD(12.0R, 0.0R)

			Dim rejectedResult As Boolean =
		TryCalculateLineArcFillet(
			rejectedStart,
			rejectedEnd,
			rejectedStart,
			arcCenter,
			arcRadius,
			junctionAngle,
			arcFarAngle,
			False,
			PointOnCircleD(
				arcCenter,
				arcRadius,
				Math.PI / 4.0R),
			radius,
			replacementStart,
			replacementEnd,
			replacementArcStart,
			replacementArcEnd,
			newCenter,
			newStart,
			newEnd,
			newClockwise)

			AssertFilletRegression(
		Not rejectedResult,
		"Junction pick - Rejected",
		passed,
		failed)

			AssertFilletRegression(
		FilletTestPointsEqual(
			replacementStart,
			rejectedStart,
			0.0R) AndAlso
		FilletTestPointsEqual(
			replacementEnd,
			rejectedEnd,
			0.0R) AndAlso
		replacementArcStart = junctionAngle AndAlso
		replacementArcEnd = arcFarAngle AndAlso
		FilletTestPointsEqual(
			newCenter,
			New PointD(0.0R, 0.0R),
			0.0R) AndAlso
		newStart = 0.0R AndAlso
		newEnd = 0.0R AndAlso
		Not newClockwise,
		"Junction pick - Rejection integrity",
		passed,
		failed)

			System.Diagnostics.Debug.WriteLine(
		"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
		$"LINE/ARC CALCULATION PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
		$"LINE/ARC CALCULATION FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
		$"LINE/ARC CALCULATION TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

		End Sub

		Private Shared Sub AssertFinalLineArcAccepted(
	description As String,
	originalLineStart As PointD,
	originalLineEnd As PointD,
	originalLinePick As PointD,
	originalArcCenter As PointD,
	arcRadius As Double,
	arcStartDegrees As Double,
	arcEndDegrees As Double,
	arcPickDegrees As Double,
	filletRadius As Double,
	expectedLineTangent As PointD,
	expectedArcTangent As PointD,
	expectedCenter As PointD,
	moveLineStart As Boolean,
	moveArcStart As Boolean,
	expectedClockwise As Boolean,
	reverseLine As Boolean,
	reverseArc As Boolean,
	reverseSelection As Boolean,
	rotationDegrees As Double,
	translation As PointD,
	ByRef passed As Integer,
	ByRef failed As Integer
)

			Const tolerance As Double = 0.000000001R
			Const twoPi As Double = 2.0R * Math.PI

			Dim rotation As Double =
		rotationDegrees * Math.PI / 180.0R

			Dim normalizeAngle As Func(Of Double, Double) =
		Function(angle As Double)
			Dim normalized As Double = angle Mod twoPi

			If normalized < 0.0R Then
				normalized += twoPi
			End If

			Return normalized
		End Function

			'==================================================
			' Independently establish expected replacement
			' geometry before applying spatial transformations.
			'==================================================

			Dim originalExpectedLineStart As PointD =
		If(moveLineStart,
		   expectedLineTangent,
		   originalLineStart)

			Dim originalExpectedLineEnd As PointD =
		If(moveLineStart,
		   originalLineEnd,
		   expectedLineTangent)

			Dim originalArcStart As Double =
		arcStartDegrees * Math.PI / 180.0R

			Dim originalArcEnd As Double =
		arcEndDegrees * Math.PI / 180.0R

			Dim expectedTangentAngle As Double =
		Math.Atan2(
			expectedArcTangent.Y - originalArcCenter.Y,
			expectedArcTangent.X - originalArcCenter.X)

			Dim originalExpectedArcStart As Double =
		If(moveArcStart,
		   expectedTangentAngle,
		   originalArcStart)

			Dim originalExpectedArcEnd As Double =
		If(moveArcStart,
		   originalArcEnd,
		   expectedTangentAngle)

			'==================================================
			' Independently calculate the expected Fillet sweep.
			'==================================================

			Dim expectedFilletStart As Double =
		Math.Atan2(
			expectedLineTangent.Y - expectedCenter.Y,
			expectedLineTangent.X - expectedCenter.X)

			Dim expectedFilletEnd As Double =
		Math.Atan2(
			expectedArcTangent.Y - expectedCenter.Y,
			expectedArcTangent.X - expectedCenter.X)

			Dim expectedSweep As Double =
		If(expectedClockwise,
		   expectedFilletStart - expectedFilletEnd,
		   expectedFilletEnd - expectedFilletStart)

			expectedSweep = normalizeAngle(expectedSweep)

			'==================================================
			' Transform original line geometry and graphical pick.
			'==================================================

			Dim lineStart As PointD =
		TransformFilletTestPoint(
			originalLineStart,
			rotation,
			translation)

			Dim lineEnd As PointD =
		TransformFilletTestPoint(
			originalLineEnd,
			rotation,
			translation)

			Dim linePick As PointD =
		TransformFilletTestPoint(
			originalLinePick,
			rotation,
			translation)

			'==================================================
			' Transform original arc geometry and graphical pick.
			'==================================================

			Dim arcCenter As PointD =
		TransformFilletTestPoint(
			originalArcCenter,
			rotation,
			translation)

			Dim arcPickRadians As Double =
		arcPickDegrees * Math.PI / 180.0R

			Dim originalArcPick As New PointD(
		originalArcCenter.X +
			arcRadius * Math.Cos(arcPickRadians),
		originalArcCenter.Y +
			arcRadius * Math.Sin(arcPickRadians))

			Dim arcPick As PointD =
		TransformFilletTestPoint(
			originalArcPick,
			rotation,
			translation)

			Dim arcStart As Double =
		normalizeAngle(originalArcStart + rotation)

			Dim arcEnd As Double =
		normalizeAngle(originalArcEnd + rotation)

			'==================================================
			' Transform expected replacement geometry.
			'==================================================

			Dim expectedLineStart As PointD =
		TransformFilletTestPoint(
			originalExpectedLineStart,
			rotation,
			translation)

			Dim expectedLineEnd As PointD =
		TransformFilletTestPoint(
			originalExpectedLineEnd,
			rotation,
			translation)

			Dim expectedArcStart As Double =
		normalizeAngle(
			originalExpectedArcStart + rotation)

			Dim expectedArcEnd As Double =
		normalizeAngle(
			originalExpectedArcEnd + rotation)

			expectedCenter =
		TransformFilletTestPoint(
			expectedCenter,
			rotation,
			translation)

			expectedLineTangent =
		TransformFilletTestPoint(
			expectedLineTangent,
			rotation,
			translation)

			expectedArcTangent =
		TransformFilletTestPoint(
			expectedArcTangent,
			rotation,
			translation)

			'==================================================
			' Apply requested original line orientation.
			'==================================================

			If reverseLine Then

				Dim temporaryPoint As PointD = lineStart

				lineStart = lineEnd
				lineEnd = temporaryPoint

				temporaryPoint = expectedLineStart

				expectedLineStart = expectedLineEnd
				expectedLineEnd = temporaryPoint

				moveLineStart = Not moveLineStart

			End If

			'==================================================
			' Apply requested original arc orientation.
			'==================================================

			If reverseArc Then

				Dim temporaryAngle As Double = arcStart

				arcStart = arcEnd
				arcEnd = temporaryAngle

				temporaryAngle = expectedArcStart

				expectedArcStart = expectedArcEnd
				expectedArcEnd = temporaryAngle

				moveArcStart = Not moveArcStart

			End If

			'==================================================
			' Establish calculation outputs.
			'==================================================

			Dim replacementLineStart As PointD
			Dim replacementLineEnd As PointD

			Dim replacementArcStart As Double
			Dim replacementArcEnd As Double

			Dim center As PointD
			Dim filletStart As Double
			Dim filletEnd As Double
			Dim filletClockwise As Boolean

			Dim result As Boolean

			'==================================================
			' Execute requested selection order.
			'==================================================

			If reverseSelection Then

				result =
			TryCalculateArcLineFillet(
				arcCenter,
				arcRadius,
				arcStart,
				arcEnd,
				reverseArc,
				arcPick,
				lineStart,
				lineEnd,
				linePick,
				filletRadius,
				replacementArcStart,
				replacementArcEnd,
				replacementLineStart,
				replacementLineEnd,
				center,
				filletStart,
				filletEnd,
				filletClockwise)

			Else

				result =
			TryCalculateLineArcFillet(
				lineStart,
				lineEnd,
				linePick,
				arcCenter,
				arcRadius,
				arcStart,
				arcEnd,
				reverseArc,
				arcPick,
				filletRadius,
				replacementLineStart,
				replacementLineEnd,
				replacementArcStart,
				replacementArcEnd,
				center,
				filletStart,
				filletEnd,
				filletClockwise)

			End If

			'==================================================
			' 1. Construction accepted.
			'==================================================

			AssertFilletRegression(
		result,
		description & " - Construction accepted",
		passed,
		failed)

			If Not result Then Return

			'==================================================
			' 2. Replacement line geometry.
			'==================================================

			AssertFilletRegression(
		FilletTestPointsEqual(
			replacementLineStart,
			expectedLineStart,
			tolerance) AndAlso
		FilletTestPointsEqual(
			replacementLineEnd,
			expectedLineEnd,
			tolerance),
		description & " - Replacement line",
		passed,
		failed)

			'==================================================
			' 3. Replacement arc geometry.
			'==================================================

			AssertFilletRegression(
		FilletTestAnglesEqual(
			replacementArcStart,
			expectedArcStart,
			tolerance) AndAlso
		FilletTestAnglesEqual(
			replacementArcEnd,
			expectedArcEnd,
			tolerance),
		description & " - Replacement arc",
		passed,
		failed)

			'==================================================
			' 4. Fillet center.
			'==================================================

			AssertFilletRegression(
		FilletTestPointsEqual(
			center,
			expectedCenter,
			tolerance),
		description & " - Fillet center",
		passed,
		failed)

			'==================================================
			' 5. Independently reconstruct the Fillet endpoints.
			'==================================================

			Dim actualFilletStart As New PointD(
		center.X + filletRadius * Math.Cos(filletStart),
		center.Y + filletRadius * Math.Sin(filletStart))

			Dim actualFilletEnd As New PointD(
		center.X + filletRadius * Math.Cos(filletEnd),
		center.Y + filletRadius * Math.Sin(filletEnd))

			Dim expectedStartPoint As PointD =
		If(reverseSelection,
		   expectedArcTangent,
		   expectedLineTangent)

			Dim expectedEndPoint As PointD =
		If(reverseSelection,
		   expectedLineTangent,
		   expectedArcTangent)

			AssertFilletRegression(
		FilletTestPointsEqual(
			actualFilletStart,
			expectedStartPoint,
			tolerance) AndAlso
		FilletTestPointsEqual(
			actualFilletEnd,
			expectedEndPoint,
			tolerance),
		description & " - Fillet continuity",
		passed,
		failed)

			'==================================================
			' 6. Fillet direction and directed sweep.
			'==================================================

			Dim expectedDirection As Boolean =
		If(reverseSelection,
		   Not expectedClockwise,
		   expectedClockwise)

			Dim actualSweep As Double =
		GetDirectedArcSweep(
			filletStart,
			filletEnd,
			filletClockwise)

			AssertFilletRegression(
		filletClockwise = expectedDirection AndAlso
		Math.Abs(actualSweep - expectedSweep) <=
			tolerance,
		description & " - Fillet direction and sweep",
		passed,
		failed)

			'==================================================
			' 7. Exact preservation of unchanged endpoints.
			'==================================================

			Dim actualRetainedLineEndpoint As PointD =
		If(moveLineStart,
		   replacementLineEnd,
		   replacementLineStart)

			Dim originalRetainedLineEndpoint As PointD =
		If(moveLineStart,
		   lineEnd,
		   lineStart)

			Dim actualRetainedArcAngle As Double =
		If(moveArcStart,
		   replacementArcEnd,
		   replacementArcStart)

			Dim originalRetainedArcAngle As Double =
		If(moveArcStart,
		   arcEnd,
		   arcStart)

			AssertFilletRegression(
		FilletTestPointsEqual(
			actualRetainedLineEndpoint,
			originalRetainedLineEndpoint,
			0.0R) AndAlso
		actualRetainedArcAngle = originalRetainedArcAngle,
		description & " - Unchanged endpoint preservation",
		passed,
		failed)

		End Sub


		Private Shared Sub AssertFinalLineArcRejected(
	description As String,
	lineStart As PointD,
	lineEnd As PointD,
	linePick As PointD,
	arcCenter As PointD,
	arcRadius As Double,
	arcStart As Double,
	arcEnd As Double,
	arcPick As PointD,
	filletRadius As Double,
	reverseSelection As Boolean,
	ByRef passed As Integer,
	ByRef failed As Integer
)

			'==================================================
			' Initialize outputs with deliberately unrelated
			' values to detect stale results after rejection.
			'==================================================

			Dim replacementLineStart As New PointD(111.0R, 222.0R)
			Dim replacementLineEnd As New PointD(333.0R, 444.0R)

			Dim replacementArcStart As Double = 1.234R
			Dim replacementArcEnd As Double = 5.678R

			Dim center As New PointD(555.0R, 666.0R)

			Dim filletStart As Double = 2.345R
			Dim filletEnd As Double = 6.789R
			Dim filletClockwise As Boolean = True

			Dim result As Boolean

			If reverseSelection Then

				result =
			TryCalculateArcLineFillet(
				arcCenter,
				arcRadius,
				arcStart,
				arcEnd,
				False,
				arcPick,
				lineStart,
				lineEnd,
				linePick,
				filletRadius,
				replacementArcStart,
				replacementArcEnd,
				replacementLineStart,
				replacementLineEnd,
				center,
				filletStart,
				filletEnd,
				filletClockwise)

			Else

				result =
			TryCalculateLineArcFillet(
				lineStart,
				lineEnd,
				linePick,
				arcCenter,
				arcRadius,
				arcStart,
				arcEnd,
				False,
				arcPick,
				filletRadius,
				replacementLineStart,
				replacementLineEnd,
				replacementArcStart,
				replacementArcEnd,
				center,
				filletStart,
				filletEnd,
				filletClockwise)

			End If

			'==================================================
			' 1. Construction rejected.
			'==================================================

			AssertFilletRegression(
		Not result,
		description & " - Construction rejected",
		passed,
		failed)

			'==================================================
			' 2. Original geometry restored and Fillet cleared.
			'==================================================

			AssertFilletRegression(
		FilletTestPointsEqual(
			replacementLineStart,
			lineStart,
			0.0R) AndAlso
		FilletTestPointsEqual(
			replacementLineEnd,
			lineEnd,
			0.0R) AndAlso
		replacementArcStart.Equals(arcStart) AndAlso
		replacementArcEnd.Equals(arcEnd) AndAlso
		FilletTestPointsEqual(
			center,
			New PointD(0.0R, 0.0R),
			0.0R) AndAlso
		filletStart = 0.0R AndAlso
		filletEnd = 0.0R AndAlso
		Not filletClockwise,
		description & " - Rejection integrity",
		passed,
		failed)

		End Sub


		Public Shared Sub TestFilletLineArcFinalRegression()

			Dim passed As Integer = 0
			Dim failed As Integer = 0
			Dim configurations As Integer = 0

			Const twoPi As Double = 2.0R * Math.PI

			Dim origin As New PointD(0.0R, 0.0R)

			Dim externalArcCenter As New PointD(0.0R, 3.0R)

			Dim junctionDegrees As Double =
		Math.Atan2(-3.0R, 4.0R) * 180.0R / Math.PI

			Dim externalX As Double =
		Math.Sqrt(32.0R)

			Dim externalCenter As New PointD(
		externalX,
		1.0R)

			Dim externalLineTangent As New PointD(
		externalX,
		0.0R)

			Dim externalArcTangent As New PointD(
		externalX * 5.0R / 6.0R,
		3.0R - 10.0R / 6.0R)

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			System.Diagnostics.Debug.WriteLine(
		"FILLET LINE/ARC - FINAL REGRESSION")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			'==================================================
			' GROUP A
			' All four Trim/Extend combinations.
			' Original and reversed endpoint orientations.
			'
			' 8 configurations / 56 assertions.
			'==================================================

			For Each lineExtend As Boolean In
		New Boolean() {False, True}

				For Each arcExtend As Boolean In
			New Boolean() {False, True}

					For Each reversed As Boolean In
				New Boolean() {False, True}

						configurations += 1

						Dim description As String =
					$"A.{configurations} - " &
					$"{If(lineExtend, "Extend", "Trim")}/" &
					$"{If(arcExtend, "Extend", "Trim")} - " &
					$"{If(reversed, "Reversed", "Original")}"

						AssertFinalLineArcAccepted(
					description,
					New PointD(
						If(lineExtend, 6.5R, 4.0R),
						0.0R),
					New PointD(12.0R, 0.0R),
					New PointD(
						If(lineExtend, 8.0R, 4.5R),
						0.0R),
					externalArcCenter,
					5.0R,
					If(arcExtend,
					   -10.0R,
					   junctionDegrees),
					90.0R,
					If(arcExtend, 45.0R, -30.0R),
					1.0R,
					externalLineTangent,
					externalArcTangent,
					externalCenter,
					True,
					True,
					True,
					reversed,
					reversed,
					reversed,
					0.0R,
					origin,
					passed,
					failed)

					Next

				Next

			Next

			'==================================================
			' GROUP B
			' Translated and rotated external tangency.
			' Independent endpoint orientations.
			'
			' 4 configurations / 28 assertions.
			'==================================================

			Dim rotations As Double() = {
		30.0R,
		90.0R,
		180.0R,
		315.0R
	}

			Dim translations As PointD() = {
		New PointD(25.0R, 50.0R),
		New PointD(-25.0R, 50.0R),
		New PointD(-100.0R, -200.0R),
		New PointD(100.0R, -200.0R)
	}

			For index As Integer = 0 To rotations.Length - 1

				configurations += 1

				AssertFinalLineArcAccepted(
			$"B.{index + 1} - Translated/rotated geometry",
			New PointD(4.0R, 0.0R),
			New PointD(12.0R, 0.0R),
			New PointD(4.5R, 0.0R),
			externalArcCenter,
			5.0R,
			junctionDegrees,
			90.0R,
			-30.0R,
			1.0R,
			externalLineTangent,
			externalArcTangent,
			externalCenter,
			True,
			True,
			True,
			index = 1 OrElse index = 3,
			index = 2 OrElse index = 3,
			index = 1 OrElse index = 3,
			rotations(index),
			translations(index),
			passed,
			failed)

			Next

			'==================================================
			' GROUP C
			' Internal tangency.
			'
			' Original arc radius = 5.
			' Fillet radius = 1.
			'
			' Supporting center distance = 4.
			' Expected Fillet center = (SQRT(12), -1).
			'
			' Line trims and arc extends.
			'
			' 4 configurations / 28 assertions.
			'==================================================

			Dim smallerX As Double =
		Math.Sqrt(12.0R)

			Dim smallerArcCenter As New PointD(0.0R, 1.0R)

			Dim smallerCenter As New PointD(
		smallerX,
		-1.0R)

			Dim smallerLineTangent As New PointD(
		smallerX,
		0.0R)

			Dim smallerArcTangent As New PointD(
		smallerX * 5.0R / 4.0R,
		-1.5R)

			For index As Integer = 0 To 3

				configurations += 1

				AssertFinalLineArcAccepted(
			$"C.{index + 1} - Smaller internal Fillet",
			New PointD(-2.0R, 0.0R),
			New PointD(4.0R, 0.0R),
			New PointD(3.0R, 0.0R),
			smallerArcCenter,
			5.0R,
			-180.0R,
			-150.0R,
			-165.0R,
			1.0R,
			smallerLineTangent,
			smallerArcTangent,
			smallerCenter,
			False,
			False,
			True,
			index = 1 OrElse index = 3,
			index = 2 OrElse index = 3,
			index = 1 OrElse index = 3,
			If(index = 0, 0.0R, rotations(index)),
			If(index = 0, origin, translations(index)),
			passed,
			failed)

			Next

			'==================================================
			' GROUP D
			' Internal tangency.
			'
			' Original arc radius = 2.
			' Fillet radius = 5.
			'
			' The Fillet supporting circle contains the
			' original supporting circle.
			'
			' Supporting center distance = 3.
			' Expected Fillet center = (SQRT(5), 5).
			'
			' Both entities extend.
			'
			' 4 configurations / 28 assertions.
			'==================================================

			Dim largerX As Double =
		Math.Sqrt(5.0R)

			Dim largerArcCenter As New PointD(0.0R, 3.0R)

			Dim largerCenter As New PointD(
		largerX,
		5.0R)

			Dim largerLineTangent As New PointD(
		largerX,
		0.0R)

			Dim largerArcTangent As New PointD(
		-largerX * 2.0R / 3.0R,
		3.0R - 4.0R / 3.0R)

			For index As Integer = 0 To 3

				configurations += 1

				AssertFinalLineArcAccepted(
			$"D.{index + 1} - Larger internal Fillet",
			New PointD(6.0R, 0.0R),
			New PointD(7.0R, 0.0R),
			New PointD(6.3R, 0.0R),
			largerArcCenter,
			2.0R,
			-70.0R,
			180.0R,
			70.0R,
			5.0R,
			largerLineTangent,
			largerArcTangent,
			largerCenter,
			True,
			False,
			True,
			index = 1 OrElse index = 3,
			index = 2 OrElse index = 3,
			index = 1 OrElse index = 3,
			If(index = 0, 0.0R, rotations(index)),
			If(index = 0, origin, translations(index)),
			passed,
			failed)

			Next

			'==================================================
			' GROUP E
			' Multiple valid endpoint connections.
			'
			' Neither graphical selection order uniquely
			' resolves this geometry.
			'
			' 2 configurations / 4 assertions.
			'==================================================

			Dim junctionAngle As Double =
		Math.Atan2(-3.0R, 4.0R)

			Dim arcFarAngle As Double =
		Math.PI / 2.0R

			Dim validArcPick As New PointD(
		5.0R * Math.Cos(Math.PI / 4.0R),
		3.0R + 5.0R * Math.Sin(Math.PI / 4.0R))

			For Each reverseSelection As Boolean In
		New Boolean() {False, True}

				configurations += 1

				AssertFinalLineArcRejected(
			$"E - Ambiguous {If(reverseSelection, "Arc/Line", "Line/Arc")}",
				New PointD(-2.0R, 0.0R),
				New PointD(3.9R, 0.0R),
				New PointD(3.0R, 0.0R),
			externalArcCenter,
			5.0R,
			junctionAngle,
			arcFarAngle,
			validArcPick,
			1.0R,
			reverseSelection,
			passed,
			failed)

			Next

			'==================================================
			' GROUP F
			' Invalid geometry and rejection integrity.
			'
			' 7 configurations / 14 assertions.
			'==================================================

			Dim validLineStart As New PointD(4.0R, 0.0R)
			Dim validLineEnd As New PointD(12.0R, 0.0R)
			Dim validLinePick As New PointD(8.0R, 0.0R)

			'--------------------------------------------------
			' F1 - Zero Fillet radius.
			'--------------------------------------------------

			configurations += 1

			AssertFinalLineArcRejected(
		"F1 - Zero Fillet radius",
		validLineStart,
		validLineEnd,
		validLinePick,
		externalArcCenter,
		5.0R,
		junctionAngle,
		arcFarAngle,
		validArcPick,
		0.0R,
		False,
		passed,
		failed)

			'--------------------------------------------------
			' F2 - Nonfinite Fillet radius.
			'--------------------------------------------------

			configurations += 1

			AssertFinalLineArcRejected(
		"F2 - NaN Fillet radius",
		validLineStart,
		validLineEnd,
		validLinePick,
		externalArcCenter,
		5.0R,
		junctionAngle,
		arcFarAngle,
		validArcPick,
		Double.NaN,
		True,
		passed,
		failed)

			'--------------------------------------------------
			' F3 - Degenerate original line.
			'--------------------------------------------------

			configurations += 1

			AssertFinalLineArcRejected(
		"F3 - Degenerate line",
		validLineStart,
		validLineStart,
		validLinePick,
		externalArcCenter,
		5.0R,
		junctionAngle,
		arcFarAngle,
		validArcPick,
		1.0R,
		False,
		passed,
		failed)

			'--------------------------------------------------
			' F4 - Full-circle arc representation.
			'--------------------------------------------------

			configurations += 1

			AssertFinalLineArcRejected(
		"F4 - Full-circle arc",
		validLineStart,
		validLineEnd,
		validLinePick,
		externalArcCenter,
		5.0R,
		0.0R,
		twoPi,
		validArcPick,
		1.0R,
		True,
		passed,
		failed)

			'--------------------------------------------------
			' F5 - Collapsed original arc.
			'--------------------------------------------------

			configurations += 1

			AssertFinalLineArcRejected(
		"F5 - Collapsed arc",
		validLineStart,
		validLineEnd,
		validLinePick,
		externalArcCenter,
		5.0R,
		junctionAngle,
		junctionAngle,
		validArcPick,
		1.0R,
		False,
		passed,
		failed)

			'--------------------------------------------------
			' F6 - Invalid graphical pick.
			'--------------------------------------------------

			configurations += 1

			AssertFinalLineArcRejected(
		"F6 - Invalid graphical pick",
		validLineStart,
		validLineEnd,
		New PointD(Double.NaN, 0.0R),
		externalArcCenter,
		5.0R,
		junctionAngle,
		arcFarAngle,
		validArcPick,
		1.0R,
		True,
		passed,
		failed)

			'--------------------------------------------------
			' F7 - No possible supporting tangency.
			'--------------------------------------------------

			configurations += 1

			AssertFinalLineArcRejected(
		"F7 - No geometric solution",
		New PointD(-10.0R, 0.0R),
		New PointD(10.0R, 0.0R),
		New PointD(5.0R, 0.0R),
		New PointD(0.0R, 20.0R),
		2.0R,
		0.0R,
		Math.PI,
		New PointD(0.0R, 22.0R),
		1.0R,
		False,
		passed,
		failed)

			'==================================================
			' GROUP G
			' Recovery following rejection.
			'
			' A valid construction must remain available.
			'
			' 1 configuration / 7 assertions.
			'==================================================

			configurations += 1

			AssertFinalLineArcAccepted(
		"G1 - Recovery following rejection",
		validLineStart,
		validLineEnd,
		validLinePick,
		externalArcCenter,
		5.0R,
		junctionDegrees,
		90.0R,
		45.0R,
		1.0R,
		externalLineTangent,
		externalArcTangent,
		externalCenter,
		True,
		True,
		True,
		False,
		False,
		True,
		0.0R,
		origin,
		passed,
		failed)

			'==================================================
			' Final regression summary.
			'==================================================

			System.Diagnostics.Debug.WriteLine(
		"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
		$"LINE/ARC FINAL CONFIGURATIONS: {configurations}")

			System.Diagnostics.Debug.WriteLine(
		$"LINE/ARC FINAL PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
		$"LINE/ARC FINAL FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
		$"LINE/ARC FINAL TOTAL: {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

		End Sub

		Private Shared Function TryGetArcArcFilletTangent(
	originalCenter As PointD,
	originalRadius As Double,
	filletCenter As PointD,
	filletRadius As Double,
	isInternal As Boolean,
	ByRef tangentPoint As PointD
) As Boolean

			tangentPoint = New PointD(0.0R, 0.0R)

			'==================================================
			' Validate original supporting geometry.
			'==================================================

			If Not IsValidFilletRadius(originalRadius) OrElse
	   Not IsValidFilletRadius(filletRadius) Then Return False

			Dim radialDirection As PointD

			If Not TryGetFilletLineDirection(
		originalCenter,
		filletCenter,
		radialDirection) Then Return False

			'==================================================
			' Determine the correct tangent point direction.
			'
			' When the Fillet circle contains the original
			' circle, the tangent point lies opposite the
			' direction between their centers.
			'==================================================

			Dim radialSign As Double =
		If(isInternal AndAlso
		   filletRadius > originalRadius,
		   -1.0R,
		   1.0R)

			Dim candidateTangent As New PointD(
		originalCenter.X +
			radialSign * originalRadius * radialDirection.X,
		originalCenter.Y +
			radialSign * originalRadius * radialDirection.Y)

			'==================================================
			' Reuse our existing circle tangency validation.
			'==================================================

			If Not IsValidFilletCircleTangency(
		originalCenter,
		originalRadius,
		filletCenter,
		filletRadius,
		candidateTangent,
		isInternal) Then Return False

			tangentPoint = candidateTangent

			Return True

		End Function


		Private Shared Function GetArcArcFilletCandidates(
	firstCenter As PointD,
	firstRadius As Double,
	secondCenter As PointD,
	secondRadius As Double,
	filletRadius As Double
) As List(Of (
	Center As PointD,
	FirstTangent As PointD,
	SecondTangent As PointD,
	FirstIsInternal As Boolean,
	SecondIsInternal As Boolean))

			Const angularTolerance As Double = 0.000000000001R

			Dim candidates As New List(Of (
		Center As PointD,
		FirstTangent As PointD,
		SecondTangent As PointD,
		FirstIsInternal As Boolean,
		SecondIsInternal As Boolean))

			'==================================================
			' Validate original supporting geometry.
			'==================================================

			If Not IsValidFilletPoint(firstCenter) OrElse
	   Not IsValidFilletPoint(secondCenter) Then

				Return candidates

			End If

			If Not IsValidFilletRadius(firstRadius) OrElse
	   Not IsValidFilletRadius(secondRadius) OrElse
	   Not IsValidFilletRadius(filletRadius) Then

				Return candidates

			End If

			'==================================================
			' Reject concentric supporting circles.
			'
			' Concentric offset circles either have no
			' intersection or infinitely many solutions.
			'==================================================

			Dim centerDirection As PointD

			If Not TryGetFilletLineDirection(
		firstCenter,
		secondCenter,
		centerDirection) Then

				Return candidates

			End If

			'==================================================
			' Evaluate external and internal tangency relative
			' to the first original supporting circle.
			'==================================================

			For Each firstInternal As Boolean In
		New Boolean() {False, True}

				Dim firstLocusRadius As Double =
			If(firstInternal,
			   Math.Abs(firstRadius - filletRadius),
			   firstRadius + filletRadius)

				' Equal-radius internal tangency would require
				' coincident supporting circles.

				If Not IsValidFilletRadius(
			firstLocusRadius) Then Continue For

				'==============================================
				' Evaluate external and internal tangency
				' relative to the second supporting circle.
				'==============================================

				For Each secondInternal As Boolean In
			New Boolean() {False, True}

					Dim secondLocusRadius As Double =
				If(secondInternal,
				   Math.Abs(secondRadius - filletRadius),
				   secondRadius + filletRadius)

					If Not IsValidFilletRadius(
				secondLocusRadius) Then Continue For

					'------------------------------------------
					' Intersect the two supporting offset
					' circles to establish possible centers.
					'------------------------------------------

					Dim intersections =
				GetSupportingCircleIntersections(
					firstCenter.X,
					firstCenter.Y,
					firstLocusRadius,
					secondCenter.X,
					secondCenter.Y,
					secondLocusRadius)

					For Each intersection In intersections

						Dim candidateCenter As New PointD(
					intersection.X,
					intersection.Y)

						If Not IsValidFilletPoint(
					candidateCenter) Then Continue For

						'--------------------------------------
						' Calculate and validate the first
						' original arc tangent point.
						'--------------------------------------

						Dim firstTangent As PointD

						If Not TryGetArcArcFilletTangent(
					firstCenter,
					firstRadius,
					candidateCenter,
					filletRadius,
					firstInternal,
					firstTangent) Then Continue For

						'--------------------------------------
						' Calculate and validate the second
						' original arc tangent point.
						'--------------------------------------

						Dim secondTangent As PointD

						If Not TryGetArcArcFilletTangent(
					secondCenter,
					secondRadius,
					candidateCenter,
					filletRadius,
					secondInternal,
					secondTangent) Then Continue For

						'--------------------------------------
						' Reject coincident tangent points.
						'
						' A valid Fillet must connect two
						' distinct tangent points.
						'--------------------------------------

						Dim chordX As Double =
					(secondTangent.X - firstTangent.X) /
					filletRadius

						Dim chordY As Double =
					(secondTangent.Y - firstTangent.Y) /
					filletRadius

						If Not IsValidFilletPoint(
					New PointD(chordX, chordY)) Then

							Continue For

						End If

						Dim normalizedChord As Double =
					Math.Sqrt(
						chordX * chordX +
						chordY * chordY)

						If normalizedChord <=
					angularTolerance Then Continue For

						'--------------------------------------
						' Preserve the valid geometric candidate.
						'
						' No graphical solution resolution is
						' performed at this stage.
						'--------------------------------------

						candidates.Add(
					(candidateCenter,
					 firstTangent,
					 secondTangent,
					 firstInternal,
					 secondInternal))

					Next

				Next

			Next

			Return candidates

		End Function


		Private Shared Sub AssertArcArcFilletCandidateExpected(
	candidates As List(Of (
		Center As PointD,
		FirstTangent As PointD,
		SecondTangent As PointD,
		FirstIsInternal As Boolean,
		SecondIsInternal As Boolean)),
	expectedCenter As PointD,
	firstOriginalCenter As PointD,
	secondOriginalCenter As PointD,
	firstRadialFactor As Double,
	secondRadialFactor As Double,
	firstInternal As Boolean,
	secondInternal As Boolean,
	description As String,
	ByRef passed As Integer,
	ByRef failed As Integer
)

			'==================================================
			' Independently establish expected tangent points
			' from the analytically calculated Fillet center.
			'==================================================

			Dim expectedFirstTangent As New PointD(
		firstOriginalCenter.X +
			firstRadialFactor *
			(expectedCenter.X - firstOriginalCenter.X),
		firstOriginalCenter.Y +
			firstRadialFactor *
			(expectedCenter.Y - firstOriginalCenter.Y))

			Dim expectedSecondTangent As New PointD(
		secondOriginalCenter.X +
			secondRadialFactor *
			(expectedCenter.X - secondOriginalCenter.X),
		secondOriginalCenter.Y +
			secondRadialFactor *
			(expectedCenter.Y - secondOriginalCenter.Y))

			Dim matches As Integer = 0

			For Each candidate In candidates

				If candidate.FirstIsInternal = firstInternal AndAlso
		   candidate.SecondIsInternal = secondInternal AndAlso
		   FilletTestPointsEqual(
			   candidate.Center,
			   expectedCenter) AndAlso
		   FilletTestPointsEqual(
			   candidate.FirstTangent,
			   expectedFirstTangent) AndAlso
		   FilletTestPointsEqual(
			   candidate.SecondTangent,
			   expectedSecondTangent) Then

					matches += 1

				End If

			Next

			AssertFilletRegression(
		matches = 1,
		description,
		passed,
		failed)

		End Sub


		Public Shared Sub TestFilletArcArcCandidates()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim firstCenter As New PointD(0.0R, 0.0R)

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			System.Diagnostics.Debug.WriteLine(
		"FILLET ARC/ARC - CANDIDATE CONSTRUCTION")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			'==================================================
			' CASE A
			' All four tangency combinations.
			'
			' First radius = 5
			' Second radius = 5
			' Fillet radius = 1
			' Center separation = 6
			'
			' Expected: eight distinct candidates.
			'==================================================

			Dim secondCenter As New PointD(6.0R, 0.0R)

			Dim candidates =
		GetArcArcFilletCandidates(
			firstCenter,
			5.0R,
			secondCenter,
			5.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 8,
		"A - Eight distinct candidates",
		passed,
		failed)

			For Each side As Double In
		New Double() {1.0R, -1.0R}

				'----------------------------------------------
				' External / External.
				'----------------------------------------------

				AssertArcArcFilletCandidateExpected(
			candidates,
			New PointD(
				3.0R,
				side * Math.Sqrt(27.0R)),
			firstCenter,
			secondCenter,
			5.0R / 6.0R,
			5.0R / 6.0R,
			False,
			False,
			"A - External/External",
			passed,
			failed)

				'----------------------------------------------
				' External / Internal.
				'----------------------------------------------

				AssertArcArcFilletCandidateExpected(
			candidates,
			New PointD(
				14.0R / 3.0R,
				side * Math.Sqrt(128.0R) / 3.0R),
			firstCenter,
			secondCenter,
			5.0R / 6.0R,
			5.0R / 4.0R,
			False,
			True,
			"A - External/Internal",
			passed,
			failed)

				'----------------------------------------------
				' Internal / External.
				'----------------------------------------------

				AssertArcArcFilletCandidateExpected(
			candidates,
			New PointD(
				4.0R / 3.0R,
				side * Math.Sqrt(128.0R) / 3.0R),
			firstCenter,
			secondCenter,
			5.0R / 4.0R,
			5.0R / 6.0R,
			True,
			False,
			"A - Internal/External",
			passed,
			failed)

				'----------------------------------------------
				' Internal / Internal.
				'----------------------------------------------

				AssertArcArcFilletCandidateExpected(
			candidates,
			New PointD(
				3.0R,
				side * Math.Sqrt(7.0R)),
			firstCenter,
			secondCenter,
			5.0R / 4.0R,
			5.0R / 4.0R,
			True,
			True,
			"A - Internal/Internal",
			passed,
			failed)

			Next

			'==================================================
			' CASE B
			' Fillet radius larger than both original radii.
			'
			' First radius = 2
			' Second radius = 3
			' Fillet radius = 5
			' Center separation = 4
			'
			' Expected: four distinct candidates.
			'==================================================

			secondCenter = New PointD(4.0R, 0.0R)

			candidates =
		GetArcArcFilletCandidates(
			firstCenter,
			2.0R,
			secondCenter,
			3.0R,
			5.0R)

			AssertFilletRegression(
		candidates.Count = 4,
		"B - Larger radius candidates",
		passed,
		failed)

			For Each side As Double In
		New Double() {1.0R, -1.0R}

				AssertArcArcFilletCandidateExpected(
			candidates,
			New PointD(
				1.0R / 8.0R,
				side * Math.Sqrt(3135.0R) / 8.0R),
			firstCenter,
			secondCenter,
			2.0R / 7.0R,
			3.0R / 8.0R,
			False,
			False,
			"B - External/External",
			passed,
			failed)

				AssertArcArcFilletCandidateExpected(
			candidates,
			New PointD(
				21.0R / 8.0R,
				side * Math.Sqrt(135.0R) / 8.0R),
			firstCenter,
			secondCenter,
			-2.0R / 3.0R,
			-3.0R / 2.0R,
			True,
			True,
			"B - Fillet contains both original circles",
			passed,
			failed)

			Next

			'==================================================
			' CASE C
			' Nested supporting circles.
			'
			' First radius = 2
			' Second radius = 7
			' Fillet radius = 4
			' Center separation = 4
			'
			' The Fillet may contain the smaller circle
			' while being contained by the larger circle.
			'
			' Expected: four distinct candidates.
			'==================================================

			candidates =
		GetArcArcFilletCandidates(
			firstCenter,
			2.0R,
			secondCenter,
			7.0R,
			4.0R)

			AssertFilletRegression(
		candidates.Count = 4,
		"C - Nested circle candidates",
		passed,
		failed)

			For Each side As Double In
		New Double() {1.0R, -1.0R}

				AssertArcArcFilletCandidateExpected(
			candidates,
			New PointD(
				43.0R / 8.0R,
				side * Math.Sqrt(455.0R) / 8.0R),
			firstCenter,
			secondCenter,
			2.0R / 6.0R,
			7.0R / 3.0R,
			False,
			True,
			"C - External/Internal",
			passed,
			failed)

				AssertArcArcFilletCandidateExpected(
			candidates,
			New PointD(
				11.0R / 8.0R,
				side * Math.Sqrt(135.0R) / 8.0R),
			firstCenter,
			secondCenter,
			-1.0R,
			7.0R / 3.0R,
			True,
			True,
			"C - Mixed internal radius relationship",
			passed,
			failed)

			Next

			'==================================================
			' CASE D
			' Tangent offset circles.
			'
			' Two distinct antipodal Fillet tangent points.
			' Expected: one candidate.
			'==================================================

			secondCenter = New PointD(6.0R, 0.0R)

			candidates =
		GetArcArcFilletCandidates(
			firstCenter,
			2.0R,
			secondCenter,
			2.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 1,
		"D - Single supporting intersection",
		passed,
		failed)

			AssertArcArcFilletCandidateExpected(
		candidates,
		New PointD(3.0R, 0.0R),
		firstCenter,
		secondCenter,
		2.0R / 3.0R,
		2.0R / 3.0R,
		False,
		False,
		"D - Antipodal tangent points",
		passed,
		failed)

			'==================================================
			' CASE E
			' Original supporting circles are tangent.
			'
			' Reject coincident Fillet tangent points while
			' preserving valid alternatives.
			'
			' Expected: two candidates.
			'==================================================

			secondCenter = New PointD(4.0R, 0.0R)

			candidates =
		GetArcArcFilletCandidates(
			firstCenter,
			2.0R,
			secondCenter,
			2.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 2,
		"E - Coincident tangent point rejection",
		passed,
		failed)

			For Each side As Double In
		New Double() {1.0R, -1.0R}

				AssertArcArcFilletCandidateExpected(
			candidates,
			New PointD(
				2.0R,
				side * Math.Sqrt(5.0R)),
			firstCenter,
			secondCenter,
			2.0R / 3.0R,
			2.0R / 3.0R,
			False,
			False,
			"E - Valid remaining candidate",
			passed,
			failed)

			Next

			'==================================================
			' CASE F
			' Equal original and Fillet radii.
			'
			' Coincident internal circles are not candidates.
			' External tangency remains valid.
			'==================================================

			candidates =
		GetArcArcFilletCandidates(
			firstCenter,
			2.0R,
			New PointD(3.0R, 0.0R),
			2.0R,
			2.0R)

			AssertFilletRegression(
		candidates.Count = 2,
		"F - Equal-radius candidates",
		passed,
		failed)

			Dim externalOnly As Boolean = True

			For Each candidate In candidates

				If candidate.FirstIsInternal OrElse
		   candidate.SecondIsInternal Then

					externalOnly = False

				End If

			Next

			AssertFilletRegression(
		externalOnly,
		"F - External tangency only",
		passed,
		failed)

			'==================================================
			' CASE G
			' No possible geometric construction.
			'==================================================

			candidates =
		GetArcArcFilletCandidates(
			firstCenter,
			2.0R,
			New PointD(10.0R, 0.0R),
			2.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 0,
		"G - No geometric solution",
		passed,
		failed)

			'==================================================
			' CASE H
			' Concentric and coincident circles.
			'==================================================

			candidates =
		GetArcArcFilletCandidates(
			firstCenter,
			5.0R,
			firstCenter,
			3.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 0,
		"H - Concentric circles",
		passed,
		failed)

			candidates =
		GetArcArcFilletCandidates(
			firstCenter,
			5.0R,
			firstCenter,
			5.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 0,
		"H - Coincident circles",
		passed,
		failed)

			'==================================================
			' CASE I
			' Invalid supporting geometry and radius values.
			'==================================================

			secondCenter = New PointD(6.0R, 0.0R)

			candidates =
		GetArcArcFilletCandidates(
			firstCenter,
			0.0R,
			secondCenter,
			5.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 0,
		"I - Invalid first radius",
		passed,
		failed)

			candidates =
		GetArcArcFilletCandidates(
			firstCenter,
			5.0R,
			secondCenter,
			-5.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 0,
		"I - Invalid second radius",
		passed,
		failed)

			candidates =
		GetArcArcFilletCandidates(
			firstCenter,
			5.0R,
			secondCenter,
			5.0R,
			Double.NaN)

			AssertFilletRegression(
		candidates.Count = 0,
		"I - Invalid Fillet radius",
		passed,
		failed)

			candidates =
		GetArcArcFilletCandidates(
			New PointD(Double.NaN, 0.0R),
			5.0R,
			secondCenter,
			5.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 0,
		"I - Invalid original center",
		passed,
		failed)

			'==================================================
			' CASE J
			' Translated and rotated original geometry with
			' reversed selection order.
			'
			' Transformation:
			'     X = 10 - OriginalY
			'     Y = 20 + OriginalX
			'==================================================

			Dim transformedFirstCenter As New PointD(
		10.0R,
		26.0R)

			Dim transformedSecondCenter As New PointD(
		10.0R,
		20.0R)

			candidates =
		GetArcArcFilletCandidates(
			transformedFirstCenter,
			5.0R,
			transformedSecondCenter,
			5.0R,
			1.0R)

			AssertFilletRegression(
		candidates.Count = 8,
		"J - Transformed candidate count",
		passed,
		failed)

			AssertArcArcFilletCandidateExpected(
		candidates,
		New PointD(
			10.0R - Math.Sqrt(128.0R) / 3.0R,
			20.0R + 14.0R / 3.0R),
		transformedFirstCenter,
		transformedSecondCenter,
		5.0R / 4.0R,
		5.0R / 6.0R,
		True,
		False,
		"J - Transformed and reversed candidate",
		passed,
		failed)

			'==================================================
			' Regression summary.
			'==================================================

			System.Diagnostics.Debug.WriteLine(
		"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
		$"ARC/ARC CANDIDATES PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
		$"ARC/ARC CANDIDATES FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
		$"ARC/ARC CANDIDATES TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

		End Sub

		Private Shared Function GetArcArcFilletPickedJunction(
	junctions As List(Of (X As Double, Y As Double)),
	arcCenter As PointD,
	pickAngle As Double
) As Integer

			Const tolerance As Double = 0.000000000001R

			Dim selectedIndex As Integer = -1
			Dim bestDistance As Double = Double.PositiveInfinity
			Dim ambiguous As Boolean = False

			'==================================================
			' Identify the original supporting intersection
			' indicated by the graphical arc pick.
			'
			' This selects an original junction, not a
			' preferred Fillet candidate.
			'==================================================

			For index As Integer = 0 To junctions.Count - 1

				Dim junctionAngle As Double =
			Math.Atan2(
				junctions(index).Y - arcCenter.Y,
				junctions(index).X - arcCenter.X)

				Dim distance As Double =
			Math.Abs(
				Math.Atan2(
					Math.Sin(pickAngle - junctionAngle),
					Math.Cos(pickAngle - junctionAngle)))

				' Reject a pick located directly at a junction.

				If distance <= tolerance Then Return -1

				If distance < bestDistance - tolerance Then

					selectedIndex = index
					bestDistance = distance
					ambiguous = False

				ElseIf Math.Abs(distance - bestDistance) <=
			tolerance Then

					ambiguous = True

				End If

			Next

			If ambiguous Then Return -1

			Return selectedIndex

		End Function


		Private Shared Function TryGetArcArcFilletRetainedDirection(
	arcStart As Double,
	arcEnd As Double,
	arcClockwise As Boolean,
	junctionAngle As Double,
	pickAngle As Double,
	ByRef retainedClockwise As Boolean
) As Boolean

			Const tolerance As Double = 0.000000000001R

			retainedClockwise = False

			Dim originalSweep As Double =
		GetDirectedArcSweep(
			arcStart,
			arcEnd,
			arcClockwise)

			Dim junctionPosition As Double =
		GetFilletMixedAngularTravel(
			arcStart,
			junctionAngle,
			arcClockwise)

			Dim pickPosition As Double =
		GetFilletMixedAngularTravel(
			arcStart,
			pickAngle,
			arcClockwise)

			'==================================================
			' Original junction lies on the finite arc.
			'
			' Use the original arc traversal to establish
			' which portion the operator selected.
			'==================================================

			If junctionPosition <= originalSweep + tolerance Then

				If Math.Abs(
			pickPosition - junctionPosition) <=
			tolerance Then Return False

				retainedClockwise =
			If(pickPosition > junctionPosition,
			   arcClockwise,
			   Not arcClockwise)

				Return True

			End If

			'==================================================
			' Original junction lies outside the finite arc.
			'
			' Identify the local angular side indicated by
			' the graphical pick.
			'==================================================

			Dim signedTravel As Double =
		Math.Atan2(
			Math.Sin(pickAngle - junctionAngle),
			Math.Cos(pickAngle - junctionAngle))

			If Math.Abs(signedTravel) <= tolerance Then
				Return False
			End If

			' Antipodal picks cannot identify a unique side.

			If Math.Abs(
		Math.Abs(signedTravel) - Math.PI) <=
		tolerance Then Return False

			retainedClockwise = signedTravel < 0.0R

			Return True

		End Function


		Private Shared Function IsArcArcFilletRetainedCandidate(
	junctions As List(Of (X As Double, Y As Double)),
	junctionIndex As Integer,
	arcCenter As PointD,
	pickAngle As Double,
	tangentAngle As Double,
	retainedAngle As Double,
	retainedClockwise As Boolean
) As Boolean

			Const tolerance As Double = 0.000000000001R

			'==================================================
			' Validate the proposed retained arc sweep.
			'==================================================

			Dim retainedSweep As Double =
		GetFilletMixedAngularTravel(
			tangentAngle,
			retainedAngle,
			retainedClockwise)

			If retainedSweep <= tolerance Then Return False

			'==================================================
			' Disconnected supporting circles.
			'
			' Require the graphical pick to identify the
			' retained portion of the proposed connection.
			'==================================================

			If junctions.Count = 0 Then

				Dim pickTravel As Double =
			GetFilletMixedAngularTravel(
				tangentAngle,
				pickAngle,
				retainedClockwise)

				Return pickTravel > tolerance AndAlso
			   pickTravel <= retainedSweep + tolerance

			End If

			'==================================================
			' Intersecting supporting circles.
			'
			' Evaluate the graphical pick and tangent relative
			' to the operator-selected original junction.
			'==================================================

			If junctionIndex < 0 OrElse
	   junctionIndex >= junctions.Count Then Return False

			Dim junctionAngle As Double =
		Math.Atan2(
			junctions(junctionIndex).Y - arcCenter.Y,
			junctions(junctionIndex).X - arcCenter.X)

			Dim junctionPickTravel As Double =
		GetFilletMixedAngularTravel(
			junctionAngle,
			pickAngle,
			retainedClockwise)

			Dim junctionTangentTravel As Double =
		GetFilletMixedAngularTravel(
			junctionAngle,
			tangentAngle,
			retainedClockwise)

			Dim junctionKeepTravel As Double =
		GetFilletMixedAngularTravel(
			junctionAngle,
			retainedAngle,
			retainedClockwise)

			If junctionPickTravel <= tolerance Then
				Return False
			End If

			If junctionPickTravel >
		junctionKeepTravel + tolerance Then Return False

			If junctionTangentTravel >=
		junctionKeepTravel - tolerance Then Return False

			'==================================================
			' Do not cross another original junction while
			' interpreting the selected pick or tangent point.
			'==================================================

			For index As Integer = 0 To junctions.Count - 1

				If index = junctionIndex Then Continue For

				Dim otherAngle As Double =
			Math.Atan2(
				junctions(index).Y - arcCenter.Y,
				junctions(index).X - arcCenter.X)

				Dim otherTravel As Double =
			GetFilletMixedAngularTravel(
				junctionAngle,
				otherAngle,
				retainedClockwise)

				If otherTravel > tolerance AndAlso
		   otherTravel <=
			   Math.Max(
				   junctionPickTravel,
				   junctionTangentTravel) +
			   tolerance Then

					Return False

				End If

			Next

			Return True

		End Function


		Private Shared Function TryGetArcArcFilletDirectedAngles(
	firstOriginalCenter As PointD,
	secondOriginalCenter As PointD,
	firstTangent As PointD,
	secondTangent As PointD,
	firstRetainedClockwise As Boolean,
	secondRetainedClockwise As Boolean,
	filletCenter As PointD,
	ByRef filletStartAngle As Double,
	ByRef filletEndAngle As Double,
	ByRef filletClockwise As Boolean
) As Boolean

			Const angularTolerance As Double = 0.000000000001R
			Const directionTolerance As Double = 0.000000001R
			Const twoPi As Double = 2.0R * Math.PI

			filletStartAngle = 0.0R
			filletEndAngle = 0.0R
			filletClockwise = False

			'==================================================
			' Calculate original arc radial directions.
			'==================================================

			Dim firstOriginalRadial As PointD
			Dim secondOriginalRadial As PointD

			If Not TryGetFilletLineDirection(
		firstOriginalCenter,
		firstTangent,
		firstOriginalRadial) Then Return False

			If Not TryGetFilletLineDirection(
		secondOriginalCenter,
		secondTangent,
		secondOriginalRadial) Then Return False

			'==================================================
			' Calculate Fillet radial directions.
			'==================================================

			Dim firstFilletRadial As PointD
			Dim secondFilletRadial As PointD

			If Not TryGetFilletLineDirection(
		filletCenter,
		firstTangent,
		firstFilletRadial) Then Return False

			If Not TryGetFilletLineDirection(
		filletCenter,
		secondTangent,
		secondFilletRadial) Then Return False

			'==================================================
			' Determine incoming traversal from the first arc.
			'
			' Incoming traversal is opposite the direction
			' extending toward the retained first arc endpoint.
			'==================================================

			Dim incoming As PointD =
		GetFilletMixedTangentDirection(
			firstOriginalRadial,
			Not firstRetainedClockwise)

			Dim outgoing As PointD =
		GetFilletMixedTangentDirection(
			secondOriginalRadial,
			secondRetainedClockwise)

			'==================================================
			' Establish Fillet traversal direction.
			'==================================================

			Dim firstCounterclockwise As PointD =
		GetFilletMixedTangentDirection(
			firstFilletRadial,
			False)

			Dim incomingDot As Double =
		incoming.X * firstCounterclockwise.X +
		incoming.Y * firstCounterclockwise.Y

			Dim incomingCross As Double =
		incoming.X * firstCounterclockwise.Y -
		incoming.Y * firstCounterclockwise.X

			If Math.Abs(Math.Abs(incomingDot) - 1.0R) >
		directionTolerance Then Return False

			If Math.Abs(incomingCross) >
		directionTolerance Then Return False

			Dim candidateClockwise As Boolean =
		incomingDot < 0.0R

			'==================================================
			' Validate outgoing directional tangency.
			'==================================================

			Dim filletOutgoing As PointD =
		GetFilletMixedTangentDirection(
			secondFilletRadial,
			candidateClockwise)

			Dim outgoingDot As Double =
		filletOutgoing.X * outgoing.X +
		filletOutgoing.Y * outgoing.Y

			Dim outgoingCross As Double =
		filletOutgoing.X * outgoing.Y -
		filletOutgoing.Y * outgoing.X

			If Math.Abs(outgoingDot - 1.0R) >
		directionTolerance Then Return False

			If Math.Abs(outgoingCross) >
		directionTolerance Then Return False

			'==================================================
			' Establish directed Fillet arc parameters.
			'==================================================

			Dim candidateStart As Double =
		Math.Atan2(
			firstFilletRadial.Y,
			firstFilletRadial.X)

			Dim secondTangentAngle As Double =
		Math.Atan2(
			secondFilletRadial.Y,
			secondFilletRadial.X)

			If candidateStart < 0.0R Then
				candidateStart += twoPi
			End If

			Dim candidateSweep As Double =
		GetFilletMixedAngularTravel(
			candidateStart,
			secondTangentAngle,
			candidateClockwise)

			If candidateSweep <= angularTolerance OrElse
	   candidateSweep >= twoPi - angularTolerance Then

				Return False

			End If

			'==================================================
			' Express the endpoint relative to the start angle.
			'==================================================

			Dim candidateEnd As Double =
		If(candidateClockwise,
		   candidateStart - candidateSweep,
		   candidateStart + candidateSweep)

			Dim verifiedSweep As Double =
		GetDirectedArcSweep(
			candidateStart,
			candidateEnd,
			candidateClockwise)

			If Double.IsNaN(verifiedSweep) OrElse
	   Double.IsInfinity(verifiedSweep) OrElse
	   verifiedSweep >= twoPi OrElse
	   Math.Abs(verifiedSweep - candidateSweep) >
		   angularTolerance Then

				Return False

			End If

			filletStartAngle = candidateStart
			filletEndAngle = candidateEnd
			filletClockwise = candidateClockwise

			Return True

		End Function


		Public Shared Function TryCalculateArcArcFillet(
	firstCenter As PointD,
	firstRadius As Double,
	firstStartAngle As Double,
	firstEndAngle As Double,
	firstClockwise As Boolean,
	firstPick As PointD,
	secondCenter As PointD,
	secondRadius As Double,
	secondStartAngle As Double,
	secondEndAngle As Double,
	secondClockwise As Boolean,
	secondPick As PointD,
	radius As Double,
	ByRef firstReplacementStartAngle As Double,
	ByRef firstReplacementEndAngle As Double,
	ByRef secondReplacementStartAngle As Double,
	ByRef secondReplacementEndAngle As Double,
	ByRef filletCenter As PointD,
	ByRef filletStartAngle As Double,
	ByRef filletEndAngle As Double,
	ByRef filletClockwise As Boolean
) As Boolean

			Const angularTolerance As Double = 0.000000000001R
			Const distanceTolerance As Double = 0.000000000001R
			Const twoPi As Double = 2.0R * Math.PI

			'==================================================
			' Initialize outputs to their original geometry.
			'==================================================

			firstReplacementStartAngle = firstStartAngle
			firstReplacementEndAngle = firstEndAngle

			secondReplacementStartAngle = secondStartAngle
			secondReplacementEndAngle = secondEndAngle

			filletCenter = New PointD(0.0R, 0.0R)
			filletStartAngle = 0.0R
			filletEndAngle = 0.0R
			filletClockwise = False

			'==================================================
			' Validate original geometry.
			'==================================================

			If Not IsValidFilletRadius(firstRadius) OrElse
	   Not IsValidFilletRadius(secondRadius) OrElse
	   Not IsValidFilletRadius(radius) Then Return False

			If Not IsValidFilletPoint(firstCenter) OrElse
	   Not IsValidFilletPoint(secondCenter) OrElse
	   Not IsValidFilletPoint(firstPick) OrElse
	   Not IsValidFilletPoint(secondPick) Then Return False

			Dim firstSweep As Double =
		GetDirectedArcSweep(
			firstStartAngle,
			firstEndAngle,
			firstClockwise)

			Dim secondSweep As Double =
		GetDirectedArcSweep(
			secondStartAngle,
			secondEndAngle,
			secondClockwise)

			If Double.IsNaN(firstSweep) OrElse
	   Double.IsInfinity(firstSweep) OrElse
	   firstSweep <= angularTolerance OrElse
	   firstSweep >= twoPi - angularTolerance Then

				Return False

			End If

			If Double.IsNaN(secondSweep) OrElse
	   Double.IsInfinity(secondSweep) OrElse
	   secondSweep <= angularTolerance OrElse
	   secondSweep >= twoPi - angularTolerance Then

				Return False

			End If

			'==================================================
			' Establish original center separation.
			'==================================================

			Dim centerDx As Double =
		secondCenter.X - firstCenter.X

			Dim centerDy As Double =
		secondCenter.Y - firstCenter.Y

			Dim centerDistance As Double =
		Math.Sqrt(
			centerDx * centerDx +
			centerDy * centerDy)

			If Double.IsNaN(centerDistance) OrElse
	   Double.IsInfinity(centerDistance) OrElse
	   centerDistance <= distanceTolerance Then

				Return False

			End If

			'==================================================
			' Establish actual graphical pick angles.
			'==================================================

			Dim firstPickAngle As Double
			Dim secondPickAngle As Double

			If Not TryGetFilletMixedPickAngle(
		firstCenter,
		firstStartAngle,
		firstEndAngle,
		firstClockwise,
		firstPick,
		firstPickAngle) Then Return False

			If Not TryGetFilletMixedPickAngle(
		secondCenter,
		secondStartAngle,
		secondEndAngle,
		secondClockwise,
		secondPick,
		secondPickAngle) Then Return False

			'==================================================
			' Establish original theoretical junctions.
			'==================================================

			Dim junctions =
		GetSupportingCircleIntersections(
			firstCenter.X,
			firstCenter.Y,
			firstRadius,
			secondCenter.X,
			secondCenter.Y,
			secondRadius)

			'==================================================
			' Prefer actual finite-geometry intersections.
			'==================================================

			junctions = GetFilletApplicableJunctions(
	junctions,
	Function(point As PointD) IsFilletJunctionOnFiniteArc(point, firstCenter, firstStartAngle, firstEndAngle, firstClockwise),
	Function(point As PointD) IsFilletJunctionOnFiniteArc(point, secondCenter, secondStartAngle, secondEndAngle, secondClockwise))

			' Do not confuse numerical intersection failure
			' with disconnected supporting geometry.

			If junctions.Count = 0 Then

				If centerDistance <= firstRadius + secondRadius AndAlso
		   centerDistance >=
			   Math.Abs(firstRadius - secondRadius) Then

					Return False

				End If

			End If

			'==================================================
			' Resolve the original junction from both picks.
			'==================================================

			Dim junctionIndex As Integer = -1

			Dim firstPickedClockwise As Boolean
			Dim secondPickedClockwise As Boolean

			If junctions.Count > 0 Then

				Dim firstJunctionIndex As Integer =
			GetArcArcFilletPickedJunction(
				junctions,
				firstCenter,
				firstPickAngle)

				Dim secondJunctionIndex As Integer =
			GetArcArcFilletPickedJunction(
				junctions,
				secondCenter,
				secondPickAngle)

				If firstJunctionIndex < 0 OrElse
		   secondJunctionIndex < 0 Then Return False

				' Both selections must indicate the same
				' original geometric junction.

				If firstJunctionIndex <>
			secondJunctionIndex Then Return False

				junctionIndex = firstJunctionIndex

				Dim firstJunctionAngle As Double =
			Math.Atan2(
				junctions(junctionIndex).Y - firstCenter.Y,
				junctions(junctionIndex).X - firstCenter.X)

				Dim secondJunctionAngle As Double =
			Math.Atan2(
				junctions(junctionIndex).Y - secondCenter.Y,
				junctions(junctionIndex).X - secondCenter.X)

				If Not TryGetArcArcFilletRetainedDirection(
			firstStartAngle,
			firstEndAngle,
			firstClockwise,
			firstJunctionAngle,
			firstPickAngle,
			firstPickedClockwise) Then Return False

				If Not TryGetArcArcFilletRetainedDirection(
			secondStartAngle,
			secondEndAngle,
			secondClockwise,
			secondJunctionAngle,
			secondPickAngle,
			secondPickedClockwise) Then Return False

			End If

			'==================================================
			' Generate all geometric Fillet candidates.
			'==================================================

			Dim candidates =
		GetArcArcFilletCandidates(
			firstCenter,
			firstRadius,
			secondCenter,
			secondRadius,
			radius)

			If candidates.Count = 0 Then Return False

			'==================================================
			' Store accepted geometry locally.
			'==================================================

			Dim solutionCount As Integer = 0

			Dim acceptedFirstStart As Double
			Dim acceptedFirstEnd As Double

			Dim acceptedSecondStart As Double
			Dim acceptedSecondEnd As Double

			Dim acceptedCenter As PointD
			Dim acceptedFilletStart As Double
			Dim acceptedFilletEnd As Double
			Dim acceptedFilletClockwise As Boolean

			'==================================================
			' Evaluate every geometric candidate.
			'==================================================

			For Each candidate In candidates

				Dim firstTangentAngle As Double =
			Math.Atan2(
				candidate.FirstTangent.Y - firstCenter.Y,
				candidate.FirstTangent.X - firstCenter.X)

				Dim secondTangentAngle As Double =
			Math.Atan2(
				candidate.SecondTangent.Y - secondCenter.Y,
				candidate.SecondTangent.X - secondCenter.X)

				'==============================================
				' Evaluate first arc endpoint connections.
				'==============================================

				For Each moveFirstStart As Boolean In
			New Boolean() {False, True}

					Dim firstRetainedAngle As Double =
				If(moveFirstStart,
				   firstEndAngle,
				   firstStartAngle)

					Dim firstRetainedClockwise As Boolean =
				If(moveFirstStart,
				   firstClockwise,
				   Not firstClockwise)

					If junctionIndex >= 0 AndAlso
			   firstRetainedClockwise <>
				   firstPickedClockwise Then

						Continue For

					End If

					If Not IsArcArcFilletRetainedCandidate(
				junctions,
				junctionIndex,
				firstCenter,
				firstPickAngle,
				firstTangentAngle,
				firstRetainedAngle,
				firstRetainedClockwise) Then Continue For

					'------------------------------------------
					' Calculate first replacement arc.
					'------------------------------------------

					Dim firstProposedAngle As Double

					If Not TryGetTrimExtendArcEndpointAngle(
				firstCenter.X,
				firstCenter.Y,
				firstRadius,
				firstStartAngle,
				firstEndAngle,
				firstClockwise,
				candidate.FirstTangent.X,
				candidate.FirstTangent.Y,
				moveFirstStart,
				firstProposedAngle) Then Continue For

					Dim proposedFirstStart As Double =
				If(moveFirstStart,
				   firstProposedAngle,
				   firstStartAngle)

					Dim proposedFirstEnd As Double =
				If(moveFirstStart,
				   firstEndAngle,
				   firstProposedAngle)

					'==========================================
					' Evaluate second arc endpoint connections.
					'==========================================

					For Each moveSecondStart As Boolean In
				New Boolean() {False, True}

						Dim secondRetainedAngle As Double =
					If(moveSecondStart,
					   secondEndAngle,
					   secondStartAngle)

						Dim secondRetainedClockwise As Boolean =
					If(moveSecondStart,
					   secondClockwise,
					   Not secondClockwise)

						If junctionIndex >= 0 AndAlso
				   secondRetainedClockwise <>
					   secondPickedClockwise Then

							Continue For

						End If

						If Not IsArcArcFilletRetainedCandidate(
					junctions,
					junctionIndex,
					secondCenter,
					secondPickAngle,
					secondTangentAngle,
					secondRetainedAngle,
					secondRetainedClockwise) Then Continue For

						'--------------------------------------
						' Calculate second replacement arc.
						'--------------------------------------

						Dim secondProposedAngle As Double

						If Not TryGetTrimExtendArcEndpointAngle(
					secondCenter.X,
					secondCenter.Y,
					secondRadius,
					secondStartAngle,
					secondEndAngle,
					secondClockwise,
					candidate.SecondTangent.X,
					candidate.SecondTangent.Y,
					moveSecondStart,
					secondProposedAngle) Then Continue For

						Dim proposedSecondStart As Double =
					If(moveSecondStart,
					   secondProposedAngle,
					   secondStartAngle)

						Dim proposedSecondEnd As Double =
					If(moveSecondStart,
					   secondEndAngle,
					   secondProposedAngle)

						'--------------------------------------
						' Calculate continuous Fillet traversal.
						'--------------------------------------

						Dim proposedFilletStart As Double
						Dim proposedFilletEnd As Double
						Dim proposedFilletClockwise As Boolean

						If Not TryGetArcArcFilletDirectedAngles(
					firstCenter,
					secondCenter,
					candidate.FirstTangent,
					candidate.SecondTangent,
					firstRetainedClockwise,
					secondRetainedClockwise,
					candidate.Center,
					proposedFilletStart,
					proposedFilletEnd,
					proposedFilletClockwise) Then Continue For

						'--------------------------------------
						' Reject multiple valid solutions.
						'
						' Do not rank candidates or choose a
						' preferred Fillet automatically.
						'--------------------------------------

						solutionCount += 1

						If solutionCount > 1 Then Return False

						acceptedFirstStart = proposedFirstStart
						acceptedFirstEnd = proposedFirstEnd

						acceptedSecondStart = proposedSecondStart
						acceptedSecondEnd = proposedSecondEnd

						acceptedCenter = candidate.Center

						acceptedFilletStart = proposedFilletStart
						acceptedFilletEnd = proposedFilletEnd
						acceptedFilletClockwise =
					proposedFilletClockwise

					Next

				Next

			Next

			'==================================================
			' Commit outputs only when one unique solution
			' has been established.
			'==================================================

			If solutionCount <> 1 Then Return False

			firstReplacementStartAngle = acceptedFirstStart
			firstReplacementEndAngle = acceptedFirstEnd

			secondReplacementStartAngle = acceptedSecondStart
			secondReplacementEndAngle = acceptedSecondEnd

			filletCenter = acceptedCenter
			filletStartAngle = acceptedFilletStart
			filletEndAngle = acceptedFilletEnd
			filletClockwise = acceptedFilletClockwise

			Return True

		End Function


		Public Shared Sub TestFilletArcArcCalculation()

			Const tolerance As Double = 0.000000001R
			Const radians As Double = Math.PI / 180.0R

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim firstCenter As New PointD(0.0R, 0.0R)
			Dim secondCenter As New PointD(6.0R, 0.0R)

			Dim firstJunctionAngle As Double =
		Math.Atan2(4.0R, 3.0R)

			Dim secondJunctionAngle As Double =
		Math.Atan2(4.0R, -3.0R)

			Dim expectedCenter As New PointD(
		3.0R,
		Math.Sqrt(27.0R))

			Dim expectedFirstTangent As New PointD(
		2.5R,
		5.0R * Math.Sqrt(3.0R) / 2.0R)

			Dim expectedSecondTangent As New PointD(
		3.5R,
		5.0R * Math.Sqrt(3.0R) / 2.0R)

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			System.Diagnostics.Debug.WriteLine(
		"FILLET ARC/ARC - GEOMETRIC CALCULATION")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			'==================================================
			' GROUP A
			' All four Trim/Extend combinations.
			' Both selection orders.
			'
			' Eight configurations / 32 assertions.
			'==================================================

			For Each firstExtend As Boolean In
		New Boolean() {False, True}

				For Each secondExtend As Boolean In
			New Boolean() {False, True}

					Dim firstStart As Double =
				If(firstExtend,
				   65.0R * radians,
				   firstJunctionAngle)

					Dim firstEnd As Double =
				90.0R * radians

					Dim secondStart As Double =
				90.0R * radians

					Dim secondEnd As Double =
				If(secondExtend,
				   115.0R * radians,
				   secondJunctionAngle)

					Dim firstPick As PointD =
				PointOnCircleD(
					firstCenter,
					5.0R,
					If(firstExtend,
					   75.0R,
					   55.0R) * radians)

					Dim secondPick As PointD =
				PointOnCircleD(
					secondCenter,
					5.0R,
					If(secondExtend,
					   100.0R,
					   125.0R) * radians)

					For Each reversed As Boolean In
				New Boolean() {False, True}

						Dim description As String =
					$"{If(firstExtend, "Extend", "Trim")}/" &
					$"{If(secondExtend, "Extend", "Trim")} - " &
					$"{If(reversed, "Selection 2/1", "Selection 1/2")}"

						Dim replacementFirstStart As Double
						Dim replacementFirstEnd As Double

						Dim replacementSecondStart As Double
						Dim replacementSecondEnd As Double

						Dim center As PointD
						Dim filletStart As Double
						Dim filletEnd As Double
						Dim clockwise As Boolean

						Dim result As Boolean

						If reversed Then

							result =
						TryCalculateArcArcFillet(
							secondCenter,
							5.0R,
							secondStart,
							secondEnd,
							False,
							secondPick,
							firstCenter,
							5.0R,
							firstStart,
							firstEnd,
							False,
							firstPick,
							1.0R,
							replacementSecondStart,
							replacementSecondEnd,
							replacementFirstStart,
							replacementFirstEnd,
							center,
							filletStart,
							filletEnd,
							clockwise)

						Else

							result =
						TryCalculateArcArcFillet(
							firstCenter,
							5.0R,
							firstStart,
							firstEnd,
							False,
							firstPick,
							secondCenter,
							5.0R,
							secondStart,
							secondEnd,
							False,
							secondPick,
							1.0R,
							replacementFirstStart,
							replacementFirstEnd,
							replacementSecondStart,
							replacementSecondEnd,
							center,
							filletStart,
							filletEnd,
							clockwise)

						End If

						AssertFilletRegression(
					result,
					description & " - Construction accepted",
					passed,
					failed)

						If Not result Then Continue For

						'--------------------------------------
						' Validate replacement arc endpoints.
						'--------------------------------------

						AssertFilletRegression(
					FilletTestAnglesEqual(
						replacementFirstStart,
						60.0R * radians) AndAlso
					replacementFirstEnd = firstEnd AndAlso
					replacementSecondStart = secondStart AndAlso
					FilletTestAnglesEqual(
						replacementSecondEnd,
						120.0R * radians),
					description & " - Replacement arcs",
					passed,
					failed)

						'--------------------------------------
						' Validate independently calculated
						' Fillet center.
						'--------------------------------------

						AssertFilletRegression(
					FilletTestPointsEqual(
						center,
						expectedCenter),
					description & " - Fillet center",
					passed,
					failed)

						'--------------------------------------
						' Validate continuity, direction,
						' and the expected 60-degree sweep.
						'--------------------------------------

						AssertFilletRegression(
					FilletTestPointsEqual(
						PointOnCircleD(
							center,
							1.0R,
							filletStart),
						If(reversed,
						   expectedSecondTangent,
						   expectedFirstTangent)) AndAlso
					FilletTestPointsEqual(
						PointOnCircleD(
							center,
							1.0R,
							filletEnd),
						If(reversed,
						   expectedFirstTangent,
						   expectedSecondTangent)) AndAlso
					clockwise = reversed AndAlso
					Math.Abs(
						GetDirectedArcSweep(
							filletStart,
							filletEnd,
							clockwise) -
						60.0R * radians) <= tolerance,
					description & " - Directed continuity",
					passed,
					failed)

					Next

				Next

			Next

			'==================================================
			' GROUP B
			' Disconnected supporting circles.
			'
			' One unique semicircular connection.
			'==================================================

			Dim firstReplacementStart As Double
			Dim firstReplacementEnd As Double

			Dim secondReplacementStart As Double
			Dim secondReplacementEnd As Double

			Dim newCenter As PointD
			Dim newStart As Double
			Dim newEnd As Double
			Dim newClockwise As Boolean

			Dim accepted As Boolean =
		TryCalculateArcArcFillet(
			firstCenter,
			2.0R,
			0.0R,
			Math.PI / 2.0R,
			False,
			PointOnCircleD(
				firstCenter,
				2.0R,
				Math.PI / 4.0R),
			secondCenter,
			2.0R,
			Math.PI / 2.0R,
			Math.PI,
			False,
			PointOnCircleD(
				secondCenter,
				2.0R,
				135.0R * radians),
			1.0R,
			firstReplacementStart,
			firstReplacementEnd,
			secondReplacementStart,
			secondReplacementEnd,
			newCenter,
			newStart,
			newEnd,
			newClockwise)

			AssertFilletRegression(
		accepted AndAlso
		FilletTestAnglesEqual(
			firstReplacementStart,
			0.0R) AndAlso
		FilletTestAnglesEqual(
			firstReplacementEnd,
			Math.PI / 2.0R) AndAlso
		FilletTestAnglesEqual(
			secondReplacementStart,
			Math.PI / 2.0R) AndAlso
		FilletTestAnglesEqual(
			secondReplacementEnd,
			Math.PI) AndAlso
		FilletTestPointsEqual(
			newCenter,
			New PointD(3.0R, 0.0R)) AndAlso
		FilletTestPointsEqual(
			PointOnCircleD(newCenter, 1.0R, newStart),
			New PointD(2.0R, 0.0R)) AndAlso
		FilletTestPointsEqual(
			PointOnCircleD(newCenter, 1.0R, newEnd),
			New PointD(4.0R, 0.0R)) AndAlso
		Not newClockwise AndAlso
		Math.Abs(
			GetDirectedArcSweep(
				newStart,
				newEnd,
				newClockwise) -
			Math.PI) <= tolerance,
		"B - Disconnected semicircular connection",
		passed,
		failed)

			'==================================================
			' GROUP C
			' Disconnected circles with ambiguous retained
			' endpoint combinations.
			'==================================================

			Dim rejected As Boolean =
		TryCalculateArcArcFillet(
			firstCenter,
			2.0R,
			Math.PI / 2.0R,
			1.5R * Math.PI,
			False,
			New PointD(-2.0R, 0.0R),
			secondCenter,
			2.0R,
			-Math.PI / 2.0R,
			Math.PI / 2.0R,
			False,
			New PointD(8.0R, 0.0R),
			1.0R,
			firstReplacementStart,
			firstReplacementEnd,
			secondReplacementStart,
			secondReplacementEnd,
			newCenter,
			newStart,
			newEnd,
			newClockwise)

			AssertFilletRegression(
		Not rejected,
		"C - Ambiguous endpoint connection rejected",
		passed,
		failed)

			AssertFilletRegression(
		firstReplacementStart = Math.PI / 2.0R AndAlso
		firstReplacementEnd = 1.5R * Math.PI AndAlso
		secondReplacementStart = -Math.PI / 2.0R AndAlso
		secondReplacementEnd = Math.PI / 2.0R AndAlso
		FilletTestPointsEqual(
			newCenter,
			New PointD(0.0R, 0.0R),
			0.0R) AndAlso
		newStart = 0.0R AndAlso
		newEnd = 0.0R AndAlso
		Not newClockwise,
		"C - Rejection integrity",
		passed,
		failed)

			'==================================================
			' GROUP D
			' Graphical picks identify different original
			' theoretical junctions.
			'==================================================

			rejected =
		TryCalculateArcArcFillet(
			firstCenter,
			5.0R,
			firstJunctionAngle,
			Math.PI / 2.0R,
			False,
			PointOnCircleD(
				firstCenter,
				5.0R,
				75.0R * radians),
			secondCenter,
			5.0R,
			225.0R * radians,
			270.0R * radians,
			False,
			PointOnCircleD(
				secondCenter,
				5.0R,
				240.0R * radians),
			1.0R,
			firstReplacementStart,
			firstReplacementEnd,
			secondReplacementStart,
			secondReplacementEnd,
			newCenter,
			newStart,
			newEnd,
			newClockwise)

			AssertFilletRegression(
		Not rejected,
		"D - Conflicting graphical junctions rejected",
		passed,
		failed)

			'==================================================
			' Regression summary.
			'==================================================

			System.Diagnostics.Debug.WriteLine(
		"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
		$"ARC/ARC CALCULATION PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
		$"ARC/ARC CALCULATION FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
		$"ARC/ARC CALCULATION TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

		End Sub

		Private Shared Sub AssertFinalArcArcAccepted(
	description As String,
	firstRadius As Double,
	secondRadius As Double,
	centerSeparation As Double,
	firstStartDegrees As Double,
	firstEndDegrees As Double,
	firstPickDegrees As Double,
	secondStartDegrees As Double,
	secondEndDegrees As Double,
	secondPickDegrees As Double,
	filletRadius As Double,
	expectedCenter As PointD,
	firstRadialFactor As Double,
	secondRadialFactor As Double,
	moveFirstStart As Boolean,
	moveSecondStart As Boolean,
	expectedClockwise As Boolean,
	reverseFirst As Boolean,
	reverseSecond As Boolean,
	reverseSelection As Boolean,
	rotationDegrees As Double,
	translation As PointD,
	ByRef passed As Integer,
	ByRef failed As Integer
)

			Const tolerance As Double = 0.000000001R
			Const radians As Double = Math.PI / 180.0R
			Const twoPi As Double = 2.0R * Math.PI

			Dim normalizeAngle As Func(Of Double, Double) =
		Function(angle As Double)

			Dim normalized As Double =
				angle Mod twoPi

			If normalized < 0.0R Then
				normalized += twoPi
			End If

			Return normalized

		End Function

			'==================================================
			' Establish original supporting circle centers.
			'==================================================

			Dim firstCenter As New PointD(0.0R, 0.0R)

			Dim secondCenter As New PointD(
		centerSeparation,
		0.0R)

			'==================================================
			' Independently calculate expected tangent points.
			'==================================================

			Dim expectedFirstTangent As New PointD(
		firstCenter.X +
			firstRadialFactor *
			(expectedCenter.X - firstCenter.X),
		firstCenter.Y +
			firstRadialFactor *
			(expectedCenter.Y - firstCenter.Y))

			Dim expectedSecondTangent As New PointD(
		secondCenter.X +
			secondRadialFactor *
			(expectedCenter.X - secondCenter.X),
		secondCenter.Y +
			secondRadialFactor *
			(expectedCenter.Y - secondCenter.Y))

			'==================================================
			' Calculate independently expected replacement
			' arc endpoint angles.
			'==================================================

			Dim firstTangentAngle As Double =
		Math.Atan2(
			expectedFirstTangent.Y - firstCenter.Y,
			expectedFirstTangent.X - firstCenter.X)

			Dim secondTangentAngle As Double =
		Math.Atan2(
			expectedSecondTangent.Y - secondCenter.Y,
			expectedSecondTangent.X - secondCenter.X)

			Dim firstStart As Double =
		firstStartDegrees * radians

			Dim firstEnd As Double =
		firstEndDegrees * radians

			Dim secondStart As Double =
		secondStartDegrees * radians

			Dim secondEnd As Double =
		secondEndDegrees * radians

			Dim expectedFirstStart As Double =
		If(moveFirstStart,
		   firstTangentAngle,
		   firstStart)

			Dim expectedFirstEnd As Double =
		If(moveFirstStart,
		   firstEnd,
		   firstTangentAngle)

			Dim expectedSecondStart As Double =
		If(moveSecondStart,
		   secondTangentAngle,
		   secondStart)

			Dim expectedSecondEnd As Double =
		If(moveSecondStart,
		   secondEnd,
		   secondTangentAngle)

			'==================================================
			' Independently calculate the expected Fillet sweep.
			'==================================================

			Dim expectedFilletStart As Double =
		Math.Atan2(
			expectedFirstTangent.Y - expectedCenter.Y,
			expectedFirstTangent.X - expectedCenter.X)

			Dim expectedFilletEnd As Double =
		Math.Atan2(
			expectedSecondTangent.Y - expectedCenter.Y,
			expectedSecondTangent.X - expectedCenter.X)

			Dim expectedFilletSweep As Double =
		normalizeAngle(
			If(expectedClockwise,
			   expectedFilletStart - expectedFilletEnd,
			   expectedFilletEnd - expectedFilletStart))

			'==================================================
			' Establish original graphical pick locations.
			'==================================================

			Dim firstPickRadians As Double =
		firstPickDegrees * radians

			Dim secondPickRadians As Double =
		secondPickDegrees * radians

			Dim firstPick As New PointD(
		firstCenter.X +
			firstRadius * Math.Cos(firstPickRadians),
		firstCenter.Y +
			firstRadius * Math.Sin(firstPickRadians))

			Dim secondPick As New PointD(
		secondCenter.X +
			secondRadius * Math.Cos(secondPickRadians),
		secondCenter.Y +
			secondRadius * Math.Sin(secondPickRadians))

			'==================================================
			' Transform original geometry.
			'==================================================

			Dim rotation As Double =
		rotationDegrees * radians

			firstCenter =
		TransformFilletTestPoint(
			firstCenter,
			rotation,
			translation)

			secondCenter =
		TransformFilletTestPoint(
			secondCenter,
			rotation,
			translation)

			firstPick =
		TransformFilletTestPoint(
			firstPick,
			rotation,
			translation)

			secondPick =
		TransformFilletTestPoint(
			secondPick,
			rotation,
			translation)

			firstStart =
		normalizeAngle(firstStart + rotation)

			firstEnd =
		normalizeAngle(firstEnd + rotation)

			secondStart =
		normalizeAngle(secondStart + rotation)

			secondEnd =
		normalizeAngle(secondEnd + rotation)

			'==================================================
			' Transform expected geometry.
			'==================================================

			expectedCenter =
		TransformFilletTestPoint(
			expectedCenter,
			rotation,
			translation)

			expectedFirstTangent =
		TransformFilletTestPoint(
			expectedFirstTangent,
			rotation,
			translation)

			expectedSecondTangent =
		TransformFilletTestPoint(
			expectedSecondTangent,
			rotation,
			translation)

			expectedFirstStart =
		normalizeAngle(expectedFirstStart + rotation)

			expectedFirstEnd =
		normalizeAngle(expectedFirstEnd + rotation)

			expectedSecondStart =
		normalizeAngle(expectedSecondStart + rotation)

			expectedSecondEnd =
		normalizeAngle(expectedSecondEnd + rotation)

			'==================================================
			' Reverse original first arc orientation.
			'==================================================

			If reverseFirst Then

				Dim temporaryAngle As Double =
			firstStart

				firstStart = firstEnd
				firstEnd = temporaryAngle

				temporaryAngle = expectedFirstStart
				expectedFirstStart = expectedFirstEnd
				expectedFirstEnd = temporaryAngle

				moveFirstStart = Not moveFirstStart

			End If

			'==================================================
			' Reverse original second arc orientation.
			'==================================================

			If reverseSecond Then

				Dim temporaryAngle As Double =
			secondStart

				secondStart = secondEnd
				secondEnd = temporaryAngle

				temporaryAngle = expectedSecondStart
				expectedSecondStart = expectedSecondEnd
				expectedSecondEnd = temporaryAngle

				moveSecondStart = Not moveSecondStart

			End If

			'==================================================
			' Establish expected replacement arc sweeps.
			'==================================================

			Dim expectedFirstSweep As Double =
		normalizeAngle(
			If(reverseFirst,
			   expectedFirstStart - expectedFirstEnd,
			   expectedFirstEnd - expectedFirstStart))

			Dim expectedSecondSweep As Double =
		normalizeAngle(
			If(reverseSecond,
			   expectedSecondStart - expectedSecondEnd,
			   expectedSecondEnd - expectedSecondStart))

			'==================================================
			' Declare calculation outputs.
			'==================================================

			Dim replacementFirstStart As Double
			Dim replacementFirstEnd As Double

			Dim replacementSecondStart As Double
			Dim replacementSecondEnd As Double

			Dim center As PointD
			Dim filletStart As Double
			Dim filletEnd As Double
			Dim clockwise As Boolean

			Dim result As Boolean

			'==================================================
			' Execute requested selection order.
			'==================================================

			If reverseSelection Then

				result =
			TryCalculateArcArcFillet(
				secondCenter,
				secondRadius,
				secondStart,
				secondEnd,
				reverseSecond,
				secondPick,
				firstCenter,
				firstRadius,
				firstStart,
				firstEnd,
				reverseFirst,
				firstPick,
				filletRadius,
				replacementSecondStart,
				replacementSecondEnd,
				replacementFirstStart,
				replacementFirstEnd,
				center,
				filletStart,
				filletEnd,
				clockwise)

			Else

				result =
			TryCalculateArcArcFillet(
				firstCenter,
				firstRadius,
				firstStart,
				firstEnd,
				reverseFirst,
				firstPick,
				secondCenter,
				secondRadius,
				secondStart,
				secondEnd,
				reverseSecond,
				secondPick,
				filletRadius,
				replacementFirstStart,
				replacementFirstEnd,
				replacementSecondStart,
				replacementSecondEnd,
				center,
				filletStart,
				filletEnd,
				clockwise)

			End If

			'==================================================
			' 1. Construction accepted.
			'==================================================

			AssertFilletRegression(
		result,
		description & " - Construction accepted",
		passed,
		failed)

			If Not result Then Return

			'==================================================
			' 2. First replacement arc.
			'
			' Validate endpoints, directed sweep, and exact
			' preservation of the unchanged endpoint.
			'==================================================

			Dim actualFirstSweep As Double =
		GetDirectedArcSweep(
			replacementFirstStart,
			replacementFirstEnd,
			reverseFirst)

			AssertFilletRegression(
		FilletTestAnglesEqual(
			replacementFirstStart,
			expectedFirstStart,
			tolerance) AndAlso
		FilletTestAnglesEqual(
			replacementFirstEnd,
			expectedFirstEnd,
			tolerance) AndAlso
		Math.Abs(
			actualFirstSweep -
			expectedFirstSweep) <= tolerance AndAlso
		If(moveFirstStart,
		   replacementFirstEnd = firstEnd,
		   replacementFirstStart = firstStart),
		description & " - First replacement arc",
		passed,
		failed)

			'==================================================
			' 3. Second replacement arc.
			'==================================================

			Dim actualSecondSweep As Double =
		GetDirectedArcSweep(
			replacementSecondStart,
			replacementSecondEnd,
			reverseSecond)

			AssertFilletRegression(
		FilletTestAnglesEqual(
			replacementSecondStart,
			expectedSecondStart,
			tolerance) AndAlso
		FilletTestAnglesEqual(
			replacementSecondEnd,
			expectedSecondEnd,
			tolerance) AndAlso
		Math.Abs(
			actualSecondSweep -
			expectedSecondSweep) <= tolerance AndAlso
		If(moveSecondStart,
		   replacementSecondEnd = secondEnd,
		   replacementSecondStart = secondStart),
		description & " - Second replacement arc",
		passed,
		failed)

			'==================================================
			' 4. Independently expected Fillet center.
			'==================================================

			AssertFilletRegression(
		FilletTestPointsEqual(
			center,
			expectedCenter,
			tolerance),
		description & " - Fillet center",
		passed,
		failed)

			'==================================================
			' 5. Independently reconstruct Fillet endpoints.
			'==================================================

			Dim actualFilletStart As New PointD(
		center.X +
			filletRadius * Math.Cos(filletStart),
		center.Y +
			filletRadius * Math.Sin(filletStart))

			Dim actualFilletEnd As New PointD(
		center.X +
			filletRadius * Math.Cos(filletEnd),
		center.Y +
			filletRadius * Math.Sin(filletEnd))

			AssertFilletRegression(
		FilletTestPointsEqual(
			actualFilletStart,
			If(reverseSelection,
			   expectedSecondTangent,
			   expectedFirstTangent),
			tolerance) AndAlso
		FilletTestPointsEqual(
			actualFilletEnd,
			If(reverseSelection,
			   expectedFirstTangent,
			   expectedSecondTangent),
			tolerance),
		description & " - Fillet continuity",
		passed,
		failed)

			'==================================================
			' 6. Fillet direction and directed sweep.
			'==================================================

			Dim actualFilletSweep As Double =
		GetDirectedArcSweep(
			filletStart,
			filletEnd,
			clockwise)

			Dim expectedDirection As Boolean =
		If(reverseSelection,
		   Not expectedClockwise,
		   expectedClockwise)

			AssertFilletRegression(
		clockwise = expectedDirection AndAlso
		Math.Abs(
			actualFilletSweep -
			expectedFilletSweep) <= tolerance,
		description & " - Fillet direction and sweep",
		passed,
		failed)

		End Sub


		Private Shared Sub AssertFinalArcArcRejected(
	description As String,
	firstCenter As PointD,
	firstRadius As Double,
	firstStart As Double,
	firstEnd As Double,
	firstPick As PointD,
	secondCenter As PointD,
	secondRadius As Double,
	secondStart As Double,
	secondEnd As Double,
	secondPick As PointD,
	filletRadius As Double,
	ByRef passed As Integer,
	ByRef failed As Integer
)

			'==================================================
			' Initialize outputs with unrelated values.
			'==================================================

			Dim replacementFirstStart As Double = 1.234R
			Dim replacementFirstEnd As Double = 2.345R

			Dim replacementSecondStart As Double = 3.456R
			Dim replacementSecondEnd As Double = 4.567R

			Dim center As New PointD(111.0R, 222.0R)

			Dim filletStart As Double = 5.678R
			Dim filletEnd As Double = 6.789R
			Dim clockwise As Boolean = True

			Dim result As Boolean =
		TryCalculateArcArcFillet(
			firstCenter,
			firstRadius,
			firstStart,
			firstEnd,
			False,
			firstPick,
			secondCenter,
			secondRadius,
			secondStart,
			secondEnd,
			False,
			secondPick,
			filletRadius,
			replacementFirstStart,
			replacementFirstEnd,
			replacementSecondStart,
			replacementSecondEnd,
			center,
			filletStart,
			filletEnd,
			clockwise)

			AssertFilletRegression(
		Not result,
		description & " - Construction rejected",
		passed,
		failed)

			AssertFilletRegression(
		replacementFirstStart.Equals(firstStart) AndAlso
		replacementFirstEnd.Equals(firstEnd) AndAlso
		replacementSecondStart.Equals(secondStart) AndAlso
		replacementSecondEnd.Equals(secondEnd) AndAlso
		FilletTestPointsEqual(
			center,
			New PointD(0.0R, 0.0R),
			0.0R) AndAlso
		filletStart = 0.0R AndAlso
		filletEnd = 0.0R AndAlso
		Not clockwise,
		description & " - Rejection integrity",
		passed,
		failed)

		End Sub


		Public Shared Sub TestFilletArcArcFinalRegression()

			Const radians As Double = Math.PI / 180.0R

			Dim passed As Integer = 0
			Dim failed As Integer = 0
			Dim configurations As Integer = 0

			Dim origin As New PointD(0.0R, 0.0R)

			Dim firstJunctionDegrees As Double =
		Math.Atan2(4.0R, 3.0R) / radians

			Dim secondJunctionDegrees As Double =
		180.0R - firstJunctionDegrees

			Dim rotations As Double() = {
		0.0R,
		90.0R,
		30.0R,
		315.0R
	}

			Dim translations As PointD() = {
		origin,
		New PointD(25.0R, 50.0R),
		New PointD(-100.0R, 200.0R),
		New PointD(100.0R, -200.0R)
	}

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			System.Diagnostics.Debug.WriteLine(
		"FILLET ARC/ARC - FINAL REGRESSION")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			'==================================================
			' GROUPS A THROUGH F
			'
			' Four orientation/selection/transform variants
			' for each analytically established construction.
			'==================================================

			For index As Integer = 0 To 3

				Dim reverseFirst As Boolean =
			index = 1 OrElse index = 3

				Dim reverseSecond As Boolean =
			index = 2 OrElse index = 3

				Dim reverseSelection As Boolean =
			index = 1 OrElse index = 3

				Dim rotation As Double =
			rotations(index)

				Dim translation As PointD =
			translations(index)

				'==============================================
				' GROUP A - External / External.
				'
				' Both original radii = 5.
				' Fillet radius = 1.
				'
				' Both original arcs trim.
				'==============================================

				configurations += 1

				AssertFinalArcArcAccepted(
			$"A.{index + 1} - External/External",
			5.0R,
			5.0R,
			6.0R,
			firstJunctionDegrees,
			90.0R,
			55.0R,
			90.0R,
			secondJunctionDegrees,
			125.0R,
			1.0R,
			New PointD(
				3.0R,
				Math.Sqrt(27.0R)),
			5.0R / 6.0R,
			5.0R / 6.0R,
			True,
			False,
			False,
			reverseFirst,
			reverseSecond,
			reverseSelection,
			rotation,
			translation,
			passed,
			failed)

				'==============================================
				' GROUP B - External / Internal.
				'
				' Expected center:
				' (14/3, SQRT(128)/3)
				'==============================================

				configurations += 1

				AssertFinalArcArcAccepted(
			$"B.{index + 1} - External/Internal",
			5.0R,
			5.0R,
			6.0R,
			0.0R,
			firstJunctionDegrees,
			45.0R,
			90.0R,
			secondJunctionDegrees,
			120.0R,
			1.0R,
			New PointD(
				14.0R / 3.0R,
				Math.Sqrt(128.0R) / 3.0R),
			5.0R / 6.0R,
			5.0R / 4.0R,
			False,
			False,
			True,
			reverseFirst,
			reverseSecond,
			reverseSelection,
			rotation,
			translation,
			passed,
			failed)

				'==============================================
				' GROUP C - Internal / External.
				'
				' Expected center:
				' (4/3, SQRT(128)/3)
				'==============================================

				configurations += 1

				AssertFinalArcArcAccepted(
			$"C.{index + 1} - Internal/External",
			5.0R,
			5.0R,
			6.0R,
			firstJunctionDegrees,
			90.0R,
			60.0R,
			secondJunctionDegrees,
			180.0R,
			135.0R,
			1.0R,
			New PointD(
				4.0R / 3.0R,
				Math.Sqrt(128.0R) / 3.0R),
			5.0R / 4.0R,
			5.0R / 6.0R,
			True,
			True,
			True,
			reverseFirst,
			reverseSecond,
			reverseSelection,
			rotation,
			translation,
			passed,
			failed)

				'==============================================
				' GROUP D - Internal / Internal.
				'
				' Both original circles contain the Fillet.
				'
				' Expected center:
				' (3, SQRT(7))
				'==============================================

				configurations += 1

				AssertFinalArcArcAccepted(
			$"D.{index + 1} - Internal/Internal",
			5.0R,
			5.0R,
			6.0R,
			0.0R,
			firstJunctionDegrees,
			45.0R,
			secondJunctionDegrees,
			180.0R,
			135.0R,
			1.0R,
			New PointD(
				3.0R,
				Math.Sqrt(7.0R)),
			5.0R / 4.0R,
			5.0R / 4.0R,
			False,
			True,
			False,
			reverseFirst,
			reverseSecond,
			reverseSelection,
			rotation,
			translation,
			passed,
			failed)

				'==============================================
				' GROUP E - Nested supporting circles.
				'
				' Original radii = 2 and 7.
				' Fillet radius = 4.
				'
				' The Fillet contains the first original circle
				' and is contained by the second original circle.
				'
				' This also exercises major original arcs and
				' angle representations crossing zero degrees.
				'==============================================

				configurations += 1

				AssertFinalArcArcAccepted(
			$"E.{index + 1} - Nested supporting circles",
			2.0R,
			7.0R,
			4.0R,
			245.0R,
			510.0R,
			377.5R,
			350.0R,
			665.0R,
			507.5R,
			4.0R,
			New PointD(
				11.0R / 8.0R,
				Math.Sqrt(135.0R) / 8.0R),
			-1.0R,
			7.0R / 3.0R,
			True,
			False,
			True,
			reverseFirst,
			reverseSecond,
			reverseSelection,
			rotation,
			translation,
			passed,
			failed)

				'==============================================
				' GROUP F - Fillet contains both original circles.
				'
				' Original radii = 2 and 3.
				' Fillet radius = 6.
				' Center separation = 7.
				'
				' Both offset circles are internally tangent
				' to the proposed Fillet supporting circle.
				'
				' The Fillet is a semicircle connecting
				' (-2, 0) and (10, 0).
				'
				' Orthogonal rotations are used for this exact
				' supporting-intersection boundary fixture.
				'==============================================

				configurations += 1

				AssertFinalArcArcAccepted(
			$"F.{index + 1} - Fillet contains both circles",
			2.0R,
			3.0R,
			7.0R,
			245.0R,
			545.0R,
			365.0R,
			200.0R,
			525.0R,
			380.0R,
			6.0R,
			New PointD(4.0R, 0.0R),
			-2.0R / 4.0R,
			-3.0R / 3.0R,
			False,
			True,
			False,
			reverseFirst,
			reverseSecond,
			reverseSelection,
			index * 90.0R,
			translation,
			passed,
			failed)

			Next

			'==================================================
			' GROUP G
			' Invalid geometry and pick resolution.
			'
			' Eight configurations / 16 assertions.
			'==================================================

			For testIndex As Integer = 1 To 8

				configurations += 1

				'----------------------------------------------
				' Initialize known-valid original geometry.
				'----------------------------------------------

				Dim firstCenter As New PointD(0.0R, 0.0R)
				Dim secondCenter As New PointD(6.0R, 0.0R)

				Dim firstRadius As Double = 5.0R
				Dim secondRadius As Double = 5.0R

				Dim firstStart As Double =
			firstJunctionDegrees * radians

				Dim firstEnd As Double =
			90.0R * radians

				Dim secondStart As Double =
			90.0R * radians

				Dim secondEnd As Double =
			secondJunctionDegrees * radians

				Dim firstPickAngle As Double =
			75.0R * radians

				Dim secondPickAngle As Double =
			105.0R * radians

				Dim filletRadius As Double = 1.0R

				Dim description As String = String.Empty

				'----------------------------------------------
				' Introduce one specific rejection condition.
				'----------------------------------------------

				Select Case testIndex

					Case 1

						description =
					"G1 - Conflicting graphical junctions"

						secondStart =
					225.0R * radians

						secondEnd =
					270.0R * radians

						secondPickAngle =
					240.0R * radians

					Case 2

						description =
					"G2 - Pick at original junction"

						firstPickAngle =
					firstStart

					Case 3

						description =
					"G3 - Equidistant junction pick"

						firstStart =
					-20.0R * radians

						firstEnd =
					20.0R * radians

						firstPickAngle = 0.0R

					Case 4

						description =
					"G4 - Collapsed original arc"

						firstEnd = firstStart

					Case 5

						description =
					"G5 - Invalid original radius"

						firstRadius = 0.0R

					Case 6

						description =
					"G6 - Nonfinite Fillet radius"

						filletRadius = Double.NaN

					Case 7

						description =
					"G7 - Concentric supporting circles"

						secondCenter = firstCenter

					Case 8

						description =
					"G8 - No geometric solution"

						secondCenter =
					New PointD(20.0R, 0.0R)

				End Select

				Dim firstPick As PointD =
			PointOnCircleD(
				firstCenter,
				firstRadius,
				firstPickAngle)

				Dim secondPick As PointD =
			PointOnCircleD(
				secondCenter,
				secondRadius,
				secondPickAngle)

				AssertFinalArcArcRejected(
			description,
			firstCenter,
			firstRadius,
			firstStart,
			firstEnd,
			firstPick,
			secondCenter,
			secondRadius,
			secondStart,
			secondEnd,
			secondPick,
			filletRadius,
			passed,
			failed)

			Next

			'==================================================
			' GROUP H
			' Valid construction following rejected operations.
			'==================================================

			configurations += 1

			AssertFinalArcArcAccepted(
		"H1 - Recovery following rejection",
		5.0R,
		5.0R,
		6.0R,
		firstJunctionDegrees,
		90.0R,
		75.0R,
		90.0R,
		secondJunctionDegrees,
		105.0R,
		1.0R,
		New PointD(
			3.0R,
			Math.Sqrt(27.0R)),
		5.0R / 6.0R,
		5.0R / 6.0R,
		True,
		False,
		False,
		False,
		False,
		True,
		0.0R,
		origin,
		passed,
		failed)

			'==================================================
			' Regression summary.
			'==================================================

			System.Diagnostics.Debug.WriteLine(
		"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
		$"ARC/ARC FINAL CONFIGURATIONS: {configurations}")

			System.Diagnostics.Debug.WriteLine(
		$"ARC/ARC FINAL PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
		$"ARC/ARC FINAL FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
		$"ARC/ARC FINAL TOTAL: {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

		End Sub

		Public Shared Sub TestFilletFiniteJunctionRegression()

			Const radians As Double = Math.PI / 180.0R
			Const tolerance As Double = 0.000000001R
			Const radius As Double = 0.75R

			Dim passed As Integer = 0
			Dim failed As Integer = 0
			Dim configurations As Integer = 0

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			System.Diagnostics.Debug.WriteLine(
		"FILLET - FINITE JUNCTION REGRESSION")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

			'==================================================
			' GROUP A - Actual Line/Arc diagnostic geometry.
			'
			' Supporting geometry has two intersections,
			' but only one lies on both finite entities.
			'
			' Test both graphical selection orders.
			'==================================================

			Dim lineStart As New PointD(
		0.44129031896591187R,
		6.30193567276001R)

			Dim lineEnd As New PointD(
		2.4412903189659119R,
		6.30193567276001R)

			Dim linePick As New PointD(
		1.9741935729980469R,
		6.30193567276001R)

			Dim arcCenter As New PointD(
		2.1894349523071472R,
		7.0337595357821634R)

			Const arcRadius As Double =
		0.77394915350007931R

			Dim arcStartAngle As Double =
		288.99077455639741R * radians

			Dim arcEndAngle As Double =
		77.170543091838852R * radians

			Dim arcPick As New PointD(
		2.8103225231170654R,
		6.6735482215881348R)

			'--------------------------------------------------
			' Independently established expected geometry.
			' Internal tangency to the original arc.
			'--------------------------------------------------

			Dim expectedLineArcCenter As New PointD(
		2.2050295025710351R,
		7.05193567276001R)

			Dim expectedLineEnd As New PointD(
		2.2050295025710351R,
		6.30193567276001R)

			Dim expectedArcStartAngle As Double =
		49.37145097531932R * radians

			Dim expectedLineArcStart As Double =
		270.0R * radians

			Dim expectedLineArcEnd As Double =
		409.37145097531931R * radians

			Dim expectedLineArcSweep As Double =
		139.37145097531933R * radians

			For Each reverseSelection As Boolean In
		New Boolean() {False, True}

				configurations += 1

				Dim testName As String =
			If(reverseSelection,
			   "A.2 - Arc/Line",
			   "A.1 - Line/Arc")

				Dim replacementLineStart As PointD
				Dim replacementLineEnd As PointD

				Dim replacementArcStart As Double
				Dim replacementArcEnd As Double

				Dim filletCenter As PointD
				Dim filletStart As Double
				Dim filletEnd As Double
				Dim filletClockwise As Boolean

				Dim result As Boolean

				If reverseSelection Then

					result =
				TryCalculateArcLineFillet(
					arcCenter,
					arcRadius,
					arcStartAngle,
					arcEndAngle,
					False,
					arcPick,
					lineStart,
					lineEnd,
					linePick,
					radius,
					replacementArcStart,
					replacementArcEnd,
					replacementLineStart,
					replacementLineEnd,
					filletCenter,
					filletStart,
					filletEnd,
					filletClockwise)

				Else

					result =
				TryCalculateLineArcFillet(
					lineStart,
					lineEnd,
					linePick,
					arcCenter,
					arcRadius,
					arcStartAngle,
					arcEndAngle,
					False,
					arcPick,
					radius,
					replacementLineStart,
					replacementLineEnd,
					replacementArcStart,
					replacementArcEnd,
					filletCenter,
					filletStart,
					filletEnd,
					filletClockwise)

				End If

				AssertFilletRegression(
			result,
			testName & " - Construction accepted",
			passed,
			failed)

				If Not result Then Continue For

				AssertFilletRegression(
			FilletTestPointsEqual(
				replacementLineStart,
				lineStart,
				0.0R),
			testName & " - Retained line endpoint",
			passed,
			failed)

				AssertFilletRegression(
			FilletTestPointsEqual(
				replacementLineEnd,
				expectedLineEnd,
				tolerance),
			testName & " - Line tangent endpoint",
			passed,
			failed)

				AssertFilletRegression(
			FilletTestAnglesEqual(
				replacementArcStart,
				expectedArcStartAngle,
				tolerance),
			testName & " - Arc tangent angle",
			passed,
			failed)

				AssertFilletRegression(
			FilletTestAnglesEqual(
				replacementArcEnd,
				arcEndAngle,
				tolerance),
			testName & " - Retained arc endpoint",
			passed,
			failed)

				AssertFilletRegression(
			FilletTestPointsEqual(
				filletCenter,
				expectedLineArcCenter,
				tolerance),
			testName & " - Fillet center",
			passed,
			failed)

				AssertFilletRegression(
			FilletTestAnglesEqual(
				filletStart,
				If(reverseSelection,
				   expectedLineArcEnd,
				   expectedLineArcStart),
				tolerance),
			testName & " - Fillet start angle",
			passed,
			failed)

				AssertFilletRegression(
			FilletTestAnglesEqual(
				filletEnd,
				If(reverseSelection,
				   expectedLineArcStart,
				   expectedLineArcEnd),
				tolerance),
			testName & " - Fillet end angle",
			passed,
			failed)

				AssertFilletRegression(
			filletClockwise = reverseSelection,
			testName & " - Fillet direction",
			passed,
			failed)

				AssertFilletRegression(
			Math.Abs(
				GetDirectedArcSweep(
					filletStart,
					filletEnd,
					filletClockwise) -
				expectedLineArcSweep) <= tolerance,
			testName & " - Fillet sweep",
			passed,
			failed)

			Next

			'==================================================
			' GROUP B - Actual Arc/Arc diagnostic geometry.
			'
			' One supporting-circle intersection lies
			' outside the finite first arc.
			'
			' Test both graphical selection orders.
			'==================================================

			Dim firstCenter As New PointD(
		6.4457425623350542R,
		6.4531351484498582R)

			Const firstRadius As Double =
		0.90307461496876362R

			Dim firstStartAngle As Double =
		124.20573480198789R * radians

			Dim firstEndAngle As Double =
		54.084071977385641R * radians

			Dim firstPick As New PointD(
		6.6193547248840332R,
		7.2774195671081543R)

			Dim secondCenter As New PointD(
		7.6881825519659879R,
		7.4407157466134164R)

			Const secondRadius As Double =
		0.75734913400957771R

			Dim secondStartAngle As Double =
		199.7724167205734R * radians

			Dim secondEndAngle As Double =
		348.74530729805696R * radians

			Dim secondPick As New PointD(
		7.2077417373657227R,
		6.7664518356323242R)

			'--------------------------------------------------
			' Independently established expected geometry.
			' Internal / external tangency.
			'--------------------------------------------------

			Dim expectedArcArcCenter As New PointD(
		6.433252652432949R,
		6.6056993641050132R)

			Dim expectedFirstEnd As Double =
		94.680172172209723R * radians

			Dim expectedSecondStart As Double =
		213.63935198561759R * radians

			Dim expectedArcArcStart As Double =
		94.680172172209723R * radians

			Dim expectedArcArcEnd As Double =
		33.6393519856176R * radians

			Dim expectedArcArcSweep As Double =
		61.040820186592121R * radians

			For Each reverseSelection As Boolean In
		New Boolean() {False, True}

				configurations += 1

				Dim testName As String =
			If(reverseSelection,
			   "B.2 - Arc/Arc reversed",
			   "B.1 - Arc/Arc original")

				Dim replacementFirstStart As Double
				Dim replacementFirstEnd As Double

				Dim replacementSecondStart As Double
				Dim replacementSecondEnd As Double

				Dim filletCenter As PointD
				Dim filletStart As Double
				Dim filletEnd As Double
				Dim filletClockwise As Boolean

				Dim result As Boolean

				If reverseSelection Then

					result =
				TryCalculateArcArcFillet(
					secondCenter,
					secondRadius,
					secondStartAngle,
					secondEndAngle,
					False,
					secondPick,
					firstCenter,
					firstRadius,
					firstStartAngle,
					firstEndAngle,
					True,
					firstPick,
					radius,
					replacementSecondStart,
					replacementSecondEnd,
					replacementFirstStart,
					replacementFirstEnd,
					filletCenter,
					filletStart,
					filletEnd,
					filletClockwise)

				Else

					result =
				TryCalculateArcArcFillet(
					firstCenter,
					firstRadius,
					firstStartAngle,
					firstEndAngle,
					True,
					firstPick,
					secondCenter,
					secondRadius,
					secondStartAngle,
					secondEndAngle,
					False,
					secondPick,
					radius,
					replacementFirstStart,
					replacementFirstEnd,
					replacementSecondStart,
					replacementSecondEnd,
					filletCenter,
					filletStart,
					filletEnd,
					filletClockwise)

				End If

				AssertFilletRegression(
			result,
			testName & " - Construction accepted",
			passed,
			failed)

				If Not result Then Continue For

				AssertFilletRegression(
			FilletTestAnglesEqual(
				replacementFirstStart,
				firstStartAngle,
				tolerance),
			testName & " - First retained endpoint",
			passed,
			failed)

				AssertFilletRegression(
			FilletTestAnglesEqual(
				replacementFirstEnd,
				expectedFirstEnd,
				tolerance),
			testName & " - First tangent endpoint",
			passed,
			failed)

				AssertFilletRegression(
			FilletTestAnglesEqual(
				replacementSecondStart,
				expectedSecondStart,
				tolerance),
			testName & " - Second tangent endpoint",
			passed,
			failed)

				AssertFilletRegression(
			FilletTestAnglesEqual(
				replacementSecondEnd,
				secondEndAngle,
				tolerance),
			testName & " - Second retained endpoint",
			passed,
			failed)

				AssertFilletRegression(
			FilletTestPointsEqual(
				filletCenter,
				expectedArcArcCenter,
				tolerance),
			testName & " - Fillet center",
			passed,
			failed)

				AssertFilletRegression(
			FilletTestAnglesEqual(
				filletStart,
				If(reverseSelection,
				   expectedArcArcEnd,
				   expectedArcArcStart),
				tolerance),
			testName & " - Fillet start angle",
			passed,
			failed)

				AssertFilletRegression(
			FilletTestAnglesEqual(
				filletEnd,
				If(reverseSelection,
				   expectedArcArcStart,
				   expectedArcArcEnd),
				tolerance),
			testName & " - Fillet end angle",
			passed,
			failed)

				AssertFilletRegression(
			filletClockwise = Not reverseSelection,
			testName & " - Fillet direction",
			passed,
			failed)

				AssertFilletRegression(
			Math.Abs(
				GetDirectedArcSweep(
					filletStart,
					filletEnd,
					filletClockwise) -
				expectedArcArcSweep) <= tolerance,
			testName & " - Fillet sweep",
			passed,
			failed)

			Next

			'==================================================
			' Regression summary.
			'==================================================

			System.Diagnostics.Debug.WriteLine(
		"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
		$"FINITE JUNCTION CONFIGURATIONS: {configurations}")

			System.Diagnostics.Debug.WriteLine(
		$"FINITE JUNCTION PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
		$"FINITE JUNCTION FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
		$"FINITE JUNCTION TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
		"============================================")

		End Sub



		Private Shared Sub AssertFilletRegression(
	condition As Boolean,
	description As String,
	ByRef passed As Integer,
	ByRef failed As Integer)

			If condition Then

				passed += 1

			Else

				failed += 1

				System.Diagnostics.Debug.WriteLine(
					"FILLET FAILED: " & description)

			End If

		End Sub

		Private Shared Function FilletTestPointsEqual(
			actual As PointD,
			expected As PointD,
			Optional tolerance As Double = 0.000000001R
			) As Boolean

			If Not IsValidFilletPoint(actual) OrElse
			   Not IsValidFilletPoint(expected) Then Return False

			Return Math.Abs(actual.X - expected.X) <= tolerance AndAlso
				   Math.Abs(actual.Y - expected.Y) <= tolerance

		End Function

		Public Shared Sub TestFilletLineLineGroupA()

			Const tolerance As Double = 0.000000001R
			Const radius As Double = 1.0R

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim origin As New PointD(0.0R, 0.0R)

			Dim xDirections As Double() = {
				1.0R, -1.0R, -1.0R, 1.0R
			}

			Dim yDirections As Double() = {
				1.0R, 1.0R, -1.0R, -1.0R
			}

			Dim expectedStartAngles As Double() = {
				1.5R * Math.PI,
				1.5R * Math.PI,
				0.5R * Math.PI,
				0.5R * Math.PI
			}

			Dim expectedEndAngles As Double() = {
				Math.PI,
				0.0R,
				0.0R,
				Math.PI
			}

			Dim expectedClockwise As Boolean() = {
				True, False, True, False
			}

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			System.Diagnostics.Debug.WriteLine(
				"FILLET LINE/LINE GROUP A - PERPENDICULAR LINES")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			For i As Integer = 0 To 3

				Dim testName As String =
					$"A.{i + 1}"

				Dim sx As Double = xDirections(i)
				Dim sy As Double = yDirections(i)

				'--------------------------------------------
				' Establish original geometry.
				'--------------------------------------------

				Dim firstStart As PointD = origin

				Dim firstEnd As New PointD(
					10.0R * sx, 0.0R)

				Dim firstPick As New PointD(
					5.0R * sx, 0.0R)

				Dim secondStart As PointD = origin

				Dim secondEnd As New PointD(
					0.0R, 10.0R * sy)

				Dim secondPick As New PointD(
					0.0R, 5.0R * sy)

				'--------------------------------------------
				' Independently establish expected geometry.
				'--------------------------------------------

				Dim expectedFirstTangent As New PointD(
					sx, 0.0R)

				Dim expectedSecondTangent As New PointD(
					0.0R, sy)

				Dim expectedCenter As New PointD(
					sx, sy)

				'--------------------------------------------
				' Declare calculation outputs.
				'--------------------------------------------

				Dim replacementFirstStart As PointD
				Dim replacementFirstEnd As PointD

				Dim replacementSecondStart As PointD
				Dim replacementSecondEnd As PointD

				Dim center As PointD
				Dim startAngle As Double
				Dim endAngle As Double
				Dim isClockwise As Boolean

				'--------------------------------------------
				' Execute Fillet calculation.
				'--------------------------------------------

				Dim result As Boolean =
					TryCalculateLineLineFillet(
						firstStart,
						firstEnd,
						firstPick,
						secondStart,
						secondEnd,
						secondPick,
						radius,
						replacementFirstStart,
						replacementFirstEnd,
						replacementSecondStart,
						replacementSecondEnd,
						center,
						startAngle,
						endAngle,
						isClockwise)

				AssertFilletRegression(
					result,
					testName & " - Construction accepted",
					passed,
					failed)

				If Not result Then Continue For

				'--------------------------------------------
				' Validate replacement line endpoints.
				'--------------------------------------------

				AssertFilletRegression(
					FilletTestPointsEqual(
						replacementFirstStart,
						expectedFirstTangent),
					testName & " - First tangent point",
					passed,
					failed)

				AssertFilletRegression(
					FilletTestPointsEqual(
						replacementFirstEnd,
						firstEnd,
						0.0R),
					testName & " - First unchanged endpoint",
					passed,
					failed)

				AssertFilletRegression(
					FilletTestPointsEqual(
						replacementSecondStart,
						expectedSecondTangent),
					testName & " - Second tangent point",
					passed,
					failed)

				AssertFilletRegression(
					FilletTestPointsEqual(
						replacementSecondEnd,
						secondEnd,
						0.0R),
					testName & " - Second unchanged endpoint",
					passed,
					failed)

				'--------------------------------------------
				' Validate Fillet center.
				'--------------------------------------------

				AssertFilletRegression(
					FilletTestPointsEqual(
						center,
						expectedCenter),
					testName & " - Fillet center",
					passed,
					failed)

				'--------------------------------------------
				' Validate arc angles and direction.
				'--------------------------------------------

				AssertFilletRegression(
					Math.Abs(
						startAngle -
						expectedStartAngles(i)) <= tolerance,
					testName & " - Start angle",
					passed,
					failed)

				AssertFilletRegression(
					Math.Abs(
						endAngle -
						expectedEndAngles(i)) <= tolerance,
					testName & " - End angle",
					passed,
					failed)

				AssertFilletRegression(
					isClockwise = expectedClockwise(i),
					testName & " - Arc direction",
					passed,
					failed)

				'--------------------------------------------
				' Validate directed arc sweep.
				'--------------------------------------------

				Dim sweep As Double =
					GetDirectedArcSweep(
						startAngle,
						endAngle,
						isClockwise)

				AssertFilletRegression(
					Math.Abs(sweep - Math.PI / 2.0R) <=
						tolerance,
					testName & " - Arc sweep",
					passed,
					failed)

				'--------------------------------------------
				' Independently reconstruct arc endpoints.
				'--------------------------------------------

				Dim arcStart As New PointD(
					center.X + radius * Math.Cos(startAngle),
					center.Y + radius * Math.Sin(startAngle))

				Dim arcEnd As New PointD(
					center.X + radius * Math.Cos(endAngle),
					center.Y + radius * Math.Sin(endAngle))

				AssertFilletRegression(
					FilletTestPointsEqual(
						arcStart,
						replacementFirstStart),
					testName & " - Arc start continuity",
					passed,
					failed)

				AssertFilletRegression(
					FilletTestPointsEqual(
						arcEnd,
						replacementSecondStart),
					testName & " - Arc end continuity",
					passed,
					failed)

				'--------------------------------------------
				' Validate replacement line lengths.
				'--------------------------------------------

				Dim firstLength As Double =
					Math.Sqrt(
						(replacementFirstEnd.X -
						 replacementFirstStart.X) ^ 2 +
						(replacementFirstEnd.Y -
						 replacementFirstStart.Y) ^ 2)

				Dim secondLength As Double =
					Math.Sqrt(
						(replacementSecondEnd.X -
						 replacementSecondStart.X) ^ 2 +
						(replacementSecondEnd.Y -
						 replacementSecondStart.Y) ^ 2)

				AssertFilletRegression(
					Math.Abs(firstLength - 9.0R) <= tolerance,
					testName & " - First replacement length",
					passed,
					failed)

				AssertFilletRegression(
					Math.Abs(secondLength - 9.0R) <= tolerance,
					testName & " - Second replacement length",
					passed,
					failed)

				'--------------------------------------------
				' Validate original line orientation.
				'--------------------------------------------

				AssertFilletRegression(
					(replacementFirstEnd.X -
					 replacementFirstStart.X) * sx > 0.0R AndAlso
					Math.Abs(
						replacementFirstEnd.Y -
						replacementFirstStart.Y) <= tolerance,
					testName & " - First line orientation",
					passed,
					failed)

				AssertFilletRegression(
					(replacementSecondEnd.Y -
					 replacementSecondStart.Y) * sy > 0.0R AndAlso
					Math.Abs(
						replacementSecondEnd.X -
						replacementSecondStart.X) <= tolerance,
					testName & " - Second line orientation",
					passed,
					failed)

				'--------------------------------------------
				' Independently validate radial distances.
				'--------------------------------------------

				Dim firstRadius As Double =
					Math.Sqrt(
						(replacementFirstStart.X - center.X) ^ 2 +
						(replacementFirstStart.Y - center.Y) ^ 2)

				Dim secondRadius As Double =
					Math.Sqrt(
						(replacementSecondStart.X - center.X) ^ 2 +
						(replacementSecondStart.Y - center.Y) ^ 2)

				AssertFilletRegression(
					Math.Abs(firstRadius - radius) <= tolerance,
					testName & " - First radial distance",
					passed,
					failed)

				AssertFilletRegression(
					Math.Abs(secondRadius - radius) <= tolerance,
					testName & " - Second radial distance",
					passed,
					failed)

				'--------------------------------------------
				' Independently validate tangency.
				'--------------------------------------------

				AssertFilletRegression(
					Math.Abs(
						replacementFirstStart.X -
						center.X) <= tolerance,
					testName & " - First line tangency",
					passed,
					failed)

				AssertFilletRegression(
					Math.Abs(
						replacementSecondStart.Y -
						center.Y) <= tolerance,
					testName & " - Second line tangency",
					passed,
					failed)

			Next

			System.Diagnostics.Debug.WriteLine(
				"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP A PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP A FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP A TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

		End Sub

		Public Shared Sub TestFilletLineLineGroupB()

			Const tolerance As Double = 0.000000001R
			Const radius As Double = 1.0R
			Const lineLength As Double = 10.0R
			Const twoPi As Double = 2.0R * Math.PI

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim configuration As Integer = 0

			Dim includedAngles As Double() = {
				15.0R, 30.0R, 45.0R, 60.0R, 75.0R,
				105.0R, 120.0R, 135.0R, 150.0R, 165.0R
			}

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			System.Diagnostics.Debug.WriteLine(
				"FILLET LINE/LINE GROUP B - ACUTE/OBTUSE")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			For Each angleDegrees As Double In includedAngles

				For Each side As Double In New Double() {1.0R, -1.0R}

					configuration += 1

					Dim testName As String =
						$"B.{configuration} - {angleDegrees:F4} Degrees"

					Dim angle As Double =
						angleDegrees * Math.PI / 180.0R

					Dim ux As Double = Math.Cos(angle)
					Dim uy As Double = side * Math.Sin(angle)

					'--------------------------------------------
					' Establish original geometry.
					'--------------------------------------------

					Dim firstStart As New PointD(0.0R, 0.0R)

					Dim firstEnd As New PointD(
						lineLength, 0.0R)

					Dim firstPick As New PointD(
						lineLength / 2.0R, 0.0R)

					Dim secondStart As New PointD(0.0R, 0.0R)

					Dim secondEnd As New PointD(
						lineLength * ux,
						lineLength * uy)

					Dim secondPick As New PointD(
						secondEnd.X / 2.0R,
						secondEnd.Y / 2.0R)

					'--------------------------------------------
					' Independently calculate expected center
					' using radius-offset supporting lines.
					'--------------------------------------------

					Dim expectedCenter As New PointD(
						radius * (1.0R + Math.Cos(angle)) /
							Math.Sin(angle),
						side * radius)

					'--------------------------------------------
					' Project expected center onto each
					' original supporting line.
					'--------------------------------------------

					Dim expectedFirstTangent As New PointD(
						expectedCenter.X,
						0.0R)

					Dim projection As Double =
						expectedCenter.X * ux +
						expectedCenter.Y * uy

					Dim expectedSecondTangent As New PointD(
						projection * ux,
						projection * uy)

					'--------------------------------------------
					' Independently establish expected
					' arc parameters.
					'--------------------------------------------

					Dim expectedClockwise As Boolean =
						side > 0.0R

					Dim expectedStartAngle As Double =
						If(expectedClockwise,
						   1.5R * Math.PI,
						   0.5R * Math.PI)

					Dim expectedSweep As Double =
						Math.PI - angle

					Dim expectedEndAngle As Double =
						If(expectedClockwise,
						   expectedStartAngle - expectedSweep,
						   expectedStartAngle + expectedSweep)

					If expectedEndAngle < 0.0R Then
						expectedEndAngle += twoPi
					End If

					If expectedEndAngle >= twoPi Then
						expectedEndAngle -= twoPi
					End If

					'--------------------------------------------
					' Declare calculation outputs.
					'--------------------------------------------

					Dim replacementFirstStart As PointD
					Dim replacementFirstEnd As PointD

					Dim replacementSecondStart As PointD
					Dim replacementSecondEnd As PointD

					Dim center As PointD
					Dim startAngle As Double
					Dim endAngle As Double
					Dim isClockwise As Boolean

					'--------------------------------------------
					' Execute Fillet calculation.
					'--------------------------------------------

					Dim result As Boolean =
						TryCalculateLineLineFillet(
							firstStart,
							firstEnd,
							firstPick,
							secondStart,
							secondEnd,
							secondPick,
							radius,
							replacementFirstStart,
							replacementFirstEnd,
							replacementSecondStart,
							replacementSecondEnd,
							center,
							startAngle,
							endAngle,
							isClockwise)

					AssertFilletRegression(
						result,
						testName & " - Construction accepted",
						passed,
						failed)

					If Not result Then Continue For

					'--------------------------------------------
					' Validate replacement endpoints.
					'--------------------------------------------

					AssertFilletRegression(
						FilletTestPointsEqual(
							replacementFirstStart,
							expectedFirstTangent),
						testName & " - First tangent point",
						passed,
						failed)

					AssertFilletRegression(
						FilletTestPointsEqual(
							replacementFirstEnd,
							firstEnd,
							0.0R),
						testName & " - First unchanged endpoint",
						passed,
						failed)

					AssertFilletRegression(
						FilletTestPointsEqual(
							replacementSecondStart,
							expectedSecondTangent),
						testName & " - Second tangent point",
						passed,
						failed)

					AssertFilletRegression(
						FilletTestPointsEqual(
							replacementSecondEnd,
							secondEnd,
							0.0R),
						testName & " - Second unchanged endpoint",
						passed,
						failed)

					'--------------------------------------------
					' Validate Fillet center.
					'--------------------------------------------

					AssertFilletRegression(
						FilletTestPointsEqual(
							center,
							expectedCenter),
						testName & " - Fillet center",
						passed,
						failed)

					'--------------------------------------------
					' Validate arc angles and direction.
					'--------------------------------------------

					AssertFilletRegression(
						Math.Abs(startAngle -
								 expectedStartAngle) <= tolerance,
						testName & " - Start angle",
						passed,
						failed)

					AssertFilletRegression(
						Math.Abs(endAngle -
								 expectedEndAngle) <= tolerance,
						testName & " - End angle",
						passed,
						failed)

					AssertFilletRegression(
						isClockwise = expectedClockwise,
						testName & " - Arc direction",
						passed,
						failed)

					Dim sweep As Double =
						GetDirectedArcSweep(
							startAngle,
							endAngle,
							isClockwise)

					AssertFilletRegression(
						Math.Abs(sweep -
								 expectedSweep) <= tolerance,
						testName & " - Arc sweep",
						passed,
						failed)

					'--------------------------------------------
					' Independently reconstruct arc endpoints.
					'--------------------------------------------

					Dim arcStart As New PointD(
						center.X + radius * Math.Cos(startAngle),
						center.Y + radius * Math.Sin(startAngle))

					Dim arcEnd As New PointD(
						center.X + radius * Math.Cos(endAngle),
						center.Y + radius * Math.Sin(endAngle))

					AssertFilletRegression(
						FilletTestPointsEqual(
							arcStart,
							replacementFirstStart),
						testName & " - Arc start continuity",
						passed,
						failed)

					AssertFilletRegression(
						FilletTestPointsEqual(
							arcEnd,
							replacementSecondStart),
						testName & " - Arc end continuity",
						passed,
						failed)

					'--------------------------------------------
					' Calculate replacement line vectors.
					'--------------------------------------------

					Dim dx1 As Double =
						replacementFirstEnd.X -
						replacementFirstStart.X

					Dim dy1 As Double =
						replacementFirstEnd.Y -
						replacementFirstStart.Y

					Dim dx2 As Double =
						replacementSecondEnd.X -
						replacementSecondStart.X

					Dim dy2 As Double =
						replacementSecondEnd.Y -
						replacementSecondStart.Y

					Dim firstLength As Double =
						Math.Sqrt(dx1 * dx1 + dy1 * dy1)

					Dim secondLength As Double =
						Math.Sqrt(dx2 * dx2 + dy2 * dy2)

					Dim expectedLength As Double =
						lineLength - expectedCenter.X

					'--------------------------------------------
					' Validate replacement line lengths.
					'--------------------------------------------

					AssertFilletRegression(
						Math.Abs(firstLength -
								 expectedLength) <= tolerance,
						testName & " - First replacement length",
						passed,
						failed)

					AssertFilletRegression(
						Math.Abs(secondLength -
								 expectedLength) <= tolerance,
						testName & " - Second replacement length",
						passed,
						failed)

					'--------------------------------------------
					' Validate original line orientation.
					'--------------------------------------------

					AssertFilletRegression(
						dx1 > 0.0R AndAlso
						Math.Abs(dy1) <= tolerance,
						testName & " - First line orientation",
						passed,
						failed)

					AssertFilletRegression(
						dx2 * ux + dy2 * uy > 0.0R AndAlso
						Math.Abs(dx2 * uy -
								 dy2 * ux) <= tolerance,
						testName & " - Second line orientation",
						passed,
						failed)

					'--------------------------------------------
					' Calculate radial vectors.
					'--------------------------------------------

					Dim rx1 As Double =
						replacementFirstStart.X - center.X

					Dim ry1 As Double =
						replacementFirstStart.Y - center.Y

					Dim rx2 As Double =
						replacementSecondStart.X - center.X

					Dim ry2 As Double =
						replacementSecondStart.Y - center.Y

					Dim firstRadius As Double =
						Math.Sqrt(rx1 * rx1 + ry1 * ry1)

					Dim secondRadius As Double =
						Math.Sqrt(rx2 * rx2 + ry2 * ry2)

					'--------------------------------------------
					' Validate radial distances.
					'--------------------------------------------

					AssertFilletRegression(
						Math.Abs(firstRadius -
								 radius) <= tolerance,
						testName & " - First radial distance",
						passed,
						failed)

					AssertFilletRegression(
						Math.Abs(secondRadius -
								 radius) <= tolerance,
						testName & " - Second radial distance",
						passed,
						failed)

					'--------------------------------------------
					' Independently validate tangency using
					' radial and replacement line dot products.
					'--------------------------------------------

					AssertFilletRegression(
						Math.Abs(rx1 * dx1 +
								 ry1 * dy1) <= tolerance,
						testName & " - First line tangency",
						passed,
						failed)

					AssertFilletRegression(
						Math.Abs(rx2 * dx2 +
								 ry2 * dy2) <= tolerance,
						testName & " - Second line tangency",
						passed,
						failed)

				Next

			Next

			System.Diagnostics.Debug.WriteLine(
				"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP B CONFIGURATIONS: {configuration}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP B PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP B FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP B TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

		End Sub

		Public Shared Sub TestFilletLineLineGroupC()

			Const tolerance As Double = 0.000000001R
			Const radius As Double = 1.0R
			Const lineLength As Double = 10.0R
			Const twoPi As Double = 2.0R * Math.PI

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim configuration As Integer = 0

			Dim includedAngles As Double() = {
				15.0R, 30.0R, 45.0R, 60.0R, 75.0R,
				90.0R,
				105.0R, 120.0R, 135.0R, 150.0R, 165.0R
			}

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			System.Diagnostics.Debug.WriteLine(
				"FILLET LINE/LINE GROUP C - TRIM/EXTEND")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			For Each angleDegrees As Double In includedAngles

				For Each side As Double In New Double() {1.0R, -1.0R}

					Dim angle As Double =
						angleDegrees * Math.PI / 180.0R

					Dim ux As Double = Math.Cos(angle)
					Dim uy As Double = side * Math.Sin(angle)

					'--------------------------------------------
					' Independently calculate expected geometry.
					'--------------------------------------------

					Dim expectedCenter As New PointD(
						radius * (1.0R + Math.Cos(angle)) /
							Math.Sin(angle),
						side * radius)

					Dim tangentDistance As Double =
						expectedCenter.X

					Dim expectedFirstTangent As New PointD(
						tangentDistance,
						0.0R)

					Dim projection As Double =
						expectedCenter.X * ux +
						expectedCenter.Y * uy

					Dim expectedSecondTangent As New PointD(
						projection * ux,
						projection * uy)

					Dim expectedClockwise As Boolean =
						side > 0.0R

					Dim expectedStartAngle As Double =
						If(expectedClockwise,
						   1.5R * Math.PI,
						   0.5R * Math.PI)

					Dim expectedSweep As Double =
						Math.PI - angle

					Dim expectedEndAngle As Double =
						If(expectedClockwise,
						   expectedStartAngle - expectedSweep,
						   expectedStartAngle + expectedSweep)

					If expectedEndAngle < 0.0R Then
						expectedEndAngle += twoPi
					End If

					If expectedEndAngle >= twoPi Then
						expectedEndAngle -= twoPi
					End If

					For Each firstExtend As Boolean In
						New Boolean() {False, True}

						For Each secondExtend As Boolean In
							New Boolean() {False, True}

							configuration += 1

							Dim firstOperation As String =
								If(firstExtend, "Extend", "Trim")

							Dim secondOperation As String =
								If(secondExtend, "Extend", "Trim")

							Dim testName As String =
								$"C.{configuration} - " &
								$"{angleDegrees:F4} Degrees - " &
								$"{If(side > 0.0R, "CW", "CCW")} - " &
								$"{firstOperation}/{secondOperation}"

							'----------------------------------------
							' Position original starting endpoints.
							'----------------------------------------

							Dim firstStartDistance As Double =
								If(firstExtend,
								   (tangentDistance + lineLength) / 2.0R,
								   tangentDistance / 2.0R)

							Dim secondStartDistance As Double =
								If(secondExtend,
								   (projection + lineLength) / 2.0R,
								   projection / 2.0R)

							'----------------------------------------
							' Establish original geometry.
							'----------------------------------------

							Dim firstStart As New PointD(
								firstStartDistance,
								0.0R)

							Dim firstEnd As New PointD(
								lineLength,
								0.0R)

							Dim secondStart As New PointD(
								secondStartDistance * ux,
								secondStartDistance * uy)

							Dim secondEnd As New PointD(
								lineLength * ux,
								lineLength * uy)

							'----------------------------------------
							' Establish graphical picks on the
							' original finite line segments.
							'----------------------------------------

							Dim firstPick As New PointD(
								(firstStart.X + firstEnd.X) / 2.0R,
								(firstStart.Y + firstEnd.Y) / 2.0R)

							Dim secondPick As New PointD(
								(secondStart.X + secondEnd.X) / 2.0R,
								(secondStart.Y + secondEnd.Y) / 2.0R)

							'----------------------------------------
							' Declare calculation outputs.
							'----------------------------------------

							Dim replacementFirstStart As PointD
							Dim replacementFirstEnd As PointD

							Dim replacementSecondStart As PointD
							Dim replacementSecondEnd As PointD

							Dim center As PointD
							Dim startAngle As Double
							Dim endAngle As Double
							Dim isClockwise As Boolean

							'----------------------------------------
							' Execute Fillet calculation.
							'----------------------------------------

							Dim result As Boolean =
								TryCalculateLineLineFillet(
									firstStart,
									firstEnd,
									firstPick,
									secondStart,
									secondEnd,
									secondPick,
									radius,
									replacementFirstStart,
									replacementFirstEnd,
									replacementSecondStart,
									replacementSecondEnd,
									center,
									startAngle,
									endAngle,
									isClockwise)

							AssertFilletRegression(
								result,
								testName & " - Construction accepted",
								passed,
								failed)

							If Not result Then Continue For

							'----------------------------------------
							' Validate replacement endpoints.
							'----------------------------------------

							AssertFilletRegression(
								FilletTestPointsEqual(
									replacementFirstStart,
									expectedFirstTangent),
								testName & " - First tangent point",
								passed,
								failed)

							AssertFilletRegression(
								FilletTestPointsEqual(
									replacementFirstEnd,
									firstEnd,
									0.0R),
								testName & " - First unchanged endpoint",
								passed,
								failed)

							AssertFilletRegression(
								FilletTestPointsEqual(
									replacementSecondStart,
									expectedSecondTangent),
								testName & " - Second tangent point",
								passed,
								failed)

							AssertFilletRegression(
								FilletTestPointsEqual(
									replacementSecondEnd,
									secondEnd,
									0.0R),
								testName & " - Second unchanged endpoint",
								passed,
								failed)

							'----------------------------------------
							' Validate Fillet center.
							'----------------------------------------

							AssertFilletRegression(
								FilletTestPointsEqual(
									center,
									expectedCenter),
								testName & " - Fillet center",
								passed,
								failed)

							'----------------------------------------
							' Validate arc parameters.
							'----------------------------------------

							AssertFilletRegression(
								Math.Abs(startAngle -
										 expectedStartAngle) <= tolerance,
								testName & " - Start angle",
								passed,
								failed)

							AssertFilletRegression(
								Math.Abs(endAngle -
										 expectedEndAngle) <= tolerance,
								testName & " - End angle",
								passed,
								failed)

							AssertFilletRegression(
								isClockwise = expectedClockwise,
								testName & " - Arc direction",
								passed,
								failed)

							Dim sweep As Double =
								GetDirectedArcSweep(
									startAngle,
									endAngle,
									isClockwise)

							AssertFilletRegression(
								Math.Abs(sweep -
										 expectedSweep) <= tolerance,
								testName & " - Arc sweep",
								passed,
								failed)

							'----------------------------------------
							' Independently reconstruct arc endpoints.
							'----------------------------------------

							Dim arcStart As New PointD(
								center.X + radius * Math.Cos(startAngle),
								center.Y + radius * Math.Sin(startAngle))

							Dim arcEnd As New PointD(
								center.X + radius * Math.Cos(endAngle),
								center.Y + radius * Math.Sin(endAngle))

							AssertFilletRegression(
								FilletTestPointsEqual(
									arcStart,
									replacementFirstStart),
								testName & " - Arc start continuity",
								passed,
								failed)

							AssertFilletRegression(
								FilletTestPointsEqual(
									arcEnd,
									replacementSecondStart),
								testName & " - Arc end continuity",
								passed,
								failed)

							'----------------------------------------
							' Calculate replacement line vectors.
							'----------------------------------------

							Dim dx1 As Double =
								replacementFirstEnd.X -
								replacementFirstStart.X

							Dim dy1 As Double =
								replacementFirstEnd.Y -
								replacementFirstStart.Y

							Dim dx2 As Double =
								replacementSecondEnd.X -
								replacementSecondStart.X

							Dim dy2 As Double =
								replacementSecondEnd.Y -
								replacementSecondStart.Y

							Dim firstLength As Double =
								Math.Sqrt(dx1 * dx1 + dy1 * dy1)

							Dim secondLength As Double =
								Math.Sqrt(dx2 * dx2 + dy2 * dy2)

							Dim expectedFirstLength As Double =
								lineLength - tangentDistance

							Dim expectedSecondLength As Double =
								lineLength - projection

							'----------------------------------------
							' Validate replacement line lengths.
							'----------------------------------------

							AssertFilletRegression(
								Math.Abs(firstLength -
										 expectedFirstLength) <= tolerance,
								testName & " - First replacement length",
								passed,
								failed)

							AssertFilletRegression(
								Math.Abs(secondLength -
										 expectedSecondLength) <= tolerance,
								testName & " - Second replacement length",
								passed,
								failed)

							'----------------------------------------
							' Validate original line orientation.
							'----------------------------------------

							AssertFilletRegression(
								dx1 > 0.0R AndAlso
								Math.Abs(dy1) <= tolerance,
								testName & " - First line orientation",
								passed,
								failed)

							AssertFilletRegression(
								dx2 * ux + dy2 * uy > 0.0R AndAlso
								Math.Abs(dx2 * uy -
										 dy2 * ux) <= tolerance,
								testName & " - Second line orientation",
								passed,
								failed)

							'----------------------------------------
							' Calculate radial vectors.
							'----------------------------------------

							Dim rx1 As Double =
								replacementFirstStart.X - center.X

							Dim ry1 As Double =
								replacementFirstStart.Y - center.Y

							Dim rx2 As Double =
								replacementSecondStart.X - center.X

							Dim ry2 As Double =
								replacementSecondStart.Y - center.Y

							Dim firstRadius As Double =
								Math.Sqrt(rx1 * rx1 + ry1 * ry1)

							Dim secondRadius As Double =
								Math.Sqrt(rx2 * rx2 + ry2 * ry2)

							'----------------------------------------
							' Validate radial distances.
							'----------------------------------------

							AssertFilletRegression(
								Math.Abs(firstRadius -
										 radius) <= tolerance,
								testName & " - First radial distance",
								passed,
								failed)

							AssertFilletRegression(
								Math.Abs(secondRadius -
										 radius) <= tolerance,
								testName & " - Second radial distance",
								passed,
								failed)

							'----------------------------------------
							' Independently validate tangency.
							'----------------------------------------

							AssertFilletRegression(
								Math.Abs(rx1 * dx1 +
										 ry1 * dy1) <= tolerance,
								testName & " - First line tangency",
								passed,
								failed)

							AssertFilletRegression(
								Math.Abs(rx2 * dx2 +
										 ry2 * dy2) <= tolerance,
								testName & " - Second line tangency",
								passed,
								failed)

							'----------------------------------------
							' Calculate original line lengths.
							'----------------------------------------

							Dim originalDx1 As Double =
								firstEnd.X - firstStart.X

							Dim originalDy1 As Double =
								firstEnd.Y - firstStart.Y

							Dim originalDx2 As Double =
								secondEnd.X - secondStart.X

							Dim originalDy2 As Double =
								secondEnd.Y - secondStart.Y

							Dim originalFirstLength As Double =
								Math.Sqrt(
									originalDx1 * originalDx1 +
									originalDy1 * originalDy1)

							Dim originalSecondLength As Double =
								Math.Sqrt(
									originalDx2 * originalDx2 +
									originalDy2 * originalDy2)

							'----------------------------------------
							' Explicitly validate the required
							' Trim/Extend operation for each line.
							'----------------------------------------

							AssertFilletRegression(
								If(firstExtend,
								   firstLength > originalFirstLength,
								   firstLength < originalFirstLength),
								testName & " - First " & firstOperation,
								passed,
								failed)

							AssertFilletRegression(
								If(secondExtend,
								   secondLength > originalSecondLength,
								   secondLength < originalSecondLength),
								testName & " - Second " & secondOperation,
								passed,
								failed)

						Next

					Next

				Next

			Next

			System.Diagnostics.Debug.WriteLine(
				"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP C CONFIGURATIONS: {configuration}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP C PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP C FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP C TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

		End Sub

		Public Shared Sub TestFilletLineLineGroupD()

			Const tolerance As Double = 0.000000001R
			Const radius As Double = 1.0R
			Const lineLength As Double = 10.0R
			Const twoPi As Double = 2.0R * Math.PI

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim configuration As Integer = 0

			Dim includedAngles As Double() = {
				15.0R, 30.0R, 45.0R, 60.0R, 75.0R,
				90.0R,
				105.0R, 120.0R, 135.0R, 150.0R, 165.0R
			}

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			System.Diagnostics.Debug.WriteLine(
				"FILLET LINE/LINE GROUP D - ENDPOINT ORIENTATION")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			For Each angleDegrees As Double In includedAngles

				For Each side As Double In New Double() {1.0R, -1.0R}

					Dim angle As Double =
						angleDegrees * Math.PI / 180.0R

					Dim ux As Double = Math.Cos(angle)
					Dim uy As Double = side * Math.Sin(angle)

					'--------------------------------------------
					' Independently calculate expected geometry.
					'--------------------------------------------

					Dim expectedCenter As New PointD(
						radius * (1.0R + Math.Cos(angle)) /
							Math.Sin(angle),
						side * radius)

					Dim tangentDistance As Double =
						expectedCenter.X

					Dim expectedFirstTangent As New PointD(
						tangentDistance,
						0.0R)

					Dim projection As Double =
						expectedCenter.X * ux +
						expectedCenter.Y * uy

					Dim expectedSecondTangent As New PointD(
						projection * ux,
						projection * uy)

					Dim expectedClockwise As Boolean =
						side > 0.0R

					Dim expectedStartAngle As Double =
						If(expectedClockwise,
						   1.5R * Math.PI,
						   0.5R * Math.PI)

					Dim expectedSweep As Double =
						Math.PI - angle

					Dim expectedEndAngle As Double =
						If(expectedClockwise,
						   expectedStartAngle - expectedSweep,
						   expectedStartAngle + expectedSweep)

					If expectedEndAngle < 0.0R Then
						expectedEndAngle += twoPi
					End If

					If expectedEndAngle >= twoPi Then
						expectedEndAngle -= twoPi
					End If

					For Each firstExtend As Boolean In
						New Boolean() {False, True}

						For Each secondExtend As Boolean In
							New Boolean() {False, True}

							'----------------------------------------
							' Establish original near endpoints.
							'----------------------------------------

							Dim firstStartDistance As Double =
								If(firstExtend,
								   (tangentDistance + lineLength) / 2.0R,
								   tangentDistance / 2.0R)

							Dim secondStartDistance As Double =
								If(secondExtend,
								   (projection + lineLength) / 2.0R,
								   projection / 2.0R)

							Dim firstNear As New PointD(
								firstStartDistance,
								0.0R)

							Dim firstFar As New PointD(
								lineLength,
								0.0R)

							Dim secondNear As New PointD(
								secondStartDistance * ux,
								secondStartDistance * uy)

							Dim secondFar As New PointD(
								lineLength * ux,
								lineLength * uy)

							'----------------------------------------
							' Establish graphical picks.
							'
							' Picks remain unchanged regardless of
							' original endpoint orientation.
							'----------------------------------------

							Dim firstPick As New PointD(
								(firstNear.X + firstFar.X) / 2.0R,
								(firstNear.Y + firstFar.Y) / 2.0R)

							Dim secondPick As New PointD(
								(secondNear.X + secondFar.X) / 2.0R,
								(secondNear.Y + secondFar.Y) / 2.0R)

							For Each firstReversed As Boolean In
								New Boolean() {False, True}

								For Each secondReversed As Boolean In
									New Boolean() {False, True}

									configuration += 1

									Dim testName As String =
										$"D.{configuration} - " &
										$"{angleDegrees:F4} Degrees - " &
										$"{If(side > 0.0R, "CW", "CCW")} - " &
										$"{If(firstExtend, "Extend", "Trim")}/" &
										$"{If(secondExtend, "Extend", "Trim")} - " &
										$"{If(firstReversed, "Reversed", "Original")}/" &
										$"{If(secondReversed, "Reversed", "Original")}"

									'--------------------------------
									' Establish original endpoints
									' in the requested orientation.
									'--------------------------------

									Dim firstStart As PointD =
										If(firstReversed,
										   firstFar,
										   firstNear)

									Dim firstEnd As PointD =
										If(firstReversed,
										   firstNear,
										   firstFar)

									Dim secondStart As PointD =
										If(secondReversed,
										   secondFar,
										   secondNear)

									Dim secondEnd As PointD =
										If(secondReversed,
										   secondNear,
										   secondFar)

									'--------------------------------
									' Establish expected replacement
									' endpoint orientation.
									'--------------------------------

									Dim expectedFirstStart As PointD =
										If(firstReversed,
										   firstFar,
										   expectedFirstTangent)

									Dim expectedFirstEnd As PointD =
										If(firstReversed,
										   expectedFirstTangent,
										   firstFar)

									Dim expectedSecondStart As PointD =
										If(secondReversed,
										   secondFar,
										   expectedSecondTangent)

									Dim expectedSecondEnd As PointD =
										If(secondReversed,
										   expectedSecondTangent,
										   secondFar)

									'--------------------------------
									' Declare calculation outputs.
									'--------------------------------

									Dim replacementFirstStart As PointD
									Dim replacementFirstEnd As PointD

									Dim replacementSecondStart As PointD
									Dim replacementSecondEnd As PointD

									Dim center As PointD
									Dim startAngle As Double
									Dim endAngle As Double
									Dim isClockwise As Boolean

									'--------------------------------
									' Execute Fillet calculation.
									'--------------------------------

									Dim result As Boolean =
										TryCalculateLineLineFillet(
											firstStart,
											firstEnd,
											firstPick,
											secondStart,
											secondEnd,
											secondPick,
											radius,
											replacementFirstStart,
											replacementFirstEnd,
											replacementSecondStart,
											replacementSecondEnd,
											center,
											startAngle,
											endAngle,
											isClockwise)

									AssertFilletRegression(
										result,
										testName & " - Construction accepted",
										passed,
										failed)

									If Not result Then Continue For

									'--------------------------------
									' Validate replacement endpoints.
									'
									' Unchanged endpoints must remain
									' exactly equal to the originals.
									'--------------------------------

									AssertFilletRegression(
										FilletTestPointsEqual(
											replacementFirstStart,
											expectedFirstStart,
											If(firstReversed,
											   0.0R,
											   tolerance)),
										testName & " - First StartPoint",
										passed,
										failed)

									AssertFilletRegression(
										FilletTestPointsEqual(
											replacementFirstEnd,
											expectedFirstEnd,
											If(firstReversed,
											   tolerance,
											   0.0R)),
										testName & " - First EndPoint",
										passed,
										failed)

									AssertFilletRegression(
										FilletTestPointsEqual(
											replacementSecondStart,
											expectedSecondStart,
											If(secondReversed,
											   0.0R,
											   tolerance)),
										testName & " - Second StartPoint",
										passed,
										failed)

									AssertFilletRegression(
										FilletTestPointsEqual(
											replacementSecondEnd,
											expectedSecondEnd,
											If(secondReversed,
											   tolerance,
											   0.0R)),
										testName & " - Second EndPoint",
										passed,
										failed)

									'--------------------------------
									' Validate Fillet center.
									'--------------------------------

									AssertFilletRegression(
										FilletTestPointsEqual(
											center,
											expectedCenter),
										testName & " - Fillet center",
										passed,
										failed)

									'--------------------------------
									' Validate arc parameters.
									'--------------------------------

									AssertFilletRegression(
										Math.Abs(
											startAngle -
											expectedStartAngle) <= tolerance,
										testName & " - Start angle",
										passed,
										failed)

									AssertFilletRegression(
										Math.Abs(
											endAngle -
											expectedEndAngle) <= tolerance,
										testName & " - End angle",
										passed,
										failed)

									AssertFilletRegression(
										isClockwise = expectedClockwise,
										testName & " - Arc direction",
										passed,
										failed)

									Dim sweep As Double =
										GetDirectedArcSweep(
											startAngle,
											endAngle,
											isClockwise)

									AssertFilletRegression(
										Math.Abs(
											sweep -
											expectedSweep) <= tolerance,
										testName & " - Arc sweep",
										passed,
										failed)

									'--------------------------------
									' Identify actual tangent endpoints.
									'--------------------------------

									Dim actualFirstTangent As PointD =
										If(firstReversed,
										   replacementFirstEnd,
										   replacementFirstStart)

									Dim actualSecondTangent As PointD =
										If(secondReversed,
										   replacementSecondEnd,
										   replacementSecondStart)

									'--------------------------------
									' Independently reconstruct
									' Fillet arc endpoints.
									'--------------------------------

									Dim arcStart As New PointD(
										center.X +
											radius * Math.Cos(startAngle),
										center.Y +
											radius * Math.Sin(startAngle))

									Dim arcEnd As New PointD(
										center.X +
											radius * Math.Cos(endAngle),
										center.Y +
											radius * Math.Sin(endAngle))

									AssertFilletRegression(
										FilletTestPointsEqual(
											arcStart,
											actualFirstTangent),
										testName & " - Arc start continuity",
										passed,
										failed)

									AssertFilletRegression(
										FilletTestPointsEqual(
											arcEnd,
											actualSecondTangent),
										testName & " - Arc end continuity",
										passed,
										failed)

									'--------------------------------
									' Calculate replacement vectors.
									'--------------------------------

									Dim dx1 As Double =
										replacementFirstEnd.X -
										replacementFirstStart.X

									Dim dy1 As Double =
										replacementFirstEnd.Y -
										replacementFirstStart.Y

									Dim dx2 As Double =
										replacementSecondEnd.X -
										replacementSecondStart.X

									Dim dy2 As Double =
										replacementSecondEnd.Y -
										replacementSecondStart.Y

									Dim firstLength As Double =
										Math.Sqrt(
											dx1 * dx1 + dy1 * dy1)

									Dim secondLength As Double =
										Math.Sqrt(
											dx2 * dx2 + dy2 * dy2)

									'--------------------------------
									' Validate replacement lengths.
									'--------------------------------

									AssertFilletRegression(
										Math.Abs(
											firstLength -
											(lineLength - tangentDistance)) <=
											tolerance,
										testName & " - First replacement length",
										passed,
										failed)

									AssertFilletRegression(
										Math.Abs(
											secondLength -
											(lineLength - projection)) <=
											tolerance,
										testName & " - Second replacement length",
										passed,
										failed)

									'--------------------------------
									' Calculate original line vectors.
									'--------------------------------

									Dim originalDx1 As Double =
										firstEnd.X - firstStart.X

									Dim originalDy1 As Double =
										firstEnd.Y - firstStart.Y

									Dim originalDx2 As Double =
										secondEnd.X - secondStart.X

									Dim originalDy2 As Double =
										secondEnd.Y - secondStart.Y

									'--------------------------------
									' Validate preservation of original
									' endpoint orientation.
									'--------------------------------

									AssertFilletRegression(
										dx1 * originalDx1 +
										dy1 * originalDy1 > 0.0R AndAlso
										Math.Abs(
											dx1 * originalDy1 -
											dy1 * originalDx1) <= tolerance,
										testName & " - First line orientation",
										passed,
										failed)

									AssertFilletRegression(
										dx2 * originalDx2 +
										dy2 * originalDy2 > 0.0R AndAlso
										Math.Abs(
											dx2 * originalDy2 -
											dy2 * originalDx2) <= tolerance,
										testName & " - Second line orientation",
										passed,
										failed)

									'--------------------------------
									' Calculate radial vectors.
									'--------------------------------

									Dim rx1 As Double =
										actualFirstTangent.X - center.X

									Dim ry1 As Double =
										actualFirstTangent.Y - center.Y

									Dim rx2 As Double =
										actualSecondTangent.X - center.X

									Dim ry2 As Double =
										actualSecondTangent.Y - center.Y

									Dim firstRadius As Double =
										Math.Sqrt(
											rx1 * rx1 + ry1 * ry1)

									Dim secondRadius As Double =
										Math.Sqrt(
											rx2 * rx2 + ry2 * ry2)

									'--------------------------------
									' Validate radial distances.
									'--------------------------------

									AssertFilletRegression(
										Math.Abs(
											firstRadius - radius) <= tolerance,
										testName & " - First radial distance",
										passed,
										failed)

									AssertFilletRegression(
										Math.Abs(
											secondRadius - radius) <= tolerance,
										testName & " - Second radial distance",
										passed,
										failed)

									'--------------------------------
									' Independently validate tangency.
									'--------------------------------

									AssertFilletRegression(
										Math.Abs(
											rx1 * dx1 +
											ry1 * dy1) <= tolerance,
										testName & " - First line tangency",
										passed,
										failed)

									AssertFilletRegression(
										Math.Abs(
											rx2 * dx2 +
											ry2 * dy2) <= tolerance,
										testName & " - Second line tangency",
										passed,
										failed)

									'--------------------------------
									' Calculate original line lengths.
									'--------------------------------

									Dim originalFirstLength As Double =
										Math.Sqrt(
											originalDx1 * originalDx1 +
											originalDy1 * originalDy1)

									Dim originalSecondLength As Double =
										Math.Sqrt(
											originalDx2 * originalDx2 +
											originalDy2 * originalDy2)

									'--------------------------------
									' Validate required Trim/Extend
									' operation independently of
									' original endpoint orientation.
									'--------------------------------

									AssertFilletRegression(
										If(firstExtend,
										   firstLength > originalFirstLength,
										   firstLength < originalFirstLength),
										testName & " - First Trim/Extend",
										passed,
										failed)

									AssertFilletRegression(
										If(secondExtend,
										   secondLength > originalSecondLength,
										   secondLength < originalSecondLength),
										testName & " - Second Trim/Extend",
										passed,
										failed)

								Next

							Next

						Next

					Next

				Next

			Next

			System.Diagnostics.Debug.WriteLine(
				"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP D CONFIGURATIONS: {configuration}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP D PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP D FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP D TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

		End Sub

		Public Shared Sub TestFilletLineLineGroupE()

			Const tolerance As Double = 0.000000001R
			Const radius As Double = 1.0R
			Const lineLength As Double = 10.0R
			Const twoPi As Double = 2.0R * Math.PI

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim configuration As Integer = 0

			Dim includedAngles As Double() = {
				15.0R, 30.0R, 45.0R, 60.0R, 75.0R,
				90.0R,
				105.0R, 120.0R, 135.0R, 150.0R, 165.0R
			}

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			System.Diagnostics.Debug.WriteLine(
				"FILLET LINE/LINE GROUP E - SELECTION ORDER")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			For Each angleDegrees As Double In includedAngles

				For Each side As Double In New Double() {1.0R, -1.0R}

					Dim angle As Double =
						angleDegrees * Math.PI / 180.0R

					Dim ux As Double = Math.Cos(angle)
					Dim uy As Double = side * Math.Sin(angle)

					'--------------------------------------------
					' Independently calculate expected geometry.
					'--------------------------------------------

					Dim expectedCenter As New PointD(
						radius * (1.0R + Math.Cos(angle)) /
							Math.Sin(angle),
						side * radius)

					Dim tangentDistance As Double =
						expectedCenter.X

					Dim expectedFirstTangent As New PointD(
						tangentDistance,
						0.0R)

					Dim projection As Double =
						expectedCenter.X * ux +
						expectedCenter.Y * uy

					Dim expectedSecondTangent As New PointD(
						projection * ux,
						projection * uy)

					'--------------------------------------------
					' Establish expected arc parameters for
					' the original entity selection order.
					'--------------------------------------------

					Dim originalExpectedClockwise As Boolean =
						side > 0.0R

					Dim originalExpectedStartAngle As Double =
						If(originalExpectedClockwise,
						   1.5R * Math.PI,
						   0.5R * Math.PI)

					Dim expectedSweep As Double =
						Math.PI - angle

					Dim originalExpectedEndAngle As Double =
						If(originalExpectedClockwise,
						   originalExpectedStartAngle - expectedSweep,
						   originalExpectedStartAngle + expectedSweep)

					If originalExpectedEndAngle < 0.0R Then
						originalExpectedEndAngle += twoPi
					End If

					If originalExpectedEndAngle >= twoPi Then
						originalExpectedEndAngle -= twoPi
					End If

					For Each firstExtend As Boolean In
						New Boolean() {False, True}

						For Each secondExtend As Boolean In
							New Boolean() {False, True}

							'----------------------------------------
							' Establish original near endpoints.
							'----------------------------------------

							Dim firstStartDistance As Double =
								If(firstExtend,
								   (tangentDistance + lineLength) / 2.0R,
								   tangentDistance / 2.0R)

							Dim secondStartDistance As Double =
								If(secondExtend,
								   (projection + lineLength) / 2.0R,
								   projection / 2.0R)

							Dim firstNear As New PointD(
								firstStartDistance,
								0.0R)

							Dim firstFar As New PointD(
								lineLength,
								0.0R)

							Dim secondNear As New PointD(
								secondStartDistance * ux,
								secondStartDistance * uy)

							Dim secondFar As New PointD(
								lineLength * ux,
								lineLength * uy)

							'----------------------------------------
							' Establish physical graphical picks.
							'----------------------------------------

							Dim firstPick As New PointD(
								(firstNear.X + firstFar.X) / 2.0R,
								(firstNear.Y + firstFar.Y) / 2.0R)

							Dim secondPick As New PointD(
								(secondNear.X + secondFar.X) / 2.0R,
								(secondNear.Y + secondFar.Y) / 2.0R)

							For Each firstReversed As Boolean In
								New Boolean() {False, True}

								For Each secondReversed As Boolean In
									New Boolean() {False, True}

									'--------------------------------
									' Establish original endpoint
									' orientation.
									'--------------------------------

									Dim firstStart As PointD =
										If(firstReversed,
										   firstFar,
										   firstNear)

									Dim firstEnd As PointD =
										If(firstReversed,
										   firstNear,
										   firstFar)

									Dim secondStart As PointD =
										If(secondReversed,
										   secondFar,
										   secondNear)

									Dim secondEnd As PointD =
										If(secondReversed,
										   secondNear,
										   secondFar)

									'--------------------------------
									' Establish expected replacement
									' endpoints for each physical line.
									'--------------------------------

									Dim expectedFirstStart As PointD =
										If(firstReversed,
										   firstFar,
										   expectedFirstTangent)

									Dim expectedFirstEnd As PointD =
										If(firstReversed,
										   expectedFirstTangent,
										   firstFar)

									Dim expectedSecondStart As PointD =
										If(secondReversed,
										   secondFar,
										   expectedSecondTangent)

									Dim expectedSecondEnd As PointD =
										If(secondReversed,
										   expectedSecondTangent,
										   secondFar)

									For Each selectionReversed As Boolean In
										New Boolean() {False, True}

										configuration += 1

										Dim testName As String =
											$"E.{configuration} - " &
											$"{angleDegrees:F4} Degrees - " &
											$"{If(side > 0.0R, "CW", "CCW")} - " &
											$"{If(firstExtend, "Extend", "Trim")}/" &
											$"{If(secondExtend, "Extend", "Trim")} - " &
											$"{If(firstReversed, "Reversed", "Original")}/" &
											$"{If(secondReversed, "Reversed", "Original")} - " &
											$"{If(selectionReversed, "Selection 2/1", "Selection 1/2")}"

										'----------------------------
										' Establish expected arc
										' parameters for this
										' selection order.
										'----------------------------

										Dim expectedStartAngle As Double =
											If(selectionReversed,
											   originalExpectedEndAngle,
											   originalExpectedStartAngle)

										Dim expectedEndAngle As Double =
											If(selectionReversed,
											   originalExpectedStartAngle,
											   originalExpectedEndAngle)

										Dim expectedClockwise As Boolean =
											If(selectionReversed,
											   Not originalExpectedClockwise,
											   originalExpectedClockwise)

										'----------------------------
										' Declare calculation outputs.
										'
										' These variables always
										' represent the physical
										' identity of each line.
										'----------------------------

										Dim replacementFirstStart As PointD
										Dim replacementFirstEnd As PointD

										Dim replacementSecondStart As PointD
										Dim replacementSecondEnd As PointD

										Dim center As PointD
										Dim startAngle As Double
										Dim endAngle As Double
										Dim isClockwise As Boolean

										Dim result As Boolean

										'----------------------------
										' Execute Fillet calculation
										' using the requested entity
										' selection order.
										'----------------------------

										If selectionReversed Then

											result =
												TryCalculateLineLineFillet(
													secondStart,
													secondEnd,
													secondPick,
													firstStart,
													firstEnd,
													firstPick,
													radius,
													replacementSecondStart,
													replacementSecondEnd,
													replacementFirstStart,
													replacementFirstEnd,
													center,
													startAngle,
													endAngle,
													isClockwise)

										Else

											result =
												TryCalculateLineLineFillet(
													firstStart,
													firstEnd,
													firstPick,
													secondStart,
													secondEnd,
													secondPick,
													radius,
													replacementFirstStart,
													replacementFirstEnd,
													replacementSecondStart,
													replacementSecondEnd,
													center,
													startAngle,
													endAngle,
													isClockwise)

										End If

										AssertFilletRegression(
											result,
											testName & " - Construction accepted",
											passed,
											failed)

										If Not result Then Continue For

										'----------------------------
										' Validate physical line
										' replacement endpoints.
										'----------------------------

										AssertFilletRegression(
											FilletTestPointsEqual(
												replacementFirstStart,
												expectedFirstStart,
												If(firstReversed,
												   0.0R,
												   tolerance)),
											testName & " - First StartPoint",
											passed,
											failed)

										AssertFilletRegression(
											FilletTestPointsEqual(
												replacementFirstEnd,
												expectedFirstEnd,
												If(firstReversed,
												   tolerance,
												   0.0R)),
											testName & " - First EndPoint",
											passed,
											failed)

										AssertFilletRegression(
											FilletTestPointsEqual(
												replacementSecondStart,
												expectedSecondStart,
												If(secondReversed,
												   0.0R,
												   tolerance)),
											testName & " - Second StartPoint",
											passed,
											failed)

										AssertFilletRegression(
											FilletTestPointsEqual(
												replacementSecondEnd,
												expectedSecondEnd,
												If(secondReversed,
												   tolerance,
												   0.0R)),
											testName & " - Second EndPoint",
											passed,
											failed)

										'----------------------------
										' Validate unchanged physical
										' Fillet center.
										'----------------------------

										AssertFilletRegression(
											FilletTestPointsEqual(
												center,
												expectedCenter),
											testName & " - Fillet center",
											passed,
											failed)

										'----------------------------
										' Validate selection-dependent
										' arc parameters.
										'----------------------------

										AssertFilletRegression(
											Math.Abs(
												startAngle -
												expectedStartAngle) <= tolerance,
											testName & " - Start angle",
											passed,
											failed)

										AssertFilletRegression(
											Math.Abs(
												endAngle -
												expectedEndAngle) <= tolerance,
											testName & " - End angle",
											passed,
											failed)

										AssertFilletRegression(
											isClockwise = expectedClockwise,
											testName & " - Arc direction",
											passed,
											failed)

										Dim sweep As Double =
											GetDirectedArcSweep(
												startAngle,
												endAngle,
												isClockwise)

										AssertFilletRegression(
											Math.Abs(
												sweep -
												expectedSweep) <= tolerance,
											testName & " - Arc sweep",
											passed,
											failed)

										'----------------------------
										' Identify physical tangent
										' endpoints.
										'----------------------------

										Dim actualFirstTangent As PointD =
											If(firstReversed,
											   replacementFirstEnd,
											   replacementFirstStart)

										Dim actualSecondTangent As PointD =
											If(secondReversed,
											   replacementSecondEnd,
											   replacementSecondStart)

										'----------------------------
										' Determine expected arc
										' endpoint connectivity for
										' the selected entity order.
										'----------------------------

										Dim expectedArcStart As PointD =
											If(selectionReversed,
											   actualSecondTangent,
											   actualFirstTangent)

										Dim expectedArcEnd As PointD =
											If(selectionReversed,
											   actualFirstTangent,
											   actualSecondTangent)

										'----------------------------
										' Independently reconstruct
										' Fillet arc endpoints.
										'----------------------------

										Dim arcStart As New PointD(
											center.X +
												radius * Math.Cos(startAngle),
											center.Y +
												radius * Math.Sin(startAngle))

										Dim arcEnd As New PointD(
											center.X +
												radius * Math.Cos(endAngle),
											center.Y +
												radius * Math.Sin(endAngle))

										AssertFilletRegression(
											FilletTestPointsEqual(
												arcStart,
												expectedArcStart),
											testName & " - Arc start continuity",
											passed,
											failed)

										AssertFilletRegression(
											FilletTestPointsEqual(
												arcEnd,
												expectedArcEnd),
											testName & " - Arc end continuity",
											passed,
											failed)

										'----------------------------
										' Calculate replacement
										' physical line vectors.
										'----------------------------

										Dim dx1 As Double =
											replacementFirstEnd.X -
											replacementFirstStart.X

										Dim dy1 As Double =
											replacementFirstEnd.Y -
											replacementFirstStart.Y

										Dim dx2 As Double =
											replacementSecondEnd.X -
											replacementSecondStart.X

										Dim dy2 As Double =
											replacementSecondEnd.Y -
											replacementSecondStart.Y

										Dim firstLength As Double =
											Math.Sqrt(
												dx1 * dx1 + dy1 * dy1)

										Dim secondLength As Double =
											Math.Sqrt(
												dx2 * dx2 + dy2 * dy2)

										'----------------------------
										' Validate replacement lengths.
										'----------------------------

										AssertFilletRegression(
											Math.Abs(
												firstLength -
												(lineLength - tangentDistance)) <=
												tolerance,
											testName & " - First replacement length",
											passed,
											failed)

										AssertFilletRegression(
											Math.Abs(
												secondLength -
												(lineLength - projection)) <=
												tolerance,
											testName & " - Second replacement length",
											passed,
											failed)

										'----------------------------
										' Calculate original vectors.
										'----------------------------

										Dim originalDx1 As Double =
											firstEnd.X - firstStart.X

										Dim originalDy1 As Double =
											firstEnd.Y - firstStart.Y

										Dim originalDx2 As Double =
											secondEnd.X - secondStart.X

										Dim originalDy2 As Double =
											secondEnd.Y - secondStart.Y

										'----------------------------
										' Validate preservation of
										' original physical line
										' orientation.
										'----------------------------

										AssertFilletRegression(
											dx1 * originalDx1 +
											dy1 * originalDy1 > 0.0R AndAlso
											Math.Abs(
												dx1 * originalDy1 -
												dy1 * originalDx1) <= tolerance,
											testName & " - First line orientation",
											passed,
											failed)

										AssertFilletRegression(
											dx2 * originalDx2 +
											dy2 * originalDy2 > 0.0R AndAlso
											Math.Abs(
												dx2 * originalDy2 -
												dy2 * originalDx2) <= tolerance,
											testName & " - Second line orientation",
											passed,
											failed)

										'----------------------------
										' Calculate radial vectors.
										'----------------------------

										Dim rx1 As Double =
											actualFirstTangent.X - center.X

										Dim ry1 As Double =
											actualFirstTangent.Y - center.Y

										Dim rx2 As Double =
											actualSecondTangent.X - center.X

										Dim ry2 As Double =
											actualSecondTangent.Y - center.Y

										Dim firstRadius As Double =
											Math.Sqrt(
												rx1 * rx1 + ry1 * ry1)

										Dim secondRadius As Double =
											Math.Sqrt(
												rx2 * rx2 + ry2 * ry2)

										'----------------------------
										' Validate radial distances.
										'----------------------------

										AssertFilletRegression(
											Math.Abs(
												firstRadius - radius) <= tolerance,
											testName & " - First radial distance",
											passed,
											failed)

										AssertFilletRegression(
											Math.Abs(
												secondRadius - radius) <= tolerance,
											testName & " - Second radial distance",
											passed,
											failed)

										'----------------------------
										' Independently validate
										' physical line tangency.
										'----------------------------

										AssertFilletRegression(
											Math.Abs(
												rx1 * dx1 +
												ry1 * dy1) <= tolerance,
											testName & " - First line tangency",
											passed,
											failed)

										AssertFilletRegression(
											Math.Abs(
												rx2 * dx2 +
												ry2 * dy2) <= tolerance,
											testName & " - Second line tangency",
											passed,
											failed)

										'----------------------------
										' Calculate original lengths.
										'----------------------------

										Dim originalFirstLength As Double =
											Math.Sqrt(
												originalDx1 * originalDx1 +
												originalDy1 * originalDy1)

										Dim originalSecondLength As Double =
											Math.Sqrt(
												originalDx2 * originalDx2 +
												originalDy2 * originalDy2)

										'----------------------------
										' Validate physical Trim/Extend
										' operations independently of
										' entity selection order.
										'----------------------------

										AssertFilletRegression(
											If(firstExtend,
											   firstLength > originalFirstLength,
											   firstLength < originalFirstLength),
											testName & " - First Trim/Extend",
											passed,
											failed)

										AssertFilletRegression(
											If(secondExtend,
											   secondLength > originalSecondLength,
											   secondLength < originalSecondLength),
											testName & " - Second Trim/Extend",
											passed,
											failed)

									Next

								Next

							Next

						Next

					Next

				Next

			Next

			System.Diagnostics.Debug.WriteLine(
				"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP E CONFIGURATIONS: {configuration}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP E PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP E FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP E TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

		End Sub

		Public Shared Sub TestFilletLineLineGroupF()

			Const tolerance As Double = 0.000000001R
			Const radius As Double = 1.0R
			Const lineLength As Double = 10.0R
			Const twoPi As Double = 2.0R * Math.PI

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim configuration As Integer = 0

			Dim includedAngles As Double() = {
				15.0R, 30.0R, 45.0R, 60.0R, 75.0R,
				90.0R,
				105.0R, 120.0R, 135.0R, 150.0R, 165.0R
			}

			Dim endpointPositions As Integer() = {-1, 0, 1}

			Dim positionDescriptions As String() = {
				"Before",
				"At",
				"Beyond"
			}

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			System.Diagnostics.Debug.WriteLine(
				"FILLET LINE/LINE GROUP F - GEOMETRIC RELATIONSHIPS")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			For Each angleDegrees As Double In includedAngles

				For Each side As Double In New Double() {1.0R, -1.0R}

					Dim angle As Double =
						angleDegrees * Math.PI / 180.0R

					Dim ux As Double = Math.Cos(angle)
					Dim uy As Double = side * Math.Sin(angle)

					'--------------------------------------------
					' Independently calculate expected geometry.
					'--------------------------------------------

					Dim expectedCenter As New PointD(
						radius * (1.0R + Math.Cos(angle)) /
							Math.Sin(angle),
						side * radius)

					Dim tangentDistance As Double =
						expectedCenter.X

					Dim expectedFirstTangent As New PointD(
						tangentDistance,
						0.0R)

					Dim projection As Double =
						expectedCenter.X * ux +
						expectedCenter.Y * uy

					Dim expectedSecondTangent As New PointD(
						projection * ux,
						projection * uy)

					'--------------------------------------------
					' Establish expected original arc parameters.
					'--------------------------------------------

					Dim originalExpectedClockwise As Boolean =
						side > 0.0R

					Dim originalExpectedStartAngle As Double =
						If(originalExpectedClockwise,
						   1.5R * Math.PI,
						   0.5R * Math.PI)

					Dim expectedSweep As Double =
						Math.PI - angle

					Dim originalExpectedEndAngle As Double =
						If(originalExpectedClockwise,
						   originalExpectedStartAngle - expectedSweep,
						   originalExpectedStartAngle + expectedSweep)

					If originalExpectedEndAngle < 0.0R Then
						originalExpectedEndAngle += twoPi
					End If

					If originalExpectedEndAngle >= twoPi Then
						originalExpectedEndAngle -= twoPi
					End If

					For Each firstPosition As Integer In endpointPositions

						For Each secondPosition As Integer In endpointPositions

							'----------------------------------------
							' Establish first near endpoint position
							' relative to theoretical intersection.
							'----------------------------------------

							Dim firstStartDistance As Double

							Select Case firstPosition

								Case -1

									firstStartDistance =
										-tangentDistance / 2.0R

								Case 0

									firstStartDistance = 0.0R

								Case Else

									firstStartDistance =
										(tangentDistance +
										 lineLength) / 2.0R

							End Select

							'----------------------------------------
							' Establish second near endpoint position
							' relative to theoretical intersection.
							'----------------------------------------

							Dim secondStartDistance As Double

							Select Case secondPosition

								Case -1

									secondStartDistance =
										-projection / 2.0R

								Case 0

									secondStartDistance = 0.0R

								Case Else

									secondStartDistance =
										(projection +
										 lineLength) / 2.0R

							End Select

							'----------------------------------------
							' Determine expected Trim/Extend
							' operation for each physical line.
							'----------------------------------------

							Dim firstExtend As Boolean =
								firstPosition = 1

							Dim secondExtend As Boolean =
								secondPosition = 1

							'----------------------------------------
							' Establish original physical geometry.
							'----------------------------------------

							Dim firstNear As New PointD(
								firstStartDistance,
								0.0R)

							Dim firstFar As New PointD(
								lineLength,
								0.0R)

							Dim secondNear As New PointD(
								secondStartDistance * ux,
								secondStartDistance * uy)

							Dim secondFar As New PointD(
								lineLength * ux,
								lineLength * uy)

							'----------------------------------------
							' Establish graphical picks on the
							' original finite line segments.
							'
							' Picks are positioned between the
							' expected tangent and far endpoint,
							' while remaining on original geometry.
							'----------------------------------------

							Dim firstPickDistance As Double =
								(Math.Max(
									firstStartDistance,
									tangentDistance) +
								 lineLength) / 2.0R

							Dim secondPickDistance As Double =
								(Math.Max(
									secondStartDistance,
									projection) +
								 lineLength) / 2.0R

							Dim firstPick As New PointD(
								firstPickDistance,
								0.0R)

							Dim secondPick As New PointD(
								secondPickDistance * ux,
								secondPickDistance * uy)

							For Each firstReversed As Boolean In
								New Boolean() {False, True}

								For Each secondReversed As Boolean In
									New Boolean() {False, True}

									'--------------------------------
									' Establish original endpoint
									' orientation.
									'--------------------------------

									Dim firstStart As PointD =
										If(firstReversed,
										   firstFar,
										   firstNear)

									Dim firstEnd As PointD =
										If(firstReversed,
										   firstNear,
										   firstFar)

									Dim secondStart As PointD =
										If(secondReversed,
										   secondFar,
										   secondNear)

									Dim secondEnd As PointD =
										If(secondReversed,
										   secondNear,
										   secondFar)

									'--------------------------------
									' Establish expected replacement
									' endpoints for each physical line.
									'--------------------------------

									Dim expectedFirstStart As PointD =
										If(firstReversed,
										   firstFar,
										   expectedFirstTangent)

									Dim expectedFirstEnd As PointD =
										If(firstReversed,
										   expectedFirstTangent,
										   firstFar)

									Dim expectedSecondStart As PointD =
										If(secondReversed,
										   secondFar,
										   expectedSecondTangent)

									Dim expectedSecondEnd As PointD =
										If(secondReversed,
										   expectedSecondTangent,
										   secondFar)

									For Each selectionReversed As Boolean In
										New Boolean() {False, True}

										configuration += 1

										Dim testName As String =
											$"F.{configuration} - " &
											$"{angleDegrees:F4} Degrees - " &
											$"{If(side > 0.0R, "CW", "CCW")} - " &
											$"{positionDescriptions(firstPosition + 1)}/" &
											$"{positionDescriptions(secondPosition + 1)} - " &
											$"{If(firstReversed, "Reversed", "Original")}/" &
											$"{If(secondReversed, "Reversed", "Original")} - " &
											$"{If(selectionReversed, "Selection 2/1", "Selection 1/2")}"

										'----------------------------
										' Establish expected arc
										' parameters for the current
										' entity selection order.
										'----------------------------

										Dim expectedStartAngle As Double =
											If(selectionReversed,
											   originalExpectedEndAngle,
											   originalExpectedStartAngle)

										Dim expectedEndAngle As Double =
											If(selectionReversed,
											   originalExpectedStartAngle,
											   originalExpectedEndAngle)

										Dim expectedClockwise As Boolean =
											If(selectionReversed,
											   Not originalExpectedClockwise,
											   originalExpectedClockwise)

										'----------------------------
										' Declare calculation outputs.
										'----------------------------

										Dim replacementFirstStart As PointD
										Dim replacementFirstEnd As PointD

										Dim replacementSecondStart As PointD
										Dim replacementSecondEnd As PointD

										Dim center As PointD
										Dim startAngle As Double
										Dim endAngle As Double
										Dim isClockwise As Boolean

										Dim result As Boolean

										'----------------------------
										' Execute Fillet calculation.
										'----------------------------

										If selectionReversed Then

											result =
												TryCalculateLineLineFillet(
													secondStart,
													secondEnd,
													secondPick,
													firstStart,
													firstEnd,
													firstPick,
													radius,
													replacementSecondStart,
													replacementSecondEnd,
													replacementFirstStart,
													replacementFirstEnd,
													center,
													startAngle,
													endAngle,
													isClockwise)

										Else

											result =
												TryCalculateLineLineFillet(
													firstStart,
													firstEnd,
													firstPick,
													secondStart,
													secondEnd,
													secondPick,
													radius,
													replacementFirstStart,
													replacementFirstEnd,
													replacementSecondStart,
													replacementSecondEnd,
													center,
													startAngle,
													endAngle,
													isClockwise)

										End If

										AssertFilletRegression(
											result,
											testName & " - Construction accepted",
											passed,
											failed)

										If Not result Then Continue For

										'----------------------------
										' Validate replacement
										' endpoints and preservation
										' of unchanged endpoints.
										'----------------------------

										AssertFilletRegression(
											FilletTestPointsEqual(
												replacementFirstStart,
												expectedFirstStart,
												If(firstReversed,
												   0.0R,
												   tolerance)),
											testName & " - First StartPoint",
											passed,
											failed)

										AssertFilletRegression(
											FilletTestPointsEqual(
												replacementFirstEnd,
												expectedFirstEnd,
												If(firstReversed,
												   tolerance,
												   0.0R)),
											testName & " - First EndPoint",
											passed,
											failed)

										AssertFilletRegression(
											FilletTestPointsEqual(
												replacementSecondStart,
												expectedSecondStart,
												If(secondReversed,
												   0.0R,
												   tolerance)),
											testName & " - Second StartPoint",
											passed,
											failed)

										AssertFilletRegression(
											FilletTestPointsEqual(
												replacementSecondEnd,
												expectedSecondEnd,
												If(secondReversed,
												   tolerance,
												   0.0R)),
											testName & " - Second EndPoint",
											passed,
											failed)

										'----------------------------
										' Validate Fillet center.
										'----------------------------

										AssertFilletRegression(
											FilletTestPointsEqual(
												center,
												expectedCenter),
											testName & " - Fillet center",
											passed,
											failed)

										'----------------------------
										' Validate arc parameters.
										'----------------------------

										AssertFilletRegression(
											Math.Abs(
												startAngle -
												expectedStartAngle) <= tolerance,
											testName & " - Start angle",
											passed,
											failed)

										AssertFilletRegression(
											Math.Abs(
												endAngle -
												expectedEndAngle) <= tolerance,
											testName & " - End angle",
											passed,
											failed)

										AssertFilletRegression(
											isClockwise = expectedClockwise,
											testName & " - Arc direction",
											passed,
											failed)

										Dim sweep As Double =
											GetDirectedArcSweep(
												startAngle,
												endAngle,
												isClockwise)

										AssertFilletRegression(
											Math.Abs(
												sweep -
												expectedSweep) <= tolerance,
											testName & " - Arc sweep",
											passed,
											failed)

										'----------------------------
										' Identify actual physical
										' tangent endpoints.
										'----------------------------

										Dim actualFirstTangent As PointD =
											If(firstReversed,
											   replacementFirstEnd,
											   replacementFirstStart)

										Dim actualSecondTangent As PointD =
											If(secondReversed,
											   replacementSecondEnd,
											   replacementSecondStart)

										'----------------------------
										' Establish expected arc
										' connectivity.
										'----------------------------

										Dim expectedArcStart As PointD =
											If(selectionReversed,
											   actualSecondTangent,
											   actualFirstTangent)

										Dim expectedArcEnd As PointD =
											If(selectionReversed,
											   actualFirstTangent,
											   actualSecondTangent)

										'----------------------------
										' Independently reconstruct
										' Fillet arc endpoints.
										'----------------------------

										Dim arcStart As New PointD(
											center.X +
												radius * Math.Cos(startAngle),
											center.Y +
												radius * Math.Sin(startAngle))

										Dim arcEnd As New PointD(
											center.X +
												radius * Math.Cos(endAngle),
											center.Y +
												radius * Math.Sin(endAngle))

										AssertFilletRegression(
											FilletTestPointsEqual(
												arcStart,
												expectedArcStart),
											testName & " - Arc start continuity",
											passed,
											failed)

										AssertFilletRegression(
											FilletTestPointsEqual(
												arcEnd,
												expectedArcEnd),
											testName & " - Arc end continuity",
											passed,
											failed)

										'----------------------------
										' Calculate replacement
										' physical line vectors.
										'----------------------------

										Dim dx1 As Double =
											replacementFirstEnd.X -
											replacementFirstStart.X

										Dim dy1 As Double =
											replacementFirstEnd.Y -
											replacementFirstStart.Y

										Dim dx2 As Double =
											replacementSecondEnd.X -
											replacementSecondStart.X

										Dim dy2 As Double =
											replacementSecondEnd.Y -
											replacementSecondStart.Y

										Dim firstLength As Double =
											Math.Sqrt(
												dx1 * dx1 + dy1 * dy1)

										Dim secondLength As Double =
											Math.Sqrt(
												dx2 * dx2 + dy2 * dy2)

										'----------------------------
										' Validate replacement lengths.
										'----------------------------

										AssertFilletRegression(
											Math.Abs(
												firstLength -
												(lineLength - tangentDistance)) <=
												tolerance,
											testName & " - First replacement length",
											passed,
											failed)

										AssertFilletRegression(
											Math.Abs(
												secondLength -
												(lineLength - projection)) <=
												tolerance,
											testName & " - Second replacement length",
											passed,
											failed)

										'----------------------------
										' Calculate original vectors.
										'----------------------------

										Dim originalDx1 As Double =
											firstEnd.X - firstStart.X

										Dim originalDy1 As Double =
											firstEnd.Y - firstStart.Y

										Dim originalDx2 As Double =
											secondEnd.X - secondStart.X

										Dim originalDy2 As Double =
											secondEnd.Y - secondStart.Y

										'----------------------------
										' Validate preservation of
										' original line orientation.
										'----------------------------

										AssertFilletRegression(
											dx1 * originalDx1 +
											dy1 * originalDy1 > 0.0R AndAlso
											Math.Abs(
												dx1 * originalDy1 -
												dy1 * originalDx1) <= tolerance,
											testName & " - First line orientation",
											passed,
											failed)

										AssertFilletRegression(
											dx2 * originalDx2 +
											dy2 * originalDy2 > 0.0R AndAlso
											Math.Abs(
												dx2 * originalDy2 -
												dy2 * originalDx2) <= tolerance,
											testName & " - Second line orientation",
											passed,
											failed)

										'----------------------------
										' Calculate radial vectors.
										'----------------------------

										Dim rx1 As Double =
											actualFirstTangent.X - center.X

										Dim ry1 As Double =
											actualFirstTangent.Y - center.Y

										Dim rx2 As Double =
											actualSecondTangent.X - center.X

										Dim ry2 As Double =
											actualSecondTangent.Y - center.Y

										Dim firstRadius As Double =
											Math.Sqrt(
												rx1 * rx1 + ry1 * ry1)

										Dim secondRadius As Double =
											Math.Sqrt(
												rx2 * rx2 + ry2 * ry2)

										'----------------------------
										' Validate radial distances.
										'----------------------------

										AssertFilletRegression(
											Math.Abs(
												firstRadius - radius) <= tolerance,
											testName & " - First radial distance",
											passed,
											failed)

										AssertFilletRegression(
											Math.Abs(
												secondRadius - radius) <= tolerance,
											testName & " - Second radial distance",
											passed,
											failed)

										'----------------------------
										' Independently validate
										' physical line tangency.
										'----------------------------

										AssertFilletRegression(
											Math.Abs(
												rx1 * dx1 +
												ry1 * dy1) <= tolerance,
											testName & " - First line tangency",
											passed,
											failed)

										AssertFilletRegression(
											Math.Abs(
												rx2 * dx2 +
												ry2 * dy2) <= tolerance,
											testName & " - Second line tangency",
											passed,
											failed)

										'----------------------------
										' Calculate original lengths.
										'----------------------------

										Dim originalFirstLength As Double =
											Math.Sqrt(
												originalDx1 * originalDx1 +
												originalDy1 * originalDy1)

										Dim originalSecondLength As Double =
											Math.Sqrt(
												originalDx2 * originalDx2 +
												originalDy2 * originalDy2)

										'----------------------------
										' Validate required Trim/Extend
										' operation for each physical
										' line independently of the
										' original geometric relationship.
										'----------------------------

										AssertFilletRegression(
											If(firstExtend,
											   firstLength > originalFirstLength,
											   firstLength < originalFirstLength),
											testName & " - First Trim/Extend",
											passed,
											failed)

										AssertFilletRegression(
											If(secondExtend,
											   secondLength > originalSecondLength,
											   secondLength < originalSecondLength),
											testName & " - Second Trim/Extend",
											passed,
											failed)

									Next

								Next

							Next

						Next

					Next

				Next

			Next

			System.Diagnostics.Debug.WriteLine(
				"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP F CONFIGURATIONS: {configuration}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP F PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP F FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP F TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

		End Sub

		Public Shared Sub TestFilletLineLineGroupG()

			Const tolerance As Double = 0.000000001R
			Const twoPi As Double = 2.0R * Math.PI

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim configuration As Integer = 0

			Dim radiusValues As Double() = {
				0.001R,
				0.01R,
				0.0625R,
				0.125R,
				0.25R,
				0.5R,
				1.0R,
				2.5R,
				10.0R,
				25.0R,
				100.0R
			}

			Dim includedAngles As Double() = {
				15.0R, 30.0R, 45.0R, 60.0R, 75.0R,
				90.0R,
				105.0R, 120.0R, 135.0R, 150.0R, 165.0R
			}

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			System.Diagnostics.Debug.WriteLine(
				"FILLET LINE/LINE GROUP G - RADIUS VARIATIONS")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			For Each radius As Double In radiusValues

				Dim lineLength As Double =
					radius * 10.0R

				For Each angleDegrees As Double In includedAngles

					For Each side As Double In New Double() {1.0R, -1.0R}

						Dim angle As Double =
							angleDegrees * Math.PI / 180.0R

						Dim ux As Double = Math.Cos(angle)
						Dim uy As Double = side * Math.Sin(angle)

						'--------------------------------------------
						' Independently calculate expected geometry.
						'--------------------------------------------

						Dim expectedCenter As New PointD(
							radius * (1.0R + Math.Cos(angle)) /
								Math.Sin(angle),
							side * radius)

						Dim tangentDistance As Double =
							expectedCenter.X

						Dim expectedFirstTangent As New PointD(
							tangentDistance,
							0.0R)

						Dim projection As Double =
							expectedCenter.X * ux +
							expectedCenter.Y * uy

						Dim expectedSecondTangent As New PointD(
							projection * ux,
							projection * uy)

						'--------------------------------------------
						' Establish expected original arc parameters.
						'--------------------------------------------

						Dim originalExpectedClockwise As Boolean =
							side > 0.0R

						Dim originalExpectedStartAngle As Double =
							If(originalExpectedClockwise,
							   1.5R * Math.PI,
							   0.5R * Math.PI)

						Dim expectedSweep As Double =
							Math.PI - angle

						Dim originalExpectedEndAngle As Double =
							If(originalExpectedClockwise,
							   originalExpectedStartAngle - expectedSweep,
							   originalExpectedStartAngle + expectedSweep)

						If originalExpectedEndAngle < 0.0R Then
							originalExpectedEndAngle += twoPi
						End If

						If originalExpectedEndAngle >= twoPi Then
							originalExpectedEndAngle -= twoPi
						End If

						For Each firstExtend As Boolean In
							New Boolean() {False, True}

							For Each secondExtend As Boolean In
								New Boolean() {False, True}

								'------------------------------------
								' Establish original near endpoints.
								'------------------------------------

								Dim firstStartDistance As Double =
									If(firstExtend,
									   (tangentDistance +
										lineLength) / 2.0R,
									   tangentDistance / 2.0R)

								Dim secondStartDistance As Double =
									If(secondExtend,
									   (projection +
										lineLength) / 2.0R,
									   projection / 2.0R)

								Dim firstNear As New PointD(
									firstStartDistance,
									0.0R)

								Dim firstFar As New PointD(
									lineLength,
									0.0R)

								Dim secondNear As New PointD(
									secondStartDistance * ux,
									secondStartDistance * uy)

								Dim secondFar As New PointD(
									lineLength * ux,
									lineLength * uy)

								'------------------------------------
								' Establish physical graphical picks.
								'------------------------------------

								Dim firstPick As New PointD(
									(firstNear.X + firstFar.X) / 2.0R,
									(firstNear.Y + firstFar.Y) / 2.0R)

								Dim secondPick As New PointD(
									(secondNear.X + secondFar.X) / 2.0R,
									(secondNear.Y + secondFar.Y) / 2.0R)

								For Each firstReversed As Boolean In
									New Boolean() {False, True}

									For Each secondReversed As Boolean In
										New Boolean() {False, True}

										'----------------------------
										' Establish original endpoint
										' orientation.
										'----------------------------

										Dim firstStart As PointD =
											If(firstReversed,
											   firstFar,
											   firstNear)

										Dim firstEnd As PointD =
											If(firstReversed,
											   firstNear,
											   firstFar)

										Dim secondStart As PointD =
											If(secondReversed,
											   secondFar,
											   secondNear)

										Dim secondEnd As PointD =
											If(secondReversed,
											   secondNear,
											   secondFar)

										'----------------------------
										' Establish expected
										' replacement endpoints.
										'----------------------------

										Dim expectedFirstStart As PointD =
											If(firstReversed,
											   firstFar,
											   expectedFirstTangent)

										Dim expectedFirstEnd As PointD =
											If(firstReversed,
											   expectedFirstTangent,
											   firstFar)

										Dim expectedSecondStart As PointD =
											If(secondReversed,
											   secondFar,
											   expectedSecondTangent)

										Dim expectedSecondEnd As PointD =
											If(secondReversed,
											   expectedSecondTangent,
											   secondFar)

										For Each selectionReversed As Boolean In
											New Boolean() {False, True}

											configuration += 1

											Dim testName As String =
												$"G.{configuration} - " &
												$"Radius {radius:F4} - " &
												$"{angleDegrees:F4} Degrees - " &
												$"{If(side > 0.0R, "CW", "CCW")} - " &
												$"{If(firstExtend, "Extend", "Trim")}/" &
												$"{If(secondExtend, "Extend", "Trim")} - " &
												$"{If(firstReversed, "Reversed", "Original")}/" &
												$"{If(secondReversed, "Reversed", "Original")} - " &
												$"{If(selectionReversed, "Selection 2/1", "Selection 1/2")}"

											'------------------------
											' Establish expected
											' arc parameters.
											'------------------------

											Dim expectedStartAngle As Double =
												If(selectionReversed,
												   originalExpectedEndAngle,
												   originalExpectedStartAngle)

											Dim expectedEndAngle As Double =
												If(selectionReversed,
												   originalExpectedStartAngle,
												   originalExpectedEndAngle)

											Dim expectedClockwise As Boolean =
												If(selectionReversed,
												   Not originalExpectedClockwise,
												   originalExpectedClockwise)

											'------------------------
											' Declare calculation
											' outputs.
											'------------------------

											Dim replacementFirstStart As PointD
											Dim replacementFirstEnd As PointD

											Dim replacementSecondStart As PointD
											Dim replacementSecondEnd As PointD

											Dim center As PointD
											Dim startAngle As Double
											Dim endAngle As Double
											Dim isClockwise As Boolean

											Dim result As Boolean

											'------------------------
											' Execute calculation.
											'------------------------

											If selectionReversed Then

												result =
													TryCalculateLineLineFillet(
														secondStart,
														secondEnd,
														secondPick,
														firstStart,
														firstEnd,
														firstPick,
														radius,
														replacementSecondStart,
														replacementSecondEnd,
														replacementFirstStart,
														replacementFirstEnd,
														center,
														startAngle,
														endAngle,
														isClockwise)

											Else

												result =
													TryCalculateLineLineFillet(
														firstStart,
														firstEnd,
														firstPick,
														secondStart,
														secondEnd,
														secondPick,
														radius,
														replacementFirstStart,
														replacementFirstEnd,
														replacementSecondStart,
														replacementSecondEnd,
														center,
														startAngle,
														endAngle,
														isClockwise)

											End If

											AssertFilletRegression(
												result,
												testName & " - Construction accepted",
												passed,
												failed)

											If Not result Then Continue For

											'------------------------
											' Validate replacement
											' endpoints.
											'------------------------

											AssertFilletRegression(
												FilletTestPointsEqual(
													replacementFirstStart,
													expectedFirstStart,
													If(firstReversed,
													   0.0R,
													   tolerance)),
												testName & " - First StartPoint",
												passed,
												failed)

											AssertFilletRegression(
												FilletTestPointsEqual(
													replacementFirstEnd,
													expectedFirstEnd,
													If(firstReversed,
													   tolerance,
													   0.0R)),
												testName & " - First EndPoint",
												passed,
												failed)

											AssertFilletRegression(
												FilletTestPointsEqual(
													replacementSecondStart,
													expectedSecondStart,
													If(secondReversed,
													   0.0R,
													   tolerance)),
												testName & " - Second StartPoint",
												passed,
												failed)

											AssertFilletRegression(
												FilletTestPointsEqual(
													replacementSecondEnd,
													expectedSecondEnd,
													If(secondReversed,
													   tolerance,
													   0.0R)),
												testName & " - Second EndPoint",
												passed,
												failed)

											'------------------------
											' Validate Fillet center.
											'------------------------

											AssertFilletRegression(
												FilletTestPointsEqual(
													center,
													expectedCenter),
												testName & " - Fillet center",
												passed,
												failed)

											'------------------------
											' Validate arc parameters.
											'------------------------

											AssertFilletRegression(
												Math.Abs(
													startAngle -
													expectedStartAngle) <= tolerance,
												testName & " - Start angle",
												passed,
												failed)

											AssertFilletRegression(
												Math.Abs(
													endAngle -
													expectedEndAngle) <= tolerance,
												testName & " - End angle",
												passed,
												failed)

											AssertFilletRegression(
												isClockwise = expectedClockwise,
												testName & " - Arc direction",
												passed,
												failed)

											Dim sweep As Double =
												GetDirectedArcSweep(
													startAngle,
													endAngle,
													isClockwise)

											AssertFilletRegression(
												Math.Abs(
													sweep -
													expectedSweep) <= tolerance,
												testName & " - Arc sweep",
												passed,
												failed)

											'------------------------
											' Identify physical
											' tangent endpoints.
											'------------------------

											Dim actualFirstTangent As PointD =
												If(firstReversed,
												   replacementFirstEnd,
												   replacementFirstStart)

											Dim actualSecondTangent As PointD =
												If(secondReversed,
												   replacementSecondEnd,
												   replacementSecondStart)

											Dim expectedArcStart As PointD =
												If(selectionReversed,
												   actualSecondTangent,
												   actualFirstTangent)

											Dim expectedArcEnd As PointD =
												If(selectionReversed,
												   actualFirstTangent,
												   actualSecondTangent)

											'------------------------
											' Independently
											' reconstruct arc
											' endpoints.
											'------------------------

											Dim arcStart As New PointD(
												center.X +
													radius * Math.Cos(startAngle),
												center.Y +
													radius * Math.Sin(startAngle))

											Dim arcEnd As New PointD(
												center.X +
													radius * Math.Cos(endAngle),
												center.Y +
													radius * Math.Sin(endAngle))

											AssertFilletRegression(
												FilletTestPointsEqual(
													arcStart,
													expectedArcStart),
												testName & " - Arc start continuity",
												passed,
												failed)

											AssertFilletRegression(
												FilletTestPointsEqual(
													arcEnd,
													expectedArcEnd),
												testName & " - Arc end continuity",
												passed,
												failed)

											'------------------------
											' Calculate replacement
											' line vectors.
											'------------------------

											Dim dx1 As Double =
												replacementFirstEnd.X -
												replacementFirstStart.X

											Dim dy1 As Double =
												replacementFirstEnd.Y -
												replacementFirstStart.Y

											Dim dx2 As Double =
												replacementSecondEnd.X -
												replacementSecondStart.X

											Dim dy2 As Double =
												replacementSecondEnd.Y -
												replacementSecondStart.Y

											Dim firstLength As Double =
												Math.Sqrt(
													dx1 * dx1 + dy1 * dy1)

											Dim secondLength As Double =
												Math.Sqrt(
													dx2 * dx2 + dy2 * dy2)

											'------------------------
											' Validate replacement
											' line lengths.
											'------------------------

											AssertFilletRegression(
												Math.Abs(
													firstLength -
													(lineLength -
													 tangentDistance)) <= tolerance,
												testName & " - First replacement length",
												passed,
												failed)

											AssertFilletRegression(
												Math.Abs(
													secondLength -
													(lineLength -
													 projection)) <= tolerance,
												testName & " - Second replacement length",
												passed,
												failed)

											'------------------------
											' Calculate original
											' line vectors.
											'------------------------

											Dim originalDx1 As Double =
												firstEnd.X - firstStart.X

											Dim originalDy1 As Double =
												firstEnd.Y - firstStart.Y

											Dim originalDx2 As Double =
												secondEnd.X - secondStart.X

											Dim originalDy2 As Double =
												secondEnd.Y - secondStart.Y

											Dim originalFirstLength As Double =
												Math.Sqrt(
													originalDx1 * originalDx1 +
													originalDy1 * originalDy1)

											Dim originalSecondLength As Double =
												Math.Sqrt(
													originalDx2 * originalDx2 +
													originalDy2 * originalDy2)

											'------------------------
											' Independently normalize
											' original and replacement
											' line vectors.
											'------------------------

											Dim ndx1 As Double =
												dx1 / firstLength

											Dim ndy1 As Double =
												dy1 / firstLength

											Dim ndx2 As Double =
												dx2 / secondLength

											Dim ndy2 As Double =
												dy2 / secondLength

											Dim nodx1 As Double =
												originalDx1 /
												originalFirstLength

											Dim nody1 As Double =
												originalDy1 /
												originalFirstLength

											Dim nodx2 As Double =
												originalDx2 /
												originalSecondLength

											Dim nody2 As Double =
												originalDy2 /
												originalSecondLength

											'------------------------
											' Validate preservation
											' of original line
											' orientation.
											'------------------------

											AssertFilletRegression(
												firstLength > 0.0R AndAlso
												ndx1 * nodx1 +
												ndy1 * nody1 > 0.0R AndAlso
												Math.Abs(
													ndx1 * nody1 -
													ndy1 * nodx1) <= tolerance,
												testName & " - First line orientation",
												passed,
												failed)

											AssertFilletRegression(
												secondLength > 0.0R AndAlso
												ndx2 * nodx2 +
												ndy2 * nody2 > 0.0R AndAlso
												Math.Abs(
													ndx2 * nody2 -
													ndy2 * nodx2) <= tolerance,
												testName & " - Second line orientation",
												passed,
												failed)

											'------------------------
											' Calculate radial
											' vectors.
											'------------------------

											Dim rx1 As Double =
												actualFirstTangent.X -
												center.X

											Dim ry1 As Double =
												actualFirstTangent.Y -
												center.Y

											Dim rx2 As Double =
												actualSecondTangent.X -
												center.X

											Dim ry2 As Double =
												actualSecondTangent.Y -
												center.Y

											Dim firstRadius As Double =
												Math.Sqrt(
													rx1 * rx1 + ry1 * ry1)

											Dim secondRadius As Double =
												Math.Sqrt(
													rx2 * rx2 + ry2 * ry2)

											'------------------------
											' Validate requested
											' radial distances.
											'------------------------

											AssertFilletRegression(
												Math.Abs(
													firstRadius -
													radius) <= tolerance AndAlso
												Math.Abs(
													firstRadius / radius -
													1.0R) <= tolerance,
												testName & " - First radial distance",
												passed,
												failed)

											AssertFilletRegression(
												Math.Abs(
													secondRadius -
													radius) <= tolerance AndAlso
												Math.Abs(
													secondRadius / radius -
													1.0R) <= tolerance,
												testName & " - Second radial distance",
												passed,
												failed)

											'------------------------
											' Normalize radial
											' vectors using requested
											' Fillet radius.
											'------------------------

											Dim nrx1 As Double =
												rx1 / radius

											Dim nry1 As Double =
												ry1 / radius

											Dim nrx2 As Double =
												rx2 / radius

											Dim nry2 As Double =
												ry2 / radius

											'------------------------
											' Independently validate
											' scale-independent
											' tangency.
											'------------------------

											AssertFilletRegression(
												Math.Abs(
													nrx1 * ndx1 +
													nry1 * ndy1) <= tolerance,
												testName & " - First line tangency",
												passed,
												failed)

											AssertFilletRegression(
												Math.Abs(
													nrx2 * ndx2 +
													nry2 * ndy2) <= tolerance,
												testName & " - Second line tangency",
												passed,
												failed)

											'------------------------
											' Validate required
											' Trim/Extend operations.
											'------------------------

											AssertFilletRegression(
												If(firstExtend,
												   firstLength > originalFirstLength,
												   firstLength < originalFirstLength),
												testName & " - First Trim/Extend",
												passed,
												failed)

											AssertFilletRegression(
												If(secondExtend,
												   secondLength > originalSecondLength,
												   secondLength < originalSecondLength),
												testName & " - Second Trim/Extend",
												passed,
												failed)

										Next

									Next

								Next

							Next

						Next

					Next

				Next

			Next

			System.Diagnostics.Debug.WriteLine(
				"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP G CONFIGURATIONS: {configuration}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP G PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP G FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP G TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

		End Sub

		Private Shared Function TransformFilletTestPoint(
	point As PointD,
	rotationAngle As Double,
	translation As PointD) As PointD

			Dim cosAngle As Double =
				Math.Cos(rotationAngle)

			Dim sinAngle As Double =
				Math.Sin(rotationAngle)

			Dim transformedX As Double =
				point.X * cosAngle -
				point.Y * sinAngle +
				translation.X

			Dim transformedY As Double =
				point.X * sinAngle +
				point.Y * cosAngle +
				translation.Y

			Return New PointD(
				transformedX,
				transformedY)

		End Function

		Private Shared Function FilletTestAnglesEqual(
			actualAngle As Double,
			expectedAngle As Double,
			Optional tolerance As Double = 0.000000001R) As Boolean

			If Double.IsNaN(actualAngle) OrElse
			   Double.IsInfinity(actualAngle) OrElse
			   Double.IsNaN(expectedAngle) OrElse
			   Double.IsInfinity(expectedAngle) OrElse
			   Double.IsNaN(tolerance) OrElse
			   Double.IsInfinity(tolerance) OrElse
			   tolerance < 0.0R Then

				Return False

			End If

			Dim difference As Double =
				actualAngle - expectedAngle

			If Double.IsNaN(difference) OrElse
			   Double.IsInfinity(difference) Then

				Return False

			End If

			Dim angularDifference As Double =
				Math.Atan2(
					Math.Sin(difference),
					Math.Cos(difference))

			Return Math.Abs(angularDifference) <= tolerance

		End Function


		Public Shared Sub TestFilletLineLineGroupH()

			Const tolerance As Double = 0.000000001R
			Const twoPi As Double = 2.0R * Math.PI

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim configuration As Integer = 0

			Const radius As Double = 1.0R
			Const lineLength As Double = 10.0R

			Dim rotationAngles As Double() = {
					0.0R,
					30.0R,
					45.0R,
					90.0R,
					135.0R,
					180.0R,
					225.0R,
					270.0R,
					315.0R
				}

			Dim translations As PointD() = {
					New PointD(0.0R, 0.0R),
					New PointD(25.0R, 50.0R),
					New PointD(-25.0R, 50.0R),
					New PointD(-25.0R, -50.0R),
					New PointD(25.0R, -50.0R),
					New PointD(100.0R, 200.0R),
					New PointD(-100.0R, -200.0R)
				}

			Dim includedAngles As Double() = {
				15.0R, 30.0R, 45.0R, 60.0R, 75.0R,
				90.0R,
				105.0R, 120.0R, 135.0R, 150.0R, 165.0R
			}

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			System.Diagnostics.Debug.WriteLine(
	"FILLET LINE/LINE GROUP H - TRANSLATED/ROTATED GEOMETRY")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			For Each translation As PointD In translations

				For Each rotationDegrees As Double In rotationAngles

					Dim rotationAngle As Double =
			rotationDegrees * Math.PI / 180.0R

					For Each angleDegrees As Double In includedAngles
						For Each side As Double In New Double() {1.0R, -1.0R}

							Dim angle As Double =
							angleDegrees * Math.PI / 180.0R

							Dim ux As Double = Math.Cos(angle)
							Dim uy As Double = side * Math.Sin(angle)

							'--------------------------------------------
							' Independently calculate expected geometry.
							'--------------------------------------------

							Dim expectedCenter As New PointD(
	radius * (1.0R + Math.Cos(angle)) /
		Math.Sin(angle),
	side * radius)

							Dim tangentDistance As Double =
	expectedCenter.X

							Dim expectedFirstTangent As New PointD(
	tangentDistance,
	0.0R)

							Dim projection As Double =
	expectedCenter.X * ux +
	expectedCenter.Y * uy

							Dim expectedSecondTangent As New PointD(
	projection * ux,
	projection * uy)

							'--------------------------------------------
							' Transform expected Fillet geometry from
							' local coordinates into world coordinates.
							'
							' Tangent distances and projections have
							' already been established in local space.
							'--------------------------------------------

							expectedCenter =
	TransformFilletTestPoint(
		expectedCenter,
		rotationAngle,
		translation)

							expectedFirstTangent =
	TransformFilletTestPoint(
		expectedFirstTangent,
		rotationAngle,
		translation)

							expectedSecondTangent =
	TransformFilletTestPoint(
		expectedSecondTangent,
		rotationAngle,
		translation)
							'--------------------------------------------
							' Establish expected original arc parameters.
							'--------------------------------------------

							Dim originalExpectedClockwise As Boolean =
							side > 0.0R

							Dim originalExpectedStartAngle As Double =
							If(originalExpectedClockwise,
							   1.5R * Math.PI,
							   0.5R * Math.PI)

							Dim expectedSweep As Double =
							Math.PI - angle

							Dim originalExpectedEndAngle As Double =
							If(originalExpectedClockwise,
							   originalExpectedStartAngle - expectedSweep,
							   originalExpectedStartAngle + expectedSweep)

							If originalExpectedEndAngle < 0.0R Then
								originalExpectedEndAngle += twoPi
							End If

							If originalExpectedEndAngle >= twoPi Then
								originalExpectedEndAngle -= twoPi
							End If

							'--------------------------------------------
							' Rotate expected Fillet arc angles into
							' world coordinates.
							'
							' Translation does not affect arc angles.
							' Rotation preserves sweep and direction.
							'--------------------------------------------

							originalExpectedStartAngle += rotationAngle
							originalExpectedEndAngle += rotationAngle

							'--------------------------------------------
							' Normalize expected start angle.
							'--------------------------------------------

							If originalExpectedStartAngle >= twoPi Then
								originalExpectedStartAngle -= twoPi
							End If

							If originalExpectedStartAngle < 0.0R Then
								originalExpectedStartAngle += twoPi
							End If

							'--------------------------------------------
							' Normalize expected end angle.
							'--------------------------------------------

							If originalExpectedEndAngle >= twoPi Then
								originalExpectedEndAngle -= twoPi
							End If

							If originalExpectedEndAngle < 0.0R Then
								originalExpectedEndAngle += twoPi
							End If


							For Each firstExtend As Boolean In
							New Boolean() {False, True}

								For Each secondExtend As Boolean In
								New Boolean() {False, True}

									'------------------------------------
									' Establish original near endpoints.
									'------------------------------------

									Dim firstStartDistance As Double =
									If(firstExtend,
									   (tangentDistance +
										lineLength) / 2.0R,
									   tangentDistance / 2.0R)

									Dim secondStartDistance As Double =
									If(secondExtend,
									   (projection +
										lineLength) / 2.0R,
									   projection / 2.0R)

									Dim firstNear As New PointD(
									firstStartDistance,
									0.0R)

									Dim firstFar As New PointD(
									lineLength,
									0.0R)

									Dim secondNear As New PointD(
									secondStartDistance * ux,
									secondStartDistance * uy)

									Dim secondFar As New PointD(
									lineLength * ux,
									lineLength * uy)

									'------------------------------------
									' Establish physical graphical picks.
									'------------------------------------

									Dim firstPick As New PointD(
									(firstNear.X + firstFar.X) / 2.0R,
									(firstNear.Y + firstFar.Y) / 2.0R)

									Dim secondPick As New PointD(
									(secondNear.X + secondFar.X) / 2.0R,
									(secondNear.Y + secondFar.Y) / 2.0R)


									'--------------------------------------------
									' Transform original physical line endpoints
									' from local coordinates into world
									' coordinates.
									'--------------------------------------------

									firstNear =
										TransformFilletTestPoint(
											firstNear,
											rotationAngle,
											translation)

									firstFar =
										TransformFilletTestPoint(
											firstFar,
											rotationAngle,
											translation)

									secondNear =
										TransformFilletTestPoint(
											secondNear,
											rotationAngle,
											translation)

									secondFar =
											TransformFilletTestPoint(
												secondFar,
												rotationAngle,
												translation)

									'--------------------------------------------
									' Apply the identical spatial transformation
									' to the original graphical pick locations.
									'--------------------------------------------

									firstPick =
										TransformFilletTestPoint(
											firstPick,
											rotationAngle,
											translation)

									secondPick =
										TransformFilletTestPoint(
											secondPick,
											rotationAngle,
											translation)

									For Each firstReversed As Boolean In
									New Boolean() {False, True}

										For Each secondReversed As Boolean In
										New Boolean() {False, True}

											'----------------------------
											' Establish original endpoint
											' orientation.
											'----------------------------

											Dim firstStart As PointD =
											If(firstReversed,
											   firstFar,
											   firstNear)

											Dim firstEnd As PointD =
											If(firstReversed,
											   firstNear,
											   firstFar)

											Dim secondStart As PointD =
											If(secondReversed,
											   secondFar,
											   secondNear)

											Dim secondEnd As PointD =
											If(secondReversed,
											   secondNear,
											   secondFar)

											'----------------------------
											' Establish expected
											' replacement endpoints.
											'----------------------------

											Dim expectedFirstStart As PointD =
											If(firstReversed,
											   firstFar,
											   expectedFirstTangent)

											Dim expectedFirstEnd As PointD =
											If(firstReversed,
											   expectedFirstTangent,
											   firstFar)

											Dim expectedSecondStart As PointD =
											If(secondReversed,
											   secondFar,
											   expectedSecondTangent)

											Dim expectedSecondEnd As PointD =
											If(secondReversed,
											   expectedSecondTangent,
											   secondFar)

											For Each selectionReversed As Boolean In
											New Boolean() {False, True}

												configuration += 1

												Dim testName As String =
															$"H.{configuration} - " &
															$"Translation ({translation.X:F4}, {translation.Y:F4}) - " &
															$"Rotation {rotationDegrees:F4} Degrees - " &
															$"Radius {radius:F4} - " &
															$"Included Angle {angleDegrees:F4} Degrees - " &
															$"{If(side > 0.0R, "CW", "CCW")} - " &
															$"{If(firstExtend, "Extend", "Trim")}/" &
															$"{If(secondExtend, "Extend", "Trim")} - " &
															$"{If(firstReversed, "Reversed", "Original")}/" &
															$"{If(secondReversed, "Reversed", "Original")} - " &
															$"{If(selectionReversed, "Selection 2/1", "Selection 1/2")}"

												'------------------------
												' Establish expected
												' arc parameters.
												'------------------------

												Dim expectedStartAngle As Double =
												If(selectionReversed,
												   originalExpectedEndAngle,
												   originalExpectedStartAngle)

												Dim expectedEndAngle As Double =
												If(selectionReversed,
												   originalExpectedStartAngle,
												   originalExpectedEndAngle)

												Dim expectedClockwise As Boolean =
												If(selectionReversed,
												   Not originalExpectedClockwise,
												   originalExpectedClockwise)

												'------------------------
												' Declare calculation
												' outputs.
												'------------------------

												Dim replacementFirstStart As PointD
												Dim replacementFirstEnd As PointD

												Dim replacementSecondStart As PointD
												Dim replacementSecondEnd As PointD

												Dim center As PointD
												Dim startAngle As Double
												Dim endAngle As Double
												Dim isClockwise As Boolean

												Dim result As Boolean

												'------------------------
												' Execute calculation.
												'------------------------

												If selectionReversed Then

													result =
													TryCalculateLineLineFillet(
														secondStart,
														secondEnd,
														secondPick,
														firstStart,
														firstEnd,
														firstPick,
														radius,
														replacementSecondStart,
														replacementSecondEnd,
														replacementFirstStart,
														replacementFirstEnd,
														center,
														startAngle,
														endAngle,
														isClockwise)

												Else

													result =
													TryCalculateLineLineFillet(
														firstStart,
														firstEnd,
														firstPick,
														secondStart,
														secondEnd,
														secondPick,
														radius,
														replacementFirstStart,
														replacementFirstEnd,
														replacementSecondStart,
														replacementSecondEnd,
														center,
														startAngle,
														endAngle,
														isClockwise)

												End If

												AssertFilletRegression(
												result,
												testName & " - Construction accepted",
												passed,
												failed)

												If Not result Then Continue For

												'------------------------
												' Validate replacement
												' endpoints.
												'------------------------

												AssertFilletRegression(
												FilletTestPointsEqual(
													replacementFirstStart,
													expectedFirstStart,
													If(firstReversed,
													   0.0R,
													   tolerance)),
												testName & " - First StartPoint",
												passed,
												failed)

												AssertFilletRegression(
												FilletTestPointsEqual(
													replacementFirstEnd,
													expectedFirstEnd,
													If(firstReversed,
													   tolerance,
													   0.0R)),
												testName & " - First EndPoint",
												passed,
												failed)

												AssertFilletRegression(
												FilletTestPointsEqual(
													replacementSecondStart,
													expectedSecondStart,
													If(secondReversed,
													   0.0R,
													   tolerance)),
												testName & " - Second StartPoint",
												passed,
												failed)

												AssertFilletRegression(
												FilletTestPointsEqual(
													replacementSecondEnd,
													expectedSecondEnd,
													If(secondReversed,
													   tolerance,
													   0.0R)),
												testName & " - Second EndPoint",
												passed,
												failed)

												'------------------------
												' Validate Fillet center.
												'------------------------

												AssertFilletRegression(
												FilletTestPointsEqual(
													center,
													expectedCenter),
												testName & " - Fillet center",
												passed,
												failed)

												'------------------------
												' Validate arc parameters.
												'------------------------

												AssertFilletRegression(
													FilletTestAnglesEqual(
														startAngle,
														expectedStartAngle,
														tolerance),
													testName & " - Start angle",
													passed,
													failed)

												AssertFilletRegression(
												FilletTestAnglesEqual(
													endAngle,
													expectedEndAngle,
													tolerance),
												testName & " - End angle",
												passed,
												failed)

												AssertFilletRegression(
												isClockwise = expectedClockwise,
												testName & " - Arc direction",
												passed,
												failed)

												Dim sweep As Double =
												GetDirectedArcSweep(
													startAngle,
													endAngle,
													isClockwise)

												AssertFilletRegression(
												Math.Abs(
													sweep -
													expectedSweep) <= tolerance,
												testName & " - Arc sweep",
												passed,
												failed)

												'------------------------
												' Identify physical
												' tangent endpoints.
												'------------------------

												Dim actualFirstTangent As PointD =
												If(firstReversed,
												   replacementFirstEnd,
												   replacementFirstStart)

												Dim actualSecondTangent As PointD =
												If(secondReversed,
												   replacementSecondEnd,
												   replacementSecondStart)

												Dim expectedArcStart As PointD =
												If(selectionReversed,
												   actualSecondTangent,
												   actualFirstTangent)

												Dim expectedArcEnd As PointD =
												If(selectionReversed,
												   actualFirstTangent,
												   actualSecondTangent)

												'------------------------
												' Independently
												' reconstruct arc
												' endpoints.
												'------------------------

												Dim arcStart As New PointD(
												center.X +
													radius * Math.Cos(startAngle),
												center.Y +
													radius * Math.Sin(startAngle))

												Dim arcEnd As New PointD(
												center.X +
													radius * Math.Cos(endAngle),
												center.Y +
													radius * Math.Sin(endAngle))

												AssertFilletRegression(
												FilletTestPointsEqual(
													arcStart,
													expectedArcStart),
												testName & " - Arc start continuity",
												passed,
												failed)

												AssertFilletRegression(
												FilletTestPointsEqual(
													arcEnd,
													expectedArcEnd),
												testName & " - Arc end continuity",
												passed,
												failed)

												'------------------------
												' Calculate replacement
												' line vectors.
												'------------------------

												Dim dx1 As Double =
												replacementFirstEnd.X -
												replacementFirstStart.X

												Dim dy1 As Double =
												replacementFirstEnd.Y -
												replacementFirstStart.Y

												Dim dx2 As Double =
												replacementSecondEnd.X -
												replacementSecondStart.X

												Dim dy2 As Double =
												replacementSecondEnd.Y -
												replacementSecondStart.Y

												Dim firstLength As Double =
												Math.Sqrt(
													dx1 * dx1 + dy1 * dy1)

												Dim secondLength As Double =
												Math.Sqrt(
													dx2 * dx2 + dy2 * dy2)

												'------------------------
												' Validate replacement
												' line lengths.
												'------------------------

												AssertFilletRegression(
												Math.Abs(
													firstLength -
													(lineLength -
													 tangentDistance)) <= tolerance,
												testName & " - First replacement length",
												passed,
												failed)

												AssertFilletRegression(
												Math.Abs(
													secondLength -
													(lineLength -
													 projection)) <= tolerance,
												testName & " - Second replacement length",
												passed,
												failed)

												'------------------------
												' Calculate original
												' line vectors.
												'------------------------

												Dim originalDx1 As Double =
												firstEnd.X - firstStart.X

												Dim originalDy1 As Double =
												firstEnd.Y - firstStart.Y

												Dim originalDx2 As Double =
												secondEnd.X - secondStart.X

												Dim originalDy2 As Double =
												secondEnd.Y - secondStart.Y

												Dim originalFirstLength As Double =
												Math.Sqrt(
													originalDx1 * originalDx1 +
													originalDy1 * originalDy1)

												Dim originalSecondLength As Double =
												Math.Sqrt(
													originalDx2 * originalDx2 +
													originalDy2 * originalDy2)

												'------------------------
												' Independently normalize
												' original and replacement
												' line vectors.
												'------------------------

												Dim ndx1 As Double =
												dx1 / firstLength

												Dim ndy1 As Double =
												dy1 / firstLength

												Dim ndx2 As Double =
												dx2 / secondLength

												Dim ndy2 As Double =
												dy2 / secondLength

												Dim nodx1 As Double =
												originalDx1 /
												originalFirstLength

												Dim nody1 As Double =
												originalDy1 /
												originalFirstLength

												Dim nodx2 As Double =
												originalDx2 /
												originalSecondLength

												Dim nody2 As Double =
												originalDy2 /
												originalSecondLength

												'------------------------
												' Validate preservation
												' of original line
												' orientation.
												'------------------------

												AssertFilletRegression(
												firstLength > 0.0R AndAlso
												ndx1 * nodx1 +
												ndy1 * nody1 > 0.0R AndAlso
												Math.Abs(
													ndx1 * nody1 -
													ndy1 * nodx1) <= tolerance,
												testName & " - First line orientation",
												passed,
												failed)

												AssertFilletRegression(
												secondLength > 0.0R AndAlso
												ndx2 * nodx2 +
												ndy2 * nody2 > 0.0R AndAlso
												Math.Abs(
													ndx2 * nody2 -
													ndy2 * nodx2) <= tolerance,
												testName & " - Second line orientation",
												passed,
												failed)

												'------------------------
												' Calculate radial
												' vectors.
												'------------------------

												Dim rx1 As Double =
												actualFirstTangent.X -
												center.X

												Dim ry1 As Double =
												actualFirstTangent.Y -
												center.Y

												Dim rx2 As Double =
												actualSecondTangent.X -
												center.X

												Dim ry2 As Double =
												actualSecondTangent.Y -
												center.Y

												Dim firstRadius As Double =
												Math.Sqrt(
													rx1 * rx1 + ry1 * ry1)

												Dim secondRadius As Double =
												Math.Sqrt(
													rx2 * rx2 + ry2 * ry2)

												'------------------------
												' Validate requested
												' radial distances.
												'------------------------

												AssertFilletRegression(
												Math.Abs(
													firstRadius -
													radius) <= tolerance AndAlso
												Math.Abs(
													firstRadius / radius -
													1.0R) <= tolerance,
												testName & " - First radial distance",
												passed,
												failed)

												AssertFilletRegression(
												Math.Abs(
													secondRadius -
													radius) <= tolerance AndAlso
												Math.Abs(
													secondRadius / radius -
													1.0R) <= tolerance,
												testName & " - Second radial distance",
												passed,
												failed)

												'------------------------
												' Normalize radial
												' vectors using requested
												' Fillet radius.
												'------------------------

												Dim nrx1 As Double =
												rx1 / radius

												Dim nry1 As Double =
												ry1 / radius

												Dim nrx2 As Double =
												rx2 / radius

												Dim nry2 As Double =
												ry2 / radius

												'------------------------
												' Independently validate
												' scale-independent
												' tangency.
												'------------------------

												AssertFilletRegression(
												Math.Abs(
													nrx1 * ndx1 +
													nry1 * ndy1) <= tolerance,
												testName & " - First line tangency",
												passed,
												failed)

												AssertFilletRegression(
												Math.Abs(
													nrx2 * ndx2 +
													nry2 * ndy2) <= tolerance,
												testName & " - Second line tangency",
												passed,
												failed)

												'------------------------
												' Validate required
												' Trim/Extend operations.
												'------------------------

												AssertFilletRegression(
													If(firstExtend,
													   firstLength > originalFirstLength,
													   firstLength < originalFirstLength),
													testName & " - First Trim/Extend",
													passed,
													failed)

												AssertFilletRegression(
													If(secondExtend,
													   secondLength > originalSecondLength,
													   secondLength < originalSecondLength),
													testName & " - Second Trim/Extend",
													passed,
													failed)
											Next

										Next

									Next

								Next

							Next

						Next

					Next

				Next
			Next

			System.Diagnostics.Debug.WriteLine(
	"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
	$"GROUP H CONFIGURATIONS: {configuration}")

			System.Diagnostics.Debug.WriteLine(
	$"GROUP H PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
	$"GROUP H FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
	$"GROUP H TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
	"============================================")

		End Sub

		Private Shared Sub AssertLineLineFilletRejected(
			firstStart As PointD,
			firstEnd As PointD,
			firstPick As PointD,
			secondStart As PointD,
			secondEnd As PointD,
			secondPick As PointD,
			radius As Double,
			testName As String,
			ByRef passed As Integer,
			ByRef failed As Integer)

			'--------------------------------------------
			' Declare calculation outputs.
			'--------------------------------------------

			Dim replacementFirstStart As PointD
			Dim replacementFirstEnd As PointD

			Dim replacementSecondStart As PointD
			Dim replacementSecondEnd As PointD

			Dim center As PointD
			Dim startAngle As Double
			Dim endAngle As Double
			Dim isClockwise As Boolean

			'--------------------------------------------
			' Execute Fillet calculation.
			'--------------------------------------------

			Dim result As Boolean =
				TryCalculateLineLineFillet(
					firstStart,
					firstEnd,
					firstPick,
					secondStart,
					secondEnd,
					secondPick,
					radius,
					replacementFirstStart,
					replacementFirstEnd,
					replacementSecondStart,
					replacementSecondEnd,
					center,
					startAngle,
					endAngle,
					isClockwise)

			'--------------------------------------------
			' Invalid geometry must be rejected.
			'--------------------------------------------

			AssertFilletRegression(
				Not result,
				testName & " - Construction rejected",
				passed,
				failed)

		End Sub

		Public Shared Sub TestFilletLineLineGroupI()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim configuration As Integer = 0

			Const radius As Double = 1.0R

			'--------------------------------------------
			' Establish valid baseline geometry.
			'--------------------------------------------

			Dim firstStart As New PointD(0.0R, 0.0R)
			Dim firstEnd As New PointD(10.0R, 0.0R)
			Dim firstPick As New PointD(5.0R, 0.0R)

			Dim secondStart As New PointD(0.0R, 0.0R)
			Dim secondEnd As New PointD(0.0R, 10.0R)
			Dim secondPick As New PointD(0.0R, 5.0R)

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			System.Diagnostics.Debug.WriteLine(
				"FILLET LINE/LINE GROUP I - INVALID/DEGENERATE GEOMETRY")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			'--------------------------------------------
			' I.1 - Zero-length lines.
			'--------------------------------------------

			'--------------------------------------------
			' I.1.1 - Zero-length first line.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
				firstStart,
				firstStart,
				firstStart,
				secondStart,
				secondEnd,
				secondPick,
				radius,
				"I.1.1 - Zero-length first line",
				passed,
				failed)

			'--------------------------------------------
			' I.1.2 - Zero-length second line.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
				firstStart,
				firstEnd,
				firstPick,
				secondStart,
				secondStart,
				secondStart,
				radius,
				"I.1.2 - Zero-length second line",
				passed,
				failed)

			'--------------------------------------------
			' I.1.3 - Both lines zero-length.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
				firstStart,
				firstStart,
				firstStart,
				secondStart,
				secondStart,
				secondStart,
				radius,
				"I.1.3 - Both lines zero-length",
				passed,
				failed)


			'--------------------------------------------
			' I.2 - Parallel supporting lines.
			'--------------------------------------------

			For Each offset As Double In
					New Double() {5.0R, -5.0R}

				Dim parallelNear As New PointD(
						0.0R,
						offset)

				Dim parallelFar As New PointD(
					10.0R,
					offset)

				Dim parallelPick As New PointD(
					5.0R,
					offset)

				For Each firstReversed As Boolean In
					New Boolean() {False, True}

					For Each secondReversed As Boolean In
					  New Boolean() {False, True}

						Dim line1Start As PointD =
				If(firstReversed,
				   firstEnd,
				   firstStart)

						Dim line1End As PointD =
				If(firstReversed,
				   firstStart,
				   firstEnd)

						Dim line2Start As PointD =
				If(secondReversed,
				   parallelFar,
				   parallelNear)

						Dim line2End As PointD =
							If(secondReversed,
							   parallelNear,
							   parallelFar)

						For Each selectionReversed As Boolean In
						  New Boolean() {False, True}

							configuration += 1

							Dim testName As String =
								$"I.2.{configuration} - " &
								$"Parallel offset {offset:F4} - " &
								$"{If(firstReversed, "Reversed", "Original")}/" &
								$"{If(secondReversed, "Reversed", "Original")} - " &
								$"{If(selectionReversed, "Selection 2/1", "Selection 1/2")}"

							If selectionReversed Then

								AssertLineLineFilletRejected(
									line2Start,
									line2End,
									parallelPick,
									line1Start,
									line1End,
									firstPick,
									radius,
									testName,
									passed,
									failed)

							Else

								AssertLineLineFilletRejected(
									line1Start,
									line1End,
									firstPick,
									line2Start,
									line2End,
									parallelPick,
									radius,
									testName,
									passed,
									failed)

							End If

						Next

					Next

				Next

			Next

			'--------------------------------------------
			' I.3 - Coincident supporting lines.
			'
			' Relationships:
			'   Identical
			'   Partially overlapping
			'   Completely contained
			'   End-to-end connected
			'   Disconnected
			'--------------------------------------------

			Dim coincidentStarts As Double() = {
				0.0R,
				5.0R,
				2.0R,
				10.0R,
				15.0R
			}

			Dim coincidentEnds As Double() = {
				10.0R,
				15.0R,
				8.0R,
				20.0R,
				25.0R
			}

			Dim relationshipNames As String() = {
				"Identical",
				"Partially overlapping",
				"Completely contained",
				"End-to-end connected",
				"Disconnected"
			}

			For relationshipIndex As Integer =
				 0 To coincidentStarts.Length - 1

				Dim coincidentNear As New PointD(
					coincidentStarts(relationshipIndex),
					0.0R)

				Dim coincidentFar As New PointD(
					coincidentEnds(relationshipIndex),
					0.0R)

				Dim coincidentPick As New PointD(
					(coincidentNear.X +
					 coincidentFar.X) / 2.0R,
					0.0R)

				For Each firstReversed As Boolean In
					New Boolean() {False, True}

					For Each secondReversed As Boolean In
						New Boolean() {False, True}

						Dim line1Start As PointD =
							If(firstReversed,
							   firstEnd,
							   firstStart)

						Dim line1End As PointD =
							If(firstReversed,
							   firstStart,
							   firstEnd)

						Dim line2Start As PointD =
							If(secondReversed,
							   coincidentFar,
							   coincidentNear)

						Dim line2End As PointD =
							If(secondReversed,
							   coincidentNear,
							   coincidentFar)

						For Each selectionReversed As Boolean In
							 New Boolean() {False, True}

							configuration += 1

							Dim testName As String =
								$"I.3.{configuration} - " &
								$"{relationshipNames(relationshipIndex)} - " &
								$"{If(firstReversed, "Reversed", "Original")}/" &
								$"{If(secondReversed, "Reversed", "Original")} - " &
								$"{If(selectionReversed, "Selection 2/1", "Selection 1/2")}"

							If selectionReversed Then

								AssertLineLineFilletRejected(
									line2Start,
									line2End,
									coincidentPick,
									line1Start,
									line1End,
									firstPick,
									radius,
									testName,
									passed,
									failed)

							Else

								AssertLineLineFilletRejected(
									line1Start,
									line1End,
									firstPick,
									line2Start,
									line2End,
									coincidentPick,
									radius,
									testName,
									passed,
									failed)

							End If

						Next

					Next

				Next

			Next

			'--------------------------------------------
			' I.4 - Invalid Fillet radius.
			'--------------------------------------------

			Dim invalidRadii As Double() = {
				0.0R,
				-0.001R,
				-1.0R,
				-100.0R,
				Double.NaN,
				Double.PositiveInfinity,
				Double.NegativeInfinity
			}

			Dim invalidRadiusNames As String() = {
				"Zero radius",
				"Small negative radius",
				"Negative radius",
				"Large negative radius",
				"NaN radius",
				"Positive infinity radius",
				"Negative infinity radius"
			}

			For radiusIndex As Integer =
					0 To invalidRadii.Length - 1

				configuration += 1

				AssertLineLineFilletRejected(
					firstStart,
					firstEnd,
					firstPick,
					secondStart,
					secondEnd,
					secondPick,
					invalidRadii(radiusIndex),
					$"I.4.{radiusIndex + 1} - " &
					invalidRadiusNames(radiusIndex),
					passed,
					failed)

			Next

			'--------------------------------------------
			' I.5 - Invalid line endpoint coordinates.
			'--------------------------------------------

			Dim invalidCoordinates As Double() = {
				Double.NaN,
				Double.PositiveInfinity,
				Double.NegativeInfinity
			}

			Dim invalidCoordinateNames As String() = {
				"NaN",
				"Positive infinity",
				"Negative infinity"
			}

			Dim endpointNames As String() = {
				"First StartPoint",
				"First EndPoint",
				"Second StartPoint",
				"Second EndPoint"
			}

			For endpointIndex As Integer = 0 To 3

				For coordinateIndex As Integer = 0 To 1

					For invalidIndex As Integer =
						0 To invalidCoordinates.Length - 1

						'------------------------------------
						' Restore valid baseline endpoints
						' for every configuration.
						'------------------------------------

						Dim testEndpoints As PointD() = {
							firstStart,
							firstEnd,
							secondStart,
							secondEnd
						}

						Dim originalPoint As PointD =
						   testEndpoints(endpointIndex)

						Dim invalidValue As Double =
							invalidCoordinates(invalidIndex)

						'------------------------------------
						' Replace exactly one coordinate.
						'------------------------------------

						If coordinateIndex = 0 Then

							testEndpoints(endpointIndex) =
								New PointD(
									invalidValue,
									originalPoint.Y)

						Else

							testEndpoints(endpointIndex) =
								New PointD(
									originalPoint.X,
									invalidValue)

						End If

						configuration += 1

						Dim testName As String =
							$"I.5.{configuration} - " &
							$"{endpointNames(endpointIndex)} - " &
							$"{If(coordinateIndex = 0, "X", "Y")} - " &
							invalidCoordinateNames(invalidIndex)

						'------------------------------------
						' Invalid endpoint must be rejected.
						'------------------------------------

						AssertLineLineFilletRejected(
								testEndpoints(0),
								testEndpoints(1),
								firstPick,
								testEndpoints(2),
								testEndpoints(3),
								secondPick,
								radius,
								testName,
								passed,
								failed)

					Next

				Next

			Next

			'--------------------------------------------
			' I.6 - Invalid graphical pick coordinates.
			'--------------------------------------------

			Dim pickNames As String() = {
					"First graphical pick",
					"Second graphical pick"
				}

			For pickIndex As Integer = 0 To 1

				For coordinateIndex As Integer = 0 To 1

					For invalidIndex As Integer =
						0 To invalidCoordinates.Length - 1

						'------------------------------------
						' Restore valid baseline picks
						' for every configuration.
						'------------------------------------

						Dim testPicks As PointD() = {
								firstPick,
								secondPick
							}

						Dim originalPick As PointD =
							testPicks(pickIndex)

						Dim invalidValue As Double =
							invalidCoordinates(invalidIndex)

						'------------------------------------
						' Replace exactly one coordinate.
						'------------------------------------

						If coordinateIndex = 0 Then

							testPicks(pickIndex) =
								New PointD(
									invalidValue,
									originalPick.Y)

						Else

							testPicks(pickIndex) =
								New PointD(
									originalPick.X,
									invalidValue)

						End If

						configuration += 1

						Dim testName As String =
								$"I.6.{configuration} - " &
								$"{pickNames(pickIndex)} - " &
								$"{If(coordinateIndex = 0, "X", "Y")} - " &
								invalidCoordinateNames(invalidIndex)

						'------------------------------------
						' Invalid graphical pick must
						' be rejected.
						'------------------------------------

						AssertLineLineFilletRejected(
							firstStart,
							firstEnd,
							testPicks(0),
							secondStart,
							secondEnd,
							testPicks(1),
							radius,
							testName,
							passed,
							failed)

					Next

				Next

			Next

			'--------------------------------------------
			' I.7 - Ambiguous graphical picks.
			'--------------------------------------------

			Dim intersectionPick As New PointD(
					0.0R,
					0.0R)

			Dim ambiguousFirstPicks As PointD() = {
					intersectionPick,
					New PointD(0.0R, 0.001R),
					New PointD(0.0R, -0.001R)
				}

			Dim ambiguousSecondPicks As PointD() = {
					intersectionPick,
					New PointD(0.001R, 0.0R),
					New PointD(-0.001R, 0.0R)
				}

			Dim ambiguousPickNames As String() = {
				"At intersection",
				"Positive perpendicular offset",
				"Negative perpendicular offset"
			}

			'--------------------------------------------
			' I.7.1 - Ambiguous first graphical pick.
			'--------------------------------------------

			For ambiguousIndex As Integer =
					0 To ambiguousFirstPicks.Length - 1

				configuration += 1

				AssertLineLineFilletRejected(
						firstStart,
						firstEnd,
						ambiguousFirstPicks(ambiguousIndex),
						secondStart,
						secondEnd,
						secondPick,
						radius,
						$"I.7.1.{ambiguousIndex + 1} - " &
						ambiguousPickNames(ambiguousIndex),
						passed,
						failed)

			Next

			'--------------------------------------------
			' I.7.2 - Ambiguous second graphical pick.
			'--------------------------------------------

			For ambiguousIndex As Integer =
				0 To ambiguousSecondPicks.Length - 1

				configuration += 1

				AssertLineLineFilletRejected(
						firstStart,
						firstEnd,
						firstPick,
						secondStart,
						secondEnd,
						ambiguousSecondPicks(ambiguousIndex),
						radius,
						$"I.7.2.{ambiguousIndex + 1} - " &
						ambiguousPickNames(ambiguousIndex),
						passed,
						failed)

			Next

			'--------------------------------------------
			' I.7.3 - Both graphical picks ambiguous.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
					firstStart,
					firstEnd,
					intersectionPick,
					secondStart,
					secondEnd,
					intersectionPick,
					radius,
					"I.7.3 - Both picks at intersection",
					passed,
					failed)

			'--------------------------------------------
			' I.8 - Replacement line collapse.
			'--------------------------------------------

			Dim collapseFirstEnd As New PointD(
				1.0R,
				0.0R)

			Dim collapseSecondEnd As New PointD(
				0.0R,
				1.0R)

			Dim collapseFirstPick As New PointD(
				0.5R,
				0.0R)

			Dim collapseSecondPick As New PointD(
					0.0R,
					0.5R)

			'--------------------------------------------
			' I.8.1 - First replacement line collapses.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
				firstStart,
				collapseFirstEnd,
				collapseFirstPick,
				secondStart,
				secondEnd,
				secondPick,
				radius,
				"I.8.1 - First replacement line collapse",
				passed,
				failed)

			'--------------------------------------------
			' I.8.2 - Second replacement line collapses.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
				firstStart,
				firstEnd,
				firstPick,
				secondStart,
				collapseSecondEnd,
				collapseSecondPick,
				radius,
				"I.8.2 - Second replacement line collapse",
				passed,
				failed)

			'--------------------------------------------
			' I.8.3 - Both replacement lines collapse.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
				firstStart,
				collapseFirstEnd,
				collapseFirstPick,
				secondStart,
				collapseSecondEnd,
				collapseSecondPick,
				radius,
				"I.8.3 - Both replacement lines collapse",
				passed,
				failed)

			'--------------------------------------------
			' I.9 - Replacement line reversal.
			'--------------------------------------------

			Dim reversalFirstEnd As New PointD(
				0.5R,
				0.0R)

			Dim reversalSecondEnd As New PointD(
				0.0R,
				0.5R)

			Dim reversalFirstPick As New PointD(
				0.25R,
				0.0R)

			Dim reversalSecondPick As New PointD(
				0.0R,
				0.25R)

			'--------------------------------------------
			' I.9.1 - First replacement line reverses.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
				firstStart,
				reversalFirstEnd,
				reversalFirstPick,
				secondStart,
				secondEnd,
				secondPick,
				radius,
				"I.9.1 - First replacement line reversal",
				passed,
				failed)

			'--------------------------------------------
			' I.9.2 - Second replacement line reverses.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
				firstStart,
				firstEnd,
				firstPick,
				secondStart,
				reversalSecondEnd,
				reversalSecondPick,
				radius,
				"I.9.2 - Second replacement line reversal",
				passed,
				failed)

			'--------------------------------------------
			' I.9.3 - Both replacement lines reverse.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
				firstStart,
				reversalFirstEnd,
				reversalFirstPick,
				secondStart,
				reversalSecondEnd,
				reversalSecondPick,
				radius,
				"I.9.3 - Both replacement lines reverse",
				passed,
				failed)
			'--------------------------------------------
			' Additional Group I configurations.
			'--------------------------------------------


			'--------------------------------------------
			' Regression summary.
			'--------------------------------------------

			System.Diagnostics.Debug.WriteLine(
				"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP I CONFIGURATIONS: {configuration}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP I PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP I FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP I TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

		End Sub

		Private Shared Sub AssertLineLineFilletAccepted(
	firstStart As PointD,
	firstEnd As PointD,
	firstPick As PointD,
	secondStart As PointD,
	secondEnd As PointD,
	secondPick As PointD,
	radius As Double,
	expectedFirstStart As PointD,
	expectedFirstEnd As PointD,
	expectedSecondStart As PointD,
	expectedSecondEnd As PointD,
	expectedCenter As PointD,
	expectedSweep As Double,
	expectedClockwise As Boolean,
	distanceTolerance As Double,
	testName As String,
	ByRef passed As Integer,
	ByRef failed As Integer)

			Dim replacementFirstStart As PointD
			Dim replacementFirstEnd As PointD

			Dim replacementSecondStart As PointD
			Dim replacementSecondEnd As PointD

			Dim center As PointD

			Dim startAngle As Double
			Dim endAngle As Double
			Dim isClockwise As Boolean

			'--------------------------------------------
			' Calculate Fillet.
			'--------------------------------------------

			Dim result As Boolean =
		TryCalculateLineLineFillet(
			firstStart,
			firstEnd,
			firstPick,
			secondStart,
			secondEnd,
			secondPick,
			radius,
			replacementFirstStart,
			replacementFirstEnd,
			replacementSecondStart,
			replacementSecondEnd,
			center,
			startAngle,
			endAngle,
			isClockwise)

			AssertFilletRegression(
		result,
		testName & " - Construction accepted",
		passed,
		failed)

			If Not result Then Return

			'--------------------------------------------
			' Verify replacement endpoints.
			'--------------------------------------------

			AssertFilletRegression(
		FilletTestPointsEqual(
			replacementFirstStart,
			expectedFirstStart,
			distanceTolerance),
		testName & " - First replacement start",
		passed,
		failed)

			AssertFilletRegression(
		FilletTestPointsEqual(
			replacementFirstEnd,
			expectedFirstEnd,
			distanceTolerance),
		testName & " - First replacement end",
		passed,
		failed)

			AssertFilletRegression(
		FilletTestPointsEqual(
			replacementSecondStart,
			expectedSecondStart,
			distanceTolerance),
		testName & " - Second replacement start",
		passed,
		failed)

			AssertFilletRegression(
		FilletTestPointsEqual(
			replacementSecondEnd,
			expectedSecondEnd,
			distanceTolerance),
		testName & " - Second replacement end",
		passed,
		failed)

			'--------------------------------------------
			' Verify Fillet center.
			'--------------------------------------------

			AssertFilletRegression(
		FilletTestPointsEqual(
			center,
			expectedCenter,
			distanceTolerance),
		testName & " - Fillet center",
		passed,
		failed)

			'--------------------------------------------
			' Verify arc direction and sweep.
			'--------------------------------------------

			AssertFilletRegression(
		isClockwise = expectedClockwise,
		testName & " - Fillet direction",
		passed,
		failed)

			Dim actualSweep As Double =
		GetDirectedArcSweep(
			startAngle,
			endAngle,
			isClockwise)

			AssertFilletRegression(
		Math.Abs(actualSweep - expectedSweep) <=
			0.000000001R,
		testName & " - Fillet sweep",
		passed,
		failed)

		End Sub


		Public Shared Sub TestFilletLineLineGroupJ()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim configuration As Integer = 0

			Const radius As Double = 1.0R

			'--------------------------------------------
			' Establish valid baseline geometry.
			'--------------------------------------------

			Dim firstStart As New PointD(0.0R, 0.0R)
			Dim firstEnd As New PointD(10.0R, 0.0R)
			Dim firstPick As New PointD(5.0R, 0.0R)

			Dim secondStart As New PointD(0.0R, 0.0R)
			Dim secondEnd As New PointD(0.0R, 10.0R)
			Dim secondPick As New PointD(0.0R, 5.0R)

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			System.Diagnostics.Debug.WriteLine(
				"FILLET LINE/LINE GROUP J - NUMERICAL BOUNDARIES")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			'--------------------------------------------
			' J.1 - Nearly parallel supporting lines.
			'--------------------------------------------

			For Each angularOffset As Double In
				New Double() {0.0000000000001R,
							  -0.0000000000001R}

				Dim nearParallelEnd As New PointD(
					10.0R,
					angularOffset)

				Dim nearParallelPick As New PointD(
					5.0R,
					angularOffset / 2.0R)

				configuration += 1

				AssertLineLineFilletRejected(
					firstStart,
					firstEnd,
					firstPick,
					secondStart,
					nearParallelEnd,
					nearParallelPick,
					radius,
					$"J.1 - Nearly parallel ({angularOffset:E3})",
					passed,
					failed)

			Next

			'--------------------------------------------
			' J.2 - Nearly opposite retained directions.
			'--------------------------------------------

			For Each angularOffset As Double In
				New Double() {0.0000000000001R,
							  -0.0000000000001R}

				Dim nearOppositeEnd As New PointD(
				-10.0R,
				angularOffset)

				Dim nearOppositePick As New PointD(
					-5.0R,
					angularOffset / 2.0R)

				configuration += 1

				AssertLineLineFilletRejected(
					firstStart,
					firstEnd,
					firstPick,
					secondStart,
					nearOppositeEnd,
					nearOppositePick,
					radius,
					$"J.2 - Nearly opposite ({angularOffset:E3})",
					passed,
					failed)

			Next


			'--------------------------------------------
			' J.3 - Graphical pick projection tolerance.
			'--------------------------------------------

			Const insidePickTolerance As Double = 0.0000000000005R
			Const outsidePickTolerance As Double = 0.000000000002R

			'--------------------------------------------
			' J.3.1 - First pick inside tolerance.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
				firstStart,
				firstEnd,
				New PointD(insidePickTolerance, 0.0R),
				secondStart,
				secondEnd,
				secondPick,
				radius,
				"J.3.1 - First pick inside tolerance",
				passed,
				failed)

			'--------------------------------------------
			' J.3.2 - Second pick inside tolerance.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
				firstStart,
				firstEnd,
				firstPick,
				secondStart,
				secondEnd,
				New PointD(0.0R, insidePickTolerance),
				radius,
				"J.3.2 - Second pick inside tolerance",
				passed,
				failed)

			'--------------------------------------------
			' J.3.3 - First pick outside tolerance.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletAccepted(
				firstStart,
				firstEnd,
				New PointD(outsidePickTolerance, 0.0R),
				secondStart,
				secondEnd,
				secondPick,
				radius,
				New PointD(1.0R, 0.0R),
				firstEnd,
				New PointD(0.0R, 1.0R),
				secondEnd,
				New PointD(1.0R, 1.0R),
				Math.PI / 2.0R,
				True,
				0.000000001R,
				"J.3.3 - First pick outside tolerance",
				passed,
				failed)

			'--------------------------------------------
			' J.3.4 - Second pick outside tolerance.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletAccepted(
					firstStart,
					firstEnd,
					firstPick,
					secondStart,
					secondEnd,
					New PointD(0.0R, outsidePickTolerance),
					radius,
					New PointD(1.0R, 0.0R),
					firstEnd,
					New PointD(0.0R, 1.0R),
					secondEnd,
					New PointD(1.0R, 1.0R),
					Math.PI / 2.0R,
					True,
					0.000000001R,
					"J.3.4 - Second pick outside tolerance",
					passed,
					failed)

			'--------------------------------------------
			' J.4 and J.5 - Radius magnitude boundaries.
			'--------------------------------------------

			Dim boundaryRadii As Double() = {
				0.000000001R,
				0.000001R,
				1000.0R,
				1000000.0R
			}

			Dim boundaryRadiusNames As String() = {
					"J.4.1 - Very small radius",
					"J.4.2 - Small radius",
					"J.5.1 - Large radius",
					"J.5.2 - Very large radius"
				}

			For boundaryIndex As Integer =
				0 To boundaryRadii.Length - 1

				Dim testRadius As Double =
					boundaryRadii(boundaryIndex)

				Dim testLineLength As Double =
					testRadius * 10.0R

				Dim testFirstEnd As New PointD(
					testLineLength,
					0.0R)

				Dim testSecondEnd As New PointD(
					0.0R,
					testLineLength)

				Dim testFirstPick As New PointD(
					testLineLength / 2.0R,
					0.0R)

				Dim testSecondPick As New PointD(
					0.0R,
					testLineLength / 2.0R)

				Dim expectedFirstTangent As New PointD(
					testRadius,
					0.0R)

				Dim expectedSecondTangent As New PointD(
					0.0R,
					testRadius)

				Dim expectedCenter As New PointD(
					testRadius,
					testRadius)

				Dim testDistanceTolerance As Double =
					testRadius * 0.000000001R

				configuration += 1

				AssertLineLineFilletAccepted(
					firstStart,
					testFirstEnd,
					testFirstPick,
					secondStart,
					testSecondEnd,
					testSecondPick,
					testRadius,
					expectedFirstTangent,
					testFirstEnd,
					expectedSecondTangent,
					testSecondEnd,
					expectedCenter,
					Math.PI / 2.0R,
					True,
					testDistanceTolerance,
					boundaryRadiusNames(boundaryIndex),
					passed,
					failed)

			Next

			'--------------------------------------------
			' J.6 - Large coordinate translations.
			'--------------------------------------------

			Dim largeTranslations As PointD() = {
	New PointD(1000000.0R, -1000000.0R),
	New PointD(-1000000000.0R, 1000000000.0R)
}

			For translationIndex As Integer =
	0 To largeTranslations.Length - 1

				Dim translation As PointD =
		largeTranslations(translationIndex)

				Dim translatedOrigin As New PointD(
		translation.X,
		translation.Y)

				Dim translatedFirstEnd As New PointD(
		translation.X + 10.0R,
		translation.Y)

				Dim translatedSecondEnd As New PointD(
		translation.X,
		translation.Y + 10.0R)

				Dim translatedFirstPick As New PointD(
		translation.X + 5.0R,
		translation.Y)

				Dim translatedSecondPick As New PointD(
		translation.X,
		translation.Y + 5.0R)

				Dim expectedFirstTangent As New PointD(
		translation.X + radius,
		translation.Y)

				Dim expectedSecondTangent As New PointD(
		translation.X,
		translation.Y + radius)

				Dim expectedCenter As New PointD(
		translation.X + radius,
		translation.Y + radius)

				configuration += 1

				AssertLineLineFilletAccepted(
		translatedOrigin,
		translatedFirstEnd,
		translatedFirstPick,
		translatedOrigin,
		translatedSecondEnd,
		translatedSecondPick,
		radius,
		expectedFirstTangent,
		translatedFirstEnd,
		expectedSecondTangent,
		translatedSecondEnd,
		expectedCenter,
		Math.PI / 2.0R,
		True,
		0.000000001R,
		$"J.6.{translationIndex + 1} - " &
		"Large coordinate translation",
		passed,
		failed)

			Next

			'--------------------------------------------
			' J.7 - Near-collapse replacement geometry.
			'--------------------------------------------

			Const nearCollapseOffset As Double = 0.000001R

			Dim nearCollapseValidEnd As New PointD(
	radius + nearCollapseOffset,
	0.0R)

			Dim nearCollapseInvalidEnd As New PointD(
	radius - nearCollapseOffset,
	0.0R)

			Dim nearCollapseValidPick As New PointD(
	nearCollapseValidEnd.X / 2.0R,
	0.0R)

			Dim nearCollapseInvalidPick As New PointD(
	nearCollapseInvalidEnd.X / 2.0R,
	0.0R)

			'--------------------------------------------
			' J.7.1 - Small positive replacement length.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletAccepted(
	firstStart,
	nearCollapseValidEnd,
	nearCollapseValidPick,
	secondStart,
	secondEnd,
	secondPick,
	radius,
	New PointD(radius, 0.0R),
	nearCollapseValidEnd,
	New PointD(0.0R, radius),
	secondEnd,
	New PointD(radius, radius),
	Math.PI / 2.0R,
	True,
	0.000000001R,
	"J.7.1 - Small positive replacement length",
	passed,
	failed)

			'--------------------------------------------
			' J.7.2 - Small negative replacement length.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
	firstStart,
	nearCollapseInvalidEnd,
	nearCollapseInvalidPick,
	secondStart,
	secondEnd,
	secondPick,
	radius,
	"J.7.2 - Near-collapse replacement reversal",
	passed,
	failed)

			'--------------------------------------------
			' J.8 - Overflow and underflow protection.
			'--------------------------------------------

			'--------------------------------------------
			' J.8.1 - Line direction subtraction overflow.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
	New PointD(-Double.MaxValue, 0.0R),
	New PointD(Double.MaxValue, 0.0R),
	firstPick,
	secondStart,
	secondEnd,
	secondPick,
	radius,
	"J.8.1 - Line direction subtraction overflow",
	passed,
	failed)

			'--------------------------------------------
			' J.8.2 - Tangent distance overflow.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
	firstStart,
	firstEnd,
	firstPick,
	secondStart,
	New PointD(10.0R, 10.0R),
	New PointD(5.0R, 5.0R),
	Double.MaxValue,
	"J.8.2 - Tangent distance overflow",
	passed,
	failed)

			'--------------------------------------------
			' J.8.3 - Tangent distance underflow.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRejected(
	firstStart,
	firstEnd,
	firstPick,
	secondStart,
	New PointD(-10.0R, 1.0R),
	New PointD(-5.0R, 0.5R),
	Double.Epsilon,
	"J.8.3 - Tangent distance underflow",
	passed,
	failed)

			'--------------------------------------------
			' J.8.4 - Coordinate precision collapse.
			'--------------------------------------------

			Dim precisionOrigin As New PointD(
	1.0E+20R,
	1.0E+20R)

			Dim precisionFirstEnd As New PointD(
	precisionOrigin.X + 10.0R,
	precisionOrigin.Y)

			Dim precisionSecondEnd As New PointD(
	precisionOrigin.X,
	precisionOrigin.Y + 10.0R)

			configuration += 1

			AssertLineLineFilletRejected(
	precisionOrigin,
	precisionFirstEnd,
	precisionOrigin,
	precisionOrigin,
	precisionSecondEnd,
	precisionOrigin,
	radius,
	"J.8.4 - Coordinate precision collapse",
	passed,
	failed)


			'--------------------------------------------
			' Group J configurations.
			'--------------------------------------------


			'--------------------------------------------
			' Regression summary.
			'--------------------------------------------

			System.Diagnostics.Debug.WriteLine(
				"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP J CONFIGURATIONS: {configuration}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP J PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP J FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP J TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

		End Sub

		Private Shared Sub AssertLineLineFilletRecovery(
			invalidFirstStart As PointD,
			invalidFirstEnd As PointD,
			invalidFirstPick As PointD,
			invalidSecondStart As PointD,
			invalidSecondEnd As PointD,
			invalidSecondPick As PointD,
			invalidRadius As Double,
			testName As String,
			ByRef passed As Integer,
			ByRef failed As Integer)

			'--------------------------------------------
			' Valid baseline geometry.
			'--------------------------------------------

			Dim firstStart As New PointD(0.0R, 0.0R)
			Dim firstEnd As New PointD(10.0R, 0.0R)
			Dim firstPick As New PointD(5.0R, 0.0R)

			Dim secondStart As New PointD(0.0R, 0.0R)
			Dim secondEnd As New PointD(0.0R, 10.0R)
			Dim secondPick As New PointD(0.0R, 5.0R)

			Const radius As Double = 1.0R

			'--------------------------------------------
			' Reuse these outputs throughout the cycle.
			'--------------------------------------------

			Dim replacementFirstStart As PointD
			Dim replacementFirstEnd As PointD

			Dim replacementSecondStart As PointD
			Dim replacementSecondEnd As PointD

			Dim center As PointD

			Dim startAngle As Double
			Dim endAngle As Double
			Dim isClockwise As Boolean

			'--------------------------------------------
			' Stage 1 - Establish valid output geometry.
			'--------------------------------------------

			Dim result As Boolean =
				TryCalculateLineLineFillet(
					firstStart,
					firstEnd,
					firstPick,
					secondStart,
					secondEnd,
					secondPick,
					radius,
					replacementFirstStart,
					replacementFirstEnd,
					replacementSecondStart,
					replacementSecondEnd,
					center,
					startAngle,
					endAngle,
					isClockwise)

			AssertFilletRegression(
				result,
				testName & " - Initial construction accepted",
				passed,
				failed)

			'--------------------------------------------
			' Stage 2 - Reject invalid construction.
			'--------------------------------------------

			result =
				TryCalculateLineLineFillet(
					invalidFirstStart,
					invalidFirstEnd,
					invalidFirstPick,
					invalidSecondStart,
					invalidSecondEnd,
					invalidSecondPick,
					invalidRadius,
					replacementFirstStart,
					replacementFirstEnd,
					replacementSecondStart,
					replacementSecondEnd,
					center,
					startAngle,
					endAngle,
					isClockwise)

			AssertFilletRegression(
				Not result,
				testName & " - Invalid construction rejected",
				passed,
				failed)

			'--------------------------------------------
			' Verify defined failure output state.
			'--------------------------------------------

			AssertFilletRegression(
				FilletTestPointsEqual(
					replacementFirstStart,
					invalidFirstStart,
					0.0R),
				testName & " - Rejected first start",
				passed,
				failed)

			AssertFilletRegression(
				FilletTestPointsEqual(
					replacementFirstEnd,
					invalidFirstEnd,
					0.0R),
				testName & " - Rejected first end",
				passed,
				failed)

			AssertFilletRegression(
				FilletTestPointsEqual(
					replacementSecondStart,
					invalidSecondStart,
					0.0R),
				testName & " - Rejected second start",
				passed,
				failed)

			AssertFilletRegression(
				FilletTestPointsEqual(
					replacementSecondEnd,
					invalidSecondEnd,
					0.0R),
				testName & " - Rejected second end",
				passed,
				failed)

			AssertFilletRegression(
				FilletTestPointsEqual(
					center,
					New PointD(0.0R, 0.0R),
					0.0R),
				testName & " - Rejected center reset",
				passed,
				failed)

			AssertFilletRegression(
				startAngle = 0.0R,
				testName & " - Rejected start angle reset",
				passed,
				failed)

			AssertFilletRegression(
				endAngle = 0.0R,
				testName & " - Rejected end angle reset",
				passed,
				failed)

			AssertFilletRegression(
				Not isClockwise,
				testName & " - Rejected direction reset",
				passed,
				failed)

			'--------------------------------------------
			' Stage 3 - Recover valid construction.
			'--------------------------------------------

			result =
				TryCalculateLineLineFillet(
					firstStart,
					firstEnd,
					firstPick,
					secondStart,
					secondEnd,
					secondPick,
					radius,
					replacementFirstStart,
					replacementFirstEnd,
					replacementSecondStart,
					replacementSecondEnd,
					center,
					startAngle,
					endAngle,
					isClockwise)

			AssertFilletRegression(
				result,
				testName & " - Recovery construction accepted",
				passed,
				failed)

			AssertFilletRegression(
				FilletTestPointsEqual(
					replacementFirstStart,
					New PointD(1.0R, 0.0R)),
				testName & " - Recovery first start",
				passed,
				failed)

			AssertFilletRegression(
				FilletTestPointsEqual(
					replacementFirstEnd,
					firstEnd,
					0.0R),
				testName & " - Recovery first end",
				passed,
				failed)

			AssertFilletRegression(
				FilletTestPointsEqual(
					replacementSecondStart,
					New PointD(0.0R, 1.0R)),
				testName & " - Recovery second start",
				passed,
				failed)

			AssertFilletRegression(
				FilletTestPointsEqual(
					replacementSecondEnd,
					secondEnd,
					0.0R),
				testName & " - Recovery second end",
				passed,
				failed)

			AssertFilletRegression(
				FilletTestPointsEqual(
					center,
					New PointD(1.0R, 1.0R)),
				testName & " - Recovery center",
				passed,
				failed)

			AssertFilletRegression(
				FilletTestAnglesEqual(
					startAngle,
					Math.PI * 1.5R),
				testName & " - Recovery start angle",
				passed,
				failed)

			AssertFilletRegression(
				FilletTestAnglesEqual(
					endAngle,
					Math.PI),
				testName & " - Recovery end angle",
				passed,
				failed)

			AssertFilletRegression(
				isClockwise,
				testName & " - Recovery direction",
				passed,
				failed)

		End Sub

		Public Shared Sub TestFilletLineLineGroupK()

			Dim passed As Integer = 0
			Dim failed As Integer = 0

			Dim configuration As Integer = 0

			Const radius As Double = 1.0R

			Dim firstStart As New PointD(0.0R, 0.0R)
			Dim firstEnd As New PointD(10.0R, 0.0R)
			Dim firstPick As New PointD(5.0R, 0.0R)

			Dim secondStart As New PointD(0.0R, 0.0R)
			Dim secondEnd As New PointD(0.0R, 10.0R)
			Dim secondPick As New PointD(0.0R, 5.0R)

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			System.Diagnostics.Debug.WriteLine(
				"FILLET LINE/LINE GROUP K - REJECTION INTEGRITY AND RECOVERY")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

			'--------------------------------------------
			' K.1 - Zero-length line.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRecovery(
				firstStart,
				firstStart,
				firstStart,
				secondStart,
				secondEnd,
				secondPick,
				radius,
				"K.1 - Zero-length line",
				passed,
				failed)

			'--------------------------------------------
			' K.2 - Parallel supporting lines.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRecovery(
				firstStart,
				firstEnd,
				firstPick,
				New PointD(0.0R, 5.0R),
				New PointD(10.0R, 5.0R),
				New PointD(5.0R, 5.0R),
				radius,
				"K.2 - Parallel supporting lines",
				passed,
				failed)

			'--------------------------------------------
			' K.3 - Invalid radius.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRecovery(
				firstStart,
				firstEnd,
				firstPick,
				secondStart,
				secondEnd,
				secondPick,
				-1.0R,
				"K.3 - Invalid radius",
				passed,
				failed)

			'--------------------------------------------
			' K.4 - Ambiguous graphical pick.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRecovery(
				firstStart,
				firstEnd,
				firstStart,
				secondStart,
				secondEnd,
				secondPick,
				radius,
				"K.4 - Ambiguous graphical pick",
				passed,
				failed)

			'--------------------------------------------
			' K.5 - Replacement line collapse.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRecovery(
				firstStart,
				New PointD(1.0R, 0.0R),
				New PointD(0.5R, 0.0R),
				secondStart,
				secondEnd,
				secondPick,
				radius,
				"K.5 - Replacement line collapse",
				passed,
				failed)

			'--------------------------------------------
			' K.6 - Replacement line reversal.
			'--------------------------------------------

			configuration += 1

			AssertLineLineFilletRecovery(
				firstStart,
				New PointD(0.5R, 0.0R),
				New PointD(0.25R, 0.0R),
				secondStart,
				secondEnd,
				secondPick,
				radius,
				"K.6 - Replacement line reversal",
				passed,
				failed)

			'--------------------------------------------
			' Regression summary.
			'--------------------------------------------

			System.Diagnostics.Debug.WriteLine(
				"--------------------------------------------")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP K CONFIGURATIONS: {configuration}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP K PASSED: {passed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP K FAILED: {failed}")

			System.Diagnostics.Debug.WriteLine(
				$"GROUP K TOTAL:  {passed + failed}")

			System.Diagnostics.Debug.WriteLine(
				"============================================")

		End Sub
	End Class

#End Region

End Namespace
