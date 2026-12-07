Imports System.ComponentModel
Imports System.Linq

Public Class RowInXProperties

    <Category("Hole Arrangement")>
    <DisplayName("Arrangement")>
    Public ReadOnly Property Arrangement As String

    <Category("Hole Arrangement")>
    <DisplayName("Start X")>
    Public ReadOnly Property StartX As Double

    <Category("Hole Arrangement")>
    <DisplayName("Start Y")>
    Public ReadOnly Property StartY As Double

    <Category("Hole Arrangement")>
    <DisplayName("Hole Count")>
    Public ReadOnly Property Count As Integer

    <Category("Hole Arrangement")>
    <DisplayName("Primary Axis")>
    Public ReadOnly Property PrimaryAxis As String

    <Category("Hole Arrangement")>
    <DisplayName("X Quantity")>
    Public ReadOnly Property XCount As Nullable(Of Integer)

    <Category("Hole Arrangement")>
    <DisplayName("Y Quantity")>
    Public ReadOnly Property YCount As Nullable(Of Integer)

    <Category("Hole Arrangement")>
    <DisplayName("Spacing")>
    Public ReadOnly Property Spacing As Nullable(Of Double)

    <Category("Hole Arrangement")>
    <DisplayName("X Spacing")>
    Public ReadOnly Property XSpacing As Nullable(Of Double)

    <Category("Hole Arrangement")>
    <DisplayName("Y Spacing")>
    Public ReadOnly Property YSpacing As Nullable(Of Double)

    <Category("Hole Arrangement")>
    <DisplayName("Row Angle")>
    Public ReadOnly Property RowAngle As Nullable(Of Double)

    <Category("Hole Arrangement")>
    <DisplayName("Radius")>
    Public ReadOnly Property Radius As Nullable(Of Double)

    <Category("Hole Arrangement")>
    <DisplayName("Start Angle")>
    Public ReadOnly Property StartAngle As Nullable(Of Double)

    <Category("Hole Arrangement")>
    <DisplayName("Angle Increment")>
    Public ReadOnly Property IncrementAngle As Nullable(Of Double)

    <Category("Hole Arrangement")>
    <DisplayName("Keep Index Angle")>
    Public ReadOnly Property KeepIndexAngle As Nullable(Of Boolean)

    <Category("Punch Tool")>
    <DisplayName("NC Tool Number")>
    Public ReadOnly Property ToolNumber As Integer

    <Category("Punch Tool")>
    <DisplayName("Tool Description")>
    Public ReadOnly Property ToolDescription As String

    <Category("Punch Tool")>
    <DisplayName("Station Description")>
    Public ReadOnly Property StationDescription As String

    <Category("Tool Assignment")>
    <DisplayName("Tool Setup Member ID")>
    Public ReadOnly Property ToolSetupMemberID As Integer

    Public Sub New(feature As LineOfHolesFeature)

        Me.New(If(feature Is Nothing, CType(Nothing, Integer?), feature.ToolSetupMemberID))
        If feature Is Nothing Then Exit Sub

        Arrangement = If(feature.Direction = HoleRepeatDirection.Y, "Row In Y", "Row In X")
        StartX = feature.StartX
        StartY = feature.StartY
        Count = feature.Count
        Spacing = feature.Spacing

    End Sub

    Public Sub New(feature As LineOfHolesAtAngleNormalFeature)

        Me.New(If(feature Is Nothing, CType(Nothing, Integer?), feature.ToolSetupMemberID))
        If feature Is Nothing Then Exit Sub

        Arrangement = "At Angle / Dist Normal"
        StartX = feature.StartX
        StartY = feature.StartY
        Count = feature.Count
        Spacing = feature.Spacing
        RowAngle = feature.Angle

    End Sub

    Public Sub New(feature As LineOfHolesAtAngleParallelFeature)

        Me.New(If(feature Is Nothing, CType(Nothing, Integer?), feature.ToolSetupMemberID))
        If feature Is Nothing Then Exit Sub

        Arrangement = "At Angle / Dist Parallel"
        StartX = feature.StartX
        StartY = feature.StartY
        Count = feature.Count
        XSpacing = feature.XSpacing
        YSpacing = feature.YSpacing

    End Sub

    Public Sub New(feature As GridOfHolesFeature)

        Me.New(If(feature Is Nothing, CType(Nothing, Integer?), feature.ToolSetupMemberID))
        If feature Is Nothing Then Exit Sub

        Arrangement = "Grid"
        StartX = feature.StartX
        StartY = feature.StartY
        XCount = feature.XCount
        YCount = feature.YCount
        Dim baseCount As Long = CLng(feature.XCount) * CLng(feature.YCount)
        If feature.XCount > 0 AndAlso feature.YCount > 0 AndAlso baseCount <= Integer.MaxValue Then
            Count = CInt(baseCount)
        End If
        XSpacing = feature.XSpacing
        YSpacing = feature.YSpacing
        PrimaryAxis = If(feature.PrimaryAxis = HoleRepeatDirection.Y, "Y-Axis", "X-Axis")

    End Sub

    Public Sub New(feature As BoltHoleCircleFeature)
        Me.New(If(feature Is Nothing, CType(Nothing, Integer?), feature.ToolSetupMemberID))
        If feature Is Nothing Then Exit Sub

        Arrangement = "Bolt Hole Circle"
        StartX = feature.CenterX
        StartY = feature.CenterY
        Count = feature.Count
        Radius = feature.Radius
        StartAngle = feature.StartAngle
        IncrementAngle = feature.IncrementAngle
        KeepIndexAngle = feature.KeepIndexAngle
    End Sub

    Private Sub New(memberID As Integer?)

        If Not memberID.HasValue Then Exit Sub
        ToolSetupMemberID = memberID.Value

        ToolDescription = "Not Found"
        StationDescription = "Not Found"

        If AppData.ToolSetupMembers Is Nothing Then Exit Sub

        Dim member = AppData.ToolSetupMembers.
            FirstOrDefault(
                Function(m) m.ID = ToolSetupMemberID)

        If member Is Nothing Then Exit Sub

        If AppData.StationList IsNot Nothing Then

            Dim station = AppData.StationList.
                FirstOrDefault(
                    Function(s) s.ID = member.StationID)

            If station IsNot Nothing Then
                ToolNumber = station.NCCodeNumber
                StationDescription = station.Description
            End If

        End If

        If AppData.ToolCrib IsNot Nothing Then

            Dim tool = AppData.ToolCrib.
                FirstOrDefault(
                    Function(t) t.ID = member.ToolID)

            If tool IsNot Nothing Then
                ToolDescription = tool.Description
            End If

        End If

    End Sub

End Class
