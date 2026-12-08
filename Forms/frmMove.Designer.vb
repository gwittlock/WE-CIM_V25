<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmMove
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
        Me.PanelControl1 = New DevExpress.XtraEditors.PanelControl()
        Me.VGridControl1 = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.catMoveMain = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.catMoveFrom = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowFromX = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowFromY = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.catMoveTo = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowToX = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowToY = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.PanelControl2 = New DevExpress.XtraEditors.PanelControl()
        Me.sbApply = New DevExpress.XtraEditors.SimpleButton()
        CType(Me.PanelControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.PanelControl1.SuspendLayout()
        CType(Me.VGridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.PanelControl2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.PanelControl2.SuspendLayout()
        Me.SuspendLayout()
        '
        'PanelControl1
        '
        Me.PanelControl1.Controls.Add(Me.VGridControl1)
        Me.PanelControl1.Controls.Add(Me.PanelControl2)
        Me.PanelControl1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.PanelControl1.Location = New System.Drawing.Point(0, 0)
        Me.PanelControl1.Name = "PanelControl1"
        Me.PanelControl1.Size = New System.Drawing.Size(284, 359)
        Me.PanelControl1.TabIndex = 0
        '
        'VGridControl1
        '
        Me.VGridControl1.Cursor = System.Windows.Forms.Cursors.Default
        Me.VGridControl1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.VGridControl1.LayoutStyle = DevExpress.XtraVerticalGrid.LayoutViewStyle.SingleRecordView
        Me.VGridControl1.Location = New System.Drawing.Point(2, 2)
        Me.VGridControl1.Name = "VGridControl1"
        Me.VGridControl1.RecordWidth = 120
        Me.VGridControl1.RowHeaderWidth = 80
        Me.VGridControl1.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catMoveMain, Me.catMoveFrom, Me.rowFromX, Me.rowFromY, Me.catMoveTo, Me.rowToX, Me.rowToY})
        Me.VGridControl1.Size = New System.Drawing.Size(280, 302)
        Me.VGridControl1.TabIndex = 3
        '
        'catMoveMain
        '
        Me.catMoveMain.Name = "catMoveMain"
        Me.catMoveMain.Properties.Caption = "Move Selected Entities"
        '
        'catMoveFrom
        '
        Me.catMoveFrom.Name = "catMoveFrom"
        Me.catMoveFrom.Properties.Caption = "Move From"
        '
        'rowFromX
        '
        Me.rowFromX.Name = "rowFromX"
        Me.rowFromX.Properties.Caption = "X: "
        '
        'rowFromY
        '
        Me.rowFromY.Name = "rowFromY"
        Me.rowFromY.Properties.Caption = "Y: "
        '
        'catMoveTo
        '
        Me.catMoveTo.Name = "catMoveTo"
        Me.catMoveTo.Properties.Caption = "Move To:"
        '
        'rowToX
        '
        Me.rowToX.Name = "rowToX"
        Me.rowToX.Properties.Caption = "X:"
        '
        'rowToY
        '
        Me.rowToY.Name = "rowToY"
        Me.rowToY.Properties.Caption = "Y:"
        '
        'PanelControl2
        '
        Me.PanelControl2.Controls.Add(Me.sbApply)
        Me.PanelControl2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.PanelControl2.Location = New System.Drawing.Point(2, 304)
        Me.PanelControl2.Name = "PanelControl2"
        Me.PanelControl2.Size = New System.Drawing.Size(280, 53)
        Me.PanelControl2.TabIndex = 2
        '
        'sbApply
        '
        Me.sbApply.Dock = System.Windows.Forms.DockStyle.Fill
        Me.sbApply.Location = New System.Drawing.Point(2, 2)
        Me.sbApply.Name = "sbApply"
        Me.sbApply.Size = New System.Drawing.Size(276, 49)
        Me.sbApply.TabIndex = 3
        Me.sbApply.Text = "Apply"
        '
        'frmMove
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(284, 359)
        Me.Controls.Add(Me.PanelControl1)
        Me.Name = "frmMove"
        Me.Text = "frmMove"
        CType(Me.PanelControl1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.PanelControl1.ResumeLayout(False)
        CType(Me.VGridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.PanelControl2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.PanelControl2.ResumeLayout(False)
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents PanelControl1 As PanelControl
    Friend WithEvents sbApply As SimpleButton
    Friend WithEvents PanelControl2 As PanelControl
    Friend WithEvents VGridControl1 As DevExpress.XtraVerticalGrid.VGridControl
    Friend WithEvents catMoveMain As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents catMoveFrom As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowFromX As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowFromY As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents catMoveTo As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowToX As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowToY As DevExpress.XtraVerticalGrid.Rows.EditorRow
End Class
