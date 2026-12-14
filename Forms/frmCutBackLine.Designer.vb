<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmCutBackLine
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmCutBackLine))
        Me.pcCutBackLine2 = New DevExpress.XtraEditors.PanelControl()
        Me.pcCutBackLine1 = New DevExpress.XtraEditors.PanelControl()
        Me.vgCutBackLine = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.sbAccept = New DevExpress.XtraEditors.SimpleButton()
        Me.catEditCutBackLine = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowDeleteCutBackLine = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.repDeleteCutBackLine = New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()
        Me.rowCutBackLineX = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowCutBackTool = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.repCutBackLineTool = New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()
        CType(Me.pcCutBackLine2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcCutBackLine2.SuspendLayout()
        CType(Me.pcCutBackLine1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcCutBackLine1.SuspendLayout()
        CType(Me.vgCutBackLine, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repDeleteCutBackLine, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repCutBackLineTool, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'pcCutBackLine2
        '
        Me.pcCutBackLine2.Controls.Add(Me.sbAccept)
        Me.pcCutBackLine2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcCutBackLine2.Location = New System.Drawing.Point(0, 306)
        Me.pcCutBackLine2.Name = "pcCutBackLine2"
        Me.pcCutBackLine2.Size = New System.Drawing.Size(284, 35)
        Me.pcCutBackLine2.TabIndex = 0
        '
        'pcCutBackLine1
        '
        Me.pcCutBackLine1.Controls.Add(Me.vgCutBackLine)
        Me.pcCutBackLine1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcCutBackLine1.Location = New System.Drawing.Point(0, 0)
        Me.pcCutBackLine1.Name = "pcCutBackLine1"
        Me.pcCutBackLine1.Size = New System.Drawing.Size(284, 306)
        Me.pcCutBackLine1.TabIndex = 1
        '
        'vgCutBackLine
        '
        Me.vgCutBackLine.Cursor = System.Windows.Forms.Cursors.SizeNS
        Me.vgCutBackLine.Dock = System.Windows.Forms.DockStyle.Fill
        Me.vgCutBackLine.LayoutStyle = DevExpress.XtraVerticalGrid.LayoutViewStyle.SingleRecordView
        Me.vgCutBackLine.Location = New System.Drawing.Point(2, 2)
        Me.vgCutBackLine.Name = "vgCutBackLine"
        Me.vgCutBackLine.RepositoryItems.AddRange(New DevExpress.XtraEditors.Repository.RepositoryItem() {Me.repDeleteCutBackLine, Me.repCutBackLineTool})
        Me.vgCutBackLine.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catEditCutBackLine, Me.rowDeleteCutBackLine, Me.rowCutBackLineX, Me.rowCutBackTool})
        Me.vgCutBackLine.Size = New System.Drawing.Size(280, 302)
        Me.vgCutBackLine.TabIndex = 0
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
        'catEditCutBackLine
        '
        Me.catEditCutBackLine.Name = "catEditCutBackLine"
        Me.catEditCutBackLine.Properties.Caption = "Edit Cut BAck Line"
        '
        'rowDeleteCutBackLine
        '
        Me.rowDeleteCutBackLine.Name = "rowDeleteCutBackLine"
        Me.rowDeleteCutBackLine.Properties.Caption = "Delete Cut Back Line:"
        Me.rowDeleteCutBackLine.Properties.RowEdit = Me.repDeleteCutBackLine
        '
        'repDeleteCutBackLine
        '
        Me.repDeleteCutBackLine.AutoHeight = False
        Me.repDeleteCutBackLine.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.repDeleteCutBackLine.Items.AddRange(New Object() {"True", "False"})
        Me.repDeleteCutBackLine.Name = "repDeleteCutBackLine"
        '
        'rowCutBackLineX
        '
        Me.rowCutBackLineX.Name = "rowCutBackLineX"
        Me.rowCutBackLineX.Properties.Caption = "Cut Back Line X:"
        '
        'rowCutBackTool
        '
        Me.rowCutBackTool.Name = "rowCutBackTool"
        Me.rowCutBackTool.Properties.Caption = "Cut Back Tool:"
        Me.rowCutBackTool.Properties.RowEdit = Me.repCutBackLineTool
        '
        'repCutBackLineTool
        '
        Me.repCutBackLineTool.AutoHeight = False
        Me.repCutBackLineTool.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.repCutBackLineTool.Name = "repCutBackLineTool"
        '
        'frmCutBackLine
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(284, 341)
        Me.Controls.Add(Me.pcCutBackLine1)
        Me.Controls.Add(Me.pcCutBackLine2)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmCutBackLine"
        Me.Text = "Cut Back Line"
        CType(Me.pcCutBackLine2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcCutBackLine2.ResumeLayout(False)
        CType(Me.pcCutBackLine1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcCutBackLine1.ResumeLayout(False)
        CType(Me.vgCutBackLine, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repDeleteCutBackLine, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repCutBackLineTool, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pcCutBackLine2 As PanelControl
    Friend WithEvents sbAccept As SimpleButton
    Friend WithEvents pcCutBackLine1 As PanelControl
    Friend WithEvents vgCutBackLine As DevExpress.XtraVerticalGrid.VGridControl
    Friend WithEvents repDeleteCutBackLine As Repository.RepositoryItemComboBox
    Friend WithEvents repCutBackLineTool As Repository.RepositoryItemComboBox
    Friend WithEvents catEditCutBackLine As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowDeleteCutBackLine As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowCutBackLineX As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowCutBackTool As DevExpress.XtraVerticalGrid.Rows.EditorRow
End Class
