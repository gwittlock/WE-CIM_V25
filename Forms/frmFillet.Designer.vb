<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmFillet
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmFillet))
        Me.pcSplit2 = New DevExpress.XtraEditors.PanelControl()
        Me.pcSplit1 = New DevExpress.XtraEditors.PanelControl()
        Me.vgFillet = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.catFilletMain = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.row1stFilletEntity = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.row2ndFilletEntity = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowFilletRadius = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowGeoFilter = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.repGeoFilter = New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()
        Me.rowPreview = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.repPreview = New DevExpress.XtraEditors.Repository.RepositoryItemCheckEdit()
        Me.sbCancel = New DevExpress.XtraEditors.SimpleButton()
        Me.sbAccept = New DevExpress.XtraEditors.SimpleButton()
        CType(Me.pcSplit2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcSplit2.SuspendLayout()
        CType(Me.pcSplit1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcSplit1.SuspendLayout()
        CType(Me.vgFillet, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repGeoFilter, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repPreview, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'pcSplit2
        '
        Me.pcSplit2.Controls.Add(Me.sbCancel)
        Me.pcSplit2.Controls.Add(Me.sbAccept)
        Me.pcSplit2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcSplit2.Location = New System.Drawing.Point(0, 281)
        Me.pcSplit2.Name = "pcSplit2"
        Me.pcSplit2.Size = New System.Drawing.Size(284, 35)
        Me.pcSplit2.TabIndex = 0
        '
        'pcSplit1
        '
        Me.pcSplit1.Controls.Add(Me.vgFillet)
        Me.pcSplit1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcSplit1.Location = New System.Drawing.Point(0, 0)
        Me.pcSplit1.Name = "pcSplit1"
        Me.pcSplit1.Size = New System.Drawing.Size(284, 281)
        Me.pcSplit1.TabIndex = 1
        '
        'vgFillet
        '
        Me.vgFillet.Cursor = System.Windows.Forms.Cursors.SizeNS
        Me.vgFillet.Dock = System.Windows.Forms.DockStyle.Fill
        Me.vgFillet.LayoutStyle = DevExpress.XtraVerticalGrid.LayoutViewStyle.SingleRecordView
        Me.vgFillet.Location = New System.Drawing.Point(2, 2)
        Me.vgFillet.Name = "vgFillet"
        Me.vgFillet.RecordWidth = 120
        Me.vgFillet.RepositoryItems.AddRange(New DevExpress.XtraEditors.Repository.RepositoryItem() {Me.repGeoFilter, Me.repPreview})
        Me.vgFillet.RowHeaderWidth = 80
        Me.vgFillet.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catFilletMain, Me.rowGeoFilter, Me.row1stFilletEntity, Me.row2ndFilletEntity, Me.rowFilletRadius, Me.rowPreview})
        Me.vgFillet.Size = New System.Drawing.Size(280, 277)
        Me.vgFillet.TabIndex = 0
        '
        'catFilletMain
        '
        Me.catFilletMain.Name = "catFilletMain"
        Me.catFilletMain.Properties.Caption = "Fillet"
        '
        'row1stFilletEntity
        '
        Me.row1stFilletEntity.Name = "row1stFilletEntity"
        Me.row1stFilletEntity.Properties.AllowEdit = False
        Me.row1stFilletEntity.Properties.Caption = "1st Entity"
        '
        'row2ndFilletEntity
        '
        Me.row2ndFilletEntity.Name = "row2ndFilletEntity"
        Me.row2ndFilletEntity.Properties.AllowEdit = False
        Me.row2ndFilletEntity.Properties.Caption = "2nd Entity"
        '
        'rowFilletRadius
        '
        Me.rowFilletRadius.Name = "rowFilletRadius"
        Me.rowFilletRadius.Properties.Caption = "Radius"
        Me.rowFilletRadius.Properties.Format.FormatType = DevExpress.Utils.FormatType.Numeric
        '
        'rowGeoFilter
        '
        Me.rowGeoFilter.Name = "rowGeoFilter"
        Me.rowGeoFilter.Properties.Caption = "Geometry Filter"
        Me.rowGeoFilter.Properties.RowEdit = Me.repGeoFilter
        '
        'repGeoFilter
        '
        Me.repGeoFilter.AutoHeight = False
        Me.repGeoFilter.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.repGeoFilter.Items.AddRange(New Object() {"All Geometry", "PartGeo", "ManufacturingGeo"})
        Me.repGeoFilter.Name = "repGeoFilter"
        Me.repGeoFilter.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        '
        'rowPreview
        '
        Me.rowPreview.Name = "rowPreview"
        Me.rowPreview.Properties.Caption = "Preview"
        Me.rowPreview.Properties.RowEdit = Me.repPreview
        '
        'repPreview
        '
        Me.repPreview.AutoHeight = False
        Me.repPreview.Name = "repPreview"
        '
        'sbCancel
        '
        Me.sbCancel.Dock = System.Windows.Forms.DockStyle.Right
        Me.sbCancel.Location = New System.Drawing.Point(157, 2)
        Me.sbCancel.Name = "sbCancel"
        Me.sbCancel.Size = New System.Drawing.Size(125, 31)
        Me.sbCancel.TabIndex = 3
        Me.sbCancel.Text = "Cancel"
        '
        'sbAccept
        '
        Me.sbAccept.Dock = System.Windows.Forms.DockStyle.Left
        Me.sbAccept.Enabled = False
        Me.sbAccept.Location = New System.Drawing.Point(2, 2)
        Me.sbAccept.Name = "sbAccept"
        Me.sbAccept.Size = New System.Drawing.Size(125, 31)
        Me.sbAccept.TabIndex = 2
        Me.sbAccept.Text = "Accept"
        '
        'frmFillet
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(284, 316)
        Me.Controls.Add(Me.pcSplit1)
        Me.Controls.Add(Me.pcSplit2)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmFillet"
        Me.Text = "Fillet"
        CType(Me.pcSplit2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcSplit2.ResumeLayout(False)
        CType(Me.pcSplit1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcSplit1.ResumeLayout(False)
        CType(Me.vgFillet, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repGeoFilter, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repPreview, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pcSplit2 As PanelControl
    Friend WithEvents pcSplit1 As PanelControl
    Friend WithEvents vgFillet As DevExpress.XtraVerticalGrid.VGridControl
    Friend WithEvents catFilletMain As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents row1stFilletEntity As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents row2ndFilletEntity As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowFilletRadius As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents repGeoFilter As Repository.RepositoryItemComboBox
    Friend WithEvents repPreview As Repository.RepositoryItemCheckEdit
    Friend WithEvents rowGeoFilter As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowPreview As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents sbCancel As SimpleButton
    Friend WithEvents sbAccept As SimpleButton
End Class
