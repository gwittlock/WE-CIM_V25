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

        ' Remember the closest acceptable tolerance match.
        Dim bestToleranceMemberID As Integer = 0
        Dim bestToleranceDifference As Double = Double.MaxValue

        For Each member As ToolSetupMember In AppData.ToolSetupMembers

            If member.ToolSetupID <> toolSetupID Then
                Continue For
            End If

            Dim tool = AppData.ToolCrib.FirstOrDefault(
            Function(t) t.ID = member.ToolID)

            If tool Is Nothing Then Continue For

            '        Debug.WriteLine(
            '"ROUND PUNCH CANDIDATE | MemberID=" & member.ID &
            '" | ToolID=" & tool.ID &
            '" | TypeID=" & tool.TypeID &
            '" | Description=" & tool.Description)

            ' Round punch only
            If tool.TypeID <> 15 Then Continue For

            If tool.ID = 144 Then

                'Debug.WriteLine("TOOL 144 ATTRIBUTES:")

                If tool.Attributes Is Nothing Then
                    Debug.WriteLine("Attributes = Nothing")
                Else
                    For Each attribute In tool.Attributes
                        '        Debug.WriteLine(
                        '"Key=[" & attribute.Key &
                        '"] Value=[" & Convert.ToString(attribute.Value) & "]")
                    Next
                End If

            End If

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

            Dim diameterDifference As Double =
    Math.Abs(circleDiameter - toolDiameter)

            ' Exact matches always take priority.
            If diameterDifference <= diameterTolerance Then
                Return member.ID
            End If

            ' Check the machine's allowable hole tolerance.
            If toolDiameter >= minimumDiameter AndAlso
   toolDiameter <= maximumDiameter Then

                If diameterDifference < bestToleranceDifference Then

                    bestToleranceDifference = diameterDifference
                    bestToleranceMemberID = member.ID

                End If

            End If

        Next

        Return bestToleranceMemberID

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

    Private Shared Function IsClosedStandardShapePath(
    path As ToolShapes.IPath2D,
    tolerance As Double) As Boolean

        If path Is Nothing Then Return False

        If Not IsFinite(tolerance) OrElse
        tolerance <= 0.0 Then Return False

        Dim segments = path.Segments.ToList()

        If segments.Count = 0 Then Return False

        Dim toleranceSquared As Double =
        tolerance * tolerance

        For index As Integer = 0 To segments.Count - 1

            Dim current = segments(index)

            Dim following =
            segments((index + 1) Mod segments.Count)

            If current Is Nothing OrElse
            following Is Nothing Then Return False

            Dim dx As Double =
            CDbl(current.EndPoint.X) -
            CDbl(following.StartPoint.X)

            Dim dy As Double =
            CDbl(current.EndPoint.Y) -
            CDbl(following.StartPoint.Y)

            If Not IsFinite(dx) OrElse
            Not IsFinite(dy) Then Return False

            If dx * dx + dy * dy > toleranceSquared Then
                Return False
            End If

        Next

        Return True

    End Function
    Private Shared Function GetStandardShapeComparisonPath(
    profile As GeoProfile,
    tolerance As Double) As ToolShapes.IPath2D

        If profile Is Nothing Then
            Debug.WriteLine("STD PATH | Profile is Nothing")
            Return Nothing
        End If

        If Not profile.IsClosed Then
            Debug.WriteLine(
            $"STD PATH | Profile={profile.ID} | GeoProfile not closed")
            Return Nothing
        End If

        Dim path = PartGeometryBuilder.ConvertGeoProfileToPath(
        profile, requireClosed:=True)

        If path Is Nothing Then
            Debug.WriteLine(
            $"STD PATH | Profile={profile.ID} | Conversion returned Nothing")
            Return Nothing
        End If

        If Not IsClosedStandardShapePath(path, tolerance) Then
            Debug.WriteLine(
            $"STD PATH | Profile={profile.ID} | Converted path not closed within tolerance")
            Return Nothing
        End If

        Return path

    End Function
    Private Shared Function HasMatchingSegmentStructure(
    partPath As ToolShapes.IPath2D,
    toolPath As ToolShapes.IPath2D,
    tolerance As Double) As Boolean

        If partPath Is Nothing OrElse
        toolPath Is Nothing Then Return False

        If Not IsClosedStandardShapePath(partPath, tolerance) OrElse
        Not IsClosedStandardShapePath(toolPath, tolerance) Then

            Return False

        End If

        Dim p = partPath.Segments.ToList()
        Dim t = toolPath.Segments.ToList()

        If p.Count = 0 OrElse
        p.Count <> t.Count Then Return False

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
    Public Shared Function FindExactStandardPunch(profile As GeoProfile,
                                                  toolSetupID As Integer,
                                                  Optional tolerance As Double = 0.000001) As StandardShapeMatchResult
        Debug.WriteLine($"STD182 | Profile={If(profile Is Nothing, -1, profile.ID)} Setup={toolSetupID} Tolerance={tolerance:G17}")
        If Not IsFinite(tolerance) OrElse tolerance <= 0 Then Return Nothing
        Dim partPath = GetStandardShapeComparisonPath(profile, tolerance)
        If partPath Is Nothing Then
            Debug.WriteLine("STD182 | Part path rejected")
            Return Nothing
        End If
        For Each member As ToolSetupMember In AppData.ToolSetupMembers
            If member.ToolSetupID <> toolSetupID Then Continue For
            Dim trace As Boolean = member.ToolID = 182
            If trace Then Debug.WriteLine($"STD182 | Candidate Member={member.ID} Station={member.StationID} LoadedAngle={member.IndexAngle:G17}")
            Dim station = AppData.StationsTable.Rows.FirstOrDefault(
                Function(s) CInt(s("ID")) = member.StationID)
            If station Is Nothing Then
                If trace Then Debug.WriteLine("STD182 | Station missing")
                Continue For
            End If
            Dim tool As Tool = AppData.ToolCrib.FirstOrDefault(Function(t) t.ID = member.ToolID)
            If Not IsNonRoundStandardTool(tool) Then
                If trace Then Debug.WriteLine("STD182 | Tool missing or not standard")
                Continue For
            End If
            Dim shape As ToolShapes.ToolShape = Nothing
            If Not ToolShapeResolver.TryResolve(member.ID, tool, shape) Then
                If trace Then Debug.WriteLine("STD182 | Resolver failed")
                Continue For
            End If
            If trace Then
                Debug.WriteLine($"STD182 | Resolved AutoIndex={IsAutoIndexStation(member)}")
                TraceStandardPath("PART", partPath)
                TraceStandardPath("TOOL", shape.CuttingProfile)
            End If
            If Not HasMatchingSegmentStructure(partPath, shape.CuttingProfile, tolerance) Then
                If trace Then Debug.WriteLine("STD182 | Segment structure rejected")
                Continue For
            End If
            Dim result = MatchStandardPaths(partPath, shape.CuttingProfile,
                                            IsAutoIndexStation(member), member.IndexAngle, tolerance, trace)
            If trace Then Debug.WriteLine($"STD182 | Geometric match={result IsNot Nothing}")
            If result IsNot Nothing Then
                result.ToolSetupMemberID = member.ID
                Return result
            End If
        Next
        Return Nothing
    End Function

    Private Shared Sub TraceStandardPath(label As String, path As ToolShapes.IPath2D)
        If path Is Nothing Then
            Debug.WriteLine($"STD182 | {label} path missing")
            Return
        End If
        Debug.WriteLine($"STD182 | {label} Closed={path.IsClosed}")
        Dim i As Integer = 0
        For Each seg In path.Segments
            Debug.WriteLine($"STD182 | {label}[{i}] {seg.SegmentType} Start=({seg.StartPoint.X:G9},{seg.StartPoint.Y:G9}) End=({seg.EndPoint.X:G9},{seg.EndPoint.Y:G9}) Length={seg.Length:G17}")
            i += 1
        Next
    End Sub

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
                                               tolerance As Double, Optional trace As Boolean = False) As StandardShapeMatchResult
        Dim p = partPath.Segments.ToList()
        Dim t = toolPath.Segments.ToList()
        If Not IsSingleContinuousPath(p, tolerance) OrElse Not IsSingleContinuousPath(t, tolerance) Then
            If trace Then Debug.WriteLine("STD182 | Continuity rejected")
            Return Nothing
        End If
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
                        If trace Then
                            Dim targetStart = If(reverse, ps.EndPoint, ps.StartPoint)
                            Dim targetEnd = If(reverse, ps.StartPoint, ps.EndPoint)
                            Dim startError As Double = Math.Sqrt((c * ts.StartPoint.X - s * ts.StartPoint.Y + x - targetStart.X) ^ 2 + (s * ts.StartPoint.X + c * ts.StartPoint.Y + y - targetStart.Y) ^ 2)
                            Dim endError As Double = Math.Sqrt((c * ts.EndPoint.X - s * ts.EndPoint.Y + x - targetEnd.X) ^ 2 + (s * ts.EndPoint.X + c * ts.EndPoint.Y + y - targetEnd.Y) ^ 2)
                            Debug.WriteLine($"STD182 | Reject Reverse={reverse} Offset={offset} Segment={i} Angle={angle * 180.0 / Math.PI:G17} StartError={startError:G17} EndError={endError:G17}")
                        End If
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
