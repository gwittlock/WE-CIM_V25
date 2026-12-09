<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmMirror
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
        Me.pcMirror1 = New DevExpress.XtraEditors.PanelControl()
        Me.pcMirror2 = New DevExpress.XtraEditors.PanelControl()
        Me.vgNirror = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.sbApply = New DevExpress.XtraEditors.SimpleButton()
        Me.catMirrorBehaveior = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.repMirrorMethod = New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()
        Me.rowMirrorMethod = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.repMirrorAction = New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()
        Me.rowMirrorAction = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.catMirrorRefPoint1 = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.row1stRefX = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.row1stRefY = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.catMirrorRefPoint2 = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.row2ndRexX = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.row2ndrefY = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        CType(Me.pcMirror1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcMirror1.SuspendLayout()
        CType(Me.pcMirror2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcMirror2.SuspendLayout()
        CType(Me.vgNirror, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repMirrorMethod, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repMirrorAction, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'pcMirror1
        '
        Me.pcMirror1.Controls.Add(Me.vgNirror)
        Me.pcMirror1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcMirror1.Location = New System.Drawing.Point(0, 0)
        Me.pcMirror1.Name = "pcMirror1"
        Me.pcMirror1.Size = New System.Drawing.Size(284, 359)
        Me.pcMirror1.TabIndex = 0
        '
        'pcMirror2
        '
        Me.pcMirror2.Controls.Add(Me.sbApply)
        Me.pcMirror2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcMirror2.Location = New System.Drawing.Point(0, 324)
        Me.pcMirror2.Name = "pcMirror2"
        Me.pcMirror2.Size = New System.Drawing.Size(284, 35)
        Me.pcMirror2.TabIndex = 1
        '
        'vgNirror
        '
        Me.vgNirror.Cursor = System.Windows.Forms.Cursors.SizeNS
        Me.vgNirror.Dock = System.Windows.Forms.DockStyle.Fill
        Me.vgNirror.LayoutStyle = DevExpress.XtraVerticalGrid.LayoutViewStyle.SingleRecordView
        Me.vgNirror.Location = New System.Drawing.Point(2, 2)
        Me.vgNirror.Name = "vgNirror"
        Me.vgNirror.RepositoryItems.AddRange(New DevExpress.XtraEditors.Repository.RepositoryItem() {Me.repMirrorMethod, Me.repMirrorAction})
        Me.vgNirror.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catMirrorBehaveior, Me.rowMirrorMethod, Me.rowMirrorAction, Me.catMirrorRefPoint1, Me.row1stRefX, Me.row1stRefY, Me.catMirrorRefPoint2, Me.row2ndRexX, Me.row2ndrefY})
        Me.vgNirror.Size = New System.Drawing.Size(280, 355)
        Me.vgNirror.TabIndex = 0
        '
        'sbApply
        '
        Me.sbApply.Dock = System.Windows.Forms.DockStyle.Fill
        Me.sbApply.Location = New System.Drawing.Point(2, 2)
        Me.sbApply.Name = "sbApply"
        Me.sbApply.Size = New System.Drawing.Size(280, 31)
        Me.sbApply.TabIndex = 0
        Me.sbApply.Text = "Apply"
        '
        'catMirrorBehaveior
        '
        Me.catMirrorBehaveior.Name = "catMirrorBehaveior"
        Me.catMirrorBehaveior.Properties.Caption = "Mirroring Behavior"
        '
        'repMirrorMethod
        '
        Me.repMirrorMethod.AutoHeight = False
        Me.repMirrorMethod.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.repMirrorMethod.Items.AddRange(New Object() {"About X", "About Y", "About Line"})
        Me.repMirrorMethod.Name = "repMirrorMethod"
        Me.repMirrorMethod.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        '
        'rowMirrorMethod
        '
        Me.rowMirrorMethod.Name = "rowMirrorMethod"
        Me.rowMirrorMethod.Properties.Caption = "Mirror Method"
        Me.rowMirrorMethod.Properties.RowEdit = Me.repMirrorMethod
        '
        'repMirrorAction
        '
        Me.repMirrorAction.AutoHeight = False
        Me.repMirrorAction.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.repMirrorAction.Items.AddRange(New Object() {"Move", "Copy"})
        Me.repMirrorAction.Name = "repMirrorAction"
        '
        'rowMirrorAction
        '
        Me.rowMirrorAction.Name = "rowMirrorAction"
        Me.rowMirrorAction.Properties.Caption = "Action"
        Me.rowMirrorAction.Properties.RowEdit = Me.repMirrorAction
        '
        'catMirrorRefPoint1
        '
        Me.catMirrorRefPoint1.Name = "catMirrorRefPoint1"
        Me.catMirrorRefPoint1.Properties.Caption = "1st Ref. Point"
        '
        'row1stRefX
        '
        Me.row1stRefX.Name = "row1stRefX"
        Me.row1stRefX.Properties.Caption = "X:"
        '
        'row1stRefY
        '
        Me.row1stRefY.Name = "row1stRefY"
        Me.row1stRefY.Properties.Caption = "Y:"
        '
        'catMirrorRefPoint2
        '
        Me.catMirrorRefPoint2.Name = "catMirrorRefPoint2"
        Me.catMirrorRefPoint2.Properties.Caption = "2nd Ref. Point"
        '
        'row2ndRexX
        '
        Me.row2ndRexX.Name = "row2ndRexX"
        Me.row2ndRexX.Properties.Caption = "X:"
        '
        'row2ndrefY
        '
        Me.row2ndrefY.Name = "row2ndrefY"
        Me.row2ndrefY.Properties.Caption = "Y:"
        '
        'frmMirror
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(284, 359)
        Me.Controls.Add(Me.pcMirror2)
        Me.Controls.Add(Me.pcMirror1)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmMirror"
        Me.Text = "Mirror Selected Entities"
        CType(Me.pcMirror1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcMirror1.ResumeLayout(False)
        CType(Me.pcMirror2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcMirror2.ResumeLayout(False)
        CType(Me.vgNirror, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repMirrorMethod, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repMirrorAction, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pcMirror1 As PanelControl
    Friend WithEvents pcMirror2 As PanelControl
    Friend WithEvents vgNirror As DevExpress.XtraVerticalGrid.VGridControl
    Friend WithEvents sbApply As SimpleButton
    Friend WithEvents repMirrorMethod As Repository.RepositoryItemComboBox
    Friend WithEvents catMirrorBehaveior As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowMirrorMethod As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents repMirrorAction As Repository.RepositoryItemComboBox
    Friend WithEvents rowMirrorAction As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents catMirrorRefPoint1 As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents row1stRefX As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents row1stRefY As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents catMirrorRefPoint2 As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents row2ndRexX As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents row2ndrefY As DevExpress.XtraVerticalGrid.Rows.EditorRow
End Class
