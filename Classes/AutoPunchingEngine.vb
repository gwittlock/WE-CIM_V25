Imports System.Drawing
Imports System.Linq
Imports FabV25_WIN8.PunchResult
Imports FabV25_WIN8.WE_ENG_V25_0.Core.Models

Public Class AutoPunchingEngine

    '=========================
    ' Enums
    '=========================
    Public Enum CutDirection
        Auto
        CW
        CCW
    End Enum

    Public Enum WindingDirection
        CW
        CCW
    End Enum

    Public Enum ProfileRole
        Outside
        Inside
    End Enum

    '=========================
    ' AutoPunch v1
    '=========================
    ''' <summary>
    ''' Apply tooling to a closed Polyline2D profile using a ToolSetup.
    ''' Returns a PunchResult with ResultType and ToolID.
    ''' </summary>
    Public Shared Function AutoPunch(
        profile As Polyline2D,
        toolSetupMembers As List(Of ToolSetupMember),
        layerName As String
    ) As List(Of PunchResult.PunchResult)

        Dim results As New List(Of PunchResult.PunchResult)

        If profile Is Nothing OrElse profile.Points.Count < 3 Then
            ' Invalid profile
            results.Add(New PunchResult.PunchResult With {
                .ResultType = PunchResultType.Failed,
                .ToolID = 0
            })
            Return results
        End If

        If toolSetupMembers Is Nothing OrElse toolSetupMembers.Count = 0 Then
            ' No tooling available
            results.Add(New PunchResult.PunchResult With {
                .ResultType = PunchResultType.Failed,
                .ToolID = 0
            })
            Return results
        End If

        '-------------------------
        ' Loop through each ToolSetupMember
        '-------------------------
        For Each member In toolSetupMembers
            ' Optionally filter by layer
            ' If String.Equals(member.LayerName, layerName, StringComparison.OrdinalIgnoreCase) OrElse String.IsNullOrEmpty(member.LayerName) Then
            Dim pr As New PunchResult.PunchResult With {
                    .ToolID = member.ToolID,
                    .ResultType = PunchResultType.ExactMatch
                }
            results.Add(pr)
            ' End If
        Next

        '-------------------------
        ' Return applied tooling
        '-------------------------
        If results.Count = 0 Then
            results.Add(New PunchResult.PunchResult With {
                .ToolID = 0,
                .ResultType = PunchResultType.Failed
            })
        End If

        Return results
    End Function

    Public Shared Function FindExactRoundPunch(
    circle As GeoCircle,
    toolSetupID As Integer,
    machineDef As MachineDefinition) As Integer

        If circle Is Nothing Then Return 0

        If machineDef Is Nothing Then Return 0

        Dim circleDiameter As Double = circle.Radius * 2.0

        If Not IsFinite(circleDiameter) OrElse circleDiameter <= 0 Then Return 0

        Const diameterTolerance As Double = 0.000001

        ' Machine-specific allowable hole tolerances.
        Dim plusTolerance As Double =
    Math.Max(0, machineDef.Hole_Plus_Tolerance)

        Dim minusTolerance As Double =
    Math.Max(0, machineDef.Hole_Minus_Tolerance)

        Dim minimumDiameter As Double =
    circleDiameter - minusTolerance

        Dim maximumDiameter As Double =
    circleDiameter + plusTolerance

        Dim bestOversizeMemberID As Integer = 0
        Dim bestOversizeDifference As Double = Double.MaxValue
        Dim bestUndersizeMemberID As Integer = 0
        Dim bestUndersizeDifference As Double = Double.MaxValue

        For Each member As ToolSetupMember In AppData.ToolSetupMembers

            If member.ToolSetupID <> toolSetupID Then
                Continue For
            End If

            Dim tool = AppData.ToolCrib.FirstOrDefault(
            Function(t) t.ID = member.ToolID)

            If tool Is Nothing Then Continue For

            ' Round punch only.
            If tool.TypeID <> 15 Then Continue For

            If tool.Attributes Is Nothing OrElse
           Not tool.Attributes.ContainsKey("DIAMETER") Then
                Continue For
            End If

            Dim toolDiameter As Double

            Try
                toolDiameter = Convert.ToDouble(
                tool.Attributes("DIAMETER"),
                Globalization.CultureInfo.InvariantCulture)
            Catch
                Continue For
            End Try

            If Not IsFinite(toolDiameter) OrElse toolDiameter <= 0 Then Continue For

            Dim diameterDifference As Double = Math.Abs(circleDiameter - toolDiameter)

            ' Priority 1: Exact match.
            If diameterDifference <= diameterTolerance Then Return member.ID

            If toolDiameter < minimumDiameter OrElse
               toolDiameter > maximumDiameter Then Continue For

            If toolDiameter > circleDiameter Then
                ' Priority 2: Closest oversized punch.
                If diameterDifference < bestOversizeDifference Then
                    bestOversizeDifference = diameterDifference
                    bestOversizeMemberID = member.ID
                End If
            Else
                ' Priority 3: Closest undersized punch.
                If diameterDifference < bestUndersizeDifference Then
                    bestUndersizeDifference = diameterDifference
                    bestUndersizeMemberID = member.ID
                End If
            End If

        Next

        If bestOversizeMemberID <> 0 Then Return bestOversizeMemberID
        If bestUndersizeMemberID <> 0 Then Return bestUndersizeMemberID

        Return 0

    End Function

    Public Shared Function TryGetRoundPunchDiameter(
        hole As HoleFeature,
        ByRef diameter As Double) As Boolean

        diameter = 0

        If hole Is Nothing Then Return False

        Dim member = AppData.ToolSetupMembers.
            FirstOrDefault(
                Function(m) m.ID = hole.ToolSetupMemberID)

        If member Is Nothing Then Return False

        Dim tool = AppData.ToolCrib.
            FirstOrDefault(
                Function(t) t.ID = member.ToolID)

        If tool Is Nothing OrElse
           tool.TypeID <> 15 OrElse
           tool.Attributes Is Nothing Then

            Return False
        End If

        If Not tool.Attributes.ContainsKey("DIAMETER") Then
            Return False
        End If

        Try
            diameter = Convert.ToDouble(
                tool.Attributes("DIAMETER"),
                Globalization.CultureInfo.InvariantCulture)

        Catch
            diameter = 0
            Return False
        End Try

        If Double.IsNaN(diameter) OrElse
           Double.IsInfinity(diameter) OrElse
           diameter <= 0 Then

            diameter = 0
            Return False
        End If

        Return True

    End Function
    '=========================
    ' Non-round standard shape exact match
    '=========================
    Public Class StandardShapeMatchResult
        Public Property ToolSetupMemberID As Integer
        Public Property X As Double
        Public Property Y As Double
        Public Property Angle As Double
    End Class

    Private Shared Function IsAutoIndexStation(member As ToolSetupMember) As Boolean
        If member Is Nothing Then Return False
        Dim station = AppData.StationsTable.Rows.FirstOrDefault(
            Function(s) CInt(s("ID")) = member.StationID)
        If station Is Nothing OrElse IsDBNull(station("AutoIndex")) Then Return False
        Return Convert.ToBoolean(station("AutoIndex"))
    End Function

    Private Shared Function IsNonRoundStandardTool(tool As Tool) As Boolean
        If tool Is Nothing Then Return False
        Select Case tool.TypeID
            Case 16, 17, 18, 19, 20, 21, 22, 23, 24, 27
                Return True
            Case Else
                Return False
        End Select
    End Function
    Private Shared Function GetStandardShapeComparisonPath(
    profile As GeoProfile,
    tolerance As Double) As ToolShapes.IPath2D

        If profile Is Nothing OrElse Not profile.IsClosed Then Return Nothing

        Dim path = PartGeometryBuilder.ConvertGeoProfileToPath(
        profile, requireClosed:=True)

        If path Is Nothing Then Return Nothing

        Dim segments = path.Segments.ToList()

        If segments.Count = 0 Then Return Nothing

        If Not IsSingleContinuousPath(segments, tolerance) Then Return Nothing

        Return path

    End Function

    Private Shared Function HasMatchingSegmentStructure(
    partPath As ToolShapes.IPath2D,
    toolPath As ToolShapes.IPath2D,
    tolerance As Double) As Boolean

        If partPath Is Nothing OrElse toolPath Is Nothing Then Return False

        Dim p = partPath.Segments.ToList()
        Dim t = toolPath.Segments.ToList()

        If p.Count = 0 OrElse p.Count <> t.Count Then Return False

        If Not IsSingleContinuousPath(p, tolerance) Then Return False
        If Not IsSingleContinuousPath(t, tolerance) Then Return False

        Dim pl = p.OfType(Of ToolShapes.LineSegment2D)().Count()
        Dim tl = t.OfType(Of ToolShapes.LineSegment2D)().Count()

        Dim pa = p.OfType(Of ToolShapes.ArcSegment2D)().Count()
        Dim ta = t.OfType(Of ToolShapes.ArcSegment2D)().Count()

        Return pl = tl AndAlso
           pa = ta AndAlso
           pl + pa = p.Count AndAlso
           tl + ta = t.Count

    End Function
    ' Caller is responsible for profile classification and layer directives.
    ' Tolerance is a numerical comparison allowance, not a machining offset.
    Public Shared Function FindExactStandardPunch(
    profile As GeoProfile,
    toolSetupID As Integer,
    Optional tolerance As Double = 0.000001) As StandardShapeMatchResult

        If Not IsFinite(tolerance) OrElse tolerance <= 0 Then Return Nothing

        Dim partPath = GetStandardShapeComparisonPath(profile, tolerance)

        If partPath Is Nothing Then Return Nothing

        For Each member As ToolSetupMember In AppData.ToolSetupMembers

            If member.ToolSetupID <> toolSetupID Then Continue For

            Dim station = AppData.StationsTable.Rows.FirstOrDefault(
            Function(s) CInt(s("ID")) = member.StationID)

            If station Is Nothing Then Continue For

            Dim tool As Tool = AppData.ToolCrib.FirstOrDefault(
            Function(t) t.ID = member.ToolID)

            If Not IsNonRoundStandardTool(tool) Then Continue For

            Dim shape As ToolShapes.ToolShape = Nothing

            If Not ToolShapeResolver.TryResolve(
            member.ID, tool, shape) Then Continue For

            If Not HasMatchingSegmentStructure(
            partPath, shape.CuttingProfile, tolerance) Then Continue For

            Dim result = MatchStandardPaths(
            partPath,
            shape.CuttingProfile,
            IsAutoIndexStation(member),
            member.IndexAngle,
            tolerance)

            If result IsNot Nothing Then

                result.ToolSetupMemberID = member.ID

                Return result

            End If

        Next

        Return Nothing

    End Function
    ' Single-hit tolerance fallback for sharp-corner squares and rectangles.
    ' Call only after the standard exact-match pass finds no match.
    Public Shared Function FindToleranceSquareOrRectanglePunch(
        profile As GeoProfile,
        toolSetupID As Integer,
        machineDef As MachineDefinition,
        numericalTolerance As Double) As StandardShapeMatchResult

        If machineDef Is Nothing OrElse
           Not IsFinite(numericalTolerance) OrElse numericalTolerance <= 0 Then Return Nothing

        Dim plusTolerance As Double = Math.Max(0.0, machineDef.Hole_Plus_Tolerance)
        Dim minusTolerance As Double = Math.Max(0.0, machineDef.Hole_Minus_Tolerance)
        If Not IsFinite(plusTolerance) OrElse Not IsFinite(minusTolerance) Then Return Nothing
        If plusTolerance = 0 AndAlso minusTolerance = 0 Then Return Nothing

        Dim partPath = GetStandardShapeComparisonPath(profile, numericalTolerance)
        If partPath Is Nothing Then Return Nothing
        Dim segments = partPath.Segments.ToList()
        If segments.Count <> 4 OrElse
           Not segments.All(Function(segment) TypeOf segment Is ToolShapes.LineSegment2D) Then Return Nothing
        If profile.Segments.Count <> 4 Then Return Nothing

        ' Measure the original Double coordinates directly.
        ' Adjacent sides define the two local dimensions; opposite sides must agree.
        Dim sideLengths(3) As Double
        Dim axisAngles(1) As Double
        Dim centerX As Double = 0.0
        Dim centerY As Double = 0.0

        For i As Integer = 0 To 3
            Dim segment = profile.Segments(i)
            Dim line = TryCast(segment.Entity, GeoLine)
            If line Is Nothing Then Return Nothing
            Dim startPt = If(segment.Reversed, line.EndPoint, line.StartPoint)
            Dim endPt = If(segment.Reversed, line.StartPoint, line.EndPoint)
            If startPt Is Nothing OrElse endPt Is Nothing Then Return Nothing
            Dim dx As Double = CDbl(endPt.X) - CDbl(startPt.X)
            Dim dy As Double = CDbl(endPt.Y) - CDbl(startPt.Y)
            Dim sideLength As Double = Math.Sqrt(dx * dx + dy * dy)
            If Not IsFinite(sideLength) OrElse sideLength <= numericalTolerance Then Return Nothing
            sideLengths(i) = sideLength
            If i < 2 Then axisAngles(i) = Math.Atan2(dy, dx) * 180.0 / Math.PI
            centerX += CDbl(startPt.X) / 4.0
            centerY += CDbl(startPt.Y) / 4.0
        Next
        If Not IsFinite(centerX) OrElse Not IsFinite(centerY) Then Return Nothing
        If Math.Abs(sideLengths(0) - sideLengths(2)) > numericalTolerance OrElse
           Math.Abs(sideLengths(1) - sideLengths(3)) > numericalTolerance Then Return Nothing

        Dim nominalSizes As Double() = {
            (sideLengths(0) + sideLengths(2)) / 2.0,
            (sideLengths(1) + sideLengths(3)) / 2.0
        }

        ' Validate BOTH possible mappings of tool X/Y to the part's local axes.
        ' A rigid nominal rectangle comparison also rejects skewed quadrilaterals.
        Dim nominalPaths(1) As ToolShapes.IPath2D
        Dim indexedMatches(1) As StandardShapeMatchResult
        For axis As Integer = 0 To 1
            Dim nominalShape As New ToolShapes.RectangularToolShape(
                nominalSizes(axis), nominalSizes(1 - axis), 0.0)
            nominalPaths(axis) = nominalShape.CuttingProfile
            ' Explicitly anchor X to this particular side, rather than letting
            ' the matcher choose either axis of a nearly square opening.
            indexedMatches(axis) = MatchStandardPaths(
                partPath, nominalPaths(axis), False, axisAngles(axis), numericalTolerance)
        Next
        If indexedMatches(0) Is Nothing AndAlso indexedMatches(1) Is Nothing Then Return Nothing

        Dim best As StandardShapeMatchResult = Nothing
        Dim bestClass As Integer = Integer.MaxValue
        Dim bestMaximum As Double = Double.MaxValue
        Dim bestTotal As Double = Double.MaxValue

        For Each member As ToolSetupMember In AppData.ToolSetupMembers
            If member.ToolSetupID <> toolSetupID Then Continue For
            Dim station = AppData.StationsTable.Rows.FirstOrDefault(
                Function(s) CInt(s("ID")) = member.StationID)
            If station Is Nothing Then Continue For
            Dim tool As Tool = AppData.ToolCrib.FirstOrDefault(
                Function(t) t.ID = member.ToolID)
            If tool Is Nothing OrElse (tool.TypeID <> 16 AndAlso tool.TypeID <> 17) Then Continue For

            Dim shape As ToolShapes.ToolShape = Nothing
            If Not ToolShapeResolver.TryResolve(member.ID, tool, shape) Then Continue For
            If Not (TypeOf shape Is ToolShapes.SquareToolShape OrElse
                    TypeOf shape Is ToolShapes.RectangularToolShape) Then Continue For
            Dim toolSegments = shape.CuttingProfile.Segments.ToList()
            If toolSegments.Count <> 4 OrElse
               Not toolSegments.All(Function(segment) TypeOf segment Is ToolShapes.LineSegment2D) Then Continue For
            If Not IsSingleContinuousPath(toolSegments, numericalTolerance) Then Continue For

            ' Factory convention: square Width is both dimensions;
            ' rectangle Length is local X and Width is local Y.
            Dim toolX As Double
            Dim toolY As Double
            If Not TryGetPositiveToolDimension(tool, "Width", toolY) Then Continue For
            If tool.TypeID = 16 Then
                toolX = toolY
            Else
                If Not TryGetPositiveToolDimension(tool, "Length", toolX) Then Continue For
            End If

            Dim autoIndex As Boolean = IsAutoIndexStation(member)
            If Not autoIndex AndAlso Not IsFinite(member.IndexAngle) Then Continue For

            For axis As Integer = 0 To 1
                If indexedMatches(axis) Is Nothing Then Continue For
                Dim otherAxis As Integer = 1 - axis

                ' Check each actual side independently against the full-size limits.
                If Not IsDimensionWithinHoleTolerance(toolX, sideLengths(axis), plusTolerance, minusTolerance) OrElse
                   Not IsDimensionWithinHoleTolerance(toolX, sideLengths(axis + 2), plusTolerance, minusTolerance) OrElse
                   Not IsDimensionWithinHoleTolerance(toolY, sideLengths(otherAxis), plusTolerance, minusTolerance) OrElse
                   Not IsDimensionWithinHoleTolerance(toolY, sideLengths(otherAxis + 2), plusTolerance, minusTolerance) Then Continue For

                Dim orientation As StandardShapeMatchResult = indexedMatches(axis)
                If Not autoIndex Then
                    ' Select the axis corresponding to the loaded X direction.
                    ' This prevents an incorrect X/Y swap on near-square holes.
                    Dim delta As Double = (member.IndexAngle - axisAngles(axis)) * Math.PI / 180.0
                    If Math.Abs(Math.Cos(delta)) <= Math.Abs(Math.Sin(delta)) Then Continue For
                    orientation = MatchStandardPaths(
                        partPath, nominalPaths(axis), False, member.IndexAngle, numericalTolerance)
                    If orientation Is Nothing Then Continue For
                End If

                Dim dx As Double = toolX - nominalSizes(axis)
                Dim dy As Double = toolY - nominalSizes(otherAxis)
                If TryImproveToleranceRank(dx, dy, numericalTolerance,
                                           bestClass, bestMaximum, bestTotal) Then
                    best = New StandardShapeMatchResult With {
                        .ToolSetupMemberID = member.ID,
                        .X = centerX,
                        .Y = centerY,
                        .Angle = orientation.Angle
                    }
                End If
            Next
        Next

        Return best
    End Function

    ' Single-hit tolerance fallback for obrounds (two straight sides and two
    ' semicircular ends). Call only after the standard exact-match pass.
    Public Shared Function FindToleranceObroundPunch(
        profile As GeoProfile,
        toolSetupID As Integer,
        machineDef As MachineDefinition,
        numericalTolerance As Double) As StandardShapeMatchResult

        If machineDef Is Nothing OrElse
           Not IsFinite(numericalTolerance) OrElse numericalTolerance <= 0 Then Return Nothing

        Dim plusTolerance As Double = Math.Max(0.0, machineDef.Hole_Plus_Tolerance)
        Dim minusTolerance As Double = Math.Max(0.0, machineDef.Hole_Minus_Tolerance)
        If Not IsFinite(plusTolerance) OrElse Not IsFinite(minusTolerance) Then Return Nothing
        If plusTolerance = 0 AndAlso minusTolerance = 0 Then Return Nothing

        Dim partPath = GetStandardShapeComparisonPath(profile, numericalTolerance)
        If partPath Is Nothing Then Return Nothing
        Dim segments = partPath.Segments.ToList()
        If segments.Count <> 4 OrElse
           segments.OfType(Of ToolShapes.LineSegment2D)().Count() <> 2 OrElse
           segments.OfType(Of ToolShapes.ArcSegment2D)().Count() <> 2 Then Return Nothing
        If profile.Segments.Count <> 4 Then Return Nothing

        ' Measure from the original Double geometry, not a bounding box.
        ' The two circular end centers define the local length axis and origin.
        Dim arcs = profile.Segments.Select(Function(segment) segment.Entity).
            OfType(Of GeoArc)().ToList()
        If arcs.Count <> 2 Then Return Nothing
        For Each arc As GeoArc In arcs
            If arc.Center Is Nothing OrElse
               Not IsFinite(arc.Center.X) OrElse Not IsFinite(arc.Center.Y) OrElse
               Not IsFinite(arc.Radius) OrElse arc.Radius <= 0.0 Then Return Nothing
        Next
        If Math.Abs(arcs(0).Radius - arcs(1).Radius) > numericalTolerance Then Return Nothing

        ' Geometry validation only: the arcs must be semicircles.
        For Each arc As ToolShapes.ArcSegment2D In segments.OfType(Of ToolShapes.ArcSegment2D)()
            Dim sweep As Double = ToolShapes.Geometry2D.GetDirectedArcSweep(
                arc.StartAngle, arc.EndAngle, arc.IsClockwise)
            If Not IsFinite(sweep) OrElse
               Math.Abs(sweep - Math.PI) * arc.Radius > numericalTolerance Then Return Nothing
        Next

        Dim dx As Double = CDbl(arcs(1).Center.X) - CDbl(arcs(0).Center.X)
        Dim dy As Double = CDbl(arcs(1).Center.Y) - CDbl(arcs(0).Center.Y)
        Dim straightLength As Double = Math.Sqrt(dx * dx + dy * dy)
        Dim nominalWidth As Double = arcs(0).Radius + arcs(1).Radius
        Dim nominalLength As Double = straightLength + nominalWidth
        Dim centerX As Double = CDbl(arcs(0).Center.X) + dx / 2.0
        Dim centerY As Double = CDbl(arcs(0).Center.Y) + dy / 2.0
        If Not IsFinite(straightLength) OrElse straightLength <= numericalTolerance OrElse
           Not IsFinite(nominalWidth) OrElse nominalWidth <= numericalTolerance OrElse
           Not IsFinite(nominalLength) OrElse nominalLength <= nominalWidth OrElse
           Not IsFinite(centerX) OrElse Not IsFinite(centerY) Then Return Nothing

        ' Rebuild a nominal obround and use the rigid path matcher to verify
        ' tangency, parallel sides, arc centers and traversal. No scaling.
        Dim nominalShape As New ToolShapes.ObroundToolShape(nominalWidth, nominalLength)
        Dim nominalPath = nominalShape.CuttingProfile
        If Not HasMatchingSegmentStructure(partPath, nominalPath, numericalTolerance) Then Return Nothing
        Dim axisAngle As Double = Math.Atan2(dy, dx) * 180.0 / Math.PI
        Dim indexedMatch = MatchStandardPaths(
            partPath, nominalPath, False, axisAngle, numericalTolerance)
        If indexedMatch Is Nothing Then Return Nothing

        Dim best As StandardShapeMatchResult = Nothing
        Dim bestClass As Integer = Integer.MaxValue
        Dim bestMaximum As Double = Double.MaxValue
        Dim bestTotal As Double = Double.MaxValue

        For Each member As ToolSetupMember In AppData.ToolSetupMembers
            If member.ToolSetupID <> toolSetupID Then Continue For
            Dim station = AppData.StationsTable.Rows.FirstOrDefault(
                Function(s) CInt(s("ID")) = member.StationID)
            If station Is Nothing Then Continue For
            Dim tool As Tool = AppData.ToolCrib.FirstOrDefault(
                Function(t) t.ID = member.ToolID)
            If tool Is Nothing OrElse tool.TypeID <> 18 Then Continue For

            Dim shape As ToolShapes.ToolShape = Nothing
            If Not ToolShapeResolver.TryResolve(member.ID, tool, shape) Then Continue For
            If Not TypeOf shape Is ToolShapes.ObroundToolShape Then Continue For
            If Not HasMatchingSegmentStructure(partPath, shape.CuttingProfile, numericalTolerance) Then Continue For

            ' Use the original tool dimensions. The width sets the end radius.
            Dim toolLength As Double
            Dim toolWidth As Double
            If Not TryGetPositiveToolDimension(tool, "Length", toolLength) OrElse
               Not TryGetPositiveToolDimension(tool, "Width", toolWidth) Then Continue For
            If toolLength <= toolWidth Then Continue For
            If Not IsDimensionWithinHoleTolerance(toolLength, nominalLength, plusTolerance, minusTolerance) OrElse
               Not IsDimensionWithinHoleTolerance(toolWidth, nominalWidth, plusTolerance, minusTolerance) Then Continue For

            Dim orientation As StandardShapeMatchResult = indexedMatch
            If Not IsAutoIndexStation(member) Then
                If Not IsFinite(member.IndexAngle) Then Continue For
                Dim delta As Double = (member.IndexAngle - axisAngle) * Math.PI / 180.0
                ' Length must follow the long axis, including 180-degree symmetry.
                If Math.Abs(Math.Cos(delta)) <= Math.Abs(Math.Sin(delta)) Then Continue For
                orientation = MatchStandardPaths(
                    partPath, nominalPath, False, member.IndexAngle, numericalTolerance)
                If orientation Is Nothing Then Continue For
            End If

            If TryImproveToleranceRank(toolLength - nominalLength, toolWidth - nominalWidth,
                                       numericalTolerance, bestClass, bestMaximum, bestTotal) Then
                best = New StandardShapeMatchResult With {
                    .ToolSetupMemberID = member.ID,
                    .X = centerX,
                    .Y = centerY,
                    .Angle = orientation.Angle
                }
            End If
        Next

        Return best
    End Function

    ' Single-hit tolerance fallback for sharp and uniformly rounded diamonds.
    ' Call only after the standard exact-match pass.
    Public Shared Function FindToleranceDiamondPunch(
        profile As GeoProfile,
        toolSetupID As Integer,
        machineDef As MachineDefinition,
        numericalTolerance As Double) As StandardShapeMatchResult

        If machineDef Is Nothing OrElse
           Not IsFinite(numericalTolerance) OrElse numericalTolerance <= 0 Then Return Nothing

        Dim plusTolerance As Double = Math.Max(0.0, machineDef.Hole_Plus_Tolerance)
        Dim minusTolerance As Double = Math.Max(0.0, machineDef.Hole_Minus_Tolerance)
        If Not IsFinite(plusTolerance) OrElse Not IsFinite(minusTolerance) Then Return Nothing
        If plusTolerance = 0 AndAlso minusTolerance = 0 Then Return Nothing

        Dim partPath = GetStandardShapeComparisonPath(profile, numericalTolerance)
        If partPath Is Nothing Then Return Nothing
        Dim segments = partPath.Segments.ToList()
        Dim lineCount = segments.OfType(Of ToolShapes.LineSegment2D)().Count()
        Dim arcCount = segments.OfType(Of ToolShapes.ArcSegment2D)().Count()
        If lineCount <> 4 OrElse (arcCount <> 0 AndAlso arcCount <> 4) OrElse
           segments.Count <> lineCount + arcCount OrElse
           profile.Segments.Count <> segments.Count Then Return Nothing

        ' Recover the two nominal diamond axes from the original Double geometry.
        ' Sharp corners: opposing vertices. Rounded corners: opposing arc centers
        ' plus both radii, giving the actual outside-to-outside dimensions.
        Dim px(3) As Double
        Dim py(3) As Double
        Dim radii(3) As Double
        Dim pointCount As Integer = 0
        For Each segment As GeoProfileSegment In profile.Segments
            If arcCount = 0 Then
                Dim line = TryCast(segment.Entity, GeoLine)
                If line Is Nothing Then Return Nothing
                Dim pt = If(segment.Reversed, line.EndPoint, line.StartPoint)
                If pt Is Nothing Then Return Nothing
                px(pointCount) = CDbl(pt.X)
                py(pointCount) = CDbl(pt.Y)
            Else
                Dim arc = TryCast(segment.Entity, GeoArc)
                If arc Is Nothing Then
                    If Not TypeOf segment.Entity Is GeoLine Then Return Nothing
                    Continue For
                End If
                If arc.Center Is Nothing OrElse
                   Not IsFinite(arc.Radius) OrElse arc.Radius <= 0.0 Then Return Nothing
                px(pointCount) = CDbl(arc.Center.X)
                py(pointCount) = CDbl(arc.Center.Y)
                radii(pointCount) = arc.Radius
            End If
            If Not IsFinite(px(pointCount)) OrElse
               Not IsFinite(py(pointCount)) Then Return Nothing
            pointCount += 1
        Next
        If pointCount <> 4 Then Return Nothing

        If radii.Max() - radii.Min() > numericalTolerance Then Return Nothing
        Dim nominalRadius As Double = radii.Average()
        Dim nominalSizes(1) As Double
        Dim axisAngles(1) As Double

        For axis As Integer = 0 To 1
            Dim dx As Double = px(axis + 2) - px(axis)
            Dim dy As Double = py(axis + 2) - py(axis)
            Dim distance As Double = Math.Sqrt(dx * dx + dy * dy)
            If Not IsFinite(distance) OrElse distance <= numericalTolerance Then Return Nothing
            nominalSizes(axis) = distance + radii(axis) + radii(axis + 2)
            If Not IsFinite(nominalSizes(axis)) OrElse
               nominalSizes(axis) / 2.0 <= nominalRadius Then Return Nothing
            axisAngles(axis) = Math.Atan2(dy, dx) * 180.0 / Math.PI
        Next

        Dim centerX As Double = px(0) / 4.0 + px(1) / 4.0 + px(2) / 4.0 + px(3) / 4.0
        Dim centerY As Double = py(0) / 4.0 + py(1) / 4.0 + py(2) / 4.0 + py(3) / 4.0
        If Not IsFinite(centerX) OrElse Not IsFinite(centerY) Then Return Nothing

        ' Both axis mappings are valid possibilities. Rebuild the actual nominal
        ' profile, then verify every segment by rigid comparison (no scaling).
        ' This rejects skewed quadrilaterals, unequal radii and non-tangent arcs.
        Dim nominalPaths(1) As ToolShapes.IPath2D
        Dim indexedMatches(1) As StandardShapeMatchResult
        For axis As Integer = 0 To 1
            Dim nominalShape As New ToolShapes.DiamondToolShape(
                nominalSizes(1 - axis), nominalSizes(axis), nominalRadius)
            nominalPaths(axis) = nominalShape.CuttingProfile
            If Not HasMatchingSegmentStructure(partPath, nominalPaths(axis),
                                               numericalTolerance) Then Continue For
            indexedMatches(axis) = MatchStandardPaths(
                partPath, nominalPaths(axis), False, axisAngles(axis), numericalTolerance)
        Next
        If indexedMatches(0) Is Nothing AndAlso indexedMatches(1) Is Nothing Then Return Nothing

        Dim best As StandardShapeMatchResult = Nothing
        Dim bestClass As Integer = Integer.MaxValue
        Dim bestMaximum As Double = Double.MaxValue
        Dim bestTotal As Double = Double.MaxValue

        For Each member As ToolSetupMember In AppData.ToolSetupMembers
            If member.ToolSetupID <> toolSetupID Then Continue For
            Dim station = AppData.StationsTable.Rows.FirstOrDefault(
                Function(s) CInt(s("ID")) = member.StationID)
            If station Is Nothing Then Continue For
            Dim tool As Tool = AppData.ToolCrib.FirstOrDefault(
                Function(t) t.ID = member.ToolID)
            If tool Is Nothing OrElse tool.TypeID <> 19 Then Continue For

            Dim shape As ToolShapes.ToolShape = Nothing
            If Not ToolShapeResolver.TryResolve(member.ID, tool, shape) Then Continue For
            If Not TypeOf shape Is ToolShapes.DiamondToolShape Then Continue For
            If Not HasMatchingSegmentStructure(partPath, shape.CuttingProfile,
                                               numericalTolerance) Then Continue For

            ' Do not use hole size tolerance to authorize a corner radius change.
            ' A sharp profile needs a sharp tool; rounded tools must agree with
            ' all four original radii within numerical comparison allowance.
            Dim toolArcs = shape.CuttingProfile.Segments.
                OfType(Of ToolShapes.ArcSegment2D)().ToList()
            If toolArcs.Count <> arcCount Then Continue For
            If arcCount = 4 AndAlso toolArcs.Any(
                Function(a) radii.Any(Function(r) Math.Abs(a.Radius - r) > numericalTolerance)) Then Continue For

            Dim toolLength As Double
            Dim toolWidth As Double
            If Not TryGetPositiveToolDimension(tool, "Length", toolLength) OrElse
               Not TryGetPositiveToolDimension(tool, "Width", toolWidth) Then Continue For

            Dim autoIndex As Boolean = IsAutoIndexStation(member)
            If Not autoIndex AndAlso Not IsFinite(member.IndexAngle) Then Continue For

            For axis As Integer = 0 To 1
                If indexedMatches(axis) Is Nothing Then Continue For

                If Not IsDimensionWithinHoleTolerance(toolLength, nominalSizes(axis),
                                                      plusTolerance, minusTolerance) OrElse
                   Not IsDimensionWithinHoleTolerance(toolWidth, nominalSizes(1 - axis),
                                                      plusTolerance, minusTolerance) Then Continue For

                Dim orientation As StandardShapeMatchResult = indexedMatches(axis)
                If Not autoIndex Then
                    Dim delta As Double = (member.IndexAngle - axisAngles(axis)) * Math.PI / 180.0
                    If Math.Abs(Math.Cos(delta)) <= Math.Abs(Math.Sin(delta)) Then Continue For
                    orientation = MatchStandardPaths(partPath, nominalPaths(axis), False,
                                                     member.IndexAngle, numericalTolerance)
                    If orientation Is Nothing Then Continue For
                End If

                If TryImproveToleranceRank(toolLength - nominalSizes(axis),
                                           toolWidth - nominalSizes(1 - axis),
                                           numericalTolerance, bestClass,
                                           bestMaximum, bestTotal) Then
                    best = New StandardShapeMatchResult With {
                        .ToolSetupMemberID = member.ID,
                        .X = centerX,
                        .Y = centerY,
                        .Angle = orientation.Angle
                    }
                End If
            Next
        Next

        Return best
    End Function

    ' Shared two-dimension ranking. Numerical noise is neutral for ranking only;
    ' it does not enlarge the configured manufacturing tolerance window.
    Private Shared Function TryImproveToleranceRank(
        dx As Double, dy As Double, numericalTolerance As Double,
        ByRef bestClass As Integer, ByRef bestMaximum As Double,
        ByRef bestTotal As Double) As Boolean

        Dim hasOversize As Boolean = dx > numericalTolerance OrElse dy > numericalTolerance
        Dim hasUndersize As Boolean = dx < -numericalTolerance OrElse dy < -numericalTolerance
        Dim rank As Integer
        If Not hasUndersize Then
            rank = 0 ' Oversized (or numerically nominal)
        ElseIf hasOversize Then
            rank = 1 ' Mixed
        Else
            rank = 2 ' Undersized
        End If
        Dim maximum As Double = Math.Max(Math.Abs(dx), Math.Abs(dy))
        Dim total As Double = Math.Abs(dx) + Math.Abs(dy)

        If rank < bestClass OrElse
           (rank = bestClass AndAlso (maximum < bestMaximum OrElse
            (maximum = bestMaximum AndAlso total < bestTotal))) Then
            bestClass = rank
            bestMaximum = maximum
            bestTotal = total
            Return True
        End If
        Return False
    End Function

    Private Shared Function TryGetPositiveToolDimension(
        tool As Tool, fieldName As String, ByRef dimension As Double) As Boolean

        dimension = 0.0
        If tool.Attributes Is Nothing Then Return False
        Dim key As String = tool.Attributes.Keys.FirstOrDefault(
            Function(k) String.Equals(k, fieldName, StringComparison.OrdinalIgnoreCase))
        If key Is Nothing OrElse tool.Attributes(key) Is Nothing Then Return False
        Try
            dimension = Convert.ToDouble(tool.Attributes(key), Globalization.CultureInfo.InvariantCulture)
        Catch
            Return False
        End Try
        Return IsFinite(dimension) AndAlso dimension > 0.0
    End Function

    Private Shared Function IsDimensionWithinHoleTolerance(
        toolSize As Double, partSize As Double,
        plusTolerance As Double, minusTolerance As Double) As Boolean

        Dim difference As Double = toolSize - partSize
        ' Only compensate for Double arithmetic at an inclusive boundary.
        ' This is not the geometry numerical tolerance or a machining allowance.
        Dim roundoff As Double = 16.0 * 0.00000000000000022204460492503131 * Math.Max(toolSize, partSize)
        Return difference >= -minusTolerance - roundoff AndAlso
               difference <= plusTolerance + roundoff
    End Function

    Private Shared Function IsFinite(value As Double) As Boolean
        Return Not Double.IsNaN(value) AndAlso Not Double.IsInfinity(value)
    End Function

    Private Shared Function IsSingleContinuousPath(segments As List(Of ToolShapes.IPathSegment),
                                                    tolerance As Double) As Boolean
        If segments.Count = 0 Then Return False
        For i As Integer = 0 To segments.Count - 1
            Dim s = segments(i)
            If s Is Nothing OrElse Not IsFinite(s.Length) OrElse s.Length <= 0 Then Return False
            Dim nextSegment = segments((i + 1) Mod segments.Count)
            If nextSegment Is Nothing Then Return False
            If Not PointsMatch(s.EndPointD.X, s.EndPointD.Y, nextSegment.StartPointD, tolerance) Then Return False
        Next
        Return True
    End Function

    Private Shared Function PointsMatch(x As Double, y As Double, p As PointD,
                                        tolerance As Double) As Boolean
        Return (x - CDbl(p.X)) ^ 2 + (y - CDbl(p.Y)) ^ 2 <= tolerance ^ 2
    End Function

    Private Shared Function TransformedPointMatches(source As PointD, target As PointD,
                                                     c As Double, s As Double,
                                                     x As Double, y As Double,
                                                     tolerance As Double) As Boolean
        Return PointsMatch(c * source.X - s * source.Y + x,
                           s * source.X + c * source.Y + y, target, tolerance)
    End Function

    Private Shared Function MatchStandardPaths(partPath As ToolShapes.IPath2D,
                                               toolPath As ToolShapes.IPath2D,
                                               autoIndex As Boolean, loadedAngle As Double,
                                               tolerance As Double) As StandardShapeMatchResult
        Dim p = partPath.Segments.ToList()
        Dim t = toolPath.Segments.ToList()
        If Not IsSingleContinuousPath(p, tolerance) OrElse Not IsSingleContinuousPath(t, tolerance) Then Return Nothing
        If Not autoIndex AndAlso Not IsFinite(loadedAngle) Then Return Nothing
        ' Use a nonzero chord to establish the rotation. Full-circle-only
        ' paths are not handled by this non-round matcher.
        Dim anchor As Integer = -1
        Dim longest As Double = 0
        For i As Integer = 0 To t.Count - 1
            Dim dx As Double = CDbl(t(i).EndPointD.X) - t(i).StartPointD.X
            Dim dy As Double = CDbl(t(i).EndPointD.Y) - t(i).StartPointD.Y
            Dim chord As Double = dx * dx + dy * dy
            If chord > longest Then
                longest = chord
                anchor = i
            End If
        Next
        If anchor < 0 OrElse longest <= tolerance ^ 2 Then Return Nothing
        For Each reverse As Boolean In New Boolean() {False, True}
            Dim direction As Integer = If(reverse, -1, 1)
            For offset As Integer = 0 To p.Count - 1
                Dim a = t(anchor)
                Dim b = p((offset + direction * anchor + p.Count) Mod p.Count)
                If a.SegmentType <> b.SegmentType Then Continue For
                Dim bs As PointD = If(reverse, b.EndPointD, b.StartPointD)
                Dim be As PointD = If(reverse, b.StartPointD, b.EndPointD)
                Dim angle As Double = loadedAngle * Math.PI / 180.0
                If autoIndex Then
                    angle = Math.Atan2(CDbl(be.Y) - bs.Y, CDbl(be.X) - bs.X) -
                            Math.Atan2(CDbl(a.EndPointD.Y) - a.StartPointD.Y,
                                       CDbl(a.EndPointD.X) - a.StartPointD.X)
                End If
                Dim c As Double = Math.Cos(angle)
                Dim s As Double = Math.Sin(angle)
                Dim x As Double = bs.X - (c * a.StartPointD.X - s * a.StartPointD.Y)
                Dim y As Double = bs.Y - (s * a.StartPointD.X + c * a.StartPointD.Y)
                Dim matched As Boolean = True
                For i As Integer = 0 To t.Count - 1
                    Dim ts = t(i)
                    Dim ps = p((offset + direction * i + p.Count) Mod p.Count)
                    If Not SegmentsMatch(ts, ps, reverse, c, s, x, y, tolerance) Then
                        matched = False
                        Exit For
                    End If
                Next
                If matched Then
                    Dim degrees As Double = (angle * 180.0 / Math.PI) Mod 360.0
                    If degrees < 0 Then degrees += 360.0
                    Return New StandardShapeMatchResult With {.X = x, .Y = y, .Angle = degrees}
                End If
            Next
        Next
        Return Nothing
    End Function

    Private Shared Function SegmentsMatch(t As ToolShapes.IPathSegment,
                                          p As ToolShapes.IPathSegment,
                                          reverse As Boolean, c As Double, s As Double,
                                          x As Double, y As Double, tolerance As Double) As Boolean
        If t.SegmentType <> p.SegmentType Then Return False
        If Not TransformedPointMatches(t.StartPointD, If(reverse, p.EndPointD, p.StartPointD), c, s, x, y, tolerance) Then Return False
        If Not TransformedPointMatches(t.EndPointD, If(reverse, p.StartPointD, p.EndPointD), c, s, x, y, tolerance) Then Return False
        If TypeOf t Is ToolShapes.LineSegment2D Then
            Return TypeOf p Is ToolShapes.LineSegment2D
        End If
        Dim ta = TryCast(t, ToolShapes.ArcSegment2D)
        Dim pa = TryCast(p, ToolShapes.ArcSegment2D)
        If ta Is Nothing OrElse pa Is Nothing Then Return False
        If ta.IsClockwise <> (pa.IsClockwise Xor reverse) Then Return False
        If Math.Abs(ta.Radius - pa.Radius) > tolerance Then Return False
        If Not TransformedPointMatches(ta.CenterD, pa.CenterD, c, s, x, y, tolerance) Then Return False
        Dim tw = ToolShapes.Geometry2D.GetDirectedArcSweep(ta.StartAngle, ta.EndAngle, ta.IsClockwise)
        Dim pw = ToolShapes.Geometry2D.GetDirectedArcSweep(pa.StartAngle, pa.EndAngle, pa.IsClockwise)
        If Not IsFinite(tw) OrElse Not IsFinite(pw) Then Return False
        Return Math.Abs(tw - pw) * Math.Max(ta.Radius, pa.Radius) <= tolerance
    End Function

    ' Stage 4 regression: exercises the production matcher without modifying
    ' AppData, tool setups, machine tolerances or machining features.
    Public Shared Sub TestStage4StandardMatching()
        Const tolerance As Double = 0.000001
        Const tx As Double = 1000000.123456789
        Const ty As Double = -1000000.234567891
        Const rotation As Double = 37.125
        Const angleTolerance As Double = 0.000001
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

        System.Diagnostics.Debug.WriteLine("===== STAGE 4 STANDARD MATCHING PRECISION TEST =====")

        Dim shapes As ToolShapes.ToolShape() = {
            New ToolShapes.SquareToolShape(0.750123456, 0.0),
            New ToolShapes.RectangularToolShape(1.500123456, 0.600234567, 0.0),
            New ToolShapes.ObroundToolShape(0.600234567, 1.500123456),
            New ToolShapes.DiamondToolShape(0.583123456, 0.905234567, 0.05),
            New ToolShapes.DoubleDToolShape(0.640123456, 0.375234567),
            New ToolShapes.KeyholeToolShape(1.343123456, 0.250234567, 0.093345678)
        }

        For Each shape In shapes
            Dim name As String = shape.GetType().Name
            Dim toolPath = shape.CuttingProfile
            For Each reverse As Boolean In New Boolean() {False, True}
                Dim label As String = name & If(reverse, " reversed", " forward")
                Dim partPath = Stage4TransformTestPath(toolPath, tx, ty, rotation, reverse)
                check(label & " - continuous translated geometry",
                      HasMatchingSegmentStructure(partPath, toolPath, tolerance))
                For Each autoIndex As Boolean In New Boolean() {False, True}
                    Dim mode As String = label & If(autoIndex, " auto-index", " fixed")
                    Dim result = MatchStandardPaths(partPath, toolPath, autoIndex,
                                                    If(autoIndex, 0.0, rotation), tolerance)
                    check(mode & " - matched", result IsNot Nothing)
                    check(mode & " - X position", result IsNot Nothing AndAlso
                          Math.Abs(result.X - tx) <= 0.00000001)
                    check(mode & " - Y position", result IsNot Nothing AndAlso
                          Math.Abs(result.Y - ty) <= 0.00000001)
                    ' Symmetric tools may have multiple equivalent orientations.
                    ' A keyhole has one orientation, so verify its actual angle.
                    If Not autoIndex OrElse TypeOf shape Is ToolShapes.KeyholeToolShape Then
                        check(mode & " - angle", result IsNot Nothing AndAlso
                              Math.Abs(((result.Angle - rotation + 540.0) Mod 360.0) - 180.0) <= angleTolerance)
                    End If
                Next

                check(label & " - incorrect fixed angle rejected",
                      MatchStandardPaths(partPath, toolPath, False, rotation + 13.0, tolerance) Is Nothing)
            Next
        Next

        Dim rect = shapes(1).CuttingProfile
        Dim tooLarge As New ToolShapes.RectangularToolShape(1.500143456, 0.600254567, 0.0)
        Dim tooSmall As New ToolShapes.RectangularToolShape(1.500103456, 0.600214567, 0.0)
        Dim translatedRect = Stage4TransformTestPath(rect, tx, ty, rotation, False)
        check("Exact matcher rejects larger rectangle",
              MatchStandardPaths(translatedRect, tooLarge.CuttingProfile, True, 0.0, tolerance) Is Nothing)
        check("Exact matcher rejects smaller rectangle",
              MatchStandardPaths(translatedRect, tooSmall.CuttingProfile, True, 0.0, tolerance) Is Nothing)

        ' A gap much smaller than the Single spacing at this translation must
        ' still be detected; a gap within comparison tolerance is accepted.
        Dim gapped = translatedRect.Segments.ToList()
        Dim first = gapped(0)
        gapped(0) = New ToolShapes.LineSegment2D(
            New PointD(first.StartPointD.X + 0.00001, first.StartPointD.Y),
            first.EndPointD)
        check("Translated gap above numerical tolerance rejected",
              Not IsSingleContinuousPath(gapped, tolerance))
        gapped(0) = New ToolShapes.LineSegment2D(
            New PointD(first.StartPointD.X + 0.0000001, first.StartPointD.Y),
            first.EndPointD)
        check("Translated gap within numerical tolerance accepted",
              IsSingleContinuousPath(gapped, tolerance))

        Dim arc = shapes(2).CuttingProfile.Segments.OfType(Of ToolShapes.ArcSegment2D)().First()
        Dim oppositeArc As New ToolShapes.ArcSegment2D(
            arc.CenterD, arc.Radius, arc.StartAngle, arc.EndAngle, Not arc.IsClockwise)
        check("Arc with same endpoints but wrong sweep rejected",
              Not SegmentsMatch(arc, oppositeArc, False, 1.0, 0.0, 0.0, 0.0, tolerance))

        System.Diagnostics.Debug.WriteLine("------------------------------------")
        System.Diagnostics.Debug.WriteLine($"Passed: {passed}")
        System.Diagnostics.Debug.WriteLine($"Failed: {failed}")
        System.Diagnostics.Debug.WriteLine("====================================")
    End Sub

    Private Shared Function Stage4TransformTestPath(
        source As ToolShapes.IPath2D,
        x As Double, y As Double, degrees As Double,
        reverse As Boolean) As ToolShapes.Path2D

        Dim radians As Double = degrees * Math.PI / 180.0
        Dim c As Double = Math.Cos(radians)
        Dim s As Double = Math.Sin(radians)
        Dim transform As Func(Of PointD, PointD) =
            Function(p) New PointD(c * p.X - s * p.Y + x,
                                   s * p.X + c * p.Y + y)

        Dim segments = source.Segments.ToList()
        If reverse Then segments.Reverse()

        Dim result As New ToolShapes.Path2D()
        ' Shift starting segment to exercise cyclic correspondence.
        For i As Integer = 0 To segments.Count - 1
            Dim segment = segments((i + 1) Mod segments.Count)
            Dim arc = TryCast(segment, ToolShapes.ArcSegment2D)
            If arc Is Nothing Then
                result.Add(New ToolShapes.LineSegment2D(
                    transform(If(reverse, segment.EndPointD, segment.StartPointD)),
                    transform(If(reverse, segment.StartPointD, segment.EndPointD))))
            Else
                result.Add(New ToolShapes.ArcSegment2D(
                    transform(arc.CenterD), arc.Radius,
                    If(reverse, arc.EndAngle, arc.StartAngle) + radians,
                    If(reverse, arc.StartAngle, arc.EndAngle) + radians,
                    arc.IsClockwise Xor reverse))
            End If
        Next
        Return result
    End Function
End Class
