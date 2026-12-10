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

