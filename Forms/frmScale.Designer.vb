<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmScale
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmScale))
        Me.pcScale1 = New DevExpress.XtraEditors.PanelControl()
        Me.vgScale = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.catScaleRefPoint = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowScaleX = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowScaleY = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowScaleFactor = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.pcScale2 = New DevExpress.XtraEditors.PanelControl()
        Me.sbApply = New DevExpress.XtraEditors.SimpleButton()
        Me.RepositoryItemTextEdit1 = New DevExpress.XtraEditors.Repository.RepositoryItemTextEdit()
        CType(Me.pcScale1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcScale1.SuspendLayout()
        CType(Me.vgScale, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.pcScale2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcScale2.SuspendLayout()
        CType(Me.RepositoryItemTextEdit1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'pcScale1
        '
        Me.pcScale1.Controls.Add(Me.vgScale)
        Me.pcScale1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcScale1.Location = New System.Drawing.Point(0, 0)
        Me.pcScale1.Name = "pcScale1"
        Me.pcScale1.Size = New System.Drawing.Size(370, 359)
        Me.pcScale1.TabIndex = 0
        '
        'vgScale
        '
        Me.vgScale.Cursor = System.Windows.Forms.Cursors.SizeNS
        Me.vgScale.Dock = System.Windows.Forms.DockStyle.Fill
        Me.vgScale.LayoutStyle = DevExpress.XtraVerticalGrid.LayoutViewStyle.SingleRecordView
        Me.vgScale.Location = New System.Drawing.Point(2, 2)
        Me.vgScale.Name = "vgScale"
        Me.vgScale.RecordWidth = 60
        Me.vgScale.RepositoryItems.AddRange(New DevExpress.XtraEditors.Repository.RepositoryItem() {Me.RepositoryItemTextEdit1})
        Me.vgScale.RowHeaderWidth = 140
        Me.vgScale.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catScaleRefPoint, Me.rowScaleX, Me.rowScaleY, Me.rowScaleFactor})
        Me.vgScale.Size = New System.Drawing.Size(366, 355)
        Me.vgScale.TabIndex = 0
        '
        'catScaleRefPoint
        '
        Me.catScaleRefPoint.Name = "catScaleRefPoint"
        Me.catScaleRefPoint.Properties.Caption = "Scale Reference Point"
        '
        'rowScaleX
        '
        Me.rowScaleX.Name = "rowScaleX"
        Me.rowScaleX.Properties.Caption = "X:"
        Me.rowScaleX.Properties.RowEdit = Me.RepositoryItemTextEdit1
        '
        'rowScaleY
        '
        Me.rowScaleY.Name = "rowScaleY"
        Me.rowScaleY.Properties.Caption = "Y:"
        Me.rowScaleY.Properties.RowEdit = Me.RepositoryItemTextEdit1
        '
        'rowScaleFactor
        '
        Me.rowScaleFactor.Name = "rowScaleFactor"
        Me.rowScaleFactor.Properties.Caption = "Scale Factor:"
        Me.rowScaleFactor.Properties.RowEdit = Me.RepositoryItemTextEdit1
        '
        'pcScale2
        '
        Me.pcScale2.Controls.Add(Me.sbApply)
        Me.pcScale2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcScale2.Location = New System.Drawing.Point(0, 324)
        Me.pcScale2.Name = "pcScale2"
        Me.pcScale2.Size = New System.Drawing.Size(370, 35)
        Me.pcScale2.TabIndex = 1
        '
        'sbApply
        '
        Me.sbApply.Dock = System.Windows.Forms.DockStyle.Fill
        Me.sbApply.Location = New System.Drawing.Point(2, 2)
        Me.sbApply.Name = "sbApply"
        Me.sbApply.Size = New System.Drawing.Size(366, 31)
        Me.sbApply.TabIndex = 0
        Me.sbApply.Text = "Accept"
        '
        'RepositoryItemTextEdit1
        '
        Me.RepositoryItemTextEdit1.AutoHeight = False
        Me.RepositoryItemTextEdit1.Mask.EditMask = "F4"
        Me.RepositoryItemTextEdit1.Mask.MaskType = DevExpress.XtraEditors.Mask.MaskType.Numeric
        Me.RepositoryItemTextEdit1.Mask.UseMaskAsDisplayFormat = True
        Me.RepositoryItemTextEdit1.Name = "RepositoryItemTextEdit1"
        '
        'frmScale
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(370, 359)
        Me.Controls.Add(Me.pcScale2)
        Me.Controls.Add(Me.pcScale1)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmScale"
        Me.Text = "Scale Selected Entities"
        CType(Me.pcScale1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcScale1.ResumeLayout(False)
        CType(Me.vgScale, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.pcScale2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcScale2.ResumeLayout(False)
        CType(Me.RepositoryItemTextEdit1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pcScale1 As PanelControl
    Friend WithEvents pcScale2 As PanelControl
    Friend WithEvents vgScale As DevExpress.XtraVerticalGrid.VGridControl
    Friend WithEvents catScaleRefPoint As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowScaleX As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowScaleY As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowScaleFactor As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents sbApply As SimpleButton
    Friend WithEvents RepositoryItemTextEdit1 As Repository.RepositoryItemTextEdit
End Class
