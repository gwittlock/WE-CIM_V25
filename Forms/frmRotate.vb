Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraVerticalGrid.Rows

Public Class frmRotate

    Public Event RotateRequested(
        referenceX As Double,
        referenceY As Double,
        angle As Double,
        copyCount As Integer)

    Private Sub frmRotate_Load(
        sender As Object,
        e As EventArgs
    ) Handles MyBase.Load

        rowRefPointX.Properties.Value = 0.0R
        rowRefPointY.Properties.Value = 0.0R
        rowRotateAngle.Properties.Value = 0.0R
        rowRotateCount.Properties.Value = 0

        sbApply.Text = "Accept"

        Dim coordinateEditor As New RepositoryItemTextEdit()

        With coordinateEditor.DisplayFormat
            .FormatType = DevExpress.Utils.FormatType.Numeric
            .FormatString = "F4"
        End With

        vgRotate.RepositoryItems.Add(coordinateEditor)

        rowRefPointX.Properties.RowEdit = coordinateEditor
        rowRefPointY.Properties.RowEdit = coordinateEditor
        rowRotateAngle.Properties.RowEdit = coordinateEditor

        vgRotate.FocusedRow = catRotateRefPoint

    End Sub

    Private Sub sbApply_Click(
        sender As Object,
        e As EventArgs
    ) Handles sbApply.Click

        vgRotate.PostEditor()
        vgRotate.CloseEditor()

        Dim referenceX As Double
        Dim referenceY As Double
        Dim angle As Double
        Dim copyCount As Integer

        If Not Double.TryParse(
            Convert.ToString(rowRefPointX.Properties.Value),
            referenceX) OrElse
           Not Double.TryParse(
            Convert.ToString(rowRefPointY.Properties.Value),
            referenceY) OrElse
           Not Double.TryParse(
            Convert.ToString(rowRotateAngle.Properties.Value),
            angle) OrElse
           Not Integer.TryParse(
            Convert.ToString(rowRotateCount.Properties.Value),
            copyCount) Then

            MessageBox.Show(
                "Please enter valid rotation parameters.",
                "Rotate")

            Return

        End If

        If Not IsFinite(referenceX) OrElse
           Not IsFinite(referenceY) OrElse
           Not IsFinite(angle) OrElse
           angle = 0.0R OrElse
           copyCount < 0 Then

            MessageBox.Show(
                "Enter a nonzero angle and a nonnegative copy count.",
                "Rotate")

            Return

        End If

        RaiseEvent RotateRequested(
            referenceX,
            referenceY,
            angle,
            copyCount)

    End Sub

    Private Shared Function IsFinite(
        value As Double) As Boolean

        Return Not Double.IsNaN(value) AndAlso
               Not Double.IsInfinity(value)

    End Function

    Private Sub vgRotate_ShownEditor(
        sender As Object,
        e As EventArgs
    ) Handles vgRotate.ShownEditor

        BeginInvoke(New MethodInvoker(
            AddressOf FocusEditorText))

    End Sub

    Private Sub FocusEditorText()

        Dim edit As DevExpress.XtraEditors.TextEdit =
            TryCast(vgRotate.ActiveEditor,
                    DevExpress.XtraEditors.TextEdit)

        If edit IsNot Nothing Then
            edit.SelectAll()
        End If

    End Sub

    Protected Overrides Function ProcessCmdKey(
        ByRef msg As Message,
        keyData As Keys
    ) As Boolean

        If keyData = Keys.Enter AndAlso
           vgRotate.ContainsFocus Then

            AdvanceToNextRotateRow()

            Return True

        End If

        Return MyBase.ProcessCmdKey(msg, keyData)

    End Function

    Private Sub AdvanceToNextRotateRow()

        Dim currentRow As BaseRow =
            vgRotate.FocusedRow

        vgRotate.PostEditor()
        vgRotate.CloseEditor()

        Select Case True

            Case currentRow Is catRotateRefPoint

                vgRotate.FocusedRow = rowRefPointX

            Case currentRow Is rowRefPointX

                vgRotate.FocusedRow = rowRefPointY

            Case currentRow Is rowRefPointY OrElse
                 currentRow Is catRotateRotAngle

                vgRotate.FocusedRow = rowRotateAngle

            Case currentRow Is rowRotateAngle OrElse
                 currentRow Is catRotateCopies

                vgRotate.FocusedRow = rowRotateCount

            Case currentRow Is rowRotateCount

                sbApply.Focus()
                Return

            Case Else

                vgRotate.FocusedRow = rowRefPointX

        End Select

        vgRotate.Focus()
        vgRotate.ShowEditor()

    End Sub

    Public Function ReceiveGraphicPoint(
        worldX As Double,
        worldY As Double
    ) As Boolean

        If Not IsFinite(worldX) OrElse
           Not IsFinite(worldY) Then Return False

        Dim focusedRow As BaseRow =
            vgRotate.FocusedRow

        If focusedRow Is Nothing Then Return False

        Select Case True

            Case focusedRow Is catRotateRefPoint

                vgRotate.PostEditor()
                vgRotate.CloseEditor()

                rowRefPointX.Properties.Value = worldX
                rowRefPointY.Properties.Value = worldY

                vgRotate.FocusedRow = rowRotateAngle
                vgRotate.Focus()
                vgRotate.ShowEditor()

            Case focusedRow Is rowRefPointX

                vgRotate.PostEditor()
                vgRotate.CloseEditor()

                rowRefPointX.Properties.Value = worldX

                AdvanceToNextRotateRow()

            Case focusedRow Is rowRefPointY

                vgRotate.PostEditor()
                vgRotate.CloseEditor()

                rowRefPointY.Properties.Value = worldY

                AdvanceToNextRotateRow()

            Case Else

                Return False

        End Select

        Return True

    End Function

End Class