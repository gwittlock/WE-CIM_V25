' COPY INTEGRATION -- paste into the EXISTING frmMain class.
' This is a set of class members, not a standalone project file.
'
' 1. Add the field _copyForm beside _moveForm.
' 2. Add InitializeCopyPanel, bbTransFormCopy_ItemClick,
'    TryReturnGraphicPointToCopyControl, HandleCopyRequested,
'    and PruneRemovedModelSelection.
' 3. Replace the existing bbTransformMove_ItemClick and
'    RefreshAfterModelEdit with the versions below.
' 4. In pnlPicmodeler_MouseDown, immediately BEFORE
'       If TryReturnGraphicPointToMoveControl(e.Location) Then
'    insert:
'       If TryReturnGraphicPointToCopyControl(e.Location) Then
'           Return
'       End If
'
' Do not replace all of frmMain.vb. Retain today's ViewFull,
' DrawGeoPoint, file-dialog and other changes.

Private _copyForm As frmCopy


Public Sub InitializeCopyPanel()

    If _copyForm IsNot Nothing AndAlso
       Not _copyForm.IsDisposed Then Return

    _copyForm = New frmCopy()

    AddHandler _copyForm.CopyRequested,
        AddressOf HandleCopyRequested

    With _copyForm
        .TopLevel = False
        .FormBorderStyle = FormBorderStyle.None
        .Dock = DockStyle.Fill
        .Parent = ControlContainer3
    End With

End Sub


Private Sub bbTransFormCopy_ItemClick(
    sender As Object,
    e As ItemClickEventArgs
) Handles bbTransFormCopy.ItemClick

    ' The user supplies a selection before invoking Copy.
    If _selectionManager.Selected.Count() = 0 Then
        MessageBox.Show(Me, "Select geometry before applying Copy.",
                        "Copy", MessageBoxButtons.OK,
                        MessageBoxIcon.Information)
        Return
    End If

    If _moveForm IsNot Nothing AndAlso
       Not _moveForm.IsDisposed Then

        _moveForm.Hide()

    End If

    InitializeCopyPanel()

    ' Coordinate picks must not modify the selection.
    tbSelect_Enable.Checked = False
    _selectionEnabled = False
    _selectionMode = Nothing

    _currentTool = "None"
    _windowSelecting = False
    _selectWindowActive = False
    _activeCreateOperation = ""

    UpdateSelectionIcons()

    dpModify.Text = "Copy Selected Entities"
    dpModify.Show()

    _copyForm.Show()
    _copyForm.BringToFront()

    pnlPicmodeler.Invalidate()

End Sub


' REPLACEMENT: existing Move ribbon handler.
' Show Move again even when it was previously hidden by Copy.
Private Sub bbTransformMove_ItemClick(
    sender As Object,
    e As ItemClickEventArgs
) Handles bbTransformMove.ItemClick

    If _copyForm IsNot Nothing AndAlso
       Not _copyForm.IsDisposed Then

        _copyForm.Hide()

    End If

    InitializeMovePanel()

    tbSelect_Enable.Checked = False
    _selectionEnabled = False
    _selectionMode = Nothing

    _currentTool = "None"
    _windowSelecting = False
    _selectWindowActive = False
    _activeCreateOperation = ""

    UpdateSelectionIcons()

    dpModify.Text = "Move Selected Entities"
    dpModify.Show()

    _moveForm.Show()
    _moveForm.BringToFront()

    pnlPicmodeler.Invalidate()

End Sub


Private Function TryReturnGraphicPointToCopyControl(
    mouseScreen As Point
) As Boolean

    If _copyForm Is Nothing OrElse
       _copyForm.IsDisposed Then Return False

    If Not dpModify.Visible OrElse
       Not _copyForm.Visible Then Return False

    Dim worldPoint As PointF =
        If(_activeSnap.HasValue,
           _activeSnap.Value.WorldPoint,
           ScreenToWorld(
               mouseScreen,
               myTransform,
               pnlPicmodeler.ClientSize.Height))

    If Not _copyForm.ReceiveGraphicPoint(
        CDbl(worldPoint.X),
        CDbl(worldPoint.Y)) Then Return False

    pnlPicmodeler.Invalidate()

    Return True

End Function


Private Sub HandleCopyRequested(
    deltaX As Double,
    deltaY As Double,
    copyCount As Integer)

    If _modelEditHistory.IsBusy Then Return

    Dim copyRecorded As Boolean = False

    Try

        Dim sheet As JobSheet = GetCurrentJobSheet()

        If sheet Is Nothing OrElse sheet.Parts Is Nothing OrElse
           sheet.Parts.Count <> 1 OrElse sheet.Parts(0) Is Nothing OrElse
           sheet.ManufacturingModel Is Nothing Then

            MessageBox.Show(Me,
                "Copy requires a production job with one sheet and one Part.",
                "Copy", MessageBoxButtons.OK, MessageBoxIcon.Warning)

            Return

        End If

        Dim part As Part = sheet.Parts(0)
        Dim mm As MM3 = sheet.ManufacturingModel

        If part.Geometry Is Nothing OrElse part.GeoProfiles Is Nothing OrElse
           part.Features Is Nothing OrElse mm.ManufacturingGeometry Is Nothing OrElse
           mm.WorkZoneAssignments Is Nothing Then

            MessageBox.Show(Me,
                "The production geometry collections are not available.",
                "Copy", MessageBoxButtons.OK, MessageBoxIcon.Warning)

            Return

        End If

        Dim selected As List(Of isSelectable) =
            _selectionManager.Selected.ToList()

        If selected.Count = 0 Then

            MessageBox.Show(Me, "Select geometry before applying Copy.",
                "Copy", MessageBoxButtons.OK, MessageBoxIcon.Information)

            Return

        End If

        ' Do not perform a partial Copy of mixed supported and
        ' unsupported selections. Match the current Move scope.
        For Each item As isSelectable In selected

            If TypeOf item Is GeoEntity OrElse
               TypeOf item Is GeoProfile Then Continue For

            Dim feature As MachiningFeature = TryCast(item, MachiningFeature)

            If feature IsNot Nothing AndAlso
               (feature.GetType() Is GetType(HoleFeature) OrElse
                feature.GetType() Is GetType(ContourFeature) OrElse
                feature.GetType() Is GetType(AreaClearFeature)) Then

                Continue For

            End If

            MessageBox.Show(Me,
                "The selection contains a geometry type not yet supported by Copy. No entities were copied.",
                "Copy", MessageBoxButtons.OK, MessageBoxIcon.Information)

            Return

        Next

        ' Keep Copy and Move in the same model history.
        CheckModelHistoryState()

        If Not modEdit.CopyGeometryWithUndo(
            _modelEditHistory,
            part.Geometry,
            part.GeoProfiles,
            mm.ManufacturingGeometry,
            part.Features,
            mm.WorkZoneAssignments,
            Function() mm.GetNextFeatureID(),
            selected,
            deltaX,
            deltaY,
            copyCount) Then

            MessageBox.Show(Me,
                "Copy could not be completed. No geometry was changed.",
                "Copy", MessageBoxButtons.OK, MessageBoxIcon.Information)

            Return

        End If

        RememberModelHistoryState()
        copyRecorded = _expectedEditState IsNot Nothing

        RefreshAfterModelEdit()

    Catch ex As Exception

        If Not copyRecorded Then InvalidateModelEditHistory()

        MessageBox.Show(Me, ex.Message, "Copy",
                        MessageBoxButtons.OK, MessageBoxIcon.Error)

    Finally

        UpdateModelHistoryButtons()

    End Try

End Sub


' After undoing a Copy, a user may have selected one or more of the
' objects just removed. Drop those stale references, without clearing
' any selection that is still part of the current model.
Private Sub PruneRemovedModelSelection()

    Dim sheet As JobSheet = GetCurrentJobSheet()

    If sheet Is Nothing OrElse sheet.Parts Is Nothing OrElse
       sheet.Parts.Count <> 1 OrElse sheet.Parts(0) Is Nothing OrElse
       sheet.ManufacturingModel Is Nothing Then Return

    Dim part As Part = sheet.Parts(0)
    Dim mm As MM3 = sheet.ManufacturingModel

    If part.Geometry Is Nothing OrElse part.GeoProfiles Is Nothing OrElse
       mm.ManufacturingGeometry Is Nothing Then Return

    Dim available As New HashSet(Of isSelectable)

    For Each entity As GeoEntity In part.Geometry
        If entity IsNot Nothing Then available.Add(entity)
    Next

    For Each profile As GeoProfile In part.GeoProfiles
        If profile Is Nothing Then Continue For
        available.Add(profile)
        If profile.Entities IsNot Nothing Then
            For Each entity As GeoEntity In profile.Entities
                If entity IsNot Nothing Then available.Add(entity)
            Next
        End If
    Next

    For Each feature As MachiningFeature In mm.ManufacturingGeometry
        If feature IsNot Nothing Then available.Add(feature)
    Next

    For Each item As isSelectable In _selectionManager.Selected.ToList()

        If TypeOf item Is GeoEntity OrElse
           TypeOf item Is GeoProfile OrElse
           TypeOf item Is MachiningFeature Then

            If Not available.Contains(item) Then
                _selectionManager.SetObjectSelected(item, False)
            End If

        End If

    Next

End Sub


' REPLACEMENT: existing RefreshAfterModelEdit.
Private Sub RefreshAfterModelEdit()

    ' Keep valid selected model objects. Clear only transient
    ' hover/snap state and any objects removed by Undo Copy.
    _activeSnap = Nothing
    _snapScreenPoint = Nothing
    _currentHotDot = Nothing
    _selectionManager.ClearHover()

    _refreshingModelEdit = True

    Try

        BuildDrawables()

        PruneRemovedModelSelection()

        Dim previousUpdating As Boolean = _updatingEntityListSelection
        _updatingEntityListSelection = True

        Try
            RefreshEntityList()
        Finally
            _updatingEntityListSelection = previousUpdating
        End Try

        SyncEntityListSelection()
        UpdateEntityProperties()
        pnlPicmodeler.Invalidate()

    Finally

        _refreshingModelEdit = False

    End Try

End Sub
