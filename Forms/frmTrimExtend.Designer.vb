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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmTrimExtend))
        Me.pcTrimExtend1 = New DevExpress.XtraEditors.PanelControl()
        Me.pcTrimExtend2 = New DevExpress.XtraEditors.PanelControl()
        Me.sbAccept = New DevExpress.XtraEditors.SimpleButton()
        Me.vgTrimExtend = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.catTrimExtendMain = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.row1stEntity = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.row2ndEntity = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowShowSolutions = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.repTrimExtend = New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()
        CType(Me.pcTrimExtend1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcTrimExtend1.SuspendLayout()
        CType(Me.pcTrimExtend2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcTrimExtend2.SuspendLayout()
        CType(Me.vgTrimExtend, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repTrimExtend, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'pcTrimExtend1
        '
        Me.pcTrimExtend1.Controls.Add(Me.vgTrimExtend)
        Me.pcTrimExtend1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcTrimExtend1.Location = New System.Drawing.Point(0, 0)
        Me.pcTrimExtend1.Name = "pcTrimExtend1"
        Me.pcTrimExtend1.Size = New System.Drawing.Size(264, 316)
        Me.pcTrimExtend1.TabIndex = 0
        '
        'pcTrimExtend2
        '
        Me.pcTrimExtend2.Controls.Add(Me.sbAccept)
        Me.pcTrimExtend2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcTrimExtend2.Location = New System.Drawing.Point(0, 281)
        Me.pcTrimExtend2.Name = "pcTrimExtend2"
        Me.pcTrimExtend2.Size = New System.Drawing.Size(264, 35)
        Me.pcTrimExtend2.TabIndex = 1
        '
        'sbAccept
        '
        Me.sbAccept.Dock = System.Windows.Forms.DockStyle.Fill
        Me.sbAccept.Location = New System.Drawing.Point(2, 2)
        Me.sbAccept.Name = "sbAccept"
        Me.sbAccept.Size = New System.Drawing.Size(260, 31)
        Me.sbAccept.TabIndex = 0
        Me.sbAccept.Text = "Accept"
        '
        'vgTrimExtend
        '
        Me.vgTrimExtend.Dock = System.Windows.Forms.DockStyle.Fill
        Me.vgTrimExtend.Location = New System.Drawing.Point(2, 2)
        Me.vgTrimExtend.Name = "vgTrimExtend"
        Me.vgTrimExtend.RepositoryItems.AddRange(New DevExpress.XtraEditors.Repository.RepositoryItem() {Me.repTrimExtend})
        Me.vgTrimExtend.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catTrimExtendMain, Me.row1stEntity, Me.row2ndEntity, Me.rowShowSolutions})
        Me.vgTrimExtend.Size = New System.Drawing.Size(260, 312)
        Me.vgTrimExtend.TabIndex = 0
        '
        'catTrimExtendMain
        '
        Me.catTrimExtendMain.Name = "catTrimExtendMain"
        Me.catTrimExtendMain.Properties.Caption = "Trim Extend Entities"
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
        'repTrimExtend
        '
        Me.repTrimExtend.AutoHeight = False
        Me.repTrimExtend.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.repTrimExtend.Items.AddRange(New Object() {"False", "True"})
        Me.repTrimExtend.Name = "repTrimExtend"
        '
        'frmTrimExtend
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(264, 316)
        Me.Controls.Add(Me.pcTrimExtend2)
        Me.Controls.Add(Me.pcTrimExtend1)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmTrimExtend"
        Me.Text = "frmTrimExtend"
        CType(Me.pcTrimExtend1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcTrimExtend1.ResumeLayout(False)
        CType(Me.pcTrimExtend2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcTrimExtend2.ResumeLayout(False)
        CType(Me.vgTrimExtend, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repTrimExtend, System.ComponentModel.ISupportInitialize).EndInit()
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
End Class
