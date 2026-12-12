Imports System.Windows.Forms
Imports DevExpress.XtraGrid.Views.Base

Public Class frmWorkZones

    Public Property MaterialWidth As Double = 0


    Public Event WorkZoneChanged()
    Private _workZoneBindingSource As New BindingSource()

    Public Sub New()

        ' This call is required by the designer.
        InitializeComponent()

        ' Add any initialization after the InitializeComponent() call.

    End Sub
    Public Event AssignWorkZoneRequested(zone As WorkZone)
    Public Event SetCurrentWorkZoneRequested(zone As WorkZone)
    Public Event ClearCurrentWorkZoneRequested()
    Public Event RemoveWorkZoneRequested(zone As WorkZone)

    Private Sub frmWorkZones_Load(
    sender As Object,
    e As EventArgs) Handles MyBase.Load

        FillWorkZones()

    End Sub

    Private Sub grdWorkZonesView_CellValueChanged(
    sender As Object,
    e As DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs
) Handles grdWorkZonesView.CellValueChanged

        Dim zone As WorkZone = GetSelectedWorkZone()

        If zone Is Nothing Then Return

        RaiseEvent WorkZoneChanged()

    End Sub

    Public Sub FillWorkZones()

        _workZoneBindingSource.DataSource = Nothing

        If CurrentJob Is Nothing Then Return

        _workZoneBindingSource.DataSource =
        CurrentJob.WorkZones

        grdWorkZones.DataSource = _workZoneBindingSource

    End Sub

    Public Sub RefreshWorkZones()

        If IsDisposed Then Return

        _workZoneBindingSource.ResetBindings(False)

        grdWorkZonesView.RefreshData()

    End Sub


    Private Function GetSelectedWorkZone() As WorkZone

        Return TryCast(
        grdWorkZonesView.GetFocusedRow(),
        WorkZone)

    End Function

    Private Sub grdWorkZonesView_FocusedRowChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.FocusedRowChangedEventArgs) Handles grdWorkZonesView.FocusedRowChanged


    End Sub

    Private Sub cmdAdd_Click(sender As Object, e As EventArgs) Handles cmdAdd.Click

        If CurrentJob Is Nothing Then Return

        Dim zoneWidth As Double = modMaterial.matWidth


        Dim newZone As New WorkZone With {
            .Index = CurrentJob.WorkZones.Count,
            .XMin = 0,
            .XMax = 0,
            .YMin = 0,
           .YMax = zoneWidth,
            .HoldX = 0,
            .HoldY = 0,
            .RepositionDistanceX = 0,
            .RepositionOffsetX = 0,
            .IsActive = True
        }

        CurrentJob.WorkZones.Add(newZone)

        _workZoneBindingSource.ResetBindings(False)

        grdWorkZonesView.FocusedRowHandle =
            grdWorkZonesView.RowCount - 1

        RaiseEvent WorkZoneChanged()

    End Sub

    Private Sub grdWorkZones_Click(sender As Object, e As EventArgs) Handles grdWorkZones.Click

    End Sub

    Private Sub grdWorkZonesView_CustomColumnDisplayText(
        sender As Object,
        e As DevExpress.XtraGrid.Views.Base.CustomColumnDisplayTextEventArgs
    ) Handles grdWorkZonesView.CustomColumnDisplayText

        If e.Column.FieldName <> "Index" Then Return

        If e.Value Is Nothing Then Return

        Dim zoneIndex As Integer = CInt(e.Value)

        e.DisplayText = (zoneIndex + 1).ToString()

    End Sub
    Private Sub cmdRemove_Click(
    sender As Object,
    e As EventArgs) Handles cmdRemove.Click

        If CurrentJob Is Nothing Then Return

        Dim zone As WorkZone = GetSelectedWorkZone()

        If zone Is Nothing Then Return

        If Not CurrentJob.WorkZones.Contains(zone) Then Return

        RaiseEvent RemoveWorkZoneRequested(zone)

    End Sub

    Private Sub cmdAssign_Click(sender As Object, e As EventArgs) Handles cmdAssign.Click

        Dim selectedZone As WorkZone = GetSelectedWorkZone()

        If selectedZone Is Nothing Then Return

        RaiseEvent AssignWorkZoneRequested(selectedZone)

    End Sub

    Private Sub cmdCancel_Click(sender As Object, e As EventArgs) Handles cmdCancel.Click
        Me.Dispose()
        Me.Close()
        frmMain.dockPanelWorkZones.Close()
    End Sub

    Private Sub sbSetCurrent_Click(sender As Object, e As EventArgs) Handles sbSetCurrent.Click

        Dim selectedZone As WorkZone = GetSelectedWorkZone()

        If selectedZone Is Nothing Then Return

        RaiseEvent SetCurrentWorkZoneRequested(selectedZone)


    End Sub

    Private Sub sbClearCurrent_Click(sender As Object, e As EventArgs) Handles sbClearCurrent.Click

        RaiseEvent ClearCurrentWorkZoneRequested()

    End Sub
End Class