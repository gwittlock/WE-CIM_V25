<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmCircleResize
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmCircleResize))
        Me.grpCurrDia = New DevExpress.XtraEditors.GroupControl()
        Me.lblMaxDia = New DevExpress.XtraEditors.LabelControl()
        Me.teMaxDia = New DevExpress.XtraEditors.TextEdit()
        Me.lblMinDia = New DevExpress.XtraEditors.LabelControl()
        Me.teMinDia = New DevExpress.XtraEditors.TextEdit()
        Me.grpNewDia = New DevExpress.XtraEditors.GroupControl()
        Me.lblNewDia = New DevExpress.XtraEditors.LabelControl()
        Me.teNewDia = New DevExpress.XtraEditors.TextEdit()
        Me.chkDeleteOrg = New DevExpress.XtraEditors.CheckEdit()
        Me.pcCircleResize2 = New DevExpress.XtraEditors.PanelControl()
        Me.sbCircleResize = New DevExpress.XtraEditors.SimpleButton()
        CType(Me.grpCurrDia, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.grpCurrDia.SuspendLayout()
        CType(Me.teMaxDia.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.teMinDia.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.grpNewDia, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.grpNewDia.SuspendLayout()
        CType(Me.teNewDia.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.chkDeleteOrg.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.pcCircleResize2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcCircleResize2.SuspendLayout()
        Me.SuspendLayout()
        '
        'grpCurrDia
        '
        Me.grpCurrDia.Controls.Add(Me.lblMaxDia)
        Me.grpCurrDia.Controls.Add(Me.teMaxDia)
        Me.grpCurrDia.Controls.Add(Me.lblMinDia)
        Me.grpCurrDia.Controls.Add(Me.teMinDia)
        Me.grpCurrDia.Location = New System.Drawing.Point(12, 12)
        Me.grpCurrDia.Name = "grpCurrDia"
        Me.grpCurrDia.Size = New System.Drawing.Size(256, 98)
        Me.grpCurrDia.TabIndex = 3
        Me.grpCurrDia.Text = "Current Diameters"
        '
        'lblMaxDia
        '
        Me.lblMaxDia.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblMaxDia.Appearance.Font = New System.Drawing.Font("Tahoma", 8.25!, System.Drawing.FontStyle.Bold)
        Me.lblMaxDia.Appearance.Options.UseFont = True
        Me.lblMaxDia.Location = New System.Drawing.Point(12, 58)
        Me.lblMaxDia.Name = "lblMaxDia"
        Me.lblMaxDia.Size = New System.Drawing.Size(80, 13)
        Me.lblMaxDia.TabIndex = 5
        Me.lblMaxDia.Text = "Max Diameter"
        '
        'teMaxDia
        '
        Me.teMaxDia.EnterMoveNextControl = True
        Me.teMaxDia.Location = New System.Drawing.Point(98, 55)
        Me.teMaxDia.Name = "teMaxDia"
        Me.teMaxDia.Size = New System.Drawing.Size(135, 20)
        Me.teMaxDia.TabIndex = 6
        '
        'lblMinDia
        '
        Me.lblMinDia.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblMinDia.Appearance.Font = New System.Drawing.Font("Tahoma", 8.25!, System.Drawing.FontStyle.Bold)
        Me.lblMinDia.Appearance.Options.UseFont = True
        Me.lblMinDia.Location = New System.Drawing.Point(15, 35)
        Me.lblMinDia.Name = "lblMinDia"
        Me.lblMinDia.Size = New System.Drawing.Size(76, 13)
        Me.lblMinDia.TabIndex = 3
        Me.lblMinDia.Text = "Min Diameter"
        '
        'teMinDia
        '
        Me.teMinDia.EnterMoveNextControl = True
        Me.teMinDia.Location = New System.Drawing.Point(98, 32)
        Me.teMinDia.Name = "teMinDia"
        Me.teMinDia.Size = New System.Drawing.Size(135, 20)
        Me.teMinDia.TabIndex = 4
        '
        'grpNewDia
        '
        Me.grpNewDia.Controls.Add(Me.lblNewDia)
        Me.grpNewDia.Controls.Add(Me.teNewDia)
        Me.grpNewDia.Location = New System.Drawing.Point(12, 116)
        Me.grpNewDia.Name = "grpNewDia"
        Me.grpNewDia.Size = New System.Drawing.Size(256, 65)
        Me.grpNewDia.TabIndex = 4
        Me.grpNewDia.Text = "New Diameter"
        '
        'lblNewDia
        '
        Me.lblNewDia.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblNewDia.Appearance.Font = New System.Drawing.Font("Tahoma", 8.25!, System.Drawing.FontStyle.Bold)
        Me.lblNewDia.Appearance.Options.UseFont = True
        Me.lblNewDia.Location = New System.Drawing.Point(12, 29)
        Me.lblNewDia.Name = "lblNewDia"
        Me.lblNewDia.Size = New System.Drawing.Size(79, 13)
        Me.lblNewDia.TabIndex = 5
        Me.lblNewDia.Text = "New Diameter"
        '
        'teNewDia
        '
        Me.teNewDia.EnterMoveNextControl = True
        Me.teNewDia.Location = New System.Drawing.Point(98, 26)
        Me.teNewDia.Name = "teNewDia"
        Me.teNewDia.Size = New System.Drawing.Size(135, 20)
        Me.teNewDia.TabIndex = 6
        '
        'chkDeleteOrg
        '
        Me.chkDeleteOrg.EditValue = True
        Me.chkDeleteOrg.Location = New System.Drawing.Point(12, 187)
        Me.chkDeleteOrg.Name = "chkDeleteOrg"
        Me.chkDeleteOrg.Properties.Caption = "Delete Original"
        Me.chkDeleteOrg.Size = New System.Drawing.Size(200, 19)
        Me.chkDeleteOrg.TabIndex = 108
        '
        'pcCircleResize2
        '
        Me.pcCircleResize2.Controls.Add(Me.sbCircleResize)
        Me.pcCircleResize2.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pcCircleResize2.Location = New System.Drawing.Point(0, 226)
        Me.pcCircleResize2.Name = "pcCircleResize2"
        Me.pcCircleResize2.Size = New System.Drawing.Size(284, 35)
        Me.pcCircleResize2.TabIndex = 109
        '
        'sbCircleResize
        '
        Me.sbCircleResize.Dock = System.Windows.Forms.DockStyle.Fill
        Me.sbCircleResize.Location = New System.Drawing.Point(2, 2)
        Me.sbCircleResize.Name = "sbCircleResize"
        Me.sbCircleResize.Size = New System.Drawing.Size(280, 31)
        Me.sbCircleResize.TabIndex = 0
        Me.sbCircleResize.Text = "Accept"
        '
        'frmCircleResize
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(284, 261)
        Me.Controls.Add(Me.pcCircleResize2)
        Me.Controls.Add(Me.chkDeleteOrg)
        Me.Controls.Add(Me.grpNewDia)
        Me.Controls.Add(Me.grpCurrDia)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmCircleResize"
        Me.Text = "frmCircleResize"
        CType(Me.grpCurrDia, System.ComponentModel.ISupportInitialize).EndInit()
        Me.grpCurrDia.ResumeLayout(False)
        Me.grpCurrDia.PerformLayout()
        CType(Me.teMaxDia.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.teMinDia.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.grpNewDia, System.ComponentModel.ISupportInitialize).EndInit()
        Me.grpNewDia.ResumeLayout(False)
        Me.grpNewDia.PerformLayout()
        CType(Me.teNewDia.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.chkDeleteOrg.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.pcCircleResize2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcCircleResize2.ResumeLayout(False)
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents grpCurrDia As GroupControl
    Friend WithEvents lblMaxDia As LabelControl
    Friend WithEvents teMaxDia As TextEdit
    Friend WithEvents lblMinDia As LabelControl
    Friend WithEvents teMinDia As TextEdit
    Friend WithEvents grpNewDia As GroupControl
    Friend WithEvents lblNewDia As LabelControl
    Friend WithEvents teNewDia As TextEdit
    Friend WithEvents chkDeleteOrg As CheckEdit
    Friend WithEvents pcCircleResize2 As PanelControl
    Friend WithEvents sbCircleResize As SimpleButton
End Class
