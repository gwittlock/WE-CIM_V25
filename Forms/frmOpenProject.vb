
Imports DevExpress.XtraEditors.Controls
Imports DevExpress.XtraTreeList
Imports DevExpress.XtraTreeList.Nodes
Imports FabV25_WIN8.WE_ENG_V25_0.Core.State
Imports FabV25_WIN8.WE_ENG_V25_0.Core.Models
Imports FabV25_WIN8.Material
Imports FabV25_WIN8.AppData
Imports System.IO
Imports IxMilia.Dxf
Imports FabV25_WIN8.MateriaWrapper
Imports FabV25_WIN8.WE_ENG_V25_0.Core.Helpers
Imports FabV25_WIN8.MaterialWrapper
Imports FabV25_WIN8.MachineDefinition
'========================================================
' frmOpenProject.vb
' Fully rewritten version using frmMain global JSON collections
' Handles DXF project opening with machine, tool, material, layer selection
'========================================================

Public Class frmOpenProject
    ' ----------------------------
    ' Private Fields
    ' ----------------------------

    Private CFG_ROOT_NODE As TreeListNode
    Private CFG_MATERIAL_ROOT_NODE As TreeListNode
    Private CFG_MATERIAL_CATEGORY_NODE As TreeListNode
    Private CFG_MATERIAL_NODE As TreeListNode
    Private Const TAG_MATERIAL_ROOT_NODE = -200
    Private Const TAG_MATERIAL_CATEGORY_NODE = -201
    Private Const TAG_MATERIAL_NODE = -202
    Dim sUsage As String


    Private _selectedDxfPath As String

    Private _machines As List(Of Machine)
    Private _toolSetups As List(Of ToolSetup)
    Private _layerSetups As List(Of layersetup)
    Private _materialTypes As List(Of MaterialType)
    Private _materialSheets As List(Of MaterialSheet)


    Public CustomerName As String
    Public OrderPO As String
    Public DueDate As DateTime
    Public _material As Material

    Private sMyToolSetup As String
    Private sMyLayerSetup As String
    Private sMyMaterial As String
    Private sMyMachine As String
    Private nMyToolSetupID As Integer
    Private nMyLayerSetupID As Integer
    Private nMyMaterialID As Integer
    Private nMyMachineID As Integer

    ' Holds the imported DXF entities, classified by directive
    Private _importedEntities As List(Of ImportedEntity)

    Private _loadingDefaults As Boolean = False
    Private _pendingMachineID As Integer = 0

    Public ReadOnly Property AcceptedMaterial As MaterialSheet
        Get
            Return MatListTree1.SelectedMaterial
        End Get
    End Property

    Public ReadOnly Property AcceptedToolSetup As ToolSetup
        Get
            Return _toolSetups.FirstOrDefault(
            Function(ts) ts.ID = _pendingToolSetupID AndAlso
                         ts.MachineID = _pendingMachineID)
        End Get
    End Property

    Public ReadOnly Property AcceptedMaterialTypeID As Integer
        Get
            If MatListTree1.SelectedMaterial Is Nothing Then
                Return 0
            End If

            Return MatListTree1.SelectedMaterial.TypeID
        End Get
    End Property


    Public ReadOnly Property AcceptedLayerSetup As AppData.layersetup
        Get
            Return _layerSetups.FirstOrDefault(
            Function(ls) ls.ID = _pendingLayerSetupID AndAlso
                         ls.MachineID = _pendingMachineID)
        End Get
    End Property

    Public ReadOnly Property AcceptedMachineID As Integer
        Get
            Return _pendingMachineID
        End Get
    End Property
    Private _pendingToolSetupID As Integer = 0

    Public ReadOnly Property AcceptedToolSetupID As Integer
        Get
            Return _pendingToolSetupID
        End Get
    End Property

    Private _pendingLayerSetupID As Integer = 0
    Public ReadOnly Property AcceptedLayerSetupID As Integer
        Get
            Return _pendingLayerSetupID
        End Get
    End Property

    Public ReadOnly Property AcceptedMaterialID As Integer
        Get
            Return MatListTree1.SelectedMaterialID
        End Get
    End Property

    ' Stores the currently loaded DXF file path
    Private _currentDxfPath As String

    ' Material picker control
    Private matPicker As MaterialPickerTree
    'Dim importer As IDxfImporter = New DxfImporter_IxMilia()



    ' ----------------------------
    ' Constructor
    ' ----------------------------
    Public Sub New(selectedDxfPath As String)
        InitializeComponent()
        _selectedDxfPath = selectedDxfPath
    End Sub

    ' ----------------------------
    ' Form Load
    ' ----------------------------
    Private Sub frmOpenProject_Load(sender As Object, e As EventArgs) Handles MyBase.Load


        _loadingDefaults = True

        sMyToolSetup = RegGetString("Global", "ToolSetup", "PunchDemo6")
        sMyLayerSetup = RegGetString("Global", "LayerSetup", "DXFDemo")
        sMyMaterial = RegGetString("Global", "Material", "ALUM .250 X 96 X 48")
        sMyMachine = RegGetString("Global", "Machine", "Amada Pega")

        nMyToolSetupID = RegGetInt("Global", "ToolSetupID", 55)
        nMyLayerSetupID = RegGetInt("Global", "LayerSetupID", 0)
        nMyMaterialID = RegGetInt("Global", "MaterialID", 5)
        nMyMachineID = RegGetInt("Global", "MachineID", 2)



        ' Load all JSON data
        _machines = AppData.Machines
        _toolSetups = AppData.ToolSetups
        _layerSetups = AppData.LayerSetups

        _materialTypes = AppData.MaterialTypes
        _materialSheets = AppData.MaterialSheets

        ' Initialize ComboBoxes
        InitMachineCombo()
        'InitLayerSetupCombo()

        ' Initialize Material Picker
        'matPicker = New MaterialPickerTree With {
        '    .Location = cboMaterial.Location,
        '    .Size = cboMaterial.Size
        '}
        ' Me.Controls.Add(matPicker)
        cboMaterial.Visible = False ' hide old combo
        ' matPicker.LoadMaterials(_materialTypes, _materialSheets)

        ' Set optional fields defaults
        dtDueDate.EditValue = DateTime.Now


        MatListTree1.LoadMaterials(
            AppData.MaterialTypes,
            AppData.MaterialSheets
        )



        ' Restore selections safely by ID
        'RestoreComboSelection(cboMachine, nMyMachineID)
        'RestoreComboSelection(cboToolSetup, nMyToolSetupID)
        ' RestoreComboSelection(cboMaterial, nMyMaterialID)
        ' RestoreComboSelection(cboLayerSetup, nMyLayerSetupID)

        _loadingDefaults = False
    End Sub

    Private Sub RestoreComboSelection(combo As DevExpress.XtraEditors.ComboBoxEdit, id As Integer)

        If id <= 0 Then Return

        For Each item In combo.Properties.Items
            Dim data = TryCast(item, myItemData)
            If data IsNot Nothing AndAlso data.ItemData = id Then
                'Combo.EditValue = data.ItemData
                combo.SelectedItem = item
                Return
            End If
        Next

    End Sub
    ' ----------------------------
    ' Initialize Machine ComboBox
    ' ----------------------------
    Private Sub InitMachineCombo()
        Dim ni As Integer
        Dim selectedMachine As myItemData = Nothing

        cboMachine.Properties.Items.Clear()

        ' Add None
        cboMachine.Properties.Items.Add(New myItemData("None", 0))

        For Each m In _machines
            Dim item As New myItemData(m.Description, m.ID)
            cboMachine.Properties.Items.Add(item)

            If m.ID = nMyMachineID Then
                selectedMachine = item   ' ← remember the exact instance we just added
            End If
        Next

        cboMachine.EditValue = selectedMachine

    End Sub

    ' ----------------------------
    ' Initialize Machine ComboBox
    ' ----------------------------
    Private Sub InitMaterialCombo()
        Dim ni As Integer
        Dim selectedMaterial As myItemData = Nothing

        'cboMachine.Properties.Items.Clear()

        ' Add None
        'cboMachine.Properties.Items.Add(New myItemData("None", 0))

        For Each m In _materialSheets
            Dim item As New myItemData(m.Description, m.ID)
            ' cbmaterial.Properties.Items.Add(item)

            If m.ID = nMyMaterialID Then
                selectedMaterial = item   ' ← remember the exact instance we just added
            End If
        Next

        cboMaterial.EditValue = selectedMaterial

    End Sub
    ' ----------------------------
    ' Initialize LayerSetup ComboBox
    ' ----------------------------
    Private Sub InitLayerSetupCombo()
        cboLayerSetup.Properties.Items.Clear()

        ' Add None
        cboLayerSetup.Properties.Items.Add(New myItemData("None", 0))

        For Each ls In _layerSetups
            cboLayerSetup.Properties.Items.Add(New myItemData(ls.Description, ls.ID))
        Next

        'cboLayerSetup.SelectedIndex = 0
    End Sub

    Private Sub cboMachine_EditValueChanged(sender As Object, e As EventArgs) Handles cboMachine.EditValueChanged


        Dim selectedItem = TryCast(cboMachine.SelectedItem, myItemData)

        _pendingMachineID = If(selectedItem IsNot Nothing,
                           selectedItem.ItemData, 0)

        cboToolSetup.Properties.Items.Clear()

        Dim noneItem As New myItemData("None", 0)
        cboToolSetup.Properties.Items.Add(noneItem)

        Dim selectedToolSetup As myItemData = noneItem

        If _pendingMachineID > 0 Then

            Dim setups = _toolSetups.Where(
            Function(ts) ts.MachineID = _pendingMachineID)

            For Each ts In setups

                Dim item As New myItemData(ts.Description, ts.ID)
                cboToolSetup.Properties.Items.Add(item)

                If ts.ID = nMyToolSetupID Then
                    selectedToolSetup = item
                End If

            Next

        End If

        cboToolSetup.EditValue = selectedToolSetup

        LoadLayerSetupsForMachine(_pendingMachineID)


    End Sub

    Private Sub cboToolSetup_EditValueChanged(
    sender As Object,
    e As EventArgs) Handles cboToolSetup.EditValueChanged

        _pendingToolSetupID = 0

        Dim selectedItem = TryCast(cboToolSetup.SelectedItem, myItemData)

        If selectedItem Is Nothing Then Return
        If selectedItem.ItemData <= 0 Then Return
        If _pendingMachineID <= 0 Then Return

        Dim selectedSetup = _toolSetups.FirstOrDefault(
        Function(ts) ts.ID = selectedItem.ItemData AndAlso
                     ts.MachineID = _pendingMachineID)

        If selectedSetup Is Nothing Then Return

        _pendingToolSetupID = selectedSetup.ID

    End Sub
    Private Sub cboLayerSetup_EditValueChanged(
    sender As Object,
    e As EventArgs) Handles cboLayerSetup.EditValueChanged

        _pendingLayerSetupID = 0

        Dim selectedItem = TryCast(cboLayerSetup.SelectedItem, myItemData)

        If selectedItem Is Nothing Then Return
        If selectedItem.ItemData <= 0 Then Return
        If _pendingMachineID <= 0 Then Return

        Dim selectedSetup = _layerSetups.FirstOrDefault(
        Function(ls) ls.ID = selectedItem.ItemData AndAlso
                     ls.MachineID = _pendingMachineID)

        If selectedSetup Is Nothing Then Return

        _pendingLayerSetupID = selectedSetup.ID

    End Sub
    Private Sub cmdOK_Click(
    sender As Object,
    e As EventArgs) Handles cmdOK.Click

        Me.DialogResult = DialogResult.None

        Try

            ' Validate Machine
            Dim selectedMachine = _machines.FirstOrDefault(
            Function(m) m.ID = _pendingMachineID)

            If _pendingMachineID <= 0 OrElse
           selectedMachine Is Nothing Then

                MessageBox.Show("Please select a machine.",
                            "Validation",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning)
                Return

            End If



            ' Validate Tool Setup
            Dim selectedToolSetup = _toolSetups.FirstOrDefault(
            Function(ts) ts.ID = _pendingToolSetupID AndAlso
                         ts.MachineID = _pendingMachineID)

            If _pendingToolSetupID <= 0 OrElse
           selectedToolSetup Is Nothing Then

                MessageBox.Show("Please select a valid tool setup.",
                            "Validation",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning)
                Return

            End If

            ' Validate Material
            Dim selectedMaterialID As Integer =
            MatListTree1.SelectedMaterialID

            If selectedMaterialID <= 0 OrElse
           MatListTree1.SelectedMaterial Is Nothing Then

                MessageBox.Show("Please select a material.",
                            "Validation",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning)
                Return

            End If

            ' Validate Layer Setup
            Dim selectedLayerSetup = _layerSetups.FirstOrDefault(
            Function(ls) ls.ID = _pendingLayerSetupID AndAlso
                         ls.MachineID = _pendingMachineID)

            If _pendingLayerSetupID <= 0 OrElse
           selectedLayerSetup Is Nothing Then

                MessageBox.Show("Please select a valid layer setup.",
                            "Validation",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning)
                Return

            End If

            ' Validate Material Dimensions
            Dim selectedWidth =
            GetMaterialWidth(MaterialSheets, selectedMaterialID)

            Dim selectedLength =
            GetMaterialLength(MaterialSheets, selectedMaterialID)

            If selectedWidth <= 0 OrElse selectedLength <= 0 Then

                MessageBox.Show("Invalid material dimensions.",
                            "Validation",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning)
                Return

            End If

            ' Save optional fields
            CustomerName = txtCustomer.Text
            OrderPO = txtOrderPO.Text
            DueDate = dtDueDate.EditValue

            ' Save optional fields
            CustomerName = txtCustomer.Text
            OrderPO = txtOrderPO.Text
            DueDate = dtDueDate.EditValue

            ' Accept and close dialog
            Me.DialogResult = DialogResult.OK
            Me.Close()

        Catch ex As Exception

            Me.DialogResult = DialogResult.None

            MessageBox.Show("frmOpenProject cmdOK_Click: " &
                        ex.Message)

        End Try

    End Sub

    Private Sub cmdCancel_Click(sender As Object, e As EventArgs) Handles cmdCancel.Click
        Me.DialogResult = DialogResult.Cancel
        Me.Close()
    End Sub


    Private Sub LoadLayerSetupsForMachine(machineID As Integer)

        cboLayerSetup.Properties.Items.Clear()

        Dim filteredSetups = _layerSetups.
        Where(Function(l) l.MachineID = machineID).
        ToList()

        ' Add default "None" item
        cboLayerSetup.Properties.Items.Add(
        New myItemData("None", 0))

        Dim selectedLayerSetup As myItemData = Nothing

        For Each ls In filteredSetups

            Dim item As New myItemData(
            ls.Description,
            ls.ID)

            cboLayerSetup.Properties.Items.Add(item)

            If ls.ID = nMyLayerSetupID Then
                selectedLayerSetup = item
            End If

        Next

        ' Restore the saved Layer Setup if it belongs to this machine.
        ' Otherwise leave the selection at None.
        If selectedLayerSetup IsNot Nothing Then
            cboLayerSetup.EditValue = selectedLayerSetup
        Else
            cboLayerSetup.SelectedIndex = 0
        End If

    End Sub

    Private Sub cmdOK_DragDrop(sender As Object, e As DragEventArgs) Handles cmdOK.DragDrop

    End Sub

    Private Sub frmOpenProject_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        MatListTree1.SelectMaterialByID(nMyMaterialID)
    End Sub

    Private Sub popupContainerEdit1_EditValueChanged(sender As Object, e As EventArgs) Handles popupContainerEdit1.EditValueChanged
        Dim sPieces() As String
        Try


            If (popupContainerEdit1.Tag IsNot Nothing) Then
                sPieces = Split(popupContainerEdit1.Tag, ",")

                Dim materialID As Long

                'MsgBox("The material ID is < " & e.ToString)

                materialID = (sPieces(1))

                tebMaterialLength.Text = GetMaterialLength(MaterialSheets, _SelectedMaterialID)
                tebMaterialWidth.Text = GetMaterialWidth(MaterialSheets, _SelectedMaterialID)
                tebMaterialThickness.Text = modMaterial.GetMaterialThickness(MaterialSheets, _SelectedMaterialID)
            End If

        Catch ex As Exception
            MessageBox.Show("popupContainerEdit1_EditValueChanged: " & ex.Message)
        End Try
        'EnableOkButton()
    End Sub

    Private Sub popupContainerEdit1_QueryDisplayText(sender As Object, e As QueryDisplayTextEventArgs) Handles popupContainerEdit1.QueryDisplayText
        e.DisplayText = If(e.EditValue IsNot Nothing, e.EditValue.ToString(), "")
    End Sub

    Public Sub SaveAcceptedSelections()

        RegPutString("Global", "Machine", cboMachine.Text)
        RegPutString("Global", "MachineID",
                 CStr(_pendingMachineID))

        RegPutString("Global", "ToolSetup", cboToolSetup.Text)
        RegPutString("Global", "ToolSetupID",
                 CStr(_pendingToolSetupID))

        RegPutString("Global", "Material",
                 MatListTree1.SelectedMaterial.Description)
        RegPutString("Global", "MaterialID",
                 CStr(AcceptedMaterialID))

        RegPutString("Global", "LayerSetup", cboLayerSetup.Text)
        RegPutString("Global", "LayerSetupID",
                 CStr(_pendingLayerSetupID))

    End Sub


End Class



