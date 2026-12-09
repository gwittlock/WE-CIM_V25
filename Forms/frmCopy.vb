Imports DevExpress.XtraVerticalGrid.Rows

Public Class frmCopy

    Public Event CopyRequested(
        deltaX As Double,
        deltaY As Double,
        copyCount As Integer)

    Private Sub frmCopy_Load(
        sender As Object,
        e As EventArgs
    ) Handles MyBase.Load

        Dim coordinateEditor As New DevExpress.XtraEditors.Repository.RepositoryItemTextEdit()

        With coordinateEditor.DisplayFormat
            .FormatType = DevExpress.Utils.FormatType.Numeric
            .FormatString = "F4"
        End With

        vgCopy.RepositoryItems.Add(coordinateEditor)

        rowFromX.Properties.RowEdit = coordinateEditor
        rowFromY.Properties.RowEdit = coordinateEditor
        rowToX.Properties.RowEdit = coordinateEditor
        rowToY.Properties.RowEdit = coordinateEditor

        rowFromX.Properties.Value = 0.0R
        rowFromY.Properties.Value = 0.0R

        rowToX.Properties.Value = 0.0R
        rowToY.Properties.Value = 0.0R

        rowCount.Properties.Value = 1

        sbApply.Text = "Accept"

    End Sub


    Private Sub sbApply_Click(
        sender As Object,
        e As EventArgs
    ) Handles sbApply.Click

        vgCopy.PostEditor()
        vgCopy.CloseEditor()

        Dim fromX As Double
        Dim fromY As Double
        Dim toX As Double
        Dim toY As Double
        Dim copyCount As Integer

        If Not Double.TryParse(
            Convert.ToString(rowFromX.Properties.Value),
            fromX) Then Return

        If Not Double.TryParse(
            Convert.ToString(rowFromY.Properties.Value),
            fromY) Then Return

        If Not Double.TryParse(
            Convert.ToString(rowToX.Properties.Value),
            toX) Then Return

        If Not Double.TryParse(
            Convert.ToString(rowToY.Properties.Value),
            toY) Then Return

        If Not Integer.TryParse(
            Convert.ToString(rowCount.Properties.Value),
            copyCount) OrElse copyCount < 1 Then

            MessageBox.Show(
                "Number of copies must be a positive whole number.",
                "Copy",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

            Return

        End If

        Dim deltaX As Double = toX - fromX
        Dim deltaY As Double = toY - fromY

        If Double.IsNaN(deltaX) OrElse
           Double.IsNaN(deltaY) OrElse
           Double.IsInfinity(deltaX) OrElse
           Double.IsInfinity(deltaY) Then Return

        If deltaX = 0.0R AndAlso
           deltaY = 0.0R Then Return

        RaiseEvent CopyRequested(
            deltaX,
            deltaY,
            copyCount)

    End Sub


    Private Sub vgCopy_ShownEditor(
        sender As Object,
        e As EventArgs
    ) Handles vgCopy.ShownEditor

        BeginInvoke(
            New MethodInvoker(AddressOf FocusEditorText))

    End Sub


    Private Sub FocusEditorText()

        Dim edit As DevExpress.XtraEditors.TextEdit =
            TryCast(vgCopy.ActiveEditor,
                    DevExpress.XtraEditors.TextEdit)

        If edit Is Nothing Then Return

        edit.SelectAll()

    End Sub


    Protected Overrides Function ProcessCmdKey(
        ByRef msg As Message,
        keyData As Keys
    ) As Boolean

        If keyData = Keys.Enter AndAlso
           vgCopy.ContainsFocus Then

            AdvanceToNextCopyRow()

            Return True

        End If

        Return MyBase.ProcessCmdKey(msg, keyData)

    End Function


    Private Sub AdvanceToNextCopyRow()

        Dim currentRow As BaseRow =
            vgCopy.FocusedRow

        vgCopy.PostEditor()
        vgCopy.CloseEditor()

        Select Case True

            Case currentRow Is catCopyFrom
                vgCopy.FocusedRow = rowFromX

            Case currentRow Is rowFromX
                vgCopy.FocusedRow = rowFromY

            Case currentRow Is rowFromY
                vgCopy.FocusedRow = rowToX

            Case currentRow Is catCopyTo
                vgCopy.FocusedRow = rowToX

            Case currentRow Is rowToX
                vgCopy.FocusedRow = rowToY

            Case currentRow Is rowToY
                vgCopy.FocusedRow = rowCount

            Case currentRow Is catCopies
                vgCopy.FocusedRow = rowCount

            Case currentRow Is rowCount

                sbApply.Focus()
                Return

            Case Else

                vgCopy.FocusedRow = rowFromX

        End Select

        vgCopy.Focus()
        vgCopy.ShowEditor()

    End Sub


    Public Function ReceiveGraphicPoint(
        worldX As Double,
        worldY As Double
    ) As Boolean

        If Double.IsNaN(worldX) OrElse
           Double.IsNaN(worldY) OrElse
           Double.IsInfinity(worldX) OrElse
           Double.IsInfinity(worldY) Then Return False

        Dim focusedRow As BaseRow =
            vgCopy.FocusedRow

        If focusedRow Is Nothing Then Return False

        vgCopy.PostEditor()
        vgCopy.CloseEditor()

        Select Case True

            Case focusedRow Is catCopyFrom

                rowFromX.Properties.Value = worldX
                rowFromY.Properties.Value = worldY

                vgCopy.FocusedRow = catCopyTo
                vgCopy.Focus()

            Case focusedRow Is catCopyTo

                rowToX.Properties.Value = worldX
                rowToY.Properties.Value = worldY

                vgCopy.FocusedRow = rowCount
                vgCopy.Focus()
                vgCopy.ShowEditor()

            Case focusedRow Is rowFromX

                rowFromX.Properties.Value = worldX
                AdvanceToNextCopyRow()

            Case focusedRow Is rowFromY

                rowFromY.Properties.Value = worldY
                AdvanceToNextCopyRow()

            Case focusedRow Is rowToX

                rowToX.Properties.Value = worldX
                AdvanceToNextCopyRow()

            Case focusedRow Is rowToY

                rowToY.Properties.Value = worldY
                AdvanceToNextCopyRow()

            Case Else

                Return False

        End Select

        Return True

    End Function

End Class