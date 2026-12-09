<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmRotate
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmRotate))
        Me.pcRotate1 = New DevExpress.XtraEditors.PanelControl()
        Me.pcRotate2 = New DevExpress.XtraEditors.PanelControl()
        Me.sbApply = New DevExpress.XtraEditors.SimpleButton()
        Me.vgRotate = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.catRotateRefPoint = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowRefPointX = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowRefPointY = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.catRotateRotAngle = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowRotateAngle = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.catRotateCopies = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowRotateCount = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        CType(Me.pcRotate1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcRotate1.SuspendLayout()
        CType(Me.pcRotate2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcRotate2.SuspendLayout()
        CType(Me.vgRotate, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'pcRotate1
        '
        Me.pcRotate1.Controls.Add(Me.vgRotate)
        Me.pcRotate1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcRotate1.Location = New System.Drawing.Point(0, 0)
        Me.pcRotate1.Name = "pcRotate1"
        Me.pcRotate1.Size = New System.Drawing.Size(264, 316)
        Me.pcRotate1.TabIndex = 0
        '
        'pcRotate2
        '
        Me.pcRotate2.Controls.Add(Me.sbApply)
        Me.pcRotate2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcRotate2.Location = New System.Drawing.Point(0, 281)
        Me.pcRotate2.Name = "pcRotate2"
        Me.pcRotate2.Size = New System.Drawing.Size(264, 35)
        Me.pcRotate2.TabIndex = 0
        '
        'sbApply
        '
        Me.sbApply.Dock = System.Windows.Forms.DockStyle.Fill
        Me.sbApply.Location = New System.Drawing.Point(2, 2)
        Me.sbApply.Name = "sbApply"
        Me.sbApply.Size = New System.Drawing.Size(260, 31)
        Me.sbApply.TabIndex = 0
        Me.sbApply.Text = "Apply"
        '
        'vgRotate
        '
        Me.vgRotate.Cursor = System.Windows.Forms.Cursors.Default
        Me.vgRotate.Dock = System.Windows.Forms.DockStyle.Fill
        Me.vgRotate.LayoutStyle = DevExpress.XtraVerticalGrid.LayoutViewStyle.SingleRecordView
        Me.vgRotate.Location = New System.Drawing.Point(2, 2)
        Me.vgRotate.Name = "vgRotate"
        Me.vgRotate.RecordWidth = 120
        Me.vgRotate.RowHeaderWidth = 80
        Me.vgRotate.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catRotateRefPoint, Me.rowRefPointX, Me.rowRefPointY, Me.catRotateRotAngle, Me.rowRotateAngle, Me.catRotateCopies, Me.rowRotateCount})
        Me.vgRotate.Size = New System.Drawing.Size(260, 312)
        Me.vgRotate.TabIndex = 0
        '
        'catRotateRefPoint
        '
        Me.catRotateRefPoint.Name = "catRotateRefPoint"
        Me.catRotateRefPoint.Properties.Caption = "Rotation Referance Point"
        '
        'rowRefPointX
        '
        Me.rowRefPointX.Name = "rowRefPointX"
        Me.rowRefPointX.Properties.Caption = "X:"
        '
        'rowRefPointY
        '
        Me.rowRefPointY.Name = "rowRefPointY"
        Me.rowRefPointY.Properties.Caption = "Y:"
        '
        'catRotateRotAngle
        '
        Me.catRotateRotAngle.Name = "catRotateRotAngle"
        Me.catRotateRotAngle.Properties.Caption = "Rotation Angle"
        '
        'rowRotateAngle
        '
        Me.rowRotateAngle.Name = "rowRotateAngle"
        Me.rowRotateAngle.Properties.Caption = "Angle:"
        '
        'catRotateCopies
        '
        Me.catRotateCopies.Name = "catRotateCopies"
        Me.catRotateCopies.Properties.Caption = "Number Of Copies"
        '
        'rowRotateCount
        '
        Me.rowRotateCount.Name = "rowRotateCount"
        Me.rowRotateCount.Properties.Caption = "Count:"
        '
        'frmRotate
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(264, 316)
        Me.Controls.Add(Me.pcRotate2)
        Me.Controls.Add(Me.pcRotate1)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmRotate"
        Me.Text = "RotateSelected Entities"
        CType(Me.pcRotate1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcRotate1.ResumeLayout(False)
        CType(Me.pcRotate2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcRotate2.ResumeLayout(False)
        CType(Me.vgRotate, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pcRotate1 As PanelControl
    Friend WithEvents pcRotate2 As PanelControl
    Friend WithEvents sbApply As SimpleButton
    Friend WithEvents vgRotate As DevExpress.XtraVerticalGrid.VGridControl
    Friend WithEvents catRotateRefPoint As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowRefPointX As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowRefPointY As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents catRotateRotAngle As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowRotateAngle As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents catRotateCopies As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowRotateCount As DevExpress.XtraVerticalGrid.Rows.EditorRow
End Class
