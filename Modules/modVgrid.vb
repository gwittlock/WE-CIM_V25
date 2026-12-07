Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraVerticalGrid.Rows
Imports System.Data.OleDb

Module modVgrid

    Public Function CreatePlainCategoryRow(ByRef mGridCtrl As DevExpress.XtraVerticalGrid.VGridControl, ByVal rowCaption As String) As CategoryRow
        Dim categoryRow As New CategoryRow(rowCaption)
        mGridCtrl.Rows.Add(categoryRow)
        Return categoryRow
    End Function
End Module
