Imports FabV25_WIN8.ToolShapes

Public Class frmSplit
    Private _previewPalette As (
    Target As Color,
    Intersector As Color,
    Marker As Color) =
    PreviewColors.GetPreviewColors(Color.Cyan)

    Private _isResetting As Boolean = False

    Private _lastEntitySlot As Integer = 1

    Private _targetPartEntity As GeoEntity
    Private _intersectorPartEntity As GeoEntity

    Private _targetManufacturingContour As ContourFeature
    Private _intersectorManufacturingContour As ContourFeature

    Private _targetSegmentIndex As Integer = -1
    Private _intersectorSegmentIndex As Integer = -1

    Private _targetOriginalSegment As IPathSegment
    Private _intersectorOriginalSegment As IPathSegment

    Private _targetOriginalGeometry As (
    GeometryType As String,
    StartX As Double,
    StartY As Double,
    EndX As Double,
    EndY As Double,
    CenterX As Double,
    CenterY As Double,
    Radius As Double,
    StartAngle As Double,
    EndAngle As Double,
    IsClockwise As Boolean)?

    Private _intersectorOriginalGeometry As (
    GeometryType As String,
    StartX As Double,
    StartY As Double,
    EndX As Double,
    EndY As Double,
    CenterX As Double,
    CenterY As Double,
    Radius As Double,
    StartAngle As Double,
    EndAngle As Double,
    IsClockwise As Boolean)?

    Private ReadOnly _splitLocations As New List(Of (
    X As Double,
    Y As Double))
    Private ReadOnly _splitSegments As New List(Of IPathSegment)

    Public Event AcceptRequested As EventHandler
    Public Event CancelRequested As EventHandler
    Public Event PreviewChanged As EventHandler

    Public ReadOnly Property ActiveNearPointParameter As String

        Get

            If Convert.ToString(
            rowSplitMethod.Properties.Value) <>
            "Split At Near Point" Then

                Return String.Empty

            End If

            If vgSplit.FocusedRow Is catSplitNearPoint Then

                Return "XY"

            End If

            If vgSplit.FocusedRow Is rowSplitX Then

                Return "X"

            End If

            If vgSplit.FocusedRow Is rowSplitY Then

                Return "Y"

            End If

            Return String.Empty

        End Get

    End Property

    Public ReadOnly Property GeometryFilter As TrimExtendGeometryFilter

        Get

            Select Case Convert.ToString(
            rowGeometryFilter.Properties.Value)

                Case "PartGeo"

                    Return TrimExtendGeometryFilter.PartGeo

                Case "ManufacturingGeo"

                    Return TrimExtendGeometryFilter.ManufacturingGeo

                Case Else

                    Return TrimExtendGeometryFilter.AllGeometry

            End Select

        End Get

    End Property

    Public ReadOnly Property PreviewColor As Color
        Get

            Dim colorValue As Object =
            rowPreviewColor.Properties.Value

            If TypeOf colorValue Is Color Then

                Dim selectedColor As Color =
                CType(colorValue, Color)

                If Not selectedColor.IsEmpty Then

                    Return selectedColor

                End If

            End If

            Return Color.Cyan

        End Get
    End Property

    Public ReadOnly Property TargetPreviewColor As Color
        Get

            Return _previewPalette.Target

        End Get
    End Property

    Public ReadOnly Property IntersectorPreviewColor As Color
        Get

            Return _previewPalette.Intersector

        End Get
    End Property

    Public ReadOnly Property MarkerPreviewColor As Color
        Get

            Return _previewPalette.Marker

        End Get
    End Property


    Public ReadOnly Property ActiveEntitySlot As Integer

        Get

            If vgSplit.FocusedRow Is rowSpltEntity Then

                Return 1

            End If

            If vgSplit.FocusedRow Is rowSplitIntersector AndAlso
           rowSplitIntersector.Visible Then

                Return 2

            End If

            Return 0

        End Get

    End Property

    Public ReadOnly Property RequiresIntersector As Boolean

        Get

            Return Convert.ToString(
            rowSplitMethod.Properties.Value) =
            "Split At Intersector"

        End Get

    End Property

    Public Sub ResetOperation(
        Optional resetMethod As Boolean = True)

        _isResetting = True

        Try

            _lastEntitySlot = 1

            ' Clear target acquisition state.
            _targetPartEntity = Nothing
            _targetManufacturingContour = Nothing
            _targetSegmentIndex = -1
            _targetOriginalSegment = Nothing
            _targetOriginalGeometry = Nothing

            ' Clear intersector acquisition state.
            _intersectorPartEntity = Nothing
            _intersectorManufacturingContour = Nothing
            _intersectorSegmentIndex = -1
            _intersectorOriginalSegment = Nothing
            _intersectorOriginalGeometry = Nothing

            ' Clear temporary split solution.
            _splitLocations.Clear()
            _splitSegments.Clear()

            If resetMethod Then

                rowSplitMethod.Properties.Value =
        "Split At Midpoint"

                rowGeometryFilter.Properties.Value =
        "All Geometry"

            End If

            rowSpltEntity.Properties.Value = "Select Entity"
            rowSplitDistance.Properties.Value = Nothing
            rowSplitX.Properties.Value = Nothing
            rowSplitY.Properties.Value = Nothing
            rowSplitIntersector.Properties.Value = "Select Entity"

            sbAccept.Enabled = False

            lblSplitStatus.Text = "Select entity to split."

            UpdateParameterVisibility()

            vgSplit.FocusedRow = rowSpltEntity

        Finally

            _isResetting = False

        End Try

        RaiseEvent PreviewChanged(Me, EventArgs.Empty)

    End Sub

    Private Sub UpdateParameterVisibility()

        Dim method As String =
            Convert.ToString(rowSplitMethod.Properties.Value)

        rowSplitDistance.Visible =
            method = "Split From Start" OrElse
            method = "Split From End"

        Dim showNearPoint As Boolean =
            method = "Split At Near Point"

        catSplitNearPoint.Visible = showNearPoint
        rowSplitX.Visible = showNearPoint
        rowSplitY.Visible = showNearPoint

        rowSplitIntersector.Visible =
            method = "Split At Intersector"

    End Sub

    Private Sub frmSplit_Load(
        sender As Object,
        e As EventArgs
        ) Handles MyBase.Load


        rowPreviewColor.Properties.Value = Color.Cyan

        ResetOperation()

    End Sub

    Private Sub repSplitMethod_EditValueChanged(
    sender As Object,
    e As EventArgs
    ) Handles repSplitMethod.EditValueChanged

        If _isResetting Then Return

        If vgSplit.FocusedRow IsNot rowSplitMethod Then Return

        vgSplit.PostEditor()

    End Sub

    Private Sub vgSplit_CellValueChanged(
    sender As Object,
    e As DevExpress.XtraVerticalGrid.Events.CellValueChangedEventArgs
    ) Handles vgSplit.CellValueChanged

        If _isResetting Then Return

        If e.Row Is rowPreviewColor Then

            _previewPalette =
        PreviewColors.GetPreviewColors(PreviewColor)

            RaiseEvent PreviewChanged(Me, EventArgs.Empty)

            Return

        End If

        If e.Row Is rowSplitMethod Then

            ResetOperation(resetMethod:=False)

        ElseIf e.Row Is rowGeometryFilter Then

            If _lastEntitySlot = 2 AndAlso
           rowSplitIntersector.Visible Then

                vgSplit.FocusedRow = rowSplitIntersector

            Else

                vgSplit.FocusedRow = rowSpltEntity

            End If

        ElseIf e.Row Is rowSplitDistance OrElse
           e.Row Is rowSplitX OrElse
           e.Row Is rowSplitY Then

            UpdateSplitSolution()

        End If

    End Sub

    Private Sub sbAccept_Click(
    sender As Object,
    e As EventArgs
    ) Handles sbAccept.Click

        If _isResetting Then Return

        If Not sbAccept.Enabled Then Return

        RaiseEvent AcceptRequested(Me, EventArgs.Empty)

    End Sub

    Private Sub sbCancel_Click(
    sender As Object,
    e As EventArgs
    ) Handles sbCancel.Click

        RaiseEvent CancelRequested(Me, EventArgs.Empty)

    End Sub

    Private Sub vgSplit_ShowingEditor(
    sender As Object,
    e As System.ComponentModel.CancelEventArgs
    ) Handles vgSplit.ShowingEditor

        If vgSplit.FocusedRow Is rowSpltEntity OrElse
           vgSplit.FocusedRow Is rowSplitIntersector Then

            e.Cancel = True

        End If

    End Sub

    Private Sub vgSplit_FocusedRowChanged(
    sender As Object,
    e As DevExpress.XtraVerticalGrid.Events.FocusedRowChangedEventArgs
    ) Handles vgSplit.FocusedRowChanged

        If _isResetting Then Return

        Dim entitySlot As Integer = ActiveEntitySlot

        If entitySlot = 1 OrElse entitySlot = 2 Then

            _lastEntitySlot = entitySlot

        End If

    End Sub

    Private Sub repGeometryFilter_EditValueChanged(
        sender As Object,
        e As EventArgs
        ) Handles repGeometryFilter.EditValueChanged

        If _isResetting Then Return

        If vgSplit.FocusedRow IsNot rowGeometryFilter Then Return

        vgSplit.PostEditor()

    End Sub

    Private Sub repPreviewColor_EditValueChanged(
    sender As Object,
    e As EventArgs) Handles repPreviewColor.EditValueChanged

        If _isResetting Then Return

        If vgSplit.FocusedRow IsNot rowPreviewColor Then Return

        vgSplit.PostEditor()

    End Sub

    Private Function IsValidEntitySelection(
    partEntity As GeoEntity,
    manufacturingContour As ContourFeature,
    segmentIndex As Integer) As Boolean

        ' Exactly one geometry domain must be supplied.
        If partEntity IsNot Nothing AndAlso
           manufacturingContour IsNot Nothing Then

            Return False

        End If

        ' Validate PartGeo selection.
        If partEntity IsNot Nothing Then

            If segmentIndex <> -1 Then Return False

            Return TypeOf partEntity Is GeoLine OrElse
                   TypeOf partEntity Is GeoArc OrElse
                   TypeOf partEntity Is GeoCircle

        End If

        ' Validate ManufacturingGeo selection.
        If manufacturingContour Is Nothing Then
            Return False
        End If

        If manufacturingContour.Path Is Nothing OrElse
           manufacturingContour.Path.Segments Is Nothing Then

            Return False

        End If

        If segmentIndex < 0 Then Return False

        Dim segments As List(Of IPathSegment) =
            manufacturingContour.Path.Segments.ToList()

        If segmentIndex >= segments.Count Then
            Return False
        End If

        Dim segment As IPathSegment =
            segments(segmentIndex)

        Return TypeOf segment Is LineSegment2D OrElse
               TypeOf segment Is ArcSegment2D

    End Function

    Private Function IsDuplicateEntity(
    entitySlot As Integer,
    partEntity As GeoEntity,
    manufacturingContour As ContourFeature,
    segmentIndex As Integer) As Boolean

        Select Case entitySlot

            Case 1

                If partEntity IsNot Nothing Then

                    Return partEntity Is _intersectorPartEntity

                End If

                If manufacturingContour IsNot Nothing Then

                    Return manufacturingContour Is
                        _intersectorManufacturingContour AndAlso
                        segmentIndex = _intersectorSegmentIndex

                End If

            Case 2

                If partEntity IsNot Nothing Then

                    Return partEntity Is _targetPartEntity

                End If

                If manufacturingContour IsNot Nothing Then

                    Return manufacturingContour Is
                        _targetManufacturingContour AndAlso
                        segmentIndex = _targetSegmentIndex

                End If

        End Select

        Return False

    End Function

    Private Function CapturePartOriginalGeometry(
    entity As GeoEntity) As (
        GeometryType As String,
        StartX As Double,
        StartY As Double,
        EndX As Double,
        EndY As Double,
        CenterX As Double,
        CenterY As Double,
        Radius As Double,
        StartAngle As Double,
        EndAngle As Double,
        IsClockwise As Boolean)?

        If TypeOf entity Is GeoLine Then

            Dim line As GeoLine =
                DirectCast(entity, GeoLine)

            If line.StartPoint Is Nothing OrElse
               line.EndPoint Is Nothing Then

                Return Nothing

            End If

            Return (
                "Line",
                line.StartPoint.X,
                line.StartPoint.Y,
                line.EndPoint.X,
                line.EndPoint.Y,
                0.0R,
                0.0R,
                0.0R,
                0.0R,
                0.0R,
                False)

        ElseIf TypeOf entity Is GeoArc Then

            Dim arc As GeoArc =
                DirectCast(entity, GeoArc)

            If arc.StartPoint Is Nothing OrElse
               arc.EndPoint Is Nothing OrElse
               arc.Center Is Nothing Then

                Return Nothing

            End If

            Const radiansPerDegree As Double = Math.PI / 180.0R

            Return (
                "Arc",
                arc.StartPoint.X,
                arc.StartPoint.Y,
                arc.EndPoint.X,
                arc.EndPoint.Y,
                arc.Center.X,
                arc.Center.Y,
                arc.Radius,
                arc.StartAngle * radiansPerDegree,
                arc.EndAngle * radiansPerDegree,
                arc.IsClockwise)

        ElseIf TypeOf entity Is GeoCircle Then

            Dim circle As GeoCircle =
                DirectCast(entity, GeoCircle)

            If circle.Center Is Nothing Then

                Return Nothing

            End If

            ' A circle begins and ends at the 3 o'clock position.
            Dim startX As Double =
                circle.Center.X + circle.Radius

            Dim startY As Double =
                circle.Center.Y

            Return (
                "Circle",
                startX,
                startY,
                startX,
                startY,
                circle.Center.X,
                circle.Center.Y,
                circle.Radius,
                0.0R,
                0.0R,
                circle.IsClockwise)

        End If

        Return Nothing

    End Function

    Private Function IsOriginalPartGeometryValid(
    entitySlot As Integer) As Boolean

        Dim entity As GeoEntity = Nothing

        Select Case entitySlot

            Case 1

                entity = _targetPartEntity

            Case 2

                entity = _intersectorPartEntity

            Case Else

                Return False

        End Select

        If entity Is Nothing Then Return False

        Dim originalGeometry =
        If(entitySlot = 1,
           _targetOriginalGeometry,
           _intersectorOriginalGeometry)

        If Not originalGeometry.HasValue Then

            Return False

        End If

        Dim currentGeometry =
        CapturePartOriginalGeometry(entity)

        If Not currentGeometry.HasValue Then

            Return False

        End If

        Dim original = originalGeometry.Value
        Dim current = currentGeometry.Value

        Return original.GeometryType = current.GeometryType AndAlso
           original.StartX = current.StartX AndAlso
           original.StartY = current.StartY AndAlso
           original.EndX = current.EndX AndAlso
           original.EndY = current.EndY AndAlso
           original.CenterX = current.CenterX AndAlso
           original.CenterY = current.CenterY AndAlso
           original.Radius = current.Radius AndAlso
           original.StartAngle = current.StartAngle AndAlso
           original.EndAngle = current.EndAngle AndAlso
           original.IsClockwise = current.IsClockwise

    End Function

    Private Function IsOriginalManufacturingSegmentValid(
    entitySlot As Integer) As Boolean

        Dim contour As ContourFeature = Nothing
        Dim segmentIndex As Integer = -1
        Dim originalSegment As IPathSegment = Nothing

        Select Case entitySlot

            Case 1

                contour = _targetManufacturingContour
                segmentIndex = _targetSegmentIndex
                originalSegment = _targetOriginalSegment

            Case 2

                contour = _intersectorManufacturingContour
                segmentIndex = _intersectorSegmentIndex
                originalSegment = _intersectorOriginalSegment

            Case Else

                Return False

        End Select

        If contour Is Nothing OrElse
       contour.Path Is Nothing OrElse
       contour.Path.Segments Is Nothing OrElse
       originalSegment Is Nothing OrElse
       segmentIndex < 0 Then

            Return False

        End If

        Dim currentSegment As IPathSegment =
        contour.Path.Segments.ElementAtOrDefault(segmentIndex)

        If currentSegment Is Nothing Then

            Return False

        End If

        Return Object.ReferenceEquals(
        currentSegment,
        originalSegment)

    End Function

    Public Function IsSelectedEntityStillValid(
    entitySlot As Integer) As Boolean

        Dim partEntity As GeoEntity = Nothing
        Dim manufacturingContour As ContourFeature = Nothing
        Dim segmentIndex As Integer = -1

        Select Case entitySlot

            Case 1

                partEntity = _targetPartEntity
                manufacturingContour = _targetManufacturingContour
                segmentIndex = _targetSegmentIndex

                If Not _targetOriginalGeometry.HasValue Then
                    Return False
                End If

            Case 2

                partEntity = _intersectorPartEntity
                manufacturingContour = _intersectorManufacturingContour
                segmentIndex = _intersectorSegmentIndex

                If Not _intersectorOriginalGeometry.HasValue Then
                    Return False
                End If

            Case Else

                Return False

        End Select

        If Not IsValidEntitySelection(
        partEntity,
        manufacturingContour,
        segmentIndex) Then

            Return False

        End If

        If partEntity IsNot Nothing Then

            Return IsOriginalPartGeometryValid(entitySlot)

        ElseIf manufacturingContour IsNot Nothing Then

            Return IsOriginalManufacturingSegmentValid(entitySlot)

        End If

        Return False

    End Function

    Public Function TryGetOriginalGeometry(
    entitySlot As Integer,
    ByRef geometry As (
        GeometryType As String,
        StartX As Double,
        StartY As Double,
        EndX As Double,
        EndY As Double,
        CenterX As Double,
        CenterY As Double,
        Radius As Double,
        StartAngle As Double,
        EndAngle As Double,
        IsClockwise As Boolean)) As Boolean

        geometry = Nothing

        Select Case entitySlot

            Case 1

                If Not _targetOriginalGeometry.HasValue Then

                    Return False

                End If

                geometry = _targetOriginalGeometry.Value

            Case 2

                If Not _intersectorOriginalGeometry.HasValue Then

                    Return False

                End If

                geometry = _intersectorOriginalGeometry.Value

            Case Else

                Return False

        End Select

        Return True

    End Function

    Public Function TryGetSelectedEntity(
    entitySlot As Integer,
    ByRef partEntity As GeoEntity,
    ByRef manufacturingContour As ContourFeature,
    ByRef segmentIndex As Integer) As Boolean

        partEntity = Nothing
        manufacturingContour = Nothing
        segmentIndex = -1

        Select Case entitySlot

            Case 1

                If Not _targetOriginalGeometry.HasValue Then

                    Return False

                End If

                partEntity = _targetPartEntity
                manufacturingContour = _targetManufacturingContour
                segmentIndex = _targetSegmentIndex

            Case 2

                If Not _intersectorOriginalGeometry.HasValue Then

                    Return False

                End If

                partEntity = _intersectorPartEntity
                manufacturingContour = _intersectorManufacturingContour
                segmentIndex = _intersectorSegmentIndex

            Case Else

                Return False

        End Select

        Return True

    End Function

    Public Function GetSplitLocations() As IReadOnlyList(Of (
    X As Double,
    Y As Double))

        Return _splitLocations.ToList().AsReadOnly()

    End Function

    Public Function GetSplitSegments() As IReadOnlyList(Of IPathSegment)

        Return _splitSegments.ToList().AsReadOnly()

    End Function

    Private Function CaptureManufacturingOriginalGeometry(
    contour As ContourFeature,
    segmentIndex As Integer) As (
        GeometryType As String,
        StartX As Double,
        StartY As Double,
        EndX As Double,
        EndY As Double,
        CenterX As Double,
        CenterY As Double,
        Radius As Double,
        StartAngle As Double,
        EndAngle As Double,
        IsClockwise As Boolean)?

        If contour Is Nothing OrElse
           contour.Path Is Nothing OrElse
           contour.Path.Segments Is Nothing Then

            Return Nothing

        End If

        Dim segments As List(Of IPathSegment) =
            contour.Path.Segments.ToList()

        If segmentIndex < 0 OrElse
           segmentIndex >= segments.Count Then

            Return Nothing

        End If

        Dim segment As IPathSegment =
            segments(segmentIndex)

        If TypeOf segment Is LineSegment2D Then

            Dim line As LineSegment2D =
                DirectCast(segment, LineSegment2D)

            Return (
                "Line",
                line.StartPointD.X,
                line.StartPointD.Y,
                line.EndPointD.X,
                line.EndPointD.Y,
                0.0R,
                0.0R,
                0.0R,
                0.0R,
                0.0R,
                False)

        ElseIf TypeOf segment Is ArcSegment2D Then

            Dim arc As ArcSegment2D =
                DirectCast(segment, ArcSegment2D)

            Dim sweep As Double =
                ToolShapes.Geometry2D.GetDirectedArcSweep(
                    arc.StartAngle,
                    arc.EndAngle,
                    arc.IsClockwise)

            If Double.IsNaN(sweep) OrElse
               Double.IsInfinity(sweep) OrElse
               sweep <= 0.000000000001R Then

                Return Nothing

            End If

            Dim geometryType As String =
                If(sweep >= Math.PI * 2.0R -
                   0.000000000001R,
                   "Circle",
                   "Arc")

            Return (
                geometryType,
                arc.StartPointD.X,
                arc.StartPointD.Y,
                arc.EndPointD.X,
                arc.EndPointD.Y,
                arc.CenterD.X,
                arc.CenterD.Y,
                arc.Radius,
                arc.StartAngle,
                arc.EndAngle,
                arc.IsClockwise)

        End If

        Return Nothing

    End Function


    Private Function TryGetTargetLength(
    ByRef totalLength As Double) As Boolean

        totalLength = 0.0R

        Const tolerance As Double = 0.000000000001R
        Const twoPi As Double = 2.0R * Math.PI

        If Not _targetOriginalGeometry.HasValue Then
            Return False
        End If

        Dim geometry = _targetOriginalGeometry.Value

        Dim candidateLength As Double = 0.0R

        Select Case geometry.GeometryType

            Case "Line"

                Dim dx As Double =
                geometry.EndX - geometry.StartX

                Dim dy As Double =
                geometry.EndY - geometry.StartY

                candidateLength =
                Math.Sqrt(dx * dx + dy * dy)

            Case "Arc"

                If Double.IsNaN(geometry.Radius) OrElse
               Double.IsInfinity(geometry.Radius) OrElse
               geometry.Radius <= 0.0R Then

                    Return False

                End If

                Dim sweep As Double =
                ToolShapes.Geometry2D.GetDirectedArcSweep(
                    geometry.StartAngle,
                    geometry.EndAngle,
                    geometry.IsClockwise)

                If Double.IsNaN(sweep) OrElse
               Double.IsInfinity(sweep) OrElse
               sweep <= tolerance OrElse
               sweep >= twoPi - tolerance Then

                    Return False

                End If

                candidateLength =
                geometry.Radius * sweep

            Case "Circle"

                If Double.IsNaN(geometry.Radius) OrElse
               Double.IsInfinity(geometry.Radius) OrElse
               geometry.Radius <= tolerance Then

                    Return False

                End If

                candidateLength =
                twoPi * geometry.Radius

            Case Else

                Return False

        End Select

        If Double.IsNaN(candidateLength) OrElse
       Double.IsInfinity(candidateLength) OrElse
       candidateLength <= tolerance Then

            Return False

        End If

        totalLength = candidateLength

        Return True

    End Function

    Private Function TryCalculateDistanceSplitLocation(
    distanceFromStart As Double,
    ByRef splitX As Double,
    ByRef splitY As Double) As Boolean

        splitX = 0.0R
        splitY = 0.0R

        If Not _targetOriginalGeometry.HasValue Then
            Return False
        End If

        Dim geometry = _targetOriginalGeometry.Value

        Dim totalLength As Double

        If Not TryGetTargetLength(totalLength) Then
            Return False
        End If

        If Double.IsNaN(distanceFromStart) OrElse
       Double.IsInfinity(distanceFromStart) OrElse
       distanceFromStart <= 0.0R OrElse
       distanceFromStart >= totalLength Then

            Return False

        End If

        Select Case geometry.GeometryType

            Case "Line"

                Return ToolShapes.Geometry2D.TryGetLineSplitPoint(
                geometry.StartX,
                geometry.StartY,
                geometry.EndX,
                geometry.EndY,
                distanceFromStart,
                splitX,
                splitY)

            Case "Arc"

                Return ToolShapes.Geometry2D.TryGetArcSplitPoint(
                geometry.CenterX,
                geometry.CenterY,
                geometry.Radius,
                geometry.StartAngle,
                geometry.EndAngle,
                geometry.IsClockwise,
                distanceFromStart,
                splitX,
                splitY)

            Case "Circle"

                ' Use the agreed 3 o'clock reference position.
                ' Preserve the original direction of travel.

                Dim startAngle As Double = 0.0R

                Dim endAngle As Double =
                If(geometry.IsClockwise,
                   -2.0R * Math.PI,
                    2.0R * Math.PI)

                Return ToolShapes.Geometry2D.TryGetArcSplitPoint(
                geometry.CenterX,
                geometry.CenterY,
                geometry.Radius,
                startAngle,
                endAngle,
                geometry.IsClockwise,
                distanceFromStart,
                splitX,
                splitY)

            Case Else

                Return False

        End Select

    End Function

    Private Function TryCalculateNearPointSplitLocation(
    nearX As Double,
    nearY As Double,
    ByRef splitX As Double,
    ByRef splitY As Double) As Boolean

        splitX = 0.0R
        splitY = 0.0R

        If Not _targetOriginalGeometry.HasValue Then
            Return False
        End If

        If Double.IsNaN(nearX) OrElse
       Double.IsInfinity(nearX) OrElse
       Double.IsNaN(nearY) OrElse
       Double.IsInfinity(nearY) Then

            Return False

        End If

        Dim geometry = _targetOriginalGeometry.Value

        Select Case geometry.GeometryType

            Case "Line"

                Return ToolShapes.Geometry2D.TryGetLineNearPointSplit(
                geometry.StartX,
                geometry.StartY,
                geometry.EndX,
                geometry.EndY,
                nearX,
                nearY,
                splitX,
                splitY)

            Case "Arc"

                Return ToolShapes.Geometry2D.TryGetArcNearPointSplit(
                geometry.CenterX,
                geometry.CenterY,
                geometry.Radius,
                geometry.StartAngle,
                geometry.EndAngle,
                geometry.IsClockwise,
                nearX,
                nearY,
                splitX,
                splitY)

            Case "Circle"

                ' Use the agreed 3 o'clock reference position.
                ' Preserve the original direction of travel.

                Dim startAngle As Double = 0.0R

                Dim endAngle As Double =
                If(geometry.IsClockwise,
                   -2.0R * Math.PI,
                    2.0R * Math.PI)

                Return ToolShapes.Geometry2D.TryGetArcNearPointSplit(
                geometry.CenterX,
                geometry.CenterY,
                geometry.Radius,
                startAngle,
                endAngle,
                geometry.IsClockwise,
                nearX,
                nearY,
                splitX,
                splitY)

            Case Else

                Return False

        End Select

    End Function

    Private Function CalculateIntersectorSplitLocations() As List(Of (X As Double, Y As Double))

        Dim locations As New List(Of (
        X As Double, Y As Double))

        If Not _targetOriginalGeometry.HasValue OrElse
       Not _intersectorOriginalGeometry.HasValue Then

            Return locations

        End If

        Dim target = _targetOriginalGeometry.Value
        Dim intersector = _intersectorOriginalGeometry.Value

        ' Normalize local Circle representations.
        ' Do not modify the original snapshots.

        If target.GeometryType = "Circle" Then

            target.StartAngle = 0.0R

            target.EndAngle =
            If(target.IsClockwise,
               -2.0R * Math.PI,
                2.0R * Math.PI)

        End If

        If intersector.GeometryType = "Circle" Then

            intersector.StartAngle = 0.0R

            intersector.EndAngle =
            If(intersector.IsClockwise,
               -2.0R * Math.PI,
                2.0R * Math.PI)

        End If

        '----------------------------------------
        ' Line target / Line intersector.
        '----------------------------------------
        If target.GeometryType = "Line" AndAlso
       intersector.GeometryType = "Line" Then

            Dim splitX As Double
            Dim splitY As Double

            If ToolShapes.Geometry2D.TryGetLineLineSplitPoint(
            target.StartX,
            target.StartY,
            target.EndX,
            target.EndY,
            intersector.StartX,
            intersector.StartY,
            intersector.EndX,
            intersector.EndY,
            splitX,
            splitY) Then

                locations.Add((splitX, splitY))

            End If

            Return locations

        End If

        '----------------------------------------
        ' Line target / Arc or Circle intersector.
        '----------------------------------------
        If target.GeometryType = "Line" AndAlso
       (intersector.GeometryType = "Arc" OrElse
        intersector.GeometryType = "Circle") Then

            Return ToolShapes.Geometry2D.GetLineArcSplitPoints(
            target.StartX,
            target.StartY,
            target.EndX,
            target.EndY,
            intersector.CenterX,
            intersector.CenterY,
            intersector.Radius,
            intersector.StartAngle,
            intersector.EndAngle,
            intersector.IsClockwise,
            lineIsTarget:=True)

        End If

        '----------------------------------------
        ' Arc or Circle target / Line intersector.
        '----------------------------------------
        If (target.GeometryType = "Arc" OrElse
        target.GeometryType = "Circle") AndAlso
        intersector.GeometryType = "Line" Then

            Return ToolShapes.Geometry2D.GetLineArcSplitPoints(
            intersector.StartX,
            intersector.StartY,
            intersector.EndX,
            intersector.EndY,
            target.CenterX,
            target.CenterY,
            target.Radius,
            target.StartAngle,
            target.EndAngle,
            target.IsClockwise,
            lineIsTarget:=False)

        End If

        '----------------------------------------
        ' Arc or Circle target /
        ' Arc or Circle intersector.
        '----------------------------------------
        If (target.GeometryType = "Arc" OrElse
        target.GeometryType = "Circle") AndAlso
       (intersector.GeometryType = "Arc" OrElse
        intersector.GeometryType = "Circle") Then

            Return ToolShapes.Geometry2D.GetArcArcSplitPoints(
            target.CenterX,
            target.CenterY,
            target.Radius,
            target.StartAngle,
            target.EndAngle,
            target.IsClockwise,
            intersector.CenterX,
            intersector.CenterY,
            intersector.Radius,
            intersector.StartAngle,
            intersector.EndAngle,
            intersector.IsClockwise)

        End If

        Return locations

    End Function

    Private Function TryPrepareTargetSplitLocations(
    calculatedLocations As List(Of (X As Double, Y As Double)),
    ByRef preparedLocations As List(Of (X As Double, Y As Double))) As Boolean

        preparedLocations = New List(Of (X As Double, Y As Double))

        If Not _targetOriginalGeometry.HasValue Then
            Return False
        End If

        If calculatedLocations Is Nothing OrElse
       calculatedLocations.Count = 0 Then

            Return False

        End If

        Dim geometry = _targetOriginalGeometry.Value

        Select Case geometry.GeometryType

            Case "Line"

                Return ToolShapes.Geometry2D.TryOrderSplitLocations(
                calculatedLocations,
                Function(x As Double, y As Double)
                    Return ToolShapes.Geometry2D.GetLineSplitParameter(
                        geometry.StartX,
                        geometry.StartY,
                        geometry.EndX,
                        geometry.EndY,
                        x,
                        y)
                End Function,
                preparedLocations)

            Case "Arc"

                Return ToolShapes.Geometry2D.TryOrderSplitLocations(
                calculatedLocations,
                Function(x As Double, y As Double)
                    Return ToolShapes.Geometry2D.GetArcSplitParameter(
                        geometry.CenterX,
                        geometry.CenterY,
                        geometry.StartAngle,
                        geometry.EndAngle,
                        geometry.IsClockwise,
                        x,
                        y)
                End Function,
                preparedLocations)

            Case "Circle"

                Return ToolShapes.Geometry2D.TryPrepareCircleSplitLocations(
                geometry.CenterX,
                geometry.CenterY,
                geometry.Radius,
                geometry.IsClockwise,
                calculatedLocations,
                preparedLocations)

            Case Else

                Return False

        End Select

    End Function

    Private Function TryBuildTargetSplitSegments(
    preparedLocations As List(Of (X As Double, Y As Double)),
    ByRef splitSegments As List(Of IPathSegment)) As Boolean

        splitSegments = New List(Of IPathSegment)

        If Not _targetOriginalGeometry.HasValue Then
            Return False
        End If

        If preparedLocations Is Nothing OrElse
       preparedLocations.Count = 0 Then

            Return False

        End If

        Dim geometry = _targetOriginalGeometry.Value

        Select Case geometry.GeometryType

            Case "Line"

                Dim lineSegments As List(Of LineSegment2D) = Nothing

                If Not ToolShapes.Geometry2D.TryBuildLineSplitSegments(
                geometry.StartX,
                geometry.StartY,
                geometry.EndX,
                geometry.EndY,
                preparedLocations,
                lineSegments) Then

                    Return False

                End If

                For Each segment As LineSegment2D In lineSegments

                    splitSegments.Add(segment)

                Next

            Case "Arc"

                Dim arcSegments As List(Of ArcSegment2D) = Nothing

                If Not ToolShapes.Geometry2D.TryBuildArcSplitSegments(
                geometry.CenterX,
                geometry.CenterY,
                geometry.Radius,
                geometry.StartAngle,
                geometry.EndAngle,
                geometry.IsClockwise,
                preparedLocations,
                arcSegments) Then

                    Return False

                End If

                For Each segment As ArcSegment2D In arcSegments

                    splitSegments.Add(segment)

                Next

            Case "Circle"

                Dim arcSegments As List(Of ArcSegment2D) = Nothing

                If Not ToolShapes.Geometry2D.TryBuildCircleSplitSegments(
                geometry.CenterX,
                geometry.CenterY,
                geometry.Radius,
                geometry.IsClockwise,
                preparedLocations,
                arcSegments) Then

                    Return False

                End If

                For Each segment As ArcSegment2D In arcSegments

                    splitSegments.Add(segment)

                Next

            Case Else

                Return False

        End Select

        Return True

    End Function
    Private Function TryCalculateSplitLocations(
    splitMethod As String,
    distance As Double,
    nearX As Double,
    nearY As Double,
    ByRef calculatedLocations As List(Of (X As Double, Y As Double)),
    ByRef validationMessage As String) As Boolean

        calculatedLocations = New List(Of (X As Double, Y As Double))

        validationMessage = String.Empty

        If Not _targetOriginalGeometry.HasValue Then

            validationMessage = "Select entity to split."

            Return False

        End If

        Dim splitX As Double
        Dim splitY As Double
        Dim totalLength As Double

        Select Case splitMethod

            Case "Split At Midpoint"

                If Not TryGetTargetLength(totalLength) Then

                    validationMessage = "Invalid target entity length."

                    Return False

                End If

                If Not TryCalculateDistanceSplitLocation(
                totalLength / 2.0R,
                splitX,
                splitY) Then

                    validationMessage =
                    "Unable to calculate a valid midpoint."

                    Return False

                End If

            Case "Split From Start", "Split From End"

                If Not TryGetTargetLength(totalLength) Then

                    validationMessage = "Invalid target entity length."

                    Return False

                End If

                If Double.IsNaN(distance) OrElse
               Double.IsInfinity(distance) OrElse
               distance <= 0.0R OrElse
               distance >= totalLength Then

                    validationMessage =
                    "Distance must be greater than zero and less than the entity length."

                    Return False

                End If

                Dim distanceFromStart As Double = distance

                If splitMethod = "Split From End" Then

                    distanceFromStart = totalLength - distance

                End If

                If Not TryCalculateDistanceSplitLocation(
                distanceFromStart,
                splitX,
                splitY) Then

                    validationMessage =
                    "Unable to calculate a valid split location."

                    Return False

                End If

            Case "Split At Near Point"

                If Not TryCalculateNearPointSplitLocation(
                nearX,
                nearY,
                splitX,
                splitY) Then

                    validationMessage =
                    "Near Point does not produce a valid split location."

                    Return False

                End If

            Case "Split At Intersector"

                calculatedLocations =
                CalculateIntersectorSplitLocations()

                If calculatedLocations.Count = 0 Then

                    validationMessage =
                    "No valid split intersections found."

                    Return False

                End If

                Return True

            Case Else

                validationMessage = "Select a valid Split Method."

                Return False

        End Select

        calculatedLocations.Add((splitX, splitY))

        Return True

    End Function


    Private Function TryCalculateSplitSolution(
    splitMethod As String,
    distance As Double,
    nearX As Double,
    nearY As Double,
    ByRef solutionLocations As List(Of (X As Double, Y As Double)),
    ByRef solutionSegments As List(Of IPathSegment),
    ByRef validationMessage As String) As Boolean

        solutionLocations = New List(Of (X As Double, Y As Double))
        solutionSegments = New List(Of IPathSegment)

        validationMessage = String.Empty

        '----------------------------------------
        ' Stage 1: Calculate split locations.
        '----------------------------------------
        Dim calculatedLocations As List(Of (X As Double, Y As Double)) = Nothing

        If Not TryCalculateSplitLocations(
        splitMethod,
        distance,
        nearX,
        nearY,
        calculatedLocations,
        validationMessage) Then

            Return False

        End If

        '----------------------------------------
        ' Stage 2: Order and prepare locations.
        '----------------------------------------
        Dim preparedLocations As List(Of (X As Double, Y As Double)) = Nothing

        If Not TryPrepareTargetSplitLocations(
        calculatedLocations,
        preparedLocations) Then

            validationMessage = "No valid split locations found."

            Return False

        End If

        '----------------------------------------
        ' Stage 3: Construct temporary geometry.
        '----------------------------------------
        Dim constructedSegments As List(Of IPathSegment) = Nothing

        If Not TryBuildTargetSplitSegments(
        preparedLocations,
        constructedSegments) Then

            validationMessage =
            "Unable to construct valid split geometry."

            Return False

        End If

        '----------------------------------------
        ' Publish the completed solution only
        ' after all stages have succeeded.
        '----------------------------------------
        solutionLocations = preparedLocations
        solutionSegments = constructedSegments

        Return True

    End Function
    Private Function TryReadSplitNumericParameter(
    parameterValue As Object,
    ByRef numericValue As Double) As Boolean

        numericValue = 0.0R

        If parameterValue Is Nothing OrElse
       parameterValue Is DBNull.Value Then

            Return False

        End If

        Dim enteredValue As String =
        Convert.ToString(
            parameterValue,
            Globalization.CultureInfo.InvariantCulture)

        If String.IsNullOrWhiteSpace(enteredValue) Then

            Return False

        End If

        Dim candidateValue As Double

        If Not Double.TryParse(
        enteredValue,
        Globalization.NumberStyles.Float,
        Globalization.CultureInfo.InvariantCulture,
        candidateValue) Then

            Return False

        End If

        If Double.IsNaN(candidateValue) OrElse
       Double.IsInfinity(candidateValue) Then

            Return False

        End If

        numericValue = candidateValue

        Return True

    End Function

    Private Function TryReadSplitParameters(
    ByRef splitMethod As String,
    ByRef distance As Double,
    ByRef nearX As Double,
    ByRef nearY As Double,
    ByRef validationMessage As String) As Boolean

        splitMethod = Convert.ToString(
        rowSplitMethod.Properties.Value)

        distance = 0.0R
        nearX = 0.0R
        nearY = 0.0R

        validationMessage = String.Empty

        If Not _targetOriginalGeometry.HasValue Then

            validationMessage = "Select entity to split."

            Return False

        End If

        Select Case splitMethod

            Case "Split At Midpoint"

                Return True

            Case "Split From Start", "Split From End"

                If Not TryReadSplitNumericParameter(
                rowSplitDistance.Properties.Value,
                distance) Then

                    validationMessage = "Enter a valid distance."

                    Return False

                End If

                Return True

            Case "Split At Near Point"

                If Not TryReadSplitNumericParameter(
                rowSplitX.Properties.Value,
                nearX) Then

                    validationMessage = "Enter a valid X coordinate."

                    Return False

                End If

                If Not TryReadSplitNumericParameter(
                rowSplitY.Properties.Value,
                nearY) Then

                    validationMessage = "Enter a valid Y coordinate."

                    Return False

                End If

                Return True

            Case "Split At Intersector"

                If Not _intersectorOriginalGeometry.HasValue Then

                    validationMessage = "Select intersector."

                    Return False

                End If

                Return True

            Case Else

                validationMessage = "Select a valid Split Method."

                Return False

        End Select

    End Function
    Private Sub UpdateSplitSolution()

        If _isResetting Then Return

        ' Invalidate any previous solution.
        _splitLocations.Clear()
        _splitSegments.Clear()

        sbAccept.Enabled = False

        Try

            Dim splitMethod As String = String.Empty
            Dim distance As Double
            Dim nearX As Double
            Dim nearY As Double

            ' Verify that all required parameters are available.
            Dim validationMessage As String = String.Empty

            If Not TryReadSplitParameters(
                    splitMethod,
                    distance,
                    nearX,
                    nearY,
                    validationMessage) Then

                lblSplitStatus.Text = validationMessage

                Return

            End If

            ' Verify that the captured target remains valid.
            If Not IsSelectedEntityStillValid(1) Then

                lblSplitStatus.Text =
        "Target geometry has changed. Reselect target."

                Return

            End If

            ' Validate the intersector only when required.
            If splitMethod = "Split At Intersector" Then

                If Not IsSelectedEntityStillValid(2) Then

                    lblSplitStatus.Text =
            "Intersector geometry has changed. Reselect intersector."

                    Return

                End If

            End If

            Dim solutionLocations As List(Of (X As Double, Y As Double)) = Nothing

            Dim solutionSegments As List(Of IPathSegment) = Nothing

            ' Calculate and validate the complete solution.
            If Not TryCalculateSplitSolution(
                        splitMethod,
                        distance,
                        nearX,
                        nearY,
                        solutionLocations,
                        solutionSegments,
                        validationMessage) Then

                lblSplitStatus.Text = validationMessage

                Return

            End If
            ' Store the completed temporary solution.
            _splitLocations.AddRange(solutionLocations)
            _splitSegments.AddRange(solutionSegments)

            sbAccept.Enabled = _splitSegments.Count >= 2

            lblSplitStatus.Text = $"Split solution ready. {_splitSegments.Count} resulting entities."

        Finally

            RaiseEvent PreviewChanged(Me, EventArgs.Empty)

        End Try

    End Sub

    Private Function GetSelectedEntityDescription(
    partEntity As GeoEntity,
    manufacturingContour As ContourFeature,
    segmentIndex As Integer) As String

        If TypeOf partEntity Is GeoLine Then

            Return $"PartGeo Line #{partEntity.ID}"

        ElseIf TypeOf partEntity Is GeoArc Then

            Return $"PartGeo Arc #{partEntity.ID}"

        ElseIf TypeOf partEntity Is GeoCircle Then

            Return $"PartGeo Circle #{partEntity.ID}"

        End If

        If manufacturingContour IsNot Nothing Then

            Dim geometry =
                CaptureManufacturingOriginalGeometry(
                    manufacturingContour,
                    segmentIndex)

            If geometry.HasValue Then

                Return $"MfgGeo {geometry.Value.GeometryType} " &
                       $"#{manufacturingContour.ID}" &
                       $" [{segmentIndex + 1}]"

            End If

        End If

        Return "Select Entity"

    End Function

    Public Function SetSelectedEntity(
        entitySlot As Integer,
        partEntity As GeoEntity,
        manufacturingContour As ContourFeature,
        segmentIndex As Integer) As Boolean

        If _isResetting Then Return False

        If entitySlot <> 1 AndAlso
           entitySlot <> 2 Then

            Return False

        End If

        If entitySlot = 2 AndAlso
           Not rowSplitIntersector.Visible Then

            Return False

        End If

        If Not IsValidEntitySelection(
            partEntity,
            manufacturingContour,
            segmentIndex) Then

            Return False

        End If

        If IsDuplicateEntity(
            entitySlot,
            partEntity,
            manufacturingContour,
            segmentIndex) Then

            Return False

        End If

        Dim originalGeometry =
            If(partEntity IsNot Nothing,
               CapturePartOriginalGeometry(partEntity),
               CaptureManufacturingOriginalGeometry(
                   manufacturingContour,
                   segmentIndex))

        If Not originalGeometry.HasValue Then

            Return False

        End If

        Dim originalSegment As IPathSegment = Nothing

        If manufacturingContour IsNot Nothing Then

            originalSegment =
                manufacturingContour.Path.Segments.
                ElementAtOrDefault(segmentIndex)

            If originalSegment Is Nothing Then

                Return False

            End If

        End If

        Dim description As String =
            GetSelectedEntityDescription(
                partEntity,
                manufacturingContour,
                segmentIndex)

        Select Case entitySlot

            Case 1

                _targetPartEntity = partEntity
                _targetManufacturingContour = manufacturingContour
                _targetSegmentIndex = segmentIndex
                _targetOriginalSegment = originalSegment
                _targetOriginalGeometry = originalGeometry

                rowSpltEntity.Properties.Value = description

            Case 2

                _intersectorPartEntity = partEntity
                _intersectorManufacturingContour = manufacturingContour
                _intersectorSegmentIndex = segmentIndex
                _intersectorOriginalSegment = originalSegment
                _intersectorOriginalGeometry = originalGeometry

                rowSplitIntersector.Properties.Value = description

        End Select

        ' Advance to the next required parameter.
        If entitySlot = 1 Then

            Select Case Convert.ToString(
                rowSplitMethod.Properties.Value)

                Case "Split From Start", "Split From End"

                    vgSplit.FocusedRow = rowSplitDistance
                    vgSplit.Focus()
                    vgSplit.ShowEditor()

                Case "Split At Near Point"

                    vgSplit.FocusedRow = rowSplitX
                    vgSplit.Focus()
                    vgSplit.ShowEditor()

                Case "Split At Intersector"

                    If Not _intersectorOriginalGeometry.HasValue Then

                        vgSplit.FocusedRow = rowSplitIntersector

                    End If

            End Select

        End If

        UpdateSplitSolution()

        Return True


    End Function

    Public Function SetNearPointFromGraphic(
    worldX As Double,
    worldY As Double) As Boolean

        If _isResetting Then Return False

        Dim parameter As String =
            ActiveNearPointParameter

        If parameter = String.Empty Then Return False

        If Double.IsNaN(worldX) OrElse
           Double.IsInfinity(worldX) OrElse
           Double.IsNaN(worldY) OrElse
           Double.IsInfinity(worldY) Then

            Return False

        End If

        _isResetting = True

        Try

            vgSplit.CloseEditor()

            If parameter = "X" OrElse
               parameter = "XY" Then

                rowSplitX.Properties.Value =
                    worldX.ToString(
                        Globalization.CultureInfo.InvariantCulture)

            End If

            If parameter = "Y" OrElse
               parameter = "XY" Then

                rowSplitY.Properties.Value =
                    worldY.ToString(
                        Globalization.CultureInfo.InvariantCulture)

            End If


        Finally

            _isResetting = False

        End Try

        ' Advance to Y after acquiring X individually.
        If parameter = "X" Then

            vgSplit.FocusedRow = rowSplitY
            vgSplit.Focus()
            vgSplit.ShowEditor()

        End If

        UpdateSplitSolution()
        Return True

    End Function



End Class