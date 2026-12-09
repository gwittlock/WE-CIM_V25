' MIRROR INTEGRATION: replace the empty bbTRansformMirror_ItemClick
' routine with ALL the members below, inside frmMain.
' Do not add this file as a separate class or project file.
'
' REQUIRED ADDITIONAL EDITS:
' 1. In each Move, Copy and Rotate ItemClick handler, add
'       HideMirrorPanel()
'    before showing its form.
' 2. In pnlPicmodeler_MouseDown, inside the existing left-click block
'    (Not _selectionEnabled AndAlso _currentTool = "None"),
'    before the Rotate/Copy/Move calls, insert:
'       If TryReturnGraphicPointToMirrorControl(e.Location) Then
'           Return
'       End If
' 3. Reuse existing ResolveRotateAutoIndex. No duplicate resolver needed.
'
Private _mirrorForm As frmMirror

Public Sub InitializeMirrorPanel()

    If _mirrorForm IsNot Nothing AndAlso
       Not _mirrorForm.IsDisposed Then Return

    _mirrorForm = New frmMirror()

    AddHandler _mirrorForm.MirrorRequested,
        AddressOf HandleMirrorRequested

    With _mirrorForm
        .TopLevel = False
        .FormBorderStyle = FormBorderStyle.None
        .Dock = DockStyle.Fill
        .Parent = ControlContainer3
    End With

End Sub

Private Sub HideMirrorPanel()

    If _mirrorForm IsNot Nothing AndAlso
       Not _mirrorForm.IsDisposed Then
        _mirrorForm.Hide()
    End If

End Sub

Private Sub bbTransformMirror_ItemClick(
    sender As Object,
    e As ItemClickEventArgs
) Handles bbTransformMirror.ItemClick

    If _selectionManager.Selected.Count() = 0 Then

        MessageBox.Show(Me,
            "Select geometry before applying Mirror.",
            "Mirror", MessageBoxButtons.OK,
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

    HideRotatePanel()
    InitializeMirrorPanel()

    ' Preserve the existing selection while picking the pivot.
    tbSelect_Enable.Checked = False
    _selectionEnabled = False
    _selectionMode = Nothing
    _currentTool = "None"
    _windowSelecting = False
    _selectWindowActive = False
    _activeCreateOperation = ""

    UpdateSelectionIcons()

    dpModify.Text = "Mirror Selected Entities"
    dpModify.Show()
    _mirrorForm.Show()
    _mirrorForm.BringToFront()

    pnlPicmodeler.Invalidate()

End Sub

Private Function TryReturnGraphicPointToMirrorControl(
    mouseScreen As Point
) As Boolean

    If _mirrorForm Is Nothing OrElse
       _mirrorForm.IsDisposed Then Return False

    If Not dpModify.Visible OrElse
       Not _mirrorForm.Visible Then Return False

    Dim worldPoint As PointF =
        If(_activeSnap.HasValue,
           _activeSnap.Value.WorldPoint,
           ScreenToWorld(
               mouseScreen,
               myTransform,
               pnlPicmodeler.ClientSize.Height))

    If Not _mirrorForm.ReceiveGraphicPoint(
        CDbl(worldPoint.X),
        CDbl(worldPoint.Y)) Then Return False

    pnlPicmodeler.Invalidate()

    Return True

End Function

' Nothing = no valid installed tool or station. A valid station
' without AutoIndex is fixed, following the existing hole-creation rule.
Private Sub HandleMirrorRequested(
    mirrorMethod As String,
    mirrorAction As String,
    referenceX As Double,
    referenceY As Double,
    referenceX2 As Double,
    referenceY2 As Double)

    If _modelEditHistory.IsBusy Then Return

    Dim mirrorRecorded As Boolean = False

    Try

        Dim sheet As JobSheet = GetCurrentJobSheet()

        If sheet Is Nothing OrElse sheet.Parts Is Nothing OrElse
           sheet.Parts.Count <> 1 OrElse sheet.Parts(0) Is Nothing OrElse
           sheet.ManufacturingModel Is Nothing Then

            MessageBox.Show(Me,
                "Mirror requires a production job with one sheet and one Part.",
                "Mirror", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        Dim part As Part = sheet.Parts(0)
        Dim mm As MM3 = sheet.ManufacturingModel

        If part.Geometry Is Nothing OrElse part.GeoProfiles Is Nothing OrElse
           part.Features Is Nothing OrElse mm.ManufacturingGeometry Is Nothing OrElse
           mm.WorkZoneAssignments Is Nothing Then

            MessageBox.Show(Me,
                "The production geometry collections are not available.",
                "Mirror", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        Dim selected As List(Of isSelectable) =
            _selectionManager.Selected.ToList()

        If selected.Count = 0 Then

            MessageBox.Show(Me,
                "Select geometry before applying Mirror.",
                "Mirror", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return

        End If

        For Each item As isSelectable In selected

            If TypeOf item Is GeoEntity OrElse
               TypeOf item Is GeoProfile Then Continue For

            Dim hole As HoleFeature = TryCast(item, HoleFeature)

            If hole Is Nothing OrElse
               hole.GetType() IsNot GetType(HoleFeature) Then

                MessageBox.Show(Me,
                    "Mirror currently supports PartGeo and Single Hole. The selection contains an unsupported object. No entities were mirrord.",
                    "Mirror", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return

            End If

            If Not ResolveRotateAutoIndex(hole.ToolSetupMemberID).HasValue Then

                MessageBox.Show(Me,
                    "A selected hole does not have a valid tool and station in the current tool setup. No entities were mirrord.",
                    "Mirror", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return

            End If

        Next

        ' In-place reflections use the same connected-line tolerance as Move.
        ' Mirrored copies simply preserve the selected geometry topology.
        Dim connectionTolerance As Double = 0.0R

        If mirrorAction = "Move" AndAlso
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
                    "The current layer setup is not available. No geometry was mirrord.",
                    "Mirror", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return

            End If

            connectionTolerance = layerSetup.GapTolerance

        End If

        CheckModelHistoryState()

        If Not modEdit.MirrorGeometryWithUndo(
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
            referenceX2,
            referenceY2,
            mirrorMethod,
            mirrorAction,
            connectionTolerance,
            AddressOf ResolveRotateAutoIndex) Then

            MessageBox.Show(Me,
                "Mirror could not be completed. No geometry was changed.",
                "Mirror", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return

        End If

        RememberModelHistoryState()
        mirrorRecorded = _expectedEditState IsNot Nothing

        RefreshAfterModelEdit()

    Catch ex As Exception

        If Not mirrorRecorded Then InvalidateModelEditHistory()

        MessageBox.Show(Me, ex.Message, "Mirror",
                        MessageBoxButtons.OK, MessageBoxIcon.Error)

    Finally

        UpdateModelHistoryButtons()

    End Try

End Sub
