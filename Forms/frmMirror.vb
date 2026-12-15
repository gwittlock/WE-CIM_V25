Imports DevExpress.XtraVerticalGrid.Events

Public Class frmMirror

    Public Event MirrorRequested(
        mirrorMethod As String,
        mirrorAction As String,
        x1 As Double,
        y1 As Double,
        x2 As Double,
        y2 As Double)

    Private Sub frmMirror_Load(
        sender As Object,
        e As EventArgs) Handles MyBase.Load
        rowMirrorMethod.Properties.Value = "About X"
        rowMirrorAction.Properties.Value = "Move"

        InitializeCoordinateRow(row1stRefX)
        InitializeCoordinateRow(row1stRefY)
        InitializeCoordinateRow(row2ndRefX)
        InitializeCoordinateRow(row2ndRefY)



    End Sub

    Private Sub InitializeCoordinateRow(
        row As DevExpress.XtraVerticalGrid.Rows.EditorRow)

        row.Properties.Value = 0.0R

        row.Properties.Format.FormatType =
            DevExpress.Utils.FormatType.Numeric

        row.Properties.Format.FormatString = "F4"

    End Sub

    Public Function ReceiveGraphicPoint(
    worldX As Double,
    worldY As Double
) As Boolean

        Dim focusedRow As DevExpress.XtraVerticalGrid.Rows.BaseRow =
        vgMirror.FocusedRow

        If focusedRow Is Nothing Then Return False

        vgMirror.PostEditor()
        vgMirror.CloseEditor()

        Dim aboutLine As Boolean =
        Convert.ToString(rowMirrorMethod.Properties.Value) =
        "About a Line"

        Select Case True

            Case focusedRow Is catMirrorRefPoint1

                row1stRefX.Properties.Value = worldX
                row1stRefY.Properties.Value = worldY

                If aboutLine Then
                    vgMirror.FocusedRow = catMirrorRefPoint2
                    vgMirror.Focus()
                Else
                    sbApply.Focus()
                End If

            Case focusedRow Is row1stRefX

                row1stRefX.Properties.Value = worldX
                FocusMirrorCoordinateRow(row1stRefY)

            Case focusedRow Is row1stRefY

                row1stRefY.Properties.Value = worldY

                If aboutLine Then
                    FocusMirrorCoordinateRow(row2ndRefX)
                Else
                    FocusMirrorCoordinateRow(row1stRefX)
                End If

            Case focusedRow Is catMirrorRefPoint2

                If Not aboutLine Then Return False

                row2ndRefX.Properties.Value = worldX
                row2ndRefY.Properties.Value = worldY

                sbApply.Focus()

            Case focusedRow Is row2ndRefX

                If Not aboutLine Then Return False

                row2ndRefX.Properties.Value = worldX
                FocusMirrorCoordinateRow(row2ndRefY)

            Case focusedRow Is row2ndRefY

                If Not aboutLine Then Return False

                row2ndRefY.Properties.Value = worldY
                FocusMirrorCoordinateRow(row1stRefX)

            Case Else

                Return False

        End Select

        Return True

    End Function

    Private Function TryReadCoordinate(
        row As DevExpress.XtraVerticalGrid.Rows.EditorRow,
        ByRef value As Double) As Boolean

        If Not Double.TryParse(
            Convert.ToString(row.Properties.Value),
            value) Then

            Return False

        End If

        Return Not Double.IsNaN(value) AndAlso
               Not Double.IsInfinity(value)

    End Function

    Private Sub sbApply_Click(
        sender As Object,
        e As EventArgs) Handles sbApply.Click

        vgMirror.PostEditor()
        vgMirror.CloseEditor()

        Dim mirrorMethod As String =
            Convert.ToString(rowMirrorMethod.Properties.Value)

        Dim mirrorAction As String =
            Convert.ToString(rowMirrorAction.Properties.Value)

        Select Case mirrorMethod

            Case "About X", "About Y", "About a Line"

            Case Else
                MessageBox.Show("Select a valid mirror method.",
                                "Mirror")
                Return

        End Select

        Select Case mirrorAction

            Case "Move", "Copy"

            Case Else
                MessageBox.Show("Select a valid mirror action.",
                                "Mirror")
                Return

        End Select

        Dim x1 As Double
        Dim y1 As Double
        Dim x2 As Double
        Dim y2 As Double


        If mirrorMethod = "About a Line" Then

            If Not TryReadCoordinate(row1stRefX, x1) OrElse
               Not TryReadCoordinate(row1stRefY, y1) Then

                MessageBox.Show(
                    "Enter a valid first reference point.",
                    "Mirror")

                Return

            End If



            If Not TryReadCoordinate(row2ndRefX, x2) OrElse
                   Not TryReadCoordinate(row2ndRefY, y2) Then

                MessageBox.Show(
                    "Enter a valid second reference point.",
                    "Mirror")

                Return

            End If

            Dim dx As Double = x2 - x1
            Dim dy As Double = y2 - y1

            If dx * dx + dy * dy <= 0.000000000001R Then

                MessageBox.Show(
                    "The mirror reference points must be different.",
                    "Mirror")

                Return

            End If

        End If

        RaiseEvent MirrorRequested(
            mirrorMethod,
            mirrorAction,
            x1,
            y1,
            x2,
            y2)

    End Sub

    Private Sub FocusMirrorCoordinateRow(
    targetRow As DevExpress.XtraVerticalGrid.Rows.BaseRow
)

        vgMirror.FocusedRow = targetRow
        vgMirror.Focus()
        vgMirror.ShowEditor()

    End Sub
End Class