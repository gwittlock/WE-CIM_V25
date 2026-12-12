<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmChamfer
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmChamfer))
        Me.pcChamfer2 = New DevExpress.XtraEditors.PanelControl()
        Me.sbAccept = New DevExpress.XtraEditors.SimpleButton()
        Me.pcChamfer1 = New DevExpress.XtraEditors.PanelControl()
        Me.vgChamfer = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.catChamferMain = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.row1stEntity = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.row2ndEntity = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowAngle = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowSetback = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        CType(Me.pcChamfer2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcChamfer2.SuspendLayout()
        CType(Me.pcChamfer1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcChamfer1.SuspendLayout()
        CType(Me.vgChamfer, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'pcChamfer2
        '
        Me.pcChamfer2.Controls.Add(Me.sbAccept)
        Me.pcChamfer2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcChamfer2.Location = New System.Drawing.Point(0, 324)
        Me.pcChamfer2.Name = "pcChamfer2"
        Me.pcChamfer2.Size = New System.Drawing.Size(284, 35)
        Me.pcChamfer2.TabIndex = 0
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
        'pcChamfer1
        '
        Me.pcChamfer1.Controls.Add(Me.vgChamfer)
        Me.pcChamfer1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcChamfer1.Location = New System.Drawing.Point(0, 0)
        Me.pcChamfer1.Name = "pcChamfer1"
        Me.pcChamfer1.Size = New System.Drawing.Size(284, 324)
        Me.pcChamfer1.TabIndex = 1
        '
        'vgChamfer
        '
        Me.vgChamfer.Cursor = System.Windows.Forms.Cursors.SizeNS
        Me.vgChamfer.Dock = System.Windows.Forms.DockStyle.Fill
        Me.vgChamfer.Location = New System.Drawing.Point(2, 2)
        Me.vgChamfer.Name = "vgChamfer"
        Me.vgChamfer.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catChamferMain, Me.row1stEntity, Me.row2ndEntity, Me.rowAngle, Me.rowSetback})
        Me.vgChamfer.Size = New System.Drawing.Size(280, 320)
        Me.vgChamfer.TabIndex = 0
        '
        'catChamferMain
        '
        Me.catChamferMain.Name = "catChamferMain"
        Me.catChamferMain.Properties.Caption = "Chamfer"
        '
        'row1stEntity
        '
        Me.row1stEntity.Name = "row1stEntity"
        Me.row1stEntity.Properties.Caption = "1st Entity:"
        '
        'row2ndEntity
        '
        Me.row2ndEntity.Name = "row2ndEntity"
        Me.row2ndEntity.Properties.Caption = "2nd Entity:"
        '
        'rowAngle
        '
        Me.rowAngle.Name = "rowAngle"
        Me.rowAngle.Properties.Caption = "Angle:"
        '
        'rowSetback
        '
        Me.rowSetback.Name = "rowSetback"
        Me.rowSetback.Properties.Caption = "SetBack:"
        '
        'frmChamfer
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(284, 359)
        Me.Controls.Add(Me.pcChamfer1)
        Me.Controls.Add(Me.pcChamfer2)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmChamfer"
        Me.Text = "Chamfer Entities"
        CType(Me.pcChamfer2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcChamfer2.ResumeLayout(False)
        CType(Me.pcChamfer1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcChamfer1.ResumeLayout(False)
        CType(Me.vgChamfer, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pcChamfer2 As PanelControl
    Friend WithEvents sbAccept As SimpleButton
    Friend WithEvents pcChamfer1 As PanelControl
    Friend WithEvents vgChamfer As DevExpress.XtraVerticalGrid.VGridControl
    Friend WithEvents catChamferMain As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents row1stEntity As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents row2ndEntity As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowAngle As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowSetback As DevExpress.XtraVerticalGrid.Rows.EditorRow
End Class
