Imports FabV25_WIN8.ToolShapes

Public Class frmSplit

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

            ' Clear calculated split locations.
            _splitLocations.Clear()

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

        If e.Row Is rowSplitMethod Then

            ResetOperation(resetMethod:=False)

        ElseIf e.Row Is rowGeometryFilter Then

            If _lastEntitySlot = 2 AndAlso
                 rowSplitIntersector.Visible Then

                vgSplit.FocusedRow = rowSplitIntersector

            Else

                vgSplit.FocusedRow = rowSpltEntity

            End If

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

            Return (
                "Arc",
                arc.StartPoint.X,
                arc.StartPoint.Y,
                arc.EndPoint.X,
                arc.EndPoint.Y,
                arc.Center.X,
                arc.Center.Y,
                arc.Radius,
                arc.StartAngle * Math.PI / 180.0R,
                arc.EndAngle * Math.PI / 180.0R,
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

        ' Previously calculated split locations are no longer valid.
        _splitLocations.Clear()

        sbAccept.Enabled = False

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

        RaiseEvent PreviewChanged(Me, EventArgs.Empty)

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

            _splitLocations.Clear()

            sbAccept.Enabled = False

        Finally

            _isResetting = False

        End Try

        ' Advance to Y after acquiring X individually.
        If parameter = "X" Then

            vgSplit.FocusedRow = rowSplitY
            vgSplit.Focus()
            vgSplit.ShowEditor()

        End If

        RaiseEvent PreviewChanged(Me, EventArgs.Empty)

        Return True

    End Function

End Class