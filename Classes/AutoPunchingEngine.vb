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
    ' CTG exact single-hit match. The caller handles profile classification,
    ' layer directives and already-tooled geometry.
    ' Only Custom and Forming participate. No Hole +/- allowance is applied.
    Public Shared Function FindExactCtgPunch(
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
            If tool Is Nothing OrElse (tool.TypeID <> 25 AndAlso tool.TypeID <> 29) Then
                Continue For
            End If

            Dim shape As ToolShapes.ToolShape = Nothing
            If Not ToolShapeResolver.TryResolve(member.ID, tool, shape) Then Continue For
            If Not TypeOf shape Is ToolShapes.CustomToolShape Then Continue For

            Dim result As StandardShapeMatchResult =
                MatchCtgPaths(partPath, shape.CuttingProfile,
                              IsAutoIndexStation(member), member.IndexAngle, tolerance)

            If result IsNot Nothing Then
                result.ToolSetupMemberID = member.ID
                Return result
            End If
        Next

        Return Nothing
    End Function

    Private Shared Function MatchCtgPaths(
        partPath As ToolShapes.IPath2D,
        toolPath As ToolShapes.IPath2D,
        autoIndex As Boolean,
        loadedAngle As Double,
        tolerance As Double) As StandardShapeMatchResult

        If Not HasMatchingSegmentStructure(partPath, toolPath, tolerance) Then Return Nothing

        ' A single full-circle arc has no usable endpoint chord. Its center
        ' can be matched directly without depending on its arbitrary start angle.
        If toolPath.Segments.Count() = 1 Then
            Dim toolArc = TryCast(toolPath.Segments.First(), ToolShapes.ArcSegment2D)
            Dim partArc = TryCast(partPath.Segments.First(), ToolShapes.ArcSegment2D)

            If toolArc Is Nothing OrElse partArc Is Nothing Then Return Nothing
            If Not IsFinite(toolArc.Radius) OrElse toolArc.Radius <= 0 OrElse
               Not IsFinite(partArc.Radius) OrElse partArc.Radius <= 0 Then Return Nothing

            Dim toolSweep As Double = ToolShapes.Geometry2D.GetDirectedArcSweep(
                toolArc.StartAngle, toolArc.EndAngle, toolArc.IsClockwise)
            Dim partSweep As Double = ToolShapes.Geometry2D.GetDirectedArcSweep(
                partArc.StartAngle, partArc.EndAngle, partArc.IsClockwise)

            If Not IsFinite(toolSweep) OrElse Not IsFinite(partSweep) Then Return Nothing
            If Math.Abs(2.0 * Math.PI - toolSweep) * toolArc.Radius > tolerance OrElse
               Math.Abs(2.0 * Math.PI - partSweep) * partArc.Radius > tolerance OrElse
               Math.Abs(toolArc.Radius - partArc.Radius) > tolerance Then Return Nothing

            ' Preserve the loaded angle when the circle has no unique
            ' orientation. Do not invent a value for an invalid setup.
            If Not IsFinite(loadedAngle) Then Return Nothing

            Dim degrees As Double = loadedAngle Mod 360.0
            If degrees < 0 Then degrees += 360.0
            Dim radians As Double = degrees * Math.PI / 180.0
            Dim c As Double = Math.Cos(radians)
            Dim s As Double = Math.Sin(radians)

            ' Match transformed circle centers, NOT the CTG origin to the
            ' part circle center. The circle itself may be eccentric.
            Dim x As Double = partArc.CenterD.X -
                (c * toolArc.CenterD.X - s * toolArc.CenterD.Y)
            Dim y As Double = partArc.CenterD.Y -
                (s * toolArc.CenterD.X + c * toolArc.CenterD.Y)

            If Not IsFinite(x) OrElse Not IsFinite(y) Then Return Nothing

            Return New StandardShapeMatchResult With {
                .X = x,
                .Y = y,
                .Angle = degrees
            }
        End If

        ' Existing exact comparison preserves the original tool origin and
        ' orientation and supports cyclic starts and reversed traversal.
        Return MatchStandardPaths(partPath, toolPath, autoIndex, loadedAngle, tolerance)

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
        Dim lineCount As Integer = segments.OfType(Of ToolShapes.LineSegment2D)().Count()
        Dim arcCount As Integer = segments.OfType(Of ToolShapes.ArcSegment2D)().Count()
        If lineCount <> 4 OrElse (arcCount <> 0 AndAlso arcCount <> 4) OrElse
           segments.Count <> lineCount + arcCount OrElse
           profile.Segments.Count <> segments.Count Then Return Nothing

        ' Rounded rectangles require four alternating straight sides and corner arcs.
        ' Read the original Double radii, not the display geometry.
        Dim radii As New List(Of Double)
        If arcCount = 4 Then
            For i As Integer = 0 To profile.Segments.Count - 1
                Dim entry = profile.Segments(i)
                Dim nextEntry = profile.Segments((i + 1) Mod profile.Segments.Count)
                If TypeOf entry.Entity Is GeoLine Then
                    If Not TypeOf nextEntry.Entity Is GeoArc Then Return Nothing
                Else
                    Dim arc = TryCast(entry.Entity, GeoArc)
                    If arc Is Nothing OrElse arc.Center Is Nothing OrElse
                       Not TypeOf nextEntry.Entity Is GeoLine OrElse
                       Not IsFinite(arc.Radius) OrElse arc.Radius <= 0.0 Then Return Nothing
                    radii.Add(arc.Radius)
                End If
            Next
            If radii.Count <> 4 OrElse
               radii.Max() - radii.Min() > numericalTolerance Then Return Nothing
        End If
        Dim nominalRadius As Double = If(arcCount = 4, radii.Average(), 0.0)

        ' Adjacent sides define the two local axes; for rounded corners,
        ' the full outside dimension includes the two adjacent corner radii.
        Dim sideLengths(3) As Double
        Dim axisAngles(1) As Double
        Dim centerX As Double = 0.0
        Dim centerY As Double = 0.0
        Dim sideIndex As Integer = 0

        For i As Integer = 0 To profile.Segments.Count - 1
            Dim segment = profile.Segments(i)
            Dim line = TryCast(segment.Entity, GeoLine)
            If line Is Nothing Then
                If arcCount = 4 AndAlso TypeOf segment.Entity Is GeoArc Then Continue For
                Return Nothing
            End If
            If sideIndex >= 4 Then Return Nothing
            Dim startPt = If(segment.Reversed, line.EndPoint, line.StartPoint)
            Dim endPt = If(segment.Reversed, line.StartPoint, line.EndPoint)
            If startPt Is Nothing OrElse endPt Is Nothing Then Return Nothing
            Dim dx As Double = CDbl(endPt.X) - CDbl(startPt.X)
            Dim dy As Double = CDbl(endPt.Y) - CDbl(startPt.Y)
            Dim sideLength As Double = Math.Sqrt(dx * dx + dy * dy)
            If Not IsFinite(sideLength) OrElse sideLength <= numericalTolerance Then Return Nothing
            If arcCount = 4 Then
                Dim previousArc = TryCast(profile.Segments(
                    (i + profile.Segments.Count - 1) Mod profile.Segments.Count).Entity, GeoArc)
                Dim nextArc = TryCast(profile.Segments(
                    (i + 1) Mod profile.Segments.Count).Entity, GeoArc)
                If previousArc Is Nothing OrElse nextArc Is Nothing Then Return Nothing
                sideLength += previousArc.Radius + nextArc.Radius
                If Not IsFinite(sideLength) Then Return Nothing
            End If
            sideLengths(sideIndex) = sideLength
            If sideIndex < 2 Then axisAngles(sideIndex) = Math.Atan2(dy, dx) * 180.0 / Math.PI
            centerX += CDbl(startPt.X) / 4.0
            centerY += CDbl(startPt.Y) / 4.0
            sideIndex += 1
        Next
        If sideIndex <> 4 Then Return Nothing
        If Not IsFinite(centerX) OrElse Not IsFinite(centerY) Then Return Nothing
        If Math.Abs(sideLengths(0) - sideLengths(2)) > numericalTolerance OrElse
           Math.Abs(sideLengths(1) - sideLengths(3)) > numericalTolerance Then Return Nothing

        Dim nominalSizes As Double() = {
            (sideLengths(0) + sideLengths(2)) / 2.0,
            (sideLengths(1) + sideLengths(3)) / 2.0
        }

        If nominalSizes.Any(Function(size) Not IsFinite(size) OrElse
            size / 2.0 <= nominalRadius) Then Return Nothing

        ' Validate BOTH possible mappings of tool X/Y to the part's local axes.
        ' A rigid nominal rectangle comparison also rejects skewed quadrilaterals,
        ' non-tangent arcs and incorrect corner sweeps.
        Dim nominalPaths(1) As ToolShapes.IPath2D
        Dim indexedMatches(1) As StandardShapeMatchResult
        For axis As Integer = 0 To 1
            Dim nominalShape As New ToolShapes.RectangularToolShape(
                nominalSizes(axis), nominalSizes(1 - axis), nominalRadius)
            nominalPaths(axis) = nominalShape.CuttingProfile
            If Not HasMatchingSegmentStructure(partPath, nominalPaths(axis),
                                               numericalTolerance) Then Continue For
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
            If Not HasMatchingSegmentStructure(partPath, shape.CuttingProfile,
                                               numericalTolerance) Then Continue For

            ' Hole +/- applies to full Length and Width only.
            ' The corner radius must match each original corner numerically.
            Dim toolArcs = shape.CuttingProfile.Segments.
                OfType(Of ToolShapes.ArcSegment2D)().ToList()
            If toolArcs.Count <> arcCount Then Continue For
            If arcCount = 4 AndAlso toolArcs.Any(
                Function(a) Not IsFinite(a.Radius) OrElse
                    radii.Any(Function(r) Math.Abs(a.Radius - r) > numericalTolerance)) Then Continue For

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

    ' Single-hit tolerance fallback for the standard four-arm Corner Radius tool.
    ' Hole +/- applies to Radius and overall Width; Web must match numerically.
    Public Shared Function FindToleranceCornerRadiusPunch(
        profile As GeoProfile,
        toolSetupID As Integer,
        machineDef As MachineDefinition,
        numericalTolerance As Double) As StandardShapeMatchResult

        If machineDef Is Nothing OrElse
           Not IsFinite(numericalTolerance) OrElse numericalTolerance <= 0.0 Then Return Nothing

        Dim plusTolerance As Double = Math.Max(0.0, machineDef.Hole_Plus_Tolerance)
        Dim minusTolerance As Double = Math.Max(0.0, machineDef.Hole_Minus_Tolerance)
        If Not IsFinite(plusTolerance) OrElse Not IsFinite(minusTolerance) Then Return Nothing
        If plusTolerance = 0.0 AndAlso minusTolerance = 0.0 Then Return Nothing

        Dim partPath = GetStandardShapeComparisonPath(profile, numericalTolerance)
        If partPath Is Nothing Then Return Nothing

        Dim segments = partPath.Segments.ToList()
        If segments.Count <> 16 OrElse profile.Segments.Count <> 16 OrElse
           segments.OfType(Of ToolShapes.LineSegment2D)().Count() <> 12 OrElse
           segments.OfType(Of ToolShapes.ArcSegment2D)().Count() <> 4 Then Return Nothing

        ' In either traversal direction, each concave arc is followed by
        ' three lines: arm flank, outer cap (Web), arm flank.
        ' Opposite outer cap midpoints define the full arm-to-arm Width.
        ' Read the Double comparison geometry; never infer from screen bounds.
        Dim radii(3) As Double
        Dim webs(3) As Double
        Dim capX(3) As Double
        Dim capY(3) As Double
        Dim arcIndex As Integer = segments.FindIndex(
            Function(s) TypeOf s Is ToolShapes.ArcSegment2D)
        If arcIndex < 0 Then Return Nothing

        For i As Integer = 0 To 3
            Dim index As Integer = (arcIndex + 4 * i) Mod segments.Count
            Dim arc = TryCast(segments(index), ToolShapes.ArcSegment2D)
            If arc Is Nothing OrElse Not IsFinite(arc.Radius) OrElse
               arc.Radius <= 0.0 Then Return Nothing

            Dim flank1 = TryCast(segments((index + 1) Mod segments.Count), ToolShapes.LineSegment2D)
            Dim cap = TryCast(segments((index + 2) Mod segments.Count), ToolShapes.LineSegment2D)
            Dim flank2 = TryCast(segments((index + 3) Mod segments.Count), ToolShapes.LineSegment2D)
            If flank1 Is Nothing OrElse cap Is Nothing OrElse flank2 Is Nothing Then Return Nothing
            If flank1.Length <= numericalTolerance OrElse
               flank2.Length <= numericalTolerance Then Return Nothing

            radii(i) = arc.Radius
            webs(i) = cap.Length
            If Not IsFinite(webs(i)) OrElse webs(i) <= numericalTolerance Then Return Nothing

            capX(i) = cap.StartPointD.X / 2.0 + cap.EndPointD.X / 2.0
            capY(i) = cap.StartPointD.Y / 2.0 + cap.EndPointD.Y / 2.0
            If Not IsFinite(capX(i)) OrElse Not IsFinite(capY(i)) Then Return Nothing
        Next

        If radii.Max() - radii.Min() > numericalTolerance OrElse
           webs.Max() - webs.Min() > numericalTolerance Then Return Nothing

        Dim widths(1) As Double
        For axis As Integer = 0 To 1
            Dim dx As Double = capX(axis + 2) - capX(axis)
            Dim dy As Double = capY(axis + 2) - capY(axis)
            widths(axis) = Math.Sqrt(dx * dx + dy * dy)
            If Not IsFinite(widths(axis)) OrElse widths(axis) <= numericalTolerance Then Return Nothing
        Next
        If Math.Abs(widths(0) - widths(1)) > numericalTolerance Then Return Nothing

        Dim nominalRadius As Double = radii.Average()
        Dim nominalWeb As Double = webs.Average()
        Dim nominalWidth As Double = widths(0) / 2.0 + widths(1) / 2.0

        If Not IsFinite(nominalRadius) OrElse Not IsFinite(nominalWeb) OrElse
           Not IsFinite(nominalWidth) OrElse nominalRadius <= 0.0 OrElse
           nominalWeb <= 0.0 OrElse nominalWeb >= nominalWidth OrElse
           nominalRadius >= (nominalWidth - nominalWeb) / 2.0 Then Return Nothing

        Dim centerX As Double = capX(0) / 4.0 + capX(1) / 4.0 + capX(2) / 4.0 + capX(3) / 4.0
        Dim centerY As Double = capY(0) / 4.0 + capY(1) / 4.0 + capY(2) / 4.0 + capY(3) / 4.0
        If Not IsFinite(centerX) OrElse Not IsFinite(centerY) Then Return Nothing

        ' Rebuild the measured nominal shape and require rigid equivalence.
        ' This rejects malformed arms, unequal leg widths, skew, non-tangent
        ' arcs, wrong sweeps and nonstandard profiles. No scaling is used.
        Dim nominalShape As New ToolShapes.CornerRadiusToolShape(
            nominalRadius, nominalWeb, nominalWidth)
        Dim nominalPath = nominalShape.CuttingProfile
        If Not HasMatchingSegmentStructure(partPath, nominalPath, numericalTolerance) Then Return Nothing

        ' The standard Corner Radius has fourfold rotational symmetry.
        Dim indexedMatch = MatchStandardPaths(
            partPath, nominalPath, True, 0.0, numericalTolerance)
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
            If tool Is Nothing OrElse tool.TypeID <> 20 Then Continue For

            Dim toolRadius As Double
            Dim toolWidth As Double
            Dim toolWeb As Double
            If Not TryGetPositiveToolDimension(tool, "Radius", toolRadius) OrElse
               Not TryGetPositiveToolDimension(tool, "Width", toolWidth) OrElse
               Not TryGetPositiveToolDimension(tool, "Web", toolWeb) Then Continue For

            ' Compare every physical measurement, not just the averages.
            ' Do not use the shape's Web property: it currently returns Width.
            If webs.Any(Function(w) Math.Abs(toolWeb - w) > numericalTolerance) Then Continue For
            If radii.Any(Function(r) Not IsDimensionWithinHoleTolerance(
                toolRadius, r, plusTolerance, minusTolerance)) Then Continue For
            If widths.Any(Function(w) Not IsDimensionWithinHoleTolerance(
                toolWidth, w, plusTolerance, minusTolerance)) Then Continue For

            Dim shape As ToolShapes.ToolShape = Nothing
            If Not ToolShapeResolver.TryResolve(member.ID, tool, shape) Then Continue For
            If Not TypeOf shape Is ToolShapes.CornerRadiusToolShape Then Continue For
            If Not HasMatchingSegmentStructure(partPath, shape.CuttingProfile,
                                               numericalTolerance) Then Continue For

            Dim orientation As StandardShapeMatchResult = indexedMatch
            If Not IsAutoIndexStation(member) Then
                If Not IsFinite(member.IndexAngle) Then Continue For
                orientation = MatchStandardPaths(
                    partPath, nominalPath, False, member.IndexAngle, numericalTolerance)
                If orientation Is Nothing Then Continue For
            End If

            If TryImproveToleranceRank(toolRadius - nominalRadius,
                                       toolWidth - nominalWidth, numericalTolerance,
                                       bestClass, bestMaximum, bestTotal) Then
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

    Public Shared Function FindToleranceSingleDPunch(
        profile As GeoProfile,
        toolSetupID As Integer,
        machineDef As MachineDefinition,
        numericalTolerance As Double) As StandardShapeMatchResult

        Return FindToleranceDPunch(profile, toolSetupID, machineDef,
                                   numericalTolerance, 21)
    End Function

    Public Shared Function FindToleranceDoubleDPunch(
        profile As GeoProfile,
        toolSetupID As Integer,
        machineDef As MachineDefinition,
        numericalTolerance As Double) As StandardShapeMatchResult

        Return FindToleranceDPunch(profile, toolSetupID, machineDef,
                                   numericalTolerance, 22)
    End Function

    Private Shared Function FindToleranceDPunch(
        profile As GeoProfile,
        toolSetupID As Integer,
        machineDef As MachineDefinition,
        numericalTolerance As Double,
        typeID As Integer) As StandardShapeMatchResult

        If typeID <> 21 AndAlso typeID <> 22 Then Return Nothing
        If machineDef Is Nothing OrElse Not IsFinite(numericalTolerance) OrElse
           numericalTolerance <= 0.0 Then Return Nothing

        Dim plusTolerance As Double = Math.Max(0.0, machineDef.Hole_Plus_Tolerance)
        Dim minusTolerance As Double = Math.Max(0.0, machineDef.Hole_Minus_Tolerance)
        If Not IsFinite(plusTolerance) OrElse Not IsFinite(minusTolerance) Then Return Nothing
        If plusTolerance = 0.0 AndAlso minusTolerance = 0.0 Then Return Nothing

        Dim expectedCount As Integer = If(typeID = 21, 2, 4)
        If profile Is Nothing OrElse profile.Segments Is Nothing OrElse
           profile.Segments.Count <> expectedCount Then Return Nothing

        Dim partPath = GetStandardShapeComparisonPath(profile, numericalTolerance)
        If partPath Is Nothing Then Return Nothing

        Dim segments = partPath.Segments.ToList()
        Dim arcs = segments.OfType(Of ToolShapes.ArcSegment2D)().ToList()
        Dim lines = segments.OfType(Of ToolShapes.LineSegment2D)().ToList()
        Dim expectedPairs As Integer = expectedCount \ 2
        If segments.Count <> expectedCount OrElse
           arcs.Count <> expectedPairs OrElse lines.Count <> expectedPairs Then Return Nothing

        Dim diameters As New List(Of Double)
        For Each arc In arcs
            If Not IsFinite(arc.Radius) OrElse arc.Radius <= 0.0 OrElse
               Not IsFinite(arc.CenterD.X) OrElse Not IsFinite(arc.CenterD.Y) Then Return Nothing
            Dim diameter As Double = 2.0 * arc.Radius
            If Not IsFinite(diameter) Then Return Nothing
            diameters.Add(diameter)
        Next
        For Each line In lines
            If Not IsFinite(line.Length) OrElse line.Length <= numericalTolerance Then Return Nothing
        Next

        Dim centerX As Double
        Dim centerY As Double
        Dim widths As New List(Of Double)
        Dim nominalDiameter As Double

        If typeID = 21 Then
            ' SINGLE D: one flat and one arc. The arc center is the tool origin.
            ' Width is the distance from the flat to the opposite circle extremity,
            ' not the flat chord length or the distance to the bounding-box center.
            Dim arc = arcs(0)
            Dim flat = lines(0)
            centerX = arc.CenterD.X
            centerY = arc.CenterD.Y
            nominalDiameter = diameters(0)

            Dim sweep As Double = ToolShapes.Geometry2D.GetDirectedArcSweep(
                arc.StartAngle, arc.EndAngle, arc.IsClockwise)
            If Not IsFinite(sweep) OrElse sweep <= 0.0 OrElse sweep >= 2.0 * Math.PI Then Return Nothing

            ' Direction toward the middle of the retained circular arc. The
            ' signed projection handles both minor and major arc D profiles.
            Dim middleAngle As Double = arc.StartAngle +
                If(arc.IsClockwise, -sweep / 2.0, sweep / 2.0)
            Dim flatX As Double = flat.StartPointD.X / 2.0 + flat.EndPointD.X / 2.0
            Dim flatY As Double = flat.StartPointD.Y / 2.0 + flat.EndPointD.Y / 2.0
            Dim width As Double = arc.Radius +
                (centerX - flatX) * Math.Cos(middleAngle) +
                (centerY - flatY) * Math.Sin(middleAngle)
            widths.Add(width)

        Else
            ' DOUBLE D: two opposite parallel flats and two arcs sharing
            ' the same circle. The measured Width is the flat-to-flat span.
            For i As Integer = 0 To segments.Count - 1
                Dim nextIndex As Integer = (i + 1) Mod segments.Count
                If TypeOf segments(i) Is ToolShapes.LineSegment2D Then
                    If Not TypeOf segments(nextIndex) Is ToolShapes.ArcSegment2D Then Return Nothing
                Else
                    If Not TypeOf segments(nextIndex) Is ToolShapes.LineSegment2D Then Return Nothing
                End If
            Next
            If Math.Abs(arcs(0).Radius - arcs(1).Radius) > numericalTolerance OrElse
               Not PointsMatch(arcs(0).CenterD.X, arcs(0).CenterD.Y,
                               arcs(1).CenterD, numericalTolerance) Then Return Nothing

            centerX = arcs(0).CenterD.X / 2.0 + arcs(1).CenterD.X / 2.0
            centerY = arcs(0).CenterD.Y / 2.0 + arcs(1).CenterD.Y / 2.0
            nominalDiameter = diameters(0) / 2.0 + diameters(1) / 2.0

            For Each flat In lines
                Dim flatX As Double = flat.StartPointD.X / 2.0 + flat.EndPointD.X / 2.0
                Dim flatY As Double = flat.StartPointD.Y / 2.0 + flat.EndPointD.Y / 2.0
                Dim dx As Double = flatX - centerX
                Dim dy As Double = flatY - centerY
                widths.Add(2.0 * Math.Sqrt(dx * dx + dy * dy))
            Next
        End If

        If Not IsFinite(centerX) OrElse Not IsFinite(centerY) OrElse
           Not IsFinite(nominalDiameter) OrElse
           widths.Any(Function(w) Not IsFinite(w) OrElse w <= 0.0 OrElse
                                  w >= nominalDiameter) Then Return Nothing

        ' Double D requires equal offsets from the common arc center.
        If widths.Max() - widths.Min() > numericalTolerance Then Return Nothing
        Dim nominalWidth As Double = widths.Average()
        If Not IsFinite(nominalWidth) OrElse nominalWidth <= 0.0 OrElse
           nominalWidth >= nominalDiameter Then Return Nothing

        ' Rebuild the measured D and rigidly validate every segment. This
        ' rejects malformed flats, incorrect arc sweeps, displaced arc centers
        ' and asymmetric profiles without changing any PartGeo.
        Dim nominalShape As ToolShapes.ToolShape
        If typeID = 21 Then
            nominalShape = New ToolShapes.SingleDToolShape(nominalDiameter, nominalWidth)
        Else
            nominalShape = New ToolShapes.DoubleDToolShape(nominalDiameter, nominalWidth)
        End If
        Dim nominalPath = nominalShape.CuttingProfile
        If Not HasMatchingSegmentStructure(partPath, nominalPath, numericalTolerance) Then Return Nothing

        Dim indexedMatch = MatchStandardPaths(
            partPath, nominalPath, True, 0.0, numericalTolerance)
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
            If tool Is Nothing OrElse tool.TypeID <> typeID Then Continue For

            Dim toolDiameter As Double
            Dim toolWidth As Double
            If Not TryGetPositiveToolDimension(tool, "Diameter", toolDiameter) OrElse
               Not TryGetPositiveToolDimension(tool, "Width", toolWidth) Then Continue For
            If toolWidth >= toolDiameter Then Continue For

            If diameters.Any(Function(d) Not IsDimensionWithinHoleTolerance(
                toolDiameter, d, plusTolerance, minusTolerance)) Then Continue For
            If widths.Any(Function(w) Not IsDimensionWithinHoleTolerance(
                toolWidth, w, plusTolerance, minusTolerance)) Then Continue For

            Dim shape As ToolShapes.ToolShape = Nothing
            If Not ToolShapeResolver.TryResolve(member.ID, tool, shape) Then Continue For
            If typeID = 21 AndAlso Not TypeOf shape Is ToolShapes.SingleDToolShape Then Continue For
            If typeID = 22 AndAlso Not TypeOf shape Is ToolShapes.DoubleDToolShape Then Continue For
            If Not HasMatchingSegmentStructure(partPath, shape.CuttingProfile,
                                               numericalTolerance) Then Continue For

            Dim orientation As StandardShapeMatchResult = indexedMatch
            If Not IsAutoIndexStation(member) Then
                If Not IsFinite(member.IndexAngle) Then Continue For
                orientation = MatchStandardPaths(
                    partPath, nominalPath, False, member.IndexAngle, numericalTolerance)
                If orientation Is Nothing Then Continue For
            End If

            If TryImproveToleranceRank(toolDiameter - nominalDiameter,
                                       toolWidth - nominalWidth, numericalTolerance,
                                       bestClass, bestMaximum, bestTotal) Then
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

    ' Single-hit tolerance fallback for sharp and uniformly rounded trapezoids.
    ' Length is the theoretical long base (not the rounded bounding box).
    ' Width is the base separation. Side angle and corner radius are exact.
    Public Shared Function FindToleranceTrapezoidPunch(
        profile As GeoProfile,
        toolSetupID As Integer,
        machineDef As MachineDefinition,
        numericalTolerance As Double) As StandardShapeMatchResult

        Const angleTolerance As Double = 0.000001 ' Degrees; numerical only.
        If machineDef Is Nothing OrElse
           Not IsFinite(numericalTolerance) OrElse numericalTolerance <= 0.0 Then Return Nothing
        Dim plusTolerance As Double = Math.Max(0.0, machineDef.Hole_Plus_Tolerance)
        Dim minusTolerance As Double = Math.Max(0.0, machineDef.Hole_Minus_Tolerance)
        If Not IsFinite(plusTolerance) OrElse Not IsFinite(minusTolerance) Then Return Nothing
        If plusTolerance = 0.0 AndAlso minusTolerance = 0.0 Then Return Nothing

        Dim partPath = GetStandardShapeComparisonPath(profile, numericalTolerance)
        If partPath Is Nothing Then Return Nothing
        Dim segments = partPath.Segments.ToList()
        Dim lines = segments.OfType(Of ToolShapes.LineSegment2D)().ToList()
        Dim arcCount As Integer = segments.OfType(Of ToolShapes.ArcSegment2D)().Count()
        If lines.Count <> 4 OrElse (arcCount <> 0 AndAlso arcCount <> 4) OrElse
           segments.Count <> lines.Count + arcCount OrElse
           profile.Segments.Count <> segments.Count Then Return Nothing

        Dim radii As New List(Of Double)
        If arcCount = 4 Then
            For i As Integer = 0 To profile.Segments.Count - 1
                Dim entry = profile.Segments(i)
                Dim nextEntry = profile.Segments((i + 1) Mod profile.Segments.Count)
                If TypeOf entry.Entity Is GeoLine Then
                    If Not TypeOf nextEntry.Entity Is GeoArc Then Return Nothing
                Else
                    Dim arc = TryCast(entry.Entity, GeoArc)
                    If arc Is Nothing OrElse arc.Center Is Nothing OrElse
                       Not TypeOf nextEntry.Entity Is GeoLine OrElse
                       Not IsFinite(arc.Radius) OrElse arc.Radius <= 0.0 Then Return Nothing
                    radii.Add(arc.Radius)
                End If
            Next
            If radii.Count <> 4 OrElse
               radii.Max() - radii.Min() > numericalTolerance Then Return Nothing
        End If
        Dim nominalRadius As Double = If(arcCount = 4, radii.Average(), 0.0)

        ' Work in local Double coordinates to avoid subtracting large world
        ' coordinates repeatedly. Intersect the four supporting straight lines;
        ' this recovers the unfilleted vertices without changing PartGeo.
        Dim originX As Double = lines(0).StartPointD.X
        Dim originY As Double = lines(0).StartPointD.Y
        Dim sx(3), sy(3), ux(3), uy(3) As Double
        For i As Integer = 0 To 3
            sx(i) = lines(i).StartPointD.X - originX
            sy(i) = lines(i).StartPointD.Y - originY
            Dim dx As Double = lines(i).EndPointD.X - lines(i).StartPointD.X
            Dim dy As Double = lines(i).EndPointD.Y - lines(i).StartPointD.Y
            Dim length As Double = Math.Sqrt(dx * dx + dy * dy)
            If Not IsFinite(sx(i)) OrElse Not IsFinite(sy(i)) OrElse
               Not IsFinite(length) OrElse length <= numericalTolerance Then Return Nothing
            ux(i) = dx / length
            uy(i) = dy / length
        Next

        Dim vx(3), vy(3) As Double
        For i As Integer = 0 To 3
            Dim j As Integer = (i + 1) Mod 4
            Dim cross As Double = ux(i) * uy(j) - uy(i) * ux(j)
            If Math.Abs(cross) <= 0.000000000001 Then Return Nothing
            Dim distance As Double =
                ((sx(j) - sx(i)) * uy(j) - (sy(j) - sy(i)) * ux(j)) / cross
            vx(i) = sx(i) + distance * ux(i)
            vy(i) = sy(i) + distance * uy(i)
            If Not IsFinite(vx(i)) OrElse Not IsFinite(vy(i)) Then Return Nothing
        Next

        ' Vertex i is the intersection at the end of side i.
        Dim sideLengths(3), midX(3), midY(3) As Double
        For i As Integer = 0 To 3
            Dim previous As Integer = (i + 3) Mod 4
            Dim dx As Double = vx(i) - vx(previous)
            Dim dy As Double = vy(i) - vy(previous)
            sideLengths(i) = Math.Sqrt(dx * dx + dy * dy)
            If Not IsFinite(sideLengths(i)) OrElse
               sideLengths(i) <= numericalTolerance Then Return Nothing
            midX(i) = vx(previous) + dx / 2.0
            midY(i) = vy(previous) + dy / 2.0
        Next

        ' Only an opposite parallel pair with unequal lengths can be the bases.
        ' The equal-leg, symmetric geometry is verified by a rigid path match.
        Dim longBase As Integer = -1
        Dim parallelAllowance As Double = Math.Sin(angleTolerance * Math.PI / 180.0)
        For i As Integer = 0 To 1
            Dim j As Integer = i + 2
            If Math.Abs(ux(i) * uy(j) - uy(i) * ux(j)) > parallelAllowance Then Continue For
            If Math.Abs(sideLengths(i) - sideLengths(j)) <= numericalTolerance Then Continue For
            If longBase >= 0 Then Return Nothing
            longBase = If(sideLengths(i) > sideLengths(j), i, j)
        Next
        If longBase < 0 Then Return Nothing

        Dim shortBase As Integer = (longBase + 2) Mod 4
        Dim leg1 As Integer = (longBase + 1) Mod 4
        Dim leg2 As Integer = (longBase + 3) Mod 4
        Dim nominalLength As Double = sideLengths(longBase)
        Dim nominalWidth As Double = Math.Abs(
            ux(longBase) * (midY(shortBase) - midY(longBase)) -
            uy(longBase) * (midX(shortBase) - midX(longBase)))
        If Not IsFinite(nominalWidth) OrElse nominalWidth <= numericalTolerance Then Return Nothing

        Dim legAngles(1) As Double
        Dim legIndices As Integer() = {leg1, leg2}
        For i As Integer = 0 To 1
            Dim j As Integer = legIndices(i)
            Dim cross As Double = Math.Abs(ux(longBase) * uy(j) - uy(longBase) * ux(j))
            Dim dot As Double = Math.Abs(ux(longBase) * ux(j) + uy(longBase) * uy(j))
            legAngles(i) = Math.Atan2(cross, dot) * 180.0 / Math.PI
            If Not IsFinite(legAngles(i)) OrElse legAngles(i) <= 0.0 OrElse
               legAngles(i) >= 90.0 Then Return Nothing
        Next
        If Math.Abs(legAngles(0) - legAngles(1)) > angleTolerance Then Return Nothing
        Dim nominalAngle As Double = (legAngles(0) + legAngles(1)) / 2.0

        ' Rebuild the part's nominal geometry. This rejects skewed trapezoids,
        ' invalid fillets, wrong sweeps and non-tangent arcs, without scaling.
        Dim nominalShape As ToolShapes.TrapezoidToolShape
        Try
            nominalShape = New ToolShapes.TrapezoidToolShape(
                nominalLength, nominalWidth, nominalAngle, nominalRadius)
        Catch ex As ArgumentException
            Return Nothing
        End Try
        Dim nominalPath = nominalShape.CuttingProfile
        If Not HasMatchingSegmentStructure(partPath, nominalPath, numericalTolerance) Then Return Nothing
        ' Local +X follows the long base with the short base on its left.
        ' This disambiguates the orientation even for nearly rectangular tools.
        Dim axisX As Double = ux(longBase)
        Dim axisY As Double = uy(longBase)
        If axisX * (midY(shortBase) - midY(longBase)) -
           axisY * (midX(shortBase) - midX(longBase)) < 0.0 Then
            axisX = -axisX
            axisY = -axisY
        End If
        Dim axisAngle As Double = Math.Atan2(axisY, axisX) * 180.0 / Math.PI
        Dim indexedMatch = MatchStandardPaths(partPath, nominalPath, False,
                                             axisAngle, numericalTolerance)
        If indexedMatch Is Nothing Then Return Nothing

        Dim centerX As Double = originX + (midX(longBase) + midX(shortBase)) / 2.0
        Dim centerY As Double = originY + (midY(longBase) + midY(shortBase)) / 2.0
        If Not IsFinite(centerX) OrElse Not IsFinite(centerY) Then Return Nothing
        If Not PointsMatch(centerX, centerY, New PointD(indexedMatch.X, indexedMatch.Y),
                           numericalTolerance) Then Return Nothing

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
            If tool Is Nothing OrElse tool.TypeID <> 23 Then Continue For

            Dim toolLength As Double
            Dim toolWidth As Double
            Dim toolAngle As Double
            If Not TryGetPositiveToolDimension(tool, "Length", toolLength) OrElse
               Not TryGetPositiveToolDimension(tool, "Width", toolWidth) OrElse
               Not TryGetPositiveToolDimension(tool, "Angle", toolAngle) Then Continue For
            If toolAngle >= 90.0 OrElse legAngles.Any(
                Function(a) Math.Abs(a - toolAngle) > angleTolerance) Then Continue For
            If Not IsDimensionWithinHoleTolerance(toolLength, nominalLength, plusTolerance, minusTolerance) OrElse
               Not IsDimensionWithinHoleTolerance(toolWidth, nominalWidth, plusTolerance, minusTolerance) Then Continue For

            Dim shape As ToolShapes.ToolShape = Nothing
            If Not ToolShapeResolver.TryResolve(member.ID, tool, shape) Then Continue For
            If Not TypeOf shape Is ToolShapes.TrapezoidToolShape Then Continue For
            If Not HasMatchingSegmentStructure(partPath, shape.CuttingProfile,
                                               numericalTolerance) Then Continue For
            Dim toolArcs = shape.CuttingProfile.Segments.
                OfType(Of ToolShapes.ArcSegment2D)().ToList()
            If toolArcs.Count <> arcCount Then Continue For
            If arcCount = 4 AndAlso toolArcs.Any(
                Function(a) radii.Any(Function(r) Math.Abs(a.Radius - r) > numericalTolerance)) Then Continue For

            Dim orientation As StandardShapeMatchResult = indexedMatch
            If Not IsAutoIndexStation(member) Then
                If Not IsFinite(member.IndexAngle) Then Continue For
                ' Trapezoids are directional: 180 degrees is not equivalent.
                Dim delta As Double = (member.IndexAngle - axisAngle) * Math.PI / 180.0
                If Math.Cos(delta) <= 0.0 Then Continue For
                orientation = MatchStandardPaths(partPath, nominalPath, False,
                                                 member.IndexAngle, numericalTolerance)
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

    ' Single-hit tolerance fallback for directional keyholes.
    ' The origin is the midpoint of overall length on the common centerline.
    Public Shared Function FindToleranceKeyholePunch(
        profile As GeoProfile,
        toolSetupID As Integer,
        machineDef As MachineDefinition,
        numericalTolerance As Double) As StandardShapeMatchResult

        If machineDef Is Nothing OrElse
           Not IsFinite(numericalTolerance) OrElse numericalTolerance <= 0.0 Then Return Nothing
        Dim plusTolerance As Double = Math.Max(0.0, machineDef.Hole_Plus_Tolerance)
        Dim minusTolerance As Double = Math.Max(0.0, machineDef.Hole_Minus_Tolerance)
        If Not IsFinite(plusTolerance) OrElse Not IsFinite(minusTolerance) Then Return Nothing
        If plusTolerance = 0.0 AndAlso minusTolerance = 0.0 Then Return Nothing

        Dim partPath = GetStandardShapeComparisonPath(profile, numericalTolerance)
        If partPath Is Nothing Then Return Nothing
        Dim segments = partPath.Segments.ToList()
        If segments.Count <> 4 OrElse profile.Segments.Count <> 4 OrElse
           segments.OfType(Of ToolShapes.LineSegment2D)().Count() <> 2 OrElse
           segments.OfType(Of ToolShapes.ArcSegment2D)().Count() <> 2 Then Return Nothing

        Dim arcs = profile.Segments.Select(Function(s) s.Entity).
            OfType(Of GeoArc)().ToList()
        If arcs.Count <> 2 Then Return Nothing
        For Each arc As GeoArc In arcs
            If arc.Center Is Nothing OrElse Not IsFinite(arc.Center.X) OrElse
               Not IsFinite(arc.Center.Y) OrElse Not IsFinite(arc.Radius) OrElse
               arc.Radius <= 0.0 Then Return Nothing
        Next

        Dim major = If(arcs(0).Radius > arcs(1).Radius, arcs(0), arcs(1))
        Dim minor = If(arcs(0).Radius > arcs(1).Radius, arcs(1), arcs(0))
        ' Equal ends describe an obround, not a directional keyhole.
        If major.Radius - minor.Radius <= numericalTolerance Then Return Nothing

        Dim dx As Double = minor.Center.X - major.Center.X
        Dim dy As Double = minor.Center.Y - major.Center.Y
        Dim apart As Double = Math.Sqrt(dx * dx + dy * dy)
        Dim nominalMajor As Double = 2.0 * major.Radius
        Dim nominalMinor As Double = 2.0 * minor.Radius
        Dim nominalLength As Double = apart + major.Radius + minor.Radius
        If Not IsFinite(apart) OrElse Not IsFinite(nominalLength) OrElse
           Not IsFinite(nominalMajor) OrElse Not IsFinite(nominalMinor) OrElse
           Not HasValidKeyholeConnector(nominalLength, nominalMajor, nominalMinor,
                                        numericalTolerance) Then Return Nothing

        ' Preserve V24/V25: not the midpoint between the arc centers.
        Dim offset As Double = (apart + minor.Radius - major.Radius) / 2.0
        Dim centerX As Double = major.Center.X + dx / apart * offset
        Dim centerY As Double = major.Center.Y + dy / apart * offset
        If Not IsFinite(centerX) OrElse Not IsFinite(centerY) Then Return Nothing
        Dim axisAngle As Double = Math.Atan2(dy, dx) * 180.0 / Math.PI

        ' Rebuild the exact nominal keyhole and verify the original arcs,
        ' including the major sweep, semicircle, lines, and their alignment.
        Dim nominalShape As ToolShapes.KeyholeToolShape
        Try
            nominalShape = New ToolShapes.KeyholeToolShape(nominalLength, nominalMajor, nominalMinor)
        Catch ex As ArgumentException
            Return Nothing
        End Try
        Dim nominalPath = nominalShape.CuttingProfile
        If Not HasMatchingSegmentStructure(partPath, nominalPath, numericalTolerance) Then Return Nothing
        Dim indexedMatch = MatchStandardPaths(partPath, nominalPath, False,
                                             axisAngle, numericalTolerance)
        If indexedMatch Is Nothing OrElse
           Not PointsMatch(centerX, centerY, New PointD(indexedMatch.X, indexedMatch.Y),
                           numericalTolerance) Then Return Nothing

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
            If tool Is Nothing OrElse tool.TypeID <> 24 Then Continue For

            Dim toolLength As Double
            Dim toolMajor As Double
            Dim toolMinor As Double
            If Not TryGetPositiveToolDimension(tool, "Length", toolLength) OrElse
               Not TryGetPositiveToolDimension(tool, "Major Diameter", toolMajor) OrElse
               Not TryGetPositiveToolDimension(tool, "Minor Diameter", toolMinor) Then Continue For
            If Not HasValidKeyholeConnector(toolLength, toolMajor, toolMinor,
                                            numericalTolerance) Then Continue For
            If Not IsDimensionWithinHoleTolerance(toolLength, nominalLength, plusTolerance, minusTolerance) OrElse
               Not IsDimensionWithinHoleTolerance(toolMajor, nominalMajor, plusTolerance, minusTolerance) OrElse
               Not IsDimensionWithinHoleTolerance(toolMinor, nominalMinor, plusTolerance, minusTolerance) Then Continue For

            Dim shape As ToolShapes.ToolShape = Nothing
            If Not ToolShapeResolver.TryResolve(member.ID, tool, shape) Then Continue For
            If Not TypeOf shape Is ToolShapes.KeyholeToolShape Then Continue For
            If Not HasMatchingSegmentStructure(partPath, shape.CuttingProfile,
                                               numericalTolerance) Then Continue For

            Dim orientation As StandardShapeMatchResult = indexedMatch
            If Not IsAutoIndexStation(member) Then
                If Not IsFinite(member.IndexAngle) Then Continue For
                Dim delta As Double = (member.IndexAngle - axisAngle) * Math.PI / 180.0
                If Math.Cos(delta) <= 0.0 Then Continue For
                orientation = MatchStandardPaths(partPath, nominalPath, False,
                                                 member.IndexAngle, numericalTolerance)
                If orientation Is Nothing Then Continue For
            End If

            If TryImproveToleranceRank(toolLength - nominalLength, toolMajor - nominalMajor,
                                       toolMinor - nominalMinor, numericalTolerance,
                                       bestClass, bestMaximum, bestTotal) Then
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

    Private Shared Function HasValidKeyholeConnector(length As Double, majorDiameter As Double,
                                                     minorDiameter As Double,
                                                     numericalTolerance As Double) As Boolean
        If Not IsFinite(length) OrElse Not IsFinite(majorDiameter) OrElse
           Not IsFinite(minorDiameter) OrElse length <= 0.0 OrElse
           minorDiameter <= 0.0 OrElse
           (majorDiameter - minorDiameter) / 2.0 <= numericalTolerance Then Return False
        Dim majorRadius As Double = majorDiameter / 2.0
        Dim minorRadius As Double = minorDiameter / 2.0
        Dim apart As Double = length - majorRadius - minorRadius
        Dim halfChord As Double = Math.Sqrt((majorRadius - minorRadius) * (majorRadius + minorRadius))
        ' Both connectors must extend from the major circle toward the minor end.
        Return IsFinite(apart) AndAlso IsFinite(halfChord) AndAlso
               apart - halfChord > numericalTolerance
    End Function

    ' Single-hit tolerance fallback for regular hexagons.
    ' Across Flats is the full distance between opposite parallel sides.
    Public Shared Function FindToleranceHexagonPunch(
        profile As GeoProfile,
        toolSetupID As Integer,
        machineDef As MachineDefinition,
        numericalTolerance As Double) As StandardShapeMatchResult

        If machineDef Is Nothing OrElse
           Not IsFinite(numericalTolerance) OrElse numericalTolerance <= 0.0 Then Return Nothing
        Dim plusTolerance As Double = Math.Max(0.0, machineDef.Hole_Plus_Tolerance)
        Dim minusTolerance As Double = Math.Max(0.0, machineDef.Hole_Minus_Tolerance)
        If Not IsFinite(plusTolerance) OrElse Not IsFinite(minusTolerance) Then Return Nothing
        If plusTolerance = 0.0 AndAlso minusTolerance = 0.0 Then Return Nothing

        Dim partPath = GetStandardShapeComparisonPath(profile, numericalTolerance)
        If partPath Is Nothing Then Return Nothing
        Dim segments = partPath.Segments.ToList()
        Dim lines = segments.OfType(Of ToolShapes.LineSegment2D)().ToList()
        If segments.Count <> 6 OrElse lines.Count <> 6 OrElse
           profile.Segments.Count <> 6 Then Return Nothing

        ' Work relative to the first vertex to retain Double precision
        ' even when the part is far from the world origin.
        Dim originX As Double = lines(0).StartPointD.X
        Dim originY As Double = lines(0).StartPointD.Y
        Dim vx(5), vy(5), ux(5), uy(5), lengths(5) As Double
        Dim centerX As Double = 0.0
        Dim centerY As Double = 0.0
        For i As Integer = 0 To 5
            vx(i) = lines(i).StartPointD.X - originX
            vy(i) = lines(i).StartPointD.Y - originY
            Dim dx As Double = lines(i).EndPointD.X - lines(i).StartPointD.X
            Dim dy As Double = lines(i).EndPointD.Y - lines(i).StartPointD.Y
            lengths(i) = Math.Sqrt(dx * dx + dy * dy)
            If Not IsFinite(vx(i)) OrElse Not IsFinite(vy(i)) OrElse
               Not IsFinite(lengths(i)) OrElse lengths(i) <= numericalTolerance Then Return Nothing
            ux(i) = dx / lengths(i)
            uy(i) = dy / lengths(i)
            centerX += vx(i) / 6.0
            centerY += vy(i) / 6.0
        Next
        centerX += originX
        centerY += originY
        If Not IsFinite(centerX) OrElse Not IsFinite(centerY) Then Return Nothing

        If lengths.Max() - lengths.Min() > numericalTolerance Then Return Nothing

        ' Measure the flat spacing from both sides of every opposite pair.
        ' The two measurements agree for a pair of parallel faces.
        Dim flatSizes(5) As Double
        For i As Integer = 0 To 5
            Dim opposite As Integer = (i + 3) Mod 6
            Dim cross As Double = ux(i) * uy(opposite) - uy(i) * ux(opposite)
            Dim dot As Double = ux(i) * ux(opposite) + uy(i) * uy(opposite)
            If Math.Abs(cross) * Math.Max(lengths(i), lengths(opposite)) > numericalTolerance OrElse
               dot >= 0.0 Then Return Nothing
            ' Distance to midpoint of the opposing face, projected onto
            ' the first face's unit normal; never use world bounding boxes.
            Dim nextOpposite As Integer = (opposite + 1) Mod 6
            Dim dx As Double = (vx(opposite) + vx(nextOpposite)) / 2.0 - vx(i)
            Dim dy As Double = (vy(opposite) + vy(nextOpposite)) / 2.0 - vy(i)
            flatSizes(i) = Math.Abs(ux(i) * dy - uy(i) * dx)
            If Not IsFinite(flatSizes(i)) OrElse flatSizes(i) <= numericalTolerance Then Return Nothing
        Next
        If flatSizes.Max() - flatSizes.Min() > numericalTolerance Then Return Nothing
        Dim nominalFlats As Double = flatSizes.Average()
        If Not IsFinite(nominalFlats) Then Return Nothing
        Dim nominalSide As Double = nominalFlats / Math.Sqrt(3.0)
        If lengths.Any(Function(value) Math.Abs(value - nominalSide) > numericalTolerance) Then Return Nothing

        ' Six equal lengths alone do not make a regular hexagon. The rigid
        ' nominal comparison validates all angles, vertices and orientation.
        Dim nominalShape As New ToolShapes.HexagonToolShape(nominalFlats)
        Dim nominalPath = nominalShape.CuttingProfile
        If Not HasMatchingSegmentStructure(partPath, nominalPath, numericalTolerance) Then Return Nothing
        Dim indexedMatch = MatchStandardPaths(partPath, nominalPath, True, 0.0, numericalTolerance)
        If indexedMatch Is Nothing OrElse
           Not PointsMatch(centerX, centerY, New PointD(indexedMatch.X, indexedMatch.Y),
                           numericalTolerance) Then Return Nothing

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
            If tool Is Nothing OrElse tool.TypeID <> 27 Then Continue For
            ' A tolerance match must satisfy all measured flat spacings.
            Dim toolFlats As Double
            If Not TryGetPositiveToolDimension(tool, "Across Flats", toolFlats) Then Continue For
            If flatSizes.Any(Function(value) Not IsDimensionWithinHoleTolerance(
                toolFlats, value, plusTolerance, minusTolerance)) Then Continue For

            Dim shape As ToolShapes.ToolShape = Nothing
            If Not ToolShapeResolver.TryResolve(member.ID, tool, shape) Then Continue For
            If Not TypeOf shape Is ToolShapes.HexagonToolShape Then Continue For
            If Not HasMatchingSegmentStructure(partPath, shape.CuttingProfile,
                                               numericalTolerance) Then Continue For

            Dim orientation As StandardShapeMatchResult = indexedMatch
            If Not IsAutoIndexStation(member) Then
                If Not IsFinite(member.IndexAngle) Then Continue For
                ' MatchStandardPaths handles all six equivalent 60-degree
                ' rotations while retaining the actual loaded station angle.
                orientation = MatchStandardPaths(partPath, nominalPath, False,
                                                 member.IndexAngle, numericalTolerance)
                If orientation Is Nothing Then Continue For
            End If

            If TryImproveToleranceRank(toolFlats - nominalFlats, 0.0, numericalTolerance,
                                       bestClass, bestMaximum, bestTotal) Then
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

    ' Three-dimension version of the existing oversize/mixed/undersize ranking.
    Private Shared Function TryImproveToleranceRank(
        dx As Double, dy As Double, dz As Double, numericalTolerance As Double,
        ByRef bestClass As Integer, ByRef bestMaximum As Double,
        ByRef bestTotal As Double) As Boolean

        Dim hasOversize As Boolean = dx > numericalTolerance OrElse
            dy > numericalTolerance OrElse dz > numericalTolerance
        Dim hasUndersize As Boolean = dx < -numericalTolerance OrElse
            dy < -numericalTolerance OrElse dz < -numericalTolerance
        Dim rank As Integer
        If Not hasUndersize Then
            rank = 0
        ElseIf hasOversize Then
            rank = 1
        Else
            rank = 2
        End If
        Dim maximum As Double = Math.Max(Math.Abs(dx), Math.Max(Math.Abs(dy), Math.Abs(dz)))
        Dim total As Double = Math.Abs(dx) + Math.Abs(dy) + Math.Abs(dz)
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

    ' Stage 4 regression: exercises production matching with isolated test data.
    ' Original AppData references are restored; nothing is persisted.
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
            New ToolShapes.KeyholeToolShape(1.343123456, 0.250234567, 0.093345678),
            New ToolShapes.SquareToolShape(0.750123456, 0.125),
            New ToolShapes.RectangularToolShape(1.500123456, 0.600234567, 0.125),
            New ToolShapes.CornerRadiusToolShape(0.25, 0.375, 2.0)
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

        TestStage4RoundedRectangleTolerance(check)
        TestStage4CornerRadiusTolerance(check)
        TestStage4DTolerance(check)
        TestStage4TrapezoidTolerance(check)
        TestStage4KeyholeTolerance(check)
        TestStage4HexagonTolerance(check)
        TestStage4CtgMatching(check)
        TestStage4CircularSpecialTools(check)

        System.Diagnostics.Debug.WriteLine("------------------------------------")
        System.Diagnostics.Debug.WriteLine($"Passed: {passed}")
        System.Diagnostics.Debug.WriteLine($"Failed: {failed}")
        System.Diagnostics.Debug.WriteLine("====================================")
    End Sub

    ' Test-only fixtures: the global collection references are restored in
    ' Finally. Run synchronously in the existing Debug regression harness.
    Private Shared Sub TestStage4RoundedRectangleTolerance(
        check As Action(Of String, Boolean))

        Const tol As Double = 0.000001
        Const tx As Double = 1000000.123456789
        Const ty As Double = -1000000.234567891
        Const rotation As Double = 37.125
        Const radius As Double = 0.125
        Const setupID As Integer = 1

        Dim savedMembers = AppData.ToolSetupMembers
        Dim savedTools = AppData.ToolCrib
        Dim savedStations = AppData.StationsTable

        Try
            Dim tool As New Tool With {
                .ID = 1, .TypeID = 17, .Description = "Stage 4 test rectangle",
                .Attributes = New Dictionary(Of String, Object)
            }
            Dim member As New ToolSetupMember With {
                .ID = 1, .ToolSetupID = setupID, .ToolID = tool.ID,
                .StationID = 1, .IndexAngle = rotation
            }
            Dim station As New Newtonsoft.Json.Linq.JObject()
            station("ID") = New Newtonsoft.Json.Linq.JValue(1)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)

            AppData.ToolCrib = New List(Of Tool) From {tool}
            AppData.ToolSetupMembers = New List(Of ToolSetupMember) From {member}
            AppData.StationsTable = New AppData.JsonTable(Of Newtonsoft.Json.Linq.JObject)()
            AppData.StationsTable.Rows.Add(station)

            Dim machine As New MachineDefinition With {
                .Hole_Plus_Tolerance = 0.01,
                .Hole_Minus_Tolerance = 0.005
            }

            Dim setTool As Action(Of Double, Double, Double) =
                Sub(length, width, r)
                    tool.Attributes("Length") = length
                    tool.Attributes("Width") = width
                    tool.Attributes("Corner Radius") = r
                End Sub

            Dim find As Func(Of GeoProfile, StandardShapeMatchResult) =
                Function(p) FindToleranceSquareOrRectanglePunch(p, setupID, machine, tol)

            Dim rectangle As New ToolShapes.RectangularToolShape(2.0, 1.0, radius)
            Dim rounded As GeoProfile = Stage4TestGeoProfile(
                Stage4TransformTestPath(rectangle.CuttingProfile, tx, ty, rotation, False), False)
            Dim reversed As GeoProfile = Stage4TestGeoProfile(
                Stage4TransformTestPath(rectangle.CuttingProfile, tx, ty, rotation, True), True)
            Dim axisAligned As GeoProfile = Stage4TestGeoProfile(
                rectangle.CuttingProfile, False)
            Dim sharp As GeoProfile = Stage4TestGeoProfile(
                New ToolShapes.RectangularToolShape(2.0, 1.0, 0.0).CuttingProfile, False)

            setTool(2.004, 1.003, radius)
            Dim result = find(rounded)
            check("Rounded rectangle - oversize auto-index match",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
            check("Rounded rectangle - Double X center",
                  result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001)
            check("Rounded rectangle - Double Y center",
                  result IsNot Nothing AndAlso Math.Abs(result.Y - ty) <= 0.00000001)
            check("Rounded rectangle - auto-index orientation modulo 180",
                  result IsNot Nothing AndAlso
                  Math.Abs(((result.Angle - rotation + 450.0) Mod 180.0) - 90.0) <= tol)
            result = find(reversed)
            check("Rounded rectangle - reversed profile and reversed entities",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
            check("Rounded rectangle - reversed center",
                  result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001 AndAlso
                  Math.Abs(result.Y - ty) <= 0.00000001)

            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(False)
            member.IndexAngle = rotation
            result = find(rounded)
            check("Rounded rectangle - fixed correct angle",
                  result IsNot Nothing AndAlso Math.Abs(result.Angle - rotation) <= tol)
            check("Rounded rectangle - reversed fixed correct angle",
                  find(reversed) IsNot Nothing)
            member.IndexAngle = rotation + 13.0
            check("Rounded rectangle - fixed incorrect angle rejected",
                  find(rounded) Is Nothing)
            member.IndexAngle = rotation + 90.0
            check("Rounded rectangle - fixed incorrect X/Y mapping rejected",
                  find(rounded) Is Nothing)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)

            setTool(1.997, 0.997, radius)
            check("Rounded rectangle - undersize within minus tolerance",
                  find(rounded) IsNot Nothing)
            setTool(2.004, 0.997, radius)
            check("Rounded rectangle - mixed size within limits",
                  find(rounded) IsNot Nothing)

            ' Test inclusive limits at the origin so translation roundoff
            ' cannot move a dimension infinitesimally beyond its limit.
            setTool(2.01, 1.01, radius)
            check("Rounded rectangle - inclusive plus boundary",
                  find(axisAligned) IsNot Nothing)
            setTool(1.995, 0.995, radius)
            check("Rounded rectangle - inclusive minus boundary",
                  find(axisAligned) IsNot Nothing)
            setTool(2.01001, 1.003, radius)
            check("Rounded rectangle - length above plus tolerance rejected",
                  find(axisAligned) Is Nothing)
            setTool(2.004, 1.01001, radius)
            check("Rounded rectangle - width above plus tolerance rejected",
                  find(axisAligned) Is Nothing)
            setTool(1.99499, 1.003, radius)
            check("Rounded rectangle - length below minus tolerance rejected",
                  find(axisAligned) Is Nothing)
            setTool(2.004, 0.99499, radius)
            check("Rounded rectangle - width below minus tolerance rejected",
                  find(axisAligned) Is Nothing)
            setTool(2.004, 1.003, radius + 0.002)
            check("Rounded rectangle - wrong radius rejected despite hole tolerance",
                  find(axisAligned) Is Nothing)
            setTool(2.004, 1.003, radius - 0.002)
            check("Rounded rectangle - smaller radius rejected despite hole tolerance",
                  find(axisAligned) Is Nothing)
            setTool(2.004, 1.003, 0.0)
            check("Rounded rectangle - sharp punch rejected",
                  find(axisAligned) Is Nothing)
            check("Sharp rectangle - existing tolerance match retained",
                  find(sharp) IsNot Nothing)
            setTool(2.004, 1.003, radius)
            check("Sharp rectangle - rounded punch rejected",
                  find(sharp) Is Nothing)

            Dim wrongCorner = Stage4TestGeoProfile(rectangle.CuttingProfile, False)
            Dim firstArc = wrongCorner.Segments.Select(
                Function(s) s.Entity).OfType(Of GeoArc)().First()
            firstArc.Radius += 0.002
            check("Rounded rectangle - unequal part corner rejected",
                  find(wrongCorner) Is Nothing)
            Dim wrongSweep = Stage4TestGeoProfile(rectangle.CuttingProfile, False)
            firstArc = wrongSweep.Segments.Select(
                Function(s) s.Entity).OfType(Of GeoArc)().First()
            firstArc.IsClockwise = Not firstArc.IsClockwise
            check("Rounded rectangle - wrong corner sweep rejected",
                  find(wrongSweep) Is Nothing)
            Dim openProfile = Stage4TestGeoProfile(rectangle.CuttingProfile, False)
            openProfile.IsClosed = False
            check("Rounded rectangle - open profile rejected",
                  find(openProfile) Is Nothing)

            machine.Hole_Plus_Tolerance = 0.0
            machine.Hole_Minus_Tolerance = 0.0
            check("Rounded rectangle - disabled hole tolerances",
                  find(axisAligned) Is Nothing)
            machine.Hole_Plus_Tolerance = 0.01
            machine.Hole_Minus_Tolerance = 0.005

            ' Verify that candidate ranking is unchanged. The oversize punch
            ' wins even though the undersize punch is dimensionally closer.
            Dim smaller As New Tool With {
                .ID = 2, .TypeID = 17,
                .Attributes = New Dictionary(Of String, Object) From {
                    {"Length", 1.999}, {"Width", 0.999}, {"Corner Radius", radius}
                }
            }
            Dim smallerMember As New ToolSetupMember With {
                .ID = 2, .ToolSetupID = setupID, .StationID = 1, .ToolID = smaller.ID
            }
            AppData.ToolCrib.Insert(0, smaller)
            AppData.ToolSetupMembers.Insert(0, smallerMember)
            result = find(axisAligned)
            check("Rounded rectangle - oversize preferred over closer undersize",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
            AppData.ToolCrib.Remove(smaller)
            AppData.ToolSetupMembers.Remove(smallerMember)

            ' Square tools use Width for both full dimensions.
            tool.TypeID = 16
            Dim squareShape As New ToolShapes.SquareToolShape(1.0, radius)
            Dim square = Stage4TestGeoProfile(
                Stage4TransformTestPath(squareShape.CuttingProfile, tx, ty, rotation, True), True)
            setTool(99.0, 1.004, radius)
            result = find(square)
            check("Rounded square - Width used for both dimensions",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
            check("Rounded square - Double center",
                  result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001 AndAlso
                  Math.Abs(result.Y - ty) <= 0.00000001)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(False)
            member.IndexAngle = rotation
            check("Rounded square - correct fixed angle",
                  find(square) IsNot Nothing)
            member.IndexAngle = rotation + 13.0
            check("Rounded square - wrong fixed angle rejected",
                  find(square) Is Nothing)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)
            setTool(99.0, 0.997, radius)
            check("Rounded square - undersize within tolerance",
                  find(square) IsNot Nothing)
            setTool(99.0, 1.011, radius)
            check("Rounded square - width above tolerance rejected",
                  find(square) Is Nothing)
            setTool(99.0, 1.004, radius + 0.002)
            check("Rounded square - wrong radius rejected",
                  find(square) Is Nothing)

        Catch ex As Exception
            check("Rounded rectangle/square regression exception: " & ex.Message, False)
        Finally
            AppData.ToolSetupMembers = savedMembers
            AppData.ToolCrib = savedTools
            AppData.StationsTable = savedStations
        End Try

        check("Rounded rectangle/square - original application data restored",
              Object.ReferenceEquals(AppData.ToolSetupMembers, savedMembers) AndAlso
              Object.ReferenceEquals(AppData.ToolCrib, savedTools) AndAlso
              Object.ReferenceEquals(AppData.StationsTable, savedStations))
    End Sub

    ' Build an independent GeoProfile from test geometry. A reversed entity
    ' stores the opposite direction and uses Reversed=True to recover the
    ' requested profile traversal, just as an imported chained profile can.
    Private Shared Function Stage4TestGeoProfile(
        path As ToolShapes.IPath2D, reverseEntities As Boolean) As GeoProfile

        Dim profile As New GeoProfile With {.IsClosed = True}
        Dim toGeoPoint As Func(Of PointD, GeoPoint) =
            Function(p) New GeoPoint With {.X = p.X, .Y = p.Y}

        For Each segment In path.Segments
            Dim entity As GeoEntity
            Dim arc = TryCast(segment, ToolShapes.ArcSegment2D)
            Dim startPoint = toGeoPoint(If(reverseEntities, segment.EndPointD, segment.StartPointD))
            Dim endPoint = toGeoPoint(If(reverseEntities, segment.StartPointD, segment.EndPointD))
            If arc Is Nothing Then
                entity = New GeoLine With {
                    .StartPoint = startPoint, .EndPoint = endPoint
                }
            Else
                entity = New GeoArc With {
                    .StartPoint = startPoint, .EndPoint = endPoint,
                    .Center = toGeoPoint(arc.CenterD), .Radius = arc.Radius,
                    .StartAngle = If(reverseEntities, arc.EndAngle, arc.StartAngle) * 180.0 / Math.PI,
                    .EndAngle = If(reverseEntities, arc.StartAngle, arc.EndAngle) * 180.0 / Math.PI,
                    .IsClockwise = arc.IsClockwise Xor reverseEntities
                }
            End If
            profile.Entities.Add(entity)
            profile.Segments.Add(New GeoProfileSegment With {
                .Entity = entity, .Reversed = reverseEntities
            })
        Next
        Return profile
    End Function

    ' Test-only fixtures. The existing regression harness runs synchronously;
    ' always restore the original AppData collection references.
    Private Shared Sub TestStage4CornerRadiusTolerance(
        check As Action(Of String, Boolean))

        Const tol As Double = 0.000001
        Const tx As Double = 1000000.123456789
        Const ty As Double = -1000000.234567891
        Const rotation As Double = 37.125
        Const radius As Double = 0.25
        Const web As Double = 0.375
        Const width As Double = 2.0
        Const setupID As Integer = 1

        Dim savedMembers = AppData.ToolSetupMembers
        Dim savedTools = AppData.ToolCrib
        Dim savedStations = AppData.StationsTable

        Try
            Dim tool As New Tool With {
                .ID = 1, .TypeID = 20, .Description = "Stage 4 test corner radius",
                .Attributes = New Dictionary(Of String, Object)
            }
            Dim member As New ToolSetupMember With {
                .ID = 1, .ToolSetupID = setupID, .ToolID = tool.ID,
                .StationID = 1, .IndexAngle = rotation
            }
            Dim station As New Newtonsoft.Json.Linq.JObject()
            station("ID") = New Newtonsoft.Json.Linq.JValue(1)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)

            AppData.ToolCrib = New List(Of Tool) From {tool}
            AppData.ToolSetupMembers = New List(Of ToolSetupMember) From {member}
            AppData.StationsTable = New AppData.JsonTable(Of Newtonsoft.Json.Linq.JObject)()
            AppData.StationsTable.Rows.Add(station)

            Dim machine As New MachineDefinition With {
                .Hole_Plus_Tolerance = 0.01,
                .Hole_Minus_Tolerance = 0.005
            }

            Dim setTool As Action(Of Double, Double, Double) =
                Sub(r, w, armWeb)
                    tool.Attributes("Radius") = r
                    tool.Attributes("Width") = w
                    tool.Attributes("Web") = armWeb
                End Sub

            Dim find As Func(Of GeoProfile, StandardShapeMatchResult) =
                Function(p) FindToleranceCornerRadiusPunch(p, setupID, machine, tol)

            Dim partShape As New ToolShapes.CornerRadiusToolShape(radius, web, width)
            Dim axisAligned = Stage4TestGeoProfile(partShape.CuttingProfile, False)
            Dim rotated = Stage4TestGeoProfile(
                Stage4TransformTestPath(partShape.CuttingProfile, tx, ty, rotation, False), False)
            Dim reversed = Stage4TestGeoProfile(
                Stage4TransformTestPath(partShape.CuttingProfile, tx, ty, rotation, True), True)

            setTool(radius, width, web)
            Dim result = FindExactStandardPunch(rotated, setupID, tol)
            check("Corner Radius - exact auto-index match",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)

            setTool(radius + 0.003, width + 0.004, web)
            check("Corner Radius - exact matcher rejects changed size",
                  FindExactStandardPunch(rotated, setupID, tol) Is Nothing)
            result = find(rotated)
            check("Corner Radius - oversize auto-index match",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
            check("Corner Radius - Double X center",
                  result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001)
            check("Corner Radius - Double Y center",
                  result IsNot Nothing AndAlso Math.Abs(result.Y - ty) <= 0.00000001)
            check("Corner Radius - auto-index orientation modulo 90",
                  result IsNot Nothing AndAlso
                  Math.Abs(((result.Angle - rotation + 405.0) Mod 90.0) - 45.0) <= tol)
            result = find(reversed)
            check("Corner Radius - reversed profile and entities",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
            check("Corner Radius - reversed Double center",
                  result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001 AndAlso
                  Math.Abs(result.Y - ty) <= 0.00000001)

            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(False)
            member.IndexAngle = rotation
            result = find(rotated)
            check("Corner Radius - correct fixed angle",
                  result IsNot Nothing AndAlso Math.Abs(result.Angle - rotation) <= tol)
            check("Corner Radius - reversed correct fixed angle", find(reversed) IsNot Nothing)
            member.IndexAngle = rotation + 90.0
            check("Corner Radius - equivalent fixed 90-degree orientation", find(rotated) IsNot Nothing)
            member.IndexAngle = rotation + 13.0
            check("Corner Radius - incorrect fixed angle rejected", find(rotated) Is Nothing)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)

            setTool(radius - 0.003, width - 0.004, web)
            check("Corner Radius - undersize within minus tolerance", find(rotated) IsNot Nothing)
            setTool(radius + 0.003, width - 0.004, web)
            check("Corner Radius - mixed dimensions within limits", find(rotated) IsNot Nothing)

            setTool(radius + 0.01, width + 0.01, web)
            check("Corner Radius - inclusive plus boundary", find(axisAligned) IsNot Nothing)
            setTool(radius - 0.005, width - 0.005, web)
            check("Corner Radius - inclusive minus boundary", find(axisAligned) IsNot Nothing)

            setTool(radius + 0.01001, width, web)
            check("Corner Radius - radius above plus limit rejected", find(axisAligned) Is Nothing)
            setTool(radius - 0.00501, width, web)
            check("Corner Radius - radius below minus limit rejected", find(axisAligned) Is Nothing)
            setTool(radius, width + 0.01001, web)
            check("Corner Radius - width above plus limit rejected", find(axisAligned) Is Nothing)
            setTool(radius, width - 0.00501, web)
            check("Corner Radius - width below minus limit rejected", find(axisAligned) Is Nothing)

            setTool(radius + 0.003, width, web + 0.002)
            check("Corner Radius - larger Web rejected despite hole tolerance", find(axisAligned) Is Nothing)
            setTool(radius + 0.003, width, web - 0.002)
            check("Corner Radius - smaller Web rejected despite hole tolerance", find(axisAligned) Is Nothing)
            setTool(radius + 0.003, width, web + tol / 4.0)
            check("Corner Radius - Web within numerical allowance", find(axisAligned) IsNot Nothing)
            setTool(radius + 0.003, width + 0.004, web)

            Dim wrongRadius = Stage4TestGeoProfile(partShape.CuttingProfile, False)
            Dim firstArc = wrongRadius.Segments.Select(
                Function(s) s.Entity).OfType(Of GeoArc)().First()
            firstArc.Radius += 0.002
            check("Corner Radius - unequal part radii rejected", find(wrongRadius) Is Nothing)
            Dim wrongSweep = Stage4TestGeoProfile(partShape.CuttingProfile, False)
            firstArc = wrongSweep.Segments.Select(
                Function(s) s.Entity).OfType(Of GeoArc)().First()
            firstArc.IsClockwise = Not firstArc.IsClockwise
            check("Corner Radius - wrong concave arc sweep rejected", find(wrongSweep) Is Nothing)

            Dim wrongShape As New ToolShapes.RectangularToolShape(width, web, 0.05)
            check("Corner Radius - different standard shape rejected",
                  find(Stage4TestGeoProfile(wrongShape.CuttingProfile, False)) Is Nothing)
            Dim openProfile = Stage4TestGeoProfile(partShape.CuttingProfile, False)
            openProfile.IsClosed = False
            check("Corner Radius - open profile rejected", find(openProfile) Is Nothing)

            machine.Hole_Plus_Tolerance = 0.0
            machine.Hole_Minus_Tolerance = 0.0
            check("Corner Radius - disabled hole tolerances", find(axisAligned) Is Nothing)
            machine.Hole_Plus_Tolerance = 0.01
            machine.Hole_Minus_Tolerance = 0.005

            Dim smaller As New Tool With {
                .ID = 2, .TypeID = 20,
                .Attributes = New Dictionary(Of String, Object) From {
                    {"Radius", radius - 0.001}, {"Width", width - 0.001}, {"Web", web}
                }
            }
            Dim smallerMember As New ToolSetupMember With {
                .ID = 2, .ToolSetupID = setupID, .StationID = 1, .ToolID = smaller.ID
            }
            AppData.ToolCrib.Insert(0, smaller)
            AppData.ToolSetupMembers.Insert(0, smallerMember)
            result = find(axisAligned)
            check("Corner Radius - oversize preferred over closer undersize",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)

        Catch ex As Exception
            check("Corner Radius regression exception: " & ex.Message, False)
        Finally
            AppData.ToolSetupMembers = savedMembers
            AppData.ToolCrib = savedTools
            AppData.StationsTable = savedStations
        End Try

        check("Corner Radius - original application data restored",
              Object.ReferenceEquals(AppData.ToolSetupMembers, savedMembers) AndAlso
              Object.ReferenceEquals(AppData.ToolCrib, savedTools) AndAlso
              Object.ReferenceEquals(AppData.StationsTable, savedStations))
    End Sub

    ' Exercise both D-shape tolerance paths through the production entry points.
    ' All test data is isolated and the original references are restored.
    Private Shared Sub TestStage4DTolerance(check As Action(Of String, Boolean))

        Const tol As Double = 0.000001
        Const tx As Double = 1000000.123456789
        Const ty As Double = -1000000.234567891
        Const rotation As Double = 37.125
        Const diameter As Double = 1.25
        Const setupID As Integer = 1

        Dim savedMembers = AppData.ToolSetupMembers
        Dim savedTools = AppData.ToolCrib
        Dim savedStations = AppData.StationsTable

        Try
            Dim tool As New Tool With {
                .ID = 1, .TypeID = 21, .Description = "Stage 4 D test punch",
                .Attributes = New Dictionary(Of String, Object)
            }
            Dim member As New ToolSetupMember With {
                .ID = 1, .ToolSetupID = setupID, .ToolID = tool.ID,
                .StationID = 1, .IndexAngle = rotation
            }
            Dim station As New Newtonsoft.Json.Linq.JObject()
            station("ID") = New Newtonsoft.Json.Linq.JValue(1)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)
            AppData.ToolCrib = New List(Of Tool) From {tool}
            AppData.ToolSetupMembers = New List(Of ToolSetupMember) From {member}
            AppData.StationsTable = New AppData.JsonTable(Of Newtonsoft.Json.Linq.JObject)()
            AppData.StationsTable.Rows.Add(station)

            Dim machine As New MachineDefinition With {
                .Hole_Plus_Tolerance = 0.01, .Hole_Minus_Tolerance = 0.005
            }
            Dim setTool As Action(Of Double, Double) =
                Sub(d, w)
                    tool.Attributes("Diameter") = d
                    tool.Attributes("Width") = w
                End Sub
            Dim find As Func(Of GeoProfile, StandardShapeMatchResult) =
                Function(p) If(tool.TypeID = 21,
                    FindToleranceSingleDPunch(p, setupID, machine, tol),
                    FindToleranceDoubleDPunch(p, setupID, machine, tol))

            For Each testType As Integer In New Integer() {21, 22}
                tool.TypeID = testType
                Dim isSingle As Boolean = testType = 21
                Dim label As String = If(isSingle, "Single D", "Double D") & " - "
                Dim width As Double = If(isSingle, 0.875, 0.75)
                Dim period As Double = If(isSingle, 360.0, 180.0)
                Dim partShape As ToolShapes.ToolShape
                If isSingle Then
                    partShape = New ToolShapes.SingleDToolShape(diameter, width)
                Else
                    partShape = New ToolShapes.DoubleDToolShape(diameter, width)
                End If
                Dim axisAligned = Stage4TestGeoProfile(partShape.CuttingProfile, False)
                Dim rotated = Stage4TestGeoProfile(
                    Stage4TransformTestPath(partShape.CuttingProfile, tx, ty, rotation, False), False)
                Dim reversed = Stage4TestGeoProfile(
                    Stage4TransformTestPath(partShape.CuttingProfile, tx, ty, rotation, True), True)

                station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)
                setTool(diameter, width)
                Dim result = FindExactStandardPunch(rotated, setupID, tol)
                check(label & "exact match", result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)

                setTool(diameter + 0.004, width + 0.003)
                check(label & "exact match rejects changed size",
                      FindExactStandardPunch(rotated, setupID, tol) Is Nothing)
                result = find(rotated)
                check(label & "oversize auto-index match",
                      result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
                check(label & "Double X circular center",
                      result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001)
                check(label & "Double Y circular center",
                      result IsNot Nothing AndAlso Math.Abs(result.Y - ty) <= 0.00000001)
                check(label & "correct auto-index orientation",
                      result IsNot Nothing AndAlso
                      Math.Abs(((result.Angle - rotation + 2.5 * period) Mod period) - period / 2.0) <= tol)
                result = find(reversed)
                check(label & "reversed profile and entities", result IsNot Nothing)
                check(label & "reversed circular center",
                      result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001 AndAlso
                      Math.Abs(result.Y - ty) <= 0.00000001)

                station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(False)
                member.IndexAngle = rotation
                result = find(rotated)
                check(label & "correct fixed angle",
                      result IsNot Nothing AndAlso Math.Abs(result.Angle - rotation) <= tol)
                check(label & "reversed fixed angle", find(reversed) IsNot Nothing)
                member.IndexAngle = rotation + 13.0
                check(label & "incorrect fixed angle rejected", find(rotated) Is Nothing)
                member.IndexAngle = rotation + 180.0
                check(label & "180-degree rotational symmetry rule",
                      (find(rotated) IsNot Nothing) = (Not isSingle))
                station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)

                setTool(diameter - 0.003, width - 0.004)
                check(label & "undersize within minus tolerance", find(rotated) IsNot Nothing)
                setTool(diameter + 0.004, width - 0.003)
                check(label & "mixed dimensions within limits", find(rotated) IsNot Nothing)

                setTool(diameter + 0.01, width + 0.01)
                check(label & "inclusive plus boundary", find(axisAligned) IsNot Nothing)
                setTool(diameter - 0.005, width - 0.005)
                check(label & "inclusive minus boundary", find(axisAligned) IsNot Nothing)

                setTool(diameter + 0.01001, width)
                check(label & "diameter above plus limit rejected", find(axisAligned) Is Nothing)
                setTool(diameter - 0.00501, width)
                check(label & "diameter below minus limit rejected", find(axisAligned) Is Nothing)
                setTool(diameter, width + 0.01001)
                check(label & "width above plus limit rejected", find(axisAligned) Is Nothing)
                setTool(diameter, width - 0.00501)
                check(label & "width below minus limit rejected", find(axisAligned) Is Nothing)

                setTool(diameter + 0.004, width + 0.003)
                Dim wrongSweep = Stage4TestGeoProfile(partShape.CuttingProfile, False)
                Dim firstArc = wrongSweep.Segments.Select(
                    Function(s) s.Entity).OfType(Of GeoArc)().First()
                firstArc.IsClockwise = Not firstArc.IsClockwise
                ' A reversed single-D sweep with the same flat is another
                ' valid D, but has the complementary width. Neither test size
                ' permits that different width.
                check(label & "wrong arc sweep rejected", find(wrongSweep) Is Nothing)
                Dim openProfile = Stage4TestGeoProfile(partShape.CuttingProfile, False)
                openProfile.IsClosed = False
                check(label & "open profile rejected", find(openProfile) Is Nothing)
                Dim wrongTypeShape As ToolShapes.ToolShape
                If isSingle Then
                    wrongTypeShape = New ToolShapes.DoubleDToolShape(diameter, width)
                Else
                    wrongTypeShape = New ToolShapes.SingleDToolShape(diameter, width)
                End If
                check(label & "different D topology rejected",
                      find(Stage4TestGeoProfile(wrongTypeShape.CuttingProfile, False)) Is Nothing)

                machine.Hole_Plus_Tolerance = 0.0
                machine.Hole_Minus_Tolerance = 0.0
                check(label & "disabled hole tolerances", find(axisAligned) Is Nothing)
                machine.Hole_Plus_Tolerance = 0.01
                machine.Hole_Minus_Tolerance = 0.005

                Dim smaller As New Tool With {
                    .ID = 2, .TypeID = testType,
                    .Attributes = New Dictionary(Of String, Object) From {
                        {"Diameter", diameter - 0.001}, {"Width", width - 0.001}
                    }
                }
                Dim smallerMember As New ToolSetupMember With {
                    .ID = 2, .ToolSetupID = setupID, .StationID = 1, .ToolID = smaller.ID
                }
                AppData.ToolCrib.Insert(0, smaller)
                AppData.ToolSetupMembers.Insert(0, smallerMember)
                result = find(axisAligned)
                check(label & "oversize preferred over closer undersize",
                      result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
                AppData.ToolCrib.Remove(smaller)
                AppData.ToolSetupMembers.Remove(smallerMember)
            Next

            ' Single D with less than a semicircle: the circular insertion
            ' point is outside the retained profile. Do not use a bbox center.
            tool.TypeID = 21
            Dim minorShape As New ToolShapes.SingleDToolShape(diameter, 0.375)
            Dim minorProfile = Stage4TestGeoProfile(
                Stage4TransformTestPath(minorShape.CuttingProfile, tx, ty, rotation, True), True)
            setTool(diameter + 0.004, 0.378)
            Dim minorResult = find(minorProfile)
            check("Single D - minor arc width recognized", minorResult IsNot Nothing)
            check("Single D - minor arc circular center",
                  minorResult IsNot Nothing AndAlso Math.Abs(minorResult.X - tx) <= 0.00000001 AndAlso
                  Math.Abs(minorResult.Y - ty) <= 0.00000001)
            Dim halfShape As New ToolShapes.SingleDToolShape(diameter, diameter / 2.0)
            setTool(diameter + 0.004, diameter / 2.0 + 0.003)
            check("Single D - semicircle recognized",
                  find(Stage4TestGeoProfile(halfShape.CuttingProfile, False)) IsNot Nothing)

            tool.TypeID = 22
            Dim doubleShape As New ToolShapes.DoubleDToolShape(diameter, 0.75)
            setTool(diameter + 0.004, 0.753)
            Dim wrongCenter = Stage4TestGeoProfile(doubleShape.CuttingProfile, False)
            Dim movedArc = wrongCenter.Segments.Select(
                Function(s) s.Entity).OfType(Of GeoArc)().First()
            movedArc.Center.X += 0.002
            check("Double D - displaced arc center rejected", find(wrongCenter) Is Nothing)
            Dim wrongRadius = Stage4TestGeoProfile(doubleShape.CuttingProfile, False)
            movedArc = wrongRadius.Segments.Select(
                Function(s) s.Entity).OfType(Of GeoArc)().First()
            movedArc.Radius += 0.002
            check("Double D - unequal arc radii rejected", find(wrongRadius) Is Nothing)

        Catch ex As Exception
            check("D regression exception: " & ex.Message, False)
        Finally
            AppData.ToolSetupMembers = savedMembers
            AppData.ToolCrib = savedTools
            AppData.StationsTable = savedStations
        End Try

        check("D shapes - original application data restored",
              Object.ReferenceEquals(AppData.ToolSetupMembers, savedMembers) AndAlso
              Object.ReferenceEquals(AppData.ToolCrib, savedTools) AndAlso
              Object.ReferenceEquals(AppData.StationsTable, savedStations))
    End Sub

    Private Shared Sub TestStage4TrapezoidTolerance(check As Action(Of String, Boolean))

        Const tol As Double = 0.000001
        Const tx As Double = 1000000.123456789
        Const ty As Double = -1000000.234567891
        Const rotation As Double = 37.125
        Const nominalLength As Double = 2.125
        Const nominalWidth As Double = 0.875
        Const sideAngle As Double = 60.0
        Const setupID As Integer = 1

        Dim savedMembers = AppData.ToolSetupMembers
        Dim savedTools = AppData.ToolCrib
        Dim savedStations = AppData.StationsTable

        Try
            Dim tool As New Tool With {
                .ID = 1, .TypeID = 23, .Description = "Stage 4 trapezoid test punch",
                .Attributes = New Dictionary(Of String, Object)
            }
            Dim member As New ToolSetupMember With {
                .ID = 1, .ToolSetupID = setupID, .ToolID = tool.ID,
                .StationID = 1, .IndexAngle = rotation
            }
            Dim station As New Newtonsoft.Json.Linq.JObject()
            station("ID") = New Newtonsoft.Json.Linq.JValue(1)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)
            AppData.ToolCrib = New List(Of Tool) From {tool}
            AppData.ToolSetupMembers = New List(Of ToolSetupMember) From {member}
            AppData.StationsTable = New AppData.JsonTable(Of Newtonsoft.Json.Linq.JObject)()
            AppData.StationsTable.Rows.Add(station)

            Dim machine As New MachineDefinition With {
                .Hole_Plus_Tolerance = 0.01, .Hole_Minus_Tolerance = 0.005
            }
            Dim setTool As Action(Of Double, Double, Double, Double) =
                Sub(l, w, a, r)
                    tool.Attributes("Length") = l
                    tool.Attributes("Width") = w
                    tool.Attributes("Angle") = a
                    tool.Attributes("Corner Radius") = r
                End Sub
            Dim find As Func(Of GeoProfile, StandardShapeMatchResult) =
                Function(p) FindToleranceTrapezoidPunch(p, setupID, machine, tol)

            For Each radius As Double In New Double() {0.0, 0.05}
                Dim label As String = If(radius = 0.0, "Sharp trapezoid", "Rounded trapezoid") & " - "
                Dim partShape As New ToolShapes.TrapezoidToolShape(
                    nominalLength, nominalWidth, sideAngle, radius)
                Dim axisAligned = Stage4TestGeoProfile(partShape.CuttingProfile, False)
                Dim rotated = Stage4TestGeoProfile(
                    Stage4TransformTestPath(partShape.CuttingProfile, tx, ty, rotation, False), False)
                Dim reversed = Stage4TestGeoProfile(
                    Stage4TransformTestPath(partShape.CuttingProfile, tx, ty, rotation, True), True)

                station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)
                setTool(nominalLength, nominalWidth, sideAngle, radius)
                Dim result = FindExactStandardPunch(rotated, setupID, tol)
                check(label & "exact match", result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)

                setTool(nominalLength + 0.004, nominalWidth + 0.003, sideAngle, radius)
                check(label & "exact match rejects changed size",
                      FindExactStandardPunch(rotated, setupID, tol) Is Nothing)
                result = find(rotated)
                check(label & "oversize auto-index match",
                      result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
                check(label & "Double X insertion point",
                      result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001)
                check(label & "Double Y insertion point",
                      result IsNot Nothing AndAlso Math.Abs(result.Y - ty) <= 0.00000001)
                check(label & "correct auto-index orientation",
                      result IsNot Nothing AndAlso
                      Math.Abs(((result.Angle - rotation + 540.0) Mod 360.0) - 180.0) <= tol)
                result = find(reversed)
                check(label & "reversed profile and entities", result IsNot Nothing)
                check(label & "reversed insertion point",
                      result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001 AndAlso
                      Math.Abs(result.Y - ty) <= 0.00000001)
                check(label & "reversed orientation",
                      result IsNot Nothing AndAlso
                      Math.Abs(((result.Angle - rotation + 540.0) Mod 360.0) - 180.0) <= tol)

                station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(False)
                member.IndexAngle = rotation
                result = find(rotated)
                check(label & "correct fixed angle",
                      result IsNot Nothing AndAlso Math.Abs(result.Angle - rotation) <= tol)
                check(label & "reversed fixed angle", find(reversed) IsNot Nothing)
                member.IndexAngle = rotation + 13.0
                check(label & "incorrect fixed angle rejected", find(rotated) Is Nothing)
                member.IndexAngle = rotation + 180.0
                check(label & "180-degree rotation rejected", find(rotated) Is Nothing)
                member.IndexAngle = rotation + 360.0
                check(label & "360-degree rotation accepted", find(rotated) IsNot Nothing)
                station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)

                setTool(nominalLength - 0.003, nominalWidth - 0.004, sideAngle, radius)
                check(label & "undersize within tolerance", find(rotated) IsNot Nothing)
                setTool(nominalLength + 0.004, nominalWidth - 0.003, sideAngle, radius)
                check(label & "mixed dimensions within limits", find(rotated) IsNot Nothing)
                setTool(nominalLength + 0.01, nominalWidth + 0.01, sideAngle, radius)
                check(label & "inclusive plus boundary", find(axisAligned) IsNot Nothing)
                setTool(nominalLength - 0.005, nominalWidth - 0.005, sideAngle, radius)
                check(label & "inclusive minus boundary", find(axisAligned) IsNot Nothing)
                setTool(nominalLength + 0.01001, nominalWidth, sideAngle, radius)
                check(label & "length above plus limit rejected", find(axisAligned) Is Nothing)
                setTool(nominalLength - 0.00501, nominalWidth, sideAngle, radius)
                check(label & "length below minus limit rejected", find(axisAligned) Is Nothing)
                setTool(nominalLength, nominalWidth + 0.01001, sideAngle, radius)
                check(label & "width above plus limit rejected", find(axisAligned) Is Nothing)
                setTool(nominalLength, nominalWidth - 0.00501, sideAngle, radius)
                check(label & "width below minus limit rejected", find(axisAligned) Is Nothing)

                setTool(nominalLength + 0.004, nominalWidth + 0.003, sideAngle + 0.001, radius)
                check(label & "incorrect side angle rejected", find(axisAligned) Is Nothing)
                setTool(nominalLength + 0.004, nominalWidth + 0.003, sideAngle, If(radius = 0.0, 0.05, 0.0))
                check(label & "sharp/rounded mismatch rejected", find(axisAligned) Is Nothing)
                setTool(nominalLength + 0.004, nominalWidth + 0.003, sideAngle, radius)
                Dim openProfile = Stage4TestGeoProfile(partShape.CuttingProfile, False)
                openProfile.IsClosed = False
                check(label & "open profile rejected", find(openProfile) Is Nothing)
                Dim rectangle As New ToolShapes.RectangularToolShape(nominalLength, nominalWidth, radius)
                check(label & "rectangle rejected",
                      find(Stage4TestGeoProfile(rectangle.CuttingProfile, False)) Is Nothing)

                machine.Hole_Plus_Tolerance = 0.0
                machine.Hole_Minus_Tolerance = 0.0
                check(label & "disabled hole tolerances", find(axisAligned) Is Nothing)
                machine.Hole_Plus_Tolerance = 0.01
                machine.Hole_Minus_Tolerance = 0.005

                Dim smaller As New Tool With {
                    .ID = 2, .TypeID = 23,
                    .Attributes = New Dictionary(Of String, Object) From {
                        {"Length", nominalLength - 0.001}, {"Width", nominalWidth - 0.001},
                        {"Angle", sideAngle}, {"Corner Radius", radius}
                    }
                }
                Dim smallerMember As New ToolSetupMember With {
                    .ID = 2, .ToolSetupID = setupID, .StationID = 1, .ToolID = smaller.ID
                }
                AppData.ToolCrib.Insert(0, smaller)
                AppData.ToolSetupMembers.Insert(0, smallerMember)
                result = find(axisAligned)
                check(label & "oversize preferred over closer undersize",
                      result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
                AppData.ToolCrib.Remove(smaller)
                AppData.ToolSetupMembers.Remove(smallerMember)
            Next

            Dim rounded As New ToolShapes.TrapezoidToolShape(nominalLength, nominalWidth, sideAngle, 0.05)
            Dim roundedProfile = Stage4TestGeoProfile(rounded.CuttingProfile, False)
            setTool(rounded.Length, nominalWidth, sideAngle, 0.05)
            check("Rounded trapezoid - bounding box length rejected", find(roundedProfile) Is Nothing)
            setTool(nominalLength + 0.004, nominalWidth + 0.003, sideAngle, 0.052)
            check("Rounded trapezoid - different radius rejected", find(roundedProfile) Is Nothing)

            setTool(nominalLength + 0.004, nominalWidth + 0.003, sideAngle, 0.05)
            Dim badProfile = Stage4TestGeoProfile(rounded.CuttingProfile, False)
            Dim badArc = badProfile.Segments.Select(Function(s) s.Entity).OfType(Of GeoArc)().First()
            badArc.IsClockwise = Not badArc.IsClockwise
            check("Rounded trapezoid - wrong arc sweep rejected", find(badProfile) Is Nothing)
            badProfile = Stage4TestGeoProfile(rounded.CuttingProfile, False)
            badArc = badProfile.Segments.Select(Function(s) s.Entity).OfType(Of GeoArc)().First()
            badArc.Radius += 0.002
            check("Rounded trapezoid - unequal corner radii rejected", find(badProfile) Is Nothing)

            ' The angled legs can exceed the long base length. Do not
            ' assume the longest segment of the profile is the base.
            Dim tall As New ToolShapes.TrapezoidToolShape(0.45, 1.0, 85.0, 0.0)
            setTool(0.454, 1.003, 85.0, 0.0)
            Dim tallResult = find(Stage4TestGeoProfile(
                Stage4TransformTestPath(tall.CuttingProfile, tx, ty, rotation, True), True))
            check("Tall trapezoid - legs longer than base recognized", tallResult IsNot Nothing)
            check("Tall trapezoid - correct directional angle",
                  tallResult IsNot Nothing AndAlso
                  Math.Abs(((tallResult.Angle - rotation + 540.0) Mod 360.0) - 180.0) <= tol)

            ' A quadrilateral with parallel bases but offset top is not
            ' the symmetric trapezoid described by the tool shape factory.
            Dim skew As New ToolShapes.Path2D()
            Dim vertices As PointD() = {
                New PointD(-1.0625, -0.4375), New PointD(1.0625, -0.4375),
                New PointD(0.61, 0.4375), New PointD(-0.51, 0.4375)
            }
            For i As Integer = 0 To 3
                skew.Add(New ToolShapes.LineSegment2D(vertices(i), vertices((i + 1) Mod 4)))
            Next
            setTool(nominalLength + 0.004, nominalWidth + 0.003, sideAngle, 0.0)
            check("Trapezoid - asymmetric quadrilateral rejected",
                  find(Stage4TestGeoProfile(skew, False)) Is Nothing)

        Catch ex As Exception
            check("Trapezoid regression exception: " & ex.Message, False)
        Finally
            AppData.ToolSetupMembers = savedMembers
            AppData.ToolCrib = savedTools
            AppData.StationsTable = savedStations
        End Try

        check("Trapezoid - original application data restored",
              Object.ReferenceEquals(AppData.ToolSetupMembers, savedMembers) AndAlso
              Object.ReferenceEquals(AppData.ToolCrib, savedTools) AndAlso
              Object.ReferenceEquals(AppData.StationsTable, savedStations))
    End Sub

    Private Shared Sub TestStage4KeyholeTolerance(check As Action(Of String, Boolean))

        Const tol As Double = 0.000001
        Const tx As Double = 1000000.123456789
        Const ty As Double = -1000000.234567891
        Const rotation As Double = 37.125
        Const nominalLength As Double = 1.25
        Const nominalMajor As Double = 0.5
        Const nominalMinor As Double = 0.25
        Const setupID As Integer = 1

        Dim savedMembers = AppData.ToolSetupMembers
        Dim savedTools = AppData.ToolCrib
        Dim savedStations = AppData.StationsTable

        Try
            Dim tool As New Tool With {
                .ID = 1, .TypeID = 24, .Description = "Stage 4 keyhole test punch",
                .Attributes = New Dictionary(Of String, Object)
            }
            Dim member As New ToolSetupMember With {
                .ID = 1, .ToolSetupID = setupID, .ToolID = tool.ID,
                .StationID = 1, .IndexAngle = rotation
            }
            Dim station As New Newtonsoft.Json.Linq.JObject()
            station("ID") = New Newtonsoft.Json.Linq.JValue(1)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)
            AppData.ToolCrib = New List(Of Tool) From {tool}
            AppData.ToolSetupMembers = New List(Of ToolSetupMember) From {member}
            AppData.StationsTable = New AppData.JsonTable(Of Newtonsoft.Json.Linq.JObject)()
            AppData.StationsTable.Rows.Add(station)

            Dim machine As New MachineDefinition With {
                .Hole_Plus_Tolerance = 0.01, .Hole_Minus_Tolerance = 0.005
            }
            Dim setTool As Action(Of Double, Double, Double) =
                Sub(l, dMajor, dMinor)
                    tool.Attributes("Length") = l
                    tool.Attributes("Major Diameter") = dMajor
                    tool.Attributes("Minor Diameter") = dMinor
                End Sub
            Dim find As Func(Of GeoProfile, StandardShapeMatchResult) =
                Function(p) FindToleranceKeyholePunch(p, setupID, machine, tol)

            Dim partShape As New ToolShapes.KeyholeToolShape(nominalLength, nominalMajor, nominalMinor)
            Dim axisAligned = Stage4TestGeoProfile(partShape.CuttingProfile, False)
            Dim rotated = Stage4TestGeoProfile(
                Stage4TransformTestPath(partShape.CuttingProfile, tx, ty, rotation, False), False)
            Dim reversed = Stage4TestGeoProfile(
                Stage4TransformTestPath(partShape.CuttingProfile, tx, ty, rotation, True), True)

            setTool(nominalLength, nominalMajor, nominalMinor)
            Dim result = FindExactStandardPunch(rotated, setupID, tol)
            check("Keyhole - exact match", result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
            check("Keyhole - exact match uses V24 insertion point",
                  result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001 AndAlso
                  Math.Abs(result.Y - ty) <= 0.00000001)

            setTool(nominalLength + 0.004, nominalMajor + 0.003, nominalMinor + 0.002)
            check("Keyhole - exact match rejects changed dimensions",
                  FindExactStandardPunch(rotated, setupID, tol) Is Nothing)
            result = find(rotated)
            check("Keyhole - oversize auto-index match",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
            check("Keyhole - Double X overall-length midpoint",
                  result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001)
            check("Keyhole - Double Y centerline",
                  result IsNot Nothing AndAlso Math.Abs(result.Y - ty) <= 0.00000001)
            check("Keyhole - auto-index orientation",
                  result IsNot Nothing AndAlso
                  Math.Abs(((result.Angle - rotation + 540.0) Mod 360.0) - 180.0) <= tol)
            result = find(reversed)
            check("Keyhole - reversed traversal and entities", result IsNot Nothing)
            check("Keyhole - reversed insertion point",
                  result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001 AndAlso
                  Math.Abs(result.Y - ty) <= 0.00000001)
            check("Keyhole - reversed directional orientation",
                  result IsNot Nothing AndAlso
                  Math.Abs(((result.Angle - rotation + 540.0) Mod 360.0) - 180.0) <= tol)

            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(False)
            member.IndexAngle = rotation
            result = find(rotated)
            check("Keyhole - correct fixed angle",
                  result IsNot Nothing AndAlso Math.Abs(result.Angle - rotation) <= tol)
            check("Keyhole - reversed fixed angle", find(reversed) IsNot Nothing)
            member.IndexAngle = rotation + 13.0
            check("Keyhole - incorrect fixed angle rejected", find(rotated) Is Nothing)
            member.IndexAngle = rotation + 180.0
            check("Keyhole - 180-degree rotation rejected", find(rotated) Is Nothing)
            member.IndexAngle = rotation + 360.0
            check("Keyhole - equivalent 360-degree fixed angle", find(rotated) IsNot Nothing)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)

            setTool(nominalLength - 0.003, nominalMajor - 0.004, nominalMinor - 0.002)
            check("Keyhole - undersize within tolerance", find(rotated) IsNot Nothing)
            setTool(nominalLength + 0.004, nominalMajor - 0.003, nominalMinor + 0.002)
            check("Keyhole - mixed dimensions within limits", find(rotated) IsNot Nothing)
            setTool(nominalLength + 0.01, nominalMajor + 0.01, nominalMinor + 0.01)
            check("Keyhole - inclusive plus boundary for all dimensions", find(axisAligned) IsNot Nothing)
            setTool(nominalLength - 0.005, nominalMajor - 0.005, nominalMinor - 0.005)
            check("Keyhole - inclusive minus boundary for all dimensions", find(axisAligned) IsNot Nothing)

            setTool(nominalLength + 0.01001, nominalMajor, nominalMinor)
            check("Keyhole - length above plus limit rejected", find(axisAligned) Is Nothing)
            setTool(nominalLength - 0.00501, nominalMajor, nominalMinor)
            check("Keyhole - length below minus limit rejected", find(axisAligned) Is Nothing)
            setTool(nominalLength, nominalMajor + 0.01001, nominalMinor)
            check("Keyhole - major diameter above plus limit rejected", find(axisAligned) Is Nothing)
            setTool(nominalLength, nominalMajor - 0.00501, nominalMinor)
            check("Keyhole - major diameter below minus limit rejected", find(axisAligned) Is Nothing)
            setTool(nominalLength, nominalMajor, nominalMinor + 0.01001)
            check("Keyhole - minor diameter above plus limit rejected", find(axisAligned) Is Nothing)
            setTool(nominalLength, nominalMajor, nominalMinor - 0.00501)
            check("Keyhole - minor diameter below minus limit rejected", find(axisAligned) Is Nothing)

            setTool(nominalLength + 0.004, nominalMajor + 0.003, nominalMinor + 0.002)
            machine.Hole_Plus_Tolerance = 0.0
            machine.Hole_Minus_Tolerance = 0.0
            check("Keyhole - disabled hole tolerances", find(axisAligned) Is Nothing)
            machine.Hole_Plus_Tolerance = 0.01
            machine.Hole_Minus_Tolerance = 0.005

            Dim bad = Stage4TestGeoProfile(partShape.CuttingProfile, False)
            bad.IsClosed = False
            check("Keyhole - open profile rejected", find(bad) Is Nothing)
            bad = Stage4TestGeoProfile(partShape.CuttingProfile, False)
            Dim badArc = bad.Segments.Select(Function(s) s.Entity).OfType(Of GeoArc)().
                OrderByDescending(Function(a) a.Radius).First()
            badArc.IsClockwise = Not badArc.IsClockwise
            check("Keyhole - incorrect major arc sweep rejected", find(bad) Is Nothing)
            bad = Stage4TestGeoProfile(partShape.CuttingProfile, False)
            badArc = bad.Segments.Select(Function(s) s.Entity).OfType(Of GeoArc)().
                OrderBy(Function(a) a.Radius).First()
            badArc.IsClockwise = Not badArc.IsClockwise
            check("Keyhole - incorrect minor arc sweep rejected", find(bad) Is Nothing)
            bad = Stage4TestGeoProfile(partShape.CuttingProfile, False)
            badArc = bad.Segments.Select(Function(s) s.Entity).OfType(Of GeoArc)().First()
            badArc.Center.Y += 0.002
            check("Keyhole - misaligned arc center rejected", find(bad) Is Nothing)

            ' Equal diameters are an obround; do not classify them as keyholes.
            Dim equalShape As New ToolShapes.KeyholeToolShape(nominalLength, 0.25, 0.25)
            setTool(nominalLength + 0.004, 0.254, 0.252)
            check("Keyhole - equal-diameter opening rejected",
                  find(Stage4TestGeoProfile(equalShape.CuttingProfile, False)) Is Nothing)
            Dim closeShape As New ToolShapes.KeyholeToolShape(nominalLength, 0.254, 0.25)
            setTool(nominalLength + 0.004, 0.254, 0.254)
            check("Keyhole - equal-diameter tool rejected",
                  find(Stage4TestGeoProfile(closeShape.CuttingProfile, False)) Is Nothing)

            ' Positive center spacing alone does not guarantee forward connectors.
            Dim shortShape As New ToolShapes.KeyholeToolShape(0.594, nominalMajor, nominalMinor)
            Dim shortProfile = Stage4TestGeoProfile(shortShape.CuttingProfile, False)
            setTool(0.595, nominalMajor, nominalMinor)
            check("Keyhole - short but valid connectors accepted", find(shortProfile) IsNot Nothing)
            setTool(0.589, nominalMajor, nominalMinor)
            check("Keyhole - reversed tool connectors rejected", find(shortProfile) Is Nothing)
            Dim invalidShape As New ToolShapes.KeyholeToolShape(0.589, nominalMajor, nominalMinor)
            setTool(0.594, nominalMajor, nominalMinor)
            check("Keyhole - reversed part connectors rejected",
                  find(Stage4TestGeoProfile(invalidShape.CuttingProfile, False)) Is Nothing)

            ' Isolated competing candidate. Include the third dimension in
            ' classification and ranking, even if length/major diameter agree.
            Dim other As New Tool With {
                .ID = 2, .TypeID = 24, .Attributes = New Dictionary(Of String, Object)
            }
            Dim otherMember As New ToolSetupMember With {
                .ID = 2, .ToolSetupID = setupID, .StationID = 1, .ToolID = other.ID
            }
            Dim setOther As Action(Of Double, Double, Double) =
                Sub(l, dMajor, dMinor)
                    other.Attributes("Length") = l
                    other.Attributes("Major Diameter") = dMajor
                    other.Attributes("Minor Diameter") = dMinor
                End Sub
            AppData.ToolCrib.Insert(0, other)
            AppData.ToolSetupMembers.Insert(0, otherMember)

            setTool(nominalLength + 0.004, nominalMajor + 0.003, nominalMinor + 0.002)
            setOther(nominalLength + 0.001, nominalMajor + 0.001, nominalMinor - 0.001)
            result = find(axisAligned)
            check("Keyhole - oversize preferred over minor-diameter undersize",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)

            setTool(nominalLength + 0.004, nominalMajor - 0.002, nominalMinor + 0.002)
            setOther(nominalLength - 0.001, nominalMajor - 0.001, nominalMinor - 0.001)
            result = find(axisAligned)
            check("Keyhole - mixed preferred over fully undersize",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)

            setTool(nominalLength + 0.002, nominalMajor + 0.002, nominalMinor + 0.003)
            setOther(nominalLength + 0.001, nominalMajor + 0.001, nominalMinor + 0.006)
            result = find(axisAligned)
            check("Keyhole - minor diameter participates in maximum deviation",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)

            setTool(nominalLength + 0.00390625, nominalMajor + 0.001953125, nominalMinor + 0.0009765625)
            setOther(nominalLength + 0.00390625, nominalMajor + 0.001953125, nominalMinor + 0.0029296875)
            result = find(axisAligned)
            check("Keyhole - minor diameter participates in total deviation",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)

            setTool(nominalLength + 0.004, nominalMajor + 0.003, nominalMinor + 0.002)
            setOther(nominalLength, nominalMajor, nominalMinor)
            result = FindExactStandardPunch(axisAligned, setupID, tol)
            check("Keyhole - exact candidate recognized with tolerance candidate available",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = otherMember.ID)

        Catch ex As Exception
            check("Keyhole regression exception: " & ex.Message, False)
        Finally
            AppData.ToolSetupMembers = savedMembers
            AppData.ToolCrib = savedTools
            AppData.StationsTable = savedStations
        End Try

        check("Keyhole - original application data restored",
              Object.ReferenceEquals(AppData.ToolSetupMembers, savedMembers) AndAlso
              Object.ReferenceEquals(AppData.ToolCrib, savedTools) AndAlso
              Object.ReferenceEquals(AppData.StationsTable, savedStations))
    End Sub

    Private Shared Sub TestStage4HexagonTolerance(check As Action(Of String, Boolean))

        Const tol As Double = 0.000001
        Const tx As Double = 1000000.123456789
        Const ty As Double = -1000000.234567891
        Const rotation As Double = 37.125
        Const nominalFlats As Double = 0.75
        Const setupID As Integer = 1

        Dim savedMembers = AppData.ToolSetupMembers
        Dim savedTools = AppData.ToolCrib
        Dim savedStations = AppData.StationsTable

        Try
            Dim tool As New Tool With {
                .ID = 1, .TypeID = 27, .Description = "Stage 4 hexagon test punch",
                .Attributes = New Dictionary(Of String, Object)
            }
            Dim member As New ToolSetupMember With {
                .ID = 1, .ToolSetupID = setupID, .ToolID = tool.ID,
                .StationID = 1, .IndexAngle = rotation
            }
            Dim station As New Newtonsoft.Json.Linq.JObject()
            station("ID") = New Newtonsoft.Json.Linq.JValue(1)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)
            AppData.ToolCrib = New List(Of Tool) From {tool}
            AppData.ToolSetupMembers = New List(Of ToolSetupMember) From {member}
            AppData.StationsTable = New AppData.JsonTable(Of Newtonsoft.Json.Linq.JObject)()
            AppData.StationsTable.Rows.Add(station)

            Dim machine As New MachineDefinition With {
                .Hole_Plus_Tolerance = 0.01, .Hole_Minus_Tolerance = 0.005
            }
            Dim setTool As Action(Of Double) =
                Sub(f) tool.Attributes("Across Flats") = f
            Dim find As Func(Of GeoProfile, StandardShapeMatchResult) =
                Function(p) FindToleranceHexagonPunch(p, setupID, machine, tol)

            Dim partShape As New ToolShapes.HexagonToolShape(nominalFlats)
            Dim axisAligned = Stage4TestGeoProfile(partShape.CuttingProfile, False)
            Dim rotated = Stage4TestGeoProfile(
                Stage4TransformTestPath(partShape.CuttingProfile, tx, ty, rotation, False), False)
            Dim reversed = Stage4TestGeoProfile(
                Stage4TransformTestPath(partShape.CuttingProfile, tx, ty, rotation, True), True)

            setTool(nominalFlats)
            Dim result = FindExactStandardPunch(rotated, setupID, tol)
            check("Hexagon - exact match", result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)

            setTool(nominalFlats + 0.004)
            check("Hexagon - exact match rejects different across flats",
                  FindExactStandardPunch(rotated, setupID, tol) Is Nothing)
            result = find(rotated)
            check("Hexagon - oversize auto-index match",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
            check("Hexagon - Double X center",
                  result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001)
            check("Hexagon - Double Y center",
                  result IsNot Nothing AndAlso Math.Abs(result.Y - ty) <= 0.00000001)
            check("Hexagon - equivalent auto-index orientation",
                  result IsNot Nothing AndAlso
                  Math.Abs(((result.Angle - rotation + 750.0) Mod 60.0) - 30.0) <= tol)
            result = find(reversed)
            check("Hexagon - reversed profile and segments", result IsNot Nothing)
            check("Hexagon - reversed center",
                  result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= 0.00000001 AndAlso
                  Math.Abs(result.Y - ty) <= 0.00000001)
            check("Hexagon - reversed equivalent angle",
                  result IsNot Nothing AndAlso
                  Math.Abs(((result.Angle - rotation + 750.0) Mod 60.0) - 30.0) <= tol)

            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(False)
            For i As Integer = 0 To 5
                member.IndexAngle = rotation + 60.0 * i
                result = find(rotated)
                check("Hexagon - fixed rotation " & (60 * i).ToString() & " accepted",
                      result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
                check("Hexagon - fixed rotation " & (60 * i).ToString() & " retains loaded angle",
                      result IsNot Nothing AndAlso Math.Abs(result.Angle - member.IndexAngle) <= tol)
            Next
            member.IndexAngle = rotation + 60.0
            check("Hexagon - reversed fixed symmetry accepted", find(reversed) IsNot Nothing)
            member.IndexAngle = rotation + 30.0
            check("Hexagon - incorrect 30-degree fixed angle rejected", find(rotated) Is Nothing)
            member.IndexAngle = rotation + 13.0
            check("Hexagon - incorrect arbitrary fixed angle rejected", find(rotated) Is Nothing)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)

            setTool(nominalFlats - 0.003)
            check("Hexagon - undersize within tolerance", find(rotated) IsNot Nothing)
            setTool(nominalFlats + 0.01)
            check("Hexagon - inclusive plus boundary", find(axisAligned) IsNot Nothing)
            setTool(nominalFlats - 0.005)
            check("Hexagon - inclusive minus boundary", find(axisAligned) IsNot Nothing)
            setTool(nominalFlats + 0.01001)
            check("Hexagon - above plus limit rejected", find(axisAligned) Is Nothing)
            setTool(nominalFlats - 0.00501)
            check("Hexagon - below minus limit rejected", find(axisAligned) Is Nothing)

            setTool(nominalFlats * 2.0 / Math.Sqrt(3.0))
            check("Hexagon - across corners is not across flats", find(axisAligned) Is Nothing)
            setTool(nominalFlats + 0.004)
            Dim bad = Stage4TestGeoProfile(partShape.CuttingProfile, False)
            bad.IsClosed = False
            check("Hexagon - open profile rejected", find(bad) Is Nothing)
            Dim rectangle As New ToolShapes.RectangularToolShape(nominalFlats, nominalFlats, 0.0)
            check("Hexagon - rectangle rejected",
                  find(Stage4TestGeoProfile(rectangle.CuttingProfile, False)) Is Nothing)

            ' A stretched six-sided profile has the wrong geometry even if
            ' one of its opposing face pairs is within the hole tolerance.
            Dim stretched As New ToolShapes.Path2D()
            For Each line As ToolShapes.LineSegment2D In partShape.CuttingProfile.Segments.OfType(Of ToolShapes.LineSegment2D)()
                stretched.Add(New ToolShapes.LineSegment2D(
                    New PointD(line.StartPointD.X * 1.005, line.StartPointD.Y),
                    New PointD(line.EndPointD.X * 1.005, line.EndPointD.Y)))
            Next
            check("Hexagon - stretched six-sided profile rejected",
                  find(Stage4TestGeoProfile(stretched, False)) Is Nothing)

            ' Six equal sides and opposite parallel pairs are insufficient:
            ' this equilateral polygon has unequal turning angles.
            Dim equilateral As New ToolShapes.Path2D()
            Dim side As Double = nominalFlats / Math.Sqrt(3.0)
            Dim u As New PointD(side, 0.0)
            Dim v As New PointD(side * 0.5, side * Math.Sqrt(3.0) / 2.0)
            Dim w As New PointD(-side * Math.Sqrt(0.5), side * Math.Sqrt(0.5))
            Dim vertices As PointD() = {
                New PointD(0.0, 0.0), u,
                New PointD(u.X + v.X, u.Y + v.Y),
                New PointD(u.X + v.X + w.X, u.Y + v.Y + w.Y),
                New PointD(v.X + w.X, v.Y + w.Y), w
            }
            For i As Integer = 0 To 5
                equilateral.Add(New ToolShapes.LineSegment2D(vertices(i), vertices((i + 1) Mod 6)))
            Next
            check("Hexagon - equilateral but nonregular polygon rejected",
                  find(Stage4TestGeoProfile(equilateral, False)) Is Nothing)

            machine.Hole_Plus_Tolerance = 0.0
            machine.Hole_Minus_Tolerance = 0.0
            check("Hexagon - disabled hole tolerances", find(axisAligned) Is Nothing)
            machine.Hole_Plus_Tolerance = 0.01
            machine.Hole_Minus_Tolerance = 0.0
            setTool(nominalFlats - 0.001)
            check("Hexagon - negative deviation prohibited by zero minus tolerance",
                  find(axisAligned) Is Nothing)
            machine.Hole_Plus_Tolerance = 0.0
            machine.Hole_Minus_Tolerance = 0.005
            setTool(nominalFlats + 0.001)
            check("Hexagon - positive deviation prohibited by zero plus tolerance",
                  find(axisAligned) Is Nothing)
            machine.Hole_Plus_Tolerance = 0.01

            Dim other As New Tool With {
                .ID = 2, .TypeID = 27, .Attributes = New Dictionary(Of String, Object)
            }
            Dim otherMember As New ToolSetupMember With {
                .ID = 2, .ToolSetupID = setupID, .StationID = 1, .ToolID = other.ID
            }
            AppData.ToolCrib.Insert(0, other)
            AppData.ToolSetupMembers.Insert(0, otherMember)
            setTool(nominalFlats + 0.004)
            other.Attributes("Across Flats") = nominalFlats - 0.001
            result = find(axisAligned)
            check("Hexagon - oversize preferred over closer undersize",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
            other.Attributes("Across Flats") = nominalFlats + 0.002
            result = find(axisAligned)
            check("Hexagon - closer oversized candidate preferred",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = otherMember.ID)

            other.Attributes("Across Flats") = nominalFlats
            result = FindExactStandardPunch(axisAligned, setupID, tol)
            check("Hexagon - exact candidate recognized with tolerance candidate available",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = otherMember.ID)

        Catch ex As Exception
            check("Hexagon regression exception: " & ex.Message, False)
        Finally
            AppData.ToolSetupMembers = savedMembers
            AppData.ToolCrib = savedTools
            AppData.StationsTable = savedStations
        End Try

        check("Hexagon - original application data restored",
              Object.ReferenceEquals(AppData.ToolSetupMembers, savedMembers) AndAlso
              Object.ReferenceEquals(AppData.ToolCrib, savedTools) AndAlso
              Object.ReferenceEquals(AppData.StationsTable, savedStations))
    End Sub

    ' CTG regression fixtures are written into a private temporary directory.
    ' They exercise the actual loader, factory, resolver and production matcher.
    ' Circular display geometry must not change machining classification.
    Private Shared Sub TestStage4CircularSpecialTools(check As Action(Of String, Boolean))
        Const setupID As Integer = 1
        Const diameter As Double = 0.625123456789
        Const tol As Double = 0.000001

        Dim savedMembers = AppData.ToolSetupMembers
        Dim savedTools = AppData.ToolCrib
        Dim savedStations = AppData.StationsTable

        Try
            Dim machine As New MachineDefinition With {
                .Hole_Plus_Tolerance = 0.01,
                .Hole_Minus_Tolerance = 0.01
            }
            Dim circle As New GeoCircle With {
                .Center = New GeoPoint With {.X = 2.0, .Y = 3.0},
                .Radius = diameter / 2.0
            }
            Dim profile As New GeoProfile With {.IsClosed = True}
            profile.Entities.Add(circle)
            profile.Segments.Add(New GeoProfileSegment With {.Entity = circle, .Reversed = False})

            Dim drill As New Tool With {
                .ID = 1, .Description = "Stage 4 Drill", .TypeID = 8,
                .Attributes = New Dictionary(Of String, Object) From {{"DIAMETER", diameter}}
            }
            Dim tap As New Tool With {
                .ID = 2, .Description = "Stage 4 Tap", .TypeID = 7,
                .Attributes = New Dictionary(Of String, Object) From {{"DIAMETER", diameter}, {"Pitch", 0.05}}
            }
            Dim centerPunch As New Tool With {
                .ID = 3, .Description = "Stage 4 Center Punch", .TypeID = 12,
                .Attributes = New Dictionary(Of String, Object) From {{"DIAMETER", diameter}}
            }
            Dim roundPunch As New Tool With {
                .ID = 4, .Description = "Stage 4 Round", .TypeID = 15,
                .Attributes = New Dictionary(Of String, Object) From {{"DIAMETER", diameter}}
            }
            Dim station As New Newtonsoft.Json.Linq.JObject()
            station("ID") = New Newtonsoft.Json.Linq.JValue(1)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(False)
            AppData.StationsTable = New AppData.JsonTable(Of Newtonsoft.Json.Linq.JObject)()
            AppData.StationsTable.Rows.Add(station)
            AppData.ToolCrib = New List(Of Tool) From {drill, tap, centerPunch, roundPunch}
            AppData.ToolSetupMembers = New List(Of ToolSetupMember) From {
                New ToolSetupMember With {.ID = 1, .ToolID = drill.ID, .ToolSetupID = setupID, .StationID = 1},
                New ToolSetupMember With {.ID = 2, .ToolID = tap.ID, .ToolSetupID = setupID, .StationID = 1},
                New ToolSetupMember With {.ID = 3, .ToolID = centerPunch.ID, .ToolSetupID = setupID, .StationID = 1}
            }

            For Each candidate As Tool In New Tool() {drill, tap, centerPunch}
                Dim resolvedTool As Tool = Nothing
                Dim shape As ToolShapes.ToolShape = Nothing
                Dim label As String = If(candidate.TypeID = 8, "Drill", If(candidate.TypeID = 7, "Tap", "Center Punch"))
                Dim resolved As Boolean = ToolShapeResolver.TryResolve(candidate.ID, resolvedTool, shape)
                check(label & " - resolves to circular display geometry",
                      resolved AndAlso TypeOf shape Is ToolShapes.RoundToolShape)
                check(label & " - diameter retained",
                      shape IsNot Nothing AndAlso Math.Abs(shape.EffectiveDiameter - diameter) <= 0.000000000001)
                check(label & " - original tool type retained",
                      Object.ReferenceEquals(resolvedTool, candidate) AndAlso
                      resolvedTool.TypeID = candidate.TypeID)
                Dim punchDiameter As Double = 0.0
                Dim hole As New HoleFeature With {.ToolSetupMemberID = candidate.ID}
                check(label & " - not a round punch diameter",
                      Not TryGetRoundPunchDiameter(hole, punchDiameter))
            Next

            check("Drill/Tap/Center Punch - no exact round AutoTool match",
                  FindExactRoundPunch(circle, setupID, machine) = 0)
            circle.Radius = (diameter - 0.005) / 2.0
            check("Drill/Tap/Center Punch - no plus-tolerance AutoTool match",
                  FindExactRoundPunch(circle, setupID, machine) = 0)
            circle.Radius = (diameter + 0.005) / 2.0
            check("Drill/Tap/Center Punch - no minus-tolerance AutoTool match",
                  FindExactRoundPunch(circle, setupID, machine) = 0)
            circle.Radius = diameter / 2.0
            check("Drill/Tap/Center Punch - no standard non-round match",
                  FindExactStandardPunch(profile, setupID, tol) Is Nothing)
            check("Drill/Tap/Center Punch - no CTG match",
                  FindExactCtgPunch(profile, setupID, tol) Is Nothing)

            AppData.ToolSetupMembers.Add(
                New ToolSetupMember With {.ID = 4, .ToolID = roundPunch.ID, .ToolSetupID = setupID, .StationID = 1})
            check("Round punch wins over equal-diameter Drill, Tap and Center Punch",
                  FindExactRoundPunch(circle, setupID, machine) = 4)
        Catch ex As Exception
            check("Drill/Tap/Center Punch regression exception: " & ex.Message, False)
        Finally
            AppData.ToolSetupMembers = savedMembers
            AppData.ToolCrib = savedTools
            AppData.StationsTable = savedStations
        End Try
        check("Drill/Tap/Center Punch - original application data restored",
              Object.ReferenceEquals(AppData.ToolSetupMembers, savedMembers) AndAlso
              Object.ReferenceEquals(AppData.ToolCrib, savedTools) AndAlso
              Object.ReferenceEquals(AppData.StationsTable, savedStations))
    End Sub

    Private Shared Sub TestStage4CtgMatching(check As Action(Of String, Boolean))

        Const tol As Double = 0.000001
        Const tx As Double = 1000000.123456789
        Const ty As Double = -1000000.234567891
        Const rotation As Double = 37.125
        Const setupID As Integer = 1

        Dim savedMembers = AppData.ToolSetupMembers
        Dim savedTools = AppData.ToolCrib
        Dim savedStations = AppData.StationsTable
        Dim tempFolder As String = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "WE-CIM-CTG-" & Guid.NewGuid().ToString("N"))

        Try
            System.IO.Directory.CreateDirectory(tempFolder)
            Dim filename As String = System.IO.Path.Combine(tempFolder, "tool.ctg")

            Dim records As String() = {
                "0 -0.700000123456789 -0.4",
                "1 0.5 -0.4",
                "3 0.5 0.1",
                "1 0.5 0.6",
                "1 -0.3 0.6",
                "1 -0.700000123456789 0.2",
                "1 -0.700000123456789 -0.4"
            }
            System.IO.File.WriteAllLines(filename, records)

            ' Independent expected profile, not reconstructed from the loader.
            Dim a As New PointD(-0.700000123456789, -0.4)
            Dim b As New PointD(0.5, -0.4)
            Dim c As New PointD(0.5, 0.6)
            Dim d As New PointD(-0.3, 0.6)
            Dim e As New PointD(-0.700000123456789, 0.2)
            Dim expected As New ToolShapes.Path2D()
            expected.Add(New ToolShapes.LineSegment2D(a, b))
            expected.Add(New ToolShapes.ArcSegment2D(
                New PointD(0.5, 0.1), 0.5, -Math.PI / 2.0, Math.PI / 2.0, False))
            expected.Add(New ToolShapes.LineSegment2D(c, d))
            expected.Add(New ToolShapes.LineSegment2D(d, e))
            expected.Add(New ToolShapes.LineSegment2D(e, a))

            Dim tool As New Tool With {
                .ID = 1, .TypeID = 29, .Description = "Stage 4 CTG test tool",
                .Attributes = New Dictionary(Of String, Object) From {
                    {"Filename", filename}, {"Length", 9.0}, {"Width", 8.0}
                }
            }
            Dim member As New ToolSetupMember With {
                .ID = 1, .ToolSetupID = setupID, .ToolID = tool.ID,
                .StationID = 1, .IndexAngle = rotation
            }
            Dim station As New Newtonsoft.Json.Linq.JObject()
            station("ID") = New Newtonsoft.Json.Linq.JValue(1)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)
            AppData.ToolCrib = New List(Of Tool) From {tool}
            AppData.ToolSetupMembers = New List(Of ToolSetupMember) From {member}
            AppData.StationsTable = New AppData.JsonTable(Of Newtonsoft.Json.Linq.JObject)()
            AppData.StationsTable.Rows.Add(station)

            Dim resolvedTool As Tool = Nothing
            Dim resolvedShape As ToolShapes.ToolShape = Nothing
            Dim resolve As Func(Of Boolean) =
                Function() ToolShapeResolver.TryResolve(member.ID, resolvedTool, resolvedShape)

            check("CTG - Custom resolves", resolve())
            check("CTG - five profile segments",
                  resolvedShape IsNot Nothing AndAlso resolvedShape.CuttingProfile.Segments.Count() = 5)
            check("CTG - Double coordinate retained",
                  resolvedShape IsNot Nothing AndAlso
                  Math.Abs(resolvedShape.CuttingProfile.Segments.First().StartPointD.X - a.X) <= 0.000000000001)
            check("CTG - actual geometry, not fallback dimensions",
                  resolvedShape IsNot Nothing AndAlso
                  Math.Abs(resolvedShape.CuttingProfile.BoundingBoxD.Width - (1.0 - a.X)) <= tol)

            Dim rotated As GeoProfile = Stage4TestGeoProfile(
                Stage4TransformTestPath(expected, tx, ty, rotation, False), False)
            Dim reversed As GeoProfile = Stage4TestGeoProfile(
                Stage4TransformTestPath(expected, tx, ty, rotation, True), True)
            Dim find As Func(Of GeoProfile, StandardShapeMatchResult) =
                Function(p) FindExactCtgPunch(p, setupID, tol)

            Dim result = find(rotated)
            check("CTG - Custom exact auto-index match",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
            check("CTG - original X origin", result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= tol)
            check("CTG - original Y origin", result IsNot Nothing AndAlso Math.Abs(result.Y - ty) <= tol)
            check("CTG - original zero-degree orientation",
                  result IsNot Nothing AndAlso Math.Abs(result.Angle - rotation) <= tol)

            result = find(reversed)
            check("CTG - reversed traversal and cyclic start", result IsNot Nothing)
            check("CTG - reversed origin",
                  result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= tol AndAlso
                  Math.Abs(result.Y - ty) <= tol)

            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(False)
            result = find(rotated)
            check("CTG - correct fixed angle accepted",
                  result IsNot Nothing AndAlso Math.Abs(result.Angle - rotation) <= tol)
            member.IndexAngle = rotation + 13.0
            check("CTG - wrong fixed angle rejected", find(rotated) Is Nothing)
            member.IndexAngle = rotation
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)

            tool.TypeID = 25
            check("CTG - Forming resolves and retains type",
                  resolve() AndAlso resolvedTool IsNot Nothing AndAlso resolvedTool.TypeID = 25)
            check("CTG - Forming exact match", find(rotated) IsNot Nothing)
            For Each excludedType As Integer In New Integer() {7, 8, 10, 11, 12, 15, 26}
                tool.TypeID = excludedType
                check("CTG - excluded tool type " & excludedType.ToString(), find(rotated) Is Nothing)
            Next
            tool.TypeID = 29
            check("CTG - other tool setup rejected", FindExactCtgPunch(rotated, setupID + 1, tol) Is Nothing)
            member.StationID = 2
            check("CTG - missing station rejected", find(rotated) Is Nothing)
            member.StationID = 1

            Dim openProfile As GeoProfile = Stage4TestGeoProfile(expected, False)
            openProfile.IsClosed = False
            check("CTG - open PartGeo rejected", find(openProfile) Is Nothing)

            ' Slightly change one vertex in the actual file, leaving the shape
            ' closed. The difference is within common Hole +/- settings but
            ' outside the numerical allowance, and must not match.
            Dim changedRecords As String() = CType(records.Clone(), String())
            changedRecords(4) = "1 -0.304 0.6"
            System.IO.File.WriteAllLines(filename, changedRecords)
            check("CTG - valid but dimensionally different CTG resolves", resolve())
            check("CTG - no Hole +/- fallback", find(rotated) Is Nothing)

            ' Reverse the CTG traversal itself to exercise clockwise loading.
            System.IO.File.WriteAllLines(filename, New String() {
                "0 -0.700000123456789 -0.4",
                "1 -0.700000123456789 0.2",
                "1 -0.3 0.6", "1 0.5 0.6",
                "2 0.5 0.1", "1 0.5 -0.4",
                "1 -0.700000123456789 -0.4"
            })
            check("CTG - clockwise arc file resolves", resolve())
            check("CTG - clockwise file matches counterclockwise PartGeo", find(rotated) IsNot Nothing)

            System.IO.File.WriteAllLines(filename, New String() {
                "0 -0.75 -0.4", "1 0.9 -0.4", "1 0.2 0.7", "1 -0.75 -0.4"
            })
            Dim triangle As New ToolShapes.Path2D()
            Dim p0 As New PointD(-0.75, -0.4)
            Dim p1 As New PointD(0.9, -0.4)
            Dim p2 As New PointD(0.2, 0.7)
            triangle.Add(New ToolShapes.LineSegment2D(p0, p1))
            triangle.Add(New ToolShapes.LineSegment2D(p1, p2))
            triangle.Add(New ToolShapes.LineSegment2D(p2, p0))
            check("CTG - line-only profile resolves", resolve())
            check("CTG - line-only profile matches",
                  find(Stage4TestGeoProfile(
                      Stage4TransformTestPath(triangle, tx, ty, rotation, False), False)) IsNot Nothing)

            ' Use a real circular CTG fixture with an eccentric center.
            System.IO.File.WriteAllLines(filename, New String() {
                "0 0.9 -0.125", "3 0.15 -0.125", "1 0.9 -0.125"
            })
            check("CTG - full circle resolves", resolve())
            Dim radians As Double = rotation * Math.PI / 180.0
            Dim cx As Double = tx + 0.15 * Math.Cos(radians) + 0.125 * Math.Sin(radians)
            Dim cy As Double = ty + 0.15 * Math.Sin(radians) - 0.125 * Math.Cos(radians)
            Dim circle As New GeoCircle With {
                .Center = New GeoPoint With {.X = cx, .Y = cy}, .Radius = 0.75
            }
            Dim circleProfile As New GeoProfile With {.IsClosed = True}
            circleProfile.Entities.Add(circle)
            circleProfile.Segments.Add(New GeoProfileSegment With {.Entity = circle, .Reversed = False})
            result = find(circleProfile)
            check("CTG - full-circle GeoCircle exact match", result IsNot Nothing)
            check("CTG - eccentric circle insertion point",
                  result IsNot Nothing AndAlso Math.Abs(result.X - tx) <= tol AndAlso
                  Math.Abs(result.Y - ty) <= tol)
            check("CTG - circle preserves loaded angle",
                  result IsNot Nothing AndAlso Math.Abs(result.Angle - rotation) <= tol)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(False)
            check("CTG - circle fixed station match", find(circleProfile) IsNot Nothing)
            circle.Radius += 0.004
            check("CTG - different circle radius rejected", find(circleProfile) Is Nothing)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)

            ' Real V24 C-tool: seven rapid records, one 20-segment contour.
            System.IO.File.WriteAllLines(filename, New String() {
                "0    0.25000   -0.18375",
                "1    0.25000   -0.34750",
                "0    0.06250   -0.09375",
                "1    0.16000   -0.09375",
                "0    0.16000   -0.43750",
                "1    0.09350   -0.43750",
                "0    0.16000   -0.09375",
                "2    0.16000   -0.18375",
                "1    0.25000   -0.18375",
                "0    0.25000   -0.34750",
                "2    0.16000   -0.34750",
                "1    0.16000   -0.43750",
                "0    0.25000    0.34750",
                "3    0.16000    0.34750",
                "1    0.16000    0.43750",
                "1    0.09350    0.43750",
                "3    0.09350    0.06250",
                "1   -0.02821    0.41720",
                "1   -0.32187    0.30573",
                "3   -0.28130    0.18750",
                "1   -0.40630    0.18750",
                "1   -0.40630   -0.18750",
                "3   -0.28130   -0.18750",
                "1   -0.32187   -0.30573",
                "1   -0.02821   -0.41720",
                "3    0.09350   -0.06250",
                "1    0.09350   -0.43750",
                "0    0.06250   -0.09375",
                "2    0.06250   -0.03125",
                "1    0.00000   -0.03125",
                "1    0.00000    0.03125",
                "2    0.06250    0.03125",
                "1    0.06250    0.09375",
                "1    0.16000    0.09375",
                "3    0.16000    0.18375",
                "1    0.25000    0.18375",
                "1    0.25000    0.34750"
            })
            check("CTG legacy C-tool - fragmented profile resolves", resolve())
            check("CTG legacy C-tool - all 20 segments retained",
                  resolvedShape IsNot Nothing AndAlso resolvedShape.CuttingProfile.Segments.Count() = 20)
            check("CTG legacy C-tool - ten lines and ten arcs",
                  resolvedShape IsNot Nothing AndAlso
                  resolvedShape.CuttingProfile.Segments.OfType(Of ToolShapes.LineSegment2D)().Count() = 10 AndAlso
                  resolvedShape.CuttingProfile.Segments.OfType(Of ToolShapes.ArcSegment2D)().Count() = 10)
            ' Independent DXF polyline geometry, extracted from dsandstuff(1).dxf.
            ' This fixture includes the actual legacy coordinate differences.
            Const legacyTol As Double = 0.0001
            Dim legacyPart As New ToolShapes.Path2D()
            legacyPart.Add(New ToolShapes.LineSegment2D(
                New PointD(1.3619749505, 10.8478106505), New PointD(1.3619749505, 11.0116106505)))
            legacyPart.Add(New ToolShapes.ArcSegment2D(
                New PointD(1.271974950504134, 11.01161065050413), 0.0899999999958663,
                -4.592869294971377e-11, 1.570796326840827, False))
            legacyPart.Add(New ToolShapes.LineSegment2D(
                New PointD(1.2719749505, 11.1016106505), New PointD(1.2054749505, 11.1016106505)))
            legacyPart.Add(New ToolShapes.ArcSegment2D(
                New PointD(1.205480556418054, 10.7266267963016), 0.3749838542403063,
                1.570811276553376, 1.901345220871405, False))
            legacyPart.Add(New ToolShapes.LineSegment2D(
                New PointD(1.0837749505, 11.0813106505), New PointD(0.790106436, 10.969844299)))
            legacyPart.Add(New ToolShapes.ArcSegment2D(
                New PointD(0.8306749505497656, 10.85161065049135), 0.1250000000497656,
                1.901330271277723, 3.1415926535206, False))
            legacyPart.Add(New ToolShapes.LineSegment2D(
                New PointD(0.7056749505, 10.8516106505), New PointD(0.7056749505, 10.4766106505)))
            legacyPart.Add(New ToolShapes.ArcSegment2D(
                New PointD(0.8306356479577314, 10.47660542939537), 0.1249606975668054,
                3.141550871615665, 4.381813253858541, False))
            legacyPart.Add(New ToolShapes.LineSegment2D(
                New PointD(0.7900749505, 10.3584106505), New PointD(1.083769407, 10.2469097051)))
            legacyPart.Add(New ToolShapes.ArcSegment2D(
                New PointD(1.205474950535555, 10.60161065037532), 0.3749999998753207,
                -1.90133027120774, -1.57079632688971, False))
            legacyPart.Add(New ToolShapes.LineSegment2D(
                New PointD(1.2054749505, 10.2266106505), New PointD(1.2719749505, 10.2266106505)))
            legacyPart.Add(New ToolShapes.ArcSegment2D(
                New PointD(1.271974950504134, 10.31661065049587), 0.0899999999958663,
                -1.570796326840828, 4.592815017190333e-11, False))
            legacyPart.Add(New ToolShapes.LineSegment2D(
                New PointD(1.3619749505, 10.3166106505), New PointD(1.3619749505, 10.4804106505)))
            legacyPart.Add(New ToolShapes.ArcSegment2D(
                New PointD(1.271974950504134, 10.48041065050413), 0.0899999999958663,
                -4.592869294971377e-11, 1.570796326840827, False))
            legacyPart.Add(New ToolShapes.LineSegment2D(
                New PointD(1.2719749505, 10.5704106505), New PointD(1.1744749505, 10.5703106505)))
            legacyPart.Add(New ToolShapes.ArcSegment2D(
                New PointD(1.174474950497129, 10.63281065049713), 0.06249999999712941,
                -1.570796326748967, -3.141592653635723, True))
            legacyPart.Add(New ToolShapes.LineSegment2D(
                New PointD(1.1119749505, 10.6328106505), New PointD(1.1119749505, 10.6953106505)))
            legacyPart.Add(New ToolShapes.ArcSegment2D(
                New PointD(1.174474950497129, 10.69531065050287), 0.06249999999712941,
                -3.141592653543864, -4.712388980430619, True))
            legacyPart.Add(New ToolShapes.LineSegment2D(
                New PointD(1.1744749505, 10.7578106505), New PointD(1.2719749505, 10.7578106505)))
            legacyPart.Add(New ToolShapes.ArcSegment2D(
                New PointD(1.271974950504134, 10.84781065049587), 0.0899999999958663,
                -1.570796326840828, 4.592815017190333e-11, False))
            Dim legacyProfile = Stage4TestGeoProfile(legacyPart, False)
            member.IndexAngle = 0.0
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)
            result = FindExactCtgPunch(legacyProfile, setupID, legacyTol)
            check("CTG legacy C-tool - actual DXF auto-index match",
                  result IsNot Nothing AndAlso result.ToolSetupMemberID = member.ID)
            check("CTG legacy C-tool - original insertion point",
                  result IsNot Nothing AndAlso Math.Abs(result.X - 1.1119749505) <= legacyTol AndAlso
                  Math.Abs(result.Y - 10.6641106505) <= legacyTol)
            check("CTG legacy C-tool - original zero-degree orientation",
                  result IsNot Nothing AndAlso Math.Abs(((result.Angle + 180.0) Mod 360.0) - 180.0) <= 0.000001)
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(False)
            check("CTG legacy C-tool - actual DXF fixed-angle match",
                  FindExactCtgPunch(legacyProfile, setupID, legacyTol) IsNot Nothing)
            member.IndexAngle = 90.0
            check("CTG legacy C-tool - wrong fixed angle rejected",
                  FindExactCtgPunch(legacyProfile, setupID, legacyTol) Is Nothing)
            member.IndexAngle = 0.0
            tool.TypeID = 25
            check("CTG legacy C-tool - Forming match retains designation",
                  resolve() AndAlso resolvedTool.TypeID = 25 AndAlso
                  FindExactCtgPunch(legacyProfile, setupID, legacyTol) IsNot Nothing)
            tool.TypeID = 29
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)
            member.IndexAngle = rotation

            ' CTG endpoint connectivity is independent of exact AutoTool matching.
            Dim exactTriangle As New ToolShapes.Path2D()
            exactTriangle.Add(New ToolShapes.LineSegment2D(New PointD(0, 0), New PointD(1, 0)))
            exactTriangle.Add(New ToolShapes.LineSegment2D(New PointD(1, 0), New PointD(1, 1)))
            exactTriangle.Add(New ToolShapes.LineSegment2D(New PointD(1, 1), New PointD(0, 0)))
            Dim triangleProfile As GeoProfile = Stage4TestGeoProfile(exactTriangle, False)
            System.IO.File.WriteAllLines(filename, New String() {
                "0 0 0", "1 1 0", "1 1 1", "1 0 0.00005"
            })
            check("CTG endpoint tolerance - 0.00005 gap resolves", resolve())
            check("CTG endpoint tolerance - original gap retained",
                  resolvedShape IsNot Nothing AndAlso
                  resolvedShape.CuttingProfile.Segments.Count() = 3 AndAlso
                  Math.Abs(resolvedShape.CuttingProfile.Segments.Last().EndPointD.Y - 0.00005) <= 0.000000000001)
            check("CTG endpoint tolerance - exact AutoTool still rejects gap",
                  find(triangleProfile) Is Nothing)
            System.IO.File.WriteAllLines(filename, New String() {
                "0 0 0", "1 1 0", "1 1 1", "1 0 0.0001"
            })
            check("CTG endpoint tolerance - inclusive 0.0001 limit", resolve())
            System.IO.File.WriteAllLines(filename, New String() {
                "0 0 0", "1 1 0", "1 1 1", "1 0 0.00011"
            })
            check("CTG endpoint tolerance - 0.00011 gap rejected", Not resolve())

            ' Actual tester-supplied louver. The first ten records are
            ' informational arrows; only the test fixture omits them.
            Dim louverRecords As String() = {
                "0   -0.62900   -0.12130",
                "1   -0.61700    0.07350",
                "1   -0.65920    0.02330",
                "0   -0.61700    0.07350",
                "1   -0.58680    0.04140",
                "0    0.56450   -0.10520",
                "1    0.52440    0.06550",
                "1    0.48820    0.01720",
                "0    0.52440    0.06550",
                "1    0.57860    0.03930",
                "0    1.00000   -0.22000",
                "1   -1.00000   -0.22000",
                "0   -0.60000    0.22000",
                "1    0.60000    0.22000",
                "0    1.00000   -0.17560",
                "1    1.00000   -0.22000",
                "0   -1.00000   -0.18000",
                "2   -0.60000   -0.18000",
                "1   -0.60000    0.22000",
                "0    0.60000    0.22000",
                "2    0.60217   -0.17781",
                "1    0.99998   -0.17564",
                "0   -1.00000   -0.22000",
                "1   -1.00000   -0.18000"
            }
            tool.TypeID = 25
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(False)
            member.IndexAngle = 0.0
            System.IO.File.WriteAllLines(filename, louverRecords)
            check("CTG louver - original arrows still rejected for Forming", Not resolve())
            tool.TypeID = 29
            check("CTG louver - original arrows still rejected for Custom", Not resolve())
            System.IO.File.WriteAllLines(filename, louverRecords.Skip(10).ToArray())
            check("CTG louver - arrow-free outer profile resolves for Custom", resolve())
            tool.TypeID = 25
            check("CTG louver - arrow-free outer profile resolves for Forming", resolve())
            check("CTG louver - four lines and two arcs retained",
                  resolvedShape IsNot Nothing AndAlso
                  resolvedShape.CuttingProfile.Segments.Count() = 6 AndAlso
                  resolvedShape.CuttingProfile.Segments.OfType(Of ToolShapes.LineSegment2D)().Count() = 4 AndAlso
                  resolvedShape.CuttingProfile.Segments.OfType(Of ToolShapes.ArcSegment2D)().Count() = 2)
            tool.TypeID = 29
            station("AutoIndex") = New Newtonsoft.Json.Linq.JValue(True)
            member.IndexAngle = rotation

            ' Exercise malformed tool CTG files through the resolver.
            Dim invalidCases As New Dictionary(Of String, String()) From {
                {"empty file", New String() {}},
                {"no segments", New String() {"0 0 0"}},
                {"open contour", New String() {"0 0 0", "1 1 0", "1 1 1"}},
                {"multiple contours", New String() {"0 0 0", "1 1 0", "1 1 1", "1 0 0",
                                                   "0 2 2", "1 3 2", "1 3 3", "1 2 2"}},
                {"branched contours", New String() {"0 0 0", "1 1 0", "1 1 1", "1 0 0",
                                                   "0 0 0", "1 -1 0", "1 -1 -1", "1 0 0"}},
                {"disconnected fragment", New String() {"0 0 0", "1 1 0", "1 1 1", "1 0 0",
                                                       "0 2 2", "1 3 3"}},
                {"zero length", New String() {"0 0 0", "1 0 0", "1 1 0", "1 1 1", "1 0 0"}},
                {"bad arc radius", New String() {"0 1 0", "3 0 0", "1 0 2", "1 1 0"}},
                {"missing arc endpoint", New String() {"0 1 0", "2 0 0"}},
                {"unknown command", New String() {"0 0 0", "4 1 0", "1 0 0"}},
                {"nonfinite coordinate", New String() {"0 NaN 0", "1 1 0", "1 0 0"}}
            }
            For Each entry As KeyValuePair(Of String, String()) In invalidCases
                System.IO.File.WriteAllLines(filename, entry.Value)
                check("CTG - invalid " & entry.Key & " rejected", Not resolve())
            Next
            tool.Attributes("Filename") = ""
            check("CTG - missing Custom filename rejected", Not resolve())
            tool.TypeID = 25
            check("CTG - missing Forming filename rejected", Not resolve())
            tool.Attributes("Filename") = System.IO.Path.Combine(tempFolder, "missing.ctg")
            check("CTG - nonexistent file rejected", Not resolve())
            check("CTG - invalid candidate never matched", find(rotated) Is Nothing)

        Catch ex As Exception
            check("CTG regression exception: " & ex.Message, False)
        Finally
            AppData.ToolSetupMembers = savedMembers
            AppData.ToolCrib = savedTools
            AppData.StationsTable = savedStations
            Try
                If System.IO.Directory.Exists(tempFolder) Then
                    System.IO.Directory.Delete(tempFolder, True)
                End If
            Catch ex As Exception
                check("CTG - temporary fixture cleanup: " & ex.Message, False)
            End Try
        End Try

        check("CTG - original application data restored",
              Object.ReferenceEquals(AppData.ToolSetupMembers, savedMembers) AndAlso
              Object.ReferenceEquals(AppData.ToolCrib, savedTools) AndAlso
              Object.ReferenceEquals(AppData.StationsTable, savedStations))
        check("CTG - temporary fixture directory removed", Not System.IO.Directory.Exists(tempFolder))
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
