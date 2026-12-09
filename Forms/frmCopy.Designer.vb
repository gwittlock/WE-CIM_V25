<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmCopy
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmCopy))
        Me.pcCopy1 = New DevExpress.XtraEditors.PanelControl()
        Me.vgCopy = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.catCopyFrom = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowFromX = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowFromY = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.catCopyTo = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowToX = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowToY = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.catCopies = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowCount = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.pcCopy2 = New DevExpress.XtraEditors.PanelControl()
        Me.sbApply = New DevExpress.XtraEditors.SimpleButton()
        CType(Me.pcCopy1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcCopy1.SuspendLayout()
        CType(Me.vgCopy, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.pcCopy2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcCopy2.SuspendLayout()
        Me.SuspendLayout()
        '
        'pcCopy1
        '
        Me.pcCopy1.Controls.Add(Me.vgCopy)
        Me.pcCopy1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcCopy1.Location = New System.Drawing.Point(0, 0)
        Me.pcCopy1.Name = "pcCopy1"
        Me.pcCopy1.Size = New System.Drawing.Size(284, 359)
        Me.pcCopy1.TabIndex = 0
        '
        'vgCopy
        '
        Me.vgCopy.Cursor = System.Windows.Forms.Cursors.Default
        Me.vgCopy.Dock = System.Windows.Forms.DockStyle.Fill
        Me.vgCopy.LayoutStyle = DevExpress.XtraVerticalGrid.LayoutViewStyle.SingleRecordView
        Me.vgCopy.Location = New System.Drawing.Point(2, 2)
        Me.vgCopy.Name = "vgCopy"
        Me.vgCopy.RecordWidth = 120
        Me.vgCopy.RowHeaderWidth = 80
        Me.vgCopy.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catCopyFrom, Me.rowFromX, Me.rowFromY, Me.catCopyTo, Me.rowToX, Me.rowToY, Me.catCopies, Me.rowCount})
        Me.vgCopy.Size = New System.Drawing.Size(280, 355)
        Me.vgCopy.TabIndex = 0
        '
        'catCopyFrom
        '
        Me.catCopyFrom.Name = "catCopyFrom"
        Me.catCopyFrom.Properties.Caption = "Copy From"
        '
        'rowFromX
        '
        Me.rowFromX.Name = "rowFromX"
        Me.rowFromX.Properties.Caption = "X:"
        '
        'rowFromY
        '
        Me.rowFromY.Name = "rowFromY"
        Me.rowFromY.Properties.Caption = "Y:"
        '
        'catCopyTo
        '
        Me.catCopyTo.Name = "catCopyTo"
        Me.catCopyTo.Properties.Caption = "Copy To"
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
        'catCopies
        '
        Me.catCopies.Name = "catCopies"
        Me.catCopies.Properties.Caption = "Number of Copies"
        '
        'rowCount
        '
        Me.rowCount.Name = "rowCount"
        Me.rowCount.Properties.Caption = "Count:"
        '
        'pcCopy2
        '
        Me.pcCopy2.Controls.Add(Me.sbApply)
        Me.pcCopy2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcCopy2.Location = New System.Drawing.Point(0, 324)
        Me.pcCopy2.Name = "pcCopy2"
        Me.pcCopy2.Size = New System.Drawing.Size(284, 35)
        Me.pcCopy2.TabIndex = 1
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
        'frmCopy
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(284, 359)
        Me.Controls.Add(Me.pcCopy2)
        Me.Controls.Add(Me.pcCopy1)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmCopy"
        Me.Text = "Copy Selected Entities"
        CType(Me.pcCopy1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcCopy1.ResumeLayout(False)
        CType(Me.vgCopy, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.pcCopy2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcCopy2.ResumeLayout(False)
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pcCopy1 As PanelControl
    Friend WithEvents pcCopy2 As PanelControl
    Friend WithEvents vgCopy As DevExpress.XtraVerticalGrid.VGridControl
    Friend WithEvents sbApply As SimpleButton
    Friend WithEvents catCopyFrom As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowFromX As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowFromY As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents catCopyTo As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowToX As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowToY As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents catCopies As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowCount As DevExpress.XtraVerticalGrid.Rows.EditorRow
End Class
