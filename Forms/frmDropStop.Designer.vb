<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmDropStop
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmDropStop))
        Me.pcDropStop2 = New DevExpress.XtraEditors.PanelControl()
        Me.sbAccept = New DevExpress.XtraEditors.SimpleButton()
        Me.pcDropStop1 = New DevExpress.XtraEditors.PanelControl()
        Me.vgDropStop = New DevExpress.XtraVerticalGrid.VGridControl()
        Me.repMode = New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()
        Me.repIncludeSlide = New DevExpress.XtraEditors.Repository.RepositoryItemComboBox()
        Me.catDropStop = New DevExpress.XtraVerticalGrid.Rows.CategoryRow()
        Me.rowMode = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowSlide = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowSlideX = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        Me.rowSlideY = New DevExpress.XtraVerticalGrid.Rows.EditorRow()
        CType(Me.pcDropStop2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcDropStop2.SuspendLayout()
        CType(Me.pcDropStop1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcDropStop1.SuspendLayout()
        CType(Me.vgDropStop, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repMode, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.repIncludeSlide, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'pcDropStop2
        '
        Me.pcDropStop2.Controls.Add(Me.sbAccept)
        Me.pcDropStop2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcDropStop2.Location = New System.Drawing.Point(0, 306)
        Me.pcDropStop2.Name = "pcDropStop2"
        Me.pcDropStop2.Size = New System.Drawing.Size(284, 35)
        Me.pcDropStop2.TabIndex = 0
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
        'pcDropStop1
        '
        Me.pcDropStop1.Controls.Add(Me.vgDropStop)
        Me.pcDropStop1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcDropStop1.Location = New System.Drawing.Point(0, 0)
        Me.pcDropStop1.Name = "pcDropStop1"
        Me.pcDropStop1.Size = New System.Drawing.Size(284, 306)
        Me.pcDropStop1.TabIndex = 1
        '
        'vgDropStop
        '
        Me.vgDropStop.Dock = System.Windows.Forms.DockStyle.Fill
        Me.vgDropStop.LayoutStyle = DevExpress.XtraVerticalGrid.LayoutViewStyle.SingleRecordView
        Me.vgDropStop.Location = New System.Drawing.Point(2, 2)
        Me.vgDropStop.Name = "vgDropStop"
        Me.vgDropStop.RepositoryItems.AddRange(New DevExpress.XtraEditors.Repository.RepositoryItem() {Me.repMode, Me.repIncludeSlide})
        Me.vgDropStop.Rows.AddRange(New DevExpress.XtraVerticalGrid.Rows.BaseRow() {Me.catDropStop, Me.rowMode, Me.rowSlide, Me.rowSlideX, Me.rowSlideY})
        Me.vgDropStop.Size = New System.Drawing.Size(280, 302)
        Me.vgDropStop.TabIndex = 0
        '
        'repMode
        '
        Me.repMode.AutoHeight = False
        Me.repMode.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.repMode.Items.AddRange(New Object() {"Drop", "Stop", "Remove"})
        Me.repMode.Name = "repMode"
        '
        'repIncludeSlide
        '
        Me.repIncludeSlide.AutoHeight = False
        Me.repIncludeSlide.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.repIncludeSlide.Items.AddRange(New Object() {"True", "False"})
        Me.repIncludeSlide.Name = "repIncludeSlide"
        '
        'catDropStop
        '
        Me.catDropStop.Name = "catDropStop"
        Me.catDropStop.Properties.Caption = "Drop/Stop"
        '
        'rowMode
        '
        Me.rowMode.Name = "rowMode"
        Me.rowMode.Properties.Caption = "Mode"
        Me.rowMode.Properties.RowEdit = Me.repMode
        '
        'rowSlide
        '
        Me.rowSlide.Name = "rowSlide"
        Me.rowSlide.Properties.Caption = "rowSlide"
        '
        'rowSlideX
        '
        Me.rowSlideX.Name = "rowSlideX"
        Me.rowSlideX.Properties.Caption = "Slide X:"
        '
        'rowSlideY
        '
        Me.rowSlideY.Name = "rowSlideY"
        Me.rowSlideY.Properties.Caption = "Slide Y:"
        '
        'frmDropStop
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(284, 341)
        Me.Controls.Add(Me.pcDropStop1)
        Me.Controls.Add(Me.pcDropStop2)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmDropStop"
        Me.Text = "Drop/Stop"
        CType(Me.pcDropStop2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcDropStop2.ResumeLayout(False)
        CType(Me.pcDropStop1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcDropStop1.ResumeLayout(False)
        CType(Me.vgDropStop, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repMode, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.repIncludeSlide, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pcDropStop2 As PanelControl
    Friend WithEvents sbAccept As SimpleButton
    Friend WithEvents pcDropStop1 As PanelControl
    Friend WithEvents vgDropStop As DevExpress.XtraVerticalGrid.VGridControl
    Friend WithEvents repMode As Repository.RepositoryItemComboBox
    Friend WithEvents repIncludeSlide As Repository.RepositoryItemComboBox
    Friend WithEvents catDropStop As DevExpress.XtraVerticalGrid.Rows.CategoryRow
    Friend WithEvents rowMode As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowSlide As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowSlideX As DevExpress.XtraVerticalGrid.Rows.EditorRow
    Friend WithEvents rowSlideY As DevExpress.XtraVerticalGrid.Rows.EditorRow
End Class
