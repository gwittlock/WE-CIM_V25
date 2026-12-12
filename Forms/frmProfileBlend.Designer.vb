<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmProfileBlend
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmProfileBlend))
        Me.pcChamfer2 = New DevExpress.XtraEditors.PanelControl()
        Me.pcChamfer1 = New DevExpress.XtraEditors.PanelControl()
        Me.vgProfileBlend = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.sbProfileBlend = New DevExpress.XtraEditors.SimpleButton()
        Me.catProfileBlendMain = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowBlendRadius = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        CType(Me.pcChamfer2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcChamfer2.SuspendLayout()
        CType(Me.pcChamfer1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcChamfer1.SuspendLayout()
        CType(Me.vgProfileBlend, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'pcChamfer2
        '
        Me.pcChamfer2.Controls.Add(Me.sbProfileBlend)
        Me.pcChamfer2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcChamfer2.Location = New System.Drawing.Point(0, 324)
        Me.pcChamfer2.Name = "pcChamfer2"
        Me.pcChamfer2.Size = New System.Drawing.Size(284, 35)
        Me.pcChamfer2.TabIndex = 0
        '
        'pcChamfer1
        '
        Me.pcChamfer1.Controls.Add(Me.vgProfileBlend)
        Me.pcChamfer1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcChamfer1.Location = New System.Drawing.Point(0, 0)
        Me.pcChamfer1.Name = "pcChamfer1"
        Me.pcChamfer1.Size = New System.Drawing.Size(284, 324)
        Me.pcChamfer1.TabIndex = 1
        '
        'vgProfileBlend
        '
        Me.vgProfileBlend.Cursor = System.Windows.Forms.Cursors.SizeNS
        Me.vgProfileBlend.Dock = System.Windows.Forms.DockStyle.Fill
        Me.vgProfileBlend.Location = New System.Drawing.Point(2, 2)
        Me.vgProfileBlend.Name = "vgProfileBlend"
        Me.vgProfileBlend.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catProfileBlendMain, Me.rowBlendRadius})
        Me.vgProfileBlend.Size = New System.Drawing.Size(280, 320)
        Me.vgProfileBlend.TabIndex = 0
        '
        'sbProfileBlend
        '
        Me.sbProfileBlend.Dock = System.Windows.Forms.DockStyle.Fill
        Me.sbProfileBlend.Location = New System.Drawing.Point(2, 2)
        Me.sbProfileBlend.Name = "sbProfileBlend"
        Me.sbProfileBlend.Size = New System.Drawing.Size(280, 31)
        Me.sbProfileBlend.TabIndex = 0
        Me.sbProfileBlend.Text = "Accept"
        '
        'catProfileBlendMain
        '
        Me.catProfileBlendMain.Name = "catProfileBlendMain"
        Me.catProfileBlendMain.Properties.Caption = "Profile Blend"
        '
        'rowBlendRadius
        '
        Me.rowBlendRadius.Name = "rowBlendRadius"
        Me.rowBlendRadius.Properties.Caption = "Blend Radius"
        '
        'frmProfileBlend
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(284, 359)
        Me.Controls.Add(Me.pcChamfer1)
        Me.Controls.Add(Me.pcChamfer2)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmProfileBlend"
        Me.Text = "frmProfileBlend"
        CType(Me.pcChamfer2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcChamfer2.ResumeLayout(False)
        CType(Me.pcChamfer1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcChamfer1.ResumeLayout(False)
        CType(Me.vgProfileBlend, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pcChamfer2 As PanelControl
    Friend WithEvents pcChamfer1 As PanelControl
    Friend WithEvents vgProfileBlend As DevExpress.XtraVerticalGrid.VGridControl
    Friend WithEvents sbProfileBlend As SimpleButton
    Friend WithEvents catProfileBlendMain As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowBlendRadius As DevExpress.XtraVerticalGrid.Rows.EditorRow
End Class
