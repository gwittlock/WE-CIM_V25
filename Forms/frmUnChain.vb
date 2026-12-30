Public Class frmUnChain

    Public Event AcceptRequested As EventHandler
    Public Event CancelRequested As EventHandler
    Public Event SelectionChanged As EventHandler

    Private _isResetting As Boolean

    Private _selectedPartProfile As GeoProfile
    Private _selectedManufacturingContour As ContourFeature

    Public Sub ResetOperation()

        _isResetting = True

        Try

            rowEntity.Properties.ReadOnly = True

            rowUseSelection.Properties.Value = False

            ClearEntitySelection()

        Finally

            _isResetting = False

        End Try

        RaiseEvent SelectionChanged(Me, EventArgs.Empty)

    End Sub


    Private Sub ClearEntitySelection()

        _selectedPartProfile = Nothing
        _selectedManufacturingContour = Nothing

        rowEntity.Properties.Value =
            "Select Profile"

        sbAccept.Enabled = False

    End Sub


    Public Sub ResetEntitySelection()

        _isResetting = True

        Try

            ClearEntitySelection()

        Finally

            _isResetting = False

        End Try

        RaiseEvent SelectionChanged(Me, EventArgs.Empty)

    End Sub


    Public ReadOnly Property UseSelection As Boolean

        Get

            Dim value As Object =
                rowUseSelection.Properties.Value

            Return TypeOf value Is Boolean AndAlso
                   CBool(value)

        End Get

    End Property


    Public ReadOnly Property SelectedPartProfile As GeoProfile

        Get

            Return _selectedPartProfile

        End Get

    End Property


    Public ReadOnly Property SelectedManufacturingContour _
        As ContourFeature

        Get

            Return _selectedManufacturingContour

        End Get

    End Property


    Public Sub SetSelectedPartProfile(
        profile As GeoProfile
    )

        If UseSelection Then Return

        If profile Is Nothing OrElse
           profile.Segments Is Nothing OrElse
           profile.Segments.Count < 2 Then

            Return

        End If

        _isResetting = True

        Try

            ClearEntitySelection()

            _selectedPartProfile = profile

            rowEntity.Properties.Value =
                $"PartGeo Profile #{profile.ID}"

        Finally

            _isResetting = False

        End Try

        RaiseEvent SelectionChanged(Me, EventArgs.Empty)

    End Sub


    Public Sub SetSelectedManufacturingContour(
        contour As ContourFeature
    )

        If UseSelection Then Return

        If contour Is Nothing OrElse
           contour.Path Is Nothing OrElse
           contour.Path.Segments Is Nothing OrElse
           contour.Path.Segments.Count() < 2 Then

            Return

        End If

        _isResetting = True

        Try

            ClearEntitySelection()

            _selectedManufacturingContour = contour

            rowEntity.Properties.Value =
                $"MfgGeo Profile #{contour.ID}"

        Finally

            _isResetting = False

        End Try

        RaiseEvent SelectionChanged(Me, EventArgs.Empty)

    End Sub


    Public Sub SetAcceptAvailable(
        available As Boolean
    )

        sbAccept.Enabled = available

    End Sub


    Public Sub SetSelectionStatus(
        partProfileCount As Integer,
        manufacturingProfileCount As Integer,
        valid As Boolean
    )

        If Not UseSelection Then Return

        Dim total As Integer =
            partProfileCount +
            manufacturingProfileCount

        rowEntity.Properties.Value =
            $"Selected Profiles: {total}"

        sbAccept.Enabled =
            valid AndAlso total > 0

    End Sub


    Private Sub vgUnChain_CellValueChanged(
        sender As Object,
        e As DevExpress.XtraVerticalGrid.Events.CellValueChangedEventArgs
    ) Handles vgUnChain.CellValueChanged

        If _isResetting Then Return

        If e.Row IsNot rowUseSelection Then Return

        _isResetting = True

        Try

            ClearEntitySelection()

            If UseSelection Then

                rowEntity.Properties.Value =
                    "Selected Profiles: 0"

            End If

        Finally

            _isResetting = False

        End Try

        RaiseEvent SelectionChanged(Me, EventArgs.Empty)

    End Sub


    Private Sub repUseSelection_EditValueChanged(
        sender As Object,
        e As EventArgs
    ) Handles repUseSelection.EditValueChanged

        If _isResetting Then Return

        If vgUnChain.FocusedRow IsNot rowUseSelection Then
            Return
        End If

        If vgUnChain.ActiveEditor Is Nothing Then Return

        vgUnChain.PostEditor()

    End Sub


    Private Sub sbAccept_Click(
        sender As Object,
        e As EventArgs
    ) Handles sbAccept.Click

        If _isResetting Then Return

        vgUnChain.PostEditor()

        If Not sbAccept.Enabled Then Return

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