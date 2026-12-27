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
        Me.sbProfileBlend = New DevExpress.XtraEditors.SimpleButton()
        Me.pcChamfer1 = New DevExpress.XtraEditors.PanelControl()
        Me.cbfBlendOutsideRadius = New FabV25_WIN8.WindowsApplication234.ChkBoxFrame()
        Me.lblOutsideRadius = New System.Windows.Forms.Label()
        Me.TextBox1 = New System.Windows.Forms.TextBox()
        Me.cbfBlendInsideRadius = New FabV25_WIN8.WindowsApplication234.ChkBoxFrame()
        Me.TextBox2 = New System.Windows.Forms.TextBox()
        Me.Label1 = New System.Windows.Forms.Label()
        CType(Me.pcChamfer2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcChamfer2.SuspendLayout()
        CType(Me.pcChamfer1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pcChamfer1.SuspendLayout()
        Me.cbfBlendOutsideRadius.SuspendLayout()
        Me.cbfBlendInsideRadius.SuspendLayout()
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
        'sbProfileBlend
        '
        Me.sbProfileBlend.Dock = System.Windows.Forms.DockStyle.Fill
        Me.sbProfileBlend.Location = New System.Drawing.Point(2, 2)
        Me.sbProfileBlend.Name = "sbProfileBlend"
        Me.sbProfileBlend.Size = New System.Drawing.Size(280, 31)
        Me.sbProfileBlend.TabIndex = 0
        Me.sbProfileBlend.Text = "Accept"
        '
        'pcChamfer1
        '
        Me.pcChamfer1.Controls.Add(Me.cbfBlendInsideRadius)
        Me.pcChamfer1.Controls.Add(Me.cbfBlendOutsideRadius)
        Me.pcChamfer1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pcChamfer1.Location = New System.Drawing.Point(0, 0)
        Me.pcChamfer1.Name = "pcChamfer1"
        Me.pcChamfer1.Size = New System.Drawing.Size(284, 324)
        Me.pcChamfer1.TabIndex = 1
        '
        'cbfBlendOutsideRadius
        '
        Me.cbfBlendOutsideRadius.BackColor = System.Drawing.Color.FromArgb(CType(CType(133, Byte), Integer), CType(CType(133, Byte), Integer), CType(CType(133, Byte), Integer))
        Me.cbfBlendOutsideRadius.Caption = "Blend Outside Radius"
        Me.cbfBlendOutsideRadius.CaptionColor = System.Drawing.Color.Silver
        Me.cbfBlendOutsideRadius.Checked = False
        Me.cbfBlendOutsideRadius.Controls.Add(Me.TextBox1)
        Me.cbfBlendOutsideRadius.Controls.Add(Me.lblOutsideRadius)
        Me.cbfBlendOutsideRadius.Location = New System.Drawing.Point(21, 12)
        Me.cbfBlendOutsideRadius.Name = "cbfBlendOutsideRadius"
        Me.cbfBlendOutsideRadius.Padding = New System.Windows.Forms.Padding(0, 11, 0, 0)
        Me.cbfBlendOutsideRadius.Size = New System.Drawing.Size(241, 66)
        Me.cbfBlendOutsideRadius.TabIndex = 0
        '
        'lblOutsideRadius
        '
        Me.lblOutsideRadius.AutoSize = True
        Me.lblOutsideRadius.Location = New System.Drawing.Point(16, 32)
        Me.lblOutsideRadius.Name = "lblOutsideRadius"
        Me.lblOutsideRadius.Size = New System.Drawing.Size(86, 13)
        Me.lblOutsideRadius.TabIndex = 1
        Me.lblOutsideRadius.Text = "Outside Radius: "
        '
        'TextBox1
        '
        Me.TextBox1.Location = New System.Drawing.Point(98, 29)
        Me.TextBox1.Name = "TextBox1"
        Me.TextBox1.Size = New System.Drawing.Size(100, 21)
        Me.TextBox1.TabIndex = 2
        '
        'cbfBlendInsideRadius
        '
        Me.cbfBlendInsideRadius.BackColor = System.Drawing.Color.FromArgb(CType(CType(133, Byte), Integer), CType(CType(133, Byte), Integer), CType(CType(133, Byte), Integer))
        Me.cbfBlendInsideRadius.Caption = "Blend Outside Radius"
        Me.cbfBlendInsideRadius.CaptionColor = System.Drawing.Color.Silver
        Me.cbfBlendInsideRadius.Checked = False
        Me.cbfBlendInsideRadius.Controls.Add(Me.TextBox2)
        Me.cbfBlendInsideRadius.Controls.Add(Me.Label1)
        Me.cbfBlendInsideRadius.Location = New System.Drawing.Point(21, 84)
        Me.cbfBlendInsideRadius.Name = "cbfBlendInsideRadius"
        Me.cbfBlendInsideRadius.Padding = New System.Windows.Forms.Padding(0, 11, 0, 0)
        Me.cbfBlendInsideRadius.Size = New System.Drawing.Size(241, 66)
        Me.cbfBlendInsideRadius.TabIndex = 1
        '
        'TextBox2
        '
        Me.TextBox2.Location = New System.Drawing.Point(98, 29)
        Me.TextBox2.Name = "TextBox2"
        Me.TextBox2.Size = New System.Drawing.Size(100, 21)
        Me.TextBox2.TabIndex = 2
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Location = New System.Drawing.Point(16, 32)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(86, 13)
        Me.Label1.TabIndex = 1
        Me.Label1.Text = "Outside Radius: "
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
        Me.Text = "                                                                                 " &
    "                                                                                " &
    "                        "
        CType(Me.pcChamfer2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcChamfer2.ResumeLayout(False)
        CType(Me.pcChamfer1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pcChamfer1.ResumeLayout(False)
        Me.cbfBlendOutsideRadius.ResumeLayout(False)
        Me.cbfBlendOutsideRadius.PerformLayout()
        Me.cbfBlendInsideRadius.ResumeLayout(False)
        Me.cbfBlendInsideRadius.PerformLayout()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pcChamfer2 As PanelControl
    Friend WithEvents pcChamfer1 As PanelControl
    Friend WithEvents sbProfileBlend As SimpleButton
    Friend WithEvents cbfBlendInsideRadius As WindowsApplication234.ChkBoxFrame
    Friend WithEvents TextBox2 As TextBox
    Friend WithEvents Label1 As Label
    Friend WithEvents cbfBlendOutsideRadius As WindowsApplication234.ChkBoxFrame
    Friend WithEvents TextBox1 As TextBox
    Friend WithEvents lblOutsideRadius As Label
End Class
