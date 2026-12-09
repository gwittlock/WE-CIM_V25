' ROTATE INTEGRATION -- add these members to the existing frmMain class.
'
' 1. Add _rotateForm beside _moveForm and _copyForm.
' 2. Add the six routines below.
' 3. In the existing bbTransformMove_ItemClick and bbTransFormCopy_ItemClick
'    handlers, add HideRotatePanel() before showing the respective form.
'    Keep all your working Move and Copy code.
' 4. In pnlPicmodeler_MouseDown inside the existing left-click block
'    with Not _selectionEnabled and _currentTool = "None", add:
'
'        If TryReturnGraphicPointToRotateControl(e.Location) Then
'            Return
'        End If
'
'    BEFORE the existing TryReturnGraphicPointToCopyControl and
'    TryReturnGraphicPointToMoveControl calls. Do not remove those calls.
'
' 5. Add modEdit.TestRotateUndoRedo() after modEdit.TestCopyUndoRedo()
'    in the existing test group, if not already added.
'
' This is a class member fragment, not a complete replacement frmMain.vb.

Private _rotateForm As frmRotate

Public Sub InitializeRotatePanel()

    If _rotateForm IsNot Nothing AndAlso
       Not _rotateForm.IsDisposed Then Return

    _rotateForm = New frmRotate()

    AddHandler _rotateForm.RotateRequested,
        AddressOf HandleRotateRequested

    With _rotateForm
        .TopLevel = False
        .FormBorderStyle = FormBorderStyle.None
        .Dock = DockStyle.Fill
        .Parent = ControlContainer3
    End With

End Sub

Private Sub HideRotatePanel()

    If _rotateForm IsNot Nothing AndAlso
       Not _rotateForm.IsDisposed Then
        _rotateForm.Hide()
    End If

End Sub

Private Sub bbTransformRotate_ItemClick(
    sender As Object,
    e As ItemClickEventArgs
) Handles bbTransformRotate.ItemClick

    If _selectionManager.Selected.Count() = 0 Then

        MessageBox.Show(Me,
            "Select geometry before applying Rotate.",
            "Rotate", MessageBoxButtons.OK,
            MessageBoxIcon.Information)

        Return

    End If

    If _moveForm IsNot Nothing AndAlso
       Not _moveForm.IsDisposed Then
        _moveForm.Hide()
    End If

    If _copyForm IsNot Nothing AndAlso
       Not _copyForm.IsDisposed Then
        _copyForm.Hide()
    End If

    InitializeRotatePanel()

    ' Preserve the existing selection while picking the pivot.
    tbSelect_Enable.Checked = False
    _selectionEnabled = False
    _selectionMode = Nothing
    _currentTool = "None"
    _windowSelecting = False
    _selectWindowActive = False
    _activeCreateOperation = ""

    UpdateSelectionIcons()

    dpModify.Text = "Rotate Selected Entities"
    dpModify.Show()
    _rotateForm.Show()
    _rotateForm.BringToFront()

    pnlPicmodeler.Invalidate()

End Sub

Private Function TryReturnGraphicPointToRotateControl(
    mouseScreen As Point
) As Boolean

    If _rotateForm Is Nothing OrElse
       _rotateForm.IsDisposed Then Return False

    If Not dpModify.Visible OrElse
       Not _rotateForm.Visible Then Return False

    Dim worldPoint As PointF =
        If(_activeSnap.HasValue,
           _activeSnap.Value.WorldPoint,
           ScreenToWorld(
               mouseScreen,
               myTransform,
               pnlPicmodeler.ClientSize.Height))

    If Not _rotateForm.ReceiveGraphicPoint(
        CDbl(worldPoint.X),
        CDbl(worldPoint.Y)) Then Return False

    pnlPicmodeler.Invalidate()

    Return True

End Function

' Nothing = no valid installed tool or station. A valid station
' without AutoIndex is fixed, following the existing hole-creation rule.
Private Function ResolveRotateAutoIndex(
    toolSetupMemberID As Integer
) As Boolean?

    If CurrentJob Is Nothing OrElse
       AppData.ToolSetupMembers Is Nothing OrElse
       AppData.StationList Is Nothing Then Return Nothing

    Dim member As ToolSetupMember =
        AppData.ToolSetupMembers.FirstOrDefault(
            Function(m) m IsNot Nothing AndAlso
                        m.ID = toolSetupMemberID AndAlso
                        m.ToolSetupID = CurrentJob.ToolSetupID)

    If member Is Nothing Then Return Nothing

    If GetInstalledToolForHole(toolSetupMemberID) Is Nothing Then Return Nothing

    Dim station As Station =
        AppData.StationList.FirstOrDefault(
            Function(s) s IsNot Nothing AndAlso
                        s.ID = member.StationID)

    If station Is Nothing Then Return Nothing

    Return station.AutoIndex.GetValueOrDefault(False)

End Function

Private Sub HandleRotateRequested(
    referenceX As Double,
    referenceY As Double,
    angle As Double,
    copyCount As Integer)

    If _modelEditHistory.IsBusy Then Return

    Dim rotationRecorded As Boolean = False

    Try

        Dim sheet As JobSheet = GetCurrentJobSheet()

        If sheet Is Nothing OrElse sheet.Parts Is Nothing OrElse
           sheet.Parts.Count <> 1 OrElse sheet.Parts(0) Is Nothing OrElse
           sheet.ManufacturingModel Is Nothing Then

            MessageBox.Show(Me,
                "Rotate requires a production job with one sheet and one Part.",
                "Rotate", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        Dim part As Part = sheet.Parts(0)
        Dim mm As MM3 = sheet.ManufacturingModel

        If part.Geometry Is Nothing OrElse part.GeoProfiles Is Nothing OrElse
           part.Features Is Nothing OrElse mm.ManufacturingGeometry Is Nothing OrElse
           mm.WorkZoneAssignments Is Nothing Then

            MessageBox.Show(Me,
                "The production geometry collections are not available.",
                "Rotate", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        Dim selected As List(Of isSelectable) =
            _selectionManager.Selected.ToList()

        If selected.Count = 0 Then

            MessageBox.Show(Me,
                "Select geometry before applying Rotate.",
                "Rotate", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return

        End If

        For Each item As isSelectable In selected

            If TypeOf item Is GeoEntity OrElse
               TypeOf item Is GeoProfile Then Continue For

            Dim hole As HoleFeature = TryCast(item, HoleFeature)

            If hole Is Nothing OrElse
               hole.GetType() IsNot GetType(HoleFeature) Then

                MessageBox.Show(Me,
                    "Rotate currently supports PartGeo and Single Hole. The selection contains an unsupported object. No entities were rotated.",
                    "Rotate", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return

            End If

            If Not ResolveRotateAutoIndex(hole.ToolSetupMemberID).HasValue Then

                MessageBox.Show(Me,
                    "A selected hole does not have a valid tool and station in the current tool setup. No entities were rotated.",
                    "Rotate", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return

            End If

        Next

        ' In-place rotations use the same connected-line tolerance as Move.
        ' Rotational copies simply preserve the selected geometry topology.
        Dim connectionTolerance As Double = 0.0R

        If copyCount = 0 AndAlso
           selected.Any(Function(item) TypeOf item Is GeoEntity OrElse
                                        TypeOf item Is GeoProfile) Then

            Dim layerSetup As AppData.layersetup = Nothing

            If AppData.LayerSetups IsNot Nothing Then
                layerSetup = AppData.LayerSetups.FirstOrDefault(
                    Function(ls) ls IsNot Nothing AndAlso
                                 ls.ID = CurrentProductionJob.LayerSetupID)
            End If

            If layerSetup Is Nothing Then

                MessageBox.Show(Me,
                    "The current layer setup is not available. No geometry was rotated.",
                    "Rotate", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return

            End If

            connectionTolerance = layerSetup.GapTolerance

        End If

        CheckModelHistoryState()

        If Not modEdit.RotateGeometryWithUndo(
            _modelEditHistory,
            part.Geometry,
            part.GeoProfiles,
            mm.ManufacturingGeometry,
            part.Features,
            mm.WorkZoneAssignments,
            Function() mm.GetNextFeatureID(),
            selected,
            referenceX,
            referenceY,
            angle,
            copyCount,
            connectionTolerance,
            AddressOf ResolveRotateAutoIndex) Then

            MessageBox.Show(Me,
                "Rotate could not be completed. No geometry was changed.",
                "Rotate", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return

        End If

        RememberModelHistoryState()
        rotationRecorded = _expectedEditState IsNot Nothing

        RefreshAfterModelEdit()

    Catch ex As Exception

        If Not rotationRecorded Then InvalidateModelEditHistory()

        MessageBox.Show(Me, ex.Message, "Rotate",
                        MessageBoxButtons.OK, MessageBoxIcon.Error)

    Finally

        UpdateModelHistoryButtons()

    End Try

End Sub
