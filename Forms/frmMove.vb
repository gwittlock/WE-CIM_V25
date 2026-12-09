Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraVerticalGrid.Rows

Public Class frmMove

    Public Event MoveRequested(deltaX As Double,
                               deltaY As Double)

    Private Sub frmMove_Load(
        sender As Object,
        e As EventArgs
    ) Handles MyBase.Load

        Dim coordinateEditor As New DevExpress.XtraEditors.Repository.RepositoryItemTextEdit()

        With coordinateEditor.DisplayFormat
            .FormatType = DevExpress.Utils.FormatType.Numeric
            .FormatString = "F4"
        End With

        VGridControl1.RepositoryItems.Add(coordinateEditor)

        rowFromX.Properties.RowEdit = coordinateEditor
        rowFromY.Properties.RowEdit = coordinateEditor
        rowToX.Properties.RowEdit = coordinateEditor
        rowToY.Properties.RowEdit = coordinateEditor

        rowFromX.Properties.Value = 0.0R
        rowFromY.Properties.Value = 0.0R
        rowToX.Properties.Value = 0.0R
        rowToY.Properties.Value = 0.0R

        sbApply.Text = "Accept"

    End Sub

    Private Sub sbApply_Click(
        sender As Object,
        e As EventArgs
    ) Handles sbApply.Click

        VGridControl1.PostEditor()

        Dim fromX As Double
        Dim fromY As Double
        Dim toX As Double
        Dim toY As Double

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

        Dim deltaX As Double = toX - fromX
        Dim deltaY As Double = toY - fromY

        If deltaX = 0.0R AndAlso
           deltaY = 0.0R Then Return

        RaiseEvent MoveRequested(deltaX, deltaY)

    End Sub


    Private Sub VGridControl1_ShownEditor(
    sender As Object,
    e As EventArgs
) Handles VGridControl1.ShownEditor

        BeginInvoke(New MethodInvoker(AddressOf FocusEditorText))

    End Sub

    Private Sub FocusEditorText()

        Dim edit As DevExpress.XtraEditors.TextEdit =
            TryCast(VGridControl1.ActiveEditor,
                    DevExpress.XtraEditors.TextEdit)

        If edit Is Nothing Then Return

        edit.SelectAll()

    End Sub
    Protected Overrides Function ProcessCmdKey(
    ByRef msg As Message,
    keyData As Keys
) As Boolean

        If keyData = Keys.Enter AndAlso
       VGridControl1.ContainsFocus Then

            AdvanceToNextMoveRow()

            Return True

        End If

        Return MyBase.ProcessCmdKey(msg, keyData)

    End Function

    Private Sub AdvanceToNextMoveRow()

        Dim currentRow As BaseRow =
            VGridControl1.FocusedRow

        VGridControl1.PostEditor()
        VGridControl1.CloseEditor()

        Select Case True

            Case currentRow Is rowFromX
                VGridControl1.FocusedRow = rowFromY

            Case currentRow Is rowFromY
                VGridControl1.FocusedRow = rowToX

            Case currentRow Is rowToX
                VGridControl1.FocusedRow = rowToY

            Case Else
                VGridControl1.FocusedRow = rowFromX

        End Select

        VGridControl1.Focus()
        VGridControl1.ShowEditor()

    End Sub


    Public Function ReceiveGraphicPoint(
    worldX As Double,
    worldY As Double
) As Boolean

        Dim focusedRow As BaseRow =
            VGridControl1.FocusedRow

        If focusedRow Is Nothing Then Return False

        VGridControl1.PostEditor()
        VGridControl1.CloseEditor()

        Select Case True

            Case focusedRow Is catMoveFrom

                rowFromX.Properties.Value = worldX
                rowFromY.Properties.Value = worldY

                VGridControl1.FocusedRow = catMoveTo
                VGridControl1.Focus()

            Case focusedRow Is catMoveTo

                rowToX.Properties.Value = worldX
                rowToY.Properties.Value = worldY

                sbApply.Focus()

            Case focusedRow Is rowFromX

                rowFromX.Properties.Value = worldX
                AdvanceToNextMoveRow()

            Case focusedRow Is rowFromY

                rowFromY.Properties.Value = worldY
                AdvanceToNextMoveRow()

            Case focusedRow Is rowToX

                rowToX.Properties.Value = worldX
                AdvanceToNextMoveRow()

            Case focusedRow Is rowToY

                rowToY.Properties.Value = worldY
                AdvanceToNextMoveRow()

            Case Else

                Return False

        End Select

        Return True

    End Function
End Class