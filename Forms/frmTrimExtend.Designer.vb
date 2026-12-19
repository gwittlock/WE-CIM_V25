<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmTrimExtend
    Inherits DevExpress.XtraEditors.XtraForm

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        If disposing AndAlso components IsNot Nothing Then
            components.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Dim EditorButtonImageOptions1 As DevExpress.XtraEditors.Controls.EditorButtonImageOptions = New DevExpress.XtraEditors.Controls.EditorButtonImageOptions()
        Dim SerializableAppearanceObject1 As DevExpress.Utils.SerializableAppearanceObject = New DevExpress.Utils.SerializableAppearanceObject()
        Dim SerializableAppearanceObject2 As DevExpress.Utils.SerializableAppearanceObject = New DevExpress.Utils.SerializableAppearanceObject()
        Dim SerializableAppearanceObject3 As DevExpress.Utils.SerializableAppearanceObject = New DevExpress.Utils.SerializableAppearanceObject()
        Dim SerializableAppearanceObject4 As DevExpress.Utils.SerializableAppearanceObject = New DevExpress.Utils.SerializableAppearanceObject()
        Dim EditorButtonImageOptions2 As DevExpress.XtraEditors.Controls.EditorButtonImageOptions = New DevExpress.XtraEditors.Controls.EditorButtonImageOptions()
        Dim SerializableAppearanceObject5 As DevExpress.Utils.SerializableAppearanceObject = New DevExpress.Utils.SerializableAppearanceObject()
        Dim SerializableAppearanceObject6 As DevExpress.Utils.SerializableAppearanceObject = New DevExpress.Utils.SerializableAppearanceObject()
        Dim SerializableAppearanceObject7 As DevExpress.Utils.SerializableAppearanceObject = New DevExpress.Utils.SerializableAppearanceObject()
        Dim SerializableAppearanceObject8 As DevExpress.Utils.SerializableAppearanceObject = New DevExpress.Utils.SerializableAppearanceObject()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmTrimExtend))
        Me.pcTrimExtend1 = New DevExpress.XtraEditors.PanelControl()
        Me.vgTrimExtend = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.repTrimExtend = New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()
        Me.repGeometryFilter = New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()
        Me.repTrimExtendSolution = New DevExpress.XtraEditors.Repository.RepositoryItemButtonEdit()
        Me.repPreviewColor = New DevExpress.XtraEditors.Repository.RepositoryItemColorPickEdit()
        Me.catTrimExtendMain = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowGeometryFilter = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.row1stEntity = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.row2ndEntity = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowShowSolutions = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.catTrimExtendSolutions = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.row1stSolution = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.row2ndSolution = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowPreviewColor = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.pcTrimExtend2 = New DevExpress.XtraEditors.PanelControl()
        Me.sbCancel = New DevExpress.XtraEditors.SimpleButton()
        Me.sbAccept = New DevExpress.XtraEditors.SimpleButton()
        CType(Me.pcTrimExtend1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcTrimExtend1.SuspendLayout()
        CType(Me.vgTrimExtend, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repTrimExtend, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repGeometryFilter, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repTrimExtendSolution, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repPreviewColor, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.pcTrimExtend2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcTrimExtend2.SuspendLayout()
        Me.SuspendLayout()
        '
        'pcTrimExtend1
        '
        Me.pcTrimExtend1.Controls.Add(Me.vgTrimExtend)
        Me.pcTrimExtend1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcTrimExtend1.Location = New System.Drawing.Point(0, 0)
        Me.pcTrimExtend1.Name = "pcTrimExtend1"
        Me.pcTrimExtend1.Size = New System.Drawing.Size(304, 316)
        Me.pcTrimExtend1.TabIndex = 0
        '
        'vgTrimExtend
        '
        Me.vgTrimExtend.Cursor = System.Windows.Forms.Cursors.Default
        Me.vgTrimExtend.Dock = System.Windows.Forms.DockStyle.Fill
        Me.vgTrimExtend.Location = New System.Drawing.Point(2, 2)
        Me.vgTrimExtend.Name = "vgTrimExtend"
        Me.vgTrimExtend.RecordWidth = 150
        Me.vgTrimExtend.RepositoryItems.AddRange(New DevExpress.XtraEditors.Repository.RepositoryItem() {Me.repTrimExtend, Me.repGeometryFilter, Me.repTrimExtendSolution, Me.repPreviewColor})
        Me.vgTrimExtend.RowHeaderWidth = 150
        Me.vgTrimExtend.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catTrimExtendMain, Me.rowPreviewColor, Me.rowGeometryFilter, Me.row1stEntity, Me.row2ndEntity, Me.rowShowSolutions, Me.catTrimExtendSolutions, Me.row1stSolution, Me.row2ndSolution})
        Me.vgTrimExtend.Size = New System.Drawing.Size(300, 312)
        Me.vgTrimExtend.TabIndex = 0
        '
        'repTrimExtend
        '
        Me.repTrimExtend.AutoHeight = False
        Me.repTrimExtend.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.repTrimExtend.Items.AddRange(New Object() {"False", "True"})
        Me.repTrimExtend.Name = "repTrimExtend"
        '
        'repGeometryFilter
        '
        Me.repGeometryFilter.AutoHeight = False
        Me.repGeometryFilter.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.repGeometryFilter.Items.AddRange(New Object() {"All Geometry", "PartGeo", "ManufacturingGeo"})
        Me.repGeometryFilter.Name = "repGeometryFilter"
        Me.repGeometryFilter.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        '
        'repTrimExtendSolution
        '
        Me.repTrimExtendSolution.AutoHeight = False
        Me.repTrimExtendSolution.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Left, "", -1, True, True, False, EditorButtonImageOptions1, New DevExpress.Utils.KeyShortcut(System.Windows.Forms.Keys.None), SerializableAppearanceObject1, SerializableAppearanceObject2, SerializableAppearanceObject3, SerializableAppearanceObject4, "", "Previous", Nothing, DevExpress.Utils.ToolTipAnchor.[Default]), New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Right, "", -1, True, True, False, EditorButtonImageOptions2, New DevExpress.Utils.KeyShortcut(System.Windows.Forms.Keys.None), SerializableAppearanceObject5, SerializableAppearanceObject6, SerializableAppearanceObject7, SerializableAppearanceObject8, "", "Next", Nothing, DevExpress.Utils.ToolTipAnchor.[Default])})
        Me.repTrimExtendSolution.Name = "repTrimExtendSolution"
        Me.repTrimExtendSolution.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        '
        'repPreviewColor
        '
        Me.repPreviewColor.AutoHeight = False
        Me.repPreviewColor.AutomaticColor = System.Drawing.Color.Black
        Me.repPreviewColor.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.repPreviewColor.Name = "repPreviewColor"
        '
        'catTrimExtendMain
        '
        Me.catTrimExtendMain.Name = "catTrimExtendMain"
        Me.catTrimExtendMain.Properties.Caption = "Trim Extend Entities"
        '
        'rowGeometryFilter
        '
        Me.rowGeometryFilter.Name = "rowGeometryFilter"
        Me.rowGeometryFilter.Properties.Caption = "Geometry Filter"
        Me.rowGeometryFilter.Properties.RowEdit = Me.repGeometryFilter
        Me.rowGeometryFilter.Properties.Value = "All Geometry"
        '
        'row1stEntity
        '
        Me.row1stEntity.Name = "row1stEntity"
        Me.row1stEntity.Properties.Caption = "1st Entity"
        '
        'row2ndEntity
        '
        Me.row2ndEntity.Name = "row2ndEntity"
        Me.row2ndEntity.Properties.Caption = "2nd Entity"
        '
        'rowShowSolutions
        '
        Me.rowShowSolutions.Name = "rowShowSolutions"
        Me.rowShowSolutions.Properties.Caption = "Show Solutions"
        Me.rowShowSolutions.Properties.RowEdit = Me.repTrimExtend
        '
        'catTrimExtendSolutions
        '
        Me.catTrimExtendSolutions.Name = "catTrimExtendSolutions"
        Me.catTrimExtendSolutions.Properties.Caption = "Solutions"
        '
        'row1stSolution
        '
        Me.row1stSolution.Height = 40
        Me.row1stSolution.Name = "row1stSolution"
        Me.row1stSolution.Properties.Caption = "1st Entity Solution"
        Me.row1stSolution.Properties.RowEdit = Me.repTrimExtendSolution
        Me.row1stSolution.Properties.Value = "0 of 0"
        '
        'row2ndSolution
        '
        Me.row2ndSolution.Height = 40
        Me.row2ndSolution.Name = "row2ndSolution"
        Me.row2ndSolution.Properties.Caption = "2nd Entity Solution"
        Me.row2ndSolution.Properties.RowEdit = Me.repTrimExtendSolution
        Me.row2ndSolution.Properties.Value = "0 of 0"
        '
        'rowPreviewColor
        '
        Me.rowPreviewColor.Name = "rowPreviewColor"
        Me.rowPreviewColor.Properties.Caption = "Preview Color"
        Me.rowPreviewColor.Properties.RowEdit = Me.repPreviewColor
        '
        'pcTrimExtend2
        '
        Me.pcTrimExtend2.Controls.Add(Me.sbCancel)
        Me.pcTrimExtend2.Controls.Add(Me.sbAccept)
        Me.pcTrimExtend2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcTrimExtend2.Location = New System.Drawing.Point(0, 281)
        Me.pcTrimExtend2.Name = "pcTrimExtend2"
        Me.pcTrimExtend2.Size = New System.Drawing.Size(304, 35)
        Me.pcTrimExtend2.TabIndex = 1
        '
        'sbCancel
        '
        Me.sbCancel.Dock = System.Windows.Forms.DockStyle.Right
        Me.sbCancel.Location = New System.Drawing.Point(177, 2)
        Me.sbCancel.Name = "sbCancel"
        Me.sbCancel.Size = New System.Drawing.Size(125, 31)
        Me.sbCancel.TabIndex = 1
        Me.sbCancel.Text = "Cancel"
        '
        'sbAccept
        '
        Me.sbAccept.Dock = System.Windows.Forms.DockStyle.Left
        Me.sbAccept.Enabled = False
        Me.sbAccept.Location = New System.Drawing.Point(2, 2)
        Me.sbAccept.Name = "sbAccept"
        Me.sbAccept.Size = New System.Drawing.Size(125, 31)
        Me.sbAccept.TabIndex = 0
        Me.sbAccept.Text = "Accept"
        '
        'frmTrimExtend
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(304, 316)
        Me.Controls.Add(Me.pcTrimExtend2)
        Me.Controls.Add(Me.pcTrimExtend1)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmTrimExtend"
        Me.Text = "frmTrimExtend"
        CType(Me.pcTrimExtend1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcTrimExtend1.ResumeLayout(False)
        CType(Me.vgTrimExtend, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repTrimExtend, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repGeometryFilter, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repTrimExtendSolution, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repPreviewColor, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.pcTrimExtend2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcTrimExtend2.ResumeLayout(False)
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pcTrimExtend1 As PanelControl
    Friend WithEvents pcTrimExtend2 As PanelControl
    Friend WithEvents vgTrimExtend As DevExpress.XtraVerticalGrid.VGridControl
    Friend WithEvents repTrimExtend As Repository.RepositoryItemComboBox
    Friend WithEvents catTrimExtendMain As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents row1stEntity As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents row2ndEntity As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowShowSolutions As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents sbAccept As SimpleButton
    Friend WithEvents repGeometryFilter As Repository.RepositoryItemComboBox
    Friend WithEvents rowGeometryFilter As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents repTrimExtendSolution As Repository.RepositoryItemButtonEdit
    Friend WithEvents catTrimExtendSolutions As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents row1stSolution As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents row2ndSolution As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents sbCancel As SimpleButton
    Friend WithEvents repPreviewColor As Repository.RepositoryItemColorPickEdit
    Friend WithEvents rowPreviewColor As DevExpress.XtraVerticalGrid.Rows.EditorRow
End Class
