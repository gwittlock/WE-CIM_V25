Imports FabV25_WIN8.ToolShapes

Public Class frmChain

    Public Event AcceptRequested As EventHandler
    Public Event CancelRequested As EventHandler
    Public Event PreviewChanged As EventHandler

    Private _isResetting As Boolean

    Private _lastGapTolerance As Double = 0.0R

    Private _seedPartEntity As GeoEntity
    Private _seedManufacturingContour As ContourFeature
    Private _seedSegmentIndex As Integer = -1

    Private _seedOriginalPath As IPath2D

    Public Sub ResetOperation()

        _isResetting = True

        Try

            rowEntity.Properties.ReadOnly = True

            rowGapTol.Properties.Format.FormatType =
                DevExpress.Utils.FormatType.Numeric

            rowGapTol.Properties.Format.FormatString =
                "F4"

            rowGapTol.Properties.Value =
                _lastGapTolerance

            rowCleanTol.Visible = False
            rowAssociate.Visible = False

            rowPreview.Properties.Value = True

            ClearEntitySelection()

        Finally

            _isResetting = False

        End Try

        RaiseEvent PreviewChanged(Me, EventArgs.Empty)

    End Sub


    Private Sub ClearEntitySelection()

        _seedPartEntity = Nothing
        _seedManufacturingContour = Nothing
        _seedSegmentIndex = -1
        _seedOriginalPath = Nothing

        rowEntity.Properties.Value = "Select Entity"

        lblEntitiesChaind.Text =
            "Entities Chained: 0"

        lblOpenClosed.Text = ""

        sbAccept.Enabled = False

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


    Public Sub SetSelectedPartEntity(
        entity As GeoEntity
    )

        If entity Is Nothing Then Return

        If Not TypeOf entity Is GeoLine AndAlso
           Not TypeOf entity Is GeoArc Then

            Return

        End If

        _isResetting = True

        Try

            ClearEntitySelection()

            _seedPartEntity = entity

            Dim entityType As String =
                If(TypeOf entity Is GeoLine,
                   "Line",
                   "Arc")

            rowEntity.Properties.Value =
                $"PartGeo {entityType} #{entity.ID}"

        Finally

            _isResetting = False

        End Try

        RaiseEvent PreviewChanged(Me, EventArgs.Empty)

    End Sub


    Public Sub SetSelectedManufacturingEntity(
        contour As ContourFeature,
        segmentIndex As Integer
    )

        If contour Is Nothing OrElse
           contour.Path Is Nothing OrElse
           contour.Path.Segments Is Nothing Then

            Return

        End If

        Dim segments =
            contour.Path.Segments.ToList()

        If segmentIndex < 0 OrElse
           segmentIndex >= segments.Count Then

            Return

        End If

        Dim segment As IPathSegment =
            segments(segmentIndex)

        If Not TypeOf segment Is LineSegment2D AndAlso
           Not TypeOf segment Is ArcSegment2D Then

            Return

        End If

        _isResetting = True

        Try

            ClearEntitySelection()

            _seedManufacturingContour = contour
            _seedSegmentIndex = segmentIndex
            _seedOriginalPath = contour.Path

            Dim entityType As String =
                If(TypeOf segment Is LineSegment2D,
                   "Line",
                   "Arc")

            rowEntity.Properties.Value =
                $"MfgGeo {entityType} #{contour.ID} " &
                $"[{segmentIndex}]"

        Finally

            _isResetting = False

        End Try

        RaiseEvent PreviewChanged(Me, EventArgs.Empty)

    End Sub


    Public ReadOnly Property SeedPartEntity As GeoEntity

        Get

            Return _seedPartEntity

        End Get

    End Property


    Public ReadOnly Property SeedManufacturingContour _
        As ContourFeature

        Get

            Return _seedManufacturingContour

        End Get

    End Property


    Public ReadOnly Property SeedSegmentIndex As Integer

        Get

            Return _seedSegmentIndex

        End Get

    End Property


    Public ReadOnly Property HasSelectedEntity As Boolean

        Get

            Return _seedPartEntity IsNot Nothing OrElse
                   _seedManufacturingContour IsNot Nothing

        End Get

    End Property


    Public ReadOnly Property IsSelectedManufacturingPathValid _
        As Boolean

        Get

            If _seedManufacturingContour Is Nothing Then
                Return False
            End If

            Return Object.ReferenceEquals(
                _seedManufacturingContour.Path,
                _seedOriginalPath)

        End Get

    End Property


    Public Function TryGetGapTolerance(
        ByRef gapTolerance As Double
    ) As Boolean

        gapTolerance = 0.0R

        Dim value As Double

        If Not Double.TryParse(
            Convert.ToString(rowGapTol.Properties.Value),
            value) Then

            Return False

        End If

        If Double.IsNaN(value) OrElse
           Double.IsInfinity(value) OrElse
           value < 0.0R Then

            Return False

        End If

        gapTolerance = value

        Return True

    End Function


    Public ReadOnly Property ShowPreview As Boolean

        Get

            Dim value As Object =
                rowPreview.Properties.Value

            Return TypeOf value Is Boolean AndAlso
                   CBool(value)

        End Get

    End Property


    Public Sub SetPreviewResult(
        valid As Boolean,
        entityCount As Integer,
        isClosed As Boolean
    )

        If valid AndAlso entityCount >= 2 Then

            lblEntitiesChaind.Text =
                $"Entities Chained: {entityCount}"

            lblOpenClosed.Text =
                If(isClosed, "Closed", "Open")

            sbAccept.Enabled = True

        Else

            lblEntitiesChaind.Text =
                "Entities Chained: 0"

            lblOpenClosed.Text = ""

            sbAccept.Enabled = False

        End If

    End Sub


    Private Sub VGridControl1_CellValueChanged(
        sender As Object,
        e As DevExpress.XtraVerticalGrid.Events.CellValueChangedEventArgs
    ) Handles VGridControl1.CellValueChanged

        If _isResetting Then Return

        If e.Row Is rowGapTol Then

            Dim gapTolerance As Double

            If TryGetGapTolerance(gapTolerance) Then

                _lastGapTolerance = gapTolerance

            End If

            sbAccept.Enabled = False

            RaiseEvent PreviewChanged(Me, EventArgs.Empty)

        ElseIf e.Row Is rowPreview Then

            RaiseEvent PreviewChanged(Me, EventArgs.Empty)

        End If

    End Sub


    Private Sub repPreview_EditValueChanged(
        sender As Object,
        e As EventArgs
    ) Handles repPreview.EditValueChanged

        If _isResetting Then Return

        If VGridControl1.FocusedRow IsNot rowPreview Then
            Return
        End If

        If VGridControl1.ActiveEditor Is Nothing Then
            Return
        End If

        VGridControl1.PostEditor()

    End Sub


    Private Sub sbAccept_Click(
        sender As Object,
        e As EventArgs
    ) Handles sbAccept.Click

        If _isResetting Then Return

        VGridControl1.PostEditor()

        If Not sbAccept.Enabled Then Return
        If Not HasSelectedEntity Then Return

        Dim gapTolerance As Double

        If Not TryGetGapTolerance(gapTolerance) Then
            Return
        End If

        _lastGapTolerance = gapTolerance

        RaiseEvent AcceptRequested(Me, EventArgs.Empty)

    End Sub


    Private Sub sbCancel_Click(
        sender As Object,
        e As EventArgs
    ) Handles sbCancel.Click

        If _isResetting Then Return

        RaiseEvent CancelRequested(Me, EventArgs.Empty)

    End Sub

End Class