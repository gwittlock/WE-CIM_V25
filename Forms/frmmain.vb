Imports System.Data.OleDb
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Reflection
Imports DevExpress.Utils
Imports DevExpress.XtraBars
Imports DevExpress.XtraBars.Helpers
Imports DevExpress.XtraBars.Ribbon
Imports DevExpress.XtraTreeList
Imports DevExpress.XtraVerticalGrid.Events
Imports FabV25_WIN8.AppData
Imports FabV25_WIN8.CadEntity
Imports FabV25_WIN8.WE_ENG_V25_0.Core.Helpers
Imports FabV25_WIN8.WE_ENG_V25_0.Core.Models
Imports FabV25_WIN8.WE_ENG_V25_0.Core.Services

' IxMilia DXF imports
Imports IxMilia.Dxf
Imports IxMilia.Dxf.Entities
Imports Newtonsoft.Json
Imports Formatting = Newtonsoft.Json.Formatting

Imports System.Linq
Imports FabV25_WIN8.ToolShapes
Imports DevExpress.XtraVerticalGrid.Rows

Public Class frmMain
    Inherits RibbonForm


    Private _moveForm As frmMove
    Private _copyForm As frmCopy
    Private _rotateForm As frmRotate
    Private _trimExtendForm As frmTrimExtend

    Private _splitForm As frmSplit
    Private _filletForm As frmFillet
    Private _chainForm As frmChain
    Private _unchainForm As frmUnChain

    Private ReadOnly _modelEditHistory As New UndoRedoHistory
    Private _refreshingModelEdit As Boolean = False
    Private _expectedEditState As List(Of Object)

    Private _materialDisplayColor As Color = System.Drawing.Color.LightGray

    ' Application lifecycle
    Private _uiInitialized As Boolean = False

    Dim currentScale As Double

    Private _minX As Double
    Private _minY As Double
    Private _offsetX As Double
    Private _offsetY As Double
    Private _scale As Single = 1.0F
    Private _ox As Double
    Private _oy As Double
    Private Const ZoomFactor As Single = 1.1F
    Private Const MinScale As Single = 0.01F
    Private Const MaxScale As Single = 1000.0F


    Private isPanning As Boolean
    Private panStartMouse As Point
    Private panStartOffsetX As Double
    Private panStartOffsetY As Double

    Private _measureActive As Boolean = False
    Private _measureCurrentScreen As Point
    Private _updatingEntityListSelection As Boolean = False
    Private _selectionManager As New SelectionManager()
    Private _selectionEnabled As Boolean = False
    'Bitwise selection-filter state.
    Public _selectionFilter As Long

    ' Hot dot display toggle
    Private _hotSpotEnabled As Boolean = False


    ' Current snap point in world coordinates
    Private _currentHotDot As PointF? = Nothing
    ' ---------- Snap ----------
    Private _snapEnabled As Boolean = True
    Private _activeSnap As SnapResult? = Nothing   ' Nullable structure
    Private _snapScreenPoint As PointF? = Nothing

    ' Radius in pixels for the hot dot
    Private Const HotDotRadius As Integer = 4

    Private lastMousePos As Point
    Private _panStart As Point
    Private _offsetStartX As Double
    Private _offsetStartY As Double
    Private _gapPairs As List(Of Tuple(Of DxfPoint, DxfPoint))

    ' Each profile is a list of connected entities
    Private _profiles As New List(Of List(Of ImportedEntity))

    'Private _importedProfiles As List(Of CamProfile)

    Private _inquireMode As Boolean = False


    ' View history stacks
    Private _viewHistory As New Stack(Of ViewTransform)
    Private _redoHistory As New Stack(Of ViewTransform)

    Private Const MaxHistorySize As Integer = 20

    Private _isRestoringView As Boolean = False ' to prevent pushing when restoring
    Private _windowSelecting As Boolean = False
    Private _windowStart As Point
    Private _windowEnd As Point

    Private _selectWindowActive As Boolean = False
    Private _selectWindowStart As Point
    Private _selectWindowEnd As Point


    Private _currentTool As String = "None"

    Private _isMeasuring As Boolean = False
    Private _measureVisible As Boolean = False

    Private _measureStartWorld As PointD
    Private _measureEndWorld As PointD
    Private _measureTooltip As String = ""


    ' Replace old LineF lists
    Public CurrentDXFEntities As New List(Of CadEntity)         ' Entities for main panel
    Public CurrentPreviewEntities As New List(Of CadEntity)     ' Entities for file open preview

    Private _loadedDxf As DxfFile = Nothing

    Public Property IsDefaultMapped As Boolean

    Const NORMAL_WIDTH As Single = 1.0F
    Const DEFAULT_WIDTH As Single = 2.5F


    Private _modelBounds As RectangleF

    Private _offset As PointF


    Private lastEntity As ImportedEntity = Nothing
    '------------------------------------------
    Private WithEvents entityTip As New System.Windows.Forms.ToolTip()
    Private lastHoverEntity As CadEntity = Nothing

    Private _hoverMouseWorld As PointF
    Private _modelerToolTip As New System.Windows.Forms.ToolTip() With {
    .ShowAlways = False,
    .InitialDelay = 400,
    .ReshowDelay = 100,
    .AutoPopDelay = 4000
}

    Private _selectionMode As GeometryTypeEnum? = Nothing

    Private Const HitTolerancePx As Single = 6.0F

    Public PicModelerScale As Single = 1.0F
    Public OffsetX As Single = 0
    Public OffsetY As Single = 0
    Private _profileSelectionEnabled As Boolean = False

    Private _entityPropertiesForm As frmEntityProperties

    Private _activeCreateOperation As String = ""
    Private _activeAssociation As IGeoAssociation = Nothing
    Private _activeToolSetupMemberID As Integer = 0

    Private _activeCutSide As String = "Center"
    Private _activeOverlap As Double = 0.02
    Private _activeDOff As Integer = 0
    Private _activeDistance As Double = 0.0
    Private _activeToolIndexAngle As Double = 0.0


    Private _holeParameterValues As New Dictionary(Of String, HoleParameterValue)(StringComparer.OrdinalIgnoreCase)
    Private _currentHoleArrangement As HoleArrangementDefinition = Nothing

    Private _holeArrangementDefinitions As HoleArrangementDefinitions


    Private _updatingHoleGrid As Boolean = False

    Private _ctgTestGeometry As List(Of GeoEntity) = Nothing

    Private _clampCTGGeometry As List(Of GeoEntity) = Nothing

    Private _workZonesForm As frmWorkZones

    Private _showInstanceText As Boolean = True
    Private _showHandles As Boolean = True

    Private _currentWorkZone As WorkZone = Nothing

    Private ReadOnly _workZoneAssignFlash As New HashSet(Of isSelectable)
    Private ReadOnly _entityListHover As New HashSet(Of isSelectable)
    Private Declare Function LockWindowUpdate Lib "user32.dll" (ByVal hWndLock As IntPtr) As Boolean

    Public Sub New()
        Me.Location = Screen.AllScreens(UBound(Screen.AllScreens)).Bounds.Location
        'App.Title = "WE-CIM"
        Me.Text = "WE-CIM Fabrication Software"

        InitSkins()

        InitializeComponent()
        UpdateModelHistoryButtons()


        Me.InitSkinGallery()

        AddHandler _selectionManager.SelectionChanged, AddressOf OnSelectionChanged
        AddHandler _selectionManager.HoverChanged, AddressOf OnHoverChanged

        Me.splitContainerControl.SuspendLayout()
        Me.splitContainerControl.PanelVisibility = DevExpress.XtraEditors.SplitPanelVisibility.Panel2

        Me.splitContainerControl.ResumeLayout()

    End Sub
    Sub InitSkins()
        Try
            DevExpress.Skins.SkinManager.EnableFormSkins()
            DevExpress.UserSkins.BonusSkins.Register()

        Catch ex As Exception
            MessageBox.Show("InitSkins: " & ex.Message)
        End Try

    End Sub
    Private Sub InitSkinGallery()
        Dim indx As Integer = 0
        Try
            indx = 0
            SkinHelper.InitSkinGallery(rgbiSkins, True)
            AddHandler rgbiSkins.GalleryInitDropDownGallery, AddressOf rgbiSkins_GalleryInitDropDownGallery
            Dim i As Integer = 0
            For Each itemItem As GalleryItem In rgbiSkins.Gallery.Groups(0).Items
                If itemItem.Caption.Contains("DevExpress") Then
                    Dim item As GalleryItem = itemItem
                    item.Caption = itemItem.Caption.Replace("DevExpress", "WE_CIM")
                    item.Hint = item.Caption
                    If (indx <= 1) Then

                        item.Image = New Bitmap(rgbSkins.Images(indx), New System.Drawing.Size(16, 16))
                        item.HoverImage = New Bitmap(rgbSkins.Images(indx), New System.Drawing.Size(48, 48))
                        indx = indx + 1
                    End If
                End If
            Next itemItem
        Catch ex As Exception
            MessageBox.Show("InitSkinGallery: " & ex.Message)
        End Try
    End Sub

    Private Sub OnSelectionChanged(
    selectedItems As IEnumerable(Of isSelectable))

        ' Update the selection count.
        statusSelection.Caption = "Selection: " & GetEffectiveSelectionCount(selectedItems).ToString()


        ' Refresh the drawing.
        pnlPicmodeler.Invalidate()

        SyncEntityListSelection()
    End Sub


    Private Sub rgbiSkins_GalleryInitDropDownGallery(ByVal sender As Object, ByVal e As DevExpress.XtraBars.Ribbon.InplaceGalleryEventArgs) Handles rgbiSkins.GalleryInitDropDownGallery

    End Sub


    Private Sub frmMain_Load(sender As Object, e As EventArgs) Handles Me.Load

        Try



            Me.KeyPreview = True
            dockPanelEntityList.Visible = False
            dockPanelCreateHole.Visible = False
            dockPanelWorkZones.Visible = False
            dpModify.Width = 325
            dpModify.Visible = False
            '==================================================
            ' GROUP 1 - FINAL GEOMETRY REGRESSION
            '==================================================

            'ToolShapes.Geometry2D.TestPointContainment()
            'ToolShapes.Geometry2D.TestProfileContainment()

            'PartGeometryBuilder.TestProfileSignedArea()
            'PartGeometryBuilder.TestProfileBounds()
            'PartGeometryBuilder.TestContainmentPath()
            'PartGeometryBuilder.TestReliableProfileBounds()
            'PartGeometryBuilder.TestConservativeBoundsPath()
            'PartGeometryBuilder.TestGeoProfileClassification()
            'PartGeometryBuilder.TestRejectedClosedProfileCapture()
            'PartGeometryBuilder.TestBranchedGeometry()
            'PartGeometryBuilder.TestProfileDirection()

            'ToolShapes.Geometry2D.TestDirectedArcSweep()
            'ToolShapes.Geometry2D.TestArcProperties()
            'ToolShapes.Geometry2D.TestArcAngularMembership()
            'ToolShapes.ConvexHullGeometry.TestArcParameterization()

            PartGeometryBuilder.TestGeoProfilePathConversion()

            '==================================================
            ' END GROUP 1 REGRESSION
            '==================================================

            EnableDoubleBuffering(pnlPicmodeler)

            _cadEntities = New List(Of CadEntity)
            _visibleEntities = New List(Of CadEntity)

            _uiInitialized = True
            _sceneReady = False   ' Nothing loaded yet

            '-----------------------------
            ' 1. Load all core JSON data
            '-----------------------------
            'LoadJsonData()
            AppData.LoadAllJson()

            '-----------------------------
            ' 2. Optional: Validate data
            '-----------------------------
            ValidationService.ValidateAllData()


            '-----------------------------
            ' 3. AppState is now ready
            '    No central combo boxes here
            '-----------------------------
            panelWidth = pnlPicmodeler.Width
            panelHeight = pnlPicmodeler.Height

            statusDate.Caption = "Date: " & Now.ToString("MMMM dd, yyyy")
            statusTime.Caption = "Time: " & Now.ToString("hh:mm tt")

            Dim savedMaterialColor As Integer = CInt(RegGetString("Preferences\ViewOptions", "MaterialColor", _materialDisplayColor.ToArgb()))

            _materialDisplayColor = System.Drawing.Color.FromArgb(savedMaterialColor)
            bbiMaterialColor.EditValue = _materialDisplayColor
            ConfigurationManagerForm.MaterialDisplayColor = _materialDisplayColor


            Logging.Log("AppState loaded successfully.")

            ' frmStartUp.ShowDialog(Me)


        Catch ex As Exception
            MessageBox.Show($"Error loading application data: {ex.Message}", "Startup Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Logging.Log($"Startup error: {ex.ToString()}")
        End Try

    End Sub

    Private Sub bbConfigMan_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbConfigMan.ItemClick
        ConfigurationManagerForm.MaterialDisplayColor = _materialDisplayColor
        ConfigurationManagerForm.Show(Me)
    End Sub
    Private Sub iOpen_ItemClick(
    sender As Object,
    e As ItemClickEventArgs
) Handles iOpen.ItemClick

        Dim previousJob As Object = CurrentProductionJob

        Try

            FileOpen()

        Finally

            If Not Object.ReferenceEquals(
            previousJob, CurrentProductionJob) Then

                ' Clear the measurement from the previous model.
                ClearMeasurement()

                HandleClearCurrentWorkZoneRequested()

                InvalidateModelEditHistory()

            End If

        End Try

    End Sub



    Private Sub frmMain_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        Me.Dispose()

    End Sub

    Private Sub frmMain_FormClosed(sender As Object, e As FormClosedEventArgs) Handles Me.FormClosed
        End
    End Sub


    Private Class ComboBoxItem
        Public Property Text As String
        Public Property Value As Integer

        Public Sub New(t As String, v As Integer)
            Text = t
            Value = v
        End Sub

        Public Overrides Function ToString() As String
            Return Text
        End Function
    End Class

    Private Sub btmHeatTransfer_ItemClick(sender As Object, e As ItemClickEventArgs) Handles btmHeatTransfer.ItemClick
        Dim mdbFile = "C:\1wittlockeng\Customers\Greg King\BoundingBoxNest\CMDB-Global.mdb"
        Dim tableName = "Tool Crib"
        Dim outputFolder = "C:\_Gary\AI\FabV25Test\Data"
        'Dim attributeTypes As List(Of ToolAttributeType)
        Dim attributeTypes As List(Of ToolAttributeType) = LoadTableWrapped(Of ToolAttributeType)("ToolAttributeTypes.json")

        ConvertToolCribTableToJson(mdbFile, tableName, outputFolder, attributeTypes)
    End Sub
    Public Sub ConvertToolCribTableToJson(mdbFile As String, tableName As String, outputFolder As String, attributeTypes As List(Of ToolAttributeType))
        ' Build the connection string for Access MDB
        Dim connStr As String = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={mdbFile};"
        Using conn As New OleDbConnection(connStr)
            conn.Open()

            ' Load the table into a DataTable
            Dim dt As New DataTable()
            Using cmd As New OleDbCommand($"SELECT * FROM [{tableName}]", conn)
                Using adapter As New OleDbDataAdapter(cmd)
                    adapter.Fill(dt)
                End Using
            End Using

            ' Prepare Tools
            Dim toolCribList As New List(Of Tool)()

            For Each row As DataRow In dt.Rows
                Dim attributes As New Dictionary(Of String, Object)()

                ' Populate attributes based on ToolAttributeType mapping
                For Each attrType In attributeTypes
                    Dim columnName = attrType.Description.Trim() ' Column name in MDB
                    Dim keyName = attrType.Field.Trim()          ' Dictionary key

                    If dt.Columns.Contains(columnName) Then
                        Dim value = row(columnName)
                        If value Is DBNull.Value Then value = Nothing
                        attributes(keyName) = value
                    Else
                        attributes(keyName) = Nothing
                    End If
                Next

                ' Create Tool
                Dim tool As New Tool With {
                    .ID = CInt(row("ID")),
                    .Description = row("Description").ToString(),
                    .TypeID = CInt(row("Type ID")),
                    .Attributes = attributes
                }

                toolCribList.Add(tool)
            Next

            ' Ensure output folder exists
            If Not Directory.Exists(outputFolder) Then Directory.CreateDirectory(outputFolder)

            ' Write JSON
            Dim savePath = Path.Combine(outputFolder, "ToolCrib.json")
            Dim json = JsonConvert.SerializeObject(toolCribList, Formatting.Indented)
            File.WriteAllText(savePath, json)
        End Using
    End Sub


    Private Sub ResetModelView()

        If _modelBounds.IsEmpty Then Return

        Dim panelSize = pnlPicmodeler.Size   'pnlPicmodelerPanel.ClientSize
        If panelSize.Width = 0 OrElse panelSize.Height = 0 Then Return

        Dim scaleX = panelSize.Width / _modelBounds.Width
        Dim scaleY = panelSize.Height / _modelBounds.Height

        _scale = CSng(Math.Min(scaleX, scaleY) * 0.9F)

        _offset = New PointF(
            -_modelBounds.Left * _scale + (panelSize.Width - _modelBounds.Width * _scale) / 2,
            -_modelBounds.Top * _scale + (panelSize.Height - _modelBounds.Height * _scale) / 2
        )

    End Sub

    Private Sub pnlPicModeler_Paint(sender As Object, e As PaintEventArgs) Handles pnlPicmodeler.Paint

        ' UI not ready yet (very early startup)
        If Not _uiInitialized Then Return

        '    Debug.WriteLine(
        '"PAINT: DoPrepareUI=" & _DoPrepareUI.ToString() &
        '" Scale=" & myTransform.Scale.ToString() &
        '" OffsetX=" & myTransform.OffsetX.ToString() &
        '" OffsetY=" & myTransform.OffsetY.ToString())

        '' Scene not loaded yet → draw empty workspace
        'If Not _sceneReady OrElse CurrentJob Is Nothing Then
        '    DrawEmptyWorkspace(e.Graphics)
        '    Return
        'End If

        ' --------------------------------------------
        ' 1) First-time preparation
        ' --------------------------------------------


        ' --------------------------------------------
        ' 2) Ensure essential objects exist
        ' --------------------------------------------
        If Not _DoDrawUI OrElse CurrentJob Is Nothing Then
            ' Nothing to draw yet
            e.Graphics.Clear(System.Drawing.Color.Black)
            Return
        End If

        ' --------------------------------------------
        ' 3) Draw base scene
        ' --------------------------------------------
        RenderScene(e.Graphics) ' Draw sheets, workzones, clamps, entities, etc.


        ' --------------------------------------------
        ' 4) Draw overlays in proper order
        ' --------------------------------------------
        DrawOverlay(e.Graphics)

        ' White assignment confirmation lasts for one repaint.
        If _workZoneAssignFlash.Count > 0 Then
            _workZoneAssignFlash.Clear()
        End If

    End Sub



    ' Central overlay routine
    Private Sub DrawOverlay(g As Graphics)
        'Debug.WriteLine("DRAW OVERLAY CALLED")

        ' --------------------------
        ' 1) Hot-Dot
        ' --------------------------
        If _activeSnap.HasValue AndAlso _hotSpotEnabled Then
            DrawSnapIndicator(g, _activeSnap.Value)
        End If

        ' --------------------------
        ' 2) Measurement line + tooltip
        ' --------------------------
        If _measureVisible Then

            DrawMeasureLine(
        _measureStartWorld,
        _measureEndWorld,
        g)

            DrawOverlayText(
        g,
        _measureTooltip,
        WorldToScreen(
            _measureEndWorld.X,
            _measureEndWorld.Y,
            myTransform,
            pnlPicmodeler.Height))

        End If

        ' --------------------------
        ' 3) ViewWindow rubber-band
        ' --------------------------
        If _windowSelecting Then
            DrawRubberBand(_windowStart, _windowEnd, g)
        End If

        ' 4) Hover direction arrow
        ' --------------------------
        DrawHoverLineArrow(g)

        ' --------------------------
        ' 5) Trim / Extend preview
        ' --------------------------
        DrawTrimExtendPreview(g)

        ' --------------------------
        ' 6) Split preview
        ' --------------------------
        DrawSplitPreview(g)

        ' --------------------------
        ' 7) Fillet preview
        ' --------------------------
        DrawFilletPreview(g)

        DrawChainUnchainPreview(g)

    End Sub
    Private Sub DrawTrimExtendPreview(g As Graphics)

        If Not IsTrimExtendOperationActive() Then Return

        If Not _trimExtendForm.ShowSolutions Then Return

        If Not _trimExtendForm.HasBothEntities Then Return

        ' PartGeo preview.
        Using previewPen As New Pen(Color.Cyan, 2.0F)

            DrawTrimExtendPartLineSolution(g, 1, previewPen)
            DrawTrimExtendPartLineSolution(g, 2, previewPen)

            DrawTrimExtendPartArcSolution(g, 1, previewPen)
            DrawTrimExtendPartArcSolution(g, 2, previewPen)

        End Using

        ' ManufacturingGeo preview.
        Using previewPen As New Pen(Color.Cyan, 2.0F)

            previewPen.DashStyle = Drawing2D.DashStyle.Dash

            DrawTrimExtendManufacturingLineSolution(g, 1, previewPen)
            DrawTrimExtendManufacturingLineSolution(g, 2, previewPen)

            DrawTrimExtendManufacturingArcSolution(g, 1, previewPen)
            DrawTrimExtendManufacturingArcSolution(g, 2, previewPen)

        End Using

    End Sub

    Private Sub DrawSplitSelectedGeometry(
    g As Graphics,
    entitySlot As Integer,
    highlightColor As Color)

        If Not IsSplitOperationActive() Then Return

        If Not _splitForm.IsSelectedEntityStillValid(
        entitySlot) Then Return

        Dim partEntity As GeoEntity = Nothing
        Dim manufacturingContour As ContourFeature = Nothing
        Dim segmentIndex As Integer = -1

        If Not _splitForm.TryGetSelectedEntity(
        entitySlot,
        partEntity,
        manufacturingContour,
        segmentIndex) Then Return

        Dim originalGeometry As (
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
        IsClockwise As Boolean)

        If Not _splitForm.TryGetOriginalGeometry(
        entitySlot,
        originalGeometry) Then Return

        Using highlightPen As New Pen(highlightColor, 2.0F)

            If manufacturingContour IsNot Nothing Then

                highlightPen.DashStyle =
                Drawing2D.DashStyle.Dash

            End If

            Select Case originalGeometry.GeometryType

                Case "Line"

                    DrawTrimExtendPreviewLine(
                    g,
                    originalGeometry.StartX,
                    originalGeometry.StartY,
                    originalGeometry.EndX,
                    originalGeometry.EndY,
                    highlightPen)

                Case "Arc"

                    DrawTrimExtendPreviewArc(
                    g,
                    originalGeometry.CenterX,
                    originalGeometry.CenterY,
                    originalGeometry.Radius,
                    originalGeometry.StartAngle,
                    originalGeometry.EndAngle,
                    originalGeometry.IsClockwise,
                    highlightPen)

                Case "Circle"

                    Dim endAngle As Double =
                    If(originalGeometry.IsClockwise,
                       -2.0R * Math.PI,
                       2.0R * Math.PI)

                    DrawTrimExtendPreviewArc(
                    g,
                    originalGeometry.CenterX,
                    originalGeometry.CenterY,
                    originalGeometry.Radius,
                    0.0R,
                    endAngle,
                    originalGeometry.IsClockwise,
                    highlightPen)

            End Select

        End Using

    End Sub

    Private Sub DrawFilletSelectedPartGeometry(
    g As Graphics,
    entity As GeoEntity,
    highlightPen As Pen)

        If entity Is Nothing Then Return

        If TypeOf entity Is GeoLine Then

            Dim line As GeoLine = DirectCast(entity, GeoLine)

            If line.StartPoint Is Nothing OrElse
            line.EndPoint Is Nothing Then Return

            DrawTrimExtendPreviewLine(
            g,
            line.StartPoint.X,
            line.StartPoint.Y,
            line.EndPoint.X,
            line.EndPoint.Y,
            highlightPen)

        ElseIf TypeOf entity Is GeoArc Then

            Dim arc As GeoArc = DirectCast(entity, GeoArc)

            If arc.Center Is Nothing Then Return

            Const radiansPerDegree As Double = Math.PI / 180.0R

            DrawTrimExtendPreviewArc(
            g,
            arc.Center.X,
            arc.Center.Y,
            arc.Radius,
            arc.StartAngle * radiansPerDegree,
            arc.EndAngle * radiansPerDegree,
            arc.IsClockwise,
            highlightPen)

        End If

    End Sub

    Private Sub DrawFilletSelectedManufacturingGeometry(
    g As Graphics,
    contour As ContourFeature,
    segmentIndex As Integer,
    highlightPen As Pen)

        If contour Is Nothing OrElse
        contour.Path Is Nothing Then Return

        If segmentIndex < 0 OrElse
        segmentIndex >= contour.Path.Segments.Count Then Return

        Dim segment As IPathSegment =
        contour.Path.Segments(segmentIndex)

        If TypeOf segment Is LineSegment2D Then

            Dim line As LineSegment2D =
            DirectCast(segment, LineSegment2D)

            DrawTrimExtendPreviewLine(
            g,
            line.StartPoint.X,
            line.StartPoint.Y,
            line.EndPoint.X,
            line.EndPoint.Y,
            highlightPen)

        ElseIf TypeOf segment Is ArcSegment2D Then

            Dim arc As ArcSegment2D =
            DirectCast(segment, ArcSegment2D)

            DrawTrimExtendPreviewArc(
            g,
            arc.CenterD.X,
            arc.CenterD.Y,
            arc.Radius,
            arc.StartAngle,
            arc.EndAngle,
            arc.IsClockwise,
            highlightPen)

        End If

    End Sub
    Private Function TryGetPartFilletConnectionTolerance(
    ByRef connectionTolerance As Double
) As Boolean

        connectionTolerance = 0.0R

        If CurrentProductionJob Is Nothing OrElse
       AppData.LayerSetups Is Nothing Then Return False

        Dim layerSetup As AppData.layersetup =
        AppData.LayerSetups.FirstOrDefault(
            Function(ls) ls IsNot Nothing AndAlso
                ls.ID = CurrentProductionJob.LayerSetupID)

        If layerSetup Is Nothing Then Return False

        connectionTolerance = layerSetup.GapTolerance

        Return Not Double.IsNaN(connectionTolerance) AndAlso
           Not Double.IsInfinity(connectionTolerance) AndAlso
           connectionTolerance >= 0.0R

    End Function


    Private Function TryPrepareCurrentFillet(
        ByRef firstReplacement As IPathSegment,
        ByRef secondReplacement As IPathSegment,
        ByRef filletSegment As ArcSegment2D
    ) As Boolean

        firstReplacement = Nothing
        secondReplacement = Nothing
        filletSegment = Nothing

        If _modelEditHistory.IsBusy Then Return False

        If _filletForm Is Nothing OrElse
            _filletForm.IsDisposed Then Return False

        If Not _filletForm.HasBothEntities OrElse
            Not _filletForm.HasBothPickPoints OrElse
            Not _filletForm.HasValidRadius Then Return False

        Dim connectionTolerance As Double

        If Not TryGetPartFilletConnectionTolerance(
            connectionTolerance) Then Return False

        Dim sheet As JobSheet =
            GetCurrentJobSheet()

        If sheet Is Nothing Then Return False

        '====================================================
        ' PART GEOMETRY
        '====================================================

        If _filletForm.FirstPartEntity IsNot Nothing AndAlso
            _filletForm.SecondPartEntity IsNot Nothing Then

            Return modEdit.TryPreparePartFilletForModel(
                sheet,
                _filletForm.FirstPartEntity,
                _filletForm.FirstPickPoint.Value,
                _filletForm.SecondPartEntity,
                _filletForm.SecondPickPoint.Value,
                _filletForm.FilletRadius,
                connectionTolerance,
                firstReplacement,
                secondReplacement,
                filletSegment)

        End If

        '====================================================
        ' MANUFACTURING GEOMETRY
        '====================================================

        If _filletForm.FirstManufacturingContour IsNot Nothing AndAlso
            _filletForm.SecondManufacturingContour IsNot Nothing Then

            Return modEdit.TryPrepareManufacturingFilletForModel(
                sheet,
                _filletForm.FirstManufacturingContour,
                _filletForm.FirstSegmentIndex,
                _filletForm.FirstPickPoint.Value,
                _filletForm.SecondManufacturingContour,
                _filletForm.SecondSegmentIndex,
                _filletForm.SecondPickPoint.Value,
                _filletForm.FilletRadius,
                connectionTolerance,
                firstReplacement,
                secondReplacement,
                filletSegment)

        End If

        ' Mixed PartGeo / ManufacturingGeo Fillet
        ' is not permitted.

        Return False

    End Function
    Private Sub DrawPreparedFilletSegment(
    g As Graphics,
    segment As IPathSegment,
    previewPen As Pen)

        If segment Is Nothing Then Return

        '==================================================
        ' Line preview.
        '==================================================

        If TypeOf segment Is LineSegment2D Then

            Dim line As LineSegment2D =
            DirectCast(segment, LineSegment2D)

            DrawTrimExtendPreviewLine(
            g,
            line.StartPointD.X,
            line.StartPointD.Y,
            line.EndPointD.X,
            line.EndPointD.Y,
            previewPen)

            Return

        End If

        '==================================================
        ' Arc preview.
        '==================================================

        If TypeOf segment Is ArcSegment2D Then

            Dim arc As ArcSegment2D =
            DirectCast(segment, ArcSegment2D)

            DrawTrimExtendPreviewArc(
            g,
            arc.CenterD.X,
            arc.CenterD.Y,
            arc.Radius,
            arc.StartAngle,
            arc.EndAngle,
            arc.IsClockwise,
            previewPen)

        End If

    End Sub


    Private Sub DrawFilletPreview(g As Graphics)

        If Not IsFilletOperationActive() Then Return

        '==================================================
        ' Preserve existing original entity highlighting.
        '
        ' First entity  = Cyan.
        ' Second entity = Yellow.
        '==================================================

        Using firstPen As New Pen(Color.Cyan, 2.0F),
          secondPen As New Pen(Color.Yellow, 2.0F)

            If _filletForm.HasFirstEntity Then

                If _filletForm.FirstPartEntity IsNot Nothing Then

                    DrawFilletSelectedPartGeometry(
                    g,
                    _filletForm.FirstPartEntity,
                    firstPen)

                ElseIf _filletForm.FirstManufacturingContour _
                IsNot Nothing Then

                    DrawFilletSelectedManufacturingGeometry(
                    g,
                    _filletForm.FirstManufacturingContour,
                    _filletForm.FirstSegmentIndex,
                    firstPen)

                End If

            End If

            If _filletForm.HasSecondEntity Then

                If _filletForm.SecondPartEntity IsNot Nothing Then

                    DrawFilletSelectedPartGeometry(
                    g,
                    _filletForm.SecondPartEntity,
                    secondPen)

                ElseIf _filletForm.SecondManufacturingContour _
                IsNot Nothing Then

                    DrawFilletSelectedManufacturingGeometry(
                    g,
                    _filletForm.SecondManufacturingContour,
                    _filletForm.SecondSegmentIndex,
                    secondPen)

                End If

            End If

        End Using

        '==================================================
        ' Selection highlighting remains visible when
        ' the proposed geometry preview is disabled.
        '==================================================

        If Not _filletForm.ShowPreview Then Return

        '==================================================
        ' Prepare the current PartGeo Fillet solution.
        '==================================================

        Dim firstReplacement As IPathSegment = Nothing
        Dim secondReplacement As IPathSegment = Nothing

        Dim filletSegment As ArcSegment2D = Nothing

        If Not TryPrepareCurrentFillet(
        firstReplacement,
        secondReplacement,
        filletSegment) Then Return

        '==================================================
        ' Draw proposed replacement geometry.
        '
        ' Dashed green = retained replacement geometry.
        ' Solid green = newly constructed Fillet arc.
        '==================================================

        Using replacementPen As New Pen(Color.Lime, 2.0F),
          filletPen As New Pen(Color.Lime, 2.5F)

            replacementPen.DashStyle =
            Drawing2D.DashStyle.Dash

            DrawPreparedFilletSegment(
            g,
            firstReplacement,
            replacementPen)

            DrawPreparedFilletSegment(
            g,
            secondReplacement,
            replacementPen)

            DrawPreparedFilletSegment(
            g,
            filletSegment,
            filletPen)

        End Using

    End Sub

    Private Sub DrawSplitLocationMarkers(g As Graphics)

        If Not IsSplitOperationActive() Then Return

        If Not _splitForm.IsSelectedEntityStillValid(1) Then Return

        Dim splitLocations = _splitForm.GetSplitLocations()

        If splitLocations.Count = 0 Then Return

        Using markerPen As New Pen(
    _splitForm.MarkerPreviewColor, 1.5F)

            Const markerRadius As Single = 5.0F
            Const crosshairRadius As Single = 8.0F

            For Each splitLocation As (X As Double, Y As Double) In splitLocations

                Dim screenPoint As PointF =
        WorldToScreen(
            splitLocation.X,
            splitLocation.Y,
            myTransform,
            pnlPicmodeler.ClientSize.Height)

                ' Draw the marker circle.
                g.DrawEllipse(
                markerPen,
                screenPoint.X - markerRadius,
                screenPoint.Y - markerRadius,
                markerRadius * 2.0F,
                markerRadius * 2.0F)

                ' Draw the horizontal crosshair.
                g.DrawLine(
                markerPen,
                screenPoint.X - crosshairRadius,
                screenPoint.Y,
                screenPoint.X + crosshairRadius,
                screenPoint.Y)

                ' Draw the vertical crosshair.
                g.DrawLine(
                markerPen,
                screenPoint.X,
                screenPoint.Y - crosshairRadius,
                screenPoint.X,
                screenPoint.Y + crosshairRadius)

            Next

        End Using

    End Sub

    Private Sub DrawSplitPreview(g As Graphics)

        If Not IsSplitOperationActive() Then Return

        DrawSplitSelectedGeometry(g, 1, _splitForm.TargetPreviewColor)
        DrawSplitSelectedGeometry(g, 2, _splitForm.IntersectorPreviewColor)

        ' Validate the target before displaying split markers.
        If Not _splitForm.IsSelectedEntityStillValid(1) Then Return

        ' If an intersector has been captured, it must
        ' remain valid before displaying split markers.
        Dim partEntity As GeoEntity = Nothing
        Dim manufacturingContour As ContourFeature = Nothing
        Dim segmentIndex As Integer = -1

        If _splitForm.TryGetSelectedEntity(
        2,
        partEntity,
        manufacturingContour,
        segmentIndex) Then

            If Not _splitForm.IsSelectedEntityStillValid(2) Then Return

        End If

        ' Draw the calculated split locations.
        DrawSplitLocationMarkers(g)

    End Sub


    Private Sub DrawTrimExtendPreviewLine(
    g As Graphics,
    startX As Double,
    startY As Double,
    endX As Double,
    endY As Double,
    previewPen As Pen)

        Dim screenStart As PointF =
        WorldToScreen(
            startX,
            startY,
            myTransform,
            pnlPicmodeler.ClientSize.Height)

        Dim screenEnd As PointF =
        WorldToScreen(
            endX,
            endY,
            myTransform,
            pnlPicmodeler.ClientSize.Height)

        g.DrawLine(previewPen, screenStart, screenEnd)

    End Sub
    Private Sub DrawTrimExtendPreviewArc(
    g As Graphics,
    centerX As Double,
    centerY As Double,
    radius As Double,
    startAngle As Double,
    endAngle As Double,
    isClockwise As Boolean,
    previewPen As Pen)

        DrawArcCenterline(
        g,
        centerX,
        centerY,
        radius,
        startAngle,
        endAngle,
        isClockwise,
        myTransform,
        pnlPicmodeler.ClientSize.Height,
        previewPen)

    End Sub

    Private Sub DrawArcCenterline(
    g As Graphics,
    centerX As Double,
    centerY As Double,
    radius As Double,
    startAngle As Double,
    endAngle As Double,
    isClockwise As Boolean,
    vt As ViewTransform,
    panelHeight As Integer,
    arcPen As Pen)

        If radius <= 0.0R Then Return

        Dim sweep As Double =
        ToolShapes.Geometry2D.GetDirectedArcSweep(
            startAngle,
            endAngle,
            isClockwise)

        If Double.IsNaN(sweep) OrElse
       Double.IsInfinity(sweep) OrElse
       sweep <= 0.0R Then Return

        Dim centerScreen As PointF =
        WorldToScreen(
            centerX,
            centerY,
            vt,
            panelHeight)

        Dim r As Single =
        CSng(radius * vt.Scale)

        If r <= 0.0F Then Return

        Dim p1 As New PointF(
        centerScreen.X - r,
        centerScreen.Y - r)

        Dim p2 As New PointF(
        centerScreen.X + r,
        centerScreen.Y + r)

        Dim rect As RectangleF =
        HelperFunctions.RectFromPoints(p1, p2)

        Dim screenStartAngle As Single =
        CSng(-startAngle * 180.0R / Math.PI)

        Dim screenSweepAngle As Single =
        CSng(sweep * 180.0R / Math.PI)

        If Not isClockwise Then
            screenSweepAngle = -screenSweepAngle
        End If

        g.DrawArc(
        arcPen,
        rect,
        screenStartAngle,
        screenSweepAngle)

    End Sub

    Private Sub DrawTrimExtendPartArcSolution(
    g As Graphics,
    entitySlot As Integer,
    previewPen As Pen)

        Dim partEntity As GeoEntity = Nothing
        Dim manufacturingContour As ContourFeature = Nothing
        Dim segmentIndex As Integer = -1

        If Not _trimExtendForm.TryGetSelectedEntity(
        entitySlot,
        partEntity,
        manufacturingContour,
        segmentIndex) Then Return

        If Not TypeOf partEntity Is GeoArc Then Return

        Dim originalGeometry As (
        IsArc As Boolean,
        StartX As Double,
        StartY As Double,
        EndX As Double,
        EndY As Double,
        CenterX As Double,
        CenterY As Double,
        Radius As Double,
        StartAngle As Double,
        EndAngle As Double,
        IsClockwise As Boolean)

        If Not _trimExtendForm.TryGetOriginalGeometry(
        entitySlot, originalGeometry) Then Return

        Dim solution As (
        MoveStart As Boolean?,
        TargetX As Double,
        TargetY As Double)

        If Not _trimExtendForm.TryGetCurrentSolution(
        entitySlot, solution) Then Return

        Dim startAngle As Double = originalGeometry.StartAngle
        Dim endAngle As Double = originalGeometry.EndAngle

        If solution.MoveStart.HasValue Then

            Dim proposedAngle As Double

            If Not ToolShapes.Geometry2D.TryGetTrimExtendArcEndpointAngle(
            originalGeometry.CenterX,
            originalGeometry.CenterY,
            originalGeometry.Radius,
            originalGeometry.StartAngle,
            originalGeometry.EndAngle,
            originalGeometry.IsClockwise,
            solution.TargetX,
            solution.TargetY,
            solution.MoveStart.Value,
            proposedAngle) Then Return

            If solution.MoveStart.Value Then

                startAngle = proposedAngle

            Else

                endAngle = proposedAngle

            End If

        End If

        DrawTrimExtendPreviewArc(
        g,
        originalGeometry.CenterX,
        originalGeometry.CenterY,
        originalGeometry.Radius,
        startAngle,
        endAngle,
        originalGeometry.IsClockwise,
        previewPen)

    End Sub

    Private Sub DrawTrimExtendManufacturingArcSolution(
    g As Graphics,
    entitySlot As Integer,
    previewPen As Pen)

        Dim partEntity As GeoEntity = Nothing
        Dim manufacturingContour As ContourFeature = Nothing
        Dim segmentIndex As Integer = -1

        If Not _trimExtendForm.TryGetSelectedEntity(
        entitySlot,
        partEntity,
        manufacturingContour,
        segmentIndex) Then Return

        If manufacturingContour Is Nothing Then Return

        If segmentIndex < 0 Then Return

        Dim originalGeometry As (
        IsArc As Boolean,
        StartX As Double,
        StartY As Double,
        EndX As Double,
        EndY As Double,
        CenterX As Double,
        CenterY As Double,
        Radius As Double,
        StartAngle As Double,
        EndAngle As Double,
        IsClockwise As Boolean)

        If Not _trimExtendForm.TryGetOriginalGeometry(
        entitySlot, originalGeometry) Then Return

        If Not originalGeometry.IsArc Then Return

        Dim solution As (
        MoveStart As Boolean?,
        TargetX As Double,
        TargetY As Double)

        If Not _trimExtendForm.TryGetCurrentSolution(
        entitySlot, solution) Then Return

        Dim startAngle As Double = originalGeometry.StartAngle
        Dim endAngle As Double = originalGeometry.EndAngle

        If solution.MoveStart.HasValue Then

            Dim proposedAngle As Double

            If Not ToolShapes.Geometry2D.TryGetTrimExtendArcEndpointAngle(
            originalGeometry.CenterX,
            originalGeometry.CenterY,
            originalGeometry.Radius,
            originalGeometry.StartAngle,
            originalGeometry.EndAngle,
            originalGeometry.IsClockwise,
            solution.TargetX,
            solution.TargetY,
            solution.MoveStart.Value,
            proposedAngle) Then Return

            If solution.MoveStart.Value Then

                startAngle = proposedAngle

            Else

                endAngle = proposedAngle

            End If

        End If

        DrawTrimExtendPreviewArc(
        g,
        originalGeometry.CenterX,
        originalGeometry.CenterY,
        originalGeometry.Radius,
        startAngle,
        endAngle,
        originalGeometry.IsClockwise,
        previewPen)

        Dim tool As Tool = Nothing
        Dim shape As ToolShape = Nothing

        If Not ToolShapeResolver.TryResolve(
            manufacturingContour.ToolSetupMemberID,
            tool,
            shape) Then Return

        Dim toolMember = AppData.ToolSetupMembers.
            FirstOrDefault(
                Function(m) m.ID =
                    manufacturingContour.ToolSetupMemberID)

        If toolMember Is Nothing Then Return

        Dim indexAngle As Double =
            If(manufacturingContour.ToolIndexAngle.HasValue,
               manufacturingContour.ToolIndexAngle.Value,
               toolMember.IndexAngle)

        ' Calculate the proposed arc starting point.
        Dim startX As Double =
            originalGeometry.CenterX +
            originalGeometry.Radius * Math.Cos(startAngle)

        Dim startY As Double =
            originalGeometry.CenterY +
            originalGeometry.Radius * Math.Sin(startAngle)

        Using toolPen As New Pen(
            previewPen.Color,
            previewPen.Width)

            toolPen.DashStyle = Drawing2D.DashStyle.Solid

            DrawToolCuttingProfile(
                g,
                shape,
                startX,
                startY,
                indexAngle,
                myTransform,
                pnlPicmodeler.ClientSize.Height,
                toolPen)

        End Using

    End Sub

    Private Sub DrawTrimExtendPartLineSolution(
    g As Graphics,
    entitySlot As Integer,
    previewPen As Pen)

        Dim partEntity As GeoEntity = Nothing
        Dim manufacturingContour As ContourFeature = Nothing
        Dim segmentIndex As Integer = -1

        If Not _trimExtendForm.TryGetSelectedEntity(
        entitySlot,
        partEntity,
        manufacturingContour,
        segmentIndex) Then Return

        If Not TypeOf partEntity Is GeoLine Then Return

        Dim originalGeometry As (
        IsArc As Boolean,
        StartX As Double,
        StartY As Double,
        EndX As Double,
        EndY As Double,
        CenterX As Double,
        CenterY As Double,
        Radius As Double,
        StartAngle As Double,
        EndAngle As Double,
        IsClockwise As Boolean)

        If Not _trimExtendForm.TryGetOriginalGeometry(
        entitySlot, originalGeometry) Then Return

        Dim solution As (
        MoveStart As Boolean?,
        TargetX As Double,
        TargetY As Double)

        If Not _trimExtendForm.TryGetCurrentSolution(
        entitySlot, solution) Then Return

        '' Unchanged solution requires no preview.
        'If Not solution.MoveStart.HasValue Then Return

        Dim startX As Double = originalGeometry.StartX
        Dim startY As Double = originalGeometry.StartY
        Dim endX As Double = originalGeometry.EndX
        Dim endY As Double = originalGeometry.EndY

        If solution.MoveStart.HasValue Then

            If solution.MoveStart.Value Then

                startX = solution.TargetX
                startY = solution.TargetY

            Else

                endX = solution.TargetX
                endY = solution.TargetY

            End If

        End If

        DrawTrimExtendPreviewLine(
        g,
        startX,
        startY,
        endX,
        endY,
        previewPen)

    End Sub

    Private Sub DrawTrimExtendManufacturingLineSolution(
    g As Graphics,
    entitySlot As Integer,
    previewPen As Pen)

        Dim partEntity As GeoEntity = Nothing
        Dim manufacturingContour As ContourFeature = Nothing
        Dim segmentIndex As Integer = -1

        If Not _trimExtendForm.TryGetSelectedEntity(
        entitySlot,
        partEntity,
        manufacturingContour,
        segmentIndex) Then Return

        If manufacturingContour Is Nothing Then Return

        If segmentIndex < 0 Then Return

        Dim originalGeometry As (
        IsArc As Boolean,
        StartX As Double,
        StartY As Double,
        EndX As Double,
        EndY As Double,
        CenterX As Double,
        CenterY As Double,
        Radius As Double,
        StartAngle As Double,
        EndAngle As Double,
        IsClockwise As Boolean)

        If Not _trimExtendForm.TryGetOriginalGeometry(
        entitySlot, originalGeometry) Then Return

        If originalGeometry.IsArc Then Return

        Dim solution As (
        MoveStart As Boolean?,
        TargetX As Double,
        TargetY As Double)

        If Not _trimExtendForm.TryGetCurrentSolution(
        entitySlot, solution) Then Return

        Dim startX As Double = originalGeometry.StartX
        Dim startY As Double = originalGeometry.StartY
        Dim endX As Double = originalGeometry.EndX
        Dim endY As Double = originalGeometry.EndY

        If solution.MoveStart.HasValue Then

            If solution.MoveStart.Value Then

                startX = solution.TargetX
                startY = solution.TargetY

            Else

                endX = solution.TargetX
                endY = solution.TargetY

            End If

        End If

        DrawTrimExtendPreviewLine(
        g,
        startX,
        startY,
        endX,
        endY,
        previewPen)

        ' Resolve the existing manufacturing tool.
        Dim tool As Tool = Nothing
        Dim shape As ToolShape = Nothing

        If Not ToolShapeResolver.TryResolve(
            manufacturingContour.ToolSetupMemberID,
            tool,
            shape) Then Return

        Dim toolMember = AppData.ToolSetupMembers.
            FirstOrDefault(
                Function(m) m.ID =
                    manufacturingContour.ToolSetupMemberID)

        If toolMember Is Nothing Then Return

        Dim indexAngle As Double =
            If(manufacturingContour.ToolIndexAngle.HasValue,
               manufacturingContour.ToolIndexAngle.Value,
               toolMember.IndexAngle)

        Dim startPoint As New PointF(
            CSng(startX),
            CSng(startY))

        Dim endPoint As New PointF(
            CSng(endX),
            CSng(endY))

        ' Draw the proposed physical punch outlines.
        Using toolPen As New Pen(
            previewPen.Color,
            previewPen.Width)

            toolPen.DashStyle = Drawing2D.DashStyle.Solid

            DrawManufacturingLinePunchOutlines(
                g,
                manufacturingContour,
                shape,
                indexAngle,
                startPoint,
                endPoint,
                myTransform,
                pnlPicmodeler.ClientSize.Height,
                toolPen)

        End Using

    End Sub


    ''' <summary>
    ''' Draw a simple overlay text with background for readability.
    ''' </summary>
    Private Sub DrawOverlayText(text As String, screenPt As PointF, g As Graphics)
        Using brushBack As New SolidBrush(System.Drawing.Color.FromArgb(160, System.Drawing.Color.Black))
            Using brushText As New SolidBrush(System.Drawing.Color.White)
                Using fnt As New Font("Segoe UI", 9, FontStyle.Regular)
                    Dim size As SizeF = g.MeasureString(text, fnt)
                    Dim rect As New RectangleF(screenPt.X + 5, screenPt.Y - size.Height / 2, size.Width + 4, size.Height + 2)
                    g.FillRectangle(brushBack, rect)
                    g.DrawString(text, fnt, brushText, rect.X + 2, rect.Y + 1)
                End Using
            End Using
        End Using
    End Sub

    Private Sub RenderScene(g As Graphics)

        If CurrentJob Is Nothing Then Exit Sub

        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
        g.Clear(System.Drawing.Color.Black)

        ' -------------------------------------------------
        ' 1) BASE SCENE
        ' -------------------------------------------------
        DrawSheetAndWorkzones(g, matLength, matWidth)
        DrawProductionGeometry(g, myTransform, panelHeight)


        ' Draw machine clamps
        ' Draw machine clamps for each WorkZone
        If CurrentJob IsNot Nothing AndAlso
            CurrentJob.WorkZones IsNot Nothing Then

            For i As Integer = 0 To CurrentJob.WorkZones.Count - 1

                Dim wz As WorkZone = CurrentJob.WorkZones(i)

                Dim zoneColor As Color =
                    WorkzoneColors(i Mod WorkzoneColors.Length)

                DrawMachineClamps(g, wz, zoneColor)

            Next

            'For i As Integer = 0 To CurrentJob.WorkZones.Count - 1

            '    Dim wz As WorkZone = CurrentJob.WorkZones(i)

            '    Dim zoneColor As Color = WorkzoneColors(i Mod WorkzoneColors.Length)

            '    DrawMachineClamps(g, wz, zoneColor)

            'Next

        End If

        '' -------------------------------------------------
        '' 2) HOVER HIGHLIGHT (still View-owned for now)
        '' -------------------------------------------------
        ''If _hoverEntity IsNot Nothing Then
        ''    DrawEntityHighlight(g, _hoverEntity)
        ''End If

        '' -------------------------------------------------
        '' 3) SELECTION HIGHLIGHT (SelectionManager-owned)
        '' -------------------------------------------------
        'If _selectionManager.HasSelection Then

        '    Using pen As New Pen(System.Drawing.Color.Yellow, 2.0F)

        '        For Each sel In _selectionManager.Selected

        '            Dim ent As CadEntity = TryCast(sel, CadEntity)
        '            If ent Is Nothing Then Continue For

        '            Select Case ent.GeometryType

        '                Case GeometryTypeEnum.Line

        '                    Dim line As CadLine = TryCast(ent, CadLine)
        '                    If line Is Nothing Then Continue For

        '                    Dim p1 = WorldToScreen(line.StartPoint.X, line.StartPoint.Y, myTransform, panelHeight)
        '                    Dim p2 = WorldToScreen(line.EndPoint.X, line.EndPoint.Y, myTransform, panelHeight)

        '                    g.DrawLine(pen, p1, p2)

        '                Case GeometryTypeEnum.Circle

        '                    Dim circle As CadCircle = TryCast(ent, CadCircle)
        '                    If circle Is Nothing Then Continue For

        '                    Dim center = WorldToScreen(circle.Center.X, circle.Center.Y, myTransform, panelHeight)
        '                    Dim r As Single = CSng(circle.Radius * myTransform.Scale)

        '                    g.DrawEllipse(pen,
        '                              CSng(center.X - r),
        '                              CSng(center.Y - r),
        '                              CSng(r * 2),
        '                              CSng(r * 2))

        '                Case GeometryTypeEnum.Arc

        '                    Dim arc As CadArc = TryCast(ent, CadArc)
        '                    If arc Is Nothing Then Continue For

        '                    Dim center = WorldToScreen(arc.Center.X, arc.Center.Y, myTransform, panelHeight)
        '                    Dim r As Single = CSng(arc.Radius * myTransform.Scale)

        '                    Dim sweep As Single = CSng(arc.EndAngle - arc.StartAngle)

        '                    If sweep < 0 Then
        '                        sweep += 360
        '                    End If

        '                    Dim startAngle As Single = CSng(-arc.StartAngle)
        '                    Dim sweepAngle As Single = CSng(-sweep)

        '                    g.DrawArc(pen,
        '                                    CSng(center.X - r),
        '                                    CSng(center.Y - r),
        '                                    CSng(r * 2),
        '                                    CSng(r * 2),
        '                                    startAngle,
        '                                    sweepAngle)

        '                Case GeometryTypeEnum.Point

        '                    Dim point As CadPoint = TryCast(ent, CadPoint)
        '                    If point Is Nothing Then Continue For

        '                    Dim screenPt As PointF =
        '                        WorldToScreen(
        '                            point.Position.X,
        '                            point.Position.Y,
        '                            myTransform,
        '                            panelHeight)

        '                    Const pointSize As Single = 8.0F

        '                    g.DrawRectangle(
        '                        pen,
        '                        screenPt.X - pointSize / 2.0F,
        '                        screenPt.Y - pointSize / 2.0F,
        '                        pointSize,
        '                        pointSize)

        '            End Select

        '        Next

        '    End Using

        'End If

        ' Select By Window rubber-band
        If _selectWindowActive AndAlso
           _currentTool = "SelectWindow" AndAlso
           _selectWindowStart <> System.Drawing.Point.Empty Then

            DrawRubberBand(
                _selectWindowStart,
                _selectWindowEnd,
                g)

        End If

    End Sub

    Private Sub DrawEntityHighlight(g As Graphics, ent As CadEntity)

        Using pen As New Pen(System.Drawing.Color.Red, 2.0F)
            pen.DashStyle = DashStyle.Dash
            DrawCadEntity(g, ent, pen)
        End Using

    End Sub


    Private Sub DrawEntitySelection(g As Graphics, ent As CadEntity)

        Using pen As New Pen(System.Drawing.Color.LimeGreen, 2.5F)
            DrawCadEntity(g, ent, pen)
        End Using

    End Sub

    Private Sub DrawCadEntity(g As Graphics, ent As CadEntity, pen As Pen)

        Select Case ent.GeometryType

            Case CadEntity.EntityType.Line

                Dim l = DirectCast(ent, CadLine)

                Dim p1 = WorldToScreen(
                l.StartPoint.X,
                l.StartPoint.Y,
                myTransform,
                pnlPicmodeler.Height)

                Dim p2 = WorldToScreen(
                l.EndPoint.X,
                l.EndPoint.Y,
                myTransform,
                pnlPicmodeler.Height)

                g.DrawLine(pen, p1, p2)


            Case CadEntity.EntityType.Circle

                Dim c = DirectCast(ent, CadCircle)

                Dim center = WorldToScreen(
                c.Center.X,
                c.Center.Y,
                myTransform,
                pnlPicmodeler.Height)

                Dim r = CSng(c.Radius * myTransform.Scale)

                g.DrawEllipse(
                pen,
                center.X - r,
                center.Y - r,
                2 * r,
                2 * r)



            Case CadEntity.EntityType.Arc

                Dim a = DirectCast(ent, CadArc)

                Dim center = WorldToScreen(
        a.Center.X,
        a.Center.Y,
        myTransform,
        pnlPicmodeler.Height)

                Dim r = CSng(a.Radius * myTransform.Scale)

                Dim sweep As Single

                ' World-space sweep
                If a.IsClockwise Then

                    sweep = a.StartAngle - a.EndAngle

                    If sweep < 0 Then
                        sweep += 360
                    End If

                Else

                    sweep = a.EndAngle - a.StartAngle

                    If sweep < 0 Then
                        sweep += 360
                    End If

                End If

                Dim startDeg As Single =
        -a.StartAngle

                Dim sweepDeg As Single

                ' World Y+ is up, screen Y+ is down.
                If a.IsClockwise Then
                    sweepDeg = sweep
                Else
                    sweepDeg = -sweep
                End If

                g.DrawArc(
        pen,
        center.X - r,
        center.Y - r,
        2 * r,
        2 * r,
        startDeg,
        sweepDeg)


            Case CadEntity.EntityType.Point

                Dim p = DirectCast(ent, CadPoint)

                Dim screenPt =
                    WorldToScreen(
                        p.Position.X,
                        p.Position.Y,
                        myTransform,
                        pnlPicmodeler.Height)

                Const pointSize As Single = 8.0F

                g.DrawRectangle(
                    pen,
                    screenPt.X - pointSize / 2.0F,
                    screenPt.Y - pointSize / 2.0F,
                    pointSize,
                    pointSize)
        End Select

    End Sub


    Private Sub DrawGeoEntities(
    entities As IEnumerable(Of GeoEntity),
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer,
    Optional overrideColor As Nullable(Of Color) = Nothing)

        If entities Is Nothing Then Return

        Dim layer As Layer


        For Each entity As GeoEntity In entities

            If entity Is Nothing Then Continue For

            layer = TryCast(entity.Association, Layer)

            If layer IsNot Nothing AndAlso Not layer.Visible Then
                Continue For
            End If



            If TypeOf entity Is GeoLine Then

                DrawGeoLine(
                        DirectCast(entity, GeoLine),
                        g,
                        vt,
                        panelHeight,
                        overrideColor)

            ElseIf TypeOf entity Is GeoArc Then

                DrawGeoArc(
        DirectCast(entity, GeoArc),
        g,
        vt,
        panelHeight,
        overrideColor)

            ElseIf TypeOf entity Is GeoCircle Then

                DrawGeoCircle(
        DirectCast(entity, GeoCircle),
        g,
        vt,
        panelHeight,
        overrideColor)

            ElseIf TypeOf entity Is GeoPoint Then

                DrawGeoPoint(
        DirectCast(entity, GeoPoint),
        g,
        vt,
        panelHeight,
        overrideColor)

            End If

        Next

    End Sub

    Private Sub DrawGeoLine(
    l As GeoLine,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer,
    Optional overrideColor As Nullable(Of Color) = Nothing)

        If l Is Nothing OrElse
       l.StartPoint Is Nothing OrElse
       l.EndPoint Is Nothing Then
            Exit Sub
        End If

        Dim p1 = WorldToScreen(
        l.StartPoint.X,
        l.StartPoint.Y,
        vt,
        panelHeight)

        Dim p2 = WorldToScreen(
        l.EndPoint.X,
        l.EndPoint.Y,
        vt,
        panelHeight)

        Dim drawColor As System.Drawing.Color =
    If(overrideColor.HasValue, overrideColor.Value, l.Color)

        Dim drawWidth As Single = 1.0F
        Dim drawDashed As Boolean = False
        '    Debug.WriteLine(
        '"FLASH CHECK: Count=" & _workZoneAssignFlash.Count.ToString() &
        '", ContainsLine=" & _workZoneAssignFlash.Contains(l).ToString())


        If _workZoneAssignFlash.Contains(l) Then

            drawColor = System.Drawing.Color.White
            drawWidth = 1.0F

        ElseIf l.Selected OrElse IsEntityInSelectedProfile(l) Then

            drawColor = System.Drawing.Color.Red
            drawWidth = 1.0F

        ElseIf l.IsHovered OrElse IsEntityInHoveredProfile(l) OrElse _entityListHover.Contains(l) Then

            drawColor = System.Drawing.Color.Red
            drawWidth = 2.0F
            drawDashed = True

        End If


        '    If l.Selected OrElse IsEntityInSelectedProfile(l) Then
        '        Debug.WriteLine(
        '$"DrawGeoLine: Selected={l.Selected}, " &
        '$"ProfileSelected={IsEntityInSelectedProfile(l)}")

        '        drawColor = System.Drawing.Color.Red
        '        drawWidth = 1.0F

        '    ElseIf l.IsHovered OrElse IsEntityInHoveredProfile(l) Then

        '        drawColor = System.Drawing.Color.Red
        '        drawWidth = 2.0F
        '        drawDashed = True

        '    End If

        Using pen As New Pen(drawColor, drawWidth)

            If drawDashed Then
                pen.DashStyle = DashStyle.Dash
            End If

            g.DrawLine(pen, p1, p2)

        End Using

    End Sub


    Private Sub DrawGeoArc(
    a As GeoArc,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer,
    Optional overrideColor As Nullable(Of Color) = Nothing)

        If a Is Nothing OrElse a.Center Is Nothing Then
            Exit Sub
        End If

        Dim centerScreen = WorldToScreen(
        a.Center.X,
        a.Center.Y,
        vt,
        panelHeight)

        Dim r As Single = CSng(a.Radius * vt.Scale)

        Dim p1 As New PointF(centerScreen.X - r, centerScreen.Y - r)
        Dim p2 As New PointF(centerScreen.X + r, centerScreen.Y + r)

        Dim rect As RectangleF = HelperFunctions.RectFromPoints(p1, p2)

        Dim sweep As Single

        If a.IsClockwise Then

            sweep = CSng(a.StartAngle - a.EndAngle)

            If sweep < 0 Then
                sweep += 360
            End If

        Else

            sweep = CSng(a.EndAngle - a.StartAngle)

            If sweep < 0 Then
                sweep += 360
            End If

        End If

        Dim startAngle As Single = CSng(-a.StartAngle)

        Dim sweepAngle As Single

        If a.IsClockwise Then
            sweepAngle = sweep
        Else
            sweepAngle = -sweep
        End If

        Dim displaySelected As Boolean = a.Selected OrElse IsEntityInSelectedProfile(a)
        Dim drawColor As System.Drawing.Color = a.Color
        Dim drawWidth As Single = 1.0F
        Dim drawDashed As Boolean = False

        If _workZoneAssignFlash.Contains(a) Then

            drawColor = System.Drawing.Color.White
            drawWidth = 1.0F

        ElseIf displaySelected Then

            drawColor = System.Drawing.Color.Red
            drawWidth = 1.0F

        ElseIf a.IsHovered OrElse IsEntityInHoveredProfile(a) OrElse _entityListHover.Contains(a) Then

            drawColor = System.Drawing.Color.Red
            drawWidth = 2.0F
            drawDashed = True

        End If

        Using pen As New Pen(drawColor, drawWidth)


            If displaySelected Then

                pen.DashStyle = DashStyle.Dot

            ElseIf drawDashed Then

                pen.DashStyle = DashStyle.Dash

            End If


            '        Debug.WriteLine(
            '"DrawGeoArc: Selected=" & a.Selected.ToString() &
            '" Color=" & pen.Color.Name &
            '" DashStyle=" & pen.DashStyle.ToString())

            g.DrawArc(pen, rect, startAngle, sweepAngle)

        End Using


    End Sub

    Private Sub DrawGeoCircle(
    c As GeoCircle,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer,
    Optional overrideColor As Nullable(Of Color) = Nothing)

        If c Is Nothing OrElse c.Center Is Nothing Then
            Exit Sub
        End If

        Dim center = WorldToScreen(
        c.Center.X,
        c.Center.Y,
        vt,
        panelHeight)

        Dim r As Single = CSng(c.Radius * vt.Scale)

        Dim p1 As New PointF(center.X - r, center.Y - r)
        Dim p2 As New PointF(center.X + r, center.Y + r)

        Dim rect = HelperFunctions.RectFromPoints(p1, p2)


        Dim displaySelected As Boolean = c.Selected OrElse IsEntityInSelectedProfile(c)


        Dim drawColor As System.Drawing.Color = If(overrideColor.HasValue, overrideColor.Value, c.Color)
        Dim drawWidth As Single = 1.0F
        Dim drawDashed As Boolean = False
        If _workZoneAssignFlash.Contains(c) Then

            drawColor = System.Drawing.Color.White
            drawWidth = 1.0F

        ElseIf displaySelected Then

            drawColor = System.Drawing.Color.Red
            drawWidth = 1.0F

        ElseIf c.IsHovered OrElse IsEntityInHoveredProfile(c) OrElse _entityListHover.Contains(c) Then

            drawColor = System.Drawing.Color.Red
            drawWidth = 2.0F
            drawDashed = True

        End If

        Using pen As New Pen(drawColor, drawWidth)

            If displaySelected Then

                pen.DashStyle = DashStyle.Dot

            ElseIf drawDashed Then

                pen.DashStyle = DashStyle.Dash

            End If

            g.DrawEllipse(pen, rect)

        End Using


    End Sub

    Private Sub DrawProductionGeometry(
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer)

        If CurrentProductionJob Is Nothing Then Exit Sub

        For Each sheet As JobSheet In CurrentProductionJob.JobSheets

            If sheet Is Nothing Then Continue For

            Dim mm As MM3 = sheet.ManufacturingModel

            If mm Is Nothing Then Continue For

            '---------------------------------------------
            ' Draw nominal Part Geometry from MM3
            '---------------------------------------------
            'Draw nominal geometry from the owning Part.
            For Each part As Part In sheet.Parts

                If part Is Nothing Then Continue For

                DrawGeoEntities(
                    part.Geometry,
                    g,
                    vt,
                    panelHeight)

            Next


            _selectionManager.SheetXExtent = matLength
            _selectionManager.SheetYExtent = matWidth

            '---------------------------------------------
            ' Draw Manufacturing Geometry from MM3
            '---------------------------------------------
            For Each feature As MachiningFeature In mm.ManufacturingGeometry

                If feature Is Nothing Then Continue For

                If TypeOf feature Is HoleFeature Then

                    DrawHoleFeature(
                        DirectCast(feature, HoleFeature),
                        g,
                        vt,
                        panelHeight)

                ElseIf HolePatternGeometry.IsHoleArrangement(feature) Then

                    DrawLineOfHolesFeature(
                        feature,
                        g,
                        vt,
                        panelHeight,
                        matLength,
                        matWidth)

                ElseIf TypeOf feature Is ContourFeature Then

                    DrawContourFeature(
                        DirectCast(feature, ContourFeature),
                        g,
                        vt,
                        panelHeight)


                End If



            Next

            '---------------------------------------------
            ' Draw Pattern Instances
            '---------------------------------------------
            For Each instance As PatternInstance In mm.PatternInstances

                If instance Is Nothing Then Continue For

                'Find the Pattern definition.
                Dim pattern As Pattern =
                    mm.Patterns.FirstOrDefault(
                        Function(p) p.ID = instance.PatternID)

                If pattern Is Nothing Then Continue For

                'Draw lines belonging to this Instance.
                For Each entity As GeoEntity In pattern.Geometry

                    If TypeOf entity Is GeoLine Then

                        DrawPatternInstanceLine(
            DirectCast(entity, GeoLine),
            instance,
            g,
            vt,
            panelHeight)

                    ElseIf TypeOf entity Is GeoCircle Then

                        DrawPatternInstanceCircle(
                            DirectCast(entity, GeoCircle),
                            instance,
                            g,
                            vt,
                            panelHeight)


                    ElseIf TypeOf entity Is GeoArc Then

                        DrawPatternInstanceArc(
                            DirectCast(entity, GeoArc),
                            instance,
                            g,
                            vt,
                            panelHeight)

                    ElseIf TypeOf entity Is GeoPoint Then

                        DrawPatternInstancePoint(
                            DirectCast(entity, GeoPoint),
                            instance,
                            g,
                            vt,
                            panelHeight)

                    End If

                Next

                'Draw the Pattern Instance anchor marker.
                DrawPatternInstanceHandle(
                    instance,
                    g,
                    vt,
                    panelHeight)

                DrawPatternInstanceText(
                        pattern,
                        instance,
                        g,
                        vt,
                        panelHeight)

            Next

        Next

    End Sub



    Public Sub DrawSheetAndWorkzones(g As Graphics, sheetWidth As Double, sheetHeight As Double)
        Dim margin As Integer = 20

        ' --- Draw sheet background ---
        Dim bl As PointF = WorldToScreen(0, 0, myTransform, panelHeight)
        Dim tr As PointF = WorldToScreen(sheetWidth, sheetHeight, myTransform, panelHeight)
        Dim sheetRect = HelperFunctions.RectFromPoints(bl, tr)
        Using materialBrush As New SolidBrush(_materialDisplayColor)
            g.FillRectangle(materialBrush, sheetRect)
        End Using
        g.DrawRectangle(Pens.Blue, sheetRect.X, sheetRect.Y, sheetRect.Width, sheetRect.Height)

        ' --- Draw workzones ---
        For i = 0 To CurrentJob.WorkZones.Count - 1
            Dim wz = CurrentJob.WorkZones(i)
            Dim wzColor As Color = WorkzoneColors(i Mod WorkzoneColors.Length)
            Dim wzBrush As New SolidBrush(System.Drawing.Color.FromArgb(50, wzColor))
            Dim wzPen As New Pen(wzColor, 2)

            '        Debug.WriteLine(
            '$"Drawing WorkZone {wz.Index + 1}: " &
            '$"XMin={wz.XMin}, XMax={wz.XMax}, " &
            '$"YMin={wz.YMin}, YMax={wz.YMax}")


            ' Flip Y for workzone bottom-left origin
            Dim wzBL As PointF = WorldToScreen(wz.XMin, sheetHeight - wz.YMax, myTransform, panelHeight)
            Dim wzTR As PointF = WorldToScreen(wz.XMax, sheetHeight - wz.YMin, myTransform, panelHeight)
            Dim wzRect = HelperFunctions.RectFromPoints(wzBL, wzTR)

            g.FillRectangle(wzBrush, wzRect)
            g.DrawRectangle(wzPen, wzRect.X, wzRect.Y, wzRect.Width, wzRect.Height)

            DrawWorkZoneHolddowns(g, wz, CurrentJob.MachineDefinition)

        Next
    End Sub



    Public Sub BuildDrawables()

        ' All existing external rebuilds are model-change boundaries.
        ' Preserve history only for our own Move/Undo/Redo refresh.
        If Not _refreshingModelEdit Then InvalidateModelEditHistory()


        Debug.WriteLine("ENTERED BuildDrawables")

        ' ---------------------------------
        ' IDENTIFY CAD GEOMETRY TYPES
        ' ---------------------------------
        For Each cad In _cadEntities

            If TypeOf cad Is CadLine Then

                cad.GeometryType = GeometryTypeEnum.Line

            ElseIf TypeOf cad Is CadCircle Then

                cad.GeometryType = GeometryTypeEnum.Circle

            ElseIf TypeOf cad Is CadArc Then

                cad.GeometryType = GeometryTypeEnum.Arc

            ElseIf TypeOf cad Is CadPoint Then

                cad.GeometryType = GeometryTypeEnum.Point

            Else

                cad.GeometryType = GeometryTypeEnum.Unknown

            End If

        Next

        Dim cadPointCount As Integer = 0

        For Each cad As CadEntity In _cadEntities

            If TypeOf cad Is CadPoint Then
                cadPointCount += 1
            End If

        Next

        Debug.WriteLine("CAD POINT COUNT = " & cadPointCount)


        ' ---------------------------------
        ' BUILD NATIVE GEO SPATIAL INDEX
        ' ---------------------------------

        Dim geoEntities As New List(Of GeoEntity)
        Dim geoProfiles As New List(Of GeoProfile)
        Dim machiningFeatures As New List(Of MachiningFeature)
        Dim patternInstances As New List(Of PatternInstance)
        Dim patterns As New List(Of Pattern)

        If CurrentProductionJob IsNot Nothing Then

            For Each jobSheet As JobSheet In CurrentProductionJob.JobSheets

                If jobSheet Is Nothing Then Continue For

                Dim mm As MM3 = jobSheet.ManufacturingModel

                If mm IsNot Nothing Then

                    For Each part As Part In jobSheet.Parts

                        If part Is Nothing Then Continue For

                        geoEntities.AddRange(part.Geometry)

                    Next

                    machiningFeatures.AddRange(mm.ManufacturingGeometry)
                    patternInstances.AddRange(mm.PatternInstances)
                    patterns.AddRange(mm.Patterns)

                End If

                ' Profiles remain associated with their Parts.
                For Each part As Part In jobSheet.Parts

                    If part Is Nothing Then Continue For

                    geoProfiles.AddRange(part.GeoProfiles)

                Next

            Next

        End If

        _hotSpotManager = New HotSpotManager(geoEntities)
        _selectionManager.SetGeoEntities(geoEntities)
        _selectionManager.SetGeoProfiles(geoProfiles)
        _selectionManager.SetMachiningFeatures(machiningFeatures)
        _selectionManager.SetPatternInstances(patternInstances)
        _selectionManager.SetPatterns(patterns)
        _selectionManager.BuildGeoSpatialIndex()

        Debug.WriteLine(
    "NATIVE GEO ENTITIES REGISTERED = " &
    geoEntities.Count)


        Debug.WriteLine(
    "MACHINING FEATURES REGISTERED = " &
    machiningFeatures.Count)

        Debug.WriteLine(
            "HOLE FEATURES REGISTERED = " &
            machiningFeatures.OfType(Of HoleFeature)().Count())


    End Sub


    Private Sub DrawEmptyWorkspace(g As Graphics)
        Using f As New Font("Segoe UI", 10)
            g.DrawString(
            "Load a DXF to begin",
            f,
            Brushes.Gray,
            New PointF(20, 20)
        )
        End Using
    End Sub

    ' Transforms a DXF circle or arc radius to panel pixels
    Public Function TransformRadius(radius As Double, scale As Double) As Single
        Return CSng(radius * scale)
    End Function


    Private Function GetDirectiveByID(id As Integer) As AppData.Directive
        Return _selectedLayerSetup.Layers.
        FirstOrDefault(Function(d) d.ID = id)
    End Function
    '    Private Sub DrawLine(
    '    l As DxfLine,
    '    g As Graphics,
    '    scale As Double,
    '    ox As Double,
    '    oy As Double,
    '    color As Color,
    '    isDefaultMapped As Boolean
    ')


    '        Dim p1 = ToScreen(l.P1, scale, ox, oy)
    '        Dim p2 = ToScreen(l.P2, scale, ox, oy)

    '        Dim w As Single = If(isDefaultMapped, 3.0F, 1.0F)

    '        Using pen As New Pen(color, w)
    '            g.DrawLine(pen, p1, p2)
    '        End Using
    '    End Sub






    Private Sub DrawCadPoint(
    pt As CadPoint,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer)

        Dim screenPt As PointF =
        WorldToScreen(
            pt.Position.X,
            pt.Position.Y,
            vt,
            panelHeight)

        Const PointSize As Single = 6.0F

        g.FillRectangle(
        Brushes.Black,
        screenPt.X - PointSize / 2.0F,
        screenPt.Y - PointSize / 2.0F,
        PointSize,
        PointSize)

    End Sub

    Private Sub DrawGeoPoint(
    pt As GeoPoint,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer,
    Optional overrideColor As Nullable(Of Color) = Nothing)

        If pt Is Nothing Then Exit Sub

        Dim screenPt As PointF =
        WorldToScreen(
            pt.X,
            pt.Y,
            vt,
            panelHeight)

        Const PointSize As Single = 6.0F

        Dim rect As New RectangleF(
        screenPt.X - PointSize / 2.0F,
        screenPt.Y - PointSize / 2.0F,
        PointSize,
        PointSize)

        Dim drawColor As System.Drawing.Color = If(overrideColor.HasValue, overrideColor.Value, pt.Color)
        Dim drawWidth As Single = 1.0F
        Dim drawDashed As Boolean = False

        If _workZoneAssignFlash.Contains(pt) Then

            drawColor = System.Drawing.Color.White
            drawWidth = 1.0F

        ElseIf pt.Selected Then

            drawColor = System.Drawing.Color.Red
            drawWidth = 1.0F

        ElseIf pt.IsHovered OrElse _entityListHover.Contains(pt) Then

            drawColor = System.Drawing.Color.Red
            drawWidth = 2.0F
            drawDashed = True

        End If
        Using pen As New Pen(drawColor, drawWidth)

            If pt.Selected Then

                pen.DashStyle = DashStyle.Dot

            ElseIf drawDashed Then

                pen.DashStyle = DashStyle.Dash

            End If

            g.DrawRectangle(
        pen,
        rect.X,
        rect.Y,
        rect.Width,
        rect.Height)

        End Using

    End Sub

    ' Helper to draw the default marker (e.g., a "!") at a point
    Private Sub DrawDefaultMarker(g As Graphics, pt As PointF, scale As Double)
        Const markerSize As Single = 8.0F
        Using brush As New SolidBrush(System.Drawing.Color.Red)
            g.DrawString("!", New Font("Arial", markerSize), brush, pt.X - markerSize / 2, pt.Y - markerSize / 2)
        End Using
    End Sub


    Private Function DxfToPointF(p As IxMilia.Dxf.DxfPoint) As PointF
        Return New PointF(CSng(p.X), CSng(p.Y))
    End Function

    Private Function HitTestCadEntity(mouseScreen As PointF,
                                  tolPx As Single,
                                  ByRef hitDistWorld As Single) As CadEntity

        Dim tolWorld As Single = tolPx / myTransform.Scale

        If myTransform.Scale <= 0.000001 OrElse
   Single.IsNaN(myTransform.Scale) OrElse
   Single.IsInfinity(myTransform.Scale) Then

            Debug.Print("HitTestCadEntity ABORT - invalid transform scale = " &
                myTransform.Scale.ToString())

            Return Nothing
        End If


        Dim worldPt As PointF =
    ScreenToWorld(mouseScreen, myTransform, pnlPicmodeler.Height)

        If Single.IsNaN(worldPt.X) OrElse
   Single.IsNaN(worldPt.Y) OrElse
   Single.IsInfinity(worldPt.X) OrElse
   Single.IsInfinity(worldPt.Y) Then

            Debug.Print("HitTestCadEntity ABORT - invalid world point")
            Return Nothing
        End If


        If Single.IsNaN(tolWorld) OrElse
   Single.IsInfinity(tolWorld) Then

            Debug.Print("HitTestCadEntity ABORT - invalid tolerance")
            Return Nothing
        End If
        'Dim tolWorld As Single = tolPx / myTransform.Scale
        ' =========================================================
        ' SCREEN -> WORLD
        ' =========================================================
        Dim mouseWorld As PointF =
        ScreenToWorld(
            mouseScreen,
            myTransform,
            pnlPicmodeler.ClientSize.Height
        )

        ' =========================================================
        ' PIXEL TOLERANCE -> WORLD TOLERANCE
        '
        ' Scale = pixels per world unit
        ' Therefore:
        '
        '     tolWorld = tolPx / Scale
        ' =========================================================
        Dim scale As Single =
        If(myTransform.Scale > 0.0001F,
           myTransform.Scale,
           0.0001F)

        'Dim tolWorld As Single = tolPx / scale

        ' Minimum usable tolerance in model units.
        tolWorld = Math.Max(tolWorld, 0.1F)

        hitDistWorld = Single.MaxValue

        Debug.Print("========================================")
        Debug.Print("HitTestCadEntity")
        Debug.Print($"Screen     = {mouseScreen.X:F3}, {mouseScreen.Y:F3}")
        Debug.Print($"World      = {mouseWorld.X:F3}, {mouseWorld.Y:F3}")
        Debug.Print($"Scale      = {scale:F6}")
        Debug.Print($"TolPx      = {tolPx:F3}")
        Debug.Print($"TolWorld   = {tolWorld:F6}")
        Debug.Print("========================================")

        ' =========================================================
        ' HIT CANDIDATES
        ' =========================================================
        Dim results As New List(Of HitResult)

        For Each ent As CadEntity In _cadEntities

            Dim d As Single = Single.MaxValue

            Select Case ent.GeometryType

            ' =================================================
            ' LINE
            ' =================================================
                Case GeometryTypeEnum.Line

                    Dim line As CadLine =
                    DirectCast(ent, CadLine)

                    d =
                    DistancePointToLineWorld(
                        mouseWorld,
                        line.StartPoint,
                        line.EndPoint
                    )


            ' =================================================
            ' CIRCLE
            ' =================================================
                Case GeometryTypeEnum.Circle

                    Dim circle As CadCircle =
                    DirectCast(ent, CadCircle)

                    Dim centerDistance As Single =
                    Distance(
                        mouseWorld,
                        circle.Center
                    )

                    d =
                    Math.Abs(
                        centerDistance -
                        circle.Radius
                    )


            ' =================================================
            ' ARC
            ' =================================================
                Case GeometryTypeEnum.Arc

                    Dim arc As CadArc =
                    DirectCast(ent, CadArc)

                    Dim centerDistance As Single =
                    Distance(
                        mouseWorld,
                        arc.Center
                    )

                    Dim radialDistance As Single =
                    Math.Abs(
                        centerDistance -
                        arc.Radius
                    )

                    ' ---------------------------------------------
                    ' Determine angle of mouse point around arc
                    ' ---------------------------------------------
                    Dim angle As Double =
                    Math.Atan2(
                        mouseWorld.Y - arc.Center.Y,
                        mouseWorld.X - arc.Center.X
                    ) * 180.0 / Math.PI

                    ' Normalize to 0-360.
                    angle = angle Mod 360.0

                    If angle < 0 Then
                        angle += 360.0
                    End If

                    Dim startAngle As Double =
                    arc.StartAngle Mod 360.0

                    If startAngle < 0 Then
                        startAngle += 360.0
                    End If

                    Dim endAngle As Double =
                    arc.EndAngle Mod 360.0

                    If endAngle < 0 Then
                        endAngle += 360.0
                    End If

                    ' ---------------------------------------------
                    ' Determine whether point lies on arc sweep
                    ' ---------------------------------------------
                    Dim inArc As Boolean

                    If Not arc.IsClockwise Then

                        ' -----------------------------------------
                        ' Counter-clockwise
                        ' -----------------------------------------
                        If startAngle <= endAngle Then

                            inArc =
                            angle >= startAngle AndAlso
                            angle <= endAngle

                        Else

                            ' Arc crosses 0 degrees.
                            inArc =
                            angle >= startAngle OrElse
                            angle <= endAngle

                        End If

                    Else

                        ' -----------------------------------------
                        ' Clockwise
                        ' -----------------------------------------
                        If endAngle <= startAngle Then

                            inArc =
                            angle <= startAngle AndAlso
                            angle >= endAngle

                        Else

                            ' Arc crosses 0 degrees.
                            inArc =
                            angle <= startAngle OrElse
                            angle >= endAngle

                        End If

                    End If

                    If inArc Then
                        d = radialDistance
                    Else
                        d = Single.MaxValue
                    End If


                    ' =================================================
                    ' UNSUPPORTED ENTITY
                    ' =================================================
                Case Else

                    d = Single.MaxValue

            End Select

            ' =====================================================
            ' ADD HIT CANDIDATE
            ' =====================================================
            If d <= tolWorld Then

                results.Add(
                New HitResult With {
                    .Entity = ent,
                    .Distance = d
                }
            )

                Debug.Print(
                $"HIT CANDIDATE: " &
                $"{ent.GetType().Name} " &
                $"Distance={d:F6}"
            )

            End If

        Next

        ' =========================================================
        ' RESOLVE CLOSEST HIT
        ' =========================================================
        Dim best As HitResult =
        results.
        OrderBy(Function(h) h.Distance).
        FirstOrDefault()

        If best Is Nothing Then

            Debug.Print("NO HIT ON CLICK")
            Return Nothing

        End If

        hitDistWorld = best.Distance

        Debug.Print(
        $"BEST HIT: {best.Entity.GetType().Name} " &
        $"Distance={best.Distance:F6}"
    )

        Return best.Entity

    End Function




    Public Class HitResult
        Public Property Entity As CadEntity
        Public Property Distance As Single
    End Class
    Private Function PassesFilter(ent As CadEntity, filter As SELECTION_FILTER) As Boolean

        If filter = SELECTION_FILTER.SEL_ALL Then Return True

        Select Case ent.GeometryType

            Case GeometryTypeEnum.Line
                Return (filter And SELECTION_FILTER.SEL_LINE) <> 0

            Case GeometryTypeEnum.Arc
                Return (filter And SELECTION_FILTER.SEL_ARC) <> 0

            Case GeometryTypeEnum.Circle
                ' You need to decide this:
                ' Is a circle a HOLE or just geometry?
                Return (filter And SELECTION_FILTER.SEL_HOLE) <> 0

            Case Else
                Return False

        End Select

    End Function


    Private Sub pnlPicmodeler_MouseMove(sender As Object, e As MouseEventArgs) Handles pnlPicmodeler.MouseMove


        ' --------------------------
        ' 1) Handle panning
        ' --------------------------
        If isPanning Then


            Dim dxScreen As Integer = e.X - panStartMouse.X
            Dim dyScreen As Integer = e.Y - panStartMouse.Y

            myTransform.OffsetX = panStartOffsetX + dxScreen
            myTransform.OffsetY = panStartOffsetY - dyScreen

            lastMousePos = e.Location
            pnlPicmodeler.Invalidate()
            Return
        End If

        ' --------------------------
        ' 2) Update model coordinates display
        ' --------------------------
        Dim modelPt As PointF = ScreenToWorld(e.Location, myTransform, pnlPicmodeler.ClientSize.Height)
        _hoverMouseWorld = modelPt
        statusLocation.Caption = $"Location: X={modelPt.X:0.###}, Y={modelPt.Y:0.###}"

        ' 3) ViewWindow rubber-band
        ' --------------------------
        If _windowSelecting Then
            _windowEnd = e.Location
            pnlPicmodeler.Invalidate()
            Debug.WriteLine("VIEW WINDOW STARTED")
        End If

        ' 3a) Select By Window rubber-band
        If _selectWindowActive AndAlso
                                             _currentTool = "SelectWindow" Then

            _selectWindowEnd = e.Location
            pnlPicmodeler.Invalidate()
            Debug.WriteLine("WINDOW SELECTION STARTED")
        End If


        ' --------------------------
        ' 4) Active Snap
        ' --------------------------

        If Not _hotSpotEnabled Then
            _activeSnap = Nothing
            _snapScreenPoint = Nothing
        Else
            Dim snapTolPx As Single = 12
            _activeSnap = GetActiveSnap(e.Location, snapTolPx)
        End If

        If _activeSnap.HasValue Then
            _snapScreenPoint = WorldToScreen(
            _activeSnap.Value.WorldPointD.X,
            _activeSnap.Value.WorldPointD.Y,
            myTransform,
            pnlPicmodeler.Height)

            pnlPicmodeler.Cursor = Cursors.Cross
        Else
            _snapScreenPoint = Nothing
            pnlPicmodeler.Cursor = Cursors.Default
        End If

        ' Debug.Print($"Active snap is : {_activeSnap}")

        pnlPicmodeler.Invalidate()



        ' --------------------------
        ' 5) Measurement tool
        ' --------------------------
        If _isMeasuring Then

            _measureEndWorld = GetGraphicWorldPoint(e.Location)

            Dim dx As Double = _measureEndWorld.X - _measureStartWorld.X
            Dim dy As Double = _measureEndWorld.Y - _measureStartWorld.Y
            Dim dist As Double = Math.Sqrt(dx * dx + dy * dy)

            _measureTooltip = $"ΔX={dx:F3}, ΔY={dy:F3}, Δ={dist:F3}"

        End If

        ' --------------------------
        ' 6) Hover detection (ALWAYS ACTIVE)
        ' --------------------------
        Dim tolWorld As Single = HitTolerancePx / myTransform.Scale

        _selectionManager.UpdateHover(modelPt, tolWorld)

        ' ---------------------------------
        ' TEMPORARY NATIVE GEO HIT TEST
        ' ---------------------------------

        Dim nativeHit As Boolean =
            _selectionManager.TestGeoHitAtPoint(modelPt, tolWorld)

        'If nativeHit Then
        '    Debug.WriteLine("NATIVE GEO HIT = TRUE")
        'End If



    End Sub



    '------------------------------------------
    ' Generate tooltip text with color swatch
    '------------------------------------------
    Private Function GetImportedEntityInfo(entity As ImportedEntity) As String
        Dim sb As New System.Text.StringBuilder()
        sb.AppendLine($"CAM Layer: {entity.CAMLayer}")
        sb.AppendLine($"Directive ID: {entity.DirectiveID}")

        ' Show color as HTML-style or RGB
        sb.AppendLine($"Color: #{entity.DisplayColor.R:X2}{entity.DisplayColor.G:X2}{entity.DisplayColor.B:X2}")

        Select Case entity.GeometryType
            Case ImportedEntity.GeometryTypeEnum.Line
                If entity.Line IsNot Nothing Then
                    Dim startPt As PointF = ToPointFFromDxfPoint(entity.Line.P1)
                    Dim endPt As PointF = ToPointFFromDxfPoint(entity.Line.P2)
                    sb.AppendLine($"Line: Start({startPt.X:F2},{startPt.Y:F2}), End({endPt.X:F2},{endPt.Y:F2})")
                End If

            Case ImportedEntity.GeometryTypeEnum.Circle
                If entity.Circle IsNot Nothing Then
                    Dim centerPt As PointF = ToPointFFromDxfPoint(entity.Circle.Center)
                    sb.AppendLine($"Circle: Center({centerPt.X:F2},{centerPt.Y:F2}), Radius {entity.Circle.Radius:F2}")
                End If

            Case ImportedEntity.GeometryTypeEnum.Arc
                If entity.Arc IsNot Nothing Then
                    Dim centerPt As PointF = ToPointFFromDxfPoint(entity.Arc.Center)
                    sb.AppendLine($"Arc: Center({centerPt.X:F2},{centerPt.Y:F2}), Radius {entity.Arc.Radius:F2}")
                End If

            Case Else
                sb.AppendLine("Unknown Geometry")
        End Select

        Return sb.ToString()
    End Function


    '------------------------------------------
    ' Distance between two PointF
    '------------------------------------------
    Private Function Distance(p1 As PointF, p2 As PointF) As Single
        Dim dx = p1.X - p2.X
        Dim dy = p1.Y - p2.Y
        Return CSng(Math.Sqrt(dx * dx + dy * dy))
    End Function


    '------------------------------------------
    ' Distance from point to line segment

    Private Function DistancePointToLine(p As PointF, a As PointF, b As PointF) As Single
        Dim dx = b.X - a.X
        Dim dy = b.Y - a.Y

        If dx = 0 AndAlso dy = 0 Then
            Return Distance(p, a)
        End If

        Dim t = ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / (dx * dx + dy * dy)
        t = Math.Max(0, Math.Min(1, t))

        Dim proj As New PointF(a.X + t * dx, a.Y + t * dy)
        Return Distance(p, proj)
    End Function

    Private Function DistancePointToLineWorld(
    p As PointF,
    a As PointF,
    b As PointF
) As Single

        Dim dx = b.X - a.X
        Dim dy = b.Y - a.Y

        If dx = 0 AndAlso dy = 0 Then
            Return Distance(p, a)
        End If

        Dim t = ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / (dx * dx + dy * dy)
        t = Math.Max(0.0F, Math.Min(1.0F, t))

        Dim proj As New PointF(
        a.X + t * dx,
        a.Y + t * dy
    )

        Return Distance(p, proj)
    End Function

    Private Function DistancePointToLineWorld(
    p As PointF,
    a As PointD,
    b As PointD) As Double

        Dim dx As Double = b.X - a.X
        Dim dy As Double = b.Y - a.Y

        If dx = 0 AndAlso dy = 0 Then
            Return Distance(p, a)
        End If

        Dim t As Double =
        ((CDbl(p.X) - a.X) * dx +
         (CDbl(p.Y) - a.Y) * dy) /
        (dx * dx + dy * dy)

        t = Math.Max(0.0, Math.Min(1.0, t))

        Dim proj As New PointD(
        a.X + t * dx,
        a.Y + t * dy)

        Return Distance(p, proj)

    End Function

    '------------------------------------------
    ' Convert Double() array to PointF
    '------------------------------------------
    Private Function ToPointF(coords As Double()) As PointF
        If coords Is Nothing OrElse coords.Length < 2 Then Return PointF.Empty
        Return New PointF(CSng(coords(0)), CSng(coords(1)))
    End Function
    '------------------------------------------
    ' Convert DxfPoint to PointF
    '------------------------------------------
    Private Function ToPointFFromDxfPoint(p As DxfPoint) As PointF
        Return New PointF(CSng(p.X), CSng(p.Y))
    End Function


    ' Convert Double() array (e.g., Line P1/P2) to PointF
    Private Function ToPointFFromArray(coords As Double()) As PointF
        If coords Is Nothing OrElse coords.Length < 2 Then Return PointF.Empty
        Return New PointF(CSng(coords(0)), CSng(coords(1)))
    End Function

    Private Sub pnlPicmodeler_MouseClick(sender As Object, e As MouseEventArgs) Handles pnlPicmodeler.MouseClick

        Debug.Print($"Screen Click: {e.Location.X}, {e.Location.Y}")
        Debug.Print($"Panel Height Used: {pnlPicmodeler.ClientSize.Height}")
        Debug.Print($"OffsetY: {myTransform.OffsetY}, Scale: {myTransform.Scale}")
        '' Trigger redraw to show selection
        'pnlPicmodeler.Invalidate()
    End Sub



    'Private Function BuildEntityToolTip(ent As CadEntity) As String

    'If ent Is Nothing Then Return String.Empty

    'Select Case ent.GeometryType

    '    Case ImportedEntity.GeometryTypeEnum.Line
    '        Return "Line" & Environment.NewLine &
    '           $"P1: X={ent.Line.P1.X:0.###}, Y={ent.Line.P1.Y:0.###}" & Environment.NewLine &
    '           $"P2: X={ent.Line.P2.X:0.###}, Y={ent.Line.P2.Y:0.###}"

    '    Case ImportedEntity.GeometryTypeEnum.Circle
    '        Return "Circle" & Environment.NewLine &
    '           $"Center: X={ent.Circle.Center.X:0.###}, Y={ent.Circle.Center.Y:0.###}" & Environment.NewLine &
    '           $"Radius: {ent.Circle.Radius:0.###}"

    '    Case ImportedEntity.GeometryTypeEnum.Arc
    '        Return "Arc" & Environment.NewLine &
    '           $"Center: X={ent.Arc.Center.X:0.###}, Y={ent.Arc.Center.Y:0.###}" & Environment.NewLine &
    '           $"Radius: {ent.Arc.Radius:0.###}" & Environment.NewLine &
    '           $"Start: {ent.Arc.StartAngle:0.###}°  End: {ent.Arc.EndAngle:0.###}°"

    '    Case Else
    '        Return ent.GeometryType.ToString()

    'End Select

    '    Dim info = ent.GetInspectionInfo()

    '    Dim sb As New StringBuilder()
    '    For Each kvp In info
    '        sb.AppendLine($"{kvp.Key}: {kvp.Value}")
    '    Next

    '    BuildEntityToolTip = sb.ToString

    'End Function

    Private Sub BuildEntityToolTip(ent As ImportedEntity)

        ' Fence-post safety
        If ent Is Nothing Then
            entityTip.Hide(pnlPicmodeler)
            pnlPicmodeler.Cursor = Cursors.Default
            Return
        End If

        Dim sb As New System.Text.StringBuilder()

        '--------------------------------------------
        ' Header
        '--------------------------------------------
        sb.AppendLine($"Type: {ent.GeometryType}")
        sb.AppendLine($"Layer: {ent.CAMLayer}")

        If ent.DirectiveID >= 0 Then
            sb.AppendLine($"Directive ID: {ent.DirectiveID}")
        End If

        sb.AppendLine(New String("-"c, 28))

        '--------------------------------------------
        ' Geometry-specific data
        '--------------------------------------------
        Select Case ent.GeometryType

            Case ImportedEntity.GeometryTypeEnum.Line
                Dim ln = ent.Line
                If ln IsNot Nothing Then
                    Dim dx = ln.P2.X - ln.P1.X
                    Dim dy = ln.P2.Y - ln.P1.Y
                    Dim length = Math.Sqrt(dx * dx + dy * dy)
                    Dim angle = Math.Atan2(dy, dx) * 180.0 / Math.PI

                    sb.AppendLine($"Start: ({F(ln.P1.X)}, {F(ln.P1.Y)})")
                    sb.AppendLine($"End:   ({F(ln.P2.X)}, {F(ln.P2.Y)})")
                    sb.AppendLine($"Length: {F(length)}")
                    sb.AppendLine($"Angle:  {F(angle)}°")
                End If

            Case ImportedEntity.GeometryTypeEnum.Circle
                Dim c = ent.Circle
                If c IsNot Nothing Then
                    sb.AppendLine($"Center: ({F(c.Center.X)}, {F(c.Center.Y)})")
                    sb.AppendLine($"Radius: {F(c.Radius)}")
                End If

            Case ImportedEntity.GeometryTypeEnum.Arc
                Dim a = ent.Arc
                If a IsNot Nothing Then
                    sb.AppendLine($"Center: ({F(a.Center.X)}, {F(a.Center.Y)})")
                    sb.AppendLine($"Radius: {F(a.Radius)}")
                    sb.AppendLine($"Start Angle: {F(a.StartAngle)}°")
                    sb.AppendLine($"End Angle:   {F(a.EndAngle)}°")
                End If

            Case Else
                sb.AppendLine("Geometry: Unknown")

        End Select

        '--------------------------------------------
        ' Show tooltip
        '--------------------------------------------
        entityTip.Show(
        sb.ToString(),
        pnlPicmodeler,
        pnlPicmodeler.PointToClient(Cursor.Position),
        2000
    )

        ' Change cursor while hovering entity
        pnlPicmodeler.Cursor = Cursors.Help

    End Sub

    Private Sub HandleEntitySelected(ent As CadEntity)

        If ent Is Nothing Then Exit Sub

        ' Placeholder for selection behavior
        ' Examples (future):
        '   PropertyGrid.SelectedObject = ent
        '   Show context menu
        '   Update status bar
        '   Highlight entity

    End Sub

    ' Convert machine coordinates to screen coordinates
    Public Function WorldToScreen(x As Double, y As Double, vt As ViewTransform, panelHeight As Integer) As PointF
        Dim sx As Single = CSng(x * vt.Scale + vt.OffsetX)
        Dim sy As Single = CSng(panelHeight - (y * vt.Scale + vt.OffsetY))
        Return New PointF(sx, sy)
    End Function


    Private Sub ViewFull()

        Dim sheet As JobSheet = GetCurrentJobSheet()

        If sheet Is Nothing Then Return

        Dim sheetLength As Double = CDbl(sheet.Length)
        Dim sheetWidth As Double = CDbl(sheet.Width)

        'Validate the actual sheet dimensions.
        If Double.IsNaN(sheetLength) OrElse
       Double.IsNaN(sheetWidth) OrElse
       Double.IsInfinity(sheetLength) OrElse
       Double.IsInfinity(sheetWidth) OrElse
       sheetLength <= 0.0 OrElse
       sheetWidth <= 0.0 Then

            Debug.WriteLine("VIEW FULL: Invalid sheet dimensions.")
            Return

        End If

        Const margin As Integer = 20

        Dim viewWidth As Integer = pnlPicmodeler.ClientSize.Width
        Dim viewHeight As Integer = pnlPicmodeler.ClientSize.Height

        If viewWidth <= 2 * margin OrElse
       viewHeight <= 2 * margin Then

            Return

        End If

        Dim scaleX As Double =
        (viewWidth - 2 * margin) / sheetLength

        Dim scaleY As Double =
        (viewHeight - 2 * margin) / sheetWidth

        Dim scale As Double = Math.Min(scaleX, scaleY)

        'Never allow an invalid view scale.
        If Double.IsNaN(scale) OrElse
       Double.IsInfinity(scale) OrElse
       scale <= 0.0 Then

            Debug.WriteLine("VIEW FULL: Invalid scale.")
            Return

        End If

        Dim offsetX As Double =
        (viewWidth - sheetLength * scale) / 2.0

        Dim offsetY As Double =
        viewHeight - (sheetWidth * scale) - margin

        'Save the previous view only after validating
        'the proposed transformation.
        SaveViewIfChanged()

        matLength = sheetLength
        matWidth = sheetWidth

        myTransform.Scale = scale
        myTransform.OffsetX = offsetX
        myTransform.OffsetY = offsetY

        RedrawAll()

    End Sub

    Private Sub ViewPrevious()

        If _viewHistory.Count = 0 Then Return

        _redoHistory.Push(CloneViewTransform(myTransform))

        myTransform = _viewHistory.Pop()

        RedrawAll()

    End Sub

    Private Sub ViewNext()

        If _redoHistory.Count = 0 Then Return

        _viewHistory.Push(CloneViewTransform(myTransform))

        myTransform = _redoHistory.Pop()

        RedrawAll()

    End Sub
    Private Function IsSelectionAllowedForCurrentTool() As Boolean

        If Not _selectionEnabled Then Return False

        Debug.Print("CurrentTool = [" & _currentTool & "]")

        Select Case _currentTool

            Case "", "Select", "Selection", "Pointer", "None"
                Return True

            Case "Measure",
             "ViewWindow",
             "DrawLine",
             "DrawArc",
             "Edit",
             "Trim",
             "Move"
                Return False

            Case Else
                ' Default permissive behavior
                Return True

        End Select

    End Function


    Private Sub pnlPicmodeler_MouseDown(sender As Object, e As MouseEventArgs) Handles pnlPicmodeler.MouseDown

        Debug.Print("LET'S LOOK AT THIS CUZ! WE CAN SEE WHAT IT WAS ON THE MOUSE DOWN>")
        Debug.Print("MouseDown - SelectionEnabled = " & _selectionEnabled.ToString())


        Debug.Print("MOUSEDOWN CURRENT TOOL = [" & _currentTool & "]")
        Debug.Print("MOUSEDOWN SELECTION ENABLED = " & _selectionEnabled.ToString())
        ' -----------------------------
        ' 1) PANNING
        ' -----------------------------
        If e.Button = MouseButtons.Left OrElse e.Button = MouseButtons.Right Then
            If (Control.ModifierKeys And Keys.Control) = Keys.Control AndAlso
           (Control.ModifierKeys And Keys.Shift) = Keys.Shift Then

                _windowSelecting = False
                isPanning = True
                SaveViewIfChanged()

                panStartMouse = e.Location
                panStartOffsetX = myTransform.OffsetX
                panStartOffsetY = myTransform.OffsetY

                lastMousePos = e.Location
                Return
            End If
        End If

        If e.Button = MouseButtons.Left AndAlso
   Not _selectionEnabled AndAlso
   _currentTool = "None" Then

            If TryReturnGraphicEntityToTrimExtendControl(e.Location) Then
                Return
            End If

            If TryReturnGraphicEntityToSplitControl(e.Location) Then
                Return
            End If

            If TryReturnGraphicEntityToFilletControl(e.Location) Then
                Return
            End If

            If TryReturnGraphicEntityToChainControl(e.Location) Then
                Return
            End If

            If TryReturnGraphicPointToScaleControl(e.Location) Then
                Return
            End If

            If TryReturnGraphicPointToMirrorControl(e.Location) Then
                Return
            End If

            If TryReturnGraphicPointToRotateControl(e.Location) Then
                Return
            End If

            If TryReturnGraphicPointToCopyControl(e.Location) Then
                Return
            End If

            If TryReturnGraphicPointToMoveControl(e.Location) Then
                Return
            End If

            Select Case _activeCreateOperation

                Case "Hole"
                    If TryReturnGraphicPointToHoleControl(e.Location) Then
                        Return
                    End If

                Case "Line"
                    If TryReturnGraphicPointToLineControl(e.Location) Then
                        Return
                    End If

                Case "Arc"
                    If TryReturnGraphicPointToArcControl(e.Location) Then
                        Return
                    End If

            End Select

        End If

        ' -----------------------------
        ' 2) MEASURE TOOL
        ' -----------------------------
        If _currentTool = "Measure" AndAlso e.Button = MouseButtons.Left Then

            _isMeasuring = True
            _measureVisible = True
            _windowSelecting = False

            _measureStartWorld = GetGraphicWorldPoint(e.Location)

            _measureEndWorld = _measureStartWorld

            _measureTooltip = "ΔX=0.000, ΔY=0.000, Δ=0.000"

            pnlPicmodeler.Invalidate()
            Return
        End If

        ' -----------------------------
        ' 3) VIEW WINDOW
        ' -----------------------------
        If _currentTool = "ViewWindow" AndAlso e.Button = MouseButtons.Left Then

            _windowSelecting = True
            _windowStart = e.Location
            _windowEnd = e.Location

            pnlPicmodeler.Invalidate()
            Return
        End If

        ' 3a) SELECT BY WINDOW
        If _selectWindowActive AndAlso
                                           _currentTool = "SelectWindow" AndAlso
                                           e.Button = MouseButtons.Left Then

            _selectWindowStart = e.Location
            _selectWindowEnd = e.Location

            pnlPicmodeler.Invalidate()
            Return
        End If
        ' -----------------------------
        ' 4) SELECTION
        ' -----------------------------
        If Not _selectionEnabled Then
            Debug.Print("SELECTION BLOCKED: _selectionEnabled = False")
            Return
        End If

        If e.Button = MouseButtons.Right Then
            Debug.Print("SELECTION BLOCKED: Right mouse button")
            Return
        End If

        Debug.Print("Selection Mode = " & _selectionMode.ToString())
        Debug.Print("Current Tool = [" & _currentTool & "]")

        Dim selectionAllowed As Boolean = IsSelectionAllowedForCurrentTool()

        Debug.Print("IsSelectionAllowedForCurrentTool = " & selectionAllowed.ToString())

        If Not selectionAllowed Then
            Debug.Print("SELECTION BLOCKED: Current tool does not allow selection")
            Return
        End If

        Debug.Print("Selection Allowed = " & selectionAllowed.ToString())

        Dim worldPt = ScreenToWorld(
        e.Location,
        myTransform,
        pnlPicmodeler.ClientSize.Height)

        Dim scale As Single = Math.Max(CSng(myTransform.Scale), 0.0001F)

        ' Keep selection tolerance consistent with HitTestCadEntity.
        Dim tolWorld As Single = HitTolerancePx / scale
        'tolWorld = Math.Max(tolWorld, 0.1F)
        tolWorld = Math.Max(tolWorld, 0.1F)

        ' Ctrl explicitly requests deselection.
        Dim deselect As Boolean =
    (Control.ModifierKeys And Keys.Control) = Keys.Control


        ' MessageBox.Show("TEST: SelectAtPoint is about to execute")
        'Debug.WriteLine("TEST: Selection Filter = " & _selectionFilter.ToString())
        'Debug.WriteLine("TEST: Profile Selection = " & _profileSelectionEnabled.ToString())
        '    MessageBox.Show(
        '"Selection Filter = " & _selectionFilter.ToString() &
        'vbCrLf &
        '"Profile Selection = " & _profileSelectionEnabled.ToString(),
        '"Selection Diagnostics")
        Dim hit As isSelectable =
    _selectionManager.SelectAtPoint(
        worldPt,
        tolWorld,
        _selectionMode,
        _selectionFilter,
        deselect,
        _profileSelectionEnabled)

        Debug.Print(
    "POINT SELECTION RESULT: " &
    If(hit Is Nothing,
       "NO HIT",
       hit.GetType().Name) &
    " | Tolerance=" & tolWorld.ToString("F4") &
    " | Filter=" & _selectionFilter.ToString())



        Debug.Print("Profile Selection Enabled = " &
    _profileSelectionEnabled.ToString())

        UpdateEntityProperties()

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub pnlPicmodeler_MouseUp(sender As Object, e As MouseEventArgs) Handles pnlPicmodeler.MouseUp
        Dim PopUpPoint As Point

        If isPanning Then
            isPanning = False
            pnlPicmodeler.Cursor = Cursors.Default
            Return
        End If

        If e.Button = Windows.Forms.MouseButtons.Right Then
            PopUpPoint.X = System.Windows.Forms.Cursor.Position.X

            PopUpPoint.Y = System.Windows.Forms.Cursor.Position.Y

            'super incattation of right mose click for popups
            mnuPopUp3.ShowPopup(PopUpPoint)
        End If

        ' End pan

        If _isMeasuring Then
            _isMeasuring = False
            pnlPicmodeler.Invalidate()
            Return
        End If

        If _windowSelecting Then
            _windowSelecting = False

            ApplyViewWindow(_windowStart, _windowEnd)

            ' View Window is a single-use command.
            _currentTool = "None"

            pnlPicmodeler.Invalidate()
            Return
        End If

        ' Select By Window
        If _selectWindowActive AndAlso
                                           _currentTool = "SelectWindow" AndAlso
                                           e.Button = MouseButtons.Left Then

            ' Convert the screen rectangle to world coordinates.
            Dim w1 As PointF = ScreenToWorld(
            _selectWindowStart,
            myTransform,
            pnlPicmodeler.ClientSize.Height)

            Dim w2 As PointF = ScreenToWorld(
            _selectWindowEnd,
            myTransform,
            pnlPicmodeler.ClientSize.Height)

            ' Normalize the world rectangle.
            Dim minX As Single = Math.Min(w1.X, w2.X)
            Dim maxX As Single = Math.Max(w1.X, w2.X)
            Dim minY As Single = Math.Min(w1.Y, w2.Y)
            Dim maxY As Single = Math.Max(w1.Y, w2.Y)

            Dim worldRect As New RectangleF(minX, minY, maxX - minX, maxY - minY)

            ' Perform the actual selection.

            Dim isReverseWindow As Boolean = _selectWindowEnd.X < _selectWindowStart.X

            ' Debug.WriteLine($"Selection Window: Reverse={isReverseWindow}")

            Dim deselect As Boolean = (Control.ModifierKeys And Keys.Control) = Keys.Control

            _selectionManager.SelectGeoByWindow(worldRect, _selectionFilter, isReverseWindow, deselect, _profileSelectionEnabled)
            ' Window Selection is a single-use command.
            _selectWindowActive = False

            _selectWindowStart = System.Drawing.Point.Empty
            _selectWindowEnd = System.Drawing.Point.Empty

            Debug.WriteLine("Selection Enabled = " & _selectionEnabled.ToString())
            Debug.WriteLine("Select Button Checked = " & tbSelect_Enable.Checked.ToString())
            Debug.WriteLine("Current Tool Before Reset = [" & _currentTool & "]")

            _currentTool = "None"

            pnlPicmodeler.Invalidate()
            Return
        End If

    End Sub

    Private Sub ZoomToRectangle(rect As Rectangle)
        If _cadEntities Is Nothing OrElse _cadEntities.Count = 0 Then Return
        If rect.Width < 2 OrElse rect.Height < 2 Then Return

        SaveCurrentView()

        Dim panelWidth = pnlPicmodeler.ClientSize.Width
        Dim panelHeight = pnlPicmodeler.ClientSize.Height

        ' Convert screen coordinates to model coordinates
        Dim x1 As Double = (rect.Left - _offsetX) / _scale + _minX
        Dim x2 As Double = (rect.Right - _offsetX) / _scale + _minX
        Dim y1 As Double = _minY + (panelHeight - rect.Top - _offsetY) / _scale
        Dim y2 As Double = _minY + (panelHeight - rect.Bottom - _offsetY) / _scale

        Dim zoomMinX = Math.Min(x1, x2)
        Dim zoomMaxX = Math.Max(x1, x2)
        Dim zoomMinY = Math.Min(y1, y2)
        Dim zoomMaxY = Math.Max(y1, y2)

        Dim scaleX = panelWidth / (zoomMaxX - zoomMinX)
        Dim scaleY = panelHeight / (zoomMaxY - zoomMinY)
        _scale = Math.Min(scaleX, scaleY) * 0.9F

        _minX = zoomMinX
        _minY = zoomMinY
        _offsetX = (panelWidth - (zoomMaxX - zoomMinX) * _scale) / 2
        _offsetY = (panelHeight - (zoomMaxY - zoomMinY) * _scale) / 2

        RedrawAll()
    End Sub

    Private Function ScreenToModel(pt As Point) As DxfPoint
        Dim safeScale As Single = If(_scale = 0, 1.0F, _scale)
        Dim modelX As Double = _minX + (pt.X - _offsetX) / safeScale
        Dim modelY As Double = _minY + (pnlPicmodeler.ClientSize.Height - pt.Y - _offsetY) / safeScale
        Return New DxfPoint(modelX, modelY, 0)
    End Function

    Private Sub ViewRefresh()
        ' Simply invalidate the panel to trigger a repaint
        pnlPicmodeler.Invalidate()
    End Sub

    Private Sub tbViewFull_Click(sender As Object, e As EventArgs) Handles tbViewFull.Click
        ViewFull()

    End Sub

    Private Sub tbViewWindow_Click(sender As Object, e As EventArgs) Handles tbViewWindow.Click
        _currentTool = "ViewWindow"
    End Sub

    Private Sub bbiMeasure_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbiMeasure.ItemClick
        _windowSelecting = False

        _currentTool = "Measure"
    End Sub

    Public Function AllowPan(Button As Integer, Shift As Integer) As Boolean

        _windowSelecting = False

        AllowPan =
            (Button = MouseButtons.Left) And
            (My.Computer.Keyboard.CtrlKeyDown) And
            (My.Computer.Keyboard.ShiftKeyDown)

    End Function

    Private Function ModelToScreen(p As DxfPoint) As PointF
        Dim panelHeight = pnlPicmodeler.ClientSize.Height
        Return New PointF(
        CSng((p.X - _minX) * _scale + _offsetX),
        CSng(panelHeight - ((p.Y - _minY) * _scale) - _offsetY)
    )
    End Function


    Public Sub EnableDoubleBuffering(ByVal control As Control)
        Dim propertyInfo As PropertyInfo = GetType(Control).GetProperty("DoubleBuffered",
            BindingFlags.Instance Or BindingFlags.NonPublic)
        propertyInfo.SetValue(control, True, Nothing)
    End Sub

    Private Sub tbViewPrevious_Click(sender As Object, e As EventArgs) Handles tbViewPrevious.Click
        ViewPrevious()
    End Sub


    Private Sub tbViewRefresh_Click(sender As Object, e As EventArgs) Handles tbViewRefresh.Click
        ViewRefresh()
    End Sub

    Private Sub pnlPicmodeler_MouseWheel(sender As Object, e As MouseEventArgs) Handles pnlPicmodeler.MouseWheel

        ' Ctrl + Shift required

        If (ModifierKeys And Keys.Control) = 0 OrElse
       (ModifierKeys And Keys.Shift) = 0 Then Exit Sub

        Dim zoomFactor As Double =
        If(e.Delta > 0, 1.1, 1 / 1.1)

        ' Save the current view before changing
        SaveCurrentView()

        ZoomAtMouse(e.Location, zoomFactor)

    End Sub
    Public Sub ViewPart()

        If CurrentProductionJob Is Nothing Then Exit Sub

        Dim bounds As RectangleF = RectangleF.Empty
        Dim hasBounds As Boolean = False

        For Each sheet As JobSheet In CurrentProductionJob.JobSheets

            If sheet Is Nothing Then Continue For

            Dim mm As MM3 = sheet.ManufacturingModel
            If mm Is Nothing Then Continue For

            ' Part Geometry
            For Each part As Part In sheet.Parts

                If part Is Nothing Then Continue For

                Dim partBounds As RectangleF =
        HelperFunctions.GetGeoBounds(part.Geometry)

                If Not partBounds.IsEmpty Then

                    If hasBounds Then
                        bounds = RectangleF.Union(bounds, partBounds)
                    Else
                        bounds = partBounds
                        hasBounds = True
                    End If

                End If

            Next

            ' Manufacturing Geometry
            Dim manufacturingBounds As RectangleF =
            HelperFunctions.GetManufacturingBounds(
                mm.ManufacturingGeometry,
                CDbl(sheet.Length),
                CDbl(sheet.Width))

            If Not manufacturingBounds.IsEmpty Then

                If hasBounds Then
                    bounds = RectangleF.Union(
                    bounds,
                    manufacturingBounds)
                Else
                    bounds = manufacturingBounds
                    hasBounds = True
                End If

            End If

        Next

        If Not hasBounds Then Exit Sub

        If bounds.Width <= 0 OrElse bounds.Height <= 0 Then
            Exit Sub
        End If

        SaveViewIfChanged()

        Dim margin As Integer = 20

        Dim scaleX As Double =
        (panelWidth - 2 * margin) / bounds.Width

        Dim scaleY As Double =
        (panelHeight - 2 * margin) / bounds.Height

        Dim scale As Double = Math.Min(scaleX, scaleY)

        Dim offsetX As Double =
        margin - bounds.X * scale

        Dim offsetY As Double =
        panelHeight -
        (bounds.Y + bounds.Height) * scale -
        margin

        myTransform.Scale = scale
        myTransform.OffsetX = offsetX
        myTransform.OffsetY = offsetY

        RedrawAll()

    End Sub




    Private Sub ZoomAtMouse(mousePt As Point, zoomFactor As Double)

        Dim oldScale As Double = myTransform.Scale
        Dim newScale As Double = oldScale * zoomFactor

        ' Clamp scale if you want
        If newScale < 0.01 OrElse newScale > 1000 Then Exit Sub

        ' Get world point under mouse (using OLD transform)
        Dim worldPt As PointF =
        ScreenToWorld(mousePt, myTransform, pnlPicmodeler.ClientSize.Height)

        ' Apply new scale
        myTransform.Scale = newScale

        ' Recompute offsets so mouse stays fixed
        myTransform.OffsetX = mousePt.X - worldPt.X * newScale
        myTransform.OffsetY =
        pnlPicmodeler.ClientSize.Height - mousePt.Y - worldPt.Y * newScale

        RedrawAll()

    End Sub




    Private Sub Zoom(factor As Double)
        Dim cx As Double = panelWidth / 2
        Dim cy As Double = panelHeight / 2

        myTransform.OffsetX = cx + (myTransform.OffsetX - cx) * factor
        myTransform.OffsetY = cy + (myTransform.OffsetY - cy) * factor
        myTransform.Scale *= factor

        RedrawAll()
    End Sub

    Private Sub ZoomIn()
        SaveViewIfChanged()
        Zoom(1.25)
    End Sub

    Private Sub ZoomOut()
        SaveViewIfChanged()
        Zoom(0.8)
    End Sub

    Private Sub ZoomAtPoint(screenCenter As Point, zoomAmount As Single)
        ' Convert screen point to model coordinates
        Dim modelCenter As DxfPoint = ScreenToModel(screenCenter)

        ' Apply zoom
        _scale *= zoomAmount

        ' Optional: clamp scale to avoid extreme zoom
        _scale = Math.Max(0.01F, Math.Min(1000.0F, _scale))

        ' Recalculate offsets to keep the zoom centered on the chosen point
        _offsetX = screenCenter.X - (modelCenter.X - _minX) * _scale
        _offsetY = screenCenter.Y - (pnlPicmodeler.ClientSize.Height - modelCenter.Y - _minY) * _scale

        pnlPicmodeler.Invalidate()
    End Sub

    Private Sub tbViewZoomIn_Click(sender As Object, e As EventArgs) Handles tbViewZoomIn.Click
        Dim center As New Point(pnlPicmodeler.ClientSize.Width \ 2, pnlPicmodeler.ClientSize.Height \ 2)
        'ZoomIn(center)
        ZoomIn()
    End Sub

    Private Sub tbViewZoomOut_Click(sender As Object, e As EventArgs) Handles tbViewZoomOut.Click
        Dim center As New Point(pnlPicmodeler.ClientSize.Width \ 2, pnlPicmodeler.ClientSize.Height \ 2)
        ' ZoomOut(center)
        ZoomOut()


    End Sub

    Private Sub pnlPicmodeler_DoubleClick(sender As Object, e As EventArgs) Handles pnlPicmodeler.DoubleClick

        'ZoomIn(MousePosition)

    End Sub

    Public Sub ApplyFilterTolerance(
    entities As List(Of ImportedEntity),
    filterTol As Double)
        Dim LineLength As Double
        Dim ArcLength As Double

        For i As Integer = entities.Count - 1 To 0 Step -1
            Dim e = entities(i)

            Select Case e.GeometryType

                Case ImportedEntity.GeometryTypeEnum.Line
                    If e.Line Is Nothing Then Continue For
                    Dim length = GetLineLength(e.Line)
                    If length < filterTol Then entities.RemoveAt(i)

                Case ImportedEntity.GeometryTypeEnum.Arc
                    If e.Arc Is Nothing Then Continue For
                    Dim length = GetArcLength(e.Arc)
                    If length < filterTol Then entities.RemoveAt(i)

                Case ImportedEntity.GeometryTypeEnum.Circle
                    ' FilterTolerance does not apply to circles

            End Select
        Next
    End Sub

    Public Function GetLineLength(line As DxfLine) As Double
        Dim dx As Double = line.P2.X - line.P1.X
        Dim dy As Double = line.P2.Y - line.P1.Y
        Dim dz As Double = line.P2.Z - line.P1.Z

        Return Math.Sqrt(dx * dx + dy * dy + dz * dz)

    End Function

    ' Calculate circumference of a DXF Circle
    Public Function GetCircleCircumference(circle As DxfCircle) As Double
        Return 2 * Math.PI * circle.Radius
    End Function

    ' Calculate arc length of a DXF Arc
    Public Function GetArcLength(arc As DxfArc) As Double
        Dim theta As Double = arc.EndAngle - arc.StartAngle
        If theta < 0 Then theta += 360  ' Handle arcs crossing 0° (always counterclockwise in DXF)

        Return (theta / 360) * (2 * PI * arc.Radius)
    End Function

    Public Sub ApplyCleanTolerance(
    entities As List(Of ImportedEntity),
    cleanTol As Double)

        If entities Is Nothing OrElse entities.Count < 2 Then Return

        For i As Integer = 0 To entities.Count - 2
            Dim e1 = entities(i)

            For j As Integer = i + 1 To entities.Count - 1
                Dim e2 = entities(j)

                If Not String.Equals(e1.CAMLayer,
                     e2.CAMLayer,
                     StringComparison.OrdinalIgnoreCase) Then
                    Continue For
                End If

                '--------------------------------------------------
                ' Line - Line
                '--------------------------------------------------
                If e1.GeometryType = ImportedEntity.GeometryTypeEnum.Line AndAlso
               e2.GeometryType = ImportedEntity.GeometryTypeEnum.Line Then

                    CleanLineLine(e1.Line, e2.Line, cleanTol)
                End If

                '--------------------------------------------------
                ' Line - Arc
                '--------------------------------------------------
                If e1.GeometryType = ImportedEntity.GeometryTypeEnum.Line AndAlso
               e2.GeometryType = ImportedEntity.GeometryTypeEnum.Arc Then

                    CleanLineArc(e1.Line, e2.Arc, cleanTol)
                End If

                If e1.GeometryType = ImportedEntity.GeometryTypeEnum.Arc AndAlso
               e2.GeometryType = ImportedEntity.GeometryTypeEnum.Line Then

                    CleanLineArc(e2.Line, e1.Arc, cleanTol)
                End If

                '--------------------------------------------------
                ' Arc - Arc
                '--------------------------------------------------
                If e1.GeometryType = ImportedEntity.GeometryTypeEnum.Arc AndAlso
               e2.GeometryType = ImportedEntity.GeometryTypeEnum.Arc Then

                    CleanArcArc(e1.Arc, e2.Arc, cleanTol)
                End If

            Next
        Next
    End Sub

    Private Function Distance(
    p1 As PointF,
    p2 As PointD) As Double

        Dim dx As Double = CDbl(p1.X) - p2.X
        Dim dy As Double = CDbl(p1.Y) - p2.Y

        Return Math.Sqrt(dx * dx + dy * dy)

    End Function

    Private Function Distance(p1 As DxfPoint, p2 As DxfPoint) As Double
        Dim dx = p2.X - p1.X
        Dim dy = p2.Y - p1.Y
        Dim dz = p2.Z - p1.Z
        Return Math.Sqrt(dx * dx + dy * dy + dz * dz)
    End Function

    Private Sub SnapPoints(ByRef p1 As DxfPoint, ByRef p2 As DxfPoint)
        Dim mx = (p1.X + p2.X) / 2.0
        Dim my = (p1.Y + p2.Y) / 2.0
        Dim mz = (p1.Z + p2.Z) / 2.0

        p1 = New DxfPoint(mx, my, mz)
        p2 = New DxfPoint(mx, my, mz)
    End Sub

    Private Sub CleanLineLine(
    l1 As DxfLine,
    l2 As DxfLine,
    tol As Double)

        If Distance(l1.P2, l2.P1) < tol Then
            SnapPoints(l1.P2, l2.P1)
        End If

        If Distance(l1.P1, l2.P2) < tol Then
            SnapPoints(l1.P1, l2.P2)
        End If

        If Distance(l1.P1, l2.P1) < tol Then
            SnapPoints(l1.P1, l2.P1)
        End If

        If Distance(l1.P2, l2.P2) < tol Then
            SnapPoints(l1.P2, l2.P2)
        End If
    End Sub

    Private Sub CleanLineArc(
    line As DxfLine,
    arc As DxfArc,
    tol As Double)

        Dim arcStart = GetArcStartPoint(arc)
        Dim arcEnd = GetArcEndPoint(arc)

        If Distance(line.P1, arcStart) < tol Then
            SnapPoints(line.P1, arcStart)
            SnapArcStartPoint(arc, arcStart)
        End If

        If Distance(line.P2, arcStart) < tol Then
            SnapPoints(line.P2, arcStart)
            SnapArcStartPoint(arc, arcStart)
        End If

        If Distance(line.P1, arcEnd) < tol Then
            SnapPoints(line.P1, arcEnd)
            SnapArcEndPoint(arc, arcEnd)
        End If

        If Distance(line.P2, arcEnd) < tol Then
            SnapPoints(line.P2, arcEnd)
            SnapArcEndPoint(arc, arcEnd)
        End If
    End Sub

    Private Sub CleanArcArc(
    a1 As DxfArc,
    a2 As DxfArc,
    tol As Double)

        Dim a1s = GetArcStartPoint(a1)
        Dim a1e = GetArcEndPoint(a1)
        Dim a2s = GetArcStartPoint(a2)
        Dim a2e = GetArcEndPoint(a2)

        If Distance(a1e, a2s) < tol Then
            SnapPoints(a1e, a2s)
            SnapArcEndPoint(a1, a1e)
            SnapArcStartPoint(a2, a2s)
        End If

        If Distance(a1s, a2e) < tol Then
            SnapPoints(a1s, a2e)
            SnapArcStartPoint(a1, a1s)
            SnapArcEndPoint(a2, a2e)
        End If
    End Sub

    Private Function GetArcStartPoint(arc As DxfArc) As DxfPoint
        Dim ang = arc.StartAngle * Math.PI / 180.0
        Return New DxfPoint(
        arc.Center.X + arc.Radius * Math.Cos(ang),
        arc.Center.Y + arc.Radius * Math.Sin(ang),
        arc.Center.Z)
    End Function

    Private Function GetArcEndPoint(arc As DxfArc) As DxfPoint
        Dim ang = arc.EndAngle * Math.PI / 180.0
        Return New DxfPoint(
        arc.Center.X + arc.Radius * Math.Cos(ang),
        arc.Center.Y + arc.Radius * Math.Sin(ang),
        arc.Center.Z)
    End Function

    Private Sub SnapArcStartPoint(arc As DxfArc, target As DxfPoint)
        ' Compute new StartAngle based on target point
        Dim dx = target.X - arc.Center.X
        Dim dy = target.Y - arc.Center.Y
        arc.StartAngle = Math.Atan2(dy, dx) * 180.0 / Math.PI
    End Sub

    Private Sub SnapArcEndPoint(arc As DxfArc, target As DxfPoint)
        ' Compute new EndAngle based on target point
        Dim dx = target.X - arc.Center.X
        Dim dy = target.Y - arc.Center.Y
        arc.EndAngle = Math.Atan2(dy, dx) * 180.0 / Math.PI
    End Sub

    ' Returns a list of endpoint pairs that are within gapTol
    '-------------------------------------------------
    ' Apply gap tolerance: store _gapPairs as points
    '-------------------------------------------------
    '-------------------------------------------------
    ' Apply gap tolerance to entity list
    '-------------------------------------------------
    Public Function ApplyGapTolerance(entities As List(Of ImportedEntity),
                                  gapTolerance As Double) As List(Of Tuple(Of ImportedEntity, ImportedEntity))
        ' Compute pairs that are within gap tolerance
        Dim gapPairs = ComputeGapPairs(entities, gapTolerance)

        ' This is where you could optionally "snap" entities together or store the pairs
        ' For now, just return the list
        Return gapPairs
    End Function

    '-------------------------------------------------
    ' Helper: get "start point" of an entity
    '-------------------------------------------------
    Private Function GetEntityStartPoint(e As ImportedEntity) As DxfPoint
        Select Case e.GeometryType
            Case ImportedEntity.GeometryTypeEnum.Line
                Return e.Line.P1
            Case ImportedEntity.GeometryTypeEnum.Arc
                ' Return start point of arc (compute from center, radius, start angle)
                Dim rad As Double = e.Arc.StartAngle * Math.PI / 180.0
                Return New DxfPoint(
                e.Arc.Center.X + e.Arc.Radius * Math.Cos(rad),
                e.Arc.Center.Y + e.Arc.Radius * Math.Sin(rad),
                0
            )
            Case ImportedEntity.GeometryTypeEnum.Circle
                ' Arbitrarily pick a point on circle as "start"
                Return New DxfPoint(e.Circle.Center.X + e.Circle.Radius, e.Circle.Center.Y, 0)
            Case Else
                Return New DxfPoint(0, 0, 0)
        End Select
    End Function


    '-------------------------------------------------
    ' Helper: compute minimal distance between 2 entities
    '-------------------------------------------------
    Private Function MinDistanceBetweenEntities(e1 As ImportedEntity, e2 As ImportedEntity) As Double
        ' Very simple approach: use start points
        Dim p1 = GetEntityStartPoint(e1)
        Dim p2 = GetEntityStartPoint(e2)

        Dim dx = p1.X - p2.X
        Dim dy = p1.Y - p2.Y
        Dim dz = p1.Z - p2.Z

        Return Math.Sqrt(dx * dx + dy * dy + dz * dz)
    End Function

    Private Function GetEndpoints(ent As ImportedEntity) As List(Of DxfPoint)
        Dim pts As New List(Of DxfPoint)

        Select Case ent.GeometryType
            Case ImportedEntity.GeometryTypeEnum.Line
                pts.Add(ent.Line.P1)
                pts.Add(ent.Line.P2)

            Case ImportedEntity.GeometryTypeEnum.Arc
                pts.Add(GetArcStartPoint(ent.Arc))
                pts.Add(GetArcEndPoint(ent.Arc))

            Case ImportedEntity.GeometryTypeEnum.Circle
                ' Circles are continuous; optionally skip or include a representative point
                ' pts.Add(ent.Circle.Center)  ' usually ignored for profile chaining
        End Select

        Return pts
    End Function

    '-----------------------------------------
    ' Build all profiles based on gap pairs
    '-----------------------------------------
    Public Function BuildProfiles(entities As List(Of ImportedEntity), gapTol As Double) As List(Of List(Of ImportedEntity))

        Dim profiles As New List(Of List(Of ImportedEntity))()
        Dim visited As New HashSet(Of ImportedEntity)()
        Dim gapPairs As List(Of Tuple(Of ImportedEntity, ImportedEntity)) = ComputeGapPairs(entities, gapTol)

        For Each e As ImportedEntity In entities
            If visited.Contains(e) Then Continue For

            Dim profile As New List(Of ImportedEntity)()
            Dim stack As New Stack(Of ImportedEntity)()
            stack.Push(e)

            While stack.Count > 0
                Dim current As ImportedEntity = stack.Pop()
                If visited.Contains(current) Then Continue While

                visited.Add(current)
                profile.Add(current)

                ' Add connected entities from gapPairs
                For Each pair As Tuple(Of ImportedEntity, ImportedEntity) In gapPairs
                    If pair.Item1 Is current AndAlso Not visited.Contains(pair.Item2) Then
                        stack.Push(pair.Item2)
                    ElseIf pair.Item2 Is current AndAlso Not visited.Contains(pair.Item1) Then
                        stack.Push(pair.Item1)
                    End If
                Next
            End While

            profiles.Add(profile)
        Next

        Return profiles
    End Function



    '-----------------------------------------
    ' Assign CW/CCW directions to profiles
    '-----------------------------------------
    '-----------------------------------------
    ' Assign CW/CCW directions to CadEntity profiles
    '-----------------------------------------
    Public Sub AssignProfileDirections(
    profiles As List(Of List(Of CadEntity)),
    directionSetting As String)

        'For Each profile As List(Of CadEntity) In profiles

        '    Select Case directionSetting.ToLower()

        '        Case "cw"
        '            For Each e As CadEntity In profile
        '                e.WindingDirection = "CW"
        '            Next

        '        Case "ccw"
        '            For Each e As CadEntity In profile
        '                e.WindingDirection = "CCW"
        '            Next

        '        Case "auto"
        '            ' Signed area determines orientation
        '            Dim signedArea As Double = ComputeSignedArea(profile)

        '            ' Positive area → CCW, Negative → CW
        '            Dim profileDirection As String =
        '            If(signedArea >= 0, "CCW", "CW")

        '            For Each e As CadEntity In profile
        '                e.WindingDirection = profileDirection
        '            Next

        '    End Select

        'Next
    End Sub


    'Private Function ComputeProfileCentroid(profile As List(Of ImportedEntity)) As DxfPoint
    '    ' Simple average of all entity points
    '    Dim sumX As Double = 0
    '    Dim sumY As Double = 0
    '    Dim count As Integer = 0

    '    For Each e As ImportedEntity In profile
    '        Dim endpoints = CamBuilder.GetEntityEndpoints(e)
    '        sumX += endpoints.Item1.X + endpoints.Item2.X
    '        sumY += endpoints.Item1.Y + endpoints.Item2.Y
    '        count += 2
    '    Next


    '    Return New DxfPoint(sumX / count, sumY / count, 0)
    'End Function


    Private Function PointInsideProfile(pt As PointF, profile As List(Of ImportedEntity)) As Boolean
        Dim crossings As Integer = 0
        Dim points As New List(Of PointF)

        ' Build points list from profile
        For Each ent In profile
            Select Case ent.GeometryType
                Case ImportedEntity.GeometryTypeEnum.Line
                    points.Add(New PointF(CSng(ent.Line.P1.X), CSng(ent.Line.P1.Y)))
                    points.Add(New PointF(CSng(ent.Line.P2.X), CSng(ent.Line.P2.Y)))

                Case ImportedEntity.GeometryTypeEnum.Arc
                    ' Approximate arc with center point only (simpler)
                    points.Add(New PointF(CSng(ent.Arc.Center.X), CSng(ent.Arc.Center.Y)))

                Case ImportedEntity.GeometryTypeEnum.Circle
                    points.Add(New PointF(CSng(ent.Circle.Center.X), CSng(ent.Circle.Center.Y)))
            End Select
        Next

        ' Remove duplicates
        points = points.Distinct().ToList()

        ' Ray-casting
        Dim n As Integer = points.Count
        For i As Integer = 0 To n - 1
            Dim j As Integer = (i + 1) Mod n
            If (((points(i).Y > pt.Y) Xor (points(j).Y > pt.Y)) AndAlso
                 (pt.X < ((points(j).X - points(i).X) * (pt.Y - points(i).Y) / (points(j).Y - points(i).Y) + points(i).X))) Then
                crossings += 1
            End If
        Next

        Return (crossings Mod 2) = 1
    End Function

    Private Sub pnlPicmodeler_MouseEnter(sender As Object, e As EventArgs) Handles pnlPicmodeler.MouseEnter
        pnlPicmodeler.Focus()

    End Sub


    '    Private Function ScreenToWorld(
    '    pt As Point,
    '    vt As ViewTransform,
    '    panelHeight As Integer
    ') As PointF

    '        Dim worldX As Single =
    '        CSng((pt.X - vt.OffsetX) / vt.Scale)

    '        Dim worldY As Single =
    '        CSng((panelHeight - pt.Y - vt.OffsetY) / vt.Scale)

    '        Return New PointF(worldX, worldY)

    '    End Function
    Private Function ScreenToWorld(pt As PointF, vt As ViewTransform, panelHeight As Integer) As PointF

        Dim worldX As Single =
        CSng((pt.X - vt.OffsetX) / vt.Scale)

        Dim worldY As Single =
        CSng((panelHeight - pt.Y - vt.OffsetY) / vt.Scale)

        Return New PointF(worldX, worldY)

    End Function


    Private Function F(v As Double) As String
        Return v.ToString("0.###")
    End Function

    Private Sub pnlPicmodeler_MouseLeave(sender As Object, e As EventArgs) Handles pnlPicmodeler.MouseLeave
        If _inquireMode Then
            entityTip.Hide(pnlPicmodeler)
        End If

        pnlPicmodeler.Cursor = If(_inquireMode, Cursors.Help, Cursors.Default)
    End Sub

    Private Sub bbInquire_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbInquire.ItemClick
        ShowEntityPropertiesForm()

    End Sub
    Private Sub frmMain_KeyDown(
    sender As Object,
    e As KeyEventArgs) Handles Me.KeyDown

        Select Case e.KeyCode
            Case Keys.Delete

                If DeleteSelectedEntities() Then
                    e.Handled = True
                    e.SuppressKeyPress = True
                End If

                Return
            Case Keys.Escape

                ' Preserve existing Inquire Mode behavior.
                If _inquireMode Then

                    ExitInquireMode()

                    e.Handled = True
                    e.SuppressKeyPress = True
                    Return

                End If
                ' Exit Measure mode or clear a retained measurement.
                If _currentTool = "Measure" OrElse _measureVisible Then

                    _isMeasuring = False
                    _measureVisible = False
                    _measureTooltip = String.Empty

                    If _currentTool = "Measure" Then
                        _currentTool = "None"

                        pnlPicmodeler.Cursor = Cursors.Default
                        pnlPicmodeler.Invalidate()

                        e.Handled = True
                        e.SuppressKeyPress = True
                        Return
                    End If

                    pnlPicmodeler.Invalidate()

                End If



                ' Exit persistent Window Selection mode.
                If _selectWindowActive AndAlso
               _currentTool = "SelectWindow" Then

                    _selectWindowActive = False

                    _selectWindowStart = System.Drawing.Point.Empty
                    _selectWindowEnd = System.Drawing.Point.Empty

                    _currentTool = ""

                    pnlPicmodeler.Cursor = Cursors.Default
                    pnlPicmodeler.Invalidate()

                    e.Handled = True
                    e.SuppressKeyPress = True
                    Return

                End If

        End Select

    End Sub

    Private ReadOnly Property IsInquireMode As Boolean
        Get
            Return _inquireMode
        End Get
    End Property

    Private Sub ExitInquireMode()
        _inquireMode = False

        entityTip.Hide(pnlPicmodeler)
        pnlPicmodeler.Cursor = Cursors.Default
        pnlPicmodeler.Invalidate()
    End Sub


    ' ------------------------------
    ' From ImportedEntity
    ' ------------------------------
    Private Sub SetupPanelHandlers()
        ' Redraw when panel is created
        AddHandler pnlPicmodeler.HandleCreated, Sub() RedrawAll()

        ' Redraw on panel resize
        AddHandler pnlPicmodeler.Resize, Sub() RedrawAll()

        ' Optional: force redraw when invalidated (e.g., uncovered)
        'AddHandler pnlPicmodeler.Invalidated, Sub() RedrawAll()
    End Sub

    Private Sub bbViewFull_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbViewFull.ItemClick
        ViewFull()

    End Sub

    Private Sub ApplyViewWindow(p1 As Point, p2 As Point)

        Const margin As Integer = 20

        Dim viewWidth As Integer = pnlPicmodeler.ClientSize.Width
        Dim viewHeight As Integer = pnlPicmodeler.ClientSize.Height

        If viewWidth <= 2 * margin OrElse
       viewHeight <= 2 * margin Then Return

        Dim oldScale As Double = myTransform.Scale

        If Double.IsNaN(oldScale) OrElse
       Double.IsInfinity(oldScale) OrElse
       oldScale <= 0.0 Then Return

        Dim pixelWidth As Double =
        Math.Abs(CDbl(p2.X) - p1.X)

        Dim pixelHeight As Double =
        Math.Abs(CDbl(p2.Y) - p1.Y)

        'Reject accidental clicks and degenerate windows.
        If pixelWidth < 2.0 OrElse
       pixelHeight < 2.0 Then Return

        'Calculate world coordinates in Double precision.
        Dim minX As Double =
        (Math.Min(p1.X, p2.X) - myTransform.OffsetX) /
        oldScale

        Dim minY As Double =
        (viewHeight - Math.Max(p1.Y, p2.Y) -
         myTransform.OffsetY) / oldScale

        Dim worldWidth As Double = pixelWidth / oldScale
        Dim worldHeight As Double = pixelHeight / oldScale

        Dim scaleX As Double =
        (viewWidth - 2 * margin) / worldWidth

        Dim scaleY As Double =
        (viewHeight - 2 * margin) / worldHeight

        Dim newScale As Double = Math.Min(scaleX, scaleY)

        If Double.IsNaN(newScale) OrElse
       Double.IsInfinity(newScale) OrElse
       newScale <= 0.0 Then Return

        Dim newOffsetX As Double =
        margin - minX * newScale

        Dim newOffsetY As Double =
        margin - minY * newScale

        If Double.IsNaN(newOffsetX) OrElse
       Double.IsNaN(newOffsetY) OrElse
       Double.IsInfinity(newOffsetX) OrElse
       Double.IsInfinity(newOffsetY) Then Return

        'Save the previous view BEFORE changing it.
        SaveCurrentView()

        myTransform = New ViewTransform With {
        .Scale = newScale,
        .OffsetX = newOffsetX,
        .OffsetY = newOffsetY
    }

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub bbViewWindow_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbViewWindow.ItemClick
        _currentTool = "ViewWindow"
    End Sub

    Private Sub SaveCurrentView()

        _viewHistory.Push(CloneViewTransform(myTransform))

        _redoHistory.Clear()

    End Sub



    Private Function AreTransformsEqual(a As ViewTransform, b As ViewTransform) As Boolean
        Const epsilon As Double = 0.0001
        Return Math.Abs(a.Scale - b.Scale) < epsilon AndAlso
           Math.Abs(a.OffsetX - b.OffsetX) < epsilon AndAlso
           Math.Abs(a.OffsetY - b.OffsetY) < epsilon
    End Function

    Private Function CloneViewTransform(vt As ViewTransform) As ViewTransform
        Return New ViewTransform With {
        .Scale = vt.Scale,
        .OffsetX = vt.OffsetX,
        .OffsetY = vt.OffsetY
    }
    End Function

    Private Sub SaveViewIfChanged()
        ' Compare the current transform with the last saved one
        If _viewHistory.Count = 0 OrElse Not AreTransformsEqual(myTransform, _viewHistory.Peek()) Then
            SaveCurrentView()
        End If
    End Sub

    Private Sub DrawOverlayText(g As Graphics, text As String, anchor As PointF)

        Using f As New Font("Segoe UI", 9),
          bg As New SolidBrush(System.Drawing.Color.FromArgb(200, System.Drawing.Color.LightYellow)),
          fg As New SolidBrush(System.Drawing.Color.Black)

            Dim size = g.MeasureString(text, f)
            Dim r As New RectangleF(anchor.X + 8, anchor.Y + 8, size.Width + 6, size.Height + 4)

            g.FillRectangle(bg, r)
            g.DrawRectangle(Pens.Black, Rectangle.Round(r))
            g.DrawString(text, f, fg, r.Left + 3, r.Top + 2)
        End Using


    End Sub
    Private Sub DrawSnapIndicator(
    g As Graphics,
    snap As SnapResult)

        If g Is Nothing Then
            Return
        End If

        Dim pt As PointF = WorldToScreen(
        snap.WorldPointD.X,
        snap.WorldPointD.Y,
        myTransform,
        pnlPicmodeler.ClientSize.Height)

        ' Hot Spot marker size in screen pixels.
        Dim markerSize As Single = 10.0F

        Dim halfSize As Single = markerSize / 2.0F

        Dim rect As New RectangleF(
        pt.X - halfSize,
        pt.Y - halfSize,
        markerSize,
        markerSize)

        Using pen As New Pen(System.Drawing.Color.Yellow, 2.0F)
            g.DrawRectangle(
            pen,
            rect.X,
            rect.Y,
            rect.Width,
            rect.Height)
        End Using

    End Sub


    Private Sub CancelMeasure()
        _isMeasuring = False

        pnlPicmodeler.Invalidate()
    End Sub
    Private Sub ConsiderManufacturingHoleSnap(
    candidate As PointD,
    mouseWorld As PointF,
    toleranceWorld As Single,
    ByRef closestSnap As SnapResult?,
    ByRef closestDistance As Double)

        Dim distance As Double =
        Me.Distance(mouseWorld, candidate)

        If Double.IsNaN(distance) OrElse
       Double.IsInfinity(distance) Then

            Return

        End If

        If distance > toleranceWorld OrElse
       distance >= closestDistance Then

            Return

        End If

        closestDistance = distance

        closestSnap = New SnapResult With {
        .Type = SnapType.Center,
        .WorldPointD = candidate,
        .Entity = Nothing,
        .Distance = distance
    }

    End Sub
    Private Sub ConsiderManufacturingContourSnap(
    candidate As PointD,
    snapKind As SnapType,
    mouseWorld As PointF,
    toleranceWorld As Single,
    ByRef closestSnap As SnapResult?,
    ByRef closestDistance As Double)

        Dim distance As Double =
        Me.Distance(mouseWorld, candidate)

        If Double.IsNaN(distance) OrElse
       Double.IsInfinity(distance) Then

            Return

        End If

        If distance > toleranceWorld OrElse
       distance >= closestDistance Then

            Return

        End If

        closestDistance = distance

        closestSnap = New SnapResult With {
        .Type = snapKind,
        .WorldPointD = candidate,
        .Entity = Nothing,
        .Distance = distance
    }

    End Sub
    Private Function GetManufacturingContourSnap(
    mouseWorld As PointF,
    toleranceWorld As Single) As SnapResult?

        Dim closestSnap As SnapResult? = Nothing
        Dim closestDistance As Double = Double.MaxValue

        If CurrentProductionJob Is Nothing OrElse
       CurrentProductionJob.JobSheets Is Nothing Then

            Return Nothing
        End If

        For Each sheet As JobSheet In CurrentProductionJob.JobSheets

            If sheet Is Nothing OrElse
           sheet.ManufacturingModel Is Nothing OrElse
           sheet.ManufacturingModel.ManufacturingGeometry Is Nothing Then

                Continue For
            End If

            For Each feature As MachiningFeature In
            sheet.ManufacturingModel.ManufacturingGeometry

                Dim contour As ContourFeature =
                TryCast(feature, ContourFeature)

                If contour Is Nothing OrElse
               contour.Path Is Nothing OrElse
               contour.Path.Segments Is Nothing Then

                    Continue For
                End If

                For Each segment As IPathSegment In contour.Path.Segments

                    Dim line As LineSegment2D =
                    TryCast(segment, LineSegment2D)

                    If line Is Nothing Then Continue For

                    ' Start endpoint.
                    ' Start endpoint.
                    ConsiderManufacturingContourSnap(
                        line.StartPointD,
                        SnapType.Endpoint,
                        mouseWorld,
                        toleranceWorld,
                        closestSnap,
                        closestDistance)

                    ' End endpoint.
                    ' End endpoint.
                    ConsiderManufacturingContourSnap(
                        line.EndPointD,
                        SnapType.Endpoint,
                        mouseWorld,
                        toleranceWorld,
                        closestSnap,
                        closestDistance)

                    ' Midpoint.
                    ' Midpoint.
                    Dim midpoint As New PointD(
                        (line.StartPointD.X +
                         line.EndPointD.X) / 2.0R,
                        (line.StartPointD.Y +
                         line.EndPointD.Y) / 2.0R)

                    ConsiderManufacturingContourSnap(
                            midpoint,
                            SnapType.Midpoint,
                            mouseWorld,
                            toleranceWorld,
                            closestSnap,
                            closestDistance)

                Next

            Next

        Next

        Return closestSnap

    End Function

    Private Function GetManufacturingHoleSnap(
    mouseWorld As PointF,
    toleranceWorld As Single) As SnapResult?

        Dim closestSnap As SnapResult? = Nothing
        Dim closestDistance As Double = Double.MaxValue

        If CurrentProductionJob Is Nothing Then
            Return Nothing
        End If

        For Each sheet As JobSheet In CurrentProductionJob.JobSheets

            If sheet Is Nothing OrElse
           sheet.ManufacturingModel Is Nothing Then

                Continue For
            End If

            For Each feature As MachiningFeature In
            sheet.ManufacturingModel.ManufacturingGeometry

                If TypeOf feature Is HoleFeature Then

                    Dim hole = DirectCast(feature, HoleFeature)

                    ConsiderManufacturingHoleSnap(
                            New PointD(hole.X, hole.Y),
                            mouseWorld,
                            toleranceWorld,
                            closestSnap,
                            closestDistance)

                ElseIf HolePatternGeometry.IsHoleArrangement(feature) Then

                    For Each holeCenter As PointD In
                    HolePatternGeometry.GetArrangementPoints(
                        feature,
                        matLength,
                        matWidth)

                        ConsiderManufacturingHoleSnap(
                                holeCenter,
                                mouseWorld,
                                toleranceWorld,
                                closestSnap,
                                closestDistance)

                    Next

                End If

            Next

        Next

        Return closestSnap

    End Function



    Private Function GetActiveSnap(
    mouseScreen As Point,
    tolScreenPx As Single
) As SnapResult?

        Dim mouseWorld As PointF =
        ScreenToWorld(
            mouseScreen,
            myTransform,
            pnlPicmodeler.ClientSize.Height)

        If myTransform.Scale <= 0.0F Then
            Return Nothing
        End If

        Dim tolWorld As Single =
        tolScreenPx / myTransform.Scale

        Dim cadSnap As SnapResult? = Nothing

        If _hotSpotManager IsNot Nothing Then

            Dim hotSpot As HotSpot =
            _hotSpotManager.FindHotSpot(
                mouseWorld,
                tolWorld)

            If hotSpot IsNot Nothing Then

                Dim result As New SnapResult

                Select Case hotSpot.Type
                    Case HotSpotType.Endpoint
                        result.Type = SnapType.Endpoint

                    Case HotSpotType.Midpoint
                        result.Type = SnapType.Midpoint

                    Case HotSpotType.Center
                        result.Type = SnapType.Center

                    Case HotSpotType.Intersection
                        result.Type = SnapType.Intersection

                    Case HotSpotType.Quadrant
                        result.Type = SnapType.Quadrant

                    Case Else
                        result.Type = SnapType.None
                End Select

                If result.Type <> SnapType.None Then

                   result.WorldPointD = hotSpot.WorldPointD
                    result.Entity = hotSpot.Entity1
                    result.Distance =
                        Distance(mouseWorld, hotSpot.WorldPointD)

                    cadSnap = result

                End If

            End If

        End If

        Dim manufacturingSnap As SnapResult? =
        GetManufacturingHoleSnap(
            mouseWorld,
            tolWorld)

        Dim contourSnap As SnapResult? =
    GetManufacturingContourSnap(
        mouseWorld,
        tolWorld)

        If contourSnap.HasValue Then

            If Not manufacturingSnap.HasValue OrElse
       contourSnap.Value.Distance <
       manufacturingSnap.Value.Distance Then

                manufacturingSnap = contourSnap

            End If

        End If

        If Not cadSnap.HasValue Then
            Return manufacturingSnap
        End If

        If Not manufacturingSnap.HasValue Then
            Return cadSnap
        End If

        If manufacturingSnap.Value.Distance <
       cadSnap.Value.Distance Then

            Return manufacturingSnap
        End If

        Return cadSnap

    End Function


    Private Sub tbSelect_HotDot_Click(sender As Object, e As EventArgs) Handles tbSelect_HotDot.Click


        _hotSpotEnabled = Not _hotSpotEnabled

        tbSelect_HotDot.Checked = _hotSpotEnabled

        If Not _hotSpotEnabled Then
            _activeSnap = Nothing
            _snapScreenPoint = Nothing
            pnlPicmodeler.Cursor = Cursors.Default
        End If

        pnlPicmodeler.Invalidate()

    End Sub
    Private Sub DrawMeasureLine(
    startPt As PointD,
    endPt As PointD,
    g As Graphics)

        ' Convert world coordinates to screen coordinates.
        Dim p1 = WorldToScreen(
        startPt.X,
        startPt.Y,
        myTransform,
        pnlPicmodeler.ClientSize.Height)

        Dim p2 = WorldToScreen(
        endPt.X,
        endPt.Y,
        myTransform,
        pnlPicmodeler.ClientSize.Height)

        Using pen As New Pen(System.Drawing.Color.Red, 1)
            g.DrawLine(pen, p1, p2)
        End Using

    End Sub

    Public Sub ClearMeasurement()

        _isMeasuring = False
        _measureVisible = False
        _measureTooltip = String.Empty

        If _currentTool = "Measure" Then
            _currentTool = "None"
        End If

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub DrawRubberBand(startPt As Point, endPt As Point, g As Graphics)
        Using pen As New Pen(System.Drawing.Color.Blue, 1)
            pen.DashStyle = Drawing2D.DashStyle.Dash
            g.DrawRectangle(pen, Math.Min(startPt.X, endPt.X),
                             Math.Min(startPt.Y, endPt.Y),
                             Math.Abs(endPt.X - startPt.X),
                             Math.Abs(endPt.Y - startPt.Y))
        End Using
    End Sub

    Private Sub bbZoomToPart_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbZoomToPart.ItemClick
        ViewPart()

    End Sub

    Private Sub iExit_ItemClick(sender As Object, e As ItemClickEventArgs) Handles iExit.ItemClick
        End
    End Sub


    'Private Function GetHoverDrawable() As DxfDrawable

    '    If _hoverEntity Is Nothing Then Return Nothing

    '    Return _hoverEntity.drawable

    'End Function

    Private Sub tbSelect_Enable_Click(
    sender As Object,
    e As EventArgs
    ) Handles tbSelect_Enable.Click

        ' Normal selection is not permitted during
        ' Chain or Unchain.

        If IsChainPanelVisible() OrElse
   IsUnchainPanelVisible() Then

            tbSelect_Enable.Checked = False

            _selectionEnabled = False
            _selectionMode = Nothing

            UpdateSelectionIcons()

            pnlPicmodeler.Invalidate()

            Return

        End If

        ' Normal selection is not permitted during Fillet.
        If _filletForm IsNot Nothing AndAlso
        Not _filletForm.IsDisposed AndAlso
        _filletForm.Visible AndAlso
        dpModify.Visible AndAlso
        dpModify.Text = "Fillet" Then

            tbSelect_Enable.Checked = False
            _selectionEnabled = False
            _selectionMode = Nothing

            UpdateSelectionIcons()
            pnlPicmodeler.Invalidate()

            Return

        End If

        _selectionEnabled = tbSelect_Enable.Checked

        If Not _selectionEnabled Then
            _selectionMode = Nothing
        End If

        UpdateSelectionIcons()
        pnlPicmodeler.Invalidate()

    End Sub
    Private Sub tbSelect_Lines_Click(sender As Object, e As EventArgs) Handles tbSelect_Lines.Click

        ' Disable Profile selection.
        _profileSelectionEnabled = False

        ' Toggle Line selection.
        _selectionFilter = CType(
        CInt(_selectionFilter) Xor CInt(SelectionFilter.Line),
        SelectionFilter)

        UpdateSelectionIcons()

        pnlPicmodeler.Invalidate()

    End Sub
    Private Sub tbSelect_Arcs_Click(sender As Object, e As EventArgs) Handles tbSelect_Arcs.Click

        _profileSelectionEnabled = False

        _selectionFilter = CType(CInt(_selectionFilter) Xor CInt(SelectionFilter.Arc), SelectionFilter)

        UpdateSelectionIcons()

        pnlPicmodeler.Invalidate()


    End Sub


    Private Sub OnHoverChanged(ent As isSelectable)

        pnlPicmodeler.Invalidate()

    End Sub


    'Public Sub SelectAllByFilter(
    ' selectionMode As GeometryTypeEnum?,
    ' selectionFilter As SelectionFilter,
    ' profileSelectionEnabled As Boolean)

    '    '-----------------------------------------
    '    ' Native profile selection
    '    '-----------------------------------------
    '    If profileSelectionEnabled Then

    '        If _geoProfiles IsNot Nothing Then

    '            For Each profile As GeoProfile In _geoProfiles

    '                If profile Is Nothing Then
    '                    Continue For
    '                End If

    '                _selected.Add(profile)
    '                profile.IsSelected = True

    '            Next

    '        End If

    '    Else

    '        '-----------------------------------------
    '        ' Native primitive selection
    '        '-----------------------------------------
    '        If _geoEntities IsNot Nothing Then

    '            For Each ent As GeoEntity In _geoEntities

    '                If ent Is Nothing Then
    '                    Continue For
    '                End If

    '                '-----------------------------------------
    '                ' Filter by requested geometry type
    '                '-----------------------------------------
    '                If selectionMode.HasValue Then

    '                    Dim typeMatches As Boolean = False

    '                    Select Case selectionMode.Value

    '                        Case GeometryTypeEnum.Line
    '                            typeMatches = TypeOf ent Is GeoLine

    '                        Case GeometryTypeEnum.Circle
    '                            typeMatches = TypeOf ent Is GeoCircle

    '                        Case GeometryTypeEnum.Arc
    '                            typeMatches = TypeOf ent Is GeoArc

    '                        Case GeometryTypeEnum.Point
    '                            typeMatches = TypeOf ent Is GeoPoint

    '                    End Select

    '                    If Not typeMatches Then
    '                        Continue For
    '                    End If

    '                End If

    '                '-----------------------------------------
    '                ' Apply native selection filter
    '                '-----------------------------------------
    '                If Not IsEntityAllowedBySelectionFilter(
    '                    ent,
    '                    selectionFilter) Then

    '                    Continue For

    '                End If

    '                '-----------------------------------------
    '                ' Add entity to selection
    '                '-----------------------------------------
    '                _selected.Add(ent)
    '                ent.IsSelected = True

    '            Next

    '        End If

    '    End If

    '    '-----------------------------------------
    '    ' Notify selection listeners
    '    '-----------------------------------------
    'RaiseEvent SelectionChanged(_selected)

    'End Sub

    Private Sub tbSelect_RemoveAll_Click(sender As Object, e As EventArgs) Handles tbSelect_RemoveAll.Click
        _selectionManager.Clear()
        pnlPicmodeler.Invalidate()
    End Sub
    Private Sub tbSelect_ByWindow_Click(sender As Object, e As EventArgs) Handles tbSelect_ByWindow.Click

        ' Activate Select By Window.
        _selectWindowActive = True

        ' Clear any previous selection-window rectangle.
        _selectWindowStart = System.Drawing.Point.Empty
        _selectWindowEnd = System.Drawing.Point.Empty

        ' Select By Window is a selection operation, not View Window.
        _currentTool = "SelectWindow"

        pnlPicmodeler.Cursor = Cursors.Cross
        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub tbSelect_Command_Click(sender As Object, e As EventArgs) Handles tbSelect_Command.Click

    End Sub

    Private Sub tbSelect_Features_Click(sender As Object, e As EventArgs) Handles tbSelect_Features.Click

    End Sub

    Private Sub tbSelect_Holes_Click(sender As Object, e As EventArgs) Handles tbSelect_Holes.Click
        ' Disable Profile selection.
        _profileSelectionEnabled = False

        ' Toggle Line selection.
        _selectionFilter = CType(
        CInt(_selectionFilter) Xor CInt(SelectionFilter.Hole),
        SelectionFilter)

        UpdateSelectionIcons()

        pnlPicmodeler.Invalidate()
    End Sub
    Private Sub tbSelect_Layers_Click(
    sender As Object,
    e As EventArgs) Handles tbSelect_Layers.Click

        Using dlg As New frmSelectLayer()

            dlg.GeoEntities = _selectionManager.GeoEntities
            dlg.MaterialDisplayColor = _materialDisplayColor

            If dlg.ShowDialog(Me) = DialogResult.OK Then

                Dim selectedLayer As String = dlg.SelectedLayerName

                _selectionManager.SelectByLayer(selectedLayer)

            End If

        End Using

    End Sub
    Private Sub tbSelect_Points_Click(sender As Object, e As EventArgs) Handles tbSelect_Points.Click

        _profileSelectionEnabled = False

        _selectionFilter = CType(
        CInt(_selectionFilter) Xor CInt(SelectionFilter.Point),
        SelectionFilter)

        UpdateSelectionIcons()
        pnlPicmodeler.Invalidate()

    End Sub
    Private Sub tbSelect_Profiles_Click(sender As Object, e As EventArgs) Handles tbSelect_Profiles.Click

        _profileSelectionEnabled = Not _profileSelectionEnabled

        If _profileSelectionEnabled Then

            ' Disable individual geometry selection filters.
            _selectionFilter = CType(
            CInt(_selectionFilter) And Not CInt(SelectionFilter.AllGeometry),
            SelectionFilter)

        End If

        UpdateSelectionIcons()

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub tbSelect_RemoveAllByFilter_Click(
    sender As Object,
    e As EventArgs) Handles tbSelect_RemoveAllByFilter.Click

        'Debug.WriteLine("ENTERED tbSelect_RemoveAllByFilter_Click")

        _selectionManager.RemoveAllByFilter(
        Nothing,
        CType(_selectionFilter, SelectionFilter),
        _profileSelectionEnabled)

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub tbSelect_Tools_Click(sender As Object, e As EventArgs) Handles tbSelect_Tools.Click

    End Sub

    Private Sub tbSelect_Click(sender As Object, e As EventArgs) Handles tbSelect.Click

    End Sub
    Private Sub UpdateSelectionIcons()

        '--------------------------------------------------
        ' Selection Enabled icon
        '--------------------------------------------------
        If _selectionEnabled Then
            tbSelect_Enable.Image =
            FabV25_WIN8.My.Resources.Blue_Select_Arrow
        Else
            tbSelect_Enable.Image =
            FabV25_WIN8.My.Resources.Orange_Select_Arrow
        End If


        '--------------------------------------------------
        ' Selection Mode icons
        '--------------------------------------------------

        ' Line
        Dim lineActive As Boolean =
    (CInt(_selectionFilter) And CInt(SelectionFilter.Line)) <> 0

        If lineActive Then
            tbSelect_Lines.Image = FabV25_WIN8.My.Resources.Blue_Select_By_Line
        Else
            tbSelect_Lines.Image = FabV25_WIN8.My.Resources.Orange_Select_By_Line
        End If

        ' Arc
        Dim ArcActive As Boolean =
    (CInt(_selectionFilter) And CInt(SelectionFilter.Arc)) <> 0

        If ArcActive Then
            tbSelect_Arcs.Image = FabV25_WIN8.My.Resources.Blue_Select_By_Arc
        Else
            tbSelect_Arcs.Image = FabV25_WIN8.My.Resources.Orange_Select_By_Arc
        End If

        'Circle
        Dim CircleActive As Boolean =
     (CInt(_selectionFilter) And CInt(SelectionFilter.Circle)) <> 0

        If CircleActive Then
            tbSelect_Circle.Image = FabV25_WIN8.My.Resources.Circle_Cyan1
        Else
            tbSelect_Circle.Image = FabV25_WIN8.My.Resources.Circle_orange1
        End If

        'Point

        Dim HoleActive As Boolean =
     (CInt(_selectionFilter) And CInt(SelectionFilter.Hole)) <> 0

        If HoleActive Then
            tbSelect_Holes.Image = FabV25_WIN8.My.Resources.Blue_Select_By_Hole
        Else
            tbSelect_Holes.Image = FabV25_WIN8.My.Resources.Orange_Select_BY_Hole
        End If

        Dim PointActive As Boolean =
     (CInt(_selectionFilter) And CInt(SelectionFilter.Point)) <> 0

        If PointActive Then
            tbSelect_Points.Image = FabV25_WIN8.My.Resources.Blue_Select_By_Point
        Else
            tbSelect_Points.Image = FabV25_WIN8.My.Resources.Orange_Select_By_Point
        End If

        Dim ProfileActive As Boolean = _profileSelectionEnabled

        If ProfileActive Then
            tbSelect_Profiles.Image =
            FabV25_WIN8.My.Resources.Blue_Select_By_Profile
        Else
            tbSelect_Profiles.Image =
            FabV25_WIN8.My.Resources.Orange_Select_By_Profile
        End If


    End Sub

    Private Sub tbSelect_Circle_Click(sender As Object, e As EventArgs) Handles tbSelect_Circle.Click

        _profileSelectionEnabled = False

        _selectionFilter = CType(
              CInt(_selectionFilter) Xor CInt(SelectionFilter.Circle), SelectionFilter)

        UpdateSelectionIcons()

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub pnlPicmodeler_Resize(
    sender As Object,
    e As EventArgs) Handles pnlPicmodeler.Resize

        ' Keep panel dimensions synchronized.
        panelWidth = pnlPicmodeler.ClientSize.Width
        panelHeight = pnlPicmodeler.ClientSize.Height

        ' Preserve the current zoom and pan.
        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub BarUseWhiteBG_CheckedChanged(sender As Object, e As ItemClickEventArgs) Handles BarUseWhiteBG.CheckedChanged

    End Sub


    Private Sub tbSelect_Profiles_CheckStateChanged(sender As Object, e As EventArgs) Handles tbSelect_Profiles.CheckStateChanged
        MessageBox.Show("Which click am i <" & tbSelect_Profiles.CheckState & ">")
    End Sub

    Private Sub BarButtonItem19_ItemClick(sender As Object, e As ItemClickEventArgs) Handles BarButtonItem19.ItemClick
        ToolShapeTest.ShowDialog(Me)
    End Sub
    Private Sub bbiMaterialColor_ItemClick(sender As Object, e As ItemClickEventArgs) _
    Handles bbiMaterialColor.ItemClick

        If bbiMaterialColor.EditValue Is Nothing Then Exit Sub

        _materialDisplayColor = CType(bbiMaterialColor.EditValue, Color)
        Invalidate()

    End Sub
    Private Sub bbiMaterialColor_EditValueChanged(sender As Object, e As EventArgs) Handles bbiMaterialColor.EditValueChanged

        If bbiMaterialColor.EditValue Is Nothing Then Exit Sub

        _materialDisplayColor = CType(bbiMaterialColor.EditValue, Color)

        Call RegPutString(
        "Preferences\ViewOptions",
        "MaterialColor",
        _materialDisplayColor.ToArgb()
    )

        Invalidate()

    End Sub

    Private Function GetHoverLineArrow(
    ByRef arrowPoint As PointF,
    ByRef arrowDirection As PointF) As Boolean

        Dim hovered = _selectionManager.NativeHovered

        If hovered Is Nothing Then Return False

        '--------------------------------------------------
        ' LINE
        '--------------------------------------------------
        If TypeOf hovered Is GeoLine Then

            Dim line As GeoLine = DirectCast(hovered, GeoLine)

            Dim dx As Double = line.EndPoint.X - line.StartPoint.X
            Dim dy As Double = line.EndPoint.Y - line.StartPoint.Y

            Dim lengthSquared As Double = dx * dx + dy * dy

            If lengthSquared <= 0.000000000001 Then Return False

            ' Project the mouse onto the line segment.
            Dim mx As Double = _hoverMouseWorld.X - line.StartPoint.X
            Dim my As Double = _hoverMouseWorld.Y - line.StartPoint.Y

            Dim t As Double = (mx * dx + my * dy) / lengthSquared

            t = Math.Max(0.0, Math.Min(1.0, t))

            arrowPoint = New PointF(
            CSng(line.StartPoint.X + t * dx),
            CSng(line.StartPoint.Y + t * dy))

            Dim length As Double = Math.Sqrt(lengthSquared)

            arrowDirection = New PointF(
            CSng(dx / length),
            CSng(dy / length))

            Return True

        End If

        '--------------------------------------------------
        ' CIRCLE / ARC
        '--------------------------------------------------
        Dim centerX As Double
        Dim centerY As Double
        Dim radius As Double
        Dim isClockwise As Boolean

        Dim arc As GeoArc = TryCast(hovered, GeoArc)
        Dim circle As GeoCircle = TryCast(hovered, GeoCircle)

        If arc IsNot Nothing Then

            centerX = arc.Center.X
            centerY = arc.Center.Y
            radius = arc.Radius
            isClockwise = arc.IsClockwise

        ElseIf circle IsNot Nothing Then

            centerX = circle.Center.X
            centerY = circle.Center.Y
            radius = circle.Radius
            isClockwise = circle.IsClockwise

        Else

            Return False

        End If

        If radius <= 0.0 OrElse
       Double.IsNaN(radius) OrElse
       Double.IsInfinity(radius) Then

            Return False

        End If

        Dim radialX As Double = _hoverMouseWorld.X - centerX
        Dim radialY As Double = _hoverMouseWorld.Y - centerY

        If radialX = 0.0 AndAlso radialY = 0.0 Then
            Return False
        End If

        Dim angle As Double = Math.Atan2(radialY, radialX)

        '--------------------------------------------------
        ' Constrain the arrow to the actual arc sweep.
        '--------------------------------------------------
        If arc IsNot Nothing Then

            Dim twoPi As Double = 2.0 * Math.PI

            Dim startRadians As Double =
            arc.StartAngle * Math.PI / 180.0

            Dim endRadians As Double =
            arc.EndAngle * Math.PI / 180.0

            Dim sweep As Double =
            ToolShapes.Geometry2D.GetDirectedArcSweep(
                startRadians,
                endRadians,
                isClockwise)

            Dim directedAngle As Double

            If isClockwise Then
                directedAngle = startRadians - angle
            Else
                directedAngle = angle - startRadians
            End If

            directedAngle = directedAngle Mod twoPi

            If directedAngle < 0.0 Then
                directedAngle += twoPi
            End If

            ' If outside the arc sweep, use the nearest endpoint.
            If directedAngle > sweep Then

                Dim startDistance As Double =
                twoPi - directedAngle

                Dim endDistance As Double =
                directedAngle - sweep

                If startDistance <= endDistance Then
                    angle = startRadians
                Else
                    angle = endRadians
                End If

            End If

        End If

        '--------------------------------------------------
        ' Calculate arrow position on the circumference.
        '--------------------------------------------------
        Dim cosAngle As Double = Math.Cos(angle)
        Dim sinAngle As Double = Math.Sin(angle)

        arrowPoint = New PointF(
        CSng(centerX + radius * cosAngle),
        CSng(centerY + radius * sinAngle))

        '--------------------------------------------------
        ' Calculate normalized tangent direction.
        '--------------------------------------------------
        If isClockwise Then

            arrowDirection = New PointF(
            CSng(sinAngle),
            CSng(-cosAngle))

        Else

            arrowDirection = New PointF(
            CSng(-sinAngle),
            CSng(cosAngle))

        End If

        Return True

    End Function

    Private Sub DrawHoverLineArrow(g As Graphics)

        Dim arrowPoint As PointF
        Dim arrowDirection As PointF

        If Not GetHoverLineArrow(arrowPoint, arrowDirection) Then Return

        ' Convert arrow location to screen coordinates.
        Dim screenPt As PointF = WorldToScreen(
            arrowPoint.X,
            arrowPoint.Y,
            myTransform,
            pnlPicmodeler.ClientSize.Height)

        ' Convert world direction to screen direction.
        ' Screen Y is inverted.
        Dim dx As Single = arrowDirection.X
        Dim dy As Single = -arrowDirection.Y

        Dim arrowLength As Single = 14.0F
        Dim headLength As Single = 5.0F
        Dim headWidth As Single = 4.0F

        Dim tip As New PointF(
            screenPt.X + dx * arrowLength / 2,
            screenPt.Y + dy * arrowLength / 2)

        Dim tail As New PointF(
            screenPt.X - dx * arrowLength / 2,
            screenPt.Y - dy * arrowLength / 2)

        Dim basePt As New PointF(
            tip.X - dx * headLength,
            tip.Y - dy * headLength)

        Dim perpX As Single = -dy
        Dim perpY As Single = dx

        Dim wing1 As New PointF(
            basePt.X + perpX * headWidth,
            basePt.Y + perpY * headWidth)

        Dim wing2 As New PointF(
            basePt.X - perpX * headWidth,
            basePt.Y - perpY * headWidth)

        Using arrowPen As New Pen(System.Drawing.Color.Yellow, 2.0F)

            g.DrawLine(arrowPen, tail, tip)
            g.DrawLine(arrowPen, tip, wing1)
            g.DrawLine(arrowPen, tip, wing2)

        End Using

    End Sub

    Private Sub bbiMaterialList_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbiMaterialList.ItemClick

    End Sub



    Private Function IsEntityInSelectedProfile(
    entity As GeoEntity) As Boolean

        If entity Is Nothing OrElse
       CurrentProductionJob Is Nothing Then
            Return False
        End If

        For Each sheet In CurrentProductionJob.JobSheets

            For Each part In sheet.Parts

                For Each profile As GeoProfile In part.GeoProfiles

                    If Not profile.Selected Then
                        Continue For
                    End If

                    For Each member As GeoEntity In profile.Entities

                        If Object.ReferenceEquals(member, entity) Then
                            Return True
                        End If

                    Next

                Next

            Next

        Next

        Return False

    End Function



    Private Function IsEntityInHoveredProfile(
    entity As GeoEntity) As Boolean

        If entity Is Nothing OrElse
       CurrentProductionJob Is Nothing Then
            Return False
        End If

        If CurrentProductionJob.JobSheets Is Nothing Then
            Return False
        End If

        For Each sheet In CurrentProductionJob.JobSheets

            If sheet Is Nothing OrElse sheet.Parts Is Nothing Then
                Continue For
            End If

            For Each part In sheet.Parts

                If part Is Nothing OrElse part.GeoProfiles Is Nothing Then
                    Continue For
                End If

                For Each profile As GeoProfile In part.GeoProfiles

                    If profile Is Nothing OrElse Not profile.IsHovered Then
                        Continue For
                    End If

                    If profile.Entities Is Nothing Then
                        Continue For
                    End If

                    For Each member As GeoEntity In profile.Entities

                        If Object.ReferenceEquals(member, entity) Then
                            Return True
                        End If

                    Next

                Next

            Next

        Next

        Return False

    End Function




    Private Sub tbViewSetTools_Click(
    sender As Object,
    e As EventArgs) Handles tbViewSetTools.Click


        RemoveHandler frmSelectTool.ToolAssignmentRequested,
                      AddressOf HandleToolAssignmentRequested

        AddHandler frmSelectTool.ToolAssignmentRequested,
                   AddressOf HandleToolAssignmentRequested

        ' --- Connect Set Current Tool event ---
        RemoveHandler frmSelectTool.CurrentToolRequested,
              AddressOf HandleCurrentToolRequested

        AddHandler frmSelectTool.CurrentToolRequested,
           AddressOf HandleCurrentToolRequested




        If frmSelectTool.Visible Then
            frmSelectTool.Activate()
            Return
        End If

        frmSelectTool.Show(Me)


    End Sub

    Private Sub HandleCurrentToolRequested(
    toolSetupMemberID As Integer,
    cutSide As String,
    overlap As Double,
    dOff As Integer,
    distance As Double)

        Dim member As ToolSetupMember =
        AppData.ToolSetupMembers.FirstOrDefault(
            Function(m) m.ID = toolSetupMemberID AndAlso
                m.ToolSetupID = CurrentJob.ToolSetupID)

        If member Is Nothing Then Return

        Dim selectedTool As Tool =
        AppData.ToolCrib.FirstOrDefault(
            Function(t) t.ID = member.ToolID)

        If selectedTool Is Nothing Then Return
        If Not ValidateRequiredToolCtg(selectedTool, "Set Active Tool") Then Return

        _activeAssociation = selectedTool
        _activeToolSetupMemberID = member.ID
        _activeToolIndexAngle = member.IndexAngle

        Debug.WriteLine("Index Angle: " & _activeToolIndexAngle)

        ' Set the active process parameters.
        _activeCutSide = cutSide
        _activeOverlap = overlap
        _activeDOff = dOff
        _activeDistance = distance

        statusActiveLayer.Caption =
        "Active: Tool - " & selectedTool.Description

        Debug.WriteLine("Active Tool: " & selectedTool.Description)
        Debug.WriteLine("ToolSetupMemberID: " & _activeToolSetupMemberID)
        Debug.WriteLine("Cut Side: " & _activeCutSide)
        Debug.WriteLine("OverLap: " & _activeOverlap)
        Debug.WriteLine("DOff: " & _activeDOff)
        Debug.WriteLine("Distance: " & _activeDistance)

    End Sub


    Private Sub TestSelectedCircles()

        Dim circles As List(Of GeoCircle) =
        _selectionManager.Selected.
        OfType(Of GeoCircle)().
        ToList()

        'Debug.WriteLine(
        '"Selected GeoCircles: " & circles.Count)

        'For Each circle As GeoCircle In circles

        '    MessageBox.Show(
        '        "Circle ID = " & circle.ID &
        '        vbCrLf &
        '        "X = " & circle.Center.X &
        '        vbCrLf &
        '        "Y = " & circle.Center.Y &
        '        vbCrLf &
        '        "Radius = " & circle.Radius,
        '        "Selected Circle Test")

        'Next
    End Sub


    'Private Sub HandleToolAssignmentRequested(
    'toolSetupMemberID As Integer)

    '    Dim circles As List(Of GeoCircle) =
    '    _selectionManager.Selected.
    '    OfType(Of GeoCircle)().
    '    ToList()

    '    MessageBox.Show(
    '    "ToolSetupMemberID: " & toolSetupMemberID &
    '    vbCrLf &
    '    "Selected circles: " & circles.Count,
    '    "Assignment Event Test")

    'End Sub


    Private Sub HandleToolAssignmentRequested(
    toolSetupMemberID As Integer)

        Dim circles As List(Of GeoCircle) =
        _selectionManager.Selected.
        OfType(Of GeoCircle)().
        ToList()

        ' Validate before changing any selected circle or existing hole.
        If circles.Count > 0 Then
            Dim member As ToolSetupMember = Nothing
            If CurrentJob IsNot Nothing AndAlso AppData.ToolSetupMembers IsNot Nothing Then
                member = AppData.ToolSetupMembers.FirstOrDefault(
                    Function(m) m.ID = toolSetupMemberID AndAlso m.ToolSetupID = CurrentJob.ToolSetupID)
            End If

            Dim selectedTool As Tool = Nothing
            If member IsNot Nothing AndAlso AppData.ToolCrib IsNot Nothing Then
                selectedTool = AppData.ToolCrib.FirstOrDefault(
                    Function(t) t.ID = member.ToolID)
            End If

            If selectedTool Is Nothing Then
                MessageBox.Show(
                    Me,
                    "Please select a valid tool from the current tool setup.",
                    "Assign Tool",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning)
                Return
            End If

            If Not ValidateRequiredToolCtg(selectedTool, "Assign Tool") Then Return
        End If

        Dim createdCount As Integer = 0

        For Each circle As GeoCircle In circles

            Dim owningPart As Part =
            FindPartForGeometry(circle)

            If owningPart Is Nothing Then Continue For
            If circle.Center Is Nothing Then Continue For

            Dim owningSheet As JobSheet =
    FindJobSheetForPart(owningPart)

            If owningSheet Is Nothing Then Continue For

            Dim existingHole As HoleFeature =
    owningPart.Features.
    OfType(Of HoleFeature)().
    FirstOrDefault(
        Function(h) h.SourceGeometryID = circle.ID)

            If existingHole IsNot Nothing Then

                InvalidateModelEditHistory()
                existingHole.ToolSetupMemberID = toolSetupMemberID

                Continue For

            End If

            Dim hole As New HoleFeature With {
            .FeatureType = MachiningFeatureType.Hole,
            .Description = "Punch Hole",
            .X = circle.Center.X,
            .Y = circle.Center.Y,
            .Angle = 0,
            .SourceGeometryID = circle.ID,
            .ID = owningSheet.ManufacturingModel.GetNextFeatureID(),
            .ToolSetupMemberID = toolSetupMemberID
        }

            InvalidateModelEditHistory()
            owningPart.Features.Add(hole)
            _selectionManager.RegisterMachiningFeature(hole)

            owningSheet.ManufacturingModel.ManufacturingGeometry.Add(hole)

            Dim sourceAssignment As MM3WorkZoneAssignment = Nothing

            For Each assignment As MM3WorkZoneAssignment In
    owningSheet.ManufacturingModel.WorkZoneAssignments

                If Object.ReferenceEquals(assignment.Entity, circle) Then
                    sourceAssignment = assignment
                    Exit For
                End If

            Next

            owningSheet.ManufacturingModel.WorkZoneAssignments.Add(
    New MM3WorkZoneAssignment With {
        .WorkZoneIndex = If(sourceAssignment Is Nothing,
                            CType(Nothing, Integer?),
                            sourceAssignment.WorkZoneIndex),
        .Entity = hole
    })

            Dim holeAssignment As MM3WorkZoneAssignment =
    owningSheet.ManufacturingModel.WorkZoneAssignments.
    FirstOrDefault(Function(a) Object.ReferenceEquals(a.Entity, hole))


            MessageBox.Show(
    "SourceGeometryID: " & hole.SourceGeometryID &
    vbCrLf &
    "ToolSetupMemberID: " & hole.ToolSetupMemberID &
    vbCrLf &
    "X: " & hole.X &
    vbCrLf &
    "Y: " & hole.Y &
    vbCrLf &
    "Part Feature Count: " & owningPart.Features.Count,
    "HoleFeature Verification")

            createdCount += 1


        Next

        pnlPicmodeler.Invalidate()


    End Sub

    Private Function FindPartForGeometry(
    geometry As GeoEntity) As Part

        If geometry Is Nothing OrElse
       CurrentProductionJob Is Nothing Then

            Return Nothing
        End If

        For Each sheet As JobSheet In CurrentProductionJob.JobSheets

            For Each part As Part In sheet.Parts

                If part.Geometry.Any(
                Function(ent) Object.ReferenceEquals(ent, geometry)) Then

                    Return part

                End If

            Next

        Next

        Return Nothing

    End Function

    Private Function FindJobSheetForPart(
    targetPart As Part) As JobSheet

        If targetPart Is Nothing OrElse
       CurrentProductionJob Is Nothing Then

            Return Nothing

        End If

        For Each sheet As JobSheet In CurrentProductionJob.JobSheets

            For Each part As Part In sheet.Parts

                If Object.ReferenceEquals(part, targetPart) Then
                    Return sheet
                End If

            Next

        Next

        Return Nothing

    End Function




    Private Sub PrintCrossData_ItemClick(sender As Object, e As ItemClickEventArgs) Handles PrintCrossData.ItemClick
        ''TestSelectedCircles()
        'MachiningFeatureMapperTests.TestHoleFeatureRoundTrip()
        'MachiningFeatureMapperTests.TestHoleFeatureWithAssignedTool()
        'MachiningFeatureMapperTests.TestLineOfHolesRoundTrip()
        'MachiningFeatureMapperTests.TestLineOfHolesWithAssignedTool()
        'MachiningFeatureMapperTests.TestGridOfHolesRoundTrip()
        'MachiningFeatureMapperTests.TestGridOfHolesWithAssignedTool()
        'MachiningFeatureMapperTests.TestBoltHoleCircleRoundTrip()
        'MachiningFeatureMapperTests.TestBoltHoleCircleWithAssignedTool()
        'MachiningFeatureMapperTests.TestBarrierHoleRoundTrip()
        'MachiningFeatureMapperTests.TestBarrierHoleWithAssignedTool()
        'MachiningFeatureMapperTests.TestCommandFeatureRoundTrip()
        'MachiningFeatureMapperTests.TestCommandFeatureWithNullText()
        'MachiningFeatureMapperTests.TestContourFeatureRoundTrip()
        'MachiningFeatureMapperTests.TestContourFeatureWithEmptyPath()
        'MachiningFeatureMapperTests.TestContourFeatureWithNullPath()
        'MachiningFeatureMapperTests.TestLineOfHolesAtAngleNormalRoundTrip()
        'MachiningFeatureMapperTests.TestLineOfHolesAtAngleNormalWithAssignedTool()
        'MachiningFeatureMapperTests.TestLineOfHolesAtAngleParallelRoundTrip()
        'MachiningFeatureMapperTests.TestLineOfHolesAtAngleParallelWithAssignedTool()
        'MachiningFeatureMapperTests.TestRapidPointFeatureRoundTrip()
        'MachiningFeatureMapperTests.TestRapidPointFeatureWithAssignedTool()

    End Sub

    Private Sub DrawHoleFeature(
    hole As HoleFeature,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer,
    Optional forceFlash As Boolean = False)

        If hole Is Nothing Then Exit Sub

        ' Resolve the installed tool and its physical shape.
        Dim tool As Tool = Nothing
        Dim shape As ToolShape = Nothing

        If Not ToolShapeResolver.TryResolve(
    hole.ToolSetupMemberID,
    tool,
    shape) Then

            Exit Sub

        End If

        Dim drawColor As Color = tool.Color
        Dim drawStyle As Drawing2D.DashStyle =
    Drawing2D.DashStyle.Dash

        If forceFlash OrElse _workZoneAssignFlash.Contains(hole) Then

            drawColor = Color.White

        ElseIf hole.IsSelected Then

            drawColor = Color.Red

        ElseIf hole.IsHovered OrElse _entityListHover.Contains(hole) Then

            drawColor = Color.Red
            drawStyle = Drawing2D.DashStyle.Dash

        End If

        ' Draw the actual round punch outline.
        ' Dashed line distinguishes Manufacturing Geometry
        ' from the solid Part Geometry.
        Using pen As New Pen(drawColor, 2.0F)

            pen.DashStyle = drawStyle

            DrawToolCuttingProfile(
        g,
        shape,
        hole,
        vt,
        panelHeight,
        pen)

        End Using


    End Sub

    Private Sub DrawContourFeature(
    contour As ContourFeature,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer)

        If contour Is Nothing OrElse contour.Path Is Nothing Then
            Exit Sub
        End If

        Dim tool As Tool = Nothing
        Dim shape As ToolShape = Nothing

        If Not ToolShapeResolver.TryResolve(
        contour.ToolSetupMemberID,
        tool,
        shape) Then

            Exit Sub
        End If

        Dim toolMember = AppData.ToolSetupMembers.
        FirstOrDefault(
            Function(m) m.ID = contour.ToolSetupMemberID)

        If toolMember Is Nothing Then Exit Sub

        Dim drawColor As Color = tool.Color
        Dim drawWidth As Single = 2.0F

        If _workZoneAssignFlash.Contains(contour) Then

            drawColor = Color.White

        ElseIf contour.IsSelected Then

            drawColor = Color.Red

        ElseIf contour.IsHovered OrElse
        _entityListHover.Contains(contour) Then

            drawColor = Color.Red

        End If

        '--------------------------------------------
        ' Resolve contour-level display properties.
        '--------------------------------------------

        Dim indexAngle As Double =
        If(contour.ToolIndexAngle.HasValue,
           contour.ToolIndexAngle.Value,
           toolMember.IndexAngle)

        Dim showNibbleHits As Boolean =
        BarShowNibbleHits.Checked

        Dim isFirstSegment As Boolean = True

        Using pen As New Pen(drawColor, drawWidth)

            pen.DashStyle = Drawing2D.DashStyle.Dash

            Using toolPen As New Pen(drawColor, drawWidth)

                toolPen.DashStyle =
                Drawing2D.DashStyle.Solid

                For Each segment As IPathSegment In contour.Path.Segments

                    '--------------------------------------------
                    ' Draw the tool outline at the contour start,
                    ' or preserve existing nibble hit rendering.
                    '--------------------------------------------

                    Dim drawPunchOutline As Boolean =
                    isFirstSegment OrElse showNibbleHits

                    isFirstSegment = False

                    '--------------------------------------------
                    ' ManufacturingGeo arc.
                    '--------------------------------------------

                    Dim arc As ArcSegment2D =
                    TryCast(segment, ArcSegment2D)

                    If arc IsNot Nothing Then

                        DrawArcCenterline(
                        g,
                        arc.CenterD.X,
                        arc.CenterD.Y,
                        arc.Radius,
                        arc.StartAngle,
                        arc.EndAngle,
                        arc.IsClockwise,
                        vt,
                        panelHeight,
                        pen)

                        If drawPunchOutline Then

                            DrawToolCuttingProfile(
                            g,
                            shape,
                            arc.StartPointD.X,
                            arc.StartPointD.Y,
                            indexAngle,
                            vt,
                            panelHeight,
                            toolPen)

                        End If

                        Continue For

                    End If

                    '--------------------------------------------
                    ' ManufacturingGeo line.
                    '--------------------------------------------

                    If segment.SegmentType <>
                    PathSegmentType.Line Then

                        Continue For

                    End If

                    Dim p1 As PointF = WorldToScreen(
                    segment.StartPoint.X,
                    segment.StartPoint.Y,
                    vt,
                    panelHeight)

                    Dim p2 As PointF = WorldToScreen(
                    segment.EndPoint.X,
                    segment.EndPoint.Y,
                    vt,
                    panelHeight)

                    g.DrawLine(pen, p1, p2)

                    If drawPunchOutline Then

                        DrawManufacturingLinePunchOutlines(
                        g,
                        contour,
                        shape,
                        indexAngle,
                        segment.StartPoint,
                        segment.EndPoint,
                        vt,
                        panelHeight,
                        toolPen)

                    End If

                Next

            End Using

        End Using

    End Sub
    Private Sub DrawManufacturingLinePunchOutlines(
    g As Graphics,
    contour As ContourFeature,
    shape As ToolShape,
    indexAngle As Double,
    startPoint As PointF,
    endPoint As PointF,
    vt As ViewTransform,
    panelHeight As Integer,
    toolPen As Pen)

        Dim hitPositions As New List(Of PointF)

        If BarShowNibbleHits.Checked Then

            Dim dx As Double =
            CDbl(endPoint.X) - startPoint.X

            Dim dy As Double =
            CDbl(endPoint.Y) - startPoint.Y

            Dim lineAngle As Double =
            Math.Atan2(dy, dx) * 180.0 / Math.PI

            Dim bounds As RectangleF =
            Geometry2D.ComputeTransformedBoundingBox(
                shape.CuttingProfile.Segments,
                0.0,
                0.0,
                indexAngle - lineAngle)

            Dim cuttingLength As Double = bounds.Width

            If cuttingLength > 0.0 AndAlso
           contour.OverLap >= 0.0 AndAlso
           contour.OverLap < cuttingLength Then

                hitPositions =
                Geometry2D.GetLinearNibbleHitPositions(
                    startPoint,
                    endPoint,
                    cuttingLength,
                    contour.OverLap)

            Else

                hitPositions.Add(startPoint)

            End If

        Else

            hitPositions.Add(startPoint)

        End If

        For Each hit As PointF In hitPositions

            DrawToolCuttingProfile(
            g,
            shape,
            CDbl(hit.X),
            CDbl(hit.Y),
            indexAngle,
            vt,
            panelHeight,
            toolPen)

        Next

    End Sub

    Private Sub DrawToolCuttingProfile(
    g As Graphics,
    shape As ToolShape,
    hole As HoleFeature,
    vt As ViewTransform,
    panelHeight As Integer,
    pen As Pen)

        ToolProfileRenderer.DrawToolCuttingProfile(
        g,
        shape,
        hole,
        vt,
        panelHeight,
        pen)

    End Sub
    Private Sub DrawToolCuttingProfile(
    g As Graphics,
    shape As ToolShape,
    centerX As Double,
    centerY As Double,
    angle As Double,
    vt As ViewTransform,
    panelHeight As Integer,
    pen As Pen)

        ToolProfileRenderer.DrawToolCuttingProfile(
        g,
        shape,
        centerX,
        centerY,
        angle,
        vt,
        panelHeight,
        pen)

    End Sub
    Private Sub DrawLineOfHolesFeature(
    row As MachiningFeature,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer,
    sheetXExtent As Double,
    sheetYExtent As Double)

        If row Is Nothing Then Exit Sub

        Dim forceFlash As Boolean =
        _workZoneAssignFlash.Contains(row)

        Dim displayHovered As Boolean =
        row.IsHovered OrElse
        _entityListHover.Contains(row)

        Dim centers =
        HolePatternGeometry.GetArrangementPoints(
            row,
            sheetXExtent,
            sheetYExtent)

        For hitIndex As Integer = 0 To centers.Count - 1

            Dim holeCenter As PointD = centers(hitIndex)

            Dim displayHole As New HoleFeature With {
            .X = holeCenter.X,
            .Y = holeCenter.Y,
            .Angle = HolePatternGeometry.GetArrangementOrientation(
                row, hitIndex) Mod 360.0,
            .ToolSetupMemberID = row.ToolSetupMemberID,
            .IsSelected = row.IsSelected,
            .IsHovered = displayHovered
        }

            DrawHoleFeature(
            displayHole,
            g,
            vt,
            panelHeight,
            forceFlash)

        Next

    End Sub
    Private Sub UpdateEntityProperties()

        If _entityPropertiesForm Is Nothing OrElse
       _entityPropertiesForm.IsDisposed Then
            Return
        End If

        Dim selected = _selectionManager.SelectedObjects

        If selected.Count = 1 Then

            Dim selectedObject = selected.First()

            If TypeOf selectedObject Is HoleFeature Then

                _entityPropertiesForm.ShowSelectedObject(
        New RoundPunchProperties(
            DirectCast(selectedObject, HoleFeature)))

            ElseIf TypeOf selectedObject Is LineOfHolesFeature Then

                _entityPropertiesForm.ShowSelectedObject(
        New RowInXProperties(
            DirectCast(selectedObject, LineOfHolesFeature)))

            ElseIf TypeOf selectedObject Is LineOfHolesAtAngleNormalFeature Then

                _entityPropertiesForm.ShowSelectedObject(
                    New RowInXProperties(
                        DirectCast(selectedObject, LineOfHolesAtAngleNormalFeature)))

            ElseIf TypeOf selectedObject Is LineOfHolesAtAngleParallelFeature Then

                _entityPropertiesForm.ShowSelectedObject(
                    New RowInXProperties(
                        DirectCast(selectedObject, LineOfHolesAtAngleParallelFeature)))

            ElseIf TypeOf selectedObject Is GridOfHolesFeature Then

                _entityPropertiesForm.ShowSelectedObject(
                    New RowInXProperties(
                        DirectCast(selectedObject, GridOfHolesFeature)))

            ElseIf TypeOf selectedObject Is BoltHoleCircleFeature Then

                _entityPropertiesForm.ShowSelectedObject(
                    New RowInXProperties(
                        DirectCast(selectedObject, BoltHoleCircleFeature)))

            Else

                _entityPropertiesForm.ShowSelectedObject(selectedObject)

            End If

        Else

            _entityPropertiesForm.ShowSelectedObject(Nothing)

        End If

    End Sub

    Private Sub ShowEntityPropertiesForm()

        If _entityPropertiesForm Is Nothing OrElse
           _entityPropertiesForm.IsDisposed Then

            _entityPropertiesForm = New frmEntityProperties()

        End If

        _entityPropertiesForm.Show(Me)
        _entityPropertiesForm.BringToFront()

        UpdateEntityProperties()

    End Sub

    Private Sub BarButtonItem17_ItemClick(sender As Object, e As ItemClickEventArgs) Handles BarButtonItem17.ItemClick
        frmScale.ShowDialog(Me)


    End Sub

    Private Sub tbViewSetLayers_Click(sender As Object, e As EventArgs) Handles tbViewSetLayers.Click

        If CurrentProductionJob Is Nothing Then Return

        frmLayers.ProductionJob = CurrentProductionJob

        RemoveHandler frmLayers.ActiveLayerChanged,
        AddressOf OnActiveLayerChanged

        AddHandler frmLayers.ActiveLayerChanged,
        AddressOf OnActiveLayerChanged

        RemoveHandler frmLayers.LayerVisibilityChanged,
        AddressOf OnLayerVisibilityChanged

        AddHandler frmLayers.LayerVisibilityChanged,
        AddressOf OnLayerVisibilityChanged

        frmLayers.Show(Me)

    End Sub

    Private Sub OnLayerVisibilityChanged()

        pnlPicmodeler.Invalidate()

    End Sub

    Public Sub OnActiveLayerChanged(selectedLayer As Layer)

        If selectedLayer Is Nothing Then Return

        _activeAssociation = selectedLayer

        statusActiveLayer.Caption = "Active: Layer - " & selectedLayer.Name

        Debug.WriteLine(
        "Active CAD Layer: " & selectedLayer.Name)

    End Sub


    Private Sub BarButtonItem20_ItemClick(sender As Object, e As ItemClickEventArgs) Handles BarButtonItem20.ItemClick
        Dim points As List(Of CTGPoint) =
    CTGReader.ReadFile("C:\ctg\C-tool.ctg")

        MessageBox.Show(
    "CTG records loaded: " & points.Count.ToString(),
    "CTG Reader Test")
        Dim geometry As List(Of GeoEntity) =
    CTGReader.ConvertToGeometry(points)

        _ctgTestGeometry = geometry

        Dim lineCount As Integer =
            geometry.OfType(Of GeoLine)().Count()

        Dim arcCount As Integer =
            geometry.OfType(Of GeoArc)().Count()

        MessageBox.Show(
            "CTG Records: " & points.Count & vbCrLf &
            "Lines: " & lineCount & vbCrLf &
            "Arcs: " & arcCount,
            "CTG Geometry Test")
    End Sub
    Private Sub tbSelect_All_Click(sender As Object, e As EventArgs) Handles tbSelect_All.Click

        _selectionManager.SelectAll()

        pnlPicmodeler.Invalidate()

    End Sub

    Public Sub InitializeEntityList()

        tlEntityList.BeginUnboundLoad()

        Try
            tlEntityList.Nodes.Clear()

            '-----------------------------------------
            ' Pattern root
            '-----------------------------------------
            Dim patternNode =
            tlEntityList.AppendNode(
                New Object() {"Model"},
                CType(Nothing, DevExpress.XtraTreeList.Nodes.TreeListNode))

            Dim partGeoNode =
            tlEntityList.AppendNode(
                New Object() {"PartGeo"},
                patternNode)

            Dim manufacturingGeoNode =
            tlEntityList.AppendNode(
                New Object() {"ManufacturingGeo"},
                patternNode)

            patternNode.Expanded = True
            partGeoNode.Expanded = True
            manufacturingGeoNode.Expanded = True
            SetEntityListBG()


        Finally
            tlEntityList.EndUnboundLoad()
        End Try

    End Sub
    Public Sub RefreshEntityList()

        If Not _refreshingModelEdit Then CheckModelHistoryState()

        SetEntityListBG()

        If CurrentProductionJob Is Nothing Then Exit Sub

        If CurrentProductionJob.JobSheets Is Nothing OrElse
       CurrentProductionJob.JobSheets.Count = 0 Then Exit Sub

        If tlEntityList.Nodes.Count = 0 Then Exit Sub

        Dim patternNode As DevExpress.XtraTreeList.Nodes.TreeListNode =
        tlEntityList.Nodes(0)

        If patternNode.Nodes.Count < 2 Then Exit Sub

        Dim partGeoNode As DevExpress.XtraTreeList.Nodes.TreeListNode =
        patternNode.Nodes(0)

        Dim manufacturingGeoNode As DevExpress.XtraTreeList.Nodes.TreeListNode =
        patternNode.Nodes(1)

        '---------------------------------------------
        ' Remove previous WorkZone root nodes.
        ' Preserve the Pattern root and its categories.
        '---------------------------------------------
        For i As Integer = tlEntityList.Nodes.Count - 1 To 1 Step -1

            tlEntityList.Nodes.RemoveAt(i)

        Next

        partGeoNode.Nodes.Clear()
        manufacturingGeoNode.Nodes.Clear()

        '---------------------------------------------
        ' WorkZone node lookups.
        '---------------------------------------------
        Dim zoneNodes As New Dictionary(
        Of Integer, DevExpress.XtraTreeList.Nodes.TreeListNode)

        Dim zonePartGeoNodes As New Dictionary(
        Of Integer, DevExpress.XtraTreeList.Nodes.TreeListNode)

        Dim zoneManufacturingGeoNodes As New Dictionary(
        Of Integer, DevExpress.XtraTreeList.Nodes.TreeListNode)

        '---------------------------------------------
        ' Create WorkZone roots and categories.
        '---------------------------------------------
        If CurrentJob IsNot Nothing AndAlso
       CurrentJob.WorkZones IsNot Nothing Then

            For Each zone As WorkZone In CurrentJob.WorkZones

                If zone Is Nothing Then Continue For

                If zoneNodes.ContainsKey(zone.Index) Then Continue For

                Dim zoneText As String =
                "WorkZone " & (zone.Index + 1).ToString()

                Dim zoneNode =
                tlEntityList.AppendNode(
                    New Object() {zoneText},
                    CType(Nothing,
                          DevExpress.XtraTreeList.Nodes.TreeListNode))

                zoneNode.Tag = zone

                zoneNodes.Add(zone.Index, zoneNode)

                Dim zonePartGeoNode =
                tlEntityList.AppendNode(
                    New Object() {"PartGeo"},
                    zoneNode)

                zonePartGeoNodes.Add(
                zone.Index,
                zonePartGeoNode)

                Dim zoneManufacturingGeoNode =
                tlEntityList.AppendNode(
                    New Object() {"ManufacturingGeo"},
                    zoneNode)

                zoneManufacturingGeoNodes.Add(
                zone.Index,
                zoneManufacturingGeoNode)

            Next

        End If

        '---------------------------------------------
        ' Populate geometry from the actual model.
        ' Each object is routed to its proper branch.
        '---------------------------------------------
        For Each sheet As JobSheet In CurrentProductionJob.JobSheets

            If sheet Is Nothing Then Continue For

            Dim mm As MM3 = sheet.ManufacturingModel

            If mm Is Nothing Then Continue For

            '-----------------------------------------
            ' Populate PartGeo.
            '-----------------------------------------
            If sheet.Parts IsNot Nothing Then

                For Each part As Part In sheet.Parts

                    If part Is Nothing Then Continue For

                    Dim profiledEntities As New HashSet(Of GeoEntity)

                    '---------------------------------
                    ' Populate profiles.
                    '---------------------------------
                    If part.GeoProfiles IsNot Nothing Then

                        For Each profile As GeoProfile In part.GeoProfiles

                            If profile Is Nothing Then Continue For

                            ' Track profile constituents so they
                            ' are not displayed independently.
                            If profile.Entities IsNot Nothing Then

                                For Each entity As GeoEntity In profile.Entities

                                    If entity IsNot Nothing Then
                                        profiledEntities.Add(entity)
                                    End If

                                Next

                            End If

                            If profile.Segments IsNot Nothing Then

                                For Each segment As GeoProfileSegment In profile.Segments

                                    If segment IsNot Nothing AndAlso
                                   segment.Entity IsNot Nothing Then

                                        profiledEntities.Add(segment.Entity)

                                    End If

                                Next

                            End If

                            Dim parentNode As DevExpress.XtraTreeList.Nodes.TreeListNode =
                            partGeoNode

                            Dim zoneIndex As Integer? =
                            GetEntityWorkZoneIndex(mm, profile)

                            If zoneIndex.HasValue AndAlso
                           zonePartGeoNodes.ContainsKey(zoneIndex.Value) Then

                                parentNode =
                                zonePartGeoNodes(zoneIndex.Value)

                            End If

                            AppendPartGeoProfileNode(
                            parentNode,
                            profile)

                        Next

                    End If

                    '---------------------------------
                    ' Populate independent PartGeo.
                    '---------------------------------
                    If part.Geometry IsNot Nothing Then

                        For Each entity As GeoEntity In part.Geometry

                            If entity Is Nothing Then Continue For

                            If profiledEntities.Contains(entity) Then
                                Continue For
                            End If

                            Dim parentNode As DevExpress.XtraTreeList.Nodes.TreeListNode =
                            partGeoNode

                            Dim zoneIndex As Integer? =
                            GetEntityWorkZoneIndex(mm, entity)

                            If zoneIndex.HasValue AndAlso
                           zonePartGeoNodes.ContainsKey(zoneIndex.Value) Then

                                parentNode =
                                zonePartGeoNodes(zoneIndex.Value)

                            End If

                            Dim entityNode =
                            tlEntityList.AppendNode(
                                New Object() {GetGeometryDisplayName(entity)},
                                parentNode)

                            entityNode.Tag = entity

                        Next

                    End If

                Next

            End If

            '-----------------------------------------
            ' Populate ManufacturingGeo.
            '-----------------------------------------
            If mm.ManufacturingGeometry IsNot Nothing Then

                For Each feature As MachiningFeature In mm.ManufacturingGeometry

                    If feature Is Nothing Then Continue For

                    Dim parentNode As DevExpress.XtraTreeList.Nodes.TreeListNode =
                    manufacturingGeoNode

                    Dim zoneIndex As Integer? =
                    GetEntityWorkZoneIndex(mm, feature)

                    If zoneIndex.HasValue AndAlso
                   zoneManufacturingGeoNodes.ContainsKey(zoneIndex.Value) Then

                        parentNode =
                        zoneManufacturingGeoNodes(zoneIndex.Value)

                    End If

                    AppendManufacturingGeometryNode(
                    parentNode,
                    feature)

                Next

            End If

        Next

        '---------------------------------------------
        ' Remove unused WorkZone categories.
        ' Label empty WorkZones.
        '---------------------------------------------
        For Each zoneEntry In zoneNodes

            Dim zoneIndex As Integer = zoneEntry.Key

            Dim zoneNode = zoneEntry.Value

            Dim zonePartGeoNode =
            zonePartGeoNodes(zoneIndex)

            Dim zoneManufacturingGeoNode =
            zoneManufacturingGeoNodes(zoneIndex)

            If zonePartGeoNode.Nodes.Count = 0 Then

                zoneNode.Nodes.Remove(zonePartGeoNode)

            End If

            If zoneManufacturingGeoNode.Nodes.Count = 0 Then

                zoneNode.Nodes.Remove(zoneManufacturingGeoNode)

            End If

            If zoneNode.Nodes.Count = 0 Then

                zoneNode.SetValue(
                0,
                "WorkZone " & (zoneIndex + 1).ToString() &
                " (Empty)")

            End If

        Next

    End Sub

    ' Keep a single selectable manufacturing feature. Hit rows are generated
    ' on expansion and never registered or persisted as HoleFeature objects.
    Private Function AppendManufacturingFeatureNode(
        parentNode As DevExpress.XtraTreeList.Nodes.TreeListNode,
        displayName As String,
        feature As MachiningFeature) As DevExpress.XtraTreeList.Nodes.TreeListNode

        Dim label As String = displayName & " " & feature.ID.ToString()
        Dim isArrangement As Boolean = HolePatternGeometry.IsHoleArrangement(feature)
        Dim hitCount As Integer = 0

        If isArrangement Then
            hitCount = HolePatternGeometry.GetArrangementPoints(
                feature, matLength, matWidth).Count
            label &= " (" & hitCount.ToString() & " hits)"
        End If

        Dim featureNode = tlEntityList.AppendNode(New Object() {label}, parentNode)
        featureNode.Tag = feature

        If isArrangement Then
            featureNode.HasChildren = hitCount > 0
        End If

        Return featureNode
    End Function

    Private Sub tlEntityList_BeforeExpand(
        sender As Object, e As BeforeExpandEventArgs
    ) Handles tlEntityList.BeforeExpand

        If e.Node Is Nothing OrElse e.Node.Nodes.Count > 0 Then Return

        Dim feature As MachiningFeature = TryCast(e.Node.Tag, MachiningFeature)
        If Not HolePatternGeometry.IsHoleArrangement(feature) Then Return

        Dim points = HolePatternGeometry.GetArrangementPoints(
            feature, matLength, matWidth)

        If points.Count = 0 Then
            e.CanExpand = False
            e.Node.HasChildren = False
            Return
        End If

        tlEntityList.BeginUpdate()
        Try
            For i As Integer = 0 To points.Count - 1
                Dim pt As PointD = points(i)
                Dim hitName As String = "Hit " & (i + 1).ToString()
                Dim hitNode = tlEntityList.AppendNode(
                    New Object() {hitName & "  X=" & pt.X.ToString("F4") &
                        "  Y=" & pt.Y.ToString("F4")}, e.Node)

                ' Tag is an informational string, not an isSelectable.
                ' Keep full double precision available in the tooltip.
                hitNode.Tag = hitName & vbCrLf &
                    "X: " & pt.X.ToString("R") & vbCrLf &
                    "Y: " & pt.Y.ToString("R") & vbCrLf &
                    If(TypeOf feature Is BoltHoleCircleFeature,
                       "Index Angle: " & HolePatternGeometry.GetArrangementOrientation(feature, i).ToString("R") & vbCrLf,
                       "") &
                    "Informational hit - select the parent arrangement."
            Next
        Finally
            tlEntityList.EndUpdate()
        End Try
    End Sub

    Private Function IsArrangementHitNode(
        node As DevExpress.XtraTreeList.Nodes.TreeListNode) As Boolean

        If node Is Nothing OrElse node.ParentNode Is Nothing OrElse
           Not TypeOf node.Tag Is String Then Return False

        Return HolePatternGeometry.IsHoleArrangement(
            TryCast(node.ParentNode.Tag, MachiningFeature))
    End Function

    Private Sub tlEntityList_BeforeCheckNode(
        sender As Object, e As CheckNodeEventArgs
    ) Handles tlEntityList.BeforeCheckNode

        If IsArrangementHitNode(e.Node) Then e.CanCheck = False
    End Sub

    Private Sub tlEntityList_CustomDrawNodeCheckBox(
        sender As Object, e As CustomDrawNodeCheckBoxEventArgs
    ) Handles tlEntityList.CustomDrawNodeCheckBox

        If IsArrangementHitNode(e.Node) Then e.Handled = True
    End Sub

    Private Sub tlEntityList_Load(sender As Object, e As EventArgs) Handles tlEntityList.Load

        InitializeEntityList()

        RefreshEntityList()

    End Sub


    Private Sub tlEntityList_AfterCheckNode(
    sender As Object,
    e As NodeEventArgs) Handles tlEntityList.AfterCheckNode

        If _updatingEntityListSelection Then Return

        If e.Node Is Nothing Then Return

        Dim selectedObject As isSelectable =
        TryCast(e.Node.Tag, isSelectable)

        If selectedObject Is Nothing Then Return

        ' Special case:
        ' Unchecking an entity belonging to a selected profile.
        If Not e.Node.Checked Then

            Dim entity As GeoEntity =
            TryCast(selectedObject, GeoEntity)

            If entity IsNot Nothing AndAlso e.Node.ParentNode IsNot Nothing Then

                Dim profile As GeoProfile =
                TryCast(e.Node.ParentNode.Tag, GeoProfile)

                If profile IsNot Nothing AndAlso profile.IsSelected Then

                    _selectionManager.DeselectEntityFromProfile(
                    profile,
                    entity)

                    pnlPicmodeler.Invalidate()
                    Return

                End If

            End If

        End If

        ' Normal selection and deselection.
        _selectionManager.SetObjectSelected(
        selectedObject,
        e.Node.Checked)

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub SyncEntityListSelection()

        If tlEntityList.Nodes.Count = 0 Then Return

        _updatingEntityListSelection = True

        Try
            tlEntityList.BeginUpdate()

            Try
                For Each rootNode As DevExpress.XtraTreeList.Nodes.TreeListNode In
                    tlEntityList.Nodes

                    SyncEntityListNode(rootNode)

                Next

            Finally
                tlEntityList.EndUpdate()
            End Try

        Finally
            _updatingEntityListSelection = False
        End Try

    End Sub

    Private Sub SyncEntityListNode(
    node As DevExpress.XtraTreeList.Nodes.TreeListNode)

        Dim selectableObject As isSelectable =
        TryCast(node.Tag, isSelectable)

        If selectableObject IsNot Nothing Then

            Dim effectiveSelected As Boolean =
            selectableObject.IsSelected

            ' A selected profile makes all its
            ' constituent geometry effectively selected.
            If TypeOf selectableObject Is GeoEntity Then

                Dim parentNode As DevExpress.XtraTreeList.Nodes.TreeListNode =
                node.ParentNode

                If parentNode IsNot Nothing Then

                    Dim parentProfile As GeoProfile =
                    TryCast(parentNode.Tag, GeoProfile)

                    If parentProfile IsNot Nothing AndAlso
                   parentProfile.IsSelected Then

                        effectiveSelected = True

                    End If

                End If

            End If

            node.Checked = effectiveSelected

        End If

        ' Process child nodes.
        For Each childNode As DevExpress.XtraTreeList.Nodes.TreeListNode In
        node.Nodes

            SyncEntityListNode(childNode)

        Next

    End Sub

    Private Function GetEffectiveSelectionCount(
    selectedItems As IEnumerable(Of isSelectable)) As Integer

        Dim counted As New HashSet(Of isSelectable)

        For Each item As isSelectable In selectedItems

            If item Is Nothing Then Continue For

            counted.Add(item)

            Dim profile As GeoProfile = TryCast(item, GeoProfile)

            If profile IsNot Nothing AndAlso
               profile.Entities IsNot Nothing Then

                For Each entity As GeoEntity In profile.Entities

                    If entity IsNot Nothing Then
                        counted.Add(entity)
                    End If

                Next

            End If

        Next

        Return counted.Count

    End Function
    Private Sub tlEntityList_MouseMove(
    sender As Object,
    e As MouseEventArgs) Handles tlEntityList.MouseMove

        Dim hitInfo = tlEntityList.CalcHitInfo(e.Location)

        Dim hoveredObject As isSelectable = Nothing

        Dim newGroup As New HashSet(Of isSelectable)

        If hitInfo IsNot Nothing AndAlso
       hitInfo.Node IsNot Nothing Then

            Dim node = hitInfo.Node

            If TypeOf node.Tag Is WorkZone OrElse (node.Tag Is Nothing AndAlso node.Nodes.Count > 0) Then

                CollectEntityListHoverObjects(
                node,
                newGroup)

            Else

                hoveredObject =
                TryCast(node.Tag, isSelectable)

            End If

        End If

        ' Update group highlighting only when membership changes.
        Dim groupChanged As Boolean =
        Not _entityListHover.SetEquals(newGroup)

        If groupChanged Then

            _entityListHover.Clear()
            _entityListHover.UnionWith(newGroup)

        End If

        ' Preserve existing individual entity hover behavior.
        _selectionManager.SetHoveredObject(hoveredObject)

        If groupChanged Then

            pnlPicmodeler.Invalidate()

        End If

    End Sub
    Private Sub tlEntityList_MouseLeave(
    sender As Object,
    e As EventArgs) Handles tlEntityList.MouseLeave

        Dim groupChanged As Boolean =
        _entityListHover.Count > 0

        _entityListHover.Clear()

        _selectionManager.SetHoveredObject(Nothing)

        If groupChanged Then

            pnlPicmodeler.Invalidate()

        End If

    End Sub

    Private Sub toolTipControllerEntityList_GetActiveObjectInfo(
        sender As Object,
        e As ToolTipControllerGetActiveObjectInfoEventArgs
    ) Handles toolTipControllerEntityList.GetActiveObjectInfo

        If e.SelectedControl IsNot tlEntityList Then Return

        Dim mousePoint As Point =
            tlEntityList.PointToClient(Control.MousePosition)

        Dim hitInfo = tlEntityList.CalcHitInfo(mousePoint)

        If hitInfo Is Nothing OrElse hitInfo.Node Is Nothing Then Return

        If IsArrangementHitNode(hitInfo.Node) Then
            e.Info = New DevExpress.Utils.ToolTipControlInfo(
                hitInfo.Node, DirectCast(hitInfo.Node.Tag, String))
            Return
        End If

        Dim profile As GeoProfile =
    TryCast(hitInfo.Node.Tag, GeoProfile)

        If profile IsNot Nothing Then

            Dim profileTooltipText As String =
    "Profile ID: " & profile.ID.ToString() & vbCrLf &
        "Entities: " & profile.Entities.Count.ToString() & vbCrLf &
        "Segments: " & profile.Segments.Count.ToString() & vbCrLf &
        "Status: " & If(profile.IsClosed, "Closed", "Open")

            e.Info = New DevExpress.Utils.ToolTipControlInfo(
    hitInfo.Node,
    profileTooltipText)

            Return

        End If



        Dim hole As HoleFeature =
    TryCast(hitInfo.Node.Tag, HoleFeature)

        If hole IsNot Nothing Then


            Dim toolMember As ToolSetupMember =
    AppData.ToolSetupMembers.FirstOrDefault(
        Function(m) m.ID = hole.ToolSetupMemberID)


            Dim toolDescription As String = "Unassigned"

            If toolMember IsNot Nothing Then

                Dim tool = AppData.ToolCrib.FirstOrDefault(
        Function(t) t.ID = toolMember.ToolID)

                If tool IsNot Nothing Then
                    toolDescription = tool.Description
                End If

            End If


            Dim toolNumber As Integer = -1

            If toolMember IsNot Nothing Then

                Dim station = AppData.StationsTable.Rows.FirstOrDefault(
        Function(s) s.Value(Of Integer)("ID") = toolMember.StationID)

                If station IsNot Nothing Then
                    toolNumber = station.Value(Of Integer)("NCCodeNumber")
                End If

            End If



            Dim holeTooltipText As String =
        "Hole ID: " & hole.ID.ToString() & vbCrLf &
        "Feature: " & hole.FeatureType.ToString() & vbCrLf &
        "X: " & hole.X.ToString("F4") & vbCrLf &
        "Y: " & hole.Y.ToString("F4") & vbCrLf &
        "Angle: " & hole.Angle.ToString("F4") & vbCrLf &
        "Source Geometry ID: " & hole.SourceGeometryID.ToString() & vbCrLf &
        "Tool Setup Member ID: " & hole.ToolSetupMemberID.ToString() & vbCrLf &
        "Tool: " & toolDescription & vbCrLf &
        "CNC Tool Number: " & If(toolNumber >= 0,
                         toolNumber.ToString(),
                         "Not Assigned")

            e.Info = New DevExpress.Utils.ToolTipControlInfo(
        hitInfo.Node,
        holeTooltipText)

            Return

        End If




        Dim entity As GeoEntity =
    TryCast(hitInfo.Node.Tag, GeoEntity)

        If entity Is Nothing Then Return



        Dim tooltipText As String = "Entity ID: " & entity.ID.ToString()



        If TypeOf entity Is GeoLine Then

            Dim line As GeoLine = DirectCast(entity, GeoLine)

            If line.StartPoint IsNot Nothing AndAlso
               line.EndPoint IsNot Nothing Then

                Dim dx As Double = line.EndPoint.X - line.StartPoint.X
                Dim dy As Double = line.EndPoint.Y - line.StartPoint.Y

                Dim length As Double = Math.Sqrt(dx * dx + dy * dy)
                Dim angle As Double = Math.Atan2(dy, dx) * 180.0 / Math.PI

                tooltipText =
                    "Entity ID: " & line.ID.ToString() & vbCrLf &
                    "Start: X=" & line.StartPoint.X.ToString("F4") &
                    "  Y=" & line.StartPoint.Y.ToString("F4") & vbCrLf &
                    "End:   X=" & line.EndPoint.X.ToString("F4") &
                    "  Y=" & line.EndPoint.Y.ToString("F4") & vbCrLf &
                    "Length: " & length.ToString("F4") & vbCrLf &
                    "Angle: " & angle.ToString("F4") & "°"

            End If

        End If



        If TypeOf entity Is GeoArc Then

            Dim arc As GeoArc = DirectCast(entity, GeoArc)

            If arc.StartPoint IsNot Nothing AndAlso
       arc.EndPoint IsNot Nothing AndAlso
       arc.Center IsNot Nothing Then

                Dim direction As String =
            If(arc.IsClockwise, "CW", "CCW")

                tooltipText =
            "Entity ID: " & arc.ID.ToString() & vbCrLf &
            "Start: X=" & arc.StartPoint.X.ToString("F4") &
            "  Y=" & arc.StartPoint.Y.ToString("F4") & vbCrLf &
            "End:   X=" & arc.EndPoint.X.ToString("F4") &
            "  Y=" & arc.EndPoint.Y.ToString("F4") & vbCrLf &
            "Center: X=" & arc.Center.X.ToString("F4") &
            "  Y=" & arc.Center.Y.ToString("F4") & vbCrLf &
            "Radius: " & arc.Radius.ToString("F4") & vbCrLf &
            "Start Angle: " & arc.StartAngle.ToString("F4") & vbCrLf &
            "End Angle: " & arc.EndAngle.ToString("F4") & vbCrLf &
            "Direction: " & direction

            End If

        End If


        If TypeOf entity Is GeoCircle Then

            Dim circle As GeoCircle = DirectCast(entity, GeoCircle)

            If circle.Center IsNot Nothing Then

                tooltipText =
            "Entity ID: " & circle.ID.ToString() & vbCrLf &
            "Center: X=" & circle.Center.X.ToString("F4") &
            "  Y=" & circle.Center.Y.ToString("F4") & vbCrLf &
            "Radius: " & circle.Radius.ToString("F4") & vbCrLf &
            "Diameter: " & (circle.Radius * 2.0).ToString("F4")

            End If

        End If


        If TypeOf entity.Association Is Layer Then

            Dim cadLayer As Layer =
        DirectCast(entity.Association, Layer)

            tooltipText &= vbCrLf & "Layer: " & cadLayer.Name

        End If


        e.Info = New DevExpress.Utils.ToolTipControlInfo(
            hitInfo.Node,
            tooltipText)


    End Sub

    Private Sub tlEntityList_NodeCellStyle(
        sender As Object,
        e As GetCustomNodeCellStyleEventArgs
    ) Handles tlEntityList.NodeCellStyle

        If e.Node Is Nothing Then Return

        '---------------------------------------------
        ' Workzone node color
        '---------------------------------------------
        Dim zone As WorkZone =
    TryCast(e.Node.Tag, WorkZone)

        If zone IsNot Nothing Then

            If WorkzoneColors IsNot Nothing AndAlso
       WorkzoneColors.Length > 0 Then

                Dim colorIndex As Integer =
            zone.Index Mod WorkzoneColors.Length

                e.Appearance.ForeColor = WorkzoneColors(colorIndex)

            End If

            Return

        End If

        Dim entity As GeoEntity =
            TryCast(e.Node.Tag, GeoEntity)

        If entity IsNot Nothing Then

            e.Appearance.ForeColor = entity.Color

            Return

        End If

        Dim profile As GeoProfile =
    TryCast(e.Node.Tag, GeoProfile)

        If profile IsNot Nothing Then

            If profile.Entities IsNot Nothing AndAlso
       profile.Entities.Count > 0 Then

                Dim firstEntity As GeoEntity =
            profile.Entities(0)

                If firstEntity IsNot Nothing Then
                    e.Appearance.ForeColor = firstEntity.Color
                End If

            End If

            Return

        End If


        '---------------------------------------------
        ' ManufacturingGeo profile segment color
        '---------------------------------------------
        Dim pathSegment As IPathSegment =
    TryCast(e.Node.Tag, IPathSegment)

        If pathSegment IsNot Nothing Then

            ' The parent profile owns the tool assignment.
            If e.Node.ParentNode Is Nothing Then Return

            Dim parentFeature As MachiningFeature =
        TryCast(e.Node.ParentNode.Tag, MachiningFeature)

            If parentFeature Is Nothing Then Return

            Dim member = AppData.ToolSetupMembers.FirstOrDefault(
        Function(m) m.ID = parentFeature.ToolSetupMemberID)

            If member Is Nothing Then Return

            Dim segmentTool = AppData.ToolCrib.FirstOrDefault(
    Function(t) t.ID = member.ToolID)

            If segmentTool Is Nothing Then Return

            e.Appearance.ForeColor = segmentTool.Color

            Return

        End If



        Dim feature As MachiningFeature =
    TryCast(e.Node.Tag, MachiningFeature)

        If IsArrangementHitNode(e.Node) Then
            feature = TryCast(e.Node.ParentNode.Tag, MachiningFeature)
        End If
        If feature Is Nothing Then Return
        Dim toolMember = AppData.ToolSetupMembers.FirstOrDefault(
    Function(m) m.ID = feature.ToolSetupMemberID)

        If toolMember Is Nothing Then Return

        Dim tool = AppData.ToolCrib.FirstOrDefault(
    Function(t) t.ID = toolMember.ToolID)

        If tool Is Nothing Then Return

        e.Appearance.ForeColor = tool.Color
    End Sub

    Private Sub bbiForm1_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbiForm1.ItemClick
        PartGeometryBuilder.TestGeoProfilePathConversion()
        PartGeometryBuilder.TestContainmentPath()

        ToolShapes.Geometry2D.TestArcProperties()
        ToolShapes.Geometry2D.TestPointContainment()
        ToolShapes.Geometry2D.TestProfileContainment()
        ToolShapes.ConvexHullGeometry.TestArcParameterization()
        ToolShapes.ConvexHullGeometry.TestDoublePrecisionIntersections()
        ToolShapes.ToolShapePrecisionTests.TestStage3ToolShapes()
        AutoPunchingEngine.TestStage4StandardMatching()
        HolePatternGeometry.TestRowInXPrecision()
        modEdit.TestPartGeometryMove()
        modEdit.TestManufacturingGeometryMove()
        modEdit.TestUndoRedoHistory()
        modEdit.TestMoveUndoRedo()
        modEdit.TestCopyUndoRedo()
        modEdit.TestRotateUndoRedo()
        modEdit.TestMirrorUndoRedo()
        modEdit.TestScaleUndoRedo()
        modEdit.TestRemoveWorkZoneUndoRedo()
        modEdit.TestRemoveWorkZoneUndoRedo()
        modEdit.TestRemoveWorkZoneEdgeCases()
        ToolShapes.Geometry2D.TestSupportingIntersections()
        ToolShapes.Geometry2D.TestTrimExtendLineEndpoint()
        ToolShapes.Geometry2D.TestTrimExtendArcEndpoint()
        ToolShapes.Geometry2D.TestTrimExtendLineSolutions()
        ToolShapes.Geometry2D.TestTrimExtendArcSolutions()
        modEdit.TestTrimExtendPartGeometry()
        modEdit.TestManufacturingLogicalClosure()
        modEdit.TestTrimExtendManufacturingGeometry()
        modEdit.TestTrimExtendCombinedGeometry()
        modEdit.TestTrimExtendCombinedArcs()
        modEdit.TestTrimExtendCombinedIntegrity()
        ToolShapes.Geometry2D.TestLineSplitPoint()
        ToolShapes.Geometry2D.TestArcSplitPoint()
        ToolShapes.Geometry2D.TestLineNearPointSplit()
        ToolShapes.Geometry2D.TestArcNearPointSplit()
        ToolShapes.Geometry2D.TestSplitLineBoundary()
        ToolShapes.Geometry2D.TestSplitArcBoundary()
        ToolShapes.Geometry2D.TestLineLineSplitPoint()
        ToolShapes.Geometry2D.TestLineArcSplitPoints()
        ToolShapes.Geometry2D.TestArcArcSplitPoints()
        ToolShapes.Geometry2D.TestArcSplitParameter()
        ToolShapes.Geometry2D.TestLineSplitParameter()
        ToolShapes.Geometry2D.TestSplitLocationOrdering()
        ToolShapes.Geometry2D.TestCircleSplitLocationProcessing()
        ToolShapes.Geometry2D.TestLineSplitSegmentConstruction()
        ToolShapes.Geometry2D.TestLineSplitConstructionPrecision()
        ToolShapes.Geometry2D.TestArcSplitSegmentConstruction()
        ToolShapes.Geometry2D.TestArcSplitConstructionPrecision()
        ToolShapes.Geometry2D.TestCircleSplitSegmentConstruction()
        ToolShapes.Geometry2D.TestCircleSplitConstructionPrecision()
        PreviewColors.TestPreviewColors()
        modEdit.TestSplitPartLineConstruction()
        modEdit.TestSplitPartLineConstructionExtended()
        modEdit.TestSplitPartArcConstruction()
        modEdit.TestSplitPartCircleConstruction()
        modEdit.TestSplitPartConstructionInvalidInputs()
        modEdit.TestSplitProfileLineArcTraversal()
        modEdit.TestSplitProfileCircleTraversal()
        modEdit.TestSplitProfileLineMembership()
        modEdit.TestSplitProfileArcMembership()
        modEdit.TestSplitProfileCircleMembership()
        modEdit.TestSplitProfileInvalidMembership()
        modEdit.TestSplitManufacturingLineConstruction()
        modEdit.TestSplitManufacturingArcConstruction()
        modEdit.TestSplitManufacturingCircleConstruction()
        modEdit.TestSplitManufacturingInvalidConstruction()
        modEdit.TestSplitManufacturingPathLines()
        modEdit.TestSplitManufacturingPathArcs()
        modEdit.TestSplitManufacturingPathCircles()
        modEdit.TestSplitManufacturingPathCircleConnectivity()
        modEdit.TestSplitManufacturingPathCircleClosure()
        modEdit.TestSplitManufacturingContourPath()
        modEdit.TestSplitInvalidLineReplacementGeometry()
        modEdit.TestSplitInvalidArcReplacementGeometry()
        modEdit.TestSplitInvalidCircleReplacementGeometry()
        modEdit.TestSplitCanonicalCircleReplacementGeometry()
        modEdit.TestSplitManufacturingRejectionIntegrity()
        TestSplitPartRejectionIntegrity()
        modEdit.TestSplitPartProfileRejectionIntegrity()
        modEdit.TestSplitWorkZoneInheritance()
        modEdit.TestSplitStructuralStateCapture()
        modEdit.TestSplitGeometryWithUndo()
        modEdit.TestSplitGeometryWithUndo()
        HotSpotManager.DebugTestLineHotSpots()






    End Sub


    Private Sub TestHoleArrangementDefinitions()

        Try
            Dim filePath As String =
            IO.Path.Combine(dataFolder,
                "HoleArrangementDefinitions.json")


            Dim definitions As HoleArrangementDefinitions =
    HoleArrangementDefinitionLoader.Load(filePath)

            Dim definition As HoleArrangementDefinition =
    definitions.Arrangements.FirstOrDefault(
        Function(a) a.ID = 301)


            MessageBox.Show(
            "Arrangement: " & definition.Description &
            vbCrLf &
            "SNCS: " & definition.ID.ToString() &
            vbCrLf &
            "Parameters: " & definition.Parameters.Count.ToString(),
            "Hole Definition Test")

        Catch ex As Exception
            MessageBox.Show(
            ex.Message,
            "Hole Definition Error")
        End Try

    End Sub


    Private Sub InitializeHoleParameterValues(definition As HoleArrangementDefinition)

        _holeParameterValues.Clear()

        For Each parameter As HoleParameterDefinition In definition.Parameters

            If parameter.Editor = "Category" Then
                Continue For
            End If

            Dim value As New HoleParameterValue With {
            .Name = parameter.Name,
            .EnteredValue = If(parameter.Default Is Nothing,
                               "",
                               parameter.Default.ToString()),
            .EvaluatedValue = parameter.Default,
            .IsValid = True
        }

            _holeParameterValues(parameter.Name) = value

        Next

    End Sub
    Private Sub PopulateHoleArrangementGrid(
    definition As HoleArrangementDefinition)

        _currentHoleArrangement = definition

        InitializeHoleParameterValues(definition)

        For Each item In _holeParameterValues
            Debug.WriteLine(item.Key & " = " &
                    item.Value.EnteredValue)
        Next

        vgCreateHoles.BeginUpdate()

        Try
            vgCreateHoles.Rows.Clear()

            Dim category As New DevExpress.XtraVerticalGrid.Rows.CategoryRow()

            category.Properties.Caption = definition.Description
            category.Name = "catHoleArrangement"

            vgCreateHoles.Rows.Add(category)



            Dim section As DevExpress.XtraVerticalGrid.Rows.CategoryRow =
    category

            Dim sectionNumber As Integer = 0

            For Each parameter As HoleParameterDefinition In definition.Parameters

                If parameter.Editor = "Category" Then

                    sectionNumber += 1

                    section = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()

                    section.Name = "catHoleSection" & sectionNumber.ToString()
                    section.Properties.Caption = parameter.Display

                    vgCreateHoles.Rows.Add(section)

                Else

                    Dim editorRow As New DevExpress.XtraVerticalGrid.Rows.EditorRow()

                    editorRow.Name = parameter.Name
                    editorRow.Properties.Caption = parameter.Display

                    If parameter.Editor = "Double" OrElse
                         parameter.Editor = "Length" OrElse
                        parameter.Editor = "Angle" Then

                        editorRow.Properties.Value = If(parameter.Default Is Nothing, "", parameter.Default.ToString())

                    Else

                        editorRow.Properties.Value = parameter.Default

                    End If


                    If parameter.Editor = "ToolSelector" Then

                        Dim toolEditor As New DevExpress.XtraEditors.Repository.RepositoryItemLookUpEdit()

                        Dim installedTools As New List(Of ToolSelectionRow)()

                        If CurrentJob IsNot Nothing Then
                            installedTools =
            InstalledToolService.GetInstalledTools(
                CurrentJob.ToolSetupID)
                        End If

                        ' Forming is available only for a single-hole definition.
                        If definition.ID >= 301 AndAlso definition.ID <> 301 Then
                            installedTools = installedTools.Where(
                                Function(item) Not IsFormingToolMember(Convert.ToInt32(item.ID))).ToList()
                        End If

                        toolEditor.DataSource = installedTools

                        toolEditor.ValueMember = "ID"
                        toolEditor.DisplayMember = "Description"

                        toolEditor.Columns.Clear()

                        toolEditor.Columns.Add(
        New DevExpress.XtraEditors.Controls.LookUpColumnInfo(
            "ToolNumber", "Tool #", 60))

                        toolEditor.Columns.Add(
        New DevExpress.XtraEditors.Controls.LookUpColumnInfo(
            "Description", "Description", 200))

                        toolEditor.NullText = ""

                        editorRow.Properties.RowEdit = toolEditor

                    End If

                    section.ChildRows.Add(editorRow)


                    If parameter.Editor = "RepeatDirection" Then

                        Dim repeatEditor As New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()

                        repeatEditor.Items.Add("X")
                        repeatEditor.Items.Add("Y")

                        repeatEditor.TextEditStyle =
        DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor

                        editorRow.Properties.RowEdit = repeatEditor

                    End If

                    If parameter.Editor = "PrimaryAxis" Then

                        Dim axisEditor As New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()
                        axisEditor.Items.Add("X-Axis")
                        axisEditor.Items.Add("Y-Axis")
                        axisEditor.TextEditStyle =
                            DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
                        editorRow.Properties.RowEdit = axisEditor

                    End If

                    If parameter.Editor = "Direction" Then

                        Dim directionEditor As New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()

                        directionEditor.Items.Add("CW")
                        directionEditor.Items.Add("CCW")

                        directionEditor.TextEditStyle =
        DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor

                        editorRow.Properties.RowEdit = directionEditor

                    End If

                    If parameter.Editor = "Solution" Then

                        Dim solutionEditor As New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()

                        solutionEditor.Items.Add("Small")
                        solutionEditor.Items.Add("Large")

                        solutionEditor.TextEditStyle =
        DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor

                        editorRow.Properties.RowEdit = solutionEditor

                    End If

                    If parameter.Editor = "Double" OrElse
                        parameter.Editor = "Length" OrElse
                        parameter.Editor = "Angle" Then

                        Dim textEditor As New DevExpress.XtraEditors.Repository.RepositoryItemTextEdit()


                        editorRow.Properties.RowEdit = textEditor


                    End If


                    If parameter.Editor = "Integer" Then

                        Dim integerEditor As New DevExpress.XtraEditors.Repository.RepositoryItemSpinEdit()

                        integerEditor.IsFloatValue = False

                        integerEditor.Mask.EditMask = "d0"

                        editorRow.Properties.RowEdit = integerEditor

                    End If

                End If



            Next

        Finally
            vgCreateHoles.EndUpdate()
        End Try

        UpdateFormingMirrorRows()
        UpdateBoltKeepIndexRow()

    End Sub

    Private Sub vgCreateHoles_CellValueChanged(sender As Object, e As DevExpress.XtraVerticalGrid.Events.CellValueChangedEventArgs) Handles vgCreateHoles.CellValueChanged

        If _updatingHoleGrid Then Return

        If e.Row Is Nothing Then Return

        Dim parameterName As String = e.Row.Name

        Dim runtimeValue As HoleParameterValue = Nothing

        If Not _holeParameterValues.TryGetValue(
        parameterName, runtimeValue) Then
            Return
        End If

        runtimeValue.EnteredValue =
    If(e.Value Is Nothing, "", e.Value.ToString())

        Dim parameterDefinition As HoleParameterDefinition =
        _currentHoleArrangement.Parameters.FirstOrDefault(
            Function(p) p.Name = parameterName AndAlso
                        p.Editor <> "Category")

        If parameterDefinition Is Nothing Then Return

        If parameterDefinition.Editor = "Double" OrElse
           parameterDefinition.Editor = "Length" OrElse
           parameterDefinition.Editor = "Angle" Then

            Dim result As Double = 0

            runtimeValue.IsValid =
        HoleExpressionEvaluator.TryEvaluate(
            runtimeValue.EnteredValue, result)


            If runtimeValue.IsValid Then

                runtimeValue.EvaluatedValue = result

                _updatingHoleGrid = True

                Try
                    e.Row.Properties.Value =
                        result.ToString(
                            Globalization.CultureInfo.InvariantCulture)
                Finally
                    _updatingHoleGrid = False
                End Try

            Else

                runtimeValue.EvaluatedValue = Nothing

            End If


        Else

            runtimeValue.EvaluatedValue = e.Value
            runtimeValue.IsValid = True


            If parameterName = "tool" Then

                Dim memberID As Integer =
                    Convert.ToInt32(runtimeValue.EvaluatedValue)

                Dim member As ToolSetupMember =
                    AppData.ToolSetupMembers.FirstOrDefault(
                        Function(m) m.ID = memberID)

                If member IsNot Nothing Then

                    Dim station As Station = Nothing

                    If AppData.StationList IsNot Nothing Then

                        station = AppData.StationList.FirstOrDefault(
                            Function(s) s.ID = member.StationID)

                    End If

                    Dim canAutoIndex As Boolean =
                        station IsNot Nothing AndAlso
                        station.AutoIndex.GetValueOrDefault(False)



                    Dim angleValue As HoleParameterValue = Nothing

                    If _holeParameterValues.TryGetValue(
    "toolang", angleValue) Then

                        angleValue.EnteredValue =
        member.IndexAngle.ToString(
            Globalization.CultureInfo.InvariantCulture)

                        angleValue.EvaluatedValue = member.IndexAngle
                        angleValue.IsValid = True

                        _updatingHoleGrid = True

                        Try
                            Dim angleRow As DevExpress.XtraVerticalGrid.Rows.BaseRow =
    vgCreateHoles.Rows.Cast(Of DevExpress.XtraVerticalGrid.Rows.BaseRow)().
    SelectMany(Function(r) r.ChildRows.Cast(Of DevExpress.XtraVerticalGrid.Rows.BaseRow)()).
    FirstOrDefault(Function(r) r.Name = "toolang")

                            If angleRow IsNot Nothing Then

                                angleRow.Properties.Value = member.IndexAngle
                                angleRow.Properties.ReadOnly = Not canAutoIndex

                            End If

                        Finally
                            _updatingHoleGrid = False
                        End Try

                    End If


                End If

            End If

        End If

        If parameterName = "tool" OrElse parameterName = "soln(0)" OrElse
            parameterName = "soln(1)" Then
            UpdateFormingMirrorRows()
        End If

        If parameterName = "tool" OrElse parameterName = "keepindex" Then
            UpdateBoltKeepIndexRow()
        End If

    End Sub


    Private Sub TestHoleExpressionEvaluator()

        Dim expressions As String() = {
        "12+3",
        "1.5+0.375",
        "(10-2)/4",
        "10/0",
        "12+"
    }

        For Each expression As String In expressions

            Dim result As Double = 0

            Dim valid As Boolean =
            HoleExpressionEvaluator.TryEvaluate(expression, result)

            'Debug.WriteLine(
            'expression &
            '" | Valid = " & valid.ToString() &
            '" | Result = " & result.ToString(
            '    Globalization.CultureInfo.InvariantCulture))

        Next

    End Sub

    Private Sub vgCreateHoles_ShownEditor(
    sender As Object,
    e As EventArgs
) Handles vgCreateHoles.ShownEditor

        Dim textEditor As DevExpress.XtraEditors.TextEdit =
        TryCast(vgCreateHoles.ActiveEditor,
                DevExpress.XtraEditors.TextEdit)

        If textEditor Is Nothing Then Return

        Dim row = vgCreateHoles.FocusedRow

        If row IsNot Nothing Then

            Dim parameterName As String = row.Name

            If parameterName = "ps_x" OrElse
           parameterName = "ps_y" Then

                Dim runtimeValue As HoleParameterValue = Nothing

                If _holeParameterValues.TryGetValue(
                parameterName, runtimeValue) Then

                    ' Restore the original expression for editing.
                    textEditor.EditValue = runtimeValue.EnteredValue

                End If

            End If

        End If

        RemoveHandler textEditor.MouseUp,
        AddressOf HoleCoordinateEditor_MouseUp

        AddHandler textEditor.MouseUp,
        AddressOf HoleCoordinateEditor_MouseUp

        textEditor.SelectAll()

    End Sub

    Private Sub HoleCoordinateEditor_MouseUp(
    sender As Object,
    e As MouseEventArgs)

        If e.Button <> MouseButtons.Left Then Return

        Dim textEditor As DevExpress.XtraEditors.TextEdit =
        TryCast(sender, DevExpress.XtraEditors.TextEdit)

        If textEditor Is Nothing Then Return

        textEditor.SelectAll()

    End Sub

    Private Sub vgCreateHoles_CustomDrawRowValueCell(
        sender As Object,
        e As DevExpress.XtraVerticalGrid.Events.CustomDrawRowValueCellEventArgs
    ) Handles vgCreateHoles.CustomDrawRowValueCell

        If e.Row Is Nothing Then Return

        Dim parameterName As String = e.Row.Name

        If parameterName <> "ps_x" AndAlso
           parameterName <> "ps_y" Then
            Return
        End If

        Dim runtimeValue As HoleParameterValue = Nothing

        If Not _holeParameterValues.TryGetValue(
            parameterName, runtimeValue) Then
            Return
        End If

        If Not runtimeValue.IsValid Then

            e.Appearance.BackColor = Color.MistyRose
            e.Appearance.ForeColor = Color.DarkRed

        End If

    End Sub

    Private Sub vgCreateHoles_KeyUp(
        sender As Object,
        e As KeyEventArgs
    ) Handles vgCreateHoles.KeyUp

        If e.KeyCode = Keys.Enter Then

            e.Handled = True
            SendKeys.Send("{TAB}")

        End If

    End Sub

    ' Stage 4C.1: validate required CTGs only at explicit operator actions.
    ' The factory owns CTG validation; paint and AutoTool remain non-interactive.
    Private Function ValidateRequiredToolCtg(
        selectedTool As Tool,
        caption As String) As Boolean

        If selectedTool Is Nothing Then Return False
        If selectedTool.TypeID <> 25 AndAlso selectedTool.TypeID <> 29 Then Return True

        Try
            Dim shape As ToolShape = ToolShapeFactory.Create(selectedTool)
            If shape Is Nothing OrElse shape.CuttingProfile Is Nothing Then
                Throw New InvalidDataException("The CTG did not produce a valid tool profile.")
            End If
            Return True
        Catch ex As Exception
            Dim toolTypeName As String = If(selectedTool.TypeID = 25, "Forming", "Custom")
            MessageBox.Show(
                Me,
                toolTypeName & " tool '" & selectedTool.Description & "' cannot be used." &
                Environment.NewLine & Environment.NewLine & ex.Message &
                Environment.NewLine & Environment.NewLine &
                "Please correct the tool's CTG definition before using this tool.",
                caption,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)
            Return False
        End Try

    End Function

    Private Function GetInstalledToolForHole(memberID As Integer) As Tool

        Dim member As ToolSetupMember = Nothing
        If CurrentJob IsNot Nothing AndAlso AppData.ToolSetupMembers IsNot Nothing Then
            member = AppData.ToolSetupMembers.FirstOrDefault(
                Function(m) m.ID = memberID AndAlso m.ToolSetupID = CurrentJob.ToolSetupID)
        End If

        Dim selectedTool As Tool = Nothing
        If member IsNot Nothing AndAlso AppData.ToolCrib IsNot Nothing Then
            selectedTool = AppData.ToolCrib.FirstOrDefault(
                Function(t) t.ID = member.ToolID)
        End If

        Return selectedTool

    End Function

    Private Function IsFormingToolMember(memberID As Integer) As Boolean
        Dim selectedTool As Tool = GetInstalledToolForHole(memberID)
        Return selectedTool IsNot Nothing AndAlso selectedTool.TypeID = 25
    End Function

    Private Function IsHoleOptionChecked(parameterName As String) As Boolean
        Dim value As HoleParameterValue = Nothing
        Return _holeParameterValues.TryGetValue(parameterName, value) AndAlso
            value IsNot Nothing AndAlso value.EvaluatedValue IsNot Nothing AndAlso
            Convert.ToBoolean(value.EvaluatedValue)
    End Function

    Private Sub UpdateFormingMirrorRows()
        If _currentHoleArrangement Is Nothing OrElse
            _currentHoleArrangement.ID <> 301 Then Return

        Dim value As HoleParameterValue = Nothing
        Dim isForming As Boolean = False

        If _holeParameterValues.TryGetValue("tool", value) AndAlso
            value IsNot Nothing AndAlso value.EvaluatedValue IsNot Nothing Then

            Dim memberID As Integer
            If Integer.TryParse(value.EvaluatedValue.ToString(), memberID) Then
                isForming = IsFormingToolMember(memberID)
            End If
        End If

        For Each optionName As String In New String() {"soln(0)", "soln(1)"}
            Dim row As DevExpress.XtraVerticalGrid.Rows.BaseRow = FindHoleGridRow(optionName)
            If row Is Nothing Then Continue For

            ' Do not silently change an existing checked option. Allow the
            ' operator to uncheck it; once unchecked it cannot be re-enabled.
            row.Properties.ReadOnly = isForming AndAlso Not IsHoleOptionChecked(optionName)
        Next
    End Sub

    Private Function CanHoleMemberAutoIndex(memberID As Integer) As Boolean
        If CurrentJob Is Nothing OrElse AppData.ToolSetupMembers Is Nothing OrElse
           AppData.StationList Is Nothing Then Return False

        Dim member = AppData.ToolSetupMembers.FirstOrDefault(
            Function(m) m.ID = memberID AndAlso m.ToolSetupID = CurrentJob.ToolSetupID)
        If member Is Nothing Then Return False

        Dim station = AppData.StationList.FirstOrDefault(Function(s) s.ID = member.StationID)
        Return station IsNot Nothing AndAlso station.AutoIndex.GetValueOrDefault(False)
    End Function

    Private Sub UpdateBoltKeepIndexRow()
        If _currentHoleArrangement Is Nothing OrElse _currentHoleArrangement.ID <> 307 Then Return
        Dim keepRow = FindHoleGridRow("keepindex")
        If keepRow Is Nothing Then Return

        Dim value As HoleParameterValue = Nothing
        Dim memberID As Integer
        Dim canAutoIndex As Boolean =
            _holeParameterValues.TryGetValue("tool", value) AndAlso value IsNot Nothing AndAlso
            value.EvaluatedValue IsNot Nothing AndAlso Integer.TryParse(value.EvaluatedValue.ToString(), memberID) AndAlso
            CanHoleMemberAutoIndex(memberID)

        ' If the operator changes to a fixed station with True selected,
        ' allow clearing it explicitly; Accept rejects True until cleared.
        keepRow.Properties.ReadOnly = Not canAutoIndex AndAlso Not IsHoleOptionChecked("keepindex")
    End Sub

    Private Function ValidateHoleToolCtg() As Boolean

        Dim memberID As Integer =
            Convert.ToInt32(_holeParameterValues("tool").EvaluatedValue)

        Dim selectedTool As Tool = GetInstalledToolForHole(memberID)

        If selectedTool Is Nothing Then
            MessageBox.Show(
                Me,
                "Please select a valid tool from the current tool setup.",
                "Create Hole",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)
            Return False
        End If

        If selectedTool.TypeID = 25 Then
            If _currentHoleArrangement Is Nothing OrElse
                _currentHoleArrangement.ID <> 301 Then

                MessageBox.Show(
                    Me,
                    "Forming tools can only be used with the Single Hole definition.",
                    "Create Hole",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning)
                Return False
            End If

            If IsHoleOptionChecked("soln(0)") OrElse IsHoleOptionChecked("soln(1)") Then
                MessageBox.Show(
                    Me,
                    "Forming tools cannot be mirrored. Please clear Mirror X and Mirror Y.",
                    "Create Hole",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning)
                Return False
            End If
        End If

        Return ValidateRequiredToolCtg(selectedTool, "Create Hole")

    End Function

    Private Sub AcceptSingleHole()

        If _modelEditHistory.IsBusy Then Return

        Dim requiredParameters As String() = {
        "ps_x",
        "ps_y",
        "tool",
        "toolang",
        "soln(0)",
        "soln(1)",
        "soln(2)"
    }

        For Each parameterName As String In requiredParameters

            Dim parameterValue As HoleParameterValue = Nothing

            If Not _holeParameterValues.TryGetValue(
            parameterName, parameterValue) Then

                MessageBox.Show(
                "Missing required parameter: " & parameterName,
                "Create Hole",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

            If parameterValue Is Nothing OrElse
           Not parameterValue.IsValid OrElse
           parameterValue.EvaluatedValue Is Nothing Then

                MessageBox.Show(
                "Please enter a valid value for " & parameterName,
                "Create Hole",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

        Next

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then

            MessageBox.Show(
            "A production job with exactly one sheet is required.",
            "Create Hole",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        If Not ValidateHoleToolCtg() Then Return

        Dim mm As MM3 = targetSheet.ManufacturingModel

        If mm Is Nothing OrElse
       mm.ManufacturingGeometry Is Nothing Then

            Return

        End If

        Dim holeX As Double =
        Convert.ToDouble(
            _holeParameterValues("ps_x").EvaluatedValue)

        Dim holeY As Double =
        Convert.ToDouble(
            _holeParameterValues("ps_y").EvaluatedValue)

        Dim centered As Boolean =
        Convert.ToBoolean(
            _holeParameterValues("soln(2)").EvaluatedValue)

        Dim mirrorX As Boolean =
        Convert.ToBoolean(
            _holeParameterValues("soln(0)").EvaluatedValue)

        Dim mirrorY As Boolean =
        Convert.ToBoolean(
            _holeParameterValues("soln(1)").EvaluatedValue)

        If centered Then

            holeX = targetSheet.Length / 2.0
            holeY = targetSheet.Width / 2.0

        End If

        '--------------------------------------------------
        ' Prepare all new manufacturing features.
        '--------------------------------------------------
        Dim newFeatures As New List(Of MachiningFeature)

        Dim nextFeatureID As Integer = mm.GetNextFeatureID()

        Dim hole As New HoleFeature With {
        .ID = nextFeatureID,
        .FeatureType = MachiningFeatureType.Hole,
        .Description = "Single Hole",
        .X = holeX,
        .Y = holeY,
        .Angle = Convert.ToDouble(
            _holeParameterValues("toolang").EvaluatedValue),
        .ToolSetupMemberID = Convert.ToInt32(
            _holeParameterValues("tool").EvaluatedValue),
        .SourceGeometryID = 0
    }

        newFeatures.Add(hole)

        '--------------------------------------------------
        ' Mirror X
        '--------------------------------------------------
        If Not centered AndAlso mirrorX Then

            nextFeatureID += 1

            Dim mirroredHole As New HoleFeature With {
            .ID = nextFeatureID,
            .FeatureType = MachiningFeatureType.Hole,
            .Description = "Single Hole",
            .X = targetSheet.Length - holeX,
            .Y = holeY,
            .Angle = hole.Angle,
            .ToolSetupMemberID = hole.ToolSetupMemberID,
            .SourceGeometryID = 0
        }

            newFeatures.Add(mirroredHole)

        End If

        '--------------------------------------------------
        ' Mirror Y
        '--------------------------------------------------
        If Not centered AndAlso mirrorY Then

            nextFeatureID += 1

            Dim mirroredHoleY As New HoleFeature With {
            .ID = nextFeatureID,
            .FeatureType = MachiningFeatureType.Hole,
            .Description = "Single Hole",
            .X = holeX,
            .Y = targetSheet.Width - holeY,
            .Angle = hole.Angle,
            .ToolSetupMemberID = hole.ToolSetupMemberID,
            .SourceGeometryID = 0
        }

            newFeatures.Add(mirroredHoleY)

        End If

        '--------------------------------------------------
        ' Mirror X and Y
        '--------------------------------------------------
        If Not centered AndAlso mirrorX AndAlso mirrorY Then

            nextFeatureID += 1

            Dim mirroredHoleXY As New HoleFeature With {
            .ID = nextFeatureID,
            .FeatureType = MachiningFeatureType.Hole,
            .Description = "Single Hole",
            .X = targetSheet.Length - holeX,
            .Y = targetSheet.Width - holeY,
            .Angle = hole.Angle,
            .ToolSetupMemberID = hole.ToolSetupMemberID,
            .SourceGeometryID = 0
        }

            newFeatures.Add(mirroredHoleXY)

        End If

        '--------------------------------------------------
        ' Commit all holes as one Undo/Redo transaction.
        '--------------------------------------------------
        If Not CommitCreatedManufacturingGeometry(
        mm,
        newFeatures,
        "Create Hole") Then

            Return

        End If

    End Sub
    Private Sub btnAcceptHole_Click(
    sender As Object,
    e As EventArgs
) Handles btnAcceptHole.Click

        If _currentHoleArrangement Is Nothing Then

            MessageBox.Show(
            "No creation definition is selected.",
            "Create Geometry",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        'Validate the active CAD layer for nominal geometry creation.
        If _activeCreateOperation = "Line" OrElse
   _activeCreateOperation = "Arc" Then

            Dim activeTool As Tool = TryCast(_activeAssociation, Tool)
            If activeTool IsNot Nothing AndAlso activeTool.TypeID = 25 Then
                MessageBox.Show(
                    Me,
                    "Forming tools are single-hit tools and cannot create line or arc toolpaths.",
                    "Create Geometry",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning)
                Return
            End If

            If activeTool IsNot Nothing AndAlso
                (activeTool.TypeID = 7 OrElse activeTool.TypeID = 8 OrElse activeTool.TypeID = 12) Then

                MessageBox.Show(
                    Me,
                    "Drill, Tap and Center Punch tools cannot create line or arc toolpaths. Use a hole definition instead.",
                    "Create Geometry",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning)
                Return
            End If

            Dim targetSheet As JobSheet = GetCurrentJobSheet()

            If targetSheet Is Nothing OrElse
       targetSheet.Parts Is Nothing OrElse
       targetSheet.Parts.Count <> 1 Then

                MessageBox.Show(
            "A production job with exactly one sheet and one Part is required.",
            "Create Geometry",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

                Return

            End If

            Dim activeLayer As Layer = Nothing

            If Not TypeOf _activeAssociation Is Tool AndAlso
                Not TryGetActiveLayer(targetSheet.Parts(0), activeLayer) Then

                MessageBox.Show(
            "Please select a valid active CAD layer.",
            "Create Geometry",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

                Return

            End If


            'Validate tangent entity references required by this definition.
            For Each parameter In _currentHoleArrangement.Parameters

                If parameter.Editor <> "TangentEntitySelector" Then
                    Continue For
                End If

                Dim parameterValue As HoleParameterValue = Nothing

                If Not _holeParameterValues.TryGetValue(
                    parameter.Name, parameterValue) Then

                    MessageBox.Show(
                        "Please select the required tangent entity.",
                        "Create Geometry",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning)

                    Return

                End If

                Dim selection As TangentSelection =
                    TryCast(parameterValue.EvaluatedValue, TangentSelection)

                If Not IsValidTangentSelection(
                    selection, targetSheet.Parts(0)) Then

                    MessageBox.Show(
                        "The selected tangent entity is no longer valid." &
                        Environment.NewLine &
                        "Please select the tangent entity again.",
                        "Create Geometry",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning)

                    Return

                End If

            Next

        End If



        Select Case _activeCreateOperation

            Case "Line"

                Select Case _currentHoleArrangement.ID

                    Case 101
                        AcceptLine2Pt()

                    Case 102
                        AcceptLineLengthAngle()

                    Case 103
                        AcceptLineStartPtEndTan()

                    Case 104
                        AcceptLineStartTanEndPt()

                    Case 105
                        AcceptLineStartTanEndTan()

                    Case Else
                        MessageBox.Show(
                        "Line definition " &
                        _currentHoleArrangement.ID.ToString() &
                        " is not yet implemented.",
                        "Create Line",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information)

                End Select

            Case "Arc"

                Select Case _currentHoleArrangement.ID

                    Case 201
                        AcceptCircleCenterRadius()

                    Case 202
                        AcceptArcThreePoints()

                    Case 203
                        AcceptArcStartEndRadius()

                    Case 204
                        AcceptArcStartCenterAngle()

                    Case 205
                        AcceptArcStartCenterEnd()

                    Case 206
                        AcceptArcStartPointEndTangent()

                    Case 207
                        AcceptArcStartTangentEndPoint()

                    Case 208
                        AcceptArcStartTangentEndTangent()

                    Case Else
                        MessageBox.Show(
                        "Arc definition " &
                        _currentHoleArrangement.ID.ToString() &
                        " is not yet implemented.",
                        "Create Arc",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information)

                End Select

            Case "Hole"

                Select Case _currentHoleArrangement.ID

                    Case 301
                        AcceptSingleHole()

                    Case 302
                        AcceptLineOfHoles(HoleRepeatDirection.X)

                    Case 303
                        AcceptLineOfHoles(HoleRepeatDirection.Y)

                    Case 304
                        AcceptLineOfHolesAtAngleNormal()

                    Case 305
                        AcceptLineOfHolesAtAngleParallel()

                    Case 306
                        AcceptGridOfHoles()

                    Case 307
                        AcceptBoltHoleCircle()

                    Case Else
                        MessageBox.Show(
                        "Hole arrangement SNCS " &
                        _currentHoleArrangement.ID.ToString() &
                        " is not yet implemented.",
                        "Create Hole",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information)

                End Select

        End Select

    End Sub

    Private Function CommitCreatedLine(
    x1 As Double,
    y1 As Double,
    x2 As Double,
    y2 As Double) As Boolean

        If _modelEditHistory.IsBusy Then Return False

        '--------------------------------------------------
        ' Validate the calculated geometry.
        '--------------------------------------------------

        If Double.IsNaN(x1) OrElse
       Double.IsInfinity(x1) OrElse
       Double.IsNaN(y1) OrElse
       Double.IsInfinity(y1) OrElse
       Double.IsNaN(x2) OrElse
       Double.IsInfinity(x2) OrElse
       Double.IsNaN(y2) OrElse
       Double.IsInfinity(y2) Then

            MessageBox.Show(
            "The specified parameters do not produce a valid line.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return False

        End If

        If x1 = x2 AndAlso y1 = y2 Then

            MessageBox.Show(
            "Start Point and End Point cannot be identical.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return False

        End If

        '--------------------------------------------------
        ' Validate the production model.
        '--------------------------------------------------

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then

            MessageBox.Show(
            "A production job with exactly one sheet is required.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return False

        End If

        Dim mm As MM3 = targetSheet.ManufacturingModel

        If mm Is Nothing Then

            MessageBox.Show(
            "The current sheet has no Manufacturing Model.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return False

        End If

        If targetSheet.Parts Is Nothing OrElse
       targetSheet.Parts.Count <> 1 OrElse
       targetSheet.Parts(0) Is Nothing Then

            MessageBox.Show(
            "The current sheet must contain exactly one Part.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return False

        End If

        Dim targetPart As Part = targetSheet.Parts(0)

        If targetPart.Geometry Is Nothing OrElse
       mm.ManufacturingGeometry Is Nothing Then

            MessageBox.Show(
            "The production geometry collections are not available.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return False

        End If

        '--------------------------------------------------
        ' Create ManufacturingGeo when the active
        ' association is a Tool.
        '--------------------------------------------------

        If TypeOf _activeAssociation Is Tool Then

            Dim factory As New ManufacturingFeatureFactory()

            Dim activeTool As Tool =
            DirectCast(_activeAssociation, Tool)

            '--------------------------------------------
            ' Resolve tool index angle.
            '--------------------------------------------
            Dim indexAngle As Double = _activeToolIndexAngle

            Dim member As ToolSetupMember =
    AppData.ToolSetupMembers.FirstOrDefault(
        Function(m) m.ID = _activeToolSetupMemberID)

            If member Is Nothing Then
                MessageBox.Show(
        "The active tool setup member could not be found.",
        "Create Line",
        MessageBoxButtons.OK,
        MessageBoxIcon.Warning)

                Return False
            End If

            Dim station =
    AppData.StationList.FirstOrDefault(
        Function(s) s.ID = member.StationID)

            If station Is Nothing Then
                MessageBox.Show(
        "The active tool station could not be found.",
        "Create Line",
        MessageBoxButtons.OK,
        MessageBoxIcon.Warning)

                Return False
            End If

            If station.AutoIndex.GetValueOrDefault(False) Then

                indexAngle =
        Math.Atan2(y2 - y1, x2 - x1) *
        180.0R / Math.PI

                If indexAngle < 0.0R Then
                    indexAngle += 360.0R
                End If

            End If

            Dim shape As ToolShapes.ToolShape =
            ToolShapes.ToolShapeFactory.Create(activeTool)

            Dim contour As ContourFeature

            Try

                contour = factory.CreateLinearContour(
                x1,
                y1,
                x2,
                y2,
                shape,
                indexAngle,
                _activeCutSide,
                _activeDistance)

            Catch ex As ArgumentException

                MessageBox.Show(
                ex.Message,
                "Create Line",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return False

            End Try

            contour.ID = mm.GetNextFeatureID()
            contour.ToolSetupMemberID = _activeToolSetupMemberID
            contour.OverLap = _activeOverlap
            contour.DOff = _activeDOff

            Return CommitCreatedManufacturingGeometry(
            mm,
            New MachiningFeature() {contour},
            "Create Line")

        End If

        '--------------------------------------------------
        ' Create nominal PartGeo.
        '--------------------------------------------------

        Dim creator As New CreateGeo()

        Dim newLine As GeoLine =
        creator.CreateLine(x1, y1, x2, y2)

        If newLine Is Nothing Then

            MessageBox.Show(
            "The specified parameters do not produce a valid line.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return False

        End If

        newLine.Association = _activeAssociation

        Return CommitCreatedPartGeometry(
        targetPart,
        newLine,
        "Create Line")

    End Function
    Private Sub AcceptLine2Pt()

        If _modelEditHistory.IsBusy Then Return

        Dim creationRecorded As Boolean = False

        Try

            Dim requiredParameters As String() =
            {"ps_x", "ps_y", "pe_x", "pe_y"}

            For Each parameterName As String In requiredParameters

                Dim parameterValue As HoleParameterValue = Nothing

                If Not _holeParameterValues.TryGetValue(
                parameterName, parameterValue) Then

                    MessageBox.Show(
                    "Missing required parameter: " & parameterName,
                    "Create Line",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning)

                    Return

                End If

                If Not parameterValue.IsValid OrElse
               parameterValue.EvaluatedValue Is Nothing Then

                    MessageBox.Show(
                    "Please enter a valid value for " & parameterName,
                    "Create Line",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning)

                    Return

                End If

            Next

            Dim x1 As Double =
            Convert.ToDouble(_holeParameterValues("ps_x").EvaluatedValue)

            Dim y1 As Double =
            Convert.ToDouble(_holeParameterValues("ps_y").EvaluatedValue)

            Dim x2 As Double =
            Convert.ToDouble(_holeParameterValues("pe_x").EvaluatedValue)

            Dim y2 As Double =
            Convert.ToDouble(_holeParameterValues("pe_y").EvaluatedValue)

            '--------------------------------------------------
            ' Reject zero-length lines and preserve grid focus.
            '--------------------------------------------------

            If x1 = x2 AndAlso y1 = y2 Then

                MessageBox.Show(
                "Start Point and End Point cannot be identical.",
                "Create Line",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Dim endPointRow = FindHoleGridRow("catHoleSection2")

                If endPointRow IsNot Nothing Then
                    vgCreateHoles.FocusedRow = endPointRow
                    vgCreateHoles.Focus()
                End If

                Return

            End If

            '--------------------------------------------------
            ' Commit through the common line creation function.
            '--------------------------------------------------

            If Not CommitCreatedLine(x1, y1, x2, y2) Then
                Return
            End If

            creationRecorded = _expectedEditState IsNot Nothing

            '--------------------------------------------------
            ' Preserve coordinates and return to Start Pt.
            '--------------------------------------------------

            Dim startPointRow = FindHoleGridRow("catHoleSection1")

            If startPointRow IsNot Nothing Then
                vgCreateHoles.FocusedRow = startPointRow
                vgCreateHoles.Focus()
            End If

        Catch ex As Exception

            If Not creationRecorded Then
                InvalidateModelEditHistory()
            End If

            MessageBox.Show(
            Me,
            ex.Message,
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        Finally

            UpdateModelHistoryButtons()

        End Try

    End Sub
    Private Sub AcceptLineLengthAngle()

        If _modelEditHistory.IsBusy Then Return

        Dim requiredParameters As String() =
        {"ps_x", "ps_y", "length", "angle"}

        For Each parameterName As String In requiredParameters

            Dim parameterValue As HoleParameterValue = Nothing

            If Not _holeParameterValues.TryGetValue(
            parameterName, parameterValue) Then

                MessageBox.Show(
                "Missing required parameter: " & parameterName,
                "Create Line",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

            If parameterValue Is Nothing OrElse
           Not parameterValue.IsValid OrElse
           parameterValue.EvaluatedValue Is Nothing Then

                MessageBox.Show(
                "Please enter a valid value for " & parameterName,
                "Create Line",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

        Next

        Dim x1 As Double =
        Convert.ToDouble(_holeParameterValues("ps_x").EvaluatedValue)

        Dim y1 As Double =
        Convert.ToDouble(_holeParameterValues("ps_y").EvaluatedValue)

        Dim length As Double =
        Convert.ToDouble(_holeParameterValues("length").EvaluatedValue)

        Dim angle As Double =
        Convert.ToDouble(_holeParameterValues("angle").EvaluatedValue)

        If length = 0 Then

            MessageBox.Show(
            "Line Length cannot be zero.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        'Convert degrees to radians.
        Dim radians As Double = angle * Math.PI / 180.0

        'Calculate End Point.
        Dim x2 As Double = x1 + length * Math.Cos(radians)
        Dim y2 As Double = y1 + length * Math.Sin(radians)

        If Not CommitCreatedLine(x1, y1, x2, y2) Then
            Return
        End If

        'Return focus to Start Pt.
        Dim startPointRow = FindHoleGridRow("catHoleSection1")

        If startPointRow IsNot Nothing Then
            vgCreateHoles.FocusedRow = startPointRow
            vgCreateHoles.Focus()
        End If

    End Sub

    Private Sub AcceptLineStartPtEndTan()

        If _modelEditHistory.IsBusy Then Return

        Dim requiredParameters As String() =
        {"ps_x", "ps_y", "etan"}

        For Each parameterName As String In requiredParameters

            Dim parameterValue As HoleParameterValue = Nothing

            If Not _holeParameterValues.TryGetValue(
            parameterName, parameterValue) Then

                MessageBox.Show(
                "Missing required parameter: " & parameterName,
                "Create Line",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

            If parameterValue Is Nothing OrElse
           Not parameterValue.IsValid OrElse
           parameterValue.EvaluatedValue Is Nothing Then

                MessageBox.Show(
                "Please enter a valid value for " & parameterName,
                "Create Line",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

        Next

        Dim x1 As Double =
        Convert.ToDouble(_holeParameterValues("ps_x").EvaluatedValue)

        Dim y1 As Double =
        Convert.ToDouble(_holeParameterValues("ps_y").EvaluatedValue)

        Dim tangent As TangentSelection =
        TryCast(_holeParameterValues("etan").EvaluatedValue,
                TangentSelection)

        If tangent Is Nothing Then

            MessageBox.Show(
            "Please select an End Tan entity.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        Dim x2 As Double
        Dim y2 As Double

        If Not TangentGeometry.TryGetTangentPoint(
        x1, y1, tangent, x2, y2) Then

            MessageBox.Show(
            "No valid tangent solution exists.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        If Not CommitCreatedLine(x1, y1, x2, y2) Then
            Return
        End If

        'Return focus to Start Pt.
        Dim startPointRow = FindHoleGridRow("catHoleSection1")

        If startPointRow IsNot Nothing Then
            vgCreateHoles.FocusedRow = startPointRow
            vgCreateHoles.Focus()
        End If

    End Sub

    Private Function GetCurrentJobSheet() As JobSheet

        If CurrentProductionJob Is Nothing OrElse
       CurrentProductionJob.JobSheets Is Nothing Then

            Return Nothing

        End If

        If CurrentProductionJob.JobSheets.Count <> 1 Then
            Return Nothing
        End If

        Return CurrentProductionJob.JobSheets(0)

    End Function

    Private Sub ProfileBlend_ItemClick(sender As Object, e As ItemClickEventArgs) Handles ProfileBlend.ItemClick

        'PartGeometryBuilder.TestGeoCleanTolerance()
        'PartGeometryBuilder.TestGeoCleanTolerance02()
        'PartGeometryBuilder.TestGeoCleanTolerance03()
        'PartGeometryBuilder.TestGeoCleanTolerance04()
        'PartGeometryBuilder.TestGeoCleanTolerance05()
        'PartGeometryBuilder.TestGeoCleanTolerance06()
        'PartGeometryBuilder.TestGeoCleanTolerance07()
        'PartGeometryBuilder.TestGeoCleanTolerance08()
        'PartGeometryBuilder.TestGeoCleanTolerance09()
        'PartGeometryBuilder.TestGeoCleanTolerance10()
        'PartGeometryBuilder.TestGeoCleanTolerance11()
        'PartGeometryBuilder.TestGeoCleanTolerance12()
        'PartGeometryBuilder.TestGeoCleanTolerance13()
        'PartGeometryBuilder.TestGeoCleanTolerance14()
        'PartGeometryBuilder.TestGeoCleanTolerance15()
        'PartGeometryBuilder.TestGeoCleanTolerance16()
        'PartGeometryBuilder.TestGeoCleanTolerance17()
        'PartGeometryBuilder.TestGeoCleanTolerance18()
        ToolShapes.Geometry2D.TestFilletLineLineGroupA()
        ToolShapes.Geometry2D.TestFilletLineLineGroupB()
        ToolShapes.Geometry2D.TestFilletLineLineGroupC()
        ToolShapes.Geometry2D.TestFilletLineLineGroupD()
        ToolShapes.Geometry2D.TestFilletLineLineGroupE()
        ToolShapes.Geometry2D.TestFilletLineLineGroupF()
        ToolShapes.Geometry2D.TestFilletLineLineGroupG()
        ToolShapes.Geometry2D.TestFilletLineLineGroupH()
        ToolShapes.Geometry2D.TestFilletLineLineGroupI()
        ToolShapes.Geometry2D.TestFilletLineLineGroupJ()
        ToolShapes.Geometry2D.TestFilletLineLineGroupK()
        ToolShapes.Geometry2D.TestFilletLineArcCandidates()
        ToolShapes.Geometry2D.TestFilletLineArcCalculation()
        ToolShapes.Geometry2D.TestFilletLineArcFinalRegression()
        ToolShapes.Geometry2D.TestFilletArcArcCandidates()
        ToolShapes.Geometry2D.TestFilletArcArcCalculation()
        ToolShapes.Geometry2D.TestFilletArcArcFinalRegression()
        ToolShapes.Geometry2D.TestFilletFiniteJunctionRegression()
        modEdit.TestFilletPartProfileTransactions()
        modEdit.TestFilletNegativeRadius()
        modEdit.TestFilletManufacturingTransactions()
        modEdit.TestFilletManufacturingRejectionIntegrity()
        modEdit.TestPartGeoChainUnchainRegression()
        modEdit.TestManufacturingGeoChainUnchainRegression()
        modEdit.TestMixedGeoUnchainRegression()



    End Sub


    Private Sub cbeHoleDefinition_SelectedIndexChanged(
    sender As Object,
    e As EventArgs
) Handles cbeHoleDefinition.SelectedIndexChanged

        If _holeArrangementDefinitions Is Nothing Then Return

        Dim selectedIndex As Integer =
        cbeHoleDefinition.SelectedIndex

        If selectedIndex < 0 Then Return

        If selectedIndex >=
        _holeArrangementDefinitions.Arrangements.Count Then Return

        Dim definition As HoleArrangementDefinition =
        _holeArrangementDefinitions.Arrangements(selectedIndex)

        PopulateHoleArrangementGrid(definition)

    End Sub


    Private Sub bbCreateHole_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbCreateHole.ItemClick

        CloseFilletOperation()
        HideChainPanels()

        dockPanelCreateHole.Show()

        Dim filePath As String =
            IO.Path.Combine(
                dataFolder,
                "HoleArrangementDefinitions.json")


        _holeArrangementDefinitions =
    HoleArrangementDefinitionLoader.Load(filePath)

        Dim definitions As HoleArrangementDefinitions =
    _holeArrangementDefinitions

        cbeHoleDefinition.Properties.Items.Clear()

        For Each arrangement As HoleArrangementDefinition In definitions.Arrangements
            cbeHoleDefinition.Properties.Items.Add(arrangement.Description)
        Next

        Dim definition As HoleArrangementDefinition =
            definitions.Arrangements.FirstOrDefault(
                Function(a) a.ID = 301)

        If definition Is Nothing Then
            MessageBox.Show("Single Hole definition not found.")
            Return
        End If

        cbeHoleDefinition.SelectedIndex = 0

        PopulateHoleArrangementGrid(definition)

        _activeCreateOperation = "Hole"

    End Sub

    Private Sub AcceptLineOfHolesAtAngleNormal()

        If _modelEditHistory.IsBusy Then Return

        For Each parameterName As String In New String() {
        "ps_x", "ps_y", "tool", "toolang",
        "qty", "spacing", "angle"}

            Dim parameterValue As HoleParameterValue = Nothing

            If Not _holeParameterValues.TryGetValue(parameterName, parameterValue) OrElse
           parameterValue Is Nothing OrElse
           Not parameterValue.IsValid OrElse
           parameterValue.EvaluatedValue Is Nothing Then

                MessageBox.Show("Please enter a valid value for " & parameterName,
                            "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return

            End If

        Next

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then

            MessageBox.Show("A production job with exactly one sheet is required.",
                        "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        If Not ValidateHoleToolCtg() Then Return

        Dim mm As MM3 = targetSheet.ManufacturingModel

        If mm Is Nothing OrElse
       mm.ManufacturingGeometry Is Nothing Then

            Return

        End If

        Dim row As New LineOfHolesAtAngleNormalFeature With {
        .FeatureType = MachiningFeatureType.LineOfHolesAtAngleNormal,
        .Description = "At Angle / Dist Normal",
        .StartX = Convert.ToDouble(_holeParameterValues("ps_x").EvaluatedValue),
        .StartY = Convert.ToDouble(_holeParameterValues("ps_y").EvaluatedValue),
        .Count = Convert.ToInt32(_holeParameterValues("qty").EvaluatedValue),
        .Spacing = Convert.ToDouble(_holeParameterValues("spacing").EvaluatedValue),
        .Angle = Convert.ToDouble(_holeParameterValues("angle").EvaluatedValue),
        .ToolSetupMemberID = Convert.ToInt32(_holeParameterValues("tool").EvaluatedValue)
    }

        row.Parameters.Orientation =
        Convert.ToDouble(_holeParameterValues("toolang").EvaluatedValue)

        row.Parameters.CannedCycle =
        IsHoleOptionChecked("soln(3)")

        If Not HolePatternGeometry.IsValidAngleNormal(row) Then

            MessageBox.Show("Enter a positive quantity, valid spacing, and finite coordinates and angles.",
                        "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        row.ID = mm.GetNextFeatureID()

        If Not CommitCreatedManufacturingGeometry(
        mm,
        New MachiningFeature() {row},
        "Create " & row.Description) Then

            Return

        End If

    End Sub
    Private Sub AcceptLineOfHolesAtAngleParallel()

        If _modelEditHistory.IsBusy Then Return

        For Each parameterName As String In New String() {
        "ps_x", "ps_y", "tool", "toolang",
        "qty", "spacing_x", "spacing_y"}

            Dim parameterValue As HoleParameterValue = Nothing

            If Not _holeParameterValues.TryGetValue(parameterName, parameterValue) OrElse
           parameterValue Is Nothing OrElse
           Not parameterValue.IsValid OrElse
           parameterValue.EvaluatedValue Is Nothing Then

                MessageBox.Show("Please enter a valid value for " & parameterName,
                            "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return

            End If

        Next

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then

            MessageBox.Show("A production job with exactly one sheet is required.",
                        "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        If Not ValidateHoleToolCtg() Then Return

        Dim mm As MM3 = targetSheet.ManufacturingModel

        If mm Is Nothing OrElse
       mm.ManufacturingGeometry Is Nothing Then

            Return

        End If

        Dim row As New LineOfHolesAtAngleParallelFeature With {
        .FeatureType = MachiningFeatureType.LineOfHolesAtAngleParallel,
        .Description = "At Angle / Dist Parallel",
        .StartX = Convert.ToDouble(_holeParameterValues("ps_x").EvaluatedValue),
        .StartY = Convert.ToDouble(_holeParameterValues("ps_y").EvaluatedValue),
        .Count = Convert.ToInt32(_holeParameterValues("qty").EvaluatedValue),
        .XSpacing = Convert.ToDouble(_holeParameterValues("spacing_x").EvaluatedValue),
        .YSpacing = Convert.ToDouble(_holeParameterValues("spacing_y").EvaluatedValue),
        .ToolSetupMemberID = Convert.ToInt32(_holeParameterValues("tool").EvaluatedValue)
    }

        row.Parameters.Orientation =
        Convert.ToDouble(_holeParameterValues("toolang").EvaluatedValue)

        row.Parameters.CannedCycle =
        IsHoleOptionChecked("soln(3)")

        If Not HolePatternGeometry.IsValidAngleParallel(row) Then

            MessageBox.Show("Enter a positive quantity and finite coordinates, spacings and index angle. At least one spacing must be nonzero for multiple hits.",
                        "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        row.ID = mm.GetNextFeatureID()

        If Not CommitCreatedManufacturingGeometry(
        mm,
        New MachiningFeature() {row},
        "Create " & row.Description) Then

            Return

        End If

    End Sub
    Private Sub AcceptBoltHoleCircle()

        If _modelEditHistory.IsBusy Then Return

        For Each parameterName As String In New String() {
        "ps_x", "ps_y", "tool", "toolang",
        "qty", "radius", "startangle", "incrementangle"}

            Dim parameterValue As HoleParameterValue = Nothing

            If Not _holeParameterValues.TryGetValue(parameterName, parameterValue) OrElse
           parameterValue Is Nothing OrElse
           Not parameterValue.IsValid OrElse
           parameterValue.EvaluatedValue Is Nothing Then

                MessageBox.Show("Please enter a valid value for " & parameterName,
                            "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return

            End If

        Next

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then

            MessageBox.Show("A production job with exactly one sheet is required.",
                        "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        If Not ValidateHoleToolCtg() Then Return

        Dim mm As MM3 = targetSheet.ManufacturingModel

        If mm Is Nothing OrElse
       mm.ManufacturingGeometry Is Nothing Then

            Return

        End If

        Dim memberID As Integer =
        Convert.ToInt32(_holeParameterValues("tool").EvaluatedValue)

        Dim keepIndex As Boolean =
        IsHoleOptionChecked("keepindex")

        If keepIndex AndAlso Not CanHoleMemberAutoIndex(memberID) Then

            MessageBox.Show("Keep Index Angle requires an auto-index station. Please clear Keep Index Angle.",
                        "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        Dim bolt As New BoltHoleCircleFeature With {
        .FeatureType = MachiningFeatureType.BoltHoleCircle,
        .Description = "Bolt Hole Circle",
        .CenterX = Convert.ToDouble(_holeParameterValues("ps_x").EvaluatedValue),
        .CenterY = Convert.ToDouble(_holeParameterValues("ps_y").EvaluatedValue),
        .Count = Convert.ToInt32(_holeParameterValues("qty").EvaluatedValue),
        .Radius = Convert.ToDouble(_holeParameterValues("radius").EvaluatedValue),
        .StartAngle = Convert.ToDouble(_holeParameterValues("startangle").EvaluatedValue),
        .IncrementAngle = Convert.ToDouble(_holeParameterValues("incrementangle").EvaluatedValue),
        .KeepIndexAngle = keepIndex,
        .ToolSetupMemberID = memberID
    }

        bolt.Parameters.Orientation =
        Convert.ToDouble(_holeParameterValues("toolang").EvaluatedValue)

        bolt.Parameters.CannedCycle =
        IsHoleOptionChecked("soln(3)")

        If Not HolePatternGeometry.IsValidBoltHoleCircle(bolt) Then

            MessageBox.Show("Enter a positive quantity and radius, finite coordinates and angles, " &
                        "and an increment that is not zero or a full turn for multiple hits.",
                        "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        bolt.ID = mm.GetNextFeatureID()

        If Not CommitCreatedManufacturingGeometry(
        mm,
        New MachiningFeature() {bolt},
        "Create " & bolt.Description) Then

            Return

        End If

    End Sub
    Private Sub AcceptGridOfHoles()

        If _modelEditHistory.IsBusy Then Return

        For Each parameterName As String In New String() {
        "ps_x", "ps_y", "tool", "toolang", "primaryaxis",
        "qty_x", "qty_y", "spacing_x", "spacing_y"}

            Dim parameterValue As HoleParameterValue = Nothing

            If Not _holeParameterValues.TryGetValue(parameterName, parameterValue) OrElse
           parameterValue Is Nothing OrElse
           Not parameterValue.IsValid OrElse
           parameterValue.EvaluatedValue Is Nothing Then

                MessageBox.Show("Please enter a valid value for " & parameterName,
                            "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return

            End If

        Next

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then

            MessageBox.Show("A production job with exactly one sheet is required.",
                        "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        If Not ValidateHoleToolCtg() Then Return

        Dim mm As MM3 = targetSheet.ManufacturingModel

        If mm Is Nothing OrElse
       mm.ManufacturingGeometry Is Nothing Then

            Return

        End If

        Dim axis As String =
        _holeParameterValues("primaryaxis").EvaluatedValue.ToString()

        If axis <> "X-Axis" AndAlso axis <> "Y-Axis" Then

            MessageBox.Show("Select a valid primary axis.",
                        "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        Dim grid As New GridOfHolesFeature With {
        .FeatureType = MachiningFeatureType.GridOfHoles,
        .Description = "Grid",
        .StartX = Convert.ToDouble(_holeParameterValues("ps_x").EvaluatedValue),
        .StartY = Convert.ToDouble(_holeParameterValues("ps_y").EvaluatedValue),
        .XCount = Convert.ToInt32(_holeParameterValues("qty_x").EvaluatedValue),
        .YCount = Convert.ToInt32(_holeParameterValues("qty_y").EvaluatedValue),
        .XSpacing = Convert.ToDouble(_holeParameterValues("spacing_x").EvaluatedValue),
        .YSpacing = Convert.ToDouble(_holeParameterValues("spacing_y").EvaluatedValue),
        .PrimaryAxis = If(axis = "Y-Axis", HoleRepeatDirection.Y, HoleRepeatDirection.X),
        .ToolSetupMemberID = Convert.ToInt32(_holeParameterValues("tool").EvaluatedValue)
    }

        grid.Parameters.Orientation =
        Convert.ToDouble(_holeParameterValues("toolang").EvaluatedValue)

        grid.Parameters.XMirror =
        IsHoleOptionChecked("soln(0)")

        grid.Parameters.YMirror =
        IsHoleOptionChecked("soln(1)")

        grid.Parameters.CannedCycle =
        IsHoleOptionChecked("soln(3)")

        If Not HolePatternGeometry.IsValidGrid(
        grid, targetSheet.Length, targetSheet.Width) Then

            MessageBox.Show("Enter positive X/Y quantities and finite coordinates, spacings and index angle. " &
                        "Each axis with multiple hits must have nonzero spacing.",
                        "Create Hole", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return

        End If

        grid.ID = mm.GetNextFeatureID()

        If Not CommitCreatedManufacturingGeometry(
        mm,
        New MachiningFeature() {grid},
        "Create " & grid.Description) Then

            Return

        End If

    End Sub
    Private Sub AcceptLineOfHoles(direction As HoleRepeatDirection)

        If _modelEditHistory.IsBusy Then Return

        Dim isRowY As Boolean = direction = HoleRepeatDirection.Y
        Dim quantityName As String = If(isRowY, "qty_y", "qty_x")
        Dim spacingName As String = If(isRowY, "spacing_y", "spacing_x")

        Dim requiredParameters As String() = {
        "ps_x",
        "ps_y",
        "tool",
        "toolang",
        quantityName,
        spacingName,
        "rptd",
        "rptcnt",
        "rptdst"
    }

        For Each parameterName As String In requiredParameters

            Dim parameterValue As HoleParameterValue = Nothing

            If Not _holeParameterValues.TryGetValue(
            parameterName, parameterValue) Then

                MessageBox.Show(
                "Missing required parameter: " & parameterName,
                "Create Hole",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return
            End If

            If parameterValue Is Nothing OrElse
           Not parameterValue.IsValid OrElse
           parameterValue.EvaluatedValue Is Nothing Then

                MessageBox.Show(
                "Please enter a valid value for " & parameterName,
                "Create Hole",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return
            End If

        Next

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then

            MessageBox.Show(
                "A production job with exactly one sheet is required.",
                "Create Hole",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

            Return

        End If

        If Not ValidateHoleToolCtg() Then Return

        Dim mm As MM3 = targetSheet.ManufacturingModel
        If mm Is Nothing OrElse
            mm.ManufacturingGeometry Is Nothing Then

            Return

        End If



        Dim rowFeature As New LineOfHolesFeature With {
    .ID = mm.GetNextFeatureID(),
    .FeatureType = MachiningFeatureType.LineOfHoles,
    .Description = If(isRowY, "Row In Y", "Row In X"),
    .StartX = Convert.ToDouble(
        _holeParameterValues("ps_x").EvaluatedValue),
    .StartY = Convert.ToDouble(
        _holeParameterValues("ps_y").EvaluatedValue),
    .Count = Convert.ToInt32(
        _holeParameterValues(quantityName).EvaluatedValue),
    .Spacing = Convert.ToDouble(
        _holeParameterValues(spacingName).EvaluatedValue),
    .ToolSetupMemberID = Convert.ToInt32(
        _holeParameterValues("tool").EvaluatedValue)
}


        rowFeature.Parameters.RepeatDirection =
    If(_holeParameterValues("rptd").EvaluatedValue.ToString() = "Y",
       HoleRepeatDirection.Y,
       HoleRepeatDirection.X)

        rowFeature.Direction = direction

        rowFeature.Parameters.RepeatCount =
    Convert.ToInt32(_holeParameterValues("rptcnt").EvaluatedValue)

        rowFeature.Parameters.Gap =
    Convert.ToDouble(_holeParameterValues("rptdst").EvaluatedValue)

        rowFeature.Parameters.XMirror =
    Convert.ToBoolean(_holeParameterValues("soln(0)").EvaluatedValue)

        rowFeature.Parameters.YMirror =
    Convert.ToBoolean(_holeParameterValues("soln(1)").EvaluatedValue)

        rowFeature.Parameters.Centered =
    Convert.ToBoolean(_holeParameterValues("soln(2)").EvaluatedValue)

        rowFeature.Parameters.Orientation =
    Convert.ToDouble(_holeParameterValues("toolang").EvaluatedValue)

        rowFeature.Parameters.CannedCycle = IsHoleOptionChecked("soln(3)")


        'Debug.WriteLine("=== Row In X Feature ===")
        'Debug.WriteLine("Start X: " & rowFeature.StartX)
        'Debug.WriteLine("Start Y: " & rowFeature.StartY)
        'Debug.WriteLine("Quantity: " & rowFeature.Count)
        'Debug.WriteLine("Spacing: " & rowFeature.Spacing)
        'Debug.WriteLine("Repeat Along: " & rowFeature.Parameters.RepeatDirection.ToString())
        'Debug.WriteLine("Repeat Count: " & rowFeature.Parameters.RepeatCount)
        'Debug.WriteLine("Repeat Distance: " & rowFeature.Parameters.Gap)
        'Debug.WriteLine("Mirror X: " & rowFeature.Parameters.XMirror)
        'Debug.WriteLine("Mirror Y: " & rowFeature.Parameters.YMirror)
        'Debug.WriteLine("Center: " & rowFeature.Parameters.Centered)
        'Debug.WriteLine("Index Angle: " & rowFeature.Parameters.Orientation)
        'Debug.WriteLine("ToolSetupMemberID: " & rowFeature.ToolSetupMemberID)


        'Debug.WriteLine(
        '    "Row In X - Target Sheet: " &
        '    targetSheet.MaterialSheetID.ToString())

        'Debug.WriteLine(
        '    "Existing Manufacturing Features: " &
        '    mm.ManufacturingGeometry.Count.ToString())

        If Not CommitCreatedManufacturingGeometry(
    mm,
    New MachiningFeature() {rowFeature},
    "Create " & rowFeature.Description) Then

            Return

        End If

        '    Debug.WriteLine(
        '"Created LineOfHolesFeature ID = " &
        'rowFeature.ID.ToString())

        '    Debug.WriteLine(
        '"Manufacturing Feature Count = " &
        'mm.ManufacturingGeometry.Count.ToString())

    End Sub


    Private Function FindHoleGridRow(
    row As DevExpress.XtraVerticalGrid.Rows.BaseRow,
    rowName As String) _
    As DevExpress.XtraVerticalGrid.Rows.BaseRow

        If row Is Nothing Then Return Nothing

        If String.Equals(
            row.Name,
            rowName,
            StringComparison.OrdinalIgnoreCase) Then

            Return row
        End If

        For Each child As DevExpress.XtraVerticalGrid.Rows.BaseRow In row.ChildRows

            Dim found =
                FindHoleGridRow(child, rowName)

            If found IsNot Nothing Then
                Return found
            End If

        Next

        Return Nothing

    End Function


    Private Function FindHoleGridRow(
        rowName As String) _
        As DevExpress.XtraVerticalGrid.Rows.BaseRow

        For Each rootRow As DevExpress.XtraVerticalGrid.Rows.BaseRow In vgCreateHoles.Rows

            Dim found =
                FindHoleGridRow(rootRow, rowName)

            If found IsNot Nothing Then
                Return found
            End If

        Next

        Return Nothing

    End Function


    Private Sub SetHoleCoordinateFromGraphic(
        parameterName As String,
        value As Double)

        Dim parameterValue As HoleParameterValue = Nothing

        If Not _holeParameterValues.TryGetValue(
            parameterName,
            parameterValue) Then

            Return
        End If

        Dim valueText As String =
            value.ToString(
                Globalization.CultureInfo.InvariantCulture)

        parameterValue.EnteredValue = valueText
        parameterValue.EvaluatedValue = value
        parameterValue.IsValid = True

        Dim gridRow =
            FindHoleGridRow(parameterName)

        If gridRow Is Nothing Then Return

        _updatingHoleGrid = True

        Try
            gridRow.Properties.Value = valueText
        Finally
            _updatingHoleGrid = False
        End Try

    End Sub

    Private Function GetGraphicWorldPoint(
    mouseScreen As Point) As PointD

        If _activeSnap.HasValue Then

            Return _activeSnap.Value.WorldPointD

        End If

        Dim worldPoint As PointF =
        ScreenToWorld(
            mouseScreen,
            myTransform,
            pnlPicmodeler.ClientSize.Height)

        Return New PointD(
        CDbl(worldPoint.X),
        CDbl(worldPoint.Y))

    End Function


    Private Function TryReturnGraphicPointToHoleControl(
    mouseScreen As Point) As Boolean

        If _currentHoleArrangement Is Nothing Then
            Return False
        End If

        Dim focusedRow As DevExpress.XtraVerticalGrid.Rows.BaseRow =
            vgCreateHoles.FocusedRow

        If focusedRow Is Nothing Then
            Return False
        End If

        Dim returnX As Boolean = False
        Dim returnY As Boolean = False

        If String.Equals(focusedRow.Name, "ps_x",
                         StringComparison.OrdinalIgnoreCase) Then

            returnX = True

        ElseIf String.Equals(focusedRow.Name, "ps_y",
                             StringComparison.OrdinalIgnoreCase) Then

            returnY = True

        Else
            'A category is Start Pt only when it contains both fields.
            Dim xRow = FindHoleGridRow(focusedRow, "ps_x")
            Dim yRow = FindHoleGridRow(focusedRow, "ps_y")

            If xRow IsNot Nothing AndAlso yRow IsNot Nothing Then
                returnX = True
                returnY = True
            End If

        End If

        If Not returnX AndAlso Not returnY Then
            Return False
        End If

        Dim worldPoint As PointD = GetGraphicWorldPoint(mouseScreen)

        If returnX Then
            SetHoleCoordinateFromGraphic("ps_x", worldPoint.X)
        End If

        If returnY Then
            SetHoleCoordinateFromGraphic("ps_y", worldPoint.Y)
        End If

        pnlPicmodeler.Invalidate()

        Return True

    End Function


    Private Function TryReturnGraphicPointToLineControl(
    mouseScreen As Point) As Boolean

        If _currentHoleArrangement Is Nothing Then
            Return False
        End If

        Dim focusedRow As DevExpress.XtraVerticalGrid.Rows.BaseRow =
        vgCreateHoles.FocusedRow

        If focusedRow Is Nothing Then Return False

        'Handle graphical tangent entity selection.
        Dim tangentParameterName As String = Nothing

        Select Case focusedRow.Name.ToLowerInvariant()

            Case "stan"
                tangentParameterName = "stan"

            Case "etan"
                tangentParameterName = "etan"

            Case Else

                If FindHoleGridRow(focusedRow, "stan") IsNot Nothing Then

                    tangentParameterName = "stan"

                ElseIf FindHoleGridRow(focusedRow, "etan") IsNot Nothing Then

                    tangentParameterName = "etan"

                End If

        End Select

        If tangentParameterName IsNot Nothing Then

            Return TryReturnTangentEntityToControl(
        tangentParameterName, mouseScreen)

        End If

        Dim xName As String = Nothing
        Dim yName As String = Nothing

        Select Case focusedRow.Name.ToLowerInvariant()

            Case "ps_x"
                xName = "ps_x"

            Case "ps_y"
                yName = "ps_y"

            Case "pe_x"
                xName = "pe_x"

            Case "pe_y"
                yName = "pe_y"

            Case Else

                If FindHoleGridRow(focusedRow, "ps_x") IsNot Nothing AndAlso
               FindHoleGridRow(focusedRow, "ps_y") IsNot Nothing Then

                    xName = "ps_x"
                    yName = "ps_y"

                ElseIf FindHoleGridRow(focusedRow, "pe_x") IsNot Nothing AndAlso
                   FindHoleGridRow(focusedRow, "pe_y") IsNot Nothing Then

                    xName = "pe_x"
                    yName = "pe_y"

                    'After picking the complete End Pt,
                    'move keyboard focus to Accept.
                    btnAcceptHole.Focus()


                End If

        End Select

        If xName Is Nothing AndAlso yName Is Nothing Then
            Return False
        End If

        Dim worldPoint As PointD = GetGraphicWorldPoint(mouseScreen)

        If xName IsNot Nothing Then
            SetHoleCoordinateFromGraphic(xName, worldPoint.X)
        End If

        If yName IsNot Nothing Then
            SetHoleCoordinateFromGraphic(yName, worldPoint.Y)
        End If

        'After picking the complete Start Pt,
        'advance to End Pt.
        If String.Equals(focusedRow.Name, "ps",
                         StringComparison.OrdinalIgnoreCase) OrElse
           (xName = "ps_x" AndAlso yName = "ps_y") Then

            Dim endPointRow = FindHoleGridRow("catHoleSection2")

            If endPointRow IsNot Nothing Then
                vgCreateHoles.FocusedRow = endPointRow
                vgCreateHoles.OptionsSelectionAndFocus.EnableAppearanceFocusedRow = True
                vgCreateHoles.OptionsView.ShowFocusedFrame = True
                vgCreateHoles.Focus()
            End If

        End If

        pnlPicmodeler.Invalidate()

        Return True
    End Function
    Private Function TryReturnGraphicPointToArcControl(
    mouseScreen As Point) As Boolean

        If _currentHoleArrangement Is Nothing Then
            Return False
        End If

        Dim focusedRow As DevExpress.XtraVerticalGrid.Rows.BaseRow =
        vgCreateHoles.FocusedRow

        If focusedRow Is Nothing Then Return False

        Dim tangentParameterName As String = Nothing

        Select Case focusedRow.Name.ToLowerInvariant()

            Case "stan"
                tangentParameterName = "stan"

            Case "etan"
                tangentParameterName = "etan"

            Case Else

                If FindHoleGridRow(focusedRow, "stan") IsNot Nothing Then

                    tangentParameterName = "stan"

                ElseIf FindHoleGridRow(focusedRow, "etan") IsNot Nothing Then

                    tangentParameterName = "etan"

                End If

        End Select

        If tangentParameterName IsNot Nothing Then

            Return TryReturnTangentEntityToControl(
        tangentParameterName,
        mouseScreen)

        End If



        Dim xName As String = Nothing
        Dim yName As String = Nothing

        Select Case focusedRow.Name.ToLowerInvariant()

            Case "pc_x", "ps_x", "pe_x", "pi_x"
                xName = focusedRow.Name.ToLowerInvariant()

            Case "pc_y", "ps_y", "pe_y", "pi_y"
                yName = focusedRow.Name.ToLowerInvariant()

            Case Else

                For Each prefix As String In New String() {
                "pc", "ps", "pe", "pi"}

                    If FindHoleGridRow(focusedRow, prefix & "_x") IsNot Nothing AndAlso
                   FindHoleGridRow(focusedRow, prefix & "_y") IsNot Nothing Then

                        xName = prefix & "_x"
                        yName = prefix & "_y"

                        Exit For

                    End If

                Next

        End Select

        If xName Is Nothing AndAlso yName Is Nothing Then
            Return False
        End If

        Dim worldPoint As PointD = GetGraphicWorldPoint(mouseScreen)

        If xName IsNot Nothing Then
            SetHoleCoordinateFromGraphic(xName, worldPoint.X)
        End If

        If yName IsNot Nothing Then
            SetHoleCoordinateFromGraphic(yName, worldPoint.Y)
        End If

        'Advance focus after picking a complete coordinate pair.
        If xName IsNot Nothing AndAlso yName IsNot Nothing Then

            Dim nextRowName As String = Nothing

            Select Case _currentHoleArrangement.ID

                Case 201

                    If xName = "pc_x" Then
                        nextRowName = "catHoleSection2"
                    End If

                Case 202

                    Select Case xName

                        Case "ps_x"
                            nextRowName = "catHoleSection2"

                        Case "pe_x"
                            nextRowName = "catHoleSection3"

                        Case "pi_x"
                            btnAcceptHole.Focus()

                    End Select


                Case 203

                    Select Case xName

                        Case "ps_x"
                            nextRowName = "catHoleSection2"

                        Case "pe_x"
                            nextRowName = "catHoleSection3"

                    End Select

                Case 204

                    Select Case xName

                        Case "ps_x"
                            nextRowName = "catHoleSection2"

                        Case "pc_x"
                            nextRowName = "catHoleSection3"

                    End Select

                Case 205

                    Select Case xName

                        Case "ps_x"
                            nextRowName = "catHoleSection2"

                        Case "pc_x"
                            nextRowName = "catHoleSection3"

                        Case "pe_x"
                            nextRowName = "catHoleSection4"

                    End Select

                Case 206

                    If xName = "ps_x" Then
                        nextRowName = "catHoleSection2"
                    End If

                Case 207
                    If xName = "pe_x" Then
                        nextRowName = "catHoleSection3"
                    End If
            End Select

            If nextRowName IsNot Nothing Then

                Dim nextRow = FindHoleGridRow(nextRowName)

                If nextRow IsNot Nothing Then

                    vgCreateHoles.FocusedRow = nextRow

                    vgCreateHoles.OptionsSelectionAndFocus.
                    EnableAppearanceFocusedRow = True

                    vgCreateHoles.OptionsView.ShowFocusedFrame = True

                    vgCreateHoles.Focus()

                End If

            End If

        End If

        pnlPicmodeler.Invalidate()

        Return True

    End Function
    Private Sub frmMain_KeyUp(sender As Object, e As KeyEventArgs) Handles Me.KeyUp
        If e.KeyCode = Keys.F7 Then
            SetEntityListBG()

            dockPanelEntityList.Show()

        End If
    End Sub


    Private Function DeleteSelectedEntities() As Boolean

        If CurrentProductionJob Is Nothing Then Return False

        Debug.WriteLine("========== DELETE START ==========")

        For Each item As isSelectable In _selectionManager.Selected
            Debug.WriteLine("Selected Type: " & item.GetType().Name)
        Next

        '====================================================
        ' Capture the complete selection BEFORE deleting.
        '====================================================

        Dim selectedEntities As New HashSet(Of GeoEntity)(
        _selectionManager.Selected.OfType(Of GeoEntity)())

        Dim selectedProfiles As New HashSet(Of GeoProfile)(
        _selectionManager.Selected.OfType(Of GeoProfile)())

        Dim selectedFeatures As New HashSet(Of MachiningFeature)(
        _selectionManager.Selected.OfType(Of MachiningFeature)())

        'A selected profile means delete all its geometry.
        For Each profile As GeoProfile In selectedProfiles

            For Each entity As GeoEntity In profile.Entities
                selectedEntities.Add(entity)
            Next

        Next

        If selectedEntities.Count = 0 AndAlso
       selectedProfiles.Count = 0 AndAlso
       selectedFeatures.Count = 0 Then

            Return False

        End If
        Debug.WriteLine("========== DELETE SELECTION ==========")

        For Each item As isSelectable In _selectionManager.Selected
            Debug.WriteLine(item.GetType().FullName)
        Next

        Debug.WriteLine("======================================")
        Dim removedCount As Integer = 0

        '====================================================
        ' Process every production sheet.
        '====================================================

        For Each sheet As JobSheet In CurrentProductionJob.JobSheets

            If sheet Is Nothing Then Continue For

            Dim mm As MM3 = sheet.ManufacturingModel

            '================================================
            ' Delete Manufacturing Geometry.
            '================================================

            For Each feature As MachiningFeature In selectedFeatures

                If mm IsNot Nothing Then

                    If mm.ManufacturingGeometry.Remove(feature) Then

                        InvalidateModelEditHistory()
                        _selectionManager.UnregisterMachiningFeature(feature)

                        removedCount += 1

                    End If

                End If

            Next

            '================================================
            ' Update Parts and Profiles.
            '================================================

            For Each part As Part In sheet.Parts

                If part Is Nothing Then Continue For

                'Remove selected manufacturing features.
                For Each feature As MachiningFeature In selectedFeatures
                    part.Features.Remove(feature)
                Next
                'Remove selected PartGeo.
                For Each entity As GeoEntity In selectedEntities
                    Dim removed As Boolean = part.Geometry.Remove(entity)

                    Debug.WriteLine(
    "PARTGEO DELETE | Entity ID=" & entity.ID &
    " | Removed=" & removed &
    " | Remaining=" & part.Geometry.Count)

                    If removed Then
                        InvalidateModelEditHistory()
                        removedCount += 1
                    End If

                Next


                'Remove explicitly selected profiles.
                For Each profile As GeoProfile In selectedProfiles

                    If part.GeoProfiles.Remove(profile) Then
                        InvalidateModelEditHistory()
                        removedCount += 1
                    End If

                Next

                'Update profiles affected by individual
                'entity deletion.
                For Each profile As GeoProfile In part.GeoProfiles

                    Dim changed As Boolean = False

                    For Each entity As GeoEntity In selectedEntities

                        If profile.Entities.Remove(entity) Then
                            changed = True
                        End If

                    Next

                    profile.Segments.RemoveAll(
                    Function(s) selectedEntities.Contains(s.Entity))

                    If changed Then

                        profile.IsClosed = False
                        profile.SignedArea = 0

                    End If

                Next

            Next

            '================================================
            ' Remove deleted objects from WorkZone assignments.
            '================================================

            If mm IsNot Nothing Then

                mm.WorkZoneAssignments.RemoveAll(
                Function(a) a IsNot Nothing AndAlso
                    (selectedEntities.Contains(TryCast(a.Entity, GeoEntity)) OrElse
                     selectedProfiles.Contains(TryCast(a.Entity, GeoProfile)) OrElse
                     selectedFeatures.Contains(TryCast(a.Entity, MachiningFeature))))

            End If

        Next

        If removedCount = 0 Then Return False

        '====================================================
        ' Clear selection and hover.
        '====================================================

        _selectionManager.ClearHover()
        _selectionManager.Clear()

        '====================================================
        ' Rebuild the drawing and entity list.
        '====================================================

        BuildDrawables()
        RefreshEntityList()
        pnlPicmodeler.Invalidate()

        Return True

    End Function

    Private Function DeleteSelectedManufacturingFeatures() As Boolean

        Dim selectedFeatures As List(Of MachiningFeature) =
            _selectionManager.Selected.
            OfType(Of MachiningFeature)().
            ToList()

        If selectedFeatures.Count = 0 Then
            Return False
        End If

        Dim removedCount As Integer = 0

        For Each sheet As JobSheet In CurrentProductionJob.JobSheets

            If sheet Is Nothing Then Continue For

            Dim mm As MM3 = sheet.ManufacturingModel

            If mm IsNot Nothing Then

                For Each feature As MachiningFeature In selectedFeatures

                    If mm.ManufacturingGeometry.Remove(feature) Then
                        InvalidateModelEditHistory()
                        _selectionManager.UnregisterMachiningFeature(feature)
                        removedCount += 1
                    End If

                Next

            End If

            'An auto-associated feature can also be listed on its Part.
            'Remove the same operation there, without changing Part Geo.
            For Each part As Part In sheet.Parts

                If part Is Nothing OrElse
                   part.Features Is Nothing Then

                    Continue For
                End If

                For Each feature As MachiningFeature In selectedFeatures
                    part.Features.Remove(feature)
                Next

            Next

        Next

        If removedCount = 0 Then
            Return False
        End If

        _selectionManager.Clear()

        BuildDrawables()
        RefreshEntityList()
        pnlPicmodeler.Invalidate()

        Return True

    End Function
    Private Sub vgCreateHoles_MouseDown(sender As Object, e As MouseEventArgs) Handles vgCreateHoles.MouseDown

        'V24 behavior:
        'Interacting with the parameter grid ends
        'normal entity selection.

        _selectionEnabled = False
        tbSelect_Enable.Checked = False
        _selectionMode = Nothing

        UpdateSelectionIcons()

    End Sub
    Private Sub bbModClamps_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbModClamps.ItemClick

        If dlgEditClamps.ShowDialog() = DialogResult.OK Then

            InvalidateModelEditHistory()

            pnlPicmodeler.SuspendLayout()
            'DrawMachineClamps(pnlPicmodeler)

            ' Load clamp CTG geometry.
            _clampCTGGeometry = Nothing

            Dim clampCTG As String =
            CurrentJob.MachineDefinition.Clamp_CTG

            If Not String.IsNullOrWhiteSpace(clampCTG) Then

                Try
                    Dim points As List(Of CTGPoint) =
                    CTGReader.ReadFile(clampCTG)

                    _clampCTGGeometry =
                    CTGReader.ConvertToGeometry(points)

                    'Debug.WriteLine(
                    '"Clamp CTG geometry loaded: " &
                    '_clampCTGGeometry.Count.ToString())

                Catch ex As Exception

                    'Debug.WriteLine(
                    '"Clamp CTG load failed: " & ex.Message)

                    MessageBox.Show(
                    "Unable to load clamp CTG:" & vbCrLf &
                    clampCTG & vbCrLf & vbCrLf &
                    ex.Message,
                    "Clamp CTG",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning)

                End Try

            End If
            pnlPicmodeler.ResumeLayout()

            '' Clamp positions have been updated.
            '' Request a redraw of the drawing surface.
            'pnlPicmodeler.Refresh()

        End If

    End Sub


    Private Sub DrawMachineClamps(
    g As Graphics,
    wz As WorkZone,
    zoneColor As Color)

        If CurrentJob Is Nothing OrElse
       CurrentJob.MachineDefinition Is Nothing OrElse
       CurrentJob.Clamps Is Nothing Then
            Return
        End If

        Dim machine = CurrentJob.MachineDefinition

        Dim isUpper As Boolean =
        (machine.Quadrant = MachineEnvelope.MachineQuadrant.UpperLeft)

        Dim baseY As Double = If(isUpper, matWidth, 0.0)
        Dim directionY As Double = If(isUpper, -1.0, 1.0)

        Using punchPen As New Pen(Color.Yellow, 1.5F),
          torchPen As New Pen(Color.Orange, 1.5F)

            For Each clamp In CurrentJob.Clamps

                Debug.WriteLine(
    $"WorkZone {wz.Index + 1}: " &
    $"Clamp={clamp.Name}, " &
    $"MachineX={clamp.X}, " &
    $"SheetX={clamp.X}")

                Dim clampX As Double = wz.XMin + clamp.X


                If _clampCTGGeometry IsNot Nothing AndAlso
   _clampCTGGeometry.Count > 0 Then

                    ' Draw the actual clamp geometry.
                    DrawClampCTG(g, clampX, baseY, zoneColor)

                Else

                    ' No CTG available. Draw basic clamp deadzones.
                    DrawClampDeadzone(
        g,
        clampX + machine.Punch_Clamp_Deadzone_Center,
        baseY,
        machine.Punch_Clamp_Deadzone_Length,
        machine.Punch_Clamp_Deadzone_Width,
        directionY,
        punchPen)

                    DrawClampDeadzone(
        g,
        clampX + machine.Torch_Clamp_Deadzone_Center,
        baseY,
        machine.Torch_Clamp_Deadzone_Length,
        machine.Torch_Clamp_Deadzone_Width,
        directionY,
        torchPen)

                End If


                '' Punch deadzone
                'DrawClampDeadzone(
                'g,
                'clampX + machine.Punch_Clamp_Deadzone_Center,
                'baseY,
                'machine.Punch_Clamp_Deadzone_Length,
                'machine.Punch_Clamp_Deadzone_Width,
                'directionY,
                'punchPen)

                '' Torch deadzone
                'DrawClampDeadzone(
                'g,
                'clampX + machine.Torch_Clamp_Deadzone_Center,
                'baseY,
                'machine.Torch_Clamp_Deadzone_Length,
                'machine.Torch_Clamp_Deadzone_Width,
                'directionY,
                'torchPen)

            Next

        End Using

    End Sub

    Private Sub DrawClampDeadzone(
    g As Graphics,
    centerX As Double,
    baseY As Double,
    length As Double,
    width As Double,
    directionY As Double,
    pen As Pen)

        If length <= 0 OrElse width <= 0 Then Return

        Dim x1 As Double = centerX - length / 2.0
        Dim x2 As Double = centerX + length / 2.0

        Dim y1 As Double = baseY
        Dim y2 As Double = baseY + directionY * width

        Dim p1 As PointF =
        WorldToScreen(x1, y1, myTransform, panelHeight)

        Dim p2 As PointF =
        WorldToScreen(x2, y2, myTransform, panelHeight)

        Dim rect As RectangleF =
        HelperFunctions.RectFromPoints(p1, p2)

        g.DrawRectangle(
        pen,
        rect.X,
        rect.Y,
        rect.Width,
        rect.Height)

    End Sub


    Private Sub DrawClampCTG(
    g As Graphics,
    clampX As Double,
    clampY As Double,
    zoneColor As Color)

        If _clampCTGGeometry Is Nothing Then Return

        Dim state As Drawing2D.GraphicsState = g.Save()

        Try
            Dim offsetX As Single =
            CSng(clampX * myTransform.Scale)

            Dim offsetY As Single =
            CSng(-clampY * myTransform.Scale)

            g.TranslateTransform(offsetX, offsetY)

            DrawGeoEntities(
    _clampCTGGeometry,
    g,
    myTransform,
    panelHeight,
    zoneColor)

        Finally
            g.Restore(state)
        End Try

    End Sub
    Public Sub InitializeWorkZonesPanel()

        If _workZonesForm IsNot Nothing AndAlso
        Not _workZonesForm.IsDisposed Then

            _workZonesForm.FillWorkZones()

            Return

        End If

        _workZonesForm = New frmWorkZones()

        AddHandler _workZonesForm.WorkZoneChanged,
        AddressOf HandleWorkZoneChanged

        AddHandler _workZonesForm.AssignWorkZoneRequested,
        AddressOf HandleAssignWorkZoneRequested

        AddHandler _workZonesForm.SetCurrentWorkZoneRequested,
        AddressOf HandleSetCurrentWorkZoneRequested

        AddHandler _workZonesForm.ClearCurrentWorkZoneRequested,
        AddressOf HandleClearCurrentWorkZoneRequested

        AddHandler _workZonesForm.RemoveWorkZoneRequested,
        AddressOf HandleRemoveWorkZoneRequested

        matWidth = modMaterial.matWidth

        With _workZonesForm
            .TopLevel = False
            .FormBorderStyle = FormBorderStyle.None
            .Dock = DockStyle.Fill
            .Parent = ControlContainer2
            .Show()
        End With

    End Sub

    Private Sub HandleRemoveWorkZoneRequested(zone As WorkZone)

        If _modelEditHistory.IsBusy Then Return

        If zone Is Nothing OrElse
        CurrentJob Is Nothing Then Return

        Dim sheet As JobSheet = GetCurrentJobSheet()

        If sheet Is Nothing Then Return

        If sheet.WorkZones Is Nothing Then Return

        If Not Object.ReferenceEquals(
        CurrentJob.WorkZones, sheet.WorkZones) Then

            MessageBox.Show(Me,
            "The WorkZone collections are inconsistent.",
            "Remove WorkZone",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        If Not sheet.WorkZones.Contains(zone) Then Return

        Dim zoneNumber As Integer = zone.Index + 1

        Dim result As DialogResult =
        MessageBox.Show(Me,
            $"Remove WorkZone {zoneNumber}?" &
            Environment.NewLine &
            Environment.NewLine &
            "All geometry and pattern instances assigned " &
            "to this WorkZone will also be removed." &
            Environment.NewLine &
            Environment.NewLine &
            "Pattern definitions will be retained." &
            Environment.NewLine &
            Environment.NewLine &
            "Do you wish to continue?",
            "Remove WorkZone",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2)

        If result <> DialogResult.Yes Then Return

        Dim removalRecorded As Boolean = False

        Try

            If Not CheckModelHistoryState() Then

                MessageBox.Show(Me,
                "The production model changed outside the " &
                "edit history. Undo/Redo history has been reset.",
                "Remove WorkZone",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)

                Return

            End If

            If Not modEdit.RemoveWorkZoneWithUndo(
            _modelEditHistory, sheet, zone) Then

                MessageBox.Show(Me,
                "The WorkZone could not be removed. " &
                "Check the model and WorkZone assignments " &
                "for inconsistencies or conflicts.",
                "Remove WorkZone",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

            RememberModelHistoryState()

            removalRecorded = _expectedEditState IsNot Nothing

            RefreshAfterModelEdit()

        Catch ex As Exception

            If Not removalRecorded Then
                InvalidateModelEditHistory()
            End If

            MessageBox.Show(Me,
            ex.Message,
            "Remove WorkZone",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        Finally

            UpdateModelHistoryButtons()

        End Try

    End Sub





    Private Sub bbModZonesManage_ItemClick(
    sender As Object,
    e As ItemClickEventArgs
) Handles bbModZonesManage.ItemClick

        ' Ensure the WorkZones form exists.
        InitializeWorkZonesPanel()

        ' Populate the grid.
        _workZonesForm.FillWorkZones()

        ' Display the dock panel.
        dockPanelWorkZones.Show()

    End Sub

    Private Sub HandleWorkZoneChanged()
        InvalidateModelEditHistory()

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub DrawWorkZoneHolddowns(
        g As Graphics,
        wz As WorkZone,
        machineDef As MachineDefinition)

        If wz Is Nothing OrElse machineDef Is Nothing Then Return

        ' No reposition means no hold-down display.
        If wz.RepositionDistanceX = 0 Then Return

        Dim diameter As Double = machineDef.Holddown_Diameter
        If diameter <= 0 Then Return

        ' Machine-relative hold-down positions.
        Dim x1 As Double =
            wz.HoldX + machineDef.Holddown_Location_X1

        Dim x2 As Double =
            wz.HoldX + machineDef.Holddown_Location_X2

        Dim y As Double =
            wz.HoldY + machineDef.Holddown_Location_Y

        Dim radius As Double = diameter / 2.0

        Using holdPen As New Pen(Color.Blue, 1.0F)

            For Each x As Double In New Double() {x1, x2}

                Dim topLeft As PointF =
                    WorldToScreen(x - radius, y + radius,
                                  myTransform, panelHeight)

                Dim bottomRight As PointF =
                    WorldToScreen(x + radius, y - radius,
                                  myTransform, panelHeight)

                Dim rect As RectangleF =
                    HelperFunctions.RectFromPoints(topLeft, bottomRight)

                g.DrawEllipse(holdPen, rect)

            Next

        End Using

        ' Cyan anchor marker.
        Dim anchor As PointF =
            WorldToScreen(wz.HoldX, wz.HoldY,
                          myTransform, panelHeight)

        Using anchorBrush As New SolidBrush(Color.Cyan)
            g.FillEllipse(anchorBrush,
                  anchor.X - 4,
                  anchor.Y - 4,
                  8,
                  8)
        End Using

    End Sub

    Private Sub HandleAssignWorkZoneRequested(zone As WorkZone)

        If zone Is Nothing Then Return

        Dim sheet As JobSheet = GetCurrentJobSheet()

        If sheet Is Nothing Then Return

        Dim mm As MM3 = sheet.ManufacturingModel

        If mm Is Nothing Then Return

        For Each selectedObject As isSelectable In _selectionManager.Selected

            Dim entity As isSelectable = selectedObject

            ' Preserve V24 behavior:
            ' If a selected line belongs to a profile,
            ' assign the complete profile to the WorkZone.
            Dim geoEntity As GeoEntity =
            TryCast(selectedObject, GeoEntity)

            If geoEntity IsNot Nothing Then

                Dim owningProfile As GeoProfile =
                FindProfileForGeometry(geoEntity)

                If owningProfile IsNot Nothing Then
                    entity = owningProfile
                End If

            End If

            Dim assignment As MM3WorkZoneAssignment =
            mm.WorkZoneAssignments.FirstOrDefault(
                Function(a) Object.ReferenceEquals(a.Entity, entity))

            If assignment Is Nothing Then

                InvalidateModelEditHistory()
                mm.WorkZoneAssignments.Add(
                New MM3WorkZoneAssignment With {
                    .Entity = entity,
                    .WorkZoneIndex = zone.Index
                })

            Else

                InvalidateModelEditHistory()
                assignment.WorkZoneIndex = zone.Index

            End If

        Next

        ' Preserve existing white confirmation flash.
        _workZoneAssignFlash.Clear()

        For Each entity As isSelectable In _selectionManager.Selected

            If entity IsNot Nothing Then
                _workZoneAssignFlash.Add(entity)
            End If

        Next

        pnlPicmodeler.Invalidate()
        RefreshEntityList()

    End Sub

    Private Function FindProfileForGeometry(
        geometry As GeoEntity) As GeoProfile

        If geometry Is Nothing Then Return Nothing

        Dim part As Part = FindPartForGeometry(geometry)

        If part Is Nothing OrElse
           part.GeoProfiles Is Nothing Then

            Return Nothing

        End If

        For Each profile As GeoProfile In part.GeoProfiles

            If profile Is Nothing OrElse
               profile.Segments Is Nothing Then Continue For

            For Each segment As GeoProfileSegment In profile.Segments

                If segment Is Nothing Then Continue For

                If Object.ReferenceEquals(segment.Entity, geometry) Then
                    Return profile
                End If

            Next

        Next

        Return Nothing

    End Function
    Public Sub RegisterManufacturingFeature(feature As MachiningFeature)

        If feature Is Nothing Then Return

        _selectionManager.RegisterMachiningFeature(feature)

    End Sub
    Private Sub iDelete_ItemClick(
    sender As Object,
    e As ItemClickEventArgs) Handles iDelete.ItemClick

        DeleteSelectedEntities()

    End Sub
    Private Sub bbCreateLine_ItemClick(
        sender As Object,
        e As ItemClickEventArgs) Handles bbCreateLine.ItemClick

        _activeCreateOperation = "Line"

        CloseFilletOperation()
        HideChainPanels()

        dockPanelCreateHole.Show()

        Dim filePath As String =
            IO.Path.Combine(dataFolder, "LineDefinitions.json")

        _holeArrangementDefinitions =
            HoleArrangementDefinitionLoader.Load(filePath)

        cbeHoleDefinition.Properties.Items.Clear()

        For Each definition As HoleArrangementDefinition In
            _holeArrangementDefinitions.Arrangements

            cbeHoleDefinition.Properties.Items.Add(definition.Description)

        Next

        Dim lineDefinition As HoleArrangementDefinition =
            _holeArrangementDefinitions.Arrangements.
            FirstOrDefault(Function(a) a.ID = 101)

        If lineDefinition Is Nothing Then
            MessageBox.Show("Line 2 Pt definition not found.")
            Return
        End If

        cbeHoleDefinition.SelectedIndex = 0

        PopulateHoleArrangementGrid(lineDefinition)

    End Sub

    Private Sub vgCreateHoles_CustomDrawRowHeaderCell(sender As Object, e As CustomDrawRowHeaderCellEventArgs) Handles vgCreateHoles.CustomDrawRowHeaderCell
        ' Only process category rows that currently have focus
        If TypeOf e.Row Is CategoryRow AndAlso e.Focused Then

            ' Optional: fill background first
            e.Appearance.BackColor = Color.LightSkyBlue
            e.Appearance.Options.UseBackColor = True
            e.DefaultDraw()   ' or paint background yourself

            ' Draw the focus rectangle
            Dim rect As Rectangle = e.Bounds
            rect.Width -= 1
            rect.Height -= 1

            Using pen As New Pen(Color.Black, 1)   ' or SystemColors.Highlight, Color.DodgerBlue, etc.
                e.Cache.DrawRectangle(pen, rect)
            End Using

            e.Handled = True
        End If
    End Sub


    Private Sub bbCreatePattern_ItemClick(
    sender As Object,
    e As ItemClickEventArgs) Handles bbCreatePattern.ItemClick

        If CurrentProductionJob Is Nothing Then Return

        'Capture the current selection.
        Dim selected = _selectionManager.SelectedObjects

        If selected.Count = 0 Then
            MessageBox.Show(
            "Please select geometry or manufacturing features.",
            "Create Pattern",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)
            Return
        End If

        Dim selectedEntities As New HashSet(Of GeoEntity)(
        selected.OfType(Of GeoEntity)())

        Dim selectedProfiles As New HashSet(Of GeoProfile)(
        selected.OfType(Of GeoProfile)())

        Dim selectedFeatures As New HashSet(Of MachiningFeature)(
        selected.OfType(Of MachiningFeature)())

        'Include geometry belonging to selected profiles.
        For Each profile As GeoProfile In selectedProfiles
            For Each entity As GeoEntity In profile.Entities
                selectedEntities.Add(entity)
            Next
        Next

        'Validate supported selection types.
        If selectedEntities.Count = 0 AndAlso
       selectedProfiles.Count = 0 AndAlso
       selectedFeatures.Count = 0 Then

            MessageBox.Show(
            "Please select geometry, profiles, or manufacturing features.",
            "Create Pattern",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)
            Return
        End If

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then
            MessageBox.Show(
            "A production job with exactly one sheet is required.",
            "Create Pattern",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)
            Return
        End If

        Dim mm As MM3 = targetSheet.ManufacturingModel

        If mm Is Nothing Then
            MessageBox.Show(
            "The current sheet has no Manufacturing Model.",
            "Create Pattern",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)
            Return
        End If

        'Obtain Pattern information from the operator.
        Dim patternName As String
        Dim handleX As Double
        Dim handleY As Double

        Using dlg As New frmCreatePattern()

            If dlg.ShowDialog(Me) <> DialogResult.OK Then
                Return
            End If

            patternName = dlg.PatternName
            handleX = dlg.HandleX
            handleY = dlg.HandleY

        End Using

        'Create the Pattern definition.
        Dim newPattern As New Pattern()

        newPattern.ID =
        If(mm.Patterns.Count = 0,
           1,
           mm.Patterns.Max(Function(p) p.ID) + 1)

        newPattern.Description = patternName

        'Transfer selected objects into the Pattern definition.
        newPattern.Geometry.AddRange(selectedEntities)
        newPattern.GeoProfiles.AddRange(selectedProfiles)
        newPattern.Features.AddRange(selectedFeatures)

        InvalidateModelEditHistory()
        mm.Patterns.Add(newPattern)

        'Remove WorkZone assignments belonging to
        'the transferred objects.
        mm.WorkZoneAssignments.RemoveAll(
        Function(a) a IsNot Nothing AndAlso
        (selectedEntities.Contains(TryCast(a.Entity, GeoEntity)) OrElse
         selectedProfiles.Contains(TryCast(a.Entity, GeoProfile)) OrElse
         selectedFeatures.Contains(TryCast(a.Entity, MachiningFeature))))


        'Remove transferred manufacturing features from MM3.
        For Each feature As MachiningFeature In selectedFeatures
            mm.ManufacturingGeometry.Remove(feature)
        Next

        'Remove transferred objects from their original Parts.
        For Each part As Part In targetSheet.Parts

            If part Is Nothing Then Continue For

            'Remove selected geometry.
            For Each entity As GeoEntity In selectedEntities
                part.Geometry.Remove(entity)
            Next

            'Remove selected manufacturing features.
            For Each feature As MachiningFeature In selectedFeatures
                part.Features.Remove(feature)
            Next

            'Remove complete selected profiles.
            For Each profile As GeoProfile In selectedProfiles
                part.GeoProfiles.Remove(profile)
            Next

            'Update remaining profiles affected by transferred geometry.
            For Each profile As GeoProfile In part.GeoProfiles

                Dim changed As Boolean = False

                For Each selectedEntity As GeoEntity In selectedEntities

                    If profile.Entities.Remove(selectedEntity) Then
                        changed = True
                    End If

                Next

                Dim removedSegments As Integer =
                profile.Segments.RemoveAll(
                    Function(s) selectedEntities.Contains(s.Entity))

                If changed OrElse removedSegments > 0 Then
                    profile.IsClosed = False
                    profile.SignedArea = 0
                End If

            Next

        Next

        'Create the first Instance.
        Dim newInstance As New PatternInstance()

        newInstance.ID =
        If(mm.PatternInstances.Count = 0,
           1,
           mm.PatternInstances.Max(Function(p) p.ID) + 1)

        newInstance.PatternID = newPattern.ID

        'Preserve V24 placement behavior.
        newInstance.X = handleX
        newInstance.Y = handleY
        newInstance.Angle = 0

        mm.PatternInstances.Add(newInstance)

        'Clear the previous selection and hover.
        _selectionManager.ClearHover()
        _selectionManager.Clear()

        'Rebuild selection registration and refresh the display.
        BuildDrawables()
        RefreshEntityList()
        pnlPicmodeler.Invalidate()

    End Sub

    Private Function TransformPatternPoint(
    x As Double,
    y As Double,
    instance As PatternInstance) As PointF

        Return PatternGeometry.TransformPatternPoint(
        x,
        y,
        instance)

    End Function
    Private Sub DrawPatternInstanceLine(
    line As GeoLine,
    instance As PatternInstance,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer)

        If line Is Nothing OrElse
           line.StartPoint Is Nothing OrElse
           line.EndPoint Is Nothing Then
            Return
        End If

        'Respect the original geometry's layer visibility.
        Dim layer As Layer = TryCast(line.Association, Layer)

        If layer IsNot Nothing AndAlso Not layer.Visible Then
            Return
        End If

        'Transform the original geometry into Instance coordinates.
        Dim worldStart As PointF =
            TransformPatternPoint(
                line.StartPoint.X,
                line.StartPoint.Y,
                instance)

        Dim worldEnd As PointF =
            TransformPatternPoint(
                line.EndPoint.X,
                line.EndPoint.Y,
                instance)

        'Convert transformed world coordinates to screen coordinates.
        Dim screenStart As PointF =
            WorldToScreen(worldStart.X, worldStart.Y, vt, panelHeight)

        Dim screenEnd As PointF =
            WorldToScreen(worldEnd.X, worldEnd.Y, vt, panelHeight)

        'Selection belongs to the Instance, not the original line.
        Dim drawColor As Color = line.Color

        If instance.IsSelected Then
            drawColor = Color.Red
        ElseIf instance.IsHovered Then
            drawColor = Color.Red
        End If

        Using pen As New Pen(drawColor, 1.0F)
            g.DrawLine(pen, screenStart, screenEnd)
        End Using

    End Sub


    Private Sub DrawPatternInstanceCircle(
    c As GeoCircle,
    instance As PatternInstance,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer)

        If c Is Nothing OrElse
       c.Center Is Nothing OrElse
       instance Is Nothing Then
            Return
        End If

        'Respect the original geometry's layer visibility.
        Dim layer As Layer = TryCast(c.Association, Layer)

        If layer IsNot Nothing AndAlso Not layer.Visible Then
            Return
        End If

        'Transform the circle center into Instance coordinates.
        Dim worldCenter As PointF =
        TransformPatternPoint(
            c.Center.X,
            c.Center.Y,
            instance)

        'Convert transformed center to screen coordinates.
        Dim screenCenter As PointF =
        WorldToScreen(
            worldCenter.X,
            worldCenter.Y,
            vt,
            panelHeight)

        'Rotation does not change a circle's radius.
        Dim radius As Single = CSng(c.Radius * vt.Scale)

        Dim p1 As New PointF(
        screenCenter.X - radius,
        screenCenter.Y - radius)

        Dim p2 As New PointF(
        screenCenter.X + radius,
        screenCenter.Y + radius)

        Dim rect As RectangleF =
        HelperFunctions.RectFromPoints(p1, p2)

        'Selection and hover belong to the Instance.
        Dim drawColor As Color = c.Color

        If instance.IsSelected OrElse instance.IsHovered Then
            drawColor = Color.Red
        End If

        Using pen As New Pen(drawColor, 1.0F)
            g.DrawEllipse(pen, rect)
        End Using

    End Sub


    Private Sub DrawPatternInstancePoint(
    pt As GeoPoint,
    instance As PatternInstance,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer)

        If pt Is Nothing OrElse instance Is Nothing Then Exit Sub

        'Transform Pattern geometry into Instance coordinates.
        Dim worldPt As PointF =
        TransformPatternPoint(
            pt.X,
            pt.Y,
            instance)

        Dim screenPt As PointF =
        WorldToScreen(
            worldPt.X,
            worldPt.Y,
            vt,
            panelHeight)

        Const PointSize As Single = 6.0F

        Dim rect As New RectangleF(
        screenPt.X - PointSize / 2.0F,
        screenPt.Y - PointSize / 2.0F,
        PointSize,
        PointSize)

        Dim drawColor As Color = pt.Color
        Dim drawWidth As Single = 1.0F

        If instance.IsSelected OrElse instance.IsHovered Then
            drawColor = Color.Red
        End If

        If instance.IsHovered Then
            drawWidth = 2.0F
        End If

        Using pen As New Pen(drawColor, drawWidth)
            g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height)
        End Using

    End Sub

    Private Sub DrawPatternInstanceArc(
    a As GeoArc,
    instance As PatternInstance,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer)

        If a Is Nothing OrElse
       a.Center Is Nothing OrElse
       instance Is Nothing Then
            Return
        End If

        'Respect the original geometry's layer visibility.
        Dim layer As Layer = TryCast(a.Association, Layer)

        If layer IsNot Nothing AndAlso Not layer.Visible Then
            Return
        End If

        'Transform the arc center into Instance coordinates.
        Dim worldCenter As PointF =
        TransformPatternPoint(
            a.Center.X,
            a.Center.Y,
            instance)

        Dim centerScreen As PointF =
        WorldToScreen(
            worldCenter.X,
            worldCenter.Y,
            vt,
            panelHeight)

        'Rotation does not change the arc radius.
        Dim r As Single = CSng(a.Radius * vt.Scale)

        Dim p1 As New PointF(
        centerScreen.X - r,
        centerScreen.Y - r)

        Dim p2 As New PointF(
        centerScreen.X + r,
        centerScreen.Y + r)

        Dim rect As RectangleF =
        HelperFunctions.RectFromPoints(p1, p2)

        'Preserve the original arc sweep.
        Dim sweep As Single

        If a.IsClockwise Then

            sweep = CSng(a.StartAngle - a.EndAngle)

            If sweep < 0 Then
                sweep += 360
            End If

        Else

            sweep = CSng(a.EndAngle - a.StartAngle)

            If sweep < 0 Then
                sweep += 360
            End If

        End If

        'Apply Instance rotation to the arc orientation.
        Dim rotatedStartAngle As Double =
        a.StartAngle + instance.Angle

        'Convert world angles to screen angles.
        Dim startAngle As Single =
        CSng(-rotatedStartAngle)

        Dim sweepAngle As Single

        If a.IsClockwise Then
            sweepAngle = sweep
        Else
            sweepAngle = -sweep
        End If

        'Selection and hover belong to the Instance.
        Dim drawColor As Color = a.Color

        If instance.IsSelected OrElse instance.IsHovered Then
            drawColor = Color.Red
        End If

        Using pen As New Pen(drawColor, 1.0F)
            g.DrawArc(pen, rect, startAngle, sweepAngle)
        End Using

    End Sub




    Private Sub BarShowInstanceText_CheckedChanged(sender As Object, e As ItemClickEventArgs) Handles BarShowInstanceText.CheckedChanged

        _showInstanceText = BarShowInstanceText.Checked
        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub BarShowHandles_CheckedChanged(sender As Object, e As ItemClickEventArgs) Handles BarShowHandles.CheckedChanged

        _showHandles = BarShowHandles.Checked
        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub DrawPatternInstanceHandle(
    instance As PatternInstance,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer)

        If instance Is Nothing Then Return

        If Not _showHandles Then Return

        'The Instance X/Y coordinates define its anchor.
        Dim screenPoint As PointF =
            WorldToScreen(
                instance.X,
                instance.Y,
                vt,
                panelHeight)

        'Keep the marker a constant size on screen.
        Using font As New Font("Arial", 10.0F, FontStyle.Bold)

            Using brush As New SolidBrush(Color.White)

                Dim textSize As SizeF =
                    g.MeasureString("@", font)

                Dim drawX As Single =
                    screenPoint.X - textSize.Width / 2.0F

                Dim drawY As Single =
                    screenPoint.Y - textSize.Height / 2.0F

                g.DrawString(
                    "@",
                    font,
                    brush,
                    drawX,
                    drawY)

            End Using

        End Using

    End Sub

    Private Function GetPatternInstanceLineBounds(
    pattern As Pattern,
    instance As PatternInstance) As RectangleF?

        If pattern Is Nothing OrElse instance Is Nothing Then
            Return Nothing
        End If

        Dim minX As Double = Double.PositiveInfinity
        Dim minY As Double = Double.PositiveInfinity
        Dim maxX As Double = Double.NegativeInfinity
        Dim maxY As Double = Double.NegativeInfinity

        For Each entity As GeoEntity In pattern.Geometry

            If entity Is Nothing Then Continue For

            'Respect the original geometry's layer visibility.
            Dim layer As Layer = TryCast(entity.Association, Layer)

            If layer IsNot Nothing AndAlso Not layer.Visible Then
                Continue For
            End If

            If TypeOf entity Is GeoLine Then

                Dim line As GeoLine = DirectCast(entity, GeoLine)

                If line.StartPoint Is Nothing OrElse
               line.EndPoint Is Nothing Then
                    Continue For
                End If

                Dim p1 As PointF =
                TransformPatternPoint(
                    line.StartPoint.X,
                    line.StartPoint.Y,
                    instance)

                Dim p2 As PointF =
                TransformPatternPoint(
                    line.EndPoint.X,
                    line.EndPoint.Y,
                    instance)

                minX = Math.Min(minX, Math.Min(p1.X, p2.X))
                minY = Math.Min(minY, Math.Min(p1.Y, p2.Y))

                maxX = Math.Max(maxX, Math.Max(p1.X, p2.X))
                maxY = Math.Max(maxY, Math.Max(p1.Y, p2.Y))

            ElseIf TypeOf entity Is GeoCircle Then

                Dim circle As GeoCircle = DirectCast(entity, GeoCircle)

                If circle.Center Is Nothing Then
                    Continue For
                End If

                'Transform the center into Instance coordinates.
                Dim center As PointF =
                TransformPatternPoint(
                    circle.Center.X,
                    circle.Center.Y,
                    instance)

                'Rotation does not change a circle's radius.
                Dim radius As Double = circle.Radius

                minX = Math.Min(minX, center.X - radius)
                minY = Math.Min(minY, center.Y - radius)

                maxX = Math.Max(maxX, center.X + radius)
                maxY = Math.Max(maxY, center.Y + radius)


            ElseIf TypeOf entity Is GeoArc Then

                Dim arc As GeoArc = DirectCast(entity, GeoArc)

                If arc.Center Is Nothing Then Continue For

                'Transform the arc center into Instance coordinates.
                Dim center As PointF =
        TransformPatternPoint(
            arc.Center.X,
            arc.Center.Y,
            instance)

                Dim radius As Double = arc.Radius

                'Calculate the rotated start and end angles.
                Dim startAngle As Double =
        arc.StartAngle + instance.Angle

                Dim endAngle As Double =
        arc.EndAngle + instance.Angle

                'Determine the arc sweep in degrees.
                Dim sweep As Double

                If arc.IsClockwise Then
                    sweep = (startAngle - endAngle + 360.0) Mod 360.0
                Else
                    sweep = (endAngle - startAngle + 360.0) Mod 360.0
                End If

                'Test endpoints and cardinal extrema.
                Dim testAngles As Double() = {
        startAngle,
        endAngle,
        0.0,
        90.0,
        180.0,
        270.0
    }

                For Each angle As Double In testAngles

                    Dim relativeAngle As Double

                    If arc.IsClockwise Then
                        relativeAngle =
                (startAngle - angle + 360.0) Mod 360.0
                    Else
                        relativeAngle =
                (angle - startAngle + 360.0) Mod 360.0
                    End If

                    If relativeAngle > sweep + 0.000001 Then
                        Continue For
                    End If

                    Dim radians As Double = angle * Math.PI / 180.0

                    Dim x As Double =
            center.X + radius * Math.Cos(radians)

                    Dim y As Double =
            center.Y + radius * Math.Sin(radians)

                    minX = Math.Min(minX, x)
                    minY = Math.Min(minY, y)

                    maxX = Math.Max(maxX, x)
                    maxY = Math.Max(maxY, y)

                Next


            ElseIf TypeOf entity Is GeoPoint Then

                Dim pt As GeoPoint = DirectCast(entity, GeoPoint)

                'Transform the point into Instance coordinates.
                Dim worldPt As PointF =
        TransformPatternPoint(
            pt.X,
            pt.Y,
            instance)

                minX = Math.Min(minX, worldPt.X)
                minY = Math.Min(minY, worldPt.Y)

                maxX = Math.Max(maxX, worldPt.X)
                maxY = Math.Max(maxY, worldPt.Y)


            End If

        Next

        If Double.IsPositiveInfinity(minX) Then
            Return Nothing
        End If

        Return New RectangleF(
        CSng(minX),
        CSng(minY),
        CSng(maxX - minX),
        CSng(maxY - minY))

    End Function



    Private Sub DrawPatternInstanceText(
    pattern As Pattern,
    instance As PatternInstance,
    g As Graphics,
    vt As ViewTransform,
    panelHeight As Integer)

        If pattern Is Nothing OrElse instance Is Nothing Then Return

        If Not _showInstanceText Then Return

        If String.IsNullOrWhiteSpace(pattern.Description) Then Return

        'Get the transformed Instance bounding box.
        Dim bounds As RectangleF? =
        GetPatternInstanceLineBounds(pattern, instance)

        If Not bounds.HasValue Then Return

        'Calculate its center in world coordinates.
        Dim centerX As Double =
        bounds.Value.Left + bounds.Value.Width / 2.0

        Dim centerY As Double =
        bounds.Value.Top + bounds.Value.Height / 2.0

        'Convert to screen coordinates.
        Dim screenCenter As PointF =
        WorldToScreen(centerX, centerY, vt, panelHeight)

        'Draw centered, constant-size text.
        Using font As New Font("Arial", 9.0F, FontStyle.Regular)

            Using brush As New SolidBrush(Color.White)

                Using format As New StringFormat()

                    format.Alignment = StringAlignment.Center
                    format.LineAlignment = StringAlignment.Center

                    g.DrawString(
                    pattern.Description,
                    font,
                    brush,
                    screenCenter,
                    format)

                End Using

            End Using

        End Using

    End Sub
    Private Sub iSave_ItemClick(
    sender As Object,
    e As ItemClickEventArgs) Handles iSave.ItemClick

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then
            MessageBox.Show(
            "A production job with exactly one sheet is required.",
            "Save",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)
            Return
        End If

        Dim selectedPath As String = targetSheet.MM3FilePath

        'If the sheet has never been saved, request a filename.
        If String.IsNullOrWhiteSpace(selectedPath) Then

            selectedPath = SelectMM3SavePath(Nothing)

            If String.IsNullOrWhiteSpace(selectedPath) Then
                Return
            End If

        End If

        Try

            Dim activeLayer As Layer =
    TryCast(_activeAssociation, Layer)

            If activeLayer IsNot Nothing Then

                If Not targetSheet.Parts.Any(
        Function(part) part.Layers.Any(
            Function(layer) Object.ReferenceEquals(layer, activeLayer))) Then

                    Throw New System.IO.InvalidDataException(
            "The active layer does not belong to the current JobSheet.")

                End If

            End If

            Dim nativeFile As MM3NativeFile =
    MM3NativeFileService.BuildNativeFile(
        CurrentProductionJob,
        targetSheet,
        CurrentJob,
        selectedPath,
        "JobSheet",
        True,
        activeLayer)

            MM3NativeFileService.WriteNativeFile(
            selectedPath,
            nativeFile)

            'Update the active filename only after successful save.
            targetSheet.MM3FilePath = selectedPath

        Catch ex As Exception

            MessageBox.Show(
            "Unable to save MM3 file." &
            Environment.NewLine &
            ex.ToString(),
            "Save",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        End Try

    End Sub

    Private Sub bbViewEntityList_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbViewEntityList.ItemClick
        SetEntityListBG()

        dockPanelEntityList.Show()
    End Sub

    Private Sub iSaveAs_ItemClick(
    sender As Object,
    e As ItemClickEventArgs) Handles iSaveAs.ItemClick

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then
            MessageBox.Show(
            "A production job with exactly one sheet is required.",
            "Save As",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)
            Return
        End If

        Dim selectedPath As String =
        SelectMM3SavePath(targetSheet.MM3FilePath)

        If String.IsNullOrWhiteSpace(selectedPath) Then
            Return
        End If


        If Not String.IsNullOrWhiteSpace(targetSheet.MM3FilePath) Then

            Dim currentPath As String =
        System.IO.Path.GetFullPath(targetSheet.MM3FilePath)

            Dim destinationPath As String =
        System.IO.Path.GetFullPath(selectedPath)

            If String.Equals(
        currentPath,
        destinationPath,
        StringComparison.OrdinalIgnoreCase) Then

                MessageBox.Show(
            "The selected filename is already the active model." &
            Environment.NewLine &
            "Use Save to update the existing model, or " &
            "choose a different filename for Save As.",
            "Save As",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)

                Return

            End If

        End If

        Try


            Dim activeLayer As Layer =
    TryCast(_activeAssociation, Layer)

            If activeLayer IsNot Nothing Then

                If Not targetSheet.Parts.Any(
        Function(part) part.Layers.Any(
            Function(layer) Object.ReferenceEquals(layer, activeLayer))) Then

                    Throw New System.IO.InvalidDataException(
            "The active layer does not belong to the current JobSheet.")

                End If

            End If

            Dim nativeFile As MM3NativeFile =
    MM3NativeFileService.BuildNativeFile(
        CurrentProductionJob,
        targetSheet,
        CurrentJob,
        selectedPath,
        "JobSheet",
        True,
        activeLayer)

            MM3NativeFileService.WriteNativeFile(
            selectedPath,
            nativeFile)

            'Update the active filename only after a successful write.
            targetSheet.MM3FilePath = selectedPath

        Catch ex As Exception

            MessageBox.Show(
            "Unable to save MM3 file." &
            Environment.NewLine &
            ex.ToString(),
            "Save As",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        End Try

    End Sub

    ' Replace the existing SelectMM3SavePath function in frmMain.vb.
    Private Function SelectMM3SavePath(
    Optional suggestedPath As String = Nothing) As String

        ' A new MM3 model imported from DXF uses the source filename
        ' as a suggestion only. Existing MM3 paths take precedence.
        If String.IsNullOrWhiteSpace(suggestedPath) AndAlso
       Not String.IsNullOrWhiteSpace(_selectedDxfPath) Then

            suggestedPath =
            System.IO.Path.GetFileNameWithoutExtension(
                _selectedDxfPath) & ".mm3"

        End If

        With dlgFileSaveDialog
            .Title = "Save WE-CIM Model"
            .FilterIndex = 1
            .DefaultExt = "mm3"
            .AddExtension = True
            .FileName = If(suggestedPath, String.Empty)
        End With

        If dlgFileSaveDialog.ShowDialog(Me) <> DialogResult.OK Then
            Return Nothing
        End If

        Return dlgFileSaveDialog.FileName

    End Function

    Private Function GetGeometryDisplayName(entity As GeoEntity) As String

        If entity Is Nothing Then Return String.Empty

        If TypeOf entity Is GeoLine Then
            Return "Line"

        ElseIf TypeOf entity Is GeoCircle Then
            Return "Circle"

        ElseIf TypeOf entity Is GeoArc Then
            Return "Arc"

        ElseIf TypeOf entity Is GeoPoint Then
            Return "Point"

        End If

        Return entity.GetType().Name

    End Function

    Private Sub iNew_ItemClick(sender As Object, e As ItemClickEventArgs) Handles iNew.ItemClick

        Using frm As New frmNewProject()

            If frm.ShowDialog() <> DialogResult.OK Then
                Return
            End If

            ' Preserve Job-level information.
            PendingCustomerName = frm.CustomerName
            PendingOrderPO = frm.OrderPO
            PendingDueDate = frm.DueDate

            ' Create the new production job.
            If Not CreateNewProductionJob() Then
                Return
            End If


            ' Clear the measurement from the previous model.
            ClearMeasurement()


            ' Reset the Current WorkZone for the new model.
            HandleClearCurrentWorkZoneRequested()

            InvalidateModelEditHistory()

            ' Establish the initial active layer.
            Dim initialLayer As Layer =
            CurrentProductionJob.JobSheets(0).Parts(0).Layers.
            First(Function(layer) String.Equals(
                layer.Name,
                "Layer_1",
                StringComparison.OrdinalIgnoreCase))

            OnActiveLayerChanged(initialLayer)

            ' Clear previous selection.
            _selectionManager.Clear()

            ' Clear legacy CAD collections.
            _cadEntities = New List(Of CadEntity)
            _visibleEntities = New List(Of CadEntity)

            ' Clear the previous DXF filename.
            _selectedDxfPath = String.Empty

            ' Enable rendering.
            _DoDrawUI = True
            _sceneReady = True

            ' Rebuild geometry and selection registration.
            BuildDrawables()

            ' Refresh the user interface.
            InitializeWorkZonesPanel()
            InitializeEntityList()
            RefreshEntityList()

            pnlPicmodeler.Invalidate()

        End Using

    End Sub

    Private Function TryReturnTangentEntityToControl(
        parameterName As String,
        mouseScreen As Point) As Boolean

        Dim runtimeValue As HoleParameterValue = Nothing

        If Not _holeParameterValues.TryGetValue(
            parameterName, runtimeValue) Then

            Return False

        End If

        'Use the actual mouse location, not the snapped point.
        Dim worldPoint As PointF =
            ScreenToWorld(
                mouseScreen,
                myTransform,
                pnlPicmodeler.ClientSize.Height)

        Dim scale As Single =
            Math.Max(CSng(myTransform.Scale), 0.0001F)

        Dim tolWorld As Single =
            Math.Max(HitTolerancePx / scale, 0.1F)

        Dim entity As GeoEntity =
            _selectionManager.HitTestTangentEntity(
                worldPoint, tolWorld)

        If entity Is Nothing Then Return False

        Dim tangent As New TangentSelection With {
            .Entity = entity,
            .PickPoint = worldPoint
        }

        runtimeValue.EnteredValue = entity.ID.ToString()
        runtimeValue.EvaluatedValue = tangent
        runtimeValue.IsValid = True

        Dim tangentRow = FindHoleGridRow(parameterName)

        If tangentRow IsNot Nothing Then

            _updatingHoleGrid = True

            Try
                tangentRow.Properties.Value = entity.ID.ToString()
            Finally
                _updatingHoleGrid = False
            End Try

        End If

        If parameterName = "stan" Then

            'Advance to End Pt or End Tan.
            Dim nextRow = FindHoleGridRow("catHoleSection2")

            If nextRow IsNot Nothing Then

                vgCreateHoles.FocusedRow = nextRow
                vgCreateHoles.Focus()

            End If

        ElseIf parameterName = "etan" Then

            Select Case _activeCreateOperation

                Case "Arc"

                    'Advance to Radius.
                    Dim nextRow = FindHoleGridRow("catHoleSection3")

                    If nextRow IsNot Nothing Then

                        vgCreateHoles.FocusedRow = nextRow
                        vgCreateHoles.Focus()

                    End If

                Case Else

                    'All graphical input is complete.
                    btnAcceptHole.Focus()

            End Select

        End If

        pnlPicmodeler.Invalidate()

        Return True

    End Function
    Private Sub AcceptLineStartTanEndPt()

        If _modelEditHistory.IsBusy Then Return

        Dim requiredParameters As String() =
        {"stan", "pe_x", "pe_y"}

        For Each parameterName As String In requiredParameters

            Dim parameterValue As HoleParameterValue = Nothing

            If Not _holeParameterValues.TryGetValue(
            parameterName, parameterValue) Then

                MessageBox.Show(
                "Missing required parameter: " & parameterName,
                "Create Line",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

            If parameterValue Is Nothing OrElse
           Not parameterValue.IsValid OrElse
           parameterValue.EvaluatedValue Is Nothing Then

                MessageBox.Show(
                "Please enter a valid value for " & parameterName,
                "Create Line",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

        Next

        Dim x2 As Double =
        Convert.ToDouble(_holeParameterValues("pe_x").EvaluatedValue)

        Dim y2 As Double =
        Convert.ToDouble(_holeParameterValues("pe_y").EvaluatedValue)

        Dim tangent As TangentSelection =
        TryCast(_holeParameterValues("stan").EvaluatedValue,
                TangentSelection)

        If tangent Is Nothing Then

            MessageBox.Show(
            "Please select a Start Tan entity.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        Dim x1 As Double
        Dim y1 As Double

        If Not TangentGeometry.TryGetTangentPoint(
        x2, y2, tangent, x1, y1) Then

            MessageBox.Show(
            "No valid tangent solution exists.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        If Not CommitCreatedLine(x1, y1, x2, y2) Then
            Return
        End If

        'Return focus to Start Tan.
        Dim startTangentRow = FindHoleGridRow("catHoleSection1")

        If startTangentRow IsNot Nothing Then
            vgCreateHoles.FocusedRow = startTangentRow
            vgCreateHoles.Focus()
        End If

    End Sub
    Private Sub AcceptLineStartTanEndTan()

        If _modelEditHistory.IsBusy Then Return

        Dim startValue As HoleParameterValue = Nothing
        Dim endValue As HoleParameterValue = Nothing

        If Not _holeParameterValues.TryGetValue(
        "stan", startValue) OrElse
       Not _holeParameterValues.TryGetValue(
        "etan", endValue) OrElse
       startValue Is Nothing OrElse
       endValue Is Nothing Then

            MessageBox.Show(
            "Missing required tangent parameters.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        Dim startTangent As TangentSelection =
        TryCast(startValue.EvaluatedValue, TangentSelection)

        Dim endTangent As TangentSelection =
        TryCast(endValue.EvaluatedValue, TangentSelection)

        If Not startValue.IsValid OrElse
       startTangent Is Nothing Then

            MessageBox.Show(
            "Please select a Start Tan entity.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        If Not endValue.IsValid OrElse
       endTangent Is Nothing Then

            MessageBox.Show(
            "Please select an End Tan entity.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        Dim x1 As Double
        Dim y1 As Double
        Dim x2 As Double
        Dim y2 As Double

        If Not TangentGeometry.TryGetCommonTangent(
        startTangent,
        endTangent,
        x1, y1,
        x2, y2) Then

            MessageBox.Show(
            "No valid common tangent solution exists.",
            "Create Line",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        If Not CommitCreatedLine(x1, y1, x2, y2) Then
            Return
        End If

        'Return focus to Start Tan.
        Dim startTangentRow = FindHoleGridRow("catHoleSection1")

        If startTangentRow IsNot Nothing Then
            vgCreateHoles.FocusedRow = startTangentRow
            vgCreateHoles.Focus()
        End If

    End Sub

    Private Sub bbCreateArc_ItemClick(
    sender As Object,
    e As ItemClickEventArgs
) Handles bbCreateArc.ItemClick

        _activeCreateOperation = "Arc"

        CloseFilletOperation()
        HideChainPanels()

        dockPanelCreateHole.Show()

        Dim filePath As String =
        IO.Path.Combine(
            dataFolder,
            "ArcDefinitions.json")

        _holeArrangementDefinitions =
        HoleArrangementDefinitionLoader.Load(filePath)

        Dim definitions As HoleArrangementDefinitions =
        _holeArrangementDefinitions

        cbeHoleDefinition.Properties.Items.Clear()

        For Each arrangement As HoleArrangementDefinition In definitions.Arrangements

            cbeHoleDefinition.Properties.Items.Add(
            arrangement.Description)

        Next

        Dim definition As HoleArrangementDefinition =
        definitions.Arrangements.FirstOrDefault(
            Function(a) a.ID = 201)

        If definition Is Nothing Then

            MessageBox.Show(
            "Center Pt / Radius definition not found.")

            Return

        End If

        cbeHoleDefinition.SelectedIndex = 0

        PopulateHoleArrangementGrid(definition)

    End Sub
    Private Sub AcceptCircleCenterRadius()

        If _modelEditHistory.IsBusy Then Return

        Dim requiredParameters As String() = {
        "pc_x",
        "pc_y",
        "radius",
        "direction"
    }

        For Each parameterName As String In requiredParameters

            Dim parameterValue As HoleParameterValue = Nothing

            If Not _holeParameterValues.TryGetValue(
            parameterName, parameterValue) OrElse
           Not parameterValue.IsValid OrElse
           parameterValue.EvaluatedValue Is Nothing Then

                MessageBox.Show(
                "Invalid or missing parameter: " & parameterName,
                "Create Circle",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

        Next

        Dim centerX As Double =
        CDbl(_holeParameterValues("pc_x").EvaluatedValue)

        Dim centerY As Double =
        CDbl(_holeParameterValues("pc_y").EvaluatedValue)

        Dim radius As Double =
        CDbl(_holeParameterValues("radius").EvaluatedValue)

        Dim direction As String =
        Convert.ToString(
            _holeParameterValues("direction").EvaluatedValue)

        If radius <= 0.0 OrElse
       Double.IsNaN(radius) OrElse
       Double.IsInfinity(radius) Then

            MessageBox.Show(
            "Radius must be greater than zero.",
            "Create Circle",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        If direction <> "CW" AndAlso direction <> "CCW" Then

            MessageBox.Show(
            "Invalid Circle direction.",
            "Create Circle",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        Dim isClockwise As Boolean = (direction = "CW")

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then

            MessageBox.Show(
            "A production job with exactly one sheet is required.")

            Return

        End If

        If targetSheet.Parts Is Nothing OrElse
       targetSheet.Parts.Count <> 1 Then

            MessageBox.Show(
            "The current sheet must contain exactly one Part.")

            Return

        End If

        Dim targetPart As Part = targetSheet.Parts(0)

        Dim creator As New CreateGeo()

        Dim newCircle As GeoCircle =
        creator.CreateCircle(
            centerX,
            centerY,
            radius,
            isClockwise)

        If newCircle Is Nothing Then

            MessageBox.Show(
            "The specified parameters do not produce a valid circle.",
            "Create Circle",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        newCircle.Association = _activeAssociation

        If Not CommitCreatedPartGeometry(
        targetPart,
        newCircle,
        "Create Circle") Then

            Return

        End If

        'Return focus to Center Pt.
        Dim centerPointRow = FindHoleGridRow("catHoleSection1")

        If centerPointRow IsNot Nothing Then

            vgCreateHoles.FocusedRow = centerPointRow
            vgCreateHoles.Focus()

        End If

    End Sub

    Private Sub AcceptArcThreePoints()

        If _modelEditHistory.IsBusy Then Return

        Dim requiredParameters As String() = {
            "ps_x", "ps_y",
            "pe_x", "pe_y",
            "pi_x", "pi_y"
        }

        For Each parameterName As String In requiredParameters

            If Not _holeParameterValues.ContainsKey(parameterName) Then
                MessageBox.Show("Missing parameter: " & parameterName)
                Return
            End If

            Dim parameter = _holeParameterValues(parameterName)

            If Not parameter.IsValid OrElse
               parameter.EvaluatedValue Is Nothing Then

                MessageBox.Show("Invalid parameter: " & parameterName)
                Return

            End If

        Next

        Dim startX As Double =
            CDbl(_holeParameterValues("ps_x").EvaluatedValue)

        Dim startY As Double =
            CDbl(_holeParameterValues("ps_y").EvaluatedValue)

        Dim endX As Double =
            CDbl(_holeParameterValues("pe_x").EvaluatedValue)

        Dim endY As Double =
            CDbl(_holeParameterValues("pe_y").EvaluatedValue)

        Dim intX As Double =
            CDbl(_holeParameterValues("pi_x").EvaluatedValue)

        Dim intY As Double =
            CDbl(_holeParameterValues("pi_y").EvaluatedValue)

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then Return

        If targetSheet.Parts.Count <> 1 Then

            MessageBox.Show(
                "The current sheet must contain exactly one Part.")

            Return

        End If

        Dim targetPart As Part = targetSheet.Parts(0)

        Dim creator As New CreateGeo

        Dim newArc As GeoArc =
            creator.CreateArcThreePoints(
                startX,
                startY,
                endX,
                endY,
                intX,
                intY)

        If newArc Is Nothing Then

            MessageBox.Show(
                "Cannot create an Arc from the specified points." &
                vbCrLf &
                "The points are coincident or collinear.",
                "Create Arc")

            Return

        End If

        newArc.Association = _activeAssociation

        If Not CommitCreatedPartGeometry(
    targetPart,
    newArc,
    "Create Arc") Then

            Return

        End If

        Dim startRow = FindHoleGridRow("catHoleSection1")

        If startRow IsNot Nothing Then

            vgCreateHoles.FocusedRow = startRow

            vgCreateHoles.OptionsSelectionAndFocus.
                EnableAppearanceFocusedRow = True

            vgCreateHoles.OptionsView.ShowFocusedFrame = True

            vgCreateHoles.Focus()

        End If

    End Sub

    Private Sub AcceptArcStartEndRadius()

        If _modelEditHistory.IsBusy Then Return


        Dim requiredParameters As String() = {
            "ps_x", "ps_y",
            "pe_x", "pe_y",
            "radius", "direction", "solution"
        }

        For Each parameterName As String In requiredParameters

            If Not _holeParameterValues.ContainsKey(parameterName) Then
                MessageBox.Show("Missing parameter: " & parameterName)
                Return
            End If

            Dim parameter = _holeParameterValues(parameterName)

            If Not parameter.IsValid OrElse
               parameter.EvaluatedValue Is Nothing Then

                MessageBox.Show("Invalid parameter: " & parameterName)
                Return

            End If

        Next

        Dim startX As Double =
            CDbl(_holeParameterValues("ps_x").EvaluatedValue)

        Dim startY As Double =
            CDbl(_holeParameterValues("ps_y").EvaluatedValue)

        Dim endX As Double =
            CDbl(_holeParameterValues("pe_x").EvaluatedValue)

        Dim endY As Double =
            CDbl(_holeParameterValues("pe_y").EvaluatedValue)

        Dim radius As Double =
            CDbl(_holeParameterValues("radius").EvaluatedValue)

        Dim direction As String =
            Convert.ToString(
                _holeParameterValues("direction").EvaluatedValue)

        Dim solution As String =
            Convert.ToString(
                _holeParameterValues("solution").EvaluatedValue)

        If direction <> "CW" AndAlso direction <> "CCW" Then

            MessageBox.Show("Invalid Arc Direction.", "Create Arc")
            Return

        End If

        If solution <> "Small" AndAlso solution <> "Large" Then

            MessageBox.Show("Invalid Arc Solution.", "Create Arc")
            Return

        End If

        Dim isClockwise As Boolean = (direction = "CW")
        Dim isLarge As Boolean = (solution = "Large")

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then Return

        If targetSheet.Parts.Count <> 1 Then

            MessageBox.Show(
                "The current sheet must contain exactly one Part.")

            Return

        End If

        Dim targetPart As Part = targetSheet.Parts(0)

        Dim creator As New CreateGeo

        Dim newArc As GeoArc =
            creator.CreateArcStartEndRadius(
                startX,
                startY,
                endX,
                endY,
                radius,
                isClockwise,
                isLarge)

        If newArc Is Nothing Then

            MessageBox.Show(
                "Cannot create an Arc from the specified parameters." &
                vbCrLf &
                "Verify the Start Point, End Point and Radius.",
                "Create Arc")

            Return

        End If

        newArc.Association = _activeAssociation

        If Not CommitCreatedPartGeometry(
    targetPart,
    newArc,
    "Create Arc") Then

            Return

        End If

        Dim startRow = FindHoleGridRow("catHoleSection1")

        If startRow IsNot Nothing Then

            vgCreateHoles.FocusedRow = startRow

            vgCreateHoles.OptionsSelectionAndFocus.
                EnableAppearanceFocusedRow = True

            vgCreateHoles.OptionsView.ShowFocusedFrame = True

            vgCreateHoles.Focus()

        End If

    End Sub

    Private Sub AcceptArcStartCenterAngle()

        If _modelEditHistory.IsBusy Then Return

        Dim requiredParameters As String() = {
            "ps_x", "ps_y",
            "pc_x", "pc_y",
            "angle", "direction"
        }

        For Each parameterName As String In requiredParameters

            If Not _holeParameterValues.ContainsKey(parameterName) Then
                MessageBox.Show("Missing parameter: " & parameterName)
                Return
            End If

            Dim parameter = _holeParameterValues(parameterName)

            If Not parameter.IsValid OrElse
               parameter.EvaluatedValue Is Nothing Then

                MessageBox.Show("Invalid parameter: " & parameterName)
                Return

            End If

        Next

        Dim startX As Double =
            CDbl(_holeParameterValues("ps_x").EvaluatedValue)

        Dim startY As Double =
            CDbl(_holeParameterValues("ps_y").EvaluatedValue)

        Dim centerX As Double =
            CDbl(_holeParameterValues("pc_x").EvaluatedValue)

        Dim centerY As Double =
            CDbl(_holeParameterValues("pc_y").EvaluatedValue)

        Dim angle As Double =
            CDbl(_holeParameterValues("angle").EvaluatedValue)

        Dim direction As String =
            Convert.ToString(
                _holeParameterValues("direction").EvaluatedValue)

        If direction <> "CW" AndAlso direction <> "CCW" Then

            MessageBox.Show("Invalid Arc Direction.", "Create Arc")
            Return

        End If

        Dim isClockwise As Boolean = (direction = "CW")

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then Return

        If targetSheet.Parts.Count <> 1 Then

            MessageBox.Show(
                "The current sheet must contain exactly one Part.")

            Return

        End If

        Dim targetPart As Part = targetSheet.Parts(0)

        Dim creator As New CreateGeo

        Dim newEntity As GeoEntity =
            creator.CreateArcStartCenterAngle(
                startX,
                startY,
                centerX,
                centerY,
                angle,
                isClockwise)

        If newEntity Is Nothing Then

            MessageBox.Show(
                "Cannot create geometry from the specified parameters." &
                vbCrLf &
                "Verify the Start Point, Center Point and Angle.",
                "Create Arc")

            Return

        End If

        newEntity.Association = _activeAssociation

        If Not CommitCreatedPartGeometry(
    targetPart,
    newEntity,
    "Create Arc") Then

            Return

        End If

        Dim startRow = FindHoleGridRow("catHoleSection1")

        If startRow IsNot Nothing Then

            vgCreateHoles.FocusedRow = startRow

            vgCreateHoles.OptionsSelectionAndFocus.
                EnableAppearanceFocusedRow = True

            vgCreateHoles.OptionsView.ShowFocusedFrame = True

            vgCreateHoles.Focus()

        End If

    End Sub

    Private Sub AcceptArcStartCenterEnd()

        If _modelEditHistory.IsBusy Then Return

        Dim requiredParameters As String() = {
            "ps_x", "ps_y",
            "pc_x", "pc_y",
            "pe_x", "pe_y",
            "direction"
        }

        For Each parameterName As String In requiredParameters

            If Not _holeParameterValues.ContainsKey(parameterName) Then
                MessageBox.Show("Missing parameter: " & parameterName)
                Return
            End If

            Dim parameter = _holeParameterValues(parameterName)

            If Not parameter.IsValid OrElse
               parameter.EvaluatedValue Is Nothing Then

                MessageBox.Show("Invalid parameter: " & parameterName)
                Return

            End If

        Next

        Dim startX As Double =
            CDbl(_holeParameterValues("ps_x").EvaluatedValue)

        Dim startY As Double =
            CDbl(_holeParameterValues("ps_y").EvaluatedValue)

        Dim centerX As Double =
            CDbl(_holeParameterValues("pc_x").EvaluatedValue)

        Dim centerY As Double =
            CDbl(_holeParameterValues("pc_y").EvaluatedValue)

        Dim endX As Double =
            CDbl(_holeParameterValues("pe_x").EvaluatedValue)

        Dim endY As Double =
            CDbl(_holeParameterValues("pe_y").EvaluatedValue)

        Dim direction As String =
            Convert.ToString(
                _holeParameterValues("direction").EvaluatedValue)

        If direction <> "CW" AndAlso direction <> "CCW" Then

            MessageBox.Show("Invalid Arc Direction.", "Create Arc")
            Return

        End If

        Dim isClockwise As Boolean = (direction = "CW")

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then Return

        If targetSheet.Parts.Count <> 1 Then

            MessageBox.Show(
                "The current sheet must contain exactly one Part.")

            Return

        End If

        Dim targetPart As Part = targetSheet.Parts(0)

        Dim creator As New CreateGeo

        Dim newArc As GeoArc =
            creator.CreateArcStartCenterEnd(
                startX,
                startY,
                centerX,
                centerY,
                endX,
                endY,
                isClockwise)

        If newArc Is Nothing Then

            MessageBox.Show(
                "Cannot create an Arc from the specified points." &
                vbCrLf &
                "Start and End Points must be distinct and lie " &
                "on the same circumference with a nonzero Radius.",
                "Create Arc")

            Return

        End If

        If TypeOf _activeAssociation Is Tool Then

            ' ManufacturingGeo arc creation currently supports
            ' Center cutting only.
            If _activeCutSide <> "Center" Then

                MessageBox.Show(
            "Manufacturing arc creation currently supports " &
            "Center Cut Side only.",
            "Create Arc",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

                Return

            End If

            Dim mm As MM3 = targetSheet.ManufacturingModel

            If mm Is Nothing OrElse
       mm.ManufacturingGeometry Is Nothing Then

                MessageBox.Show(
            "The Manufacturing Model is not available.",
            "Create Arc",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

                Return

            End If

            Dim factory As New ManufacturingFeatureFactory()

            Dim contour As ContourFeature

            Try

                contour = factory.CreateArcContour(
            newArc.Center.X,
            newArc.Center.Y,
            newArc.Radius,
            newArc.StartAngle * Math.PI / 180.0R,
            newArc.EndAngle * Math.PI / 180.0R,
            newArc.IsClockwise)

            Catch ex As ArgumentException

                MessageBox.Show(
            ex.Message,
            "Create Arc",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

                Return

            End Try

            contour.ID = mm.GetNextFeatureID()
            contour.ToolSetupMemberID = _activeToolSetupMemberID
            contour.ToolIndexAngle = _activeToolIndexAngle
            contour.OverLap = _activeOverlap
            contour.DOff = _activeDOff

            If Not CommitCreatedManufacturingGeometry(
        mm,
        New MachiningFeature() {contour},
        "Create Arc") Then

                Return

            End If

        Else

            ' Existing PartGeo arc creation.
            newArc.Association = _activeAssociation

            If Not CommitCreatedPartGeometry(
        targetPart,
        newArc,
        "Create Arc") Then

                Return

            End If

        End If

        Dim startRow = FindHoleGridRow("catHoleSection1")

        If startRow IsNot Nothing Then

            vgCreateHoles.FocusedRow = startRow

            vgCreateHoles.OptionsSelectionAndFocus.
                EnableAppearanceFocusedRow = True

            vgCreateHoles.OptionsView.ShowFocusedFrame = True

            vgCreateHoles.Focus()

        End If

    End Sub


    Private Sub AcceptArcStartPointEndTangent()

        If _modelEditHistory.IsBusy Then Return

        Dim requiredParameters As String() = {
            "ps_x", "ps_y",
            "etan", "radius", "direction"
        }

        For Each parameterName As String In requiredParameters

            If Not _holeParameterValues.ContainsKey(parameterName) Then
                MessageBox.Show("Missing parameter: " & parameterName)
                Return
            End If

            Dim parameter = _holeParameterValues(parameterName)

            If Not parameter.IsValid OrElse
               parameter.EvaluatedValue Is Nothing Then

                MessageBox.Show("Invalid parameter: " & parameterName)
                Return

            End If

        Next

        Dim startX As Double =
            CDbl(_holeParameterValues("ps_x").EvaluatedValue)

        Dim startY As Double =
            CDbl(_holeParameterValues("ps_y").EvaluatedValue)

        Dim radius As Double =
            CDbl(_holeParameterValues("radius").EvaluatedValue)

        Dim direction As String =
            Convert.ToString(
                _holeParameterValues("direction").EvaluatedValue)

        Dim tangent As TangentSelection =
            TryCast(
                _holeParameterValues("etan").EvaluatedValue,
                TangentSelection)

        If tangent Is Nothing OrElse tangent.Entity Is Nothing Then

            MessageBox.Show(
                "Select an End Tan entity.",
                "Create Arc")

            Return

        End If

        If direction <> "CW" AndAlso direction <> "CCW" Then

            MessageBox.Show("Invalid Arc Direction.", "Create Arc")
            Return

        End If

        Dim isClockwise As Boolean = (direction = "CW")

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then Return

        If targetSheet.Parts.Count <> 1 Then

            MessageBox.Show(
                "The current sheet must contain exactly one Part.")

            Return

        End If

        Dim targetPart As Part = targetSheet.Parts(0)

        Dim creator As New CreateGeo

        Dim newArc As GeoArc =
            creator.CreateArcStartPointEndTangent(
                startX,
                startY,
                tangent,
                radius,
                isClockwise)

        If newArc Is Nothing Then

            MessageBox.Show(
                "No valid tangent Arc solution exists." &
                vbCrLf &
                "Verify the Start Point, tangent entity and Radius.",
                "Create Arc")

            Return

        End If

        newArc.Association = _activeAssociation

        If Not CommitCreatedPartGeometry(
    targetPart,
    newArc,
    "Create Arc") Then

            Return

        End If

        Dim startRow = FindHoleGridRow("catHoleSection1")

        If startRow IsNot Nothing Then

            vgCreateHoles.FocusedRow = startRow

            vgCreateHoles.OptionsSelectionAndFocus.
                EnableAppearanceFocusedRow = True

            vgCreateHoles.OptionsView.ShowFocusedFrame = True

            vgCreateHoles.Focus()

        End If

    End Sub

    Private Sub AcceptArcStartTangentEndPoint()

        If _modelEditHistory.IsBusy Then Return

        Dim requiredParameters As String() = {
            "stan", "pe_x", "pe_y",
            "radius", "direction"
        }

        For Each parameterName As String In requiredParameters

            If Not _holeParameterValues.ContainsKey(parameterName) Then
                MessageBox.Show("Missing parameter: " & parameterName)
                Return
            End If

            Dim parameter = _holeParameterValues(parameterName)

            If Not parameter.IsValid OrElse
               parameter.EvaluatedValue Is Nothing Then

                MessageBox.Show("Invalid parameter: " & parameterName)
                Return

            End If

        Next

        Dim endX As Double =
            CDbl(_holeParameterValues("pe_x").EvaluatedValue)

        Dim endY As Double =
            CDbl(_holeParameterValues("pe_y").EvaluatedValue)

        Dim radius As Double =
            CDbl(_holeParameterValues("radius").EvaluatedValue)

        Dim direction As String =
            Convert.ToString(
                _holeParameterValues("direction").EvaluatedValue)

        Dim tangent As TangentSelection =
            TryCast(
                _holeParameterValues("stan").EvaluatedValue,
                TangentSelection)

        If tangent Is Nothing OrElse tangent.Entity Is Nothing Then

            MessageBox.Show(
                "Select a Start Tan entity.",
                "Create Arc")

            Return

        End If

        If direction <> "CW" AndAlso direction <> "CCW" Then

            MessageBox.Show("Invalid Arc Direction.", "Create Arc")
            Return

        End If

        Dim isClockwise As Boolean = (direction = "CW")

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then Return

        If targetSheet.Parts.Count <> 1 Then

            MessageBox.Show(
                "The current sheet must contain exactly one Part.")

            Return

        End If

        Dim targetPart As Part = targetSheet.Parts(0)

        Dim creator As New CreateGeo

        Dim newArc As GeoArc =
            creator.CreateArcStartTangentEndPoint(
                tangent,
                endX,
                endY,
                radius,
                isClockwise)

        If newArc Is Nothing Then

            MessageBox.Show(
                "No valid tangent Arc solution exists." &
                vbCrLf &
                "Verify the tangent entity, End Point and Radius.",
                "Create Arc")

            Return

        End If

        newArc.Association = _activeAssociation

        If Not CommitCreatedPartGeometry(
    targetPart,
    newArc,
    "Create Arc") Then

            Return

        End If

        Dim startRow = FindHoleGridRow("catHoleSection1")

        If startRow IsNot Nothing Then

            vgCreateHoles.FocusedRow = startRow

            vgCreateHoles.OptionsSelectionAndFocus.
                EnableAppearanceFocusedRow = True

            vgCreateHoles.OptionsView.ShowFocusedFrame = True

            vgCreateHoles.Focus()

        End If

    End Sub

    Private Sub AcceptArcStartTangentEndTangent()

        If _modelEditHistory.IsBusy Then Return

        Dim requiredParameters As String() = {
            "stan", "etan",
            "radius", "direction", "solution"
        }

        For Each parameterName As String In requiredParameters

            If Not _holeParameterValues.ContainsKey(parameterName) Then
                MessageBox.Show("Missing parameter: " & parameterName)
                Return
            End If

            Dim parameter = _holeParameterValues(parameterName)

            If Not parameter.IsValid OrElse
               parameter.EvaluatedValue Is Nothing Then

                MessageBox.Show("Invalid parameter: " & parameterName)
                Return

            End If

        Next

        Dim startTangent As TangentSelection =
            TryCast(
                _holeParameterValues("stan").EvaluatedValue,
                TangentSelection)

        Dim endTangent As TangentSelection =
            TryCast(
                _holeParameterValues("etan").EvaluatedValue,
                TangentSelection)

        Dim radius As Double =
            CDbl(_holeParameterValues("radius").EvaluatedValue)

        Dim direction As String =
            Convert.ToString(
                _holeParameterValues("direction").EvaluatedValue)

        Dim solution As String =
            Convert.ToString(
                _holeParameterValues("solution").EvaluatedValue)

        If startTangent Is Nothing OrElse
           startTangent.Entity Is Nothing Then

            MessageBox.Show(
                "Select a Start Tan entity.",
                "Create Arc")

            Return

        End If

        If endTangent Is Nothing OrElse
           endTangent.Entity Is Nothing Then

            MessageBox.Show(
                "Select an End Tan entity.",
                "Create Arc")

            Return

        End If

        If direction <> "CW" AndAlso direction <> "CCW" Then

            MessageBox.Show("Invalid Arc Direction.", "Create Arc")
            Return

        End If

        If solution <> "Small" AndAlso solution <> "Large" Then

            MessageBox.Show("Invalid Arc Solution.", "Create Arc")
            Return

        End If

        Dim isClockwise As Boolean = (direction = "CW")
        Dim isLarge As Boolean = (solution = "Large")

        Dim targetSheet As JobSheet = GetCurrentJobSheet()

        If targetSheet Is Nothing Then Return

        If targetSheet.Parts.Count <> 1 Then

            MessageBox.Show(
                "The current sheet must contain exactly one Part.")

            Return

        End If

        Dim targetPart As Part = targetSheet.Parts(0)

        Dim creator As New CreateGeo

        Dim newArc As GeoArc =
            creator.CreateArcStartTangentEndTangent(
                startTangent,
                endTangent,
                radius,
                isClockwise,
                isLarge)

        If newArc Is Nothing Then

            MessageBox.Show(
                "No valid tangent Arc solution exists." &
                vbCrLf &
                "Verify the tangent entities, Radius, " &
                "Direction and Solution.",
                "Create Arc")

            Return

        End If

        newArc.Association = _activeAssociation

        If Not CommitCreatedPartGeometry(
    targetPart,
    newArc,
    "Create Arc") Then

            Return

        End If

        Dim startRow = FindHoleGridRow("catHoleSection1")

        If startRow IsNot Nothing Then

            vgCreateHoles.FocusedRow = startRow

            vgCreateHoles.OptionsSelectionAndFocus.
                EnableAppearanceFocusedRow = True

            vgCreateHoles.OptionsView.ShowFocusedFrame = True

            vgCreateHoles.Focus()

        End If

    End Sub

    Private Function CommitCreatedPartGeometry(
    targetPart As Part,
    newEntity As GeoEntity,
    historyLabel As String) As Boolean

        If _modelEditHistory.IsBusy Then Return False

        If targetPart Is Nothing OrElse
       targetPart.Geometry Is Nothing OrElse
       newEntity Is Nothing Then

            Return False

        End If

        Dim sheet As JobSheet = GetCurrentJobSheet()

        If sheet Is Nothing OrElse
       sheet.Parts Is Nothing OrElse
       sheet.ManufacturingModel Is Nothing Then

            Return False

        End If

        If Not sheet.Parts.Any(
        Function(p) Object.ReferenceEquals(p, targetPart)) Then

            Return False

        End If

        Dim mm As MM3 = sheet.ManufacturingModel

        If mm.WorkZoneAssignments Is Nothing Then Return False

        Dim workZoneIndex As Integer? = Nothing

        'Resolve the Current WorkZone.
        If _currentWorkZone IsNot Nothing Then

            If sheet.WorkZones Is Nothing OrElse
           Not sheet.WorkZones.Any(
               Function(zone)
                   Return Object.ReferenceEquals(
                       zone, _currentWorkZone)
               End Function) Then

                MessageBox.Show(
                "The Current WorkZone is no longer valid.",
                historyLabel,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return False

            End If

            workZoneIndex = _currentWorkZone.Index

        End If

        Dim creationRecorded As Boolean = False

        Try

            CheckModelHistoryState()

            If Not modEdit.CreateGeometryWithUndo(Of GeoEntity)(
            _modelEditHistory,
            targetPart.Geometry,
            newEntity,
            historyLabel,
            mm.WorkZoneAssignments,
            workZoneIndex) Then

                MessageBox.Show(
                "Unable to record the geometry creation.",
                historyLabel,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return False

            End If

            RememberModelHistoryState()

            creationRecorded = _expectedEditState IsNot Nothing

            RefreshAfterModelEdit()

            Return True

        Catch ex As Exception

            If Not creationRecorded Then
                InvalidateModelEditHistory()
            End If

            MessageBox.Show(
            ex.Message,
            historyLabel,
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

            Return False

        Finally

            UpdateModelHistoryButtons()

        End Try

    End Function

    Private Function CommitCreatedManufacturingGeometry(
    mm As MM3,
    newFeatures As IEnumerable(Of MachiningFeature),
    historyLabel As String) As Boolean

        If _modelEditHistory.IsBusy Then Return False

        If mm Is Nothing OrElse
       mm.ManufacturingGeometry Is Nothing OrElse
       newFeatures Is Nothing Then

            Return False

        End If

        Dim sheet As JobSheet = GetCurrentJobSheet()

        If sheet Is Nothing OrElse
       sheet.ManufacturingModel Is Nothing Then

            Return False

        End If

        'Verify that the Manufacturing Model belongs
        'to the current JobSheet.
        If Not Object.ReferenceEquals(
        sheet.ManufacturingModel, mm) Then

            Return False

        End If

        If mm.WorkZoneAssignments Is Nothing Then Return False

        Dim workZoneIndex As Integer? = Nothing

        'Resolve the Current WorkZone.
        If _currentWorkZone IsNot Nothing Then

            If sheet.WorkZones Is Nothing OrElse
           Not sheet.WorkZones.Any(
               Function(zone)
                   Return Object.ReferenceEquals(
                       zone, _currentWorkZone)
               End Function) Then

                MessageBox.Show(
                "The Current WorkZone is no longer valid.",
                historyLabel,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return False

            End If

            workZoneIndex = _currentWorkZone.Index

        End If

        Dim creationRecorded As Boolean = False

        Try

            CheckModelHistoryState()

            If Not modEdit.CreateMultipleGeometryWithUndo(
            Of MachiningFeature)(
                _modelEditHistory,
                mm.ManufacturingGeometry,
                newFeatures,
                historyLabel,
                mm.WorkZoneAssignments,
                workZoneIndex) Then

                MessageBox.Show(
                "Unable to record the manufacturing geometry creation.",
                historyLabel,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return False

            End If

            RememberModelHistoryState()

            creationRecorded = _expectedEditState IsNot Nothing

            RefreshAfterModelEdit()

            Return True

        Catch ex As Exception

            If Not creationRecorded Then
                InvalidateModelEditHistory()
            End If

            MessageBox.Show(
            ex.Message,
            historyLabel,
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

            Return False

        Finally

            UpdateModelHistoryButtons()

        End Try

    End Function



    Private Function TryGetActiveLayer(
        targetPart As Part,
        ByRef activeLayer As Layer
    ) As Boolean

        activeLayer = Nothing

        If targetPart Is Nothing OrElse
           targetPart.Layers Is Nothing Then

            Return False

        End If

        Dim selectedLayer As Layer =
            TryCast(_activeAssociation, Layer)

        If selectedLayer Is Nothing Then
            Return False
        End If

        If Not targetPart.Layers.Any(
            Function(layer) Object.ReferenceEquals(
                layer, selectedLayer)) Then

            Return False

        End If

        activeLayer = selectedLayer

        Return True

    End Function

    Private Function IsValidTangentSelection(
        selection As TangentSelection,
        targetPart As Part
    ) As Boolean

        If selection Is Nothing OrElse
           selection.Entity Is Nothing Then

            Return False

        End If

        If targetPart Is Nothing OrElse
           targetPart.Geometry Is Nothing Then

            Return False

        End If

        If Not (TypeOf selection.Entity Is GeoCircle OrElse
                TypeOf selection.Entity Is GeoArc) Then

            Return False

        End If

        Return targetPart.Geometry.Any(
            Function(entity) Object.ReferenceEquals(
                entity, selection.Entity))

    End Function
    Private Sub BarShowNibbleHits_CheckedChanged(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles BarShowNibbleHits.CheckedChanged

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub bbiTools_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbiTools.ItemClick

        RemoveHandler frmSelectTool.ToolAssignmentRequested,
                      AddressOf HandleToolAssignmentRequested

        AddHandler frmSelectTool.ToolAssignmentRequested,
                   AddressOf HandleToolAssignmentRequested

        ' --- Connect Set Current Tool event ---
        RemoveHandler frmSelectTool.CurrentToolRequested,
              AddressOf HandleCurrentToolRequested

        AddHandler frmSelectTool.CurrentToolRequested,
           AddressOf HandleCurrentToolRequested




        If frmSelectTool.Visible Then
            frmSelectTool.Activate()
            Return
        End If

        frmSelectTool.Show(Me)


    End Sub

    Private Sub bbiSetLayer_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbiSetLayer.ItemClick

        If CurrentProductionJob Is Nothing Then Return

        frmLayers.ProductionJob = CurrentProductionJob

        RemoveHandler frmLayers.ActiveLayerChanged,
        AddressOf OnActiveLayerChanged

        AddHandler frmLayers.ActiveLayerChanged,
        AddressOf OnActiveLayerChanged

        RemoveHandler frmLayers.LayerVisibilityChanged,
        AddressOf OnLayerVisibilityChanged

        AddHandler frmLayers.LayerVisibilityChanged,
        AddressOf OnLayerVisibilityChanged

        frmLayers.Show(Me)

    End Sub

    Private Sub PrintEntityList_ItemClick(sender As Object, e As ItemClickEventArgs) Handles PrintEntityList.ItemClick
        SetEntityListBG()

        dockPanelEntityList.Show()
    End Sub

    Public Sub ResetProductionSelection()

        _selectionManager.Clear()
        _selectionManager.ClearHover()

    End Sub

    Public Sub SetEntityListBG()

        ' Change these two for a uniform background color
        tlEntityList.Appearance.Empty.BackColor = _materialDisplayColor
        tlEntityList.Appearance.Row.BackColor = _materialDisplayColor

        ' Force the colors to be used
        tlEntityList.Appearance.Empty.Options.UseBackColor = True
        tlEntityList.Appearance.Row.Options.UseBackColor = True
    End Sub

    Public Sub InitializeMovePanel()

        If _moveForm IsNot Nothing AndAlso
            Not _moveForm.IsDisposed Then

            Return

        End If

        _moveForm = New frmMove()

        AddHandler _moveForm.MoveRequested,
            AddressOf HandleMoveRequested

        With _moveForm
            .TopLevel = False
            .FormBorderStyle = FormBorderStyle.None
            .Dock = DockStyle.Fill
            .Parent = ControlContainer3
            .Show()
        End With

    End Sub

    '========================================================
    ' Model-edit history (separate from view/zoom history).
    '========================================================

    Public Sub InvalidateModelEditHistory()

        _modelEditHistory.Clear()
        _expectedEditState = Nothing
        UpdateModelHistoryButtons()

    End Sub

    Private Sub UpdateModelHistoryButtons()

        Dim canUndo As Boolean = _modelEditHistory.CanUndo
        Dim canRedo As Boolean = _modelEditHistory.CanRedo

        iUndo.Enabled = canUndo
        iRedo.Enabled = canRedo
        tbUndo_Undo.Enabled = canUndo
        tbUndo_Redo.Enabled = canRedo

        Dim undoText As String =
            If(canUndo, "Undo " & _modelEditHistory.UndoDescription, "Undo Last Operation")

        Dim redoText As String =
            If(canRedo, "Redo " & _modelEditHistory.RedoDescription, "Redo Last Undo")

        iUndo.Hint = undoText
        iRedo.Hint = redoText
        tbUndo_Undo.ToolTipText = undoText & " (Ctrl+Z)"
        tbUndo_Redo.ToolTipText = redoText & " (Ctrl+Y)"

    End Sub

    Private Sub iUndo_ItemClick(sender As Object, e As ItemClickEventArgs) Handles iUndo.ItemClick
        ApplyModelHistory(False)
    End Sub

    Private Sub iRedo_ItemClick(sender As Object, e As ItemClickEventArgs) Handles iRedo.ItemClick
        ApplyModelHistory(True)
    End Sub

    'Private Sub tbUndo_Undo_Click(sender As Object, e As EventArgs)
    '    ApplyModelHistory(False)
    'End Sub

    'Private Sub tbUndo_Redo_Click(sender As Object, e As EventArgs)
    '    ApplyModelHistory(True)
    'End Sub

    Private Sub ApplyModelHistory(redo As Boolean)

        If _modelEditHistory.IsBusy Then Return

        If (redo AndAlso Not _modelEditHistory.CanRedo) OrElse
           (Not redo AndAlso Not _modelEditHistory.CanUndo) Then
            Return
        End If

        Dim restorationRecorded As Boolean = False

        Try

            ' Never restore into a replaced or independently edited model.
            If Not CheckModelHistoryState() Then
                MessageBox.Show(Me,
                    "The production model changed outside the edit history. Undo/Redo history has been reset.",
                    "Undo/Redo", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            Dim restored As Boolean = If(redo, _modelEditHistory.Redo(), _modelEditHistory.Undo())

            If Not restored Then Return

            RememberModelHistoryState()
            restorationRecorded = _expectedEditState IsNot Nothing

            ' Invalidate previously selected Fillet entities because
            ' Undo/Redo may have restored different contour segments.

            If IsFilletOperationActive() Then

                _filletForm.ResetEntitySelection()

            End If

            RefreshAfterModelEdit()

        Catch ex As Exception

            If Not restorationRecorded Then InvalidateModelEditHistory()
            MessageBox.Show(Me, ex.Message, "Undo/Redo",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)

        Finally

            UpdateModelHistoryButtons()

        End Try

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

            ValidateCurrentWorkZone()

            If _workZonesForm IsNot Nothing AndAlso
        Not _workZonesForm.IsDisposed Then

                _workZonesForm.RefreshWorkZones()

            End If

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

            RefreshChainUnchainPanels()

            pnlPicmodeler.Invalidate()

        Finally

            _refreshingModelEdit = False

        End Try

    End Sub

    '========================================================
    ' Defensive model-state guard.
    '
    ' Untracked commands explicitly invalidate history. This
    ' additional guard prevents restoring stale Move state
    ' if another code path changes coordinates / topology.
    ' This is not a second Undo snapshot; it is read-only.
    '========================================================

    Private Sub RememberModelHistoryState()

        _expectedEditState = CaptureModelHistoryState()

        If _expectedEditState Is Nothing Then
            InvalidateModelEditHistory()
        End If

    End Sub

    Private Function CheckModelHistoryState() As Boolean

        If _modelEditHistory.UndoCount = 0 AndAlso
           _modelEditHistory.RedoCount = 0 Then Return True

        Dim actual As List(Of Object) = Nothing

        Try
            actual = CaptureModelHistoryState()
        Catch ex As Exception
            Debug.WriteLine("Model history guard: " & ex.Message)
            InvalidateModelEditHistory()
            Return False
        End Try

        If actual IsNot Nothing AndAlso
           _expectedEditState IsNot Nothing AndAlso
           actual.Count = _expectedEditState.Count Then

            Dim same As Boolean = True

            For index As Integer = 0 To actual.Count - 1

                Dim a As Object = actual(index)
                Dim b As Object = _expectedEditState(index)

                If Object.ReferenceEquals(a, b) Then Continue For

                ' Domain object identities matter; scalar values compare
                ' by value. Selection and hover are deliberately excluded.
                If a Is Nothing OrElse b Is Nothing OrElse
                   Not (a.GetType().IsValueType OrElse TypeOf a Is String) OrElse
                   Not Object.Equals(a, b) Then
                    same = False
                    Exit For
                End If

            Next

            If same Then Return True

        End If

        InvalidateModelEditHistory()
        Return False

    End Function

    Private Function CaptureModelHistoryState() As List(Of Object)

        Dim sheet As JobSheet = GetCurrentJobSheet()

        If sheet Is Nothing OrElse sheet.Parts Is Nothing OrElse
           sheet.Parts.Count <> 1 OrElse sheet.Parts(0) Is Nothing OrElse
           sheet.ManufacturingModel Is Nothing Then Return Nothing

        Dim part As Part = sheet.Parts(0)
        Dim mm As MM3 = sheet.ManufacturingModel

        If part.Geometry Is Nothing OrElse part.GeoProfiles Is Nothing OrElse
           mm.ManufacturingGeometry Is Nothing Then Return Nothing

        Dim state As New List(Of Object) From {
            CurrentProductionJob, sheet, part, mm,
            CurrentProductionJob.LayerSetupID,
            CurrentProductionJob.ToolSetupID,
            CurrentProductionJob.MachineID,
            sheet.Length, sheet.Width,
            part.Geometry.Count, part.GeoProfiles.Count,
            mm.ManufacturingGeometry.Count
        }

        For Each entity As GeoEntity In part.Geometry
            AddHistoryGeometryState(state, entity)
        Next

        For Each profile As GeoProfile In part.GeoProfiles

            state.Add(profile)
            If profile Is Nothing Then Continue For

            state.Add(profile.IsClosed)
            state.Add(profile.SignedArea)

            state.Add(If(profile.Entities Is Nothing, -1, profile.Entities.Count))
            If profile.Entities IsNot Nothing Then
                For Each entity As GeoEntity In profile.Entities
                    AddHistoryGeometryState(state, entity)
                Next
            End If

            state.Add(If(profile.Segments Is Nothing, -1, profile.Segments.Count))
            If profile.Segments IsNot Nothing Then
                For Each segment As GeoProfileSegment In profile.Segments
                    If segment Is Nothing Then
                        state.Add(Nothing)
                    Else
                        state.Add(segment.Entity)
                        state.Add(segment.Reversed)
                    End If
                Next
            End If

        Next

        For Each feature As MachiningFeature In mm.ManufacturingGeometry

            state.Add(feature)
            If feature Is Nothing Then Continue For

            state.Add(feature.ID)
            state.Add(feature.FeatureType)
            state.Add(feature.ToolSetupMemberID)

            If TypeOf feature Is HoleFeature Then

                Dim hole = DirectCast(feature, HoleFeature)
                state.Add(hole.X)
                state.Add(hole.Y)
                state.Add(hole.Angle)
                state.Add(hole.SourceGeometryID)

            ElseIf TypeOf feature Is ContourFeature Then

                Dim contour = DirectCast(feature, ContourFeature)
                state.Add(contour.Path)
                state.Add(contour.IsLogicallyClosed)
                state.Add(contour.OverLap)
                state.Add(contour.DOff)
                state.Add(contour.ToolIndexAngle)

                If contour.Path IsNot Nothing AndAlso contour.Path.Segments IsNot Nothing Then
                    Dim segments = contour.Path.Segments.ToList()
                    state.Add(segments.Count)
                    For Each segment As IPathSegment In segments
                        state.Add(segment)
                        If segment Is Nothing Then Continue For
                        state.Add(segment.StartPointD.X)
                        state.Add(segment.StartPointD.Y)
                        state.Add(segment.EndPointD.X)
                        state.Add(segment.EndPointD.Y)
                    Next
                End If

            ElseIf TypeOf feature Is AreaClearFeature Then

                Dim area = DirectCast(feature, AreaClearFeature)
                Dim cad = area.ProfileEntity
                state.Add(cad)
                If cad IsNot Nothing Then
                    state.Add(cad.LayerName)
                    state.Add(cad.Color)
                    state.Add(cad.GeometryType)
                End If
                state.Add(area.Angle)
                state.Add(area.IndexAngle)
                state.Add(area.StepOverDistance)

                If TypeOf cad Is CadEntity.CadLine Then
                    Dim line = DirectCast(cad, CadEntity.CadLine)
                    state.Add(line.StartPoint.X)
                    state.Add(line.StartPoint.Y)
                    state.Add(line.EndPoint.X)
                    state.Add(line.EndPoint.Y)
                ElseIf TypeOf cad Is CadEntity.CadCircle Then
                    Dim circle = DirectCast(cad, CadEntity.CadCircle)
                    state.Add(circle.Center.X)
                    state.Add(circle.Center.Y)
                    state.Add(circle.Radius)
                ElseIf TypeOf cad Is CadEntity.CadArc Then
                    Dim arc = DirectCast(cad, CadEntity.CadArc)
                    state.Add(arc.Center.X)
                    state.Add(arc.Center.Y)
                    state.Add(arc.Radius)
                    state.Add(arc.StartAngle)
                    state.Add(arc.EndAngle)
                    state.Add(arc.IsClockwise)
                End If

            End If

        Next

        ' Changes in ownership/assignments invalidate the history as well.
        state.Add(If(part.Features Is Nothing, -1, part.Features.Count))
        If part.Features IsNot Nothing Then
            For Each feature In part.Features
                state.Add(feature)
            Next
        End If

        state.Add(If(mm.WorkZoneAssignments Is Nothing, -1, mm.WorkZoneAssignments.Count))
        If mm.WorkZoneAssignments IsNot Nothing Then
            For Each assignment In mm.WorkZoneAssignments
                state.Add(assignment)
                If assignment Is Nothing Then Continue For
                state.Add(assignment.Entity)
                state.Add(assignment.WorkZoneIndex)
            Next
        End If

        '====================================================
        ' WorkZone collection ownership.
        '====================================================

        state.Add(sheet.WorkZones)
        state.Add(mm.WorkZones)

        If CurrentJob IsNot Nothing Then
            state.Add(CurrentJob.WorkZones)
        Else
            state.Add(Nothing)
        End If

        '====================================================
        ' WorkZone membership, order and properties.
        '====================================================

        state.Add(If(sheet.WorkZones Is Nothing,
             -1, sheet.WorkZones.Count))

        If sheet.WorkZones IsNot Nothing Then

            For Each zone As WorkZone In sheet.WorkZones

                state.Add(zone)

                If zone Is Nothing Then Continue For

                state.Add(zone.Index)
                state.Add(zone.RepositionDistanceX)

                state.Add(zone.XMin)
                state.Add(zone.XMax)
                state.Add(zone.YMin)
                state.Add(zone.YMax)

                state.Add(zone.MaterialWidth)

                state.Add(zone.HoldX)
                state.Add(zone.HoldY)

                state.Add(zone.RepositionOffsetX)
                state.Add(zone.IsActive)

            Next

        End If

        '====================================================
        ' Pattern definition membership.
        '====================================================

        state.Add(If(mm.Patterns Is Nothing,
             -1, mm.Patterns.Count))

        If mm.Patterns IsNot Nothing Then

            For Each pattern As Pattern In mm.Patterns
                state.Add(pattern)
            Next

        End If

        '====================================================
        ' PatternInstance membership and placement.
        '====================================================

        state.Add(If(mm.PatternInstances Is Nothing,
             -1, mm.PatternInstances.Count))

        If mm.PatternInstances IsNot Nothing Then

            For Each instance As PatternInstance In mm.PatternInstances

                state.Add(instance)

                If instance Is Nothing Then Continue For

                state.Add(instance.ID)
                state.Add(instance.PatternID)
                state.Add(instance.X)
                state.Add(instance.Y)
                state.Add(instance.Angle)

            Next

        End If

        Return state

    End Function

    Private Sub AddHistoryGeometryState(state As List(Of Object), entity As GeoEntity)

        state.Add(entity)
        If entity Is Nothing Then Return

        state.Add(entity.ID)
        state.Add(entity.Association)

        If TypeOf entity Is GeoPoint Then
            AddHistoryPointState(state, DirectCast(entity, GeoPoint))
        ElseIf TypeOf entity Is GeoLine Then
            Dim line = DirectCast(entity, GeoLine)
            AddHistoryPointState(state, line.StartPoint)
            AddHistoryPointState(state, line.EndPoint)
        ElseIf TypeOf entity Is GeoCircle Then
            Dim circle = DirectCast(entity, GeoCircle)
            AddHistoryPointState(state, circle.Center)
            state.Add(circle.Radius)
        ElseIf TypeOf entity Is GeoArc Then
            Dim arc = DirectCast(entity, GeoArc)
            AddHistoryPointState(state, arc.StartPoint)
            AddHistoryPointState(state, arc.EndPoint)
            AddHistoryPointState(state, arc.Center)
            state.Add(arc.Radius)
            state.Add(arc.StartAngle)
            state.Add(arc.EndAngle)
            state.Add(arc.IsClockwise)
        End If

    End Sub

    Private Sub AddHistoryPointState(state As List(Of Object), point As GeoPoint)

        state.Add(point)
        If point Is Nothing Then Return

        state.Add(point.X)
        state.Add(point.Y)
        state.Add(point.Association)

    End Sub

    Private Sub HandleMoveRequested(
        deltaX As Double,
        deltaY As Double)

        If _modelEditHistory.IsBusy Then Return

        Dim moveRecorded As Boolean = False

        Try

            Dim sheet As JobSheet = GetCurrentJobSheet()

            If sheet Is Nothing OrElse sheet.Parts Is Nothing OrElse
               sheet.Parts.Count <> 1 OrElse sheet.Parts(0) Is Nothing OrElse
               sheet.ManufacturingModel Is Nothing Then

                MessageBox.Show(Me, "Move requires a production job with one sheet and one Part.",
                                "Move", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return

            End If

            Dim part As Part = sheet.Parts(0)
            Dim mm As MM3 = sheet.ManufacturingModel

            If part.Geometry Is Nothing OrElse part.GeoProfiles Is Nothing OrElse
               mm.ManufacturingGeometry Is Nothing Then

                MessageBox.Show(Me, "The production geometry collections are not available.",
                                "Move", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return

            End If

            Dim selected As List(Of isSelectable) =
                _selectionManager.Selected.ToList()

            If selected.Count = 0 Then
                MessageBox.Show(Me, "Select geometry before applying Move.",
                                "Move", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            ' Arrangement movement requires its own anchor/mirror handling.
            ' Reject explicitly rather than moving only part of a selection.
            For Each item As isSelectable In selected

                Dim feature As MachiningFeature = TryCast(item, MachiningFeature)

                If feature IsNot Nothing AndAlso
                   HolePatternGeometry.IsHoleArrangement(feature) Then

                    MessageBox.Show(Me, "Move for hole arrangements is not yet implemented. No geometry was moved.",
                                    "Move", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Return

                End If

            Next

            Dim connectionTolerance As Double = 0.0

            If selected.Any(Function(item) TypeOf item Is GeoEntity OrElse TypeOf item Is GeoProfile) Then

                ' Use the configured layer setup tolerance, not a pixel
                ' hit tolerance or an arbitrary manufacturing tolerance.
                Dim layerSetup As AppData.layersetup = Nothing

                If AppData.LayerSetups IsNot Nothing Then
                    layerSetup = AppData.LayerSetups.FirstOrDefault(
                        Function(ls) ls IsNot Nothing AndAlso
                            ls.ID = CurrentProductionJob.LayerSetupID)
                End If

                If layerSetup Is Nothing Then

                    MessageBox.Show(Me, "The current layer setup is not available. No geometry was moved.",
                                    "Move", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Return

                End If

                connectionTolerance = layerSetup.GapTolerance

            End If

            ' A stale history must not be reused, but a new explicit Move
            ' can still be performed on the current model.
            CheckModelHistoryState()

            If Not modEdit.MoveGeometryWithUndo(
                _modelEditHistory,
                part.Geometry, part.GeoProfiles,
                mm.ManufacturingGeometry,
                selected, deltaX, deltaY, connectionTolerance) Then

                MessageBox.Show(Me, "Move could not be completed. No geometry was changed.",
                                "Move", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return

            End If

            RememberModelHistoryState()
            moveRecorded = _expectedEditState IsNot Nothing
            RefreshAfterModelEdit()

        Catch ex As Exception

            If Not moveRecorded Then InvalidateModelEditHistory()
            MessageBox.Show(Me, ex.Message, "Move",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)

        Finally

            UpdateModelHistoryButtons()

        End Try

    End Sub


    Private Function TryReturnGraphicPointToMoveControl(
        mouseScreen As Point
    ) As Boolean

        If _moveForm Is Nothing OrElse
           _moveForm.IsDisposed Then

            Return False

        End If

        If Not dpModify.Visible OrElse
           Not _moveForm.Visible Then

            Return False

        End If

        Dim worldPoint As PointD =
    GetGraphicWorldPoint(mouseScreen)

        If Not _moveForm.ReceiveGraphicPoint(
    worldPoint.X,
    worldPoint.Y) Then

            Return False

        End If

        pnlPicmodeler.Invalidate()

        Return True

    End Function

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

        HideMirrorPanel()
        HideChainPanels()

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

        Dim worldPoint As PointD = GetGraphicWorldPoint(mouseScreen)

        If Not _copyForm.ReceiveGraphicPoint(
            worldPoint.X,
            worldPoint.Y) Then Return False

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

        HideMirrorPanel()
        HideChainPanels()

        dpModify.Text = "Copy Selected Entities"
        dpModify.Show()

        _copyForm.Show()
        _copyForm.BringToFront()

        pnlPicmodeler.Invalidate()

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

        HideMirrorPanel()
        HideChainPanels()

        dpModify.Text = "Rotate Selected Entities"
        dpModify.Show()
        _rotateForm.Show()
        _rotateForm.BringToFront()

        pnlPicmodeler.Invalidate()

    End Sub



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

    Private Sub HideTrimExtendPanel()

        If _trimExtendForm Is Nothing OrElse
       _trimExtendForm.IsDisposed Then Return

        _trimExtendForm.Hide()

        _trimExtendForm.ResetOperation()

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub HandleTrimExtendCancelRequested(
    sender As Object,
    e As EventArgs)

        If sender IsNot _trimExtendForm Then Return

        HideTrimExtendPanel()

        dpModify.Hide()

    End Sub
    Private Sub HandleTrimExtendAcceptRequested(
    sender As Object,
    e As EventArgs)

        If _modelEditHistory.IsBusy Then Return

        If Not Object.ReferenceEquals(
        sender, _trimExtendForm) Then Return

        If _trimExtendForm Is Nothing OrElse
       _trimExtendForm.IsDisposed Then Return

        Dim trimExtendRecorded As Boolean = False

        Try

            Dim sheet As JobSheet = GetCurrentJobSheet()

            If sheet Is Nothing OrElse
           sheet.Parts Is Nothing OrElse
           sheet.Parts.Count <> 1 OrElse
           sheet.Parts(0) Is Nothing OrElse
           sheet.ManufacturingModel Is Nothing Then

                MessageBox.Show(
                Me,
                "Trim/Extend requires a production job " &
                "with one sheet and one Part.",
                "Trim/Extend",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

            Dim part As Part = sheet.Parts(0)
            Dim mm As MM3 = sheet.ManufacturingModel

            If part.Geometry Is Nothing OrElse
           part.GeoProfiles Is Nothing OrElse
           mm.ManufacturingGeometry Is Nothing OrElse
           mm.WorkZoneAssignments Is Nothing Then

                MessageBox.Show(
                Me,
                "The production geometry collections " &
                "are not available.",
                "Trim/Extend",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

            If Not _trimExtendForm.HasBothEntities Then

                MessageBox.Show(
                Me,
                "Select both entities before applying Trim/Extend.",
                "Trim/Extend",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)

                Return

            End If

            For entitySlot As Integer = 1 To 2

                If Not _trimExtendForm.IsSelectedEntityStillValid(
                entitySlot) Then

                    MessageBox.Show(
                    Me,
                    "Selected entity " &
                    entitySlot.ToString() &
                    " is no longer valid or its geometry has changed." &
                    Environment.NewLine &
                    "Please select the entity again.",
                    "Trim/Extend",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning)

                    Return

                End If

            Next

            ' Validate ownership of both selected entities.
            For entitySlot As Integer = 1 To 2

                Dim partEntity As GeoEntity = Nothing
                Dim manufacturingContour As ContourFeature = Nothing
                Dim segmentIndex As Integer = -1

                If Not _trimExtendForm.TryGetSelectedEntity(
        entitySlot,
        partEntity,
        manufacturingContour,
        segmentIndex) Then

                    Return

                End If

                Dim belongsToCurrentModel As Boolean = False

                If partEntity IsNot Nothing Then

                    belongsToCurrentModel =
            part.Geometry.Any(
                Function(entity)
                    Return Object.ReferenceEquals(
                        entity, partEntity)
                End Function)

                ElseIf manufacturingContour IsNot Nothing Then

                    belongsToCurrentModel =
            mm.ManufacturingGeometry.Any(
                Function(feature)
                    Return Object.ReferenceEquals(
                        feature, manufacturingContour)
                End Function)

                End If

                If Not belongsToCurrentModel Then

                    MessageBox.Show(
            Me,
            "Selected entity " &
            entitySlot.ToString() &
            " no longer belongs to the current production model." &
            Environment.NewLine &
            "Please select the entity again.",
            "Trim/Extend",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

                    Return

                End If

            Next

            Dim partChanges As New List(Of (
    Entity As GeoEntity,
    MoveStart As Boolean,
    TargetX As Double,
    TargetY As Double))

            Dim manufacturingChanges As New List(Of (
    Contour As ContourFeature,
    SegmentIndex As Integer,
    MoveStart As Boolean,
    TargetX As Double,
    TargetY As Double))

            For entitySlot As Integer = 1 To 2

                Dim partEntity As GeoEntity = Nothing
                Dim manufacturingContour As ContourFeature = Nothing
                Dim segmentIndex As Integer = -1

                If Not _trimExtendForm.TryGetSelectedEntity(
        entitySlot,
        partEntity,
        manufacturingContour,
        segmentIndex) Then

                    Return

                End If

                Dim solution As (
        MoveStart As Boolean?,
        TargetX As Double,
        TargetY As Double)

                If Not _trimExtendForm.TryGetCurrentSolution(
        entitySlot,
        solution) Then

                    MessageBox.Show(
            Me,
            "A valid Trim/Extend solution is not available.",
            "Trim/Extend",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

                    Return

                End If

                ' Unchanged solutions do not participate
                ' in the editing transaction.
                If Not solution.MoveStart.HasValue Then

                    Continue For

                End If

                If Double.IsNaN(solution.TargetX) OrElse
       Double.IsInfinity(solution.TargetX) OrElse
       Double.IsNaN(solution.TargetY) OrElse
       Double.IsInfinity(solution.TargetY) Then

                    MessageBox.Show(
            Me,
            "The selected Trim/Extend solution is invalid.",
            "Trim/Extend",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

                    Return

                End If

                If partEntity IsNot Nothing Then

                    partChanges.Add((
            partEntity,
            solution.MoveStart.Value,
            solution.TargetX,
            solution.TargetY))

                ElseIf manufacturingContour IsNot Nothing Then

                    manufacturingChanges.Add((
            manufacturingContour,
            segmentIndex,
            solution.MoveStart.Value,
            solution.TargetX,
            solution.TargetY))

                End If

            Next

            If partChanges.Count + manufacturingChanges.Count = 0 Then

                Return

            End If

            Dim layerSetup As AppData.layersetup = Nothing

            If AppData.LayerSetups IsNot Nothing Then

                layerSetup = AppData.LayerSetups.FirstOrDefault(
        Function(ls) ls IsNot Nothing AndAlso
                     ls.ID = CurrentProductionJob.LayerSetupID)

            End If

            If layerSetup Is Nothing Then

                MessageBox.Show(
        Me,
        "The current layer setup is not available. " &
        "No geometry was changed.",
        "Trim/Extend",
        MessageBoxButtons.OK,
        MessageBoxIcon.Warning)

                Return

            End If

            Dim connectionTolerance As Double =
    layerSetup.GapTolerance

            If Double.IsNaN(connectionTolerance) OrElse
   Double.IsInfinity(connectionTolerance) OrElse
   connectionTolerance < 0.0R Then

                MessageBox.Show(
        Me,
        "The current layer setup has an invalid Gap Tolerance. " &
        "No geometry was changed.",
        "Trim/Extend",
        MessageBoxButtons.OK,
        MessageBoxIcon.Warning)

                Return

            End If

            CheckModelHistoryState()

            If Not modEdit.TrimExtendGeometryWithUndo(
                _modelEditHistory,
                part.Geometry,
                part.GeoProfiles,
                mm.ManufacturingGeometry,
                partChanges,
                manufacturingChanges,
                connectionTolerance) Then

                MessageBox.Show(
                    Me,
                    "Trim/Extend could not be completed. " &
                    "No geometry was changed.",
                    "Trim/Extend",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information)

                Return

            End If

            RememberModelHistoryState()

            trimExtendRecorded = _expectedEditState IsNot Nothing

            RefreshAfterModelEdit()

            HideTrimExtendPanel()

            dpModify.Hide()

        Catch ex As Exception

            MessageBox.Show(
            Me,
            ex.Message,
            "Trim/Extend",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        Finally

            UpdateModelHistoryButtons()

        End Try

    End Sub

    Private Function IsTrimExtendOperationActive() As Boolean

        If _trimExtendForm Is Nothing OrElse
       _trimExtendForm.IsDisposed Then

            Return False

        End If

        If Not _trimExtendForm.Visible Then Return False

        If Not dpModify.Visible Then Return False

        If dpModify.Text <> "Trim / Extend" Then Return False

        If _selectionEnabled Then Return False

        If _currentTool <> "None" Then Return False

        If _activeCreateOperation <> "" Then Return False

        Return True

    End Function

    Private Function TryReturnGraphicEntityToTrimExtendControl(
    mouseScreen As Point) As Boolean

        If Not IsTrimExtendOperationActive() Then Return False

        ' Trim/Extend owns graphical input while active.
        Dim entitySlot As Integer =
        _trimExtendForm.ActiveEntitySlot

        If entitySlot <> 1 AndAlso
       entitySlot <> 2 Then

            Return True

        End If

        ' Use the actual mouse location, not the snapped point.
        Dim worldPoint As PointF =
        ScreenToWorld(
            mouseScreen,
            myTransform,
            pnlPicmodeler.ClientSize.Height)

        Dim scale As Single =
        Math.Max(CSng(myTransform.Scale), 0.0001F)

        Dim tolWorld As Single =
        Math.Max(HitTolerancePx / scale, 0.1F)

        Dim partEntity As GeoEntity = Nothing
        Dim manufacturingContour As ContourFeature = Nothing
        Dim segmentIndex As Integer = -1
        Dim isAmbiguous As Boolean = False

        Dim hit As Boolean =
        _selectionManager.HitTestTrimExtendGeometry(
            worldPoint,
            tolWorld,
            _trimExtendForm.GeometryFilter,
            partEntity,
            manufacturingContour,
            segmentIndex,
            isAmbiguous)

        If isAmbiguous Then

            MessageBox.Show(
            Me,
            "Both PartGeo and ManufacturingGeo were detected." &
            vbCrLf &
            "Change the Geometry Filter and select the entity again.",
            "Trim / Extend",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)

            Return True

        End If

        If Not hit Then Return True

        _trimExtendForm.SetSelectedEntity(
        entitySlot,
        partEntity,
        manufacturingContour,
        segmentIndex)

        Return True

    End Function
    Public Sub InitializeTrimExtendPanel()

        If _trimExtendForm IsNot Nothing AndAlso
       Not _trimExtendForm.IsDisposed Then Return

        _trimExtendForm = New frmTrimExtend()

        AddHandler _trimExtendForm.PreviewChanged,
        AddressOf HandleTrimExtendPreviewChanged

        AddHandler _trimExtendForm.CancelRequested,
        AddressOf HandleTrimExtendCancelRequested

        AddHandler _trimExtendForm.AcceptRequested,
        AddressOf HandleTrimExtendAcceptRequested

        With _trimExtendForm

            .TopLevel = False
            .FormBorderStyle = FormBorderStyle.None
            .Dock = DockStyle.Fill
            .Parent = ControlContainer3

        End With

    End Sub

    Public Sub InitializeSplitPanel()

        If _splitForm IsNot Nothing AndAlso
       Not _splitForm.IsDisposed Then Return

        _splitForm = New frmSplit()

        AddHandler _splitForm.PreviewChanged,
        AddressOf HandleSplitPreviewChanged

        AddHandler _splitForm.CancelRequested,
        AddressOf HandleSplitCancelRequested

        AddHandler _splitForm.AcceptRequested,
        AddressOf HandleSplitAcceptRequested

        With _splitForm

            .TopLevel = False
            .FormBorderStyle = FormBorderStyle.None
            .Dock = DockStyle.Fill
            .Parent = ControlContainer3

        End With

    End Sub


    Public Sub InitializeFilletPanel()

        If _filletForm IsNot Nothing AndAlso
        Not _filletForm.IsDisposed Then Return

        _filletForm = New frmFillet()

        With _filletForm

            .TopLevel = False
            .FormBorderStyle = FormBorderStyle.None
            .Dock = DockStyle.Fill
            .Parent = ControlContainer3

        End With

        AddHandler _filletForm.PreviewChanged,
        AddressOf HandleFilletPreviewChanged

        AddHandler _filletForm.CancelRequested,
        AddressOf HandleFilletCancelRequested

        AddHandler _filletForm.AcceptRequested,
        AddressOf HandleFilletAcceptRequested

    End Sub


    Private Sub HideSplitPanel()

        If _splitForm Is Nothing OrElse
       _splitForm.IsDisposed Then Return

        _splitForm.Hide()

        _splitForm.ResetOperation()

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub HideFilletPanel()

        If _filletForm Is Nothing OrElse
        _filletForm.IsDisposed Then Return

        _filletForm.Hide()

    End Sub

    Private Sub CloseFilletOperation()

        If _filletForm Is Nothing OrElse
        _filletForm.IsDisposed Then Return

        If dpModify.Text <> "Fillet" Then Return

        HideFilletPanel()

        _filletForm.ResetEntitySelection()

        dpModify.Hide()

        pnlPicmodeler.Invalidate()

    End Sub
    Private Sub HandleFilletPreviewChanged(
    sender As Object,
    e As EventArgs
)

        If sender IsNot _filletForm Then Return

        If _filletForm Is Nothing OrElse
       _filletForm.IsDisposed Then Return

        Dim firstReplacement As IPathSegment = Nothing
        Dim secondReplacement As IPathSegment = Nothing
        Dim filletSegment As ArcSegment2D = Nothing

        Dim validSolution As Boolean =
        TryPrepareCurrentFillet(
            firstReplacement,
            secondReplacement,
            filletSegment)

        _filletForm.SetAcceptAvailable(validSolution)

        pnlPicmodeler.Invalidate()

    End Sub


    Private Sub HandleFilletCancelRequested(
    sender As Object,
    e As EventArgs
)

        If sender IsNot _filletForm Then Return

        CloseFilletOperation()

    End Sub


    Private Sub HandleFilletAcceptRequested(
        sender As Object,
        e As EventArgs
    )

        If _modelEditHistory.IsBusy Then Return

        If sender IsNot _filletForm Then Return

        If _filletForm Is Nothing OrElse
            _filletForm.IsDisposed Then Return

        If Not IsFilletOperationActive() Then Return

        Try

            '================================================
            ' Revalidate the complete proposed solution.
            '================================================

            Dim firstReplacement As IPathSegment = Nothing
            Dim secondReplacement As IPathSegment = Nothing
            Dim filletSegment As ArcSegment2D = Nothing

            If Not TryPrepareCurrentFillet(
                firstReplacement,
                secondReplacement,
                filletSegment) Then

                _filletForm.SetAcceptAvailable(False)

                pnlPicmodeler.Invalidate()

                MessageBox.Show(
                    Me,
                    "The selected Fillet is no longer valid. " &
                    "No geometry was changed.",
                    "Fillet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information)

                Return

            End If

            Dim connectionTolerance As Double

            If Not TryGetPartFilletConnectionTolerance(
                connectionTolerance) Then Return

            Dim sheet As JobSheet =
                GetCurrentJobSheet()

            If sheet Is Nothing Then Return

            CheckModelHistoryState()

            Dim committed As Boolean = False

            '================================================
            ' PART GEOMETRY TRANSACTION
            '================================================

            If _filletForm.FirstPartEntity IsNot Nothing AndAlso
                _filletForm.SecondPartEntity IsNot Nothing Then

                committed =
                    modEdit.FilletPartGeometryWithUndo(
                        _modelEditHistory,
                        sheet,
                        _filletForm.FirstPartEntity,
                        _filletForm.FirstPickPoint.Value,
                        _filletForm.SecondPartEntity,
                        _filletForm.SecondPickPoint.Value,
                        _filletForm.FilletRadius,
                        connectionTolerance)

                '================================================
                ' MANUFACTURING GEOMETRY TRANSACTION
                '================================================

            ElseIf _filletForm.FirstManufacturingContour IsNot Nothing AndAlso
                _filletForm.SecondManufacturingContour IsNot Nothing Then

                committed =
                    modEdit.FilletManufacturingGeometryWithUndo(
                        _modelEditHistory,
                        sheet,
                        _filletForm.FirstManufacturingContour,
                        _filletForm.FirstSegmentIndex,
                        _filletForm.FirstPickPoint.Value,
                        _filletForm.SecondManufacturingContour,
                        _filletForm.SecondSegmentIndex,
                        _filletForm.SecondPickPoint.Value,
                        _filletForm.FilletRadius,
                        connectionTolerance)

            End If

            '================================================
            ' Reject incomplete or unsuccessful transactions.
            '================================================

            If Not committed Then

                _filletForm.SetAcceptAvailable(False)

                pnlPicmodeler.Invalidate()

                MessageBox.Show(
                    Me,
                    "Fillet could not be completed. " &
                    "No geometry was changed.",
                    "Fillet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information)

                Return

            End If

            '================================================
            ' Preserve the established continuous Fillet
            ' interaction for both geometry domains.
            '================================================

            RememberModelHistoryState()

            _filletForm.ResetEntitySelection()

            RefreshAfterModelEdit()

        Catch ex As Exception

            MessageBox.Show(
                Me,
                ex.Message,
                "Fillet",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)

        Finally

            UpdateModelHistoryButtons()

        End Try

    End Sub

    Private Sub HandleTrimExtendPreviewChanged(
    sender As Object,
    e As EventArgs)

        If sender IsNot _trimExtendForm Then Return

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub HandleSplitPreviewChanged(
    sender As Object,
    e As EventArgs)

        If sender IsNot _splitForm Then Return

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub HandleSplitCancelRequested(
    sender As Object,
    e As EventArgs)

        If sender IsNot _splitForm Then Return

        HideSplitPanel()

        dpModify.Hide()

    End Sub
    Private Sub HandleSplitAcceptRequested(
    sender As Object,
    e As EventArgs)

        If _modelEditHistory.IsBusy Then Return

        If Not Object.ReferenceEquals(
        sender, _splitForm) Then Return

        If _splitForm Is Nothing OrElse
       _splitForm.IsDisposed Then Return

        Try

            '--------------------------------------------
            ' Validate the current production model.
            '--------------------------------------------

            Dim sheet As JobSheet = GetCurrentJobSheet()

            If sheet Is Nothing OrElse
           sheet.Parts Is Nothing OrElse
           sheet.Parts.Count <> 1 OrElse
           sheet.Parts(0) Is Nothing OrElse
           sheet.ManufacturingModel Is Nothing Then

                MessageBox.Show(
                Me,
                "Split requires a production job " &
                "with one sheet and one Part.",
                "Split",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

            Dim part As Part = sheet.Parts(0)
            Dim mm As MM3 = sheet.ManufacturingModel

            If part.Geometry Is Nothing OrElse
           part.GeoProfiles Is Nothing OrElse
           mm.ManufacturingGeometry Is Nothing OrElse
           mm.WorkZoneAssignments Is Nothing Then

                MessageBox.Show(
                Me,
                "The production geometry collections " &
                "are not available.",
                "Split",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

            '--------------------------------------------
            ' Determine required entity selections.
            '--------------------------------------------

            Dim requiredEntityCount As Integer =
            If(_splitForm.RequiresIntersector, 2, 1)

            Dim targetPartEntity As GeoEntity = Nothing
            Dim targetContour As ContourFeature = Nothing
            Dim targetSegmentIndex As Integer = -1

            '--------------------------------------------
            ' Validate selection and model ownership.
            '--------------------------------------------

            For entitySlot As Integer = 1 To requiredEntityCount

                Dim entityDescription As String =
                If(entitySlot = 1, "Target", "Intersector")

                If Not _splitForm.IsSelectedEntityStillValid(
                entitySlot) Then

                    MessageBox.Show(
                    Me,
                    entityDescription &
                    " geometry is no longer valid or has changed." &
                    Environment.NewLine &
                    "Please select the entity again.",
                    "Split",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning)

                    Return

                End If

                Dim partEntity As GeoEntity = Nothing
                Dim manufacturingContour As ContourFeature = Nothing
                Dim segmentIndex As Integer = -1

                If Not _splitForm.TryGetSelectedEntity(
                entitySlot,
                partEntity,
                manufacturingContour,
                segmentIndex) Then

                    Return

                End If

                Dim belongsToCurrentModel As Boolean = False

                If partEntity IsNot Nothing Then

                    belongsToCurrentModel =
                    part.Geometry.Any(
                        Function(entity)
                            Return Object.ReferenceEquals(
                                entity, partEntity)
                        End Function)

                ElseIf manufacturingContour IsNot Nothing Then

                    belongsToCurrentModel =
                    mm.ManufacturingGeometry.Any(
                        Function(feature)
                            Return Object.ReferenceEquals(
                                feature, manufacturingContour)
                        End Function)

                End If

                If Not belongsToCurrentModel Then

                    MessageBox.Show(
                    Me,
                    entityDescription &
                    " geometry no longer belongs to " &
                    "the current production model." &
                    Environment.NewLine &
                    "Please select the entity again.",
                    "Split",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning)

                    Return

                End If

                ' Only the target participates in the
                ' geometry replacement transaction.

                If entitySlot = 1 Then

                    targetPartEntity = partEntity
                    targetContour = manufacturingContour
                    targetSegmentIndex = segmentIndex

                End If

            Next

            '--------------------------------------------
            ' Retrieve the prepared Split solution.
            '--------------------------------------------

            Dim splitSegments As IReadOnlyList(Of IPathSegment) =
            _splitForm.GetSplitSegments()

            If splitSegments Is Nothing OrElse
           splitSegments.Count < 2 Then

                MessageBox.Show(
                Me,
                "A valid Split solution is not available.",
                "Split",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If

            '--------------------------------------------
            ' Execute the model editing transaction.
            '--------------------------------------------

            CheckModelHistoryState()

            If Not modEdit.SplitGeometryWithUndo(
            _modelEditHistory,
            sheet,
            targetPartEntity,
            targetContour,
            targetSegmentIndex,
            splitSegments) Then

                MessageBox.Show(
                Me,
                "Split could not be completed. " &
                "No geometry was changed.",
                "Split",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)

                Return

            End If

            '--------------------------------------------
            ' Synchronize history and refresh the model.
            '--------------------------------------------

            RememberModelHistoryState()

            _splitForm.ResetOperation(resetMethod:=False)

            RefreshAfterModelEdit()

        Catch ex As Exception

            MessageBox.Show(
            Me,
            ex.Message,
            "Split",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        Finally

            UpdateModelHistoryButtons()

        End Try

    End Sub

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

    Private Function TryReturnGraphicPointToRotateControl(
        mouseScreen As Point
    ) As Boolean

        If _rotateForm Is Nothing OrElse
           _rotateForm.IsDisposed Then

            Return False

        End If

        If Not dpModify.Visible OrElse
           Not _rotateForm.Visible Then

            Return False

        End If

        Dim worldPoint As PointD = GetGraphicWorldPoint(mouseScreen)

        If Not _rotateForm.ReceiveGraphicPoint(
            worldPoint.X,
            worldPoint.Y) Then

            Return False

        End If

        pnlPicmodeler.Invalidate()

        Return True

    End Function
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
    ) Handles bbTRansformMirror.ItemClick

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
        HideChainPanels()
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

        Dim worldPoint As PointD = GetGraphicWorldPoint(mouseScreen)

        If Not _mirrorForm.ReceiveGraphicPoint(
            worldPoint.X,
            worldPoint.Y) Then Return False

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
    Private Sub bbModTrimExtend_ItemClick(
    sender As Object,
    e As ItemClickEventArgs
    ) Handles bbModTrimExtend.ItemClick

        If _modelEditHistory.IsBusy Then Return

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
        HideScalePanel()
        HideChainPanels()

        InitializeTrimExtendPanel()

        ' Disable normal selection while preserving
        ' the existing model selection.
        tbSelect_Enable.Checked = False
        _selectionEnabled = False
        _selectionMode = Nothing
        _currentTool = "None"
        _windowSelecting = False
        _selectWindowActive = False
        _activeCreateOperation = ""

        UpdateSelectionIcons()

        _trimExtendForm.ResetOperation()

        dpModify.Text = "Trim / Extend"
        dpModify.Show()

        _trimExtendForm.Show()
        _trimExtendForm.BringToFront()

        pnlPicmodeler.Invalidate()

    End Sub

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
        HideChainPanels()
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

        Dim worldPoint As PointD = GetGraphicWorldPoint(mouseScreen)

        If Not _scaleForm.ReceiveGraphicPoint(
                worldPoint.X,
                worldPoint.Y) Then Return False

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
    Private Sub tbUndo_Undo_Click(sender As Object, e As EventArgs) Handles tbUndo_Undo.Click

        ApplyModelHistory(False)

    End Sub

    Private Sub tbUndo_Redo_Click(sender As Object, e As EventArgs) Handles tbUndo_Redo.Click
        ApplyModelHistory(True)
    End Sub
    Private Sub HandleSetCurrentWorkZoneRequested(zone As WorkZone)

        If zone Is Nothing Then Return

        If CurrentJob Is Nothing Then Return

        If Not CurrentJob.WorkZones.Contains(zone) Then Return

        _currentWorkZone = zone

        UpdateCurrentWorkZoneStatus()

    End Sub
    Private Sub HandleClearCurrentWorkZoneRequested()

        _currentWorkZone = Nothing

        UpdateCurrentWorkZoneStatus()

    End Sub

    Private Sub ValidateCurrentWorkZone()

        If _currentWorkZone IsNot Nothing Then

            Dim sheet As JobSheet = GetCurrentJobSheet()

            If sheet Is Nothing OrElse
            sheet.WorkZones Is Nothing Then

                _currentWorkZone = Nothing

            ElseIf Not sheet.WorkZones.Any(
            Function(zone) Object.ReferenceEquals(
                zone, _currentWorkZone)) Then

                _currentWorkZone = Nothing

            End If

        End If

        UpdateCurrentWorkZoneStatus()

    End Sub




    Private Sub UpdateCurrentWorkZoneStatus()

        If _currentWorkZone Is Nothing Then

            statusWorkZone.Caption = "WorkZone: None"

        Else

            statusWorkZone.Caption =
                $"WorkZone: {_currentWorkZone.Index + 1}"

        End If

    End Sub

    Private Function GetEntityWorkZoneIndex(
        mm As MM3,
        entity As isSelectable) As Integer?

        If mm Is Nothing OrElse
           entity Is Nothing OrElse
           mm.WorkZoneAssignments Is Nothing Then

            Return Nothing

        End If

        Dim assignment As MM3WorkZoneAssignment =
            mm.WorkZoneAssignments.FirstOrDefault(
                Function(a) a IsNot Nothing AndAlso
                            Object.ReferenceEquals(a.Entity, entity))

        If assignment Is Nothing Then
            Return Nothing
        End If

        Return assignment.WorkZoneIndex

    End Function

    Private Sub bbSequenceChain_ItemClick(
    sender As Object,
    e As ItemClickEventArgs
) Handles bbSequenceChain.ItemClick

        If _modelEditHistory.IsBusy Then Return

        If GetCurrentJobSheet() Is Nothing Then Return

        PrepareChainOperationPanels()

        InitializeChainPanel()

        ' Chain requires a new graphical seed selection.

        ResetProductionSelection()

        DisableNormalSelectionForChain()

        _chainForm.ResetOperation()

        dpModify.Text = "Chain"
        dpModify.Show()

        _chainForm.Show()
        _chainForm.BringToFront()

        pnlPicmodeler.Invalidate()

    End Sub


    Private Sub bbSequemceUnchain_ItemClick(
    sender As Object,
    e As ItemClickEventArgs
) Handles bbSequemceUnchain.ItemClick

        If _modelEditHistory.IsBusy Then Return

        If GetCurrentJobSheet() Is Nothing Then Return

        PrepareChainOperationPanels()

        InitializeUnchainPanel()

        '====================================================
        ' IMPORTANT:
        '
        ' Do not clear existing normal selection.
        ' The operator may choose Use Selection.
        '====================================================

        _selectionManager.ClearHover()

        DisableNormalSelectionForChain()

        _unchainForm.ResetOperation()

        dpModify.Text = "Unchain"
        dpModify.Show()

        _unchainForm.Show()
        _unchainForm.BringToFront()

        pnlPicmodeler.Invalidate()

    End Sub

    Private Sub AppendPartGeoProfileNode(
        parentNode As DevExpress.XtraTreeList.Nodes.TreeListNode,
        profile As GeoProfile)

        If parentNode Is Nothing OrElse
           profile Is Nothing Then Return

        Dim profileNode =
            tlEntityList.AppendNode(
                New Object() {"Profile " & profile.ID.ToString()},
                parentNode)

        profileNode.Tag = profile

        If profile.Segments Is Nothing Then Return

        For Each segment As GeoProfileSegment In profile.Segments

            If segment Is Nothing OrElse
               segment.Entity Is Nothing Then Continue For

            Dim entityNode =
                tlEntityList.AppendNode(
                    New Object() {GetGeometryDisplayName(segment.Entity)},
                    profileNode)

            entityNode.Tag = segment.Entity

        Next

    End Sub

    Private Sub AppendManufacturingGeometryNode(
    parentNode As DevExpress.XtraTreeList.Nodes.TreeListNode,
    feature As MachiningFeature)

        If parentNode Is Nothing OrElse
           feature Is Nothing Then Return

        Dim displayName As String = feature.FeatureType.ToString()

        Dim contour As ContourFeature =
            TryCast(feature, ContourFeature)

        If contour IsNot Nothing AndAlso
    contour.Path IsNot Nothing AndAlso
    contour.Path.Segments IsNot Nothing Then

            Dim pathSegments =
        contour.Path.Segments.ToList()

            If pathSegments.Count = 1 Then

                If TypeOf pathSegments(0) Is ToolShapes.LineSegment2D Then

                    displayName = "Line"

                ElseIf TypeOf pathSegments(0) Is ToolShapes.ArcSegment2D Then

                    Dim arc As ToolShapes.ArcSegment2D =
                DirectCast(
                    pathSegments(0),
                    ToolShapes.ArcSegment2D)

                    Dim sweep As Double =
                ToolShapes.Geometry2D.GetDirectedArcSweep(
                    arc.StartAngle,
                    arc.EndAngle,
                    arc.IsClockwise)

                    If sweep >= (2.0R * Math.PI) - 0.000000000001R Then

                        displayName = "Circle"

                    Else

                        displayName = "Arc"

                    End If

                End If

            End If

        End If

        Select Case feature.FeatureType

            Case MachiningFeatureType.LineOfHolesAtAngleNormal

                displayName = "At Angle / Dist Normal"

            Case MachiningFeatureType.LineOfHolesAtAngleParallel

                displayName = "At Angle / Dist Parallel"

            Case MachiningFeatureType.BoltHoleCircle

                displayName = "Bolt Hole Circle"

            Case MachiningFeatureType.GridOfHoles

                displayName = "Grid"

            Case MachiningFeatureType.LineOfHoles

                Dim rowFeature As LineOfHolesFeature =
                    TryCast(feature, LineOfHolesFeature)

                If rowFeature IsNot Nothing Then

                    displayName =
                        If(rowFeature.Direction = HoleRepeatDirection.Y,
                           "Row In Y",
                           "Row In X")

                End If

        End Select

        Dim featureNode =
            AppendManufacturingFeatureNode(
                parentNode,
                displayName,
                feature)

        ' Add manufacturing contour segments.
        If contour IsNot Nothing AndAlso
           contour.Path IsNot Nothing Then

            For Each segment As IPathSegment In contour.Path.Segments

                If segment Is Nothing Then Continue For

                Dim segmentNode =
                    tlEntityList.AppendNode(
                        New Object() {segment.SegmentType.ToString()},
                        featureNode)

                segmentNode.Tag = segment

            Next

        End If

    End Sub

    Private Sub CollectEntityListHoverObjects(
        node As DevExpress.XtraTreeList.Nodes.TreeListNode,
        target As HashSet(Of isSelectable))

        If node Is Nothing OrElse
           target Is Nothing Then Return

        Dim profile As GeoProfile =
            TryCast(node.Tag, GeoProfile)

        If profile IsNot Nothing Then

            If profile.Entities IsNot Nothing Then

                For Each entity As GeoEntity In profile.Entities

                    If entity IsNot Nothing Then
                        target.Add(entity)
                    End If

                Next

            End If

        Else

            Dim entity As isSelectable =
                TryCast(node.Tag, isSelectable)

            If entity IsNot Nothing Then

                target.Add(entity)

                ' Manufacturing features are complete selectable
                ' objects. Do not traverse individual display hits.
                If TypeOf entity Is MachiningFeature Then Return

            End If

        End If

        ' Traverse child nodes regardless of expansion state.
        For Each childNode As DevExpress.XtraTreeList.Nodes.TreeListNode In node.Nodes

            CollectEntityListHoverObjects(
                childNode,
                target)

        Next

    End Sub

    Private Sub tbSelect_AddAllByFilter_Click(sender As Object, e As EventArgs) Handles tbSelect_AddAllByFilter.Click


        '-----------------------------------------
        ' Debug selection state
        '-----------------------------------------
        'Debug.WriteLine("ENTERED tbSelect_AddAllByFilter_Click")

        'Debug.WriteLine(
        '$"ProfileSelectionEnabled={_profileSelectionEnabled}, " &
        '$"SelectionFilter={_selectionFilter}")

        '-----------------------------------------
        ' Select all native geometry by filter
        '-----------------------------------------
        _selectionManager.SelectAllByFilter(
        Nothing,
        CType(_selectionFilter, SelectionFilter),
        _profileSelectionEnabled)

        '-----------------------------------------
        ' Refresh drawing
        '-----------------------------------------
        pnlPicmodeler.Invalidate()
    End Sub

    Private Sub iAbout_ItemClick(sender As Object, e As ItemClickEventArgs) Handles iAbout.ItemClick
        frmAbout.ShowDialog(Me)

    End Sub

    Private Sub tbViewZoomToPart_Click(sender As Object, e As EventArgs) Handles tbViewZoomToPart.Click
        ViewPart()
    End Sub

    Private Sub BarButtonItem24_ItemClick(sender As Object, e As ItemClickEventArgs) Handles BarButtonItem24.ItemClick
        ViewPart()
    End Sub

    Private Sub bbModSplit_ItemClick(sender As Object, e As ItemClickEventArgs) Handles bbModSplit.ItemClick

        If _modelEditHistory.IsBusy Then Return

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
        HideScalePanel()
        HideChainPanels()

        InitializeSplitPanel()

        ' Disable normal selection while preserving
        ' the existing model selection.
        tbSelect_Enable.Checked = False
        _selectionEnabled = False
        _selectionMode = Nothing
        _currentTool = "None"
        _windowSelecting = False
        _selectWindowActive = False
        _activeCreateOperation = ""

        UpdateSelectionIcons()

        _splitForm.ResetOperation()

        dpModify.Text = "Split"
        dpModify.Show()

        _splitForm.Show()
        _splitForm.BringToFront()

        pnlPicmodeler.Invalidate()

    End Sub

    Private Function IsSplitOperationActive() As Boolean

        If _splitForm Is Nothing OrElse
           _splitForm.IsDisposed Then

            Return False

        End If

        If Not _splitForm.Visible Then Return False

        If Not dpModify.Visible Then Return False

        If dpModify.Text <> "Split" Then Return False

        If _selectionEnabled Then Return False

        If _currentTool <> "None" Then Return False

        If _activeCreateOperation <> "" Then Return False

        Return True

    End Function

    Private Function IsFilletOperationActive() As Boolean

        If _filletForm Is Nothing OrElse
        _filletForm.IsDisposed Then

            Return False

        End If

        If Not _filletForm.Visible Then Return False

        If Not dpModify.Visible Then Return False

        If dpModify.Text <> "Fillet" Then Return False

        If _selectionEnabled Then Return False

        If _currentTool <> "None" Then Return False

        If _activeCreateOperation <> "" Then Return False

        Return True

    End Function

    Private Function TryReturnGraphicEntityToFilletControl(
    mouseScreen As Point) As Boolean

        If Not IsFilletOperationActive() Then Return False

        ' Use the actual mouse location, not the snapped point.
        Dim worldPoint As PointF =
        ScreenToWorld(
            mouseScreen,
            myTransform,
            pnlPicmodeler.ClientSize.Height)

        Dim pickPoint As New PointD(
        CDbl(worldPoint.X),
        CDbl(worldPoint.Y))

        Dim scale As Single =
        Math.Max(CSng(myTransform.Scale), 0.0001F)

        Dim tolWorld As Single =
        Math.Max(HitTolerancePx / scale, 0.1F)

        Dim partEntity As GeoEntity = Nothing
        Dim manufacturingContour As ContourFeature = Nothing
        Dim segmentIndex As Integer = -1
        Dim isAmbiguous As Boolean = False

        Dim hit As Boolean =
        _selectionManager.HitTestTrimExtendGeometry(
            worldPoint,
            tolWorld,
            _filletForm.GeometryFilter,
            partEntity,
            manufacturingContour,
            segmentIndex,
            isAmbiguous,
            allowCircles:=False)

        If isAmbiguous Then

            MessageBox.Show(
            Me,
            "Both PartGeo and ManufacturingGeo were detected." &
            vbCrLf &
            "Change the Geometry Filter and select the entity again.",
            "Fillet",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)

            Return True

        End If

        If Not hit Then Return True

        If partEntity IsNot Nothing Then

            _filletForm.SetSelectedPartEntity(
            partEntity,
            pickPoint)

        ElseIf manufacturingContour IsNot Nothing Then

            _filletForm.SetSelectedManufacturingEntity(
            manufacturingContour,
            segmentIndex,
            pickPoint)

        End If

        Return True

    End Function


    Private Function TryReturnGraphicEntityToSplitControl(
    mouseScreen As Point) As Boolean

        If Not IsSplitOperationActive() Then Return False

        ' Handle graphical Near Point coordinate acquisition.
        Dim nearPointParameter As String =
    _splitForm.ActiveNearPointParameter

        If nearPointParameter <> String.Empty Then

            Dim nearPoint As PointD = GetGraphicWorldPoint(mouseScreen)

            _splitForm.SetNearPointFromGraphic(
        nearPoint.X,
        nearPoint.Y)

            Return True

        End If

        Dim entitySlot As Integer =
            _splitForm.ActiveEntitySlot

        If entitySlot <> 1 AndAlso
           entitySlot <> 2 Then

            Return True

        End If

        Dim worldPoint As PointF =
            ScreenToWorld(
                mouseScreen,
                myTransform,
                pnlPicmodeler.ClientSize.Height)

        Dim scale As Single =
            Math.Max(CSng(myTransform.Scale), 0.0001F)

        Dim tolWorld As Single =
            Math.Max(HitTolerancePx / scale, 0.1F)

        Dim partEntity As GeoEntity = Nothing
        Dim manufacturingContour As ContourFeature = Nothing
        Dim segmentIndex As Integer = -1
        Dim isAmbiguous As Boolean = False

        Dim hit As Boolean =
            _selectionManager.HitTestTrimExtendGeometry(
                worldPoint,
                tolWorld,
                _splitForm.GeometryFilter,
                partEntity,
                manufacturingContour,
                segmentIndex,
                isAmbiguous,
                allowCircles:=True)

        If isAmbiguous Then

            MessageBox.Show(
                Me,
                "Both PartGeo and ManufacturingGeo were detected." &
                vbCrLf &
                "Change the Geometry Filter and select the entity again.",
                "Split",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)

            Return True

        End If

        If Not hit Then Return True

        _splitForm.SetSelectedEntity(
            entitySlot,
            partEntity,
            manufacturingContour,
            segmentIndex)

        Return True

    End Function


    Private Sub bbModFillet_ItemClick(
    sender As Object,
    e As ItemClickEventArgs
    ) Handles bbModFillet.ItemClick

        If _modelEditHistory.IsBusy Then Return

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
        HideScalePanel()
        HideTrimExtendPanel()
        HideSplitPanel()
        HideChainPanels()

        dockPanelCreateHole.Hide()

        InitializeFilletPanel()

        ' Clear existing normal selection and hover.
        ResetProductionSelection()

        ' Disable normal selection.
        tbSelect_Enable.Checked = False
        _selectionEnabled = False
        _selectionMode = Nothing

        _currentTool = "None"
        _windowSelecting = False
        _selectWindowActive = False
        _activeCreateOperation = ""

        UpdateSelectionIcons()
        _filletForm.ResetOperation()

        dpModify.Text = "Fillet"
        dpModify.Show()

        _filletForm.Show()
        _filletForm.BringToFront()

        pnlPicmodeler.Invalidate()

    End Sub


    Public Sub InitializeChainPanel()

        If _chainForm IsNot Nothing AndAlso
           Not _chainForm.IsDisposed Then Return

        _chainForm = New frmChain()

        With _chainForm

            .TopLevel = False
            .FormBorderStyle = FormBorderStyle.None
            .Dock = DockStyle.Fill
            .Parent = ControlContainer3

        End With

        AddHandler _chainForm.PreviewChanged,
            AddressOf HandleChainPreviewChanged

        AddHandler _chainForm.AcceptRequested,
            AddressOf HandleChainAcceptRequested

        AddHandler _chainForm.CancelRequested,
            AddressOf HandleChainCancelRequested

    End Sub


    Public Sub InitializeUnchainPanel()

        If _unchainForm IsNot Nothing AndAlso
           Not _unchainForm.IsDisposed Then Return

        _unchainForm = New frmUnChain()

        With _unchainForm

            .TopLevel = False
            .FormBorderStyle = FormBorderStyle.None
            .Dock = DockStyle.Fill
            .Parent = ControlContainer3

        End With

        AddHandler _unchainForm.SelectionChanged,
            AddressOf HandleUnchainSelectionChanged

        AddHandler _unchainForm.AcceptRequested,
            AddressOf HandleUnchainAcceptRequested

        AddHandler _unchainForm.CancelRequested,
            AddressOf HandleUnchainCancelRequested

    End Sub


    Private Function IsChainPanelVisible() As Boolean

        Return _chainForm IsNot Nothing AndAlso
               Not _chainForm.IsDisposed AndAlso
               _chainForm.Visible AndAlso
               dpModify.Visible AndAlso
               dpModify.Text = "Chain"

    End Function


    Private Function IsUnchainPanelVisible() As Boolean

        Return _unchainForm IsNot Nothing AndAlso
               Not _unchainForm.IsDisposed AndAlso
               _unchainForm.Visible AndAlso
               dpModify.Visible AndAlso
               dpModify.Text = "Unchain"

    End Function


    Private Function IsChainOperationActive() As Boolean

        Return IsChainPanelVisible() AndAlso
               Not _selectionEnabled AndAlso
               _currentTool = "None" AndAlso
               _activeCreateOperation = ""

    End Function


    Private Function IsUnchainOperationActive() As Boolean

        Return IsUnchainPanelVisible() AndAlso
               Not _selectionEnabled AndAlso
               _currentTool = "None" AndAlso
               _activeCreateOperation = ""

    End Function


    Private Sub HideChainPanels()

        Dim wasActive As Boolean =
            IsChainPanelVisible() OrElse
            IsUnchainPanelVisible()

        If _chainForm IsNot Nothing AndAlso
           Not _chainForm.IsDisposed Then

            _chainForm.Hide()

            _chainForm.ResetOperation()

        End If

        If _unchainForm IsNot Nothing AndAlso
           Not _unchainForm.IsDisposed Then

            _unchainForm.Hide()

            _unchainForm.ResetOperation()

        End If

        If wasActive Then

            dpModify.Hide()

            pnlPicmodeler.Invalidate()

        End If

    End Sub


    Private Sub PrepareChainOperationPanels()

        HideChainPanels()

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
        HideScalePanel()
        HideTrimExtendPanel()
        HideSplitPanel()

        CloseFilletOperation()

        dockPanelCreateHole.Hide()

    End Sub


    Private Sub DisableNormalSelectionForChain()

        tbSelect_Enable.Checked = False

        _selectionEnabled = False
        _selectionMode = Nothing

        _currentTool = "None"

        _windowSelecting = False
        _selectWindowActive = False

        _activeCreateOperation = ""

        UpdateSelectionIcons()

    End Sub


    Private Function TryPrepareCurrentChain(
    ByRef preparedPartProfile As GeoProfile,
    ByRef preparedManufacturingPath As Path2D,
    ByRef isLogicallyClosed As Boolean
) As Boolean

        preparedPartProfile = Nothing
        preparedManufacturingPath = Nothing
        isLogicallyClosed = False

        If _modelEditHistory.IsBusy Then Return False

        If Not IsChainOperationActive() Then Return False

        If Not _chainForm.HasSelectedEntity Then Return False

        Dim gapTolerance As Double

        If Not _chainForm.TryGetGapTolerance(
            gapTolerance) Then

            Return False

        End If

        Dim sheet As JobSheet =
            GetCurrentJobSheet()

        If sheet Is Nothing Then Return False

        '====================================================
        ' PartGeo.
        '====================================================

        If _chainForm.SeedPartEntity IsNot Nothing Then

            Dim affectedProfile As GeoProfile = Nothing

            If Not modEdit.TryPreparePartGeoChain(
                sheet,
                _chainForm.SeedPartEntity,
                gapTolerance,
                preparedPartProfile,
                affectedProfile) Then

                Return False

            End If

            If preparedPartProfile Is Nothing Then Return False

            isLogicallyClosed =
                preparedPartProfile.IsClosed

            Return True

        End If

        '====================================================
        ' ManufacturingGeo.
        '====================================================

        If _chainForm.SeedManufacturingContour IsNot Nothing Then

            If Not _chainForm.IsSelectedManufacturingPathValid Then
                Return False
            End If

            Dim absorbedContours As List(Of ContourFeature) =
                Nothing

            Dim releasedSegments As List(Of IPathSegment) =
                Nothing

            Return modEdit.TryPrepareManufacturingGeoChain(
                sheet,
                _chainForm.SeedManufacturingContour,
                _chainForm.SeedSegmentIndex,
                gapTolerance,
                preparedManufacturingPath,
                absorbedContours,
                releasedSegments,
                isLogicallyClosed)

        End If

        Return False

    End Function


    Private Sub HandleChainPreviewChanged(
        sender As Object,
        e As EventArgs
    )

        If sender IsNot _chainForm Then Return

        If Not IsChainOperationActive() Then Return

        Dim preparedPartProfile As GeoProfile = Nothing

        Dim preparedManufacturingPath As Path2D = Nothing

        Dim isLogicallyClosed As Boolean

        Dim valid As Boolean =
            TryPrepareCurrentChain(
                preparedPartProfile,
                preparedManufacturingPath,
                isLogicallyClosed)

        Dim entityCount As Integer = 0

        If valid Then

            If preparedPartProfile IsNot Nothing Then

                entityCount =
                    preparedPartProfile.Segments.Count

            ElseIf preparedManufacturingPath IsNot Nothing Then

                entityCount =
                    preparedManufacturingPath.Segments.Count()

            End If

        End If

        _chainForm.SetPreviewResult(
            valid,
            entityCount,
            isLogicallyClosed)

        pnlPicmodeler.Invalidate()

    End Sub


    Private Function TryGetCurrentUnchainTargets(
    ByRef partProfiles As List(Of GeoProfile),
    ByRef manufacturingContours As List(Of ContourFeature)
) As Boolean

        partProfiles = New List(Of GeoProfile)

        manufacturingContours =
            New List(Of ContourFeature)

        If Not IsUnchainOperationActive() Then Return False

        Dim sheet As JobSheet =
            GetCurrentJobSheet()

        If sheet Is Nothing OrElse
           sheet.Parts Is Nothing OrElse
           sheet.Parts.Count <> 1 OrElse
           sheet.Parts(0) Is Nothing OrElse
           sheet.ManufacturingModel Is Nothing Then

            Return False

        End If

        Dim part As Part =
            sheet.Parts(0)

        Dim mm As MM3 =
            sheet.ManufacturingModel

        If part.GeoProfiles Is Nothing OrElse
           mm.ManufacturingGeometry Is Nothing Then

            Return False

        End If

        '====================================================
        ' Single graphical selection.
        '====================================================

        If Not _unchainForm.UseSelection Then

            If _unchainForm.SelectedPartProfile IsNot Nothing Then

                partProfiles.Add(
                    _unchainForm.SelectedPartProfile)

            ElseIf _unchainForm.SelectedManufacturingContour _
                IsNot Nothing Then

                manufacturingContours.Add(
                    _unchainForm.SelectedManufacturingContour)

            End If

            Return partProfiles.Count > 0 OrElse
                   manufacturingContours.Count > 0

        End If

        '====================================================
        ' Use existing PartGeo selection.
        '====================================================

        For Each profile As GeoProfile In part.GeoProfiles

            If profile Is Nothing OrElse
               profile.Segments Is Nothing OrElse
               profile.Segments.Count < 2 Then

                Continue For

            End If

            Dim selected As Boolean =
                profile.IsSelected

            If Not selected AndAlso
               profile.Entities IsNot Nothing Then

                selected =
                    profile.Entities.Any(
                        Function(entity)
                            Return entity IsNot Nothing AndAlso
                                   entity.IsSelected
                        End Function)

            End If

            If selected Then

                partProfiles.Add(profile)

            End If

        Next

        '====================================================
        ' Use existing ManufacturingGeo selection.
        '====================================================

        For Each contour As ContourFeature In
            mm.ManufacturingGeometry.OfType(Of ContourFeature)()

            If Not contour.IsSelected Then Continue For

            If contour.Path Is Nothing OrElse
               contour.Path.Segments Is Nothing OrElse
               contour.Path.Segments.Count() < 2 Then

                Continue For

            End If

            manufacturingContours.Add(contour)

        Next

        Return partProfiles.Count > 0 OrElse
               manufacturingContours.Count > 0

    End Function


    Private Sub HandleUnchainSelectionChanged(
        sender As Object,
        e As EventArgs
    )

        If sender IsNot _unchainForm Then Return

        If Not IsUnchainOperationActive() Then Return

        Dim partProfiles As List(Of GeoProfile) = Nothing

        Dim manufacturingContours As List(Of ContourFeature) =
            Nothing

        Dim hasTargets As Boolean =
            TryGetCurrentUnchainTargets(
                partProfiles,
                manufacturingContours)

        Dim valid As Boolean = False

        If hasTargets Then

            valid =
                modEdit.CanUnchainGeometry(
                    GetCurrentJobSheet(),
                    partProfiles,
                    manufacturingContours)

        End If

        If _unchainForm.UseSelection Then

            _unchainForm.SetSelectionStatus(
                partProfiles.Count,
                manufacturingContours.Count,
                valid)

        Else

            _unchainForm.SetAcceptAvailable(valid)

        End If

        pnlPicmodeler.Invalidate()

    End Sub

    Private Function TryReturnGraphicEntityToChainControl(
    mouseScreen As Point
) As Boolean

        Dim chainActive As Boolean =
            IsChainOperationActive()

        Dim unchainActive As Boolean =
            IsUnchainOperationActive()

        If Not chainActive AndAlso
           Not unchainActive Then

            Return False

        End If

        ' When Use Selection is enabled, consume graphical
        ' clicks without replacing the existing selection.

        If unchainActive AndAlso
           _unchainForm.UseSelection Then

            Return True

        End If

        Dim worldPoint As PointF =
            ScreenToWorld(
                mouseScreen,
                myTransform,
                pnlPicmodeler.ClientSize.Height)

        Dim scale As Single =
            Math.Max(CSng(myTransform.Scale), 0.0001F)

        Dim tolWorld As Single =
            Math.Max(HitTolerancePx / scale, 0.1F)

        Dim partEntity As GeoEntity = Nothing

        Dim manufacturingContour As ContourFeature =
            Nothing

        Dim segmentIndex As Integer = -1

        Dim isAmbiguous As Boolean = False

        Dim hit As Boolean =
            _selectionManager.HitTestTrimExtendGeometry(
                worldPoint,
                tolWorld,
                TrimExtendGeometryFilter.AllGeometry,
                partEntity,
                manufacturingContour,
                segmentIndex,
                isAmbiguous,
                allowCircles:=False)

        If isAmbiguous Then

            MessageBox.Show(
                Me,
                "Both PartGeo and ManufacturingGeo were detected." &
                vbCrLf &
                "Please select an unambiguous entity.",
                If(chainActive, "Chain", "Unchain"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)

            Return True

        End If

        If Not hit Then Return True

        '====================================================
        ' Chain seed selection.
        '====================================================

        If chainActive Then

            If partEntity IsNot Nothing Then

                _chainForm.SetSelectedPartEntity(
                    partEntity)

            ElseIf manufacturingContour IsNot Nothing Then

                _chainForm.SetSelectedManufacturingEntity(
                    manufacturingContour,
                    segmentIndex)

            End If

            Return True

        End If

        '====================================================
        ' Unchain profile selection.
        '====================================================

        If partEntity IsNot Nothing Then

            Dim sheet As JobSheet =
                GetCurrentJobSheet()

            If sheet Is Nothing OrElse
               sheet.Parts Is Nothing OrElse
               sheet.Parts.Count <> 1 Then

                Return True

            End If

            Dim part As Part =
                sheet.Parts(0)

            If part Is Nothing OrElse
               part.GeoProfiles Is Nothing Then

                Return True

            End If

            Dim matchingProfiles As New List(Of GeoProfile)

            For Each profile As GeoProfile In part.GeoProfiles

                If profile Is Nothing OrElse
                   profile.Entities Is Nothing OrElse
                   profile.Segments Is Nothing OrElse
                   profile.Segments.Count < 2 Then

                    Continue For

                End If

                If profile.Entities.Any(
                    Function(entity)
                        Return Object.ReferenceEquals(
                            entity, partEntity)
                    End Function) Then

                    matchingProfiles.Add(profile)

                End If

            Next

            If matchingProfiles.Count = 1 Then

                _unchainForm.SetSelectedPartProfile(
                    matchingProfiles(0))

            Else

                _unchainForm.ResetEntitySelection()

            End If

        ElseIf manufacturingContour IsNot Nothing Then

            If manufacturingContour.Path Is Nothing OrElse
               manufacturingContour.Path.Segments Is Nothing OrElse
               manufacturingContour.Path.Segments.Count() < 2 Then

                _unchainForm.ResetEntitySelection()

                Return True

            End If

            _unchainForm.SetSelectedManufacturingContour(
                manufacturingContour)

        End If

        Return True

    End Function

    Private Sub DrawChainUnchainPreview(
    g As Graphics
)

        '====================================================
        ' Chain preview.
        '====================================================

        If IsChainOperationActive() Then

            If Not _chainForm.ShowPreview Then Return

            Dim preparedPartProfile As GeoProfile = Nothing

            Dim preparedManufacturingPath As Path2D =
                Nothing

            Dim isLogicallyClosed As Boolean

            If Not TryPrepareCurrentChain(
                preparedPartProfile,
                preparedManufacturingPath,
                isLogicallyClosed) Then

                Return

            End If

            Using previewPen As New Pen(Color.White, 2.0F)

                If preparedPartProfile IsNot Nothing Then

                    For Each segment As GeoProfileSegment In
                        preparedPartProfile.Segments

                        DrawFilletSelectedPartGeometry(
                            g,
                            segment.Entity,
                            previewPen)

                    Next

                ElseIf preparedManufacturingPath IsNot Nothing Then

                    For Each segment As IPathSegment In
                        preparedManufacturingPath.Segments

                        DrawPreparedFilletSegment(
                            g,
                            segment,
                            previewPen)

                    Next

                End If

            End Using

            Return

        End If

        '====================================================
        ' Unchain single-profile highlighting.
        '
        ' Use Selection retains the normal existing
        ' selection highlighting.
        '====================================================

        If Not IsUnchainOperationActive() Then Return

        If _unchainForm.UseSelection Then Return

        Dim partProfiles As List(Of GeoProfile) = Nothing

        Dim manufacturingContours As List(Of ContourFeature) =
            Nothing

        If Not TryGetCurrentUnchainTargets(
            partProfiles,
            manufacturingContours) Then

            Return

        End If

        If Not modEdit.CanUnchainGeometry(
            GetCurrentJobSheet(),
            partProfiles,
            manufacturingContours) Then

            Return

        End If

        Using highlightPen As New Pen(Color.White, 2.0F)

            For Each profile As GeoProfile In partProfiles

                For Each segment As GeoProfileSegment In
                    profile.Segments

                    DrawFilletSelectedPartGeometry(
                        g,
                        segment.Entity,
                        highlightPen)

                Next

            Next

            For Each contour As ContourFeature In manufacturingContours

                For Each segment As IPathSegment In
                    contour.Path.Segments

                    DrawPreparedFilletSegment(
                        g,
                        segment,
                        highlightPen)

                Next

            Next

        End Using

    End Sub

    Private Sub HandleChainAcceptRequested(
    sender As Object,
    e As EventArgs
)

        If sender IsNot _chainForm Then Return

        If _modelEditHistory.IsBusy Then Return

        If Not IsChainOperationActive() Then Return

        Try

            '================================================
            ' Revalidate the proposed Chain.
            '================================================

            Dim preparedPartProfile As GeoProfile = Nothing

            Dim preparedManufacturingPath As Path2D =
                Nothing

            Dim isLogicallyClosed As Boolean

            If Not TryPrepareCurrentChain(
                preparedPartProfile,
                preparedManufacturingPath,
                isLogicallyClosed) Then

                HandleChainPreviewChanged(
                    _chainForm,
                    EventArgs.Empty)

                MessageBox.Show(
                    Me,
                    "The selected Chain is no longer valid.",
                    "Chain",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information)

                Return

            End If

            Dim gapTolerance As Double

            If Not _chainForm.TryGetGapTolerance(
                gapTolerance) Then

                Return

            End If

            Dim sheet As JobSheet =
                GetCurrentJobSheet()

            If sheet Is Nothing Then Return

            CheckModelHistoryState()

            Dim committed As Boolean = False

            '================================================
            ' PartGeo transaction.
            '================================================

            If _chainForm.SeedPartEntity IsNot Nothing Then

                committed =
                    modEdit.ChainPartGeoWithUndo(
                        _modelEditHistory,
                        sheet,
                        _chainForm.SeedPartEntity,
                        gapTolerance)

                '================================================
                ' ManufacturingGeo transaction.
                '================================================

            ElseIf _chainForm.SeedManufacturingContour _
                IsNot Nothing Then

                committed =
                    modEdit.ChainManufacturingGeoWithUndo(
                        _modelEditHistory,
                        sheet,
                        _chainForm.SeedManufacturingContour,
                        _chainForm.SeedSegmentIndex,
                        gapTolerance)

            End If

            If Not committed Then

                _chainForm.SetPreviewResult(
                    False, 0, False)

                pnlPicmodeler.Invalidate()

                MessageBox.Show(
                    Me,
                    "Chain could not be completed." &
                    vbCrLf &
                    "No geometry was changed.",
                    "Chain",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information)

                Return

            End If

            '================================================
            ' Keep the Chain panel open for another operation.
            ' Preserve the entered Gap Tolerance.
            '================================================

            RememberModelHistoryState()

            _chainForm.ResetEntitySelection()

            RefreshAfterModelEdit()

        Catch ex As Exception

            MessageBox.Show(
                Me,
                ex.Message,
                "Chain",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)

        Finally

            UpdateModelHistoryButtons()

        End Try

    End Sub


    Private Sub HandleChainCancelRequested(
        sender As Object,
        e As EventArgs
    )

        If sender IsNot _chainForm Then Return

        HideChainPanels()

    End Sub

    Private Sub HandleUnchainAcceptRequested(
    sender As Object,
    e As EventArgs
)

        If sender IsNot _unchainForm Then Return

        If _modelEditHistory.IsBusy Then Return

        If Not IsUnchainOperationActive() Then Return

        Try

            Dim partProfiles As List(Of GeoProfile) =
                Nothing

            Dim manufacturingContours As List(Of ContourFeature) =
                Nothing

            If Not TryGetCurrentUnchainTargets(
                partProfiles,
                manufacturingContours) Then

                HandleUnchainSelectionChanged(
                    _unchainForm,
                    EventArgs.Empty)

                Return

            End If

            Dim sheet As JobSheet =
                GetCurrentJobSheet()

            If sheet Is Nothing Then Return

            If Not modEdit.CanUnchainGeometry(
                sheet,
                partProfiles,
                manufacturingContours) Then

                _unchainForm.SetAcceptAvailable(False)

                pnlPicmodeler.Invalidate()

                MessageBox.Show(
                    Me,
                    "The selected Unchain is no longer valid.",
                    "Unchain",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information)

                Return

            End If

            CheckModelHistoryState()

            Dim committed As Boolean =
                modEdit.UnchainGeometryWithUndo(
                    _modelEditHistory,
                    sheet,
                    partProfiles,
                    manufacturingContours)

            If Not committed Then

                _unchainForm.SetAcceptAvailable(False)

                pnlPicmodeler.Invalidate()

                MessageBox.Show(
                    Me,
                    "Unchain could not be completed." &
                    vbCrLf &
                    "No geometry was changed.",
                    "Unchain",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information)

                Return

            End If

            RememberModelHistoryState()

            ResetProductionSelection()

            _unchainForm.ResetOperation()

            RefreshAfterModelEdit()

            UpdateSelectionIcons()

        Catch ex As Exception

            MessageBox.Show(
                Me,
                ex.Message,
                "Unchain",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)

        Finally

            UpdateModelHistoryButtons()

        End Try

    End Sub


    Private Sub HandleUnchainCancelRequested(
        sender As Object,
        e As EventArgs
    )

        If sender IsNot _unchainForm Then Return

        ' Do not clear the operator's original selection.

        HideChainPanels()

    End Sub

    Private Sub RefreshChainUnchainPanels()

        If IsChainOperationActive() Then

            HandleChainPreviewChanged(
                _chainForm,
                EventArgs.Empty)

        ElseIf IsUnchainOperationActive() Then

            HandleUnchainSelectionChanged(
                _unchainForm,
                EventArgs.Empty)

        End If

    End Sub


End Class



