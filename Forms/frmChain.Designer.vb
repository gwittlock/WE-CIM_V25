<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmChain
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
		Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmChain))
		Me.pcMain = New DevExpress.XtraEditors.PanelControl()
		Me.pcChain2 = New DevExpress.XtraEditors.PanelControl()
		Me.VGridControl1 = New DevExpress.XtraVerticalGrid.VGridControl()
		Me.sbCancel = New DevExpress.XtraEditors.SimpleButton()
		Me.sbAccept = New DevExpress.XtraEditors.SimpleButton()
		Me.rowEntity = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
		Me.rowGapTol = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
		Me.rowCleanTol = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
		Me.rowAssociate = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
		Me.repAssociate = New DevExpress.XtraEditors.Repository.RepositoryItemCheckEdit()
		Me.lblEntitiesChaind = New DevExpress.XtraEditors.LabelControl()
		Me.lblOpenClosed = New DevExpress.XtraEditors.LabelControl()
		Me.rowPreview = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
		Me.repPreview = New DevExpress.XtraEditors.Repository.RepositoryItemCheckEdit()
		CType(Me.pcMain, System.ComponentModel.ISupportInitialize).BeginInit()
		Me.pcMain.SuspendLayout()
		CType(Me.pcChain2, System.ComponentModel.ISupportInitialize).BeginInit()
		Me.pcChain2.SuspendLayout()
		CType(Me.VGridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
		CType(Me.repAssociate, System.ComponentModel.ISupportInitialize).BeginInit()
		CType(Me.repPreview, System.ComponentModel.ISupportInitialize).BeginInit()
		Me.SuspendLayout()
		'
		'pcMain
		'
		Me.pcMain.Controls.Add(Me.VGridControl1)
		Me.pcMain.Dock = System.Windows.Forms.DockStyle.Fill
		Me.pcMain.Location = New System.Drawing.Point(0, 0)
		Me.pcMain.Name = "pcMain"
		Me.pcMain.Size = New System.Drawing.Size(284, 261)
		Me.pcMain.TabIndex = 0
		'
		'pcChain2
		'
		Me.pcChain2.Controls.Add(Me.lblOpenClosed)
		Me.pcChain2.Controls.Add(Me.lblEntitiesChaind)
		Me.pcChain2.Controls.Add(Me.sbCancel)
		Me.pcChain2.Controls.Add(Me.sbAccept)
		Me.pcChain2.Dock = System.Windows.Forms.DockStyle.Bottom
		Me.pcChain2.Location = New System.Drawing.Point(0, 192)
		Me.pcChain2.Name = "pcChain2"
		Me.pcChain2.Size = New System.Drawing.Size(284, 69)
		Me.pcChain2.TabIndex = 1
		'
		'VGridControl1
		'
		Me.VGridControl1.Dock = System.Windows.Forms.DockStyle.Fill
		Me.VGridControl1.Location = New System.Drawing.Point(2, 2)
		Me.VGridControl1.Name = "VGridControl1"
		Me.VGridControl1.RepositoryItems.AddRange(New DevExpress.XtraEditors.Repository.RepositoryItem() {Me.repAssociate, Me.repPreview})
		Me.VGridControl1.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.rowEntity, Me.rowGapTol, Me.rowCleanTol, Me.rowAssociate, Me.rowPreview})
		Me.VGridControl1.Size = New System.Drawing.Size(280, 257)
		Me.VGridControl1.TabIndex = 0
		'
		'sbCancel
		'
		Me.sbCancel.Location = New System.Drawing.Point(201, 29)
		Me.sbCancel.Name = "sbCancel"
		Me.sbCancel.Size = New System.Drawing.Size(78, 31)
		Me.sbCancel.TabIndex = 5
		Me.sbCancel.Text = "Cancel"
		'
		'sbAccept
		'
		Me.sbAccept.Enabled = False
		Me.sbAccept.Location = New System.Drawing.Point(5, 29)
		Me.sbAccept.Name = "sbAccept"
		Me.sbAccept.Size = New System.Drawing.Size(78, 35)
		Me.sbAccept.TabIndex = 4
		Me.sbAccept.Text = "Accept"
		'
		'rowEntity
		'
		Me.rowEntity.Name = "rowEntity"
		Me.rowEntity.Properties.Caption = "Entity"
		'
		'rowGapTol
		'
		Me.rowGapTol.Name = "rowGapTol"
		Me.rowGapTol.Properties.Caption = "Gap Tolerance"
		'
		'rowCleanTol
		'
		Me.rowCleanTol.Name = "rowCleanTol"
		Me.rowCleanTol.Properties.Caption = "Clean Tolerance"
		Me.rowCleanTol.Visible = False
		'
		'rowAssociate
		'
		Me.rowAssociate.Name = "rowAssociate"
		Me.rowAssociate.Properties.Caption = "Associate Geometry"
		Me.rowAssociate.Properties.RowEdit = Me.repAssociate
		Me.rowAssociate.Visible = False
		'
		'repAssociate
		'
		Me.repAssociate.AutoHeight = False
		Me.repAssociate.Name = "repAssociate"
		'
		'lblEntitiesChaind
		'
		Me.lblEntitiesChaind.Location = New System.Drawing.Point(5, 5)
		Me.lblEntitiesChaind.Name = "lblEntitiesChaind"
		Me.lblEntitiesChaind.Size = New System.Drawing.Size(81, 13)
		Me.lblEntitiesChaind.TabIndex = 6
		Me.lblEntitiesChaind.Text = "Entities Chained:"
		'
		'lblOpenClosed
		'
		Me.lblOpenClosed.Location = New System.Drawing.Point(206, 5)
		Me.lblOpenClosed.Name = "lblOpenClosed"
		Me.lblOpenClosed.Size = New System.Drawing.Size(32, 13)
		Me.lblOpenClosed.TabIndex = 7
		Me.lblOpenClosed.Text = "Closed"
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
		'frmChain
		'
		Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
		Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
		Me.ClientSize = New System.Drawing.Size(284, 261)
		Me.Controls.Add(Me.pcChain2)
		Me.Controls.Add(Me.pcMain)
		Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
		Me.MaximizeBox = False
		Me.MinimizeBox = False
		Me.Name = "frmChain"
		Me.Text = "Chain"
		CType(Me.pcMain, System.ComponentModel.ISupportInitialize).EndInit()
		Me.pcMain.ResumeLayout(False)
		CType(Me.pcChain2, System.ComponentModel.ISupportInitialize).EndInit()
		Me.pcChain2.ResumeLayout(False)
		Me.pcChain2.PerformLayout()
		CType(Me.VGridControl1, System.ComponentModel.ISupportInitialize).EndInit()
		CType(Me.repAssociate, System.ComponentModel.ISupportInitialize).EndInit()
		CType(Me.repPreview, System.ComponentModel.ISupportInitialize).EndInit()
		Me.ResumeLayout(False)

	End Sub

	Friend WithEvents pcMain As PanelControl
	Friend WithEvents pcChain2 As PanelControl
	Friend WithEvents VGridControl1 As DevExpress.XtraVerticalGrid.VGridControl
	Friend WithEvents sbCancel As SimpleButton
	Friend WithEvents sbAccept As SimpleButton
	Friend WithEvents repAssociate As Repository.RepositoryItemCheckEdit
	Friend WithEvents repPreview As Repository.RepositoryItemCheckEdit
	Friend WithEvents rowEntity As DevExpress.XtraVerticalGrid.Rows.EditorRow
	Friend WithEvents rowGapTol As DevExpress.XtraVerticalGrid.Rows.EditorRow
	Friend WithEvents rowCleanTol As DevExpress.XtraVerticalGrid.Rows.EditorRow
	Friend WithEvents rowAssociate As DevExpress.XtraVerticalGrid.Rows.EditorRow
	Friend WithEvents rowPreview As DevExpress.XtraVerticalGrid.Rows.EditorRow
	Friend WithEvents lblOpenClosed As LabelControl
	Friend WithEvents lblEntitiesChaind As LabelControl
End Class
