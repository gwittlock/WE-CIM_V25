Imports FabV25_WIN8.ToolShapes
Imports System.Linq

Public NotInheritable Class HolePatternGeometry

    Private Sub New()
    End Sub

    ' Manufacturing coordinates remain Double until the UI display boundary.
    ' Row direction controls the hole axis; repeat direction is independent.
    Public Shared Function GetLineOfHolesPoints(
        row As LineOfHolesFeature,
        sheetXExtent As Double,
        sheetYExtent As Double) As List(Of PointD)

        Dim points As New List(Of PointD)

        If row Is Nothing OrElse row.Count <= 0 Then
            Return points
        End If

        Dim repeatCount As Integer =
            Math.Max(1, row.Parameters.RepeatCount)

        Dim baseStartX As Double = row.StartX
        Dim baseStartY As Double = row.StartY
        Dim isRowY As Boolean = row.Direction = HoleRepeatDirection.Y

        If row.Parameters.Centered Then

            ' Center along the row axis, including repeats along that axis.
            Dim patternSpan As Double = (row.Count - 1) * row.Spacing
            If row.Parameters.RepeatDirection = row.Direction Then
                patternSpan += (repeatCount - 1) * row.Parameters.Gap
            End If

            If isRowY Then
                baseStartY = (sheetYExtent - patternSpan) / 2.0
            Else
                baseStartX = (sheetXExtent - patternSpan) / 2.0
            End If

        End If

        For repeatIndex As Integer = 0 To repeatCount - 1

            Dim rowStartX As Double = baseStartX
            Dim rowStartY As Double = baseStartY

            Select Case row.Parameters.RepeatDirection

                Case HoleRepeatDirection.X
                    rowStartX += repeatIndex * row.Parameters.Gap

                Case HoleRepeatDirection.Y
                    rowStartY += repeatIndex * row.Parameters.Gap

            End Select

            For holeIndex As Integer = 0 To row.Count - 1

                Dim holeX As Double = If(isRowY,
                    rowStartX, rowStartX + holeIndex * row.Spacing)
                Dim holeY As Double = If(isRowY,
                    rowStartY + holeIndex * row.Spacing, rowStartY)

                points.Add(New PointD(
                    holeX,
                    holeY))

                If row.Parameters.XMirror Then

                    Dim mirroredX As Double =
                        sheetXExtent - holeX

                    If Math.Abs(mirroredX - holeX) > 0.000001 Then
                        points.Add(New PointD(
                            mirroredX,
                            holeY))
                    End If

                End If

                If row.Parameters.YMirror Then

                    Dim mirroredY As Double =
                        sheetYExtent - holeY

                    If Math.Abs(mirroredY - holeY) > 0.000001 Then
                        points.Add(New PointD(
                            holeX,
                            mirroredY))
                    End If

                End If

                If row.Parameters.XMirror AndAlso
                   row.Parameters.YMirror Then

                    Dim mirroredX As Double =
                        sheetXExtent - holeX

                    Dim mirroredY As Double =
                        sheetYExtent - holeY

                    If Math.Abs(mirroredX - holeX) > 0.000001 AndAlso
                       Math.Abs(mirroredY - holeY) > 0.000001 Then

                        points.Add(New PointD(
                            mirroredX,
                            mirroredY))
                    End If

                End If

            Next

        Next

        Return points

    End Function


    ' Central dispatch for parameterized hole arrangements.
    Public Shared Function IsHoleArrangement(feature As MachiningFeature) As Boolean
        Return TypeOf feature Is LineOfHolesFeature OrElse
               TypeOf feature Is LineOfHolesAtAngleNormalFeature OrElse
               TypeOf feature Is LineOfHolesAtAngleParallelFeature OrElse
               TypeOf feature Is GridOfHolesFeature OrElse
               TypeOf feature Is BoltHoleCircleFeature
    End Function

    Public Shared Function GetArrangementPoints(
        feature As MachiningFeature,
        sheetXExtent As Double,
        sheetYExtent As Double) As List(Of PointD)

        If TypeOf feature Is LineOfHolesFeature Then
            Return GetLineOfHolesPoints(DirectCast(feature, LineOfHolesFeature),
                                        sheetXExtent, sheetYExtent)
        End If

        If TypeOf feature Is LineOfHolesAtAngleNormalFeature Then
            Return GetAngleNormalPoints(DirectCast(feature, LineOfHolesAtAngleNormalFeature))
        End If

        If TypeOf feature Is LineOfHolesAtAngleParallelFeature Then
            Return GetAngleParallelPoints(DirectCast(feature, LineOfHolesAtAngleParallelFeature))
        End If

        If TypeOf feature Is GridOfHolesFeature Then
            Return GetGridPoints(DirectCast(feature, GridOfHolesFeature),
                                 sheetXExtent, sheetYExtent)
        End If

        If TypeOf feature Is BoltHoleCircleFeature Then
            Return GetBoltHoleCirclePoints(DirectCast(feature, BoltHoleCircleFeature))
        End If

        Return New List(Of PointD)()
    End Function

    Public Shared Function GetArrangementOrientation(feature As MachiningFeature,
                                                     Optional hitIndex As Integer = 0) As Double
        If TypeOf feature Is LineOfHolesFeature Then
            Return DirectCast(feature, LineOfHolesFeature).Parameters.Orientation
        End If
        If TypeOf feature Is LineOfHolesAtAngleNormalFeature Then
            Dim row = DirectCast(feature, LineOfHolesAtAngleNormalFeature)
            If row.Parameters IsNot Nothing Then Return row.Parameters.Orientation
        End If
        If TypeOf feature Is LineOfHolesAtAngleParallelFeature Then
            Dim row = DirectCast(feature, LineOfHolesAtAngleParallelFeature)
            If row.Parameters IsNot Nothing Then Return row.Parameters.Orientation
        End If
        If TypeOf feature Is GridOfHolesFeature Then
            Dim grid = DirectCast(feature, GridOfHolesFeature)
            If grid.Parameters IsNot Nothing Then Return grid.Parameters.Orientation
        End If
        If TypeOf feature Is BoltHoleCircleFeature Then
            Dim bolt = DirectCast(feature, BoltHoleCircleFeature)
            If bolt.Parameters IsNot Nothing Then
                If bolt.KeepIndexAngle Then
                    Return bolt.Parameters.Orientation + GetBoltRadialAngle(bolt, hitIndex)
                End If
                Return bolt.Parameters.Orientation
            End If
        End If
        Return 0.0
    End Function

    Public Shared Function IsFinite(value As Double) As Boolean
        Return Not Double.IsNaN(value) AndAlso Not Double.IsInfinity(value)
    End Function

    ' Normal spacing is the true center-to-center distance along the row.
    ' The row direction does not change the tool index angle.
    Public Shared Function IsValidAngleNormal(row As LineOfHolesAtAngleNormalFeature) As Boolean
        If row Is Nothing OrElse row.Count <= 0 OrElse row.Parameters Is Nothing Then Return False
        If Not IsFinite(row.StartX) OrElse Not IsFinite(row.StartY) OrElse
           Not IsFinite(row.Spacing) OrElse Not IsFinite(row.Angle) OrElse
           Not IsFinite(row.Parameters.Orientation) OrElse
           row.Spacing < 0.0 OrElse (row.Count > 1 AndAlso row.Spacing = 0.0) Then Return False

        Dim radians As Double = (row.Angle Mod 360.0) * Math.PI / 180.0
        Dim dx As Double = row.Spacing * Math.Cos(radians)
        Dim dy As Double = row.Spacing * Math.Sin(radians)

        Return IsFinite(row.StartX + (row.Count - 1) * dx) AndAlso
               IsFinite(row.StartY + (row.Count - 1) * dy)
    End Function

    Public Shared Function GetAngleNormalPoints(
        row As LineOfHolesAtAngleNormalFeature) As List(Of PointD)

        Dim points As New List(Of PointD)()
        If Not IsValidAngleNormal(row) Then Return points

        Dim radians As Double = (row.Angle Mod 360.0) * Math.PI / 180.0
        Dim dx As Double = row.Spacing * Math.Cos(radians)
        Dim dy As Double = row.Spacing * Math.Sin(radians)

        For i As Integer = 0 To row.Count - 1
            points.Add(New PointD(row.StartX + i * dx, row.StartY + i * dy))
        Next
        Return points
    End Function

    ' Parallel spacing consists of independent signed X and Y increments.
    Public Shared Function IsValidAngleParallel(row As LineOfHolesAtAngleParallelFeature) As Boolean
        If row Is Nothing OrElse row.Count <= 0 OrElse row.Parameters Is Nothing Then Return False
        If Not IsFinite(row.StartX) OrElse Not IsFinite(row.StartY) OrElse
           Not IsFinite(row.XSpacing) OrElse Not IsFinite(row.YSpacing) OrElse
           Not IsFinite(row.Parameters.Orientation) OrElse
           (row.Count > 1 AndAlso row.XSpacing = 0.0 AndAlso row.YSpacing = 0.0) Then Return False

        Return IsFinite(row.StartX + (row.Count - 1) * row.XSpacing) AndAlso
               IsFinite(row.StartY + (row.Count - 1) * row.YSpacing)
    End Function

    Public Shared Function GetAngleParallelPoints(
        row As LineOfHolesAtAngleParallelFeature) As List(Of PointD)

        Dim points As New List(Of PointD)()
        If Not IsValidAngleParallel(row) Then Return points

        For i As Integer = 0 To row.Count - 1
            points.Add(New PointD(row.StartX + i * row.XSpacing,
                                  row.StartY + i * row.YSpacing))
        Next
        Return points
    End Function

    ' Grid positions are independent of traversal. The primary axis determines
    ' which direction is punched first; successive rows/columns reverse.
    Public Shared Function IsValidGrid(grid As GridOfHolesFeature,
                                       sheetXExtent As Double,
                                       sheetYExtent As Double) As Boolean
        If grid Is Nothing OrElse grid.Parameters Is Nothing OrElse
           grid.XCount <= 0 OrElse grid.YCount <= 0 Then Return False

        If grid.PrimaryAxis <> HoleRepeatDirection.X AndAlso
           grid.PrimaryAxis <> HoleRepeatDirection.Y Then Return False

        If Not IsFinite(grid.StartX) OrElse Not IsFinite(grid.StartY) OrElse
           Not IsFinite(grid.XSpacing) OrElse Not IsFinite(grid.YSpacing) OrElse
           Not IsFinite(grid.Parameters.Orientation) OrElse
           (grid.XCount > 1 AndAlso grid.XSpacing = 0.0) OrElse
           (grid.YCount > 1 AndAlso grid.YSpacing = 0.0) Then Return False

        Dim lastX As Double = grid.StartX + (grid.XCount - 1) * grid.XSpacing
        Dim lastY As Double = grid.StartY + (grid.YCount - 1) * grid.YSpacing
        If Not IsFinite(lastX) OrElse Not IsFinite(lastY) Then Return False

        Dim copies As Integer = 1
        If grid.Parameters.XMirror Then
            If Not IsFinite(sheetXExtent - grid.StartX) OrElse
               Not IsFinite(sheetXExtent - lastX) Then Return False
            copies *= 2
        End If
        If grid.Parameters.YMirror Then
            If Not IsFinite(sheetYExtent - grid.StartY) OrElse
               Not IsFinite(sheetYExtent - lastY) Then Return False
            copies *= 2
        End If

        ' Guard the hit count before allocating the arrangement.
        Return CLng(grid.XCount) * CLng(grid.YCount) <= Integer.MaxValue \ copies
    End Function

    Public Shared Function GetGridPoints(grid As GridOfHolesFeature,
                                         sheetXExtent As Double,
                                         sheetYExtent As Double) As List(Of PointD)
        Dim points As New List(Of PointD)()
        If Not IsValidGrid(grid, sheetXExtent, sheetYExtent) Then Return points

        Dim primaryX As Boolean = grid.PrimaryAxis = HoleRepeatDirection.X
        Dim primaryCount As Integer = If(primaryX, grid.XCount, grid.YCount)
        Dim secondaryCount As Integer = If(primaryX, grid.YCount, grid.XCount)

        ' Keep each complete grid together in traversal order. Mirrored
        ' copies follow the same order, reflected about the sheet center.
        For copyIndex As Integer = 0 To 3
            Dim mirrorX As Boolean = (copyIndex And 1) <> 0
            Dim mirrorY As Boolean = (copyIndex And 2) <> 0
            If mirrorX AndAlso Not grid.Parameters.XMirror Then Continue For
            If mirrorY AndAlso Not grid.Parameters.YMirror Then Continue For

            For secondary As Integer = 0 To secondaryCount - 1
                For primary As Integer = 0 To primaryCount - 1
                    Dim primaryIndex As Integer = If(secondary Mod 2 = 0,
                                                     primary, primaryCount - 1 - primary)
                    Dim xIndex As Integer = If(primaryX, primaryIndex, secondary)
                    Dim yIndex As Integer = If(primaryX, secondary, primaryIndex)
                    Dim x As Double = grid.StartX + xIndex * grid.XSpacing
                    Dim y As Double = grid.StartY + yIndex * grid.YSpacing

                    If mirrorX Then
                        Dim reflectedX As Double = sheetXExtent - x
                        If Math.Abs(reflectedX - x) <= 0.000001 Then Continue For
                        x = reflectedX
                    End If
                    If mirrorY Then
                        Dim reflectedY As Double = sheetYExtent - y
                        If Math.Abs(reflectedY - y) <= 0.000001 Then Continue For
                        y = reflectedY
                    End If
                    points.Add(New PointD(x, y))
                Next
            Next
        Next
        Return points
    End Function

    ' V24: the Start Pt is the circle center. Positive increments are CCW.
    ' Keep Index Angle=True adds the radial angle to the operator's index angle.
    Private Shared Function GetBoltRadialAngle(bolt As BoltHoleCircleFeature,
                                               hitIndex As Integer) As Double
        Return bolt.StartAngle + hitIndex * bolt.IncrementAngle
    End Function

    Public Shared Function IsValidBoltHoleCircle(bolt As BoltHoleCircleFeature) As Boolean
        If bolt Is Nothing OrElse bolt.Parameters Is Nothing OrElse bolt.Count <= 0 Then Return False
        If Not IsFinite(bolt.CenterX) OrElse Not IsFinite(bolt.CenterY) OrElse
           Not IsFinite(bolt.Radius) OrElse bolt.Radius <= 0.0 OrElse
           Not IsFinite(bolt.StartAngle) OrElse Not IsFinite(bolt.IncrementAngle) OrElse
           Not IsFinite(bolt.Parameters.Orientation) OrElse
           (bolt.Count > 1 AndAlso bolt.IncrementAngle Mod 360.0 = 0.0) Then Return False

        Dim lastAngle As Double = GetBoltRadialAngle(bolt, bolt.Count - 1)
        If Not IsFinite(lastAngle) Then Return False
        If bolt.KeepIndexAngle AndAlso
           (Not IsFinite(bolt.Parameters.Orientation + bolt.StartAngle) OrElse
            Not IsFinite(bolt.Parameters.Orientation + lastAngle)) Then Return False

        Return IsFinite(bolt.CenterX - bolt.Radius) AndAlso IsFinite(bolt.CenterX + bolt.Radius) AndAlso
               IsFinite(bolt.CenterY - bolt.Radius) AndAlso IsFinite(bolt.CenterY + bolt.Radius)
    End Function

    Public Shared Function GetBoltHoleCirclePoints(bolt As BoltHoleCircleFeature) As List(Of PointD)
        Dim points As New List(Of PointD)()
        If Not IsValidBoltHoleCircle(bolt) Then Return points

        For i As Integer = 0 To bolt.Count - 1
            Dim radians As Double = (GetBoltRadialAngle(bolt, i) Mod 360.0) * Math.PI / 180.0
            points.Add(New PointD(bolt.CenterX + bolt.Radius * Math.Cos(radians),
                                  bolt.CenterY + bolt.Radius * Math.Sin(radians)))
        Next
        Return points
    End Function

    Public Shared Sub TestRowInXPrecision()

        Dim passed As Integer = 0
        Dim failed As Integer = 0
        Dim check As Action(Of String, Boolean) =
            Sub(description, success)
                If success Then
                    passed += 1
                Else
                    failed += 1
                End If
                System.Diagnostics.Debug.WriteLine($"{If(success, "PASS", "FAIL")} | {description}")
            End Sub

        System.Diagnostics.Debug.WriteLine("===== ROW IN X PRECISION TEST =====")

        Dim row As New LineOfHolesFeature With {
            .StartX = 1000000.123456789,
            .StartY = 2.234567891,
            .Count = 3,
            .Spacing = 0.000123456789,
            .Direction = HoleRepeatDirection.X
        }
        Dim points = GetLineOfHolesPoints(row, 2000000.0, 20.0)
        check("Row X - zero repeat count produces one row", points.Count = 3)
        check("Row X - exact double start coordinates",
              points.Count = 3 AndAlso
              points(0).X = row.StartX AndAlso points(0).Y = row.StartY)
        check("Row X - tiny pitch retained at large X",
              points.Count = 3 AndAlso
              Math.Abs(points(1).X - points(0).X - row.Spacing) < 0.000000001)
        check("Row X - last hole position",
              points.Count = 3 AndAlso
              points(2).X = row.StartX + 2.0 * row.Spacing)

        row.StartX = 2.0
        row.StartY = 3.0
        row.Count = 2
        row.Spacing = 0.5
        row.Parameters.RepeatCount = 2
        row.Parameters.Gap = 4.0

        row.Parameters.RepeatDirection = HoleRepeatDirection.X
        points = GetLineOfHolesPoints(row, 20.0, 10.0)
        check("Row X - repeat along X",
              points.Count = 4 AndAlso points(2).X = 6.0 AndAlso points(2).Y = 3.0)
        row.Parameters.RepeatDirection = HoleRepeatDirection.Y
        points = GetLineOfHolesPoints(row, 20.0, 10.0)
        check("Row X - repeat along Y",
              points.Count = 4 AndAlso points(2).X = 2.0 AndAlso points(2).Y = 7.0)

        row.Parameters.Centered = True
        points = GetLineOfHolesPoints(row, 20.0, 10.0)
        check("Row X - center with Y repeat",
              points.Count = 4 AndAlso points(0).X = 9.75 AndAlso points(2).X = 9.75)
        row.Parameters.RepeatDirection = HoleRepeatDirection.X
        points = GetLineOfHolesPoints(row, 20.0, 10.0)
        check("Row X - center includes X repeat span",
              points.Count = 4 AndAlso points(0).X = 7.75 AndAlso points(3).X = 12.25)

        row.Parameters.Centered = False
        row.Parameters.RepeatCount = 1
        row.Count = 1
        row.Parameters.XMirror = True
        row.Parameters.YMirror = True
        points = GetLineOfHolesPoints(row, 20.0, 10.0)
        check("Row X - mirror X", points.Count = 4 AndAlso points(1).X = 18.0 AndAlso points(1).Y = 3.0)
        check("Row X - mirror Y", points.Count = 4 AndAlso points(2).X = 2.0 AndAlso points(2).Y = 7.0)
        check("Row X - combined mirrors", points.Count = 4 AndAlso points(3).X = 18.0 AndAlso points(3).Y = 7.0)
        row.StartX = 10.0
        row.StartY = 5.0
        points = GetLineOfHolesPoints(row, 20.0, 10.0)
        check("Row X - mirror on sheet center does not duplicate", points.Count = 1)

        row.Count = 0
        check("Row X - no holes for zero quantity", GetLineOfHolesPoints(row, 20.0, 10.0).Count = 0)
        check("Row X - null feature", GetLineOfHolesPoints(Nothing, 20.0, 10.0).Count = 0)

        Dim legacyParameters =
            Newtonsoft.Json.Linq.JObject.Parse("{""Orientation"":90}").
                ToObject(Of HolePatternParameters)()
        check("Legacy hole parameters - integer angle preserved",
              legacyParameters.Orientation = 90.0)
        check("Legacy hole parameters - absent Canned Cycle defaults false",
              Not legacyParameters.CannedCycle)

        Dim savedRow As New LineOfHolesFeature With {
            .ID = 123,
            .FeatureType = MachiningFeatureType.LineOfHoles,
            .Description = "Row In X",
            .StartX = 2.0,
            .StartY = 3.0,
            .Count = 3,
            .Spacing = 0.75,
            .Direction = HoleRepeatDirection.X
        }
        savedRow.Parameters.Orientation = 37.125
        savedRow.Parameters.CannedCycle = True
        Dim record = MachiningFeatureMapper.ToRecord(savedRow)
        ' Exercise the same JObject parameter path used by MM3 loading.
        record.Data("Parameters") =
            Newtonsoft.Json.Linq.JObject.FromObject(record.Data("Parameters"))
        Dim restored = MachiningFeatureMapper.FromLineOfHolesRecord(record, Nothing)
        check("Row X mapper - fractional orientation preserved",
              restored.Parameters.Orientation = 37.125)
        check("Row X mapper - Canned Cycle true preserved",
              restored.Parameters.CannedCycle)
        check("Row X mapper - feature identity preserved",
              restored.ID = savedRow.ID AndAlso restored.Count = savedRow.Count)
        savedRow.Parameters.CannedCycle = False
        record = MachiningFeatureMapper.ToRecord(savedRow)
        record.Data("Parameters") =
            Newtonsoft.Json.Linq.JObject.FromObject(record.Data("Parameters"))
        restored = MachiningFeatureMapper.FromLineOfHolesRecord(record, Nothing)
        check("Row X mapper - Canned Cycle false preserved",
              Not restored.Parameters.CannedCycle)

        ' Window selection uses actual tool profiles, not their bounding boxes.
        Dim roundProfile = (New RoundToolShape(2.0)).CuttingProfile
        Dim oneCenter As New List(Of PointD) From {New PointD(10.0, 10.0)}
        Dim twoCenters As New List(Of PointD) From {
            New PointD(10.0, 10.0), New PointD(14.0, 10.0)}
        Dim match As Func(Of IPath2D, List(Of PointD), Double, System.Drawing.RectangleF, Boolean, Boolean) =
            Function(profile, locations, angle, rect, reverse)
                Return SelectionManager.HoleArrangementMatchesWindow(profile, locations, angle, rect, reverse)
            End Function

        check("Window - round fully enclosed",
              match(roundProfile, oneCenter, 0.0, New System.Drawing.RectangleF(8.5F, 8.5F, 3.0F, 3.0F), False))
        check("Window - round arc extrema not enclosed",
              Not match(roundProfile, oneCenter, 0.0, New System.Drawing.RectangleF(8.5F, 9.5F, 3.0F, 1.0F), False))
        check("Window - reverse crosses round boundary",
              match(roundProfile, oneCenter, 0.0, New System.Drawing.RectangleF(10.9F, 9.8F, 0.3F, 0.4F), True))
        check("Window - reverse entirely inside round profile",
              match(roundProfile, oneCenter, 0.0, New System.Drawing.RectangleF(9.9F, 9.9F, 0.2F, 0.2F), True))
        check("Window - reverse misses round bounding-box corner",
              Not match(roundProfile, oneCenter, 0.0, New System.Drawing.RectangleF(10.8F, 10.8F, 0.1F, 0.1F), True))

        Dim rectangleProfile As New Path2D()
        Dim corners As PointD() = {
            New PointD(-2.0, -0.5), New PointD(2.0, -0.5),
            New PointD(2.0, 0.5), New PointD(-2.0, 0.5)}
        For i As Integer = 0 To corners.Length - 1
            rectangleProfile.Add(New LineSegment2D(corners(i), corners((i + 1) Mod corners.Length)))
        Next
        check("Window - rotated rectangle fully enclosed",
              match(rectangleProfile, oneCenter, 45.0, New System.Drawing.RectangleF(8.1F, 8.1F, 3.8F, 3.8F), False))
        check("Window - rotated rectangle not fully enclosed",
              Not match(rectangleProfile, oneCenter, 45.0, New System.Drawing.RectangleF(8.5F, 8.5F, 3.0F, 3.0F), False))
        check("Window - reverse intersects rotated rectangle edge",
              match(rectangleProfile, oneCenter, 45.0, New System.Drawing.RectangleF(11.0F, 11.3F, 0.3F, 0.3F), True))
        check("Window - reverse misses rotated rectangle bounding-box corner",
              Not match(rectangleProfile, oneCenter, 45.0, New System.Drawing.RectangleF(11.1F, 8.7F, 0.2F, 0.2F), True))
        ' A concave custom profile must not select empty space in its notch.
        Dim concaveProfile As New Path2D()
        Dim concaveCorners As PointD() = {
            New PointD(-2.0, -2.0), New PointD(2.0, -2.0),
            New PointD(2.0, -1.0), New PointD(-1.0, -1.0),
            New PointD(-1.0, 1.0), New PointD(2.0, 1.0),
            New PointD(2.0, 2.0), New PointD(-2.0, 2.0)}
        For i As Integer = 0 To concaveCorners.Length - 1
            concaveProfile.Add(New LineSegment2D(concaveCorners(i),
                concaveCorners((i + 1) Mod concaveCorners.Length)))
        Next
        check("Window - reverse misses concave CTG notch",
              Not match(concaveProfile, oneCenter, 0.0, New System.Drawing.RectangleF(10.5F, 9.5F, 1.0F, 1.0F), True))
        check("Window - reverse touches concave CTG edge",
              match(concaveProfile, oneCenter, 0.0, New System.Drawing.RectangleF(8.9F, 9.5F, 0.2F, 1.0F), True))
        check("Window - concave CTG fully enclosed",
              match(concaveProfile, oneCenter, 0.0, New System.Drawing.RectangleF(7.5F, 7.5F, 5.0F, 5.0F), False))

        check("Window - forward must enclose every row hit",
              Not match(roundProfile, twoCenters, 0.0, New System.Drawing.RectangleF(8.5F, 8.5F, 3.0F, 3.0F), False))
        check("Window - forward enclosing whole row",
              match(roundProfile, twoCenters, 0.0, New System.Drawing.RectangleF(8.5F, 8.5F, 7.0F, 3.0F), False))
        check("Window - reverse touching any row hit",
              match(roundProfile, twoCenters, 0.0, New System.Drawing.RectangleF(14.9F, 9.9F, 0.2F, 0.2F), True))
        check("Window - reverse between separate row hits misses",
              Not match(roundProfile, twoCenters, 0.0, New System.Drawing.RectangleF(11.8F, 9.8F, 0.4F, 0.4F), True))
        check("Window - empty arrangement does not match",
              Not match(roundProfile, New List(Of PointD)(), 0.0,
                        New System.Drawing.RectangleF(0.0F, 0.0F, 20.0F, 20.0F), False))

        ' A legacy Row In X may have Direction=Y from the old Accept routine.
        savedRow.Direction = HoleRepeatDirection.Y
        savedRow.Parameters.RepeatDirection = HoleRepeatDirection.Y
        savedRow.Parameters.RepeatCount = 2
        savedRow.Parameters.Gap = 4.0
        record = MachiningFeatureMapper.ToRecord(savedRow)
        record.Data("Parameters") = Newtonsoft.Json.Linq.JObject.FromObject(record.Data("Parameters"))
        restored = MachiningFeatureMapper.FromLineOfHolesRecord(record, Nothing)
        points = GetLineOfHolesPoints(restored, 20.0, 10.0)
        check("Legacy Row X - row axis restored independently of repeat",
              restored.Direction = HoleRepeatDirection.X AndAlso
              restored.Parameters.RepeatDirection = HoleRepeatDirection.Y)
        check("Legacy Row X - original horizontal geometry retained",
              points.Count = 6 AndAlso points(1).X = 2.75 AndAlso points(1).Y = 3.0 AndAlso
              points(3).X = 2.0 AndAlso points(3).Y = 7.0)

        Dim rowY As New LineOfHolesFeature With {
            .ID = 124,
            .FeatureType = MachiningFeatureType.LineOfHoles,
            .Description = "Row In Y",
            .Direction = HoleRepeatDirection.Y,
            .StartX = 2.0,
            .StartY = 3.0,
            .Count = 3,
            .Spacing = 0.75
        }
        rowY.Parameters.RepeatDirection = HoleRepeatDirection.Y
        points = GetLineOfHolesPoints(rowY, 20.0, 10.0)
        check("Row Y - exact axis and quantity",
              points.Count = 3 AndAlso points(0).X = 2.0 AndAlso points(0).Y = 3.0 AndAlso
              points(2).X = 2.0 AndAlso points(2).Y = 4.5)
        rowY.Parameters.RepeatCount = 2
        rowY.Parameters.Gap = 4.0
        points = GetLineOfHolesPoints(rowY, 20.0, 10.0)
        check("Row Y - repeat along Y",
              points.Count = 6 AndAlso points(3).X = 2.0 AndAlso points(3).Y = 7.0)
        rowY.Parameters.RepeatDirection = HoleRepeatDirection.X
        points = GetLineOfHolesPoints(rowY, 20.0, 10.0)
        check("Row Y - repeat along X",
              points.Count = 6 AndAlso points(3).X = 6.0 AndAlso points(3).Y = 3.0 AndAlso
              points(5).X = 6.0 AndAlso points(5).Y = 4.5)

        rowY.Parameters.Centered = True
        points = GetLineOfHolesPoints(rowY, 20.0, 10.0)
        check("Row Y - centered along Y only with X repeat",
              points.Count = 6 AndAlso points(0).X = 2.0 AndAlso points(0).Y = 4.25 AndAlso
              points(5).X = 6.0 AndAlso points(5).Y = 5.75)
        rowY.Parameters.RepeatDirection = HoleRepeatDirection.Y
        points = GetLineOfHolesPoints(rowY, 20.0, 10.0)
        check("Row Y - centered including Y repeat span",
              points.Count = 6 AndAlso points(0).Y = 2.25 AndAlso points(5).Y = 7.75)

        rowY.Parameters.Centered = False
        rowY.Parameters.RepeatCount = 0
        rowY.Count = 1
        rowY.Parameters.XMirror = True
        rowY.Parameters.YMirror = True
        points = GetLineOfHolesPoints(rowY, 20.0, 10.0)
        check("Row Y - Mirror X",
              points.Count = 4 AndAlso points(1).X = 18.0 AndAlso points(1).Y = 3.0)
        check("Row Y - Mirror Y",
              points.Count = 4 AndAlso points(2).X = 2.0 AndAlso points(2).Y = 7.0)
        check("Row Y - combined mirrors",
              points.Count = 4 AndAlso points(3).X = 18.0 AndAlso points(3).Y = 7.0)
        rowY.StartX = 10.0
        rowY.StartY = 5.0
        points = GetLineOfHolesPoints(rowY, 20.0, 10.0)
        check("Row Y - centerline mirrors do not duplicate", points.Count = 1)

        rowY.StartY = 1000000.123456789
        rowY.Spacing = 0.000123456789
        rowY.Count = 3
        rowY.Parameters.XMirror = False
        rowY.Parameters.YMirror = False
        points = GetLineOfHolesPoints(rowY, 20.0, 2000000.0)
        check("Row Y - tiny pitch retained at large Y",
              points.Count = 3 AndAlso points(0).Y = rowY.StartY AndAlso
              Math.Abs(points(1).Y - points(0).Y - rowY.Spacing) < 0.000000001)

        rowY.StartX = 10.0
        rowY.StartY = 10.0
        rowY.Spacing = 4.0
        rowY.Count = 2
        rowY.Parameters.RepeatDirection = HoleRepeatDirection.X
        rowY.Parameters.Orientation = 37.125
        rowY.Parameters.CannedCycle = True
        record = MachiningFeatureMapper.ToRecord(rowY)
        record.Data("Parameters") = Newtonsoft.Json.Linq.JObject.FromObject(record.Data("Parameters"))
        Dim restoredY = MachiningFeatureMapper.FromLineOfHolesRecord(record, Nothing)
        points = GetLineOfHolesPoints(restoredY, 20.0, 20.0)
        check("Row Y mapper - row and repeat directions preserved",
              restoredY.Direction = HoleRepeatDirection.Y AndAlso
              restoredY.Parameters.RepeatDirection = HoleRepeatDirection.X)
        check("Row Y mapper - identity, orientation and canned cycle preserved",
              restoredY.ID = rowY.ID AndAlso restoredY.Description = "Row In Y" AndAlso
              restoredY.Parameters.Orientation = 37.125 AndAlso restoredY.Parameters.CannedCycle)
        check("Row Y mapper - vertical geometry preserved",
              points.Count = 2 AndAlso points(0).X = 10.0 AndAlso points(1).X = 10.0 AndAlso points(1).Y = 14.0)
        check("Row Y window - partial forward window rejected",
              Not match(roundProfile, points, 0.0, New System.Drawing.RectangleF(8.5F, 8.5F, 3.0F, 3.0F), False))
        check("Row Y window - whole arrangement enclosed",
              match(roundProfile, points, 0.0, New System.Drawing.RectangleF(8.5F, 8.5F, 3.0F, 7.0F), False))
        check("Row Y window - reverse touching second hole",
              match(roundProfile, points, 0.0, New System.Drawing.RectangleF(9.9F, 14.9F, 0.2F, 0.2F), True))

        Dim normal As New LineOfHolesAtAngleNormalFeature With {
            .ID = 304,
            .FeatureType = MachiningFeatureType.LineOfHolesAtAngleNormal,
            .Description = "At Angle / Dist Normal",
            .StartX = 1.0,
            .StartY = 1.0,
            .Count = 4,
            .Spacing = 0.75,
            .Angle = 45.0
        }
        normal.Parameters.Orientation = 12.375
        normal.Parameters.CannedCycle = True

        points = GetArrangementPoints(normal, 20.0, 20.0)
        check("Angle Normal - arrangement recognized", IsHoleArrangement(normal))
        check("Angle Normal - four holes", points.Count = 4)
        check("Angle Normal - exact start point", points.Count = 4 AndAlso
              points(0).X = 1.0 AndAlso points(0).Y = 1.0)
        check("Angle Normal - 45 degree projected pitch", points.Count = 4 AndAlso
              Math.Abs(points(1).X - 1.5303300858899106) < 0.000000001 AndAlso
              Math.Abs(points(1).Y - 1.5303300858899106) < 0.000000001)
        check("Angle Normal - true center distance", points.Count = 4 AndAlso
              Math.Abs(Math.Sqrt((points(1).X - points(0).X) ^ 2 +
                                (points(1).Y - points(0).Y) ^ 2) - 0.75) < 0.000000001)
        check("Angle Normal - final hit", points.Count = 4 AndAlso
              Math.Abs(points(3).X - 2.590990257669732) < 0.000000001 AndAlso
              Math.Abs(points(3).Y - 2.590990257669732) < 0.000000001)
        check("Angle Normal - independent tool orientation",
              GetArrangementOrientation(normal) = 12.375)
        normal.Angle = 0.0
        points = GetAngleNormalPoints(normal)
        check("Angle Normal - horizontal row", points.Count = 4 AndAlso
              points(3).X = 3.25 AndAlso points(3).Y = 1.0)
        normal.Angle = 90.0
        points = GetAngleNormalPoints(normal)
        check("Angle Normal - vertical row", points.Count = 4 AndAlso
              Math.Abs(points(3).X - 1.0) < 0.000000001 AndAlso points(3).Y = 3.25)
        normal.Angle = -45.0
        points = GetAngleNormalPoints(normal)
        check("Angle Normal - negative angle", points.Count = 4 AndAlso
              points(1).X > 1.0 AndAlso points(1).Y < 1.0)
        normal.Angle = 135.0
        points = GetAngleNormalPoints(normal)
        check("Angle Normal - second quadrant", points.Count = 4 AndAlso
              points(1).X < 1.0 AndAlso points(1).Y > 1.0)
        normal.StartX = 1000000.123456789
        normal.StartY = 1000000.234567891
        normal.Angle = 30.0
        normal.Spacing = 0.000123456789
        points = GetAngleNormalPoints(normal)
        check("Angle Normal - Double coordinates at large origin", points.Count = 4 AndAlso
              points(0).X = normal.StartX AndAlso points(0).Y = normal.StartY AndAlso
              Math.Abs(points(1).X - points(0).X - normal.Spacing * Math.Cos(Math.PI / 6.0)) < 0.000000001 AndAlso
              Math.Abs(points(1).Y - points(0).Y - normal.Spacing * 0.5) < 0.000000001)
        normal.Count = 0
        check("Angle Normal - zero quantity rejected", GetAngleNormalPoints(normal).Count = 0)
        normal.Count = 4
        normal.Spacing = 0.0
        check("Angle Normal - zero pitch rejected for multiple hits", GetAngleNormalPoints(normal).Count = 0)
        normal.Count = 1
        check("Angle Normal - one hit permits zero spacing", GetAngleNormalPoints(normal).Count = 1)
        normal.Count = 4
        normal.Spacing = -1.0
        check("Angle Normal - negative pitch rejected", GetAngleNormalPoints(normal).Count = 0)
        normal.Spacing = 1.0
        normal.Angle = Double.NaN
        check("Angle Normal - nonfinite angle rejected", GetAngleNormalPoints(normal).Count = 0)
        normal.Angle = 45.0
        normal.StartX = 10.0
        normal.StartY = 10.0
        normal.Count = 2
        normal.Spacing = Math.Sqrt(32.0)
        ' These shared parameters have no UI or effect for SNCS 304.
        normal.Parameters.XMirror = True
        normal.Parameters.YMirror = True
        normal.Parameters.Centered = True
        normal.Parameters.RepeatCount = 3
        points = GetArrangementPoints(normal, 50.0, 50.0)
        check("Angle Normal - no mirror center or repeat", points.Count = 2 AndAlso
              points(0).X = 10.0 AndAlso points(0).Y = 10.0 AndAlso
              Math.Abs(points(1).X - 14.0) < 0.000000001 AndAlso
              Math.Abs(points(1).Y - 14.0) < 0.000000001)
        record = MachiningFeatureMapper.ToRecord(normal)
        record.Data("Parameters") = Newtonsoft.Json.Linq.JObject.FromObject(record.Data("Parameters"))
        Dim restoredNormal = MachiningFeatureMapper.FromLineOfHolesAtAngleNormalRecord(record, Nothing)
        check("Angle Normal mapper - identity and geometry preserved",
              restoredNormal.ID = normal.ID AndAlso restoredNormal.Description = normal.Description AndAlso
              restoredNormal.StartX = normal.StartX AndAlso restoredNormal.StartY = normal.StartY AndAlso
              restoredNormal.Count = normal.Count AndAlso restoredNormal.Spacing = normal.Spacing AndAlso
              restoredNormal.Angle = normal.Angle)
        check("Angle Normal mapper - orientation and canned cycle preserved",
              restoredNormal.Parameters.Orientation = 12.375 AndAlso restoredNormal.Parameters.CannedCycle)
        normal.Parameters.CannedCycle = False
        record = MachiningFeatureMapper.ToRecord(normal)
        record.Data("Parameters") = Newtonsoft.Json.Linq.JObject.FromObject(record.Data("Parameters"))
        check("Angle Normal mapper - canned cycle false preserved",
              Not MachiningFeatureMapper.FromLineOfHolesAtAngleNormalRecord(record, Nothing).Parameters.CannedCycle)
        points = GetArrangementPoints(restoredNormal, 50.0, 50.0)
        check("Angle Normal window - partial forward window rejected",
              Not match(roundProfile, points, 0.0, New System.Drawing.RectangleF(8.5F, 8.5F, 3.0F, 3.0F), False))
        check("Angle Normal window - whole arrangement enclosed",
              match(roundProfile, points, 0.0, New System.Drawing.RectangleF(8.5F, 8.5F, 7.0F, 7.0F), False))
        check("Angle Normal window - reverse touches second hit",
              match(roundProfile, points, 0.0, New System.Drawing.RectangleF(13.9F, 13.9F, 0.2F, 0.2F), True))

        Dim parallel As New LineOfHolesAtAngleParallelFeature With {
            .ID = 305,
            .FeatureType = MachiningFeatureType.LineOfHolesAtAngleParallel,
            .Description = "At Angle / Dist Parallel",
            .StartX = 1.0,
            .StartY = 1.0,
            .Count = 4,
            .XSpacing = 0.75,
            .YSpacing = 0.75
        }
        parallel.Parameters.Orientation = 33.125
        parallel.Parameters.CannedCycle = True

        points = GetArrangementPoints(parallel, 20.0, 20.0)
        check("Angle Parallel - arrangement recognized", IsHoleArrangement(parallel))
        check("Angle Parallel - four holes", points.Count = 4)
        check("Angle Parallel - exact start point", points.Count = 4 AndAlso
              points(0).X = 1.0 AndAlso points(0).Y = 1.0)
        check("Angle Parallel - separate axis pitch", points.Count = 4 AndAlso
              points(1).X = 1.75 AndAlso points(1).Y = 1.75)
        check("Angle Parallel - true diagonal distance", points.Count = 4 AndAlso
              Math.Abs(Math.Sqrt((points(1).X - points(0).X) ^ 2 +
                                (points(1).Y - points(0).Y) ^ 2) - Math.Sqrt(1.125)) < 0.000000001)
        check("Angle Parallel - final hit", points.Count = 4 AndAlso
              points(3).X = 3.25 AndAlso points(3).Y = 3.25)
        check("Angle Parallel - independent tool orientation", GetArrangementOrientation(parallel) = 33.125)

        parallel.XSpacing = -0.25
        parallel.YSpacing = 0.5
        points = GetAngleParallelPoints(parallel)
        check("Angle Parallel - unequal signed pitches", points.Count = 4 AndAlso
              points(3).X = 0.25 AndAlso points(3).Y = 2.5)
        parallel.YSpacing = -0.5
        points = GetAngleParallelPoints(parallel)
        check("Angle Parallel - both negative", points.Count = 4 AndAlso
              points(3).X = 0.25 AndAlso points(3).Y = -0.5)
        parallel.XSpacing = 0.0
        points = GetAngleParallelPoints(parallel)
        check("Angle Parallel - zero X gives vertical row", points.Count = 4 AndAlso
              points(3).X = 1.0 AndAlso points(3).Y = -0.5)
        parallel.XSpacing = 0.75
        parallel.YSpacing = 0.0
        points = GetAngleParallelPoints(parallel)
        check("Angle Parallel - zero Y gives horizontal row", points.Count = 4 AndAlso
              points(3).X = 3.25 AndAlso points(3).Y = 1.0)
        parallel.StartX = 1000000.123456789
        parallel.StartY = 1000000.234567891
        parallel.XSpacing = 0.000123456789
        parallel.YSpacing = -0.000234567891
        points = GetAngleParallelPoints(parallel)
        check("Angle Parallel - Double coordinates at large origin", points.Count = 4 AndAlso
              points(0).X = parallel.StartX AndAlso points(0).Y = parallel.StartY AndAlso
              Math.Abs(points(1).X - points(0).X - parallel.XSpacing) < 0.000000001 AndAlso
              Math.Abs(points(1).Y - points(0).Y - parallel.YSpacing) < 0.000000001)
        parallel.Count = 0
        check("Angle Parallel - zero quantity rejected", GetAngleParallelPoints(parallel).Count = 0)
        parallel.Count = 4
        parallel.XSpacing = 0.0
        parallel.YSpacing = 0.0
        check("Angle Parallel - both zero pitches rejected for multiple hits", GetAngleParallelPoints(parallel).Count = 0)
        parallel.Count = 1
        check("Angle Parallel - single hit permits zero pitches", GetAngleParallelPoints(parallel).Count = 1)
        parallel.Count = 4
        parallel.XSpacing = Double.NaN
        check("Angle Parallel - nonfinite X pitch rejected", GetAngleParallelPoints(parallel).Count = 0)
        parallel.XSpacing = 1.0
        parallel.YSpacing = Double.PositiveInfinity
        check("Angle Parallel - nonfinite Y pitch rejected", GetAngleParallelPoints(parallel).Count = 0)
        parallel.XSpacing = Double.MaxValue
        parallel.YSpacing = 1.0
        check("Angle Parallel - overflow rejected", GetAngleParallelPoints(parallel).Count = 0)
        parallel.StartX = 10.0
        parallel.StartY = 10.0
        parallel.Count = 2
        parallel.XSpacing = 4.0
        parallel.YSpacing = 4.0
        parallel.Parameters.XMirror = True
        parallel.Parameters.YMirror = True
        parallel.Parameters.Centered = True
        parallel.Parameters.RepeatCount = 3
        points = GetArrangementPoints(parallel, 50.0, 50.0)
        check("Angle Parallel - no mirror center or repeat", points.Count = 2 AndAlso
              points(0).X = 10.0 AndAlso points(0).Y = 10.0 AndAlso
              points(1).X = 14.0 AndAlso points(1).Y = 14.0)

        record = MachiningFeatureMapper.ToRecord(parallel)
        check("Angle Parallel mapper - stores X/Y pitches",
              record.Data.ContainsKey("XSpacing") AndAlso record.Data.ContainsKey("YSpacing") AndAlso
              Not record.Data.ContainsKey("Spacing") AndAlso Not record.Data.ContainsKey("Angle"))
        record.Data("Parameters") = Newtonsoft.Json.Linq.JObject.FromObject(record.Data("Parameters"))
        Dim restoredParallel = MachiningFeatureMapper.FromLineOfHolesAtAngleParallelRecord(record, Nothing)
        check("Angle Parallel mapper - identity and geometry preserved",
              restoredParallel.ID = parallel.ID AndAlso restoredParallel.Description = parallel.Description AndAlso
              restoredParallel.StartX = parallel.StartX AndAlso restoredParallel.StartY = parallel.StartY AndAlso
              restoredParallel.Count = parallel.Count AndAlso restoredParallel.XSpacing = parallel.XSpacing AndAlso
              restoredParallel.YSpacing = parallel.YSpacing)
        check("Angle Parallel mapper - orientation and canned cycle preserved",
              restoredParallel.Parameters.Orientation = 33.125 AndAlso restoredParallel.Parameters.CannedCycle)
        parallel.Parameters.CannedCycle = False
        record = MachiningFeatureMapper.ToRecord(parallel)
        record.Data("Parameters") = Newtonsoft.Json.Linq.JObject.FromObject(record.Data("Parameters"))
        check("Angle Parallel mapper - canned cycle false preserved",
              Not MachiningFeatureMapper.FromLineOfHolesAtAngleParallelRecord(record, Nothing).Parameters.CannedCycle)

        record.Data.Remove("XSpacing")
        record.Data.Remove("YSpacing")
        record.Data("Spacing") = 0.75
        record.Data("Angle") = -45.0
        Dim legacyParallel = MachiningFeatureMapper.FromLineOfHolesAtAngleParallelRecord(record, Nothing)
        check("Angle Parallel mapper - legacy polar spacing converted",
              Math.Abs(legacyParallel.XSpacing - 0.5303300858899106) < 0.000000001 AndAlso
              Math.Abs(legacyParallel.YSpacing + 0.5303300858899106) < 0.000000001)
        record.Data("XSpacing") = 0.75
        Dim partialRejected As Boolean = False
        Try
            MachiningFeatureMapper.FromLineOfHolesAtAngleParallelRecord(record, Nothing)
        Catch ex As InvalidOperationException
            partialRejected = True
        End Try
        check("Angle Parallel mapper - incomplete new axis record rejected", partialRejected)

        points = GetArrangementPoints(restoredParallel, 50.0, 50.0)
        check("Angle Parallel window - partial forward window rejected",
              Not match(roundProfile, points, 0.0, New System.Drawing.RectangleF(8.5F, 8.5F, 3.0F, 3.0F), False))
        check("Angle Parallel window - whole arrangement enclosed",
              match(roundProfile, points, 0.0, New System.Drawing.RectangleF(8.5F, 8.5F, 7.0F, 7.0F), False))
        check("Angle Parallel window - reverse touches second hit",
              match(roundProfile, points, 0.0, New System.Drawing.RectangleF(13.9F, 13.9F, 0.2F, 0.2F), True))
        check("Angle Parallel window - reverse between hits misses",
              Not match(roundProfile, points, 0.0, New System.Drawing.RectangleF(11.9F, 11.9F, 0.2F, 0.2F), True))

        ' Grid: 3 columns by 2 rows, with different X/Y spacing.
        Dim grid As New GridOfHolesFeature With {
            .ID = 306,
            .Description = "Grid",
            .FeatureType = MachiningFeatureType.GridOfHoles,
            .StartX = 2.0,
            .StartY = 3.0,
            .XCount = 3,
            .YCount = 2,
            .XSpacing = 2.0,
            .YSpacing = 3.0,
            .PrimaryAxis = HoleRepeatDirection.X
        }
        grid.Parameters.Orientation = 33.125
        grid.Parameters.CannedCycle = True
        check("Grid - arrangement dispatch", IsHoleArrangement(grid))
        check("Grid - index angle independent of primary axis", GetArrangementOrientation(grid) = 33.125)
        Dim expectedGridX As PointD() = {
            New PointD(2, 3), New PointD(4, 3), New PointD(6, 3),
            New PointD(6, 6), New PointD(4, 6), New PointD(2, 6)}
        Dim expectedGridY As PointD() = {
            New PointD(2, 3), New PointD(2, 6), New PointD(4, 6),
            New PointD(4, 3), New PointD(6, 3), New PointD(6, 6)}
        Dim sameGridSequence As Func(Of List(Of PointD), PointD(), Boolean) =
            Function(actual, expected)
                If actual.Count <> expected.Length Then Return False
                For i As Integer = 0 To expected.Length - 1
                    If actual(i).X <> expected(i).X OrElse actual(i).Y <> expected(i).Y Then Return False
                Next
                Return True
            End Function
        points = GetArrangementPoints(grid, 20.0, 20.0)
        check("Grid - X primary alternate rows", sameGridSequence(points, expectedGridX))
        grid.PrimaryAxis = HoleRepeatDirection.Y
        points = GetArrangementPoints(grid, 20.0, 20.0)
        check("Grid - Y primary alternate columns", sameGridSequence(points, expectedGridY))
        grid.PrimaryAxis = HoleRepeatDirection.X
        grid.Parameters.XMirror = True
        points = GetArrangementPoints(grid, 20.0, 20.0)
        check("Grid - X mirrored copy starts after base grid",
              points.Count = 12 AndAlso points(6).X = 18.0 AndAlso points(6).Y = 3.0 AndAlso
              points(11).X = 18.0 AndAlso points(11).Y = 6.0)
        grid.Parameters.YMirror = True
        points = GetArrangementPoints(grid, 20.0, 20.0)
        check("Grid - both mirrors produce four grids",
              points.Count = 24 AndAlso points(12).X = 2.0 AndAlso points(12).Y = 17.0 AndAlso
              points(18).X = 18.0 AndAlso points(18).Y = 17.0)
        grid.Parameters.XMirror = False
        points = GetArrangementPoints(grid, 20.0, 20.0)
        check("Grid - Y mirror only", points.Count = 12 AndAlso points(6).X = 2.0 AndAlso points(6).Y = 17.0)
        grid.Parameters.XMirror = True
        grid.StartX = 10.0
        grid.StartY = 10.0
        points = GetArrangementPoints(grid, 20.0, 20.0)
        check("Grid - mirror on centerline does not duplicate individual hits",
              points.Count = 15)
        grid.StartX = 2.0
        grid.StartY = 3.0
        grid.Parameters.XMirror = False
        grid.Parameters.YMirror = False
        grid.Parameters.Centered = True
        grid.Parameters.RepeatCount = 3
        grid.Parameters.Gap = 5.0
        check("Grid - legacy center and repeat ignored",
              sameGridSequence(GetArrangementPoints(grid, 20.0, 20.0), expectedGridX))
        grid.Parameters.Centered = False
        grid.Parameters.RepeatCount = 0
        grid.Parameters.Gap = 0.0

        grid.XSpacing = -2.0
        grid.YSpacing = -3.0
        points = GetArrangementPoints(grid, 20.0, 20.0)
        check("Grid - signed pitches", points.Count = 6 AndAlso
              points(2).X = -2.0 AndAlso points(3).X = -2.0 AndAlso points(3).Y = 0.0)
        grid.XSpacing = 2.0
        grid.YSpacing = 3.0
        grid.XCount = 0
        check("Grid - zero X quantity rejected", Not IsValidGrid(grid, 20.0, 20.0))
        grid.XCount = 3
        grid.YCount = -1
        check("Grid - negative Y quantity rejected", Not IsValidGrid(grid, 20.0, 20.0))
        grid.YCount = 2
        grid.XSpacing = 0.0
        check("Grid - zero X pitch rejected for multiple columns", Not IsValidGrid(grid, 20.0, 20.0))
        grid.XCount = 1
        check("Grid - zero X pitch accepted for one column", GetGridPoints(grid, 20.0, 20.0).Count = 2)
        grid.XSpacing = 2.0
        grid.XCount = 3
        grid.YSpacing = 0.0
        check("Grid - zero Y pitch rejected for multiple rows", Not IsValidGrid(grid, 20.0, 20.0))
        grid.YCount = 1
        check("Grid - zero Y pitch accepted for one row", GetGridPoints(grid, 20.0, 20.0).Count = 3)
        grid.XCount = 1
        grid.XSpacing = 0.0
        check("Grid - one hit permits zero pitches", GetGridPoints(grid, 20.0, 20.0).Count = 1)
        grid.XCount = 3
        grid.YCount = 2
        grid.XSpacing = Double.NaN
        grid.YSpacing = 3.0
        check("Grid - nonfinite pitch rejected", Not IsValidGrid(grid, 20.0, 20.0))
        grid.XSpacing = Double.MaxValue
        check("Grid - coordinate overflow rejected", Not IsValidGrid(grid, 20.0, 20.0))
        grid.XSpacing = 2.0
        grid.PrimaryAxis = CType(99, HoleRepeatDirection)
        check("Grid - unknown primary axis rejected", Not IsValidGrid(grid, 20.0, 20.0))
        grid.PrimaryAxis = HoleRepeatDirection.Y
        grid.XCount = Integer.MaxValue
        grid.YCount = 2
        check("Grid - hit count overflow rejected", Not IsValidGrid(grid, 20.0, 20.0))
        grid.XCount = 3
        grid.StartX = 1000000.123456789
        grid.StartY = 1000000.234567891
        grid.XSpacing = 0.000123456789
        grid.YSpacing = 0.000234567891
        points = GetArrangementPoints(grid, 2000000.0, 2000000.0)
        check("Grid - Double coordinates and tiny pitches retained", points.Count = 6 AndAlso
              points(0).X = grid.StartX AndAlso points(0).Y = grid.StartY AndAlso
              Math.Abs(points(1).Y - points(0).Y - grid.YSpacing) < 0.000000001 AndAlso
              Math.Abs(points(2).X - points(1).X - grid.XSpacing) < 0.000000001)
        grid.Parameters.XMirror = True
        grid.Parameters.YMirror = True
        record = MachiningFeatureMapper.ToRecord(grid)
        record.Data("Parameters") = Newtonsoft.Json.Linq.JObject.FromObject(record.Data("Parameters"))
        Dim restoredGrid = MachiningFeatureMapper.FromGridOfHolesRecord(record, Nothing)
        check("Grid mapper - identity and dimensions preserved",
              restoredGrid.ID = grid.ID AndAlso restoredGrid.Description = grid.Description AndAlso
              restoredGrid.StartX = grid.StartX AndAlso restoredGrid.StartY = grid.StartY AndAlso
              restoredGrid.XCount = grid.XCount AndAlso restoredGrid.YCount = grid.YCount AndAlso
              restoredGrid.XSpacing = grid.XSpacing AndAlso restoredGrid.YSpacing = grid.YSpacing)
        check("Grid mapper - primary axis preserved", restoredGrid.PrimaryAxis = HoleRepeatDirection.Y)
        check("Grid mapper - mirrors, orientation and canned cycle preserved",
              restoredGrid.Parameters.XMirror AndAlso restoredGrid.Parameters.YMirror AndAlso
              restoredGrid.Parameters.Orientation = 33.125 AndAlso restoredGrid.Parameters.CannedCycle)
        grid.Parameters.CannedCycle = False
        record = MachiningFeatureMapper.ToRecord(grid)
        record.Data("Parameters") = Newtonsoft.Json.Linq.JObject.FromObject(record.Data("Parameters"))
        check("Grid mapper - canned cycle false preserved",
              Not MachiningFeatureMapper.FromGridOfHolesRecord(record, Nothing).Parameters.CannedCycle)

        grid.StartX = 2.0
        grid.StartY = 3.0
        grid.XSpacing = 4.0
        grid.YSpacing = 4.0
        grid.Parameters.XMirror = False
        grid.Parameters.YMirror = False
        points = GetArrangementPoints(grid, 20.0, 20.0)
        check("Grid window - partial forward window rejected",
              Not match(roundProfile, points, 0.0, New System.Drawing.RectangleF(0.5F, 1.5F, 3.0F, 3.0F), False))
        check("Grid window - whole grid enclosed",
              match(roundProfile, points, 0.0, New System.Drawing.RectangleF(0.5F, 1.5F, 11.0F, 7.0F), False))
        check("Grid window - reverse touches one hit",
              match(roundProfile, points, 0.0, New System.Drawing.RectangleF(5.9F, 6.9F, 0.2F, 0.2F), True))
        check("Grid window - reverse between hits misses",
              Not match(roundProfile, points, 0.0, New System.Drawing.RectangleF(3.9F, 4.9F, 0.2F, 0.2F), True))
        check("Grid - null feature returns empty", GetGridPoints(Nothing, 20.0, 20.0).Count = 0)

        ' Bolt circle: independently verify radial location and tool orientation.
        Dim bolt As New BoltHoleCircleFeature With {
            .ID = 307, .Description = "Bolt Hole Circle",
            .FeatureType = MachiningFeatureType.BoltHoleCircle,
            .CenterX = 10.0, .CenterY = 10.0, .Radius = 4.0,
            .Count = 6, .StartAngle = 30.0, .IncrementAngle = 15.0
        }
        bolt.Parameters.Orientation = 20.0
        bolt.Parameters.CannedCycle = True
        check("BHC - arrangement dispatch", IsHoleArrangement(bolt))
        points = GetArrangementPoints(bolt, 50.0, 50.0)
        check("BHC - exact quantity", points.Count = 6)
        check("BHC - first hit at 30 degrees from center", points.Count = 6 AndAlso
              Math.Abs(points(0).X - (10.0 + 2.0 * Math.Sqrt(3.0))) < 0.000000001 AndAlso
              Math.Abs(points(0).Y - 12.0) < 0.000000001)
        check("BHC - fifth hit at 90 degrees", points.Count = 6 AndAlso
              Math.Abs(points(4).X - 10.0) < 0.000000001 AndAlso Math.Abs(points(4).Y - 14.0) < 0.000000001)
        check("BHC - Keep Index False preserves all tool angles",
              Enumerable.Range(0, 6).All(Function(i) GetArrangementOrientation(bolt, i) = 20.0))
        bolt.KeepIndexAngle = True
        check("BHC - Keep Index True adds start and incremental radial angles",
              Enumerable.Range(0, 6).All(Function(i) GetArrangementOrientation(bolt, i) = 50.0 + i * 15.0))
        Dim rotatingPoints = GetArrangementPoints(bolt, 50.0, 50.0)
        check("BHC - changing Keep Index does not move hole centers",
              sameGridSequence(rotatingPoints, points.ToArray()))
        bolt.StartAngle = 0.0
        bolt.IncrementAngle = -90.0
        bolt.Count = 4
        points = GetBoltHoleCirclePoints(bolt)
        check("BHC - negative increment travels clockwise", points.Count = 4 AndAlso
              Math.Abs(points(1).X - 10.0) < 0.000000001 AndAlso Math.Abs(points(1).Y - 6.0) < 0.000000001)
        check("BHC - clockwise tool rotation", GetArrangementOrientation(bolt, 1) = -70.0)
        bolt.IncrementAngle = 90.0
        points = GetBoltHoleCirclePoints(bolt)
        check("BHC - full circle does not add a closing hit", points.Count = 4 AndAlso
              Math.Abs(points(3).X - 10.0) < 0.000000001 AndAlso Math.Abs(points(3).Y - 6.0) < 0.000000001)
        bolt.StartAngle = 350.0
        bolt.IncrementAngle = 10.0
        bolt.Count = 3
        points = GetBoltHoleCirclePoints(bolt)
        check("BHC - crosses zero degrees", points.Count = 3 AndAlso
              Math.Abs(points(1).X - 14.0) < 0.000000001 AndAlso Math.Abs(points(1).Y - 10.0) < 0.000000001)
        check("BHC - tool angle retains unwrapped progression", GetArrangementOrientation(bolt, 1) = 380.0)
        bolt.Parameters.XMirror = True
        bolt.Parameters.YMirror = True
        bolt.Parameters.Centered = True
        bolt.Parameters.RepeatCount = 5
        check("BHC - no mirror center or repeat", sameGridSequence(GetArrangementPoints(bolt, 50.0, 50.0), points.ToArray()))
        bolt.Parameters.XMirror = False
        bolt.Parameters.YMirror = False
        bolt.Parameters.Centered = False
        bolt.Parameters.RepeatCount = 0
        bolt.Count = 0
        check("BHC - zero quantity rejected", Not IsValidBoltHoleCircle(bolt))
        bolt.Count = 3
        bolt.Radius = 0.0
        check("BHC - zero radius rejected", Not IsValidBoltHoleCircle(bolt))
        bolt.Radius = -4.0
        check("BHC - negative radius rejected", Not IsValidBoltHoleCircle(bolt))
        bolt.Radius = 4.0
        bolt.IncrementAngle = 0.0
        check("BHC - zero increment rejected for multiple hits", Not IsValidBoltHoleCircle(bolt))
        bolt.IncrementAngle = 360.0
        check("BHC - full-turn increment rejected for multiple hits", Not IsValidBoltHoleCircle(bolt))
        bolt.Count = 1
        bolt.IncrementAngle = 0.0
        check("BHC - single hit permits zero increment", GetBoltHoleCirclePoints(bolt).Count = 1)
        bolt.Count = 3
        bolt.IncrementAngle = 10.0
        bolt.StartAngle = Double.NaN
        check("BHC - nonfinite start angle rejected", Not IsValidBoltHoleCircle(bolt))
        bolt.StartAngle = 0.0
        bolt.IncrementAngle = Double.PositiveInfinity
        check("BHC - nonfinite increment rejected", Not IsValidBoltHoleCircle(bolt))
        bolt.IncrementAngle = Double.MaxValue
        check("BHC - angular overflow rejected", Not IsValidBoltHoleCircle(bolt))
        bolt.IncrementAngle = 90.0
        bolt.CenterX = Double.MaxValue
        bolt.Radius = Double.MaxValue
        check("BHC - coordinate overflow rejected", Not IsValidBoltHoleCircle(bolt))
        bolt.CenterX = 1000000.123456789
        bolt.CenterY = 1000000.234567891
        bolt.Radius = 0.000123456789
        points = GetBoltHoleCirclePoints(bolt)
        check("BHC - tiny radius retained at large Double origin", points.Count = 3 AndAlso
              Math.Abs(points(0).X - bolt.CenterX - bolt.Radius) < 0.000000001 AndAlso
              Math.Abs(points(1).Y - bolt.CenterY - bolt.Radius) < 0.000000001)
        record = MachiningFeatureMapper.ToRecord(bolt)
        record.Data("Parameters") = Newtonsoft.Json.Linq.JObject.FromObject(record.Data("Parameters"))
        Dim restoredBolt = MachiningFeatureMapper.FromBoltHoleCircleRecord(record, Nothing)
        check("BHC mapper - geometry and identity preserved",
              restoredBolt.ID = bolt.ID AndAlso restoredBolt.Description = bolt.Description AndAlso
              restoredBolt.CenterX = bolt.CenterX AndAlso restoredBolt.CenterY = bolt.CenterY AndAlso
              restoredBolt.Radius = bolt.Radius AndAlso restoredBolt.Count = bolt.Count AndAlso
              restoredBolt.StartAngle = bolt.StartAngle AndAlso restoredBolt.IncrementAngle = bolt.IncrementAngle)
        check("BHC mapper - legacy AutoIndex flag stores Keep Index True",
              CBool(record.Data("AutoIndex")) AndAlso restoredBolt.KeepIndexAngle)
        check("BHC mapper - base index angle and canned cycle preserved",
              restoredBolt.Parameters.Orientation = 20.0 AndAlso restoredBolt.Parameters.CannedCycle)
        bolt.KeepIndexAngle = False
        bolt.Parameters.CannedCycle = False
        record = MachiningFeatureMapper.ToRecord(bolt)
        record.Data("Parameters") = Newtonsoft.Json.Linq.JObject.FromObject(record.Data("Parameters"))
        restoredBolt = MachiningFeatureMapper.FromBoltHoleCircleRecord(record, Nothing)
        check("BHC mapper - false options preserved", Not restoredBolt.KeepIndexAngle AndAlso Not restoredBolt.Parameters.CannedCycle)
        bolt.CenterX = 10.0
        bolt.CenterY = 10.0
        bolt.Radius = 5.0
        bolt.Count = 2
        bolt.StartAngle = 0.0
        bolt.IncrementAngle = 90.0
        bolt.Parameters.Orientation = 0.0
        bolt.KeepIndexAngle = True
        points = GetBoltHoleCirclePoints(bolt)
        Dim boltAngles As Func(Of Integer, Double) = Function(i) GetArrangementOrientation(bolt, i)
        check("BHC window - rotating second hit reaches vertical tip",
              SelectionManager.HoleArrangementMatchesWindow(rectangleProfile, points, boltAngles,
                  New System.Drawing.RectangleF(9.9F, 16.8F, 0.2F, 0.2F), True))
        check("BHC window - rotating second hit excludes old horizontal tip",
              Not SelectionManager.HoleArrangementMatchesWindow(rectangleProfile, points, boltAngles,
                  New System.Drawing.RectangleF(11.8F, 14.9F, 0.2F, 0.2F), True))
        check("BHC window - forward window encloses both rotated hits",
              SelectionManager.HoleArrangementMatchesWindow(rectangleProfile, points, boltAngles,
                  New System.Drawing.RectangleF(9.0F, 9.0F, 9.0F, 8.5F), False))
        check("BHC window - forward window must include rotated tip",
              Not SelectionManager.HoleArrangementMatchesWindow(rectangleProfile, points, boltAngles,
                  New System.Drawing.RectangleF(9.0F, 9.0F, 9.0F, 7.0F), False))
        bolt.KeepIndexAngle = False
        check("BHC window - fixed orientation reaches horizontal tip",
              SelectionManager.HoleArrangementMatchesWindow(rectangleProfile, points, boltAngles,
                  New System.Drawing.RectangleF(11.8F, 14.9F, 0.2F, 0.2F), True))
        check("BHC - null feature returns empty", GetBoltHoleCirclePoints(Nothing).Count = 0)

        System.Diagnostics.Debug.WriteLine("------------------------------------")
        System.Diagnostics.Debug.WriteLine($"Passed: {passed}")
        System.Diagnostics.Debug.WriteLine($"Failed: {failed}")
        System.Diagnostics.Debug.WriteLine("====================================")

    End Sub

End Class