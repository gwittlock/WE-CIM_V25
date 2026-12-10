Imports DevExpress.XtraVerticalGrid.Rows
Imports DevExpress.XtraEditors

Public Class frmScale

    Public Event ScaleRequested(
        referenceX As Double,
        referenceY As Double,
        factor As Double)

    Private Sub frmScale_Load(
        sender As Object,
        e As EventArgs
    ) Handles MyBase.Load

        rowScaleX.Properties.Value = 0.0R
        rowScaleY.Properties.Value = 0.0R
        rowScaleFactor.Properties.Value = 1.0R

        sbApply.Text = "Accept"

    End Sub

    Private Sub sbApply_Click(
        sender As Object,
        e As EventArgs
    ) Handles sbApply.Click

        vgScale.PostEditor()
        vgScale.CloseEditor()

        Dim referenceX As Double
        Dim referenceY As Double
        Dim factor As Double

        If Not Double.TryParse(
            Convert.ToString(rowScaleX.Properties.Value),
            referenceX) Then Return

        If Not Double.TryParse(
            Convert.ToString(rowScaleY.Properties.Value),
            referenceY) Then Return

        If Not Double.TryParse(
            Convert.ToString(rowScaleFactor.Properties.Value),
            factor) Then Return

        If Double.IsNaN(referenceX) OrElse
           Double.IsInfinity(referenceX) OrElse
           Double.IsNaN(referenceY) OrElse
           Double.IsInfinity(referenceY) Then

            MessageBox.Show("Enter a valid reference point.", "Scale")
            Return

        End If

        If Double.IsNaN(factor) OrElse
           Double.IsInfinity(factor) OrElse
           factor <= 0.0R Then

            MessageBox.Show(
                "Scale factor must be greater than zero.",
                "Scale")

            Return

        End If

        If factor = 1.0R Then Return

        RaiseEvent ScaleRequested(
            referenceX,
            referenceY,
            factor)

    End Sub

    Private Sub vgScale_ShownEditor(
        sender As Object,
        e As EventArgs
    ) Handles vgScale.ShownEditor

        BeginInvoke(
            New MethodInvoker(AddressOf FocusEditorText))

    End Sub

    Private Sub FocusEditorText()

        Dim edit As TextEdit =
            TryCast(vgScale.ActiveEditor, TextEdit)

        If edit Is Nothing Then Return

        edit.SelectAll()

    End Sub

    Protected Overrides Function ProcessCmdKey(
        ByRef msg As Message,
        keyData As Keys
    ) As Boolean

        If keyData = Keys.Enter AndAlso
           vgScale.ContainsFocus Then

            AdvanceToNextScaleRow()

            Return True

        End If

        Return MyBase.ProcessCmdKey(msg, keyData)

    End Function

    Private Sub AdvanceToNextScaleRow()

        Dim currentRow As BaseRow =
            vgScale.FocusedRow

        vgScale.PostEditor()
        vgScale.CloseEditor()

        Select Case True

            Case currentRow Is rowScaleX

                FocusScaleRow(rowScaleY)

            Case currentRow Is rowScaleY

                FocusScaleRow(rowScaleFactor)

            Case Else

                FocusScaleRow(rowScaleX)

        End Select

    End Sub

    Private Sub FocusScaleRow(targetRow As BaseRow)

        vgScale.FocusedRow = targetRow
        vgScale.Focus()
        vgScale.ShowEditor()

    End Sub

    Public Function ReceiveGraphicPoint(
        worldX As Double,
        worldY As Double
    ) As Boolean

        Dim focusedRow As BaseRow =
            vgScale.FocusedRow

        If focusedRow Is Nothing Then Return False

        vgScale.PostEditor()
        vgScale.CloseEditor()

        Select Case True

            Case focusedRow Is catScaleRefPoint

                rowScaleX.Properties.Value = worldX
                rowScaleY.Properties.Value = worldY

                FocusScaleRow(rowScaleFactor)

            Case focusedRow Is rowScaleX

                rowScaleX.Properties.Value = worldX

                FocusScaleRow(rowScaleY)

            Case focusedRow Is rowScaleY

                rowScaleY.Properties.Value = worldY

                FocusScaleRow(rowScaleFactor)

            Case Else

                Return False

        End Select

        Return True

    End Function

End Class