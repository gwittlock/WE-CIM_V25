Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraVerticalGrid.Rows
Imports System.Data.OleDb

Public Class frmMove
    Private Sub frmMove_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        CreatePlainCategoryRow(VGridControl1, "Transform Move")
    End Sub
End Class