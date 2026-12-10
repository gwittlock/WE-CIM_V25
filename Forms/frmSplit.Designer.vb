<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmSplit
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmSplit))
        Me.pcSplit1 = New DevExpress.XtraEditors.PanelControl()
        Me.pcSplit2 = New DevExpress.XtraEditors.PanelControl()
        Me.sbAccept = New DevExpress.XtraEditors.SimpleButton()
        Me.vgSplit = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.catSplitMain = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowSplitMethod = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.repSpliMethod = New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()
        Me.rowSpltEntity = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowSplitDistance = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.catSplitNearPoint = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowSplitX = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowSplitY = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowSplitIntersector = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        CType(Me.pcSplit1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcSplit1.SuspendLayout()
        CType(Me.pcSplit2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcSplit2.SuspendLayout()
        CType(Me.vgSplit, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repSpliMethod, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'pcSplit1
        '
        Me.pcSplit1.Controls.Add(Me.vgSplit)
        Me.pcSplit1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcSplit1.Location = New System.Drawing.Point(0, 0)
        Me.pcSplit1.Name = "pcSplit1"
        Me.pcSplit1.Size = New System.Drawing.Size(264, 316)
        Me.pcSplit1.TabIndex = 0
        '
        'pcSplit2
        '
        Me.pcSplit2.Controls.Add(Me.sbAccept)
        Me.pcSplit2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcSplit2.Location = New System.Drawing.Point(0, 281)
        Me.pcSplit2.Name = "pcSplit2"
        Me.pcSplit2.Size = New System.Drawing.Size(264, 35)
        Me.pcSplit2.TabIndex = 1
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
        'vgSplit
        '
        Me.vgSplit.Dock = System.Windows.Forms.DockStyle.Fill
        Me.vgSplit.Location = New System.Drawing.Point(2, 2)
        Me.vgSplit.Name = "vgSplit"
        Me.vgSplit.RepositoryItems.AddRange(New DevExpress.XtraEditors.Repository.RepositoryItem() {Me.repSpliMethod})
        Me.vgSplit.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catSplitMain, Me.rowSplitMethod, Me.rowSpltEntity, Me.rowSplitDistance, Me.catSplitNearPoint, Me.rowSplitX, Me.rowSplitY, Me.rowSplitIntersector})
        Me.vgSplit.Size = New System.Drawing.Size(260, 312)
        Me.vgSplit.TabIndex = 0
        '
        'catSplitMain
        '
        Me.catSplitMain.Name = "catSplitMain"
        Me.catSplitMain.Properties.Caption = "Split Entity"
        '
        'rowSplitMethod
        '
        Me.rowSplitMethod.Name = "rowSplitMethod"
        Me.rowSplitMethod.Properties.Caption = "rowSpltMethod"
        '
        'repSpliMethod
        '
        Me.repSpliMethod.AutoHeight = False
        Me.repSpliMethod.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.repSpliMethod.Items.AddRange(New Object() {"Split At Midpoint", "Split From Start", "Split From End", "Split At Near Point", "Split At Intersector"})
        Me.repSpliMethod.Name = "repSpliMethod"
        '
        'rowSpltEntity
        '
        Me.rowSpltEntity.Name = "rowSpltEntity"
        Me.rowSpltEntity.Properties.Caption = "Split Enity"
        '
        'rowSplitDistance
        '
        Me.rowSplitDistance.Name = "rowSplitDistance"
        Me.rowSplitDistance.Properties.Caption = "Split Distance"
        '
        'catSplitNearPoint
        '
        Me.catSplitNearPoint.Name = "catSplitNearPoint"
        Me.catSplitNearPoint.Properties.Caption = "Split Near Point"
        '
        'rowSplitX
        '
        Me.rowSplitX.Name = "rowSplitX"
        Me.rowSplitX.Properties.Caption = "X:"
        '
        'rowSplitY
        '
        Me.rowSplitY.Name = "rowSplitY"
        Me.rowSplitY.Properties.Caption = "Y:"
        '
        'rowSplitIntersector
        '
        Me.rowSplitIntersector.Name = "rowSplitIntersector"
        Me.rowSplitIntersector.Properties.Caption = "Split Intersector"
        '
        'frmSplit
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(264, 316)
        Me.Controls.Add(Me.pcSplit2)
        Me.Controls.Add(Me.pcSplit1)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmSplit"
        Me.Text = "Split Entity"
        CType(Me.pcSplit1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcSplit1.ResumeLayout(False)
        CType(Me.pcSplit2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcSplit2.ResumeLayout(False)
        CType(Me.vgSplit, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repSpliMethod, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pcSplit1 As PanelControl
    Friend WithEvents pcSplit2 As PanelControl
    Friend WithEvents vgSplit As DevExpress.XtraVerticalGrid.VGridControl
    Friend WithEvents repSpliMethod As Repository.RepositoryItemComboBox
    Friend WithEvents catSplitMain As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowSplitMethod As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowSpltEntity As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowSplitDistance As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents catSplitNearPoint As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowSplitX As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowSplitY As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowSplitIntersector As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents sbAccept As SimpleButton
End Class
