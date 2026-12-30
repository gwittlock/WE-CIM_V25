<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmUnChain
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
		Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmUnChain))
		Me.pcMain = New DevExpress.XtraEditors.PanelControl()
		Me.vgUnChain = New DevExpress.XtraVerticalGrid.VGridControl()
		Me.pcUnchain2 = New DevExpress.XtraEditors.PanelControl()
		Me.sbCancel = New DevExpress.XtraEditors.SimpleButton()
		Me.sbAccept = New DevExpress.XtraEditors.SimpleButton()
		Me.rowEntity = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
		Me.rowUseSelection = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
		Me.repUseSelection = New DevExpress.XtraEditors.Repository.RepositoryItemCheckEdit()
		CType(Me.pcMain, System.ComponentModel.ISupportInitialize).BeginInit()
		Me.pcMain.SuspendLayout()
		CType(Me.vgUnChain, System.ComponentModel.ISupportInitialize).BeginInit()
		CType(Me.pcUnchain2, System.ComponentModel.ISupportInitialize).BeginInit()
		Me.pcUnchain2.SuspendLayout()
		CType(Me.repUseSelection, System.ComponentModel.ISupportInitialize).BeginInit()
		Me.SuspendLayout()
		'
		'pcMain
		'
		Me.pcMain.Controls.Add(Me.vgUnChain)
		Me.pcMain.Dock = System.Windows.Forms.DockStyle.Fill
		Me.pcMain.Location = New System.Drawing.Point(0, 0)
		Me.pcMain.Name = "pcMain"
		Me.pcMain.Size = New System.Drawing.Size(284, 261)
		Me.pcMain.TabIndex = 0
		'
		'vgUnChain
		'
		Me.vgUnChain.Cursor = System.Windows.Forms.Cursors.Default
		Me.vgUnChain.Dock = System.Windows.Forms.DockStyle.Fill
		Me.vgUnChain.Location = New System.Drawing.Point(2, 2)
		Me.vgUnChain.Name = "vgUnChain"
		Me.vgUnChain.RepositoryItems.AddRange(New DevExpress.XtraEditors.Repository.RepositoryItem() {Me.repUseSelection})
		Me.vgUnChain.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.rowEntity, Me.rowUseSelection})
		Me.vgUnChain.Size = New System.Drawing.Size(280, 257)
		Me.vgUnChain.TabIndex = 0
		'
		'pcUnchain2
		'
		Me.pcUnchain2.Controls.Add(Me.sbCancel)
		Me.pcUnchain2.Controls.Add(Me.sbAccept)
		Me.pcUnchain2.Dock = System.Windows.Forms.DockStyle.Bottom
		Me.pcUnchain2.Location = New System.Drawing.Point(0, 226)
		Me.pcUnchain2.Name = "pcUnchain2"
		Me.pcUnchain2.Size = New System.Drawing.Size(284, 35)
		Me.pcUnchain2.TabIndex = 1
		'
		'sbCancel
		'
		Me.sbCancel.Dock = System.Windows.Forms.DockStyle.Right
		Me.sbCancel.Location = New System.Drawing.Point(204, 2)
		Me.sbCancel.Name = "sbCancel"
		Me.sbCancel.Size = New System.Drawing.Size(78, 31)
		Me.sbCancel.TabIndex = 5
		Me.sbCancel.Text = "Cancel"
		'
		'sbAccept
		'
		Me.sbAccept.Dock = System.Windows.Forms.DockStyle.Left
		Me.sbAccept.Enabled = False
		Me.sbAccept.Location = New System.Drawing.Point(2, 2)
		Me.sbAccept.Name = "sbAccept"
		Me.sbAccept.Size = New System.Drawing.Size(78, 31)
		Me.sbAccept.TabIndex = 4
		Me.sbAccept.Text = "Accept"
		'
		'rowEntity
		'
		Me.rowEntity.Name = "rowEntity"
		Me.rowEntity.Properties.Caption = "Entity"
		'
		'rowUseSelection
		'
		Me.rowUseSelection.Name = "rowUseSelection"
		Me.rowUseSelection.Properties.Caption = "Use Selection"
		Me.rowUseSelection.Properties.RowEdit = Me.repUseSelection
		'
		'repUseSelection
		'
		Me.repUseSelection.AutoHeight = False
		Me.repUseSelection.Name = "repUseSelection"
		'
		'frmUnChain
		'
		Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
		Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
		Me.ClientSize = New System.Drawing.Size(284, 261)
		Me.Controls.Add(Me.pcUnchain2)
		Me.Controls.Add(Me.pcMain)
		Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
		Me.MaximizeBox = False
		Me.MinimizeBox = False
		Me.Name = "frmUnChain"
		Me.Text = "UnChain"
		CType(Me.pcMain, System.ComponentModel.ISupportInitialize).EndInit()
		Me.pcMain.ResumeLayout(False)
		CType(Me.vgUnChain, System.ComponentModel.ISupportInitialize).EndInit()
		CType(Me.pcUnchain2, System.ComponentModel.ISupportInitialize).EndInit()
		Me.pcUnchain2.ResumeLayout(False)
		CType(Me.repUseSelection, System.ComponentModel.ISupportInitialize).EndInit()
		Me.ResumeLayout(False)

	End Sub

	Friend WithEvents pcMain As PanelControl
	Friend WithEvents pcUnchain2 As PanelControl
	Friend WithEvents vgUnChain As DevExpress.XtraVerticalGrid.VGridControl
	Friend WithEvents sbCancel As SimpleButton
	Friend WithEvents sbAccept As SimpleButton
	Friend WithEvents repUseSelection As Repository.RepositoryItemCheckEdit
	Friend WithEvents rowEntity As DevExpress.XtraVerticalGrid.Rows.EditorRow
	Friend WithEvents rowUseSelection As DevExpress.XtraVerticalGrid.Rows.EditorRow
End Class
