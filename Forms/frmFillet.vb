Imports DevExpress.XtraVerticalGrid.Events
Imports FabV25_WIN8.ToolShapes

Public Class frmFillet

    Private _firstPartEntity As GeoEntity
    Private _secondPartEntity As GeoEntity

    Private _firstManufacturingContour As ContourFeature
    Private _secondManufacturingContour As ContourFeature

    Private _firstSegmentIndex As Integer = -1
    Private _secondSegmentIndex As Integer = -1

    Private _firstPickPoint As PointD?
    Private _secondPickPoint As PointD?

    Private _lastEntitySlot As Integer = 1

    Private _isResetting As Boolean = False

    Public Event AcceptRequested As EventHandler
    Public Event CancelRequested As EventHandler
    Public Event PreviewChanged As EventHandler


    Public Sub ResetOperation()

        _isResetting = True

        Try

            rowGeoFilter.Properties.Value = "All Geometry"

            rowFilletRadius.Properties.Format.FormatType =
            DevExpress.Utils.FormatType.Numeric

            rowFilletRadius.Properties.Format.FormatString = "F4"

            rowFilletRadius.Properties.Value = 0.125R

            rowPreview.Properties.Value = True

            ClearEntitySelection()

        Finally

            _isResetting = False

        End Try

        RaiseEvent PreviewChanged(Me, EventArgs.Empty)

    End Sub


    Public Sub ResetEntitySelection()

        _isResetting = True

        Try

            ClearEntitySelection()

        Finally

            _isResetting = False

        End Try

        RaiseEvent PreviewChanged(Me, EventArgs.Empty)

    End Sub


    Private Sub ClearEntitySelection()

        _firstPartEntity = Nothing
        _secondPartEntity = Nothing

        _firstManufacturingContour = Nothing
        _secondManufacturingContour = Nothing

        _firstSegmentIndex = -1
        _secondSegmentIndex = -1

        _firstPickPoint = Nothing
        _secondPickPoint = Nothing

        _lastEntitySlot = 1

        row1stFilletEntity.Properties.Value = "Select Entity"
        row2ndFilletEntity.Properties.Value = "Select Entity"

        sbAccept.Enabled = False

        vgFillet.FocusedRow = row1stFilletEntity

    End Sub

    Private Function IsValidPartEntity(
    entity As GeoEntity) As Boolean

        If entity Is Nothing Then Return False

        Return TypeOf entity Is GeoLine OrElse
        TypeOf entity Is GeoArc

    End Function


    Private Function IsValidManufacturingEntity(
    contour As ContourFeature,
    segmentIndex As Integer) As Boolean

        If contour Is Nothing Then Return False

        If contour.Path Is Nothing Then Return False

        If segmentIndex < 0 OrElse
        segmentIndex >= contour.Path.Segments.Count Then

            Return False

        End If

        Dim segment As IPathSegment =
        contour.Path.Segments(segmentIndex)

        If TypeOf segment Is LineSegment2D Then

            Return True

        End If

        If TypeOf segment Is ArcSegment2D Then

            Dim arc As ArcSegment2D =
            DirectCast(segment, ArcSegment2D)

            Dim sweep As Double =
            Geometry2D.GetDirectedArcSweep(
                arc.StartAngle,
                arc.EndAngle,
                arc.IsClockwise)

            If Double.IsNaN(sweep) OrElse
            Double.IsInfinity(sweep) Then

                Return False

            End If

            Return sweep > 0.0R AndAlso
            sweep < 2.0R * Math.PI

        End If

        Return False

    End Function

    Private Function IsDuplicatePartEntity(
    entity As GeoEntity,
    targetSlot As Integer) As Boolean

        If entity Is Nothing Then Return False

        Select Case targetSlot

            Case 1

                Return entity Is _secondPartEntity

            Case 2

                Return entity Is _firstPartEntity

            Case Else

                Return False

        End Select

    End Function


    Private Function IsDuplicateManufacturingEntity(
    contour As ContourFeature,
    segmentIndex As Integer,
    targetSlot As Integer) As Boolean

        If contour Is Nothing Then Return False

        Select Case targetSlot

            Case 1

                Return contour Is _secondManufacturingContour AndAlso
                segmentIndex = _secondSegmentIndex

            Case 2

                Return contour Is _firstManufacturingContour AndAlso
                segmentIndex = _firstSegmentIndex

            Case Else

                Return False

        End Select

    End Function

    Private Function IsCompatibleGeometryDomain(
    isPartGeo As Boolean,
    targetSlot As Integer) As Boolean

        Select Case targetSlot

            Case 1

                If isPartGeo Then

                    Return _secondManufacturingContour Is Nothing

                Else

                    Return _secondPartEntity Is Nothing

                End If

            Case 2

                If isPartGeo Then

                    Return _firstManufacturingContour Is Nothing

                Else

                    Return _firstPartEntity Is Nothing

                End If

            Case Else

                Return False

        End Select

    End Function

    Private Function IsGeometryFilterCompatible(
    isPartGeo As Boolean) As Boolean

        Select Case GeometryFilter

            Case TrimExtendGeometryFilter.AllGeometry

                Return True

            Case TrimExtendGeometryFilter.PartGeo

                Return isPartGeo

            Case TrimExtendGeometryFilter.ManufacturingGeo

                Return Not isPartGeo

            Case Else

                Return False

        End Select

    End Function

    Private Function AreSelectionsFilterCompatible() As Boolean

        If _firstPartEntity IsNot Nothing OrElse
        _secondPartEntity IsNot Nothing Then

            If Not IsGeometryFilterCompatible(True) Then
                Return False
            End If

        End If

        If _firstManufacturingContour IsNot Nothing OrElse
        _secondManufacturingContour IsNot Nothing Then

            If Not IsGeometryFilterCompatible(False) Then
                Return False
            End If

        End If

        Return True

    End Function


    Private Function IsValidPickPoint(
    pickPoint As PointD) As Boolean

        If Double.IsNaN(pickPoint.X) OrElse
        Double.IsInfinity(pickPoint.X) Then

            Return False

        End If

        If Double.IsNaN(pickPoint.Y) OrElse
        Double.IsInfinity(pickPoint.Y) Then

            Return False

        End If

        Return True

    End Function

    Private Function GetTargetEntitySlot() As Integer

        If vgFillet.FocusedRow Is row1stFilletEntity Then

            Return 1

        End If

        If vgFillet.FocusedRow Is row2ndFilletEntity Then

            Return 2

        End If

        Return _lastEntitySlot

    End Function

    Public Function SetSelectedPartEntity(
    entity As GeoEntity,
    pickPoint As PointD) As Boolean

        If _isResetting Then Return False

        Dim targetSlot As Integer =
        GetTargetEntitySlot()

        If targetSlot <> 1 AndAlso
        targetSlot <> 2 Then

            Return False

        End If

        If Not IsValidPartEntity(entity) Then
            Return False
        End If

        If Not IsValidPickPoint(pickPoint) Then
            Return False
        End If

        If Not IsGeometryFilterCompatible(True) Then
            Return False
        End If

        If Not IsCompatibleGeometryDomain(
        True, targetSlot) Then

            Return False

        End If

        If IsDuplicatePartEntity(
        entity, targetSlot) Then

            Return False

        End If

        Dim entityDescription As String

        If TypeOf entity Is GeoLine Then

            entityDescription =
            $"PartGeo Line #{entity.ID}"

        Else

            entityDescription =
            $"PartGeo Arc #{entity.ID}"

        End If

        _isResetting = True

        Try

            sbAccept.Enabled = False

            Select Case targetSlot

                Case 1

                    _firstPartEntity = entity
                    _firstManufacturingContour = Nothing
                    _firstSegmentIndex = -1
                    _firstPickPoint = pickPoint

                    row1stFilletEntity.Properties.Value =
                    entityDescription

                    _lastEntitySlot = 2

                    vgFillet.FocusedRow =
                    row2ndFilletEntity

                Case 2

                    _secondPartEntity = entity
                    _secondManufacturingContour = Nothing
                    _secondSegmentIndex = -1
                    _secondPickPoint = pickPoint

                    row2ndFilletEntity.Properties.Value =
                    entityDescription

                    _lastEntitySlot = 2

            End Select

        Finally

            _isResetting = False

        End Try

        RaiseEvent PreviewChanged(Me, EventArgs.Empty)

        Return True

    End Function

    Public Function SetSelectedManufacturingEntity(
    contour As ContourFeature,
    segmentIndex As Integer,
    pickPoint As PointD) As Boolean

        If _isResetting Then Return False

        Dim targetSlot As Integer =
        GetTargetEntitySlot()

        If targetSlot <> 1 AndAlso
        targetSlot <> 2 Then

            Return False

        End If

        If Not IsValidManufacturingEntity(
        contour, segmentIndex) Then

            Return False

        End If

        If Not IsValidPickPoint(pickPoint) Then
            Return False
        End If

        If Not IsGeometryFilterCompatible(False) Then
            Return False
        End If

        If Not IsCompatibleGeometryDomain(
        False, targetSlot) Then

            Return False

        End If

        If IsDuplicateManufacturingEntity(
        contour, segmentIndex, targetSlot) Then

            Return False

        End If

        Dim segment As IPathSegment =
        contour.Path.Segments(segmentIndex)

        Dim entityDescription As String

        If TypeOf segment Is LineSegment2D Then

            entityDescription =
            $"MfgGeo Line #{contour.ID} [{segmentIndex}]"

        Else

            entityDescription =
            $"MfgGeo Arc #{contour.ID} [{segmentIndex}]"

        End If

        _isResetting = True

        Try

            sbAccept.Enabled = False

            Select Case targetSlot

                Case 1

                    _firstPartEntity = Nothing
                    _firstManufacturingContour = contour
                    _firstSegmentIndex = segmentIndex
                    _firstPickPoint = pickPoint

                    row1stFilletEntity.Properties.Value =
                    entityDescription

                    _lastEntitySlot = 2

                    vgFillet.FocusedRow =
                    row2ndFilletEntity

                Case 2

                    _secondPartEntity = Nothing
                    _secondManufacturingContour = contour
                    _secondSegmentIndex = segmentIndex
                    _secondPickPoint = pickPoint

                    row2ndFilletEntity.Properties.Value =
                    entityDescription

                    _lastEntitySlot = 2

            End Select

        Finally

            _isResetting = False

        End Try

        RaiseEvent PreviewChanged(Me, EventArgs.Empty)

        Return True

    End Function

    Public Sub SetAcceptAvailable(available As Boolean)

        sbAccept.Enabled =
        available AndAlso
        HasBothEntities AndAlso
        HasBothPickPoints AndAlso
        HasValidRadius

    End Sub

    Private Sub sbAccept_Click(
    sender As Object,
    e As EventArgs) Handles sbAccept.Click

        If _isResetting Then Return

        If Not sbAccept.Enabled Then Return

        If Not HasValidRadius Then Return

        RaiseEvent AcceptRequested(Me, EventArgs.Empty)

    End Sub


    Private Sub sbCancel_Click(
    sender As Object,
    e As EventArgs) Handles sbCancel.Click

        If _isResetting Then Return

        RaiseEvent CancelRequested(Me, EventArgs.Empty)

    End Sub
    Private Sub vgFillet_CellValueChanged(
    sender As Object,
    e As DevExpress.XtraVerticalGrid.Events.CellValueChangedEventArgs
    ) Handles vgFillet.CellValueChanged

        If _isResetting Then Return

        If e.Row Is rowGeoFilter Then

            If Not AreSelectionsFilterCompatible() Then

                ResetEntitySelection()

                Return

            End If

            sbAccept.Enabled = False

            RaiseEvent PreviewChanged(Me, EventArgs.Empty)

            Return

        End If

        If e.Row Is rowFilletRadius Then

            sbAccept.Enabled = False

            RaiseEvent PreviewChanged(Me, EventArgs.Empty)

            Return

        End If

        If e.Row Is rowPreview Then

            RaiseEvent PreviewChanged(Me, EventArgs.Empty)

        End If

    End Sub


    Private Sub vgFillet_FocusedRowChanged(
    sender As Object,
    e As FocusedRowChangedEventArgs
    ) Handles vgFillet.FocusedRowChanged

        If _isResetting Then Return

        If vgFillet.FocusedRow Is row1stFilletEntity Then

            _lastEntitySlot = 1

        ElseIf vgFillet.FocusedRow Is row2ndFilletEntity Then

            _lastEntitySlot = 2

        End If

    End Sub

    Private Sub repPreview_CheckedChanged(
    sender As Object,
    e As EventArgs
) Handles repPreview.CheckedChanged

        If _isResetting Then Return

        If vgFillet.FocusedRow IsNot rowPreview Then Return

        If vgFillet.ActiveEditor Is Nothing Then Return

        vgFillet.PostEditor()

    End Sub

    Public ReadOnly Property FirstPartEntity As GeoEntity

        Get
            Return _firstPartEntity
        End Get

    End Property


    Public ReadOnly Property SecondPartEntity As GeoEntity

        Get
            Return _secondPartEntity
        End Get

    End Property


    Public ReadOnly Property FirstManufacturingContour As ContourFeature

        Get
            Return _firstManufacturingContour
        End Get

    End Property


    Public ReadOnly Property SecondManufacturingContour As ContourFeature

        Get
            Return _secondManufacturingContour
        End Get

    End Property


    Public ReadOnly Property FirstSegmentIndex As Integer

        Get
            Return _firstSegmentIndex
        End Get

    End Property


    Public ReadOnly Property SecondSegmentIndex As Integer

        Get
            Return _secondSegmentIndex
        End Get

    End Property


    Public ReadOnly Property FirstPickPoint As PointD?

        Get
            Return _firstPickPoint
        End Get

    End Property


    Public ReadOnly Property SecondPickPoint As PointD?

        Get
            Return _secondPickPoint
        End Get

    End Property




    Public ReadOnly Property HasFirstEntity As Boolean

        Get

            Return _firstPartEntity IsNot Nothing OrElse
            (_firstManufacturingContour IsNot Nothing AndAlso
             _firstSegmentIndex >= 0)

        End Get

    End Property


    Public ReadOnly Property HasSecondEntity As Boolean

        Get

            Return _secondPartEntity IsNot Nothing OrElse
            (_secondManufacturingContour IsNot Nothing AndAlso
             _secondSegmentIndex >= 0)

        End Get

    End Property


    Public ReadOnly Property HasBothEntities As Boolean

        Get

            Return HasFirstEntity AndAlso HasSecondEntity

        End Get

    End Property


    Public ReadOnly Property HasBothPickPoints As Boolean

        Get

            Return _firstPickPoint.HasValue AndAlso
            _secondPickPoint.HasValue

        End Get

    End Property




    Public ReadOnly Property GeometryFilter As TrimExtendGeometryFilter

        Get

            Select Case Convert.ToString(
            rowGeoFilter.Properties.Value)

                Case "PartGeo"

                    Return TrimExtendGeometryFilter.PartGeo

                Case "ManufacturingGeo"

                    Return TrimExtendGeometryFilter.ManufacturingGeo

                Case Else

                    Return TrimExtendGeometryFilter.AllGeometry

            End Select

        End Get

    End Property



    Public ReadOnly Property FilletRadius As Double

        Get

            Dim radius As Double

            If Not Double.TryParse(
                Convert.ToString(rowFilletRadius.Properties.Value),
                radius) Then

                Return 0.0R

            End If

            If Double.IsNaN(radius) OrElse
                Double.IsInfinity(radius) OrElse
                radius = 0.0R Then

                Return 0.0R

            End If

            Return radius

        End Get

    End Property


    Public ReadOnly Property ShowPreview As Boolean

        Get

            Dim value As Object =
                rowPreview.Properties.Value

            If TypeOf value Is Boolean Then
                Return CBool(value)
            End If

            Return False

        End Get

    End Property


    Public ReadOnly Property HasValidRadius As Boolean

        Get

            Return FilletRadius <> 0.0R

        End Get

    End Property




End Class