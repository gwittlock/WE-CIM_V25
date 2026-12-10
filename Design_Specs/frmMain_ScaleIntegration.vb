' SCALE INTEGRATION: Add these members inside the existing frmMain class.
' Replace any existing empty bbTransFormScale_ItemClick routine.
' Do not add this fragment as a separate project file.
'
' REQUIRED ADDITIONAL EDITS:
' 1. In the Move, Copy, Rotate and Mirror ItemClick handlers, add
'       HideScalePanel()
'    before showing their forms.
' 2. In pnlPicmodeler_MouseDown, in the existing left-click block
'    (Not _selectionEnabled AndAlso _currentTool = "None"),
'    before the Mirror/Rotate/Copy/Move calls, insert:
'       If TryReturnGraphicPointToScaleControl(e.Location) Then
'           Return
'       End If
'
Private _scaleForm As frmScale

Public Sub InitializeScalePanel()

    If _scaleForm IsNot Nothing AndAlso
       Not _scaleForm.IsDisposed Then Return

    _scaleForm = New frmScale()

    AddHandler _scaleForm.ScaleRequested,
        AddressOf HandleScaleRequested

    With _scaleForm
        .TopLevel = False
        .FormBorderStyle = FormBorderStyle.None
        .Dock = DockStyle.Fill
        .Parent = ControlContainer3
    End With

End Sub

Private Sub HideScalePanel()

    If _scaleForm IsNot Nothing AndAlso
       Not _scaleForm.IsDisposed Then
        _scaleForm.Hide()
    End If

End Sub

Private Sub bbTransFormScale_ItemClick(
    sender As Object,
    e As ItemClickEventArgs
) Handles bbTransFormScale.ItemClick

    If _selectionManager.Selected.Count() = 0 Then

        MessageBox.Show(Me,
            "Select geometry before applying Scale.",
            "Scale", MessageBoxButtons.OK,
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
    HideMirrorPanel()
    InitializeScalePanel()

    ' Preserve the existing selection while picking the pivot.
    tbSelect_Enable.Checked = False
    _selectionEnabled = False
    _selectionMode = Nothing
    _currentTool = "None"
    _windowSelecting = False
    _selectWindowActive = False
    _activeCreateOperation = ""

    UpdateSelectionIcons()

    dpModify.Text = "Scale Selected Entities"
    dpModify.Show()
    _scaleForm.Show()
    _scaleForm.BringToFront()

    pnlPicmodeler.Invalidate()

End Sub

Private Function TryReturnGraphicPointToScaleControl(
    mouseScreen As Point
) As Boolean

    If _scaleForm Is Nothing OrElse
       _scaleForm.IsDisposed Then Return False

    If Not dpModify.Visible OrElse
       Not _scaleForm.Visible Then Return False

    Dim worldPoint As PointF =
        If(_activeSnap.HasValue,
           _activeSnap.Value.WorldPoint,
           ScreenToWorld(
               mouseScreen,
               myTransform,
               pnlPicmodeler.ClientSize.Height))

    If Not _scaleForm.ReceiveGraphicPoint(
        CDbl(worldPoint.X),
        CDbl(worldPoint.Y)) Then Return False

    pnlPicmodeler.Invalidate()

    Return True

End Function

Private Sub HandleScaleRequested(
    referenceX As Double,
    referenceY As Double,
    factor As Double)

    If _modelEditHistory.IsBusy Then Return

    Dim scaleRecorded As Boolean = False

    Try

        Dim sheet As JobSheet = GetCurrentJobSheet()

        If sheet Is Nothing OrElse sheet.Parts Is Nothing OrElse
           sheet.Parts.Count <> 1 OrElse sheet.Parts(0) Is Nothing OrElse
           sheet.ManufacturingModel Is Nothing Then

            MessageBox.Show(Me,
                "Scale requires a production job with one sheet and one Part.",
                "Scale", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        Dim part As Part = sheet.Parts(0)
        Dim mm As MM3 = sheet.ManufacturingModel

        If part.Geometry Is Nothing OrElse part.GeoProfiles Is Nothing OrElse
           mm.ManufacturingGeometry Is Nothing Then

            MessageBox.Show(Me,
                "The production geometry collections are not available.",
                "Scale", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        Dim selected As List(Of isSelectable) =
            _selectionManager.Selected.ToList()

        If selected.Count = 0 Then

            MessageBox.Show(Me,
                "Select geometry before applying Scale.",
                "Scale", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return

        End If

        For Each item As isSelectable In selected

            If TypeOf item Is GeoEntity OrElse
               TypeOf item Is GeoProfile Then Continue For

            Dim hole As HoleFeature = TryCast(item, HoleFeature)

            If hole Is Nothing OrElse
               hole.GetType() IsNot GetType(HoleFeature) Then

                MessageBox.Show(Me,
                    "Scale currently supports PartGeo and Single Hole. The selection contains an unsupported object. No entities were scaled.",
                    "Scale", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return

            End If

        Next

        ' Use the same connected-line tolerance as Move.
        Dim connectionTolerance As Double = 0.0R

        If selected.Any(Function(item) TypeOf item Is GeoEntity OrElse
                                        TypeOf item Is GeoProfile) Then

            Dim layerSetup As AppData.layersetup = Nothing

            If AppData.LayerSetups IsNot Nothing Then
                layerSetup = AppData.LayerSetups.FirstOrDefault(
                    Function(ls) ls IsNot Nothing AndAlso
                                 ls.ID = CurrentProductionJob.LayerSetupID)
            End If

            If layerSetup Is Nothing Then

                MessageBox.Show(Me,
                    "The current layer setup is not available. No geometry was scaled.",
                    "Scale", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return

            End If

            connectionTolerance = layerSetup.GapTolerance

        End If

        CheckModelHistoryState()

        If Not modEdit.ScaleGeometryWithUndo(
            _modelEditHistory,
            part.Geometry,
            part.GeoProfiles,
            mm.ManufacturingGeometry,
            selected,
            referenceX,
            referenceY,
            factor,
            connectionTolerance) Then

            MessageBox.Show(Me,
                "Scale could not be completed. No geometry was changed.",
                "Scale", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return

        End If

        RememberModelHistoryState()
        scaleRecorded = _expectedEditState IsNot Nothing

        RefreshAfterModelEdit()

    Catch ex As Exception

        If Not scaleRecorded Then InvalidateModelEditHistory()

        MessageBox.Show(Me, ex.Message, "Scale",
                        MessageBoxButtons.OK, MessageBoxIcon.Error)

    Finally

        UpdateModelHistoryButtons()

    End Try

End Sub
