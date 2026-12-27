<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class fromBlendTest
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
        Me.chkOutSideBlend = New DevExpress.XtraEditors.CheckEdit()
        CType(Me.chkOutSideBlend.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'chkOutSideBlend
        '
        Me.chkOutSideBlend.Location = New System.Drawing.Point(0, 0)
        Me.chkOutSideBlend.Name = "chkOutSideBlend"
        Me.chkOutSideBlend.Properties.Caption = "Outside Blend"
        Me.chkOutSideBlend.Properties.CheckStyle = DevExpress.XtraEditors.Controls.CheckStyles.Radio
        Me.chkOutSideBlend.Properties.GlyphAlignment = DevExpress.Utils.HorzAlignment.Far
        Me.chkOutSideBlend.Size = New System.Drawing.Size(75, 19)
        Me.chkOutSideBlend.TabIndex = 0
        '
        'fromBlendTest
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(284, 261)
        Me.Controls.Add(Me.chkOutSideBlend)
        Me.Name = "fromBlendTest"
        Me.Text = "fromBlendTest"
        CType(Me.chkOutSideBlend.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents chkOutSideBlend As CheckEdit
End Class
