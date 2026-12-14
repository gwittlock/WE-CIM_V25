<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmSetChainCut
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmSetChainCut))
        Me.pcSetChainCut2 = New DevExpress.XtraEditors.PanelControl()
        Me.sbAccept = New DevExpress.XtraEditors.SimpleButton()
        Me.pcSetChainCut1 = New DevExpress.XtraEditors.PanelControl()
        Me.vgSetChainCut = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.catChainEntity = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowChainEntity = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        CType(Me.pcSetChainCut2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcSetChainCut2.SuspendLayout()
        CType(Me.pcSetChainCut1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcSetChainCut1.SuspendLayout()
        CType(Me.vgSetChainCut, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'pcSetChainCut2
        '
        Me.pcSetChainCut2.Controls.Add(Me.sbAccept)
        Me.pcSetChainCut2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcSetChainCut2.Location = New System.Drawing.Point(0, 306)
        Me.pcSetChainCut2.Name = "pcSetChainCut2"
        Me.pcSetChainCut2.Size = New System.Drawing.Size(284, 35)
        Me.pcSetChainCut2.TabIndex = 0
        '
        'sbAccept
        '
        Me.sbAccept.Dock = System.Windows.Forms.DockStyle.Fill
        Me.sbAccept.Location = New System.Drawing.Point(2, 2)
        Me.sbAccept.Name = "sbAccept"
        Me.sbAccept.Size = New System.Drawing.Size(280, 31)
        Me.sbAccept.TabIndex = 0
        Me.sbAccept.Text = "Accept"
        '
        'pcSetChainCut1
        '
        Me.pcSetChainCut1.Controls.Add(Me.vgSetChainCut)
        Me.pcSetChainCut1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcSetChainCut1.Location = New System.Drawing.Point(0, 0)
        Me.pcSetChainCut1.Name = "pcSetChainCut1"
        Me.pcSetChainCut1.Size = New System.Drawing.Size(284, 306)
        Me.pcSetChainCut1.TabIndex = 1
        '
        'vgSetChainCut
        '
        Me.vgSetChainCut.Dock = System.Windows.Forms.DockStyle.Fill
        Me.vgSetChainCut.LayoutStyle = DevExpress.XtraVerticalGrid.LayoutViewStyle.SingleRecordView
        Me.vgSetChainCut.Location = New System.Drawing.Point(2, 2)
        Me.vgSetChainCut.Name = "vgSetChainCut"
        Me.vgSetChainCut.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catChainEntity, Me.rowChainEntity})
        Me.vgSetChainCut.Size = New System.Drawing.Size(280, 302)
        Me.vgSetChainCut.TabIndex = 0
        '
        'catChainEntity
        '
        Me.catChainEntity.Name = "catChainEntity"
        Me.catChainEntity.Properties.Caption = "Chain Entity"
        '
        'rowChainEntity
        '
        Me.rowChainEntity.Name = "rowChainEntity"
        Me.rowChainEntity.Properties.Caption = "Chain Entity:"
        '
        'frmSetChainCut
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(284, 341)
        Me.Controls.Add(Me.pcSetChainCut1)
        Me.Controls.Add(Me.pcSetChainCut2)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmSetChainCut"
        Me.Text = "Set Chain Cut"
        CType(Me.pcSetChainCut2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcSetChainCut2.ResumeLayout(False)
        CType(Me.pcSetChainCut1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcSetChainCut1.ResumeLayout(False)
        CType(Me.vgSetChainCut, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pcSetChainCut2 As PanelControl
    Friend WithEvents pcSetChainCut1 As PanelControl
    Friend WithEvents vgSetChainCut As DevExpress.XtraVerticalGrid.VGridControl
    Friend WithEvents sbAccept As SimpleButton
    Friend WithEvents catChainEntity As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowChainEntity As DevExpress.XtraVerticalGrid.Rows.EditorRow
End Class
