<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmAbout
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmAbout))
        Me.picAdvFabAbout = New System.Windows.Forms.PictureBox()
        Me.labelPhone = New DevExpress.XtraEditors.LabelControl()
        Me.LabelCompanyName = New DevExpress.XtraEditors.LabelControl()
        Me.LabelCopyright = New DevExpress.XtraEditors.LabelControl()
        Me.LabelVersion = New DevExpress.XtraEditors.LabelControl()
        Me.meProductDescription = New DevExpress.XtraEditors.MemoEdit()
        Me.HyperLinkEdit1 = New DevExpress.XtraEditors.HyperLinkEdit()
        Me.sbOk = New DevExpress.XtraEditors.SimpleButton()
        Me.Label1 = New System.Windows.Forms.Label()
        CType(Me.picAdvFabAbout, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.meProductDescription.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.HyperLinkEdit1.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'picAdvFabAbout
        '
        Me.picAdvFabAbout.Image = Global.FabV25_WIN8.My.Resources.Resources.WE_CIM_CAD_CAM_All_V25_Text
        Me.picAdvFabAbout.Location = New System.Drawing.Point(12, 12)
        Me.picAdvFabAbout.Name = "picAdvFabAbout"
        Me.picAdvFabAbout.Size = New System.Drawing.Size(540, 200)
        Me.picAdvFabAbout.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage
        Me.picAdvFabAbout.TabIndex = 0
        Me.picAdvFabAbout.TabStop = False
        '
        'labelPhone
        '
        Me.labelPhone.Appearance.Font = New System.Drawing.Font("Times New Roman", 11.25!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.labelPhone.Appearance.Options.UseFont = True
        Me.labelPhone.Location = New System.Drawing.Point(12, 317)
        Me.labelPhone.Name = "labelPhone"
        Me.labelPhone.Size = New System.Drawing.Size(89, 17)
        Me.labelPhone.TabIndex = 15
        Me.labelPhone.Text = "(256) 737-3075"
        '
        'LabelCompanyName
        '
        Me.LabelCompanyName.Appearance.Font = New System.Drawing.Font("Times New Roman", 11.25!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.LabelCompanyName.Appearance.Options.UseFont = True
        Me.LabelCompanyName.Location = New System.Drawing.Point(12, 289)
        Me.LabelCompanyName.Name = "LabelCompanyName"
        Me.LabelCompanyName.Size = New System.Drawing.Size(92, 17)
        Me.LabelCompanyName.TabIndex = 14
        Me.LabelCompanyName.Text = "CompanyName"
        '
        'LabelCopyright
        '
        Me.LabelCopyright.Appearance.Font = New System.Drawing.Font("Times New Roman", 11.25!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.LabelCopyright.Appearance.Options.UseFont = True
        Me.LabelCopyright.Location = New System.Drawing.Point(12, 261)
        Me.LabelCopyright.Name = "LabelCopyright"
        Me.LabelCopyright.Size = New System.Drawing.Size(65, 17)
        Me.LabelCopyright.TabIndex = 13
        Me.LabelCopyright.Text = "CopyRight:"
        '
        'LabelVersion
        '
        Me.LabelVersion.Appearance.Font = New System.Drawing.Font("Times New Roman", 11.25!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.LabelVersion.Appearance.Options.UseFont = True
        Me.LabelVersion.Location = New System.Drawing.Point(12, 233)
        Me.LabelVersion.Name = "LabelVersion"
        Me.LabelVersion.Size = New System.Drawing.Size(49, 17)
        Me.LabelVersion.TabIndex = 12
        Me.LabelVersion.Text = "Version:"
        '
        'meProductDescription
        '
        Me.meProductDescription.EditValue = ""
        Me.meProductDescription.Location = New System.Drawing.Point(332, 231)
        Me.meProductDescription.Name = "meProductDescription"
        Me.meProductDescription.Properties.Appearance.Font = New System.Drawing.Font("Times New Roman", 11.25!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.meProductDescription.Properties.Appearance.Options.UseFont = True
        Me.meProductDescription.Properties.ReadOnly = True
        Me.meProductDescription.Properties.ScrollBars = System.Windows.Forms.ScrollBars.None
        Me.meProductDescription.ShowToolTips = False
        Me.meProductDescription.Size = New System.Drawing.Size(220, 161)
        Me.meProductDescription.TabIndex = 16
        '
        'HyperLinkEdit1
        '
        Me.HyperLinkEdit1.EditValue = "www.wittlockeng.com"
        Me.HyperLinkEdit1.Location = New System.Drawing.Point(12, 398)
        Me.HyperLinkEdit1.Name = "HyperLinkEdit1"
        Me.HyperLinkEdit1.Properties.Appearance.Font = New System.Drawing.Font("Times New Roman", 11.25!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.HyperLinkEdit1.Properties.Appearance.Options.UseFont = True
        Me.HyperLinkEdit1.Size = New System.Drawing.Size(184, 24)
        Me.HyperLinkEdit1.TabIndex = 18
        '
        'sbOk
        '
        Me.sbOk.Location = New System.Drawing.Point(477, 398)
        Me.sbOk.Name = "sbOk"
        Me.sbOk.Size = New System.Drawing.Size(75, 23)
        Me.sbOk.TabIndex = 17
        Me.sbOk.Text = "Ok"
        '
        'Label1
        '
        Me.Label1.BackColor = System.Drawing.Color.Transparent
        Me.Label1.Location = New System.Drawing.Point(340, 245)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(208, 128)
        Me.Label1.TabIndex = 19
        Me.Label1.Text = resources.GetString("Label1.Text")
        '
        'frmAbout
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.SystemColors.ActiveBorder
        Me.ClientSize = New System.Drawing.Size(560, 425)
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.HyperLinkEdit1)
        Me.Controls.Add(Me.sbOk)
        Me.Controls.Add(Me.meProductDescription)
        Me.Controls.Add(Me.labelPhone)
        Me.Controls.Add(Me.LabelCompanyName)
        Me.Controls.Add(Me.LabelCopyright)
        Me.Controls.Add(Me.LabelVersion)
        Me.Controls.Add(Me.picAdvFabAbout)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmAbout"
        Me.Text = "About Us"
        CType(Me.picAdvFabAbout, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.meProductDescription.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.HyperLinkEdit1.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents picAdvFabAbout As PictureBox
    Friend WithEvents labelPhone As LabelControl
    Friend WithEvents LabelCompanyName As LabelControl
    Friend WithEvents LabelCopyright As LabelControl
    Friend WithEvents LabelVersion As LabelControl
    Friend WithEvents meProductDescription As MemoEdit
    Friend WithEvents HyperLinkEdit1 As HyperLinkEdit
    Friend WithEvents sbOk As SimpleButton
    Friend WithEvents Label1 As Label
End Class
