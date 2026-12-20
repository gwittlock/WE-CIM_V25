Option Explicit On
Option Strict On
Option Infer On

Imports System.Linq
Imports System.Collections.Generic
Imports FabV25_WIN8.ToolShapes

Public Module modEdit

    '========================================================
    ' PART GEOMETRY MOVE
    '========================================================

    Public Function MovePartGeometry(
        geometry As IEnumerable(Of GeoEntity),
        profiles As IEnumerable(Of GeoProfile),
        selection As IEnumerable(Of isSelectable),
        deltaX As Double,
        deltaY As Double,
        connectionTolerance As Double
        ) As Boolean

        If geometry Is Nothing OrElse
           selection Is Nothing Then Return False

        If Not IsFinite(deltaX) OrElse
           Not IsFinite(deltaY) Then Return False

        If deltaX = 0.0 AndAlso
           deltaY = 0.0 Then Return False

        If Not IsFinite(connectionTolerance) OrElse
           connectionTolerance < 0.0 Then Return False

        '----------------------------------------------------
        ' Collect all available geometry and profiles.
        '----------------------------------------------------

        Dim allEntities As New HashSet(Of GeoEntity)

        Dim allProfiles As New HashSet(Of GeoProfile)

        For Each entity As GeoEntity In geometry

            If entity IsNot Nothing Then
                allEntities.Add(entity)
            End If

        Next

        If profiles IsNot Nothing Then

            For Each profile As GeoProfile In profiles

                If profile Is Nothing Then Continue For

                allProfiles.Add(profile)

                If profile.Entities Is Nothing Then
                    Continue For
                End If

                For Each entity As GeoEntity In profile.Entities

                    If entity IsNot Nothing Then
                        allEntities.Add(entity)
                    End If

                Next

            Next

        End If

        '----------------------------------------------------
        ' Collect and expand selected geometry.
        '----------------------------------------------------

        Dim selectedEntities As HashSet(Of GeoEntity) =
            CollectSelectedPartGeometry(selection)

        selectedEntities.IntersectWith(allEntities)

        If selectedEntities.Count = 0 Then Return False

        '----------------------------------------------------
        ' Build the complete translation plan.
        '
        ' Each entity owns a set of point references that
        ' are permitted to move.
        '----------------------------------------------------

        Dim movePlan As New Dictionary(
            Of GeoEntity, HashSet(Of GeoPoint))

        For Each entity As GeoEntity In selectedEntities

            If Not HasValidGeometryPoints(entity) Then
                Return False
            End If

            For Each point As GeoPoint In GetGeometryPoints(entity)

                AddPointToMovePlan(
                    movePlan,
                    entity,
                    point)

            Next

        Next

        '----------------------------------------------------
        ' Extend connected, unselected lines.
        '
        ' Only existing profile junctions participate.
        ' Unselected arcs and circles are not adjusted.
        '----------------------------------------------------

        For Each profile As GeoProfile In allProfiles

            Dim connectedLines =
                CollectConnectedLineEndPoints(
                    profile,
                    selectedEntities,
                    connectionTolerance)

            For Each entry In connectedLines

                For Each point As GeoPoint In entry.Value

                    AddPointToMovePlan(
                        movePlan,
                        entry.Key,
                        point)

                Next

            Next

        Next

        If movePlan.Count = 0 Then Return False

        '----------------------------------------------------
        ' Collect unique points requiring translation.
        '----------------------------------------------------

        Dim translationPoints As New HashSet(Of GeoPoint)

        For Each entry In movePlan

            If Not HasValidGeometryPoints(entry.Key) Then
                Return False
            End If

            translationPoints.UnionWith(entry.Value)

        Next

        '----------------------------------------------------
        ' Validate the destination coordinates BEFORE
        ' modifying any geometry.
        '----------------------------------------------------

        For Each point As GeoPoint In translationPoints

            If Not IsFinite(point.X + deltaX) OrElse
               Not IsFinite(point.Y + deltaY) Then

                Return False

            End If

        Next

        '----------------------------------------------------
        ' Identify profiles affected by the transformation.
        '----------------------------------------------------

        Dim affectedProfiles As New HashSet(Of GeoProfile)

        For Each profile As GeoProfile In allProfiles

            If profile.Entities Is Nothing Then
                Continue For
            End If

            For Each entity As GeoEntity In profile.Entities

                If entity IsNot Nothing AndAlso
                   movePlan.ContainsKey(entity) Then

                    affectedProfiles.Add(profile)

                    Exit For

                End If

            Next

        Next

        '----------------------------------------------------
        ' Separate shared points where necessary.
        '
        ' Protect unselected arcs, circles, standalone
        ' points and unrelated lines.
        '----------------------------------------------------

        Dim pointsToTranslate As HashSet(Of GeoPoint) =
            PrepareSharedPoints(
                allEntities,
                movePlan,
                translationPoints)

        '----------------------------------------------------
        ' Apply the transformation.
        '
        ' Every unique point is translated exactly once.
        '----------------------------------------------------

        For Each point As GeoPoint In pointsToTranslate

            TranslatePoint(
                point,
                deltaX,
                deltaY)

        Next

        '----------------------------------------------------
        ' Update affected profiles in place.
        '----------------------------------------------------

        For Each profile As GeoProfile In affectedProfiles

            UpdateProfileGeometry(
                profile,
                connectionTolerance)

        Next

        Return True

    End Function


    '========================================================
    ' SELECTION COLLECTION
    '========================================================

    Private Function CollectSelectedPartGeometry(
        selection As IEnumerable(Of isSelectable)
        ) As HashSet(Of GeoEntity)

        Dim entities As New HashSet(Of GeoEntity)

        If selection Is Nothing Then Return entities

        For Each item As isSelectable In selection

            If TypeOf item Is GeoEntity Then

                entities.Add(
                    DirectCast(item, GeoEntity))

            ElseIf TypeOf item Is GeoProfile Then

                Dim profile As GeoProfile =
                    DirectCast(item, GeoProfile)

                If profile.Entities Is Nothing Then
                    Continue For
                End If

                For Each entity As GeoEntity In profile.Entities

                    If entity IsNot Nothing Then
                        entities.Add(entity)
                    End If

                Next

            End If

        Next

        Return entities

    End Function


    '========================================================
    ' GEOMETRY POINT COLLECTION
    '========================================================

    Private Function GetGeometryPoints(
        entity As GeoEntity
        ) As List(Of GeoPoint)

        Dim points As New List(Of GeoPoint)

        If entity Is Nothing Then Return points

        If TypeOf entity Is GeoPoint Then

            points.Add(
                DirectCast(entity, GeoPoint))

        ElseIf TypeOf entity Is GeoLine Then

            Dim line As GeoLine =
                DirectCast(entity, GeoLine)

            points.Add(line.StartPoint)
            points.Add(line.EndPoint)

        ElseIf TypeOf entity Is GeoArc Then

            Dim arc As GeoArc =
                DirectCast(entity, GeoArc)

            points.Add(arc.StartPoint)
            points.Add(arc.EndPoint)
            points.Add(arc.Center)

        ElseIf TypeOf entity Is GeoCircle Then

            Dim circle As GeoCircle =
                DirectCast(entity, GeoCircle)

            points.Add(circle.Center)

        End If

        points.RemoveAll(Function(p) p Is Nothing)

        Return points

    End Function


    '========================================================
    ' GEOMETRY VALIDATION
    '========================================================

    Private Function IsFinite(
        value As Double
        ) As Boolean

        Return Not Double.IsNaN(value) AndAlso
               Not Double.IsInfinity(value)

    End Function


    Private Function IsValidGeometryPoint(
        point As GeoPoint
        ) As Boolean

        Return point IsNot Nothing AndAlso
               IsFinite(point.X) AndAlso
               IsFinite(point.Y)

    End Function


    Private Function HasValidGeometryPoints(
        entity As GeoEntity
        ) As Boolean

        If TypeOf entity Is GeoPoint Then

            Return IsValidGeometryPoint(
                DirectCast(entity, GeoPoint))

        ElseIf TypeOf entity Is GeoLine Then

            Dim line As GeoLine =
                DirectCast(entity, GeoLine)

            Return IsValidGeometryPoint(line.StartPoint) AndAlso
                   IsValidGeometryPoint(line.EndPoint)

        ElseIf TypeOf entity Is GeoArc Then

            Dim arc As GeoArc =
                DirectCast(entity, GeoArc)

            Return IsValidGeometryPoint(arc.StartPoint) AndAlso
                   IsValidGeometryPoint(arc.EndPoint) AndAlso
                   IsValidGeometryPoint(arc.Center)

        ElseIf TypeOf entity Is GeoCircle Then

            Dim circle As GeoCircle =
                DirectCast(entity, GeoCircle)

            Return IsValidGeometryPoint(circle.Center)

        End If

        Return False

    End Function


    '========================================================
    ' TRANSLATION PLAN
    '========================================================

    Private Sub AddPointToMovePlan(
        movePlan As Dictionary(
            Of GeoEntity, HashSet(Of GeoPoint)),
        entity As GeoEntity,
        point As GeoPoint)

        If entity Is Nothing OrElse
           point Is Nothing Then Return

        Dim points As HashSet(Of GeoPoint) = Nothing

        If Not movePlan.TryGetValue(entity, points) Then

            points = New HashSet(Of GeoPoint)

            movePlan.Add(entity, points)

        End If

        points.Add(point)

    End Sub


    Private Function IsPointScheduledToMove(
        movePlan As Dictionary(
            Of GeoEntity, HashSet(Of GeoPoint)),
        entity As GeoEntity,
        point As GeoPoint
        ) As Boolean

        Dim points As HashSet(Of GeoPoint) = Nothing

        If Not movePlan.TryGetValue(entity, points) Then

            Return False

        End If

        Return points.Contains(point)

    End Function


    '========================================================
    ' POINT TRANSLATION
    '========================================================

    Private Sub TranslatePoint(
        point As GeoPoint,
        deltaX As Double,
        deltaY As Double)

        If point Is Nothing Then Return

        point.X += deltaX
        point.Y += deltaY

    End Sub


    '========================================================
    ' POINT COPYING
    '========================================================

    Private Function CloneGeometryPoint(
        source As GeoPoint
        ) As GeoPoint

        If source Is Nothing Then Return Nothing

        Return New GeoPoint With {
            .X = source.X,
            .Y = source.Y,
            .Association = source.Association
        }

    End Function


    '========================================================
    ' REPLACE GEOMETRY POINT REFERENCES
    '========================================================

    Private Sub ReplaceGeometryPoint(
        entity As GeoEntity,
        originalPoint As GeoPoint,
        replacementPoint As GeoPoint)

        If entity Is Nothing OrElse
           originalPoint Is Nothing OrElse
           replacementPoint Is Nothing Then Return

        If TypeOf entity Is GeoLine Then

            Dim line As GeoLine =
                DirectCast(entity, GeoLine)

            If line.StartPoint Is originalPoint Then
                line.StartPoint = replacementPoint
            End If

            If line.EndPoint Is originalPoint Then
                line.EndPoint = replacementPoint
            End If

        ElseIf TypeOf entity Is GeoArc Then

            Dim arc As GeoArc =
                DirectCast(entity, GeoArc)

            If arc.StartPoint Is originalPoint Then
                arc.StartPoint = replacementPoint
            End If

            If arc.EndPoint Is originalPoint Then
                arc.EndPoint = replacementPoint
            End If

            If arc.Center Is originalPoint Then
                arc.Center = replacementPoint
            End If

        ElseIf TypeOf entity Is GeoCircle Then

            Dim circle As GeoCircle =
                DirectCast(entity, GeoCircle)

            If circle.Center Is originalPoint Then
                circle.Center = replacementPoint
            End If

        End If

    End Sub


    '========================================================
    ' ENDPOINT CONNECTIVITY
    '========================================================

    Private Function AreEndpointsCoincident(
        pointA As GeoPoint,
        pointB As GeoPoint,
        tolerance As Double
        ) As Boolean

        If Not IsValidGeometryPoint(pointA) OrElse
           Not IsValidGeometryPoint(pointB) Then

            Return False

        End If

        If pointA Is pointB Then Return True

        Dim dx As Double = Math.Abs(pointA.X - pointB.X)
        Dim dy As Double = Math.Abs(pointA.Y - pointB.Y)

        If dx > tolerance OrElse
           dy > tolerance Then Return False

        If tolerance = 0.0 Then

            Return dx = 0.0 AndAlso dy = 0.0

        End If

        'Normalize before squaring to avoid overflow.

        dx /= tolerance
        dy /= tolerance

        Return (dx * dx + dy * dy) <= 1.0

    End Function


    '========================================================
    ' COLLECT EXISTING PROFILE JUNCTIONS
    '========================================================

    Private Function GetConnectedProfileJunctions(
        profile As GeoProfile,
        tolerance As Double
        ) As List(Of (
            PreviousSegment As GeoProfileSegment,
            NextSegment As GeoProfileSegment))

        Dim junctions As New List(Of (
            PreviousSegment As GeoProfileSegment,
            NextSegment As GeoProfileSegment))

        If profile Is Nothing OrElse
           profile.Segments Is Nothing OrElse
           profile.Segments.Count < 2 Then

            Return junctions

        End If

        Dim count As Integer =
            profile.Segments.Count

        For i As Integer = 0 To count - 1

            Dim nextIndex As Integer =
                (i + 1) Mod count

            Dim previousSegment As GeoProfileSegment =
                profile.Segments(i)

            Dim nextSegment As GeoProfileSegment =
                profile.Segments(nextIndex)

            If previousSegment Is Nothing OrElse
               nextSegment Is Nothing OrElse
               previousSegment.Entity Is Nothing OrElse
               nextSegment.Entity Is Nothing Then

                Continue For

            End If

            If Not TypeOf previousSegment.Entity Is GeoLine AndAlso
               Not TypeOf previousSegment.Entity Is GeoArc Then

                Continue For

            End If

            If Not TypeOf nextSegment.Entity Is GeoLine AndAlso
               Not TypeOf nextSegment.Entity Is GeoArc Then

                Continue For

            End If

            Dim endPoint As GeoPoint =
                PartGeometryBuilder.GetSegmentEndPoint(
                    previousSegment)

            Dim startPoint As GeoPoint =
                PartGeometryBuilder.GetSegmentStartPoint(
                    nextSegment)

            If AreEndpointsCoincident(
                endPoint,
                startPoint,
                tolerance) Then

                junctions.Add(
                    (previousSegment, nextSegment))

            End If

        Next

        Return junctions

    End Function


    '========================================================
    ' COLLECT CONNECTED, UNSELECTED LINE ENDPOINTS
    '========================================================

    Private Function CollectConnectedLineEndPoints(
        profile As GeoProfile,
        selectedEntities As HashSet(Of GeoEntity),
        tolerance As Double
        ) As Dictionary(Of GeoLine, HashSet(Of GeoPoint))

        Dim result As New Dictionary(
            Of GeoLine, HashSet(Of GeoPoint))

        For Each junction In GetConnectedProfileJunctions(
            profile,
            tolerance)

            Dim previousEntity As GeoEntity =
                junction.PreviousSegment.Entity

            Dim nextEntity As GeoEntity =
                junction.NextSegment.Entity

            Dim previousSelected As Boolean =
                selectedEntities.Contains(previousEntity)

            Dim nextSelected As Boolean =
                selectedEntities.Contains(nextEntity)

            Dim line As GeoLine = Nothing
            Dim point As GeoPoint = Nothing

            If previousSelected AndAlso Not nextSelected Then

                line = TryCast(nextEntity, GeoLine)

                If line IsNot Nothing Then

                    point =
                        PartGeometryBuilder.GetSegmentStartPoint(
                            junction.NextSegment)

                End If

            ElseIf nextSelected AndAlso Not previousSelected Then

                line = TryCast(previousEntity, GeoLine)

                If line IsNot Nothing Then

                    point =
                        PartGeometryBuilder.GetSegmentEndPoint(
                            junction.PreviousSegment)

                End If

            End If

            If line Is Nothing OrElse
               point Is Nothing Then Continue For

            Dim points As HashSet(Of GeoPoint) = Nothing

            If Not result.TryGetValue(line, points) Then

                points = New HashSet(Of GeoPoint)

                result.Add(line, points)

            End If

            points.Add(point)

        Next

        Return result

    End Function


    '========================================================
    ' BUILD POINT REFERENCE LOOKUP
    '========================================================

    Private Function BuildPointReferenceLookup(
        entities As IEnumerable(Of GeoEntity)
        ) As Dictionary(Of GeoPoint, HashSet(Of GeoEntity))

        Dim lookup As New Dictionary(
            Of GeoPoint, HashSet(Of GeoEntity))

        For Each entity As GeoEntity In entities

            For Each point As GeoPoint In GetGeometryPoints(entity)

                Dim references As HashSet(Of GeoEntity) = Nothing

                If Not lookup.TryGetValue(
                    point, references) Then

                    references = New HashSet(Of GeoEntity)

                    lookup.Add(point, references)

                End If

                references.Add(entity)

            Next

        Next

        Return lookup

    End Function


    '========================================================
    ' PREPARE SHARED POINTS
    '
    ' Preserve references that are moving together.
    ' Separate references that must remain stationary.
    '========================================================

    Private Function PrepareSharedPoints(
        allEntities As HashSet(Of GeoEntity),
        movePlan As Dictionary(
            Of GeoEntity, HashSet(Of GeoPoint)),
        translationPoints As HashSet(Of GeoPoint)
        ) As HashSet(Of GeoPoint)

        Dim result As New HashSet(Of GeoPoint)

        Dim referenceLookup =
            BuildPointReferenceLookup(allEntities)

        For Each point As GeoPoint In translationPoints

            Dim references As HashSet(Of GeoEntity) = Nothing

            If Not referenceLookup.TryGetValue(
                point, references) Then

                result.Add(point)

                Continue For

            End If

            Dim movingReferences As New List(Of GeoEntity)

            Dim stationaryReferences As New List(Of GeoEntity)

            For Each entity As GeoEntity In references

                If IsPointScheduledToMove(
                    movePlan,
                    entity,
                    point) Then

                    movingReferences.Add(entity)

                Else

                    stationaryReferences.Add(entity)

                End If

            Next

            '------------------------------------------------
            ' All references are moving.
            ' Preserve the original point.
            '------------------------------------------------

            If stationaryReferences.Count = 0 Then

                result.Add(point)

                Continue For

            End If

            '------------------------------------------------
            ' An independently existing, unselected point
            ' must retain its identity and position.
            '
            ' Clone the point for the moving geometry.
            '------------------------------------------------

            Dim preserveStationaryPoint As Boolean = False

            For Each entity As GeoEntity In stationaryReferences

                If entity Is point Then

                    preserveStationaryPoint = True

                    Exit For

                End If

            Next

            If preserveStationaryPoint Then

                Dim movingPoint As GeoPoint =
                    CloneGeometryPoint(point)

                For Each entity As GeoEntity In movingReferences

                    ReplaceGeometryPoint(
                        entity,
                        point,
                        movingPoint)

                Next

                result.Add(movingPoint)

            Else

                '--------------------------------------------
                ' V24-style endpoint disassociation.
                '
                ' Give stationary geometry an independent
                ' point at its original coordinates.
                '--------------------------------------------

                Dim stationaryPoint As GeoPoint =
                    CloneGeometryPoint(point)

                For Each entity As GeoEntity In stationaryReferences

                    ReplaceGeometryPoint(
                        entity,
                        point,
                        stationaryPoint)

                Next

                result.Add(point)

            End If

        Next

        Return result

    End Function


    '========================================================
    ' VALIDATE EXISTING PROFILE CLOSURE
    '========================================================

    Private Function IsProfileGeometricallyClosed(
        profile As GeoProfile,
        tolerance As Double
        ) As Boolean

        If profile Is Nothing OrElse
           profile.Entities Is Nothing OrElse
           profile.Segments Is Nothing OrElse
           profile.Segments.Count = 0 Then

            Return False

        End If

        If profile.Entities.Count <>
           profile.Segments.Count Then Return False

        '----------------------------------------------------
        ' Verify segment membership.
        '----------------------------------------------------

        Dim remaining As New HashSet(Of GeoEntity)(
            profile.Entities)

        If remaining.Count <>
           profile.Entities.Count Then Return False

        For Each segment As GeoProfileSegment In profile.Segments

            If segment Is Nothing OrElse
               segment.Entity Is Nothing Then Return False

            If Not remaining.Remove(segment.Entity) Then
                Return False
            End If

        Next

        If remaining.Count <> 0 Then Return False

        '----------------------------------------------------
        ' Standalone circle profile.
        '----------------------------------------------------

        If profile.Segments.Count = 1 Then

            Dim circle As GeoCircle =
                TryCast(profile.Segments(0).Entity, GeoCircle)

            If circle IsNot Nothing Then

                Return IsValidGeometryPoint(circle.Center) AndAlso
                       IsFinite(circle.Radius) AndAlso
                       circle.Radius > 0.0

            End If

            Dim arc As GeoArc =
                TryCast(profile.Segments(0).Entity, GeoArc)

            If arc Is Nothing Then Return False

            If Not HasValidGeometryPoints(arc) Then
                Return False
            End If

            If Not IsFinite(arc.Radius) OrElse
               arc.Radius <= 0.0 Then Return False

            Return AreEndpointsCoincident(
                       arc.StartPoint,
                       arc.EndPoint,
                       tolerance) AndAlso
                   Math.Abs(arc.SweepAngle - 360.0) <= 0.000001

        End If

        '----------------------------------------------------
        ' Check every segment junction, including the
        ' closing junction from the last to first segment.
        '----------------------------------------------------

        Dim firstPoint As GeoPoint = Nothing
        Dim previousEndPoint As GeoPoint = Nothing

        For Each segment As GeoProfileSegment In profile.Segments

            If Not TypeOf segment.Entity Is GeoLine AndAlso
               Not TypeOf segment.Entity Is GeoArc Then

                Return False

            End If

            If Not HasValidGeometryPoints(segment.Entity) Then
                Return False
            End If

            Dim startPoint As GeoPoint =
                PartGeometryBuilder.GetSegmentStartPoint(segment)

            Dim endPoint As GeoPoint =
                PartGeometryBuilder.GetSegmentEndPoint(segment)

            If Not IsValidGeometryPoint(startPoint) OrElse
               Not IsValidGeometryPoint(endPoint) Then

                Return False

            End If

            If firstPoint Is Nothing Then

                firstPoint = startPoint

            Else

                If Not AreEndpointsCoincident(
                    previousEndPoint,
                    startPoint,
                    tolerance) Then

                    Return False

                End If

            End If

            previousEndPoint = endPoint

        Next

        Return AreEndpointsCoincident(
            previousEndPoint,
            firstPoint,
            tolerance)

    End Function


    '========================================================
    ' UPDATE EXISTING PROFILE GEOMETRY
    '========================================================

    Private Sub UpdateProfileGeometry(
        profile As GeoProfile,
        tolerance As Double)

        If profile Is Nothing Then Return

        profile.IsClosed =
            IsProfileGeometricallyClosed(
                profile,
                tolerance)

        If profile.IsClosed Then

            profile.SignedArea =
                PartGeometryBuilder.CalculateGeoProfileSignedArea(
                    profile)

        Else

            profile.SignedArea = 0.0

        End If

    End Sub

    Public Sub TestPartGeometryMove()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Const tolerance As Double = 0.000001R

        Dim check As Action(Of String, Boolean) =
            Sub(label As String, success As Boolean)

                If success Then

                    passed += 1
                    Debug.WriteLine("PASS | " & label)

                Else

                    failed += 1
                    Debug.WriteLine("FAIL | " & label)

                End If

            End Sub

        Dim near As Func(Of Double, Double, Boolean) =
            Function(a, b) Math.Abs(a - b) <= tolerance

        Debug.WriteLine("===== PARTGE O MOVE TEST =====".Replace("GE O", "GEO"))

        '====================================================
        ' TEST 1 - Standalone point.
        '====================================================

        Dim pt As New GeoPoint With {
            .X = 2.0,
            .Y = 3.0
        }

        Dim pointID As Integer = pt.ID

        Dim moved As Boolean =
            MovePartGeometry(
                New GeoEntity() {pt},
                Nothing,
                New isSelectable() {pt},
                5.0,
                -2.0,
                tolerance)

        check("Standalone point move", moved)

        check("Standalone point coordinates",
              near(pt.X, 7.0) AndAlso
              near(pt.Y, 1.0))

        check("Standalone point ID preserved",
              pt.ID = pointID)


        '====================================================
        ' TEST 2 - Independent line.
        '====================================================

        Dim ln As New GeoLine With {
            .StartPoint = New GeoPoint With {
                .X = 1.0, .Y = 2.0},
            .EndPoint = New GeoPoint With {
                .X = 4.0, .Y = 6.0}
        }

        Dim lineID As Integer = ln.ID
        Dim originalLength As Double = ln.Length
        Dim originalAngle As Double = ln.Angle

        moved =
            MovePartGeometry(
                New GeoEntity() {ln},
                Nothing,
                New isSelectable() {ln},
                3.0,
                4.0,
                tolerance)

        check("Independent line move", moved)

        check("Line start point",
              near(ln.StartPoint.X, 4.0) AndAlso
              near(ln.StartPoint.Y, 6.0))

        check("Line end point",
              near(ln.EndPoint.X, 7.0) AndAlso
              near(ln.EndPoint.Y, 10.0))

        check("Line length preserved",
              near(ln.Length, originalLength))

        check("Line angle preserved",
              near(ln.Angle, originalAngle))

        check("Line ID preserved",
              ln.ID = lineID)


        '====================================================
        ' TEST 3 - Circle.
        '====================================================

        Dim circle As New GeoCircle With {
            .Center = New GeoPoint With {
                .X = 5.0, .Y = 5.0},
            .Radius = 2.0,
            .IsClockwise = True
        }

        Dim circleID As Integer = circle.ID

        moved =
            MovePartGeometry(
                New GeoEntity() {circle},
                Nothing,
                New isSelectable() {circle},
                -2.0,
                3.0,
                tolerance)

        check("Circle move", moved)

        check("Circle center",
              near(circle.Center.X, 3.0) AndAlso
              near(circle.Center.Y, 8.0))

        check("Circle radius preserved",
              near(circle.Radius, 2.0))

        check("Circle direction preserved",
              circle.IsClockwise)

        check("Circle ID preserved",
              circle.ID = circleID)


        '====================================================
        ' TEST 4 - Arc.
        '====================================================

        Dim arc As New GeoArc With {
            .Center = New GeoPoint With {
                .X = 0.0, .Y = 0.0},
            .StartPoint = New GeoPoint With {
                .X = 2.0, .Y = 0.0},
            .EndPoint = New GeoPoint With {
                .X = 0.0, .Y = 2.0},
            .Radius = 2.0,
            .StartAngle = 0.0,
            .EndAngle = 90.0,
            .IsClockwise = False
        }

        Dim arcID As Integer = arc.ID
        Dim arcLength As Double = arc.ArcLength

        moved =
            MovePartGeometry(
                New GeoEntity() {arc},
                Nothing,
                New isSelectable() {arc},
                10.0,
                20.0,
                tolerance)

        check("Arc move", moved)

        check("Arc center",
              near(arc.Center.X, 10.0) AndAlso
              near(arc.Center.Y, 20.0))

        check("Arc start point",
              near(arc.StartPoint.X, 12.0) AndAlso
              near(arc.StartPoint.Y, 20.0))

        check("Arc end point",
              near(arc.EndPoint.X, 10.0) AndAlso
              near(arc.EndPoint.Y, 22.0))

        check("Arc radius preserved",
              near(arc.Radius, 2.0))

        check("Arc angles preserved",
              near(arc.StartAngle, 0.0) AndAlso
              near(arc.EndAngle, 90.0))

        check("Arc direction preserved",
              Not arc.IsClockwise)

        check("Arc length preserved",
              near(arc.ArcLength, arcLength))

        check("Arc ID preserved",
              arc.ID = arcID)


        '====================================================
        ' TEST 5 - Associated rectangular profile.
        '====================================================

        Dim p1 As New GeoPoint With {.X = 0, .Y = 0}
        Dim p2 As New GeoPoint With {.X = 4, .Y = 0}
        Dim p3 As New GeoPoint With {.X = 4, .Y = 2}
        Dim p4 As New GeoPoint With {.X = 0, .Y = 2}

        Dim bottomLine As New GeoLine With {
            .StartPoint = p1,
            .EndPoint = p2
        }

        Dim rightLine As New GeoLine With {
            .StartPoint = p2,
            .EndPoint = p3
        }

        Dim topLine As New GeoLine With {
            .StartPoint = p4,
            .EndPoint = p3
        }

        'Deliberately use a separate but coincident point.

        Dim leftLine As New GeoLine With {
            .StartPoint = New GeoPoint With {
                .X = 0, .Y = 2},
            .EndPoint = p1
        }

        Dim profile As New GeoProfile With {
            .ID = 100,
            .IsClosed = True,
            .SignedArea = 8.0
        }

        profile.Entities.AddRange(
            New GeoEntity() {
                bottomLine,
                rightLine,
                topLine,
                leftLine
            })

        profile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = bottomLine})

        profile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = rightLine})

        profile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = topLine,
                .Reversed = True})

        profile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = leftLine})

        'An unrelated line shares one of the top endpoints.

        Dim unrelatedLine As New GeoLine With {
            .StartPoint = p3,
            .EndPoint = New GeoPoint With {
                .X = 8, .Y = 2}
        }

        Dim rectangleGeometry As New List(Of GeoEntity)(
            profile.Entities)

        rectangleGeometry.Add(unrelatedLine)

        'Move only the top horizontal line upward.

        moved =
            MovePartGeometry(
                rectangleGeometry,
                New GeoProfile() {profile},
                New isSelectable() {topLine},
                0.0,
                1.0,
                tolerance)

        check("Partial rectangular profile move", moved)

        check("Top line translated",
              near(topLine.StartPoint.Y, 3.0) AndAlso
              near(topLine.EndPoint.Y, 3.0))

        check("Right connected line extended",
              near(rightLine.Length, 3.0))

        check("Left connected line extended",
              near(leftLine.Length, 3.0))

        check("Independent coincident endpoint maintained",
              near(leftLine.StartPoint.Y, 3.0))

        check("Bottom line unchanged",
              near(bottomLine.StartPoint.Y, 0.0) AndAlso
              near(bottomLine.EndPoint.Y, 0.0))

        check("Unrelated shared geometry unchanged",
              near(unrelatedLine.StartPoint.X, 4.0) AndAlso
              near(unrelatedLine.StartPoint.Y, 2.0) AndAlso
              near(unrelatedLine.EndPoint.X, 8.0) AndAlso
              near(unrelatedLine.EndPoint.Y, 2.0))

        check("Unrelated shared point disassociated",
              unrelatedLine.StartPoint IsNot topLine.EndPoint)

        check("Rectangle remains closed",
              profile.IsClosed)

        check("Rectangle signed area recalculated",
              near(profile.SignedArea, 12.0))

        check("Profile ID preserved",
              profile.ID = 100)

        check("Profile membership preserved",
              profile.Entities.Count = 4)

        check("Profile reversal preserved",
              profile.Segments(2).Reversed)


        '====================================================
        ' TEST 6 - Entire profile plus selected member.
        '
        ' Must not translate the member twice.
        '====================================================

        moved =
            MovePartGeometry(
                rectangleGeometry,
                New GeoProfile() {profile},
                New isSelectable() {profile, topLine},
                10.0,
                5.0,
                tolerance)

        check("Complete profile move", moved)

        check("Selected member not translated twice",
              near(topLine.StartPoint.X, 10.0) AndAlso
              near(topLine.StartPoint.Y, 8.0) AndAlso
              near(topLine.EndPoint.X, 14.0) AndAlso
              near(topLine.EndPoint.Y, 8.0))

        check("Shared vertex translated once",
              near(rightLine.EndPoint.X, 14.0) AndAlso
              near(rightLine.EndPoint.Y, 8.0))

        check("Translated profile remains closed",
              profile.IsClosed)

        check("Translated profile area preserved",
              near(profile.SignedArea, 12.0))


        '====================================================
        ' TEST 7 - Protect unselected connected arc.
        '====================================================

        Dim sharedPoint As New GeoPoint With {
            .X = 2.0,
            .Y = 0.0
        }

        Dim connectedLine As New GeoLine With {
            .StartPoint = New GeoPoint With {
                .X = 0.0, .Y = 0.0},
            .EndPoint = sharedPoint
        }

        Dim connectedArc As New GeoArc With {
            .StartPoint = sharedPoint,
            .EndPoint = New GeoPoint With {
                .X = 2.0, .Y = 2.0},
            .Center = New GeoPoint With {
                .X = 2.0, .Y = 1.0},
            .Radius = 1.0,
            .StartAngle = 270.0,
            .EndAngle = 90.0,
            .IsClockwise = False
        }

        Dim closingLine As New GeoLine With {
            .StartPoint = connectedArc.EndPoint,
            .EndPoint = connectedLine.StartPoint
        }

        Dim arcProfile As New GeoProfile With {
            .ID = 101,
            .IsClosed = True
        }

        arcProfile.Entities.AddRange(
            New GeoEntity() {
                connectedLine,
                connectedArc,
                closingLine
            })

        arcProfile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = connectedLine})

        arcProfile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = connectedArc})

        arcProfile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = closingLine})

        moved =
            MovePartGeometry(
                arcProfile.Entities,
                New GeoProfile() {arcProfile},
                New isSelectable() {connectedLine},
                0.0,
                -1.0,
                tolerance)

        check("Line connected to arc moves", moved)

        check("Unselected arc start unchanged",
              near(connectedArc.StartPoint.X, 2.0) AndAlso
              near(connectedArc.StartPoint.Y, 0.0))

        check("Unselected arc end unchanged",
              near(connectedArc.EndPoint.X, 2.0) AndAlso
              near(connectedArc.EndPoint.Y, 2.0))

        check("Unselected arc center unchanged",
              near(connectedArc.Center.X, 2.0) AndAlso
              near(connectedArc.Center.Y, 1.0))

        check("Unselected arc shape preserved",
              near(connectedArc.Radius, 1.0) AndAlso
              near(connectedArc.StartAngle, 270.0) AndAlso
              near(connectedArc.EndAngle, 90.0) AndAlso
              Not connectedArc.IsClockwise)

        check("Arc endpoint disassociated",
              connectedArc.StartPoint IsNot connectedLine.EndPoint)

        check("Disconnected profile becomes open",
              Not arcProfile.IsClosed)

        check("Open profile signed area cleared",
              near(arcProfile.SignedArea, 0.0))

        check("Open profile membership retained",
              arcProfile.Entities.Count = 3)


        '====================================================
        ' TEST 8 - Protect standalone unselected point.
        '====================================================

        Dim fixedPoint As New GeoPoint With {
            .X = 5,
            .Y = 5
        }

        Dim attachedLine As New GeoLine With {
            .StartPoint = fixedPoint,
            .EndPoint = New GeoPoint With {
                .X = 10, .Y = 5}
        }

        Dim fixedPointID As Integer = fixedPoint.ID

        moved =
            MovePartGeometry(
                New GeoEntity() {fixedPoint, attachedLine},
                Nothing,
                New isSelectable() {attachedLine},
                2.0,
                3.0,
                tolerance)

        check("Line sharing standalone point moves", moved)

        check("Unselected standalone point unchanged",
              near(fixedPoint.X, 5.0) AndAlso
              near(fixedPoint.Y, 5.0))

        check("Unselected standalone point ID preserved",
              fixedPoint.ID = fixedPointID)

        check("Moving line receives independent endpoint",
              attachedLine.StartPoint IsNot fixedPoint)

        check("Independent endpoint translated",
              near(attachedLine.StartPoint.X, 7.0) AndAlso
              near(attachedLine.StartPoint.Y, 8.0))


        '====================================================
        ' TEST 9 - Repeated move.
        '====================================================

        moved =
            MovePartGeometry(
                New GeoEntity() {fixedPoint, attachedLine},
                Nothing,
                New isSelectable() {attachedLine},
                2.0,
                3.0,
                tolerance)

        check("Repeated move succeeds", moved)

        check("Repeated displacement applied",
              near(attachedLine.StartPoint.X, 9.0) AndAlso
              near(attachedLine.StartPoint.Y, 11.0))


        '====================================================
        ' TEST 10 - Invalid and empty requests.
        '====================================================

        Dim beforeX As Double = attachedLine.StartPoint.X
        Dim beforeY As Double = attachedLine.StartPoint.Y

        moved =
            MovePartGeometry(
                New GeoEntity() {attachedLine},
                Nothing,
                New isSelectable() {attachedLine},
                0.0,
                0.0,
                tolerance)

        check("Zero displacement rejected", Not moved)

        moved =
            MovePartGeometry(
                New GeoEntity() {attachedLine},
                Nothing,
                New isSelectable() {attachedLine},
                Double.NaN,
                1.0,
                tolerance)

        check("NaN displacement rejected", Not moved)

        moved =
            MovePartGeometry(
                New GeoEntity() {attachedLine},
                Nothing,
                New isSelectable() {attachedLine},
                1.0,
                Double.PositiveInfinity,
                tolerance)

        check("Infinite displacement rejected", Not moved)

        moved =
            MovePartGeometry(
                New GeoEntity() {attachedLine},
                Nothing,
                New isSelectable() {},
                1.0,
                1.0,
                tolerance)

        check("Empty selection rejected", Not moved)

        check("Rejected requests preserve geometry",
              near(attachedLine.StartPoint.X, beforeX) AndAlso
              near(attachedLine.StartPoint.Y, beforeY))

        '====================================================
        ' SUMMARY
        '====================================================

        Debug.WriteLine("------------------------------------")
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub



#Region "Manufacturing Geometry Move"

    Public Function MoveManufacturingGeometry(
        geometry As IEnumerable(Of MachiningFeature),
        selection As IEnumerable(Of isSelectable),
        deltaX As Double,
        deltaY As Double) As Boolean

        If geometry Is Nothing OrElse
           selection Is Nothing Then

            Return False

        End If

        If Not IsValidMoveNumber(deltaX) OrElse
           Not IsValidMoveNumber(deltaY) Then

            Return False

        End If

        If deltaX = 0.0 AndAlso deltaY = 0.0 Then
            Return False
        End If

        Dim available As New HashSet(Of MachiningFeature)(
            geometry)

        Dim selected As New HashSet(Of MachiningFeature)(
            selection.OfType(Of MachiningFeature)())

        selected.IntersectWith(available)

        If selected.Count = 0 Then
            Return False
        End If

        '--------------------------------------------
        ' Prepare every move before changing the model.
        '--------------------------------------------

        Dim operations As New List(Of Action)

        For Each feature As MachiningFeature In selected

            Dim operation As Action =
                PrepareManufacturingMove(
                    feature,
                    deltaX,
                    deltaY)

            If operation Is Nothing Then
                Return False
            End If

            operations.Add(operation)

        Next

        '--------------------------------------------
        ' All selected features have been validated.
        ' Apply the prepared changes.
        '--------------------------------------------

        For Each operation As Action In operations
            operation()
        Next

        Return True

    End Function


    Private Function PrepareManufacturingMove(
        feature As MachiningFeature,
        deltaX As Double,
        deltaY As Double) As Action

        '--------------------------------------------
        ' Hole and hole patterns.
        '--------------------------------------------

        If TypeOf feature Is HoleFeature Then

            Dim hole As HoleFeature =
                DirectCast(feature, HoleFeature)

            Dim newX As Double = hole.X + deltaX
            Dim newY As Double = hole.Y + deltaY

            If Not IsValidMoveNumber(newX) OrElse
               Not IsValidMoveNumber(newY) Then

                Return Nothing

            End If

            Return Sub()
                       hole.X = newX
                       hole.Y = newY
                   End Sub

        End If

        '--------------------------------------------
        ' Manufacturing contours.
        '--------------------------------------------

        If TypeOf feature Is ContourFeature Then

            Dim contour As ContourFeature =
                DirectCast(feature, ContourFeature)

            Dim movedPath As Path2D =
                TranslateManufacturingPath(
                    contour.Path,
                    deltaX,
                    deltaY)

            If movedPath Is Nothing Then
                Return Nothing
            End If

            Return Sub()
                       contour.Path = movedPath
                   End Sub

        End If

        '--------------------------------------------
        ' Area Clear.
        '--------------------------------------------

        If TypeOf feature Is AreaClearFeature Then

            Dim area As AreaClearFeature =
                DirectCast(feature, AreaClearFeature)

            Dim movedEntity As CadEntity =
                TranslateAreaClearEntity(
                    area.ProfileEntity,
                    deltaX,
                    deltaY)

            If movedEntity Is Nothing Then
                Return Nothing
            End If

            Return Sub()
                       area.ProfileEntity = movedEntity
                   End Sub

        End If

        ' Unsupported manufacturing feature.

        Return Nothing

    End Function


    Private Function TranslateManufacturingPath(
        source As IPath2D,
        deltaX As Double,
        deltaY As Double) As Path2D

        If source Is Nothing OrElse
           source.Segments Is Nothing Then

            Return Nothing

        End If

        Dim result As New Path2D

        Dim segmentCount As Integer = 0

        For Each segment As IPathSegment In source.Segments

            If segment Is Nothing Then
                Return Nothing
            End If

            '----------------------------------------
            ' Line segment.
            '----------------------------------------

            If TypeOf segment Is LineSegment2D Then

                Dim line As LineSegment2D =
                    DirectCast(segment, LineSegment2D)

                Dim startPt As New PointD(
                    line.StartPointD.X + deltaX,
                    line.StartPointD.Y + deltaY)

                Dim endPt As New PointD(
                    line.EndPointD.X + deltaX,
                    line.EndPointD.Y + deltaY)

                If Not IsValidMovePoint(startPt) OrElse
                   Not IsValidMovePoint(endPt) Then

                    Return Nothing

                End If

                result.Add(
                    New LineSegment2D(startPt, endPt))

                '----------------------------------------
                ' Arc segment.
                '----------------------------------------

            ElseIf TypeOf segment Is ArcSegment2D Then

                Dim arc As ArcSegment2D =
                    DirectCast(segment, ArcSegment2D)

                Dim center As New PointD(
                    arc.CenterD.X + deltaX,
                    arc.CenterD.Y + deltaY)

                If Not IsValidMovePoint(center) OrElse
                   Not IsValidMoveNumber(arc.Radius) OrElse
                   Not IsValidMoveNumber(arc.StartAngle) OrElse
                   Not IsValidMoveNumber(arc.EndAngle) OrElse
                   arc.Radius <= 0.0 Then

                    Return Nothing

                End If

                Dim movedArc As New ArcSegment2D(
                    center,
                    arc.Radius,
                    arc.StartAngle,
                    arc.EndAngle,
                    arc.IsClockwise)

                If Not IsValidMovePoint(movedArc.StartPointD) OrElse
                   Not IsValidMovePoint(movedArc.EndPointD) Then

                    Return Nothing

                End If

                result.Add(movedArc)

            Else

                ' Unsupported path segment.
                Return Nothing

            End If

            segmentCount += 1

        Next

        If segmentCount = 0 Then
            Return Nothing
        End If

        ' Translation must not change physical closure.

        If source.IsClosed <> result.IsClosed Then
            Return Nothing
        End If

        Return result

    End Function

    Private Function IsManufacturingPathLogicallyClosed(
    path As IPath2D,
    connectionTolerance As Double) As Boolean

        If path Is Nothing OrElse
       path.Segments Is Nothing Then

            Return False

        End If

        If Not IsValidMoveNumber(connectionTolerance) OrElse
       connectionTolerance < 0.0 Then

            Return False

        End If

        Dim tolerance As Double =
        Math.Max(connectionTolerance, 0.000001R)

        Dim segments As List(Of IPathSegment) =
        path.Segments.ToList()

        If segments.Count = 0 Then
            Return False
        End If

        '--------------------------------------------
        ' Validate all path segments.
        '--------------------------------------------

        For Each segment As IPathSegment In segments

            If segment Is Nothing Then
                Return False
            End If

            If Not TypeOf segment Is LineSegment2D AndAlso
           Not TypeOf segment Is ArcSegment2D Then

                Return False

            End If

            If Not IsValidMovePoint(segment.StartPointD) OrElse
           Not IsValidMovePoint(segment.EndPointD) OrElse
           Not IsValidMoveNumber(segment.Length) OrElse
           segment.Length <= 0.0 Then

                Return False

            End If

        Next

        '--------------------------------------------
        ' Compare endpoints using double precision.
        '--------------------------------------------

        Dim pointsCoincident As Func(Of PointD, PointD, Boolean) =
        Function(a As PointD, b As PointD) As Boolean

            Dim dx As Double = a.X - b.X
            Dim dy As Double = a.Y - b.Y

            Return Math.Sqrt(dx * dx + dy * dy) <= tolerance

        End Function

        '--------------------------------------------
        ' Validate closure of each continuous chain.
        '--------------------------------------------

        Dim chainStart As PointD =
        segments(0).StartPointD

        Dim previousEnd As PointD =
        segments(0).EndPointD

        For i As Integer = 1 To segments.Count - 1

            Dim segment As IPathSegment = segments(i)

            If Not pointsCoincident(
            previousEnd,
            segment.StartPointD) Then

                ' The previous chain must be closed
                ' before beginning another chain.

                If Not pointsCoincident(
                previousEnd,
                chainStart) Then

                    Return False

                End If

                chainStart = segment.StartPointD

            End If

            previousEnd = segment.EndPointD

        Next

        '--------------------------------------------
        ' Validate the final chain.
        '--------------------------------------------

        Return pointsCoincident(
        previousEnd,
        chainStart)

    End Function

    Private Function PrepareTrimExtendManufacturingSegment(
    segment As IPathSegment,
    moveStart As Boolean,
    targetX As Double,
    targetY As Double) As IPathSegment

        If segment Is Nothing Then
            Return Nothing
        End If

        If Not IsValidMoveNumber(targetX) OrElse
       Not IsValidMoveNumber(targetY) Then

            Return Nothing

        End If

        Dim target As New PointD(targetX, targetY)

        If Not IsValidMovePoint(target) Then
            Return Nothing
        End If

        If Not IsValidMovePoint(segment.StartPointD) OrElse
       Not IsValidMovePoint(segment.EndPointD) Then

            Return Nothing

        End If

        '--------------------------------------------
        ' Reject unchanged endpoint requests.
        '--------------------------------------------

        Dim originalPoint As PointD =
        If(moveStart,
           segment.StartPointD,
           segment.EndPointD)

        If originalPoint.X = targetX AndAlso
       originalPoint.Y = targetY Then

            Return Nothing

        End If

        '--------------------------------------------
        ' Line segment.
        '--------------------------------------------

        If TypeOf segment Is LineSegment2D Then

            Dim line As LineSegment2D =
            DirectCast(segment, LineSegment2D)

            If Not ToolShapes.Geometry2D.CanTrimExtendLineEndpoint(
            line.StartPointD.X,
            line.StartPointD.Y,
            line.EndPointD.X,
            line.EndPointD.Y,
            targetX,
            targetY,
            moveStart) Then

                Return Nothing

            End If

            Dim startPt As PointD =
            If(moveStart, target, line.StartPointD)

            Dim endPt As PointD =
            If(moveStart, line.EndPointD, target)

            Return New LineSegment2D(startPt, endPt)

        End If

        '--------------------------------------------
        ' Arc segment.
        '--------------------------------------------

        If TypeOf segment Is ArcSegment2D Then

            Dim arc As ArcSegment2D =
            DirectCast(segment, ArcSegment2D)

            If Not IsValidMovePoint(arc.CenterD) OrElse
           Not IsValidMoveNumber(arc.Radius) OrElse
           Not IsValidMoveNumber(arc.StartAngle) OrElse
           Not IsValidMoveNumber(arc.EndAngle) OrElse
           arc.Radius <= 0.0 Then

                Return Nothing

            End If

            Dim proposedAngle As Double

            If Not ToolShapes.Geometry2D.TryGetTrimExtendArcEndpointAngle(
            arc.CenterD.X,
            arc.CenterD.Y,
            arc.Radius,
            arc.StartAngle,
            arc.EndAngle,
            arc.IsClockwise,
            targetX,
            targetY,
            moveStart,
            proposedAngle) Then

                Return Nothing

            End If

            Dim startAngle As Double =
            If(moveStart,
               proposedAngle,
               arc.StartAngle)

            Dim endAngle As Double =
            If(moveStart,
               arc.EndAngle,
               proposedAngle)

            Dim replacement As New ArcSegment2D(
            arc.CenterD,
            arc.Radius,
            startAngle,
            endAngle,
            arc.IsClockwise)

            If Not IsValidMovePoint(replacement.StartPointD) OrElse
           Not IsValidMovePoint(replacement.EndPointD) OrElse
           Not IsValidMoveNumber(replacement.Length) OrElse
           replacement.Length <= 0.0 Then

                Return Nothing

            End If

            Return replacement

        End If

        '--------------------------------------------
        ' Unsupported path segment.
        '--------------------------------------------

        Return Nothing

    End Function

    Private Function PrepareTrimExtendManufacturingPath(
    source As IPath2D,
    changes As IEnumerable(Of (
        SegmentIndex As Integer,
        MoveStart As Boolean,
        TargetX As Double,
        TargetY As Double))) As Path2D

        If source Is Nothing OrElse
       source.Segments Is Nothing OrElse
       changes Is Nothing Then

            Return Nothing

        End If

        Dim segments As List(Of IPathSegment) =
        source.Segments.ToList()

        Dim requests = changes.ToList()

        If segments.Count = 0 OrElse
       requests.Count = 0 OrElse
       requests.Count > 2 Then

            Return Nothing

        End If

        '--------------------------------------------
        ' Validate original path segments.
        '--------------------------------------------

        For Each segment As IPathSegment In segments

            If segment Is Nothing Then
                Return Nothing
            End If

            If Not TypeOf segment Is LineSegment2D AndAlso
           Not TypeOf segment Is ArcSegment2D Then

                Return Nothing

            End If

            If Not IsValidMovePoint(segment.StartPointD) OrElse
           Not IsValidMovePoint(segment.EndPointD) OrElse
           Not IsValidMoveNumber(segment.Length) OrElse
           segment.Length <= 0.0 Then

                Return Nothing

            End If

        Next

        '--------------------------------------------
        ' Prepare all replacement segments.
        '--------------------------------------------

        Dim replacements As New Dictionary(
        Of Integer, IPathSegment)

        For Each request In requests

            If request.SegmentIndex < 0 OrElse
           request.SegmentIndex >= segments.Count Then

                Return Nothing

            End If

            If replacements.ContainsKey(
            request.SegmentIndex) Then

                Return Nothing

            End If

            Dim replacement As IPathSegment =
            PrepareTrimExtendManufacturingSegment(
                segments(request.SegmentIndex),
                request.MoveStart,
                request.TargetX,
                request.TargetY)

            If replacement Is Nothing Then
                Return Nothing
            End If

            replacements.Add(
            request.SegmentIndex,
            replacement)

        Next

        '--------------------------------------------
        ' Reconstruct the path in its original order.
        '--------------------------------------------

        Dim result As New Path2D

        For i As Integer = 0 To segments.Count - 1

            Dim replacement As IPathSegment = Nothing

            If replacements.TryGetValue(
            i, replacement) Then

                result.Add(replacement)

            Else

                result.Add(segments(i))

            End If

        Next

        Return result

    End Function

    Private Function PrepareSplitManufacturingContourPath(
    contour As ContourFeature,
    segmentIndex As Integer,
    splitSegments As IReadOnlyList(Of IPathSegment)) As Path2D

        If contour Is Nothing OrElse
       contour.Path Is Nothing OrElse
       contour.ID <= 0 Then

            Return Nothing

        End If

        Return PrepareSplitManufacturingPath(
        contour.Path,
        segmentIndex,
        splitSegments)

    End Function


    Private Function PrepareTrimExtendManufacturingContour(
    contour As ContourFeature,
    changes As IEnumerable(Of (
        SegmentIndex As Integer,
        MoveStart As Boolean,
        TargetX As Double,
        TargetY As Double)),
    connectionTolerance As Double) As Action

        If contour Is Nothing OrElse
       contour.Path Is Nothing OrElse
       changes Is Nothing Then

            Return Nothing

        End If

        If Not IsValidMoveNumber(connectionTolerance) OrElse
       connectionTolerance < 0.0 Then

            Return Nothing

        End If

        '--------------------------------------------
        ' Prepare replacement path.
        '--------------------------------------------

        Dim replacementPath As Path2D =
        PrepareTrimExtendManufacturingPath(
            contour.Path,
            changes)

        If replacementPath Is Nothing Then
            Return Nothing
        End If

        '--------------------------------------------
        ' Calculate resulting logical closure.
        '--------------------------------------------

        Dim isLogicallyClosed As Boolean =
        IsManufacturingPathLogicallyClosed(
            replacementPath,
            connectionTolerance)

        '--------------------------------------------
        ' Prepare deferred contour modification.
        '--------------------------------------------

        Return Sub()

                   contour.Path = replacementPath

                   contour.IsLogicallyClosed =
                   isLogicallyClosed

               End Sub

    End Function

    Private Function TrimExtendManufacturingGeometry(
    geometry As IEnumerable(Of MachiningFeature),
    changes As IEnumerable(Of (
        Contour As ContourFeature,
        SegmentIndex As Integer,
        MoveStart As Boolean,
        TargetX As Double,
        TargetY As Double)),
    connectionTolerance As Double) As Boolean

        If geometry Is Nothing OrElse
       changes Is Nothing Then

            Return False

        End If

        If Not IsValidMoveNumber(connectionTolerance) OrElse
       connectionTolerance < 0.0 Then

            Return False

        End If

        Dim requests = changes.ToList()

        If requests.Count = 0 OrElse
       requests.Count > 2 Then

            Return False

        End If

        '--------------------------------------------
        ' Validate contour ownership.
        '--------------------------------------------

        Dim available As New HashSet(Of MachiningFeature)(
        geometry)

        For Each request In requests

            If request.Contour Is Nothing OrElse
           Not available.Contains(request.Contour) Then

                Return False

            End If

        Next

        '--------------------------------------------
        ' Prepare all contour modifications.
        '--------------------------------------------

        Dim preparedChanges As New List(Of Action)

        For Each contourGroup In
        requests.GroupBy(Function(r) r.Contour)

            Dim contour As ContourFeature =
            contourGroup.Key

            Dim contourChanges =
            contourGroup.Select(
                Function(r) (
                    SegmentIndex:=r.SegmentIndex,
                    MoveStart:=r.MoveStart,
                    TargetX:=r.TargetX,
                    TargetY:=r.TargetY)).ToList()

            Dim prepared As Action =
            PrepareTrimExtendManufacturingContour(
                contour,
                contourChanges,
                connectionTolerance)

            If prepared Is Nothing Then
                Return False
            End If

            preparedChanges.Add(prepared)

        Next

        '--------------------------------------------
        ' Apply only after all preparation succeeds.
        '--------------------------------------------

        For Each prepared As Action In preparedChanges

            prepared.Invoke()

        Next

        Return True

    End Function

    Public Function TrimExtendManufacturingGeometryWithUndo(
    history As UndoRedoHistory,
    geometry As IEnumerable(Of MachiningFeature),
    changes As IEnumerable(Of (
        Contour As ContourFeature,
        SegmentIndex As Integer,
        MoveStart As Boolean,
        TargetX As Double,
        TargetY As Double)),
    connectionTolerance As Double) As Boolean

        If history Is Nothing OrElse
       history.IsBusy OrElse
       geometry Is Nothing OrElse
       changes Is Nothing Then

            Return False

        End If

        If Not IsValidMoveNumber(connectionTolerance) OrElse
       connectionTolerance < 0.0 Then

            Return False

        End If

        Dim requests = changes.ToList()

        If requests.Count = 0 OrElse
       requests.Count > 2 Then

            Return False

        End If

        '--------------------------------------------
        ' Validate contour ownership.
        '--------------------------------------------

        Dim available As New HashSet(Of MachiningFeature)(
        geometry)

        Dim affectedFeatures As New HashSet(Of MachiningFeature)

        For Each request In requests

            If request.Contour Is Nothing OrElse
           Not available.Contains(request.Contour) Then

                Return False

            End If

            affectedFeatures.Add(request.Contour)

        Next

        '--------------------------------------------
        ' ManufacturingGeo only.
        '--------------------------------------------

        Dim noEntities As IEnumerable(Of GeoEntity) =
        Enumerable.Empty(Of GeoEntity)()

        Dim noProfiles As IEnumerable(Of GeoProfile) =
        Enumerable.Empty(Of GeoProfile)()

        '--------------------------------------------
        ' Capture original state.
        '--------------------------------------------

        Dim before As Action =
        CaptureMoveState(
            noEntities,
            noProfiles,
            affectedFeatures)

        Dim committed As Boolean = False

        Try

            '----------------------------------------
            ' Apply ManufacturingGeo modification.
            '----------------------------------------

            If Not TrimExtendManufacturingGeometry(
            available,
            requests,
            connectionTolerance) Then

                Return False

            End If

            '----------------------------------------
            ' Capture resulting state.
            '----------------------------------------

            Dim after As Action =
            CaptureMoveState(
                noEntities,
                noProfiles,
                affectedFeatures)

            '----------------------------------------
            ' Record a single Undo/Redo transaction.
            '----------------------------------------

            committed =
            history.RecordAppliedEdit(
                "Trim/Extend",
                Function()

                    before.Invoke()

                    Return True

                End Function,
                Function()

                    after.Invoke()

                    Return True

                End Function)

            Return committed

        Finally

            '----------------------------------------
            ' Restore original state if not committed.
            '----------------------------------------

            If Not committed Then

                before.Invoke()

            End If

        End Try

    End Function

    Public Function TrimExtendGeometryWithUndo(
    history As UndoRedoHistory,
    geometry As IEnumerable(Of GeoEntity),
    profiles As IEnumerable(Of GeoProfile),
    manufacturingGeometry As IEnumerable(Of MachiningFeature),
    partChanges As IEnumerable(Of (
        Entity As GeoEntity,
        MoveStart As Boolean,
        TargetX As Double,
        TargetY As Double)),
    manufacturingChanges As IEnumerable(Of (
        Contour As ContourFeature,
        SegmentIndex As Integer,
        MoveStart As Boolean,
        TargetX As Double,
        TargetY As Double)),
    connectionTolerance As Double) As Boolean

        If history Is Nothing OrElse history.IsBusy Then
            Return False
        End If

        If geometry Is Nothing OrElse
       profiles Is Nothing OrElse
       manufacturingGeometry Is Nothing OrElse
       partChanges Is Nothing OrElse
       manufacturingChanges Is Nothing Then

            Return False

        End If

        If Double.IsNaN(connectionTolerance) OrElse
       Double.IsInfinity(connectionTolerance) OrElse
       connectionTolerance < 0.0R Then

            Return False

        End If

        Dim partRequests = partChanges.ToList()
        Dim manufacturingRequests = manufacturingChanges.ToList()

        Dim totalChanges As Integer =
        partRequests.Count + manufacturingRequests.Count

        ' Both selected entities remain unchanged.
        If totalChanges = 0 Then Return False

        ' Trim/Extend supports a maximum of two modifications.
        If totalChanges > 2 Then Return False

        Dim capturedEntities As New HashSet(Of GeoEntity)
        Dim capturedProfiles As New List(Of GeoProfile)
        Dim capturedFeatures As New HashSet(Of MachiningFeature)

        '------------------------------------------
        ' Establish PartGeo transaction scope.
        '------------------------------------------
        If partRequests.Count > 0 Then

            capturedEntities.UnionWith(
            geometry.Where(Function(e) e IsNot Nothing))

            capturedProfiles =
            profiles.
            Where(Function(p) p IsNot Nothing).
            Distinct().
            ToList()

            For Each profile In capturedProfiles

                For Each entity In profile.Entities

                    If entity IsNot Nothing Then
                        capturedEntities.Add(entity)
                    End If

                Next

            Next

            For Each request In partRequests

                If request.Entity Is Nothing OrElse
               Not capturedEntities.Contains(request.Entity) Then

                    Return False

                End If

            Next

        End If

        '------------------------------------------
        ' Establish ManufacturingGeo scope.
        '------------------------------------------
        Dim availableFeatures As New HashSet(Of MachiningFeature)(
        manufacturingGeometry)

        For Each request In manufacturingRequests

            If request.Contour Is Nothing OrElse
           Not availableFeatures.Contains(request.Contour) Then

                Return False

            End If

            capturedFeatures.Add(request.Contour)

        Next

        '------------------------------------------
        ' Capture original model state.
        '------------------------------------------
        Dim before As Action =
        CaptureMoveState(
            capturedEntities,
            capturedProfiles,
            capturedFeatures)

        Dim committed As Boolean = False

        Try

            '--------------------------------------
            ' Apply PartGeo modifications.
            '--------------------------------------
            If partRequests.Count > 0 Then

                If Not TrimExtendPartGeometry(
                capturedEntities,
                capturedProfiles,
                partRequests,
                connectionTolerance) Then

                    Return False

                End If

            End If

            '--------------------------------------
            ' Apply ManufacturingGeo modifications.
            '--------------------------------------
            If manufacturingRequests.Count > 0 Then

                If Not TrimExtendManufacturingGeometry(
                availableFeatures,
                manufacturingRequests,
                connectionTolerance) Then

                    Return False

                End If

            End If

            '--------------------------------------
            ' Capture modified model state.
            '--------------------------------------
            Dim after As Action =
            CaptureMoveState(
                capturedEntities,
                capturedProfiles,
                capturedFeatures)

            '--------------------------------------
            ' Record one combined transaction.
            '--------------------------------------
            committed =
            history.RecordAppliedEdit(
                "Trim/Extend",
                Function()
                    before.Invoke()
                    Return True
                End Function,
                Function()
                    after.Invoke()
                    Return True
                End Function)

            Return committed

        Finally

            If Not committed Then
                before.Invoke()
            End If

        End Try

    End Function

    Public Sub TestManufacturingLogicalClosure()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
        Sub(label As String, condition As Boolean)

            If condition Then
                passed += 1
                Debug.WriteLine("PASS | " & label)
            Else
                failed += 1
                Debug.WriteLine("FAIL | " & label)
            End If

        End Sub

        Debug.WriteLine("")
        Debug.WriteLine("===== MANUFACTURING LOGICAL CLOSURE TEST =====")

        '====================================================
        ' 1. Invalid inputs.
        '====================================================

        check("Missing path rejected",
          Not IsManufacturingPathLogicallyClosed(
              Nothing, 0.001))

        Dim path As New Path2D

        check("Empty path rejected",
          Not IsManufacturingPathLogicallyClosed(
              path, 0.001))

        '====================================================
        ' 2. Open line.
        '====================================================

        path.Add(
        New LineSegment2D(
            New PointD(0.0, 0.0),
            New PointD(4.0, 0.0)))

        check("Single line remains open",
          Not IsManufacturingPathLogicallyClosed(
              path, 0.001))

        check("Negative tolerance rejected",
          Not IsManufacturingPathLogicallyClosed(
              path, -0.001))

        check("NaN tolerance rejected",
          Not IsManufacturingPathLogicallyClosed(
              path, Double.NaN))

        check("Infinite tolerance rejected",
          Not IsManufacturingPathLogicallyClosed(
              path, Double.PositiveInfinity))

        '====================================================
        ' 3. Closed rectangle.
        '====================================================

        path.Add(
        New LineSegment2D(
            New PointD(4.0, 0.0),
            New PointD(4.0, 3.0)))

        path.Add(
        New LineSegment2D(
            New PointD(4.0, 3.0),
            New PointD(0.0, 3.0)))

        path.Add(
        New LineSegment2D(
            New PointD(0.0, 3.0),
            New PointD(0.0, 0.0)))

        check("Rectangle physically closed",
          path.IsClosed)

        check("Rectangle logically closed",
          IsManufacturingPathLogicallyClosed(
              path, 0.001))

        check("Rectangle closed with zero tolerance",
          IsManufacturingPathLogicallyClosed(
              path, 0.0))

        '====================================================
        ' 4. Gap at closing endpoint.
        '====================================================

        path.RemoveLast()

        path.Add(
        New LineSegment2D(
            New PointD(0.0, 3.0),
            New PointD(0.0, 0.005)))

        check("Rectangle with gap physically open",
          Not path.IsClosed)

        check("Closing gap within tolerance accepted",
          IsManufacturingPathLogicallyClosed(
              path, 0.01))

        check("Closing gap outside tolerance rejected",
          Not IsManufacturingPathLogicallyClosed(
              path, 0.001))

        '====================================================
        ' 5. Internal connection gap.
        '====================================================

        path = New Path2D

        path.Add(
        New LineSegment2D(
            New PointD(0.0, 0.0),
            New PointD(4.0, 0.0)))

        path.Add(
        New LineSegment2D(
            New PointD(4.0, 0.005),
            New PointD(4.0, 3.0)))

        path.Add(
        New LineSegment2D(
            New PointD(4.0, 3.0),
            New PointD(0.0, 3.0)))

        path.Add(
        New LineSegment2D(
            New PointD(0.0, 3.0),
            New PointD(0.0, 0.0)))

        check("Internal gap within tolerance accepted",
          IsManufacturingPathLogicallyClosed(
              path, 0.01))

        check("Internal gap outside tolerance rejected",
          Not IsManufacturingPathLogicallyClosed(
              path, 0.001))

        '====================================================
        ' 6. Mixed line and arc contour.
        '====================================================

        path = New Path2D

        path.Add(
        New LineSegment2D(
            New PointD(-2.0, 0.0),
            New PointD(2.0, 0.0)))

        path.Add(
        New ArcSegment2D(
            New PointD(0.0, 0.0),
            2.0,
            0.0,
            Math.PI,
            False))

        check("Mixed line and arc logically closed",
          IsManufacturingPathLogicallyClosed(
              path, 0.0))

        path.RemoveLast()

        path.Add(
        New ArcSegment2D(
            New PointD(0.0, 0.0),
            2.0,
            0.0,
            Math.PI / 2.0,
            False))

        check("Trimmed arc opens contour",
          Not IsManufacturingPathLogicallyClosed(
              path, 0.001))

        '====================================================
        ' 7. Full-circle paths.
        '====================================================

        path = New Path2D

        path.Add(
        New ArcSegment2D(
            New PointD(0.0, 0.0),
            2.0,
            0.0,
            2.0 * Math.PI,
            False))

        check("CCW full circle logically closed",
          IsManufacturingPathLogicallyClosed(
              path, 0.0))

        path = New Path2D

        path.Add(
        New ArcSegment2D(
            New PointD(0.0, 0.0),
            2.0,
            2.0 * Math.PI,
            0.0,
            True))

        check("CW full circle logically closed",
          IsManufacturingPathLogicallyClosed(
              path, 0.0))

        '====================================================
        ' 8. Multiple independent chains.
        '====================================================

        path.Add(
        New ArcSegment2D(
            New PointD(10.0, 0.0),
            3.0,
            0.0,
            2.0 * Math.PI,
            False))

        check("Multiple closed chains accepted",
          IsManufacturingPathLogicallyClosed(
              path, 0.001))

        path.Add(
        New LineSegment2D(
            New PointD(20.0, 0.0),
            New PointD(24.0, 0.0)))

        check("Open final chain rejected",
          Not IsManufacturingPathLogicallyClosed(
              path, 0.001))

        path = New Path2D

        path.Add(
        New LineSegment2D(
            New PointD(20.0, 0.0),
            New PointD(24.0, 0.0)))

        path.Add(
        New ArcSegment2D(
            New PointD(0.0, 0.0),
            2.0,
            0.0,
            2.0 * Math.PI,
            False))

        check("Open preceding chain rejected",
          Not IsManufacturingPathLogicallyClosed(
              path, 0.001))

        '====================================================
        ' 9. Minimum numerical tolerance.
        '====================================================

        path = New Path2D

        path.Add(
        New LineSegment2D(
            New PointD(0.0, 0.0),
            New PointD(4.0, 0.0)))

        path.Add(
        New LineSegment2D(
            New PointD(4.0, 0.0),
            New PointD(4.0, 3.0)))

        path.Add(
        New LineSegment2D(
            New PointD(4.0, 3.0),
            New PointD(0.0, 3.0)))

        path.Add(
        New LineSegment2D(
            New PointD(0.0, 3.0),
            New PointD(0.0, 0.0000005)))

        check("Minimum numerical tolerance applied",
          IsManufacturingPathLogicallyClosed(
              path, 0.0))

        path.RemoveLast()

        path.Add(
        New LineSegment2D(
            New PointD(0.0, 3.0),
            New PointD(0.0, 0.000002)))

        check("Gap beyond numerical tolerance rejected",
          Not IsManufacturingPathLogicallyClosed(
              path, 0.0))

        '====================================================
        ' 10. Geometry preservation.
        '====================================================

        Dim originalSegments As List(Of IPathSegment) =
        path.Segments.ToList()

        Dim originalEnd As PointD =
        originalSegments.Last().EndPointD

        Dim closureResult As Boolean =
        IsManufacturingPathLogicallyClosed(
            path, 0.001)

        check("Closure calculation accepted",
          closureResult)

        check("Segment count preserved",
          path.Segments.Count() = originalSegments.Count)

        check("Original segment references preserved",
          path.Segments.SequenceEqual(originalSegments))

        check("Original endpoint unchanged",
          path.Segments.Last().EndPointD.X = originalEnd.X AndAlso
          path.Segments.Last().EndPointD.Y = originalEnd.Y)

        '====================================================
        ' Results.
        '====================================================

        Debug.WriteLine("")
        Debug.WriteLine("==========================================")
        Debug.WriteLine("MANUFACTURING LOGICAL CLOSURE RESULTS")
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("Total:  " & (passed + failed).ToString())
        Debug.WriteLine("==========================================")

    End Sub

    Public Sub TestTrimExtendManufacturingGeometry()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Const tolerance As Double = 0.000001R

        Dim check As Action(Of String, Boolean) =
        Sub(description As String, condition As Boolean)

            If condition Then

                passed += 1
                Debug.WriteLine("PASS | " & description)

            Else

                failed += 1
                Debug.WriteLine("FAIL | " & description)

            End If

        End Sub

        Dim near As Func(Of Double, Double, Boolean) =
        Function(a, b)
            Return Math.Abs(a - b) <= tolerance
        End Function

        Debug.WriteLine(
        "===== MANUFACTURING TRIM/EXTEND TEST =====")

        '--------------------------------------------
        ' Create a closed rectangular contour.
        '--------------------------------------------

        Dim l1 As New LineSegment2D(
        New PointD(0, 0),
        New PointD(4, 0))

        Dim l2 As New LineSegment2D(
        New PointD(4, 0),
        New PointD(4, 3))

        Dim l3 As New LineSegment2D(
        New PointD(4, 3),
        New PointD(0, 3))

        Dim l4 As New LineSegment2D(
        New PointD(0, 3),
        New PointD(0, 0))

        Dim originalPath As New Path2D

        originalPath.Add(l1)
        originalPath.Add(l2)
        originalPath.Add(l3)
        originalPath.Add(l4)

        Dim contour As New ContourFeature With {
    .Path = originalPath,
    .IsLogicallyClosed = True,
    .ToolSetupMemberID = 101,
    .ToolIndexAngle = 90.0R,
    .OverLap = 0.125R,
    .DOff = 1
}

        Dim originalID As Integer = contour.ID

        '--------------------------------------------
        ' Unselected contour sharing original path.
        '--------------------------------------------

        Dim sharedContour As New ContourFeature With {
        .Path = originalPath,
        .IsLogicallyClosed = True
    }

        Dim geometry As New List(Of MachiningFeature) From {
        contour,
        sharedContour
    }

        Dim history As New UndoRedoHistory

        Dim changes As New List(Of (
        Contour As ContourFeature,
        SegmentIndex As Integer,
        MoveStart As Boolean,
        TargetX As Double,
        TargetY As Double))

        check("Original path closed",
          originalPath.IsClosed)

        '--------------------------------------------
        ' Empty request.
        '--------------------------------------------

        check("Empty request rejected",
          Not TrimExtendManufacturingGeometryWithUndo(
              history,
              geometry,
              changes,
              tolerance))

        check("Empty request creates no Undo entry",
          Not history.CanUndo)

        '--------------------------------------------
        ' Invalid second request.
        '--------------------------------------------

        changes.Add((contour, 0, False, 2.0R, 0.0R))
        changes.Add((contour, 1, False, 5.0R, 3.0R))

        check("Invalid second request rejected",
          Not TrimExtendManufacturingGeometryWithUndo(
              history,
              geometry,
              changes,
              tolerance))

        check("Rejected request preserves path",
          contour.Path Is originalPath)

        check("Rejected request preserves closure",
          contour.IsLogicallyClosed)

        check("Rejected request creates no Undo entry",
          Not history.CanUndo)

        '--------------------------------------------
        ' Trim first line.
        '--------------------------------------------

        changes.Clear()

        changes.Add((contour, 0, False, 2.0R, 0.0R))

        check("Line trim succeeds",
          TrimExtendManufacturingGeometryWithUndo(
              history,
              geometry,
              changes,
              tolerance))

        Dim trimmedPath As IPath2D = contour.Path

        Dim trimmedSegments =
        trimmedPath.Segments.ToList()

        check("Replacement path created",
          trimmedPath IsNot originalPath)

        check("Segment count preserved",
          trimmedSegments.Count = 4)

        check("Selected segment replaced",
          trimmedSegments(0) IsNot l1)

        check("Trimmed endpoint correct",
          near(trimmedSegments(0).EndPointD.X, 2.0R) AndAlso
          near(trimmedSegments(0).EndPointD.Y, 0.0R))

        check("Stationary endpoint preserved",
          near(trimmedSegments(0).StartPointD.X, 0.0R) AndAlso
          near(trimmedSegments(0).StartPointD.Y, 0.0R))

        check("Unselected segments retain references",
          trimmedSegments(1) Is l2 AndAlso
          trimmedSegments(2) Is l3 AndAlso
          trimmedSegments(3) Is l4)

        check("Original segment unchanged",
          near(l1.EndPointD.X, 4.0R))

        check("Trimmed path physically open",
          Not trimmedPath.IsClosed)

        check("Trimmed contour logically open",
          Not contour.IsLogicallyClosed)

        check("Shared contour retains original path",
          sharedContour.Path Is originalPath)

        check("Shared contour remains closed",
          sharedContour.IsLogicallyClosed AndAlso
          sharedContour.Path.IsClosed)

        check("Feature ID preserved",
          contour.ID = originalID)

        check("Feature object preserved",
          geometry(0) Is contour)

        check("Tool assignment preserved",
          contour.ToolSetupMemberID = 101)

        check("Index angle preserved",
          contour.ToolIndexAngle.HasValue AndAlso
          near(contour.ToolIndexAngle.Value, 90.0R))

        check("Overlap preserved",
          near(contour.OverLap, 0.125R))

        check("DOff preserved",
      contour.DOff = 1)

        '--------------------------------------------
        ' Undo and Redo.
        '--------------------------------------------

        check("Undo available",
          history.CanUndo)

        check("Undo succeeds",
          history.Undo())

        check("Undo restores original path reference",
          contour.Path Is originalPath)

        check("Undo restores logical closure",
          contour.IsLogicallyClosed)

        check("Trim recorded as one transaction",
          Not history.CanUndo)

        check("Redo available",
          history.CanRedo)

        check("Redo succeeds",
          history.Redo())

        check("Redo restores replacement path reference",
          contour.Path Is trimmedPath)

        check("Redo restores open logical state",
          Not contour.IsLogicallyClosed)

        '--------------------------------------------
        ' Extend line to restore closure.
        '--------------------------------------------

        changes.Clear()

        changes.Add((contour, 0, False, 4.0R, 0.0R))

        check("Line extension succeeds",
          TrimExtendManufacturingGeometryWithUndo(
              history,
              geometry,
              changes,
              tolerance))

        check("Extension restores physical closure",
          contour.Path.IsClosed)

        check("Extension restores logical closure",
          contour.IsLogicallyClosed)

        '--------------------------------------------
        ' Two modifications in the same contour.
        '--------------------------------------------

        Dim beforePair As IPath2D = contour.Path

        changes.Clear()

        changes.Add((contour, 0, False, 6.0R, 0.0R))
        changes.Add((contour, 1, True, 4.0R, -2.0R))

        check("Same-contour pair succeeds",
          TrimExtendManufacturingGeometryWithUndo(
              history,
              geometry,
              changes,
              tolerance))

        Dim pairPath As IPath2D = contour.Path

        Dim pairSegments = pairPath.Segments.ToList()

        check("First replacement retained",
          near(pairSegments(0).EndPointD.X, 6.0R))

        check("Second replacement retained",
          near(pairSegments(1).StartPointD.Y, -2.0R))

        check("Same-contour unaffected segments retained",
          pairSegments(2) Is l3 AndAlso
          pairSegments(3) Is l4)

        check("Same-contour pair Undo succeeds",
          history.Undo())

        check("One Undo restores both modifications",
          contour.Path Is beforePair)

        check("Same-contour pair Redo succeeds",
          history.Redo())

        check("One Redo restores both modifications",
          contour.Path Is pairPath)

        '--------------------------------------------
        ' Arc contour.
        '--------------------------------------------

        Dim originalArc As New ArcSegment2D(
        New PointD(10, 10),
        2.0R,
        0.0R,
        Math.PI / 2.0R,
        False)

        Dim originalArcPath As New Path2D

        originalArcPath.Add(originalArc)

        Dim arcContour As New ContourFeature With {
        .Path = originalArcPath,
        .IsLogicallyClosed = False
    }

        geometry.Add(arcContour)

        Dim arcID As Integer = arcContour.ID

        '--------------------------------------------
        ' Two separate contours: line and arc.
        '--------------------------------------------

        changes.Clear()

        changes.Add((contour, 0, False, 8.0R, 0.0R))
        changes.Add((arcContour, 0, False, 8.0R, 10.0R))

        check("Separate-contour pair succeeds",
          TrimExtendManufacturingGeometryWithUndo(
              history,
              geometry,
              changes,
              tolerance))

        Dim extendedLinePath As IPath2D = contour.Path
        Dim extendedArcPath As IPath2D = arcContour.Path

        Dim extendedArc As ArcSegment2D =
        DirectCast(
            extendedArcPath.Segments.First(),
            ArcSegment2D)

        check("Separate-contour line endpoint correct",
          near(
              extendedLinePath.Segments.First().EndPointD.X,
              8.0R))

        check("Arc endpoint correct",
          near(extendedArc.EndPointD.X, 8.0R) AndAlso
          near(extendedArc.EndPointD.Y, 10.0R))

        check("Arc angle correct",
          near(extendedArc.EndAngle, Math.PI))

        check("Arc stationary angle preserved",
          near(extendedArc.StartAngle, 0.0R))

        check("Arc center preserved",
          near(extendedArc.CenterD.X, 10.0R) AndAlso
          near(extendedArc.CenterD.Y, 10.0R))

        check("Arc radius preserved",
          near(extendedArc.Radius, 2.0R))

        check("Arc direction preserved",
          Not extendedArc.IsClockwise)

        check("Arc feature ID preserved",
          arcContour.ID = arcID)

        check("Original arc unchanged",
          near(originalArc.EndAngle, Math.PI / 2.0R))

        check("Separate-contour pair Undo succeeds",
          history.Undo())

        check("Undo restores both contour paths",
          contour.Path Is pairPath AndAlso
          arcContour.Path Is originalArcPath)

        check("Separate-contour pair Redo succeeds",
          history.Redo())

        check("Redo restores both replacement paths",
          contour.Path Is extendedLinePath AndAlso
          arcContour.Path Is extendedArcPath)

        '--------------------------------------------
        ' Invalid arc request must reject entire pair.
        '--------------------------------------------

        changes.Clear()

        changes.Add((contour, 0, False, 9.0R, 0.0R))
        changes.Add((arcContour, 0, False, 10.0R, 10.0R))

        check("Invalid arc rejects entire pair",
          Not TrimExtendManufacturingGeometryWithUndo(
              history,
              geometry,
              changes,
              tolerance))

        check("Rejected pair preserves both paths",
          contour.Path Is extendedLinePath AndAlso
          arcContour.Path Is extendedArcPath)

        '--------------------------------------------
        ' Duplicate segment request.
        '--------------------------------------------

        changes.Clear()

        changes.Add((contour, 0, False, 9.0R, 0.0R))
        changes.Add((contour, 0, True, -1.0R, 0.0R))

        check("Duplicate segment request rejected",
          Not TrimExtendManufacturingGeometryWithUndo(
              history,
              geometry,
              changes,
              tolerance))

        check("Duplicate request preserves path",
          contour.Path Is extendedLinePath)

        '--------------------------------------------
        ' Invalid segment index.
        '--------------------------------------------

        changes.Clear()

        changes.Add((contour, 99, False, 9.0R, 0.0R))

        check("Invalid segment index rejected",
          Not TrimExtendManufacturingGeometryWithUndo(
              history,
              geometry,
              changes,
              tolerance))

        '--------------------------------------------
        ' Contour outside supplied geometry.
        '--------------------------------------------

        Dim outsideContour As New ContourFeature With {
        .Path = originalPath,
        .IsLogicallyClosed = True
    }

        changes.Clear()

        changes.Add((outsideContour, 0, False, 2.0R, 0.0R))

        check("Outside contour rejected",
          Not TrimExtendManufacturingGeometryWithUndo(
              history,
              geometry,
              changes,
              tolerance))

        check("Outside contour remains unchanged",
          outsideContour.Path Is originalPath AndAlso
          outsideContour.IsLogicallyClosed)

        check("Unselected shared contour still unchanged",
          sharedContour.Path Is originalPath AndAlso
          sharedContour.IsLogicallyClosed)

        check("Manufacturing geometry count preserved",
          geometry.Count = 3)

        Debug.WriteLine("------------------------------------")
        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("====================================")

    End Sub

    Public Sub TestTrimExtendCombinedGeometry()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
        Sub(description, condition)

            If condition Then
                passed += 1
                Debug.WriteLine("PASS | " & description)
            Else
                failed += 1
                Debug.WriteLine("FAIL | " & description)
            End If

        End Sub

        Debug.WriteLine(
        "===== COMBINED TRIM/EXTEND TEST =====")

        Const tolerance As Double = 0.000001R

        '------------------------------------------
        ' PartGeo test geometry.
        '------------------------------------------
        Dim startPoint As New GeoPoint With {
        .X = 0.0R,
        .Y = 0.0R
    }

        Dim endPoint As New GeoPoint With {
        .X = 4.0R,
        .Y = 0.0R
    }

        Dim line As New GeoLine With {
        .StartPoint = startPoint,
        .EndPoint = endPoint
    }

        Dim originalLineID As Integer = line.ID

        Dim geometry As New List(Of GeoEntity) From {
        line
    }

        Dim profiles As New List(Of GeoProfile)

        '------------------------------------------
        ' ManufacturingGeo test geometry.
        '------------------------------------------
        Dim originalSegment As New LineSegment2D(
        New PointD(2.0R, 1.0R),
        New PointD(2.0R, 4.0R))

        Dim originalPath As New Path2D

        originalPath.Add(originalSegment)

        Dim contour As New ContourFeature With {
        .Path = originalPath,
        .IsLogicallyClosed = False,
        .ToolSetupMemberID = 101,
        .ToolIndexAngle = 90.0R,
        .OverLap = 0.125R,
        .DOff = 1
    }

        Dim originalContourID As Integer = contour.ID

        Dim manufacturingGeometry As New List(
        Of MachiningFeature) From {
        contour
    }

        Dim history As New UndoRedoHistory

        Dim partChanges As New List(Of (
        Entity As GeoEntity,
        MoveStart As Boolean,
        TargetX As Double,
        TargetY As Double))

        Dim manufacturingChanges As New List(Of (
        Contour As ContourFeature,
        SegmentIndex As Integer,
        MoveStart As Boolean,
        TargetX As Double,
        TargetY As Double))

        '------------------------------------------
        ' Both solutions unchanged.
        '------------------------------------------
        check("Both unchanged produces no edit",
          Not TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        check("Both unchanged produces no Undo",
          Not history.CanUndo)

        '------------------------------------------
        ' Valid mixed geometry operation.
        '
        ' PartGeo: trim end to (2,0).
        ' ManufacturingGeo: extend start to (2,0).
        '------------------------------------------
        partChanges.Add((line, False, 2.0R, 0.0R))

        manufacturingChanges.Add(
        (contour, 0, True, 2.0R, 0.0R))

        check("Mixed Trim/Extend accepted",
          TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        Dim modifiedPath As IPath2D = contour.Path

        check("PartGeo endpoint modified",
          Math.Abs(line.EndPoint.X - 2.0R) <= tolerance AndAlso
          Math.Abs(line.EndPoint.Y) <= tolerance)

        check("PartGeo stationary endpoint preserved",
          Object.ReferenceEquals(
              line.StartPoint, startPoint))

        check("PartGeo ID preserved",
          line.ID = originalLineID)

        check("ManufacturingGeo path replaced",
          Not Object.ReferenceEquals(
              contour.Path, originalPath))

        check("ManufacturingGeo endpoint modified",
          Math.Abs(
              contour.Path.Segments.First().StartPointD.X -
              2.0R) <= tolerance AndAlso
          Math.Abs(
              contour.Path.Segments.First().StartPointD.Y) <=
              tolerance)

        check("ManufacturingGeo stationary endpoint preserved",
          Math.Abs(
              contour.Path.Segments.First().EndPointD.X -
              2.0R) <= tolerance AndAlso
          Math.Abs(
              contour.Path.Segments.First().EndPointD.Y -
              4.0R) <= tolerance)

        check("Original manufacturing segment unchanged",
          Math.Abs(originalSegment.StartPointD.Y -
                   1.0R) <= tolerance)

        check("ManufacturingGeo ID preserved",
          contour.ID = originalContourID)

        check("Tool assignment preserved",
          contour.ToolSetupMemberID = 101)

        check("Overlap preserved",
          Math.Abs(contour.OverLap - 0.125R) <= tolerance)

        check("DOff preserved",
          contour.DOff = 1)

        check("Mixed operation creates Undo",
          history.CanUndo)

        '------------------------------------------
        ' Combined Undo.
        '------------------------------------------
        check("Combined Undo succeeds",
          history.Undo())

        check("Undo restores PartGeo coordinates",
          Math.Abs(line.EndPoint.X - 4.0R) <= tolerance)

        check("Undo restores PartGeo endpoint reference",
          Object.ReferenceEquals(
              line.EndPoint, endPoint))

        check("Undo restores ManufacturingGeo path",
          Object.ReferenceEquals(
              contour.Path, originalPath))

        check("Only one Undo transaction created",
          Not history.CanUndo)

        check("Combined Redo available",
          history.CanRedo)

        '------------------------------------------
        ' Combined Redo.
        '------------------------------------------
        check("Combined Redo succeeds",
          history.Redo())

        check("Redo restores PartGeo modification",
          Math.Abs(line.EndPoint.X - 2.0R) <= tolerance)

        check("Redo restores ManufacturingGeo modification",
          Object.ReferenceEquals(
              contour.Path, modifiedPath))

        check("Only one Redo transaction created",
          Not history.CanRedo)

        '------------------------------------------
        ' Restore original state.
        '------------------------------------------
        check("Restore original geometry",
          history.Undo())

        history = New UndoRedoHistory

        '------------------------------------------
        ' Valid PartGeo, invalid ManufacturingGeo.
        '
        ' PartGeo must be rolled back.
        '------------------------------------------
        manufacturingChanges.Clear()

        manufacturingChanges.Add(
        (contour, 0, True, 3.0R, 0.0R))

        check("Invalid ManufacturingGeo rejects mixed edit",
          Not TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        check("Rejected mixed edit restores PartGeo",
          Math.Abs(line.EndPoint.X - 4.0R) <= tolerance)

        check("Rejected mixed edit restores endpoint reference",
          Object.ReferenceEquals(
              line.EndPoint, endPoint))

        check("Rejected mixed edit preserves manufacturing path",
          Object.ReferenceEquals(
              contour.Path, originalPath))

        check("Rejected mixed edit creates no Undo",
          Not history.CanUndo)

        '------------------------------------------
        ' Invalid PartGeo, valid ManufacturingGeo.
        '------------------------------------------
        partChanges.Clear()
        manufacturingChanges.Clear()

        partChanges.Add((line, False, 2.0R, 1.0R))

        manufacturingChanges.Add(
        (contour, 0, True, 2.0R, 0.0R))

        check("Invalid PartGeo rejects mixed edit",
          Not TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        check("Invalid PartGeo remains unchanged",
          Math.Abs(line.EndPoint.X - 4.0R) <= tolerance AndAlso
          Math.Abs(line.EndPoint.Y) <= tolerance)

        check("Valid ManufacturingGeo remains unchanged",
          Object.ReferenceEquals(
              contour.Path, originalPath))

        check("Rejected PartGeo creates no Undo",
          Not history.CanUndo)

        '------------------------------------------
        ' PartGeo modified, ManufacturingGeo unchanged.
        '------------------------------------------
        partChanges.Clear()
        manufacturingChanges.Clear()

        partChanges.Add((line, False, 2.0R, 0.0R))

        check("PartGeo-only combined transaction accepted",
          TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        check("PartGeo-only endpoint modified",
          Math.Abs(line.EndPoint.X - 2.0R) <= tolerance)

        check("PartGeo-only preserves manufacturing path",
          Object.ReferenceEquals(
              contour.Path, originalPath))

        check("PartGeo-only Undo succeeds",
          history.Undo())

        check("PartGeo-only Undo restores endpoint",
          Math.Abs(line.EndPoint.X - 4.0R) <= tolerance)

        check("PartGeo-only creates one transaction",
          Not history.CanUndo)

        history = New UndoRedoHistory

        '------------------------------------------
        ' ManufacturingGeo modified, PartGeo unchanged.
        '------------------------------------------
        partChanges.Clear()

        manufacturingChanges.Add(
        (contour, 0, True, 2.0R, 0.0R))

        check("ManufacturingGeo-only transaction accepted",
          TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        check("ManufacturingGeo-only preserves PartGeo",
          Math.Abs(line.EndPoint.X - 4.0R) <= tolerance)

        check("ManufacturingGeo-only path modified",
          Not Object.ReferenceEquals(
              contour.Path, originalPath))

        check("ManufacturingGeo-only Undo succeeds",
          history.Undo())

        check("ManufacturingGeo-only Undo restores path",
          Object.ReferenceEquals(
              contour.Path, originalPath))

        check("ManufacturingGeo-only creates one transaction",
          Not history.CanUndo)

        '------------------------------------------
        ' Final model integrity.
        '------------------------------------------
        check("PartGeo collection count preserved",
          geometry.Count = 1)

        check("ManufacturingGeo collection count preserved",
          manufacturingGeometry.Count = 1)

        check("PartGeo object identity preserved",
          Object.ReferenceEquals(geometry(0), line))

        check("ManufacturingGeo object identity preserved",
          Object.ReferenceEquals(
              manufacturingGeometry(0), contour))

        Debug.WriteLine("------------------------------------")
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub

    Public Sub TestTrimExtendCombinedArcs()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
        Sub(description, condition)

            If condition Then
                passed += 1
                Debug.WriteLine("PASS | " & description)
            Else
                failed += 1
                Debug.WriteLine("FAIL | " & description)
            End If

        End Sub

        Const tolerance As Double = 0.000001R

        Dim near As Func(Of Double, Double, Boolean) =
        Function(a, b) Math.Abs(a - b) <= tolerance

        Debug.WriteLine(
        "===== COMBINED TRIM/EXTEND ARC TEST =====")

        '------------------------------------------
        ' PartGeo line.
        '------------------------------------------
        Dim line As New GeoLine With {
        .StartPoint = New GeoPoint With {
            .X = -4.0R,
            .Y = 0.0R
        },
        .EndPoint = New GeoPoint With {
            .X = -1.0R,
            .Y = 0.0R
        }
    }

        Dim lineID As Integer = line.ID

        '------------------------------------------
        ' PartGeo arc.
        ' Center=(0,0), Radius=2
        ' CCW from 0 to 90 degrees.
        '------------------------------------------
        Dim arcCenter As New GeoPoint With {
        .X = 0.0R,
        .Y = 0.0R
    }

        Dim arcStart As New GeoPoint With {
        .X = 2.0R,
        .Y = 0.0R
    }

        Dim arcEnd As New GeoPoint With {
        .X = 0.0R,
        .Y = 2.0R
    }

        Dim arc As New GeoArc With {
        .Center = arcCenter,
        .Radius = 2.0R,
        .StartPoint = arcStart,
        .EndPoint = arcEnd,
        .StartAngle = 0.0R,
        .EndAngle = 90.0R,
        .IsClockwise = False
    }

        Dim arcID As Integer = arc.ID

        Dim geometry As New List(Of GeoEntity) From {
        line,
        arc
    }

        Dim profiles As New List(Of GeoProfile)

        '------------------------------------------
        ' ManufacturingGeo arc.
        ' Center=(0,0), Radius=2
        ' CCW from 90 to 135 degrees.
        '------------------------------------------
        Dim manufacturingArc As New ArcSegment2D(
        New PointD(0.0R, 0.0R),
        2.0R,
        Math.PI / 2.0R,
        Math.PI * 0.75R,
        False)

        Dim arcPath As New Path2D
        arcPath.Add(manufacturingArc)

        Dim arcContour As New ContourFeature With {
        .Path = arcPath,
        .IsLogicallyClosed = False,
        .ToolSetupMemberID = 101,
        .ToolIndexAngle = 90.0R,
        .OverLap = 0.125R,
        .DOff = 1
    }

        Dim arcContourID As Integer = arcContour.ID

        '------------------------------------------
        ' ManufacturingGeo line.
        '------------------------------------------
        Dim manufacturingLine As New LineSegment2D(
        New PointD(-4.0R, 0.0R),
        New PointD(-3.0R, 0.0R))

        Dim linePath As New Path2D
        linePath.Add(manufacturingLine)

        Dim lineContour As New ContourFeature With {
        .Path = linePath,
        .IsLogicallyClosed = False
    }

        Dim manufacturingGeometry As New List(
        Of MachiningFeature) From {
        arcContour,
        lineContour
    }

        Dim history As New UndoRedoHistory

        Dim partChanges As New List(Of (
        Entity As GeoEntity,
        MoveStart As Boolean,
        TargetX As Double,
        TargetY As Double))

        Dim manufacturingChanges As New List(Of (
        Contour As ContourFeature,
        SegmentIndex As Integer,
        MoveStart As Boolean,
        TargetX As Double,
        TargetY As Double))

        '==========================================
        ' CASE 1
        ' PartGeo line / ManufacturingGeo arc.
        '
        ' Intersection=(-2,0)
        ' Trim line and extend arc.
        '==========================================
        partChanges.Add(
        (line, False, -2.0R, 0.0R))

        manufacturingChanges.Add(
        (arcContour, 0, False, -2.0R, 0.0R))

        check("PartGeo line / ManufacturingGeo arc accepted",
          TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        Dim modifiedArcPath As IPath2D =
        arcContour.Path

        Dim modifiedArc As ArcSegment2D =
        DirectCast(
            modifiedArcPath.Segments.First(),
            ArcSegment2D)

        check("PartGeo line trimmed",
          near(line.EndPoint.X, -2.0R) AndAlso
          near(line.EndPoint.Y, 0.0R))

        check("ManufacturingGeo arc extended",
          near(modifiedArc.EndAngle, Math.PI))

        check("ManufacturingGeo arc endpoint",
          near(modifiedArc.EndPointD.X, -2.0R) AndAlso
          near(modifiedArc.EndPointD.Y, 0.0R))

        check("ManufacturingGeo arc center preserved",
          near(modifiedArc.CenterD.X, 0.0R) AndAlso
          near(modifiedArc.CenterD.Y, 0.0R))

        check("ManufacturingGeo arc radius preserved",
          near(modifiedArc.Radius, 2.0R))

        check("ManufacturingGeo arc direction preserved",
          Not modifiedArc.IsClockwise)

        check("ManufacturingGeo stationary angle preserved",
          near(modifiedArc.StartAngle, Math.PI / 2.0R))

        check("Original manufacturing arc unchanged",
          near(manufacturingArc.EndAngle,
               Math.PI * 0.75R))

        check("Unselected PartGeo arc unchanged",
          near(arc.EndAngle, 90.0R))

        check("Unselected manufacturing line unchanged",
          Object.ReferenceEquals(
              lineContour.Path, linePath))

        check("Mixed line/arc Undo succeeds",
          history.Undo())

        check("Undo restores PartGeo line",
          near(line.EndPoint.X, -1.0R))

        check("Undo restores manufacturing arc path",
          Object.ReferenceEquals(
              arcContour.Path, arcPath))

        check("Mixed line/arc single Undo",
          Not history.CanUndo)

        check("Mixed line/arc Redo succeeds",
          history.Redo())

        check("Redo restores PartGeo line",
          near(line.EndPoint.X, -2.0R))

        check("Redo restores manufacturing arc path",
          Object.ReferenceEquals(
              arcContour.Path, modifiedArcPath))

        check("Restore Case 1 geometry",
          history.Undo())

        history = New UndoRedoHistory

        '==========================================
        ' CASE 2
        ' PartGeo arc / ManufacturingGeo line.
        '
        ' Intersection=(-2,0)
        ' Extend both.
        '==========================================
        partChanges.Clear()
        manufacturingChanges.Clear()

        partChanges.Add(
        (arc, False, -2.0R, 0.0R))

        manufacturingChanges.Add(
        (lineContour, 0, False, -2.0R, 0.0R))

        check("PartGeo arc / ManufacturingGeo line accepted",
          TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        Dim modifiedLinePath As IPath2D =
        lineContour.Path

        check("PartGeo arc extended",
          near(arc.EndAngle, 180.0R))

        check("PartGeo arc endpoint",
          near(arc.EndPoint.X, -2.0R) AndAlso
          near(arc.EndPoint.Y, 0.0R))

        check("PartGeo arc stationary angle preserved",
          near(arc.StartAngle, 0.0R))

        check("PartGeo arc stationary endpoint preserved",
          Object.ReferenceEquals(
              arc.StartPoint, arcStart))

        check("PartGeo arc center preserved",
          Object.ReferenceEquals(
              arc.Center, arcCenter) AndAlso
          near(arc.Center.X, 0.0R) AndAlso
          near(arc.Center.Y, 0.0R))

        check("PartGeo arc radius preserved",
          near(arc.Radius, 2.0R))

        check("PartGeo arc direction preserved",
          Not arc.IsClockwise)

        check("ManufacturingGeo line extended",
          near(
              modifiedLinePath.Segments.First().EndPointD.X,
              -2.0R))

        check("Mixed arc/line Undo succeeds",
          history.Undo())

        check("Undo restores PartGeo arc angle",
          near(arc.EndAngle, 90.0R))

        check("Undo restores PartGeo arc endpoint",
          Object.ReferenceEquals(
              arc.EndPoint, arcEnd) AndAlso
          near(arc.EndPoint.X, 0.0R) AndAlso
          near(arc.EndPoint.Y, 2.0R))

        check("Undo restores manufacturing line path",
          Object.ReferenceEquals(
              lineContour.Path, linePath))

        check("Mixed arc/line single Undo",
          Not history.CanUndo)

        check("Mixed arc/line Redo succeeds",
          history.Redo())

        check("Redo restores PartGeo arc angle",
          near(arc.EndAngle, 180.0R))

        check("Redo restores manufacturing line path",
          Object.ReferenceEquals(
              lineContour.Path, modifiedLinePath))

        check("Restore Case 2 geometry",
          history.Undo())

        history = New UndoRedoHistory

        '==========================================
        ' CASE 3
        ' PartGeo arc / ManufacturingGeo arc.
        '
        ' Use a different supporting circle.
        ' Center=(-2,2), Radius=2.
        ' CW from 180 to 270 degrees.
        '
        ' Intersection=(-2,0).
        ' PartGeo arc extends to 180 degrees.
        ' ManufacturingGeo arc extends to 360
        ' degrees at its start, producing a
        ' clockwise quarter-circle.
        '==========================================
        Dim secondManufacturingArc As New ArcSegment2D(
        New PointD(-2.0R, 2.0R),
        2.0R,
        Math.PI,
        Math.PI / 2.0R,
        True)

        Dim secondArcPath As New Path2D
        secondArcPath.Add(secondManufacturingArc)

        Dim secondArcContour As New ContourFeature With {
        .Path = secondArcPath,
        .IsLogicallyClosed = False
    }

        manufacturingGeometry.Add(secondArcContour)

        Dim secondArcID As Integer =
        secondArcContour.ID

        partChanges.Clear()
        manufacturingChanges.Clear()

        partChanges.Add(
        (arc, False, -2.0R, 0.0R))

        manufacturingChanges.Add(
        (secondArcContour, 0, True, -2.0R, 0.0R))

        check("Mixed arc/arc transaction accepted",
          TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        Dim secondModifiedPath As IPath2D =
        secondArcContour.Path

        Dim secondModifiedArc As ArcSegment2D =
        DirectCast(
            secondModifiedPath.Segments.First(),
            ArcSegment2D)

        check("Mixed arc/arc PartGeo endpoint",
          near(arc.EndPoint.X, -2.0R) AndAlso
          near(arc.EndPoint.Y, 0.0R))

        check("Mixed arc/arc ManufacturingGeo endpoint",
          near(secondModifiedArc.StartPointD.X, -2.0R) AndAlso
          near(secondModifiedArc.StartPointD.Y, 0.0R))

        check("Mixed arc/arc clockwise direction preserved",
          secondModifiedArc.IsClockwise)

        check("Mixed arc/arc stationary angle preserved",
          near(secondModifiedArc.EndAngle,
               Math.PI / 2.0R))

        check("Mixed arc/arc center preserved",
          near(secondModifiedArc.CenterD.X, -2.0R) AndAlso
          near(secondModifiedArc.CenterD.Y, 2.0R))

        check("Mixed arc/arc radius preserved",
          near(secondModifiedArc.Radius, 2.0R))

        check("Mixed arc/arc Undo succeeds",
          history.Undo())

        check("Mixed arc/arc Undo restores PartGeo",
          near(arc.EndAngle, 90.0R))

        check("Mixed arc/arc Undo restores manufacturing path",
          Object.ReferenceEquals(
              secondArcContour.Path, secondArcPath))

        check("Mixed arc/arc single Undo",
          Not history.CanUndo)

        check("Mixed arc/arc Redo succeeds",
          history.Redo())

        check("Mixed arc/arc Redo restores PartGeo",
          near(arc.EndAngle, 180.0R))

        check("Mixed arc/arc Redo restores manufacturing path",
          Object.ReferenceEquals(
              secondArcContour.Path, secondModifiedPath))

        check("Restore Case 3 geometry",
          history.Undo())

        '------------------------------------------
        ' Final identity and metadata checks.
        '------------------------------------------
        check("PartGeo line ID preserved",
          line.ID = lineID)

        check("PartGeo arc ID preserved",
          arc.ID = arcID)

        check("ManufacturingGeo arc ID preserved",
          arcContour.ID = arcContourID)

        check("Second manufacturing arc ID preserved",
          secondArcContour.ID = secondArcID)

        check("Tool assignment preserved",
          arcContour.ToolSetupMemberID = 101)

        check("Tool index angle preserved",
          arcContour.ToolIndexAngle.HasValue AndAlso
          near(arcContour.ToolIndexAngle.Value, 90.0R))

        check("Overlap preserved",
          near(arcContour.OverLap, 0.125R))

        check("DOff preserved",
          arcContour.DOff = 1)

        check("PartGeo collection count preserved",
          geometry.Count = 2)

        check("ManufacturingGeo collection count preserved",
          manufacturingGeometry.Count = 3)

        Debug.WriteLine("------------------------------------")
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub


    Public Sub TestTrimExtendCombinedIntegrity()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
        Sub(description, condition)

            If condition Then
                passed += 1
                Debug.WriteLine("PASS | " & description)
            Else
                failed += 1
                Debug.WriteLine("FAIL | " & description)
            End If

        End Sub

        Const tolerance As Double = 0.000001R

        Dim near As Func(Of Double, Double, Boolean) =
        Function(a, b) Math.Abs(a - b) <= tolerance

        Debug.WriteLine(
        "===== COMBINED TRIM/EXTEND INTEGRITY TEST =====")

        '==========================================
        ' Closed PartGeo rectangle.
        '==========================================
        Dim p1 As New GeoPoint With {.X = 0, .Y = 0}
        Dim p2 As New GeoPoint With {.X = 4, .Y = 0}
        Dim p3 As New GeoPoint With {.X = 4, .Y = 3}
        Dim p4 As New GeoPoint With {.X = 0, .Y = 3}

        Dim l1 As New GeoLine With {
        .StartPoint = p1,
        .EndPoint = p2
    }

        Dim l2 As New GeoLine With {
        .StartPoint = p2,
        .EndPoint = p3
    }

        Dim l3 As New GeoLine With {
        .StartPoint = p3,
        .EndPoint = p4
    }

        Dim l4 As New GeoLine With {
        .StartPoint = p4,
        .EndPoint = p1
    }

        Dim geometry As New List(Of GeoEntity) From {
        l1, l2, l3, l4
    }

        Dim profile As New GeoProfile

        For Each entity In geometry

            profile.Entities.Add(entity)

            profile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = entity,
                .Reversed = False
            })

        Next

        UpdateProfileGeometry(profile, tolerance)

        Dim originalArea As Double = profile.SignedArea

        Dim profiles As New List(Of GeoProfile) From {
        profile
    }

        '==========================================
        ' Closed ManufacturingGeo rectangle.
        '==========================================
        Dim m1 As New LineSegment2D(
        New PointD(2, -2),
        New PointD(6, -2))

        Dim m2 As New LineSegment2D(
        New PointD(6, -2),
        New PointD(6, 2))

        Dim m3 As New LineSegment2D(
        New PointD(6, 2),
        New PointD(2, 2))

        Dim m4 As New LineSegment2D(
        New PointD(2, 2),
        New PointD(2, -2))

        Dim originalPath As New Path2D

        originalPath.Add(m1)
        originalPath.Add(m2)
        originalPath.Add(m3)
        originalPath.Add(m4)

        Dim contour As New ContourFeature With {
        .Path = originalPath,
        .IsLogicallyClosed = True,
        .ToolSetupMemberID = 101,
        .ToolIndexAngle = 90.0R,
        .OverLap = 0.125R,
        .DOff = 1
    }

        Dim originalContourID As Integer = contour.ID
        Dim originalLineID As Integer = l1.ID

        Dim manufacturingGeometry As New List(
        Of MachiningFeature) From {
        contour
    }

        Dim history As New UndoRedoHistory

        Dim partChanges As New List(Of (
        Entity As GeoEntity,
        MoveStart As Boolean,
        TargetX As Double,
        TargetY As Double))

        Dim manufacturingChanges As New List(Of (
        Contour As ContourFeature,
        SegmentIndex As Integer,
        MoveStart As Boolean,
        TargetX As Double,
        TargetY As Double))

        '==========================================
        ' CASE 1
        ' Verify original model state.
        '==========================================
        check("Original PartGeo profile closed",
          profile.IsClosed)

        check("Original PartGeo profile area",
          near(Math.Abs(originalArea), 12.0R))

        check("Original PartGeo endpoint shared",
          Object.ReferenceEquals(
              l1.EndPoint, l2.StartPoint))

        check("Original manufacturing path closed",
          originalPath.IsClosed)

        check("Original manufacturing logical closure",
          contour.IsLogicallyClosed)

        '==========================================
        ' CASE 2
        ' Valid mixed transaction.
        '
        ' Both entities trimmed to (2,0).
        ' Both profiles become open.
        '==========================================
        partChanges.Add(
        (l1, False, 2.0R, 0.0R))

        manufacturingChanges.Add(
        (contour, 3, False, 2.0R, 0.0R))

        check("Mixed profile modification accepted",
          TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        Dim modifiedEndpoint As GeoPoint = l1.EndPoint
        Dim modifiedPath As IPath2D = contour.Path

        check("PartGeo profile becomes open",
          Not profile.IsClosed)

        check("Open PartGeo profile area reset",
          near(profile.SignedArea, 0.0R))

        check("Modified shared endpoint separated",
          Not Object.ReferenceEquals(
              l1.EndPoint, p2))

        check("Modified endpoint coordinates",
          near(l1.EndPoint.X, 2.0R) AndAlso
          near(l1.EndPoint.Y, 0.0R))

        check("Unselected neighbor retains shared point",
          Object.ReferenceEquals(
              l2.StartPoint, p2))

        check("Unselected neighbor coordinates preserved",
          near(p2.X, 4.0R) AndAlso
          near(p2.Y, 0.0R))

        check("PartGeo profile membership preserved",
          profile.Entities.Count = 4)

        check("PartGeo profile traversal preserved",
          profile.Segments.Count = 4 AndAlso
          Object.ReferenceEquals(
              profile.Segments(0).Entity, l1))

        check("Manufacturing path becomes open",
          Not contour.Path.IsClosed)

        check("Manufacturing logical closure updated",
          Not contour.IsLogicallyClosed)

        check("Manufacturing segment count preserved",
          contour.Path.Segments.Count() = 4)

        check("Unmodified manufacturing segments preserved",
          Object.ReferenceEquals(
              contour.Path.Segments.ElementAt(0), m1) AndAlso
          Object.ReferenceEquals(
              contour.Path.Segments.ElementAt(1), m2) AndAlso
          Object.ReferenceEquals(
              contour.Path.Segments.ElementAt(2), m3))

        '==========================================
        ' CASE 3
        ' Undo and Redo restore both domains.
        '==========================================
        check("Mixed profile Undo succeeds",
          history.Undo())

        check("Undo restores shared endpoint",
          Object.ReferenceEquals(l1.EndPoint, p2) AndAlso
          Object.ReferenceEquals(l2.StartPoint, p2))

        check("Undo restores PartGeo closure",
          profile.IsClosed)

        check("Undo restores signed area",
          near(profile.SignedArea, originalArea))

        check("Undo restores manufacturing path",
          Object.ReferenceEquals(
              contour.Path, originalPath))

        check("Undo restores manufacturing closure",
          contour.IsLogicallyClosed)

        check("Mixed profile single Undo",
          Not history.CanUndo)

        check("Mixed profile Redo succeeds",
          history.Redo())

        check("Redo restores separated endpoint",
          Object.ReferenceEquals(
              l1.EndPoint, modifiedEndpoint))

        check("Redo restores open PartGeo profile",
          Not profile.IsClosed)

        check("Redo restores open manufacturing path",
          Object.ReferenceEquals(
              contour.Path, modifiedPath) AndAlso
          Not contour.IsLogicallyClosed)

        check("Restore original state",
          history.Undo())

        '==========================================
        ' CASE 4
        ' Rejected mixed transaction.
        '
        ' PartGeo modification is valid.
        ' Manufacturing modification is invalid.
        '
        ' Existing Redo must remain available.
        '==========================================
        manufacturingChanges.Clear()

        manufacturingChanges.Add(
        (contour, 3, False, 3.0R, 0.0R))

        check("Invalid mixed transaction rejected",
          Not TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        check("Rollback restores original endpoint reference",
          Object.ReferenceEquals(
              l1.EndPoint, p2))

        check("Rollback restores shared endpoint relationship",
          Object.ReferenceEquals(
              l1.EndPoint, l2.StartPoint))

        check("Rollback restores original coordinates",
          near(p2.X, 4.0R) AndAlso
          near(p2.Y, 0.0R))

        check("Rollback restores profile closure",
          profile.IsClosed)

        check("Rollback restores profile signed area",
          near(profile.SignedArea, originalArea))

        check("Rollback preserves profile membership",
          profile.Entities.Count = 4 AndAlso
          profile.Segments.Count = 4)

        check("Rollback preserves manufacturing path",
          Object.ReferenceEquals(
              contour.Path, originalPath))

        check("Rollback preserves manufacturing closure",
          contour.IsLogicallyClosed)

        check("Rejected transaction creates no Undo",
          Not history.CanUndo)

        check("Rejected transaction preserves existing Redo",
          history.CanRedo)

        check("Existing Redo remains executable",
          history.Redo())

        check("Existing Redo restores original modified endpoint",
          Object.ReferenceEquals(
              l1.EndPoint, modifiedEndpoint))

        check("Existing Redo restores original modified path",
          Object.ReferenceEquals(
              contour.Path, modifiedPath))

        check("Restore after rollback verification",
          history.Undo())

        history = New UndoRedoHistory

        '==========================================
        ' CASE 5
        ' Two PartGeo modifications through the
        ' combined transaction entry point.
        '==========================================
        partChanges.Clear()
        manufacturingChanges.Clear()

        partChanges.Add(
        (l1, False, 2.0R, 0.0R))

        partChanges.Add(
        (l2, True, 4.0R, 1.0R))

        check("Two PartGeo modifications accepted",
          TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        check("First PartGeo modification applied",
          near(l1.EndPoint.X, 2.0R) AndAlso
          near(l1.EndPoint.Y, 0.0R))

        check("Second PartGeo modification applied",
          near(l2.StartPoint.X, 4.0R) AndAlso
          near(l2.StartPoint.Y, 1.0R))

        check("Different destinations separate shared point",
          Not Object.ReferenceEquals(
              l1.EndPoint, l2.StartPoint))

        check("Two PartGeo modifications open profile",
          Not profile.IsClosed)

        check("Two PartGeo modifications preserve manufacturing",
          Object.ReferenceEquals(
              contour.Path, originalPath))

        check("Two PartGeo modifications Undo succeeds",
          history.Undo())

        check("Undo restores both shared endpoint references",
          Object.ReferenceEquals(l1.EndPoint, p2) AndAlso
          Object.ReferenceEquals(l2.StartPoint, p2))

        check("Undo restores PartGeo profile closure and area",
          profile.IsClosed AndAlso
          near(profile.SignedArea, originalArea))

        check("Two PartGeo modifications single Undo",
          Not history.CanUndo)

        check("Two PartGeo modifications Redo succeeds",
          history.Redo())

        check("Redo restores both PartGeo modifications",
          near(l1.EndPoint.X, 2.0R) AndAlso
          near(l2.StartPoint.Y, 1.0R))

        check("Restore PartGeo original state",
          history.Undo())

        history = New UndoRedoHistory

        '==========================================
        ' CASE 6
        ' Two ManufacturingGeo modifications
        ' within the same contour.
        '==========================================
        partChanges.Clear()
        manufacturingChanges.Clear()

        manufacturingChanges.Add(
        (contour, 0, False, 5.0R, -2.0R))

        manufacturingChanges.Add(
        (contour, 1, True, 6.0R, -1.0R))

        check("Two manufacturing modifications accepted",
          TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        Dim sameContourModifiedPath As IPath2D =
        contour.Path

        check("First manufacturing modification applied",
          near(
              contour.Path.Segments.ElementAt(0).
                  EndPointD.X,
              5.0R))

        check("Second manufacturing modification applied",
          near(
              contour.Path.Segments.ElementAt(1).
                  StartPointD.Y,
              -1.0R))

        check("Same contour segment count preserved",
          contour.Path.Segments.Count() = 4)

        check("Remaining manufacturing segments preserved",
          Object.ReferenceEquals(
              contour.Path.Segments.ElementAt(2), m3) AndAlso
          Object.ReferenceEquals(
              contour.Path.Segments.ElementAt(3), m4))

        check("Same contour logical closure updated",
          Not contour.IsLogicallyClosed)

        check("Manufacturing-only preserves PartGeo closure",
          profile.IsClosed)

        check("Manufacturing-only preserves shared endpoint",
          Object.ReferenceEquals(l1.EndPoint, p2) AndAlso
          Object.ReferenceEquals(l2.StartPoint, p2))

        check("Two manufacturing modifications Undo succeeds",
          history.Undo())

        check("Undo restores original manufacturing path",
          Object.ReferenceEquals(
              contour.Path, originalPath))

        check("Undo restores manufacturing logical closure",
          contour.IsLogicallyClosed)

        check("Two manufacturing modifications single Undo",
          Not history.CanUndo)

        check("Two manufacturing modifications Redo succeeds",
          history.Redo())

        check("Redo restores complete modified path",
          Object.ReferenceEquals(
              contour.Path, sameContourModifiedPath))

        check("Restore manufacturing original state",
          history.Undo())

        '==========================================
        ' CASE 7
        ' Reject more than two modifications.
        ' Preserve existing Redo.
        '==========================================
        partChanges.Add(
        (l1, False, 2.0R, 0.0R))

        check("Three modifications rejected",
          Not TrimExtendGeometryWithUndo(
              history,
              geometry,
              profiles,
              manufacturingGeometry,
              partChanges,
              manufacturingChanges,
              tolerance))

        check("Excess modifications preserve PartGeo",
          Object.ReferenceEquals(
              l1.EndPoint, p2) AndAlso
          profile.IsClosed)

        check("Excess modifications preserve ManufacturingGeo",
          Object.ReferenceEquals(
              contour.Path, originalPath) AndAlso
          contour.IsLogicallyClosed)

        check("Excess modifications create no Undo",
          Not history.CanUndo)

        check("Excess modifications preserve existing Redo",
          history.CanRedo)

        '==========================================
        ' Final model integrity.
        '==========================================
        check("PartGeo entity ID preserved",
          l1.ID = originalLineID)

        check("Manufacturing feature ID preserved",
          contour.ID = originalContourID)

        check("PartGeo collection count preserved",
          geometry.Count = 4)

        check("Manufacturing collection count preserved",
          manufacturingGeometry.Count = 1)

        check("Profile object identity preserved",
          Object.ReferenceEquals(
              profiles(0), profile))

        check("Manufacturing object identity preserved",
          Object.ReferenceEquals(
              manufacturingGeometry(0), contour))

        check("Tool assignment preserved",
          contour.ToolSetupMemberID = 101)

        check("Tool index angle preserved",
          contour.ToolIndexAngle.HasValue AndAlso
          near(contour.ToolIndexAngle.Value, 90.0R))

        check("Overlap preserved",
          near(contour.OverLap, 0.125R))

        check("DOff preserved",
          contour.DOff = 1)

        Debug.WriteLine("------------------------------------")
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub


    Private Function TranslateAreaClearEntity(
        source As CadEntity,
        deltaX As Double,
        deltaY As Double) As CadEntity

        If source Is Nothing Then
            Return Nothing
        End If

        Dim result As CadEntity = Nothing

        '--------------------------------------------
        ' Copy the geometry before translating.
        ' Protect the original from unintended changes.
        '--------------------------------------------

        If TypeOf source Is CadEntity.CadLine Then

            Dim line As CadEntity.CadLine =
                DirectCast(source, CadEntity.CadLine)

            result = New CadEntity.CadLine With {
                .StartPoint = line.StartPoint,
                .EndPoint = line.EndPoint
            }

        ElseIf TypeOf source Is CadEntity.CadCircle Then

            Dim circle As CadEntity.CadCircle =
                DirectCast(source, CadEntity.CadCircle)

            If Not IsValidMoveNumber(circle.Radius) OrElse
               circle.Radius <= 0.0 Then

                Return Nothing

            End If

            result = New CadEntity.CadCircle With {
                .Center = circle.Center,
                .Radius = circle.Radius
            }

        ElseIf TypeOf source Is CadEntity.CadArc Then

            Dim arc As CadEntity.CadArc =
                DirectCast(source, CadEntity.CadArc)

            If Not IsValidMoveNumber(arc.Radius) OrElse
               Not IsValidMoveNumber(arc.StartAngle) OrElse
               Not IsValidMoveNumber(arc.EndAngle) OrElse
               arc.Radius <= 0.0 Then

                Return Nothing

            End If

            result = New CadEntity.CadArc With {
                .Center = arc.Center,
                .Radius = arc.Radius,
                .StartAngle = arc.StartAngle,
                .EndAngle = arc.EndAngle,
                .IsClockwise = arc.IsClockwise
            }

        Else

            Return Nothing

        End If

        ' Preserve common entity attributes.

        result.LayerName = source.LayerName
        result.Color = source.Color
        result.GeometryType = source.GeometryType
        result.IsSelected = source.IsSelected
        result.IsHovered = source.IsHovered

        ' Reuse the existing CAD translation routine.

        result.Translate(deltaX, deltaY)

        '--------------------------------------------
        ' Validate translated geometry.
        '--------------------------------------------

        If TypeOf result Is CadEntity.CadLine Then

            Dim line = DirectCast(result, CadEntity.CadLine)

            If Not IsValidMovePoint(line.StartPoint) OrElse
               Not IsValidMovePoint(line.EndPoint) Then

                Return Nothing

            End If

        ElseIf TypeOf result Is CadEntity.CadCircle Then

            Dim circle = DirectCast(result, CadEntity.CadCircle)

            If Not IsValidMovePoint(circle.Center) Then
                Return Nothing
            End If

        ElseIf TypeOf result Is CadEntity.CadArc Then

            Dim arc = DirectCast(result, CadEntity.CadArc)

            If Not IsValidMovePoint(arc.Center) Then
                Return Nothing
            End If

        End If

        Return result

    End Function


    Private Function IsValidMovePoint(
        point As PointD) As Boolean

        Return IsValidMoveNumber(point.X) AndAlso
               IsValidMoveNumber(point.Y)

    End Function


    Private Function IsValidMoveNumber(
        value As Double) As Boolean

        Return Not Double.IsNaN(value) AndAlso
               Not Double.IsInfinity(value)

    End Function

#End Region


    Public Sub TestManufacturingGeometryMove()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
            Sub(label As String, condition As Boolean)

                If condition Then

                    passed += 1
                    Debug.WriteLine("PASS | " & label)

                Else

                    failed += 1
                    Debug.WriteLine("FAIL | " & label)

                End If

            End Sub

        Dim near As Func(Of Double, Double, Boolean) =
            Function(a, b) Math.Abs(a - b) <= 0.000001R

        Debug.WriteLine("")
        Debug.WriteLine("===== MANUFACTURING GEOMETRY MOVE TEST =====")

        '====================================================
        ' 1. Hole translation.
        '====================================================

        Dim hole As New HoleFeature With {
            .ID = 101,
            .X = 10.0,
            .Y = 20.0,
            .Angle = 45.0,
            .ToolSetupMemberID = 501,
            .SourceGeometryID = 701,
            .FeatureType = MachiningFeatureType.Hole,
            .Description = "Test Hole",
            .IsSelected = True
        }

        Dim parameters = hole.Parameters

        parameters.XMirror = True
        parameters.YMirror = True
        parameters.Centered = True
        parameters.RepeatDirection = HoleRepeatDirection.Y
        parameters.RepeatCount = 5
        parameters.Gap = 2.5
        parameters.Orientation = 30.0
        parameters.CannedCycle = True

        Dim geometry As New List(Of MachiningFeature) From {
            hole
        }

        Dim selection As New List(Of isSelectable) From {
            hole
        }

        check("Hole move accepted",
              MoveManufacturingGeometry(
                  geometry, selection, 5.0, -3.0))

        check("Hole X translated", near(hole.X, 15.0))
        check("Hole Y translated", near(hole.Y, 17.0))
        check("Hole angle preserved", near(hole.Angle, 45.0))
        check("Hole ID preserved", hole.ID = 101)
        check("Tool member preserved", hole.ToolSetupMemberID = 501)
        check("Source geometry preserved", hole.SourceGeometryID = 701)
        check("Description preserved", hole.Description = "Test Hole")
        check("Selection preserved", hole.IsSelected)

        check("Feature type preserved",
              hole.FeatureType = MachiningFeatureType.Hole)

        check("Pattern object preserved",
              Object.ReferenceEquals(parameters, hole.Parameters))

        check("X mirror preserved", hole.Parameters.XMirror)
        check("Y mirror preserved", hole.Parameters.YMirror)
        check("Centered preserved", hole.Parameters.Centered)

        check("Repeat direction preserved",
              hole.Parameters.RepeatDirection = HoleRepeatDirection.Y)

        check("Repeat count preserved",
              hole.Parameters.RepeatCount = 5)

        check("Gap preserved",
              near(hole.Parameters.Gap, 2.5))

        check("Orientation preserved",
              near(hole.Parameters.Orientation, 30.0))

        check("Canned cycle preserved",
              hole.Parameters.CannedCycle)

        '====================================================
        ' 2. Duplicate selection and repeated move.
        '====================================================

        selection.Add(hole)

        check("Duplicate selection accepted",
              MoveManufacturingGeometry(
                  geometry, selection, 2.0, 4.0))

        check("Duplicate selection moves X once",
              near(hole.X, 17.0))

        check("Duplicate selection moves Y once",
              near(hole.Y, 21.0))

        check("Repeated move accepted",
              MoveManufacturingGeometry(
                  geometry, selection, 2.0, 4.0))

        check("Repeated move X", near(hole.X, 19.0))
        check("Repeated move Y", near(hole.Y, 25.0))

        '====================================================
        ' 3. Manufacturing contour.
        '====================================================

        Dim originalPath As New Path2D

        originalPath.Add(
            New LineSegment2D(
                New PointD(-2.0, 0.0),
                New PointD(2.0, 0.0)))

        originalPath.Add(
            New ArcSegment2D(
                New PointD(0.0, 0.0),
                2.0,
                0.0,
                Math.PI,
                False))

        Dim contour As New ContourFeature With {
            .ID = 102,
            .Path = originalPath,
            .OverLap = 0.03,
            .DOff = 2,
            .ToolIndexAngle = 90.0,
            .IsLogicallyClosed = True,
            .ToolSetupMemberID = 502
        }

        geometry.Clear()
        selection.Clear()

        geometry.Add(contour)
        selection.Add(contour)

        check("Original contour closed", originalPath.IsClosed)

        check("Contour move accepted",
              MoveManufacturingGeometry(
                  geometry, selection, 10.0, 15.0))

        Dim movedSegments = contour.Path.Segments.ToList()

        check("Contour segment count", movedSegments.Count = 2)

        Dim movedLine =
            DirectCast(movedSegments(0), LineSegment2D)

        Dim movedArc =
            DirectCast(movedSegments(1), ArcSegment2D)

        check("Contour line start X", near(movedLine.StartPointD.X, 8.0))
        check("Contour line start Y", near(movedLine.StartPointD.Y, 15.0))
        check("Contour line end X", near(movedLine.EndPointD.X, 12.0))
        check("Contour line end Y", near(movedLine.EndPointD.Y, 15.0))
        check("Contour line length preserved", near(movedLine.Length, 4.0))

        check("Contour arc center X", near(movedArc.CenterD.X, 10.0))
        check("Contour arc center Y", near(movedArc.CenterD.Y, 15.0))
        check("Contour arc radius preserved", near(movedArc.Radius, 2.0))
        check("Contour arc start angle", near(movedArc.StartAngle, 0.0))
        check("Contour arc end angle", near(movedArc.EndAngle, Math.PI))
        check("Contour arc direction preserved", Not movedArc.IsClockwise)
        check("Contour arc length preserved", near(movedArc.Length, 2.0 * Math.PI))

        check("Physical closure preserved", contour.Path.IsClosed)
        check("Logical closure preserved", contour.IsLogicallyClosed)
        check("Overlap preserved", near(contour.OverLap, 0.03))
        check("DOff preserved", contour.DOff = 2)
        check("Tool orientation present", contour.ToolIndexAngle.HasValue)
        check("Tool orientation preserved",
              near(contour.ToolIndexAngle.GetValueOrDefault(), 90.0))
        check("Contour ID preserved", contour.ID = 102)
        check("Contour tool member preserved", contour.ToolSetupMemberID = 502)

        check("New path object created",
              Not Object.ReferenceEquals(originalPath, contour.Path))

        check("Original path unchanged",
              near(originalPath.Segments.First().StartPointD.X, -2.0))

        '====================================================
        ' 4. Double precision.
        '====================================================

        Dim precisionPath As New Path2D

        precisionPath.Add(
            New LineSegment2D(
                New PointD(0.0, 0.0),
                New PointD(0.125, 0.0)))

        contour.Path = precisionPath
        contour.IsLogicallyClosed = False

        check("Large coordinate move accepted",
              MoveManufacturingGeometry(
                  geometry, selection, 10000000.0, 10000000.0))

        Dim precisionLine =
            DirectCast(
                contour.Path.Segments.First(),
                LineSegment2D)

        check("Double precision start preserved",
              near(precisionLine.StartPointD.X, 10000000.0))

        check("Double precision end preserved",
              near(precisionLine.EndPointD.X, 10000000.125))

        check("Small line length preserved",
              near(precisionLine.Length, 0.125))

        check("Open contour remains open",
              Not contour.Path.IsClosed)

        check("Logical open state preserved",
              Not contour.IsLogicallyClosed)

        '====================================================
        ' 5. Multiple closed contours and clockwise arcs.
        '====================================================

        Dim multiPath As New Path2D

        multiPath.Add(
            New ArcSegment2D(
                New PointD(0.0, 0.0),
                2.0,
                0.0,
                2.0 * Math.PI,
                False))

        multiPath.Add(
            New ArcSegment2D(
                New PointD(10.0, 0.0),
                3.0,
                2.0 * Math.PI,
                0.0,
                True))

        contour.Path = multiPath
        contour.IsLogicallyClosed = True

        check("Multiple original contours closed",
              multiPath.IsClosed)

        check("Multiple contour move accepted",
              MoveManufacturingGeometry(
                  geometry, selection, -3.0, 8.0))

        check("Multiple contour closure preserved",
              contour.Path.IsClosed)

        Dim secondArc =
            DirectCast(contour.Path.Segments.Last(), ArcSegment2D)

        check("Second contour center X",
              near(secondArc.CenterD.X, 7.0))

        check("Second contour center Y",
              near(secondArc.CenterD.Y, 8.0))

        check("Clockwise direction preserved",
              secondArc.IsClockwise)

        check("Full circle length preserved",
              near(secondArc.Length, 6.0 * Math.PI))

        '====================================================
        ' 6. Area Clear circle.
        '====================================================

        Dim sourceCircle As New CadEntity.CadCircle With {
            .Center = New PointD(12.0, 18.0),
            .Radius = 4.0,
            .LayerName = "TEST",
            .Color = System.Drawing.Color.Blue
        }

        Dim area As New AreaClearFeature With {
            .ID = 103,
            .FeatureType = MachiningFeatureType.AreaClear,
            .ProfileEntity = sourceCircle,
            .Type = AreaClearType.Spiral,
            .IndexAngle = 30.0,
            .Angle = 45.0,
            .StepOverDistance = 0.25,
            .StartPosition = AreaClearStartPosition.FromCenter,
            .CutDirection = AreaClearCutDirection.CW,
            .ToolSetupMemberID = 503
        }

        geometry.Clear()
        selection.Clear()

        geometry.Add(area)
        selection.Add(area)

        check("Area Clear circle move accepted",
              MoveManufacturingGeometry(
                  geometry, selection, 3.0, -8.0))

        Dim movedCircle =
            DirectCast(area.ProfileEntity, CadEntity.CadCircle)

        check("Area Clear center X", near(movedCircle.Center.X, 15.0))
        check("Area Clear center Y", near(movedCircle.Center.Y, 10.0))
        check("Area Clear radius preserved", near(movedCircle.Radius, 4.0))
        check("Area Clear layer preserved", movedCircle.LayerName = "TEST")
        check("Area Clear color preserved", movedCircle.Color = System.Drawing.Color.Blue)
        check("Area Clear ID preserved", area.ID = 103)
        check("Area Clear angle preserved", near(area.Angle, 45.0))
        check("Area Clear index angle preserved", near(area.IndexAngle, 30.0))
        check("Area Clear step-over preserved", near(area.StepOverDistance, 0.25))
        check("Area Clear tool member preserved", area.ToolSetupMemberID = 503)
        check("Area Clear type preserved", area.Type = AreaClearType.Spiral)

        check("Area Clear start position preserved",
              area.StartPosition = AreaClearStartPosition.FromCenter)

        check("Area Clear cut direction preserved",
              area.CutDirection = AreaClearCutDirection.CW)

        check("Area Clear original X unchanged",
              near(sourceCircle.Center.X, 12.0))

        check("Area Clear original Y unchanged",
              near(sourceCircle.Center.Y, 18.0))

        check("Area Clear geometry independently owned",
              Not Object.ReferenceEquals(sourceCircle, area.ProfileEntity))

        '====================================================
        ' 7. Area Clear line and arc translation helpers.
        '====================================================

        Dim cadLine As New CadEntity.CadLine With {
            .StartPoint = New PointD(1.0, 2.0),
            .EndPoint = New PointD(5.0, 6.0)
        }

        Dim resultLine =
            DirectCast(
                TranslateAreaClearEntity(cadLine, 10.0, -10.0),
                CadEntity.CadLine)

        check("CAD line start X", near(resultLine.StartPoint.X, 11.0))
        check("CAD line start Y", near(resultLine.StartPoint.Y, -8.0))
        check("CAD line end X", near(resultLine.EndPoint.X, 15.0))
        check("CAD line end Y", near(resultLine.EndPoint.Y, -4.0))
        check("CAD original line unchanged", near(cadLine.StartPoint.X, 1.0))

        Dim cadArc As New CadEntity.CadArc With {
            .Center = New PointD(5.0, 6.0),
            .Radius = 3.0,
            .StartAngle = 90.0,
            .EndAngle = 180.0,
            .IsClockwise = True
        }

        Dim resultArc =
            DirectCast(
                TranslateAreaClearEntity(cadArc, -2.0, 4.0),
                CadEntity.CadArc)

        check("CAD arc center X", near(resultArc.Center.X, 3.0))
        check("CAD arc center Y", near(resultArc.Center.Y, 10.0))
        check("CAD arc radius preserved", near(resultArc.Radius, 3.0))
        check("CAD arc start angle preserved", near(resultArc.StartAngle, 90.0))
        check("CAD arc end angle preserved", near(resultArc.EndAngle, 180.0))
        check("CAD arc direction preserved", resultArc.IsClockwise)
        check("CAD original arc unchanged", near(cadArc.Center.X, 5.0))

        '====================================================
        ' 8. Mixed manufacturing selection.
        '====================================================

        Dim stationaryHole As New HoleFeature With {
            .ID = 104,
            .X = 100.0,
            .Y = 200.0
        }

        Dim sharedContour As New ContourFeature With {
            .ID = 105,
            .Path = contour.Path
        }

        Dim sharedArea As New AreaClearFeature With {
            .ID = 106,
            .ProfileEntity = area.ProfileEntity
        }

        geometry.Clear()
        selection.Clear()

        geometry.AddRange(
            New MachiningFeature() {
                hole,
                contour,
                area,
                stationaryHole,
                sharedContour,
                sharedArea
            })

        selection.Add(hole)
        selection.Add(contour)
        selection.Add(area)

        check("Mixed manufacturing move accepted",
              MoveManufacturingGeometry(
                  geometry, selection, 1.0, 2.0))

        check("Mixed selection hole X", near(hole.X, 20.0))
        check("Mixed selection hole Y", near(hole.Y, 27.0))

        check("Unselected hole X unchanged",
              near(stationaryHole.X, 100.0))

        check("Unselected hole Y unchanged",
              near(stationaryHole.Y, 200.0))

        check("Unselected shared contour unchanged",
              near(
                  DirectCast(
                      sharedContour.Path.Segments.Last(),
                      ArcSegment2D).CenterD.X,
                  7.0))

        check("Unselected shared area unchanged",
              near(
                  DirectCast(
                      sharedArea.ProfileEntity,
                      CadEntity.CadCircle).Center.X,
                  15.0))

        check("Mixed selection contour moved",
              near(
                  DirectCast(
                      contour.Path.Segments.Last(),
                      ArcSegment2D).CenterD.X,
                  8.0))

        check("Mixed selection area moved",
              near(
                  DirectCast(
                      area.ProfileEntity,
                      CadEntity.CadCircle).Center.X,
                  16.0))

        check("Manufacturing collection count preserved",
              geometry.Count = 6)

        '====================================================
        ' 9. Invalid requests.
        '====================================================

        check("Zero displacement rejected",
              Not MoveManufacturingGeometry(
                  geometry, selection, 0.0, 0.0))

        check("NaN displacement rejected",
              Not MoveManufacturingGeometry(
                  geometry, selection, Double.NaN, 0.0))

        check("Infinite displacement rejected",
              Not MoveManufacturingGeometry(
                  geometry, selection, 0.0, Double.PositiveInfinity))

        check("Missing geometry rejected",
              Not MoveManufacturingGeometry(
                  Nothing, selection, 5.0, 5.0))

        check("Missing selection rejected",
              Not MoveManufacturingGeometry(
                  geometry, Nothing, 5.0, 5.0))

        check("Invalid requests leave hole unchanged",
              near(hole.X, 20.0) AndAlso near(hole.Y, 27.0))

        selection.Clear()

        check("Empty selection rejected",
              Not MoveManufacturingGeometry(
                  geometry, selection, 5.0, 5.0))

        Dim externalHole As New HoleFeature With {
            .X = 300.0,
            .Y = 400.0
        }

        selection.Add(externalHole)

        check("Out-of-scope feature rejected",
              Not MoveManufacturingGeometry(
                  geometry, selection, 5.0, 5.0))

        check("Out-of-scope feature unchanged",
              near(externalHole.X, 300.0) AndAlso
              near(externalHole.Y, 400.0))

        '====================================================
        ' 10. Transaction validation.
        '====================================================

        Dim invalidContour As New ContourFeature With {
            .ID = 107,
            .Path = Nothing
        }

        geometry.Add(invalidContour)

        selection.Clear()
        selection.Add(hole)
        selection.Add(invalidContour)

        check("Mixed invalid selection rejected",
              Not MoveManufacturingGeometry(
                  geometry, selection, 100.0, 100.0))

        check("Valid hole unchanged after rejection",
              near(hole.X, 20.0) AndAlso near(hole.Y, 27.0))

        invalidContour.Path = New Path2D

        check("Empty contour rejected",
              Not MoveManufacturingGeometry(
                  geometry, selection, 100.0, 100.0))

        check("Hole unchanged after empty contour rejection",
              near(hole.X, 20.0) AndAlso near(hole.Y, 27.0))

        Dim unsupported As New MachiningFeature With {
            .ID = 108,
            .FeatureType = MachiningFeatureType.Command
        }

        geometry.Add(unsupported)

        selection.Clear()
        selection.Add(hole)
        selection.Add(unsupported)

        check("Unsupported feature rejected",
              Not MoveManufacturingGeometry(
                  geometry, selection, 100.0, 100.0))

        check("No partial move after unsupported feature",
              near(hole.X, 20.0) AndAlso near(hole.Y, 27.0))

        Dim invalidArea As New AreaClearFeature With {
            .ProfileEntity = Nothing
        }

        geometry.Add(invalidArea)

        selection.Clear()
        selection.Add(hole)
        selection.Add(invalidArea)

        check("Missing Area Clear geometry rejected",
              Not MoveManufacturingGeometry(
                  geometry, selection, 100.0, 100.0))

        check("No partial move after Area Clear rejection",
              near(hole.X, 20.0) AndAlso near(hole.Y, 27.0))

        '====================================================
        ' Results.
        '====================================================

        Debug.WriteLine("")
        Debug.WriteLine("==========================================")
        Debug.WriteLine("MANUFACTURING GEOMETRY MOVE RESULTS")
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("Total:  " & (passed + failed).ToString())
        Debug.WriteLine("==========================================")

    End Sub


    Public Sub TestUndoRedoHistory()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
            Sub(label As String, condition As Boolean)

                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & label)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & label)
                End If

            End Sub

        Dim history As New UndoRedoHistory
        Dim value As Integer = 0

        Debug.WriteLine("")
        Debug.WriteLine("===== UNDO REDO HISTORY TEST =====")

        '====================================================
        ' 1. Initial state.
        '====================================================

        check("Initial Undo unavailable", Not history.CanUndo)
        check("Initial Redo unavailable", Not history.CanRedo)
        check("Initial Undo count", history.UndoCount = 0)
        check("Initial Redo count", history.RedoCount = 0)
        check("Initial Undo description empty",
              history.UndoDescription = String.Empty)
        check("Initial Redo description empty",
              history.RedoDescription = String.Empty)
        check("Initial history not busy", Not history.IsBusy)
        check("Empty Undo rejected", Not history.Undo())
        check("Empty Redo rejected", Not history.Redo())

        '====================================================
        ' 2. Record first operation.
        '====================================================

        value = 10

        check("First operation recorded",
              history.RecordAppliedEdit(
                  "Move 1",
                  Function()
                      value = 0
                      Return True
                  End Function,
                  Function()
                      value = 10
                      Return True
                  End Function))

        check("Recording does not execute an action", value = 10)
        check("Undo available", history.CanUndo)
        check("Redo unavailable", Not history.CanRedo)
        check("Undo count one", history.UndoCount = 1)
        check("Undo description correct",
              history.UndoDescription = "Move 1")

        '====================================================
        ' 3. Undo first operation.
        '====================================================

        check("First Undo accepted", history.Undo())
        check("Previous value restored", value = 0)
        check("Undo stack empty", history.UndoCount = 0)
        check("Redo count one", history.RedoCount = 1)
        check("Undo unavailable after Undo", Not history.CanUndo)
        check("Redo available after Undo", history.CanRedo)
        check("Redo description correct",
              history.RedoDescription = "Move 1")

        '====================================================
        ' 4. Redo first operation.
        '====================================================

        check("First Redo accepted", history.Redo())
        check("Resulting value restored", value = 10)
        check("Undo count restored", history.UndoCount = 1)
        check("Redo stack empty", history.RedoCount = 0)
        check("Undo available after Redo", history.CanUndo)
        check("Redo unavailable after Redo", Not history.CanRedo)

        '====================================================
        ' 5. Multiple operations.
        '====================================================

        value = 20

        check("Second operation recorded",
              history.RecordAppliedEdit(
                  "Move 2",
                  Function()
                      value = 10
                      Return True
                  End Function,
                  Function()
                      value = 20
                      Return True
                  End Function))

        value = 30

        check("Third operation recorded",
              history.RecordAppliedEdit(
                  "Move 3",
                  Function()
                      value = 20
                      Return True
                  End Function,
                  Function()
                      value = 30
                      Return True
                  End Function))

        check("Three Undo entries", history.UndoCount = 3)
        check("Latest operation description",
              history.UndoDescription = "Move 3")

        check("Undo Move 3", history.Undo())
        check("Move 3 previous state", value = 20)

        check("Undo Move 2", history.Undo())
        check("Move 2 previous state", value = 10)

        check("Undo Move 1", history.Undo())
        check("Move 1 previous state", value = 0)

        check("All operations undone", history.UndoCount = 0)
        check("Three Redo entries", history.RedoCount = 3)

        check("Redo Move 1", history.Redo())
        check("Move 1 resulting state", value = 10)

        check("Redo Move 2", history.Redo())
        check("Move 2 resulting state", value = 20)

        check("Redo Move 3", history.Redo())
        check("Move 3 resulting state", value = 30)

        check("All operations redone", history.UndoCount = 3)
        check("No remaining Redo entries", history.RedoCount = 0)

        '====================================================
        ' 6. New edit invalidates Redo.
        '====================================================

        check("Undo before new edit", history.Undo())
        check("Value before new edit", value = 20)
        check("Redo available before new edit", history.CanRedo)

        value = 50

        check("New edit recorded",
              history.RecordAppliedEdit(
                  "New Move",
                  Function()
                      value = 20
                      Return True
                  End Function,
                  Function()
                      value = 50
                      Return True
                  End Function))

        check("New edit clears Redo", history.RedoCount = 0)
        check("Redo unavailable after new edit", Not history.CanRedo)
        check("New edit is latest",
              history.UndoDescription = "New Move")

        check("Undo new edit", history.Undo())
        check("New edit previous state restored", value = 20)

        check("Redo new edit", history.Redo())
        check("New edit resulting state restored", value = 50)

        '====================================================
        ' 7. Invalid history records.
        '====================================================

        check("Undo before invalid record tests", history.Undo())

        Dim undoCountBefore As Integer = history.UndoCount
        Dim redoCountBefore As Integer = history.RedoCount

        check("Empty description rejected",
              Not history.RecordAppliedEdit(
                  "",
                  Function() True,
                  Function() True))

        check("Whitespace description rejected",
              Not history.RecordAppliedEdit(
                  "   ",
                  Function() True,
                  Function() True))

        check("Missing Undo action rejected",
              Not history.RecordAppliedEdit(
                  "Invalid",
                  Nothing,
                  Function() True))

        check("Missing Redo action rejected",
              Not history.RecordAppliedEdit(
                  "Invalid",
                  Function() True,
                  Nothing))

        check("Invalid records preserve Undo history",
              history.UndoCount = undoCountBefore)

        check("Invalid records preserve Redo history",
              history.RedoCount = redoCountBefore)

        '====================================================
        ' 8. Failed Undo restoration.
        '====================================================

        history.Clear()

        value = 100

        Dim allowUndo As Boolean = False

        check("Fallible Undo operation recorded",
              history.RecordAppliedEdit(
                  "Fallible Undo",
                  Function()

                      If Not allowUndo Then Return False

                      value = 0
                      Return True

                  End Function,
                  Function()

                      value = 100
                      Return True

                  End Function))

        check("Failed Undo rejected", Not history.Undo())
        check("Failed Undo leaves value unchanged", value = 100)
        check("Failed Undo preserves Undo entry", history.UndoCount = 1)
        check("Failed Undo creates no Redo entry", history.RedoCount = 0)
        check("History not busy after failed Undo", Not history.IsBusy)

        allowUndo = True

        check("Retry Undo accepted", history.Undo())
        check("Retry Undo restores value", value = 0)

        '====================================================
        ' 9. Failed Redo restoration.
        '====================================================

        history.Clear()

        value = 200

        Dim allowRedo As Boolean = False

        check("Fallible Redo operation recorded",
              history.RecordAppliedEdit(
                  "Fallible Redo",
                  Function()

                      value = 0
                      Return True

                  End Function,
                  Function()

                      If Not allowRedo Then Return False

                      value = 200
                      Return True

                  End Function))

        check("Undo fallible Redo operation", history.Undo())
        check("Failed Redo rejected", Not history.Redo())
        check("Failed Redo leaves value unchanged", value = 0)
        check("Failed Redo preserves Redo entry", history.RedoCount = 1)
        check("Failed Redo creates no Undo entry", history.UndoCount = 0)
        check("History not busy after failed Redo", Not history.IsBusy)

        allowRedo = True

        check("Retry Redo accepted", history.Redo())
        check("Retry Redo restores value", value = 200)

        '====================================================
        ' 10. Reentrant operation protection.
        '====================================================

        history.Clear()

        value = 300

        Dim busyDuringUndo As Boolean
        Dim nestedUndoRejected As Boolean
        Dim nestedRedoRejected As Boolean
        Dim nestedClearRejected As Boolean
        Dim nestedRecordRejected As Boolean

        check("Reentrancy test recorded",
              history.RecordAppliedEdit(
                  "Reentrancy Test",
                  Function()

                      busyDuringUndo = history.IsBusy
                      nestedUndoRejected = Not history.Undo()
                      nestedRedoRejected = Not history.Redo()
                      nestedClearRejected = Not history.Clear()

                      nestedRecordRejected =
                          Not history.RecordAppliedEdit(
                              "Nested Operation",
                              Function() True,
                              Function() True)

                      value = 0

                      Return True

                  End Function,
                  Function()

                      value = 300
                      Return True

                  End Function))

        check("Reentrancy test Undo accepted", history.Undo())
        check("History busy during Undo", busyDuringUndo)
        check("Nested Undo rejected", nestedUndoRejected)
        check("Nested Redo rejected", nestedRedoRejected)
        check("Nested Clear rejected", nestedClearRejected)
        check("Nested Record rejected", nestedRecordRejected)
        check("History no longer busy", Not history.IsBusy)
        check("Reentrancy preserves correct Undo count",
              history.UndoCount = 0)
        check("Reentrancy preserves correct Redo count",
              history.RedoCount = 1)

        '====================================================
        ' 11. Exception recovery.
        '====================================================

        history.Clear()

        check("Exception test recorded",
              history.RecordAppliedEdit(
                  "Exception Test",
                  Function()

                      Throw New InvalidOperationException(
                          "Intentional test exception")

                  End Function,
                  Function() True))

        Dim exceptionCaught As Boolean = False

        Try

            history.Undo()

        Catch ex As InvalidOperationException

            exceptionCaught = True

        End Try

        check("Undo exception propagated", exceptionCaught)
        check("Undo exception preserves history",
              history.UndoCount = 1)
        check("Undo exception creates no Redo entry",
              history.RedoCount = 0)
        check("Busy state reset after Undo exception",
              Not history.IsBusy)

        history.Clear()

        check("Redo exception test recorded",
              history.RecordAppliedEdit(
                  "Redo Exception Test",
                  Function() True,
                  Function()

                      Throw New InvalidOperationException(
                          "Intentional Redo exception")

                  End Function))

        check("Undo before Redo exception", history.Undo())

        exceptionCaught = False

        Try

            history.Redo()

        Catch ex As InvalidOperationException

            exceptionCaught = True

        End Try

        check("Redo exception propagated", exceptionCaught)
        check("Redo exception preserves history",
              history.RedoCount = 1)
        check("Redo exception creates no Undo entry",
              history.UndoCount = 0)
        check("Busy state reset after Redo exception",
              Not history.IsBusy)

        '====================================================
        ' 12. Independent history instances.
        '====================================================

        Dim secondHistory As New UndoRedoHistory

        check("Independent history initially empty",
              secondHistory.UndoCount = 0 AndAlso
              secondHistory.RedoCount = 0)

        check("Independent history record accepted",
              secondHistory.RecordAppliedEdit(
                  "Independent",
                  Function() True,
                  Function() True))

        check("Independent history has one entry",
              secondHistory.UndoCount = 1)

        check("Original history unaffected",
              history.UndoCount = 0 AndAlso
              history.RedoCount = 1)

        '====================================================
        ' 13. Clear history.
        '====================================================

        check("History clear accepted", history.Clear())
        check("Clear removes Undo entries", history.UndoCount = 0)
        check("Clear removes Redo entries", history.RedoCount = 0)
        check("Undo unavailable after Clear", Not history.CanUndo)
        check("Redo unavailable after Clear", Not history.CanRedo)
        check("Undo description cleared",
              history.UndoDescription = String.Empty)
        check("Redo description cleared",
              history.RedoDescription = String.Empty)
        check("Other history unaffected by Clear",
              secondHistory.UndoCount = 1)

        check("Repeated Clear accepted", history.Clear())

        '====================================================
        ' Results.
        '====================================================

        Debug.WriteLine("")
        Debug.WriteLine("==========================================")
        Debug.WriteLine("UNDO REDO HISTORY RESULTS")
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("Total:  " & (passed + failed).ToString())
        Debug.WriteLine("==========================================")

    End Sub




#Region "Move Transaction and Undo/Redo"

    ' One Move transaction for one model scope (one Part / JobSheet).
    ' The caller owns history lifetime and invalidates history when the
    ' model is replaced or edited by a command not yet tracking history.
    Public Function MoveGeometryWithUndo(
        history As UndoRedoHistory,
        geometry As IEnumerable(Of GeoEntity),
        profiles As IEnumerable(Of GeoProfile),
        manufacturingGeometry As IEnumerable(Of MachiningFeature),
        selection As IEnumerable(Of isSelectable),
        deltaX As Double,
        deltaY As Double,
        connectionTolerance As Double) As Boolean

        If history Is Nothing OrElse history.IsBusy OrElse
           selection Is Nothing Then Return False

        If Not IsFinite(deltaX) OrElse Not IsFinite(deltaY) OrElse
           Not IsFinite(connectionTolerance) OrElse
           connectionTolerance < 0.0 Then Return False

        If deltaX = 0.0 AndAlso deltaY = 0.0 Then Return False

        ' Materialize the scope and selection once. No live enumerators
        ' or mutable selection objects are retained by the history.
        Dim entities As New HashSet(Of GeoEntity)
        Dim modelProfiles As New HashSet(Of GeoProfile)
        Dim features As New HashSet(Of MachiningFeature)

        If geometry IsNot Nothing Then
            entities.UnionWith(geometry.Where(Function(e) e IsNot Nothing))
        End If

        If profiles IsNot Nothing Then
            modelProfiles.UnionWith(profiles.Where(Function(p) p IsNot Nothing))
        End If

        For Each profile As GeoProfile In modelProfiles
            If profile.Entities IsNot Nothing Then
                entities.UnionWith(profile.Entities.Where(Function(e) e IsNot Nothing))
            End If
        Next

        If manufacturingGeometry IsNot Nothing Then
            features.UnionWith(manufacturingGeometry.Where(Function(f) f IsNot Nothing))
        End If

        Dim partSelection As New HashSet(Of isSelectable)
        Dim featureSelection As New HashSet(Of MachiningFeature)

        ' Do not silently skip a selected object outside this model
        ' or an unsupported selection type.
        For Each item As isSelectable In selection

            If TypeOf item Is GeoEntity Then

                If Not entities.Contains(DirectCast(item, GeoEntity)) Then
                    Return False
                End If

                partSelection.Add(item)

            ElseIf TypeOf item Is GeoProfile Then

                Dim profile = DirectCast(item, GeoProfile)

                If Not modelProfiles.Contains(profile) OrElse
                   profile.Entities Is Nothing OrElse
                   profile.Entities.Count = 0 OrElse
                   profile.Entities.Any(Function(e) e Is Nothing) Then
                    Return False
                End If

                partSelection.Add(item)

            ElseIf TypeOf item Is MachiningFeature Then

                Dim feature = DirectCast(item, MachiningFeature)

                If Not features.Contains(feature) Then Return False

                featureSelection.Add(feature)

            Else

                Return False

            End If

        Next

        If partSelection.Count = 0 AndAlso featureSelection.Count = 0 Then
            Return False
        End If

        ' PartGeo may change references on UNSELECTED neighbors.
        ' Therefore capture the entire PartGeo scope when it participates.
        ' Only selected manufacturing features can be changed by Move.
        Dim capturedEntities As IEnumerable(Of GeoEntity) =
            If(partSelection.Count > 0,
               DirectCast(entities, IEnumerable(Of GeoEntity)),
               Enumerable.Empty(Of GeoEntity)())

        Dim capturedProfiles As IEnumerable(Of GeoProfile) =
            If(partSelection.Count > 0,
               DirectCast(modelProfiles, IEnumerable(Of GeoProfile)),
               Enumerable.Empty(Of GeoProfile)())

        Dim before As Action =
            CaptureMoveState(capturedEntities, capturedProfiles, featureSelection)

        Dim committed As Boolean = False

        Try

            If partSelection.Count > 0 Then
                If Not MovePartGeometry(entities, modelProfiles, partSelection,
                                        deltaX, deltaY, connectionTolerance) Then
                    Return False
                End If
            End If

            If featureSelection.Count > 0 Then
                If Not MoveManufacturingGeometry(features, featureSelection,
                                                 deltaX, deltaY) Then
                    Return False
                End If
            End If

            ' Capture the actual result, including newly disassociated points.
            Dim after As Action =
                CaptureMoveState(capturedEntities, capturedProfiles, featureSelection)

            committed = history.RecordAppliedEdit(
                "Move",
                Function()
                    before.Invoke()
                    Return True
                End Function,
                Function()
                    after.Invoke()
                    Return True
                End Function)

            Return committed

        Finally

            ' Rejected or exceptional operations leave no partial Move.
            ' The old Redo stack is retained unless recording succeeds.
            If Not committed Then before.Invoke()

        End Try

    End Function


    Private Function CaptureMoveState(
        entities As IEnumerable(Of GeoEntity),
        profiles As IEnumerable(Of GeoProfile),
        features As IEnumerable(Of MachiningFeature)) As Action

        Dim restores As New List(Of Action)
        Dim points As New HashSet(Of GeoPoint)

        For Each entity As GeoEntity In entities

            points.UnionWith(GetGeometryPoints(entity))

            Dim restore = CaptureMoveEntityReferences(entity)
            If restore IsNot Nothing Then restores.Add(restore)

        Next

        For Each point As GeoPoint In points
            restores.Add(CaptureMovePoint(point))
        Next

        For Each profile As GeoProfile In profiles
            restores.Add(CaptureMoveProfile(profile))
        Next

        For Each feature As MachiningFeature In features

            Dim restore = CaptureMoveFeature(feature)
            If restore IsNot Nothing Then restores.Add(restore)

        Next

        Return Sub()
                   For Each restore As Action In restores
                       restore.Invoke()
                   Next
               End Sub

    End Function


    Private Function CaptureMovePoint(point As GeoPoint) As Action

        Dim x As Double = point.X
        Dim y As Double = point.Y

        Return Sub()
                   point.X = x
                   point.Y = y
               End Sub

    End Function


    Private Function CaptureMoveEntityReferences(entity As GeoEntity) As Action

        If TypeOf entity Is GeoLine Then

            Dim line = DirectCast(entity, GeoLine)
            Dim startPt = line.StartPoint
            Dim endPt = line.EndPoint

            Return Sub()
                       line.StartPoint = startPt
                       line.EndPoint = endPt
                   End Sub

        ElseIf TypeOf entity Is GeoArc Then

            Dim arc = DirectCast(entity, GeoArc)
            Dim startPt = arc.StartPoint
            Dim endPt = arc.EndPoint
            Dim center = arc.Center

            Dim startAngle As Double = arc.StartAngle
            Dim endAngle As Double = arc.EndAngle

            Return Sub()
                       arc.StartPoint = startPt
                       arc.EndPoint = endPt
                       arc.Center = center

                       arc.StartAngle = startAngle
                       arc.EndAngle = endAngle
                   End Sub

        ElseIf TypeOf entity Is GeoCircle Then

            Dim circle = DirectCast(entity, GeoCircle)
            Dim center = circle.Center

            Return Sub()
                       circle.Center = center
                   End Sub

        End If

        ' GeoPoint coordinates are captured separately.
        Return Nothing

    End Function


    Private Function CaptureMoveProfile(profile As GeoProfile) As Action

        Dim closed As Boolean = profile.IsClosed
        Dim area As Double = profile.SignedArea

        Return Sub()
                   profile.IsClosed = closed
                   profile.SignedArea = area
               End Sub

    End Function


    Private Function CaptureMoveFeature(feature As MachiningFeature) As Action

        If TypeOf feature Is HoleFeature Then

            Dim hole = DirectCast(feature, HoleFeature)
            Dim x As Double = hole.X
            Dim y As Double = hole.Y

            Return Sub()
                       hole.X = x
                       hole.Y = y
                   End Sub

        ElseIf TypeOf feature Is ContourFeature Then

            Dim contour = DirectCast(feature, ContourFeature)
            Dim path As IPath2D = contour.Path
            Dim isLogicallyClosed As Boolean = contour.IsLogicallyClosed

            ' Move and Trim/Extend replace the path,
            ' never mutating its original segments.
            Return Sub()
                       contour.Path = path
                       contour.IsLogicallyClosed = isLogicallyClosed
                   End Sub

        ElseIf TypeOf feature Is AreaClearFeature Then

            Dim area = DirectCast(feature, AreaClearFeature)
            Dim entity As CadEntity = area.ProfileEntity

            ' Move replaces the CAD geometry, never mutating the original.
            Return Sub()
                       area.ProfileEntity = entity
                   End Sub

        End If

        ' Unsupported features are rejected by MoveManufacturingGeometry.
        Return Nothing

    End Function

#End Region


    Public Sub TestMoveUndoRedo()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
            Sub(label As String, condition As Boolean)
                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & label)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & label)
                End If
            End Sub

        Const tolerance As Double = 0.000001R
        Dim near As Func(Of Double, Double, Boolean) =
            Function(a, b) Math.Abs(a - b) <= tolerance

        Debug.WriteLine("===== MOVE UNDO REDO TEST =====")

        Dim history As New UndoRedoHistory

        Dim p1 As New GeoPoint With {.X = 0, .Y = 0}
        Dim p2 As New GeoPoint With {.X = 4, .Y = 0}
        Dim p3 As New GeoPoint With {.X = 4, .Y = 2}
        Dim p4 As New GeoPoint With {.X = 0, .Y = 2}

        Dim bottomLine As New GeoLine With {
            .StartPoint = p1,
            .EndPoint = p2
        }

        Dim rightLine As New GeoLine With {
            .StartPoint = p2,
            .EndPoint = p3
        }

        Dim topLine As New GeoLine With {
            .StartPoint = p4,
            .EndPoint = p3
        }

        'Deliberately use a separate but coincident point.

        Dim leftLine As New GeoLine With {
            .StartPoint = New GeoPoint With {
                .X = 0, .Y = 2},
            .EndPoint = p1
        }

        Dim profile As New GeoProfile With {
            .ID = 100,
            .IsClosed = True,
            .SignedArea = 8.0
        }

        profile.Entities.AddRange(
            New GeoEntity() {
                bottomLine,
                rightLine,
                topLine,
                leftLine
            })

        profile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = bottomLine})

        profile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = rightLine})

        profile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = topLine,
                .Reversed = True})

        profile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = leftLine})

        'An unrelated line shares one of the top endpoints.

        Dim unrelatedLine As New GeoLine With {
            .StartPoint = p3,
            .EndPoint = New GeoPoint With {
                .X = 8, .Y = 2}
        }

        Dim rectangleGeometry As New List(Of GeoEntity)(
            profile.Entities)

        rectangleGeometry.Add(unrelatedLine)

        Dim profiles As GeoProfile() = {profile}
        Dim originalTopEnd = topLine.EndPoint
        Dim originalLeftStart = leftLine.StartPoint
        Dim originalSegmentEntity = profile.Segments(2).Entity

        Dim hole As New HoleFeature With {.ID = 501, .X = 10.0, .Y = 20.0,
            .Angle = 45.0, .ToolSetupMemberID = 101}

        Dim originalPath As New Path2D
        originalPath.Add(New LineSegment2D(New PointD(0, 0), New PointD(2, 0)))

        Dim contour As New ContourFeature With {.ID = 502, .Path = originalPath}

        Dim originalCircle As New CadEntity.CadCircle With {
            .Center = New PointD(5, 6), .Radius = 2}

        Dim area As New AreaClearFeature With {
            .ID = 503, .ProfileEntity = originalCircle}

        Dim features As New List(Of MachiningFeature) From {hole, contour, area}
        Dim selected As isSelectable() = {topLine, hole, contour, area, topLine}

        check("Mixed Move accepted",
              MoveGeometryWithUndo(history, rectangleGeometry, profiles,
                                   features, selected, 0, 1, tolerance))

        Dim movedUnrelatedPoint = unrelatedLine.StartPoint
        Dim movedPath = contour.Path
        Dim movedCircle = area.ProfileEntity

        check("One history entry for mixed selection", history.UndoCount = 1)
        check("Move description", history.UndoDescription = "Move")
        check("Top moved once", near(p3.Y, 3))
        check("Connected right line stretched", near(rightLine.Length, 3))
        check("Independent connected left point stretched", near(originalLeftStart.Y, 3))
        check("Stationary point disassociated", movedUnrelatedPoint IsNot originalTopEnd)
        check("Stationary position preserved", near(movedUnrelatedPoint.Y, 2))
        check("Profile closed and area updated", profile.IsClosed AndAlso near(profile.SignedArea, 12))
        check("Hole moved", near(hole.Y, 21))
        check("Contour path replaced", movedPath IsNot originalPath)
        check("Area Clear geometry replaced", movedCircle IsNot originalCircle)

        check("Mixed Undo accepted", history.Undo())
        check("Both histories correct", history.UndoCount = 0 AndAlso history.RedoCount = 1)
        check("Shared point identity restored", unrelatedLine.StartPoint Is originalTopEnd)
        check("Top endpoint identity restored", topLine.EndPoint Is originalTopEnd)
        check("Original coordinates restored", p3.Y = 2 AndAlso p4.Y = 2)
        check("Independent point identity restored", leftLine.StartPoint Is originalLeftStart)
        check("Independent coordinate restored", originalLeftStart.Y = 2)
        check("Profile metadata exactly restored", profile.IsClosed AndAlso profile.SignedArea = 8)
        check("Profile segment membership preserved", profile.Segments(2).Entity Is originalSegmentEntity)
        check("Profile reversal preserved", profile.Segments(2).Reversed)
        check("Hole restored", hole.X = 10 AndAlso hole.Y = 20)
        check("Contour original path restored", contour.Path Is originalPath)
        check("Area Clear original geometry restored", area.ProfileEntity Is originalCircle)
        check("Hole attributes preserved", hole.ID = 501 AndAlso hole.Angle = 45 AndAlso hole.ToolSetupMemberID = 101)

        check("Mixed Redo accepted", history.Redo())
        check("Redo restores exact clone", unrelatedLine.StartPoint Is movedUnrelatedPoint)
        check("Redo restores exact path", contour.Path Is movedPath)
        check("Redo restores exact Area Clear geometry", area.ProfileEntity Is movedCircle)
        check("Redo restores coordinates", p3.Y = 3 AndAlso originalLeftStart.Y = 3 AndAlso hole.Y = 21)
        check("Redo restores profile area", near(profile.SignedArea, 12))

        check("Second mixed Move accepted",
              MoveGeometryWithUndo(history, rectangleGeometry, profiles,
                                   features, selected, 0, 1, tolerance))
        Dim secondPath = contour.Path
        check("Second Move recorded separately", history.UndoCount = 2)
        check("Second Move coordinates", p3.Y = 4 AndAlso hole.Y = 22)
        check("Undo second Move", history.Undo())
        check("First result restored", p3.Y = 3 AndAlso hole.Y = 21 AndAlso contour.Path Is movedPath)
        check("Undo first Move", history.Undo())
        check("Original result restored", p3.Y = 2 AndAlso hole.Y = 20 AndAlso unrelatedLine.StartPoint Is originalTopEnd)
        check("Redo first Move", history.Redo())
        check("Redo second Move", history.Redo())
        check("Second result restored", p3.Y = 4 AndAlso hole.Y = 22 AndAlso contour.Path Is secondPath)

        ' A mixed failure must roll back PartGeo, including metadata and
        ' original sharing, and must not destroy existing Redo history.
        check("Undo twice before rejection", history.Undo() AndAlso history.Undo())

        Dim invalidFeature As New ContourFeature With {.Path = Nothing}
        features.Add(invalidFeature)

        check("Invalid mixed Move rejected",
              Not MoveGeometryWithUndo(history, rectangleGeometry, profiles,
                                       features, New isSelectable() {topLine, hole, invalidFeature},
                                       0, 5, tolerance))

        check("Rejected Move restores original coordinates", p3.Y = 2 AndAlso originalLeftStart.Y = 2)
        check("Rejected Move restores original sharing", unrelatedLine.StartPoint Is originalTopEnd)
        check("Rejected Move restores profile metadata", profile.IsClosed AndAlso profile.SignedArea = 8)
        check("Rejected Move leaves hole unchanged", hole.Y = 20)
        check("Rejected Move preserves both Redo entries", history.UndoCount = 0 AndAlso history.RedoCount = 2)

        Dim outside As New HoleFeature With {.X = 100, .Y = 100}
        check("Out-of-scope mixed selection rejected",
              Not MoveGeometryWithUndo(history, rectangleGeometry, profiles,
                                       features, New isSelectable() {hole, outside},
                                       1, 1, tolerance))

        check("Invalid scope preserves model and Redo", hole.X = 10 AndAlso history.RedoCount = 2)
        check("Zero Move rejected",
              Not MoveGeometryWithUndo(history, rectangleGeometry, profiles,
                                       features, selected, 0, 0, tolerance))
        check("Empty selection rejected",
              Not MoveGeometryWithUndo(history, rectangleGeometry, profiles,
                                       features, New isSelectable() {},
                                       1, 1, tolerance))
        check("Invalid tolerance rejected",
              Not MoveGeometryWithUndo(history, rectangleGeometry, profiles,
                                       features, selected, 1, 1, Double.NaN))

        check("New feature-only Move accepted",
              MoveGeometryWithUndo(history, rectangleGeometry, profiles,
                                   features, New isSelectable() {hole}, 2, 3, tolerance))
        check("New Move clears Redo", history.RedoCount = 0 AndAlso history.UndoCount = 1)
        check("Feature-only Move leaves PartGeo unchanged", p3.Y = 2 AndAlso unrelatedLine.StartPoint Is originalTopEnd)
        check("Feature-only Undo", history.Undo())
        check("Feature-only original coordinates restored", hole.X = 10 AndAlso hole.Y = 20)

        check("Part-only Move accepted",
              MoveGeometryWithUndo(history, rectangleGeometry, profiles,
                                   features, New isSelectable() {topLine}, 0, 2, tolerance))
        check("Part-only Move leaves manufacturing unchanged", hole.Y = 20 AndAlso contour.Path Is originalPath)
        check("Part-only Undo", history.Undo())
        check("Part-only original topology restored", p3.Y = 2 AndAlso unrelatedLine.StartPoint Is originalTopEnd)


        ' A line connected to a stationary arc must disassociate the
        ' common endpoint. Undo must reconnect the very same objects.
        Dim arcHistory As New UndoRedoHistory

        Dim sharedPoint As New GeoPoint With {
            .X = 2.0,
            .Y = 0.0
        }

        Dim connectedLine As New GeoLine With {
            .StartPoint = New GeoPoint With {
                .X = 0.0, .Y = 0.0},
            .EndPoint = sharedPoint
        }

        Dim connectedArc As New GeoArc With {
            .StartPoint = sharedPoint,
            .EndPoint = New GeoPoint With {
                .X = 2.0, .Y = 2.0},
            .Center = New GeoPoint With {
                .X = 2.0, .Y = 1.0},
            .Radius = 1.0,
            .StartAngle = 270.0,
            .EndAngle = 90.0,
            .IsClockwise = False
        }

        Dim closingLine As New GeoLine With {
            .StartPoint = connectedArc.EndPoint,
            .EndPoint = connectedLine.StartPoint
        }

        Dim arcProfile As New GeoProfile With {
            .ID = 101,
            .IsClosed = True
        }

        arcProfile.Entities.AddRange(
            New GeoEntity() {
                connectedLine,
                connectedArc,
                closingLine
            })

        arcProfile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = connectedLine})

        arcProfile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = connectedArc})

        arcProfile.Segments.Add(
            New GeoProfileSegment With {
                .Entity = closingLine})

        Dim arcOriginalArea As Double =
            PartGeometryBuilder.CalculateGeoProfileSignedArea(arcProfile)
        arcProfile.SignedArea = arcOriginalArea

        Dim originalArcStart = connectedArc.StartPoint
        Dim originalArcEnd = connectedArc.EndPoint
        Dim originalArcCenter = connectedArc.Center

        check("Line-to-arc Move accepted",
              MoveGeometryWithUndo(arcHistory, arcProfile.Entities,
                                   New GeoProfile() {arcProfile}, Nothing,
                                   New isSelectable() {connectedLine}, 0, -1, tolerance))

        Dim detachedArcStart = connectedArc.StartPoint
        check("Moved profile becomes open", Not arcProfile.IsClosed)
        check("Open profile area reset", arcProfile.SignedArea = 0.0)
        check("Arc disassociated", detachedArcStart IsNot originalArcStart)
        check("Unselected arc coordinates preserved", detachedArcStart.Y = 0)
        check("Line-to-arc Undo", arcHistory.Undo())
        check("Original arc start identity restored", connectedArc.StartPoint Is originalArcStart)
        check("Arc and line sharing restored", connectedLine.EndPoint Is connectedArc.StartPoint)
        check("Original arc end and center preserved", connectedArc.EndPoint Is originalArcEnd AndAlso connectedArc.Center Is originalArcCenter)
        check("Original closed state restored", arcProfile.IsClosed)
        check("Original signed area exactly restored", arcProfile.SignedArea = arcOriginalArea)
        check("Line-to-arc Redo", arcHistory.Redo())
        check("Redo restores disassociated arc point", connectedArc.StartPoint Is detachedArcStart)
        check("Redo restores open profile", Not arcProfile.IsClosed AndAlso arcProfile.SignedArea = 0.0)

        Debug.WriteLine("==========================================")
        Debug.WriteLine("MOVE UNDO REDO RESULTS")
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("Total:  " & (passed + failed).ToString())
        Debug.WriteLine("==========================================")

    End Sub


#Region "Copy Transaction and Undo/Redo"

    ' Copy is an insertion-only edit. Prepare every new object before
    ' modifying any model collection. The original selection is untouched.
    Public Function CopyGeometryWithUndo(
        history As UndoRedoHistory,
        geometry As List(Of GeoEntity),
        profiles As List(Of GeoProfile),
        manufacturingGeometry As List(Of MachiningFeature),
        partFeatures As List(Of MachiningFeature),
        assignments As List(Of MM3WorkZoneAssignment),
        nextFeatureID As Func(Of Integer),
        selection As IEnumerable(Of isSelectable),
        deltaX As Double,
        deltaY As Double,
        copyCount As Integer) As Boolean

        If Not IsFinite(deltaX) OrElse Not IsFinite(deltaY) OrElse
           (deltaX = 0.0 AndAlso deltaY = 0.0) Then Return False

        Return CopyTransformedGeometryWithUndo(history, geometry, profiles,
            manufacturingGeometry, partFeatures, assignments, nextFeatureID,
            selection, deltaX, deltaY, copyCount, Nothing, Nothing)

    End Function

    ' The original Copy transaction also supports rigid rotational copies.
    ' A rotation never changes the source geometry or its assignments.
    Private Function CopyTransformedGeometryWithUndo(
        history As UndoRedoHistory,
        geometry As List(Of GeoEntity),
        profiles As List(Of GeoProfile),
        manufacturingGeometry As List(Of MachiningFeature),
        partFeatures As List(Of MachiningFeature),
        assignments As List(Of MM3WorkZoneAssignment),
        nextFeatureID As Func(Of Integer),
        selection As IEnumerable(Of isSelectable),
        deltaX As Double,
        deltaY As Double,
        copyCount As Integer,
        rotationForCopy As Func(Of Long, RotationTransform),
        autoIndexResolver As Func(Of Integer, Boolean?),
        Optional historyLabel As String = Nothing) As Boolean

        If history Is Nothing OrElse history.IsBusy OrElse
           geometry Is Nothing OrElse profiles Is Nothing OrElse
           manufacturingGeometry Is Nothing OrElse partFeatures Is Nothing OrElse
           assignments Is Nothing OrElse nextFeatureID Is Nothing OrElse
           selection Is Nothing OrElse copyCount < 1 Then Return False

        Dim selectedEntities As New HashSet(Of GeoEntity)
        Dim selectedProfiles As New HashSet(Of GeoProfile)
        Dim selectedFeatures As New HashSet(Of MachiningFeature)
        Dim availableEntities As New HashSet(Of GeoEntity)(geometry)
        Dim availableProfiles As New HashSet(Of GeoProfile)(profiles)
        Dim availableFeatures As New HashSet(Of MachiningFeature)(manufacturingGeometry)

        ' Reject any unsupported item rather than partially copying a selection.
        For Each item As isSelectable In selection
            If TypeOf item Is GeoEntity Then
                Dim entity = DirectCast(item, GeoEntity)
                If Not availableEntities.Contains(entity) Then Return False
                selectedEntities.Add(entity)
            ElseIf TypeOf item Is GeoProfile Then
                Dim profile = DirectCast(item, GeoProfile)
                If Not availableProfiles.Contains(profile) OrElse
                   profile.Entities Is Nothing OrElse
                   profile.Entities.Count = 0 Then Return False
                For Each entity In profile.Entities
                    If entity Is Nothing OrElse Not availableEntities.Contains(entity) Then Return False
                    selectedEntities.Add(entity)
                Next
                selectedProfiles.Add(profile)
            ElseIf TypeOf item Is MachiningFeature Then
                Dim feature = DirectCast(item, MachiningFeature)
                If Not availableFeatures.Contains(feature) Then Return False
                If feature.GetType() IsNot GetType(HoleFeature) AndAlso
                   feature.GetType() IsNot GetType(ContourFeature) AndAlso
                   feature.GetType() IsNot GetType(AreaClearFeature) Then Return False
                If rotationForCopy IsNot Nothing AndAlso
                   feature.GetType() IsNot GetType(HoleFeature) Then Return False
                selectedFeatures.Add(feature)
            Else
                Return False
            End If
        Next

        If selectedEntities.Count = 0 AndAlso selectedFeatures.Count = 0 Then Return False

        ' When every member of an existing profile is selected, retain the
        ' existing profile structure, even if selected through its members.
        ' Never manufacture a new partial profile.
        For Each profile In profiles
            If profile Is Nothing OrElse profile.Entities Is Nothing OrElse
               profile.Entities.Count = 0 Then Continue For
            If profile.Entities.All(Function(e) e IsNot Nothing AndAlso selectedEntities.Contains(e)) Then
                selectedProfiles.Add(profile)
            End If
        Next

        For Each profile In selectedProfiles
            If profile.Segments Is Nothing OrElse
               profile.Entities.Count <> profile.Segments.Count OrElse
               Not IsFinite(profile.SignedArea) Then Return False
            Dim remaining As New HashSet(Of GeoEntity)(profile.Entities)
            If remaining.Count <> profile.Entities.Count Then Return False
            For Each segment In profile.Segments
                If segment Is Nothing OrElse segment.Entity Is Nothing OrElse
                   Not remaining.Remove(segment.Entity) Then Return False
            Next
            If remaining.Count <> 0 Then Return False
        Next

        ' Validate all direct or inherited assignments before creating objects.
        ' In V25 a member of a profile normally inherits the profile's zone.
        Dim directAssignments As New Dictionary(Of isSelectable, Integer?)
        For Each entry In assignments
            If entry Is Nothing OrElse entry.Entity Is Nothing Then Continue For
            Dim assignedObject As isSelectable = TryCast(entry.Entity, isSelectable)
            If assignedObject Is Nothing Then Continue For
            Dim previous As Integer? = Nothing
            If directAssignments.TryGetValue(assignedObject, previous) Then
                If Not Object.Equals(previous, entry.WorkZoneIndex) Then Return False
            Else
                directAssignments.Add(assignedObject, entry.WorkZoneIndex)
            End If
        Next

        Dim inheritedAssignments As New Dictionary(Of GeoEntity, Integer?)
        For Each source In selectedEntities
            If directAssignments.ContainsKey(source) Then Continue For
            For Each owner In profiles
                If owner Is Nothing OrElse owner.Entities Is Nothing OrElse
                   selectedProfiles.Contains(owner) OrElse
                   Not owner.Entities.Contains(source) Then Continue For
                Dim zone As Integer? = Nothing
                If Not directAssignments.TryGetValue(owner, zone) Then Continue For
                Dim prior As Integer? = Nothing
                If inheritedAssignments.TryGetValue(source, prior) Then
                    If Not Object.Equals(prior, zone) Then Return False
                Else
                    inheritedAssignments.Add(source, zone)
                End If
            Next
        Next

        Dim originalGeometry = geometry.ToList()
        Dim originalProfiles = profiles.ToList()
        Dim originalManufacturing = manufacturingGeometry.ToList()
        Dim originalPartFeatures = partFeatures.ToList()
        Dim originalAssignments = assignments.ToList()

        Dim addedGeometry As New List(Of GeoEntity)
        Dim addedProfiles As New List(Of GeoProfile)
        Dim addedFeatures As New List(Of MachiningFeature)
        Dim addedPartFeatures As New List(Of MachiningFeature)
        Dim addedAssignments As New List(Of MM3WorkZoneAssignment)

        Dim profileID As Long = profiles.Where(Function(p) p IsNot Nothing).
            Select(Function(p) CLng(p.ID)).DefaultIfEmpty(0L).Max()

        If profileID + CLng(copyCount) * selectedProfiles.Count > Integer.MaxValue Then Return False

        ' Use the existing GeoEntity allocator. Observe all existing point IDs
        ' as well as entity IDs before creating new geometry.
        Dim largestGeoID As Integer = 0
        For Each entity In geometry
            If entity Is Nothing Then Continue For
            largestGeoID = Math.Max(largestGeoID, entity.ID)
            For Each point In GetGeometryPoints(entity)
                largestGeoID = Math.Max(largestGeoID, point.ID)
            Next
        Next
        Dim pointIDsPerCopy As New HashSet(Of GeoPoint)
        For Each entity In selectedEntities
            If Not HasValidGeometryPoints(entity) Then Return False
            pointIDsPerCopy.UnionWith(GetGeometryPoints(entity))
        Next
        Dim idsPerCopy As Long = CLng(pointIDsPerCopy.Count) +
            selectedEntities.Where(Function(e) Not TypeOf e Is GeoPoint).Count()
        If Math.Max(CLng(largestGeoID), CLng(GeoEntity.CurrentIDCounter)) +
            idsPerCopy * CLng(copyCount) > Integer.MaxValue Then Return False
        GeoEntity.EnsureNextIDAbove(largestGeoID)

        ' A copy of a complete profile uses the same translated entity
        ' instances as its new Part.Geometry entries, never duplicates.
        For copyIndex As Long = 1 To CLng(copyCount)
            Dim dx As Double = deltaX * CDbl(copyIndex)
            Dim dy As Double = deltaY * CDbl(copyIndex)
            If Not IsFinite(dx) OrElse Not IsFinite(dy) Then Return False
            Dim rotation As RotationTransform = Nothing
            If rotationForCopy IsNot Nothing Then
                rotation = rotationForCopy(copyIndex)
                If rotation Is Nothing Then Return False
            End If
            Dim pointMap As New Dictionary(Of GeoPoint, GeoPoint)
            Dim entityMap As New Dictionary(Of GeoEntity, GeoEntity)
            Dim idMap As New Dictionary(Of Integer, Integer)

            For Each source In originalGeometry
                If source Is Nothing OrElse Not selectedEntities.Contains(source) OrElse
                   entityMap.ContainsKey(source) Then Continue For
                Dim copied As GeoEntity = CloneTranslatedCopyEntity(source, dx, dy, pointMap)
                If copied Is Nothing OrElse idMap.ContainsKey(source.ID) Then Return False
                entityMap.Add(source, copied)
                idMap.Add(source.ID, copied.ID)
                addedGeometry.Add(copied)

                Dim zone As Integer? = Nothing
                If directAssignments.TryGetValue(source, zone) OrElse
                   inheritedAssignments.TryGetValue(source, zone) Then
                    addedAssignments.Add(New MM3WorkZoneAssignment With {
                        .Entity = copied, .WorkZoneIndex = zone})
                End If
            Next

            If rotation IsNot Nothing Then
                ' Every copied point is transformed once, including points
                ' shared by lines, arcs and independently selected points.
                For Each point As GeoPoint In pointMap.Values
                    Dim destination As PointD = rotation.Apply(point.X, point.Y)
                    If Not IsValidMovePoint(destination) Then Return False
                    point.X = destination.X
                    point.Y = destination.Y
                Next
                For Each entity In entityMap.Values
                    Dim arc = TryCast(entity, GeoArc)
                    If arc IsNot Nothing Then
                        Dim startAngle As Double
                        Dim endAngle As Double
                        If Not TryGetRotatedArcAngles(arc, rotation, startAngle, endAngle) Then Return False
                        arc.StartAngle = startAngle
                        arc.EndAngle = endAngle
                        If rotation.IsMirror Then arc.IsClockwise = Not arc.IsClockwise
                    End If
                    Dim circle = TryCast(entity, GeoCircle)
                    If circle IsNot Nothing AndAlso rotation.IsMirror Then circle.IsClockwise = Not circle.IsClockwise
                Next
            End If

            Dim copiedProfileSources As New HashSet(Of GeoProfile)
            For Each source In originalProfiles
                If source Is Nothing OrElse Not selectedProfiles.Contains(source) OrElse
                   Not copiedProfileSources.Add(source) Then Continue For
                profileID += 1
                Dim copied As New GeoProfile With {
                    .ID = CInt(profileID),
                    .IsClosed = source.IsClosed,
                    .SignedArea = If(rotation IsNot Nothing AndAlso rotation.IsMirror, -source.SignedArea, source.SignedArea)}
                For Each entity In source.Entities
                    copied.Entities.Add(entityMap(entity))
                Next
                For Each segment In source.Segments
                    copied.Segments.Add(New GeoProfileSegment With {
                        .Entity = entityMap(segment.Entity),
                        .Reversed = segment.Reversed})
                Next
                addedProfiles.Add(copied)

                Dim zone As Integer? = Nothing
                If directAssignments.TryGetValue(source, zone) Then
                    addedAssignments.Add(New MM3WorkZoneAssignment With {
                        .Entity = copied, .WorkZoneIndex = zone})
                End If
            Next

            Dim copiedFeatureSources As New HashSet(Of MachiningFeature)
            For Each source In originalManufacturing
                If source Is Nothing OrElse Not selectedFeatures.Contains(source) OrElse
                   Not copiedFeatureSources.Add(source) Then Continue For
                Dim copied As MachiningFeature = CloneTranslatedCopyFeature(source, dx, dy, idMap)
                If copied Is Nothing Then Return False
                If rotation IsNot Nothing Then
                    Dim operation = PrepareHoleRotation(DirectCast(copied, HoleFeature), rotation, autoIndexResolver)
                    If operation Is Nothing Then Return False
                    operation.Invoke()
                End If
                addedFeatures.Add(copied)
                If originalPartFeatures.Contains(source) Then addedPartFeatures.Add(copied)

                Dim zone As Integer? = Nothing
                If directAssignments.TryGetValue(source, zone) Then
                    addedAssignments.Add(New MM3WorkZoneAssignment With {
                        .Entity = copied, .WorkZoneIndex = zone})
                End If
            Next
        Next

        ' Prepare before/after list snapshots. No original object is edited.
        Dim before As Action =
            Sub()
                RestoreCopyList(geometry, originalGeometry)
                RestoreCopyList(profiles, originalProfiles)
                RestoreCopyList(manufacturingGeometry, originalManufacturing)
                RestoreCopyList(partFeatures, originalPartFeatures)
                RestoreCopyList(assignments, originalAssignments)
            End Sub

        Dim committed As Boolean = False
        Try
            geometry.AddRange(addedGeometry)
            profiles.AddRange(addedProfiles)

            ' Allocate manufacturing IDs at insertion time: the native
            ' allocator may determine the next ID from the current list.
            Dim usedIDs As New HashSet(Of Integer)(
                originalManufacturing.Where(Function(f) f IsNot Nothing).Select(Function(f) f.ID))
            usedIDs.UnionWith(originalPartFeatures.Where(Function(f) f IsNot Nothing).Select(Function(f) f.ID))
            For Each feature In addedFeatures
                Dim id As Integer = nextFeatureID()
                If id <= 0 OrElse Not usedIDs.Add(id) Then Return False
                feature.ID = id
                manufacturingGeometry.Add(feature)
            Next
            ' A Part may expose the very same list as the MM3. Avoid adding
            ' the same object twice if both collections are aliased.
            If Not Object.ReferenceEquals(partFeatures, manufacturingGeometry) Then
                partFeatures.AddRange(addedPartFeatures)
            End If
            assignments.AddRange(addedAssignments)

            Dim afterGeometry = geometry.ToList()
            Dim afterProfiles = profiles.ToList()
            Dim afterManufacturing = manufacturingGeometry.ToList()
            Dim afterPartFeatures = partFeatures.ToList()
            Dim afterAssignments = assignments.ToList()

            Dim after As Action =
                Sub()
                    RestoreCopyList(geometry, afterGeometry)
                    RestoreCopyList(profiles, afterProfiles)
                    RestoreCopyList(manufacturingGeometry, afterManufacturing)
                    RestoreCopyList(partFeatures, afterPartFeatures)
                    RestoreCopyList(assignments, afterAssignments)
                End Sub

            committed = history.RecordAppliedEdit(
                If(historyLabel, If(rotationForCopy Is Nothing, "Copy", "Rotate")),
                Function()
                    before.Invoke()
                    Return True
                End Function,
                Function()
                    after.Invoke()
                    Return True
                End Function)
            Return committed
        Finally
            If Not committed Then before.Invoke()
        End Try

    End Function
    Public Function CreateMultipleGeometryWithUndo(Of T As Class)(
    history As UndoRedoHistory,
    collection As List(Of T),
    newEntities As IEnumerable(Of T),
    historyLabel As String,
    Optional workZoneAssignments As List(Of MM3WorkZoneAssignment) = Nothing,
    Optional workZoneIndex As Integer? = Nothing) As Boolean

        If history Is Nothing OrElse
       history.IsBusy OrElse
       collection Is Nothing OrElse
       newEntities Is Nothing Then

            Return False

        End If

        If workZoneIndex.HasValue Then

            If workZoneAssignments Is Nothing OrElse
           workZoneIndex.Value < 0 Then

                Return False

            End If

        End If

        Dim itemsToAdd As List(Of T) = newEntities.ToList()

        If itemsToAdd.Count = 0 Then Return False

        Dim assignmentsToAdd As New List(Of MM3WorkZoneAssignment)

        'Validate all objects before modifying the model.
        For i As Integer = 0 To itemsToAdd.Count - 1

            Dim item As T = itemsToAdd(i)

            If item Is Nothing Then Return False

            'Reject objects already in the collection.
            If collection.Any(
            Function(existing)
                Return Object.ReferenceEquals(existing, item)
            End Function) Then

                Return False

            End If

            'Reject duplicate objects within the new collection.
            For j As Integer = 0 To i - 1

                If Object.ReferenceEquals(itemsToAdd(j), item) Then
                    Return False
                End If

            Next

            If workZoneAssignments IsNot Nothing Then

                'Reject an object that already has an assignment.
                If workZoneAssignments.Any(
                Function(assignment)
                    Return assignment IsNot Nothing AndAlso
                        Object.ReferenceEquals(
                            assignment.Entity, item)
                End Function) Then

                    Return False

                End If

            End If

            If workZoneIndex.HasValue Then

                Dim selectableEntity As isSelectable =
                TryCast(item, isSelectable)

                If selectableEntity Is Nothing Then Return False

                assignmentsToAdd.Add(
                New MM3WorkZoneAssignment With {
                    .Entity = selectableEntity,
                    .WorkZoneIndex = workZoneIndex.Value
                })

            End If

        Next

        'Capture the original model state.
        Dim originalItems As List(Of T) =
        collection.ToList()

        Dim originalAssignments As List(Of MM3WorkZoneAssignment) =
        Nothing

        If workZoneAssignments IsNot Nothing Then
            originalAssignments = workZoneAssignments.ToList()
        End If

        Dim committed As Boolean = False

        Try

            'Insert the new geometry.
            collection.AddRange(itemsToAdd)

            'Insert the corresponding WorkZone assignments.
            If workZoneAssignments IsNot Nothing Then
                workZoneAssignments.AddRange(assignmentsToAdd)
            End If

            'Capture the resulting model state.
            Dim resultingItems As List(Of T) =
            collection.ToList()

            Dim resultingAssignments As List(Of MM3WorkZoneAssignment) =
            Nothing

            If workZoneAssignments IsNot Nothing Then
                resultingAssignments = workZoneAssignments.ToList()
            End If

            committed = history.RecordAppliedEdit(
            historyLabel,
            Function()

                collection.Clear()
                collection.AddRange(originalItems)

                If workZoneAssignments IsNot Nothing Then

                    workZoneAssignments.Clear()
                    workZoneAssignments.AddRange(originalAssignments)

                End If

                Return True

            End Function,
            Function()

                collection.Clear()
                collection.AddRange(resultingItems)

                If workZoneAssignments IsNot Nothing Then

                    workZoneAssignments.Clear()
                    workZoneAssignments.AddRange(resultingAssignments)

                End If

                Return True

            End Function)

            Return committed

        Finally

            'Restore the original model if the transaction
            'could not be recorded.
            If Not committed Then

                collection.Clear()
                collection.AddRange(originalItems)

                If workZoneAssignments IsNot Nothing Then

                    workZoneAssignments.Clear()
                    workZoneAssignments.AddRange(originalAssignments)

                End If

            End If

        End Try

    End Function





    Private Sub RestoreCopyList(Of T)(target As List(Of T), source As List(Of T))
        target.Clear()
        target.AddRange(source)
    End Sub

    Private Function CloneTranslatedCopyPoint(
        source As GeoPoint, dx As Double, dy As Double,
        pointMap As Dictionary(Of GeoPoint, GeoPoint)) As GeoPoint

        If Not IsValidGeometryPoint(source) Then Return Nothing
        Dim result As GeoPoint = Nothing
        If pointMap.TryGetValue(source, result) Then Return result
        Dim x As Double = source.X + dx
        Dim y As Double = source.Y + dy
        If Not IsFinite(x) OrElse Not IsFinite(y) Then Return Nothing
        result = New GeoPoint With {.X = x, .Y = y, .Association = source.Association}
        pointMap.Add(source, result)
        Return result

    End Function

    Private Function CloneTranslatedCopyEntity(
        source As GeoEntity, dx As Double, dy As Double,
        pointMap As Dictionary(Of GeoPoint, GeoPoint)) As GeoEntity

        If Not HasValidGeometryPoints(source) Then Return Nothing
        Dim result As GeoEntity = Nothing
        If TypeOf source Is GeoPoint Then
            result = CloneTranslatedCopyPoint(DirectCast(source, GeoPoint), dx, dy, pointMap)
        ElseIf TypeOf source Is GeoLine Then
            Dim line = DirectCast(source, GeoLine)
            Dim start = CloneTranslatedCopyPoint(line.StartPoint, dx, dy, pointMap)
            Dim finish = CloneTranslatedCopyPoint(line.EndPoint, dx, dy, pointMap)
            If start Is Nothing OrElse finish Is Nothing Then Return Nothing
            result = New GeoLine With {.StartPoint = start, .EndPoint = finish}
        ElseIf TypeOf source Is GeoArc Then
            Dim arc = DirectCast(source, GeoArc)
            If Not IsFinite(arc.Radius) OrElse arc.Radius <= 0.0 OrElse
               Not IsFinite(arc.StartAngle) OrElse Not IsFinite(arc.EndAngle) Then Return Nothing
            Dim start = CloneTranslatedCopyPoint(arc.StartPoint, dx, dy, pointMap)
            Dim finish = CloneTranslatedCopyPoint(arc.EndPoint, dx, dy, pointMap)
            Dim center = CloneTranslatedCopyPoint(arc.Center, dx, dy, pointMap)
            If start Is Nothing OrElse finish Is Nothing OrElse center Is Nothing Then Return Nothing
            result = New GeoArc With {.StartPoint = start, .EndPoint = finish,
                .Center = center, .Radius = arc.Radius, .StartAngle = arc.StartAngle,
                .EndAngle = arc.EndAngle, .IsClockwise = arc.IsClockwise}
        ElseIf TypeOf source Is GeoCircle Then
            Dim circle = DirectCast(source, GeoCircle)
            If Not IsFinite(circle.Radius) OrElse circle.Radius <= 0.0 Then Return Nothing
            Dim center = CloneTranslatedCopyPoint(circle.Center, dx, dy, pointMap)
            If center Is Nothing Then Return Nothing
            result = New GeoCircle With {.Center = center, .Radius = circle.Radius,
                .IsClockwise = circle.IsClockwise}
        End If
        If result IsNot Nothing Then result.Association = source.Association
        Return result

    End Function

    Private Function CloneTranslatedCopyFeature(
        source As MachiningFeature, dx As Double, dy As Double,
        idMap As Dictionary(Of Integer, Integer)) As MachiningFeature

        Dim result As MachiningFeature = Nothing
        If source.GetType() Is GetType(HoleFeature) Then
            Dim hole = DirectCast(source, HoleFeature)
            Dim x As Double = hole.X + dx
            Dim y As Double = hole.Y + dy
            If Not IsFinite(x) OrElse Not IsFinite(y) Then Return Nothing
            Dim sourceID As Integer = 0
            If hole.SourceGeometryID > 0 Then idMap.TryGetValue(hole.SourceGeometryID, sourceID)
            ' Never associate a translated hole with the unmoved original.
            result = New HoleFeature With {.X = x, .Y = y, .Angle = hole.Angle,
                .Tool = hole.Tool, .Parameters = CloneCopyHoleParameters(hole.Parameters),
                .SourceGeometryID = sourceID}
        ElseIf source.GetType() Is GetType(ContourFeature) Then
            Dim contour = DirectCast(source, ContourFeature)
            Dim path = TranslateManufacturingPath(contour.Path, dx, dy)
            If path Is Nothing Then Return Nothing
            result = New ContourFeature With {.Path = path,
                .OverLap = contour.OverLap, .DOff = contour.DOff,
                .ToolIndexAngle = contour.ToolIndexAngle,
                .IsLogicallyClosed = contour.IsLogicallyClosed}
        ElseIf source.GetType() Is GetType(AreaClearFeature) Then
            Dim area = DirectCast(source, AreaClearFeature)
            Dim cad = TranslateAreaClearEntity(area.ProfileEntity, dx, dy)
            If cad Is Nothing Then Return Nothing
            cad.IsSelected = False
            cad.IsHovered = False
            result = New AreaClearFeature With {.ProfileEntity = cad, .Type = area.Type,
                .Tool = area.Tool, .IndexAngle = area.IndexAngle, .Angle = area.Angle,
                .StepOverDistance = area.StepOverDistance, .StartPosition = area.StartPosition,
                .CutDirection = area.CutDirection}
        End If
        If result Is Nothing Then Return Nothing
        result.FeatureType = source.FeatureType
        result.ToolSetupMemberID = source.ToolSetupMemberID
        result.Description = source.Description
        Return result

    End Function

    Private Function CloneCopyHoleParameters(source As HolePatternParameters) As HolePatternParameters
        If source Is Nothing Then Return Nothing
        Return New HolePatternParameters With {
            .XMirror = source.XMirror, .YMirror = source.YMirror,
            .Centered = source.Centered, .RepeatDirection = source.RepeatDirection,
            .RepeatCount = source.RepeatCount, .Gap = source.Gap,
            .Orientation = source.Orientation, .CannedCycle = source.CannedCycle}
    End Function


    Public Sub TestCopyUndoRedo()

        Dim passed As Integer = 0
        Dim failed As Integer = 0
        Dim check As Action(Of String, Boolean) =
            Sub(label As String, condition As Boolean)
                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & label)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & label)
                End If
            End Sub

        Debug.WriteLine("===== COPY UNDO REDO TEST =====")

        Dim history As New UndoRedoHistory
        Dim p1 As New GeoPoint With {.X = 0, .Y = 0}
        Dim p2 As New GeoPoint With {.X = 4, .Y = 0}
        Dim p3 As New GeoPoint With {.X = 4, .Y = 2}
        Dim p4 As New GeoPoint With {.X = 0, .Y = 2}
        Dim l1 As New GeoLine With {.StartPoint = p1, .EndPoint = p2, .Selected = True}
        Dim l2 As New GeoLine With {.StartPoint = p2, .EndPoint = p3}
        Dim l3 As New GeoLine With {.StartPoint = p3, .EndPoint = p4}
        Dim l4 As New GeoLine With {.StartPoint = p4, .EndPoint = p1}
        Dim circle As New GeoCircle With {
            .Center = New GeoPoint With {.X = 1, .Y = 1}, .Radius = 0.5, .IsClockwise = False}
        Dim arc As New GeoArc With {
            .Center = New GeoPoint With {.X = 6, .Y = 2},
            .StartPoint = New GeoPoint With {.X = 7, .Y = 2},
            .EndPoint = New GeoPoint With {.X = 6, .Y = 3},
            .Radius = 1, .StartAngle = 0, .EndAngle = 90, .IsClockwise = False}
        Dim profile As New GeoProfile With {.ID = 10, .IsClosed = True, .SignedArea = 8}
        profile.Entities.AddRange(New GeoEntity() {l1, l2, l3, l4})
        For Each line As GeoEntity In profile.Entities
            profile.Segments.Add(New GeoProfileSegment With {.Entity = line})
        Next

        Dim geometry As New List(Of GeoEntity) From {l1, l2, l3, l4, circle, arc}
        Dim profiles As New List(Of GeoProfile) From {profile}
        Dim hole As New HoleFeature With {
            .ID = 101, .X = 1, .Y = 1, .Angle = 45,
            .SourceGeometryID = circle.ID, .ToolSetupMemberID = 25, .IsSelected = True}
        hole.Parameters.Orientation = 12.5
        hole.Parameters.CannedCycle = True
        Dim path As New Path2D
        path.Add(New LineSegment2D(New PointD(2, 3), New PointD(5, 3)))
        Dim contour As New ContourFeature With {
            .ID = 102, .Path = path, .ToolIndexAngle = 45, .OverLap = 0.03, .DOff = 2}
        Dim area As New AreaClearFeature With {
            .ID = 103, .ProfileEntity = New CadEntity.CadCircle With {
                .Center = New PointD(4, 5), .Radius = 1.25},
            .Angle = 30, .StepOverDistance = 0.25}
        Dim features As New List(Of MachiningFeature) From {hole, contour, area}
        ' Preserve exact ownership: contour lives only in MM3 in this fixture.
        Dim partFeatures As New List(Of MachiningFeature) From {hole, area}
        Dim assignments As New List(Of MM3WorkZoneAssignment) From {
            New MM3WorkZoneAssignment With {.Entity = profile, .WorkZoneIndex = 1},
            New MM3WorkZoneAssignment With {.Entity = hole, .WorkZoneIndex = 2}}
        Dim allocation As Func(Of Integer) =
            Function() features.Max(Function(f) f.ID) + 1

        Dim partialSelection As isSelectable() = {l1, l2, l1}
        Dim ok As Boolean = CopyGeometryWithUndo(history, geometry, profiles,
            features, partFeatures, assignments, allocation, partialSelection, 10, 0, 2)
        check("Partial profile / two copies accepted", ok)
        If ok Then
            check("Only selected members duplicated", geometry.Count = 10 AndAlso profiles.Count = 1)
            Dim c1 = DirectCast(geometry(6), GeoLine)
            Dim c2 = DirectCast(geometry(7), GeoLine)
            Dim c3 = DirectCast(geometry(8), GeoLine)
            check("Original points unchanged", p1.X = 0 AndAlso p2.X = 4)
            check("Original profile unchanged", profile.IsClosed AndAlso profile.Entities.Count = 4)
            check("Shared endpoints inside copy retained", c1.EndPoint Is c2.StartPoint)
            check("No shared points with original", c1.StartPoint IsNot p1 AndAlso c1.EndPoint IsNot p2)
            check("Copies independent of each other", c3.StartPoint IsNot c1.StartPoint)
            check("Incremental displacement", c1.StartPoint.X = 10 AndAlso c3.StartPoint.X = 20)
            check("Unique geometry IDs", geometry.Select(Function(e) e.ID).Distinct().Count() = geometry.Count)
            check("Original selected and copies unselected", l1.Selected AndAlso Not c1.Selected)
            check("Partial members inherit profile WorkZone",
                assignments.Count = 6 AndAlso assignments.Skip(2).All(
                    Function(a) a.WorkZoneIndex.HasValue AndAlso a.WorkZoneIndex.Value = 1))
            check("One history transaction", history.UndoCount = 1)
            check("Undo partial copy", history.Undo())
            check("Undo removes copied geometry and assignments", geometry.Count = 6 AndAlso assignments.Count = 2)
            check("Redo partial copy", history.Redo())
            check("Redo restores exact entities", geometry.Count = 10 AndAlso geometry(6) Is c1)
            check("Undo again", history.Undo())
        End If

        Dim mixed As isSelectable() = {profile, l1, circle, arc, hole, contour, area}
        ok = CopyGeometryWithUndo(history, geometry, profiles, features,
            partFeatures, assignments, allocation, mixed, -3, 7, 2)
        check("Full mixed copy accepted", ok)
        If ok Then
            check("Geometry/profile counts", geometry.Count = 18 AndAlso profiles.Count = 3)
            check("Manufacturing count", features.Count = 9)
            check("Part.Features ownership retained", partFeatures.Count = 6)
            Dim cp = profiles(1)
            check("New profile ID", cp.ID <> profile.ID AndAlso cp.ID <> profiles(2).ID)
            check("Profile closure and area retained", cp.IsClosed AndAlso cp.SignedArea = 8)
            check("Segments use actual copied geometry", cp.Segments(0).Entity Is geometry(6))
            check("Profile membership retained", cp.Entities(0) Is geometry(6))
            Dim copiedCircle = DirectCast(geometry(10), GeoCircle)
            Dim copiedArc = DirectCast(geometry(11), GeoArc)
            check("Circle radius and direction retained", copiedCircle.Radius = circle.Radius AndAlso Not copiedCircle.IsClockwise)
            check("Arc radius and angles retained", copiedArc.Radius = arc.Radius AndAlso
                copiedArc.StartAngle = arc.StartAngle AndAlso copiedArc.EndAngle = arc.EndAngle AndAlso Not copiedArc.IsClockwise)
            Dim ch = DirectCast(features(3), HoleFeature)
            check("Hole location", ch.X = -2 AndAlso ch.Y = 8)
            check("Hole source points to copied circle", ch.SourceGeometryID = copiedCircle.ID)
            check("Hole tool and angle retained", ch.ToolSetupMemberID = 25 AndAlso ch.Angle = 45)
            check("Hole parameters independently cloned", ch.Parameters IsNot hole.Parameters AndAlso
                ch.Parameters.Orientation = 12.5 AndAlso ch.Parameters.CannedCycle)
            Dim cc = DirectCast(features(4), ContourFeature)
            check("Contour translated and independent", cc.Path IsNot path AndAlso
                cc.Path.Segments.First().StartPointD.X = -1 AndAlso cc.Path.Segments.First().StartPointD.Y = 10)
            check("Contour parameters retained", cc.OverLap = 0.03 AndAlso cc.DOff = 2 AndAlso cc.ToolIndexAngle.GetValueOrDefault() = 45)
            Dim ca = DirectCast(features(5), AreaClearFeature)
            Dim cad = DirectCast(ca.ProfileEntity, CadEntity.CadCircle)
            check("Area geometry translated", cad.Center.X = 1 AndAlso cad.Center.Y = 12 AndAlso cad.Radius = 1.25)
            check("Area parameters retained", ca.Angle = 30 AndAlso ca.StepOverDistance = 0.25)
            check("New manufacturing IDs unique", features.Select(Function(f) f.ID).Distinct().Count() = features.Count)
            check("Profile and hole assignments copied", assignments.Count = 6 AndAlso
                assignments.Any(Function(a) a.Entity Is cp AndAlso a.WorkZoneIndex.GetValueOrDefault() = 1) AndAlso
                assignments.Any(Function(a) a.Entity Is ch AndAlso a.WorkZoneIndex.GetValueOrDefault() = 2))
            check("Original hole still selected", hole.IsSelected AndAlso Not ch.IsSelected)
            check("New Copy discarded old Redo", Not history.CanRedo)
            check("Undo mixed Copy", history.Undo())
            check("Every collection restored", geometry.Count = 6 AndAlso profiles.Count = 1 AndAlso
                features.Count = 3 AndAlso partFeatures.Count = 2 AndAlso assignments.Count = 2)
            check("Redo mixed Copy", history.Redo())
            check("Same feature and profile identities restored", features(3) Is ch AndAlso profiles(1) Is cp)
            check("Undo mixed Copy again", history.Undo())
        End If

        Dim countBefore = history.RedoCount
        check("Zero delta rejected", Not CopyGeometryWithUndo(history, geometry, profiles,
            features, partFeatures, assignments, allocation, partialSelection, 0, 0, 1))
        check("Zero count rejected", Not CopyGeometryWithUndo(history, geometry, profiles,
            features, partFeatures, assignments, allocation, partialSelection, 1, 1, 0))
        check("Unsupported item rejected", Not CopyGeometryWithUndo(history, geometry, profiles,
            features, partFeatures, assignments, allocation, New isSelectable() {l1, New GeoLine()}, 1, 1, 1))
        check("Duplicate ID allocation rolls back", Not CopyGeometryWithUndo(history, geometry, profiles,
            features, partFeatures, assignments, Function() 101, mixed, 1, 1, 1))
        check("Rejected edits preserve every collection and Redo", geometry.Count = 6 AndAlso profiles.Count = 1 AndAlso
            features.Count = 3 AndAlso partFeatures.Count = 2 AndAlso assignments.Count = 2 AndAlso history.RedoCount = countBefore)

        ok = CopyGeometryWithUndo(history, geometry, profiles, features, partFeatures, assignments,
            allocation, New isSelectable() {hole}, 2, 3, 1)
        check("Independent hole copy accepted", ok)
        If ok Then
            Dim ch = DirectCast(features.Last(), HoleFeature)
            check("Uncopied source not linked to displaced hole", ch.SourceGeometryID = 0)
            check("Original source association retained", hole.SourceGeometryID = circle.ID)
            check("Undo independent hole", history.Undo())
        End If

        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub

    Public Sub TestRemoveWorkZoneUndoRedo()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
        Sub(label As String, condition As Boolean)

            If condition Then
                passed += 1
                Debug.WriteLine("PASS | " & label)
            Else
                failed += 1
                Debug.WriteLine("FAIL | " & label)
            End If

        End Sub

        Debug.WriteLine("===== REMOVE WORKZONE UNDO REDO TEST =====")

        '====================================================
        ' Create an independent production model.
        '====================================================

        Dim history As New UndoRedoHistory
        Dim sheet As New JobSheet
        Dim part As New Part

        sheet.Parts.Add(part)

        Dim mm As MM3 = sheet.ManufacturingModel

        mm.WorkZones = sheet.WorkZones

        Dim zone1 As New WorkZone With {
        .Index = 0,
        .XMin = 0,
        .XMax = 20,
        .IsActive = True}

        Dim zone2 As New WorkZone With {
        .Index = 1,
        .XMin = 20,
        .XMax = 40,
        .RepositionDistanceX = 20,
        .IsActive = True}

        Dim zone3 As New WorkZone With {
        .Index = 2,
        .XMin = 40,
        .XMax = 60,
        .RepositionDistanceX = 40,
        .IsActive = True}

        sheet.WorkZones.AddRange(
        New WorkZone() {zone1, zone2, zone3})

        '====================================================
        ' Create independent PartGeo.
        '====================================================

        Dim circle1 As New GeoCircle With {
        .Center = New GeoPoint With {.X = 10, .Y = 10},
        .Radius = 1}

        Dim circle2 As New GeoCircle With {
        .Center = New GeoPoint With {.X = 30, .Y = 10},
        .Radius = 2}

        Dim circle3 As New GeoCircle With {
        .Center = New GeoPoint With {.X = 50, .Y = 10},
        .Radius = 3}

        ' Physically inside WorkZone 2, but unassigned.
        Dim unassignedCircle As New GeoCircle With {
        .Center = New GeoPoint With {.X = 35, .Y = 15},
        .Radius = 0.5}

        ' Explicit assignment record with a Nothing index.
        Dim nullableCircle As New GeoCircle With {
        .Center = New GeoPoint With {.X = 36, .Y = 15},
        .Radius = 0.5}

        part.Geometry.AddRange(
        New GeoEntity() {
            circle1,
            circle2,
            circle3,
            unassignedCircle,
            nullableCircle})

        '====================================================
        ' Create a closed rectangular GeoProfile.
        '====================================================

        Dim p1 As New GeoPoint With {.X = 22, .Y = 2}
        Dim p2 As New GeoPoint With {.X = 26, .Y = 2}
        Dim p3 As New GeoPoint With {.X = 26, .Y = 6}
        Dim p4 As New GeoPoint With {.X = 22, .Y = 6}

        Dim l1 As New GeoLine With {
        .StartPoint = p1,
        .EndPoint = p2}

        Dim l2 As New GeoLine With {
        .StartPoint = p2,
        .EndPoint = p3}

        Dim l3 As New GeoLine With {
        .StartPoint = p4,
        .EndPoint = p3}

        Dim l4 As New GeoLine With {
        .StartPoint = p4,
        .EndPoint = p1}

        Dim profile As New GeoProfile With {
        .ID = 100,
        .IsClosed = True,
        .SignedArea = 16}

        profile.Entities.AddRange(
        New GeoEntity() {l1, l2, l3, l4})

        Dim segment1 As New GeoProfileSegment With {
        .Entity = l1,
        .Reversed = False}

        Dim segment2 As New GeoProfileSegment With {
        .Entity = l2,
        .Reversed = False}

        Dim segment3 As New GeoProfileSegment With {
        .Entity = l3,
        .Reversed = True}

        Dim segment4 As New GeoProfileSegment With {
        .Entity = l4,
        .Reversed = False}

        profile.Segments.AddRange(
        New GeoProfileSegment() {
            segment1,
            segment2,
            segment3,
            segment4})

        part.Geometry.AddRange(profile.Entities)
        part.GeoProfiles.Add(profile)

        '====================================================
        ' Create ManufacturingGeo.
        '====================================================

        Dim hole1 As New HoleFeature With {
        .ID = 201,
        .X = 10,
        .Y = 5,
        .ToolSetupMemberID = 25}

        Dim hole2 As New HoleFeature With {
        .ID = 202,
        .X = 30,
        .Y = 5,
        .ToolSetupMemberID = 25}

        Dim hole3 As New HoleFeature With {
        .ID = 203,
        .X = 50,
        .Y = 5,
        .ToolSetupMemberID = 25}

        Dim unassignedHole As New HoleFeature With {
        .ID = 204,
        .X = 32,
        .Y = 5,
        .ToolSetupMemberID = 25}

        mm.ManufacturingGeometry.AddRange(
        New MachiningFeature() {
            hole1,
            hole2,
            hole3,
            unassignedHole})

        ' Deliberately preserve different collection ownership.
        part.Features = New List(Of MachiningFeature) From {
        hole1,
        hole2,
        unassignedHole}

        '====================================================
        ' Create Pattern definitions and Instances.
        '====================================================

        Dim pattern1 As New Pattern With {.ID = 301}
        Dim pattern2 As New Pattern With {.ID = 302}
        Dim unusedPattern As New Pattern With {.ID = 303}

        mm.Patterns.AddRange(
        New Pattern() {pattern1, pattern2, unusedPattern})

        Dim instance1 As New PatternInstance With {
        .ID = 401,
        .PatternID = pattern1.ID,
        .X = 10,
        .Y = 15}

        Dim instance2 As New PatternInstance With {
        .ID = 402,
        .PatternID = pattern2.ID,
        .X = 30,
        .Y = 15}

        Dim instance3 As New PatternInstance With {
        .ID = 403,
        .PatternID = pattern1.ID,
        .X = 50,
        .Y = 15}

        mm.PatternInstances.AddRange(
        New PatternInstance() {
            instance1,
            instance2,
            instance3})

        '====================================================
        ' Create WorkZone assignments.
        '====================================================

        Dim a1 As New MM3WorkZoneAssignment With {
        .Entity = circle1,
        .WorkZoneIndex = 0}

        Dim a2 As New MM3WorkZoneAssignment With {
        .Entity = circle2,
        .WorkZoneIndex = 1}

        Dim a3 As New MM3WorkZoneAssignment With {
        .Entity = circle3,
        .WorkZoneIndex = 2}

        Dim a4 As New MM3WorkZoneAssignment With {
        .Entity = profile,
        .WorkZoneIndex = 1}

        Dim a5 As New MM3WorkZoneAssignment With {
        .Entity = hole1,
        .WorkZoneIndex = 0}

        Dim a6 As New MM3WorkZoneAssignment With {
        .Entity = hole2,
        .WorkZoneIndex = 1}

        Dim a7 As New MM3WorkZoneAssignment With {
        .Entity = hole3,
        .WorkZoneIndex = 2}

        Dim a8 As New MM3WorkZoneAssignment With {
        .Entity = instance1,
        .WorkZoneIndex = 0}

        Dim a9 As New MM3WorkZoneAssignment With {
        .Entity = instance2,
        .WorkZoneIndex = 1}

        Dim a10 As New MM3WorkZoneAssignment With {
        .Entity = instance3,
        .WorkZoneIndex = 2}

        Dim a11 As New MM3WorkZoneAssignment With {
        .Entity = nullableCircle,
        .WorkZoneIndex = Nothing}

        mm.WorkZoneAssignments.AddRange(
        New MM3WorkZoneAssignment() {
            a1, a2, a3, a4, a5, a6,
            a7, a8, a9, a10, a11})

        '====================================================
        ' Preserve collection references and original state.
        '====================================================

        Dim originalZoneList = sheet.WorkZones
        Dim originalGeometryList = part.Geometry
        Dim originalProfileList = part.GeoProfiles
        Dim originalManufacturingList = mm.ManufacturingGeometry
        Dim originalPartFeatureList = part.Features
        Dim originalPatternList = mm.Patterns
        Dim originalInstanceList = mm.PatternInstances
        Dim originalAssignmentList = mm.WorkZoneAssignments

        Dim originalProfileEntities = profile.Entities
        Dim originalProfileSegments = profile.Segments

        Dim originalZones = sheet.WorkZones.ToList()
        Dim originalGeometry = part.Geometry.ToList()
        Dim originalProfiles = part.GeoProfiles.ToList()
        Dim originalManufacturing = mm.ManufacturingGeometry.ToList()
        Dim originalPartFeatures = part.Features.ToList()
        Dim originalPatterns = mm.Patterns.ToList()
        Dim originalInstances = mm.PatternInstances.ToList()
        Dim originalAssignments = mm.WorkZoneAssignments.ToList()

        Dim originalIndices =
        mm.WorkZoneAssignments.Select(
            Function(a) a.WorkZoneIndex).ToList()

        Dim originalGeometryIDs =
        part.Geometry.Select(Function(e) e.ID).ToList()

        Dim originalFeatureIDs =
        mm.ManufacturingGeometry.Select(
            Function(f) f.ID).ToList()

        '====================================================
        ' Reusable state verification.
        '====================================================

        Dim collectionsPreserved As Func(Of Boolean) =
        Function()

            Return sheet.WorkZones Is originalZoneList AndAlso
                   mm.WorkZones Is originalZoneList AndAlso
                   part.Geometry Is originalGeometryList AndAlso
                   part.GeoProfiles Is originalProfileList AndAlso
                   mm.ManufacturingGeometry Is originalManufacturingList AndAlso
                   part.Features Is originalPartFeatureList AndAlso
                   mm.Patterns Is originalPatternList AndAlso
                   mm.PatternInstances Is originalInstanceList AndAlso
                   mm.WorkZoneAssignments Is originalAssignmentList AndAlso
                   profile.Entities Is originalProfileEntities AndAlso
                   profile.Segments Is originalProfileSegments

        End Function

        Dim originalStateRestored As Func(Of Boolean) =
        Function()

            Return sheet.WorkZones.SequenceEqual(originalZones) AndAlso
                   part.Geometry.SequenceEqual(originalGeometry) AndAlso
                   part.GeoProfiles.SequenceEqual(originalProfiles) AndAlso
                   mm.ManufacturingGeometry.SequenceEqual(originalManufacturing) AndAlso
                   part.Features.SequenceEqual(originalPartFeatures) AndAlso
                   mm.Patterns.SequenceEqual(originalPatterns) AndAlso
                   mm.PatternInstances.SequenceEqual(originalInstances) AndAlso
                   mm.WorkZoneAssignments.SequenceEqual(originalAssignments) AndAlso
                   mm.WorkZoneAssignments.Select(
                       Function(a) a.WorkZoneIndex).SequenceEqual(originalIndices) AndAlso
                   zone1.Index = 0 AndAlso
                   zone2.Index = 1 AndAlso
                   zone3.Index = 2

        End Function

        Dim removalStateCorrect As Func(Of Boolean) =
        Function()

            Return sheet.WorkZones.SequenceEqual(
                       New WorkZone() {zone1, zone3}) AndAlso
                   part.Geometry.SequenceEqual(
                       New GeoEntity() {
                           circle1, circle3,
                           unassignedCircle, nullableCircle}) AndAlso
                   part.GeoProfiles.Count = 0 AndAlso
                   mm.ManufacturingGeometry.SequenceEqual(
                       New MachiningFeature() {
                           hole1, hole3, unassignedHole}) AndAlso
                   part.Features.SequenceEqual(
                       New MachiningFeature() {
                           hole1, unassignedHole}) AndAlso
                   mm.PatternInstances.SequenceEqual(
                       New PatternInstance() {
                           instance1, instance3}) AndAlso
                   mm.Patterns.SequenceEqual(originalPatterns) AndAlso
                   mm.WorkZoneAssignments.SequenceEqual(
                       New MM3WorkZoneAssignment() {
                           a1, a3, a5, a7, a8, a10, a11}) AndAlso
                   zone1.Index = 0 AndAlso
                   zone3.Index = 1 AndAlso
                   a1.WorkZoneIndex.GetValueOrDefault(-1) = 0 AndAlso
                   a3.WorkZoneIndex.GetValueOrDefault(-1) = 1 AndAlso
                   a5.WorkZoneIndex.GetValueOrDefault(-1) = 0 AndAlso
                   a7.WorkZoneIndex.GetValueOrDefault(-1) = 1 AndAlso
                   a8.WorkZoneIndex.GetValueOrDefault(-1) = 0 AndAlso
                   a10.WorkZoneIndex.GetValueOrDefault(-1) = 1 AndAlso
                   Not a11.WorkZoneIndex.HasValue

        End Function

        '====================================================
        ' TEST GROUP 1
        ' Remove the middle WorkZone.
        '====================================================

        Debug.WriteLine("--- Remove populated WorkZone ---")

        Dim ok As Boolean =
        RemoveWorkZoneWithUndo(history, sheet, zone2)

        check("Remove populated WorkZone accepted", ok)

        If ok Then

            check("Correct WorkZone removed",
              sheet.WorkZones.Count = 2 AndAlso
              Not sheet.WorkZones.Contains(zone2))

            check("Assigned independent PartGeo removed",
              Not part.Geometry.Contains(circle2))

            check("Assigned GeoProfile removed",
              Not part.GeoProfiles.Contains(profile))

            check("Profile constituent geometry removed",
              Not part.Geometry.Contains(l1) AndAlso
              Not part.Geometry.Contains(l2) AndAlso
              Not part.Geometry.Contains(l3) AndAlso
              Not part.Geometry.Contains(l4))

            check("Assigned ManufacturingGeo removed",
              Not mm.ManufacturingGeometry.Contains(hole2))

            check("Part.Features ownership maintained",
              part.Features.Count = 2 AndAlso
              Not part.Features.Contains(hole2) AndAlso
              Not part.Features.Contains(hole3))

            check("Assigned PatternInstance removed",
              Not mm.PatternInstances.Contains(instance2))

            check("All Pattern definitions retained",
              mm.Patterns.SequenceEqual(originalPatterns))

            check("Zero-instance Pattern retained",
              mm.Patterns.Contains(pattern2) AndAlso
              Not mm.PatternInstances.Any(
                  Function(i) i.PatternID = pattern2.ID))

            check("Previously unused Pattern retained",
              mm.Patterns.Contains(unusedPattern))

            check("Unassigned PartGeo preserved",
              part.Geometry.Contains(unassignedCircle))

            check("Unassigned ManufacturingGeo preserved",
              mm.ManufacturingGeometry.Contains(unassignedHole))

            check("Nullable assignment preserved",
              mm.WorkZoneAssignments.Contains(a11) AndAlso
              Not a11.WorkZoneIndex.HasValue)

            check("Other WorkZone geometry preserved",
              part.Geometry.Contains(circle1) AndAlso
              part.Geometry.Contains(circle3) AndAlso
              mm.ManufacturingGeometry.Contains(hole1) AndAlso
              mm.ManufacturingGeometry.Contains(hole3))

            check("Other PatternInstances preserved",
              mm.PatternInstances.Contains(instance1) AndAlso
              mm.PatternInstances.Contains(instance3))

            check("Remaining WorkZones renumbered",
              zone1.Index = 0 AndAlso zone3.Index = 1)

            check("Assignments remapped correctly",
              a3.WorkZoneIndex.GetValueOrDefault(-1) = 1 AndAlso
              a7.WorkZoneIndex.GetValueOrDefault(-1) = 1 AndAlso
              a10.WorkZoneIndex.GetValueOrDefault(-1) = 1)

            check("Obsolete assignments removed",
              mm.WorkZoneAssignments.Count = 7 AndAlso
              Not mm.WorkZoneAssignments.Contains(a2) AndAlso
              Not mm.WorkZoneAssignments.Contains(a4) AndAlso
              Not mm.WorkZoneAssignments.Contains(a6) AndAlso
              Not mm.WorkZoneAssignments.Contains(a9))

            check("All collection references preserved",
              collectionsPreserved())

            check("Complete removal state correct",
              removalStateCorrect())

            check("One Undo transaction recorded",
              history.UndoCount = 1 AndAlso
              history.RedoCount = 0)

            '================================================
            ' TEST GROUP 2
            ' Undo and Redo.
            '================================================

            Debug.WriteLine("--- Undo and Redo ---")

            check("Undo removal accepted", history.Undo())

            check("Original model membership and ordering restored",
              originalStateRestored())

            check("Original collection references restored",
              collectionsPreserved())

            check("Original geometry IDs restored",
              part.Geometry.Select(
                  Function(e) e.ID).SequenceEqual(originalGeometryIDs))

            check("Original manufacturing IDs restored",
              mm.ManufacturingGeometry.Select(
                  Function(f) f.ID).SequenceEqual(originalFeatureIDs))

            check("Original profile identity and ID restored",
              part.GeoProfiles.Count = 1 AndAlso
              part.GeoProfiles(0) Is profile AndAlso
              profile.ID = 100)

            check("Original profile closure and area restored",
              profile.IsClosed AndAlso profile.SignedArea = 16)

            check("Original profile entity membership restored",
              profile.Entities.SequenceEqual(
                  New GeoEntity() {l1, l2, l3, l4}))

            check("Original profile segments restored",
              profile.Segments.SequenceEqual(
                  New GeoProfileSegment() {
                      segment1, segment2, segment3, segment4}))

            check("Profile traversal direction retained",
              Not segment1.Reversed AndAlso
              Not segment2.Reversed AndAlso
              segment3.Reversed AndAlso
              Not segment4.Reversed)

            check("Shared geometry endpoints retained",
              l1.EndPoint Is l2.StartPoint AndAlso
              l2.EndPoint Is l3.EndPoint)

            check("Original PatternInstance identity restored",
              mm.PatternInstances.Contains(instance2) AndAlso
              instance2.ID = 402 AndAlso
              instance2.PatternID = pattern2.ID)

            check("Undo history counts correct",
              history.UndoCount = 0 AndAlso
              history.RedoCount = 1)

            check("Redo removal accepted", history.Redo())

            check("Redo reproduces complete removal",
              removalStateCorrect())

            check("Redo preserves collection references",
              collectionsPreserved())

            '================================================
            ' TEST GROUP 3
            ' Repeated Undo/Redo cycles.
            '================================================

            Debug.WriteLine("--- Repeated Undo/Redo ---")

            For cycle As Integer = 1 To 3

                check($"Cycle {cycle}: Undo accepted",
                  history.Undo())

                check($"Cycle {cycle}: Original state restored",
                  originalStateRestored())

                check($"Cycle {cycle}: Redo accepted",
                  history.Redo())

                check($"Cycle {cycle}: Removal state restored",
                  removalStateCorrect())

                check($"Cycle {cycle}: Collection references retained",
                  collectionsPreserved())

            Next

            check("Final Undo accepted", history.Undo())

            check("Final original state restored",
              originalStateRestored())

        End If

        '====================================================
        ' TEST GROUP 4
        ' Reject invalid operations.
        '====================================================

        Debug.WriteLine("--- Invalid removal requests ---")

        Dim undoBefore As Integer = history.UndoCount
        Dim redoBefore As Integer = history.RedoCount

        check("Nothing WorkZone rejected",
          Not RemoveWorkZoneWithUndo(
              history, sheet, Nothing))

        check("Foreign WorkZone rejected",
          Not RemoveWorkZoneWithUndo(
              history, sheet,
              New WorkZone With {.Index = 1}))

        ' Invalid assignment index.
        a3.WorkZoneIndex = 999

        check("Invalid assignment index rejected",
          Not RemoveWorkZoneWithUndo(
              history, sheet, zone2))

        check("Rejected removal did not modify invalid assignment",
          a3.WorkZoneIndex.GetValueOrDefault(-1) = 999)

        a3.WorkZoneIndex = 2

        ' Duplicate WorkZone index.
        zone3.Index = 1

        check("Duplicate WorkZone index rejected",
          Not RemoveWorkZoneWithUndo(
              history, sheet, zone2))

        zone3.Index = 2

        ' Break shared collection ownership temporarily.
        mm.WorkZones = sheet.WorkZones.ToList()

        check("Inconsistent WorkZone ownership rejected",
          Not RemoveWorkZoneWithUndo(
              history, sheet, zone2))

        mm.WorkZones = originalZoneList

        check("Rejected operations preserve original model",
          originalStateRestored())

        check("Rejected operations preserve collection references",
          collectionsPreserved())

        check("Rejected operations preserve Undo/Redo history",
          history.UndoCount = undoBefore AndAlso
          history.RedoCount = redoBefore)

        '====================================================
        ' TEST GROUP 5
        ' Remove an empty WorkZone.
        '====================================================

        Debug.WriteLine("--- Remove empty WorkZone ---")

        Dim emptyHistory As New UndoRedoHistory
        Dim emptySheet As New JobSheet

        emptySheet.Parts.Add(New Part)

        Dim emptyMM As MM3 = emptySheet.ManufacturingModel

        emptyMM.WorkZones = emptySheet.WorkZones

        Dim emptyZone1 As New WorkZone With {.Index = 0}
        Dim emptyZone2 As New WorkZone With {.Index = 1}

        emptySheet.WorkZones.AddRange(
        New WorkZone() {emptyZone1, emptyZone2})

        Dim emptyZoneList = emptySheet.WorkZones

        ok = RemoveWorkZoneWithUndo(
        emptyHistory, emptySheet, emptyZone1)

        check("Empty WorkZone removal accepted", ok)

        If ok Then

            check("Remaining empty WorkZone renumbered",
              emptySheet.WorkZones.Count = 1 AndAlso
              emptySheet.WorkZones(0) Is emptyZone2 AndAlso
              emptyZone2.Index = 0)

            check("Undo empty WorkZone removal",
              emptyHistory.Undo())

            check("Both empty WorkZones restored",
              emptySheet.WorkZones.SequenceEqual(
                  New WorkZone() {emptyZone1, emptyZone2}) AndAlso
              emptyZone1.Index = 0 AndAlso
              emptyZone2.Index = 1)

            check("Redo empty WorkZone removal",
              emptyHistory.Redo())

            '================================================
            ' TEST GROUP 6
            ' Remove the last WorkZone.
            '================================================

            Debug.WriteLine("--- Remove last WorkZone ---")

            ok = RemoveWorkZoneWithUndo(
            emptyHistory, emptySheet, emptyZone2)

            check("Last WorkZone removal accepted", ok)

            If ok Then

                check("Zero WorkZones permitted",
                  emptySheet.WorkZones.Count = 0)

                check("Shared empty collection retained",
                  emptySheet.WorkZones Is emptyZoneList AndAlso
                  emptyMM.WorkZones Is emptyZoneList)

                check("Two independent removal transactions",
                  emptyHistory.UndoCount = 2)

                check("Undo last WorkZone removal",
                  emptyHistory.Undo())

                check("Last WorkZone restored",
                  emptySheet.WorkZones.Count = 1 AndAlso
                  emptySheet.WorkZones(0) Is emptyZone2 AndAlso
                  emptyZone2.Index = 0)

                check("Undo previous WorkZone removal",
                  emptyHistory.Undo())

                check("Both WorkZones restored in original order",
                  emptySheet.WorkZones.SequenceEqual(
                      New WorkZone() {emptyZone1, emptyZone2}) AndAlso
                  emptyZone1.Index = 0 AndAlso
                  emptyZone2.Index = 1)

                check("Redo first removal",
                  emptyHistory.Redo())

                check("Redo last removal",
                  emptyHistory.Redo())

                check("Both removals reproduced",
                  emptySheet.WorkZones.Count = 0)

            End If

        End If

        '====================================================
        ' TEST GROUP 7
        ' Remove the last populated WorkZone.
        '====================================================

        Debug.WriteLine("--- Remove last populated WorkZone ---")

        Dim lastHistory As New UndoRedoHistory
        Dim lastSheet As New JobSheet
        Dim lastPart As New Part

        lastSheet.Parts.Add(lastPart)

        Dim lastMM As MM3 = lastSheet.ManufacturingModel

        lastMM.WorkZones = lastSheet.WorkZones

        Dim lastZone As New WorkZone With {.Index = 0}

        lastSheet.WorkZones.Add(lastZone)

        Dim assignedLine As New GeoLine With {
        .StartPoint = New GeoPoint With {.X = 0, .Y = 0},
        .EndPoint = New GeoPoint With {.X = 5, .Y = 0}}

        Dim retainedLine As New GeoLine With {
        .StartPoint = New GeoPoint With {.X = 0, .Y = 2},
        .EndPoint = New GeoPoint With {.X = 5, .Y = 2}}

        lastPart.Geometry.AddRange(
        New GeoEntity() {assignedLine, retainedLine})

        Dim lastAssignment As New MM3WorkZoneAssignment With {
        .Entity = assignedLine,
        .WorkZoneIndex = 0}

        lastMM.WorkZoneAssignments.Add(lastAssignment)

        ok = RemoveWorkZoneWithUndo(
        lastHistory, lastSheet, lastZone)

        check("Last populated WorkZone removal accepted", ok)

        If ok Then

            check("Last WorkZone and assigned geometry removed",
              lastSheet.WorkZones.Count = 0 AndAlso
              Not lastPart.Geometry.Contains(assignedLine) AndAlso
              lastMM.WorkZoneAssignments.Count = 0)

            check("Unassigned geometry survives last zone removal",
              lastPart.Geometry.Count = 1 AndAlso
              lastPart.Geometry(0) Is retainedLine)

            check("Undo last populated WorkZone removal",
              lastHistory.Undo())

            check("Last populated WorkZone state restored",
              lastSheet.WorkZones.Count = 1 AndAlso
              lastSheet.WorkZones(0) Is lastZone AndAlso
              lastPart.Geometry.SequenceEqual(
                  New GeoEntity() {assignedLine, retainedLine}) AndAlso
              lastMM.WorkZoneAssignments.Count = 1 AndAlso
              lastMM.WorkZoneAssignments(0) Is lastAssignment)

            check("Redo last populated WorkZone removal",
              lastHistory.Redo())

            check("Last populated WorkZone removal reproduced",
              lastSheet.WorkZones.Count = 0 AndAlso
              lastPart.Geometry.Count = 1 AndAlso
              lastPart.Geometry(0) Is retainedLine AndAlso
              lastMM.WorkZoneAssignments.Count = 0)

        End If

        '====================================================
        ' Final results.
        '====================================================

        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("==========================================")

    End Sub

#End Region


#Region "Rotate Transaction and Undo/Redo"

    ' The sign convention is the model's world-coordinate convention:
    ' positive angles rotate counterclockwise around the specified pivot.
    Private NotInheritable Class RotationTransform
        Public ReadOnly Degrees As Double
        Public ReadOnly IsMirror As Boolean
        Private ReadOnly _x As Double
        Private ReadOnly _y As Double
        Private ReadOnly _cosine As Double
        Private ReadOnly _sine As Double

        Public Sub New(x As Double, y As Double, angle As Double, Optional mirror As Boolean = False)
            IsMirror = mirror
            _x = x
            _y = y
            Degrees = angle Mod 360.0R

            ' Exact right-angle rotations avoid artificial drift at 90°.
            Select Case Degrees
                Case 0.0R
                    _cosine = 1.0R
                    _sine = 0.0R
                Case 90.0R, -270.0R
                    _cosine = 0.0R
                    _sine = 1.0R
                Case 180.0R, -180.0R
                    _cosine = -1.0R
                    _sine = 0.0R
                Case 270.0R, -90.0R
                    _cosine = 0.0R
                    _sine = -1.0R
                Case Else
                    Dim radians As Double = Degrees * Math.PI / 180.0R
                    _cosine = Math.Cos(radians)
                    _sine = Math.Sin(radians)
            End Select
        End Sub

        Public Function Apply(x As Double, y As Double) As PointD
            If Degrees = 0.0R AndAlso Not IsMirror Then Return New PointD(x, y)
            Dim dx As Double = x - _x
            Dim dy As Double = y - _y
            If IsMirror Then dy = -dy
            Return New PointD(_x + dx * _cosine - dy * _sine,
                              _y + dx * _sine + dy * _cosine)
        End Function
    End Class

    ' Shift both stored angles together, preserving the directed sweep
    ' (including a full circle represented by equal or 360°-apart angles).
    Private Function TryGetRotatedArcAngles(
    arc As GeoArc,
    rotation As RotationTransform,
    ByRef startAngle As Double,
    ByRef endAngle As Double) As Boolean

        If Not IsFinite(arc.Radius) OrElse
       arc.Radius <= 0.0R OrElse
       Not IsFinite(arc.StartAngle) OrElse
       Not IsFinite(arc.EndAngle) Then

            Return False

        End If

        Dim originalSweep As Double = arc.SweepAngle

        If Not IsFinite(originalSweep) Then Return False

        startAngle =
        If(rotation.IsMirror,
           -arc.StartAngle,
           arc.StartAngle) + rotation.Degrees

        endAngle =
        If(rotation.IsMirror,
           -arc.EndAngle,
           arc.EndAngle) + rotation.Degrees

        If Not IsFinite(startAngle) OrElse
       Not IsFinite(endAngle) Then Return False

        Dim clockwise As Boolean =
        arc.IsClockwise Xor rotation.IsMirror

        Dim radians As Double = Math.PI / 180.0R

        Dim newSweep As Double =
        ToolShapes.Geometry2D.GetDirectedArcSweep(
            startAngle * radians,
            endAngle * radians,
            clockwise) / radians

        Return IsFinite(newSweep) AndAlso
           Math.Abs(newSweep - originalSweep) <= 0.0000001R

    End Function

    Private Function NormalizeRotationAngle(angle As Double) As Double
        Dim value As Double = angle Mod 360.0R
        If value < 0.0R Then value += 360.0R
        Return value
    End Function

    ' The resolver is supplied by the caller from the current tool setup.
    ' Nothing = missing/invalid station, False = fixed, True = auto-index.
    ' Never guess when the station cannot be resolved.
    Private Function PrepareHoleRotation(
        hole As HoleFeature,
        rotation As RotationTransform,
        autoIndexResolver As Func(Of Integer, Boolean?)) As Action

        If hole Is Nothing OrElse autoIndexResolver Is Nothing OrElse
           Not IsFinite(hole.X) OrElse Not IsFinite(hole.Y) OrElse
           Not IsFinite(hole.Angle) Then Return Nothing

        Dim canAutoIndex As Boolean? = autoIndexResolver(hole.ToolSetupMemberID)
        If Not canAutoIndex.HasValue Then Return Nothing

        Dim destination As PointD = rotation.Apply(hole.X, hole.Y)
        If Not IsValidMovePoint(destination) Then Return Nothing

        Dim newAngle As Double = hole.Angle
        If canAutoIndex.Value AndAlso (rotation.Degrees <> 0.0R OrElse rotation.IsMirror) Then
            newAngle = NormalizeRotationAngle(
                If(rotation.IsMirror, -NormalizeRotationAngle(hole.Angle), NormalizeRotationAngle(hole.Angle)) + rotation.Degrees)
        End If

        ' Angle is the orientation of a Single Hole. Pattern-specific
        ' parameters are not rewritten and the tool association stays intact.
        Return Sub()
                   hole.X = destination.X
                   hole.Y = destination.Y
                   hole.Angle = newAngle
               End Sub
    End Function

    Public Function RotateGeometryWithUndo(
        history As UndoRedoHistory,
        geometry As List(Of GeoEntity),
        profiles As List(Of GeoProfile),
        manufacturingGeometry As List(Of MachiningFeature),
        partFeatures As List(Of MachiningFeature),
        assignments As List(Of MM3WorkZoneAssignment),
        nextFeatureID As Func(Of Integer),
        selection As IEnumerable(Of isSelectable),
        referenceX As Double,
        referenceY As Double,
        angle As Double,
        copyCount As Integer,
        connectionTolerance As Double,
        autoIndexResolver As Func(Of Integer, Boolean?)) As Boolean
        Return TransformGeometryWithUndo(history, geometry, profiles, manufacturingGeometry, partFeatures, assignments, nextFeatureID, selection, referenceX, referenceY, angle, copyCount, connectionTolerance, autoIndexResolver, False)
    End Function

    Public Function MirrorGeometryWithUndo(
        history As UndoRedoHistory,
        geometry As List(Of GeoEntity),
        profiles As List(Of GeoProfile),
        manufacturingGeometry As List(Of MachiningFeature),
        partFeatures As List(Of MachiningFeature),
        assignments As List(Of MM3WorkZoneAssignment),
        nextFeatureID As Func(Of Integer),
        selection As IEnumerable(Of isSelectable),
        referenceX As Double,
        referenceY As Double,
        referenceX2 As Double,
        referenceY2 As Double,
        mirrorMethod As String,
        mirrorAction As String,
        connectionTolerance As Double,
        autoIndexResolver As Func(Of Integer, Boolean?)) As Boolean
        If Not IsFinite(referenceX) OrElse Not IsFinite(referenceY) Then Return False
        Dim angle As Double
        Select Case mirrorMethod
            Case "About X"
                angle = 0
            Case "About Y"
                angle = 180
            Case "About a Line", "About Line"
                If Not IsFinite(referenceX2) OrElse Not IsFinite(referenceY2) Then Return False
                Dim dx = referenceX2 - referenceX
                Dim dy = referenceY2 - referenceY
                If Not IsFinite(dx) OrElse Not IsFinite(dy) OrElse (dx = 0 AndAlso dy = 0) Then Return False
                angle = 2 * Math.Atan2(dy, dx) * 180 / Math.PI
            Case Else
                Return False
        End Select
        If mirrorAction <> "Move" AndAlso mirrorAction <> "Copy" Then Return False
        Return TransformGeometryWithUndo(history, geometry, profiles, manufacturingGeometry, partFeatures, assignments, nextFeatureID, selection, referenceX, referenceY, angle, If(mirrorAction = "Copy", 1, 0), connectionTolerance, autoIndexResolver, True)
    End Function

    Private Function TransformGeometryWithUndo(
        history As UndoRedoHistory,
        geometry As List(Of GeoEntity),
        profiles As List(Of GeoProfile),
        manufacturingGeometry As List(Of MachiningFeature),
        partFeatures As List(Of MachiningFeature),
        assignments As List(Of MM3WorkZoneAssignment),
        nextFeatureID As Func(Of Integer),
        selection As IEnumerable(Of isSelectable),
        referenceX As Double,
        referenceY As Double,
        angle As Double,
        copyCount As Integer,
        connectionTolerance As Double,
        autoIndexResolver As Func(Of Integer, Boolean?), mirror As Boolean) As Boolean

        If history Is Nothing OrElse history.IsBusy OrElse
           geometry Is Nothing OrElse profiles Is Nothing OrElse
           manufacturingGeometry Is Nothing OrElse selection Is Nothing Then Return False

        If Not IsFinite(referenceX) OrElse Not IsFinite(referenceY) OrElse
           Not IsFinite(angle) OrElse (angle = 0.0R AndAlso Not mirror) OrElse copyCount < 0 OrElse
           Not IsFinite(connectionTolerance) OrElse connectionTolerance < 0.0R Then Return False

        Dim selected As List(Of isSelectable) = selection.ToList()
        If selected.Count = 0 Then Return False

        ' The validated scope is PartGeo and Single Hole. Do not silently
        ' skip a contour, area-clear feature, arrangement or pattern instance.
        For Each item In selected
            If TypeOf item Is GeoEntity OrElse TypeOf item Is GeoProfile Then Continue For
            If item Is Nothing OrElse item.GetType() IsNot GetType(HoleFeature) Then Return False
        Next

        If copyCount > 0 Then
            Dim reducedAngle As Double = angle Mod 360.0R
            Return CopyTransformedGeometryWithUndo(history, geometry, profiles,
                manufacturingGeometry, partFeatures, assignments, nextFeatureID, selected,
                0.0R, 0.0R, copyCount,
                Function(index As Long) New RotationTransform(
                    referenceX, referenceY, reducedAngle * CDbl(index), mirror), autoIndexResolver, If(mirror, "Mirror", "Rotate"))
        End If

        ' Count zero is an in-place rotation, retaining existing identities.
        Dim rotation As New RotationTransform(referenceX, referenceY, angle, mirror)
        Dim entities As New HashSet(Of GeoEntity)(geometry.Where(Function(e) e IsNot Nothing))
        Dim modelProfiles As New HashSet(Of GeoProfile)(profiles.Where(Function(p) p IsNot Nothing))
        Dim features As New HashSet(Of MachiningFeature)(manufacturingGeometry)
        For Each profile In modelProfiles
            If profile.Entities IsNot Nothing Then
                entities.UnionWith(profile.Entities.Where(Function(e) e IsNot Nothing))
            End If
        Next

        Dim selectedEntities As New HashSet(Of GeoEntity)
        Dim selectedHoles As New HashSet(Of HoleFeature)

        For Each item In selected
            If TypeOf item Is GeoEntity Then
                Dim entity = DirectCast(item, GeoEntity)
                If Not entities.Contains(entity) Then Return False
                selectedEntities.Add(entity)
            ElseIf TypeOf item Is GeoProfile Then
                Dim profile = DirectCast(item, GeoProfile)
                If Not modelProfiles.Contains(profile) OrElse
                   profile.Entities Is Nothing OrElse profile.Entities.Count = 0 OrElse
                   profile.Entities.Any(Function(e) e Is Nothing) Then Return False
                selectedEntities.UnionWith(profile.Entities)
            Else
                Dim hole = DirectCast(item, HoleFeature)
                If Not features.Contains(hole) Then Return False
                selectedHoles.Add(hole)
            End If
        Next
        If selectedEntities.Count = 0 AndAlso selectedHoles.Count = 0 Then Return False

        Dim movePlan As New Dictionary(Of GeoEntity, HashSet(Of GeoPoint))
        Dim arcAngles As New Dictionary(Of GeoArc, (StartAngle As Double, EndAngle As Double))
        For Each entity In selectedEntities
            If Not HasValidGeometryPoints(entity) Then Return False
            Dim arc = TryCast(entity, GeoArc)
            If arc IsNot Nothing Then
                Dim startAngle As Double
                Dim endAngle As Double
                If Not TryGetRotatedArcAngles(arc, rotation, startAngle, endAngle) Then Return False
                arcAngles.Add(arc, (startAngle, endAngle))
            End If
            Dim circle = TryCast(entity, GeoCircle)
            If circle IsNot Nothing AndAlso
               (Not IsFinite(circle.Radius) OrElse circle.Radius <= 0.0R) Then Return False
            For Each point In GetGeometryPoints(entity)
                AddPointToMovePlan(movePlan, entity, point)
            Next
        Next

        ' As with Move, existing chain junctions to unselected lines may
        ' stretch. Unselected arcs, circles and unrelated points stay put.
        For Each profile In modelProfiles
            For Each entry In CollectConnectedLineEndPoints(profile, selectedEntities, connectionTolerance)
                For Each point In entry.Value
                    AddPointToMovePlan(movePlan, entry.Key, point)
                Next
            Next
        Next

        Dim pointsToRotate As New HashSet(Of GeoPoint)
        For Each entry In movePlan
            If Not HasValidGeometryPoints(entry.Key) Then Return False
            For Each point In entry.Value
                Dim destination As PointD = rotation.Apply(point.X, point.Y)
                If Not IsValidMovePoint(destination) Then Return False
                ' An unchanged pivot needs no disassociation.
                If destination.X <> point.X OrElse destination.Y <> point.Y Then
                    pointsToRotate.Add(point)
                End If
            Next
        Next

        Dim affectedProfiles As New List(Of GeoProfile)
        For Each profile In modelProfiles
            If profile.Entities IsNot Nothing AndAlso
               profile.Entities.Any(Function(e) e IsNot Nothing AndAlso movePlan.ContainsKey(e)) Then
                affectedProfiles.Add(profile)
            End If
        Next

        Dim holeOperations As New List(Of Action)
        For Each hole In selectedHoles
            Dim operation = PrepareHoleRotation(hole, rotation, autoIndexResolver)
            If operation Is Nothing Then Return False
            holeOperations.Add(operation)
        Next

        Dim capturedEntities As IEnumerable(Of GeoEntity) =
            If(selectedEntities.Count > 0,
               DirectCast(entities, IEnumerable(Of GeoEntity)), Enumerable.Empty(Of GeoEntity)())
        Dim capturedProfiles As IEnumerable(Of GeoProfile) =
            If(selectedEntities.Count > 0,
               DirectCast(modelProfiles, IEnumerable(Of GeoProfile)), Enumerable.Empty(Of GeoProfile)())

        Dim before As Action = CaptureRotateState(capturedEntities, capturedProfiles, selectedHoles)
        Dim committed As Boolean = False
        Try
            For Each point In PrepareSharedPoints(entities, movePlan, pointsToRotate)
                Dim destination As PointD = rotation.Apply(point.X, point.Y)
                point.X = destination.X
                point.Y = destination.Y
            Next

            For Each entry In arcAngles
                entry.Key.StartAngle = entry.Value.StartAngle
                entry.Key.EndAngle = entry.Value.EndAngle
                If mirror Then entry.Key.IsClockwise = Not entry.Key.IsClockwise
            Next
            If mirror Then
                For Each circle In selectedEntities.OfType(Of GeoCircle)()
                    circle.IsClockwise = Not circle.IsClockwise
                Next
            End If

            For Each profile In affectedProfiles
                ' A rigid rotation leaves the original closure and signed
                ' area exactly unchanged for fully selected profiles.
                If profile.Entities.All(Function(e) selectedEntities.Contains(e)) Then
                    If profile.IsClosed AndAlso
                       Not IsProfileGeometricallyClosed(profile, connectionTolerance) Then Return False
                    If mirror Then profile.SignedArea = -profile.SignedArea
                Else
                    UpdateProfileGeometry(profile, connectionTolerance)
                    If Not IsFinite(profile.SignedArea) Then Return False
                End If
            Next

            For Each operation In holeOperations
                operation.Invoke()
            Next

            Dim after As Action = CaptureRotateState(capturedEntities, capturedProfiles, selectedHoles)
            committed = history.RecordAppliedEdit(If(mirror, "Mirror", "Rotate"),
                Function()
                    before.Invoke()
                    Return True
                End Function,
                Function()
                    after.Invoke()
                    Return True
                End Function)

            Return committed
        Finally
            If Not committed Then before.Invoke()
        End Try
    End Function

    ' Move captures positions, shared references and profile metadata.
    ' Rotation additionally changes stored arc and manufacturing angles.
    Private Function CaptureRotateState(
        entities As IEnumerable(Of GeoEntity),
        profiles As IEnumerable(Of GeoProfile),
        holes As IEnumerable(Of HoleFeature)) As Action

        Dim restoreMove As Action = CaptureMoveState(
            entities, profiles, holes.Cast(Of MachiningFeature)())
        Dim extras As New List(Of Action)
        For Each arc In entities.OfType(Of GeoArc)()
            Dim current = arc
            Dim startAngle As Double = current.StartAngle
            Dim endAngle As Double = current.EndAngle
            Dim clockwise As Boolean = current.IsClockwise
            extras.Add(Sub()
                           current.StartAngle = startAngle
                           current.EndAngle = endAngle
                           current.IsClockwise = clockwise
                       End Sub)
        Next
        For Each circle In entities.OfType(Of GeoCircle)()
            Dim current = circle
            Dim clockwise = current.IsClockwise
            extras.Add(Sub() current.IsClockwise = clockwise)
        Next
        For Each hole In holes
            Dim current = hole
            Dim angle As Double = current.Angle
            extras.Add(Sub() current.Angle = angle)
        Next

        Return Sub()
                   restoreMove.Invoke()
                   For Each restore In extras
                       restore.Invoke()
                   Next
               End Sub
    End Function

    Public Sub TestRotateUndoRedo()
        Dim passed As Integer = 0
        Dim failed As Integer = 0
        Dim check As Action(Of String, Boolean) =
            Sub(label As String, condition As Boolean)
                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & label)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & label)
                End If
            End Sub
        Dim near As Func(Of Double, Double, Boolean) =
            Function(actual, expected) Math.Abs(actual - expected) <= 0.00000001R

        Debug.WriteLine("===== ROTATE UNDO REDO TEST =====")
        Dim history As New UndoRedoHistory
        Dim p1 As New GeoPoint With {.X = 2, .Y = 3}
        Dim p2 As New GeoPoint With {.X = 6, .Y = 3}
        Dim p3 As New GeoPoint With {.X = 6, .Y = 5}
        Dim p4 As New GeoPoint With {.X = 2, .Y = 5}
        Dim l1 As New GeoLine With {.StartPoint = p1, .EndPoint = p2, .Selected = True}
        Dim l2 As New GeoLine With {.StartPoint = p2, .EndPoint = p3}
        Dim l3 As New GeoLine With {.StartPoint = p3, .EndPoint = p4}
        Dim l4 As New GeoLine With {.StartPoint = p4, .EndPoint = p1}
        Dim profile As New GeoProfile With {.ID = 10, .IsClosed = True, .SignedArea = 8}
        profile.Entities.AddRange(New GeoEntity() {l1, l2, l3, l4})
        For Each entity In profile.Entities
            profile.Segments.Add(New GeoProfileSegment With {.Entity = entity})
        Next
        Dim circle As New GeoCircle With {
            .Center = New GeoPoint With {.X = 4, .Y = 3}, .Radius = 0.25R, .IsClockwise = True}
        Dim arc As New GeoArc With {
            .Center = New GeoPoint With {.X = 8, .Y = 3},
            .StartPoint = New GeoPoint With {.X = 9, .Y = 3},
            .EndPoint = New GeoPoint With {.X = 8, .Y = 2},
            .StartAngle = 0, .EndAngle = 270, .Radius = 1, .IsClockwise = True}
        Dim fixedHole As New HoleFeature With {
            .ID = 100, .X = 4, .Y = 3, .Angle = 90,
            .ToolSetupMemberID = 1, .IsSelected = True, .SourceGeometryID = circle.ID}
        Dim autoHole As New HoleFeature With {
            .ID = 101, .X = 6, .Y = 3, .Angle = 350, .ToolSetupMemberID = 2}
        autoHole.Parameters.CannedCycle = True
        Dim geometry As New List(Of GeoEntity) From {l1, l2, l3, l4, circle, arc}
        Dim profiles As New List(Of GeoProfile) From {profile}
        Dim features As New List(Of MachiningFeature) From {fixedHole, autoHole}
        Dim partFeatures As New List(Of MachiningFeature) From {fixedHole}
        Dim assignments As New List(Of MM3WorkZoneAssignment) From {
            New MM3WorkZoneAssignment With {.Entity = profile, .WorkZoneIndex = 1},
            New MM3WorkZoneAssignment With {.Entity = fixedHole, .WorkZoneIndex = 2}}
        Dim allocate As Func(Of Integer) = Function() features.Max(Function(f) f.ID) + 1
        Dim resolve As Func(Of Integer, Boolean?) =
            Function(id As Integer) As Boolean?
                Select Case id
                    Case 1
                        Return False
                    Case 2
                        Return True
                    Case Else
                        Return Nothing
                End Select
            End Function
        Dim all As isSelectable() = {profile, l1, circle, arc, fixedHole, autoHole}
        Dim originalSweep As Double = arc.SweepAngle

        Dim ok = RotateGeometryWithUndo(history, geometry, profiles, features, partFeatures,
            assignments, allocate, all, 2, 3, 90, 0, 0.000001R, resolve)
        check("In-place mixed selection accepted", ok)
        If ok Then
            check("Nonzero pivot stays fixed", p1.X = 2 AndAlso p1.Y = 3)
            check("Positive angle rotates CCW", p2.X = 2 AndAlso p2.Y = 7)
            check("Other profile points rotated", p3.X = 0 AndAlso p3.Y = 7 AndAlso p4.X = 0 AndAlso p4.Y = 3)
            check("Shared endpoints retain identity", l1.EndPoint Is p2 AndAlso l2.StartPoint Is p2)
            check("Rigid profile metadata retained exactly", profile.IsClosed AndAlso profile.SignedArea = 8)
            check("Circle center and radius", circle.Center.X = 2 AndAlso circle.Center.Y = 5 AndAlso circle.Radius = 0.25R AndAlso circle.IsClockwise)
            check("Arc center and endpoints rotated", arc.Center.X = 2 AndAlso arc.Center.Y = 9 AndAlso
                arc.StartPoint.X = 2 AndAlso arc.StartPoint.Y = 10 AndAlso arc.EndPoint.X = 3 AndAlso arc.EndPoint.Y = 9)
            check("Arc angle shift and sweep", arc.StartAngle = 90 AndAlso arc.EndAngle = 360 AndAlso
                near(arc.SweepAngle, originalSweep) AndAlso arc.IsClockwise AndAlso arc.Radius = 1)
            check("Fixed hole rotates position only", fixedHole.X = 2 AndAlso fixedHole.Y = 5 AndAlso fixedHole.Angle = 90)
            check("Auto-index wraps orientation", autoHole.X = 2 AndAlso autoHole.Y = 7 AndAlso autoHole.Angle = 80)
            check("Tool IDs and source associations retained", fixedHole.ToolSetupMemberID = 1 AndAlso
                autoHole.ToolSetupMemberID = 2 AndAlso fixedHole.SourceGeometryID = circle.ID)
            check("No new objects for count zero", geometry.Count = 6 AndAlso profiles.Count = 1 AndAlso features.Count = 2 AndAlso assignments.Count = 2)
            check("Selection retained", l1.Selected AndAlso fixedHole.IsSelected)
            check("One Rotate transaction", history.UndoCount = 1 AndAlso history.UndoDescription = "Rotate")
            check("Undo in-place rotation", history.Undo())
            check("Undo coordinates and sharing", p2.X = 6 AndAlso p2.Y = 3 AndAlso l2.StartPoint Is p2)
            check("Undo arc angles and center", arc.StartAngle = 0 AndAlso arc.EndAngle = 270 AndAlso arc.Center.X = 8)
            check("Undo tool orientation", autoHole.Angle = 350 AndAlso autoHole.X = 6 AndAlso autoHole.Y = 3)
            check("Redo in-place rotation", history.Redo())
            check("Redo orientations and points", autoHole.Angle = 80 AndAlso arc.StartAngle = 90 AndAlso p2.Y = 7)
            check("Undo before rotational copies", history.Undo())
        End If

        ok = RotateGeometryWithUndo(history, geometry, profiles, features, partFeatures,
            assignments, allocate, all, 2, 3, 90, 3, 0.000001R, resolve)
        check("Three rotational copies accepted", ok)
        If ok Then
            check("Exact collection counts", geometry.Count = 24 AndAlso profiles.Count = 4 AndAlso
                features.Count = 8 AndAlso partFeatures.Count = 4 AndAlso assignments.Count = 8)
            Dim copiedLine = DirectCast(geometry(6), GeoLine)
            Dim copiedLine2 = DirectCast(geometry(12), GeoLine)
            Dim copiedLine3 = DirectCast(geometry(18), GeoLine)
            check("Incremental 90/180/270 degree copies", copiedLine.EndPoint.X = 2 AndAlso copiedLine.EndPoint.Y = 7 AndAlso
                copiedLine2.EndPoint.X = -2 AndAlso copiedLine2.EndPoint.Y = 3 AndAlso
                copiedLine3.EndPoint.X = 2 AndAlso copiedLine3.EndPoint.Y = -1)
            check("Independent copied points", copiedLine.StartPoint IsNot p1 AndAlso copiedLine.StartPoint IsNot copiedLine2.StartPoint)
            check("Original unchanged and selected", p2.X = 6 AndAlso p2.Y = 3 AndAlso l1.Selected AndAlso Not copiedLine.Selected)
            check("Copy profile membership and shared endpoints", profiles(1).Entities(0) Is copiedLine AndAlso
                copiedLine.EndPoint Is DirectCast(geometry(7), GeoLine).StartPoint)
            check("Copy profile area and closure", profiles.Skip(1).All(Function(p) p.IsClosed AndAlso p.SignedArea = 8))
            Dim copiedArc = DirectCast(geometry(11), GeoArc)
            check("Copy CW arc sweep and angle", copiedArc.StartAngle = 90 AndAlso copiedArc.EndAngle = 360 AndAlso near(copiedArc.SweepAngle, originalSweep))
            Dim fixedCopy = DirectCast(features(2), HoleFeature)
            Dim autoCopy = DirectCast(features(3), HoleFeature)
            check("Fixed copies retain orientation", fixedCopy.Angle = 90 AndAlso DirectCast(features(4), HoleFeature).Angle = 90 AndAlso
                DirectCast(features(6), HoleFeature).Angle = 90)
            check("Auto-index orientations incremental", autoCopy.Angle = 80 AndAlso DirectCast(features(5), HoleFeature).Angle = 170 AndAlso
                DirectCast(features(7), HoleFeature).Angle = 260)
            check("Copied source association remapped", fixedCopy.SourceGeometryID = geometry(10).ID)
            check("Source and parameters independent", autoHole.Angle = 350 AndAlso autoCopy.Parameters IsNot autoHole.Parameters AndAlso autoCopy.Parameters.CannedCycle)
            check("Copy WorkZone inheritance", assignments.Any(Function(a) a.Entity Is fixedCopy AndAlso a.WorkZoneIndex.GetValueOrDefault() = 2))
            check("New unique IDs", geometry.Select(Function(e) e.ID).Distinct().Count() = geometry.Count AndAlso
                features.Select(Function(f) f.ID).Distinct().Count() = features.Count)
            check("Copy history labeled Rotate", history.UndoCount = 1 AndAlso history.UndoDescription = "Rotate" AndAlso Not history.CanRedo)
            check("One Undo removes all rotational copies", history.Undo() AndAlso geometry.Count = 6 AndAlso features.Count = 2 AndAlso assignments.Count = 2)
            check("Redo restores exact copy identity", history.Redo() AndAlso geometry(6) Is copiedLine AndAlso features(2) Is fixedCopy)
            check("Undo rotational copies", history.Undo())
        End If

        Dim redoCount As Integer = history.RedoCount
        Dim unknown As New HoleFeature With {.ID = 102, .X = 2, .Y = 5, .Angle = 0, .ToolSetupMemberID = 99}
        features.Add(unknown)
        check("Unknown station rejects mixed in-place rotation", Not RotateGeometryWithUndo(history, geometry, profiles,
            features, partFeatures, assignments, allocate, New isSelectable() {l1, unknown}, 2, 3, 90, 0, 0.000001R, resolve))
        check("Unknown station rejects rotational copies", Not RotateGeometryWithUndo(history, geometry, profiles,
            features, partFeatures, assignments, allocate, New isSelectable() {l1, unknown}, 2, 3, 90, 2, 0.000001R, resolve))
        features.Remove(unknown)
        Dim unsupported As New ContourFeature With {.ID = 103}
        features.Add(unsupported)
        check("Unverified manufacturing feature rejected atomically", Not RotateGeometryWithUndo(history, geometry, profiles,
            features, partFeatures, assignments, allocate, New isSelectable() {l1, unsupported}, 2, 3, 90, 0, 0.000001R, resolve))
        features.Remove(unsupported)
        check("Rejected operations preserve state and Redo", p2.X = 6 AndAlso p2.Y = 3 AndAlso geometry.Count = 6 AndAlso
            features.Count = 2 AndAlso assignments.Count = 2 AndAlso history.RedoCount = redoCount)
        check("Zero angle rejected", Not RotateGeometryWithUndo(history, geometry, profiles, features, partFeatures,
            assignments, allocate, all, 2, 3, 0, 0, 0.000001R, resolve))
        check("Negative count rejected", Not RotateGeometryWithUndo(history, geometry, profiles, features, partFeatures,
            assignments, allocate, all, 2, 3, 90, -1, 0.000001R, resolve))
        check("Nonfinite angle rejected", Not RotateGeometryWithUndo(history, geometry, profiles, features, partFeatures,
            assignments, allocate, all, 2, 3, Double.NaN, 1, 0.000001R, resolve))

        ok = RotateGeometryWithUndo(history, geometry, profiles, features, partFeatures, assignments,
            allocate, New isSelectable() {l1}, 2, 3, -90, 0, 0.000001R, resolve)
        check("Partial profile clockwise rotation accepted", ok)
        If ok Then
            check("Selected line and connected endpoint rotate", p2.X = 2 AndAlso p2.Y = -1 AndAlso l2.StartPoint Is p2)
            check("Unselected far endpoint stays put", p3.X = 6 AndAlso p3.Y = 5)
            check("Unselected circle and hole remain unchanged", circle.Center.X = 4 AndAlso fixedHole.X = 4)
            check("Undo partial profile", history.Undo() AndAlso p2.X = 6 AndAlso p2.Y = 3 AndAlso profile.SignedArea = 8)
        End If

        ok = RotateGeometryWithUndo(history, geometry, profiles, features, partFeatures, assignments,
            allocate, New isSelectable() {autoHole}, 2, 3, -30, 1, 0.000001R, resolve)
        check("Negative non-quadrant angle copy accepted", ok)
        If ok Then
            Dim copiedHole = DirectCast(features.Last(), HoleFeature)
            check("Clockwise position and orientation", near(copiedHole.X, 2 + 2 * Math.Sqrt(3)) AndAlso
                near(copiedHole.Y, 1) AndAlso copiedHole.Angle = 320)
            check("Undo independent negative copy", history.Undo())
        End If

        ' A selected line shares a point with an unselected arc.
        Dim sharedPoint = arc.StartPoint
        Dim attached As New GeoLine With {.StartPoint = sharedPoint,
            .EndPoint = New GeoPoint With {.X = 10, .Y = 3}}
        geometry.Add(attached)
        ok = RotateGeometryWithUndo(history, geometry, profiles, features, partFeatures, assignments,
            allocate, New isSelectable() {attached}, 8, 3, 90, 0, 0.000001R, resolve)
        check("Line attached to unselected arc accepted", ok)
        If ok Then
            check("Unselected arc disassociated and unchanged", arc.StartPoint IsNot attached.StartPoint AndAlso
                arc.StartPoint.X = 9 AndAlso arc.StartPoint.Y = 3 AndAlso arc.StartAngle = 0)
            check("Undo restores original shared reference", history.Undo() AndAlso arc.StartPoint Is sharedPoint AndAlso attached.StartPoint Is sharedPoint)
            check("Redo restores separate point", history.Redo() AndAlso arc.StartPoint IsNot attached.StartPoint)
            check("Undo disassociation", history.Undo())
        End If
        geometry.Remove(attached)

        ' Arc parameterization across zero and a full circle.
        Dim crossing As New GeoArc With {
            .Center = New GeoPoint With {.X = 0, .Y = 0},
            .StartPoint = New GeoPoint With {.X = Math.Cos(350 * Math.PI / 180), .Y = Math.Sin(350 * Math.PI / 180)},
            .EndPoint = New GeoPoint With {.X = Math.Cos(10 * Math.PI / 180), .Y = Math.Sin(10 * Math.PI / 180)},
            .Radius = 1, .StartAngle = 350, .EndAngle = 10, .IsClockwise = False}
        Dim fullArc As New GeoArc With {
            .Center = New GeoPoint With {.X = 0, .Y = 0},
            .StartPoint = New GeoPoint With {.X = 2, .Y = 0},
            .EndPoint = New GeoPoint With {.X = 2, .Y = 0},
            .Radius = 2, .StartAngle = 0, .EndAngle = 360, .IsClockwise = False}
        geometry.Add(crossing)
        geometry.Add(fullArc)
        Dim crossingSweep As Double = crossing.SweepAngle
        Dim fullSweep As Double = fullArc.SweepAngle
        ok = RotateGeometryWithUndo(history, geometry, profiles, features, partFeatures, assignments,
            allocate, New isSelectable() {crossing, fullArc}, 0, 0, 20, 0, 0.000001R, resolve)
        check("CCW zero-crossing and full-circle rotation accepted", ok)
        If ok Then
            check("CCW sweep preserved", near(crossing.SweepAngle, crossingSweep) AndAlso Not crossing.IsClockwise)
            check("Full-circle sweep preserved", near(fullArc.SweepAngle, fullSweep) AndAlso Not fullArc.IsClockwise)
            check("Rotated arc endpoint agrees with stored angle", near(crossing.StartPoint.X, Math.Cos(crossing.StartAngle * Math.PI / 180)) AndAlso
                near(crossing.StartPoint.Y, Math.Sin(crossing.StartAngle * Math.PI / 180)))
            check("Undo restores full-circle and crossing angles", history.Undo() AndAlso crossing.StartAngle = 350 AndAlso
                crossing.EndAngle = 10 AndAlso fullArc.StartAngle = 0 AndAlso fullArc.EndAngle = 360)
        End If
        geometry.Remove(crossing)
        geometry.Remove(fullArc)

        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")
    End Sub

#End Region

    Public Sub TestMirrorUndoRedo()
        Dim passed As Integer = 0
        Dim failed As Integer = 0
        Dim check As Action(Of String, Boolean) =
            Sub(label As String, condition As Boolean)
                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & label)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & label)
                End If
            End Sub
        Dim near As Func(Of Double, Double, Boolean) =
            Function(actual, expected) Math.Abs(actual - expected) <= 0.00000001R

        Debug.WriteLine("===== MIRROR UNDO REDO TEST =====")
        Dim history As New UndoRedoHistory
        Dim p1 As New GeoPoint With {.X = 2, .Y = 3}
        Dim p2 As New GeoPoint With {.X = 6, .Y = 3}
        Dim p3 As New GeoPoint With {.X = 6, .Y = 5}
        Dim p4 As New GeoPoint With {.X = 2, .Y = 5}
        Dim l1 As New GeoLine With {.StartPoint = p1, .EndPoint = p2, .Selected = True}
        Dim l2 As New GeoLine With {.StartPoint = p2, .EndPoint = p3}
        Dim l3 As New GeoLine With {.StartPoint = p3, .EndPoint = p4}
        Dim l4 As New GeoLine With {.StartPoint = p4, .EndPoint = p1}
        Dim profile As New GeoProfile With {.ID = 10, .IsClosed = True, .SignedArea = 8}
        profile.Entities.AddRange(New GeoEntity() {l1, l2, l3, l4})
        For Each entity In profile.Entities
            profile.Segments.Add(New GeoProfileSegment With {.Entity = entity})
        Next
        Dim circle As New GeoCircle With {
            .Center = New GeoPoint With {.X = 4, .Y = 3}, .Radius = 0.25R, .IsClockwise = True}
        Dim arc As New GeoArc With {
            .Center = New GeoPoint With {.X = 8, .Y = 3},
            .StartPoint = New GeoPoint With {.X = 9, .Y = 3},
            .EndPoint = New GeoPoint With {.X = 8, .Y = 2},
            .StartAngle = 0, .EndAngle = 270, .Radius = 1, .IsClockwise = True}
        Dim fixedHole As New HoleFeature With {
            .ID = 100, .X = 4, .Y = 3, .Angle = 90,
            .ToolSetupMemberID = 1, .IsSelected = True, .SourceGeometryID = circle.ID}
        Dim autoHole As New HoleFeature With {
            .ID = 101, .X = 6, .Y = 3, .Angle = 350, .ToolSetupMemberID = 2}
        autoHole.Parameters.CannedCycle = True
        Dim geometry As New List(Of GeoEntity) From {l1, l2, l3, l4, circle, arc}
        Dim profiles As New List(Of GeoProfile) From {profile}
        Dim features As New List(Of MachiningFeature) From {fixedHole, autoHole}
        Dim partFeatures As New List(Of MachiningFeature) From {fixedHole}
        Dim assignments As New List(Of MM3WorkZoneAssignment) From {
            New MM3WorkZoneAssignment With {.Entity = profile, .WorkZoneIndex = 1},
            New MM3WorkZoneAssignment With {.Entity = fixedHole, .WorkZoneIndex = 2}}
        Dim allocate As Func(Of Integer) = Function() features.Max(Function(f) f.ID) + 1
        Dim resolve As Func(Of Integer, Boolean?) =
            Function(id As Integer) As Boolean?
                Select Case id
                    Case 1
                        Return False
                    Case 2
                        Return True
                    Case Else
                        Return Nothing
                End Select
            End Function
        Dim all As isSelectable() = {profile, l1, circle, arc, fixedHole, autoHole}
        Dim originalSweep As Double = arc.SweepAngle

        Dim run As Func(Of String, String, Double, Double, Boolean) =
            Function(method, action, x2, y2) MirrorGeometryWithUndo(history, geometry, profiles,
                features, partFeatures, assignments, allocate, all, 2, 3, x2, y2, method, action, 0.000001R, resolve)
        Dim ok = run("About X", "Move", 0, 0)
        check("Mirror X mixed selection", ok)
        If ok Then
            check("Horizontal axis and shared endpoints", p2.X = 6 AndAlso p2.Y = 3 AndAlso p3.Y = 1 AndAlso l2.StartPoint Is p2)
            check("Profile winding", profile.IsClosed AndAlso profile.SignedArea = -8)
            check("Arc sweep and direction", near(arc.SweepAngle, originalSweep) AndAlso Not arc.IsClockwise AndAlso arc.EndPoint.Y = 4)
            check("Circle winding", Not circle.IsClockwise AndAlso circle.Radius = 0.25R)
            check("Fixed and auto-index orientations", fixedHole.Angle = 90 AndAlso autoHole.Angle = 10)
            check("Mirror history label", history.UndoDescription = "Mirror" AndAlso history.UndoCount = 1)
            check("Undo restores winding and orientation", history.Undo() AndAlso arc.IsClockwise AndAlso circle.IsClockwise AndAlso profile.SignedArea = 8 AndAlso autoHole.Angle = 350)
            check("Redo restores reflection", history.Redo() AndAlso Not arc.IsClockwise AndAlso p3.Y = 1)
            check("Undo before copy", history.Undo())
        End If
        ok = run("About Y", "Copy", 0, 0)
        check("Mirror Y copy accepted", ok)
        If ok Then
            Dim cp = DirectCast(geometry(6), GeoLine)
            Dim ca = DirectCast(geometry(11), GeoArc)
            Dim ch = DirectCast(features(3), HoleFeature)
            check("Vertical axis reflection", cp.EndPoint.X = -2 AndAlso cp.EndPoint.Y = 3)
            check("Original selection unchanged", l1.Selected AndAlso Not cp.Selected AndAlso p2.X = 6)
            check("Copy profile winding", profiles(1).SignedArea = -8 AndAlso profiles(1).IsClosed)
            check("Copy arc direction and sweep", Not ca.IsClockwise AndAlso near(ca.SweepAngle, originalSweep))
            check("Copy circle direction", Not DirectCast(geometry(10), GeoCircle).IsClockwise)
            check("Copy fixed and auto orientation", DirectCast(features(2), HoleFeature).Angle = 90 AndAlso ch.Angle = 190)
            check("Copy assignment and source", assignments.Count = 4 AndAlso DirectCast(features(2), HoleFeature).SourceGeometryID = geometry(10).ID)
            check("One copy transaction", history.UndoCount = 1 AndAlso history.UndoDescription = "Mirror")
            check("Undo removes copies", history.Undo() AndAlso geometry.Count = 6 AndAlso features.Count = 2)
            check("Redo restores copies", history.Redo() AndAlso geometry(6) Is cp)
            check("Undo before diagonal", history.Undo())
        End If
        ok = run("About a Line", "Move", 3, 4)
        check("Diagonal accepted", ok)
        If ok Then
            check("Diagonal swaps relative coordinates", near(p2.X, 2) AndAlso near(p2.Y, 7))
            check("Diagonal auto orientation", near(autoHole.Angle, 100))
            check("Diagonal undo", history.Undo())
        End If
        check("Coincident points rejected", Not run("About a Line", "Move", 2, 3))
        check("Invalid method rejected", Not run("Invalid", "Move", 0, 0))
        check("Invalid action rejected", Not run("About X", "Invalid", 0, 0))
        check("Invalid coordinate rejected", Not run("About a Line", "Copy", Double.NaN, 3))
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")
    End Sub


    ' Insert this entire region immediately before End Module in existing modEdit.vb.
#Region "Scale Transaction and Undo/Redo"

    Public Function ScaleGeometryWithUndo(
        history As UndoRedoHistory,
        geometry As List(Of GeoEntity),
        profiles As List(Of GeoProfile),
        manufacturingGeometry As List(Of MachiningFeature),
        selection As IEnumerable(Of isSelectable),
        referenceX As Double,
        referenceY As Double,
        factor As Double,
        connectionTolerance As Double) As Boolean

        If history Is Nothing OrElse history.IsBusy OrElse
           geometry Is Nothing OrElse profiles Is Nothing OrElse
           manufacturingGeometry Is Nothing OrElse selection Is Nothing Then Return False
        If Not IsFinite(referenceX) OrElse Not IsFinite(referenceY) OrElse
           Not IsFinite(factor) OrElse factor <= 0.0R OrElse factor = 1.0R OrElse
           Not IsFinite(connectionTolerance) OrElse connectionTolerance < 0.0R Then Return False

        Dim selected As List(Of isSelectable) = selection.ToList()
        If selected.Count = 0 Then Return False
        For Each item In selected
            If TypeOf item Is GeoEntity OrElse TypeOf item Is GeoProfile Then Continue For
            If item Is Nothing OrElse item.GetType() IsNot GetType(HoleFeature) Then Return False
        Next

        Dim scalePoint As Func(Of Double, Double, PointD) =
            Function(x, y) New PointD(referenceX + (x - referenceX) * factor,
                                     referenceY + (y - referenceY) * factor)

        Dim entities As New HashSet(Of GeoEntity)(geometry.Where(Function(e) e IsNot Nothing))
        Dim modelProfiles As New HashSet(Of GeoProfile)(profiles.Where(Function(p) p IsNot Nothing))
        Dim features As New HashSet(Of MachiningFeature)(manufacturingGeometry)
        For Each profile In modelProfiles
            If profile.Entities IsNot Nothing Then
                entities.UnionWith(profile.Entities.Where(Function(e) e IsNot Nothing))
            End If
        Next

        Dim selectedEntities As New HashSet(Of GeoEntity)
        Dim selectedHoles As New HashSet(Of HoleFeature)

        For Each item In selected
            If TypeOf item Is GeoEntity Then
                Dim entity = DirectCast(item, GeoEntity)
                If Not entities.Contains(entity) Then Return False
                selectedEntities.Add(entity)
            ElseIf TypeOf item Is GeoProfile Then
                Dim profile = DirectCast(item, GeoProfile)
                If Not modelProfiles.Contains(profile) OrElse
                   profile.Entities Is Nothing OrElse profile.Entities.Count = 0 OrElse
                   profile.Entities.Any(Function(e) e Is Nothing) Then Return False
                selectedEntities.UnionWith(profile.Entities)
            Else
                Dim hole = DirectCast(item, HoleFeature)
                If Not features.Contains(hole) Then Return False
                selectedHoles.Add(hole)
            End If
        Next
        If selectedEntities.Count = 0 AndAlso selectedHoles.Count = 0 Then Return False

        Dim movePlan As New Dictionary(Of GeoEntity, HashSet(Of GeoPoint))
        Dim arcRadii As New Dictionary(Of GeoArc, Double)
        Dim circleRadii As New Dictionary(Of GeoCircle, Double)
        For Each entity In selectedEntities
            If Not HasValidGeometryPoints(entity) Then Return False
            Dim arc = TryCast(entity, GeoArc)
            If arc IsNot Nothing Then
                Dim radius As Double = arc.Radius * factor
                If Not IsFinite(radius) OrElse radius <= 0.0R OrElse
                   Not IsFinite(arc.StartAngle) OrElse Not IsFinite(arc.EndAngle) Then Return False
                arcRadii.Add(arc, radius)
            End If
            Dim circle = TryCast(entity, GeoCircle)
            If circle IsNot Nothing Then
                Dim radius As Double = circle.Radius * factor
                If Not IsFinite(radius) OrElse radius <= 0.0R Then Return False
                circleRadii.Add(circle, radius)
            End If
            For Each point In GetGeometryPoints(entity)
                AddPointToMovePlan(movePlan, entity, point)
            Next
        Next

        ' As with Move, existing chain junctions to unselected lines may
        ' stretch. Unselected arcs, circles and unrelated points stay put.
        For Each profile In modelProfiles
            For Each entry In CollectConnectedLineEndPoints(profile, selectedEntities, connectionTolerance)
                For Each point In entry.Value
                    AddPointToMovePlan(movePlan, entry.Key, point)
                Next
            Next
        Next

        Dim pointsToScale As New HashSet(Of GeoPoint)
        For Each entry In movePlan
            If Not HasValidGeometryPoints(entry.Key) Then Return False
            For Each point In entry.Value
                Dim destination As PointD = scalePoint(point.X, point.Y)
                If Not IsValidMovePoint(destination) Then Return False
                ' An unchanged pivot needs no disassociation.
                If destination.X <> point.X OrElse destination.Y <> point.Y Then
                    pointsToScale.Add(point)
                End If
            Next
        Next

        Dim affectedProfiles As New List(Of GeoProfile)
        For Each profile In modelProfiles
            If profile.Entities IsNot Nothing AndAlso
               profile.Entities.Any(Function(e) e IsNot Nothing AndAlso movePlan.ContainsKey(e)) Then
                affectedProfiles.Add(profile)
            End If
        Next

        Dim holeDestinations As New Dictionary(Of HoleFeature, PointD)
        For Each hole In selectedHoles
            If Not IsFinite(hole.X) OrElse Not IsFinite(hole.Y) Then Return False
            Dim destination As PointD = scalePoint(hole.X, hole.Y)
            If Not IsValidMovePoint(destination) Then Return False
            holeDestinations.Add(hole, destination)
        Next

        Dim capturedEntities As IEnumerable(Of GeoEntity) =
            If(selectedEntities.Count > 0,
               DirectCast(entities, IEnumerable(Of GeoEntity)), Enumerable.Empty(Of GeoEntity)())
        Dim capturedProfiles As IEnumerable(Of GeoProfile) =
            If(selectedEntities.Count > 0,
               DirectCast(modelProfiles, IEnumerable(Of GeoProfile)), Enumerable.Empty(Of GeoProfile)())

        Dim before As Action = CaptureScaleState(capturedEntities, capturedProfiles, selectedHoles)
        Dim committed As Boolean = False
        Try
            For Each point In PrepareSharedPoints(entities, movePlan, pointsToScale)
                Dim destination As PointD = scalePoint(point.X, point.Y)
                point.X = destination.X
                point.Y = destination.Y
            Next

            For Each entry In arcRadii
                entry.Key.Radius = entry.Value
            Next
            For Each entry In circleRadii
                entry.Key.Radius = entry.Value
            Next

            For Each profile In affectedProfiles
                ' Uniform positive scaling preserves winding and multiplies area by factor squared.
                If profile.Entities.All(Function(e) selectedEntities.Contains(e)) Then
                    If profile.IsClosed AndAlso
                       Not IsProfileGeometricallyClosed(profile, connectionTolerance) Then Return False
                    Dim area As Double = profile.SignedArea * factor * factor
                    If Not IsFinite(area) Then Return False
                    profile.SignedArea = area
                Else
                    UpdateProfileGeometry(profile, connectionTolerance)
                    If Not IsFinite(profile.SignedArea) Then Return False
                End If
            Next

            For Each entry In holeDestinations
                entry.Key.X = entry.Value.X
                entry.Key.Y = entry.Value.Y
            Next

            Dim after As Action = CaptureScaleState(capturedEntities, capturedProfiles, selectedHoles)
            committed = history.RecordAppliedEdit("Scale",
                Function()
                    before.Invoke()
                    Return True
                End Function,
                Function()
                    after.Invoke()
                    Return True
                End Function)

            Return committed
        Finally
            If Not committed Then before.Invoke()
        End Try
    End Function

    Private Function CaptureScaleState(
        entities As IEnumerable(Of GeoEntity),
        profiles As IEnumerable(Of GeoProfile),
        holes As IEnumerable(Of HoleFeature)) As Action

        Dim restoreMove As Action = CaptureMoveState(
            entities, profiles, holes.Cast(Of MachiningFeature)())
        Dim radii As New List(Of Action)
        For Each arc In entities.OfType(Of GeoArc)()
            Dim current = arc
            Dim radius = current.Radius
            radii.Add(Sub() current.Radius = radius)
        Next
        For Each circle In entities.OfType(Of GeoCircle)()
            Dim current = circle
            Dim radius = current.Radius
            radii.Add(Sub() current.Radius = radius)
        Next
        Return Sub()
                   restoreMove.Invoke()
                   For Each restore In radii
                       restore.Invoke()
                   Next
               End Sub
    End Function
    Public Sub TestScaleUndoRedo()
        Dim passed As Integer = 0
        Dim failed As Integer = 0
        Dim check As Action(Of String, Boolean) =
            Sub(label As String, condition As Boolean)
                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & label)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & label)
                End If
            End Sub
        Dim near As Func(Of Double, Double, Boolean) =
            Function(actual, expected) Math.Abs(actual - expected) <= 0.00000001R

        Debug.WriteLine("===== SCALE UNDO REDO TEST =====")
        Dim history As New UndoRedoHistory
        Dim p1 As New GeoPoint With {.X = 2, .Y = 3}
        Dim p2 As New GeoPoint With {.X = 6, .Y = 3}
        Dim p3 As New GeoPoint With {.X = 6, .Y = 5}
        Dim p4 As New GeoPoint With {.X = 2, .Y = 5}
        Dim l1 As New GeoLine With {.StartPoint = p1, .EndPoint = p2, .Selected = True}
        Dim l2 As New GeoLine With {.StartPoint = p2, .EndPoint = p3}
        Dim l3 As New GeoLine With {.StartPoint = p3, .EndPoint = p4}
        Dim l4 As New GeoLine With {.StartPoint = p4, .EndPoint = p1}
        Dim profile As New GeoProfile With {.ID = 10, .IsClosed = True, .SignedArea = 8}
        profile.Entities.AddRange(New GeoEntity() {l1, l2, l3, l4})
        For Each entity In profile.Entities
            profile.Segments.Add(New GeoProfileSegment With {.Entity = entity})
        Next
        Dim circle As New GeoCircle With {
            .Center = New GeoPoint With {.X = 4, .Y = 3}, .Radius = 0.25R, .IsClockwise = True}
        Dim arc As New GeoArc With {
            .Center = New GeoPoint With {.X = 8, .Y = 3},
            .StartPoint = New GeoPoint With {.X = 9, .Y = 3},
            .EndPoint = New GeoPoint With {.X = 8, .Y = 2},
            .StartAngle = 0, .EndAngle = 270, .Radius = 1, .IsClockwise = True}
        Dim fixedHole As New HoleFeature With {
            .ID = 100, .X = 4, .Y = 3, .Angle = 90,
            .ToolSetupMemberID = 1, .IsSelected = True, .SourceGeometryID = circle.ID}
        Dim autoHole As New HoleFeature With {
            .ID = 101, .X = 6, .Y = 3, .Angle = 350, .ToolSetupMemberID = 2}
        autoHole.Parameters.CannedCycle = True
        Dim geometry As New List(Of GeoEntity) From {l1, l2, l3, l4, circle, arc}
        Dim profiles As New List(Of GeoProfile) From {profile}
        Dim features As New List(Of MachiningFeature) From {fixedHole, autoHole}
        Dim assignments As New List(Of MM3WorkZoneAssignment) From {
            New MM3WorkZoneAssignment With {.Entity = profile, .WorkZoneIndex = 1},
            New MM3WorkZoneAssignment With {.Entity = fixedHole, .WorkZoneIndex = 2}}
        Dim all As isSelectable() = {profile, l1, circle, arc, fixedHole, autoHole}
        Dim originalSweep As Double = arc.SweepAngle


        Dim run As Func(Of Double, Double, Double, Boolean) =
            Function(x, y, factor) ScaleGeometryWithUndo(history, geometry, profiles,
                features, all, x, y, factor, 0.000001R)

        Dim ok = run(2, 3, 2)
        check("Scale mixed selection", ok)
        If ok Then
            check("Pivot stationary", p1.X = 2 AndAlso p1.Y = 3)
            check("Shared endpoints scaled once", p2.X = 10 AndAlso p2.Y = 3 AndAlso l2.StartPoint Is p2)
            check("Profile closure and area", profile.IsClosed AndAlso profile.SignedArea = 32)
            check("Circle center and radius", circle.Center.X = 6 AndAlso circle.Center.Y = 3 AndAlso circle.Radius = 0.5R AndAlso circle.IsClockwise)
            check("Arc geometry", arc.Center.X = 14 AndAlso arc.StartPoint.X = 16 AndAlso arc.EndPoint.Y = 1 AndAlso arc.Radius = 2)
            check("Arc angles and direction", arc.StartAngle = 0 AndAlso arc.EndAngle = 270 AndAlso arc.IsClockwise AndAlso near(arc.SweepAngle, originalSweep))
            check("Hole locations", fixedHole.X = 6 AndAlso fixedHole.Y = 3 AndAlso autoHole.X = 10 AndAlso autoHole.Y = 3)
            check("Hole orientations and tool assignments", fixedHole.Angle = 90 AndAlso autoHole.Angle = 350 AndAlso fixedHole.ToolSetupMemberID = 1 AndAlso autoHole.ToolSetupMemberID = 2)
            check("Hole identities and parameters", fixedHole.ID = 100 AndAlso autoHole.ID = 101 AndAlso autoHole.Parameters.CannedCycle AndAlso fixedHole.SourceGeometryID = circle.ID)
            check("Selection retained", l1.Selected AndAlso fixedHole.IsSelected AndAlso Not l2.Selected)
            check("Assignments retained", assignments.Count = 2 AndAlso assignments(0).Entity Is profile AndAlso assignments(1).Entity Is fixedHole)
            check("Single history entry", history.UndoCount = 1 AndAlso history.UndoDescription = "Scale")
            check("Undo", history.Undo())
            check("Undo restores positions and radii", p2.X = 6 AndAlso circle.Radius = 0.25R AndAlso arc.Radius = 1 AndAlso profile.SignedArea = 8 AndAlso fixedHole.X = 4)
            check("Redo", history.Redo())
            check("Redo restores positions and radii", p2.X = 10 AndAlso circle.Radius = 0.5R AndAlso arc.Radius = 2 AndAlso profile.SignedArea = 32 AndAlso fixedHole.X = 6)
            check("Reduction accepted", run(2, 3, 0.5R))
            check("Reduction restores original size", p2.X = 6 AndAlso circle.Radius = 0.25R AndAlso arc.Radius = 1 AndAlso profile.SignedArea = 8)
        End If
        Dim count = history.UndoCount
        Dim unsupported As New AreaClearFeature()
        check("Unsupported mixed selection rejected",
              Not ScaleGeometryWithUndo(history, geometry, profiles, features,
                  New isSelectable() {l1, unsupported}, 0, 0, 2, 0.000001R))
        check("Empty selection rejected",
              Not ScaleGeometryWithUndo(history, geometry, profiles, features,
                  New isSelectable() {}, 0, 0, 2, 0.000001R))
        check("Zero factor rejected", Not run(0, 0, 0))
        check("Negative factor rejected", Not run(0, 0, -1))
        check("Unit factor no-op", Not run(0, 0, 1))
        check("NaN rejected", Not run(0, 0, Double.NaN))
        check("Infinity rejected", Not run(0, 0, Double.PositiveInfinity))
        check("Invalid pivot rejected", Not run(Double.NaN, 0, 2))
        check("Overflow rejected", Not run(0, 0, Double.MaxValue))
        check("Rejected operations leave history unchanged", history.UndoCount = count)

        Dim partialHistory As New UndoRedoHistory
        Dim partialOK = ScaleGeometryWithUndo(partialHistory, geometry, profiles, features,
            New isSelectable() {l1}, 2, 3, 2, 0.000001R)
        check("Partial profile scaling accepted", partialOK)
        If partialOK Then
            check("Connected line stretches without scaling entire profile",
                  p2.X = 10 AndAlso p3.X = 6 AndAlso l2.StartPoint Is p2)
            check("Unselected radii and holes unchanged",
                  circle.Radius = 0.25R AndAlso arc.Radius = 1 AndAlso fixedHole.X = 4)
            check("Partial undo restores geometry", partialHistory.Undo() AndAlso p2.X = 6 AndAlso profile.SignedArea = 8)
        End If
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")
    End Sub

#End Region

#Region "Geometry Creation Transaction"
    Public Function CreateGeometryWithUndo(Of T As Class)(
    history As UndoRedoHistory,
    collection As List(Of T),
    newEntity As T,
    historyLabel As String,
    Optional workZoneAssignments As List(Of MM3WorkZoneAssignment) = Nothing,
    Optional workZoneIndex As Integer? = Nothing) As Boolean

        If newEntity Is Nothing Then Return False

        Return CreateMultipleGeometryWithUndo(Of T)(
        history,
        collection,
        New T() {newEntity},
        historyLabel,
        workZoneAssignments,
        workZoneIndex)

    End Function

#End Region

    Private Function CaptureWorkZoneRemovalState(
    sheet As JobSheet) As Func(Of Boolean)

        Dim part As Part = sheet.Parts(0)
        Dim mm As MM3 = sheet.ManufacturingModel

        ' Preserve the actual collection references.
        Dim zones = sheet.WorkZones
        Dim geometry = part.Geometry
        Dim profiles = part.GeoProfiles
        Dim manufacturing = mm.ManufacturingGeometry
        Dim partFeatures = part.Features
        Dim instances = mm.PatternInstances
        Dim assignments = mm.WorkZoneAssignments

        ' Capture collection membership and ordering.
        Dim savedZones = zones.ToList()
        Dim savedGeometry = geometry.ToList()
        Dim savedProfiles = profiles.ToList()
        Dim savedManufacturing = manufacturing.ToList()
        Dim savedInstances = instances.ToList()
        Dim savedAssignments = assignments.ToList()

        Dim savedPartFeatures =
            If(partFeatures Is Nothing,
               Nothing,
               partFeatures.ToList())

        Dim restoreActions As New List(Of Action)

        '====================================================
        ' Capture WorkZone indices.
        '====================================================

        For Each zone As WorkZone In savedZones

            Dim savedZone As WorkZone = zone
            Dim savedIndex As Integer = zone.Index

            restoreActions.Add(
                Sub()
                    savedZone.Index = savedIndex
                End Sub)

        Next

        '====================================================
        ' Capture WorkZone assignment indices.
        '====================================================

        For Each assignment As MM3WorkZoneAssignment In savedAssignments

            Dim savedAssignment As MM3WorkZoneAssignment = assignment
            Dim savedIndex As Integer? = assignment.WorkZoneIndex

            restoreActions.Add(
                Sub()
                    savedAssignment.WorkZoneIndex = savedIndex
                End Sub)

        Next

        '====================================================
        ' Capture GeoProfile membership and topology.
        '====================================================

        For Each profile As GeoProfile In savedProfiles

            Dim savedProfile As GeoProfile = profile

            Dim profileEntities = profile.Entities
            Dim profileSegments = profile.Segments

            Dim savedEntities = profileEntities.ToList()
            Dim savedSegments = profileSegments.ToList()

            Dim savedIsClosed As Boolean = profile.IsClosed
            Dim savedSignedArea As Double = profile.SignedArea

            restoreActions.Add(
                Sub()

                    profileEntities.Clear()
                    profileEntities.AddRange(savedEntities)

                    profileSegments.Clear()
                    profileSegments.AddRange(savedSegments)

                    savedProfile.IsClosed = savedIsClosed
                    savedProfile.SignedArea = savedSignedArea

                End Sub)

        Next

        '====================================================
        ' Return the restoration function.
        '====================================================

        Return Function()

                   zones.Clear()
                   zones.AddRange(savedZones)

                   geometry.Clear()
                   geometry.AddRange(savedGeometry)

                   profiles.Clear()
                   profiles.AddRange(savedProfiles)

                   manufacturing.Clear()
                   manufacturing.AddRange(savedManufacturing)

                   If partFeatures IsNot Nothing AndAlso
                      Not Object.ReferenceEquals(
                          partFeatures, manufacturing) Then

                       partFeatures.Clear()
                       partFeatures.AddRange(savedPartFeatures)

                   End If

                   instances.Clear()
                   instances.AddRange(savedInstances)

                   assignments.Clear()
                   assignments.AddRange(savedAssignments)

                   For Each restoreAction As Action In restoreActions
                       restoreAction.Invoke()
                   Next

                   Return True

               End Function

    End Function

    Public Function RemoveWorkZoneWithUndo(
    history As UndoRedoHistory,
    sheet As JobSheet,
    zone As WorkZone) As Boolean

        '====================================================
        ' Validate the production model.
        '====================================================

        If history Is Nothing OrElse
           history.IsBusy OrElse
           sheet Is Nothing OrElse
           zone Is Nothing Then Return False

        If sheet.Parts Is Nothing OrElse
           sheet.Parts.Count <> 1 OrElse
           sheet.Parts(0) Is Nothing OrElse
           sheet.ManufacturingModel Is Nothing Then Return False

        Dim part As Part = sheet.Parts(0)
        Dim mm As MM3 = sheet.ManufacturingModel

        If sheet.WorkZones Is Nothing OrElse
           part.Geometry Is Nothing OrElse
           part.GeoProfiles Is Nothing OrElse
           mm.ManufacturingGeometry Is Nothing OrElse
           mm.PatternInstances Is Nothing OrElse
           mm.WorkZoneAssignments Is Nothing Then Return False

        ' WorkZones must use the shared collection.
        If Not Object.ReferenceEquals(
            sheet.WorkZones, mm.WorkZones) Then Return False

        Dim zones = sheet.WorkZones

        If Not zones.Any(
            Function(z) Object.ReferenceEquals(z, zone)) Then

            Return False

        End If

        '====================================================
        ' Validate WorkZone indices.
        '====================================================

        Dim existingIndices As New HashSet(Of Integer)

        For Each existingZone As WorkZone In zones

            If existingZone Is Nothing Then Return False

            If Not existingIndices.Add(existingZone.Index) Then
                Return False
            End If

        Next

        ' Validate assignments before modifying anything.
        For Each assignment As MM3WorkZoneAssignment In mm.WorkZoneAssignments

            If assignment Is Nothing OrElse
               assignment.Entity Is Nothing Then Return False

            If assignment.WorkZoneIndex.HasValue Then

                If Not existingIndices.Contains(
                    assignment.WorkZoneIndex.Value) Then Return False

            End If

        Next

        ' Validate profile collections.
        For Each profile As GeoProfile In part.GeoProfiles

            If profile Is Nothing OrElse
               profile.Entities Is Nothing OrElse
               profile.Segments Is Nothing Then Return False

        Next

        Dim removedZoneIndex As Integer = zone.Index

        '====================================================
        ' Identify objects assigned to the removed WorkZone.
        '====================================================

        Dim removedGeometry As New HashSet(Of GeoEntity)
        Dim removedProfiles As New HashSet(Of GeoProfile)
        Dim removedFeatures As New HashSet(Of MachiningFeature)
        Dim removedInstances As New HashSet(Of PatternInstance)

        For Each assignment As MM3WorkZoneAssignment In mm.WorkZoneAssignments

            If Not assignment.WorkZoneIndex.HasValue Then Continue For

            If assignment.WorkZoneIndex.Value <>
               removedZoneIndex Then Continue For

            If TypeOf assignment.Entity Is GeoEntity Then

                removedGeometry.Add(
                    DirectCast(assignment.Entity, GeoEntity))

            ElseIf TypeOf assignment.Entity Is GeoProfile Then

                removedProfiles.Add(
                    DirectCast(assignment.Entity, GeoProfile))

            ElseIf TypeOf assignment.Entity Is MachiningFeature Then

                removedFeatures.Add(
                    DirectCast(assignment.Entity, MachiningFeature))

            ElseIf TypeOf assignment.Entity Is PatternInstance Then

                removedInstances.Add(
                    DirectCast(assignment.Entity, PatternInstance))

            Else

                ' Unsupported assignment type.
                ' Do not perform a partial removal.
                Return False

            End If

        Next

        '====================================================
        ' Expand assigned profiles into constituent geometry.
        '====================================================

        For Each profile As GeoProfile In removedProfiles

            If Not part.GeoProfiles.Contains(profile) Then
                Return False
            End If

            For Each entity As GeoEntity In profile.Entities

                If entity Is Nothing Then Return False

                removedGeometry.Add(entity)

            Next

            For Each segment As GeoProfileSegment In profile.Segments

                If segment Is Nothing OrElse
                   segment.Entity Is Nothing Then Return False

                removedGeometry.Add(segment.Entity)

            Next

        Next

        '====================================================
        ' Validate ownership of objects being removed.
        '====================================================

        For Each entity As GeoEntity In removedGeometry

            If Not part.Geometry.Contains(entity) Then
                Return False
            End If

        Next

        For Each feature As MachiningFeature In removedFeatures

            If Not mm.ManufacturingGeometry.Contains(feature) Then
                Return False
            End If

        Next

        For Each instance As PatternInstance In removedInstances

            If Not mm.PatternInstances.Contains(instance) Then
                Return False
            End If

        Next

        '====================================================
        ' Identify all objects whose assignments must be removed.
        '====================================================

        Dim removedObjects As New HashSet(Of isSelectable)

        For Each entity As GeoEntity In removedGeometry
            removedObjects.Add(entity)
        Next

        For Each profile As GeoProfile In removedProfiles
            removedObjects.Add(profile)
        Next

        For Each feature As MachiningFeature In removedFeatures
            removedObjects.Add(feature)
        Next

        For Each instance As PatternInstance In removedInstances
            removedObjects.Add(instance)
        Next

        '====================================================
        ' Protect objects assigned to other WorkZones.
        '====================================================

        For Each assignment As MM3WorkZoneAssignment In mm.WorkZoneAssignments

            If Not assignment.WorkZoneIndex.HasValue Then Continue For

            If assignment.WorkZoneIndex.Value =
       removedZoneIndex Then Continue For

            ' An object scheduled for removal is explicitly
            ' assigned to another WorkZone.

            If removedObjects.Contains(assignment.Entity) Then
                Return False
            End If

            ' A surviving profile assigned to another WorkZone
            ' must not lose any of its constituent geometry.

            If TypeOf assignment.Entity Is GeoProfile Then

                Dim assignedProfile As GeoProfile =
            DirectCast(assignment.Entity, GeoProfile)

                If Not part.GeoProfiles.Contains(assignedProfile) Then
                    Return False
                End If

                If assignedProfile.Entities.Any(
            Function(entity) removedGeometry.Contains(entity)) Then

                    Return False

                End If

                If assignedProfile.Segments.Any(
            Function(segment)

                Return segment IsNot Nothing AndAlso
                       removedGeometry.Contains(segment.Entity)

            End Function) Then

                    Return False

                End If

            End If

        Next

        '====================================================
        ' Capture the original model state.
        '====================================================

        Dim restoreOriginal As Func(Of Boolean) =
            CaptureWorkZoneRemovalState(sheet)

        Dim committed As Boolean = False

        Try

            '================================================
            ' Remove assigned PartGeo and profiles.
            '================================================

            part.Geometry.RemoveAll(
                Function(entity) removedGeometry.Contains(entity))

            part.GeoProfiles.RemoveAll(
                Function(profile) removedProfiles.Contains(profile))

            '================================================
            ' Repair remaining profiles affected by deletion.
            '================================================

            For Each profile As GeoProfile In part.GeoProfiles

                Dim removedEntityCount As Integer =
                    profile.Entities.RemoveAll(
                        Function(entity)
                            Return removedGeometry.Contains(entity)
                        End Function)

                Dim removedSegmentCount As Integer =
                    profile.Segments.RemoveAll(
                        Function(segment)

                            Return segment IsNot Nothing AndAlso
                                   removedGeometry.Contains(segment.Entity)

                        End Function)

                If removedEntityCount > 0 OrElse
                   removedSegmentCount > 0 Then

                    profile.IsClosed = False
                    profile.SignedArea = 0

                End If

            Next

            '================================================
            ' Remove assigned ManufacturingGeo.
            '================================================

            mm.ManufacturingGeometry.RemoveAll(
                Function(feature) removedFeatures.Contains(feature))

            If part.Features IsNot Nothing AndAlso
               Not Object.ReferenceEquals(
                   part.Features, mm.ManufacturingGeometry) Then

                part.Features.RemoveAll(
                    Function(feature) removedFeatures.Contains(feature))

            End If

            '================================================
            ' Remove assigned PatternInstances.
            '
            ' Pattern definitions are deliberately untouched.
            '================================================

            mm.PatternInstances.RemoveAll(
                Function(instance) removedInstances.Contains(instance))

            '================================================
            ' Remove obsolete WorkZone assignments.
            '================================================

            mm.WorkZoneAssignments.RemoveAll(
                Function(assignment)

                    Return removedObjects.Contains(assignment.Entity) OrElse
                           (assignment.WorkZoneIndex.HasValue AndAlso
                            assignment.WorkZoneIndex.Value = removedZoneIndex)

                End Function)

            '================================================
            ' Remove the WorkZone.
            '================================================

            zones.Remove(zone)

            '================================================
            ' Build the old-to-new WorkZone index mapping.
            '================================================

            Dim indexMap As New Dictionary(Of Integer, Integer)

            For i As Integer = 0 To zones.Count - 1

                indexMap.Add(zones(i).Index, i)

            Next

            '================================================
            ' Renumber remaining WorkZones.
            '================================================

            For i As Integer = 0 To zones.Count - 1

                zones(i).Index = i

            Next

            '================================================
            ' Remap surviving assignments.
            '================================================

            For Each assignment As MM3WorkZoneAssignment In mm.WorkZoneAssignments

                If Not assignment.WorkZoneIndex.HasValue Then Continue For

                Dim newIndex As Integer

                If Not indexMap.TryGetValue(
                    assignment.WorkZoneIndex.Value,
                    newIndex) Then Return False

                assignment.WorkZoneIndex = newIndex

            Next

            '================================================
            ' Capture the resulting model state.
            '================================================

            Dim restoreResult As Func(Of Boolean) =
                CaptureWorkZoneRemovalState(sheet)

            '================================================
            ' Register one Undo/Redo transaction.
            '================================================

            committed = history.RecordAppliedEdit(
                $"Remove WorkZone {removedZoneIndex + 1}",
                restoreOriginal,
                restoreResult)

            Return committed

        Finally

            If Not committed Then

                restoreOriginal.Invoke()

            End If

        End Try

    End Function

    Public Sub TestRemoveWorkZoneEdgeCases()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
            Sub(description As String, condition As Boolean)

                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & description)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & description)
                End If

            End Sub

        Debug.WriteLine(
            "===== REMOVE WORKZONE EDGE CASE TEST =====")

        '====================================================
        ' Create independent test model.
        '====================================================

        Dim history As New UndoRedoHistory
        Dim sheet As New JobSheet
        Dim part As New Part
        Dim mm As MM3 = sheet.ManufacturingModel

        sheet.Parts.Add(part)

        Dim zone1 As New WorkZone With {.Index = 0}
        Dim zone2 As New WorkZone With {.Index = 1}

        sheet.WorkZones.Add(zone1)
        sheet.WorkZones.Add(zone2)

        mm.WorkZones = sheet.WorkZones

        Dim p1 As New GeoPoint With {.X = 0, .Y = 0}
        Dim p2 As New GeoPoint With {.X = 4, .Y = 0}
        Dim p3 As New GeoPoint With {.X = 4, .Y = 4}
        Dim p4 As New GeoPoint With {.X = 0, .Y = 4}

        Dim l1 As New GeoLine With {
            .StartPoint = p1,
            .EndPoint = p2
        }

        Dim l2 As New GeoLine With {
            .StartPoint = p2,
            .EndPoint = p3
        }

        Dim l3 As New GeoLine With {
            .StartPoint = p4,
            .EndPoint = p3
        }

        Dim l4 As New GeoLine With {
            .StartPoint = p4,
            .EndPoint = p1
        }

        part.Geometry.AddRange(
            New GeoEntity() {l1, l2, l3, l4})

        Dim s1 As New GeoProfileSegment With {
            .Entity = l1,
            .Reversed = False
        }

        Dim s2 As New GeoProfileSegment With {
            .Entity = l2,
            .Reversed = False
        }

        Dim s3 As New GeoProfileSegment With {
            .Entity = l3,
            .Reversed = True
        }

        Dim s4 As New GeoProfileSegment With {
            .Entity = l4,
            .Reversed = False
        }

        Dim profile As New GeoProfile With {
            .ID = 100,
            .IsClosed = True,
            .SignedArea = 16
        }

        profile.Entities.AddRange(
            New GeoEntity() {l1, l2, l3, l4})

        profile.Segments.AddRange(
            New GeoProfileSegment() {s1, s2, s3, s4})

        part.GeoProfiles.Add(profile)

        Dim lineAssignment As New MM3WorkZoneAssignment With {
            .Entity = l1,
            .WorkZoneIndex = 0
        }

        mm.WorkZoneAssignments.Add(lineAssignment)

        Dim originalGeometry = part.Geometry
        Dim originalProfiles = part.GeoProfiles
        Dim originalEntities = profile.Entities
        Dim originalSegments = profile.Segments
        Dim originalAssignments = mm.WorkZoneAssignments
        Dim originalZones = sheet.WorkZones

        '====================================================
        ' TEST 1
        ' Surviving unassigned profile.
        '====================================================

        Debug.WriteLine("--- Surviving GeoProfile ---")

        check("Removal accepted",
              RemoveWorkZoneWithUndo(history, sheet, zone1))

        check("Assigned line removed",
              Not part.Geometry.Contains(l1))

        check("Remaining geometry preserved",
              part.Geometry.SequenceEqual(
                  New GeoEntity() {l2, l3, l4}))

        check("Original profile retained",
              part.GeoProfiles.Count = 1 AndAlso
              Object.ReferenceEquals(
                  part.GeoProfiles(0), profile))

        check("Profile ID retained",
              profile.ID = 100)

        check("Profile becomes open",
              Not profile.IsClosed)

        check("Profile signed area cleared",
              profile.SignedArea = 0)

        check("Remaining profile entities correct",
              profile.Entities.SequenceEqual(
                  New GeoEntity() {l2, l3, l4}))

        check("Remaining profile segments correct",
              profile.Segments.SequenceEqual(
                  New GeoProfileSegment() {s2, s3, s4}))

        check("Remaining traversal direction retained",
              s3.Reversed)

        check("Profile collection references retained",
              Object.ReferenceEquals(
                  profile.Entities, originalEntities) AndAlso
              Object.ReferenceEquals(
                  profile.Segments, originalSegments))

        check("Undo accepted", history.Undo())

        check("Original geometry restored",
              part.Geometry.SequenceEqual(
                  New GeoEntity() {l1, l2, l3, l4}))

        check("Original profile entities restored",
              profile.Entities.SequenceEqual(
                  New GeoEntity() {l1, l2, l3, l4}))

        check("Original profile segments restored",
              profile.Segments.SequenceEqual(
                  New GeoProfileSegment() {s1, s2, s3, s4}))

        check("Original closure and area restored",
              profile.IsClosed AndAlso
              profile.SignedArea = 16)

        check("Original assignment restored",
              mm.WorkZoneAssignments.Count = 1 AndAlso
              mm.WorkZoneAssignments.Contains(lineAssignment) AndAlso
              lineAssignment.WorkZoneIndex.HasValue AndAlso
              lineAssignment.WorkZoneIndex.Value = 0)

        check("Redo accepted", history.Redo())

        check("Redo restores open profile",
              Not profile.IsClosed AndAlso
              profile.SignedArea = 0 AndAlso
              profile.Entities.Count = 3 AndAlso
              profile.Segments.Count = 3)

        check("Final Undo accepted", history.Undo())

        '====================================================
        ' TEST 2
        ' Rejected removal with both history stacks populated.
        '====================================================

        Debug.WriteLine("--- Preserve Undo and Redo ---")

        history.Clear()

        Dim marker As Integer = 1

        check("First history entry recorded",
              history.RecordAppliedEdit(
                  "Test Edit 1",
                  Function()
                      marker = 0
                      Return True
                  End Function,
                  Function()
                      marker = 1
                      Return True
                  End Function))

        marker = 2

        check("Second history entry recorded",
              history.RecordAppliedEdit(
                  "Test Edit 2",
                  Function()
                      marker = 1
                      Return True
                  End Function,
                  Function()
                      marker = 2
                      Return True
                  End Function))

        check("Prepare populated Redo stack",
              history.Undo())

        check("Both history stacks populated",
              history.UndoCount = 1 AndAlso
              history.RedoCount = 1)

        Dim undoDescription As String =
            history.UndoDescription

        Dim redoDescription As String =
            history.RedoDescription

        Dim foreignZone As New WorkZone With {
            .Index = 99
        }

        check("Foreign WorkZone rejected",
              Not RemoveWorkZoneWithUndo(
                  history, sheet, foreignZone))

        check("Both history counts preserved",
              history.UndoCount = 1 AndAlso
              history.RedoCount = 1)

        check("History descriptions preserved",
              history.UndoDescription = undoDescription AndAlso
              history.RedoDescription = redoDescription)

        check("Rejected removal preserves model",
              sheet.WorkZones.Count = 2 AndAlso
              part.Geometry.Count = 4 AndAlso
              profile.IsClosed AndAlso
              profile.SignedArea = 16)

        check("Existing Undo remains functional",
              history.Undo() AndAlso marker = 0)

        check("Existing first Redo remains functional",
              history.Redo() AndAlso marker = 1)

        check("Existing second Redo remains functional",
              history.Redo() AndAlso marker = 2)

        '====================================================
        ' TEST 3
        ' Shared manufacturing collection ownership.
        '====================================================

        Debug.WriteLine("--- Shared Manufacturing Collection ---")

        Dim sharedHistory As New UndoRedoHistory
        Dim sharedSheet As New JobSheet
        Dim sharedPart As New Part
        Dim sharedMM As MM3 = sharedSheet.ManufacturingModel

        sharedSheet.Parts.Add(sharedPart)

        Dim sharedZone1 As New WorkZone With {.Index = 0}
        Dim sharedZone2 As New WorkZone With {.Index = 1}

        sharedSheet.WorkZones.Add(sharedZone1)
        sharedSheet.WorkZones.Add(sharedZone2)

        sharedMM.WorkZones = sharedSheet.WorkZones

        sharedPart.Features = sharedMM.ManufacturingGeometry

        Dim hole1 As New HoleFeature With {.ID = 201}
        Dim hole2 As New HoleFeature With {.ID = 202}

        sharedMM.ManufacturingGeometry.Add(hole1)
        sharedMM.ManufacturingGeometry.Add(hole2)

        Dim sharedAssignment1 As New MM3WorkZoneAssignment With {
            .Entity = hole1,
            .WorkZoneIndex = 0
        }

        Dim sharedAssignment2 As New MM3WorkZoneAssignment With {
            .Entity = hole2,
            .WorkZoneIndex = 1
        }

        sharedMM.WorkZoneAssignments.Add(sharedAssignment1)
        sharedMM.WorkZoneAssignments.Add(sharedAssignment2)

        Dim originalFeatures =
            sharedMM.ManufacturingGeometry

        check("Shared collection removal accepted",
              RemoveWorkZoneWithUndo(
                  sharedHistory, sharedSheet, sharedZone1))

        check("Assigned feature removed exactly once",
              sharedMM.ManufacturingGeometry.Count = 1 AndAlso
              sharedMM.ManufacturingGeometry.Contains(hole2))

        check("Shared collection identity preserved",
              Object.ReferenceEquals(
                  sharedPart.Features, originalFeatures) AndAlso
              Object.ReferenceEquals(
                  sharedMM.ManufacturingGeometry, originalFeatures))

        check("Remaining assignment remapped",
              sharedAssignment2.WorkZoneIndex.HasValue AndAlso
              sharedAssignment2.WorkZoneIndex.Value = 0)

        check("Shared collection Undo accepted",
              sharedHistory.Undo())

        check("Both features restored without duplication",
              sharedMM.ManufacturingGeometry.SequenceEqual(
                  New MachiningFeature() {hole1, hole2}))

        check("Shared ownership preserved after Undo",
              Object.ReferenceEquals(
                  sharedPart.Features, originalFeatures) AndAlso
              Object.ReferenceEquals(
                  sharedMM.ManufacturingGeometry, originalFeatures))

        check("Shared collection Redo accepted",
              sharedHistory.Redo())

        check("Redo preserves shared ownership and membership",
              Object.ReferenceEquals(
                  sharedPart.Features, originalFeatures) AndAlso
              Object.ReferenceEquals(
                  sharedMM.ManufacturingGeometry, originalFeatures) AndAlso
              sharedMM.ManufacturingGeometry.Count = 1 AndAlso
              sharedMM.ManufacturingGeometry.Contains(hole2))

        '====================================================
        ' TEST 4
        ' Conflicting WorkZone assignments.
        '====================================================

        Debug.WriteLine("--- Conflicting WorkZone Assignments ---")

        check("Prepare both history stacks",
              history.Undo())

        Dim profileAssignment As New MM3WorkZoneAssignment With {
            .Entity = profile,
            .WorkZoneIndex = 1
        }

        mm.WorkZoneAssignments.Add(profileAssignment)

        Dim conflictStatePreserved As Func(Of Boolean) =
            Function()

                Return sheet.WorkZones.SequenceEqual(
                           New WorkZone() {zone1, zone2}) AndAlso
                       zone1.Index = 0 AndAlso
                       zone2.Index = 1 AndAlso
                       part.Geometry.SequenceEqual(
                           New GeoEntity() {l1, l2, l3, l4}) AndAlso
                       part.GeoProfiles.Count = 1 AndAlso
                       part.GeoProfiles.Contains(profile) AndAlso
                       profile.Entities.SequenceEqual(
                           New GeoEntity() {l1, l2, l3, l4}) AndAlso
                       profile.Segments.SequenceEqual(
                           New GeoProfileSegment() {s1, s2, s3, s4}) AndAlso
                       profile.IsClosed AndAlso
                       profile.SignedArea = 16 AndAlso
                       s3.Reversed AndAlso
                       Object.ReferenceEquals(
                           part.Geometry, originalGeometry) AndAlso
                       Object.ReferenceEquals(
                           part.GeoProfiles, originalProfiles) AndAlso
                       Object.ReferenceEquals(
                           profile.Entities, originalEntities) AndAlso
                       Object.ReferenceEquals(
                           profile.Segments, originalSegments) AndAlso
                       Object.ReferenceEquals(
                           mm.WorkZoneAssignments, originalAssignments) AndAlso
                       Object.ReferenceEquals(
                           sheet.WorkZones, originalZones) AndAlso
                       Object.ReferenceEquals(
                           mm.WorkZones, originalZones) AndAlso
                       history.UndoCount = 1 AndAlso
                       history.RedoCount = 1

            End Function

        ' Remove the profile's zone while a constituent
        ' is assigned to another zone.

        check("Conflicting profile removal rejected",
              Not RemoveWorkZoneWithUndo(
                  history, sheet, zone2))

        check("Profile conflict preserves complete model",
              conflictStatePreserved())

        check("Profile conflict preserves assignments",
              mm.WorkZoneAssignments.SequenceEqual(
                  New MM3WorkZoneAssignment() {
                      lineAssignment, profileAssignment
                  }) AndAlso
              lineAssignment.WorkZoneIndex.GetValueOrDefault(-1) = 0 AndAlso
              profileAssignment.WorkZoneIndex.GetValueOrDefault(-1) = 1)

        ' Remove the constituent's zone while its profile
        ' is assigned to another zone.

        check("Conflicting constituent removal rejected",
              Not RemoveWorkZoneWithUndo(
                  history, sheet, zone1))

        check("Constituent conflict preserves complete model",
              conflictStatePreserved())

        check("Constituent conflict preserves assignments",
              mm.WorkZoneAssignments.SequenceEqual(
                  New MM3WorkZoneAssignment() {
                      lineAssignment, profileAssignment
                  }) AndAlso
              lineAssignment.WorkZoneIndex.GetValueOrDefault(-1) = 0 AndAlso
              profileAssignment.WorkZoneIndex.GetValueOrDefault(-1) = 1)

        ' Same object explicitly assigned to different zones.

        mm.WorkZoneAssignments.Remove(profileAssignment)

        Dim duplicateAssignment As New MM3WorkZoneAssignment With {
            .Entity = l1,
            .WorkZoneIndex = 1
        }

        mm.WorkZoneAssignments.Add(duplicateAssignment)

        check("Duplicate conflicting assignment rejected",
              Not RemoveWorkZoneWithUndo(
                  history, sheet, zone1))

        check("Duplicate conflict preserves complete model",
              conflictStatePreserved())

        check("Duplicate conflict preserves assignments",
              mm.WorkZoneAssignments.SequenceEqual(
                  New MM3WorkZoneAssignment() {
                      lineAssignment, duplicateAssignment
                  }) AndAlso
              lineAssignment.WorkZoneIndex.GetValueOrDefault(-1) = 0 AndAlso
              duplicateAssignment.WorkZoneIndex.GetValueOrDefault(-1) = 1)

        ' Resolve conflict by assigning the profile and
        ' constituent to the same WorkZone.

        mm.WorkZoneAssignments.Remove(duplicateAssignment)

        profileAssignment.WorkZoneIndex = 0

        mm.WorkZoneAssignments.Add(profileAssignment)

        check("Resolved conflict permits removal",
              RemoveWorkZoneWithUndo(
                  history, sheet, zone1))

        check("Resolved profile and constituents removed",
              part.Geometry.Count = 0 AndAlso
              part.GeoProfiles.Count = 0)

        check("Resolved removal clears obsolete assignments",
              mm.WorkZoneAssignments.Count = 0)

        check("Successful removal clears previous Redo stack",
              history.UndoCount = 2 AndAlso
              history.RedoCount = 0)

        check("Undo resolved removal accepted",
              history.Undo())

        check("Undo restores resolved model",
              conflictStatePreserved())

        check("Undo restores same-zone assignments",
              mm.WorkZoneAssignments.SequenceEqual(
                  New MM3WorkZoneAssignment() {
                      lineAssignment, profileAssignment
                  }) AndAlso
              lineAssignment.WorkZoneIndex.GetValueOrDefault(-1) = 0 AndAlso
              profileAssignment.WorkZoneIndex.GetValueOrDefault(-1) = 0)

        Debug.WriteLine("------------------------------------")
        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("====================================")

    End Sub

    Public Function AssignWorkZoneWithUndo(
    history As UndoRedoHistory,
    workZoneAssignments As List(Of MM3WorkZoneAssignment),
    entities As IEnumerable(Of isSelectable),
    workZoneIndex As Integer) As Boolean

        If history Is Nothing OrElse history.IsBusy Then Return False
        If workZoneAssignments Is Nothing Then Return False
        If entities Is Nothing Then Return False
        If workZoneIndex < 0 Then Return False

        '====================================================
        ' Capture the original assignment collection.
        '====================================================

        Dim beforeAssignments As New List(Of MM3WorkZoneAssignment)(
            workZoneAssignments)

        Dim afterAssignments As New List(Of MM3WorkZoneAssignment)(
            beforeAssignments)

        Dim processedEntities As New List(Of isSelectable)

        Dim changed As Boolean = False

        '====================================================
        ' Prepare the requested assignments.
        '====================================================

        For Each entity As isSelectable In entities

            If entity Is Nothing Then Continue For

            ' Process each resolved entity only once.
            If processedEntities.Any(
                Function(e) Object.ReferenceEquals(e, entity)) Then

                Continue For

            End If

            processedEntities.Add(entity)

            Dim assignmentIndex As Integer =
                afterAssignments.FindIndex(
                    Function(a) a IsNot Nothing AndAlso
                        Object.ReferenceEquals(a.Entity, entity))

            If assignmentIndex < 0 Then

                ' Create a new assignment.
                afterAssignments.Add(
                    New MM3WorkZoneAssignment With {
                        .Entity = entity,
                        .WorkZoneIndex = workZoneIndex
                    })

                changed = True

            Else

                Dim existingAssignment As MM3WorkZoneAssignment =
                    afterAssignments(assignmentIndex)

                ' Already assigned to the requested WorkZone.
                If existingAssignment.WorkZoneIndex = workZoneIndex Then
                    Continue For
                End If

                ' Replace rather than modify the existing object.
                ' Previous history snapshots may reference it.
                afterAssignments(assignmentIndex) =
                    New MM3WorkZoneAssignment With {
                        .Entity = entity,
                        .WorkZoneIndex = workZoneIndex
                    }

                changed = True

            End If

        Next

        ' Do not create an empty history transaction.
        If Not changed Then Return False

        '====================================================
        ' Apply and record the assignment transaction.
        '====================================================

        Dim committed As Boolean = False

        Try

            workZoneAssignments.Clear()
            workZoneAssignments.AddRange(afterAssignments)
            history.RecordAppliedEdit(
                        "Assign WorkZone",
                        Function()
                            workZoneAssignments.Clear()
                            workZoneAssignments.AddRange(beforeAssignments)
                            Return True
                        End Function,
                        Function()
                            workZoneAssignments.Clear()
                            workZoneAssignments.AddRange(afterAssignments)
                            Return True
                        End Function)

            committed = True

            Return True

        Finally

            If Not committed Then

                workZoneAssignments.Clear()
                workZoneAssignments.AddRange(beforeAssignments)

            End If

        End Try

    End Function



    '========================================================
    ' PART GEOMETRY TRIM/EXTEND
    '========================================================

    ' Prepare one explicitly selected endpoint change without touching
    ' the model or allocating new geometry IDs. The target is a previously
    ' calculated supporting-geometry intersection.
    '
    ' For a line, newAngleDegrees remains Nothing.
    ' For an arc, the proposed angle is returned in GeoArc's degree units.
    '
    ' The caller must retain the target coordinates and original point,
    ' and validate shared references and scope before applying any edit.
    Private Function TryPrepareTrimExtendPartEndpoint(
        entity As GeoEntity,
        moveStart As Boolean,
        targetX As Double,
        targetY As Double,
        ByRef originalPoint As GeoPoint,
        ByRef newAngleDegrees As Double?) As Boolean

        originalPoint = Nothing
        newAngleDegrees = Nothing

        If entity Is Nothing OrElse
           Not IsFinite(targetX) OrElse
           Not IsFinite(targetY) Then Return False

        ' Only lines and arcs participate. Circles are excluded.
        If Not TypeOf entity Is GeoLine AndAlso
           Not TypeOf entity Is GeoArc Then Return False

        If Not HasValidGeometryPoints(entity) Then Return False

        If TypeOf entity Is GeoLine Then

            Dim line = DirectCast(entity, GeoLine)
            Dim endpoint As GeoPoint =
                If(moveStart, line.StartPoint, line.EndPoint)

            ' The unchanged solution is handled separately.
            If endpoint.X = targetX AndAlso
               endpoint.Y = targetY Then Return False

            If Not ToolShapes.Geometry2D.CanTrimExtendLineEndpoint(
                line.StartPoint.X,
                line.StartPoint.Y,
                line.EndPoint.X,
                line.EndPoint.Y,
                targetX,
                targetY,
                moveStart) Then Return False

            originalPoint = endpoint
            Return True

        End If

        Dim arc = DirectCast(entity, GeoArc)
        Dim arcEndpoint As GeoPoint =
            If(moveStart, arc.StartPoint, arc.EndPoint)

        If arcEndpoint.X = targetX AndAlso
           arcEndpoint.Y = targetY Then Return False

        ' Geometry2D uses radians; GeoArc stores degrees.
        Dim radiansPerDegree As Double = Math.PI / 180.0R
        Dim startRadians As Double = arc.StartAngle * radiansPerDegree
        Dim endRadians As Double = arc.EndAngle * radiansPerDegree
        Dim proposedRadians As Double

        If Not ToolShapes.Geometry2D.TryGetTrimExtendArcEndpointAngle(
            arc.Center.X,
            arc.Center.Y,
            arc.Radius,
            startRadians,
            endRadians,
            arc.IsClockwise,
            targetX,
            targetY,
            moveStart,
            proposedRadians) Then Return False

        Dim proposedDegrees As Double = proposedRadians / radiansPerDegree
        If Not IsFinite(proposedDegrees) Then Return False

        ' Verify the actual angle representation that will be stored.
        ' Do not introduce a collapsed or full-circle arc when converting
        ' the validated candidate back to degrees.
        Dim storedStart As Double =
            If(moveStart, proposedDegrees, arc.StartAngle) * radiansPerDegree

        Dim storedEnd As Double =
            If(moveStart, arc.EndAngle, proposedDegrees) * radiansPerDegree

        Dim storedSweep As Double =
            ToolShapes.Geometry2D.GetDirectedArcSweep(
                storedStart,
                storedEnd,
                arc.IsClockwise)

        If Not IsFinite(storedSweep) OrElse
           storedSweep <= 0.0R OrElse
           storedSweep >= 2.0R * Math.PI Then Return False

        originalPoint = arcEndpoint
        newAngleDegrees = proposedDegrees

        Return True

    End Function

    ' Apply only the endpoint changes explicitly selected by the operator.
    ' The caller supplies the complete PartGeo scope, including entities
    ' referenced by profiles, and owns the surrounding Undo/Redo transaction.
    ' Unchanged solutions are omitted from changes.
    Private Function ApplyTrimExtendPartEndpointChanges(
        allEntities As IEnumerable(Of GeoEntity),
        changes As IEnumerable(Of (Entity As GeoEntity,
                                   MoveStart As Boolean,
                                   TargetX As Double,
                                   TargetY As Double))) As Boolean

        If allEntities Is Nothing OrElse changes Is Nothing Then Return False

        Dim scope As New HashSet(Of GeoEntity)(
            allEntities.Where(Function(entity) entity IsNot Nothing))

        Dim requested = changes.ToList()

        If requested.Count = 0 OrElse requested.Count > 2 Then Return False

        Dim changedEntities As New HashSet(Of GeoEntity)

        Dim plan As New List(Of (Entity As GeoEntity,
                                 MoveStart As Boolean,
                                 OriginalPoint As GeoPoint,
                                 TargetX As Double,
                                 TargetY As Double,
                                 NewAngleDegrees As Double?))

        ' Validate the entire request before touching the model.
        For Each request In requested

            If request.Entity Is Nothing OrElse
               Not scope.Contains(request.Entity) OrElse
               Not changedEntities.Add(request.Entity) Then Return False

            Dim originalPoint As GeoPoint = Nothing
            Dim newAngle As Double? = Nothing

            If Not TryPrepareTrimExtendPartEndpoint(
                request.Entity,
                request.MoveStart,
                request.TargetX,
                request.TargetY,
                originalPoint,
                newAngle) Then Return False

            plan.Add((request.Entity,
                      request.MoveStart,
                      originalPoint,
                      request.TargetX,
                      request.TargetY,
                      newAngle))

        Next

        Dim resolved As New List(Of (Entity As GeoEntity,
                                     MoveStart As Boolean,
                                     DestinationPoint As GeoPoint,
                                     TargetX As Double,
                                     TargetY As Double,
                                     NewAngleDegrees As Double?))

        ' Resolve point ownership using individual reference roles.
        ' Counting entities alone would miss a point used as both an
        ' endpoint and a stationary arc center, or as both endpoints.
        For Each pointGroup In plan.GroupBy(Function(item) item.OriginalPoint)

            Dim originalPoint As GeoPoint = pointGroup.Key
            Dim referenceCount As Integer = 0

            For Each entity As GeoEntity In scope

                For Each point As GeoPoint In GetGeometryPoints(entity)

                    If Object.ReferenceEquals(point, originalPoint) Then
                        referenceCount += 1
                    End If

                Next

            Next

            Dim destinations = pointGroup.GroupBy(
                Function(item) New With {Key .X = item.TargetX,
                                        Key .Y = item.TargetY}).ToList()

            Dim preserveOriginal As Boolean =
                referenceCount = pointGroup.Count() AndAlso
                destinations.Count = 1

            For Each destination In destinations

                ' Retain the original shared point only when every
                ' referencing role is moving to the same coordinates.
                ' Otherwise isolate the explicitly changed endpoints.
                ' Never replace a stationary entity's reference.
                Dim destinationPoint As GeoPoint =
                    If(preserveOriginal,
                       originalPoint,
                       CloneGeometryPoint(originalPoint))

                For Each item In destination

                    resolved.Add((item.Entity,
                                  item.MoveStart,
                                  destinationPoint,
                                  item.TargetX,
                                  item.TargetY,
                                  item.NewAngleDegrees))

                Next

            Next

        Next

        ' All reference choices have now been resolved. Apply only the
        ' requested endpoint roles, without replacing centers or any
        ' opposite endpoint. Existing entity identities remain intact.
        For Each item In resolved

            item.DestinationPoint.X = item.TargetX
            item.DestinationPoint.Y = item.TargetY

            If TypeOf item.Entity Is GeoLine Then

                Dim line = DirectCast(item.Entity, GeoLine)

                If item.MoveStart Then
                    line.StartPoint = item.DestinationPoint
                Else
                    line.EndPoint = item.DestinationPoint
                End If

            Else

                Dim arc = DirectCast(item.Entity, GeoArc)

                If item.MoveStart Then
                    arc.StartPoint = item.DestinationPoint
                    arc.StartAngle = item.NewAngleDegrees.Value
                Else
                    arc.EndPoint = item.DestinationPoint
                    arc.EndAngle = item.NewAngleDegrees.Value
                End If

            End If

        Next

        Return True

    End Function

    Private Function TrimExtendPartGeometry(
        geometry As IEnumerable(Of GeoEntity),
        profiles As IEnumerable(Of GeoProfile),
        changes As IEnumerable(Of (Entity As GeoEntity,
                                   MoveStart As Boolean,
                                   TargetX As Double,
                                   TargetY As Double)),
        connectionTolerance As Double) As Boolean

        If geometry Is Nothing OrElse profiles Is Nothing OrElse
           changes Is Nothing Then Return False

        If Not IsFinite(connectionTolerance) OrElse
           connectionTolerance < 0.0R Then Return False

        Dim allEntities As New HashSet(Of GeoEntity)(
            geometry.Where(Function(entity) entity IsNot Nothing))

        Dim modelProfiles = profiles.Where(
            Function(profile) profile IsNot Nothing).Distinct().ToList()

        For Each profile In modelProfiles
            If profile.Entities IsNot Nothing Then
                allEntities.UnionWith(profile.Entities.Where(
                    Function(entity) entity IsNot Nothing))
            End If
        Next

        Dim requested = changes.ToList()
        If requested.Count = 0 OrElse requested.Count > 2 Then Return False

        Dim changedEntities As New HashSet(Of GeoEntity)(
            requested.Select(Function(item) item.Entity))

        Dim affectedProfiles = modelProfiles.Where(
            Function(profile) profile.Entities IsNot Nothing AndAlso
                profile.Entities.Any(Function(entity) changedEntities.Contains(entity))).ToList()

        If Not ApplyTrimExtendPartEndpointChanges(
            allEntities, requested) Then Return False

        ' Preserve membership and traversal; recalculate closure and area.
        For Each profile In affectedProfiles
            UpdateProfileGeometry(profile, connectionTolerance)
        Next

        Return True

    End Function

    ' PartGeo-only transaction. Unchanged solutions are omitted.
    Public Function TrimExtendPartGeometryWithUndo(
        history As UndoRedoHistory,
        geometry As IEnumerable(Of GeoEntity),
        profiles As IEnumerable(Of GeoProfile),
        changes As IEnumerable(Of (Entity As GeoEntity,
                                   MoveStart As Boolean,
                                   TargetX As Double,
                                   TargetY As Double)),
        connectionTolerance As Double) As Boolean

        If history Is Nothing OrElse history.IsBusy OrElse
           geometry Is Nothing OrElse profiles Is Nothing OrElse
           changes Is Nothing Then Return False

        If Not IsFinite(connectionTolerance) OrElse
           connectionTolerance < 0.0R Then Return False

        Dim requested = changes.ToList()
        If requested.Count = 0 OrElse requested.Count > 2 Then Return False

        Dim entities As New HashSet(Of GeoEntity)(
            geometry.Where(Function(entity) entity IsNot Nothing))
        Dim modelProfiles = profiles.Where(
            Function(profile) profile IsNot Nothing).Distinct().ToList()

        For Each profile In modelProfiles
            If profile.Entities IsNot Nothing Then
                entities.UnionWith(profile.Entities.Where(
                    Function(entity) entity IsNot Nothing))
            End If
        Next

        Dim noFeatures = Enumerable.Empty(Of MachiningFeature)()
        Dim before As Action = CaptureMoveState(entities, modelProfiles, noFeatures)
        Dim committed As Boolean = False

        Try
            If Not TrimExtendPartGeometry(entities, modelProfiles,
                                          requested, connectionTolerance) Then
                Return False
            End If

            Dim after As Action = CaptureMoveState(entities, modelProfiles, noFeatures)

            committed = history.RecordAppliedEdit(
                "Trim/Extend",
                Function()
                    before.Invoke()
                    Return True
                End Function,
                Function()
                    after.Invoke()
                    Return True
                End Function)

            Return committed
        Finally
            If Not committed Then before.Invoke()
        End Try

    End Function

    Public Sub TestTrimExtendPartGeometry()
        Dim passed As Integer = 0
        Dim failed As Integer = 0
        Dim check As Action(Of String, Boolean) =
            Sub(label As String, condition As Boolean)
                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & label)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & label)
                End If
            End Sub
        Debug.WriteLine("===== PARTGEO TRIM EXTEND TEST =====")
        Dim history As New UndoRedoHistory
        Dim a As New GeoPoint With {.X = 0, .Y = 0}
        Dim b As New GeoPoint With {.X = 4, .Y = 0}
        Dim c As New GeoPoint With {.X = 4, .Y = 3}
        Dim d As New GeoPoint With {.X = 0, .Y = 3}
        Dim l1 As New GeoLine With {.StartPoint = a, .EndPoint = b}
        Dim l2 As New GeoLine With {.StartPoint = b, .EndPoint = c}
        Dim l3 As New GeoLine With {.StartPoint = c, .EndPoint = d}
        Dim l4 As New GeoLine With {.StartPoint = d, .EndPoint = a}
        Dim profile As New GeoProfile With {.ID = 10, .IsClosed = True, .SignedArea = 12}
        Dim geometry As New List(Of GeoEntity) From {l1, l2, l3, l4}
        profile.Entities.AddRange(geometry)
        For Each entity In geometry
            profile.Segments.Add(New GeoProfileSegment With {.Entity = entity})
        Next
        Dim profiles As New List(Of GeoProfile) From {profile}
        Dim id = l1.ID
        Dim association = l1.Association
        Dim changes As New List(Of (Entity As GeoEntity, MoveStart As Boolean, TargetX As Double, TargetY As Double))
        Dim apply As Func(Of Boolean) = Function() TrimExtendPartGeometryWithUndo(history, geometry, profiles, changes, 0.000001R)
        check("Empty changes rejected without history", Not apply() AndAlso history.UndoCount = 0)
        changes.Add((l1, False, 2.0R, 0.0R))
        changes.Add((l2, True, 3.0R, 1.0R))
        check("Invalid second change rejected", Not apply())
        check("Rejected pair leaves references and history intact", l1.EndPoint Is b AndAlso b.X = 4 AndAlso history.UndoCount = 0)
        changes.RemoveAt(1)
        check("Trim line accepted", apply())
        check("Trimmed endpoint coordinates", l1.EndPoint.X = 2 AndAlso l1.EndPoint.Y = 0)
        check("Stationary shared point protected", l2.StartPoint Is b AndAlso b.X = 4 AndAlso l1.EndPoint IsNot b)
        check("Stationary start preserved", l1.StartPoint Is a)
        check("Entity identity and association preserved", l1.ID = id AndAlso Object.Equals(l1.Association, association))
        check("Profile becomes open", Not profile.IsClosed AndAlso profile.SignedArea = 0)
        check("Profile membership and traversal preserved", profile.Entities.Count = 4 AndAlso profile.Segments.Count = 4 AndAlso profile.Segments(0).Entity Is l1)
        check("One Undo entry", history.UndoCount = 1)
        Dim trimmedPoint = l1.EndPoint
        check("Undo trim", history.Undo())
        check("Undo restores shared reference and area", l1.EndPoint Is b AndAlso l2.StartPoint Is b AndAlso profile.IsClosed AndAlso profile.SignedArea = 12)
        check("Redo trim", history.Redo())
        check("Redo restores trimmed reference and open profile", l1.EndPoint Is trimmedPoint AndAlso Not profile.IsClosed)
        changes.Clear()
        changes.Add((l1, False, 4.0R, 0.0R))
        check("Extend line to close profile", apply())
        check("Profile closure and area restored", profile.IsClosed AndAlso Math.Abs(Math.Abs(profile.SignedArea) - 12) < 0.000001R)
        Dim arc As New GeoArc With {.Center = New GeoPoint With {.X = 10, .Y = 10}, .Radius = 2, .StartAngle = 0, .EndAngle = 90, .IsClockwise = False, .StartPoint = New GeoPoint With {.X = 12, .Y = 10}, .EndPoint = New GeoPoint With {.X = 10, .Y = 12}}
        geometry.Add(arc)
        Dim originalEnd = arc.EndPoint
        Dim center = arc.Center
        changes.Clear()
        changes.Add((arc, False, 8.0R, 10.0R))
        check("Arc extension accepted", apply())
        check("Arc angle and endpoint updated", Math.Abs(arc.EndAngle - 180) < 0.000001R AndAlso arc.EndPoint.X = 8 AndAlso arc.EndPoint.Y = 10)
        check("Arc center radius and direction preserved", arc.Center Is center AndAlso arc.Radius = 2 AndAlso Not arc.IsClockwise)
        check("Undo arc extension", history.Undo())
        check("Arc original angle and endpoint restored", arc.EndAngle = 90 AndAlso arc.EndPoint Is originalEnd AndAlso originalEnd.X = 10 AndAlso originalEnd.Y = 12)
        check("Redo arc extension", history.Redo())
        check("Arc extended angle restored", Math.Abs(arc.EndAngle - 180) < 0.000001R)
        Debug.WriteLine("------------------------------------")
        Debug.WriteLine("Passed: " & passed)
        Debug.WriteLine("Failed: " & failed)
        Debug.WriteLine("====================================")
    End Sub


    Private Function PrepareSplitPartLines(
    original As GeoLine,
    splitSegments As IReadOnlyList(Of IPathSegment)
    ) As List(Of GeoEntity)

        If original Is Nothing OrElse
           splitSegments Is Nothing OrElse
           splitSegments.Count < 2 Then

            Return Nothing

        End If

        If Not HasValidGeometryPoints(original) Then
            Return Nothing
        End If

        '----------------------------------------------------
        ' Validate all resulting segments before construction.
        '----------------------------------------------------

        For Each segment As IPathSegment In splitSegments

            Dim line As LineSegment2D =
                TryCast(segment, LineSegment2D)

            If line Is Nothing Then Return Nothing

            If Not IsValidMovePoint(line.StartPointD) OrElse
               Not IsValidMovePoint(line.EndPointD) OrElse
               Not IsFinite(line.Length) OrElse
               line.Length <= 0.0 Then

                Return Nothing

            End If

        Next

        '----------------------------------------------------
        ' Validate geometric equivalence before construction.
        '----------------------------------------------------

        Dim originalSegment As New LineSegment2D(
            New PointD(
                original.StartPoint.X,
                original.StartPoint.Y),
            New PointD(
                original.EndPoint.X,
                original.EndPoint.Y))

        If Not IsFinite(originalSegment.Length) OrElse
           originalSegment.Length <= 0.0R Then

            Return Nothing

        End If

        If Not IsSplitLineReplacementValid(
            originalSegment,
            splitSegments) Then

            Return Nothing

        End If

        '----------------------------------------------------
        ' Construct the replacement geometry.
        '----------------------------------------------------

        Dim results As New List(Of GeoEntity)

        Dim startPoint As GeoPoint = original.StartPoint

        For i As Integer = 0 To splitSegments.Count - 1

            Dim segment As LineSegment2D =
                DirectCast(splitSegments(i), LineSegment2D)

            Dim endPoint As GeoPoint

            If i = splitSegments.Count - 1 Then

                endPoint = original.EndPoint

            Else

                endPoint = New GeoPoint With {
                    .X = segment.EndPointD.X,
                    .Y = segment.EndPointD.Y,
                    .Association = original.Association
                }

            End If

            Dim replacement As GeoLine

            If i = 0 Then

                replacement = New GeoLine(original.ID)

            Else

                replacement = New GeoLine()

            End If

            replacement.StartPoint = startPoint
            replacement.EndPoint = endPoint
            replacement.Association = original.Association
            replacement.IsSelected = False
            replacement.IsHovered = False

            results.Add(replacement)

            startPoint = endPoint

        Next

        Return results

    End Function

    Private Function PrepareSplitPartArcs(
    original As GeoArc,
    splitSegments As IReadOnlyList(Of IPathSegment)
    ) As List(Of GeoEntity)

        If original Is Nothing OrElse
           splitSegments Is Nothing OrElse
           splitSegments.Count < 2 Then

            Return Nothing

        End If

        If Not HasValidGeometryPoints(original) Then
            Return Nothing
        End If

        If Not IsFinite(original.Radius) OrElse
           original.Radius <= 0.0 Then

            Return Nothing

        End If

        '----------------------------------------------------
        ' Validate all resulting segments before construction.
        '----------------------------------------------------

        For Each segment As IPathSegment In splitSegments

            Dim arc As ArcSegment2D =
                TryCast(segment, ArcSegment2D)

            If arc Is Nothing Then Return Nothing

            If Not IsValidMovePoint(arc.StartPointD) OrElse
               Not IsValidMovePoint(arc.EndPointD) OrElse
               Not IsValidMovePoint(arc.CenterD) OrElse
               Not IsFinite(arc.Radius) OrElse
               Not IsFinite(arc.StartAngle) OrElse
               Not IsFinite(arc.EndAngle) OrElse
               Not IsFinite(arc.Length) OrElse
               arc.Length <= 0.0 Then

                Return Nothing

            End If

            If arc.CenterD.X <> original.Center.X OrElse
               arc.CenterD.Y <> original.Center.Y OrElse
               arc.Radius <> original.Radius OrElse
               arc.IsClockwise <> original.IsClockwise Then

                Return Nothing

            End If

        Next

        '----------------------------------------------------
        ' Validate geometric equivalence before construction.
        '----------------------------------------------------

        If Not IsFinite(original.StartAngle) OrElse
           Not IsFinite(original.EndAngle) Then

            Return Nothing

        End If

        Const degreesToRadians As Double = Math.PI / 180.0R

        Dim originalSegment As New ArcSegment2D(
            New PointD(
                original.Center.X,
                original.Center.Y),
            original.Radius,
            original.StartAngle * degreesToRadians,
            original.EndAngle * degreesToRadians,
            original.IsClockwise)

        If Not IsSplitArcReplacementValid(
            originalSegment,
            splitSegments) Then

            Return Nothing

        End If

        '----------------------------------------------------
        ' Construct the replacement geometry.
        '----------------------------------------------------

        Dim results As New List(Of GeoEntity)

        Dim startPoint As GeoPoint = original.StartPoint

        Const radiansToDegrees As Double = 180.0R / Math.PI

        For i As Integer = 0 To splitSegments.Count - 1

            Dim segment As ArcSegment2D =
                DirectCast(splitSegments(i), ArcSegment2D)

            Dim endPoint As GeoPoint

            If i = splitSegments.Count - 1 Then

                endPoint = original.EndPoint

            Else

                endPoint = New GeoPoint With {
                    .X = segment.EndPointD.X,
                    .Y = segment.EndPointD.Y,
                    .Association = original.Association
                }

            End If

            Dim replacement As GeoArc

            If i = 0 Then

                replacement = New GeoArc(original.ID)

            Else

                replacement = New GeoArc()

            End If

            replacement.StartPoint = startPoint
            replacement.EndPoint = endPoint
            replacement.Center = original.Center
            replacement.Radius = original.Radius

            replacement.StartAngle =
                segment.StartAngle * radiansToDegrees

            replacement.EndAngle =
                segment.EndAngle * radiansToDegrees

            replacement.IsClockwise = original.IsClockwise
            replacement.Association = original.Association
            replacement.IsSelected = False
            replacement.IsHovered = False

            results.Add(replacement)

            startPoint = endPoint

        Next

        Return results

    End Function

    Private Function PrepareSplitPartCircle(
    original As GeoCircle,
    splitSegments As IReadOnlyList(Of IPathSegment)
    ) As List(Of GeoEntity)

        If original Is Nothing OrElse
           splitSegments Is Nothing OrElse
           splitSegments.Count <> 2 Then

            Return Nothing

        End If

        If Not HasValidGeometryPoints(original) Then
            Return Nothing
        End If

        If Not IsFinite(original.Radius) OrElse
           original.Radius <= 0.0 Then

            Return Nothing

        End If

        '----------------------------------------------------
        ' Validate both resulting arc segments.
        '----------------------------------------------------

        For Each segment As IPathSegment In splitSegments

            Dim arc As ArcSegment2D =
                TryCast(segment, ArcSegment2D)

            If arc Is Nothing Then Return Nothing

            If Not IsValidMovePoint(arc.StartPointD) OrElse
               Not IsValidMovePoint(arc.EndPointD) OrElse
               Not IsValidMovePoint(arc.CenterD) OrElse
               Not IsFinite(arc.Radius) OrElse
               Not IsFinite(arc.StartAngle) OrElse
               Not IsFinite(arc.EndAngle) OrElse
               Not IsFinite(arc.Length) OrElse
               arc.Length <= 0.0 Then

                Return Nothing

            End If

            If arc.CenterD.X <> original.Center.X OrElse
               arc.CenterD.Y <> original.Center.Y OrElse
               arc.Radius <> original.Radius OrElse
               arc.IsClockwise <> original.IsClockwise Then

                Return Nothing

            End If

        Next

        '----------------------------------------------------
        ' Validate geometric equivalence before construction.
        '----------------------------------------------------

        Dim originalSegment As New ArcSegment2D(
            New PointD(
                original.Center.X,
                original.Center.Y),
            original.Radius,
            0.0R,
            If(original.IsClockwise,
               -2.0R * Math.PI,
                2.0R * Math.PI),
            original.IsClockwise)

        If Not IsSplitArcReplacementValid(
            originalSegment,
            splitSegments) Then

            Return Nothing

        End If

        Dim firstSegment As ArcSegment2D =
            DirectCast(splitSegments(0), ArcSegment2D)

        Dim secondSegment As ArcSegment2D =
            DirectCast(splitSegments(1), ArcSegment2D)

        '----------------------------------------------------
        ' Determine which arc retains the original Circle ID.
        '
        ' If the first segment starts at the canonical
        ' Circle start (0 radians), it retains the ID.
        '
        ' Otherwise, the second segment crosses the
        ' canonical Circle start and retains the ID.
        '----------------------------------------------------

        Dim firstRetainsOriginalID As Boolean =
    firstSegment.StartAngle = 0.0R
        '----------------------------------------------------
        ' Create the two shared junction points.
        '----------------------------------------------------

        Dim firstPoint As New GeoPoint With {
            .X = firstSegment.StartPointD.X,
            .Y = firstSegment.StartPointD.Y,
            .Association = original.Association
        }

        Dim secondPoint As New GeoPoint With {
            .X = firstSegment.EndPointD.X,
            .Y = firstSegment.EndPointD.Y,
            .Association = original.Association
        }

        Const radiansToDegrees As Double = 180.0R / Math.PI

        '----------------------------------------------------
        ' Construct both replacement arcs.
        '----------------------------------------------------

        '----------------------------------------------------
        ' Construct both replacement arcs.
        '----------------------------------------------------

        Dim firstArc As GeoArc
        Dim secondArc As GeoArc

        If firstRetainsOriginalID Then

            firstArc = New GeoArc(original.ID)
            secondArc = New GeoArc()

        Else

            firstArc = New GeoArc()
            secondArc = New GeoArc(original.ID)

        End If

        With firstArc

            .StartPoint = firstPoint
            .EndPoint = secondPoint
            .Center = original.Center
            .Radius = original.Radius
            .StartAngle = firstSegment.StartAngle * radiansToDegrees
            .EndAngle = firstSegment.EndAngle * radiansToDegrees
            .IsClockwise = original.IsClockwise
            .Association = original.Association
            .IsSelected = False
            .IsHovered = False

        End With

        With secondArc

            .StartPoint = secondPoint
            .EndPoint = firstPoint
            .Center = original.Center
            .Radius = original.Radius
            .StartAngle = secondSegment.StartAngle * radiansToDegrees
            .EndAngle = secondSegment.EndAngle * radiansToDegrees
            .IsClockwise = original.IsClockwise
            .Association = original.Association
            .IsSelected = False
            .IsHovered = False

        End With
        Return New List(Of GeoEntity) From {
            firstArc,
            secondArc
        }

    End Function

    Private Function PrepareSplitPartGeometry(
    original As GeoEntity,
    splitSegments As IReadOnlyList(Of IPathSegment)
    ) As List(Of GeoEntity)

        If original Is Nothing OrElse
           splitSegments Is Nothing OrElse
           splitSegments.Count < 2 Then

            Return Nothing

        End If

        '----------------------------------------------------
        ' Line.
        '----------------------------------------------------

        If TypeOf original Is GeoLine Then

            Return PrepareSplitPartLines(
                DirectCast(original, GeoLine),
                splitSegments)

        End If

        '----------------------------------------------------
        ' Arc.
        '----------------------------------------------------

        If TypeOf original Is GeoArc Then

            Return PrepareSplitPartArcs(
                DirectCast(original, GeoArc),
                splitSegments)

        End If

        '----------------------------------------------------
        ' Circle.
        '----------------------------------------------------

        If TypeOf original Is GeoCircle Then

            Return PrepareSplitPartCircle(
                DirectCast(original, GeoCircle),
                splitSegments)

        End If

        '----------------------------------------------------
        ' Unsupported geometry type.
        '----------------------------------------------------

        Return Nothing

    End Function

    Private Function PrepareSplitProfileSegments(
    originalSegment As GeoProfileSegment,
    replacementEntities As IReadOnlyList(Of GeoEntity)
) As List(Of GeoProfileSegment)

        If originalSegment Is Nothing OrElse
        originalSegment.Entity Is Nothing OrElse
        replacementEntities Is Nothing OrElse
        replacementEntities.Count < 2 Then

            Return Nothing

        End If

        Dim originalEntity As GeoEntity =
        originalSegment.Entity

        Dim reverseTraversal As Boolean

        '====================================================
        ' Determine the required traversal direction.
        '====================================================

        If TypeOf originalEntity Is GeoLine Then

            For Each entity As GeoEntity In replacementEntities

                If Not TypeOf entity Is GeoLine Then
                    Return Nothing
                End If

            Next

            reverseTraversal = originalSegment.Reversed

        ElseIf TypeOf originalEntity Is GeoArc Then

            Dim originalArc As GeoArc =
            DirectCast(originalEntity, GeoArc)

            For Each entity As GeoEntity In replacementEntities

                Dim arc As GeoArc = TryCast(entity, GeoArc)

                If arc Is Nothing OrElse
                arc.IsClockwise <> originalArc.IsClockwise Then

                    Return Nothing

                End If

            Next

            reverseTraversal = originalSegment.Reversed

        ElseIf TypeOf originalEntity Is GeoCircle Then

            Dim originalCircle As GeoCircle =
            DirectCast(originalEntity, GeoCircle)

            If replacementEntities.Count <> 2 Then
                Return Nothing
            End If

            For Each entity As GeoEntity In replacementEntities

                Dim arc As GeoArc = TryCast(entity, GeoArc)

                If arc Is Nothing OrElse
                arc.IsClockwise <> originalCircle.IsClockwise Then

                    Return Nothing

                End If

            Next

            ' For a complete GeoCircle:
            ' Reversed = False means CCW.
            ' Reversed = True means CW.
            '
            ' For a GeoArc:
            ' Reversed is relative to its native direction.

            reverseTraversal =
            originalSegment.Reversed Xor
            originalCircle.IsClockwise

        Else

            Return Nothing

        End If

        '====================================================
        ' Prepare replacement profile segments.
        '====================================================

        Dim results As New List(Of GeoProfileSegment)

        If reverseTraversal Then

            For i As Integer =
            replacementEntities.Count - 1 To 0 Step -1

                results.Add(
                New GeoProfileSegment With {
                    .Entity = replacementEntities(i),
                    .Reversed = True
                })

            Next

        Else

            For i As Integer =
            0 To replacementEntities.Count - 1

                results.Add(
                New GeoProfileSegment With {
                    .Entity = replacementEntities(i),
                    .Reversed = False
                })

            Next

        End If

        Return results

    End Function

    Private Function TryPrepareSplitProfileMembership(
    profile As GeoProfile,
    original As GeoEntity,
    replacementEntities As IReadOnlyList(Of GeoEntity),
    ByRef preparedEntities As List(Of GeoEntity),
    ByRef preparedSegments As List(Of GeoProfileSegment)
) As Boolean

        preparedEntities = Nothing
        preparedSegments = Nothing

        If original Is Nothing OrElse
        replacementEntities Is Nothing OrElse
        replacementEntities.Count < 2 Then

            Return False

        End If

        If Not IsSplitProfileMembershipValid(profile) Then
            Return False
        End If

        '====================================================
        ' Locate the original entity and profile segment.
        '====================================================

        Dim entityIndex As Integer = -1
        Dim segmentIndex As Integer = -1

        For i As Integer = 0 To profile.Entities.Count - 1

            If profile.Entities(i) Is Nothing Then
                Return False
            End If

            If Object.ReferenceEquals(
            profile.Entities(i), original) Then

                ' Reject duplicate membership.

                If entityIndex >= 0 Then
                    Return False
                End If

                entityIndex = i

            End If

        Next

        For i As Integer = 0 To profile.Segments.Count - 1

            Dim segment As GeoProfileSegment =
            profile.Segments(i)

            If segment Is Nothing OrElse
            segment.Entity Is Nothing Then

                Return False

            End If

            If Object.ReferenceEquals(
            segment.Entity, original) Then

                ' Reject duplicate traversal membership.

                If segmentIndex >= 0 Then
                    Return False
                End If

                segmentIndex = i

            End If

        Next

        If entityIndex < 0 OrElse segmentIndex < 0 Then
            Return False
        End If

        '====================================================
        ' Validate replacement entity references.
        '====================================================

        Dim uniqueReplacements As New List(Of GeoEntity)

        For Each entity As GeoEntity In replacementEntities

            If entity Is Nothing OrElse
            Object.ReferenceEquals(entity, original) Then

                Return False

            End If

            If uniqueReplacements.Any(
            Function(existing)
                Return Object.ReferenceEquals(existing, entity)
            End Function) Then

                Return False

            End If

            If profile.Entities.Any(
            Function(existing)
                Return Object.ReferenceEquals(existing, entity)
            End Function) Then

                Return False

            End If

            uniqueReplacements.Add(entity)

        Next

        '====================================================
        ' Prepare replacement traversal segments.
        '====================================================

        Dim replacementSegments As List(Of GeoProfileSegment) =
        PrepareSplitProfileSegments(
            profile.Segments(segmentIndex),
            replacementEntities)

        If replacementSegments Is Nothing Then
            Return False
        End If

        '====================================================
        ' Prepare new collection contents.
        '
        ' Do not modify the original collections.
        '====================================================

        Dim newEntities As New List(Of GeoEntity)(
        profile.Entities)

        newEntities.RemoveAt(entityIndex)

        newEntities.InsertRange(
        entityIndex,
        replacementEntities)

        Dim newSegments As New List(Of GeoProfileSegment)(
        profile.Segments)

        newSegments.RemoveAt(segmentIndex)

        newSegments.InsertRange(
        segmentIndex,
        replacementSegments)

        '====================================================
        ' Publish the prepared results.
        '====================================================

        preparedEntities = newEntities
        preparedSegments = newSegments

        Return True

    End Function

    Private Function TryFindSplitPartProfile(
    profiles As IEnumerable(Of GeoProfile),
    original As GeoEntity,
    ByRef affectedProfile As GeoProfile
) As Boolean

        affectedProfile = Nothing

        If profiles Is Nothing OrElse
        original Is Nothing Then

            Return False

        End If

        Dim foundProfile As GeoProfile = Nothing

        For Each profile As GeoProfile In profiles

            If profile Is Nothing OrElse
            profile.Entities Is Nothing OrElse
            profile.Segments Is Nothing Then

                Return False

            End If

            Dim entityCount As Integer = 0
            Dim segmentCount As Integer = 0

            '================================================
            ' Check entity membership.
            '================================================

            For Each entity As GeoEntity In profile.Entities

                If Object.ReferenceEquals(entity, original) Then

                    entityCount += 1

                End If

            Next

            '================================================
            ' Check traversal membership.
            '================================================

            For Each segment As GeoProfileSegment In profile.Segments

                If segment IsNot Nothing AndAlso
                Object.ReferenceEquals(
                    segment.Entity, original) Then

                    segmentCount += 1

                End If

            Next

            '================================================
            ' Unrelated profile.
            '================================================

            If entityCount = 0 AndAlso segmentCount = 0 Then
                Continue For
            End If

            '================================================
            ' Reject inconsistent or duplicate membership.
            '================================================

            If entityCount <> 1 OrElse segmentCount <> 1 Then
                Return False
            End If

            '================================================
            ' Reject multiple-profile ownership.
            '================================================

            If foundProfile IsNot Nothing Then
                Return False
            End If

            foundProfile = profile

        Next

        '====================================================
        ' Publish the result only after successful validation.
        '
        ' Nothing is valid for standalone PartGeo.
        '====================================================

        affectedProfile = foundProfile

        Return True

    End Function

    Private Function IsSplitProfileMembershipValid(
    profile As GeoProfile
) As Boolean

        If profile Is Nothing OrElse
        profile.Entities Is Nothing OrElse
        profile.Segments Is Nothing Then

            Return False

        End If

        If profile.Entities.Count = 0 OrElse
        profile.Entities.Count <> profile.Segments.Count Then

            Return False

        End If

        Dim entityReferences As New List(Of GeoEntity)
        Dim segmentReferences As New List(Of GeoEntity)

        '====================================================
        ' Validate entity membership.
        '====================================================

        For Each entity As GeoEntity In profile.Entities

            If entity Is Nothing Then
                Return False
            End If

            If entityReferences.Any(
            Function(existing)
                Return Object.ReferenceEquals(existing, entity)
            End Function) Then

                Return False

            End If

            entityReferences.Add(entity)

        Next

        '====================================================
        ' Validate traversal membership.
        '====================================================

        For Each segment As GeoProfileSegment In profile.Segments

            If segment Is Nothing OrElse
            segment.Entity Is Nothing Then

                Return False

            End If

            Dim entity As GeoEntity = segment.Entity

            ' Every traversal entity must belong to the profile.

            If Not entityReferences.Any(
            Function(existing)
                Return Object.ReferenceEquals(existing, entity)
            End Function) Then

                Return False

            End If

            ' Reject duplicate traversal membership.

            If segmentReferences.Any(
            Function(existing)
                Return Object.ReferenceEquals(existing, entity)
            End Function) Then

                Return False

            End If

            segmentReferences.Add(entity)

        Next

        Return True

    End Function

    Private Function TryPrepareSplitPartProfile(
    profiles As IEnumerable(Of GeoProfile),
    original As GeoEntity,
    replacementEntities As IReadOnlyList(Of GeoEntity),
    ByRef affectedProfile As GeoProfile,
    ByRef preparedEntities As List(Of GeoEntity),
    ByRef preparedSegments As List(Of GeoProfileSegment)
) As Boolean

        affectedProfile = Nothing
        preparedEntities = Nothing
        preparedSegments = Nothing

        If original Is Nothing OrElse
        replacementEntities Is Nothing OrElse
        replacementEntities.Count < 2 Then

            Return False

        End If

        '====================================================
        ' Identify the affected profile, if any.
        '====================================================

        Dim foundProfile As GeoProfile = Nothing

        If Not TryFindSplitPartProfile(
        profiles,
        original,
        foundProfile) Then

            Return False

        End If

        '====================================================
        ' Standalone PartGeo.
        '
        ' No profile membership changes are required.
        '====================================================

        If foundProfile Is Nothing Then
            Return True
        End If

        '====================================================
        ' Prepare replacement profile membership.
        '====================================================

        Dim newEntities As List(Of GeoEntity) = Nothing
        Dim newSegments As List(Of GeoProfileSegment) = Nothing

        If Not TryPrepareSplitProfileMembership(
        foundProfile,
        original,
        replacementEntities,
        newEntities,
        newSegments) Then

            Return False

        End If

        '====================================================
        ' Publish the successfully prepared results.
        '====================================================

        affectedProfile = foundProfile
        preparedEntities = newEntities
        preparedSegments = newSegments

        Return True

    End Function

    Private Function CreateSplitManufacturingContour(
    original As ContourFeature,
    splitSegment As IPathSegment,
    featureID As Integer
) As ContourFeature

        If original Is Nothing OrElse
        splitSegment Is Nothing OrElse
        featureID <= 0 Then

            Return Nothing

        End If

        If Not TypeOf splitSegment Is LineSegment2D AndAlso
        Not TypeOf splitSegment Is ArcSegment2D Then

            Return Nothing

        End If

        If Not IsFinite(splitSegment.Length) OrElse
        splitSegment.Length <= 0.0R Then

            Return Nothing

        End If

        Dim replacementPath As New Path2D()

        replacementPath.Add(splitSegment)

        Dim replacement As New ContourFeature With {
        .ID = featureID,
        .Description = original.Description,
        .FeatureType = original.FeatureType,
        .ToolSetupMemberID = original.ToolSetupMemberID,
        .OverLap = original.OverLap,
        .DOff = original.DOff,
        .ToolIndexAngle = original.ToolIndexAngle,
        .Path = replacementPath,
        .IsLogicallyClosed = False,
        .IsSelected = False,
        .IsHovered = False
    }

        Return replacement

    End Function


    Public Sub TestSplitProfileLineArcTraversal()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
        Sub(description As String, condition As Boolean)

            If condition Then
                passed += 1
                Debug.WriteLine("PASS | " & description)
            Else
                failed += 1
                Debug.WriteLine("FAIL | " & description)
            End If

        End Sub

        Debug.WriteLine(
        "===== SPLIT PROFILE LINE/ARC TRAVERSAL TEST =====")

        '====================================================
        ' Create original Line and Arc.
        '====================================================

        Dim originalLine As New GeoLine With {
        .StartPoint = New GeoPoint With {.X = 0, .Y = 0},
        .EndPoint = New GeoPoint With {.X = 10, .Y = 0}
    }

        Dim originalCCWArc As New GeoArc With {
        .Center = New GeoPoint With {.X = 0, .Y = 0},
        .StartPoint = New GeoPoint With {.X = 5, .Y = 0},
        .EndPoint = New GeoPoint With {.X = 0, .Y = 5},
        .Radius = 5,
        .StartAngle = 0,
        .EndAngle = 90,
        .IsClockwise = False
    }

        Dim originalCWArc As New GeoArc With {
        .Center = New GeoPoint With {.X = 0, .Y = 0},
        .StartPoint = New GeoPoint With {.X = 0, .Y = 5},
        .EndPoint = New GeoPoint With {.X = 5, .Y = 0},
        .Radius = 5,
        .StartAngle = 90,
        .EndAngle = 0,
        .IsClockwise = True
    }

        '====================================================
        ' Prepare three replacement segments for each entity.
        '====================================================

        Dim lineSegments As New List(Of IPathSegment) From {
        New LineSegment2D(
            New PointD(0, 0), New PointD(2, 0)),
        New LineSegment2D(
            New PointD(2, 0), New PointD(7, 0)),
        New LineSegment2D(
            New PointD(7, 0), New PointD(10, 0))
    }

        Dim ccwSegments As New List(Of IPathSegment) From {
        New ArcSegment2D(
            New PointD(0, 0), 5,
            0, Math.PI / 6, False),
        New ArcSegment2D(
            New PointD(0, 0), 5,
            Math.PI / 6, Math.PI / 3, False),
        New ArcSegment2D(
            New PointD(0, 0), 5,
            Math.PI / 3, Math.PI / 2, False)
    }

        Dim cwSegments As New List(Of IPathSegment) From {
        New ArcSegment2D(
            New PointD(0, 0), 5,
            Math.PI / 2, Math.PI / 3, True),
        New ArcSegment2D(
            New PointD(0, 0), 5,
            Math.PI / 3, Math.PI / 6, True),
        New ArcSegment2D(
            New PointD(0, 0), 5,
            Math.PI / 6, 0, True)
    }

        Dim originals As GeoEntity() = {
        originalLine,
        originalCCWArc,
        originalCWArc
    }

        Dim segmentSets As List(Of IPathSegment)() = {
        lineSegments,
        ccwSegments,
        cwSegments
    }

        Dim descriptions As String() = {
        "Line",
        "CCW Arc",
        "CW Arc"
    }

        '====================================================
        ' Test forward and reversed traversal.
        '====================================================

        For entityIndex As Integer = 0 To originals.Length - 1

            Dim original As GeoEntity =
            originals(entityIndex)

            Dim replacements As List(Of GeoEntity) =
            PrepareSplitPartGeometry(
                original,
                segmentSets(entityIndex))

            check(descriptions(entityIndex) &
              " replacement construction",
              replacements IsNot Nothing AndAlso
              replacements.Count = 3)

            If replacements Is Nothing OrElse
            replacements.Count <> 3 Then

                Continue For

            End If

            For Each reversed As Boolean In {False, True}

                Dim description As String =
                descriptions(entityIndex) &
                If(reversed, " Reversed", " Forward")

                Debug.WriteLine("--- " & description & " ---")

                Dim originalSegment As New GeoProfileSegment With {
                .Entity = original,
                .Reversed = reversed
            }

                Dim originalID As Integer = original.ID

                Dim results As List(Of GeoProfileSegment) =
                PrepareSplitProfileSegments(
                    originalSegment,
                    replacements)

                check(description & " preparation accepted",
                  results IsNot Nothing)

                If results Is Nothing Then
                    Continue For
                End If

                check(description & " segment count",
                  results.Count = 3)

                If results.Count <> 3 Then
                    Continue For
                End If

                For i As Integer = 0 To 2

                    Dim expectedIndex As Integer =
                    If(reversed, 2 - i, i)

                    check(description &
                      $" segment {i + 1} entity reference",
                      Object.ReferenceEquals(
                          results(i).Entity,
                          replacements(expectedIndex)))

                    check(description &
                      $" segment {i + 1} reversal",
                      results(i).Reversed = reversed)

                    check(description &
                      $" segment {i + 1} independent object",
                      Not Object.ReferenceEquals(
                          results(i), originalSegment))

                Next

                check(description & " original entity retained",
                  Object.ReferenceEquals(
                      originalSegment.Entity, original))

                check(description & " original reversal retained",
                  originalSegment.Reversed = reversed)

                check(description & " original ID unchanged",
                  original.ID = originalID)

                check(description & " replacement order unchanged",
                  Object.ReferenceEquals(
                      replacements(0), results(
                          If(reversed, 2, 0)).Entity) AndAlso
                  Object.ReferenceEquals(
                      replacements(1), results(1).Entity) AndAlso
                  Object.ReferenceEquals(
                      replacements(2), results(
                          If(reversed, 0, 2)).Entity))

            Next

        Next

        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub

    Public Sub TestSplitProfileCircleTraversal()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
        Sub(description As String, condition As Boolean)

            If condition Then
                passed += 1
                Debug.WriteLine("PASS | " & description)
            Else
                failed += 1
                Debug.WriteLine("FAIL | " & description)
            End If

        End Sub

        Const tolerance As Double = 0.000001R

        Debug.WriteLine(
        "===== SPLIT PROFILE CIRCLE TRAVERSAL TEST =====")

        Dim configurations As (
        Description As String,
        FirstParameter As Double,
        SecondParameter As Double)() = {
            ("Midpoint", 0.0R, 0.5R),
            ("Unequal", 0.0R, 0.25R),
            ("Two Intersections", 0.2R, 0.65R)
        }

        For Each clockwise As Boolean In {False, True}

            For Each testCase In configurations

                Dim original As New GeoCircle With {
                .Center = New GeoPoint With {
                    .X = 10,
                    .Y = 20
                },
                .Radius = 5,
                .IsClockwise = clockwise
            }

                Dim originalID As Integer = original.ID
                Dim originalCenter As GeoPoint = original.Center

                Dim direction As Double =
                If(clockwise, -1.0R, 1.0R)

                Dim firstAngle As Double =
                direction *
                testCase.FirstParameter *
                2.0R * Math.PI

                Dim secondAngle As Double =
                direction *
                testCase.SecondParameter *
                2.0R * Math.PI

                Dim locations As New List(Of (
                X As Double,
                Y As Double)) From {
                    (
                        original.Center.X +
                        original.Radius * Math.Cos(firstAngle),
                        original.Center.Y +
                        original.Radius * Math.Sin(firstAngle)
                    ),
                    (
                        original.Center.X +
                        original.Radius * Math.Cos(secondAngle),
                        original.Center.Y +
                        original.Radius * Math.Sin(secondAngle)
                    )
                }

                Dim description As String =
                If(clockwise, "CW", "CCW") &
                " Circle - " &
                testCase.Description

                '============================================
                ' Construct actual Split geometry.
                '============================================

                Dim arcSegments As List(Of ArcSegment2D) =
                Nothing

                Dim built As Boolean =
                Geometry2D.TryBuildCircleSplitSegments(
                    original.Center.X,
                    original.Center.Y,
                    original.Radius,
                    original.IsClockwise,
                    locations,
                    arcSegments)

                check(description & " segment construction",
                  built AndAlso
                  arcSegments IsNot Nothing AndAlso
                  arcSegments.Count = 2)

                If Not built OrElse
                arcSegments Is Nothing OrElse
                arcSegments.Count <> 2 Then

                    Continue For

                End If

                Dim splitSegments As New List(Of IPathSegment)

                For Each arc As ArcSegment2D In arcSegments
                    splitSegments.Add(arc)
                Next

                Dim replacements As List(Of GeoEntity) =
                PrepareSplitPartGeometry(
                    original,
                    splitSegments)

                check(description & " replacement construction",
                  replacements IsNot Nothing AndAlso
                  replacements.Count = 2)

                If replacements Is Nothing OrElse
                replacements.Count <> 2 Then

                    Continue For

                End If

                '============================================
                ' Test both profile traversal directions.
                '============================================

                For Each profileClockwise As Boolean In {
                False, True}

                    Dim caseDescription As String =
                    description &
                    If(profileClockwise,
                       " - Profile CW",
                       " - Profile CCW")

                    Debug.WriteLine(
                    "--- " & caseDescription & " ---")

                    Dim originalSegment As New GeoProfileSegment With {
                    .Entity = original,
                    .Reversed = profileClockwise
                }

                    Dim results As List(Of GeoProfileSegment) =
                    PrepareSplitProfileSegments(
                        originalSegment,
                        replacements)

                    check(caseDescription & " preparation accepted",
                      results IsNot Nothing)

                    If results Is Nothing Then
                        Continue For
                    End If

                    check(caseDescription & " segment count",
                      results.Count = 2)

                    If results.Count <> 2 Then
                        Continue For
                    End If

                    Dim expectedReverse As Boolean =
                    profileClockwise <> clockwise

                    Dim expectedFirstIndex As Integer =
                    If(expectedReverse, 1, 0)

                    Dim expectedSecondIndex As Integer =
                    If(expectedReverse, 0, 1)

                    check(caseDescription & " first entity reference",
                      Object.ReferenceEquals(
                          results(0).Entity,
                          replacements(expectedFirstIndex)))

                    check(caseDescription & " second entity reference",
                      Object.ReferenceEquals(
                          results(1).Entity,
                          replacements(expectedSecondIndex)))

                    check(caseDescription & " first reversal",
                      results(0).Reversed = expectedReverse)

                    check(caseDescription & " second reversal",
                      results(1).Reversed = expectedReverse)

                    Dim firstArc As GeoArc =
                    DirectCast(results(0).Entity, GeoArc)

                    Dim secondArc As GeoArc =
                    DirectCast(results(1).Entity, GeoArc)

                    Dim firstStart As GeoPoint =
                    If(results(0).Reversed,
                       firstArc.EndPoint,
                       firstArc.StartPoint)

                    Dim firstEnd As GeoPoint =
                    If(results(0).Reversed,
                       firstArc.StartPoint,
                       firstArc.EndPoint)

                    Dim secondStart As GeoPoint =
                    If(results(1).Reversed,
                       secondArc.EndPoint,
                       secondArc.StartPoint)

                    Dim secondEnd As GeoPoint =
                    If(results(1).Reversed,
                       secondArc.StartPoint,
                       secondArc.EndPoint)

                    check(caseDescription & " internal connection",
                      Object.ReferenceEquals(
                          firstEnd, secondStart))

                    check(caseDescription & " closing connection",
                      Object.ReferenceEquals(
                          secondEnd, firstStart))

                    check(caseDescription & " first traversal direction",
                      (firstArc.IsClockwise Xor
                       results(0).Reversed) = profileClockwise)

                    check(caseDescription & " second traversal direction",
                      (secondArc.IsClockwise Xor
                       results(1).Reversed) = profileClockwise)

                    check(caseDescription & " circumference preserved",
                      Math.Abs(
                          firstArc.ArcLength +
                          secondArc.ArcLength -
                          2.0R * Math.PI * original.Radius
                      ) <= tolerance)

                    check(caseDescription & " center references preserved",
                      Object.ReferenceEquals(
                          firstArc.Center, originalCenter) AndAlso
                      Object.ReferenceEquals(
                          secondArc.Center, originalCenter))

                    check(caseDescription & " radii preserved",
                      firstArc.Radius = original.Radius AndAlso
                      secondArc.Radius = original.Radius)

                    check(caseDescription & " native directions preserved",
                      firstArc.IsClockwise = clockwise AndAlso
                      secondArc.IsClockwise = clockwise)

                    check(caseDescription & " original segment unchanged",
                      Object.ReferenceEquals(
                          originalSegment.Entity, original) AndAlso
                      originalSegment.Reversed = profileClockwise)

                    check(caseDescription & " original circle unchanged",
                      original.ID = originalID AndAlso
                      Object.ReferenceEquals(
                          original.Center, originalCenter) AndAlso
                      original.Center.X = 10 AndAlso
                      original.Center.Y = 20 AndAlso
                      original.Radius = 5 AndAlso
                      original.IsClockwise = clockwise)

                    check(caseDescription & " independent profile segments",
                      Not Object.ReferenceEquals(
                          results(0), originalSegment) AndAlso
                      Not Object.ReferenceEquals(
                          results(1), originalSegment) AndAlso
                      Not Object.ReferenceEquals(
                          results(0), results(1)))

                Next

            Next

        Next

        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub

    Public Sub TestSplitProfileLineMembership()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
        Sub(description As String, condition As Boolean)

            If condition Then
                passed += 1
                Debug.WriteLine("PASS | " & description)
            Else
                failed += 1
                Debug.WriteLine("FAIL | " & description)
            End If

        End Sub

        Debug.WriteLine(
        "===== SPLIT PROFILE LINE MEMBERSHIP TEST =====")

        For Each reversed As Boolean In {False, True}

            Dim description As String =
            If(reversed,
               "Reversed Line",
               "Forward Line")

            Debug.WriteLine("--- " & description & " ---")

            '============================================
            ' Construct a rectangular profile.
            '============================================

            Dim pointA As New GeoPoint With {
            .X = 0, .Y = 0
        }

            Dim pointB As New GeoPoint With {
            .X = 10, .Y = 0
        }

            Dim pointC As New GeoPoint With {
            .X = 10, .Y = 5
        }

            Dim pointD As New GeoPoint With {
            .X = 0, .Y = 5
        }

            Dim lineAB As New GeoLine With {
            .StartPoint = pointA,
            .EndPoint = pointB
        }

            Dim target As New GeoLine With {
            .StartPoint = If(reversed, pointC, pointB),
            .EndPoint = If(reversed, pointB, pointC)
        }

            Dim lineCD As New GeoLine With {
            .StartPoint = pointC,
            .EndPoint = pointD
        }

            Dim lineDA As New GeoLine With {
            .StartPoint = pointD,
            .EndPoint = pointA
        }

            Dim segmentAB As New GeoProfileSegment With {
            .Entity = lineAB,
            .Reversed = False
        }

            Dim targetSegment As New GeoProfileSegment With {
            .Entity = target,
            .Reversed = reversed
        }

            Dim segmentCD As New GeoProfileSegment With {
            .Entity = lineCD,
            .Reversed = False
        }

            Dim segmentDA As New GeoProfileSegment With {
            .Entity = lineDA,
            .Reversed = False
        }

            Dim profile As New GeoProfile With {
            .ID = 100,
            .IsClosed = True,
            .SignedArea = 50
        }

            ' Intentionally different collection ordering.

            profile.Entities.AddRange(
            New GeoEntity() {
                lineCD,
                lineDA,
                target,
                lineAB
            })

            profile.Segments.AddRange(
            New GeoProfileSegment() {
                segmentAB,
                targetSegment,
                segmentCD,
                segmentDA
            })

            Dim originalEntities As List(Of GeoEntity) =
            profile.Entities

            Dim originalSegments As List(Of GeoProfileSegment) =
            profile.Segments

            Dim originalID As Integer = profile.ID

            Dim originalArea As Double = profile.SignedArea

            Dim originalClosed As Boolean = profile.IsClosed

            check(description & " original membership valid",
              IsSplitProfileMembershipValid(profile))

            '============================================
            ' Construct three replacement lines.
            '============================================

            Dim startY As Double = target.StartPoint.Y
            Dim endY As Double = target.EndPoint.Y

            Dim firstY As Double =
            startY + (endY - startY) * 0.25R

            Dim secondY As Double =
            startY + (endY - startY) * 0.75R

            Dim splitSegments As New List(Of IPathSegment) From {
            New LineSegment2D(
                New PointD(10, startY),
                New PointD(10, firstY)),
            New LineSegment2D(
                New PointD(10, firstY),
                New PointD(10, secondY)),
            New LineSegment2D(
                New PointD(10, secondY),
                New PointD(10, endY))
        }

            Dim replacements As List(Of GeoEntity) =
            PrepareSplitPartGeometry(
                target,
                splitSegments)

            check(description & " replacement construction",
              replacements IsNot Nothing AndAlso
              replacements.Count = 3)

            If replacements Is Nothing OrElse
            replacements.Count <> 3 Then

                Continue For

            End If

            '============================================
            ' Prepare profile membership.
            '============================================

            Dim profiles As New List(Of GeoProfile) From {
            profile
        }

            Dim affectedProfile As GeoProfile = Nothing

            Dim preparedEntities As List(Of GeoEntity) =
            Nothing

            Dim preparedSegments As List(Of GeoProfileSegment) =
            Nothing

            Dim prepared As Boolean =
            TryPrepareSplitPartProfile(
                profiles,
                target,
                replacements,
                affectedProfile,
                preparedEntities,
                preparedSegments)

            check(description & " preparation accepted",
              prepared)

            check(description & " affected profile reference",
              Object.ReferenceEquals(
                  affectedProfile, profile))

            check(description & " prepared entities available",
              preparedEntities IsNot Nothing)

            check(description & " prepared segments available",
              preparedSegments IsNot Nothing)

            If Not prepared OrElse
            preparedEntities Is Nothing OrElse
            preparedSegments Is Nothing Then

                Continue For

            End If

            check(description & " prepared entity count",
              preparedEntities.Count = 6)

            check(description & " prepared segment count",
              preparedSegments.Count = 6)

            If preparedEntities.Count <> 6 OrElse
            preparedSegments.Count <> 6 Then

                Continue For

            End If

            '============================================
            ' Verify Entities collection ordering.
            '============================================

            Dim expectedEntities As GeoEntity() = {
            lineCD,
            lineDA,
            replacements(0),
            replacements(1),
            replacements(2),
            lineAB
        }

            For i As Integer = 0 To 5

                check(description &
                  $" prepared entity {i + 1}",
                  Object.ReferenceEquals(
                      preparedEntities(i),
                      expectedEntities(i)))

            Next

            '============================================
            ' Verify Segments collection ordering.
            '============================================

            check(description & " preceding segment retained",
              Object.ReferenceEquals(
                  preparedSegments(0), segmentAB))

            check(description & " following segment retained",
              Object.ReferenceEquals(
                  preparedSegments(4), segmentCD))

            check(description & " final segment retained",
              Object.ReferenceEquals(
                  preparedSegments(5), segmentDA))

            For i As Integer = 0 To 2

                Dim expectedIndex As Integer =
                If(reversed, 2 - i, i)

                check(description &
                  $" replacement segment {i + 1} reference",
                  Object.ReferenceEquals(
                      preparedSegments(i + 1).Entity,
                      replacements(expectedIndex)))

                check(description &
                  $" replacement segment {i + 1} reversal",
                  preparedSegments(i + 1).Reversed =
                  reversed)

                check(description &
                  $" replacement segment {i + 1} independent",
                  Not Object.ReferenceEquals(
                      preparedSegments(i + 1),
                      targetSegment))

            Next

            '============================================
            ' Verify complete traversal connectivity.
            '============================================

            For i As Integer = 0 To 5

                Dim currentSegment As GeoProfileSegment =
                preparedSegments(i)

                Dim nextSegment As GeoProfileSegment =
                preparedSegments((i + 1) Mod 6)

                Dim currentLine As GeoLine =
                DirectCast(currentSegment.Entity, GeoLine)

                Dim nextLine As GeoLine =
                DirectCast(nextSegment.Entity, GeoLine)

                Dim currentEnd As GeoPoint =
                If(currentSegment.Reversed,
                   currentLine.StartPoint,
                   currentLine.EndPoint)

                Dim nextStart As GeoPoint =
                If(nextSegment.Reversed,
                   nextLine.EndPoint,
                   nextLine.StartPoint)

                check(description &
                  $" traversal connection {i + 1}",
                  Object.ReferenceEquals(
                      currentEnd, nextStart))

            Next

            '============================================
            ' Verify prepared membership consistency.
            '============================================

            Dim verificationProfile As New GeoProfile

            verificationProfile.Entities.AddRange(
            preparedEntities)

            verificationProfile.Segments.AddRange(
            preparedSegments)

            check(description & " prepared membership valid",
              IsSplitProfileMembershipValid(
                  verificationProfile))

            check(description & " original target removed from entities",
              Not preparedEntities.Any(
                  Function(entity)
                      Return Object.ReferenceEquals(
                          entity, target)
                  End Function))

            check(description & " original target removed from segments",
              Not preparedSegments.Any(
                  Function(segment)
                      Return Object.ReferenceEquals(
                          segment.Entity, target)
                  End Function))

            '============================================
            ' Verify original profile remains untouched.
            '============================================

            check(description & " original entity collection retained",
              Object.ReferenceEquals(
                  profile.Entities, originalEntities))

            check(description & " original segment collection retained",
              Object.ReferenceEquals(
                  profile.Segments, originalSegments))

            check(description & " prepared entity collection independent",
              Not Object.ReferenceEquals(
                  preparedEntities, originalEntities))

            check(description & " prepared segment collection independent",
              Not Object.ReferenceEquals(
                  preparedSegments, originalSegments))

            check(description & " original entity count unchanged",
              profile.Entities.Count = 4)

            check(description & " original segment count unchanged",
              profile.Segments.Count = 4)

            Dim expectedOriginalEntities As GeoEntity() = {
            lineCD,
            lineDA,
            target,
            lineAB
        }

            Dim expectedOriginalSegments As GeoProfileSegment() = {
            segmentAB,
            targetSegment,
            segmentCD,
            segmentDA
        }

            For i As Integer = 0 To 3

                check(description &
                  $" original entity {i + 1} unchanged",
                  Object.ReferenceEquals(
                      profile.Entities(i),
                      expectedOriginalEntities(i)))

                check(description &
                  $" original segment {i + 1} unchanged",
                  Object.ReferenceEquals(
                      profile.Segments(i),
                      expectedOriginalSegments(i)))

            Next

            check(description & " original profile ID unchanged",
              profile.ID = originalID)

            check(description & " original signed area unchanged",
              profile.SignedArea = originalArea)

            check(description & " original closure unchanged",
              profile.IsClosed = originalClosed)

            check(description & " original target segment unchanged",
              Object.ReferenceEquals(
                  targetSegment.Entity, target) AndAlso
              targetSegment.Reversed = reversed)

            check(description & " original membership still valid",
              IsSplitProfileMembershipValid(profile))

            check(description & " profile collection unchanged",
              profiles.Count = 1 AndAlso
              Object.ReferenceEquals(profiles(0), profile))

        Next

        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub

    Public Sub TestSplitProfileArcMembership()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Const tolerance As Double = 0.000001R

        Dim check As Action(Of String, Boolean) =
        Sub(description As String, condition As Boolean)

            If condition Then
                passed += 1
                Debug.WriteLine("PASS | " & description)
            Else
                failed += 1
                Debug.WriteLine("FAIL | " & description)
            End If

        End Sub

        Debug.WriteLine(
        "===== SPLIT PROFILE ARC MEMBERSHIP TEST =====")

        For Each clockwise As Boolean In {False, True}

            For Each reversed As Boolean In {False, True}

                For Each closed As Boolean In {False, True}

                    Dim description As String =
                    If(clockwise, "CW", "CCW") & " / " &
                    If(reversed, "Reversed", "Forward") & " / " &
                    If(closed, "Closed", "Open")

                    Debug.WriteLine("--- " & description & " ---")

                    '============================================
                    ' Construct the original arc.
                    '============================================

                    Dim center As New GeoPoint With {
                    .X = 10,
                    .Y = 10
                }

                    Const radius As Double = 5.0R

                    Dim direction As Double =
                    If(clockwise, -1.0R, 1.0R)

                    Dim startAngle As Double = 0.0R

                    Dim endAngle As Double =
                    direction * Math.PI / 2.0R

                    Dim arcStart As New GeoPoint With {
                    .X = center.X + radius,
                    .Y = center.Y
                }

                    Dim arcEnd As New GeoPoint With {
                    .X = center.X +
                         radius * Math.Cos(endAngle),
                    .Y = center.Y +
                         radius * Math.Sin(endAngle)
                }

                    Dim target As New GeoArc With {
                    .StartPoint = arcStart,
                    .EndPoint = arcEnd,
                    .Center = center,
                    .Radius = radius,
                    .StartAngle = 0.0R,
                    .EndAngle = endAngle * 180.0R / Math.PI,
                    .IsClockwise = clockwise
                }

                    Dim originalArcID As Integer = target.ID

                    Dim originalArcLength As Double =
                    target.ArcLength

                    '============================================
                    ' Construct adjoining geometry.
                    '============================================

                    Dim traversalStart As GeoPoint =
                    If(reversed, arcEnd, arcStart)

                    Dim traversalEnd As GeoPoint =
                    If(reversed, arcStart, arcEnd)

                    Dim precedingLine As New GeoLine With {
                    .StartPoint = center,
                    .EndPoint = traversalStart
                }

                    Dim followingEnd As GeoPoint =
                    If(closed,
                       center,
                       New GeoPoint With {
                           .X = traversalEnd.X + 2.0R,
                           .Y = traversalEnd.Y + 3.0R
                       })

                    Dim followingLine As New GeoLine With {
                    .StartPoint = traversalEnd,
                    .EndPoint = followingEnd
                }

                    Dim precedingSegment As New GeoProfileSegment With {
                    .Entity = precedingLine,
                    .Reversed = False
                }

                    Dim targetSegment As New GeoProfileSegment With {
                    .Entity = target,
                    .Reversed = reversed
                }

                    Dim followingSegment As New GeoProfileSegment With {
                    .Entity = followingLine,
                    .Reversed = False
                }

                    '============================================
                    ' Construct the original profile.
                    '============================================

                    Dim signedArea As Double =
                    If(closed,
                       direction *
                       If(reversed, -1.0R, 1.0R) *
                       Math.PI * radius * radius / 4.0R,
                       0.0R)

                    Dim profile As New GeoProfile With {
                    .ID = 200,
                    .IsClosed = closed,
                    .SignedArea = signedArea
                }

                    ' Intentionally different collection ordering.

                    profile.Entities.AddRange(
                    New GeoEntity() {
                        followingLine,
                        target,
                        precedingLine
                    })

                    profile.Segments.AddRange(
                    New GeoProfileSegment() {
                        precedingSegment,
                        targetSegment,
                        followingSegment
                    })

                    Dim originalEntities As List(Of GeoEntity) =
                    profile.Entities

                    Dim originalSegments As List(Of GeoProfileSegment) =
                    profile.Segments

                    check(description & " original membership valid",
                      IsSplitProfileMembershipValid(profile))

                    '============================================
                    ' Construct three replacement arc segments.
                    '============================================

                    Dim firstAngle As Double =
                    endAngle * 0.25R

                    Dim secondAngle As Double =
                    endAngle * 0.75R

                    Dim centerD As New PointD(
                    center.X, center.Y)

                    Dim splitSegments As New List(Of IPathSegment) From {
                    New ArcSegment2D(
                        centerD,
                        radius,
                        startAngle,
                        firstAngle,
                        clockwise),
                    New ArcSegment2D(
                        centerD,
                        radius,
                        firstAngle,
                        secondAngle,
                        clockwise),
                    New ArcSegment2D(
                        centerD,
                        radius,
                        secondAngle,
                        endAngle,
                        clockwise)
                }

                    Dim replacements As List(Of GeoEntity) =
                    PrepareSplitPartGeometry(
                        target,
                        splitSegments)

                    check(description & " replacement construction",
                      replacements IsNot Nothing AndAlso
                      replacements.Count = 3)

                    If replacements Is Nothing OrElse
                    replacements.Count <> 3 Then

                        Continue For

                    End If

                    '============================================
                    ' Prepare profile membership.
                    '============================================

                    Dim profiles As New List(Of GeoProfile) From {
                    profile
                }

                    Dim affectedProfile As GeoProfile = Nothing

                    Dim preparedEntities As List(Of GeoEntity) =
                    Nothing

                    Dim preparedSegments As List(Of GeoProfileSegment) =
                    Nothing

                    Dim prepared As Boolean =
                    TryPrepareSplitPartProfile(
                        profiles,
                        target,
                        replacements,
                        affectedProfile,
                        preparedEntities,
                        preparedSegments)

                    check(description & " preparation accepted",
                      prepared)

                    check(description & " affected profile retained",
                      Object.ReferenceEquals(
                          affectedProfile, profile))

                    check(description & " prepared entities available",
                      preparedEntities IsNot Nothing)

                    check(description & " prepared segments available",
                      preparedSegments IsNot Nothing)

                    If Not prepared OrElse
                    preparedEntities Is Nothing OrElse
                    preparedSegments Is Nothing Then

                        Continue For

                    End If

                    check(description & " prepared entity count",
                      preparedEntities.Count = 5)

                    check(description & " prepared segment count",
                      preparedSegments.Count = 5)

                    If preparedEntities.Count <> 5 OrElse
                    preparedSegments.Count <> 5 Then

                        Continue For

                    End If

                    '============================================
                    ' Verify Entities ordering.
                    '============================================

                    Dim expectedEntities As GeoEntity() = {
                    followingLine,
                    replacements(0),
                    replacements(1),
                    replacements(2),
                    precedingLine
                }

                    For i As Integer = 0 To 4

                        check(description &
                          $" prepared entity {i + 1}",
                          Object.ReferenceEquals(
                              preparedEntities(i),
                              expectedEntities(i)))

                    Next

                    '============================================
                    ' Verify Segments ordering and arc properties.
                    '============================================

                    check(description & " preceding segment retained",
                      Object.ReferenceEquals(
                          preparedSegments(0),
                          precedingSegment))

                    check(description & " following segment retained",
                      Object.ReferenceEquals(
                          preparedSegments(4),
                          followingSegment))

                    Dim combinedArcLength As Double = 0.0R

                    Dim effectiveStarts As New List(Of GeoPoint)

                    Dim effectiveEnds As New List(Of GeoPoint)

                    For i As Integer = 0 To 2

                        Dim expectedIndex As Integer =
                        If(reversed, 2 - i, i)

                        Dim segment As GeoProfileSegment =
                        preparedSegments(i + 1)

                        check(description &
                          $" replacement segment {i + 1} reference",
                          Object.ReferenceEquals(
                              segment.Entity,
                              replacements(expectedIndex)))

                        check(description &
                          $" replacement segment {i + 1} reversal",
                          segment.Reversed = reversed)

                        check(description &
                          $" replacement segment {i + 1} independent",
                          Not Object.ReferenceEquals(
                              segment, targetSegment))

                        Dim replacementArc As GeoArc =
                        DirectCast(segment.Entity, GeoArc)

                        check(description &
                          $" replacement arc {i + 1} center",
                          Object.ReferenceEquals(
                              replacementArc.Center,
                              center))

                        check(description &
                          $" replacement arc {i + 1} radius",
                          replacementArc.Radius = radius)

                        check(description &
                          $" replacement arc {i + 1} native direction",
                          replacementArc.IsClockwise = clockwise)

                        check(description &
                          $" replacement arc {i + 1} positive length",
                          replacementArc.ArcLength > 0.0R)

                        check(description &
                          $" replacement arc {i + 1} effective direction",
                          (replacementArc.IsClockwise Xor
                           segment.Reversed) =
                          (clockwise Xor reversed))

                        combinedArcLength +=
                        replacementArc.ArcLength

                        effectiveStarts.Add(
                        If(segment.Reversed,
                           replacementArc.EndPoint,
                           replacementArc.StartPoint))

                        effectiveEnds.Add(
                        If(segment.Reversed,
                           replacementArc.StartPoint,
                           replacementArc.EndPoint))

                    Next

                    check(description & " combined arc length preserved",
                      Math.Abs(combinedArcLength -
                               originalArcLength) <= tolerance)

                    check(description & " original arc ID retained",
                      replacements(0).ID = originalArcID)

                    '============================================
                    ' Verify complete traversal connectivity.
                    '============================================

                    check(description & " preceding line connection",
                      Object.ReferenceEquals(
                          precedingLine.EndPoint,
                          effectiveStarts(0)))

                    check(description & " first internal arc connection",
                      Object.ReferenceEquals(
                          effectiveEnds(0),
                          effectiveStarts(1)))

                    check(description & " second internal arc connection",
                      Object.ReferenceEquals(
                          effectiveEnds(1),
                          effectiveStarts(2)))

                    check(description & " following line connection",
                      Object.ReferenceEquals(
                          effectiveEnds(2),
                          followingLine.StartPoint))

                    check(description & " original closure relationship",
                      Object.ReferenceEquals(
                          followingLine.EndPoint,
                          precedingLine.StartPoint) = closed)

                    '============================================
                    ' Verify prepared membership consistency.
                    '============================================

                    Dim verificationProfile As New GeoProfile

                    verificationProfile.Entities.AddRange(
                    preparedEntities)

                    verificationProfile.Segments.AddRange(
                    preparedSegments)

                    check(description & " prepared membership valid",
                      IsSplitProfileMembershipValid(
                          verificationProfile))

                    check(description & " original arc removed from entities",
                      Not preparedEntities.Any(
                          Function(entity)
                              Return Object.ReferenceEquals(
                                  entity, target)
                          End Function))

                    check(description & " original arc removed from segments",
                      Not preparedSegments.Any(
                          Function(segment)
                              Return Object.ReferenceEquals(
                                  segment.Entity, target)
                          End Function))

                    '============================================
                    ' Verify original profile remains untouched.
                    '============================================

                    check(description & " original entity collection retained",
                      Object.ReferenceEquals(
                          profile.Entities, originalEntities))

                    check(description & " original segment collection retained",
                      Object.ReferenceEquals(
                          profile.Segments, originalSegments))

                    check(description & " prepared entity collection independent",
                      Not Object.ReferenceEquals(
                          preparedEntities, originalEntities))

                    check(description & " prepared segment collection independent",
                      Not Object.ReferenceEquals(
                          preparedSegments, originalSegments))

                    check(description & " original entity count unchanged",
                      profile.Entities.Count = 3)

                    check(description & " original segment count unchanged",
                      profile.Segments.Count = 3)

                    Dim expectedOriginalEntities As GeoEntity() = {
                    followingLine,
                    target,
                    precedingLine
                }

                    Dim expectedOriginalSegments As GeoProfileSegment() = {
                    precedingSegment,
                    targetSegment,
                    followingSegment
                }

                    For i As Integer = 0 To 2

                        check(description &
                          $" original entity {i + 1} unchanged",
                          Object.ReferenceEquals(
                              profile.Entities(i),
                              expectedOriginalEntities(i)))

                        check(description &
                          $" original segment {i + 1} unchanged",
                          Object.ReferenceEquals(
                              profile.Segments(i),
                              expectedOriginalSegments(i)))

                    Next

                    check(description & " original profile ID unchanged",
                      profile.ID = 200)

                    check(description & " original signed area unchanged",
                      profile.SignedArea = signedArea)

                    check(description & " original closure unchanged",
                      profile.IsClosed = closed)

                    check(description & " original target segment unchanged",
                      Object.ReferenceEquals(
                          targetSegment.Entity, target) AndAlso
                      targetSegment.Reversed = reversed)

                    check(description & " original arc endpoints unchanged",
                      Object.ReferenceEquals(
                          target.StartPoint, arcStart) AndAlso
                      Object.ReferenceEquals(
                          target.EndPoint, arcEnd))

                    check(description & " original arc geometry unchanged",
                      Object.ReferenceEquals(
                          target.Center, center) AndAlso
                      target.Radius = radius AndAlso
                      target.StartAngle = 0.0R AndAlso
                      target.EndAngle =
                          endAngle * 180.0R / Math.PI AndAlso
                      target.IsClockwise = clockwise)

                    check(description & " original arc ID unchanged",
                      target.ID = originalArcID)

                    check(description & " original membership still valid",
                      IsSplitProfileMembershipValid(profile))

                    check(description & " profile collection unchanged",
                      profiles.Count = 1 AndAlso
                      Object.ReferenceEquals(
                          profiles(0), profile))

                Next

            Next

        Next

        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub

    Public Sub TestSplitProfileCircleMembership()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Const tolerance As Double = 0.000001R

        Dim check As Action(Of String, Boolean) =
        Sub(description As String, condition As Boolean)

            If condition Then
                passed += 1
                Debug.WriteLine("PASS | " & description)
            Else
                failed += 1
                Debug.WriteLine("FAIL | " & description)
            End If

        End Sub

        Debug.WriteLine(
        "===== SPLIT PROFILE CIRCLE MEMBERSHIP TEST =====")

        Dim configurations As (
        Description As String,
        FirstParameter As Double,
        SecondParameter As Double)() = {
            ("Midpoint", 0.0R, 0.5R),
            ("Unequal Arcs", 0.0R, 0.25R),
            ("Two Intersections", 0.2R, 0.65R)
        }

        For Each testCase As (
        Description As String,
        FirstParameter As Double,
        SecondParameter As Double) In configurations

            For Each clockwise As Boolean In {False, True}

                For Each profileClockwise As Boolean In {False, True}

                    Dim description As String =
                    testCase.Description & " / " &
                    If(clockwise, "CW Circle", "CCW Circle") &
                    " / " &
                    If(profileClockwise,
                       "CW Profile",
                       "CCW Profile")

                    Debug.WriteLine("--- " & description & " ---")

                    '============================================
                    ' Construct the original circle.
                    '============================================

                    Dim center As New GeoPoint With {
                    .X = 10.0R,
                    .Y = 20.0R
                }

                    Const radius As Double = 5.0R

                    Dim target As New GeoCircle With {
                    .Center = center,
                    .Radius = radius,
                    .IsClockwise = clockwise
                }

                    Dim originalCircleID As Integer =
                    target.ID

                    Dim originalCircumference As Double =
                    2.0R * Math.PI * radius

                    '============================================
                    ' Construct the original circle profile.
                    '============================================

                    Dim targetSegment As New GeoProfileSegment With {
                    .Entity = target,
                    .Reversed = profileClockwise
                }

                    Dim signedArea As Double =
                    If(profileClockwise, -1.0R, 1.0R) *
                    Math.PI * radius * radius

                    Dim profile As New GeoProfile With {
                    .ID = 300,
                    .IsClosed = True,
                    .SignedArea = signedArea
                }

                    profile.Entities.Add(target)
                    profile.Segments.Add(targetSegment)

                    Dim originalEntities As List(Of GeoEntity) =
                    profile.Entities

                    Dim originalSegments As List(Of GeoProfileSegment) =
                    profile.Segments

                    check(description & " original membership valid",
                      IsSplitProfileMembershipValid(profile))

                    '============================================
                    ' Calculate the two split locations.
                    '============================================

                    Dim direction As Double =
                    If(clockwise, -1.0R, 1.0R)

                    Dim firstAngle As Double =
                    direction *
                    testCase.FirstParameter *
                    2.0R * Math.PI

                    Dim secondAngle As Double =
                    direction *
                    testCase.SecondParameter *
                    2.0R * Math.PI

                    Dim orderedLocations As New List(Of (
                    X As Double,
                    Y As Double)) From {
                        (
                            center.X +
                            radius * Math.Cos(firstAngle),
                            center.Y +
                            radius * Math.Sin(firstAngle)
                        ),
                        (
                            center.X +
                            radius * Math.Cos(secondAngle),
                            center.Y +
                            radius * Math.Sin(secondAngle)
                        )
                    }

                    '============================================
                    ' Construct the replacement arc segments.
                    '============================================

                    Dim arcSegments As List(Of ArcSegment2D) =
                    Nothing

                    Dim built As Boolean =
                    Geometry2D.TryBuildCircleSplitSegments(
                        center.X,
                        center.Y,
                        radius,
                        clockwise,
                        orderedLocations,
                        arcSegments)

                    check(description & " circle split segments built",
                      built AndAlso
                      arcSegments IsNot Nothing AndAlso
                      arcSegments.Count = 2)

                    If Not built OrElse
                    arcSegments Is Nothing OrElse
                    arcSegments.Count <> 2 Then

                        Continue For

                    End If

                    Dim splitSegments As List(Of IPathSegment) =
                    arcSegments.Cast(Of IPathSegment)().ToList()

                    Dim replacements As List(Of GeoEntity) =
                    PrepareSplitPartGeometry(
                        target,
                        splitSegments)

                    check(description & " replacement construction",
                      replacements IsNot Nothing AndAlso
                      replacements.Count = 2)

                    If replacements Is Nothing OrElse
                    replacements.Count <> 2 Then

                        Continue For

                    End If

                    '============================================
                    ' Prepare profile membership.
                    '============================================

                    Dim profiles As New List(Of GeoProfile) From {
                    profile
                }

                    Dim affectedProfile As GeoProfile = Nothing

                    Dim preparedEntities As List(Of GeoEntity) =
                    Nothing

                    Dim preparedSegments As List(Of GeoProfileSegment) =
                    Nothing

                    Dim prepared As Boolean =
                    TryPrepareSplitPartProfile(
                        profiles,
                        target,
                        replacements,
                        affectedProfile,
                        preparedEntities,
                        preparedSegments)

                    check(description & " preparation accepted",
                      prepared)

                    check(description & " affected profile retained",
                      Object.ReferenceEquals(
                          affectedProfile, profile))

                    check(description & " prepared entities available",
                      preparedEntities IsNot Nothing)

                    check(description & " prepared segments available",
                      preparedSegments IsNot Nothing)

                    If Not prepared OrElse
                    preparedEntities Is Nothing OrElse
                    preparedSegments Is Nothing Then

                        Continue For

                    End If

                    check(description & " prepared entity count",
                      preparedEntities.Count = 2)

                    check(description & " prepared segment count",
                      preparedSegments.Count = 2)

                    If preparedEntities.Count <> 2 OrElse
                    preparedSegments.Count <> 2 Then

                        Continue For

                    End If

                    '============================================
                    ' Verify native entity ordering.
                    '============================================

                    check(description & " first entity reference",
                      Object.ReferenceEquals(
                          preparedEntities(0),
                          replacements(0)))

                    check(description & " second entity reference",
                      Object.ReferenceEquals(
                          preparedEntities(1),
                          replacements(1)))

                    check(description & " first entity is an arc",
                      TypeOf preparedEntities(0) Is GeoArc)

                    check(description & " second entity is an arc",
                      TypeOf preparedEntities(1) Is GeoArc)

                    If Not TypeOf preparedEntities(0) Is GeoArc OrElse
                    Not TypeOf preparedEntities(1) Is GeoArc Then

                        Continue For

                    End If

                    '============================================
                    ' Verify profile traversal and arc properties.
                    '============================================

                    Dim reverseTraversal As Boolean =
                    profileClockwise Xor clockwise

                    Dim effectiveStarts As New List(Of GeoPoint)

                    Dim effectiveEnds As New List(Of GeoPoint)

                    Dim combinedArcLength As Double = 0.0R

                    For i As Integer = 0 To 1

                        Dim expectedIndex As Integer =
                        If(reverseTraversal, 1 - i, i)

                        Dim segment As GeoProfileSegment =
                        preparedSegments(i)

                        check(description &
                          $" replacement segment {i + 1} reference",
                          Object.ReferenceEquals(
                              segment.Entity,
                              replacements(expectedIndex)))

                        check(description &
                          $" replacement segment {i + 1} reversal",
                          segment.Reversed = reverseTraversal)

                        check(description &
                          $" replacement segment {i + 1} independent",
                          Not Object.ReferenceEquals(
                              segment, targetSegment))

                        Dim replacementArc As GeoArc =
                        DirectCast(segment.Entity, GeoArc)

                        check(description &
                          $" replacement arc {i + 1} center",
                          Object.ReferenceEquals(
                              replacementArc.Center,
                              center))

                        check(description &
                          $" replacement arc {i + 1} radius",
                          replacementArc.Radius = radius)

                        check(description &
                          $" replacement arc {i + 1} native direction",
                          replacementArc.IsClockwise = clockwise)

                        check(description &
                          $" replacement arc {i + 1} effective direction",
                          (replacementArc.IsClockwise Xor
                           segment.Reversed) = profileClockwise)

                        check(description &
                          $" replacement arc {i + 1} positive length",
                          replacementArc.ArcLength > 0.0R)

                        combinedArcLength +=
                        replacementArc.ArcLength

                        effectiveStarts.Add(
                        If(segment.Reversed,
                           replacementArc.EndPoint,
                           replacementArc.StartPoint))

                        effectiveEnds.Add(
                        If(segment.Reversed,
                           replacementArc.StartPoint,
                           replacementArc.EndPoint))

                    Next

                    '============================================
                    ' Verify complete circle connectivity.
                    '============================================

                    check(description & " first traversal connection",
                      Object.ReferenceEquals(
                          effectiveEnds(0),
                          effectiveStarts(1)))

                    check(description & " closing traversal connection",
                      Object.ReferenceEquals(
                          effectiveEnds(1),
                          effectiveStarts(0)))

                    check(description & " distinct split junctions",
                      Not Object.ReferenceEquals(
                          effectiveStarts(0),
                          effectiveStarts(1)))

                    check(description & " circumference preserved",
                      Math.Abs(combinedArcLength -
                               originalCircumference) <= tolerance)

                    '============================================
                    ' Verify entity ID retention.
                    '============================================

                    Dim expectedOriginalIDIndex As Integer =
                    If(testCase.FirstParameter = 0.0R, 0, 1)

                    check(description & " original circle ID retained",
                      replacements(expectedOriginalIDIndex).ID =
                      originalCircleID)

                    check(description & " additional arc has new ID",
                      replacements(1 - expectedOriginalIDIndex).ID <>
                      originalCircleID)

                    check(description & " replacement IDs distinct",
                      replacements(0).ID <>
                      replacements(1).ID)

                    '============================================
                    ' Verify prepared membership consistency.
                    '============================================

                    Dim verificationProfile As New GeoProfile

                    verificationProfile.Entities.AddRange(
                    preparedEntities)

                    verificationProfile.Segments.AddRange(
                    preparedSegments)

                    check(description & " prepared membership valid",
                      IsSplitProfileMembershipValid(
                          verificationProfile))

                    check(description & " original circle removed from entities",
                      Not preparedEntities.Any(
                          Function(entity)
                              Return Object.ReferenceEquals(
                                  entity, target)
                          End Function))

                    check(description & " original circle removed from segments",
                      Not preparedSegments.Any(
                          Function(segment)
                              Return Object.ReferenceEquals(
                                  segment.Entity, target)
                          End Function))

                    check(description & " no circle remains in prepared entities",
                      Not preparedEntities.Any(
                          Function(entity)
                              Return TypeOf entity Is GeoCircle
                          End Function))

                    '============================================
                    ' Verify original profile remains untouched.
                    '============================================

                    check(description & " original entity collection retained",
                      Object.ReferenceEquals(
                          profile.Entities, originalEntities))

                    check(description & " original segment collection retained",
                      Object.ReferenceEquals(
                          profile.Segments, originalSegments))

                    check(description & " prepared entity collection independent",
                      Not Object.ReferenceEquals(
                          preparedEntities, originalEntities))

                    check(description & " prepared segment collection independent",
                      Not Object.ReferenceEquals(
                          preparedSegments, originalSegments))

                    check(description & " original entity count unchanged",
                      profile.Entities.Count = 1)

                    check(description & " original segment count unchanged",
                      profile.Segments.Count = 1)

                    check(description & " original circle reference unchanged",
                      Object.ReferenceEquals(
                          profile.Entities(0), target))

                    check(description & " original segment reference unchanged",
                      Object.ReferenceEquals(
                          profile.Segments(0), targetSegment))

                    check(description & " original profile ID unchanged",
                      profile.ID = 300)

                    check(description & " original signed area unchanged",
                      profile.SignedArea = signedArea)

                    check(description & " original closure unchanged",
                      profile.IsClosed)

                    check(description & " original target segment unchanged",
                      Object.ReferenceEquals(
                          targetSegment.Entity, target) AndAlso
                      targetSegment.Reversed = profileClockwise)

                    check(description & " original circle center unchanged",
                      Object.ReferenceEquals(
                          target.Center, center) AndAlso
                      target.Center.X = 10.0R AndAlso
                      target.Center.Y = 20.0R)

                    check(description & " original circle radius unchanged",
                      target.Radius = radius)

                    check(description & " original circle direction unchanged",
                      target.IsClockwise = clockwise)

                    check(description & " original circle ID unchanged",
                      target.ID = originalCircleID)

                    check(description & " original membership still valid",
                      IsSplitProfileMembershipValid(profile))

                    check(description & " profile collection unchanged",
                      profiles.Count = 1 AndAlso
                      Object.ReferenceEquals(
                          profiles(0), profile))

                Next

            Next

        Next

        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub

    Public Sub TestSplitProfileInvalidMembership()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
        Sub(description As String, condition As Boolean)

            If condition Then
                passed += 1
                Debug.WriteLine("PASS | " & description)
            Else
                failed += 1
                Debug.WriteLine("FAIL | " & description)
            End If

        End Sub

        Debug.WriteLine(
        "===== SPLIT PROFILE INVALID MEMBERSHIP TEST =====")

        '============================================
        ' Construct original geometry.
        '============================================

        Dim startPoint As New GeoPoint With {
        .X = 0.0R,
        .Y = 0.0R
    }

        Dim endPoint As New GeoPoint With {
        .X = 10.0R,
        .Y = 0.0R
    }

        Dim target As New GeoLine With {
        .StartPoint = startPoint,
        .EndPoint = endPoint
    }

        Dim originalID As Integer = target.ID

        Dim splitSegments As New List(Of IPathSegment) From {
        New LineSegment2D(
            New PointD(0.0R, 0.0R),
            New PointD(5.0R, 0.0R)),
        New LineSegment2D(
            New PointD(5.0R, 0.0R),
            New PointD(10.0R, 0.0R))
    }

        Dim replacements As List(Of GeoEntity) =
        PrepareSplitPartGeometry(
            target,
            splitSegments)

        check("Valid replacement construction",
          replacements IsNot Nothing AndAlso
          replacements.Count = 2)

        If replacements Is Nothing OrElse
        replacements.Count <> 2 Then

            Debug.WriteLine("Passed: " & passed.ToString())
            Debug.WriteLine("Failed: " & failed.ToString())

            Return

        End If

        Dim targetSegment As New GeoProfileSegment With {
        .Entity = target,
        .Reversed = False
    }

        Dim profile As New GeoProfile With {
        .ID = 400,
        .IsClosed = False,
        .SignedArea = 0.0R
    }

        profile.Entities.Add(target)
        profile.Segments.Add(targetSegment)

        Dim originalEntities As List(Of GeoEntity) =
        profile.Entities

        Dim originalSegments As List(Of GeoProfileSegment) =
        profile.Segments

        Dim profiles As New List(Of GeoProfile)

        Dim affectedProfile As GeoProfile = Nothing

        Dim preparedEntities As List(Of GeoEntity) =
        Nothing

        Dim preparedSegments As List(Of GeoProfileSegment) =
        Nothing

        '============================================
        ' Rejection verification helper.
        '
        ' Seed outputs before each rejected operation
        ' to verify that stale results are cleared.
        '============================================

        Dim expectRejected As Action(
        Of String,
        IEnumerable(Of GeoProfile),
        GeoEntity,
        IReadOnlyList(Of GeoEntity)) =
        Sub(description As String,
            candidateProfiles As IEnumerable(Of GeoProfile),
            candidateTarget As GeoEntity,
            candidateReplacements As IReadOnlyList(Of GeoEntity))

            affectedProfile = profile

            preparedEntities =
                New List(Of GeoEntity) From {
                    target
                }

            preparedSegments =
                New List(Of GeoProfileSegment) From {
                    targetSegment
                }

            Dim rejectionAccepted As Boolean =
    TryPrepareSplitPartProfile(
        candidateProfiles,
        candidateTarget,
        candidateReplacements,
        affectedProfile,
        preparedEntities,
        preparedSegments)

            check(description & " rejected",
      Not rejectionAccepted)

            check(description & " affected profile cleared",
                  affectedProfile Is Nothing)

            check(description & " prepared entities cleared",
                  preparedEntities Is Nothing)

            check(description & " prepared segments cleared",
                  preparedSegments Is Nothing)

        End Sub

        '============================================
        ' Group D.1 — Standalone geometry.
        '============================================

        Debug.WriteLine("--- D.1 Standalone Geometry ---")

        Dim accepted As Boolean =
        TryPrepareSplitPartProfile(
            profiles,
            target,
            replacements,
            affectedProfile,
            preparedEntities,
            preparedSegments)

        check("Standalone geometry accepted",
          accepted)

        check("Standalone geometry has no affected profile",
          affectedProfile Is Nothing)

        check("Standalone geometry has no prepared entities",
          preparedEntities Is Nothing)

        check("Standalone geometry has no prepared segments",
          preparedSegments Is Nothing)

        check("No profile automatically created",
          profiles.Count = 0)

        Dim unrelatedLine As New GeoLine With {
        .StartPoint = New GeoPoint With {
            .X = 20.0R,
            .Y = 20.0R
        },
        .EndPoint = New GeoPoint With {
            .X = 30.0R,
            .Y = 20.0R
        }
    }

        Dim unrelatedSegment As New GeoProfileSegment With {
        .Entity = unrelatedLine,
        .Reversed = False
    }

        Dim unrelatedProfile As New GeoProfile With {
        .ID = 401
    }

        unrelatedProfile.Entities.Add(unrelatedLine)
        unrelatedProfile.Segments.Add(unrelatedSegment)

        profiles.Add(unrelatedProfile)

        accepted =
        TryPrepareSplitPartProfile(
            profiles,
            target,
            replacements,
            affectedProfile,
            preparedEntities,
            preparedSegments)

        check("Standalone geometry with unrelated profile accepted",
          accepted)

        check("Unrelated profile not selected",
          affectedProfile Is Nothing)

        check("No unrelated entity membership prepared",
          preparedEntities Is Nothing)

        check("No unrelated segment membership prepared",
          preparedSegments Is Nothing)

        check("Unrelated profile unchanged",
          unrelatedProfile.Entities.Count = 1 AndAlso
          unrelatedProfile.Segments.Count = 1 AndAlso
          Object.ReferenceEquals(
              unrelatedProfile.Entities(0),
              unrelatedLine) AndAlso
          Object.ReferenceEquals(
              unrelatedProfile.Segments(0),
              unrelatedSegment))

        profiles.Clear()
        profiles.Add(profile)

        '============================================
        ' Group D.2 — Missing inputs.
        '============================================

        Debug.WriteLine("--- D.2 Missing Inputs ---")

        expectRejected(
        "Missing profile collection",
        Nothing,
        target,
        replacements)

        expectRejected(
        "Missing target",
        profiles,
        Nothing,
        replacements)

        expectRejected(
        "Missing replacement collection",
        profiles,
        target,
        Nothing)

        expectRejected(
        "Empty replacement collection",
        profiles,
        target,
        New List(Of GeoEntity))

        expectRejected(
        "Single replacement entity",
        profiles,
        target,
        New List(Of GeoEntity) From {
            replacements(0)
        })

        '============================================
        ' Group D.3 — Inconsistent membership.
        '============================================

        Debug.WriteLine("--- D.3 Inconsistent Membership ---")

        profile.Segments.Clear()

        expectRejected(
        "Target present only in Entities",
        profiles,
        target,
        replacements)

        check("Missing segment rejection preserves Entities",
          profile.Entities.Count = 1 AndAlso
          Object.ReferenceEquals(
              profile.Entities(0), target))

        check("Missing segment rejection preserves Segments",
          profile.Segments.Count = 0)

        profile.Segments.Add(targetSegment)

        profile.Entities.Clear()

        expectRejected(
        "Target present only in Segments",
        profiles,
        target,
        replacements)

        check("Missing entity rejection preserves Entities",
          profile.Entities.Count = 0)

        check("Missing entity rejection preserves Segments",
          profile.Segments.Count = 1 AndAlso
          Object.ReferenceEquals(
              profile.Segments(0), targetSegment))

        profile.Entities.Add(target)

        profile.Entities.Add(unrelatedLine)

        expectRejected(
        "Mismatched membership counts",
        profiles,
        target,
        replacements)

        profile.Entities.Remove(unrelatedLine)

        profile.Entities.Add(unrelatedLine)

        profile.Segments.Add(
        New GeoProfileSegment With {
            .Entity = New GeoLine(),
            .Reversed = False
        })

        expectRejected(
        "Segment references unrelated entity",
        profiles,
        target,
        replacements)

        profile.Entities.RemoveAt(1)
        profile.Segments.RemoveAt(1)

        profile.Entities.Add(Nothing)
        profile.Segments.Add(unrelatedSegment)

        expectRejected(
        "Null profile entity",
        profiles,
        target,
        replacements)

        profile.Entities.RemoveAt(1)
        profile.Segments.RemoveAt(1)

        profile.Entities.Add(unrelatedLine)
        profile.Segments.Add(Nothing)

        expectRejected(
        "Null profile segment",
        profiles,
        target,
        replacements)

        profile.Entities.RemoveAt(1)
        profile.Segments.RemoveAt(1)

        profile.Entities.Add(unrelatedLine)

        profile.Segments.Add(
        New GeoProfileSegment With {
            .Entity = Nothing,
            .Reversed = False
        })

        expectRejected(
        "Null segment entity",
        profiles,
        target,
        replacements)

        profile.Entities.RemoveAt(1)
        profile.Segments.RemoveAt(1)

        '============================================
        ' Group D.4 — Duplicate membership.
        '============================================

        Debug.WriteLine("--- D.4 Duplicate Membership ---")

        profile.Entities.Add(target)

        expectRejected(
        "Duplicate target entity",
        profiles,
        target,
        replacements)

        profile.Entities.RemoveAt(1)

        profile.Segments.Add(targetSegment)

        expectRejected(
        "Duplicate target segment",
        profiles,
        target,
        replacements)

        profile.Segments.RemoveAt(1)

        profile.Entities.Add(unrelatedLine)
        profile.Entities.Add(unrelatedLine)

        profile.Segments.Add(unrelatedSegment)
        profile.Segments.Add(unrelatedSegment)

        expectRejected(
        "Duplicate non-target membership",
        profiles,
        target,
        replacements)

        profile.Entities.RemoveRange(1, 2)
        profile.Segments.RemoveRange(1, 2)

        '============================================
        ' Group D.5 — Multiple profile ownership.
        '============================================

        Debug.WriteLine("--- D.5 Multiple Profile Ownership ---")

        Dim secondProfile As New GeoProfile With {
        .ID = 402
    }

        secondProfile.Entities.Add(target)

        secondProfile.Segments.Add(
        New GeoProfileSegment With {
            .Entity = target,
            .Reversed = True
        })

        profiles.Add(secondProfile)

        expectRejected(
        "Target belongs to multiple profiles",
        profiles,
        target,
        replacements)

        check("First profile ownership unchanged",
          profile.Entities.Count = 1 AndAlso
          Object.ReferenceEquals(
              profile.Entities(0), target))

        check("Second profile ownership unchanged",
          secondProfile.Entities.Count = 1 AndAlso
          Object.ReferenceEquals(
              secondProfile.Entities(0), target))

        check("Both profiles retained",
          profiles.Count = 2)

        profiles.Remove(secondProfile)

        profiles.Add(profile)

        expectRejected(
        "Duplicate profile reference",
        profiles,
        target,
        replacements)

        profiles.RemoveAt(1)

        profiles.Add(Nothing)

        expectRejected(
        "Null profile reference",
        profiles,
        target,
        replacements)

        profiles.RemoveAt(1)

        '============================================
        ' Group D.6 — Invalid replacement collections.
        '============================================

        Debug.WriteLine("--- D.6 Invalid Replacements ---")

        expectRejected(
        "Null replacement entity",
        profiles,
        target,
        New List(Of GeoEntity) From {
            replacements(0),
            Nothing
        })

        expectRejected(
        "Duplicate replacement reference",
        profiles,
        target,
        New List(Of GeoEntity) From {
            replacements(0),
            replacements(0)
        })

        expectRejected(
        "Original target reused as replacement",
        profiles,
        target,
        New List(Of GeoEntity) From {
            target,
            replacements(1)
        })

        expectRejected(
        "Incorrect replacement geometry type",
        profiles,
        target,
        New List(Of GeoEntity) From {
            replacements(0),
            New GeoArc()
        })

        profile.Entities.Add(unrelatedLine)
        profile.Segments.Add(unrelatedSegment)

        expectRejected(
        "Replacement already belongs to profile",
        profiles,
        target,
        New List(Of GeoEntity) From {
            replacements(0),
            unrelatedLine
        })

        profile.Entities.RemoveAt(1)
        profile.Segments.RemoveAt(1)

        '============================================
        ' Group D.7 — Recovery and preservation.
        '============================================

        Debug.WriteLine("--- D.7 Recovery and Preservation ---")

        check("Original entity collection retained",
          Object.ReferenceEquals(
              profile.Entities, originalEntities))

        check("Original segment collection retained",
          Object.ReferenceEquals(
              profile.Segments, originalSegments))

        check("Original entity count restored",
          profile.Entities.Count = 1)

        check("Original segment count restored",
          profile.Segments.Count = 1)

        check("Original target reference retained",
          Object.ReferenceEquals(
              profile.Entities(0), target))

        check("Original target segment retained",
          Object.ReferenceEquals(
              profile.Segments(0), targetSegment))

        check("Original segment properties unchanged",
          Object.ReferenceEquals(
              targetSegment.Entity, target) AndAlso
          Not targetSegment.Reversed)

        check("Original profile ID unchanged",
          profile.ID = 400)

        check("Original profile closure unchanged",
          Not profile.IsClosed)

        check("Original signed area unchanged",
          profile.SignedArea = 0.0R)

        check("Original target ID unchanged",
          target.ID = originalID)

        check("Original start point reference unchanged",
          Object.ReferenceEquals(
              target.StartPoint, startPoint))

        check("Original end point reference unchanged",
          Object.ReferenceEquals(
              target.EndPoint, endPoint))

        check("Original coordinates unchanged",
          startPoint.X = 0.0R AndAlso
          startPoint.Y = 0.0R AndAlso
          endPoint.X = 10.0R AndAlso
          endPoint.Y = 0.0R)

        check("Original membership valid after restoration",
          IsSplitProfileMembershipValid(profile))

        accepted =
        TryPrepareSplitPartProfile(
            profiles,
            target,
            replacements,
            affectedProfile,
            preparedEntities,
            preparedSegments)

        check("Valid preparation succeeds after rejections",
          accepted)

        check("Correct affected profile returned",
          Object.ReferenceEquals(
              affectedProfile, profile))

        check("Correct prepared entity count",
          preparedEntities IsNot Nothing AndAlso
          preparedEntities.Count = 2)

        check("Correct prepared segment count",
          preparedSegments IsNot Nothing AndAlso
          preparedSegments.Count = 2)

        check("Original profile remains untouched",
          profile.Entities.Count = 1 AndAlso
          profile.Segments.Count = 1 AndAlso
          Object.ReferenceEquals(
              profile.Entities(0), target) AndAlso
          Object.ReferenceEquals(
              profile.Segments(0), targetSegment))

        check("Original profile collection unchanged",
          profiles.Count = 1 AndAlso
          Object.ReferenceEquals(
              profiles(0), profile))

        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub


    Public Sub TestSplitPartLineConstruction()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of Boolean, String) =
            Sub(condition As Boolean, description As String)

                If condition Then

                    passed += 1
                    Debug.WriteLine("PASS: " & description)

                Else

                    failed += 1
                    Debug.WriteLine("FAIL: " & description)

                End If

            End Sub

        Debug.WriteLine("")
        Debug.WriteLine("========================================")
        Debug.WriteLine("SPLIT PARTGEO LINE CONSTRUCTION")
        Debug.WriteLine("========================================")

        Const tolerance As Double = 0.000000001R

        Dim original As New GeoLine With {
            .StartPoint = New GeoPoint With {
                .X = 0.0,
                .Y = 0.0
            },
            .EndPoint = New GeoPoint With {
                .X = 10.0,
                .Y = 0.0
            }
        }

        Dim originalID As Integer = original.ID

        Dim originalStart As GeoPoint = original.StartPoint
        Dim originalEnd As GeoPoint = original.EndPoint

        Dim splitSegments As New List(Of IPathSegment) From {
            New LineSegment2D(
                New PointD(0.0, 0.0),
                New PointD(4.0, 0.0)),
            New LineSegment2D(
                New PointD(4.0, 0.0),
                New PointD(10.0, 0.0))
        }

        Dim results As List(Of GeoEntity) =
            PrepareSplitPartGeometry(original, splitSegments)

        check(results IsNot Nothing,
              "Construction returned a result.")

        If results IsNot Nothing Then

            check(results.Count = 2,
                  "Exactly two resulting entities.")

            If results.Count = 2 Then

                Dim first As GeoLine =
                    TryCast(results(0), GeoLine)

                Dim second As GeoLine =
                    TryCast(results(1), GeoLine)

                check(first IsNot Nothing,
                      "First result is a GeoLine.")

                check(second IsNot Nothing,
                      "Second result is a GeoLine.")

                If first IsNot Nothing AndAlso
                   second IsNot Nothing Then

                    check(first.ID = originalID,
                          "First result retains original ID.")

                    check(second.ID <> originalID,
                          "Second result receives a new ID.")

                    check(Not Object.ReferenceEquals(first, original),
                          "First result is a replacement object.")

                    check(Not Object.ReferenceEquals(second, original),
                          "Second result is a replacement object.")

                    check(Object.ReferenceEquals(
                              first.StartPoint, originalStart),
                          "Original start point reference preserved.")

                    check(Object.ReferenceEquals(
                              second.EndPoint, originalEnd),
                          "Original end point reference preserved.")

                    check(Object.ReferenceEquals(
                              first.EndPoint, second.StartPoint),
                          "Internal junction point is shared.")

                    check(Math.Abs(first.EndPoint.X - 4.0) <= tolerance,
                          "Junction X coordinate is correct.")

                    check(Math.Abs(first.EndPoint.Y) <= tolerance,
                          "Junction Y coordinate is correct.")

                    check(Math.Abs(first.Length - 4.0) <= tolerance,
                          "First line length is correct.")

                    check(Math.Abs(second.Length - 6.0) <= tolerance,
                          "Second line length is correct.")

                    check(Math.Abs(
                              first.Length + second.Length -
                              original.Length) <= tolerance,
                          "Combined length is preserved.")

                    check(Math.Abs(
                              first.Angle - original.Angle) <= tolerance,
                          "First line direction is preserved.")

                    check(Math.Abs(
                              second.Angle - original.Angle) <= tolerance,
                          "Second line direction is preserved.")

                    check(Object.ReferenceEquals(
                              first.Association, original.Association),
                          "First line association is preserved.")

                    check(Object.ReferenceEquals(
                              second.Association, original.Association),
                          "Second line association is preserved.")

                    check(Not first.IsSelected AndAlso
                          Not second.IsSelected,
                          "Replacement lines are not selected.")

                    check(Not first.IsHovered AndAlso
                          Not second.IsHovered,
                          "Replacement lines are not hovered.")

                End If

            End If

        End If

        check(original.ID = originalID,
              "Original entity ID remains unchanged.")

        check(Object.ReferenceEquals(
                  original.StartPoint, originalStart),
              "Original start point remains unchanged.")

        check(Object.ReferenceEquals(
                  original.EndPoint, originalEnd),
              "Original end point remains unchanged.")

        check(Math.Abs(original.StartPoint.X) <= tolerance AndAlso
              Math.Abs(original.StartPoint.Y) <= tolerance AndAlso
              Math.Abs(original.EndPoint.X - 10.0) <= tolerance AndAlso
              Math.Abs(original.EndPoint.Y) <= tolerance,
              "Original endpoint coordinates remain unchanged.")

        check(Math.Abs(original.Length - 10.0) <= tolerance,
              "Original line length remains unchanged.")

        Debug.WriteLine("----------------------------------------")
        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("========================================")

    End Sub

    Public Sub TestSplitPartLineConstructionExtended()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of Boolean, String) =
            Sub(condition As Boolean, description As String)

                If condition Then

                    passed += 1
                    Debug.WriteLine("PASS: " & description)

                Else

                    failed += 1
                    Debug.WriteLine("FAIL: " & description)

                End If

            End Sub

        Debug.WriteLine("")
        Debug.WriteLine("========================================")
        Debug.WriteLine("SPLIT PARTGEO EXTENDED LINE CONSTRUCTION")
        Debug.WriteLine("========================================")

        Const tolerance As Double = 0.000000001R

        Dim testLayer As New Layer With {
            .ID = 999,
            .Name = "Split Regression Layer",
            .Color = System.Drawing.Color.Yellow,
            .Visible = True
        }

        Dim testCases As New List(Of (
            Name As String,
            StartX As Double,
            StartY As Double,
            EndX As Double,
            EndY As Double)) From {
        ("Reversed Horizontal", 10.0, 0.0, 0.0, 0.0),
        ("Vertical Up", 0.0, 0.0, 0.0, 10.0),
        ("Vertical Down", 0.0, 10.0, 0.0, 0.0),
        ("Angled", 0.0, 0.0, 6.0, 8.0),
        ("Reversed Angled", 6.0, 8.0, 0.0, 0.0),
        ("Translated Angled", 125.5, 47.25, 131.5, 55.25),
        ("Negative Coordinates", -20.0, -30.0, -26.0, -38.0)
    }

        For Each testCase In testCases

            Dim prefix As String = testCase.Name & " | "

            Dim original As New GeoLine With {
                .StartPoint = New GeoPoint With {
                    .X = testCase.StartX,
                    .Y = testCase.StartY
                },
                .EndPoint = New GeoPoint With {
                    .X = testCase.EndX,
                    .Y = testCase.EndY
                },
                .Association = testLayer,
                .IsSelected = True,
                .IsHovered = True
            }

            Dim originalID As Integer = original.ID
            Dim originalStart As GeoPoint = original.StartPoint
            Dim originalEnd As GeoPoint = original.EndPoint

            Dim dx As Double =
                testCase.EndX - testCase.StartX

            Dim dy As Double =
                testCase.EndY - testCase.StartY

            '------------------------------------------------
            ' Two split locations at 20% and 70%.
            '------------------------------------------------

            Dim point0 As New PointD(
                testCase.StartX,
                testCase.StartY)

            Dim point1 As New PointD(
                testCase.StartX + dx * 0.2,
                testCase.StartY + dy * 0.2)

            Dim point2 As New PointD(
                testCase.StartX + dx * 0.7,
                testCase.StartY + dy * 0.7)

            Dim point3 As New PointD(
                testCase.EndX,
                testCase.EndY)

            Dim splitSegments As New List(Of IPathSegment) From {
                New LineSegment2D(point0, point1),
                New LineSegment2D(point1, point2),
                New LineSegment2D(point2, point3)
            }

            Dim results As List(Of GeoEntity) =
                PrepareSplitPartGeometry(original, splitSegments)

            check(results IsNot Nothing,
                  prefix & "Construction returned a result.")

            If results Is Nothing Then Continue For

            check(results.Count = 3,
                  prefix & "Exactly three resulting entities.")

            If results.Count <> 3 Then Continue For

            check(results.All(Function(e) TypeOf e Is GeoLine),
                  prefix & "All results are GeoLines.")

            If Not results.All(
                Function(e) TypeOf e Is GeoLine) Then

                Continue For

            End If

            Dim first As GeoLine =
                DirectCast(results(0), GeoLine)

            Dim second As GeoLine =
                DirectCast(results(1), GeoLine)

            Dim third As GeoLine =
                DirectCast(results(2), GeoLine)

            '------------------------------------------------
            ' Entity identity.
            '------------------------------------------------

            check(first.ID = originalID,
                  prefix & "First result retains original ID.")

            check(results.Select(Function(e) e.ID).
                          Distinct().Count() = 3,
                  prefix & "All resulting entity IDs are unique.")

            check(results.All(
                      Function(e) Not Object.ReferenceEquals(
                          e, original)),
                  prefix & "All results are replacement objects.")

            '------------------------------------------------
            ' Endpoint and junction relationships.
            '------------------------------------------------

            check(Object.ReferenceEquals(
                      first.StartPoint, originalStart),
                  prefix & "Original start reference preserved.")

            check(Object.ReferenceEquals(
                      third.EndPoint, originalEnd),
                  prefix & "Original end reference preserved.")

            check(Object.ReferenceEquals(
                      first.EndPoint, second.StartPoint),
                  prefix & "First junction reference is shared.")

            check(Object.ReferenceEquals(
                      second.EndPoint, third.StartPoint),
                  prefix & "Second junction reference is shared.")

            check(Not Object.ReferenceEquals(
                      first.EndPoint, second.EndPoint),
                  prefix & "Junctions are distinct objects.")

            check(first.EndPoint.ID <> second.EndPoint.ID,
                  prefix & "Junction IDs are unique.")

            '------------------------------------------------
            ' Junction coordinates.
            '------------------------------------------------

            check(Math.Abs(first.EndPoint.X - point1.X) <= tolerance AndAlso
                  Math.Abs(first.EndPoint.Y - point1.Y) <= tolerance,
                  prefix & "First junction coordinates correct.")

            check(Math.Abs(second.EndPoint.X - point2.X) <= tolerance AndAlso
                  Math.Abs(second.EndPoint.Y - point2.Y) <= tolerance,
                  prefix & "Second junction coordinates correct.")

            '------------------------------------------------
            ' Length and direction.
            '------------------------------------------------

            check(Math.Abs(first.Length - 2.0) <= tolerance,
                  prefix & "First length is correct.")

            check(Math.Abs(second.Length - 5.0) <= tolerance,
                  prefix & "Second length is correct.")

            check(Math.Abs(third.Length - 3.0) <= tolerance,
                  prefix & "Third length is correct.")

            check(Math.Abs(
                      first.Length + second.Length +
                      third.Length - original.Length) <= tolerance,
                  prefix & "Combined length preserved.")

            check(Math.Abs(first.Angle - original.Angle) <= tolerance,
                  prefix & "First direction preserved.")

            check(Math.Abs(second.Angle - original.Angle) <= tolerance,
                  prefix & "Second direction preserved.")

            check(Math.Abs(third.Angle - original.Angle) <= tolerance,
                  prefix & "Third direction preserved.")

            '------------------------------------------------
            ' Association and selection state.
            '------------------------------------------------

            check(results.All(
                      Function(e) Object.ReferenceEquals(
                          e.Association, testLayer)),
                  prefix & "All layer references preserved.")

            check(Object.ReferenceEquals(
                      first.EndPoint.Association, testLayer) AndAlso
                  Object.ReferenceEquals(
                      second.EndPoint.Association, testLayer),
                  prefix & "New junction associations preserved.")

            check(results.All(Function(e) Not e.IsSelected),
                  prefix & "All replacements are unselected.")

            check(results.All(Function(e) Not e.IsHovered),
                  prefix & "All replacements are not hovered.")

            '------------------------------------------------
            ' Original entity integrity.
            '------------------------------------------------

            check(original.ID = originalID,
                  prefix & "Original ID unchanged.")

            check(Object.ReferenceEquals(
                      original.StartPoint, originalStart) AndAlso
                  Object.ReferenceEquals(
                      original.EndPoint, originalEnd),
                  prefix & "Original endpoint references unchanged.")

            check(original.StartPoint.X = testCase.StartX AndAlso
                  original.StartPoint.Y = testCase.StartY AndAlso
                  original.EndPoint.X = testCase.EndX AndAlso
                  original.EndPoint.Y = testCase.EndY,
                  prefix & "Original coordinates unchanged.")

            check(Math.Abs(original.Length - 10.0) <= tolerance,
                  prefix & "Original length unchanged.")

            check(Object.ReferenceEquals(
                      original.Association, testLayer),
                  prefix & "Original association unchanged.")

            check(original.IsSelected AndAlso original.IsHovered,
                  prefix & "Original selection and hover unchanged.")

        Next

        Debug.WriteLine("----------------------------------------")
        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("========================================")

    End Sub

    Public Sub TestSplitPartArcConstruction()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of Boolean, String) =
            Sub(condition As Boolean, description As String)

                If condition Then

                    passed += 1
                    Debug.WriteLine("PASS: " & description)

                Else

                    failed += 1
                    Debug.WriteLine("FAIL: " & description)

                End If

            End Sub

        Debug.WriteLine("")
        Debug.WriteLine("========================================")
        Debug.WriteLine("SPLIT PARTGEO ARC CONSTRUCTION")
        Debug.WriteLine("========================================")

        Const tolerance As Double = 0.000000001R
        Const degreesToRadians As Double = Math.PI / 180.0R

        Dim testLayer As New Layer With {
            .ID = 999,
            .Name = "Split Arc Regression Layer",
            .Color = System.Drawing.Color.Yellow,
            .Visible = True
        }

        Dim testCases As New List(Of (
            Name As String,
            CenterX As Double,
            CenterY As Double,
            Radius As Double,
            StartAngle As Double,
            Sweep As Double,
            IsClockwise As Boolean)) From {
        ("CCW Minor", 0.0, 0.0, 5.0, 0.0, 90.0, False),
        ("CW Minor", 0.0, 0.0, 5.0, 90.0, 90.0, True),
        ("CCW Major", 0.0, 0.0, 5.0, 0.0, 270.0, False),
        ("CW Major", 0.0, 0.0, 5.0, 270.0, 270.0, True),
        ("CCW Zero Crossing", 0.0, 0.0, 5.0, 350.0, 40.0, False),
        ("CW Zero Crossing", 0.0, 0.0, 5.0, 10.0, 40.0, True),
        ("CCW Translated", 125.5, 47.25, 7.25, 30.0, 180.0, False),
        ("CW Translated", -20.0, -30.0, 7.25, 210.0, 180.0, True)
    }

        For Each testCase In testCases

            Dim prefix As String = testCase.Name & " | "

            Dim direction As Double =
                If(testCase.IsClockwise, -1.0, 1.0)

            Dim angle0 As Double = testCase.StartAngle

            Dim angle1 As Double =
                angle0 + direction * testCase.Sweep * 0.2

            Dim angle2 As Double =
                angle0 + direction * testCase.Sweep * 0.7

            Dim angle3 As Double =
                angle0 + direction * testCase.Sweep

            Dim center As New PointD(
                testCase.CenterX,
                testCase.CenterY)

            Dim originalSegment As New ArcSegment2D(
                center,
                testCase.Radius,
                angle0 * degreesToRadians,
                angle3 * degreesToRadians,
                testCase.IsClockwise)

            Dim original As New GeoArc With {
                .Center = New GeoPoint With {
                    .X = testCase.CenterX,
                    .Y = testCase.CenterY
                },
                .StartPoint = New GeoPoint With {
                    .X = originalSegment.StartPointD.X,
                    .Y = originalSegment.StartPointD.Y
                },
                .EndPoint = New GeoPoint With {
                    .X = originalSegment.EndPointD.X,
                    .Y = originalSegment.EndPointD.Y
                },
                .Radius = testCase.Radius,
                .StartAngle = angle0,
                .EndAngle = angle3,
                .IsClockwise = testCase.IsClockwise,
                .Association = testLayer,
                .IsSelected = True,
                .IsHovered = True
            }

            Dim originalID As Integer = original.ID
            Dim originalStart As GeoPoint = original.StartPoint
            Dim originalEnd As GeoPoint = original.EndPoint
            Dim originalCenter As GeoPoint = original.Center

            Dim originalLength As Double = original.ArcLength

            '------------------------------------------------
            ' Construct three ordered analytical segments.
            '------------------------------------------------

            Dim splitSegments As New List(Of IPathSegment) From {
                New ArcSegment2D(
                    center,
                    testCase.Radius,
                    angle0 * degreesToRadians,
                    angle1 * degreesToRadians,
                    testCase.IsClockwise),
                New ArcSegment2D(
                    center,
                    testCase.Radius,
                    angle1 * degreesToRadians,
                    angle2 * degreesToRadians,
                    testCase.IsClockwise),
                New ArcSegment2D(
                    center,
                    testCase.Radius,
                    angle2 * degreesToRadians,
                    angle3 * degreesToRadians,
                    testCase.IsClockwise)
            }

            Dim results As List(Of GeoEntity) =
                PrepareSplitPartGeometry(original, splitSegments)

            check(results IsNot Nothing,
                  prefix & "Construction returned a result.")

            If results Is Nothing Then Continue For

            check(results.Count = 3,
                  prefix & "Exactly three resulting entities.")

            If results.Count <> 3 Then Continue For

            check(results.All(Function(e) TypeOf e Is GeoArc),
                  prefix & "All results are GeoArcs.")

            If Not results.All(
                Function(e) TypeOf e Is GeoArc) Then

                Continue For

            End If

            Dim arcs As List(Of GeoArc) =
                results.Cast(Of GeoArc)().ToList()

            Dim first As GeoArc = arcs(0)
            Dim second As GeoArc = arcs(1)
            Dim third As GeoArc = arcs(2)

            '------------------------------------------------
            ' Identity and object references.
            '------------------------------------------------

            check(first.ID = originalID,
                  prefix & "First result retains original ID.")

            check(results.Select(Function(e) e.ID).
                          Distinct().Count() = 3,
                  prefix & "All resulting IDs are unique.")

            check(results.All(
                      Function(e) Not Object.ReferenceEquals(
                          e, original)),
                  prefix & "All results are replacement objects.")

            check(Object.ReferenceEquals(
                      first.StartPoint, originalStart),
                  prefix & "Original start reference preserved.")

            check(Object.ReferenceEquals(
                      third.EndPoint, originalEnd),
                  prefix & "Original end reference preserved.")

            check(Object.ReferenceEquals(
                      first.EndPoint, second.StartPoint),
                  prefix & "First junction reference is shared.")

            check(Object.ReferenceEquals(
                      second.EndPoint, third.StartPoint),
                  prefix & "Second junction reference is shared.")

            check(Not Object.ReferenceEquals(
                      first.EndPoint, second.EndPoint),
                  prefix & "Junctions are distinct objects.")

            check(first.EndPoint.ID <> second.EndPoint.ID,
                  prefix & "Junction IDs are unique.")

            check(arcs.All(
                      Function(a) Object.ReferenceEquals(
                          a.Center, originalCenter)),
                  prefix & "Original center reference preserved.")

            '------------------------------------------------
            ' Radius, direction and sweep.
            '------------------------------------------------

            check(arcs.All(
                      Function(a) a.Radius = testCase.Radius),
                  prefix & "All radii preserved.")

            check(arcs.All(
                      Function(a) a.IsClockwise =
                          testCase.IsClockwise),
                  prefix & "All directions preserved.")

            check(Math.Abs(
                      first.SweepAngle -
                      testCase.Sweep * 0.2) <= tolerance,
                  prefix & "First sweep is correct.")

            check(Math.Abs(
                      second.SweepAngle -
                      testCase.Sweep * 0.5) <= tolerance,
                  prefix & "Second sweep is correct.")

            check(Math.Abs(
                      third.SweepAngle -
                      testCase.Sweep * 0.3) <= tolerance,
                  prefix & "Third sweep is correct.")

            check(Math.Abs(
                      arcs.Sum(Function(a) a.SweepAngle) -
                      testCase.Sweep) <= tolerance,
                  prefix & "Combined sweep preserved.")

            '------------------------------------------------
            ' Arc lengths.
            '------------------------------------------------

            check(Math.Abs(
                      first.ArcLength -
                      originalLength * 0.2) <= tolerance,
                  prefix & "First arc length is correct.")

            check(Math.Abs(
                      second.ArcLength -
                      originalLength * 0.5) <= tolerance,
                  prefix & "Second arc length is correct.")

            check(Math.Abs(
                      third.ArcLength -
                      originalLength * 0.3) <= tolerance,
                  prefix & "Third arc length is correct.")

            check(Math.Abs(
                      arcs.Sum(Function(a) a.ArcLength) -
                      originalLength) <= tolerance,
                  prefix & "Combined arc length preserved.")

            '------------------------------------------------
            ' Verify each replacement's analytical geometry.
            '------------------------------------------------

            For i As Integer = 0 To arcs.Count - 1

                Dim resultArc As GeoArc = arcs(i)

                Dim expected As ArcSegment2D =
                    DirectCast(splitSegments(i), ArcSegment2D)

                check(Math.Abs(
                          resultArc.StartAngle -
                          expected.StartAngle /
                          degreesToRadians) <= tolerance,
                      prefix & $"Arc {i + 1} start angle correct.")

                check(Math.Abs(
                          resultArc.EndAngle -
                          expected.EndAngle /
                          degreesToRadians) <= tolerance,
                      prefix & $"Arc {i + 1} end angle correct.")

                check(Math.Abs(
                          resultArc.StartPoint.X -
                          expected.StartPointD.X) <= tolerance AndAlso
                      Math.Abs(
                          resultArc.StartPoint.Y -
                          expected.StartPointD.Y) <= tolerance,
                      prefix & $"Arc {i + 1} start coordinates correct.")

                check(Math.Abs(
                          resultArc.EndPoint.X -
                          expected.EndPointD.X) <= tolerance AndAlso
                      Math.Abs(
                          resultArc.EndPoint.Y -
                          expected.EndPointD.Y) <= tolerance,
                      prefix & $"Arc {i + 1} end coordinates correct.")

            Next

            '------------------------------------------------
            ' Association and selection state.
            '------------------------------------------------

            check(results.All(
                      Function(e) Object.ReferenceEquals(
                          e.Association, testLayer)),
                  prefix & "All layer references preserved.")

            check(Object.ReferenceEquals(
                      first.EndPoint.Association, testLayer) AndAlso
                  Object.ReferenceEquals(
                      second.EndPoint.Association, testLayer),
                  prefix & "Junction associations preserved.")

            check(results.All(Function(e) Not e.IsSelected),
                  prefix & "All replacements are unselected.")

            check(results.All(Function(e) Not e.IsHovered),
                  prefix & "All replacements are not hovered.")

            '------------------------------------------------
            ' Original geometry integrity.
            '------------------------------------------------

            check(original.ID = originalID,
                  prefix & "Original ID unchanged.")

            check(Object.ReferenceEquals(
                      original.StartPoint, originalStart) AndAlso
                  Object.ReferenceEquals(
                      original.EndPoint, originalEnd),
                  prefix & "Original endpoint references unchanged.")

            check(Object.ReferenceEquals(
                      original.Center, originalCenter),
                  prefix & "Original center reference unchanged.")

            check(original.Center.X = testCase.CenterX AndAlso
                  original.Center.Y = testCase.CenterY,
                  prefix & "Original center coordinates unchanged.")

            check(original.Radius = testCase.Radius,
                  prefix & "Original radius unchanged.")

            check(original.StartAngle = angle0 AndAlso
                  original.EndAngle = angle3,
                  prefix & "Original angles unchanged.")

            check(original.IsClockwise = testCase.IsClockwise,
                  prefix & "Original direction unchanged.")

            check(Math.Abs(
                      original.ArcLength -
                      originalLength) <= tolerance,
                  prefix & "Original length unchanged.")

            check(Object.ReferenceEquals(
                      original.Association, testLayer),
                  prefix & "Original association unchanged.")

            check(original.IsSelected AndAlso original.IsHovered,
                  prefix & "Original selection and hover unchanged.")

            check(Math.Abs(
                      original.StartPoint.X -
                      originalSegment.StartPointD.X) <= tolerance AndAlso
                  Math.Abs(
                      original.StartPoint.Y -
                      originalSegment.StartPointD.Y) <= tolerance AndAlso
                  Math.Abs(
                      original.EndPoint.X -
                      originalSegment.EndPointD.X) <= tolerance AndAlso
                  Math.Abs(
                      original.EndPoint.Y -
                      originalSegment.EndPointD.Y) <= tolerance,
                  prefix & "Original endpoint coordinates unchanged.")

        Next

        Debug.WriteLine("----------------------------------------")
        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("========================================")

    End Sub

    Public Sub TestSplitPartCircleConstruction()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of Boolean, String) =
            Sub(condition As Boolean, description As String)

                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS: " & description)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL: " & description)
                End If

            End Sub

        Debug.WriteLine("")
        Debug.WriteLine("========================================")
        Debug.WriteLine("SPLIT PARTGEO CIRCLE CONSTRUCTION")
        Debug.WriteLine("========================================")

        Const tolerance As Double = 0.000000001R
        Const degreesToRadians As Double = Math.PI / 180.0R

        Dim testLayer As New Layer With {
            .ID = 999,
            .Name = "Split Circle Regression Layer",
            .Color = System.Drawing.Color.Yellow,
            .Visible = True
        }

        Dim testCases As New List(Of (
            Name As String,
            CenterX As Double,
            CenterY As Double,
            Radius As Double,
            Angle1 As Double,
            Angle2 As Double,
            IsClockwise As Boolean,
            FirstRetainsID As Boolean)) From {
            ("CCW Midpoint", 0.0, 0.0, 5.0, 0.0, 180.0, False, True),
            ("CW Midpoint", 0.0, 0.0, 5.0, 0.0, -180.0, True, True),
            ("CCW Quarter", 0.0, 0.0, 5.0, 0.0, 90.0, False, True),
            ("CW Quarter", 0.0, 0.0, 5.0, 0.0, -90.0, True, True),
            ("CCW Two Intersections", 0.0, 0.0, 5.0, 90.0, 270.0, False, False),
            ("CW Two Intersections", 0.0, 0.0, 5.0, -90.0, -270.0, True, False),
            ("CCW Unequal Arcs", 0.0, 0.0, 5.0, 30.0, 60.0, False, False),
            ("CW Unequal Arcs", 0.0, 0.0, 5.0, -30.0, -60.0, True, False),
            ("CCW Translated", 125.5, 47.25, 7.25, 45.0, 225.0, False, False),
            ("CW Translated", -20.0, -30.0, 7.25, -45.0, -225.0, True, False)
        }

        For Each testCase In testCases

            Dim prefix As String = testCase.Name & " | "

            Dim original As New GeoCircle With {
                .Center = New GeoPoint With {
                    .X = testCase.CenterX,
                    .Y = testCase.CenterY
                },
                .Radius = testCase.Radius,
                .IsClockwise = testCase.IsClockwise,
                .Association = testLayer,
                .IsSelected = True,
                .IsHovered = True
            }

            Dim originalID As Integer = original.ID
            Dim originalCenter As GeoPoint = original.Center

            Dim originalLength As Double =
                2.0R * Math.PI * original.Radius

            Dim angle1 As Double =
                testCase.Angle1 * degreesToRadians

            Dim angle2 As Double =
                testCase.Angle2 * degreesToRadians

            Dim orderedLocations As New List(Of (
                X As Double, Y As Double)) From {
                (
                    testCase.CenterX +
                        testCase.Radius * Math.Cos(angle1),
                    testCase.CenterY +
                        testCase.Radius * Math.Sin(angle1)
                ),
                (
                    testCase.CenterX +
                        testCase.Radius * Math.Cos(angle2),
                    testCase.CenterY +
                        testCase.Radius * Math.Sin(angle2)
                )
            }

            '------------------------------------------------
            ' Construct the actual mathematical solution.
            '------------------------------------------------

            Dim analyticalSegments As List(Of ArcSegment2D) =
                Nothing

            Dim solutionBuilt As Boolean =
                Geometry2D.TryBuildCircleSplitSegments(
                    original.Center.X,
                    original.Center.Y,
                    original.Radius,
                    original.IsClockwise,
                    orderedLocations,
                    analyticalSegments)

            check(solutionBuilt,
                  prefix & "Mathematical solution constructed.")

            If Not solutionBuilt Then Continue For

            check(analyticalSegments IsNot Nothing AndAlso
                  analyticalSegments.Count = 2,
                  prefix & "Exactly two analytical segments.")

            If analyticalSegments Is Nothing OrElse
               analyticalSegments.Count <> 2 Then

                Continue For

            End If

            Dim splitSegments As List(Of IPathSegment) =
                analyticalSegments.Cast(Of IPathSegment)().ToList()

            Dim results As List(Of GeoEntity) =
                PrepareSplitPartGeometry(original, splitSegments)

            check(results IsNot Nothing,
                  prefix & "PartGeo construction succeeded.")

            If results Is Nothing Then Continue For

            check(results.Count = 2,
                  prefix & "Exactly two replacement entities.")

            If results.Count <> 2 Then Continue For

            check(results.All(Function(e) TypeOf e Is GeoArc),
                  prefix & "Both replacements are GeoArcs.")

            If Not results.All(
                Function(e) TypeOf e Is GeoArc) Then

                Continue For

            End If

            Dim first As GeoArc =
                DirectCast(results(0), GeoArc)

            Dim second As GeoArc =
                DirectCast(results(1), GeoArc)

            '------------------------------------------------
            ' Entity identity.
            '------------------------------------------------

            check((first.ID = originalID) =
                  testCase.FirstRetainsID,
                  prefix & "First arc ID assignment correct.")

            check((second.ID = originalID) =
                  Not testCase.FirstRetainsID,
                  prefix & "Second arc ID assignment correct.")

            check(first.ID <> second.ID,
                  prefix & "Replacement IDs are unique.")

            check(results.Where(
          Function(e) e.ID = originalID).Count() = 1,
      prefix & "Exactly one original ID retained.")

            check(results.All(
                      Function(e) Not Object.ReferenceEquals(
                          e, original)),
                  prefix & "Both results are replacement objects.")

            '------------------------------------------------
            ' Shared junctions and center references.
            '------------------------------------------------

            check(Object.ReferenceEquals(
                      first.EndPoint, second.StartPoint),
                  prefix & "First junction reference shared.")

            check(Object.ReferenceEquals(
                      second.EndPoint, first.StartPoint),
                  prefix & "Closing junction reference shared.")

            check(Not Object.ReferenceEquals(
                      first.StartPoint, first.EndPoint),
                  prefix & "Junctions are distinct objects.")

            check(first.StartPoint.ID <> first.EndPoint.ID,
                  prefix & "Junction IDs are unique.")

            check(Object.ReferenceEquals(
                      first.Center, originalCenter),
                  prefix & "First center reference preserved.")

            check(Object.ReferenceEquals(
                      second.Center, originalCenter),
                  prefix & "Second center reference preserved.")

            '------------------------------------------------
            ' Radius and direction.
            '------------------------------------------------

            check(first.Radius = original.Radius,
                  prefix & "First radius preserved.")

            check(second.Radius = original.Radius,
                  prefix & "Second radius preserved.")

            check(first.IsClockwise = original.IsClockwise,
                  prefix & "First direction preserved.")

            check(second.IsClockwise = original.IsClockwise,
                  prefix & "Second direction preserved.")

            '------------------------------------------------
            ' Sweep and circumference preservation.
            '------------------------------------------------

            Dim expectedFirstSweep As Double =
                Math.Abs(testCase.Angle2 - testCase.Angle1)

            Dim expectedSecondSweep As Double =
                360.0R - expectedFirstSweep

            check(Math.Abs(
                      first.SweepAngle -
                      expectedFirstSweep) <= tolerance,
                  prefix & "First sweep correct.")

            check(Math.Abs(
                      second.SweepAngle -
                      expectedSecondSweep) <= tolerance,
                  prefix & "Second sweep correct.")

            check(Math.Abs(
                      first.SweepAngle +
                      second.SweepAngle -
                      360.0R) <= tolerance,
                  prefix & "Combined sweep equals 360 degrees.")

            check(first.ArcLength > 0.0R AndAlso
                  second.ArcLength > 0.0R,
                  prefix & "Both arc lengths are positive.")

            check(Math.Abs(
                      first.ArcLength +
                      second.ArcLength -
                      originalLength) <= tolerance,
                  prefix & "Original circumference preserved.")

            '------------------------------------------------
            ' Verify mathematical segment order.
            '------------------------------------------------

            Dim arcs As GeoArc() = {first, second}

            For i As Integer = 0 To arcs.Length - 1

                Dim resultArc As GeoArc = arcs(i)

                Dim expected As ArcSegment2D =
                    analyticalSegments(i)

                check(Math.Abs(
                          resultArc.StartAngle -
                          expected.StartAngle /
                          degreesToRadians) <= tolerance,
                      prefix & $"Arc {i + 1} start angle correct.")

                check(Math.Abs(
                          resultArc.EndAngle -
                          expected.EndAngle /
                          degreesToRadians) <= tolerance,
                      prefix & $"Arc {i + 1} end angle correct.")

                check(Math.Abs(
                          resultArc.StartPoint.X -
                          expected.StartPointD.X) <= tolerance AndAlso
                      Math.Abs(
                          resultArc.StartPoint.Y -
                          expected.StartPointD.Y) <= tolerance,
                      prefix & $"Arc {i + 1} start coordinates correct.")

                check(Math.Abs(
                          resultArc.EndPoint.X -
                          expected.EndPointD.X) <= tolerance AndAlso
                      Math.Abs(
                          resultArc.EndPoint.Y -
                          expected.EndPointD.Y) <= tolerance,
                      prefix & $"Arc {i + 1} end coordinates correct.")

            Next

            '------------------------------------------------
            ' Association and selection state.
            '------------------------------------------------

            check(results.All(
                      Function(e) Object.ReferenceEquals(
                          e.Association, testLayer)),
                  prefix & "Both layer associations preserved.")

            check(Object.ReferenceEquals(
                      first.StartPoint.Association, testLayer) AndAlso
                  Object.ReferenceEquals(
                      first.EndPoint.Association, testLayer),
                  prefix & "Both junction associations preserved.")

            check(results.All(Function(e) Not e.IsSelected),
                  prefix & "Both replacements are unselected.")

            check(results.All(Function(e) Not e.IsHovered),
                  prefix & "Both replacements are not hovered.")

            '------------------------------------------------
            ' Original Circle integrity.
            '------------------------------------------------

            check(original.ID = originalID,
                  prefix & "Original ID unchanged.")

            check(Object.ReferenceEquals(
                      original.Center, originalCenter),
                  prefix & "Original center reference unchanged.")

            check(original.Center.X = testCase.CenterX AndAlso
                  original.Center.Y = testCase.CenterY,
                  prefix & "Original center coordinates unchanged.")

            check(original.Radius = testCase.Radius,
                  prefix & "Original radius unchanged.")

            check(original.IsClockwise = testCase.IsClockwise,
                  prefix & "Original direction unchanged.")

            check(Object.ReferenceEquals(
                      original.Association, testLayer),
                  prefix & "Original association unchanged.")

            check(original.IsSelected AndAlso original.IsHovered,
                  prefix & "Original selection and hover unchanged.")

        Next

        Debug.WriteLine("----------------------------------------")
        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("========================================")

    End Sub

    Public Sub TestSplitPartConstructionInvalidInputs()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of Boolean, String) =
            Sub(condition As Boolean, description As String)

                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS: " & description)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL: " & description)
                End If

            End Sub

        Debug.WriteLine("")
        Debug.WriteLine("========================================")
        Debug.WriteLine("SPLIT PARTGEO INVALID INPUT TEST")
        Debug.WriteLine("========================================")

        '----------------------------------------------------
        ' Establish valid original geometry.
        '----------------------------------------------------

        Dim originalLine As New GeoLine With {
            .StartPoint = New GeoPoint With {
                .X = 0.0,
                .Y = 0.0
            },
            .EndPoint = New GeoPoint With {
                .X = 10.0,
                .Y = 0.0
            }
        }

        Dim originalArc As New GeoArc With {
            .Center = New GeoPoint With {
                .X = 0.0,
                .Y = 0.0
            },
            .StartPoint = New GeoPoint With {
                .X = 5.0,
                .Y = 0.0
            },
            .EndPoint = New GeoPoint With {
                .X = 0.0,
                .Y = 5.0
            },
            .Radius = 5.0,
            .StartAngle = 0.0,
            .EndAngle = 90.0,
            .IsClockwise = False
        }

        Dim originalCircle As New GeoCircle With {
            .Center = New GeoPoint With {
                .X = 0.0,
                .Y = 0.0
            },
            .Radius = 5.0,
            .IsClockwise = False
        }

        Dim lineID As Integer = originalLine.ID
        Dim arcID As Integer = originalArc.ID
        Dim circleID As Integer = originalCircle.ID

        Dim lineStart As GeoPoint = originalLine.StartPoint
        Dim lineEnd As GeoPoint = originalLine.EndPoint

        Dim arcStart As GeoPoint = originalArc.StartPoint
        Dim arcEnd As GeoPoint = originalArc.EndPoint
        Dim arcCenter As GeoPoint = originalArc.Center

        Dim circleCenter As GeoPoint = originalCircle.Center

        '----------------------------------------------------
        ' Establish valid replacement segments.
        '----------------------------------------------------

        Dim line1 As New LineSegment2D(
            New PointD(0.0, 0.0),
            New PointD(4.0, 0.0))

        Dim line2 As New LineSegment2D(
            New PointD(4.0, 0.0),
            New PointD(10.0, 0.0))

        Dim arc1 As New ArcSegment2D(
            New PointD(0.0, 0.0),
            5.0,
            0.0,
            Math.PI / 4.0,
            False)

        Dim arc2 As New ArcSegment2D(
            New PointD(0.0, 0.0),
            5.0,
            Math.PI / 4.0,
            Math.PI / 2.0,
            False)

        Dim circleArc1 As New ArcSegment2D(
            New PointD(0.0, 0.0),
            5.0,
            0.0,
            Math.PI,
            False)

        Dim circleArc2 As New ArcSegment2D(
            New PointD(0.0, 0.0),
            5.0,
            Math.PI,
            0.0,
            False)

        Dim validLines As New List(Of IPathSegment) From {
            line1,
            line2
        }

        Dim validArcs As New List(Of IPathSegment) From {
            arc1,
            arc2
        }

        Dim validCircle As New List(Of IPathSegment) From {
            circleArc1,
            circleArc2
        }

        '====================================================
        ' A. General validation.
        '====================================================

        check(PrepareSplitPartGeometry(
                  Nothing, validLines) Is Nothing,
              "Missing original geometry rejected.")

        check(PrepareSplitPartGeometry(
                  originalLine, Nothing) Is Nothing,
              "Missing split segment collection rejected.")

        check(PrepareSplitPartGeometry(
                  originalLine,
                  New List(Of IPathSegment)) Is Nothing,
              "Empty split segment collection rejected.")

        check(PrepareSplitPartGeometry(
                  originalLine,
                  New List(Of IPathSegment) From {
                      line1
                  }) Is Nothing,
              "Single replacement segment rejected.")

        check(PrepareSplitPartGeometry(
                  New GeoPoint With {
                      .X = 0.0,
                      .Y = 0.0
                  },
                  validLines) Is Nothing,
              "Unsupported GeoPoint rejected.")

        '====================================================
        ' B. Line validation.
        '====================================================

        check(PrepareSplitPartGeometry(
                  originalLine, validArcs) Is Nothing,
              "Line rejects arc replacement segments.")

        check(PrepareSplitPartGeometry(
                  originalLine,
                  New List(Of IPathSegment) From {
                      line1, arc2
                  }) Is Nothing,
              "Line rejects invalid later segment.")

        check(PrepareSplitPartGeometry(
                  originalLine,
                  New List(Of IPathSegment) From {
                      line1, Nothing
                  }) Is Nothing,
              "Line rejects missing later segment.")

        originalLine.StartPoint = Nothing

        check(PrepareSplitPartGeometry(
                  originalLine, validLines) Is Nothing,
              "Line rejects missing original start point.")

        originalLine.StartPoint = lineStart

        originalLine.EndPoint = Nothing

        check(PrepareSplitPartGeometry(
                  originalLine, validLines) Is Nothing,
              "Line rejects missing original end point.")

        originalLine.EndPoint = lineEnd

        '====================================================
        ' C. Arc validation.
        '====================================================

        check(PrepareSplitPartGeometry(
                  originalArc, validLines) Is Nothing,
              "Arc rejects line replacement segments.")

        check(PrepareSplitPartGeometry(
                  originalArc,
                  New List(Of IPathSegment) From {
                      arc1, line2
                  }) Is Nothing,
              "Arc rejects invalid later segment.")

        check(PrepareSplitPartGeometry(
                  originalArc,
                  New List(Of IPathSegment) From {
                      arc1, Nothing
                  }) Is Nothing,
              "Arc rejects missing later segment.")

        originalArc.StartPoint = Nothing

        check(PrepareSplitPartGeometry(
                  originalArc, validArcs) Is Nothing,
              "Arc rejects missing original start point.")

        originalArc.StartPoint = arcStart

        originalArc.EndPoint = Nothing

        check(PrepareSplitPartGeometry(
                  originalArc, validArcs) Is Nothing,
              "Arc rejects missing original end point.")

        originalArc.EndPoint = arcEnd

        originalArc.Center = Nothing

        check(PrepareSplitPartGeometry(
                  originalArc, validArcs) Is Nothing,
              "Arc rejects missing original center.")

        originalArc.Center = arcCenter

        Dim invalidRadii As Double() = {
            0.0,
            -5.0,
            Double.NaN,
            Double.PositiveInfinity,
            Double.NegativeInfinity
        }

        For Each invalidRadius As Double In invalidRadii

            originalArc.Radius = invalidRadius

            check(PrepareSplitPartGeometry(
                      originalArc, validArcs) Is Nothing,
                  $"Arc rejects original radius {invalidRadius}.")

        Next

        originalArc.Radius = 5.0

        Dim wrongCenterArc As New ArcSegment2D(
            New PointD(1.0, 0.0),
            5.0,
            Math.PI / 4.0,
            Math.PI / 2.0,
            False)

        Dim wrongRadiusArc As New ArcSegment2D(
            New PointD(0.0, 0.0),
            6.0,
            Math.PI / 4.0,
            Math.PI / 2.0,
            False)

        Dim wrongDirectionArc As New ArcSegment2D(
            New PointD(0.0, 0.0),
            5.0,
            Math.PI / 4.0,
            Math.PI / 2.0,
            True)

        check(PrepareSplitPartGeometry(
                  originalArc,
                  New List(Of IPathSegment) From {
                      arc1, wrongCenterArc
                  }) Is Nothing,
              "Arc rejects mismatched replacement center.")

        check(PrepareSplitPartGeometry(
                  originalArc,
                  New List(Of IPathSegment) From {
                      arc1, wrongRadiusArc
                  }) Is Nothing,
              "Arc rejects mismatched replacement radius.")

        check(PrepareSplitPartGeometry(
                  originalArc,
                  New List(Of IPathSegment) From {
                      arc1, wrongDirectionArc
                  }) Is Nothing,
              "Arc rejects mismatched replacement direction.")

        '====================================================
        ' D. Circle validation.
        '====================================================

        check(PrepareSplitPartGeometry(
                  originalCircle, validLines) Is Nothing,
              "Circle rejects line replacement segments.")

        check(PrepareSplitPartGeometry(
                  originalCircle,
                  New List(Of IPathSegment) From {
                      circleArc1, line2
                  }) Is Nothing,
              "Circle rejects invalid later segment.")

        check(PrepareSplitPartGeometry(
                  originalCircle,
                  New List(Of IPathSegment) From {
                      circleArc1, Nothing
                  }) Is Nothing,
              "Circle rejects missing later segment.")

        check(PrepareSplitPartGeometry(
                  originalCircle,
                  New List(Of IPathSegment) From {
                      circleArc1,
                      circleArc2,
                      circleArc1
                  }) Is Nothing,
              "Circle rejects more than two replacement arcs.")

        originalCircle.Center = Nothing

        check(PrepareSplitPartGeometry(
                  originalCircle, validCircle) Is Nothing,
              "Circle rejects missing original center.")

        originalCircle.Center = circleCenter

        For Each invalidRadius As Double In invalidRadii

            originalCircle.Radius = invalidRadius

            check(PrepareSplitPartGeometry(
                      originalCircle, validCircle) Is Nothing,
                  $"Circle rejects original radius {invalidRadius}.")

        Next

        originalCircle.Radius = 5.0

        check(PrepareSplitPartGeometry(
                  originalCircle,
                  New List(Of IPathSegment) From {
                      circleArc1, wrongCenterArc
                  }) Is Nothing,
              "Circle rejects mismatched replacement center.")

        check(PrepareSplitPartGeometry(
                  originalCircle,
                  New List(Of IPathSegment) From {
                      circleArc1, wrongRadiusArc
                  }) Is Nothing,
              "Circle rejects mismatched replacement radius.")

        check(PrepareSplitPartGeometry(
                  originalCircle,
                  New List(Of IPathSegment) From {
                      circleArc1, wrongDirectionArc
                  }) Is Nothing,
              "Circle rejects mismatched replacement direction.")

        '====================================================
        ' E. Original geometry integrity.
        '====================================================

        check(originalLine.ID = lineID,
              "Original Line ID unchanged.")

        check(Object.ReferenceEquals(
                  originalLine.StartPoint, lineStart) AndAlso
              Object.ReferenceEquals(
                  originalLine.EndPoint, lineEnd),
              "Original Line endpoint references unchanged.")

        check(originalLine.StartPoint.X = 0.0 AndAlso
              originalLine.StartPoint.Y = 0.0 AndAlso
              originalLine.EndPoint.X = 10.0 AndAlso
              originalLine.EndPoint.Y = 0.0,
              "Original Line coordinates unchanged.")

        check(originalLine.Length = 10.0,
              "Original Line length unchanged.")

        check(originalArc.ID = arcID,
              "Original Arc ID unchanged.")

        check(Object.ReferenceEquals(
                  originalArc.StartPoint, arcStart) AndAlso
              Object.ReferenceEquals(
                  originalArc.EndPoint, arcEnd) AndAlso
              Object.ReferenceEquals(
                  originalArc.Center, arcCenter),
              "Original Arc point references unchanged.")

        check(originalArc.Radius = 5.0 AndAlso
              originalArc.StartAngle = 0.0 AndAlso
              originalArc.EndAngle = 90.0 AndAlso
              Not originalArc.IsClockwise,
              "Original Arc properties unchanged.")

        check(originalArc.Center.X = 0.0 AndAlso
              originalArc.Center.Y = 0.0 AndAlso
              originalArc.StartPoint.X = 5.0 AndAlso
              originalArc.StartPoint.Y = 0.0 AndAlso
              originalArc.EndPoint.X = 0.0 AndAlso
              originalArc.EndPoint.Y = 5.0,
              "Original Arc coordinates unchanged.")

        check(originalCircle.ID = circleID,
              "Original Circle ID unchanged.")

        check(Object.ReferenceEquals(
                  originalCircle.Center, circleCenter),
              "Original Circle center reference unchanged.")

        check(originalCircle.Center.X = 0.0 AndAlso
              originalCircle.Center.Y = 0.0,
              "Original Circle coordinates unchanged.")

        check(originalCircle.Radius = 5.0 AndAlso
              Not originalCircle.IsClockwise,
              "Original Circle properties unchanged.")

        '====================================================
        ' F. Recovery following invalid input.
        '====================================================

        check(PrepareSplitPartGeometry(
                  originalLine, validLines) IsNot Nothing,
              "Valid Line construction succeeds after rejection.")

        check(PrepareSplitPartGeometry(
                  originalArc, validArcs) IsNot Nothing,
              "Valid Arc construction succeeds after rejection.")

        check(PrepareSplitPartGeometry(
                  originalCircle, validCircle) IsNot Nothing,
              "Valid Circle construction succeeds after rejection.")

        Debug.WriteLine("----------------------------------------")
        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("========================================")

    End Sub

    Public Sub TestSplitPartRejectionIntegrity()

        Debug.WriteLine(
            "===== SPLIT GROUP F.1 - PARTGEO REJECTION INTEGRITY =====")

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
            Sub(description As String, condition As Boolean)

                If condition Then

                    passed += 1
                    Debug.WriteLine("PASS | " & description)

                Else

                    failed += 1
                    Debug.WriteLine("FAIL | " & description)

                End If

            End Sub

        Const tolerance As Double = 0.000000001R
        Const radiansToDegrees As Double = 180.0R / Math.PI

        Dim testLayer As New Layer With {
            .ID = 999,
            .Name = "Split F.1 Regression Layer",
            .Color = System.Drawing.Color.Yellow,
            .Visible = True
        }

        Dim origins As Double() = {
            0.0R,
            1000000.0R,
            -1000000.0R
        }

        Dim geometryTypes As String() = {
            "Line",
            "Arc",
            "Circle"
        }

        Dim directions As Boolean() = {False, True}
        Dim selectionStates As Boolean() = {False, True}
        Dim hoverStates As Boolean() = {False, True}

        For Each origin As Double In origins
            For Each geometryType As String In geometryTypes
                For Each reversed As Boolean In directions
                    For Each selected As Boolean In selectionStates
                        For Each hovered As Boolean In hoverStates

                            Dim prefix As String =
                                $"Origin={origin} | Type={geometryType} | " &
                                $"Reversed={reversed} | Selected={selected} | " &
                                $"Hovered={hovered} | "

                            Dim original As GeoEntity = Nothing

                            Dim originalSegment As IPathSegment = Nothing

                            Dim validSegments As IPathSegment() = Nothing

                            Dim invalidCases As New List(
                                Of (Description As String,
                                    Segments As IPathSegment()))

                            Dim direction As Double =
                                If(reversed, -1.0R, 1.0R)

                            Dim center As New PointD(
                                origin + 20.0R,
                                origin + 30.0R)

                            '============================================
                            ' Construct original and replacement geometry.
                            '============================================
                            Select Case geometryType

                                Case "Line"

                                    Dim startPoint As New PointD(
                                        origin + 10.0R,
                                        origin + 10.0R)

                                    Dim endPoint As New PointD(
                                        origin + 20.0R,
                                        origin + 10.0R)

                                    If reversed Then

                                        Dim temporaryPoint As PointD =
                                            startPoint

                                        startPoint = endPoint
                                        endPoint = temporaryPoint

                                    End If

                                    Dim midpoint As New PointD(
                                        origin + 15.0R,
                                        origin + 10.0R)

                                    original = New GeoLine With {
                                        .StartPoint = New GeoPoint With {
                                            .X = startPoint.X,
                                            .Y = startPoint.Y,
                                            .Association = testLayer
                                        },
                                        .EndPoint = New GeoPoint With {
                                            .X = endPoint.X,
                                            .Y = endPoint.Y,
                                            .Association = testLayer
                                        },
                                        .Association = testLayer,
                                        .IsSelected = selected,
                                        .IsHovered = hovered
                                    }

                                    originalSegment =
                                        New LineSegment2D(
                                            startPoint,
                                            endPoint)

                                    Dim firstLine As New LineSegment2D(
                                        startPoint,
                                        midpoint)

                                    Dim secondLine As New LineSegment2D(
                                        midpoint,
                                        endPoint)

                                    validSegments = {
                                        firstLine,
                                        secondLine
                                    }

                                    '------------------------------------
                                    ' Noncollinear replacement.
                                    '------------------------------------

                                    Dim displacedPoint As New PointD(
                                        midpoint.X,
                                        midpoint.Y + 0.01R)

                                    invalidCases.Add(
                                        ("Noncollinear replacement",
                                         New IPathSegment() {
                                             New LineSegment2D(
                                                 startPoint,
                                                 displacedPoint),
                                             New LineSegment2D(
                                                 displacedPoint,
                                                 endPoint)
                                         }))

                                    '------------------------------------
                                    ' Changed external endpoint.
                                    '------------------------------------

                                    invalidCases.Add(
                                        ("Changed external endpoint",
                                         New IPathSegment() {
                                             firstLine,
                                             New LineSegment2D(
                                                 midpoint,
                                                 New PointD(
                                                     endPoint.X + 0.01R,
                                                     endPoint.Y))
                                         }))

                                    '------------------------------------
                                    ' Disconnected replacements.
                                    '------------------------------------

                                    invalidCases.Add(
                                        ("Disconnected replacements",
                                         New IPathSegment() {
                                             firstLine,
                                             New LineSegment2D(
                                                 New PointD(
                                                     midpoint.X +
                                                     direction * 0.01R,
                                                     midpoint.Y),
                                                 endPoint)
                                         }))

                                Case "Arc"

                                    Const degreesToRadians As Double =
                                        Math.PI / 180.0R

                                    Dim radius As Double = 5.0R

                                    Dim startDegrees As Double = 0.0R

                                    Dim endDegrees As Double =
                                        direction * 180.0R

                                    Dim startAngle As Double =
                                        startDegrees * degreesToRadians

                                    Dim endAngle As Double =
                                        endDegrees * degreesToRadians

                                    Dim splitAngle As Double =
                                        endAngle / 2.0R

                                    Dim sourceArc As New ArcSegment2D(
                                        center,
                                        radius,
                                        startAngle,
                                        endAngle,
                                        reversed)

                                    originalSegment = sourceArc

                                    original = New GeoArc With {
                                        .StartPoint = New GeoPoint With {
                                            .X = sourceArc.StartPointD.X,
                                            .Y = sourceArc.StartPointD.Y,
                                            .Association = testLayer
                                        },
                                        .EndPoint = New GeoPoint With {
                                            .X = sourceArc.EndPointD.X,
                                            .Y = sourceArc.EndPointD.Y,
                                            .Association = testLayer
                                        },
                                        .Center = New GeoPoint With {
                                            .X = center.X,
                                            .Y = center.Y,
                                            .Association = testLayer
                                        },
                                        .Radius = radius,
                                        .StartAngle = startDegrees,
                                        .EndAngle = endDegrees,
                                        .IsClockwise = reversed,
                                        .Association = testLayer,
                                        .IsSelected = selected,
                                        .IsHovered = hovered
                                    }

                                    Dim firstArc As New ArcSegment2D(
                                        center,
                                        radius,
                                        startAngle,
                                        splitAngle,
                                        reversed)

                                    Dim secondArc As New ArcSegment2D(
                                        center,
                                        radius,
                                        splitAngle,
                                        endAngle,
                                        reversed)

                                    validSegments = {
                                        firstArc,
                                        secondArc
                                    }

                                    '------------------------------------
                                    ' Changed replacement radius.
                                    '------------------------------------

                                    invalidCases.Add(
                                        ("Changed radius",
                                         New IPathSegment() {
                                             firstArc,
                                             New ArcSegment2D(
                                                 center,
                                                 radius + 0.01R,
                                                 splitAngle,
                                                 endAngle,
                                                 reversed)
                                         }))

                                    '------------------------------------
                                    ' Changed replacement center.
                                    '------------------------------------

                                    invalidCases.Add(
                                        ("Changed center",
                                         New IPathSegment() {
                                             firstArc,
                                             New ArcSegment2D(
                                                 New PointD(
                                                     center.X + 0.01R,
                                                     center.Y),
                                                 radius,
                                                 splitAngle,
                                                 endAngle,
                                                 reversed)
                                         }))

                                    '------------------------------------
                                    ' Changed replacement direction.
                                    '------------------------------------

                                    invalidCases.Add(
                                        ("Changed direction",
                                         New IPathSegment() {
                                             firstArc,
                                             New ArcSegment2D(
                                                 center,
                                                 radius,
                                                 splitAngle,
                                                 endAngle,
                                                 Not reversed)
                                         }))

                                    '------------------------------------
                                    ' Changed external endpoint.
                                    '------------------------------------

                                    invalidCases.Add(
                                        ("Changed external endpoint",
                                         New IPathSegment() {
                                             firstArc,
                                             New ArcSegment2D(
                                                 center,
                                                 radius,
                                                 splitAngle,
                                                 endAngle -
                                                 direction * 0.01R,
                                                 reversed)
                                         }))

                                    '------------------------------------
                                    ' Disconnected replacements.
                                    '------------------------------------

                                    invalidCases.Add(
                                        ("Disconnected replacements",
                                         New IPathSegment() {
                                             firstArc,
                                             New ArcSegment2D(
                                                 center,
                                                 radius,
                                                 splitAngle +
                                                 direction * 0.01R,
                                                 endAngle,
                                                 reversed)
                                         }))

                                Case "Circle"

                                    Dim radius As Double = 5.0R

                                    Dim startAngle As Double = 0.0R

                                    Dim endAngle As Double =
                                        direction * 2.0R * Math.PI

                                    Dim splitAngle As Double =
                                        direction * Math.PI

                                    originalSegment =
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            startAngle,
                                            endAngle,
                                            reversed)

                                    original = New GeoCircle With {
                                        .Center = New GeoPoint With {
                                            .X = center.X,
                                            .Y = center.Y,
                                            .Association = testLayer
                                        },
                                        .Radius = radius,
                                        .IsClockwise = reversed,
                                        .Association = testLayer,
                                        .IsSelected = selected,
                                        .IsHovered = hovered
                                    }

                                    Dim firstArc As New ArcSegment2D(
                                        center,
                                        radius,
                                        startAngle,
                                        splitAngle,
                                        reversed)

                                    Dim secondArc As New ArcSegment2D(
                                        center,
                                        radius,
                                        splitAngle,
                                        startAngle,
                                        reversed)

                                    validSegments = {
                                        firstArc,
                                        secondArc
                                    }

                                    '------------------------------------
                                    ' Changed replacement radius.
                                    '------------------------------------

                                    invalidCases.Add(
                                        ("Changed radius",
                                         New IPathSegment() {
                                             firstArc,
                                             New ArcSegment2D(
                                                 center,
                                                 radius + 0.01R,
                                                 splitAngle,
                                                 startAngle,
                                                 reversed)
                                         }))

                                    '------------------------------------
                                    ' Changed replacement center.
                                    '------------------------------------

                                    invalidCases.Add(
                                        ("Changed center",
                                         New IPathSegment() {
                                             firstArc,
                                             New ArcSegment2D(
                                                 New PointD(
                                                     center.X + 0.01R,
                                                     center.Y),
                                                 radius,
                                                 splitAngle,
                                                 startAngle,
                                                 reversed)
                                         }))

                                    '------------------------------------
                                    ' Changed replacement direction.
                                    '------------------------------------

                                    invalidCases.Add(
                                        ("Changed direction",
                                         New IPathSegment() {
                                             firstArc,
                                             New ArcSegment2D(
                                                 center,
                                                 radius,
                                                 splitAngle,
                                                 startAngle,
                                                 Not reversed)
                                         }))

                                    '------------------------------------
                                    ' Incomplete circumference.
                                    '------------------------------------

                                    invalidCases.Add(
                                        ("Incomplete circumference",
                                         New IPathSegment() {
                                             firstArc,
                                             New ArcSegment2D(
                                                 center,
                                                 radius,
                                                 splitAngle,
                                                 endAngle -
                                                 direction * 0.01R,
                                                 reversed)
                                         }))

                                    '------------------------------------
                                    ' Disconnected replacements.
                                    '------------------------------------

                                    invalidCases.Add(
                                        ("Disconnected replacements",
                                         New IPathSegment() {
                                             firstArc,
                                             New ArcSegment2D(
                                                 center,
                                                 radius,
                                                 splitAngle +
                                                 direction * 0.01R,
                                                 startAngle,
                                                 reversed)
                                         }))

                            End Select

                            '============================================
                            ' Common invalid replacement collections.
                            '============================================

                            invalidCases.Add(
                                ("Missing collection",
                                 Nothing))

                            invalidCases.Add(
                                ("Empty collection",
                                 New IPathSegment() {}))

                            invalidCases.Add(
                                ("Single replacement",
                                 New IPathSegment() {
                                     validSegments(0)
                                 }))

                            invalidCases.Add(
                                ("Missing replacement",
                                 New IPathSegment() {
                                     validSegments(0),
                                     Nothing
                                 }))

                            invalidCases.Add(
                                ("Duplicate replacement",
                                 New IPathSegment() {
                                     validSegments(0),
                                     validSegments(0)
                                 }))

                            invalidCases.Add(
                                ("Original segment reused",
                                 New IPathSegment() {
                                     originalSegment,
                                     validSegments(1)
                                 }))

                            invalidCases.Add(
                                ("Reversed replacement order",
                                 New IPathSegment() {
                                     validSegments(1),
                                     validSegments(0)
                                 }))

                            '============================================
                            ' Capture original entity state.
                            '============================================

                            Dim originalID As Integer =
                                original.ID

                            Dim originalAssociation =
                                original.Association

                            Dim originalSelected As Boolean =
                                original.IsSelected

                            Dim originalHovered As Boolean =
                                original.IsHovered

                            Dim originalStart As GeoPoint = Nothing
                            Dim originalEnd As GeoPoint = Nothing
                            Dim originalCenter As GeoPoint = Nothing

                            Dim originalLength As Double = 0.0R
                            Dim originalRadius As Double = 0.0R
                            Dim originalStartAngle As Double = 0.0R
                            Dim originalEndAngle As Double = 0.0R
                            Dim originalClockwise As Boolean = False

                            Select Case geometryType

                                Case "Line"

                                    Dim line As GeoLine =
                                        DirectCast(original, GeoLine)

                                    originalStart = line.StartPoint
                                    originalEnd = line.EndPoint
                                    originalLength = line.Length

                                Case "Arc"

                                    Dim arc As GeoArc =
                                        DirectCast(original, GeoArc)

                                    originalStart = arc.StartPoint
                                    originalEnd = arc.EndPoint
                                    originalCenter = arc.Center
                                    originalRadius = arc.Radius
                                    originalStartAngle = arc.StartAngle
                                    originalEndAngle = arc.EndAngle
                                    originalClockwise = arc.IsClockwise

                                Case "Circle"

                                    Dim circle As GeoCircle =
                                        DirectCast(original, GeoCircle)

                                    originalCenter = circle.Center
                                    originalRadius = circle.Radius
                                    originalClockwise = circle.IsClockwise

                            End Select

                            '============================================
                            ' Capture original point state.
                            '============================================

                            Dim originalPoints As New List(Of GeoPoint)

                            If originalStart IsNot Nothing Then
                                originalPoints.Add(originalStart)
                            End If

                            If originalEnd IsNot Nothing Then
                                originalPoints.Add(originalEnd)
                            End If

                            If originalCenter IsNot Nothing Then
                                originalPoints.Add(originalCenter)
                            End If

                            Dim originalPointIDs As Integer() =
                                originalPoints.Select(
                                    Function(p) p.ID).ToArray()

                            Dim originalPointX As Double() =
                                originalPoints.Select(
                                    Function(p) p.X).ToArray()

                            Dim originalPointY As Double() =
                                originalPoints.Select(
                                    Function(p) p.Y).ToArray()

                            Dim originalPointAssociations =
                                originalPoints.Select(
                                    Function(p) p.Association).ToArray()

                            Dim originalPointSelection As Boolean() =
                                originalPoints.Select(
                                    Function(p) p.IsSelected).ToArray()

                            Dim originalPointHover As Boolean() =
                                originalPoints.Select(
                                    Function(p) p.IsHovered).ToArray()

                            '============================================
                            ' Reject and recover repeatedly.
                            '============================================

                            For Each invalidCase In invalidCases

                                Dim casePrefix As String =
                                    prefix &
                                    invalidCase.Description &
                                    " | "

                                '----------------------------------------
                                ' Reject invalid replacement geometry.
                                '----------------------------------------

                                Dim rejectedGeometry As List(Of GeoEntity) =
                                    PrepareSplitPartGeometry(
                                        original,
                                        invalidCase.Segments)

                                check(
                                    casePrefix & "Invalid replacement rejected",
                                    rejectedGeometry Is Nothing)

                                '----------------------------------------
                                ' Verify original entity integrity.
                                '----------------------------------------
                                check(
                                    casePrefix & "Original entity ID preserved",
                                    original.ID = originalID)

                                check(
                                    casePrefix & "Original association preserved",
                                    Object.ReferenceEquals(
                                        original.Association,
                                        originalAssociation))

                                check(
                                    casePrefix & "Original selection preserved",
                                    original.IsSelected = originalSelected)

                                check(
                                    casePrefix & "Original hover preserved",
                                    original.IsHovered = originalHovered)

                                check(
                                    casePrefix & "Original geometry type preserved",
                                    (geometryType = "Line" AndAlso
                                     TypeOf original Is GeoLine) OrElse
                                    (geometryType = "Arc" AndAlso
                                     TypeOf original Is GeoArc) OrElse
                                    (geometryType = "Circle" AndAlso
                                     TypeOf original Is GeoCircle))

                                Select Case geometryType

                                    Case "Line"

                                        Dim line As GeoLine =
                                            DirectCast(original, GeoLine)

                                        check(
                                            casePrefix & "Original start reference preserved",
                                            Object.ReferenceEquals(
                                                line.StartPoint,
                                                originalStart))

                                        check(
                                            casePrefix & "Original end reference preserved",
                                            Object.ReferenceEquals(
                                                line.EndPoint,
                                                originalEnd))

                                        check(
                                            casePrefix & "Original length preserved",
                                            line.Length = originalLength)

                                    Case "Arc"

                                        Dim arc As GeoArc =
                                            DirectCast(original, GeoArc)

                                        check(
                                            casePrefix & "Original start reference preserved",
                                            Object.ReferenceEquals(
                                                arc.StartPoint,
                                                originalStart))

                                        check(
                                            casePrefix & "Original end reference preserved",
                                            Object.ReferenceEquals(
                                                arc.EndPoint,
                                                originalEnd))

                                        check(
                                            casePrefix & "Original center reference preserved",
                                            Object.ReferenceEquals(
                                                arc.Center,
                                                originalCenter))

                                        check(
                                            casePrefix & "Original radius preserved",
                                            arc.Radius = originalRadius)

                                        check(
                                            casePrefix & "Original start angle preserved",
                                            arc.StartAngle = originalStartAngle)

                                        check(
                                            casePrefix & "Original end angle preserved",
                                            arc.EndAngle = originalEndAngle)

                                        check(
                                            casePrefix & "Original direction preserved",
                                            arc.IsClockwise = originalClockwise)

                                    Case "Circle"

                                        Dim circle As GeoCircle =
                                            DirectCast(original, GeoCircle)

                                        check(
                                            casePrefix & "Original center reference preserved",
                                            Object.ReferenceEquals(
                                                circle.Center,
                                                originalCenter))

                                        check(
                                            casePrefix & "Original radius preserved",
                                            circle.Radius = originalRadius)

                                        check(
                                            casePrefix & "Original direction preserved",
                                            circle.IsClockwise = originalClockwise)

                                End Select

                                '----------------------------------------
                                ' Verify original point integrity.
                                '----------------------------------------

                                For i As Integer = 0 To originalPoints.Count - 1

                                    Dim point As GeoPoint =
                                        originalPoints(i)

                                    Dim pointPrefix As String =
                                        casePrefix & $"Point {i + 1} | "

                                    check(
                                        pointPrefix & "ID preserved",
                                        point.ID = originalPointIDs(i))

                                    check(
                                        pointPrefix & "X coordinate preserved",
                                        point.X = originalPointX(i))

                                    check(
                                        pointPrefix & "Y coordinate preserved",
                                        point.Y = originalPointY(i))

                                    check(
                                        pointPrefix & "Association preserved",
                                        Object.ReferenceEquals(
                                            point.Association,
                                            originalPointAssociations(i)))

                                    check(
                                        pointPrefix & "Selection preserved",
                                        point.IsSelected =
                                        originalPointSelection(i))

                                    check(
                                        pointPrefix & "Hover preserved",
                                        point.IsHovered =
                                        originalPointHover(i))

                                Next
                                '----------------------------------------
                                ' Recover with valid replacement geometry.
                                '----------------------------------------
                                Dim recoveredGeometry As List(Of GeoEntity) =
                                    PrepareSplitPartGeometry(
                                        original,
                                        validSegments)

                                Dim recoverySucceeded As Boolean =
                                    recoveredGeometry IsNot Nothing AndAlso
                                    recoveredGeometry.Count = 2 AndAlso
                                    recoveredGeometry(0) IsNot Nothing AndAlso
                                    recoveredGeometry(1) IsNot Nothing

                                check(
                                    casePrefix & "Valid recovery succeeds",
                                    recoverySucceeded)

                                check(
                                    casePrefix & "Original ID retained by first replacement",
                                    recoverySucceeded AndAlso
                                    recoveredGeometry(0).ID = originalID)

                                check(
                                    casePrefix & "Replacement IDs are unique",
                                    recoverySucceeded AndAlso
                                    recoveredGeometry(0).ID <>
                                    recoveredGeometry(1).ID)

                                check(
                                    casePrefix & "Recovery creates replacement objects",
                                    recoverySucceeded AndAlso
                                    recoveredGeometry.All(
                                        Function(e) Not Object.ReferenceEquals(
                                            e, original)))

                                check(
                                    casePrefix & "Replacement objects are distinct",
                                    recoverySucceeded AndAlso
                                    Not Object.ReferenceEquals(
                                        recoveredGeometry(0),
                                        recoveredGeometry(1)))

                                check(
                                    casePrefix & "Replacement geometry types correct",
                                    recoverySucceeded AndAlso
                                    recoveredGeometry.All(
                                        Function(e)
                                            If geometryType = "Line" Then
                                                Return TypeOf e Is GeoLine
                                            End If

                                            Return TypeOf e Is GeoArc
                                        End Function))

                                '----------------------------------------
                                ' Verify replacement associations and state.
                                '----------------------------------------

                                check(
                                    casePrefix & "Replacement associations preserved",
                                    recoverySucceeded AndAlso
                                    recoveredGeometry.All(
                                        Function(e) Object.ReferenceEquals(
                                            e.Association,
                                            originalAssociation)))

                                check(
                                    casePrefix & "Replacement entities unselected",
                                    recoverySucceeded AndAlso
                                    recoveredGeometry.All(
                                        Function(e) Not e.IsSelected))

                                check(
                                    casePrefix & "Replacement entities not hovered",
                                    recoverySucceeded AndAlso
                                    recoveredGeometry.All(
                                        Function(e) Not e.IsHovered))

                                '========================================
                                ' Verify recovered geometry.
                                '========================================

                                Select Case geometryType

                                    Case "Line"

                                        Dim lineRecoveryValid As Boolean =
                                            recoverySucceeded AndAlso
                                            TypeOf recoveredGeometry(0) Is GeoLine AndAlso
                                            TypeOf recoveredGeometry(1) Is GeoLine

                                        Dim firstLine As GeoLine = Nothing
                                        Dim secondLine As GeoLine = Nothing

                                        If lineRecoveryValid Then

                                            firstLine =
                                                DirectCast(
                                                    recoveredGeometry(0),
                                                    GeoLine)

                                            secondLine =
                                                DirectCast(
                                                    recoveredGeometry(1),
                                                    GeoLine)

                                        End If

                                        check(
                                            casePrefix & "Recovery preserves original start reference",
                                            lineRecoveryValid AndAlso
                                            Object.ReferenceEquals(
                                                firstLine.StartPoint,
                                                originalStart))

                                        check(
                                            casePrefix & "Recovery preserves original end reference",
                                            lineRecoveryValid AndAlso
                                            Object.ReferenceEquals(
                                                secondLine.EndPoint,
                                                originalEnd))

                                        check(
                                            casePrefix & "Recovery shares junction reference",
                                            lineRecoveryValid AndAlso
                                            firstLine.EndPoint IsNot Nothing AndAlso
                                            Object.ReferenceEquals(
                                                firstLine.EndPoint,
                                                secondLine.StartPoint))

                                        check(
                                            casePrefix & "Recovery creates new junction point",
                                            lineRecoveryValid AndAlso
                                            firstLine.EndPoint IsNot Nothing AndAlso
                                            Not Object.ReferenceEquals(
                                                firstLine.EndPoint,
                                                originalStart) AndAlso
                                            Not Object.ReferenceEquals(
                                                firstLine.EndPoint,
                                                originalEnd))

                                        check(
                                            casePrefix & "Recovery junction coordinates correct",
                                            lineRecoveryValid AndAlso
                                            firstLine.EndPoint IsNot Nothing AndAlso
                                            Math.Abs(
                                                firstLine.EndPoint.X -
                                                validSegments(0).EndPointD.X) <= tolerance AndAlso
                                            Math.Abs(
                                                firstLine.EndPoint.Y -
                                                validSegments(0).EndPointD.Y) <= tolerance)

                                        check(
                                            casePrefix & "Recovery junction association preserved",
                                            lineRecoveryValid AndAlso
                                            firstLine.EndPoint IsNot Nothing AndAlso
                                            Object.ReferenceEquals(
                                                firstLine.EndPoint.Association,
                                                originalAssociation))

                                        check(
                                            casePrefix & "Recovery first line length correct",
                                            lineRecoveryValid AndAlso
                                            Math.Abs(
                                                firstLine.Length -
                                                validSegments(0).Length) <= tolerance)

                                        check(
                                            casePrefix & "Recovery second line length correct",
                                            lineRecoveryValid AndAlso
                                            Math.Abs(
                                                secondLine.Length -
                                                validSegments(1).Length) <= tolerance)

                                        check(
                                            casePrefix & "Recovery combined line length preserved",
                                            lineRecoveryValid AndAlso
                                            Math.Abs(
                                                firstLine.Length +
                                                secondLine.Length -
                                                originalLength) <= tolerance)

                                        check(
                                            casePrefix & "Recovery line directions preserved",
                                            lineRecoveryValid AndAlso
                                            Math.Abs(
                                                firstLine.Angle -
                                                DirectCast(original, GeoLine).Angle) <= tolerance AndAlso
                                            Math.Abs(
                                                secondLine.Angle -
                                                DirectCast(original, GeoLine).Angle) <= tolerance)

                                    Case "Arc"

                                        Dim arcRecoveryValid As Boolean =
                                            recoverySucceeded AndAlso
                                            TypeOf recoveredGeometry(0) Is GeoArc AndAlso
                                            TypeOf recoveredGeometry(1) Is GeoArc

                                        Dim firstArc As GeoArc = Nothing
                                        Dim secondArc As GeoArc = Nothing

                                        If arcRecoveryValid Then

                                            firstArc =
                                                DirectCast(
                                                    recoveredGeometry(0),
                                                    GeoArc)

                                            secondArc =
                                                DirectCast(
                                                    recoveredGeometry(1),
                                                    GeoArc)

                                        End If

                                        Dim expectedFirst As ArcSegment2D =
                                            DirectCast(
                                                validSegments(0),
                                                ArcSegment2D)

                                        Dim expectedSecond As ArcSegment2D =
                                            DirectCast(
                                                validSegments(1),
                                                ArcSegment2D)

                                        check(
                                            casePrefix & "Recovery preserves original start reference",
                                            arcRecoveryValid AndAlso
                                            Object.ReferenceEquals(
                                                firstArc.StartPoint,
                                                originalStart))

                                        check(
                                            casePrefix & "Recovery preserves original end reference",
                                            arcRecoveryValid AndAlso
                                            Object.ReferenceEquals(
                                                secondArc.EndPoint,
                                                originalEnd))

                                        check(
                                            casePrefix & "Recovery preserves center references",
                                            arcRecoveryValid AndAlso
                                            Object.ReferenceEquals(
                                                firstArc.Center,
                                                originalCenter) AndAlso
                                            Object.ReferenceEquals(
                                                secondArc.Center,
                                                originalCenter))

                                        check(
                                            casePrefix & "Recovery shares junction reference",
                                            arcRecoveryValid AndAlso
                                            firstArc.EndPoint IsNot Nothing AndAlso
                                            Object.ReferenceEquals(
                                                firstArc.EndPoint,
                                                secondArc.StartPoint))

                                        check(
                                            casePrefix & "Recovery creates new junction point",
                                            arcRecoveryValid AndAlso
                                            firstArc.EndPoint IsNot Nothing AndAlso
                                            Not Object.ReferenceEquals(
                                                firstArc.EndPoint,
                                                originalStart) AndAlso
                                            Not Object.ReferenceEquals(
                                                firstArc.EndPoint,
                                                originalEnd) AndAlso
                                            Not Object.ReferenceEquals(
                                                firstArc.EndPoint,
                                                originalCenter))

                                        check(
                                            casePrefix & "Recovery junction coordinates correct",
                                            arcRecoveryValid AndAlso
                                            firstArc.EndPoint IsNot Nothing AndAlso
                                            Math.Abs(
                                                firstArc.EndPoint.X -
                                                expectedFirst.EndPointD.X) <= tolerance AndAlso
                                            Math.Abs(
                                                firstArc.EndPoint.Y -
                                                expectedFirst.EndPointD.Y) <= tolerance)

                                        check(
                                            casePrefix & "Recovery junction association preserved",
                                            arcRecoveryValid AndAlso
                                            firstArc.EndPoint IsNot Nothing AndAlso
                                            Object.ReferenceEquals(
                                                firstArc.EndPoint.Association,
                                                originalAssociation))

                                        check(
                                            casePrefix & "Recovery radii preserved",
                                            arcRecoveryValid AndAlso
                                            firstArc.Radius = originalRadius AndAlso
                                            secondArc.Radius = originalRadius)

                                        check(
                                            casePrefix & "Recovery directions preserved",
                                            arcRecoveryValid AndAlso
                                            firstArc.IsClockwise = originalClockwise AndAlso
                                            secondArc.IsClockwise = originalClockwise)

                                        check(
                                            casePrefix & "Recovery first arc angles correct",
                                            arcRecoveryValid AndAlso
                                            Math.Abs(
                                                firstArc.StartAngle -
                                                expectedFirst.StartAngle *
                                                radiansToDegrees) <= tolerance AndAlso
                                            Math.Abs(
                                                firstArc.EndAngle -
                                                expectedFirst.EndAngle *
                                                radiansToDegrees) <= tolerance)

                                        check(
                                            casePrefix & "Recovery second arc angles correct",
                                            arcRecoveryValid AndAlso
                                            Math.Abs(
                                                secondArc.StartAngle -
                                                expectedSecond.StartAngle *
                                                radiansToDegrees) <= tolerance AndAlso
                                            Math.Abs(
                                                secondArc.EndAngle -
                                                expectedSecond.EndAngle *
                                                radiansToDegrees) <= tolerance)

                                        check(
                                            casePrefix & "Recovery first arc length correct",
                                            arcRecoveryValid AndAlso
                                            Math.Abs(
                                                firstArc.ArcLength -
                                                expectedFirst.Length) <= tolerance)

                                        check(
                                            casePrefix & "Recovery second arc length correct",
                                            arcRecoveryValid AndAlso
                                            Math.Abs(
                                                secondArc.ArcLength -
                                                expectedSecond.Length) <= tolerance)

                                        check(
                                            casePrefix & "Recovery combined arc length preserved",
                                            arcRecoveryValid AndAlso
                                            Math.Abs(
                                                firstArc.ArcLength +
                                                secondArc.ArcLength -
                                                originalSegment.Length) <= tolerance)

                                    Case "Circle"

                                        Dim circleRecoveryValid As Boolean =
                                            recoverySucceeded AndAlso
                                            TypeOf recoveredGeometry(0) Is GeoArc AndAlso
                                            TypeOf recoveredGeometry(1) Is GeoArc

                                        Dim firstArc As GeoArc = Nothing
                                        Dim secondArc As GeoArc = Nothing

                                        If circleRecoveryValid Then

                                            firstArc =
                                                DirectCast(
                                                    recoveredGeometry(0),
                                                    GeoArc)

                                            secondArc =
                                                DirectCast(
                                                    recoveredGeometry(1),
                                                    GeoArc)

                                        End If

                                        Dim expectedFirst As ArcSegment2D =
                                            DirectCast(
                                                validSegments(0),
                                                ArcSegment2D)

                                        Dim expectedSecond As ArcSegment2D =
                                            DirectCast(
                                                validSegments(1),
                                                ArcSegment2D)

                                        check(
                                            casePrefix & "Recovery preserves center references",
                                            circleRecoveryValid AndAlso
                                            Object.ReferenceEquals(
                                                firstArc.Center,
                                                originalCenter) AndAlso
                                            Object.ReferenceEquals(
                                                secondArc.Center,
                                                originalCenter))

                                        check(
                                            casePrefix & "Recovery shares internal junction",
                                            circleRecoveryValid AndAlso
                                            firstArc.EndPoint IsNot Nothing AndAlso
                                            Object.ReferenceEquals(
                                                firstArc.EndPoint,
                                                secondArc.StartPoint))

                                        check(
                                            casePrefix & "Recovery shares closing junction",
                                            circleRecoveryValid AndAlso
                                            firstArc.StartPoint IsNot Nothing AndAlso
                                            Object.ReferenceEquals(
                                                secondArc.EndPoint,
                                                firstArc.StartPoint))

                                        check(
                                            casePrefix & "Recovery junction objects distinct",
                                            circleRecoveryValid AndAlso
                                            firstArc.StartPoint IsNot Nothing AndAlso
                                            firstArc.EndPoint IsNot Nothing AndAlso
                                            Not Object.ReferenceEquals(
                                                firstArc.StartPoint,
                                                firstArc.EndPoint))

                                        check(
                                            casePrefix & "Recovery junction IDs unique",
                                            circleRecoveryValid AndAlso
                                            firstArc.StartPoint IsNot Nothing AndAlso
                                            firstArc.EndPoint IsNot Nothing AndAlso
                                            firstArc.StartPoint.ID <>
                                            firstArc.EndPoint.ID)

                                        check(
                                            casePrefix & "Recovery junctions distinct from center",
                                            circleRecoveryValid AndAlso
                                            firstArc.StartPoint IsNot Nothing AndAlso
                                            firstArc.EndPoint IsNot Nothing AndAlso
                                            Not Object.ReferenceEquals(
                                                firstArc.StartPoint,
                                                originalCenter) AndAlso
                                            Not Object.ReferenceEquals(
                                                firstArc.EndPoint,
                                                originalCenter))

                                        check(
                                            casePrefix & "Recovery first junction coordinates correct",
                                            circleRecoveryValid AndAlso
                                            firstArc.StartPoint IsNot Nothing AndAlso
                                            Math.Abs(
                                                firstArc.StartPoint.X -
                                                expectedFirst.StartPointD.X) <= tolerance AndAlso
                                            Math.Abs(
                                                firstArc.StartPoint.Y -
                                                expectedFirst.StartPointD.Y) <= tolerance)

                                        check(
                                            casePrefix & "Recovery second junction coordinates correct",
                                            circleRecoveryValid AndAlso
                                            firstArc.EndPoint IsNot Nothing AndAlso
                                            Math.Abs(
                                                firstArc.EndPoint.X -
                                                expectedFirst.EndPointD.X) <= tolerance AndAlso
                                            Math.Abs(
                                                firstArc.EndPoint.Y -
                                                expectedFirst.EndPointD.Y) <= tolerance)

                                        check(
                                            casePrefix & "Recovery junction associations preserved",
                                            circleRecoveryValid AndAlso
                                            firstArc.StartPoint IsNot Nothing AndAlso
                                            firstArc.EndPoint IsNot Nothing AndAlso
                                            Object.ReferenceEquals(
                                                firstArc.StartPoint.Association,
                                                originalAssociation) AndAlso
                                            Object.ReferenceEquals(
                                                firstArc.EndPoint.Association,
                                                originalAssociation))

                                        check(
                                            casePrefix & "Recovery radii preserved",
                                            circleRecoveryValid AndAlso
                                            firstArc.Radius = originalRadius AndAlso
                                            secondArc.Radius = originalRadius)

                                        check(
                                            casePrefix & "Recovery directions preserved",
                                            circleRecoveryValid AndAlso
                                            firstArc.IsClockwise = originalClockwise AndAlso
                                            secondArc.IsClockwise = originalClockwise)

                                        check(
                                            casePrefix & "Recovery first arc angles correct",
                                            circleRecoveryValid AndAlso
                                            Math.Abs(
                                                firstArc.StartAngle -
                                                expectedFirst.StartAngle *
                                                radiansToDegrees) <= tolerance AndAlso
                                            Math.Abs(
                                                firstArc.EndAngle -
                                                expectedFirst.EndAngle *
                                                radiansToDegrees) <= tolerance)

                                        check(
                                            casePrefix & "Recovery second arc angles correct",
                                            circleRecoveryValid AndAlso
                                            Math.Abs(
                                                secondArc.StartAngle -
                                                expectedSecond.StartAngle *
                                                radiansToDegrees) <= tolerance AndAlso
                                            Math.Abs(
                                                secondArc.EndAngle -
                                                expectedSecond.EndAngle *
                                                radiansToDegrees) <= tolerance)

                                        check(
                                            casePrefix & "Recovery first arc length correct",
                                            circleRecoveryValid AndAlso
                                            Math.Abs(
                                                firstArc.ArcLength -
                                                expectedFirst.Length) <= tolerance)

                                        check(
                                            casePrefix & "Recovery second arc length correct",
                                            circleRecoveryValid AndAlso
                                            Math.Abs(
                                                secondArc.ArcLength -
                                                expectedSecond.Length) <= tolerance)

                                        check(
                                            casePrefix & "Recovery circumference preserved",
                                            circleRecoveryValid AndAlso
                                            Math.Abs(
                                                firstArc.ArcLength +
                                                secondArc.ArcLength -
                                                2.0R * Math.PI *
                                                originalRadius) <= tolerance)
                                End Select

                                '----------------------------------------
                                ' Verify source after successful recovery.
                                '----------------------------------------
                                check(
                                    casePrefix & "Recovery preserves original ID",
                                    original.ID = originalID)

                                check(
                                    casePrefix & "Recovery preserves original association",
                                    Object.ReferenceEquals(
                                        original.Association,
                                        originalAssociation))

                                check(
                                    casePrefix & "Recovery preserves original selection",
                                    original.IsSelected = originalSelected)

                                check(
                                    casePrefix & "Recovery preserves original hover",
                                    original.IsHovered = originalHovered)

                                Select Case geometryType

                                    Case "Line"

                                        Dim line As GeoLine =
                                            DirectCast(original, GeoLine)

                                        check(
                                            casePrefix & "Recovery preserves source line references",
                                            Object.ReferenceEquals(
                                                line.StartPoint,
                                                originalStart) AndAlso
                                            Object.ReferenceEquals(
                                                line.EndPoint,
                                                originalEnd))

                                        check(
                                            casePrefix & "Recovery preserves source line length",
                                            line.Length = originalLength)

                                    Case "Arc"

                                        Dim arc As GeoArc =
                                            DirectCast(original, GeoArc)

                                        check(
                                            casePrefix & "Recovery preserves source arc references",
                                            Object.ReferenceEquals(
                                                arc.StartPoint,
                                                originalStart) AndAlso
                                            Object.ReferenceEquals(
                                                arc.EndPoint,
                                                originalEnd) AndAlso
                                            Object.ReferenceEquals(
                                                arc.Center,
                                                originalCenter))

                                        check(
                                            casePrefix & "Recovery preserves source arc radius",
                                            arc.Radius = originalRadius)

                                        check(
                                            casePrefix & "Recovery preserves source arc angles",
                                            arc.StartAngle = originalStartAngle AndAlso
                                            arc.EndAngle = originalEndAngle)

                                        check(
                                            casePrefix & "Recovery preserves source arc direction",
                                            arc.IsClockwise = originalClockwise)

                                    Case "Circle"

                                        Dim circle As GeoCircle =
                                            DirectCast(original, GeoCircle)

                                        check(
                                            casePrefix & "Recovery preserves source circle center",
                                            Object.ReferenceEquals(
                                                circle.Center,
                                                originalCenter))

                                        check(
                                            casePrefix & "Recovery preserves source circle radius",
                                            circle.Radius = originalRadius)

                                        check(
                                            casePrefix & "Recovery preserves source circle direction",
                                            circle.IsClockwise = originalClockwise)

                                End Select

                                '----------------------------------------
                                ' Verify source point state after recovery.
                                '----------------------------------------

                                For i As Integer = 0 To originalPoints.Count - 1

                                    Dim point As GeoPoint =
                                        originalPoints(i)

                                    Dim pointPrefix As String =
                                        casePrefix & $"Point {i + 1} | "

                                    check(
                                        pointPrefix & "Recovery preserves source point ID",
                                        point.ID = originalPointIDs(i))

                                    check(
                                        pointPrefix & "Recovery preserves source point X",
                                        point.X = originalPointX(i))

                                    check(
                                        pointPrefix & "Recovery preserves source point Y",
                                        point.Y = originalPointY(i))

                                    check(
                                        pointPrefix & "Recovery preserves source point association",
                                        Object.ReferenceEquals(
                                            point.Association,
                                            originalPointAssociations(i)))

                                    check(
                                        pointPrefix & "Recovery preserves source point selection",
                                        point.IsSelected =
                                        originalPointSelection(i))

                                    check(
                                        pointPrefix & "Recovery preserves source point hover",
                                        point.IsHovered =
                                        originalPointHover(i))

                                Next
                            Next

                        Next
                    Next
                Next
            Next
        Next

        Debug.WriteLine("------------------------------------")
        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("====================================")

    End Sub


    Private Function IsSplitReplacementGeometryValid(
    original As IPathSegment,
    splitSegments As IReadOnlyList(Of IPathSegment)) As Boolean

        Const tolerance As Double = 0.000000000001R

        '--------------------------------------------
        ' Validate required inputs.
        '--------------------------------------------

        If original Is Nothing OrElse
        splitSegments Is Nothing OrElse
        splitSegments.Count < 2 Then

            Return False

        End If

        '--------------------------------------------
        ' Validate original geometry type.
        '--------------------------------------------

        Dim isLine As Boolean =
        TypeOf original Is LineSegment2D

        Dim isArc As Boolean =
        TypeOf original Is ArcSegment2D

        If Not isLine AndAlso Not isArc Then
            Return False
        End If

        '--------------------------------------------
        ' Validate original geometry.
        '--------------------------------------------

        If Not IsValidMovePoint(original.StartPointD) OrElse
        Not IsValidMovePoint(original.EndPointD) OrElse
        Not IsValidMoveNumber(original.Length) OrElse
        original.Length <= tolerance Then

            Return False

        End If

        '--------------------------------------------
        ' Validate replacement geometry.
        '--------------------------------------------

        For Each replacement As IPathSegment In splitSegments

            If replacement Is Nothing Then
                Return False
            End If

            If Object.ReferenceEquals(original, replacement) Then
                Return False
            End If

            If isLine AndAlso
            Not TypeOf replacement Is LineSegment2D Then

                Return False

            End If

            If isArc AndAlso
            Not TypeOf replacement Is ArcSegment2D Then

                Return False

            End If

            If Not IsValidMovePoint(replacement.StartPointD) OrElse
            Not IsValidMovePoint(replacement.EndPointD) OrElse
            Not IsValidMoveNumber(replacement.Length) OrElse
            replacement.Length <= tolerance Then

                Return False

            End If

            ' Reject collapsed replacement endpoints.
            ' A Split result must never be a complete circle.

            If replacement.StartPointD.X =
            replacement.EndPointD.X AndAlso
            replacement.StartPointD.Y =
            replacement.EndPointD.Y Then

                Return False

            End If

        Next

        '--------------------------------------------
        ' Reject duplicate replacement references.
        '--------------------------------------------

        For i As Integer = 0 To splitSegments.Count - 2

            For j As Integer = i + 1 To splitSegments.Count - 1

                If Object.ReferenceEquals(
                splitSegments(i),
                splitSegments(j)) Then

                    Return False

                End If

            Next

        Next

        '--------------------------------------------
        ' Validate geometric equivalence.
        '--------------------------------------------

        If isLine Then

            Return IsSplitLineReplacementValid(
            DirectCast(original, LineSegment2D),
            splitSegments)

        End If

        If isArc Then

            Return IsSplitArcReplacementValid(
            DirectCast(original, ArcSegment2D),
            splitSegments)

        End If

        Return False

    End Function

    Private Function IsSplitLineReplacementValid(
    original As LineSegment2D,
    splitSegments As IReadOnlyList(Of IPathSegment)) As Boolean

        Const tolerance As Double = 0.000000000001R

        Const machineEpsilon As Double =
        0.00000000000000022204460492503131R

        Dim originalStart As PointD =
        original.StartPointD

        Dim originalEnd As PointD =
        original.EndPointD

        Dim originalLength As Double =
        original.Length

        Dim ux As Double =
        (originalEnd.X - originalStart.X) / originalLength

        Dim uy As Double =
        (originalEnd.Y - originalStart.Y) / originalLength

        '--------------------------------------------
        ' Preserve original external endpoints.
        '--------------------------------------------

        Dim firstReplacement As IPathSegment =
        splitSegments(0)

        Dim lastReplacement As IPathSegment =
        splitSegments(splitSegments.Count - 1)

        If firstReplacement.StartPointD.X <> originalStart.X OrElse
        firstReplacement.StartPointD.Y <> originalStart.Y Then

            Return False

        End If

        If lastReplacement.EndPointD.X <> originalEnd.X OrElse
        lastReplacement.EndPointD.Y <> originalEnd.Y Then

            Return False

        End If

        '--------------------------------------------
        ' Validate each replacement Line.
        '--------------------------------------------

        Dim previousEnd As PointD = originalStart

        Dim previousParameter As Double = 0.0R

        Dim combinedLength As Double = 0.0R

        For i As Integer = 0 To splitSegments.Count - 1

            Dim replacement As LineSegment2D =
            DirectCast(splitSegments(i), LineSegment2D)

            Dim segmentStart As PointD =
            replacement.StartPointD

            Dim segmentEnd As PointD =
            replacement.EndPointD

            Dim segmentLength As Double =
            replacement.Length

            '----------------------------------------
            ' Require exact internal continuity.
            '----------------------------------------

            If segmentStart.X <> previousEnd.X OrElse
            segmentStart.Y <> previousEnd.Y Then

                Return False

            End If

            '----------------------------------------
            ' Preserve original direction and angle.
            '----------------------------------------

            Dim segmentUX As Double =
            (segmentEnd.X - segmentStart.X) / segmentLength

            Dim segmentUY As Double =
            (segmentEnd.Y - segmentStart.Y) / segmentLength

            Dim dotProduct As Double =
            ux * segmentUX + uy * segmentUY

            Dim crossProduct As Double =
            ux * segmentUY - uy * segmentUX

            If Not IsValidMoveNumber(dotProduct) OrElse
            Not IsValidMoveNumber(crossProduct) OrElse
            dotProduct <= 0.0R Then

                Return False

            End If

            '----------------------------------------
            ' Account for Double coordinate precision.
            '----------------------------------------

            Dim coordinateScaleX As Double =
            Math.Max(
                Math.Abs(segmentStart.X),
                Math.Abs(segmentEnd.X))

            Dim coordinateScaleY As Double =
            Math.Max(
                Math.Abs(segmentStart.Y),
                Math.Abs(segmentEnd.Y))

            Dim coordinateErrorX As Double =
            coordinateScaleX * machineEpsilon

            Dim coordinateErrorY As Double =
            coordinateScaleY * machineEpsilon

            Dim perpendicularError As Double =
            Math.Abs(uy) * coordinateErrorX +
            Math.Abs(ux) * coordinateErrorY

            Dim angularTolerance As Double =
            tolerance + perpendicularError / segmentLength

            If Math.Abs(crossProduct) > angularTolerance Then
                Return False
            End If

            '----------------------------------------
            ' Validate forward progression along
            ' the original Line.
            '----------------------------------------

            Dim parameter As Double =
            Geometry2D.GetLineSplitParameter(
                originalStart.X,
                originalStart.Y,
                originalEnd.X,
                originalEnd.Y,
                segmentEnd.X,
                segmentEnd.Y)

            If Not IsValidMoveNumber(parameter) Then
                Return False
            End If

            If i < splitSegments.Count - 1 Then

                If parameter <= previousParameter OrElse
                parameter >= 1.0R Then

                    Return False

                End If

            Else

                If Math.Abs(parameter - 1.0R) > tolerance OrElse
                parameter <= previousParameter Then

                    Return False

                End If

            End If

            '----------------------------------------
            ' Verify endpoint collinearity relative
            ' to the original supporting Line.
            '----------------------------------------

            Dim relativeX As Double =
            segmentEnd.X - originalStart.X

            Dim relativeY As Double =
            segmentEnd.Y - originalStart.Y

            Dim perpendicularDistance As Double =
            Math.Abs(ux * relativeY - uy * relativeX)

            Dim endpointErrorX As Double =
            Math.Max(
                Math.Abs(originalStart.X),
                Math.Abs(segmentEnd.X)) * machineEpsilon

            Dim endpointErrorY As Double =
            Math.Max(
                Math.Abs(originalStart.Y),
                Math.Abs(segmentEnd.Y)) * machineEpsilon

            Dim collinearityTolerance As Double =
            tolerance * Math.Max(1.0R, originalLength) +
            Math.Abs(uy) * endpointErrorX +
            Math.Abs(ux) * endpointErrorY

            If Not IsValidMoveNumber(perpendicularDistance) OrElse
            perpendicularDistance > collinearityTolerance Then

                Return False

            End If

            combinedLength += segmentLength

            previousEnd = segmentEnd
            previousParameter = parameter

        Next

        '--------------------------------------------
        ' Verify combined replacement length.
        '--------------------------------------------

        If Not IsValidMoveNumber(combinedLength) Then
            Return False
        End If

        Dim lengthTolerance As Double =
        tolerance * Math.Max(1.0R, originalLength)

        If Math.Abs(combinedLength - originalLength) >
        lengthTolerance Then

            Return False

        End If

        Return True

    End Function

    Private Function IsSplitArcReplacementValid(
    original As ArcSegment2D,
    splitSegments As IReadOnlyList(Of IPathSegment)) As Boolean

        Const tolerance As Double = 0.000000000001R
        Const twoPi As Double = 2.0R * Math.PI

        '--------------------------------------------
        ' Validate original Arc properties.
        '--------------------------------------------

        If Not IsValidMovePoint(original.CenterD) OrElse
        Not IsValidMoveNumber(original.Radius) OrElse
        Not IsValidMoveNumber(original.StartAngle) OrElse
        Not IsValidMoveNumber(original.EndAngle) OrElse
        original.Radius <= 0.0R Then

            Return False

        End If

        Dim originalSweep As Double =
        Geometry2D.GetDirectedArcSweep(
            original.StartAngle,
            original.EndAngle,
            original.IsClockwise)

        If Not IsValidMoveNumber(originalSweep) OrElse
        originalSweep <= tolerance Then

            Return False

        End If

        Dim isCircle As Boolean =
        originalSweep >= twoPi - tolerance

        If isCircle Then

            If splitSegments.Count <> 2 OrElse
            original.Radius <= tolerance Then

                Return False

            End If

        End If

        Dim firstReplacement As ArcSegment2D =
        DirectCast(splitSegments(0), ArcSegment2D)

        Dim lastReplacement As ArcSegment2D =
        DirectCast(
            splitSegments(splitSegments.Count - 1),
            ArcSegment2D)

        '--------------------------------------------
        ' Preserve external geometry boundaries.
        '--------------------------------------------

        If isCircle Then

            ' Circle seam relocation is permitted,
            ' provided the replacement circle closes.
            '--------------------------------------------
            ' Enforce canonical Circle replacement order.
            '
            ' CCW angles progress from 0 toward 2 PI.
            ' CW angles progress from 0 toward -2 PI.
            '
            ' The first replacement must begin at the
            ' earliest split location in the original
            ' direction of travel.
            '--------------------------------------------

            Dim direction As Double =
        If(original.IsClockwise, -1.0R, 1.0R)

            Dim firstDirectedAngle As Double =
        firstReplacement.StartAngle * direction

            Dim secondDirectedAngle As Double =
        lastReplacement.StartAngle * direction

            If Not IsValidMoveNumber(firstDirectedAngle) OrElse
       Not IsValidMoveNumber(secondDirectedAngle) Then

                Return False

            End If

            If firstDirectedAngle < 0.0R OrElse
       firstDirectedAngle >= twoPi OrElse
       secondDirectedAngle <= firstDirectedAngle OrElse
       secondDirectedAngle >= twoPi Then

                Return False

            End If
            Dim closingAngleDifference As Double =
                lastReplacement.EndAngle -
                firstReplacement.StartAngle

            If Not IsValidMoveNumber(
                closingAngleDifference) Then

                Return False

            End If

            ' Equivalent angular representations
            ' must be accepted at the closing seam.

            Dim closingAngleError As Double =
                Math.Abs(
                    Math.IEEERemainder(
                        closingAngleDifference,
                        twoPi))

            If Not IsValidMoveNumber(closingAngleError) OrElse
                closingAngleError > tolerance Then

                Return False

            End If

        Else

            ' Partial Arcs must preserve the original
            ' start and end boundaries exactly.

            If firstReplacement.StartPointD.X <>
            original.StartPointD.X OrElse
            firstReplacement.StartPointD.Y <>
            original.StartPointD.Y Then

                Return False

            End If

            If lastReplacement.EndPointD.X <>
            original.EndPointD.X OrElse
            lastReplacement.EndPointD.Y <>
            original.EndPointD.Y Then

                Return False

            End If

            If firstReplacement.StartAngle <>
            original.StartAngle OrElse
            lastReplacement.EndAngle <>
            original.EndAngle Then

                Return False

            End If

        End If

        '--------------------------------------------
        ' Validate individual replacement Arcs.
        '--------------------------------------------

        Dim combinedSweep As Double = 0.0R
        Dim combinedLength As Double = 0.0R

        Dim previousArc As ArcSegment2D = Nothing

        For Each replacement As IPathSegment In splitSegments

            Dim replacementArc As ArcSegment2D =
            DirectCast(replacement, ArcSegment2D)

            '----------------------------------------
            ' Validate replacement Arc properties.
            '----------------------------------------

            If Not IsValidMovePoint(replacementArc.CenterD) OrElse
            Not IsValidMoveNumber(replacementArc.Radius) OrElse
            Not IsValidMoveNumber(replacementArc.StartAngle) OrElse
            Not IsValidMoveNumber(replacementArc.EndAngle) OrElse
            replacementArc.Radius <= 0.0R Then

                Return False

            End If

            '----------------------------------------
            ' Preserve original circular geometry.
            '----------------------------------------

            If replacementArc.CenterD.X <>
            original.CenterD.X OrElse
            replacementArc.CenterD.Y <>
            original.CenterD.Y OrElse
            replacementArc.Radius <>
            original.Radius OrElse
            replacementArc.IsClockwise <>
            original.IsClockwise Then

                Return False

            End If

            '----------------------------------------
            ' Validate directed replacement sweep.
            '----------------------------------------

            Dim replacementSweep As Double =
            Geometry2D.GetDirectedArcSweep(
                replacementArc.StartAngle,
                replacementArc.EndAngle,
                replacementArc.IsClockwise)

            If Not IsValidMoveNumber(replacementSweep) OrElse
            replacementSweep <= tolerance OrElse
            replacementSweep >= twoPi - tolerance Then

                Return False

            End If

            '----------------------------------------
            ' Preserve exact internal continuity.
            '----------------------------------------

            If previousArc IsNot Nothing Then

                If previousArc.EndPointD.X <>
                replacementArc.StartPointD.X OrElse
                previousArc.EndPointD.Y <>
                replacementArc.StartPointD.Y Then

                    Return False

                End If

                If previousArc.EndAngle <>
                replacementArc.StartAngle Then

                    Return False

                End If

            End If

            '----------------------------------------
            ' Accumulate replacement geometry.
            '----------------------------------------

            combinedSweep += replacementSweep
            combinedLength += replacementArc.Length

            If Not IsValidMoveNumber(combinedSweep) OrElse
            Not IsValidMoveNumber(combinedLength) Then

                Return False

            End If

            previousArc = replacementArc

        Next

        '--------------------------------------------
        ' Verify combined directed sweep.
        '--------------------------------------------

        Dim sweepTolerance As Double =
        tolerance * Math.Max(1.0R, originalSweep)

        If Math.Abs(combinedSweep - originalSweep) >
        sweepTolerance Then

            Return False

        End If

        '--------------------------------------------
        ' Verify combined Arc length.
        '--------------------------------------------

        Dim lengthTolerance As Double =
        tolerance * Math.Max(1.0R, original.Length)

        If Math.Abs(combinedLength - original.Length) >
        lengthTolerance Then

            Return False

        End If

        Return True

    End Function

    Private Function PrepareSplitManufacturingGeometry(
    original As ContourFeature,
    splitSegments As IReadOnlyList(Of IPathSegment),
    nextFeatureID As Integer
) As List(Of ContourFeature)

        If original Is Nothing OrElse
            original.Path Is Nothing OrElse
            original.Path.Segments Is Nothing OrElse
            splitSegments Is Nothing OrElse
            splitSegments.Count < 2 OrElse
            original.ID <= 0 OrElse
            nextFeatureID <= original.ID Then

            Return Nothing

        End If

        Dim originalSegments As List(Of IPathSegment) =
            original.Path.Segments.ToList()

        ' Independent replacement construction applies
        ' only to single-segment ManufacturingGeo.

        If originalSegments.Count <> 1 Then
            Return Nothing
        End If

        Dim originalSegment As IPathSegment =
            originalSegments(0)

        If originalSegment Is Nothing Then
            Return Nothing
        End If

        If Not IsFinite(originalSegment.Length) OrElse
            originalSegment.Length <= 0.0R Then

            Return Nothing

        End If

        '============================================
        ' Validate complete geometric equivalence.
        '============================================

        If Not IsSplitReplacementGeometryValid(
            originalSegment,
            splitSegments) Then

            Return Nothing

        End If

        Dim retainedIDIndex As Integer = 0

        '============================================
        ' Validate replacement geometry types.
        '============================================

        If TypeOf originalSegment Is LineSegment2D Then

            For Each splitSegment As IPathSegment In splitSegments

                If Not TypeOf splitSegment Is LineSegment2D Then
                    Return Nothing
                End If

            Next

        ElseIf TypeOf originalSegment Is ArcSegment2D Then

            Dim originalArc As ArcSegment2D =
                DirectCast(originalSegment, ArcSegment2D)

            Dim originalSweep As Double =
                Geometry2D.GetDirectedArcSweep(
                    originalArc.StartAngle,
                    originalArc.EndAngle,
                    originalArc.IsClockwise)

            If Not IsFinite(originalSweep) OrElse
                originalSweep <= 0.0R Then

                Return Nothing

            End If

            Dim isCircle As Boolean =
                originalSweep >=
                (2.0R * Math.PI) - 0.000000000001R

            If isCircle AndAlso splitSegments.Count <> 2 Then
                Return Nothing
            End If

            For Each splitSegment As IPathSegment In splitSegments

                Dim replacementArc As ArcSegment2D =
                    TryCast(splitSegment, ArcSegment2D)

                If replacementArc Is Nothing Then
                    Return Nothing
                End If

                If replacementArc.CenterD.X <> originalArc.CenterD.X OrElse
                    replacementArc.CenterD.Y <> originalArc.CenterD.Y OrElse
                    replacementArc.Radius <> originalArc.Radius OrElse
                    replacementArc.IsClockwise <> originalArc.IsClockwise Then

                    Return Nothing

                End If

            Next

            ' Circle solutions are ordered from the
            ' canonical 3 o'clock position.
            '
            ' When neither split location is at 3 o'clock,
            ' the second arc contains that position.

            If isCircle Then

                Dim firstArc As ArcSegment2D =
                    DirectCast(splitSegments(0), ArcSegment2D)

                If firstArc.StartAngle <> 0.0R Then
                    retainedIDIndex = 1
                End If

            End If

        Else

            Return Nothing

        End If

        '============================================
        ' Verify available feature ID range.
        '============================================

        Dim highestRequiredID As Long =
            CLng(nextFeatureID) +
            CLng(splitSegments.Count) - 2L

        If highestRequiredID > Integer.MaxValue Then
            Return Nothing
        End If

        '============================================
        ' Construct independent replacement features.
        '============================================

        Dim replacements As New List(Of ContourFeature)

        Dim availableID As Long =
            CLng(nextFeatureID)

        For index As Integer = 0 To splitSegments.Count - 1

            Dim featureID As Integer

            If index = retainedIDIndex Then

                featureID = original.ID

            Else

                featureID = CInt(availableID)
                availableID += 1L

            End If

            Dim replacement As ContourFeature =
                CreateSplitManufacturingContour(
                    original,
                    splitSegments(index),
                    featureID)

            If replacement Is Nothing Then
                Return Nothing
            End If

            replacements.Add(replacement)

        Next

        Return replacements

    End Function

    Private Function PrepareSplitManufacturingPath(
    source As IPath2D,
    segmentIndex As Integer,
    splitSegments As IReadOnlyList(Of IPathSegment)) As Path2D

        If source Is Nothing OrElse
       source.Segments Is Nothing OrElse
       splitSegments Is Nothing OrElse
       splitSegments.Count < 2 Then

            Return Nothing

        End If

        Dim segments As List(Of IPathSegment) =
        source.Segments.ToList()

        '--------------------------------------------
        ' Validate multi-segment path and target index.
        '--------------------------------------------

        If segments.Count < 2 OrElse
       segmentIndex < 0 OrElse
       segmentIndex >= segments.Count Then

            Return Nothing

        End If

        '--------------------------------------------
        ' Validate original path segments.
        '--------------------------------------------

        For Each segment As IPathSegment In segments

            If segment Is Nothing Then
                Return Nothing
            End If

            If Not TypeOf segment Is LineSegment2D AndAlso
           Not TypeOf segment Is ArcSegment2D Then

                Return Nothing

            End If

            If Not IsValidMovePoint(segment.StartPointD) OrElse
           Not IsValidMovePoint(segment.EndPointD) OrElse
           Not IsValidMoveNumber(segment.Length) OrElse
           segment.Length <= 0.0R Then

                Return Nothing

            End If

        Next

        Dim originalSegment As IPathSegment =
            segments(segmentIndex)

        '--------------------------------------------
        ' Validate complete geometric equivalence.
        '--------------------------------------------

        If Not IsSplitReplacementGeometryValid(
            originalSegment,
            splitSegments) Then

            Return Nothing

        End If

        '--------------------------------------------
        ' Validate replacement segment geometry.
        '--------------------------------------------

        For Each splitSegment As IPathSegment In splitSegments

            If splitSegment Is Nothing Then
                Return Nothing
            End If

            If Not IsValidMovePoint(splitSegment.StartPointD) OrElse
           Not IsValidMovePoint(splitSegment.EndPointD) OrElse
           Not IsValidMoveNumber(splitSegment.Length) OrElse
           splitSegment.Length <= 0.0R Then

                Return Nothing

            End If

            If TypeOf originalSegment Is LineSegment2D Then

                If Not TypeOf splitSegment Is LineSegment2D Then
                    Return Nothing
                End If

            ElseIf TypeOf originalSegment Is ArcSegment2D Then

                Dim originalArc As ArcSegment2D =
                DirectCast(originalSegment, ArcSegment2D)

                Dim splitArc As ArcSegment2D =
                TryCast(splitSegment, ArcSegment2D)

                If splitArc Is Nothing Then
                    Return Nothing
                End If

                If Not IsValidMovePoint(splitArc.CenterD) OrElse
               Not IsValidMoveNumber(splitArc.Radius) OrElse
               Not IsValidMoveNumber(splitArc.StartAngle) OrElse
               Not IsValidMoveNumber(splitArc.EndAngle) OrElse
               splitArc.Radius <= 0.0R Then

                    Return Nothing

                End If

                If splitArc.CenterD.X <> originalArc.CenterD.X OrElse
               splitArc.CenterD.Y <> originalArc.CenterD.Y OrElse
               splitArc.Radius <> originalArc.Radius OrElse
               splitArc.IsClockwise <> originalArc.IsClockwise Then

                    Return Nothing

                End If

            Else

                Return Nothing

            End If

        Next

        '--------------------------------------------
        ' Validate full-circle replacement count.
        '--------------------------------------------

        If TypeOf originalSegment Is ArcSegment2D Then

            Dim originalArc As ArcSegment2D =
            DirectCast(originalSegment, ArcSegment2D)

            Dim originalSweep As Double =
            Geometry2D.GetDirectedArcSweep(
                originalArc.StartAngle,
                originalArc.EndAngle,
                originalArc.IsClockwise)

            If Not IsValidMoveNumber(originalSweep) OrElse
           originalSweep <= 0.0R Then

                Return Nothing

            End If

            Dim isCircle As Boolean =
    originalSweep >= (2.0R * Math.PI) - 0.000000000001R

            If isCircle Then

                If splitSegments.Count <> 2 Then
                    Return Nothing
                End If

                Dim firstReplacement As IPathSegment =
        splitSegments(0)

                Dim lastReplacement As IPathSegment =
        splitSegments(1)

                '----------------------------------------
                ' Replacement arcs must form a continuous
                ' closed circle.
                '----------------------------------------

                If Not Path2D.PointsEqual(
        firstReplacement.EndPointD,
        lastReplacement.StartPointD) Then

                    Return Nothing

                End If

                If Not Path2D.PointsEqual(
        lastReplacement.EndPointD,
        firstReplacement.StartPointD) Then

                    Return Nothing

                End If

                '----------------------------------------
                ' Preserve preceding segment connectivity.
                '----------------------------------------

                If segmentIndex > 0 Then

                    Dim precedingSegment As IPathSegment =
            segments(segmentIndex - 1)

                    Dim originallyConnected As Boolean =
            Path2D.PointsEqual(
                precedingSegment.EndPointD,
                originalSegment.StartPointD)

                    Dim replacementConnected As Boolean =
            Path2D.PointsEqual(
                precedingSegment.EndPointD,
                firstReplacement.StartPointD)

                    If originallyConnected <>
           replacementConnected Then

                        Return Nothing

                    End If

                End If

                '----------------------------------------
                ' Preserve following segment connectivity.
                '----------------------------------------

                If segmentIndex < segments.Count - 1 Then

                    Dim followingSegment As IPathSegment =
            segments(segmentIndex + 1)

                    Dim originallyConnected As Boolean =
            Path2D.PointsEqual(
                originalSegment.EndPointD,
                followingSegment.StartPointD)

                    Dim replacementConnected As Boolean =
            Path2D.PointsEqual(
                lastReplacement.EndPointD,
                followingSegment.StartPointD)

                    If originallyConnected <>
           replacementConnected Then

                        Return Nothing

                    End If

                End If

                '----------------------------------------
                ' Identify the original containing contour.
                '----------------------------------------

                Dim contourStartIndex As Integer =
                    segmentIndex

                Dim contourEndIndex As Integer =
                    segmentIndex

                While contourStartIndex > 0

                    If Not Path2D.PointsEqual(
                        segments(contourStartIndex - 1).EndPointD,
                        segments(contourStartIndex).StartPointD) Then

                        Exit While

                    End If

                    contourStartIndex -= 1

                End While

                While contourEndIndex < segments.Count - 1

                    If Not Path2D.PointsEqual(
                        segments(contourEndIndex).EndPointD,
                        segments(contourEndIndex + 1).StartPointD) Then

                        Exit While

                    End If

                    contourEndIndex += 1

                End While

                '----------------------------------------
                ' Determine original contour closure.
                '----------------------------------------

                Dim originalContourStart As PointD =
                    segments(contourStartIndex).StartPointD

                Dim originalContourEnd As PointD =
                    segments(contourEndIndex).EndPointD

                Dim originallyClosed As Boolean =
                    Path2D.PointsEqual(
                        originalContourStart,
                        originalContourEnd)

                '----------------------------------------
                ' Determine replacement contour closure.
                '----------------------------------------

                Dim replacementContourStart As PointD =
                    originalContourStart

                Dim replacementContourEnd As PointD =
                    originalContourEnd

                If contourStartIndex = segmentIndex Then

                    replacementContourStart =
                        firstReplacement.StartPointD

                End If

                If contourEndIndex = segmentIndex Then

                    replacementContourEnd =
                        lastReplacement.EndPointD

                End If

                Dim replacementClosed As Boolean =
                    Path2D.PointsEqual(
                        replacementContourStart,
                        replacementContourEnd)

                If originallyClosed <> replacementClosed Then

                    Return Nothing

                End If
            End If

        End If

        '--------------------------------------------
        ' Reconstruct the path in its original order.
        '--------------------------------------------

        Dim result As New Path2D()

        For i As Integer = 0 To segments.Count - 1

            If i = segmentIndex Then

                For Each splitSegment As IPathSegment In splitSegments

                    result.Add(splitSegment)

                Next

            Else

                result.Add(segments(i))

            End If

        Next

        Return result

    End Function


    Public Sub TestSplitManufacturingLineConstruction()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
            Sub(description As String, condition As Boolean)

                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & description)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & description)
                End If

            End Sub

        Debug.WriteLine(
            "===== SPLIT MANUFACTURING LINE CONSTRUCTION TEST =====")

        For Each reversed As Boolean In {False, True}

            For Each segmentCount As Integer In {2, 3}

                For Each hasIndexAngle As Boolean In {False, True}

                    Dim prefix As String =
                        If(reversed, "Reversed", "Forward") &
                        " | Segments=" & segmentCount.ToString() &
                        " | IndexAngle=" &
                        If(hasIndexAngle, "Specified", "Nothing")

                    Debug.WriteLine("--- " & prefix & " ---")

                    '============================================
                    ' Construct original ManufacturingGeo.
                    '============================================

                    Dim startX As Double =
                        If(reversed, 20.0R, 10.0R)

                    Dim endX As Double =
                        If(reversed, 10.0R, 20.0R)

                    Dim originalLine As New LineSegment2D(
                        New PointD(startX, 5.0R),
                        New PointD(endX, 5.0R))

                    Dim originalPath As New Path2D()

                    originalPath.Add(originalLine)

                    Dim indexAngle As Double? = Nothing

                    If hasIndexAngle Then
                        indexAngle = 37.5R
                    End If

                    Dim original As New ContourFeature With {
                        .ID = 100,
                        .Description = "Manufacturing Line",
                        .FeatureType = MachiningFeatureType.Profile,
                        .ToolSetupMemberID = 25,
                        .OverLap = 0.125R,
                        .DOff = 2,
                        .ToolIndexAngle = indexAngle,
                        .Path = originalPath,
                        .IsLogicallyClosed = False,
                        .IsSelected = True,
                        .IsHovered = True
                    }

                    '============================================
                    ' Construct validated split solution.
                    '============================================

                    Dim splitSegments As New List(Of IPathSegment)

                    For index As Integer = 0 To segmentCount - 1

                        Dim parameter1 As Double =
                            CDbl(index) / CDbl(segmentCount)

                        Dim parameter2 As Double =
                            CDbl(index + 1) / CDbl(segmentCount)

                        Dim x1 As Double =
                            startX + (endX - startX) * parameter1

                        Dim x2 As Double =
                            startX + (endX - startX) * parameter2

                        splitSegments.Add(
                            New LineSegment2D(
                                New PointD(x1, 5.0R),
                                New PointD(x2, 5.0R)))

                    Next

                    Dim replacements As List(Of ContourFeature) =
                        PrepareSplitManufacturingGeometry(
                            original,
                            splitSegments,
                            500)

                    check(prefix & " | Construction succeeded",
                          replacements IsNot Nothing)

                    check(prefix & " | Correct replacement count",
                          replacements IsNot Nothing AndAlso
                          replacements.Count = segmentCount)

                    If replacements Is Nothing OrElse
                        replacements.Count <> segmentCount Then

                        Continue For

                    End If

                    Dim totalLength As Double = 0.0R

                    Dim assignedIDs As New HashSet(Of Integer)

                    '============================================
                    ' Verify each replacement feature.
                    '============================================

                    For index As Integer = 0 To replacements.Count - 1

                        Dim replacement As ContourFeature =
                            replacements(index)

                        Dim itemPrefix As String =
                            prefix & " | Replacement " &
                            (index + 1).ToString()

                        Dim expectedID As Integer =
                            If(index = 0, 100, 500 + index - 1)

                        check(itemPrefix & " | Independent feature",
                              Not Object.ReferenceEquals(
                                  replacement, original))

                        check(itemPrefix & " | Correct feature ID",
                              replacement.ID = expectedID)

                        check(itemPrefix & " | Unique feature ID",
                              assignedIDs.Add(replacement.ID))

                        check(itemPrefix & " | Description preserved",
                              replacement.Description =
                              original.Description)

                        check(itemPrefix & " | Feature type preserved",
                              replacement.FeatureType =
                              original.FeatureType)

                        check(itemPrefix & " | Tool association preserved",
                              replacement.ToolSetupMemberID =
                              original.ToolSetupMemberID)

                        check(itemPrefix & " | Overlap preserved",
                              replacement.OverLap = original.OverLap)

                        check(itemPrefix & " | DOff preserved",
                              replacement.DOff = original.DOff)

                        check(itemPrefix & " | Index angle preserved",
                              Nullable.Equals(
                                  replacement.ToolIndexAngle,
                                  original.ToolIndexAngle))

                        check(itemPrefix & " | Logically open",
                              Not replacement.IsLogicallyClosed)

                        check(itemPrefix & " | Not selected",
                              Not replacement.IsSelected)

                        check(itemPrefix & " | Not hovered",
                              Not replacement.IsHovered)

                        check(itemPrefix & " | Independent path",
                              replacement.Path IsNot Nothing AndAlso
                              Not Object.ReferenceEquals(
                                  replacement.Path, originalPath))

                        If replacement.Path Is Nothing Then
                            Continue For
                        End If

                        Dim replacementSegments As List(Of IPathSegment) =
                            replacement.Path.Segments.ToList()

                        check(itemPrefix & " | Single path segment",
                              replacementSegments.Count = 1)

                        check(itemPrefix & " | Geometrically open",
                              Not replacement.Path.IsClosed)

                        If replacementSegments.Count <> 1 Then
                            Continue For
                        End If

                        Dim replacementLine As LineSegment2D =
                            TryCast(
                                replacementSegments(0),
                                LineSegment2D)

                        check(itemPrefix & " | Line geometry preserved",
                              replacementLine IsNot Nothing)

                        If replacementLine Is Nothing Then
                            Continue For
                        End If

                        check(itemPrefix & " | Solution segment retained",
                              Object.ReferenceEquals(
                                  replacementLine,
                                  splitSegments(index)))

                        check(itemPrefix & " | Horizontal alignment",
                              replacementLine.StartPointD.Y = 5.0R AndAlso
                              replacementLine.EndPointD.Y = 5.0R)

                        check(itemPrefix & " | Direction preserved",
                              If(reversed,
                                 replacementLine.EndPointD.X <
                                 replacementLine.StartPointD.X,
                                 replacementLine.EndPointD.X >
                                 replacementLine.StartPointD.X))

                        check(itemPrefix & " | Positive length",
                              replacementLine.Length > 0.0R)

                        check(itemPrefix & " | Correct segment length",
                              Math.Abs(
                                  replacementLine.Length -
                                  originalLine.Length /
                                  CDbl(segmentCount)) <= 0.000000001R)

                        totalLength += replacementLine.Length

                    Next

                    '============================================
                    ' Verify complete replacement collection.
                    '============================================

                    check(prefix & " | Total length preserved",
                          Math.Abs(
                              totalLength -
                              originalLine.Length) <= 0.000000001R)

                    check(prefix & " | All feature IDs unique",
                          assignedIDs.Count = segmentCount)

                    check(prefix & " | Original ID retained",
                          assignedIDs.Contains(original.ID))

                    Dim firstSegment As IPathSegment =
                        replacements(0).Path.Segments.First()

                    Dim lastSegment As IPathSegment =
                        replacements(replacements.Count - 1).
                        Path.Segments.First()

                    check(prefix & " | Original start preserved",
                          firstSegment.StartPointD.X = startX AndAlso
                          firstSegment.StartPointD.Y = 5.0R)

                    check(prefix & " | Original end preserved",
                          lastSegment.EndPointD.X = endX AndAlso
                          lastSegment.EndPointD.Y = 5.0R)

                    For index As Integer = 0 To replacements.Count - 2

                        Dim currentSegment As IPathSegment =
                            replacements(index).Path.Segments.First()

                        Dim followingSegment As IPathSegment =
                            replacements(index + 1).Path.Segments.First()

                        check(prefix & " | Junction " &
                              (index + 1).ToString() & " preserved",
                              currentSegment.EndPointD.X =
                              followingSegment.StartPointD.X AndAlso
                              currentSegment.EndPointD.Y =
                              followingSegment.StartPointD.Y)

                        check(prefix & " | Independent adjacent paths",
                              Not Object.ReferenceEquals(
                                  replacements(index).Path,
                                  replacements(index + 1).Path))

                    Next

                    '============================================
                    ' Verify original feature remains unchanged.
                    '============================================

                    check(prefix & " | Original ID unchanged",
                          original.ID = 100)

                    check(prefix & " | Original description unchanged",
                          original.Description = "Manufacturing Line")

                    check(prefix & " | Original feature type unchanged",
                          original.FeatureType =
                          MachiningFeatureType.Profile)

                    check(prefix & " | Original tool unchanged",
                          original.ToolSetupMemberID = 25)

                    check(prefix & " | Original overlap unchanged",
                          original.OverLap = 0.125R)

                    check(prefix & " | Original DOff unchanged",
                          original.DOff = 2)

                    check(prefix & " | Original index angle unchanged",
                          Nullable.Equals(
                              original.ToolIndexAngle,
                              indexAngle))

                    check(prefix & " | Original path retained",
                          Object.ReferenceEquals(
                              original.Path, originalPath))

                    check(prefix & " | Original segment count unchanged",
                          original.Path.Segments.Count() = 1)

                    check(prefix & " | Original segment retained",
                          Object.ReferenceEquals(
                              original.Path.Segments.First(),
                              originalLine))

                    check(prefix & " | Original coordinates unchanged",
                          originalLine.StartPointD.X = startX AndAlso
                          originalLine.StartPointD.Y = 5.0R AndAlso
                          originalLine.EndPointD.X = endX AndAlso
                          originalLine.EndPointD.Y = 5.0R)

                    check(prefix & " | Original logical closure unchanged",
                          Not original.IsLogicallyClosed)

                    check(prefix & " | Original selection unchanged",
                          original.IsSelected)

                    check(prefix & " | Original hover unchanged",
                          original.IsHovered)

                Next

            Next

        Next

        Debug.WriteLine("------------------------------------")
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub

    Public Sub TestSplitManufacturingArcConstruction()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Const tolerance As Double = 0.000000001R

        Dim check As Action(Of String, Boolean) =
            Sub(description As String, condition As Boolean)

                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & description)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & description)
                End If

            End Sub

        Debug.WriteLine(
            "===== SPLIT MANUFACTURING ARC CONSTRUCTION TEST =====")

        Dim configurations As New List(
            Of (Description As String,
                CenterX As Double,
                CenterY As Double,
                Radius As Double,
                StartDegrees As Double,
                SweepDegrees As Double)) From {
            ("Minor Arc", 10.0R, 20.0R, 5.0R, 0.0R, 90.0R),
            ("Major Arc", 10.0R, 20.0R, 5.0R, 30.0R, 270.0R),
            ("Zero Crossing", 10.0R, 20.0R, 5.0R, 340.0R, 40.0R),
            ("Translated Arc", 1000000.0R, 2000000.0R,
             12.5R, 45.0R, 120.0R)
        }

        For Each testCase As (
            Description As String,
            CenterX As Double,
            CenterY As Double,
            Radius As Double,
            StartDegrees As Double,
            SweepDegrees As Double) In configurations

            For Each clockwise As Boolean In {False, True}

                For Each segmentCount As Integer In {2, 3}

                    For Each hasIndexAngle As Boolean In {False, True}

                        Dim prefix As String =
                            testCase.Description &
                            " | " & If(clockwise, "CW", "CCW") &
                            " | Segments=" & segmentCount.ToString() &
                            " | IndexAngle=" &
                            If(hasIndexAngle, "Specified", "Nothing")

                        Debug.WriteLine("--- " & prefix & " ---")

                        '============================================
                        ' Construct original arc.
                        '============================================

                        Dim direction As Double =
                            If(clockwise, -1.0R, 1.0R)

                        Dim startDegrees As Double =
                            testCase.StartDegrees

                        If clockwise AndAlso
                            testCase.Description = "Zero Crossing" Then

                            startDegrees = 20.0R

                        End If

                        Dim startAngle As Double =
                            startDegrees * Math.PI / 180.0R

                        Dim sweep As Double =
                            testCase.SweepDegrees *
                            Math.PI / 180.0R

                        Dim endAngle As Double =
                            startAngle + direction * sweep

                        Dim originalArc As New ArcSegment2D(
                            New PointD(
                                testCase.CenterX,
                                testCase.CenterY),
                            testCase.Radius,
                            startAngle,
                            endAngle,
                            clockwise)

                        Dim originalPath As New Path2D()

                        originalPath.Add(originalArc)

                        Dim indexAngle As Double? = Nothing

                        If hasIndexAngle Then
                            indexAngle = 37.5R
                        End If

                        Dim original As New ContourFeature With {
                            .ID = 200,
                            .Description = "Manufacturing Arc",
                            .FeatureType = MachiningFeatureType.Profile,
                            .ToolSetupMemberID = 35,
                            .OverLap = 0.0625R,
                            .DOff = 1,
                            .ToolIndexAngle = indexAngle,
                            .Path = originalPath,
                            .IsLogicallyClosed = False,
                            .IsSelected = True,
                            .IsHovered = True
                        }

                        '============================================
                        ' Calculate split locations.
                        '============================================

                        Dim splitLocations As New List(
                            Of (X As Double, Y As Double))

                        For index As Integer = 1 To segmentCount - 1

                            Dim parameter As Double =
                                CDbl(index) / CDbl(segmentCount)

                            Dim angle As Double =
                                startAngle +
                                direction * sweep * parameter

                            splitLocations.Add((
                                testCase.CenterX +
                                testCase.Radius * Math.Cos(angle),
                                testCase.CenterY +
                                testCase.Radius * Math.Sin(angle)))

                        Next

                        Dim arcSegments As List(Of ArcSegment2D) =
                            Nothing

                        Dim solutionBuilt As Boolean =
                            Geometry2D.TryBuildArcSplitSegments(
                                testCase.CenterX,
                                testCase.CenterY,
                                testCase.Radius,
                                startAngle,
                                endAngle,
                                clockwise,
                                splitLocations,
                                arcSegments)

                        check(prefix & " | Split solution constructed",
                              solutionBuilt)

                        check(prefix & " | Correct solution segment count",
                              arcSegments IsNot Nothing AndAlso
                              arcSegments.Count = segmentCount)

                        If Not solutionBuilt OrElse
                            arcSegments Is Nothing OrElse
                            arcSegments.Count <> segmentCount Then

                            Continue For

                        End If

                        Dim splitSegments As New List(Of IPathSegment)

                        For Each arc As ArcSegment2D In arcSegments
                            splitSegments.Add(arc)
                        Next

                        '============================================
                        ' Prepare independent ManufacturingGeo.
                        '============================================

                        Dim replacements As List(Of ContourFeature) =
                            PrepareSplitManufacturingGeometry(
                                original,
                                splitSegments,
                                600)

                        check(prefix & " | Construction succeeded",
                              replacements IsNot Nothing)

                        check(prefix & " | Correct replacement count",
                              replacements IsNot Nothing AndAlso
                              replacements.Count = segmentCount)

                        If replacements Is Nothing OrElse
                            replacements.Count <> segmentCount Then

                            Continue For

                        End If

                        Dim totalLength As Double = 0.0R
                        Dim totalSweep As Double = 0.0R

                        Dim assignedIDs As New HashSet(Of Integer)

                        '============================================
                        ' Verify individual replacement features.
                        '============================================

                        For index As Integer = 0 To replacements.Count - 1

                            Dim replacement As ContourFeature =
                                replacements(index)

                            Dim itemPrefix As String =
                                prefix & " | Replacement " &
                                (index + 1).ToString()

                            Dim expectedID As Integer =
                                If(index = 0, 200, 600 + index - 1)

                            check(itemPrefix & " | Independent feature",
                                  Not Object.ReferenceEquals(
                                      replacement, original))

                            check(itemPrefix & " | Correct feature ID",
                                  replacement.ID = expectedID)

                            check(itemPrefix & " | Unique feature ID",
                                  assignedIDs.Add(replacement.ID))

                            check(itemPrefix & " | Description preserved",
                                  replacement.Description =
                                  original.Description)

                            check(itemPrefix & " | Feature type preserved",
                                  replacement.FeatureType =
                                  original.FeatureType)

                            check(itemPrefix & " | Tool association preserved",
                                  replacement.ToolSetupMemberID =
                                  original.ToolSetupMemberID)

                            check(itemPrefix & " | Overlap preserved",
                                  replacement.OverLap = original.OverLap)

                            check(itemPrefix & " | DOff preserved",
                                  replacement.DOff = original.DOff)

                            check(itemPrefix & " | Index angle preserved",
                                  Nullable.Equals(
                                      replacement.ToolIndexAngle,
                                      original.ToolIndexAngle))

                            check(itemPrefix & " | Logically open",
                                  Not replacement.IsLogicallyClosed)

                            check(itemPrefix & " | Not selected",
                                  Not replacement.IsSelected)

                            check(itemPrefix & " | Not hovered",
                                  Not replacement.IsHovered)

                            check(itemPrefix & " | Independent path",
                                  replacement.Path IsNot Nothing AndAlso
                                  Not Object.ReferenceEquals(
                                      replacement.Path, originalPath))

                            If replacement.Path Is Nothing Then
                                Continue For
                            End If

                            Dim replacementSegments As List(Of IPathSegment) =
                                replacement.Path.Segments.ToList()

                            check(itemPrefix & " | Single path segment",
                                  replacementSegments.Count = 1)

                            check(itemPrefix & " | Geometrically open",
                                  Not replacement.Path.IsClosed)

                            If replacementSegments.Count <> 1 Then
                                Continue For
                            End If

                            Dim replacementArc As ArcSegment2D =
                                TryCast(
                                    replacementSegments(0),
                                    ArcSegment2D)

                            check(itemPrefix & " | Arc geometry preserved",
                                  replacementArc IsNot Nothing)

                            If replacementArc Is Nothing Then
                                Continue For
                            End If

                            check(itemPrefix & " | Solution segment retained",
                                  Object.ReferenceEquals(
                                      replacementArc,
                                      splitSegments(index)))

                            check(itemPrefix & " | Center X preserved",
                                  replacementArc.CenterD.X =
                                  originalArc.CenterD.X)

                            check(itemPrefix & " | Center Y preserved",
                                  replacementArc.CenterD.Y =
                                  originalArc.CenterD.Y)

                            check(itemPrefix & " | Radius preserved",
                                  replacementArc.Radius =
                                  originalArc.Radius)

                            check(itemPrefix & " | Direction preserved",
                                  replacementArc.IsClockwise =
                                  originalArc.IsClockwise)

                            Dim replacementSweep As Double =
                                Geometry2D.GetDirectedArcSweep(
                                    replacementArc.StartAngle,
                                    replacementArc.EndAngle,
                                    replacementArc.IsClockwise)

                            check(itemPrefix & " | Positive sweep",
                                  replacementSweep > 0.0R)

                            check(itemPrefix & " | Correct segment sweep",
                                  Math.Abs(
                                      replacementSweep -
                                      sweep / CDbl(segmentCount)) <=
                                  tolerance)

                            check(itemPrefix & " | Positive length",
                                  replacementArc.Length > 0.0R)

                            check(itemPrefix & " | Correct segment length",
                                  Math.Abs(
                                      replacementArc.Length -
                                      originalArc.Length /
                                      CDbl(segmentCount)) <=
                                  tolerance)

                            totalSweep += replacementSweep
                            totalLength += replacementArc.Length

                        Next

                        '============================================
                        ' Verify complete replacement collection.
                        '============================================

                        check(prefix & " | Total sweep preserved",
                              Math.Abs(totalSweep - sweep) <= tolerance)

                        check(prefix & " | Total length preserved",
                              Math.Abs(
                                  totalLength -
                                  originalArc.Length) <= tolerance)

                        check(prefix & " | All feature IDs unique",
                              assignedIDs.Count = segmentCount)

                        check(prefix & " | Original ID retained",
                              assignedIDs.Contains(original.ID))

                        Dim firstSegment As IPathSegment =
                            replacements(0).Path.Segments.First()

                        Dim lastSegment As IPathSegment =
                            replacements(replacements.Count - 1).
                            Path.Segments.First()

                        check(prefix & " | Original start preserved",
                              Math.Abs(
                                  firstSegment.StartPointD.X -
                                  originalArc.StartPointD.X) <= tolerance AndAlso
                              Math.Abs(
                                  firstSegment.StartPointD.Y -
                                  originalArc.StartPointD.Y) <= tolerance)

                        check(prefix & " | Original end preserved",
                              Math.Abs(
                                  lastSegment.EndPointD.X -
                                  originalArc.EndPointD.X) <= tolerance AndAlso
                              Math.Abs(
                                  lastSegment.EndPointD.Y -
                                  originalArc.EndPointD.Y) <= tolerance)

                        For index As Integer = 0 To replacements.Count - 2

                            Dim currentSegment As IPathSegment =
                                replacements(index).Path.Segments.First()

                            Dim followingSegment As IPathSegment =
                                replacements(index + 1).Path.Segments.First()

                            check(prefix & " | Junction " &
                                  (index + 1).ToString() & " preserved",
                                  Math.Abs(
                                      currentSegment.EndPointD.X -
                                      followingSegment.StartPointD.X) <=
                                  tolerance AndAlso
                                  Math.Abs(
                                      currentSegment.EndPointD.Y -
                                      followingSegment.StartPointD.Y) <=
                                  tolerance)

                            check(prefix & " | Independent adjacent paths",
                                  Not Object.ReferenceEquals(
                                      replacements(index).Path,
                                      replacements(index + 1).Path))

                        Next

                        '============================================
                        ' Verify original feature remains unchanged.
                        '============================================

                        check(prefix & " | Original ID unchanged",
                              original.ID = 200)

                        check(prefix & " | Original description unchanged",
                              original.Description = "Manufacturing Arc")

                        check(prefix & " | Original feature type unchanged",
                              original.FeatureType =
                              MachiningFeatureType.Profile)

                        check(prefix & " | Original tool unchanged",
                              original.ToolSetupMemberID = 35)

                        check(prefix & " | Original overlap unchanged",
                              original.OverLap = 0.0625R)

                        check(prefix & " | Original DOff unchanged",
                              original.DOff = 1)

                        check(prefix & " | Original index angle unchanged",
                              Nullable.Equals(
                                  original.ToolIndexAngle,
                                  indexAngle))

                        check(prefix & " | Original path retained",
                              Object.ReferenceEquals(
                                  original.Path, originalPath))

                        check(prefix & " | Original segment count unchanged",
                              original.Path.Segments.Count() = 1)

                        check(prefix & " | Original segment retained",
                              Object.ReferenceEquals(
                                  original.Path.Segments.First(),
                                  originalArc))

                        check(prefix & " | Original center unchanged",
                              originalArc.CenterD.X = testCase.CenterX AndAlso
                              originalArc.CenterD.Y = testCase.CenterY)

                        check(prefix & " | Original radius unchanged",
                              originalArc.Radius = testCase.Radius)

                        check(prefix & " | Original start angle unchanged",
                              originalArc.StartAngle = startAngle)

                        check(prefix & " | Original end angle unchanged",
                              originalArc.EndAngle = endAngle)

                        check(prefix & " | Original direction unchanged",
                              originalArc.IsClockwise = clockwise)

                        check(prefix & " | Original length unchanged",
                              Math.Abs(
                                  originalArc.Length -
                                  testCase.Radius * sweep) <= tolerance)

                        check(prefix & " | Original logical closure unchanged",
                              Not original.IsLogicallyClosed)

                        check(prefix & " | Original selection unchanged",
                              original.IsSelected)

                        check(prefix & " | Original hover unchanged",
                              original.IsHovered)

                    Next

                Next

            Next

        Next

        Debug.WriteLine("------------------------------------")
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub

    Public Sub TestSplitManufacturingCircleConstruction()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Const tolerance As Double = 0.000000001R

        Dim check As Action(Of String, Boolean) =
            Sub(description As String, condition As Boolean)

                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & description)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & description)
                End If

            End Sub

        Debug.WriteLine(
            "===== SPLIT MANUFACTURING CIRCLE CONSTRUCTION TEST =====")

        Dim configurations As New List(
            Of (Description As String,
                CenterX As Double,
                CenterY As Double,
                Radius As Double,
                FirstDegrees As Double,
                SecondDegrees As Double,
                RetainedIDIndex As Integer)) From {
            ("Midpoint", 10.0R, 20.0R, 5.0R,
             0.0R, 180.0R, 0),
            ("Quarter", 10.0R, 20.0R, 5.0R,
             0.0R, 90.0R, 0),
            ("Opposite Intersections", 10.0R, 20.0R, 5.0R,
             45.0R, 225.0R, 1),
            ("Unequal Intersections", 10.0R, 20.0R, 5.0R,
             60.0R, 150.0R, 1),
            ("Translated Circle", 1000000.0R, 2000000.0R,
             12.5R, 45.0R, 150.0R, 1)
        }

        For Each testCase In configurations

            For Each clockwise As Boolean In {False, True}

                For Each hasIndexAngle As Boolean In {False, True}

                    Dim prefix As String =
                        testCase.Description &
                        " | " & If(clockwise, "CW", "CCW") &
                        " | IndexAngle=" &
                        If(hasIndexAngle, "Specified", "Nothing")

                    Debug.WriteLine("--- " & prefix & " ---")

                    '============================================
                    ' Construct original ManufacturingGeo circle.
                    '============================================

                    Dim direction As Double =
                        If(clockwise, -1.0R, 1.0R)

                    Dim originalEndAngle As Double =
                        direction * 2.0R * Math.PI

                    Dim originalCircle As New ArcSegment2D(
                        New PointD(
                            testCase.CenterX,
                            testCase.CenterY),
                        testCase.Radius,
                        0.0R,
                        originalEndAngle,
                        clockwise)

                    Dim originalPath As New Path2D()

                    originalPath.Add(originalCircle)

                    Dim indexAngle As Double? = Nothing

                    If hasIndexAngle Then
                        indexAngle = 37.5R
                    End If

                    Dim original As New ContourFeature With {
                        .ID = 300,
                        .Description = "Manufacturing Circle",
                        .FeatureType = MachiningFeatureType.Profile,
                        .ToolSetupMemberID = 45,
                        .OverLap = 0.1875R,
                        .DOff = 2,
                        .ToolIndexAngle = indexAngle,
                        .Path = originalPath,
                        .IsLogicallyClosed = True,
                        .IsSelected = True,
                        .IsHovered = True
                    }

                    check(prefix & " | Original path is closed",
                          originalPath.IsClosed)

                    '============================================
                    ' Construct ordered split locations.
                    '============================================

                    Dim firstAngle As Double =
                        direction *
                        testCase.FirstDegrees *
                        Math.PI / 180.0R

                    Dim secondAngle As Double =
                        direction *
                        testCase.SecondDegrees *
                        Math.PI / 180.0R

                    Dim splitLocations As New List(
                        Of (X As Double, Y As Double)) From {
                        (
                            testCase.CenterX +
                            testCase.Radius * Math.Cos(firstAngle),
                            testCase.CenterY +
                            testCase.Radius * Math.Sin(firstAngle)
                        ),
                        (
                            testCase.CenterX +
                            testCase.Radius * Math.Cos(secondAngle),
                            testCase.CenterY +
                            testCase.Radius * Math.Sin(secondAngle)
                        )
                    }

                    Dim arcSegments As List(Of ArcSegment2D) =
                        Nothing

                    Dim solutionBuilt As Boolean =
                        Geometry2D.TryBuildCircleSplitSegments(
                            testCase.CenterX,
                            testCase.CenterY,
                            testCase.Radius,
                            clockwise,
                            splitLocations,
                            arcSegments)

                    check(prefix & " | Split solution constructed",
                          solutionBuilt)

                    check(prefix & " | Two solution arcs",
                          arcSegments IsNot Nothing AndAlso
                          arcSegments.Count = 2)

                    If Not solutionBuilt OrElse
                        arcSegments Is Nothing OrElse
                        arcSegments.Count <> 2 Then

                        Continue For

                    End If

                    Dim splitSegments As New List(Of IPathSegment)

                    For Each arc As ArcSegment2D In arcSegments
                        splitSegments.Add(arc)
                    Next

                    '============================================
                    ' Prepare independent replacement features.
                    '============================================

                    Dim replacements As List(Of ContourFeature) =
                        PrepareSplitManufacturingGeometry(
                            original,
                            splitSegments,
                            700)

                    check(prefix & " | Construction succeeded",
                          replacements IsNot Nothing)

                    check(prefix & " | Two independent replacements",
                          replacements IsNot Nothing AndAlso
                          replacements.Count = 2)

                    If replacements Is Nothing OrElse
                        replacements.Count <> 2 Then

                        Continue For

                    End If

                    Dim totalLength As Double = 0.0R
                    Dim totalSweep As Double = 0.0R

                    Dim assignedIDs As New HashSet(Of Integer)

                    Dim firstExpectedSweep As Double =
                        (testCase.SecondDegrees -
                         testCase.FirstDegrees) *
                        Math.PI / 180.0R

                    '============================================
                    ' Verify each replacement feature.
                    '============================================

                    For index As Integer = 0 To 1

                        Dim replacement As ContourFeature =
                            replacements(index)

                        Dim itemPrefix As String =
                            prefix & " | Replacement " &
                            (index + 1).ToString()

                        Dim expectedID As Integer =
                            If(index = testCase.RetainedIDIndex,
                               300, 700)

                        Dim expectedSweep As Double =
                            If(index = 0,
                               firstExpectedSweep,
                               2.0R * Math.PI - firstExpectedSweep)

                        check(itemPrefix & " | Independent feature",
                              Not Object.ReferenceEquals(
                                  replacement, original))

                        check(itemPrefix & " | Correct feature ID",
                              replacement.ID = expectedID)

                        check(itemPrefix & " | Unique feature ID",
                              assignedIDs.Add(replacement.ID))

                        check(itemPrefix & " | Description preserved",
                              replacement.Description =
                              original.Description)

                        check(itemPrefix & " | Feature type preserved",
                              replacement.FeatureType =
                              original.FeatureType)

                        check(itemPrefix & " | Tool association preserved",
                              replacement.ToolSetupMemberID =
                              original.ToolSetupMemberID)

                        check(itemPrefix & " | Overlap preserved",
                              replacement.OverLap = original.OverLap)

                        check(itemPrefix & " | DOff preserved",
                              replacement.DOff = original.DOff)

                        check(itemPrefix & " | Index angle preserved",
                              Nullable.Equals(
                                  replacement.ToolIndexAngle,
                                  original.ToolIndexAngle))

                        check(itemPrefix & " | Logically open",
                              Not replacement.IsLogicallyClosed)

                        check(itemPrefix & " | Not selected",
                              Not replacement.IsSelected)

                        check(itemPrefix & " | Not hovered",
                              Not replacement.IsHovered)

                        check(itemPrefix & " | Independent path",
                              replacement.Path IsNot Nothing AndAlso
                              Not Object.ReferenceEquals(
                                  replacement.Path, originalPath))

                        If replacement.Path Is Nothing Then
                            Continue For
                        End If

                        Dim replacementSegments As List(Of IPathSegment) =
                            replacement.Path.Segments.ToList()

                        check(itemPrefix & " | Single path segment",
                              replacementSegments.Count = 1)

                        check(itemPrefix & " | Geometrically open",
                              Not replacement.Path.IsClosed)

                        If replacementSegments.Count <> 1 Then
                            Continue For
                        End If

                        Dim replacementArc As ArcSegment2D =
                            TryCast(
                                replacementSegments(0),
                                ArcSegment2D)

                        check(itemPrefix & " | Arc geometry preserved",
                              replacementArc IsNot Nothing)

                        If replacementArc Is Nothing Then
                            Continue For
                        End If

                        check(itemPrefix & " | Solution segment retained",
                              Object.ReferenceEquals(
                                  replacementArc,
                                  splitSegments(index)))

                        check(itemPrefix & " | Center X preserved",
                              replacementArc.CenterD.X =
                              originalCircle.CenterD.X)

                        check(itemPrefix & " | Center Y preserved",
                              replacementArc.CenterD.Y =
                              originalCircle.CenterD.Y)

                        check(itemPrefix & " | Radius preserved",
                              replacementArc.Radius =
                              originalCircle.Radius)

                        check(itemPrefix & " | Direction preserved",
                              replacementArc.IsClockwise =
                              originalCircle.IsClockwise)

                        Dim replacementSweep As Double =
                            Geometry2D.GetDirectedArcSweep(
                                replacementArc.StartAngle,
                                replacementArc.EndAngle,
                                replacementArc.IsClockwise)

                        check(itemPrefix & " | Positive sweep",
                              replacementSweep > 0.0R)

                        check(itemPrefix & " | Less than full circle",
                              replacementSweep < 2.0R * Math.PI)

                        check(itemPrefix & " | Correct sweep",
                              Math.Abs(
                                  replacementSweep -
                                  expectedSweep) <= tolerance)

                        check(itemPrefix & " | Positive length",
                              replacementArc.Length > 0.0R)

                        check(itemPrefix & " | Correct arc length",
                              Math.Abs(
                                  replacementArc.Length -
                                  testCase.Radius *
                                  expectedSweep) <= tolerance)

                        totalSweep += replacementSweep
                        totalLength += replacementArc.Length

                    Next

                    '============================================
                    ' Verify complete replacement collection.
                    '============================================

                    check(prefix & " | Full sweep preserved",
                          Math.Abs(
                              totalSweep -
                              2.0R * Math.PI) <= tolerance)

                    check(prefix & " | Circumference preserved",
                          Math.Abs(
                              totalLength -
                              originalCircle.Length) <= tolerance)

                    check(prefix & " | Both feature IDs unique",
                          assignedIDs.Count = 2)

                    check(prefix & " | Original ID retained",
                          assignedIDs.Contains(300))

                    check(prefix & " | New ID allocated",
                          assignedIDs.Contains(700))

                    check(prefix & " | Correct original ID placement",
                          replacements(
                              testCase.RetainedIDIndex).ID = 300)

                    check(prefix & " | Correct new ID placement",
                          replacements(
                              1 - testCase.RetainedIDIndex).ID = 700)

                    check(prefix & " | Independent replacement objects",
                          Not Object.ReferenceEquals(
                              replacements(0),
                              replacements(1)))

                    check(prefix & " | Independent replacement paths",
                          Not Object.ReferenceEquals(
                              replacements(0).Path,
                              replacements(1).Path))

                    Dim firstSegment As IPathSegment =
                        replacements(0).Path.Segments.First()

                    Dim secondSegment As IPathSegment =
                        replacements(1).Path.Segments.First()

                    check(prefix & " | First split junction preserved",
                          Math.Abs(
                              firstSegment.EndPointD.X -
                              secondSegment.StartPointD.X) <=
                          tolerance AndAlso
                          Math.Abs(
                              firstSegment.EndPointD.Y -
                              secondSegment.StartPointD.Y) <=
                          tolerance)

                    check(prefix & " | Second split junction preserved",
                          Math.Abs(
                              secondSegment.EndPointD.X -
                              firstSegment.StartPointD.X) <=
                          tolerance AndAlso
                          Math.Abs(
                              secondSegment.EndPointD.Y -
                              firstSegment.StartPointD.Y) <=
                          tolerance)

                    check(prefix & " | First split location preserved",
                          Math.Abs(
                              firstSegment.StartPointD.X -
                              splitLocations(0).X) <=
                          tolerance AndAlso
                          Math.Abs(
                              firstSegment.StartPointD.Y -
                              splitLocations(0).Y) <=
                          tolerance)

                    check(prefix & " | Second split location preserved",
                          Math.Abs(
                              secondSegment.StartPointD.X -
                              splitLocations(1).X) <=
                          tolerance AndAlso
                          Math.Abs(
                              secondSegment.StartPointD.Y -
                              splitLocations(1).Y) <=
                          tolerance)

                    '============================================
                    ' Verify original feature remains unchanged.
                    '============================================

                    check(prefix & " | Original ID unchanged",
                          original.ID = 300)

                    check(prefix & " | Original description unchanged",
                          original.Description = "Manufacturing Circle")

                    check(prefix & " | Original feature type unchanged",
                          original.FeatureType =
                          MachiningFeatureType.Profile)

                    check(prefix & " | Original tool unchanged",
                          original.ToolSetupMemberID = 45)

                    check(prefix & " | Original overlap unchanged",
                          original.OverLap = 0.1875R)

                    check(prefix & " | Original DOff unchanged",
                          original.DOff = 2)

                    check(prefix & " | Original index angle unchanged",
                          Nullable.Equals(
                              original.ToolIndexAngle,
                              indexAngle))

                    check(prefix & " | Original path retained",
                          Object.ReferenceEquals(
                              original.Path, originalPath))

                    check(prefix & " | Original segment count unchanged",
                          original.Path.Segments.Count() = 1)

                    check(prefix & " | Original segment retained",
                          Object.ReferenceEquals(
                              original.Path.Segments.First(),
                              originalCircle))

                    check(prefix & " | Original center unchanged",
                          originalCircle.CenterD.X =
                          testCase.CenterX AndAlso
                          originalCircle.CenterD.Y =
                          testCase.CenterY)

                    check(prefix & " | Original radius unchanged",
                          originalCircle.Radius = testCase.Radius)

                    check(prefix & " | Original start angle unchanged",
                          originalCircle.StartAngle = 0.0R)

                    check(prefix & " | Original end angle unchanged",
                          originalCircle.EndAngle = originalEndAngle)

                    check(prefix & " | Original direction unchanged",
                          originalCircle.IsClockwise = clockwise)

                    check(prefix & " | Original circumference unchanged",
                          Math.Abs(
                              originalCircle.Length -
                              2.0R * Math.PI *
                              testCase.Radius) <= tolerance)

                    check(prefix & " | Original logical closure unchanged",
                          original.IsLogicallyClosed)

                    check(prefix & " | Original geometric closure unchanged",
                          original.Path.IsClosed)

                    check(prefix & " | Original selection unchanged",
                          original.IsSelected)

                    check(prefix & " | Original hover unchanged",
                          original.IsHovered)

                Next

            Next

        Next

        Debug.WriteLine("------------------------------------")
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub

    Public Sub TestSplitManufacturingInvalidConstruction()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
            Sub(description As String, condition As Boolean)

                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & description)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & description)
                End If

            End Sub

        Debug.WriteLine(
            "===== SPLIT MANUFACTURING INVALID CONSTRUCTION TEST =====")

        '========================================================
        ' Construct valid original line and split solution.
        '========================================================

        Dim originalLine As New LineSegment2D(
            New PointD(0.0R, 0.0R),
            New PointD(12.0R, 0.0R))

        Dim originalPath As New Path2D()

        originalPath.Add(originalLine)

        Dim original As New ContourFeature With {
            .ID = 100,
            .Description = "Original Manufacturing Line",
            .FeatureType = MachiningFeatureType.Profile,
            .ToolSetupMemberID = 25,
            .OverLap = 0.125R,
            .DOff = 2,
            .ToolIndexAngle = 37.5R,
            .Path = originalPath,
            .IsLogicallyClosed = False,
            .IsSelected = True,
            .IsHovered = True
        }

        Dim firstLine As New LineSegment2D(
            New PointD(0.0R, 0.0R),
            New PointD(6.0R, 0.0R))

        Dim secondLine As New LineSegment2D(
            New PointD(6.0R, 0.0R),
            New PointD(12.0R, 0.0R))

        Dim validSegments As New List(Of IPathSegment) From {
            firstLine,
            secondLine
        }

        Dim zeroLengthLine As New LineSegment2D(
            New PointD(6.0R, 0.0R),
            New PointD(6.0R, 0.0R))

        Dim invalidLengthLine As New LineSegment2D(
            New PointD(0.0R, 0.0R),
            New PointD(Double.NaN, 0.0R))

        Dim unrelatedArc As New ArcSegment2D(
            New PointD(0.0R, 0.0R),
            5.0R,
            0.0R,
            Math.PI / 2.0R,
            False)

        '========================================================
        ' Group D.1 - Individual contour construction.
        '========================================================

        Debug.WriteLine(
            "--- D.1 Individual Contour Construction ---")

        check("D.1 | Missing original rejected",
              CreateSplitManufacturingContour(
                  Nothing, firstLine, 200) Is Nothing)

        check("D.1 | Missing segment rejected",
              CreateSplitManufacturingContour(
                  original, Nothing, 200) Is Nothing)

        check("D.1 | Zero feature ID rejected",
              CreateSplitManufacturingContour(
                  original, firstLine, 0) Is Nothing)

        check("D.1 | Negative feature ID rejected",
              CreateSplitManufacturingContour(
                  original, firstLine, -1) Is Nothing)

        check("D.1 | Zero-length segment rejected",
              CreateSplitManufacturingContour(
                  original, zeroLengthLine, 200) Is Nothing)

        check("D.1 | Nonfinite segment length rejected",
              CreateSplitManufacturingContour(
                  original, invalidLengthLine, 200) Is Nothing)

        Dim individual As ContourFeature =
            CreateSplitManufacturingContour(
                original, firstLine, Integer.MaxValue)

        check("D.1 | Maximum feature ID accepted",
              individual IsNot Nothing)

        check("D.1 | Maximum feature ID preserved",
              individual IsNot Nothing AndAlso
              individual.ID = Integer.MaxValue)

        '========================================================
        ' Group D.2 - Replacement collection validation.
        '========================================================

        Debug.WriteLine(
            "--- D.2 Replacement Collection Validation ---")

        check("D.2 | Missing original rejected",
              PrepareSplitManufacturingGeometry(
                  Nothing, validSegments, 200) Is Nothing)

        check("D.2 | Missing split collection rejected",
              PrepareSplitManufacturingGeometry(
                  original, Nothing, 200) Is Nothing)

        check("D.2 | Empty split collection rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  New List(Of IPathSegment),
                  200) Is Nothing)

        check("D.2 | Single split segment rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  New List(Of IPathSegment) From {
                      firstLine
                  },
                  200) Is Nothing)

        check("D.2 | Missing first split segment rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  New List(Of IPathSegment) From {
                      Nothing,
                      secondLine
                  },
                  200) Is Nothing)

        check("D.2 | Missing later split segment rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  New List(Of IPathSegment) From {
                      firstLine,
                      Nothing
                  },
                  200) Is Nothing)

        check("D.2 | Incorrect first geometry type rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  New List(Of IPathSegment) From {
                      unrelatedArc,
                      secondLine
                  },
                  200) Is Nothing)

        check("D.2 | Incorrect later geometry type rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  New List(Of IPathSegment) From {
                      firstLine,
                      unrelatedArc
                  },
                  200) Is Nothing)

        check("D.2 | Zero-length first segment rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  New List(Of IPathSegment) From {
                      zeroLengthLine,
                      secondLine
                  },
                  200) Is Nothing)

        check("D.2 | Zero-length later segment rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  New List(Of IPathSegment) From {
                      firstLine,
                      zeroLengthLine
                  },
                  200) Is Nothing)

        check("D.2 | Nonfinite first segment rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  New List(Of IPathSegment) From {
                      invalidLengthLine,
                      secondLine
                  },
                  200) Is Nothing)

        check("D.2 | Nonfinite later segment rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  New List(Of IPathSegment) From {
                      firstLine,
                      invalidLengthLine
                  },
                  200) Is Nothing)

        '========================================================
        ' Group D.3 - Invalid original contour.
        '========================================================

        Debug.WriteLine(
            "--- D.3 Original Contour Validation ---")

        Dim invalidOriginal As New ContourFeature With {
            .ID = 100,
            .Path = Nothing
        }

        check("D.3 | Missing original path rejected",
              PrepareSplitManufacturingGeometry(
                  invalidOriginal,
                  validSegments,
                  200) Is Nothing)

        invalidOriginal.Path = New Path2D()

        check("D.3 | Empty original path rejected",
              PrepareSplitManufacturingGeometry(
                  invalidOriginal,
                  validSegments,
                  200) Is Nothing)

        Dim missingSegmentPath As New Path2D()

        missingSegmentPath.Add(Nothing)

        invalidOriginal.Path = missingSegmentPath

        check("D.3 | Missing original segment rejected",
              PrepareSplitManufacturingGeometry(
                  invalidOriginal,
                  validSegments,
                  200) Is Nothing)

        Dim multiSegmentPath As New Path2D()

        multiSegmentPath.Add(firstLine)
        multiSegmentPath.Add(secondLine)

        invalidOriginal.Path = multiSegmentPath

        check("D.3 | Multi-segment contour rejected",
              PrepareSplitManufacturingGeometry(
                  invalidOriginal,
                  validSegments,
                  200) Is Nothing)

        check("D.3 | Multi-segment path unchanged",
              Object.ReferenceEquals(
                  invalidOriginal.Path,
                  multiSegmentPath) AndAlso
              multiSegmentPath.Segments.Count() = 2)

        check("D.3 | Multi-segment references unchanged",
              Object.ReferenceEquals(
                  multiSegmentPath.Segments.First(),
                  firstLine) AndAlso
              Object.ReferenceEquals(
                  multiSegmentPath.Segments.Last(),
                  secondLine))

        Dim zeroLengthPath As New Path2D()

        zeroLengthPath.Add(zeroLengthLine)

        invalidOriginal.Path = zeroLengthPath

        check("D.3 | Zero-length original rejected",
              PrepareSplitManufacturingGeometry(
                  invalidOriginal,
                  validSegments,
                  200) Is Nothing)

        Dim invalidLengthPath As New Path2D()

        invalidLengthPath.Add(invalidLengthLine)

        invalidOriginal.Path = invalidLengthPath

        check("D.3 | Nonfinite original length rejected",
              PrepareSplitManufacturingGeometry(
                  invalidOriginal,
                  validSegments,
                  200) Is Nothing)

        invalidOriginal.Path = originalPath
        invalidOriginal.ID = 0

        check("D.3 | Zero original feature ID rejected",
              PrepareSplitManufacturingGeometry(
                  invalidOriginal,
                  validSegments,
                  200) Is Nothing)

        invalidOriginal.ID = -100

        check("D.3 | Negative original feature ID rejected",
              PrepareSplitManufacturingGeometry(
                  invalidOriginal,
                  validSegments,
                  200) Is Nothing)

        '========================================================
        ' Group D.4 - Arc and circle validation.
        '========================================================

        Debug.WriteLine(
            "--- D.4 Arc And Circle Validation ---")

        Dim center As New PointD(10.0R, 20.0R)

        Dim originalArc As New ArcSegment2D(
            center,
            5.0R,
            0.0R,
            Math.PI,
            False)

        Dim originalArcPath As New Path2D()

        originalArcPath.Add(originalArc)

        Dim arcFeature As New ContourFeature With {
            .ID = 300,
            .Description = "Original Manufacturing Arc",
            .ToolSetupMemberID = 35,
            .Path = originalArcPath,
            .IsLogicallyClosed = False
        }

        Dim firstArc As New ArcSegment2D(
            center,
            5.0R,
            0.0R,
            Math.PI / 2.0R,
            False)

        Dim secondArc As New ArcSegment2D(
            center,
            5.0R,
            Math.PI / 2.0R,
            Math.PI,
            False)

        Dim wrongCenterX As New ArcSegment2D(
            New PointD(11.0R, 20.0R),
            5.0R,
            Math.PI / 2.0R,
            Math.PI,
            False)

        Dim wrongCenterY As New ArcSegment2D(
            New PointD(10.0R, 21.0R),
            5.0R,
            Math.PI / 2.0R,
            Math.PI,
            False)

        Dim wrongRadius As New ArcSegment2D(
            center,
            6.0R,
            Math.PI / 2.0R,
            Math.PI,
            False)

        Dim wrongDirection As New ArcSegment2D(
            center,
            5.0R,
            Math.PI,
            Math.PI / 2.0R,
            True)

        Dim zeroSweepArc As New ArcSegment2D(
            center,
            5.0R,
            Math.PI / 2.0R,
            Math.PI / 2.0R,
            False)

        check("D.4 | Line replacing arc rejected",
              PrepareSplitManufacturingGeometry(
                  arcFeature,
                  New List(Of IPathSegment) From {
                      firstArc,
                      secondLine
                  },
                  400) Is Nothing)

        check("D.4 | Mismatched center X rejected",
              PrepareSplitManufacturingGeometry(
                  arcFeature,
                  New List(Of IPathSegment) From {
                      firstArc,
                      wrongCenterX
                  },
                  400) Is Nothing)

        check("D.4 | Mismatched center Y rejected",
              PrepareSplitManufacturingGeometry(
                  arcFeature,
                  New List(Of IPathSegment) From {
                      firstArc,
                      wrongCenterY
                  },
                  400) Is Nothing)

        check("D.4 | Mismatched radius rejected",
              PrepareSplitManufacturingGeometry(
                  arcFeature,
                  New List(Of IPathSegment) From {
                      firstArc,
                      wrongRadius
                  },
                  400) Is Nothing)

        check("D.4 | Mismatched direction rejected",
              PrepareSplitManufacturingGeometry(
                  arcFeature,
                  New List(Of IPathSegment) From {
                      firstArc,
                      wrongDirection
                  },
                  400) Is Nothing)

        check("D.4 | Zero-sweep replacement rejected",
              PrepareSplitManufacturingGeometry(
                  arcFeature,
                  New List(Of IPathSegment) From {
                      firstArc,
                      zeroSweepArc
                  },
                  400) Is Nothing)

        check("D.4 | Missing arc replacement rejected",
              PrepareSplitManufacturingGeometry(
                  arcFeature,
                  New List(Of IPathSegment) From {
                      firstArc,
                      Nothing
                  },
                  400) Is Nothing)

        Dim zeroSweepPath As New Path2D()

        zeroSweepPath.Add(zeroSweepArc)

        Dim zeroSweepFeature As New ContourFeature With {
            .ID = 300,
            .Path = zeroSweepPath
        }

        check("D.4 | Zero-sweep original rejected",
              PrepareSplitManufacturingGeometry(
                  zeroSweepFeature,
                  New List(Of IPathSegment) From {
                      firstArc,
                      secondArc
                  },
                  400) Is Nothing)

        Dim circleSegment As New ArcSegment2D(
            center,
            5.0R,
            0.0R,
            2.0R * Math.PI,
            False)

        Dim circlePath As New Path2D()

        circlePath.Add(circleSegment)

        Dim circleFeature As New ContourFeature With {
            .ID = 500,
            .Path = circlePath,
            .IsLogicallyClosed = True
        }

        Dim thirdArc As New ArcSegment2D(
            center,
            5.0R,
            Math.PI,
            2.0R * Math.PI,
            False)

        check("D.4 | Three circle replacements rejected",
              PrepareSplitManufacturingGeometry(
                  circleFeature,
                  New List(Of IPathSegment) From {
                      firstArc,
                      secondArc,
                      thirdArc
                  },
                  600) Is Nothing)

        check("D.4 | Original circle path preserved",
              Object.ReferenceEquals(
                  circleFeature.Path,
                  circlePath))

        check("D.4 | Original circle segment preserved",
              circlePath.Segments.Count() = 1 AndAlso
              Object.ReferenceEquals(
                  circlePath.Segments.First(),
                  circleSegment))

        check("D.4 | Original circle remains closed",
              circleFeature.IsLogicallyClosed AndAlso
              circlePath.IsClosed)

        check("D.4 | Original arc path preserved",
              Object.ReferenceEquals(
                  arcFeature.Path,
                  originalArcPath))

        check("D.4 | Original arc segment preserved",
              originalArcPath.Segments.Count() = 1 AndAlso
              Object.ReferenceEquals(
                  originalArcPath.Segments.First(),
                  originalArc))

        '========================================================
        ' Group D.5 - Feature ID allocation boundaries.
        '========================================================

        Debug.WriteLine(
            "--- D.5 Feature ID Allocation Boundaries ---")

        check("D.5 | Zero next feature ID rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  validSegments,
                  0) Is Nothing)

        check("D.5 | Negative next feature ID rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  validSegments,
                  -1) Is Nothing)

        check("D.5 | Next ID below original rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  validSegments,
                  99) Is Nothing)

        check("D.5 | Next ID equals original rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  validSegments,
                  100) Is Nothing)

        Dim threeSegments As New List(Of IPathSegment) From {
            New LineSegment2D(
                New PointD(0.0R, 0.0R),
                New PointD(4.0R, 0.0R)),
            New LineSegment2D(
                New PointD(4.0R, 0.0R),
                New PointD(8.0R, 0.0R)),
            New LineSegment2D(
                New PointD(8.0R, 0.0R),
                New PointD(12.0R, 0.0R))
        }

        check("D.5 | Integer overflow rejected",
              PrepareSplitManufacturingGeometry(
                  original,
                  threeSegments,
                  Integer.MaxValue) Is Nothing)

        Dim maximumTwo As List(Of ContourFeature) =
            PrepareSplitManufacturingGeometry(
                original,
                validSegments,
                Integer.MaxValue)

        check("D.5 | Two segments at maximum ID accepted",
              maximumTwo IsNot Nothing AndAlso
              maximumTwo.Count = 2)

        check("D.5 | Two segments retain original ID",
              maximumTwo IsNot Nothing AndAlso
              maximumTwo.Count = 2 AndAlso
              maximumTwo(0).ID = 100)

        check("D.5 | Maximum new ID allocated correctly",
              maximumTwo IsNot Nothing AndAlso
              maximumTwo.Count = 2 AndAlso
              maximumTwo(1).ID = Integer.MaxValue)

        Dim maximumThree As List(Of ContourFeature) =
            PrepareSplitManufacturingGeometry(
                original,
                threeSegments,
                Integer.MaxValue - 1)

        check("D.5 | Three segments at maximum boundary accepted",
              maximumThree IsNot Nothing AndAlso
              maximumThree.Count = 3)

        check("D.5 | Three segments retain original ID",
              maximumThree IsNot Nothing AndAlso
              maximumThree.Count = 3 AndAlso
              maximumThree(0).ID = 100)

        check("D.5 | Penultimate ID allocated correctly",
              maximumThree IsNot Nothing AndAlso
              maximumThree.Count = 3 AndAlso
              maximumThree(1).ID = Integer.MaxValue - 1)

        check("D.5 | Final maximum ID allocated correctly",
              maximumThree IsNot Nothing AndAlso
              maximumThree.Count = 3 AndAlso
              maximumThree(2).ID = Integer.MaxValue)

        check("D.5 | Boundary feature IDs remain unique",
              maximumThree IsNot Nothing AndAlso
              maximumThree.Select(
                  Function(feature) feature.ID).
                  Distinct().Count() = 3)

        '========================================================
        ' Group D.6 - Original feature preservation.
        '========================================================

        Debug.WriteLine(
            "--- D.6 Original Feature Preservation ---")

        check("D.6 | Original ID unchanged",
              original.ID = 100)

        check("D.6 | Original description unchanged",
              original.Description =
              "Original Manufacturing Line")

        check("D.6 | Original feature type unchanged",
              original.FeatureType =
              MachiningFeatureType.Profile)

        check("D.6 | Original tool unchanged",
              original.ToolSetupMemberID = 25)

        check("D.6 | Original overlap unchanged",
              original.OverLap = 0.125R)

        check("D.6 | Original DOff unchanged",
              original.DOff = 2)

        check("D.6 | Original index angle unchanged",
              original.ToolIndexAngle.HasValue AndAlso
              original.ToolIndexAngle.Value = 37.5R)

        check("D.6 | Original path reference unchanged",
              Object.ReferenceEquals(
                  original.Path,
                  originalPath))

        check("D.6 | Original segment count unchanged",
              originalPath.Segments.Count() = 1)

        check("D.6 | Original segment reference unchanged",
              Object.ReferenceEquals(
                  originalPath.Segments.First(),
                  originalLine))

        check("D.6 | Original start unchanged",
              originalLine.StartPointD.X = 0.0R AndAlso
              originalLine.StartPointD.Y = 0.0R)

        check("D.6 | Original end unchanged",
              originalLine.EndPointD.X = 12.0R AndAlso
              originalLine.EndPointD.Y = 0.0R)

        check("D.6 | Original length unchanged",
              originalLine.Length = 12.0R)

        check("D.6 | Original logical closure unchanged",
              Not original.IsLogicallyClosed)

        check("D.6 | Original selection unchanged",
              original.IsSelected)

        check("D.6 | Original hover unchanged",
              original.IsHovered)

        '========================================================
        ' Group D.7 - Recovery following rejected inputs.
        '========================================================

        Debug.WriteLine(
            "--- D.7 Recovery Following Rejection ---")

        Dim recoveredLines As List(Of ContourFeature) =
            PrepareSplitManufacturingGeometry(
                original,
                validSegments,
                200)

        check("D.7 | Valid line construction succeeds",
              recoveredLines IsNot Nothing AndAlso
              recoveredLines.Count = 2)

        check("D.7 | Recovered line IDs correct",
              recoveredLines IsNot Nothing AndAlso
              recoveredLines.Count = 2 AndAlso
              recoveredLines(0).ID = 100 AndAlso
              recoveredLines(1).ID = 200)

        check("D.7 | Recovered line geometry correct",
              recoveredLines IsNot Nothing AndAlso
              recoveredLines.Count = 2 AndAlso
              Object.ReferenceEquals(
                  recoveredLines(0).Path.Segments.First(),
                  firstLine) AndAlso
              Object.ReferenceEquals(
                  recoveredLines(1).Path.Segments.First(),
                  secondLine))

        Dim recoveredArcs As List(Of ContourFeature) =
            PrepareSplitManufacturingGeometry(
                arcFeature,
                New List(Of IPathSegment) From {
                    firstArc,
                    secondArc
                },
                400)

        check("D.7 | Valid arc construction succeeds",
              recoveredArcs IsNot Nothing AndAlso
              recoveredArcs.Count = 2)

        check("D.7 | Recovered arc IDs correct",
              recoveredArcs IsNot Nothing AndAlso
              recoveredArcs.Count = 2 AndAlso
              recoveredArcs(0).ID = 300 AndAlso
              recoveredArcs(1).ID = 400)

        Dim firstHalfCircle As New ArcSegment2D(
            center,
            5.0R,
            0.0R,
            Math.PI,
            False)

        Dim recoveredCircle As List(Of ContourFeature) =
            PrepareSplitManufacturingGeometry(
                circleFeature,
                New List(Of IPathSegment) From {
                    firstHalfCircle,
                    thirdArc
                },
                600)

        check("D.7 | Valid circle construction succeeds",
              recoveredCircle IsNot Nothing AndAlso
              recoveredCircle.Count = 2)

        check("D.7 | Recovered circle IDs correct",
              recoveredCircle IsNot Nothing AndAlso
              recoveredCircle.Count = 2 AndAlso
              recoveredCircle(0).ID = 500 AndAlso
              recoveredCircle(1).ID = 600)

        check("D.7 | Recovered circle arcs logically open",
              recoveredCircle IsNot Nothing AndAlso
              recoveredCircle.Count = 2 AndAlso
              Not recoveredCircle(0).IsLogicallyClosed AndAlso
              Not recoveredCircle(1).IsLogicallyClosed)

        Debug.WriteLine("------------------------------------")
        Debug.WriteLine("Passed: " & passed.ToString())
        Debug.WriteLine("Failed: " & failed.ToString())
        Debug.WriteLine("====================================")

    End Sub

    Public Sub TestSplitManufacturingPathLines()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Debug.WriteLine("")
        Debug.WriteLine(
            "SPLIT MANUFACTURING PATH - GROUP A")

        For Each closedPath As Boolean In {False, True}

            For Each reverseDirection As Boolean In {False, True}

                For Each targetIndex As Integer In {0, 1, 2, 3}

                    For Each splitCount As Integer In {1, 2, 3}

                        Dim points As New List(Of PointD) From {
                            New PointD(0.0R, 0.0R),
                            New PointD(10.0R, 0.0R),
                            New PointD(10.0R, 10.0R),
                            New PointD(0.0R, 10.0R)
                        }

                        If closedPath Then

                            points.Add(
                                New PointD(0.0R, 0.0R))

                        Else

                            points.Add(
                                New PointD(-10.0R, 10.0R))

                        End If

                        If reverseDirection Then
                            points.Reverse()
                        End If

                        Dim source As New Path2D()

                        For i As Integer = 0 To points.Count - 2

                            source.Add(
                                New LineSegment2D(
                                    points(i),
                                    points(i + 1)))

                        Next

                        Dim originalSegments =
                            source.Segments.ToList()

                        Dim target As LineSegment2D =
                            DirectCast(
                                originalSegments(targetIndex),
                                LineSegment2D)

                        Dim splitLocations As New List(
                            Of (X As Double, Y As Double))

                        For i As Integer = 1 To splitCount

                            Dim fraction As Double =
                                CDbl(i) / CDbl(splitCount + 1)

                            Dim x As Double =
                                target.StartPointD.X +
                                (target.EndPointD.X -
                                 target.StartPointD.X) * fraction

                            Dim y As Double =
                                target.StartPointD.Y +
                                (target.EndPointD.Y -
                                 target.StartPointD.Y) * fraction

                            splitLocations.Add((x, y))

                        Next

                        Dim builtSegments As List(
                            Of LineSegment2D) = Nothing

                        Dim built As Boolean =
                            Geometry2D.TryBuildLineSplitSegments(
                                target.StartPointD.X,
                                target.StartPointD.Y,
                                target.EndPointD.X,
                                target.EndPointD.Y,
                                splitLocations,
                                builtSegments)

                        Dim checks As New List(
                            Of (Description As String,
                                Success As Boolean))

                        checks.Add((
                            "Split solution constructed",
                            built AndAlso builtSegments IsNot Nothing))

                        If built AndAlso builtSegments IsNot Nothing Then

                            Dim replacements As New List(
                                Of IPathSegment)

                            For Each segment As LineSegment2D In
                                builtSegments

                                replacements.Add(segment)

                            Next

                            Dim result As Path2D =
                                PrepareSplitManufacturingPath(
                                    source,
                                    targetIndex,
                                    replacements)

                            checks.Add((
                                "Replacement path constructed",
                                result IsNot Nothing))

                            If result IsNot Nothing Then

                                Dim resultSegments =
                                    result.Segments.ToList()

                                checks.Add((
                                    "New path reference",
                                    Not Object.ReferenceEquals(
                                        source, result)))

                                checks.Add((
                                    "Correct segment count",
                                    resultSegments.Count =
                                    originalSegments.Count +
                                    splitCount))

                                checks.Add((
                                    "Original path count preserved",
                                    source.Segments.Count() = 4))

                                checks.Add((
                                    "Geometric closure preserved",
                                    result.IsClosed = source.IsClosed))

                                Dim originalLength As Double = 0.0R
                                Dim resultLength As Double = 0.0R

                                For Each segment As IPathSegment In
                                    originalSegments

                                    originalLength += segment.Length

                                Next

                                For Each segment As IPathSegment In
                                    resultSegments

                                    resultLength += segment.Length

                                Next

                                checks.Add((
                                    "Combined path length preserved",
                                    Math.Abs(
                                        originalLength -
                                        resultLength) <= 0.000000001R))

                                Dim originalUnchanged As Boolean = True

                                Dim currentOriginal =
                                    source.Segments.ToList()

                                If currentOriginal.Count <>
                                   originalSegments.Count Then

                                    originalUnchanged = False

                                Else

                                    For i As Integer = 0 To originalSegments.Count - 1

                                        If Not Object.ReferenceEquals(
                                            originalSegments(i),
                                            currentOriginal(i)) Then

                                            originalUnchanged = False

                                        End If

                                    Next

                                End If

                                checks.Add((
                                    "Original segment references preserved",
                                    originalUnchanged))

                                Dim expectedCount As Integer =
                                    originalSegments.Count + splitCount

                                If resultSegments.Count =
                                   expectedCount Then

                                    Dim resultIndex As Integer = 0

                                    For i As Integer = 0 To originalSegments.Count - 1

                                        If i = targetIndex Then

                                            For j As Integer = 0 To replacements.Count - 1

                                                checks.Add((
                                                    "Replacement segment order",
                                                    Object.ReferenceEquals(
                                                        replacements(j),
                                                        resultSegments(
                                                            resultIndex))))

                                                resultIndex += 1

                                            Next

                                        Else

                                            checks.Add((
                                                "Unaffected segment reference",
                                                Object.ReferenceEquals(
                                                    originalSegments(i),
                                                    resultSegments(
                                                        resultIndex))))

                                            resultIndex += 1

                                        End If

                                    Next

                                    Dim continuous As Boolean = True

                                    For i As Integer = 0 To resultSegments.Count - 2

                                        Dim endPoint As PointD =
                                            resultSegments(i).EndPointD

                                        Dim startPoint As PointD =
                                            resultSegments(i + 1).StartPointD

                                        If Math.Abs(
                                            endPoint.X - startPoint.X) >
                                            0.000000001R OrElse
                                           Math.Abs(
                                            endPoint.Y - startPoint.Y) >
                                            0.000000001R Then

                                            continuous = False

                                        End If

                                    Next

                                    checks.Add((
                                        "Path continuity preserved",
                                        continuous))

                                End If

                            End If

                        End If

                        Dim caseDescription As String =
                            $"Closed={closedPath}, " &
                            $"Reversed={reverseDirection}, " &
                            $"Target={targetIndex}, " &
                            $"Splits={splitCount}"

                        For Each check In checks

                            If check.Success Then

                                passed += 1

                                Debug.WriteLine(
                                    $"PASS: {caseDescription} - " &
                                    check.Description)

                            Else

                                failed += 1

                                Debug.WriteLine(
                                    $"FAIL: {caseDescription} - " &
                                    check.Description)

                            End If

                        Next

                    Next

                Next

            Next

        Next

        Debug.WriteLine("")
        Debug.WriteLine(
            "SPLIT MANUFACTURING PATH - GROUP A SUMMARY")

        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("")

    End Sub

    Public Sub TestSplitManufacturingPathArcs()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Const tolerance As Double = 0.000000001R
        Const degreesToRadians As Double = Math.PI / 180.0R

        Debug.WriteLine("")
        Debug.WriteLine(
            "SPLIT MANUFACTURING PATH - GROUP B")

        For Each closedPath As Boolean In {False, True}

            For Each isClockwise As Boolean In {False, True}

                For Each startDegrees As Double In
                    {0.0R, 45.0R, 350.0R, -30.0R}

                    For Each sweepDegrees As Double In
                        {30.0R, 90.0R, 180.0R, 270.0R}

                        For Each radius As Double In
                            {0.5R, 5.0R, 25.0R}

                            For Each splitCount As Integer In
                                {1, 2, 3}

                                Dim direction As Double =
                                    If(isClockwise, -1.0R, 1.0R)

                                Dim startAngle As Double =
                                    startDegrees * degreesToRadians

                                Dim sweep As Double =
                                    sweepDegrees * degreesToRadians

                                Dim endAngle As Double =
                                    startAngle + direction * sweep

                                Dim center As New PointD(
                                    20.0R, 30.0R)

                                Dim target As New ArcSegment2D(
                                    center,
                                    radius,
                                    startAngle,
                                    endAngle,
                                    isClockwise)

                                Dim startPoint As PointD =
                                    target.StartPointD

                                Dim endPoint As PointD =
                                    target.EndPointD

                                Dim precedingPoint As New PointD(
                                    startPoint.X - 10.0R,
                                    startPoint.Y - 5.0R)

                                Dim followingPoint As New PointD(
                                    endPoint.X + 10.0R,
                                    endPoint.Y + 5.0R)

                                '--------------------------------
                                ' Construct mixed Line/Arc path.
                                '--------------------------------

                                Dim precedingLine As New LineSegment2D(
                                    precedingPoint,
                                    startPoint)

                                Dim followingLine As New LineSegment2D(
                                    endPoint,
                                    followingPoint)

                                Dim source As New Path2D()

                                source.Add(precedingLine)
                                source.Add(target)
                                source.Add(followingLine)

                                If closedPath Then

                                    source.Add(
                                        New LineSegment2D(
                                            followingPoint,
                                            precedingPoint))

                                End If

                                Dim originalSegments =
                                    source.Segments.ToList()

                                Dim originalClosure As Boolean =
                                    source.IsClosed

                                '--------------------------------
                                ' Calculate ordered split points.
                                '--------------------------------

                                Dim splitLocations As New List(
                                    Of (X As Double, Y As Double))

                                For i As Integer = 1 To splitCount

                                    Dim fraction As Double =
                                        CDbl(i) /
                                        CDbl(splitCount + 1)

                                    Dim angle As Double =
                                        startAngle +
                                        direction * sweep * fraction

                                    Dim x As Double =
                                        center.X +
                                        radius * Math.Cos(angle)

                                    Dim y As Double =
                                        center.Y +
                                        radius * Math.Sin(angle)

                                    splitLocations.Add((x, y))

                                Next

                                Dim builtSegments As List(
                                    Of ArcSegment2D) = Nothing

                                Dim built As Boolean =
                                    Geometry2D.TryBuildArcSplitSegments(
                                        center.X,
                                        center.Y,
                                        radius,
                                        startAngle,
                                        endAngle,
                                        isClockwise,
                                        splitLocations,
                                        builtSegments)

                                Dim checks As New List(
                                    Of (Description As String,
                                        Success As Boolean))

                                checks.Add((
                                    "Source closure correct",
                                    originalClosure = closedPath))

                                checks.Add((
                                    "Split solution constructed",
                                    built AndAlso
                                    builtSegments IsNot Nothing))

                                If built AndAlso
                                   builtSegments IsNot Nothing Then

                                    Dim replacements As New List(
                                        Of IPathSegment)

                                    For Each segment As ArcSegment2D In
                                        builtSegments

                                        replacements.Add(segment)

                                    Next

                                    Dim result As Path2D =
                                        PrepareSplitManufacturingPath(
                                            source,
                                            1,
                                            replacements)

                                    checks.Add((
                                        "Replacement path constructed",
                                        result IsNot Nothing))

                                    If result IsNot Nothing Then

                                        Dim resultSegments =
                                            result.Segments.ToList()

                                        checks.Add((
                                            "New path reference",
                                            Not Object.ReferenceEquals(
                                                source, result)))

                                        Dim expectedCount As Integer =
                                            originalSegments.Count +
                                            splitCount

                                        checks.Add((
                                            "Correct segment count",
                                            resultSegments.Count =
                                            expectedCount))

                                        checks.Add((
                                            "Geometric closure preserved",
                                            result.IsClosed =
                                            originalClosure))

                                        '------------------------
                                        ' Original path unchanged.
                                        '------------------------

                                        Dim currentOriginal =
                                            source.Segments.ToList()

                                        Dim originalUnchanged As Boolean =
                                            currentOriginal.Count =
                                            originalSegments.Count

                                        If originalUnchanged Then

                                            For i As Integer = 0 To originalSegments.Count - 1

                                                If Not Object.ReferenceEquals(
                                                    originalSegments(i),
                                                    currentOriginal(i)) Then

                                                    originalUnchanged = False

                                                End If

                                            Next

                                        End If

                                        checks.Add((
                                            "Original path preserved",
                                            originalUnchanged))

                                        checks.Add((
                                            "Original arc geometry preserved",
                                            target.CenterD.X = center.X AndAlso
                                            target.CenterD.Y = center.Y AndAlso
                                            target.Radius = radius AndAlso
                                            target.StartAngle = startAngle AndAlso
                                            target.EndAngle = endAngle AndAlso
                                            target.IsClockwise = isClockwise))

                                        '------------------------
                                        ' Combined path length.
                                        '------------------------

                                        Dim originalLength As Double = 0.0R
                                        Dim resultLength As Double = 0.0R

                                        For Each segment As IPathSegment In
                                            originalSegments

                                            originalLength += segment.Length

                                        Next

                                        For Each segment As IPathSegment In
                                            resultSegments

                                            resultLength += segment.Length

                                        Next

                                        checks.Add((
                                            "Combined path length preserved",
                                            Math.Abs(
                                                originalLength -
                                                resultLength) <= tolerance))

                                        If resultSegments.Count =
                                           expectedCount Then

                                            '--------------------
                                            ' Unaffected segments.
                                            '--------------------

                                            checks.Add((
                                                "Preceding line reference",
                                                Object.ReferenceEquals(
                                                    precedingLine,
                                                    resultSegments(0))))

                                            checks.Add((
                                                "Following line reference",
                                                Object.ReferenceEquals(
                                                    followingLine,
                                                    resultSegments(
                                                        replacements.Count + 1))))

                                            If closedPath Then

                                                checks.Add((
                                                    "Closing line reference",
                                                    Object.ReferenceEquals(
                                                        originalSegments(3),
                                                        resultSegments(
                                                            resultSegments.Count - 1))))

                                            End If

                                            '--------------------
                                            ' Replacement arcs.
                                            '--------------------

                                            Dim combinedArcLength As Double =
                                                0.0R

                                            Dim combinedSweep As Double =
                                                0.0R

                                            For i As Integer = 0 To replacements.Count - 1

                                                Dim resultArc As ArcSegment2D =
                                                    TryCast(
                                                        resultSegments(i + 1),
                                                        ArcSegment2D)

                                                checks.Add((
                                                    "Replacement arc type",
                                                    resultArc IsNot Nothing))

                                                If resultArc IsNot Nothing Then

                                                    checks.Add((
                                                        "Replacement arc reference",
                                                        Object.ReferenceEquals(
                                                            replacements(i),
                                                            resultArc)))

                                                    checks.Add((
                                                        "Arc center preserved",
                                                        resultArc.CenterD.X =
                                                        center.X AndAlso
                                                        resultArc.CenterD.Y =
                                                        center.Y))

                                                    checks.Add((
                                                        "Arc radius preserved",
                                                        resultArc.Radius =
                                                        radius))

                                                    checks.Add((
                                                        "Arc direction preserved",
                                                        resultArc.IsClockwise =
                                                        isClockwise))

                                                    checks.Add((
                                                        "Positive arc length",
                                                        resultArc.Length > 0.0R))

                                                    combinedArcLength +=
                                                        resultArc.Length

                                                    combinedSweep +=
                                                        Geometry2D.GetDirectedArcSweep(
                                                            resultArc.StartAngle,
                                                            resultArc.EndAngle,
                                                            resultArc.IsClockwise)

                                                End If

                                            Next

                                            checks.Add((
                                                "Combined arc length preserved",
                                                Math.Abs(
                                                    combinedArcLength -
                                                    target.Length) <= tolerance))

                                            checks.Add((
                                                "Combined arc sweep preserved",
                                                Math.Abs(
                                                    combinedSweep -
                                                    sweep) <= tolerance))

                                            '--------------------
                                            ' External endpoints.
                                            '--------------------

                                            Dim firstReplacement As IPathSegment =
                                                resultSegments(1)

                                            Dim lastReplacement As IPathSegment =
                                                resultSegments(replacements.Count)

                                            checks.Add((
                                                "Original start point preserved",
                                                Math.Abs(
                                                    firstReplacement.StartPointD.X -
                                                    startPoint.X) <= tolerance AndAlso
                                                Math.Abs(
                                                    firstReplacement.StartPointD.Y -
                                                    startPoint.Y) <= tolerance))

                                            checks.Add((
                                                "Original end point preserved",
                                                Math.Abs(
                                                    lastReplacement.EndPointD.X -
                                                    endPoint.X) <= tolerance AndAlso
                                                Math.Abs(
                                                    lastReplacement.EndPointD.Y -
                                                    endPoint.Y) <= tolerance))

                                            '--------------------
                                            ' Path continuity.
                                            '--------------------

                                            Dim continuous As Boolean = True

                                            For i As Integer = 0 To resultSegments.Count - 2

                                                Dim p1 As PointD =
                                                    resultSegments(i).EndPointD

                                                Dim p2 As PointD =
                                                    resultSegments(i + 1).StartPointD

                                                If Math.Abs(p1.X - p2.X) >
                                                   tolerance OrElse
                                                   Math.Abs(p1.Y - p2.Y) >
                                                   tolerance Then

                                                    continuous = False

                                                End If

                                            Next

                                            If closedPath Then

                                                Dim p1 As PointD =
                                                    resultSegments(
                                                        resultSegments.Count - 1).
                                                        EndPointD

                                                Dim p2 As PointD =
                                                    resultSegments(0).StartPointD

                                                If Math.Abs(p1.X - p2.X) >
                                                   tolerance OrElse
                                                   Math.Abs(p1.Y - p2.Y) >
                                                   tolerance Then

                                                    continuous = False

                                                End If

                                            End If

                                            checks.Add((
                                                "Path continuity preserved",
                                                continuous))

                                        End If

                                    End If

                                End If

                                Dim caseDescription As String =
                                    $"Closed={closedPath}, " &
                                    $"CW={isClockwise}, " &
                                    $"Start={startDegrees}, " &
                                    $"Sweep={sweepDegrees}, " &
                                    $"Radius={radius}, " &
                                    $"Splits={splitCount}"

                                For Each check In checks

                                    If check.Success Then

                                        passed += 1

                                        Debug.WriteLine(
                                            $"PASS: {caseDescription} - " &
                                            check.Description)

                                    Else

                                        failed += 1

                                        Debug.WriteLine(
                                            $"FAIL: {caseDescription} - " &
                                            check.Description)

                                    End If

                                Next

                            Next

                        Next

                    Next

                Next

            Next

        Next

        Debug.WriteLine("")
        Debug.WriteLine(
            "SPLIT MANUFACTURING PATH - GROUP B SUMMARY")

        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("")

    End Sub

    Public Sub TestSplitManufacturingPathCircles()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Const tolerance As Double = 0.000000001R
        Const degreesToRadians As Double = Math.PI / 180.0R

        Debug.WriteLine("")
        Debug.WriteLine(
            "SPLIT MANUFACTURING PATH - GROUP C1")

        For Each closedPath As Boolean In {False, True}

            For Each isClockwise As Boolean In {False, True}

                For Each radius As Double In {0.5R, 5.0R, 25.0R}

                    For Each splitDegrees As Double In {30.0R, 90.0R, 180.0R, 270.0R, 330.0R}

                        Dim center As New PointD(
                            20.0R, 30.0R)

                        Dim direction As Double =
                            If(isClockwise, -1.0R, 1.0R)

                        Dim target As New ArcSegment2D(
                            center,
                            radius,
                            0.0R,
                            direction * 2.0R * Math.PI,
                            isClockwise)

                        Dim seam As PointD =
                            target.StartPointD

                        Dim precedingPoint As New PointD(
                            seam.X + 10.0R,
                            seam.Y - 5.0R)

                        Dim followingPoint As New PointD(
                            seam.X + 10.0R,
                            seam.Y + 5.0R)

                        Dim precedingLine As New LineSegment2D(
                            precedingPoint,
                            seam)

                        Dim followingLine As New LineSegment2D(
                            seam,
                            followingPoint)

                        Dim source As New Path2D()

                        source.Add(precedingLine)
                        source.Add(target)
                        source.Add(followingLine)

                        If closedPath Then

                            source.Add(
                                New LineSegment2D(
                                    followingPoint,
                                    precedingPoint))

                        End If

                        Dim originalSegments =
                            source.Segments.ToList()

                        Dim originalClosure As Boolean =
                            source.IsClosed

                        '--------------------------------
                        ' Prepare seam-preserving locations.
                        '--------------------------------

                        Dim angle As Double =
                            direction *
                            splitDegrees *
                            degreesToRadians

                        Dim splitX As Double =
                            center.X +
                            radius * Math.Cos(angle)

                        Dim splitY As Double =
                            center.Y +
                            radius * Math.Sin(angle)

                        Dim splitLocations As New List(
                            Of (X As Double, Y As Double)) From {
                                (splitX, splitY)
                            }

                        Dim preparedLocations As List(
                            Of (X As Double, Y As Double)) = Nothing

                        Dim prepared As Boolean =
                            Geometry2D.TryPrepareCircleSplitLocations(
                                center.X,
                                center.Y,
                                radius,
                                isClockwise,
                                splitLocations,
                                preparedLocations)

                        Dim checks As New List(
                            Of (Description As String,
                                Success As Boolean))

                        checks.Add((
                            "Source closure correct",
                            originalClosure = closedPath))

                        checks.Add((
                            "Circle locations prepared",
                            prepared AndAlso
                            preparedLocations IsNot Nothing))

                        If prepared AndAlso
                           preparedLocations IsNot Nothing Then

                            checks.Add((
                                "Exactly two split locations",
                                preparedLocations.Count = 2))

                            Dim builtSegments As List(
                                Of ArcSegment2D) = Nothing

                            Dim built As Boolean =
                                Geometry2D.TryBuildCircleSplitSegments(
                                    center.X,
                                    center.Y,
                                    radius,
                                    isClockwise,
                                    preparedLocations,
                                    builtSegments)

                            checks.Add((
                                "Circle split constructed",
                                built AndAlso
                                builtSegments IsNot Nothing))

                            If built AndAlso
                               builtSegments IsNot Nothing Then

                                checks.Add((
                                    "Exactly two replacement arcs",
                                    builtSegments.Count = 2))

                                Dim replacements As New List(
                                    Of IPathSegment)

                                For Each segment As ArcSegment2D In builtSegments

                                    replacements.Add(segment)

                                Next

                                Dim result As Path2D =
                                    PrepareSplitManufacturingPath(
                                        source,
                                        1,
                                        replacements)

                                checks.Add((
                                    "Replacement path constructed",
                                    result IsNot Nothing))

                                If result IsNot Nothing Then

                                    Dim resultSegments =
                                        result.Segments.ToList()

                                    checks.Add((
                                        "New path reference",
                                        Not Object.ReferenceEquals(
                                            source, result)))

                                    checks.Add((
                                        "Correct segment count",
                                        resultSegments.Count =
                                        originalSegments.Count + 1))

                                    checks.Add((
                                        "Geometric closure preserved",
                                        result.IsClosed =
                                        originalClosure))

                                    '------------------------
                                    ' Original path unchanged.
                                    '------------------------

                                    Dim currentOriginal =
                                        source.Segments.ToList()

                                    Dim originalUnchanged As Boolean =
                                        currentOriginal.Count =
                                        originalSegments.Count

                                    If originalUnchanged Then

                                        For i As Integer = 0 To originalSegments.Count - 1

                                            If Not Object.ReferenceEquals(
                                                originalSegments(i),
                                                currentOriginal(i)) Then

                                                originalUnchanged = False

                                            End If

                                        Next

                                    End If

                                    checks.Add((
                                        "Original path preserved",
                                        originalUnchanged))

                                    checks.Add((
                                        "Original circle preserved",
                                        target.CenterD.X = center.X AndAlso
                                        target.CenterD.Y = center.Y AndAlso
                                        target.Radius = radius AndAlso
                                        target.StartAngle = 0.0R AndAlso
                                        target.EndAngle =
                                        direction * 2.0R * Math.PI AndAlso
                                        target.IsClockwise = isClockwise))

                                    '------------------------
                                    ' Combined path length.
                                    '------------------------

                                    Dim originalLength As Double = 0.0R
                                    Dim resultLength As Double = 0.0R

                                    For Each segment As IPathSegment In originalSegments

                                        originalLength += segment.Length

                                    Next

                                    For Each segment As IPathSegment In resultSegments

                                        resultLength += segment.Length

                                    Next

                                    checks.Add((
                                        "Combined path length preserved",
                                        Math.Abs(
                                            originalLength -
                                            resultLength) <= tolerance))

                                    If resultSegments.Count =
                                       originalSegments.Count + 1 AndAlso
                                       replacements.Count = 2 Then

                                        checks.Add((
                                            "Preceding line reference",
                                            Object.ReferenceEquals(
                                                precedingLine,
                                                resultSegments(0))))

                                        checks.Add((
                                            "Following line reference",
                                            Object.ReferenceEquals(
                                                followingLine,
                                                resultSegments(3))))

                                        If closedPath Then

                                            checks.Add((
                                                "Closing line reference",
                                                Object.ReferenceEquals(
                                                    originalSegments(3),
                                                    resultSegments(4))))

                                        End If

                                        '--------------------
                                        ' Replacement arcs.
                                        '--------------------

                                        Dim combinedArcLength As Double = 0.0R
                                        Dim combinedSweep As Double = 0.0R

                                        For i As Integer = 0 To 1

                                            Dim resultArc As ArcSegment2D =
                                                TryCast(
                                                    resultSegments(i + 1),
                                                    ArcSegment2D)

                                            checks.Add((
                                                "Replacement arc type",
                                                resultArc IsNot Nothing))

                                            If resultArc IsNot Nothing Then

                                                checks.Add((
                                                    "Replacement arc reference",
                                                    Object.ReferenceEquals(
                                                        replacements(i),
                                                        resultArc)))

                                                checks.Add((
                                                    "Circle center preserved",
                                                    resultArc.CenterD.X =
                                                    center.X AndAlso
                                                    resultArc.CenterD.Y =
                                                    center.Y))

                                                checks.Add((
                                                    "Circle radius preserved",
                                                    resultArc.Radius =
                                                    radius))

                                                checks.Add((
                                                    "Circle direction preserved",
                                                    resultArc.IsClockwise =
                                                    isClockwise))

                                                checks.Add((
                                                    "Positive arc length",
                                                    resultArc.Length > 0.0R))

                                                combinedArcLength +=
                                                    resultArc.Length

                                                combinedSweep +=
                                                    Geometry2D.GetDirectedArcSweep(
                                                        resultArc.StartAngle,
                                                        resultArc.EndAngle,
                                                        resultArc.IsClockwise)

                                            End If

                                        Next

                                        checks.Add((
                                            "Circumference preserved",
                                            Math.Abs(
                                                combinedArcLength -
                                                2.0R * Math.PI * radius) <=
                                            tolerance))

                                        checks.Add((
                                            "Full circle sweep preserved",
                                            Math.Abs(
                                                combinedSweep -
                                                2.0R * Math.PI) <=
                                            tolerance))

                                        '--------------------
                                        ' Seam preservation.
                                        '--------------------

                                        Dim firstReplacement As IPathSegment =
                                            resultSegments(1)

                                        Dim lastReplacement As IPathSegment =
                                            resultSegments(2)

                                        checks.Add((
                                            "Original start seam preserved",
                                            Math.Abs(
                                                firstReplacement.StartPointD.X -
                                                seam.X) <= tolerance AndAlso
                                            Math.Abs(
                                                firstReplacement.StartPointD.Y -
                                                seam.Y) <= tolerance))

                                        checks.Add((
                                            "Original end seam preserved",
                                            Math.Abs(
                                                lastReplacement.EndPointD.X -
                                                seam.X) <= tolerance AndAlso
                                            Math.Abs(
                                                lastReplacement.EndPointD.Y -
                                                seam.Y) <= tolerance))

                                        checks.Add((
                                            "Requested split location preserved",
                                            Math.Abs(
                                                firstReplacement.EndPointD.X -
                                                splitX) <= tolerance AndAlso
                                            Math.Abs(
                                                firstReplacement.EndPointD.Y -
                                                splitY) <= tolerance))

                                        '--------------------
                                        ' Path continuity.
                                        '--------------------

                                        Dim continuous As Boolean = True

                                        For i As Integer = 0 To resultSegments.Count - 2

                                            Dim p1 As PointD =
                                                resultSegments(i).EndPointD

                                            Dim p2 As PointD =
                                                resultSegments(i + 1).StartPointD

                                            If Math.Abs(p1.X - p2.X) >
                                               tolerance OrElse
                                               Math.Abs(p1.Y - p2.Y) >
                                               tolerance Then

                                                continuous = False

                                            End If

                                        Next

                                        If closedPath Then

                                            Dim p1 As PointD =
                                                resultSegments(
                                                    resultSegments.Count - 1).
                                                    EndPointD

                                            Dim p2 As PointD =
                                                resultSegments(0).StartPointD

                                            If Math.Abs(p1.X - p2.X) >
                                               tolerance OrElse
                                               Math.Abs(p1.Y - p2.Y) >
                                               tolerance Then

                                                continuous = False

                                            End If

                                        End If

                                        checks.Add((
                                            "Path continuity preserved",
                                            continuous))

                                    End If

                                End If

                            End If

                        End If

                        Dim caseDescription As String =
                            $"Closed={closedPath}, " &
                            $"CW={isClockwise}, " &
                            $"Radius={radius}, " &
                            $"Split={splitDegrees}"

                        For Each check In checks

                            If check.Success Then

                                passed += 1

                                Debug.WriteLine(
                                    $"PASS: {caseDescription} - " &
                                    check.Description)

                            Else

                                failed += 1

                                Debug.WriteLine(
                                    $"FAIL: {caseDescription} - " &
                                    check.Description)

                            End If

                        Next

                    Next

                Next

            Next

        Next

        Debug.WriteLine("")
        Debug.WriteLine(
            "SPLIT MANUFACTURING PATH - GROUP C1 SUMMARY")

        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("")

    End Sub

    Public Sub TestSplitManufacturingPathCircleConnectivity()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Const tolerance As Double = 0.000000001R

        Debug.WriteLine("")
        Debug.WriteLine(
            "SPLIT MANUFACTURING PATH - GROUP C2")

        For Each isClockwise As Boolean In {False, True}

            For Each radius As Double In {0.5R, 5.0R, 25.0R}

                For Each precedingMode As Integer In {0, 1, 2, 3}

                    For Each followingMode As Integer In {0, 1, 2, 3}

                        '--------------------------------
                        ' Mode 0 = No adjacent segment.
                        ' Mode 1 = Disconnected segment.
                        ' Mode 2 = Connected to old seam.
                        ' Mode 3 = Connected to new seam.
                        '--------------------------------

                        If precedingMode = 0 AndAlso
                           followingMode = 0 Then

                            Continue For

                        End If

                        Dim center As New PointD(
                            20.0R, 30.0R)

                        Dim direction As Double =
                            If(isClockwise, -1.0R, 1.0R)

                        Dim target As New ArcSegment2D(
                            center,
                            radius,
                            0.0R,
                            direction * 2.0R * Math.PI,
                            isClockwise)

                        Dim oldSeam As PointD =
                            target.StartPointD

                        Dim splitLocations As New List(
                            Of (X As Double, Y As Double)) From {
                                (center.X, center.Y + radius),
                                (center.X, center.Y - radius)
                            }

                        Dim preparedLocations As List(
                            Of (X As Double, Y As Double)) = Nothing

                        Dim prepared As Boolean =
                            Geometry2D.TryPrepareCircleSplitLocations(
                                center.X,
                                center.Y,
                                radius,
                                isClockwise,
                                splitLocations,
                                preparedLocations)

                        Dim checks As New List(
                            Of (Description As String,
                                Success As Boolean))

                        checks.Add((
                            "Circle locations prepared",
                            prepared AndAlso
                            preparedLocations IsNot Nothing))

                        If prepared AndAlso
                           preparedLocations IsNot Nothing Then

                            Dim builtSegments As List(
                                Of ArcSegment2D) = Nothing

                            Dim built As Boolean =
                                Geometry2D.TryBuildCircleSplitSegments(
                                    center.X,
                                    center.Y,
                                    radius,
                                    isClockwise,
                                    preparedLocations,
                                    builtSegments)

                            checks.Add((
                                "Circle replacement constructed",
                                built AndAlso
                                builtSegments IsNot Nothing AndAlso
                                builtSegments.Count = 2))

                            If built AndAlso
                               builtSegments IsNot Nothing AndAlso
                               builtSegments.Count = 2 Then

                                Dim newSeam As PointD =
                                    builtSegments(0).StartPointD

                                checks.Add((
                                    "Replacement seam differs from original",
                                    Not Path2D.PointsEqual(
                                        oldSeam,
                                        newSeam)))

                                Dim source As New Path2D()

                                Dim precedingLine As LineSegment2D =
                                    Nothing

                                Dim followingLine As LineSegment2D =
                                    Nothing

                                '------------------------
                                ' Preceding segment.
                                '------------------------

                                If precedingMode <> 0 Then

                                    Dim precedingEnd As PointD

                                    Select Case precedingMode

                                        Case 1

                                            precedingEnd =
                                                New PointD(
                                                    center.X + radius + 10.0R,
                                                    center.Y - 10.0R)

                                        Case 2

                                            precedingEnd = oldSeam

                                        Case 3

                                            precedingEnd = newSeam

                                    End Select

                                    precedingLine =
                                        New LineSegment2D(
                                            New PointD(
                                                precedingEnd.X + 5.0R,
                                                precedingEnd.Y - 5.0R),
                                            precedingEnd)

                                    source.Add(precedingLine)

                                End If

                                Dim targetIndex As Integer =
                                    If(precedingMode = 0, 0, 1)

                                source.Add(target)

                                '------------------------
                                ' Following segment.
                                '------------------------

                                If followingMode <> 0 Then

                                    Dim followingStart As PointD

                                    Select Case followingMode

                                        Case 1

                                            followingStart =
                                                New PointD(
                                                    center.X + radius + 10.0R,
                                                    center.Y + 10.0R)

                                        Case 2

                                            followingStart = oldSeam

                                        Case 3

                                            followingStart = newSeam

                                    End Select

                                    followingLine =
                                        New LineSegment2D(
                                            followingStart,
                                            New PointD(
                                                followingStart.X + 5.0R,
                                                followingStart.Y + 5.0R))

                                    source.Add(followingLine)

                                End If

                                Dim originalSegments =
                                    source.Segments.ToList()

                                Dim originalClosure As Boolean =
                                    source.IsClosed

                                Dim replacements As New List(
                                    Of IPathSegment)

                                For Each segment As ArcSegment2D In builtSegments

                                    replacements.Add(segment)

                                Next

                                '------------------------
                                ' Determine expected result.
                                '------------------------

                                Dim expectedSuccess As Boolean =
                                    precedingMode <= 1 AndAlso
                                    followingMode <= 1

                                Dim result As Path2D =
                                    PrepareSplitManufacturingPath(
                                        source,
                                        targetIndex,
                                        replacements)

                                checks.Add((
                                    "Expected acceptance or rejection",
                                    (result IsNot Nothing) =
                                    expectedSuccess))

                                '------------------------
                                ' Source must remain unchanged
                                ' for acceptance and rejection.
                                '------------------------

                                Dim currentOriginal =
                                    source.Segments.ToList()

                                checks.Add((
                                    "Original segment count preserved",
                                    currentOriginal.Count =
                                    originalSegments.Count))

                                Dim originalUnchanged As Boolean =
                                    currentOriginal.Count =
                                    originalSegments.Count

                                If originalUnchanged Then

                                    For i As Integer = 0 To originalSegments.Count - 1

                                        If Not Object.ReferenceEquals(
                                            originalSegments(i),
                                            currentOriginal(i)) Then

                                            originalUnchanged = False

                                        End If

                                    Next

                                End If

                                checks.Add((
                                    "Original segment references preserved",
                                    originalUnchanged))

                                checks.Add((
                                    "Original closure preserved",
                                    source.IsClosed =
                                    originalClosure))

                                checks.Add((
                                    "Original circle geometry preserved",
                                    target.CenterD.X = center.X AndAlso
                                    target.CenterD.Y = center.Y AndAlso
                                    target.Radius = radius AndAlso
                                    target.StartAngle = 0.0R AndAlso
                                    target.EndAngle =
                                    direction * 2.0R * Math.PI AndAlso
                                    target.IsClockwise = isClockwise))

                                '------------------------
                                ' Validate accepted result.
                                '------------------------

                                If result IsNot Nothing Then

                                    Dim resultSegments =
                                        result.Segments.ToList()

                                    checks.Add((
                                        "New path reference",
                                        Not Object.ReferenceEquals(
                                            source,
                                            result)))

                                    checks.Add((
                                        "Correct replacement segment count",
                                        resultSegments.Count =
                                        originalSegments.Count + 1))

                                    checks.Add((
                                        "Path closure preserved",
                                        result.IsClosed =
                                        originalClosure))

                                    If resultSegments.Count =
                                       originalSegments.Count + 1 Then

                                        checks.Add((
                                            "First replacement reference",
                                            Object.ReferenceEquals(
                                                resultSegments(targetIndex),
                                                replacements(0))))

                                        checks.Add((
                                            "Second replacement reference",
                                            Object.ReferenceEquals(
                                                resultSegments(targetIndex + 1),
                                                replacements(1))))

                                        If precedingLine IsNot Nothing Then

                                            checks.Add((
                                                "Preceding segment preserved",
                                                Object.ReferenceEquals(
                                                    resultSegments(0),
                                                    precedingLine)))

                                            checks.Add((
                                                "Preceding contour boundary preserved",
                                                Not Path2D.PointsEqual(
                                                    precedingLine.EndPointD,
                                                    replacements(0).StartPointD)))

                                        End If

                                        If followingLine IsNot Nothing Then

                                            checks.Add((
                                                "Following segment preserved",
                                                Object.ReferenceEquals(
                                                    resultSegments(
                                                        resultSegments.Count - 1),
                                                    followingLine)))

                                            checks.Add((
                                                "Following contour boundary preserved",
                                                Not Path2D.PointsEqual(
                                                    replacements(1).EndPointD,
                                                    followingLine.StartPointD)))

                                        End If

                                    End If

                                    checks.Add((
                                        "Replacement circle internally connected",
                                        Path2D.PointsEqual(
                                            replacements(0).EndPointD,
                                            replacements(1).StartPointD)))

                                    checks.Add((
                                        "Replacement circle closed",
                                        Path2D.PointsEqual(
                                            replacements(1).EndPointD,
                                            replacements(0).StartPointD)))

                                    checks.Add((
                                        "Circumference preserved",
                                        Math.Abs(
                                            replacements(0).Length +
                                            replacements(1).Length -
                                            target.Length) <= tolerance))

                                End If

                            End If

                        End If

                        Dim caseDescription As String =
                            $"CW={isClockwise}, " &
                            $"Radius={radius}, " &
                            $"Preceding={precedingMode}, " &
                            $"Following={followingMode}"

                        For Each check In checks

                            If check.Success Then

                                passed += 1

                                Debug.WriteLine(
                                    $"PASS: {caseDescription} - " &
                                    check.Description)

                            Else

                                failed += 1

                                Debug.WriteLine(
                                    $"FAIL: {caseDescription} - " &
                                    check.Description)

                            End If

                        Next

                    Next

                Next

            Next

        Next

        Debug.WriteLine("")
        Debug.WriteLine(
            "SPLIT MANUFACTURING PATH - GROUP C2 SUMMARY")

        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("")

    End Sub

    Public Sub TestSplitManufacturingPathCircleClosure()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Const tolerance As Double = 0.000000001R

        Debug.WriteLine("")
        Debug.WriteLine(
            "SPLIT MANUFACTURING PATH - GROUP C3")

        For Each isClockwise As Boolean In {False, True}

            For Each radius As Double In {0.5R, 5.0R, 25.0R}

                For Each seamDegrees As Double In {0.0R, 45.0R, 90.0R, 180.0R, 270.0R}

                    For Each targetPosition As Integer In {0, 1, 2}

                        Dim center As New PointD(
                            20.0R, 30.0R)

                        Dim direction As Double =
                            If(isClockwise, -1.0R, 1.0R)

                        Dim startAngle As Double =
                            seamDegrees * Math.PI / 180.0R

                        Dim endAngle As Double =
                            startAngle +
                            direction * 2.0R * Math.PI

                        Dim target As New ArcSegment2D(
                            center,
                            radius,
                            startAngle,
                            endAngle,
                            isClockwise)

                        '--------------------------------
                        ' Independent closed contours.
                        '--------------------------------

                        Dim contourA As New ArcSegment2D(
                            New PointD(-100.0R, -100.0R),
                            10.0R,
                            0.0R,
                            2.0R * Math.PI,
                            False)

                        Dim contourB As New ArcSegment2D(
                            New PointD(100.0R, 100.0R),
                            15.0R,
                            0.0R,
                            -2.0R * Math.PI,
                            True)

                        Dim source As New Path2D()

                        Select Case targetPosition

                            Case 0

                                source.Add(target)
                                source.Add(contourA)
                                source.Add(contourB)

                            Case 1

                                source.Add(contourA)
                                source.Add(target)
                                source.Add(contourB)

                            Case 2

                                source.Add(contourA)
                                source.Add(contourB)
                                source.Add(target)

                        End Select

                        Dim originalSegments =
                            source.Segments.ToList()

                        Dim checks As New List(
                            Of (Description As String,
                                Success As Boolean))

                        checks.Add((
                            "Original path closed",
                            source.IsClosed))

                        '--------------------------------
                        ' Split at two noncanonical
                        ' circle locations.
                        '--------------------------------

                        Dim splitLocations As New List(
                            Of (X As Double, Y As Double)) From {
                                (center.X, center.Y + radius),
                                (center.X, center.Y - radius)
                            }

                        Dim preparedLocations As List(
                            Of (X As Double, Y As Double)) = Nothing

                        Dim prepared As Boolean =
                            Geometry2D.TryPrepareCircleSplitLocations(
                                center.X,
                                center.Y,
                                radius,
                                isClockwise,
                                splitLocations,
                                preparedLocations)

                        checks.Add((
                            "Split locations prepared",
                            prepared AndAlso
                            preparedLocations IsNot Nothing))

                        If prepared AndAlso
                           preparedLocations IsNot Nothing Then

                            Dim builtSegments As List(
                                Of ArcSegment2D) = Nothing

                            Dim built As Boolean =
                                Geometry2D.TryBuildCircleSplitSegments(
                                    center.X,
                                    center.Y,
                                    radius,
                                    isClockwise,
                                    preparedLocations,
                                    builtSegments)

                            checks.Add((
                                "Replacement arcs constructed",
                                built AndAlso
                                builtSegments IsNot Nothing AndAlso
                                builtSegments.Count = 2))

                            If built AndAlso
                               builtSegments IsNot Nothing AndAlso
                               builtSegments.Count = 2 Then

                                Dim replacements As New List(
                                    Of IPathSegment)

                                replacements.Add(builtSegments(0))
                                replacements.Add(builtSegments(1))

                                Dim result As Path2D =
                                    PrepareSplitManufacturingPath(
                                        source,
                                        targetPosition,
                                        replacements)

                                checks.Add((
                                    "Replacement accepted",
                                    result IsNot Nothing))

                                If result IsNot Nothing Then

                                    Dim resultSegments =
                                        result.Segments.ToList()

                                    checks.Add((
                                        "New path reference",
                                        Not Object.ReferenceEquals(
                                            source,
                                            result)))

                                    checks.Add((
                                        "Result contains four segments",
                                        resultSegments.Count = 4))

                                    checks.Add((
                                        "All contours remain closed",
                                        result.IsClosed))

                                    If resultSegments.Count = 4 Then

                                        checks.Add((
                                            "First replacement in correct position",
                                            Object.ReferenceEquals(
                                                resultSegments(targetPosition),
                                                replacements(0))))

                                        checks.Add((
                                            "Second replacement in correct position",
                                            Object.ReferenceEquals(
                                                resultSegments(targetPosition + 1),
                                                replacements(1))))

                                        '----------------
                                        ' Preserve all
                                        ' unaffected refs.
                                        '----------------

                                        For i As Integer = 0 To originalSegments.Count - 1

                                            If i = targetPosition Then
                                                Continue For
                                            End If

                                            Dim resultIndex As Integer =
                                                If(i < targetPosition,
                                                   i,
                                                   i + 1)

                                            checks.Add((
                                                $"Unaffected segment {i} preserved",
                                                Object.ReferenceEquals(
                                                    originalSegments(i),
                                                    resultSegments(resultIndex))))

                                        Next

                                    End If

                                    checks.Add((
                                        "Replacement arcs connected",
                                        Path2D.PointsEqual(
                                            replacements(0).EndPointD,
                                            replacements(1).StartPointD)))

                                    checks.Add((
                                        "Replacement circle closed",
                                        Path2D.PointsEqual(
                                            replacements(1).EndPointD,
                                            replacements(0).StartPointD)))

                                    checks.Add((
                                        "Circumference preserved",
                                        Math.Abs(
                                            replacements(0).Length +
                                            replacements(1).Length -
                                            target.Length) <= tolerance))

                                    Dim totalSweep As Double =
                                        Geometry2D.GetDirectedArcSweep(
                                            builtSegments(0).StartAngle,
                                            builtSegments(0).EndAngle,
                                            builtSegments(0).IsClockwise) +
                                        Geometry2D.GetDirectedArcSweep(
                                            builtSegments(1).StartAngle,
                                            builtSegments(1).EndAngle,
                                            builtSegments(1).IsClockwise)

                                    checks.Add((
                                        "Combined sweep preserved",
                                        Math.Abs(
                                            totalSweep -
                                            2.0R * Math.PI) <= tolerance))

                                    '--------------------
                                    ' Verify independent
                                    ' contour boundaries.
                                    '--------------------

                                    If resultSegments.Count = 4 Then

                                        Dim connectedBoundaries As Integer = 0

                                        For i As Integer = 0 To resultSegments.Count - 2

                                            If Path2D.PointsEqual(
                                                resultSegments(i).EndPointD,
                                                resultSegments(i + 1).StartPointD) Then

                                                connectedBoundaries += 1

                                            End If

                                        Next

                                        checks.Add((
                                            "Exactly one internal connection",
                                            connectedBoundaries = 1))

                                    End If

                                End If

                            End If

                        End If

                        '--------------------------------
                        ' Original path remains intact.
                        '--------------------------------

                        Dim currentOriginal =
                            source.Segments.ToList()

                        checks.Add((
                            "Original segment count preserved",
                            currentOriginal.Count = 3))

                        checks.Add((
                            "Original path remains closed",
                            source.IsClosed))

                        Dim originalUnchanged As Boolean =
                            currentOriginal.Count =
                            originalSegments.Count

                        If originalUnchanged Then

                            For i As Integer = 0 To originalSegments.Count - 1

                                If Not Object.ReferenceEquals(
                                    originalSegments(i),
                                    currentOriginal(i)) Then

                                    originalUnchanged = False

                                End If

                            Next

                        End If

                        checks.Add((
                            "Original references preserved",
                            originalUnchanged))

                        checks.Add((
                            "Original circle geometry preserved",
                            target.CenterD.X = center.X AndAlso
                            target.CenterD.Y = center.Y AndAlso
                            target.Radius = radius AndAlso
                            target.StartAngle = startAngle AndAlso
                            target.EndAngle = endAngle AndAlso
                            target.IsClockwise = isClockwise))

                        Dim caseDescription As String =
                            $"CW={isClockwise}, " &
                            $"Radius={radius}, " &
                            $"Seam={seamDegrees}, " &
                            $"Position={targetPosition}"

                        For Each check In checks

                            If check.Success Then

                                passed += 1

                                Debug.WriteLine(
                                    $"PASS: {caseDescription} - " &
                                    check.Description)

                            Else

                                failed += 1

                                Debug.WriteLine(
                                    $"FAIL: {caseDescription} - " &
                                    check.Description)

                            End If

                        Next

                    Next

                Next

            Next

        Next

        Debug.WriteLine("")
        Debug.WriteLine(
            "SPLIT MANUFACTURING PATH - GROUP C3 SUMMARY")

        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("")

    End Sub

    Public Sub TestSplitManufacturingContourPath()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Debug.WriteLine("")
        Debug.WriteLine(
            "SPLIT MANUFACTURING PATH - GROUP D")

        For Each isClosed As Boolean In {False, True}

            For Each isLogicallyClosed As Boolean In {False, True}

                For Each isSelected As Boolean In {False, True}

                    For Each isHovered As Boolean In {False, True}

                        For Each indexAngle As Double? In New Double?() {Nothing, 0.0R, 45.0R, 90.0R, 270.0R}

                            For Each targetIndex As Integer In {0, 1, 2}

                                '--------------------------------
                                ' Construct original path.
                                '--------------------------------

                                Dim source As New Path2D()

                                source.Add(
                                    New LineSegment2D(
                                        New PointD(0.0R, 0.0R),
                                        New PointD(10.0R, 0.0R)))

                                source.Add(
                                    New LineSegment2D(
                                        New PointD(10.0R, 0.0R),
                                        New PointD(10.0R, 10.0R)))

                                source.Add(
                                    New LineSegment2D(
                                        New PointD(10.0R, 10.0R),
                                        New PointD(0.0R, 10.0R)))

                                If isClosed Then

                                    source.Add(
                                        New LineSegment2D(
                                            New PointD(0.0R, 10.0R),
                                            New PointD(0.0R, 0.0R)))

                                End If

                                '--------------------------------
                                ' Construct manufacturing contour.
                                '--------------------------------

                                Dim contour As New ContourFeature With {
                                    .ID = 125,
                                    .Description = "Split Group D",
                                    .ToolSetupMemberID = 37,
                                    .OverLap = 0.125R,
                                    .DOff = 2,
                                    .ToolIndexAngle = indexAngle,
                                    .IsLogicallyClosed = isLogicallyClosed,
                                    .IsSelected = isSelected,
                                    .IsHovered = isHovered,
                                    .Path = source
                                }

                                Dim originalFeatureType =
                                    contour.FeatureType

                                Dim originalSegments =
                                    source.Segments.ToList()

                                Dim target As LineSegment2D =
                                    DirectCast(
                                        originalSegments(targetIndex),
                                        LineSegment2D)

                                Dim originalStart As PointD =
                                    target.StartPointD

                                Dim originalEnd As PointD =
                                    target.EndPointD

                                Dim midpoint As New PointD(
                                    (originalStart.X + originalEnd.X) / 2.0R,
                                    (originalStart.Y + originalEnd.Y) / 2.0R)

                                Dim replacements As New List(
                                    Of IPathSegment) From {
                                        New LineSegment2D(
                                            originalStart,
                                            midpoint),
                                        New LineSegment2D(
                                            midpoint,
                                            originalEnd)
                                    }

                                Dim checks As New List(
                                    Of (Description As String,
                                        Success As Boolean))

                                checks.Add((
                                    "Original geometric closure",
                                    source.IsClosed = isClosed))

                                '--------------------------------
                                ' Prepare replacement path.
                                '--------------------------------

                                Dim result As Path2D =
                                    PrepareSplitManufacturingContourPath(
                                        contour,
                                        targetIndex,
                                        replacements)

                                checks.Add((
                                    "Replacement path prepared",
                                    result IsNot Nothing))

                                '--------------------------------
                                ' Verify contour metadata.
                                '--------------------------------

                                checks.Add((
                                    "Feature ID preserved",
                                    contour.ID = 125))

                                checks.Add((
                                    "Description preserved",
                                    contour.Description =
                                    "Split Group D"))

                                checks.Add((
                                    "Feature type preserved",
                                    contour.FeatureType =
                                    originalFeatureType))

                                checks.Add((
                                    "Tool setup member preserved",
                                    contour.ToolSetupMemberID = 37))

                                checks.Add((
                                    "Overlap preserved",
                                    contour.OverLap = 0.125R))

                                checks.Add((
                                    "DOff preserved",
                                    contour.DOff = 2))

                                checks.Add((
                                    "Tool index angle preserved",
                                    Nullable.Equals(
                                        contour.ToolIndexAngle,
                                        indexAngle)))

                                checks.Add((
                                    "Logical closure preserved",
                                    contour.IsLogicallyClosed =
                                    isLogicallyClosed))

                                checks.Add((
                                    "Selection state preserved",
                                    contour.IsSelected =
                                    isSelected))

                                checks.Add((
                                    "Hover state preserved",
                                    contour.IsHovered =
                                    isHovered))

                                checks.Add((
                                    "Original path reference preserved",
                                    Object.ReferenceEquals(
                                        contour.Path,
                                        source)))

                                '--------------------------------
                                ' Verify original path integrity.
                                '--------------------------------

                                Dim currentOriginal =
                                    source.Segments.ToList()

                                checks.Add((
                                    "Original segment count preserved",
                                    currentOriginal.Count =
                                    originalSegments.Count))

                                checks.Add((
                                    "Original geometric closure preserved",
                                    source.IsClosed = isClosed))

                                Dim originalUnchanged As Boolean =
                                    currentOriginal.Count =
                                    originalSegments.Count

                                If originalUnchanged Then

                                    For i As Integer = 0 To originalSegments.Count - 1

                                        If Not Object.ReferenceEquals(
                                            originalSegments(i),
                                            currentOriginal(i)) Then

                                            originalUnchanged = False

                                        End If

                                    Next

                                End If

                                checks.Add((
                                    "Original segment references preserved",
                                    originalUnchanged))

                                checks.Add((
                                    "Original target start preserved",
                                    target.StartPointD.X = originalStart.X AndAlso
                                    target.StartPointD.Y = originalStart.Y))

                                checks.Add((
                                    "Original target end preserved",
                                    target.EndPointD.X = originalEnd.X AndAlso
                                    target.EndPointD.Y = originalEnd.Y))

                                '--------------------------------
                                ' Verify prepared replacement.
                                '--------------------------------

                                If result IsNot Nothing Then

                                    Dim resultSegments =
                                        result.Segments.ToList()

                                    checks.Add((
                                        "Replacement path is independent",
                                        Not Object.ReferenceEquals(
                                            source,
                                            result)))

                                    checks.Add((
                                        "Replacement segment count",
                                        resultSegments.Count =
                                        originalSegments.Count + 1))

                                    checks.Add((
                                        "Replacement geometric closure",
                                        result.IsClosed = isClosed))

                                    If resultSegments.Count =
                                       originalSegments.Count + 1 Then

                                        checks.Add((
                                            "First replacement reference",
                                            Object.ReferenceEquals(
                                                resultSegments(targetIndex),
                                                replacements(0))))

                                        checks.Add((
                                            "Second replacement reference",
                                            Object.ReferenceEquals(
                                                resultSegments(targetIndex + 1),
                                                replacements(1))))

                                        Dim unaffectedPreserved As Boolean =
                                            True

                                        For i As Integer = 0 To originalSegments.Count - 1

                                            If i = targetIndex Then
                                                Continue For
                                            End If

                                            Dim resultIndex As Integer =
                                                If(i < targetIndex,
                                                   i,
                                                   i + 1)

                                            If Not Object.ReferenceEquals(
                                                originalSegments(i),
                                                resultSegments(resultIndex)) Then

                                                unaffectedPreserved = False

                                            End If

                                        Next

                                        checks.Add((
                                            "Unaffected segment references preserved",
                                            unaffectedPreserved))

                                    End If

                                    checks.Add((
                                        "Replacement combined length preserved",
                                        Math.Abs(
                                            replacements(0).Length +
                                            replacements(1).Length -
                                            target.Length) <= 0.000000001R))

                                End If

                                Dim angleDescription As String =
                                    If(indexAngle.HasValue,
                                       indexAngle.GetValueOrDefault().ToString(),
                                       "Nothing")

                                Dim caseDescription As String =
                                    $"Closed={isClosed}, " &
                                    $"Logical={isLogicallyClosed}, " &
                                    $"Selected={isSelected}, " &
                                    $"Hovered={isHovered}, " &
                                    $"Angle={angleDescription}, " &
                                    $"Target={targetIndex}"

                                For Each check In checks

                                    If check.Success Then

                                        passed += 1

                                        Debug.WriteLine(
                                            $"PASS: {caseDescription} - " &
                                            check.Description)

                                    Else

                                        failed += 1

                                        Debug.WriteLine(
                                            $"FAIL: {caseDescription} - " &
                                            check.Description)

                                    End If

                                Next

                            Next

                        Next

                    Next

                Next

            Next

        Next

        Debug.WriteLine("")
        Debug.WriteLine(
            "SPLIT MANUFACTURING PATH - GROUP D SUMMARY")

        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("")

    End Sub

    Public Sub TestSplitInvalidLineReplacementGeometry()

        Debug.Print(
            "===== SPLIT GROUP E.1 - INVALID LINE REPLACEMENT GEOMETRY =====")

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
            Sub(description As String, result As Boolean)

                If result Then
                    passed += 1
                    Debug.Print("PASS | " & description)
                Else
                    failed += 1
                    Debug.Print("FAIL | " & description)
                End If

            End Sub

        Dim origins As Double() = {
            0.0R,
            1000000.0R,
            -1000000.0R
        }

        Dim directions As (X As Double, Y As Double)() = {
            (10.0R, 0.0R),
            (0.0R, 10.0R),
            (10.0R, 10.0R),
            (10.0R, -10.0R)
        }

        For Each origin As Double In origins

            For Each direction In directions

                For Each reversed As Boolean In {False, True}

                    Dim startPoint As New PointD(
                        origin,
                        origin)

                    Dim endPoint As New PointD(
                        origin + direction.X,
                        origin + direction.Y)

                    If reversed Then

                        Dim temporary As PointD = startPoint

                        startPoint = endPoint
                        endPoint = temporary

                    End If

                    Dim dx As Double =
                        endPoint.X - startPoint.X

                    Dim dy As Double =
                        endPoint.Y - startPoint.Y

                    Dim midpoint As New PointD(
                        startPoint.X + dx * 0.5R,
                        startPoint.Y + dy * 0.5R)

                    Dim quarterPoint As New PointD(
                        startPoint.X + dx * 0.25R,
                        startPoint.Y + dy * 0.25R)

                    Dim threeQuarterPoint As New PointD(
                        startPoint.X + dx * 0.75R,
                        startPoint.Y + dy * 0.75R)

                    Dim extendedPoint As New PointD(
                        startPoint.X + dx * 1.25R,
                        startPoint.Y + dy * 1.25R)

                    Dim displacedPoint As New PointD(
                        midpoint.X - dy * 0.01R,
                        midpoint.Y + dx * 0.01R)

                    Dim original As New LineSegment2D(
                        startPoint,
                        endPoint)

                    Dim firstLine As New LineSegment2D(
                        startPoint,
                        midpoint)

                    Dim secondLine As New LineSegment2D(
                        midpoint,
                        endPoint)

                    Dim validSegments As IPathSegment() = {
                        firstLine,
                        secondLine
                    }

                    Dim prefix As String =
                        $"Origin={origin} | " &
                        $"DX={dx} | DY={dy} | " &
                        $"Reversed={reversed} | "

                    '----------------------------------------
                    ' Establish valid baseline.
                    '----------------------------------------

                    check(
                        prefix & "Valid baseline",
                        IsSplitReplacementGeometryValid(
                            original,
                            validSegments))

                    '----------------------------------------
                    ' E.1.1 - Missing inputs.
                    '----------------------------------------

                    check(
                        prefix & "Missing original rejected",
                        Not IsSplitReplacementGeometryValid(
                            Nothing,
                            validSegments))

                    check(
                        prefix & "Missing collection rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            Nothing))

                    '----------------------------------------
                    ' E.1.2 - Insufficient replacements.
                    '----------------------------------------

                    check(
                        prefix & "Empty collection rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {}))

                    check(
                        prefix & "Single replacement rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                firstLine
                            }))

                    '----------------------------------------
                    ' E.1.3 - Missing replacement.
                    '----------------------------------------

                    check(
                        prefix & "Missing first replacement rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                Nothing,
                                secondLine
                            }))

                    check(
                        prefix & "Missing last replacement rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                firstLine,
                                Nothing
                            }))

                    '----------------------------------------
                    ' E.1.4 - Original reference reused.
                    '----------------------------------------

                    check(
                        prefix & "Original reference rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                original,
                                secondLine
                            }))

                    '----------------------------------------
                    ' E.1.5 - Incorrect geometry type.
                    '----------------------------------------

                    Dim incorrectArc As New ArcSegment2D(
                        midpoint,
                        5.0R,
                        0.0R,
                        Math.PI,
                        False)

                    check(
                        prefix & "Arc replacement rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                firstLine,
                                incorrectArc
                            }))

                    '----------------------------------------
                    ' E.1.6 - Duplicate references.
                    '----------------------------------------

                    check(
                        prefix & "Duplicate reference rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                firstLine,
                                firstLine
                            }))

                    '----------------------------------------
                    ' E.1.7 - Collapsed geometry.
                    '----------------------------------------

                    Dim collapsedLine As New LineSegment2D(
                        midpoint,
                        midpoint)

                    check(
                        prefix & "Collapsed original rejected",
                        Not IsSplitReplacementGeometryValid(
                            collapsedLine,
                            validSegments))

                    check(
                        prefix & "Collapsed replacement rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                firstLine,
                                collapsedLine,
                                secondLine
                            }))

                    '----------------------------------------
                    ' E.1.8 - Nonfinite geometry.
                    '----------------------------------------

                    Dim nanLine As New LineSegment2D(
                        startPoint,
                        New PointD(Double.NaN, midpoint.Y))

                    Dim infiniteLine As New LineSegment2D(
                        midpoint,
                        New PointD(
                            Double.PositiveInfinity,
                            endPoint.Y))

                    check(
                        prefix & "NaN original rejected",
                        Not IsSplitReplacementGeometryValid(
                            nanLine,
                            validSegments))

                    check(
                        prefix & "NaN replacement rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                nanLine,
                                secondLine
                            }))

                    check(
                        prefix & "Infinite replacement rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                firstLine,
                                infiniteLine
                            }))

                    '----------------------------------------
                    ' E.1.9 - Changed external start.
                    '----------------------------------------

                    check(
                        prefix & "Changed start rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                New LineSegment2D(
                                    quarterPoint,
                                    midpoint),
                                secondLine
                            }))

                    '----------------------------------------
                    ' E.1.10 - Changed external end.
                    '----------------------------------------

                    check(
                        prefix & "Changed end rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                firstLine,
                                New LineSegment2D(
                                    midpoint,
                                    threeQuarterPoint)
                            }))

                    '----------------------------------------
                    ' E.1.11 - Internal gap.
                    '----------------------------------------

                    check(
                        prefix & "Internal gap rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                firstLine,
                                New LineSegment2D(
                                    threeQuarterPoint,
                                    endPoint)
                            }))

                    '----------------------------------------
                    ' E.1.12 - Internal overlap.
                    '----------------------------------------

                    check(
                        prefix & "Internal overlap rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                firstLine,
                                New LineSegment2D(
                                    quarterPoint,
                                    endPoint)
                            }))

                    '----------------------------------------
                    ' E.1.13 - Reversed internal direction.
                    '----------------------------------------

                    check(
                        prefix & "Backward progression rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                firstLine,
                                New LineSegment2D(
                                    midpoint,
                                    quarterPoint),
                                New LineSegment2D(
                                    quarterPoint,
                                    endPoint)
                            }))

                    '----------------------------------------
                    ' E.1.14 - Noncollinear junction.
                    '----------------------------------------

                    check(
                        prefix & "Noncollinear junction rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                New LineSegment2D(
                                    startPoint,
                                    displacedPoint),
                                New LineSegment2D(
                                    displacedPoint,
                                    endPoint)
                            }))

                    '----------------------------------------
                    ' E.1.15 - Incorrect ordering.
                    '----------------------------------------

                    check(
                        prefix & "Incorrect ordering rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                secondLine,
                                firstLine
                            }))

                    '----------------------------------------
                    ' E.1.16 - Extension beyond boundary.
                    '----------------------------------------

                    check(
                        prefix & "Extension rejected",
                        Not IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                New LineSegment2D(
                                    startPoint,
                                    extendedPoint),
                                New LineSegment2D(
                                    extendedPoint,
                                    endPoint)
                            }))

                    '----------------------------------------
                    ' E.1.17 - Valid recovery.
                    '----------------------------------------

                    check(
                        prefix & "Valid two-segment recovery",
                        IsSplitReplacementGeometryValid(
                            original,
                            validSegments))

                    check(
                        prefix & "Valid three-segment recovery",
                        IsSplitReplacementGeometryValid(
                            original,
                            New IPathSegment() {
                                New LineSegment2D(
                                    startPoint,
                                    quarterPoint),
                                New LineSegment2D(
                                    quarterPoint,
                                    threeQuarterPoint),
                                New LineSegment2D(
                                    threeQuarterPoint,
                                    endPoint)
                            }))

                Next

            Next

        Next

        Debug.Print("------------------------------------")
        Debug.Print($"Passed: {passed}")
        Debug.Print($"Failed: {failed}")
        Debug.Print("====================================")

    End Sub

    Public Sub TestSplitInvalidArcReplacementGeometry()

        Debug.Print(
            "===== SPLIT GROUP E.2 - INVALID ARC REPLACEMENT GEOMETRY =====")

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
            Sub(description As String, result As Boolean)

                If result Then
                    passed += 1
                    Debug.Print("PASS | " & description)
                Else
                    failed += 1
                    Debug.Print("FAIL | " & description)
                End If

            End Sub

        Dim origins As Double() = {
            0.0R,
            1000000.0R,
            -1000000.0R
        }

        Dim radii As Double() = {
            0.5R,
            5.0R,
            25.0R
        }

        Dim startDegrees As Double() = {
            0.0R,
            45.0R,
            350.0R,
            -30.0R
        }

        Dim sweepDegrees As Double() = {
            30.0R,
            90.0R,
            180.0R,
            270.0R
        }

        For Each origin As Double In origins

            For Each radius As Double In radii

                For Each clockwise As Boolean In {False, True}

                    For Each startDegree As Double In startDegrees

                        For Each sweepDegree As Double In sweepDegrees

                            Dim center As New PointD(
                                origin + 20.0R,
                                origin + 30.0R)

                            Dim direction As Double =
                                If(clockwise, -1.0R, 1.0R)

                            Dim startAngle As Double =
                                startDegree * Math.PI / 180.0R

                            Dim sweep As Double =
                                sweepDegree * Math.PI / 180.0R

                            Dim endAngle As Double =
                                startAngle + direction * sweep

                            Dim midpointAngle As Double =
                                startAngle + direction * sweep * 0.5R

                            Dim quarterAngle As Double =
                                startAngle + direction * sweep * 0.25R

                            Dim threeQuarterAngle As Double =
                                startAngle + direction * sweep * 0.75R

                            Dim extendedAngle As Double =
                                startAngle + direction * sweep * 1.1R

                            Dim original As New ArcSegment2D(
                                center,
                                radius,
                                startAngle,
                                endAngle,
                                clockwise)

                            Dim firstArc As New ArcSegment2D(
                                center,
                                radius,
                                startAngle,
                                midpointAngle,
                                clockwise)

                            Dim secondArc As New ArcSegment2D(
                                center,
                                radius,
                                midpointAngle,
                                endAngle,
                                clockwise)

                            Dim validSegments As IPathSegment() = {
                                firstArc,
                                secondArc
                            }

                            Dim prefix As String =
                                $"Origin={origin} | " &
                                $"Radius={radius} | " &
                                $"CW={clockwise} | " &
                                $"Start={startDegree} | " &
                                $"Sweep={sweepDegree} | "

                            '--------------------------------
                            ' Establish valid baseline.
                            '--------------------------------

                            check(
                                prefix & "Valid baseline",
                                IsSplitReplacementGeometryValid(
                                    original,
                                    validSegments))

                            '--------------------------------
                            ' Changed center X.
                            '--------------------------------

                            check(
                                prefix & "Changed center X rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            New PointD(
                                                center.X + 0.01R,
                                                center.Y),
                                            radius,
                                            midpointAngle,
                                            endAngle,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Changed center Y.
                            '--------------------------------

                            check(
                                prefix & "Changed center Y rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            New PointD(
                                                center.X,
                                                center.Y + 0.01R),
                                            radius,
                                            midpointAngle,
                                            endAngle,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Changed radius.
                            '--------------------------------

                            check(
                                prefix & "Changed radius rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius * 1.01R,
                                            midpointAngle,
                                            endAngle,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Changed direction.
                            '--------------------------------

                            check(
                                prefix & "Changed direction rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            midpointAngle,
                                            endAngle,
                                            Not clockwise)
                                    }))

                            '--------------------------------
                            ' Changed external start.
                            '--------------------------------

                            check(
                                prefix & "Changed start rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            quarterAngle,
                                            midpointAngle,
                                            clockwise),
                                        secondArc
                                    }))

                            '--------------------------------
                            ' Changed external end.
                            '--------------------------------

                            check(
                                prefix & "Changed end rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            midpointAngle,
                                            threeQuarterAngle,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Internal angular gap.
                            '--------------------------------

                            check(
                                prefix & "Internal gap rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            threeQuarterAngle,
                                            endAngle,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Internal angular overlap.
                            '--------------------------------

                            check(
                                prefix & "Internal overlap rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            quarterAngle,
                                            endAngle,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Incorrect ordering.
                            '--------------------------------

                            check(
                                prefix & "Incorrect ordering rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        secondArc,
                                        firstArc
                                    }))

                            '--------------------------------
                            ' Zero-sweep replacement.
                            '--------------------------------

                            check(
                                prefix & "Zero-sweep replacement rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            midpointAngle,
                                            midpointAngle,
                                            clockwise),
                                        secondArc
                                    }))

                            '--------------------------------
                            ' Full-circle replacement.
                            '--------------------------------

                            check(
                                prefix & "Full-circle replacement rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            midpointAngle,
                                            midpointAngle +
                                                direction * 2.0R * Math.PI,
                                            clockwise),
                                        secondArc
                                    }))

                            '--------------------------------
                            ' Incorrect replacement type.
                            '--------------------------------

                            check(
                                prefix & "Line replacement rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New LineSegment2D(
                                            secondArc.StartPointD,
                                            secondArc.EndPointD)
                                    }))

                            '--------------------------------
                            ' Duplicate replacement reference.
                            '--------------------------------

                            check(
                                prefix & "Duplicate reference rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        firstArc,
                                        secondArc
                                    }))

                            '--------------------------------
                            ' Original reference reused.
                            '--------------------------------

                            check(
                                prefix & "Original reference rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        original,
                                        secondArc
                                    }))

                            '--------------------------------
                            ' Nonfinite center.
                            '--------------------------------

                            check(
                                prefix & "NaN center rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            New PointD(
                                                Double.NaN,
                                                center.Y),
                                            radius,
                                            midpointAngle,
                                            endAngle,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Nonfinite radius.
                            '--------------------------------

                            check(
                                prefix & "Infinite radius rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            Double.PositiveInfinity,
                                            midpointAngle,
                                            endAngle,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Nonfinite angle.
                            '--------------------------------

                            check(
                                prefix & "NaN angle rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            midpointAngle,
                                            Double.NaN,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Zero radius.
                            '--------------------------------

                            check(
                                prefix & "Zero radius rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            0.0R,
                                            midpointAngle,
                                            endAngle,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Negative radius.
                            '--------------------------------

                            check(
                                prefix & "Negative radius rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            -radius,
                                            midpointAngle,
                                            endAngle,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Extension beyond original end.
                            '--------------------------------

                            check(
                                prefix & "Extension rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            midpointAngle,
                                            extendedAngle,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Excessive combined directed sweep.
                            '
                            ' External boundaries and internal
                            ' junctions remain unchanged.
                            '--------------------------------

                            check(
                                prefix & "Excessive combined sweep rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            midpointAngle,
                                            quarterAngle,
                                            clockwise),
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            quarterAngle,
                                            endAngle,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Invalid original geometry.
                            '--------------------------------

                            check(
                                prefix & "Zero-sweep original rejected",
                                Not IsSplitReplacementGeometryValid(
                                    New ArcSegment2D(
                                        center,
                                        radius,
                                        startAngle,
                                        startAngle,
                                        clockwise),
                                    validSegments))

                            check(
                                prefix & "Zero-radius original rejected",
                                Not IsSplitReplacementGeometryValid(
                                    New ArcSegment2D(
                                        center,
                                        0.0R,
                                        startAngle,
                                        endAngle,
                                        clockwise),
                                    validSegments))

                            '--------------------------------
                            ' Valid two-segment recovery.
                            '--------------------------------

                            check(
                                prefix & "Valid two-segment recovery",
                                IsSplitReplacementGeometryValid(
                                    original,
                                    validSegments))

                            '--------------------------------
                            ' Valid three-segment recovery.
                            '--------------------------------

                            check(
                                prefix & "Valid three-segment recovery",
                                IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            startAngle,
                                            quarterAngle,
                                            clockwise),
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            quarterAngle,
                                            threeQuarterAngle,
                                            clockwise),
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            threeQuarterAngle,
                                            endAngle,
                                            clockwise)
                                    }))

                        Next

                    Next

                Next

            Next

        Next

        Debug.Print("------------------------------------")
        Debug.Print($"Passed: {passed}")
        Debug.Print($"Failed: {failed}")
        Debug.Print("====================================")

    End Sub

    Public Sub TestSplitInvalidCircleReplacementGeometry()

        Debug.Print(
            "===== SPLIT GROUP E.3 - INVALID CIRCLE REPLACEMENT GEOMETRY =====")

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
            Sub(description As String, result As Boolean)

                If result Then
                    passed += 1
                    Debug.Print("PASS | " & description)
                Else
                    failed += 1
                    Debug.Print("FAIL | " & description)
                End If

            End Sub

        Dim twoPi As Double = 2.0R * Math.PI

        Dim origins As Double() = {
            0.0R,
            1000000.0R,
            -1000000.0R
        }

        Dim radii As Double() = {
            0.5R,
            5.0R,
            25.0R
        }

        Dim seamDegrees As Double() = {
            0.0R,
            45.0R,
            90.0R,
            180.0R,
            270.0R
        }

        Dim splitDegrees As Double() = {
            30.0R,
            90.0R,
            180.0R,
            270.0R,
            330.0R
        }

        For Each origin As Double In origins

            For Each radius As Double In radii

                For Each clockwise As Boolean In {False, True}

                    For Each seamDegree As Double In seamDegrees

                        For Each splitDegree As Double In splitDegrees

                            Dim center As New PointD(
                                origin + 20.0R,
                                origin + 30.0R)

                            Dim direction As Double =
                                If(clockwise, -1.0R, 1.0R)

                            Dim originalStart As Double =
                                seamDegree * Math.PI / 180.0R

                            Dim originalEnd As Double =
                                originalStart + direction * twoPi

                            Dim splitAngle As Double =
                                direction * splitDegree *
                                Math.PI / 180.0R

                            Dim original As New ArcSegment2D(
                                center,
                                radius,
                                originalStart,
                                originalEnd,
                                clockwise)

                            Dim firstArc As New ArcSegment2D(
                                center,
                                radius,
                                0.0R,
                                splitAngle,
                                clockwise)

                            Dim secondArc As New ArcSegment2D(
                                center,
                                radius,
                                splitAngle,
                                0.0R,
                                clockwise)

                            Dim validSegments As IPathSegment() = {
                                firstArc,
                                secondArc
                            }

                            Dim prefix As String =
                                $"Origin={origin} | " &
                                $"Radius={radius} | " &
                                $"CW={clockwise} | " &
                                $"Seam={seamDegree} | " &
                                $"Split={splitDegree} | "

                            '--------------------------------
                            ' Establish valid baseline.
                            '--------------------------------

                            check(
                                prefix & "Valid baseline",
                                IsSplitReplacementGeometryValid(
                                    original,
                                    validSegments))

                            '--------------------------------
                            ' E.3.1 - Replacement count.
                            '--------------------------------

                            check(
                                prefix & "Single replacement rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc
                                    }))

                            Dim intermediateAngle As Double =
                                splitAngle * 0.5R

                            check(
                                prefix & "Three valid arcs rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            0.0R,
                                            intermediateAngle,
                                            clockwise),
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            intermediateAngle,
                                            splitAngle,
                                            clockwise),
                                        secondArc
                                    }))

                            '--------------------------------
                            ' E.3.2 - Changed center.
                            '--------------------------------

                            check(
                                prefix & "Changed center X rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            New PointD(
                                                center.X + 0.01R,
                                                center.Y),
                                            radius,
                                            splitAngle,
                                            0.0R,
                                            clockwise)
                                    }))

                            check(
                                prefix & "Changed center Y rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            New PointD(
                                                center.X,
                                                center.Y + 0.01R),
                                            radius,
                                            splitAngle,
                                            0.0R,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' E.3.3 - Changed radius.
                            '--------------------------------

                            check(
                                prefix & "Changed radius rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius * 1.01R,
                                            splitAngle,
                                            0.0R,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' E.3.4 - Changed direction.
                            '--------------------------------

                            check(
                                prefix & "Changed direction rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            splitAngle,
                                            0.0R,
                                            Not clockwise)
                                    }))

                            '--------------------------------
                            ' E.3.5 - Zero-sweep replacements.
                            '--------------------------------

                            check(
                                prefix & "Zero-sweep first arc rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            0.0R,
                                            0.0R,
                                            clockwise),
                                        secondArc
                                    }))

                            check(
                                prefix & "Zero-sweep second arc rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            splitAngle,
                                            splitAngle,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' E.3.6 - Full-circle replacements.
                            '--------------------------------

                            check(
                                prefix & "Full-circle first arc rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            0.0R,
                                            direction * twoPi,
                                            clockwise),
                                        secondArc
                                    }))

                            check(
                                prefix & "Full-circle second arc rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            splitAngle,
                                            splitAngle + direction * twoPi,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' E.3.7 - Internal continuity.
                            '--------------------------------

                            Dim angularOffset As Double =
                                direction * Math.PI / 180.0R

                            check(
                                prefix & "Internal gap rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            splitAngle + angularOffset,
                                            0.0R,
                                            clockwise)
                                    }))

                            check(
                                prefix & "Internal overlap rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            splitAngle - angularOffset,
                                            0.0R,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' E.3.8 - Closing continuity.
                            '--------------------------------

                            check(
                                prefix & "Closing gap rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            splitAngle,
                                            -angularOffset,
                                            clockwise)
                                    }))

                            check(
                                prefix & "Closing overlap rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            splitAngle,
                                            angularOffset,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' E.3.9 - Incorrect combined sweep.
                            '
                            ' Equal and opposite boundary errors
                            ' preserve the combined sweep but
                            ' introduce a gap and an overlap.
                            '--------------------------------

                            check(
                                prefix & "Compensating angular errors rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            splitAngle + angularOffset,
                                            angularOffset,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' E.3.10 - Incorrect circumference.
                            '
                            ' Both replacements form a complete
                            ' circle, but at a different radius.
                            '--------------------------------

                            check(
                                prefix & "Different circumference rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        New ArcSegment2D(
                                            center,
                                            radius * 1.01R,
                                            0.0R,
                                            splitAngle,
                                            clockwise),
                                        New ArcSegment2D(
                                            center,
                                            radius * 1.01R,
                                            splitAngle,
                                            0.0R,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' Additional common validation.
                            '--------------------------------

                            check(
                                prefix & "Duplicate reference rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        firstArc
                                    }))

                            check(
                                prefix & "Original reference rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        original,
                                        secondArc
                                    }))

                            check(
                                prefix & "Line replacement rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New LineSegment2D(
                                            secondArc.StartPointD,
                                            secondArc.EndPointD)
                                    }))

                            check(
                                prefix & "Nonfinite radius rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            Double.NaN,
                                            splitAngle,
                                            0.0R,
                                            clockwise)
                                    }))

                            check(
                                prefix & "Nonfinite angle rejected",
                                Not IsSplitReplacementGeometryValid(
                                    original,
                                    New IPathSegment() {
                                        firstArc,
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            splitAngle,
                                            Double.PositiveInfinity,
                                            clockwise)
                                    }))

                            '--------------------------------
                            ' E.3.11 - Canonical seam recovery.
                            '--------------------------------

                            check(
                                prefix & "Canonical seam recovery",
                                IsSplitReplacementGeometryValid(
                                    original,
                                    validSegments))

                            '--------------------------------
                            ' E.3.12 - Relocated seam recovery.
                            '
                            ' Neither split boundary is located
                            ' at the canonical 3 o'clock position.
                            '--------------------------------

                            Dim relocatedStart As Double =
                                direction * Math.PI / 12.0R

                            Dim relocatedSplit As Double =
                                relocatedStart + splitAngle

                            Dim relocatedSegments As IPathSegment() = {
                                New ArcSegment2D(
                                    center,
                                    radius,
                                    relocatedStart,
                                    relocatedSplit,
                                    clockwise),
                                New ArcSegment2D(
                                    center,
                                    radius,
                                    relocatedSplit,
                                    relocatedStart,
                                    clockwise)
                            }

                            check(
                                prefix & "Relocated seam recovery",
                                IsSplitReplacementGeometryValid(
                                    original,
                                    relocatedSegments))

                            '--------------------------------
                            ' Verify valid combined length.
                            '--------------------------------

                            Dim combinedLength As Double =
                                relocatedSegments(0).Length +
                                relocatedSegments(1).Length

                            Dim lengthTolerance As Double =
                                0.000000000001R *
                                Math.Max(1.0R, original.Length)

                            check(
                                prefix & "Circumference preserved",
                                Math.Abs(
                                    combinedLength -
                                    original.Length) <= lengthTolerance)

                        Next

                    Next

                Next

            Next

        Next

        Debug.Print("------------------------------------")
        Debug.Print($"Passed: {passed}")
        Debug.Print($"Failed: {failed}")
        Debug.Print("====================================")

    End Sub

    Public Sub TestSplitCanonicalCircleReplacementGeometry()

        Debug.WriteLine(
            "===== SPLIT GROUP E.4 - CANONICAL CIRCLE REPLACEMENTS =====")

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
            Sub(description As String, condition As Boolean)

                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & description)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & description)
                End If

            End Sub

        Const twoPi As Double = 2.0R * Math.PI

        Dim origins As Double() = {0.0R, 1000000.0R, -1000000.0R}
        Dim radii As Double() = {0.5R, 5.0R, 25.0R}
        Dim directions As Boolean() = {False, True}
        Dim seamDegrees As Double() = {0.0R, 45.0R, 90.0R, 180.0R, 270.0R}
        Dim firstDegrees As Double() = {0.0R, 30.0R, 90.0R}
        Dim secondDegrees As Double() = {120.0R, 180.0R, 270.0R, 330.0R}

        For Each origin As Double In origins
            For Each radius As Double In radii
                For Each clockwise As Boolean In directions
                    For Each seamDegree As Double In seamDegrees
                        For Each firstDegree As Double In firstDegrees
                            For Each secondDegree As Double In secondDegrees

                                Dim direction As Double =
                                    If(clockwise, -1.0R, 1.0R)

                                Dim center As New PointD(
                                    origin + 20.0R,
                                    origin + 30.0R)

                                Dim originalStart As Double =
                                    seamDegree * Math.PI / 180.0R

                                Dim originalEnd As Double =
                                    originalStart + direction * twoPi

                                Dim firstAngle As Double =
                                    direction * firstDegree * Math.PI / 180.0R

                                Dim secondAngle As Double =
                                    direction * secondDegree * Math.PI / 180.0R

                                Dim prefix As String =
                                    $"Origin={origin} | Radius={radius} | " &
                                    $"CW={clockwise} | Seam={seamDegree} | " &
                                    $"First={firstDegree} | Second={secondDegree} | "

                                Dim original As New ArcSegment2D(
                                    center,
                                    radius,
                                    originalStart,
                                    originalEnd,
                                    clockwise)

                                Dim firstArc As New ArcSegment2D(
                                    center,
                                    radius,
                                    firstAngle,
                                    secondAngle,
                                    clockwise)

                                Dim secondArc As New ArcSegment2D(
                                    center,
                                    radius,
                                    secondAngle,
                                    firstAngle,
                                    clockwise)

                                Dim validSegments As IPathSegment() = {
                                    firstArc,
                                    secondArc
                                }

                                '============================================
                                ' E.4.1 - E.4.3
                                ' Canonical start and directed ordering.
                                '============================================

                                check(
                                    prefix & "Canonical replacement accepted",
                                    IsSplitReplacementGeometryValid(
                                        original,
                                        validSegments))

                                '============================================
                                ' Prepare original ManufacturingGeo.
                                '============================================

                                Dim originalPath As New Path2D
                                originalPath.Add(original)

                                Dim originalFeature As New ContourFeature With {
                                    .ID = 500,
                                    .Description = "Split Group E.4",
                                    .Path = originalPath,
                                    .IsLogicallyClosed = True
                                }

                                Dim replacements As List(Of ContourFeature) =
                                    PrepareSplitManufacturingGeometry(
                                        originalFeature,
                                        validSegments,
                                        501)

                                Dim constructionValid As Boolean =
                                    replacements IsNot Nothing AndAlso
                                    replacements.Count = 2

                                check(
                                    prefix & "Canonical construction succeeds",
                                    constructionValid)

                                '============================================
                                ' E.4.4 - E.4.5
                                ' Original ID retention.
                                '============================================

                                Dim expectedFirstID As Integer =
                                    If(firstDegree = 0.0R, 500, 501)

                                Dim expectedSecondID As Integer =
                                    If(firstDegree = 0.0R, 501, 500)

                                check(
                                    prefix & "First replacement ID correct",
                                    constructionValid AndAlso
                                    replacements(0).ID = expectedFirstID)

                                check(
                                    prefix & "Second replacement ID correct",
                                    constructionValid AndAlso
                                    replacements(1).ID = expectedSecondID)

                                check(
                                    prefix & "Replacement order preserved",
                                    constructionValid AndAlso
                                    Object.ReferenceEquals(
                                        replacements(0).Path.Segments.First(),
                                        firstArc) AndAlso
                                    Object.ReferenceEquals(
                                        replacements(1).Path.Segments.First(),
                                        secondArc))

                                check(
                                    prefix & "Replacement arcs logically open",
                                    constructionValid AndAlso
                                    Not replacements(0).IsLogicallyClosed AndAlso
                                    Not replacements(1).IsLogicallyClosed)

                                '============================================
                                ' E.4.6
                                ' Equivalent closing angle.
                                '============================================

                                Dim equivalentClosingArc As New ArcSegment2D(
                                    center,
                                    radius,
                                    secondAngle,
                                    firstAngle + direction * twoPi,
                                    clockwise)

                                Dim equivalentClosingSegments As IPathSegment() = {
                                    firstArc,
                                    equivalentClosingArc
                                }

                                check(
                                    prefix & "Equivalent closing angle accepted",
                                    IsSplitReplacementGeometryValid(
                                        original,
                                        equivalentClosingSegments))

                                Dim equivalentReplacements As List(Of ContourFeature) =
                                    PrepareSplitManufacturingGeometry(
                                        originalFeature,
                                        equivalentClosingSegments,
                                        501)

                                check(
                                    prefix & "Equivalent closure preserves IDs",
                                    equivalentReplacements IsNot Nothing AndAlso
                                    equivalentReplacements.Count = 2 AndAlso
                                    equivalentReplacements(0).ID = expectedFirstID AndAlso
                                    equivalentReplacements(1).ID = expectedSecondID)

                                '============================================
                                ' E.4.7
                                ' Noncanonical ordering.
                                '============================================

                                Dim reversedSegments As IPathSegment() = {
                                    secondArc,
                                    firstArc
                                }

                                check(
                                    prefix & "Reversed ordering rejected",
                                    Not IsSplitReplacementGeometryValid(
                                        original,
                                        reversedSegments))

                                check(
                                    prefix & "Reversed construction rejected",
                                    PrepareSplitManufacturingGeometry(
                                        originalFeature,
                                        reversedSegments,
                                        501) Is Nothing)

                                '--------------------------------------------
                                ' Shift both replacement arcs by one
                                ' complete revolution.
                                '--------------------------------------------

                                Dim shiftedFirstArc As New ArcSegment2D(
                                    center,
                                    radius,
                                    firstAngle + direction * twoPi,
                                    secondAngle + direction * twoPi,
                                    clockwise)

                                Dim shiftedSecondArc As New ArcSegment2D(
                                    center,
                                    radius,
                                    secondAngle + direction * twoPi,
                                    firstAngle + direction * twoPi,
                                    clockwise)

                                Dim shiftedSegments As IPathSegment() = {
                                    shiftedFirstArc,
                                    shiftedSecondArc
                                }

                                check(
                                    prefix & "Positive directed revolution rejected",
                                    Not IsSplitReplacementGeometryValid(
                                        original,
                                        shiftedSegments))

                                check(
                                    prefix & "Shifted construction rejected",
                                    PrepareSplitManufacturingGeometry(
                                        originalFeature,
                                        shiftedSegments,
                                        501) Is Nothing)

                                '--------------------------------------------
                                ' Shift in the opposite direction.
                                '--------------------------------------------

                                Dim negativeFirstArc As New ArcSegment2D(
                                    center,
                                    radius,
                                    firstAngle - direction * twoPi,
                                    secondAngle - direction * twoPi,
                                    clockwise)

                                Dim negativeSecondArc As New ArcSegment2D(
                                    center,
                                    radius,
                                    secondAngle - direction * twoPi,
                                    firstAngle - direction * twoPi,
                                    clockwise)

                                Dim negativeSegments As IPathSegment() = {
                                    negativeFirstArc,
                                    negativeSecondArc
                                }

                                check(
                                    prefix & "Negative directed revolution rejected",
                                    Not IsSplitReplacementGeometryValid(
                                        original,
                                        negativeSegments))

                                '============================================
                                ' E.4.8
                                ' Noncanonical internal junction.
                                '============================================

                                Dim shiftedJunctionArc As New ArcSegment2D(
                                    center,
                                    radius,
                                    secondAngle + direction * twoPi,
                                    firstAngle + direction * twoPi,
                                    clockwise)

                                Dim shiftedJunctionSegments As IPathSegment() = {
                                    firstArc,
                                    shiftedJunctionArc
                                }

                                check(
                                    prefix & "Equivalent internal angle rejected",
                                    Not IsSplitReplacementGeometryValid(
                                        original,
                                        shiftedJunctionSegments))

                                check(
                                    prefix & "Noncanonical junction construction rejected",
                                    PrepareSplitManufacturingGeometry(
                                        originalFeature,
                                        shiftedJunctionSegments,
                                        501) Is Nothing)

                                '============================================
                                ' E.4.9
                                ' Angular equivalence does not override
                                ' actual directed sweep requirements.
                                '============================================

                                Dim excessiveSweepArc As New ArcSegment2D(
                                    center,
                                    radius,
                                    secondAngle,
                                    firstAngle + direction * twoPi * 2.0R,
                                    clockwise)

                                Dim excessiveSweepSegments As IPathSegment() = {
                                    firstArc,
                                    excessiveSweepArc
                                }

                                check(
                                    prefix & "Equivalent closure with excessive sweep rejected",
                                    Not IsSplitReplacementGeometryValid(
                                        original,
                                        excessiveSweepSegments))

                                check(
                                    prefix & "Excessive sweep construction rejected",
                                    PrepareSplitManufacturingGeometry(
                                        originalFeature,
                                        excessiveSweepSegments,
                                        501) Is Nothing)

                                '============================================
                                ' Original feature integrity.
                                '============================================

                                check(
                                    prefix & "Original feature ID preserved",
                                    originalFeature.ID = 500)

                                check(
                                    prefix & "Original path reference preserved",
                                    Object.ReferenceEquals(
                                        originalFeature.Path,
                                        originalPath))

                                check(
                                    prefix & "Original segment preserved",
                                    originalFeature.Path.Segments.Count() = 1 AndAlso
                                    Object.ReferenceEquals(
                                        originalFeature.Path.Segments.First(),
                                        original))

                                check(
                                    prefix & "Original logical closure preserved",
                                    originalFeature.IsLogicallyClosed)

                                '============================================
                                ' Valid recovery after rejected solutions.
                                '============================================

                                Dim recovered As List(Of ContourFeature) =
                                    PrepareSplitManufacturingGeometry(
                                        originalFeature,
                                        validSegments,
                                        501)

                                check(
                                    prefix & "Canonical recovery succeeds",
                                    recovered IsNot Nothing AndAlso
                                    recovered.Count = 2)

                                check(
                                    prefix & "Recovery preserves correct IDs",
                                    recovered IsNot Nothing AndAlso
                                    recovered.Count = 2 AndAlso
                                    recovered(0).ID = expectedFirstID AndAlso
                                    recovered(1).ID = expectedSecondID)

                            Next
                        Next
                    Next
                Next
            Next
        Next

        Debug.WriteLine("------------------------------------")
        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("====================================")

    End Sub

    Public Sub TestSplitManufacturingRejectionIntegrity()

        Debug.WriteLine(
            "===== SPLIT GROUP E.5 - MANUFACTURING REJECTION INTEGRITY =====")

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
            Sub(description As String, condition As Boolean)

                If condition Then
                    passed += 1
                    Debug.WriteLine("PASS | " & description)
                Else
                    failed += 1
                    Debug.WriteLine("FAIL | " & description)
                End If

            End Sub

        Dim origins As Double() = {0.0R, 1000000.0R, -1000000.0R}
        Dim geometryTypes As String() = {"Line", "Arc", "Circle"}
        Dim directions As Boolean() = {False, True}
        Dim closureStates As Boolean() = {False, True}
        Dim targetPositions As Integer() = {0, 1, 2}

        For Each origin As Double In origins
            For Each geometryType As String In geometryTypes
                For Each clockwise As Boolean In directions
                    For Each logicalClosure As Boolean In closureStates
                        For Each targetPosition As Integer In targetPositions

                            Dim prefix As String =
                                $"Origin={origin} | Type={geometryType} | " &
                                $"CW={clockwise} | Closed={logicalClosure} | " &
                                $"Position={targetPosition} | "

                            Dim original As IPathSegment = Nothing

                            Dim validSegments As IPathSegment() = Nothing

                            Dim invalidCases As New List(
                                Of (Description As String,
                                    Segments As IPathSegment()))

                            Dim direction As Double =
                                If(clockwise, -1.0R, 1.0R)

                            Dim center As New PointD(
                                origin + 20.0R,
                                origin + 30.0R)

                            '============================================
                            ' Construct target and replacement geometry.
                            '============================================

                            Select Case geometryType

                                Case "Line"

                                    Dim startPoint As New PointD(
                                        origin + 10.0R,
                                        origin + 10.0R)

                                    Dim endPoint As New PointD(
                                        origin + 20.0R,
                                        origin + 10.0R)

                                    If clockwise Then

                                        Dim temporaryPoint As PointD =
                                            startPoint

                                        startPoint = endPoint
                                        endPoint = temporaryPoint

                                    End If

                                    Dim midpoint As New PointD(
                                        origin + 15.0R,
                                        origin + 10.0R)

                                    original =
                                        New LineSegment2D(
                                            startPoint,
                                            endPoint)

                                    Dim firstLine As New LineSegment2D(
                                        startPoint,
                                        midpoint)

                                    Dim secondLine As New LineSegment2D(
                                        midpoint,
                                        endPoint)

                                    validSegments = {
                                        firstLine,
                                        secondLine
                                    }

                                    Dim displacedPoint As New PointD(
                                        midpoint.X,
                                        midpoint.Y + 0.01R)

                                    invalidCases.Add(
                                        ("Noncollinear replacement",
                                         New IPathSegment() {
                                             New LineSegment2D(
                                                 startPoint,
                                                 displacedPoint),
                                             New LineSegment2D(
                                                 displacedPoint,
                                                 endPoint)
                                         }))

                                    invalidCases.Add(
                                        ("Changed external endpoint",
                                         New IPathSegment() {
                                             firstLine,
                                             New LineSegment2D(
                                                 midpoint,
                                                 New PointD(
                                                     endPoint.X + 0.01R,
                                                     endPoint.Y))
                                         }))

                                Case "Arc", "Circle"

                                    Dim radius As Double = 5.0R

                                    Dim startAngle As Double = 0.0R

                                    Dim endAngle As Double =
                                        If(geometryType = "Circle",
                                           direction * 2.0R * Math.PI,
                                           direction * Math.PI)

                                    Dim splitAngle As Double =
                                        endAngle / 2.0R

                                    original =
                                        New ArcSegment2D(
                                            center,
                                            radius,
                                            startAngle,
                                            endAngle,
                                            clockwise)

                                    Dim firstArc As New ArcSegment2D(
                                        center,
                                        radius,
                                        startAngle,
                                        splitAngle,
                                        clockwise)

                                    Dim secondArc As New ArcSegment2D(
                                        center,
                                        radius,
                                        splitAngle,
                                        If(geometryType = "Circle",
                                           startAngle,
                                           endAngle),
                                        clockwise)

                                    validSegments = {
                                        firstArc,
                                        secondArc
                                    }

                                    invalidCases.Add(
                                        ("Changed radius",
                                         New IPathSegment() {
                                             firstArc,
                                             New ArcSegment2D(
                                                 center,
                                                 radius + 0.01R,
                                                 secondArc.StartAngle,
                                                 secondArc.EndAngle,
                                                 clockwise)
                                         }))

                                    invalidCases.Add(
                                        ("Changed center",
                                         New IPathSegment() {
                                             firstArc,
                                             New ArcSegment2D(
                                                 New PointD(
                                                     center.X + 0.01R,
                                                     center.Y),
                                                 radius,
                                                 secondArc.StartAngle,
                                                 secondArc.EndAngle,
                                                 clockwise)
                                         }))

                            End Select

                            '============================================
                            ' Common invalid replacement collections.
                            '============================================

                            invalidCases.Add(
                                ("Missing collection",
                                 Nothing))

                            invalidCases.Add(
                                ("Empty collection",
                                 New IPathSegment() {}))

                            invalidCases.Add(
                                ("Single replacement",
                                 New IPathSegment() {
                                     validSegments(0)
                                 }))

                            invalidCases.Add(
                                ("Missing replacement",
                                 New IPathSegment() {
                                     validSegments(0),
                                     Nothing
                                 }))

                            invalidCases.Add(
                                ("Duplicate replacement",
                                 New IPathSegment() {
                                     validSegments(0),
                                     validSegments(0)
                                 }))

                            invalidCases.Add(
                                ("Original segment reused",
                                 New IPathSegment() {
                                     original,
                                     validSegments(1)
                                 }))

                            invalidCases.Add(
                                ("Reversed replacement order",
                                 New IPathSegment() {
                                     validSegments(1),
                                     validSegments(0)
                                 }))

                            '============================================
                            ' Construct independent ManufacturingGeo.
                            '============================================

                            Dim independentPath As New Path2D
                            independentPath.Add(original)

                            Dim independentFeature As New ContourFeature With {
                                .ID = 500,
                                .Description = "Split E.5 Independent",
                                .ToolSetupMemberID = 37,
                                .OverLap = 0.125R,
                                .DOff = 2,
                                .ToolIndexAngle = 45.0R,
                                .Path = independentPath,
                                .IsLogicallyClosed = logicalClosure,
                                .IsSelected = True,
                                .IsHovered = True
                            }

                            Dim originalFeatureType =
                                independentFeature.FeatureType

                            '============================================
                            ' Construct multi-segment ManufacturingGeo.
                            '
                            ' Unrelated closed contours prevent accidental
                            ' connectivity changes at the target.
                            '============================================

                            Dim adjacentA As New ArcSegment2D(
                                New PointD(
                                    origin - 100.0R,
                                    origin - 100.0R),
                                10.0R,
                                0.0R,
                                2.0R * Math.PI,
                                False)

                            Dim adjacentB As New ArcSegment2D(
                                New PointD(
                                    origin + 100.0R,
                                    origin + 100.0R),
                                15.0R,
                                0.0R,
                                -2.0R * Math.PI,
                                True)

                            Dim multiPath As New Path2D

                            Select Case targetPosition

                                Case 0

                                    multiPath.Add(original)
                                    multiPath.Add(adjacentA)
                                    multiPath.Add(adjacentB)

                                Case 1

                                    multiPath.Add(adjacentA)
                                    multiPath.Add(original)
                                    multiPath.Add(adjacentB)

                                Case 2

                                    multiPath.Add(adjacentA)
                                    multiPath.Add(adjacentB)
                                    multiPath.Add(original)

                            End Select

                            Dim originalMultiSegments As List(Of IPathSegment) =
                                multiPath.Segments.ToList()

                            Dim independentWasClosed As Boolean =
                                independentPath.IsClosed

                            Dim multiWasClosed As Boolean =
                                multiPath.IsClosed

                            Dim originalStart As PointD =
                                original.StartPointD

                            Dim originalEnd As PointD =
                                original.EndPointD

                            Dim originalLength As Double =
                                original.Length

                            Dim originalArc As ArcSegment2D =
                                TryCast(original, ArcSegment2D)

                            Dim originalCenter As PointD =
                                center

                            Dim originalRadius As Double = 0.0R
                            Dim originalStartAngle As Double = 0.0R
                            Dim originalEndAngle As Double = 0.0R
                            Dim originalClockwise As Boolean = False

                            If originalArc IsNot Nothing Then

                                originalCenter = originalArc.CenterD
                                originalRadius = originalArc.Radius
                                originalStartAngle = originalArc.StartAngle
                                originalEndAngle = originalArc.EndAngle
                                originalClockwise = originalArc.IsClockwise

                            End If

                            '============================================
                            ' Reject and recover repeatedly.
                            '============================================

                            For Each invalidCase In invalidCases

                                Dim casePrefix As String =
                                    prefix &
                                    invalidCase.Description &
                                    " | "

                                '----------------------------------------
                                ' Reject independent replacement.
                                '----------------------------------------

                                Dim rejectedFeatures As List(Of ContourFeature) =
                                    PrepareSplitManufacturingGeometry(
                                        independentFeature,
                                        invalidCase.Segments,
                                        501)

                                check(
                                    casePrefix & "Independent replacement rejected",
                                    rejectedFeatures Is Nothing)

                                '----------------------------------------
                                ' Reject multi-segment replacement.
                                '----------------------------------------

                                Dim rejectedPath As Path2D =
                                    PrepareSplitManufacturingPath(
                                        multiPath,
                                        targetPosition,
                                        invalidCase.Segments)

                                check(
                                    casePrefix & "Multi-segment replacement rejected",
                                    rejectedPath Is Nothing)

                                '----------------------------------------
                                ' Independent feature integrity.
                                '----------------------------------------

                                check(
                                    casePrefix & "Original feature ID preserved",
                                    independentFeature.ID = 500)

                                check(
                                    casePrefix & "Description preserved",
                                    independentFeature.Description =
                                    "Split E.5 Independent")

                                check(
                                    casePrefix & "Feature type preserved",
                                    independentFeature.FeatureType =
                                    originalFeatureType)

                                check(
                                    casePrefix & "Tool association preserved",
                                    independentFeature.ToolSetupMemberID = 37)

                                check(
                                    casePrefix & "Overlap preserved",
                                    independentFeature.OverLap = 0.125R)

                                check(
                                    casePrefix & "DOff preserved",
                                    independentFeature.DOff = 2)

                                check(
                                    casePrefix & "Index angle preserved",
                                    independentFeature.ToolIndexAngle.HasValue AndAlso
                                    independentFeature.ToolIndexAngle.Value = 45.0R)

                                check(
                                    casePrefix & "Logical closure preserved",
                                    independentFeature.IsLogicallyClosed =
                                    logicalClosure)

                                check(
                                    casePrefix & "Selection preserved",
                                    independentFeature.IsSelected)

                                check(
                                    casePrefix & "Hover preserved",
                                    independentFeature.IsHovered)

                                check(
                                    casePrefix & "Independent path reference preserved",
                                    Object.ReferenceEquals(
                                        independentFeature.Path,
                                        independentPath))

                                check(
                                    casePrefix & "Independent segment preserved",
                                    independentPath.Segments.Count() = 1 AndAlso
                                    Object.ReferenceEquals(
                                        independentPath.Segments.First(),
                                        original))

                                check(
                                    casePrefix & "Independent geometric closure preserved",
                                    independentPath.IsClosed =
                                    independentWasClosed)

                                '----------------------------------------
                                ' Multi-segment path integrity.
                                '----------------------------------------

                                Dim currentMultiSegments As List(Of IPathSegment) =
                                    multiPath.Segments.ToList()

                                check(
                                    casePrefix & "Multi-segment count preserved",
                                    currentMultiSegments.Count =
                                    originalMultiSegments.Count)

                                Dim segmentOrderPreserved As Boolean =
                                    currentMultiSegments.Count =
                                    originalMultiSegments.Count

                                If segmentOrderPreserved Then

                                    For i As Integer = 0 To originalMultiSegments.Count - 1

                                        If Not Object.ReferenceEquals(
                                            currentMultiSegments(i),
                                            originalMultiSegments(i)) Then

                                            segmentOrderPreserved = False
                                            Exit For

                                        End If

                                    Next

                                End If

                                check(
                                    casePrefix & "Multi-segment references and order preserved",
                                    segmentOrderPreserved)

                                check(
                                    casePrefix & "Multi-segment closure preserved",
                                    multiPath.IsClosed = multiWasClosed)

                                '----------------------------------------
                                ' Original geometry integrity.
                                '----------------------------------------

                                check(
                                    casePrefix & "Original start point preserved",
                                    original.StartPointD.X = originalStart.X AndAlso
                                    original.StartPointD.Y = originalStart.Y)

                                check(
                                    casePrefix & "Original end point preserved",
                                    original.EndPointD.X = originalEnd.X AndAlso
                                    original.EndPointD.Y = originalEnd.Y)

                                check(
                                    casePrefix & "Original length preserved",
                                    original.Length = originalLength)

                                If originalArc IsNot Nothing Then

                                    check(
                                        casePrefix & "Original center preserved",
                                        originalArc.CenterD.X = originalCenter.X AndAlso
                                        originalArc.CenterD.Y = originalCenter.Y)

                                    check(
                                        casePrefix & "Original radius preserved",
                                        originalArc.Radius = originalRadius)

                                    check(
                                        casePrefix & "Original angles preserved",
                                        originalArc.StartAngle = originalStartAngle AndAlso
                                        originalArc.EndAngle = originalEndAngle)

                                    check(
                                        casePrefix & "Original direction preserved",
                                        originalArc.IsClockwise = originalClockwise)

                                End If

                                '========================================
                                ' Recover with valid independent solution.
                                '========================================

                                Dim recoveredFeatures As List(Of ContourFeature) =
                                    PrepareSplitManufacturingGeometry(
                                        independentFeature,
                                        validSegments,
                                        501)

                                Dim independentRecovered As Boolean =
                                    recoveredFeatures IsNot Nothing AndAlso
                                    recoveredFeatures.Count = 2

                                check(
                                    casePrefix & "Independent recovery succeeds",
                                    independentRecovered)

                                check(
                                    casePrefix & "Recovery feature IDs correct",
                                    independentRecovered AndAlso
                                    recoveredFeatures(0).ID = 500 AndAlso
                                    recoveredFeatures(1).ID = 501)

                                check(
                                    casePrefix & "Recovery segment references correct",
                                    independentRecovered AndAlso
                                    Object.ReferenceEquals(
                                        recoveredFeatures(0).Path.Segments.First(),
                                        validSegments(0)) AndAlso
                                    Object.ReferenceEquals(
                                        recoveredFeatures(1).Path.Segments.First(),
                                        validSegments(1)))

                                check(
                                    casePrefix & "Recovery creates independent features",
                                    independentRecovered AndAlso
                                    Not Object.ReferenceEquals(
                                        recoveredFeatures(0),
                                        independentFeature) AndAlso
                                    Not Object.ReferenceEquals(
                                        recoveredFeatures(1),
                                        independentFeature))

                                '========================================
                                ' Recover with valid multi-segment solution.
                                '========================================

                                Dim recoveredPath As Path2D =
                                    PrepareSplitManufacturingPath(
                                        multiPath,
                                        targetPosition,
                                        validSegments)

                                Dim multiRecovered As Boolean =
                                    recoveredPath IsNot Nothing AndAlso
                                    recoveredPath.Segments.Count() = 4

                                check(
                                    casePrefix & "Multi-segment recovery succeeds",
                                    multiRecovered)

                                check(
                                    casePrefix & "Recovery creates new path",
                                    multiRecovered AndAlso
                                    Not Object.ReferenceEquals(
                                        recoveredPath,
                                        multiPath))

                                check(
                                    casePrefix & "Recovery preserves path closure",
                                    multiRecovered AndAlso
                                    recoveredPath.IsClosed = multiWasClosed)

                                Dim recoveredOrderValid As Boolean =
                                    multiRecovered

                                If multiRecovered Then

                                    Dim recoveredSegments As List(Of IPathSegment) =
                                        recoveredPath.Segments.ToList()

                                    Dim resultIndex As Integer = 0

                                    For i As Integer = 0 To originalMultiSegments.Count - 1

                                        If i = targetPosition Then

                                            If Not Object.ReferenceEquals(
                                                recoveredSegments(resultIndex),
                                                validSegments(0)) OrElse
                                                Not Object.ReferenceEquals(
                                                    recoveredSegments(resultIndex + 1),
                                                    validSegments(1)) Then

                                                recoveredOrderValid = False

                                            End If

                                            resultIndex += 2

                                        Else

                                            If Not Object.ReferenceEquals(
                                                recoveredSegments(resultIndex),
                                                originalMultiSegments(i)) Then

                                                recoveredOrderValid = False

                                            End If

                                            resultIndex += 1

                                        End If

                                    Next

                                End If

                                check(
                                    casePrefix & "Recovery preserves replacement and adjacent order",
                                    recoveredOrderValid)

                                '----------------------------------------
                                ' Verify source after successful recovery.
                                '----------------------------------------

                                check(
                                    casePrefix & "Recovery preserves independent source",
                                    independentFeature.ID = 500 AndAlso
                                    Object.ReferenceEquals(
                                        independentFeature.Path,
                                        independentPath) AndAlso
                                    independentPath.Segments.Count() = 1 AndAlso
                                    Object.ReferenceEquals(
                                        independentPath.Segments.First(),
                                        original))

                                Dim finalSourceSegments As List(Of IPathSegment) =
                                    multiPath.Segments.ToList()

                                Dim finalSourceValid As Boolean =
                                    finalSourceSegments.Count =
                                    originalMultiSegments.Count

                                If finalSourceValid Then

                                    For i As Integer = 0 To originalMultiSegments.Count - 1

                                        If Not Object.ReferenceEquals(
                                            finalSourceSegments(i),
                                            originalMultiSegments(i)) Then

                                            finalSourceValid = False
                                            Exit For

                                        End If

                                    Next

                                End If

                                check(
                                    casePrefix & "Recovery preserves multi-segment source",
                                    finalSourceValid AndAlso
                                    multiPath.IsClosed = multiWasClosed)

                            Next

                        Next
                    Next
                Next
            Next
        Next

        Debug.WriteLine("------------------------------------")
        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("====================================")

    End Sub


End Module
