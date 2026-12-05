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
    ' Single-hit tolerance fallback for sharp-corner squares only.
    ' Call only after the existing standard exact-match pass finds no match.
    Public Shared Function FindToleranceSquarePunch(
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

        ' Use Double subtraction rather than the Single-coordinate Length property.
        Dim sideLengths As New List(Of Double)
        Dim centerX As Double = 0.0
        Dim centerY As Double = 0.0

        For Each segment In segments
            Dim dx As Double = CDbl(segment.EndPoint.X) - CDbl(segment.StartPoint.X)
            Dim dy As Double = CDbl(segment.EndPoint.Y) - CDbl(segment.StartPoint.Y)
            Dim sideLength As Double = Math.Sqrt(dx * dx + dy * dy)
            If Not IsFinite(sideLength) OrElse sideLength <= numericalTolerance Then Return Nothing
            sideLengths.Add(sideLength)
            centerX += CDbl(segment.StartPoint.X)
            centerY += CDbl(segment.StartPoint.Y)
        Next

        If sideLengths.Max() - sideLengths.Min() > numericalTolerance Then Return Nothing

        Dim nominalSize As Double = sideLengths.Average()
        centerX /= 4.0
        centerY /= 4.0

        ' Validate the actual geometry against a nominal, unrounded square.
        ' Four equal sides alone would also allow a diamond/rhombus.
        Dim nominalShape As New ToolShapes.SquareToolShape(nominalSize, 0.0)
        Dim nominalPath = nominalShape.CuttingProfile
        Dim indexedMatch = MatchStandardPaths(
            partPath, nominalPath, True, 0.0, numericalTolerance)
        If indexedMatch Is Nothing Then Return Nothing

        Dim bestOversize As StandardShapeMatchResult = Nothing
        Dim bestUndersize As StandardShapeMatchResult = Nothing
        Dim bestOversizeDifference As Double = Double.MaxValue
        Dim bestUndersizeDifference As Double = Double.MaxValue

        For Each member As ToolSetupMember In AppData.ToolSetupMembers

            If member.ToolSetupID <> toolSetupID Then Continue For

            Dim station = AppData.StationsTable.Rows.FirstOrDefault(
                Function(s) CInt(s("ID")) = member.StationID)
            If station Is Nothing Then Continue For

            Dim tool As Tool = AppData.ToolCrib.FirstOrDefault(
                Function(t) t.ID = member.ToolID)
            If tool Is Nothing OrElse tool.TypeID <> 16 Then Continue For

            Dim shape As ToolShapes.ToolShape = Nothing
            If Not ToolShapeResolver.TryResolve(member.ID, tool, shape) Then Continue For
            If Not TypeOf shape Is ToolShapes.SquareToolShape Then Continue For

            Dim toolSegments = shape.CuttingProfile.Segments.ToList()
            If toolSegments.Count <> 4 OrElse
               Not toolSegments.All(Function(segment) TypeOf segment Is ToolShapes.LineSegment2D) Then Continue For
            If Not IsSingleContinuousPath(toolSegments, numericalTolerance) Then Continue For

            ' Read the original tool width, not the Single-precision bounding box.
            If tool.Attributes Is Nothing Then Continue For
            Dim widthKey As String = tool.Attributes.Keys.FirstOrDefault(
                Function(k) String.Equals(k, "Width", StringComparison.OrdinalIgnoreCase))
            If widthKey Is Nothing Then Continue For

            Dim toolSize As Double
            Try
                toolSize = Convert.ToDouble(tool.Attributes(widthKey),
                                            Globalization.CultureInfo.InvariantCulture)
            Catch
                Continue For
            End Try
            If Not IsFinite(toolSize) OrElse toolSize <= 0.0 Then Continue For

            ' Manufacturing tolerance applies to the full hole dimension,
            ' not to the position of each individual edge.
            ' Check every measured side; do not expand the configured limits.
            If sideLengths.Any(Function(size) toolSize < size - minusTolerance OrElse
                                              toolSize > size + plusTolerance) Then Continue For

            Dim difference As Double = Math.Abs(toolSize - nominalSize)

            Dim orientation As StandardShapeMatchResult = indexedMatch
            If Not IsAutoIndexStation(member) Then
                orientation = MatchStandardPaths(
                    partPath, nominalPath, False, member.IndexAngle, numericalTolerance)
                If orientation Is Nothing Then Continue For
            End If

            ' The tool is centered on the original hole, not aligned to one corner.
            Dim result As New StandardShapeMatchResult With {
                .ToolSetupMemberID = member.ID,
                .X = centerX,
                .Y = centerY,
                .Angle = orientation.Angle
            }

            If toolSize >= nominalSize Then
                If difference < bestOversizeDifference Then
                    bestOversizeDifference = difference
                    bestOversize = result
                End If
            Else
                If difference < bestUndersizeDifference Then
                    bestUndersizeDifference = difference
                    bestUndersize = result
                End If
            End If

        Next

        If bestOversize IsNot Nothing Then Return bestOversize
        Return bestUndersize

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
            If Not PointsMatch(s.EndPoint.X, s.EndPoint.Y, nextSegment.StartPoint, tolerance) Then Return False
        Next
        Return True
    End Function

    Private Shared Function PointsMatch(x As Double, y As Double, p As PointF,
                                        tolerance As Double) As Boolean
        Return (x - CDbl(p.X)) ^ 2 + (y - CDbl(p.Y)) ^ 2 <= tolerance ^ 2
    End Function

    Private Shared Function TransformedPointMatches(source As PointF, target As PointF,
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
            Dim dx As Double = CDbl(t(i).EndPoint.X) - t(i).StartPoint.X
            Dim dy As Double = CDbl(t(i).EndPoint.Y) - t(i).StartPoint.Y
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
                Dim bs As PointF = If(reverse, b.EndPoint, b.StartPoint)
                Dim be As PointF = If(reverse, b.StartPoint, b.EndPoint)
                Dim angle As Double = loadedAngle * Math.PI / 180.0
                If autoIndex Then
                    angle = Math.Atan2(CDbl(be.Y) - bs.Y, CDbl(be.X) - bs.X) -
                            Math.Atan2(CDbl(a.EndPoint.Y) - a.StartPoint.Y,
                                       CDbl(a.EndPoint.X) - a.StartPoint.X)
                End If
                Dim c As Double = Math.Cos(angle)
                Dim s As Double = Math.Sin(angle)
                Dim x As Double = bs.X - (c * a.StartPoint.X - s * a.StartPoint.Y)
                Dim y As Double = bs.Y - (s * a.StartPoint.X + c * a.StartPoint.Y)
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
        If Not TransformedPointMatches(t.StartPoint, If(reverse, p.EndPoint, p.StartPoint), c, s, x, y, tolerance) Then Return False
        If Not TransformedPointMatches(t.EndPoint, If(reverse, p.StartPoint, p.EndPoint), c, s, x, y, tolerance) Then Return False
        If TypeOf t Is ToolShapes.LineSegment2D Then
            Return TypeOf p Is ToolShapes.LineSegment2D
        End If
        Dim ta = TryCast(t, ToolShapes.ArcSegment2D)
        Dim pa = TryCast(p, ToolShapes.ArcSegment2D)
        If ta Is Nothing OrElse pa Is Nothing Then Return False
        If ta.IsClockwise <> (pa.IsClockwise Xor reverse) Then Return False
        If Math.Abs(ta.Radius - pa.Radius) > tolerance Then Return False
        If Not TransformedPointMatches(ta.Center, pa.Center, c, s, x, y, tolerance) Then Return False
        Dim tw = ToolShapes.Geometry2D.GetDirectedArcSweep(ta.StartAngle, ta.EndAngle, ta.IsClockwise)
        Dim pw = ToolShapes.Geometry2D.GetDirectedArcSweep(pa.StartAngle, pa.EndAngle, pa.IsClockwise)
        If Not IsFinite(tw) OrElse Not IsFinite(pw) Then Return False
        Return Math.Abs(tw - pw) * Math.Max(ta.Radius, pa.Radius) <= tolerance
    End Function
End Class
