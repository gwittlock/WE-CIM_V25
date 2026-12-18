Imports FabV25_WIN8.ToolShapes
Imports FabV25_WIN8.WE_ENG_V25_0.Core.Models
Public Enum TrimExtendGeometryFilter

    AllGeometry = 0
    PartGeo = 1
    ManufacturingGeo = 2

End Enum
Public Enum SelectionFilter
    None = 0

    ' Part Geometry
    Line = 1 << 0
    Circle = 1 << 1
    Arc = 1 << 2
    Polyline = 1 << 3
    Rectangle = 1 << 4
    Point = 1 << 5

    ' Manufacturing Model
    Hole = 1 << 6
    Contour = 1 << 7

    ' Pattern Instances
    PatternInstance = 1 << 8

    ' Part Geometry only
    AllGeometry = Line Or Circle Or Arc Or
                  Polyline Or Rectangle Or Point

End Enum

Public Class SelectionManager

#Region "State"

    Public Property SheetXExtent As Double
    Public Property SheetYExtent As Double
    Private _geoEntities As New List(Of GeoEntity)
    Private _machiningFeatures As New List(Of MachiningFeature)
    Private _patternInstances As New List(Of PatternInstance)
    Private _patterns As New List(Of Pattern)

    Public ReadOnly Property GeoEntities As IEnumerable(Of GeoEntity)
        Get
            Return _geoEntities
        End Get
    End Property
    Private _geoProfiles As New List(Of GeoProfile)
    Private _geoSpatialIndex As QuadTree(Of GeoEntity)

    Private ReadOnly _selected As New HashSet(Of isSelectable)

    Public ReadOnly Property SelectedObjects As IReadOnlyCollection(Of isSelectable)
        Get
            Return _selected.ToList().AsReadOnly()
        End Get
    End Property
    Private _nativeHovered As isSelectable

#End Region

#Region "Events"

    Public Event SelectionChanged As Action(Of IEnumerable(Of isSelectable))
    Public Event HoverChanged As Action(Of isSelectable)

#End Region

#Region "Selection icon states"

    'Public Enum SELECTION_FILTER
    '    SEL_NONE = &H0
    '    SEL_LAYER = &H1         'OBSOLETE
    '    SEL_WORK = &H2
    '    SEL_TOOL = &H4
    '    SEL_POINT = &H8
    '    SEL_LINE = &H10
    '    SEL_ARC = &H20
    '    SEL_HOLE = &H40
    '    SEL_PROFILE = &H80
    '    SEL_COMMAND = &H100
    '    SEL_FEATURE = &H200
    '    SEL_SEQUENCE = &H400
    '    SEL_PATTERN = &H800
    '    SEL_ALL = &HFFF
    'End Enum

#End Region

#Region "Public Access"

    Public ReadOnly Property Selected As IEnumerable(Of isSelectable)
        Get
            Return _selected
        End Get
    End Property

    Public ReadOnly Property NativeHovered As isSelectable
        Get
            Return _nativeHovered
        End Get
    End Property

    Public ReadOnly Property HasSelection As Boolean
        Get
            Return _selected.Count > 0
        End Get
    End Property

#End Region

#Region "Initialization"


    Public Sub SetGeoEntities(entities As IEnumerable(Of GeoEntity))

        If entities Is Nothing Then
            _geoEntities = New List(Of GeoEntity)
        Else
            _geoEntities = entities.ToList()
        End If

        ' Invalidate the native spatial index.
        _geoSpatialIndex = Nothing

    End Sub


    Public Sub BuildGeoSpatialIndex()

        _geoSpatialIndex = Nothing

        If _geoEntities Is Nothing OrElse
       _geoEntities.Count = 0 Then
            Return
        End If

        Dim minX As Single = Single.MaxValue
        Dim minY As Single = Single.MaxValue
        Dim maxX As Single = Single.MinValue
        Dim maxY As Single = Single.MinValue

        Dim validEntities As New List(Of GeoEntity)

        For Each ent As GeoEntity In _geoEntities

            Dim b As RectangleF = GetBounds(ent)

            If b = RectangleF.Empty Then Continue For

            validEntities.Add(ent)

            minX = Math.Min(minX, b.Left)
            minY = Math.Min(minY, b.Top)
            maxX = Math.Max(maxX, b.Right)
            maxY = Math.Max(maxY, b.Bottom)

        Next

        ' No valid geometry bounds.
        If validEntities.Count = 0 Then Return

        '    Debug.WriteLine(
        '"NATIVE GEO VALID BOUNDS = " &
        'validEntities.Count)

        Dim rootBounds As New RectangleF(
        minX,
        minY,
        maxX - minX,
        maxY - minY)

        _geoSpatialIndex =
        New QuadTree(Of GeoEntity)(rootBounds, 8)

        For Each ent As GeoEntity In validEntities

            Dim b As RectangleF = GetBounds(ent)

            _geoSpatialIndex.Insert(
            New QuadTree(Of GeoEntity).QuadItem With {
                .Bounds = b,
                .Value = ent
            })

        Next

        Dim queryResults As List(Of GeoEntity) =
    _geoSpatialIndex.Query(rootBounds)

        '    Debug.WriteLine(
        '"NATIVE GEO QUADTREE QUERY COUNT = " &
        'queryResults.Count)

        '    Debug.WriteLine(
        '"NATIVE GEO SPATIAL INDEX BUILT")
    End Sub

    Public Sub SetMachiningFeatures(features As IEnumerable(Of MachiningFeature))

        If features Is Nothing Then
            _machiningFeatures = New List(Of MachiningFeature)
        Else
            _machiningFeatures = features.ToList()
        End If

    End Sub

    Public Sub SetPatternInstances(instances As IEnumerable(Of PatternInstance))

        If instances Is Nothing Then
            _patternInstances = New List(Of PatternInstance)
        Else
            _patternInstances = instances.ToList()
        End If

    End Sub


    Public Sub SetPatterns(patterns As IEnumerable(Of Pattern))

        If patterns Is Nothing Then
            _patterns = New List(Of Pattern)
        Else
            _patterns = patterns.ToList()
        End If

    End Sub

    Private Function GetPatternForInstance(
    instance As PatternInstance) As Pattern

        If instance Is Nothing Then
            Return Nothing
        End If

        Return _patterns.FirstOrDefault(
        Function(p) p IsNot Nothing AndAlso
                    p.ID = instance.PatternID)

    End Function

    Private Function WorldToPatternPoint(
    ptWorld As PointF,
    instance As PatternInstance) As PointF

        'Remove the Instance translation.
        Dim dx As Double = ptWorld.X - instance.X
        Dim dy As Double = ptWorld.Y - instance.Y

        'Apply the inverse rotation.
        Dim radians As Double =
        -instance.Angle * Math.PI / 180.0

        Dim cosA As Double = Math.Cos(radians)
        Dim sinA As Double = Math.Sin(radians)

        Dim patternX As Double =
        dx * cosA - dy * sinA

        Dim patternY As Double =
        dx * sinA + dy * cosA

        Return New PointF(
        CSng(patternX),
        CSng(patternY))

    End Function


    Private Function HitTestPatternInstanceAtPoint(
    ptWorld As PointF,
    tolWorld As Single) As PatternInstance

        If _patternInstances Is Nothing Then
            Return Nothing
        End If

        For Each instance As PatternInstance In _patternInstances

            If instance Is Nothing Then Continue For

            'Find the Pattern definition.
            Dim pattern As Pattern =
            GetPatternForInstance(instance)

            If pattern Is Nothing Then Continue For

            'Convert the mouse position into Pattern coordinates.
            Dim ptPattern As PointF =
            WorldToPatternPoint(ptWorld, instance)

            'Check the geometry belonging to the Pattern.
            For Each entity As GeoEntity In pattern.Geometry

                If entity Is Nothing Then Continue For


                'Test lines and circles belonging to the Pattern.
                If TypeOf entity Is GeoLine Then

                    Dim distance As Single =
                        EvaluateDistance(entity, ptPattern)

                    If distance <= tolWorld Then
                        Return instance
                    End If

                ElseIf TypeOf entity Is GeoCircle Then

                    Dim circle As GeoCircle = DirectCast(entity, GeoCircle)

                    If circle.Center Is Nothing Then Continue For

                    Dim dx As Double = ptPattern.X - circle.Center.X
                    Dim dy As Double = ptPattern.Y - circle.Center.Y

                    Dim distanceToCenter As Double =
                        Math.Sqrt(dx * dx + dy * dy)

                    'Hit-test the circle circumference.
                    Dim distanceToCircle As Double =
                        Math.Abs(distanceToCenter - circle.Radius)

                    If distanceToCircle <= tolWorld Then
                        Return instance
                    End If


                ElseIf TypeOf entity Is GeoArc Then

                    Dim distance As Single =
        EvaluateDistance(entity, ptPattern)

                    If distance <= tolWorld Then
                        Return instance
                    End If


                ElseIf TypeOf entity Is GeoPoint Then

                    Dim point As GeoPoint = DirectCast(entity, GeoPoint)

                    Dim dx As Double = ptPattern.X - point.X
                    Dim dy As Double = ptPattern.Y - point.Y

                    Dim distance As Double =
                        Math.Sqrt(dx * dx + dy * dy)

                    If distance <= tolWorld Then
                        Return instance
                    End If
                End If


            Next

        Next

        Return Nothing

    End Function


    Public Sub RegisterMachiningFeature(feature As MachiningFeature)

        If feature Is Nothing Then Return

        If Not _machiningFeatures.Contains(feature) Then

            _machiningFeatures.Add(feature)

            DiagnosticLogger.Write(
            "REGISTER FEATURE" &
            " | Type=" & feature.GetType().Name &
            " | ID=" & feature.ID &
            " | Total=" & _machiningFeatures.Count)

            Dim hole As HoleFeature = TryCast(feature, HoleFeature)

            If hole IsNot Nothing Then

                DiagnosticLogger.Write(
                "HOLE DATA" &
                " | X=" & hole.X.ToString("F4") &
                " | Y=" & hole.Y.ToString("F4") &
                " | SourceGeometryID=" & hole.SourceGeometryID &
                " | ToolSetupMemberID=" & hole.ToolSetupMemberID)

            End If

            'Debug.WriteLine(
            '"MM FEATURE REGISTERED: " &
            'feature.FeatureType.ToString() &
            '" | TOTAL = " &
            '_machiningFeatures.Count)

        End If

    End Sub

    Public Sub UnregisterMachiningFeature(feature As MachiningFeature)

        If feature Is Nothing Then Return

        _machiningFeatures.Remove(feature)

        ' Remove stale selection state.
        _selected.Remove(feature)
        feature.IsSelected = False
        feature.IsHovered = False

        If Object.ReferenceEquals(_nativeHovered, feature) Then
            _nativeHovered = Nothing
        End If

    End Sub



#End Region

#Region "Selection Entry Point (PRIMARY API)"
    Public Function SelectAtPoint(
    ptWorld As PointF,
    tolWorld As Single,
    selectionMode As GeometryTypeEnum?,
    selectionFilter As SelectionFilter,
    Optional deselect As Boolean = False,
    Optional profileSelectionEnabled As Boolean = False) As isSelectable


        Dim nativeHit As isSelectable = Nothing


        '---------------------------------------------
        ' Pattern Instance selection
        '---------------------------------------------

        If Not profileSelectionEnabled AndAlso
           ((selectionFilter And SelectionFilter.Line) <> SelectionFilter.None OrElse
            (selectionFilter And SelectionFilter.Circle) <> SelectionFilter.None OrElse
            (selectionFilter And SelectionFilter.Arc) <> SelectionFilter.None) Then


            Dim patternHit As PatternInstance =
        HitTestPatternInstanceAtPoint(ptWorld, tolWorld)

            If patternHit IsNot Nothing Then

                If deselect Then
                    ApplyDeselection(patternHit)
                Else
                    ApplySelection(patternHit)
                End If

                Return patternHit

            End If

        End If

        ' Manufacturing Model Hole selection.
        If (selectionFilter And SelectionFilter.Hole) <> SelectionFilter.None Then

            Dim holeHit As MachiningFeature =
    HitTestHoleAtPoint(ptWorld, tolWorld)

            If holeHit IsNot Nothing Then

                If deselect Then
                    ApplyDeselection(holeHit)
                Else
                    ApplySelection(holeHit)

                    DiagnosticLogger.Write(
    "MANUFACTURING FEATURE SELECTED" &
    " | Type=" & holeHit.GetType().Name &
    " | ID=" & holeHit.ID.ToString() &
    " | IsSelected=" & holeHit.IsSelected.ToString())

                End If


                Return holeHit

            End If

        End If


        ' Manufacturing Model contour selection.
        If Not profileSelectionEnabled AndAlso
   ((selectionFilter And SelectionFilter.Line) <> SelectionFilter.None OrElse
    (selectionFilter And SelectionFilter.Arc) <> SelectionFilter.None OrElse
    (selectionFilter And SelectionFilter.Circle) <> SelectionFilter.None) Then

            Dim contourHit As ContourFeature =
            HitTestContourAtPoint(
                ptWorld,
                tolWorld,
                selectionFilter)

            If contourHit IsNot Nothing Then

                If deselect Then
                    ApplyDeselection(contourHit)
                Else
                    ApplySelection(contourHit)
                End If

                Return contourHit

            End If

        End If

        If profileSelectionEnabled Then

            ' Find the underlying geometric entity.
            Dim geoHit As GeoEntity =
        TryCast(
            HitTestGeoAtPoint(
                ptWorld,
                tolWorld,
                Nothing,
                SelectionFilter.AllGeometry),
            GeoEntity)

            If geoHit IsNot Nothing Then
                nativeHit = FindProfileForEntity(geoHit)
            End If

        Else

            ' Preserve existing primitive selection behavior.
            nativeHit = HitTestGeoAtPoint(
        ptWorld,
        tolWorld,
        selectionMode,
        selectionFilter)

        End If

        If nativeHit IsNot Nothing Then

            If deselect Then
                ApplyDeselection(nativeHit)
            Else
                ApplySelection(nativeHit)
            End If

        End If

        '    Debug.WriteLine(
        '"NATIVE SELECTION: " &
        'If(nativeHit Is Nothing,
        '   "NO HIT",
        '   nativeHit.GetType().Name &
        '   " Selected=" & nativeHit.IsSelected.ToString()))
        Return nativeHit

    End Function

#End Region




    Private Function HitTestGeoAtPoint(
    ptWorld As PointF,
    tolWorld As Single,
    Optional selectionMode As GeometryTypeEnum? = Nothing,
    Optional selectionFilter As SelectionFilter? = Nothing) As isSelectable

        Dim candidates As List(Of GeoEntity)

        If _geoSpatialIndex IsNot Nothing Then

            candidates = _geoSpatialIndex.Query(
            New RectangleF(
                ptWorld.X - tolWorld,
                ptWorld.Y - tolWorld,
                tolWorld * 2,
                tolWorld * 2))

            If candidates.Count = 0 Then
                candidates = _geoEntities
            End If

        Else
            candidates = _geoEntities
        End If

        Dim best As HitResult = Nothing

        For Each ent As GeoEntity In candidates

            'Exclude geometry on hidden layers.
            If TypeOf ent.Association Is Layer Then

                If Not DirectCast(ent.Association, Layer).Visible Then
                    Continue For
                End If

            End If

            If Not IsGeoSelectionModeMatch(ent, selectionMode) Then
                Continue For
            End If

            If selectionFilter.HasValue AndAlso
                 Not IsEntityAllowedBySelectionFilter(ent, selectionFilter.Value) Then

                Continue For
            End If

            Dim d As Single =
            EvaluateDistance(ent, ptWorld)

            If d > tolWorld Then Continue For

            Dim candidate As New HitResult With {
            .Entity = ent,
            .Distance = d,
            .Priority = GetPriority(ent)
        }

            If best Is Nothing OrElse
           IsBetter(candidate, best) Then

                best = candidate

            End If

        Next

        If best Is Nothing Then Return Nothing

        Return best.Entity

    End Function
    Public Function TestGeoHitAtPoint(
    ptWorld As PointF,
    tolWorld As Single) As Boolean

        Dim hit As isSelectable =
        HitTestGeoAtPoint(ptWorld, tolWorld)

        'If hit IsNot Nothing Then
        '    Debug.WriteLine(
        '    "NATIVE HIT ENTITY TYPE = " &
        '    hit.GetType().Name)
        'End If

        Return hit IsNot Nothing

    End Function
    Private Function HitTestHoleAtPoint(
    ptWorld As PointF,
    tolWorld As Single) As MachiningFeature

        Dim bestHole As MachiningFeature = Nothing
        Dim bestDistance As Double = Double.MaxValue

        For Each hole As HoleFeature In
        _machiningFeatures.OfType(Of HoleFeature)()

            Dim tool As Tool = Nothing
            Dim shape As ToolShape = Nothing

            If Not ToolShapeResolver.TryResolve(
    hole.ToolSetupMemberID,
    tool,
    shape) Then

                Continue For

            End If


            ' Convert world coordinates to tool-local coordinates.
            'Translate the mouse point relative to the hole center.
            Dim dx As Double = ptWorld.X - hole.X
            Dim dy As Double = ptWorld.Y - hole.Y

            'Convert the operator's angle from degrees to radians.
            Dim angleRadians As Double =
    hole.Angle * Math.PI / 180.0

            'Inverse rotation: world coordinates to tool-local coordinates.
            Dim cosA As Double = Math.Cos(angleRadians)
            Dim sinA As Double = Math.Sin(angleRadians)

            Dim localPoint As New PointF(
    CSng(dx * cosA + dy * sinA),
    CSng(-dx * sinA + dy * cosA))
            ' Test against the actual punch cutting profile.
            Dim isInside As Boolean =
    Geometry2D.IsPointInsidePath(
        shape.CuttingProfile,
        localPoint)

            Dim distanceToPunch As Double =
    If(isInside,
       0.0,
       DistanceToToolProfile(
           shape.CuttingProfile,
           localPoint))
            If distanceToPunch <= tolWorld AndAlso
   distanceToPunch < bestDistance Then

                bestDistance = distanceToPunch
                bestHole = hole

            End If

        Next

        '-----------------------------------------
        ' Hit-test parameterized hole arrangements
        '-----------------------------------------
        For Each row As MachiningFeature In
            _machiningFeatures.Where(Function(feature) HolePatternGeometry.IsHoleArrangement(feature))

            Dim tool As Tool = Nothing
            Dim shape As ToolShape = Nothing

            If Not ToolShapeResolver.TryResolve(
                row.ToolSetupMemberID,
                tool,
                shape) Then

                Continue For
            End If

            Dim centers = HolePatternGeometry.GetArrangementPoints(row, SheetXExtent, SheetYExtent)
            For hitIndex As Integer = 0 To centers.Count - 1
                Dim holeCenter As PointD = centers(hitIndex)
                Dim angleRadians As Double =
                    (HolePatternGeometry.GetArrangementOrientation(row, hitIndex) Mod 360.0) * Math.PI / 180.0
                Dim cosA As Double = Math.Cos(angleRadians)
                Dim sinA As Double = Math.Sin(angleRadians)

                Dim dx As Double = ptWorld.X - holeCenter.X
                Dim dy As Double = ptWorld.Y - holeCenter.Y

                Dim localPoint As New PointF(
                    CSng(dx * cosA + dy * sinA),
                    CSng(-dx * sinA + dy * cosA))

                Dim isInside As Boolean =
                    Geometry2D.IsPointInsidePath(
                        shape.CuttingProfile,
                        localPoint)

                Dim distanceToPunch As Double =
                    If(isInside,
                       0.0,
                       DistanceToToolProfile(
                           shape.CuttingProfile,
                           localPoint))

                If distanceToPunch <= tolWorld AndAlso
                   distanceToPunch < bestDistance Then

                    bestDistance = distanceToPunch
                    bestHole = row

                End If

            Next

        Next

        Return bestHole

    End Function

#Region "Hover"
    Public Sub UpdateHover(ptWorld As PointF, tolWorld As Single)

        ' Hit-test native Part Geometry.
        Dim nativeHit As isSelectable =
        HitTestGeoAtPoint(ptWorld, tolWorld)



        ' Include Manufacturing Model holes.
        Dim holeHit As MachiningFeature =
    HitTestHoleAtPoint(ptWorld, tolWorld)

        If holeHit IsNot Nothing Then
            nativeHit = holeHit
        End If

        ' Include Manufacturing Model contours.
        Dim contourHit As ContourFeature =
    HitTestContourAtPoint(ptWorld, tolWorld)

        If contourHit IsNot Nothing Then
            nativeHit = contourHit
        End If

        '---------------------------------------------
        ' Include Pattern Instances.
        '---------------------------------------------
        Dim patternHit As PatternInstance =
    HitTestPatternInstanceAtPoint(ptWorld, tolWorld)

        If patternHit IsNot Nothing Then
            nativeHit = patternHit
        End If

        ' Update native hover state.
        If Not Object.ReferenceEquals(nativeHit, _nativeHovered) Then

            If _nativeHovered IsNot Nothing Then
                _nativeHovered.IsHovered = False
            End If

            _nativeHovered = nativeHit

            If _nativeHovered IsNot Nothing Then
                _nativeHovered.IsHovered = True
            End If

            RaiseEvent HoverChanged(_nativeHovered)

        End If

    End Sub



    Public Sub SetHoveredObject(ent As isSelectable)

        If Object.ReferenceEquals(ent, _nativeHovered) Then Return

        ' Clear previous hover
        If _nativeHovered IsNot Nothing Then
            _nativeHovered.IsHovered = False
        End If

        ' Set new hover
        _nativeHovered = ent

        If _nativeHovered IsNot Nothing Then
            _nativeHovered.IsHovered = True
        End If

        RaiseEvent HoverChanged(_nativeHovered)

    End Sub




#End Region

#Region "Selection Core"
    Private Sub ApplySelection(ent As isSelectable)

        If ent Is Nothing Then Return

        If Not _selected.Contains(ent) Then

            _selected.Add(ent)
            ent.IsSelected = True

            RaiseEvent SelectionChanged(_selected)

        End If

    End Sub


    Private Sub ApplyDeselection(ent As isSelectable)

        If ent Is Nothing Then Return

        If _selected.Contains(ent) Then

            _selected.Remove(ent)
            ent.IsSelected = False

            RaiseEvent SelectionChanged(_selected)

        End If

    End Sub



    Public Sub DeselectEntityFromProfile(
    profile As GeoProfile,
    entityToDeselect As GeoEntity)

        If profile Is Nothing OrElse entityToDeselect Is Nothing Then Return
        If profile.Entities Is Nothing Then Return

        ' Only perform this transition if the profile is selected.
        If Not _selected.Contains(profile) Then Return

        ' Verify the entity belongs to the profile.
        If Not profile.Entities.Contains(entityToDeselect) Then Return

        ' Remove the profile selection.
        _selected.Remove(profile)
        profile.IsSelected = False

        ' Preserve selection of all other profile entities.
        For Each entity As GeoEntity In profile.Entities

            If entity Is Nothing Then Continue For

            If entity Is entityToDeselect Then
                _selected.Remove(entity)
                entity.IsSelected = False
            Else
                _selected.Add(entity)
                entity.IsSelected = True
            End If

        Next

        ' Notify the application once.
        RaiseEvent SelectionChanged(_selected)

    End Sub





    Public Sub SetObjectSelected(
    ent As isSelectable,
    selected As Boolean)

        If ent Is Nothing Then Return

        If selected Then
            ApplySelection(ent)
        Else
            ApplyDeselection(ent)
        End If

    End Sub



    Public Sub Clear()

        For Each s In _selected
            s.IsSelected = False
        Next

        _selected.Clear()
        RaiseEvent SelectionChanged(_selected)

    End Sub

    Public Sub SelectAll()

        ' Manufacturing features may exist without any native geometry.
        For Each ent As GeoEntity In _geoEntities

            If ent Is Nothing Then
                Continue For
            End If

            If Not _selected.Contains(ent) Then
                _selected.Add(ent)
            End If

            ent.IsSelected = True

        Next

        For Each feature As MachiningFeature In _machiningFeatures

            If feature Is Nothing Then
                Continue For
            End If

            If Not _selected.Contains(feature) Then
                _selected.Add(feature)
            End If

            feature.IsSelected = True

        Next

        'Select all Pattern Instances.
        For Each instance As PatternInstance In _patternInstances

            If instance Is Nothing Then
                Continue For
            End If

            If Not _selected.Contains(instance) Then
                _selected.Add(instance)
            End If

            instance.IsSelected = True

        Next


        RaiseEvent SelectionChanged(_selected)

    End Sub

    Public Sub SelectAllByFilter(
    selectionMode As GeometryTypeEnum?,
    selectionFilter As SelectionFilter,
    profileSelectionEnabled As Boolean)

        'Debug.WriteLine("ENTERED SelectionManager.SelectAllByFilter")

        'Debug.WriteLine(
        '$"ProfileSelectionEnabled={profileSelectionEnabled}, " &
        '$"SelectionFilter={selectionFilter}")

        '-----------------------------------------
        ' Native profile selection
        '-----------------------------------------
        If profileSelectionEnabled Then

            Dim profileCount As Integer =
            If(_geoProfiles Is Nothing, 0, _geoProfiles.Count)

            'Debug.WriteLine(
            '$"SelectionManager Profile Count={profileCount}")

            If _geoProfiles IsNot Nothing Then

                For Each profile As GeoProfile In _geoProfiles

                    If profile Is Nothing Then Continue For

                    _selected.Add(profile)
                    profile.IsSelected = True

                Next

            End If

        Else

            '-----------------------------------------
            ' Native primitive geometry selection
            '-----------------------------------------
            If _geoEntities IsNot Nothing Then

                For Each ent As GeoEntity In _geoEntities

                    If ent Is Nothing Then Continue For

                    If selectionMode.HasValue Then

                        Dim typeMatches As Boolean = False

                        Select Case selectionMode.Value

                            Case GeometryTypeEnum.Line
                                typeMatches = TypeOf ent Is GeoLine

                            Case GeometryTypeEnum.Circle
                                typeMatches = TypeOf ent Is GeoCircle

                            Case GeometryTypeEnum.Arc
                                typeMatches = TypeOf ent Is GeoArc

                            Case GeometryTypeEnum.Point
                                typeMatches = TypeOf ent Is GeoPoint

                        End Select

                        If Not typeMatches Then Continue For

                    End If

                    If Not IsEntityAllowedBySelectionFilter(
                    ent, selectionFilter) Then

                        Continue For

                    End If

                    _selected.Add(ent)
                    ent.IsSelected = True

                Next

            End If

        End If



        '-----------------------------------------
        ' Manufacturing Model hole selection
        '-----------------------------------------
        If Not profileSelectionEnabled AndAlso
   (selectionFilter And SelectionFilter.Hole) <> SelectionFilter.None Then

            If _machiningFeatures IsNot Nothing Then

                For Each feature As MachiningFeature In _machiningFeatures

                    If TypeOf feature Is HoleFeature OrElse
                       HolePatternGeometry.IsHoleArrangement(feature) Then

                        _selected.Add(feature)
                        feature.IsSelected = True

                    End If

                Next

            End If

        End If

        'Select all Pattern Instances.
        For Each instance As PatternInstance In _patternInstances

            If instance Is Nothing Then
                Continue For
            End If

            If Not _selected.Contains(instance) Then
                _selected.Add(instance)
            End If

            instance.IsSelected = True

        Next
        '-----------------------------------------
        ' Report selection results
        '-----------------------------------------
        'Debug.WriteLine(
        '$"SelectionManager Selected Count={_selected.Count}")

        RaiseEvent SelectionChanged(_selected)

    End Sub

    Private Function HitTestContourAtPoint(
    ptWorld As PointF,
    tolWorld As Single,
    Optional selectionFilter As SelectionFilter =
        SelectionFilter.AllGeometry) As ContourFeature

        Dim bestContour As ContourFeature = Nothing
        Dim bestDistance As Double = Double.MaxValue

        For Each contour As ContourFeature In
        _machiningFeatures.OfType(Of ContourFeature)()

            If contour.Path Is Nothing Then Continue For

            For Each segment As IPathSegment In contour.Path.Segments

                Dim requiredFilter As SelectionFilter

                If TypeOf segment Is LineSegment2D Then

                    requiredFilter = SelectionFilter.Line

                ElseIf TypeOf segment Is ArcSegment2D Then

                    Dim arc As ArcSegment2D =
                    DirectCast(segment, ArcSegment2D)

                    Dim sweep As Double =
                    Geometry2D.GetDirectedArcSweep(
                        arc.StartAngle,
                        arc.EndAngle,
                        arc.IsClockwise)

                    If Double.IsNaN(sweep) OrElse
                   Double.IsInfinity(sweep) OrElse
                   sweep <= 0.000000000001R Then

                        Continue For

                    End If

                    If Math.Abs(sweep - 2.0R * Math.PI) <=
                   0.000000000001R Then

                        requiredFilter = SelectionFilter.Circle

                    Else

                        requiredFilter = SelectionFilter.Arc

                    End If

                Else

                    Continue For

                End If

                If (selectionFilter And requiredFilter) =
               SelectionFilter.None Then

                    Continue For

                End If

                Dim distance As Double

                If requiredFilter = SelectionFilter.Circle Then

                    Dim arc As ArcSegment2D =
                    DirectCast(segment, ArcSegment2D)

                    Dim dx As Double =
                    CDbl(ptWorld.X) - arc.CenterD.X

                    Dim dy As Double =
                    CDbl(ptWorld.Y) - arc.CenterD.Y

                    distance = Math.Abs(
                    Math.Sqrt(dx * dx + dy * dy) -
                    arc.Radius)

                Else

                    distance =
                    EvaluateTrimExtendSegmentDistance(
                        segment,
                        ptWorld)

                End If

                If Double.IsNaN(distance) OrElse
               Double.IsInfinity(distance) Then

                    Continue For

                End If

                If distance <= tolWorld AndAlso
               distance < bestDistance Then

                    bestDistance = distance
                    bestContour = contour

                End If

            Next

        Next

        Return bestContour

    End Function


    Public Sub SelectByLayer(layerName As String)

        If String.IsNullOrWhiteSpace(layerName) Then
            Return
        End If

        If _geoEntities Is Nothing OrElse
       _geoEntities.Count = 0 Then
            Return
        End If

        Dim selectionChanged As Boolean = False

        For Each ent As GeoEntity In _geoEntities

            If ent Is Nothing Then Continue For

            Dim layer As Layer =
            TryCast(ent.Association, Layer)

            If layer Is Nothing Then Continue For

            If Not String.Equals(
            layer.Name,
            layerName,
            StringComparison.OrdinalIgnoreCase) Then

                Continue For
            End If

            If Not _selected.Contains(ent) Then
                _selected.Add(ent)
                selectionChanged = True
            End If

            ent.IsSelected = True

        Next

        If selectionChanged Then
            RaiseEvent selectionChanged(_selected)
        End If

    End Sub

    Public Sub SelectGeoByWindow(
    worldRect As RectangleF,
    selectionFilter As SelectionFilter,
    Optional isReverseWindow As Boolean = False,
    Optional deselect As Boolean = False,
    Optional profileSelectionEnabled As Boolean = False)

        If worldRect.Width <= 0 OrElse
       worldRect.Height <= 0 Then

            Return
        End If

        '====================================================
        ' 1. PROFILE WINDOW SELECTION
        '====================================================

        If profileSelectionEnabled Then

            If _geoProfiles Is Nothing Then Return

            For Each profile As GeoProfile In _geoProfiles

                If profile Is Nothing OrElse
               profile.Entities Is Nothing OrElse
               profile.Entities.Count = 0 Then

                    Continue For
                End If

                Dim profileMatches As Boolean = False

                If isReverseWindow Then

                    ' Right-to-left:
                    ' Any member intersecting the window qualifies.

                    For Each ent As GeoEntity In profile.Entities

                        If ent Is Nothing Then Continue For

                        Dim matches As Boolean =
                        IsGeoEntityFullyInsideWindow(
                            ent, worldRect)

                        If TypeOf ent Is GeoLine Then

                            matches = matches OrElse
                            IsGeoLineIntersectingWindow(
                                DirectCast(ent, GeoLine),
                                worldRect)

                        ElseIf TypeOf ent Is GeoCircle Then

                            matches = matches OrElse
                            IsGeoCircleIntersectingWindow(
                                DirectCast(ent, GeoCircle),
                                worldRect)

                        ElseIf TypeOf ent Is GeoArc Then

                            matches = matches OrElse
                            IsGeoArcIntersectingWindow(
                                DirectCast(ent, GeoArc),
                                worldRect)

                        End If

                        If matches Then
                            profileMatches = True
                            Exit For
                        End If

                    Next

                Else

                    ' Left-to-right:
                    ' Every member must be fully enclosed.

                    profileMatches = True

                    For Each ent As GeoEntity In profile.Entities

                        If ent Is Nothing OrElse
                       Not IsGeoEntityFullyInsideWindow(
                           ent, worldRect) Then

                            profileMatches = False
                            Exit For

                        End If

                    Next

                End If

                If Not profileMatches Then Continue For

                If deselect Then
                    ApplyDeselection(profile)
                Else
                    ApplySelection(profile)
                End If

            Next

            Return

        End If


        '====================================================
        ' 2. NATIVE PART GEOMETRY WINDOW SELECTION
        '====================================================

        If _geoEntities IsNot Nothing Then

            For Each ent As GeoEntity In _geoEntities

                If ent Is Nothing Then Continue For

                ' Respect the toolbar selection filter.

                If Not IsEntityAllowedBySelectionFilter(
                ent, selectionFilter) Then

                    Continue For

                End If

                ' Regular window requires full containment.

                Dim isInside As Boolean =
                IsGeoEntityFullyInsideWindow(
                    ent, worldRect)

                Dim isIntersecting As Boolean = False

                If isReverseWindow Then

                    If TypeOf ent Is GeoLine Then

                        isIntersecting =
                        IsGeoLineIntersectingWindow(
                            DirectCast(ent, GeoLine),
                            worldRect)

                    ElseIf TypeOf ent Is GeoCircle Then

                        isIntersecting =
                        IsGeoCircleIntersectingWindow(
                            DirectCast(ent, GeoCircle),
                            worldRect)

                    ElseIf TypeOf ent Is GeoArc Then

                        isIntersecting =
                        IsGeoArcIntersectingWindow(
                            DirectCast(ent, GeoArc),
                            worldRect)

                    End If

                End If

                If Not isInside AndAlso
               Not isIntersecting Then

                    Continue For

                End If

                If deselect Then
                    ApplyDeselection(ent)
                Else
                    ApplySelection(ent)
                End If

            Next

        End If

        '====================================================
        ' MANUFACTURING MODEL CONTOUR WINDOW SELECTION
        '====================================================

        If Not profileSelectionEnabled AndAlso
   (selectionFilter And SelectionFilter.Line) <> SelectionFilter.None AndAlso
   _machiningFeatures IsNot Nothing Then

            For Each contour As ContourFeature In
        _machiningFeatures.OfType(Of ContourFeature)()

                If contour.Path Is Nothing Then Continue For

                Dim matches As Boolean = False
                Dim hasLine As Boolean = False

                If isReverseWindow Then

                    ' Right-to-left: any line intersecting the window.
                    For Each segment As IPathSegment In contour.Path.Segments

                        Dim line As LineSegment2D =
                    TryCast(segment, LineSegment2D)

                        If line Is Nothing Then Continue For

                        hasLine = True
                        If IsGeoLineIntersectingWindow(line, worldRect) Then

                            matches = True
                            Exit For

                        End If
                    Next

                Else

                    ' Left-to-right: every line must be enclosed.
                    matches = True

                    For Each segment As IPathSegment In contour.Path.Segments

                        Dim line As LineSegment2D =
                    TryCast(segment, LineSegment2D)

                        If line Is Nothing Then Continue For

                        hasLine = True

                        If Not worldRect.Contains(line.StartPoint) OrElse
                   Not worldRect.Contains(line.EndPoint) Then

                            matches = False
                            Exit For

                        End If

                    Next

                End If

                If Not hasLine OrElse Not matches Then Continue For

                If deselect Then
                    ApplyDeselection(contour)
                Else
                    ApplySelection(contour)
                End If

            Next

        End If
        '====================================================
        ' 3. MANUFACTURING MODEL HOLE WINDOW SELECTION
        '====================================================

        If (selectionFilter And SelectionFilter.Hole) <>
        SelectionFilter.None Then

            If _machiningFeatures IsNot Nothing Then

                For Each feature As MachiningFeature In _machiningFeatures

                    If Not TypeOf feature Is HoleFeature AndAlso
                       Not HolePatternGeometry.IsHoleArrangement(feature) Then Continue For

                    Dim tool As Tool = Nothing
                    Dim shape As ToolShape = Nothing
                    If Not ToolShapeResolver.TryResolve(feature.ToolSetupMemberID, tool, shape) Then Continue For

                    Dim centers As List(Of PointD)
                    Dim angleForHit As Func(Of Integer, Double)
                    If TypeOf feature Is HoleFeature Then
                        Dim hole = DirectCast(feature, HoleFeature)
                        centers = New List(Of PointD) From {New PointD(hole.X, hole.Y)}
                        angleForHit = Function(i) hole.Angle
                    Else
                        centers = HolePatternGeometry.GetArrangementPoints(feature, SheetXExtent, SheetYExtent)
                        Dim arrangement As MachiningFeature = feature
                        angleForHit = Function(i) HolePatternGeometry.GetArrangementOrientation(arrangement, i)
                    End If

                    If Not HoleArrangementMatchesWindow(shape.CuttingProfile,
                        centers, angleForHit, worldRect, isReverseWindow) Then Continue For

                    If deselect Then
                        ApplyDeselection(feature)
                    Else
                        ApplySelection(feature)
                    End If

                Next

            End If

        End If

    End Sub

    Public Sub RemoveAllByFilter(
    selectionMode As GeometryTypeEnum?,
    selectionFilter As SelectionFilter,
    profileSelectionEnabled As Boolean)

        'Debug.WriteLine("ENTERED SelectionManager.RemoveAllByFilter")

        'Debug.WriteLine(
        '$"ProfileSelectionEnabled={profileSelectionEnabled}, " &
        '$"SelectionFilter={selectionFilter}")

        If _selected.Count = 0 Then Return

        Dim toRemove As New List(Of isSelectable)

        For Each selectable As isSelectable In _selected

            '-----------------------------------------
            ' Native profile selection
            '-----------------------------------------
            If profileSelectionEnabled Then

                If TypeOf selectable Is GeoProfile Then
                    toRemove.Add(selectable)
                End If

                Continue For

            End If


            '-----------------------------------------
            ' Manufacturing Model hole deselection
            '-----------------------------------------
            If (selectionFilter And SelectionFilter.Hole) <> SelectionFilter.None Then

                If TypeOf selectable Is HoleFeature OrElse
                   HolePatternGeometry.IsHoleArrangement(TryCast(selectable, MachiningFeature)) Then

                    toRemove.Add(selectable)
                    Continue For

                End If

            End If

            '-----------------------------------------
            ' Native primitive geometry selection
            '-----------------------------------------
            Dim ent As GeoEntity = TryCast(selectable, GeoEntity)

            If ent Is Nothing Then Continue For

            If selectionMode.HasValue Then

                Dim typeMatches As Boolean = False

                Select Case selectionMode.Value

                    Case GeometryTypeEnum.Line
                        typeMatches = TypeOf ent Is GeoLine

                    Case GeometryTypeEnum.Circle
                        typeMatches = TypeOf ent Is GeoCircle

                    Case GeometryTypeEnum.Arc
                        typeMatches = TypeOf ent Is GeoArc

                    Case GeometryTypeEnum.Point
                        typeMatches = TypeOf ent Is GeoPoint

                End Select

                If Not typeMatches Then Continue For

            End If

            If Not IsEntityAllowedBySelectionFilter(
            ent, selectionFilter) Then

                Continue For

            End If

            toRemove.Add(selectable)

        Next

        '-----------------------------------------
        ' Remove matching selected objects
        '-----------------------------------------
        For Each selectable As isSelectable In toRemove

            selectable.IsSelected = False
            _selected.Remove(selectable)

        Next

        'Debug.WriteLine(
        '$"Removed={toRemove.Count}, Remaining={_selected.Count}")

        RaiseEvent SelectionChanged(_selected)

    End Sub

#End Region

#Region "Hit Testing"
    Private Class HitResult
        Public Entity As isSelectable
        Public Distance As Single
        Public Priority As Integer
    End Class

    Private Function IsBetter(a As HitResult, b As HitResult) As Boolean
        If a.Priority <> b.Priority Then Return a.Priority < b.Priority
        Return a.Distance < b.Distance
    End Function

    Private Function GetPriority(ent As GeoEntity) As Integer

        If ent Is Nothing Then Return 10

        If TypeOf ent Is GeoPoint Then
            Return 0

        ElseIf TypeOf ent Is GeoLine Then
            Return 1

        ElseIf TypeOf ent Is GeoArc Then
            Return 2

        ElseIf TypeOf ent Is GeoCircle Then
            Return 3

        End If

        Return 10

    End Function

    Private Function EvaluateDistance(
    ent As GeoEntity,
    pt As PointF) As Single

        If ent Is Nothing Then Return Single.MaxValue

        If TypeOf ent Is GeoPoint Then

            Dim p = DirectCast(ent, GeoPoint)

            Return Distance(
            pt,
            New PointF(CSng(p.X), CSng(p.Y)))

        ElseIf TypeOf ent Is GeoLine Then

            Dim l = DirectCast(ent, GeoLine)

            If l.StartPoint Is Nothing OrElse
           l.EndPoint Is Nothing Then
                Return Single.MaxValue
            End If

            Return DistancePointToSegment(
            pt,
            New PointF(
                CSng(l.StartPoint.X),
                CSng(l.StartPoint.Y)),
            New PointF(
                CSng(l.EndPoint.X),
                CSng(l.EndPoint.Y)))

        ElseIf TypeOf ent Is GeoCircle Then

            Dim c = DirectCast(ent, GeoCircle)

            If c.Center Is Nothing Then Return Single.MaxValue

            Dim center As New PointF(
            CSng(c.Center.X),
            CSng(c.Center.Y))

            Return CSng(Math.Abs(
            Distance(pt, center) - c.Radius))

        ElseIf TypeOf ent Is GeoArc Then

            Dim a = DirectCast(ent, GeoArc)

            If a.Center Is Nothing Then Return Single.MaxValue

            Dim center As New PointF(
            CSng(a.Center.X),
            CSng(a.Center.Y))

            Dim radialDist As Single = Distance(pt, center)

            Dim dist As Single =
            CSng(Math.Abs(radialDist - a.Radius))

            Dim rawAng As Double =
            Math.Atan2(
                pt.Y - a.Center.Y,
                pt.X - a.Center.X) *
            180.0 / Math.PI

            Dim ang As Double = NormalizeAngle(rawAng)

            Dim angleOnArc As Boolean =
            IsAngleOnArc(
                ang,
                a.StartAngle,
                a.EndAngle,
                a.IsClockwise)

            If Not angleOnArc Then
                Return Single.MaxValue
            End If

            Return dist

        End If

        Return Single.MaxValue

    End Function
#End Region


    Private Function GetBounds(ent As GeoEntity) As RectangleF

        If ent Is Nothing Then
            Return RectangleF.Empty
        End If

        If TypeOf ent Is GeoLine Then

            Dim l = DirectCast(ent, GeoLine)

            If l.StartPoint Is Nothing OrElse
           l.EndPoint Is Nothing Then
                Return RectangleF.Empty
            End If

            Return RectangleF.FromLTRB(
            CSng(Math.Min(l.StartPoint.X, l.EndPoint.X)),
            CSng(Math.Min(l.StartPoint.Y, l.EndPoint.Y)),
            CSng(Math.Max(l.StartPoint.X, l.EndPoint.X)),
            CSng(Math.Max(l.StartPoint.Y, l.EndPoint.Y)))

        ElseIf TypeOf ent Is GeoCircle Then

            Dim c = DirectCast(ent, GeoCircle)

            If c.Center Is Nothing Then
                Return RectangleF.Empty
            End If

            Return New RectangleF(
            CSng(c.Center.X - c.Radius),
            CSng(c.Center.Y - c.Radius),
            CSng(c.Radius * 2),
            CSng(c.Radius * 2))

        ElseIf TypeOf ent Is GeoArc Then

            Dim a = DirectCast(ent, GeoArc)

            If a.Center Is Nothing Then
                Return RectangleF.Empty
            End If

            ' Conservative bounds: full enclosing circle
            Return New RectangleF(
            CSng(a.Center.X - a.Radius),
            CSng(a.Center.Y - a.Radius),
            CSng(a.Radius * 2),
            CSng(a.Radius * 2))

        ElseIf TypeOf ent Is GeoPoint Then

            Dim p = DirectCast(ent, GeoPoint)

            Return New RectangleF(
            CSng(p.X),
            CSng(p.Y),
            0.0F,
            0.0F)

        End If

        Return RectangleF.Empty

    End Function
#Region "Geometry Helpers"

    Private Function Distance(a As PointF, b As PointF) As Single
        Return CSng(Math.Sqrt((a.X - b.X) ^ 2 + (a.Y - b.Y) ^ 2))
    End Function

    Private Function DistancePointToSegment(p As PointF, a As PointF, b As PointF) As Single

        Dim ap = New PointF(p.X - a.X, p.Y - a.Y)
        Dim ab = New PointF(b.X - a.X, b.Y - a.Y)

        Dim ab2 = ab.X * ab.X + ab.Y * ab.Y
        If ab2 = 0 Then Return Distance(p, a)

        Dim t = (ap.X * ab.X + ap.Y * ab.Y) / ab2
        t = Math.Max(0, Math.Min(1, t))

        Dim closest = New PointF(a.X + ab.X * t, a.Y + ab.Y * t)
        Return Distance(p, closest)

    End Function


    Private Function DistanceToToolProfile(
    path As IPath2D,
    pt As PointF) As Double

        If path Is Nothing Then Return Double.MaxValue

        Dim bestDistance As Double = Double.MaxValue

        For Each segment As IPathSegment In path.Segments

            If segment Is Nothing Then Continue For

            Select Case segment.SegmentType

                Case PathSegmentType.Line

                    Dim distance As Double =
                    DistancePointToSegment(
                        pt,
                        segment.StartPoint,
                        segment.EndPoint)

                    bestDistance = Math.Min(
                    bestDistance,
                    distance)

                Case PathSegmentType.Arc

                    Dim arc As ArcSegment2D =
                    DirectCast(segment, ArcSegment2D)

                    Dim dx As Double = pt.X - arc.Center.X
                    Dim dy As Double = pt.Y - arc.Center.Y

                    Dim angle As Double = Math.Atan2(dy, dx)

                    Dim arcDistance As Double

                    If Geometry2D.IsAngleOnArc(
                    angle,
                    arc.StartAngle,
                    arc.EndAngle,
                    arc.IsClockwise) Then

                        ' Closest point lies on the arc circumference.
                        Dim radialDistance As Double =
                        Math.Sqrt(dx * dx + dy * dy)

                        arcDistance = Math.Abs(
                        radialDistance - arc.Radius)

                    Else

                        ' Closest point is one of the arc endpoints.
                        Dim startDistance As Double = Distance(pt, arc.StartPoint)

                        Dim endDistance As Double = Distance(pt, arc.EndPoint)

                        arcDistance = Math.Min(startDistance, endDistance)
                    End If

                    bestDistance = Math.Min(bestDistance, arcDistance)


            End Select

        Next

        Return bestDistance

    End Function



    Private Function NormalizeAngle(a As Double) As Double
        a = a Mod 360
        If a < 0 Then a += 360
        Return a
    End Function

    Private Function IsAngleOnArc(testAngle As Double,
                                  startAngle As Double,
                                  endAngle As Double,
                                  cw As Boolean) As Boolean

        testAngle = NormalizeAngle(testAngle)
        startAngle = NormalizeAngle(startAngle)
        endAngle = NormalizeAngle(endAngle)

        If Not cw Then
            If startAngle <= endAngle Then
                Return testAngle >= startAngle AndAlso testAngle <= endAngle
            Else
                Return testAngle >= startAngle OrElse testAngle <= endAngle
            End If
        Else
            If endAngle <= startAngle Then
                Return testAngle <= startAngle AndAlso testAngle >= endAngle
            Else
                Return testAngle <= startAngle OrElse testAngle >= endAngle
            End If
        End If

    End Function

#End Region


    ' The same profile geometry is used for single holes and arrangements.
    ' Forward windows require all hits; reverse windows require any hit.
    Friend Shared Function HoleArrangementMatchesWindow(
        profile As IPath2D,
        centers As List(Of PointD),
        angleDegrees As Double,
        worldRect As RectangleF,
        reverseWindow As Boolean) As Boolean

        Return HoleArrangementMatchesWindow(profile, centers,
            Function(i) angleDegrees, worldRect, reverseWindow)
    End Function

    Friend Shared Function HoleArrangementMatchesWindow(
        profile As IPath2D,
        centers As List(Of PointD),
        angleForHit As Func(Of Integer, Double),
        worldRect As RectangleF,
        reverseWindow As Boolean) As Boolean

        If profile Is Nothing OrElse profile.Segments.Count() = 0 OrElse
           centers Is Nothing OrElse centers.Count = 0 OrElse angleForHit Is Nothing OrElse
           worldRect.Width <= 0 OrElse worldRect.Height <= 0 Then Return False

        For hitIndex As Integer = 0 To centers.Count - 1
            Dim center As PointD = centers(hitIndex)
            Dim radians As Double = (angleForHit(hitIndex) Mod 360.0) * Math.PI / 180.0
            Dim cosA As Double = Math.Cos(radians)
            Dim sinA As Double = Math.Sin(radians)

            Dim matches As Boolean = HoleProfileMatchesWindow(
                profile, center, radians, cosA, sinA, worldRect, reverseWindow)

            If reverseWindow AndAlso matches Then Return True
            If Not reverseWindow AndAlso Not matches Then Return False

        Next

        Return Not reverseWindow

    End Function

    Private Shared Function HoleProfileMatchesWindow(
        profile As IPath2D,
        center As PointD,
        radians As Double,
        cosA As Double,
        sinA As Double,
        rect As RectangleF,
        reverseWindow As Boolean) As Boolean

        ' Work relative to the insertion point, in world-aligned axes.
        Dim left As Double = CDbl(rect.Left) - center.X
        Dim right As Double = CDbl(rect.Right) - center.X
        Dim top As Double = CDbl(rect.Top) - center.Y
        Dim bottom As Double = CDbl(rect.Bottom) - center.Y

        Dim rotate As Func(Of PointD, PointD) =
            Function(p) New PointD(p.X * cosA - p.Y * sinA,
                                   p.X * sinA + p.Y * cosA)

        Dim inside As Func(Of PointD, Boolean) =
            Function(p) p.X >= left AndAlso p.X <= right AndAlso
                        p.Y >= top AndAlso p.Y <= bottom

        For Each segment As IPathSegment In profile.Segments

            Dim line = TryCast(segment, LineSegment2D)
            Dim arc = TryCast(segment, ArcSegment2D)

            If line IsNot Nothing Then

                Dim a As PointD = rotate(line.StartPointD)
                Dim b As PointD = rotate(line.EndPointD)

                If reverseWindow Then
                    If LineIntersectsHoleWindow(a, b, left, right, top, bottom) Then Return True
                Else
                    If Not inside(a) OrElse Not inside(b) Then Return False
                End If

            ElseIf arc IsNot Nothing Then

                Dim c As PointD = rotate(arc.CenterD)
                Dim a As PointD = rotate(arc.StartPointD)
                Dim b As PointD = rotate(arc.EndPointD)
                Dim r As Double = arc.Radius
                Dim startAngle As Double = arc.StartAngle + radians
                Dim sweep As Double = Geometry2D.GetDirectedArcSweep(
                    arc.StartAngle, arc.EndAngle, arc.IsClockwise)

                Dim onArc As Func(Of Double, Boolean) =
                    Function(testAngle)
                        Dim turn As Double = 2.0 * Math.PI
                        Dim delta As Double = If(arc.IsClockwise,
                            startAngle - testAngle, testAngle - startAngle)
                        delta = ((delta Mod turn) + turn) Mod turn
                        Return sweep >= turn OrElse delta <= sweep + 0.000000000001 OrElse
                               turn - delta <= 0.000000000001
                    End Function

                If reverseWindow Then

                    If inside(a) OrElse inside(b) Then Return True

                    ' Arc intersections with vertical window edges.
                    For Each x As Double In New Double() {left, right}
                        Dim dx As Double = x - c.X
                        Dim d As Double = r * r - dx * dx
                        If d < 0.0 Then Continue For
                        Dim dy As Double = Math.Sqrt(d)
                        For Each y As Double In New Double() {c.Y - dy, c.Y + dy}
                            If y >= top AndAlso y <= bottom AndAlso
                               onArc(Math.Atan2(y - c.Y, dx)) Then Return True
                        Next
                    Next

                    ' Arc intersections with horizontal window edges.
                    For Each y As Double In New Double() {top, bottom}
                        Dim dy As Double = y - c.Y
                        Dim d As Double = r * r - dy * dy
                        If d < 0.0 Then Continue For
                        Dim dx As Double = Math.Sqrt(d)
                        For Each x As Double In New Double() {c.X - dx, c.X + dx}
                            If x >= left AndAlso x <= right AndAlso
                               onArc(Math.Atan2(dy, x - c.X)) Then Return True
                        Next
                    Next

                Else

                    If Not inside(a) OrElse Not inside(b) Then Return False

                    ' Endpoints alone are not sufficient to enclose an arc.
                    If onArc(0.0) AndAlso c.X + r > right Then Return False
                    If onArc(Math.PI / 2.0) AndAlso c.Y + r > bottom Then Return False
                    If onArc(Math.PI) AndAlso c.X - r < left Then Return False
                    If onArc(3.0 * Math.PI / 2.0) AndAlso c.Y - r < top Then Return False

                End If

            Else
                ' A profile with unsupported geometry cannot be selected by window.
                Return False
            End If

        Next

        If Not reverseWindow Then Return True

        ' Reverse window may lie entirely inside a filled tool profile.
        ' Use the existing containment predicate in tool-local coordinates.
        Dim localCorner As New PointF(
            CSng(left * cosA + top * sinA),
            CSng(-left * sinA + top * cosA))
        Return Geometry2D.IsPointInsidePath(profile, localCorner)

    End Function

    Private Shared Function LineIntersectsHoleWindow(
        a As PointD,
        b As PointD,
        left As Double,
        right As Double,
        top As Double,
        bottom As Double) As Boolean

        Dim dx As Double = b.X - a.X
        Dim dy As Double = b.Y - a.Y
        Dim p() As Double = {-dx, dx, -dy, dy}
        Dim q() As Double = {a.X - left, right - a.X, a.Y - top, bottom - a.Y}
        Dim tMin As Double = 0.0
        Dim tMax As Double = 1.0

        For i As Integer = 0 To 3
            If p(i) = 0.0 Then
                If q(i) < 0.0 Then Return False
            Else
                Dim t As Double = q(i) / p(i)
                If p(i) < 0.0 Then
                    tMin = Math.Max(tMin, t)
                Else
                    tMax = Math.Min(tMax, t)
                End If
                If tMin > tMax Then Return False
            End If
        Next

        Return True

    End Function

    Private Function IsEntityAllowedBySelectionFilter(
    ent As GeoEntity,
    selectionFilter As SelectionFilter) As Boolean

        If ent Is Nothing Then Return False

        If selectionFilter = SelectionFilter.None Then
            Return False
        End If

        If TypeOf ent Is GeoLine Then

            Return (CInt(selectionFilter) And
                    CInt(SelectionFilter.Line)) <> 0

        ElseIf TypeOf ent Is GeoCircle Then

            Return (CInt(selectionFilter) And
                    CInt(SelectionFilter.Circle)) <> 0

        ElseIf TypeOf ent Is GeoArc Then

            Return (CInt(selectionFilter) And
                    CInt(SelectionFilter.Arc)) <> 0

        ElseIf TypeOf ent Is GeoPoint Then

            Return (CInt(selectionFilter) And
                    CInt(SelectionFilter.Point)) <> 0

        End If

        Return False

    End Function

    Private Function IsGeoSelectionModeMatch(
    ent As GeoEntity,
    selectionMode As GeometryTypeEnum?) As Boolean

        If ent Is Nothing Then Return False

        ' No specific geometry mode means all types are eligible.
        If Not selectionMode.HasValue Then Return True

        Select Case selectionMode.Value

            Case GeometryTypeEnum.Line
                Return TypeOf ent Is GeoLine

            Case GeometryTypeEnum.Circle
                Return TypeOf ent Is GeoCircle

            Case GeometryTypeEnum.Arc
                Return TypeOf ent Is GeoArc

            Case GeometryTypeEnum.Point
                Return TypeOf ent Is GeoPoint

            Case Else
                Return False

        End Select

    End Function

    Private Function IsGeoLineFullyInsideWindow(
    line As GeoLine,
    worldRect As RectangleF) As Boolean

        If line Is Nothing OrElse
           line.StartPoint Is Nothing OrElse
           line.EndPoint Is Nothing Then

            Return False

        End If

        Return worldRect.Contains(
            CSng(line.StartPoint.X),
            CSng(line.StartPoint.Y)) AndAlso
            worldRect.Contains(
                CSng(line.EndPoint.X),
                CSng(line.EndPoint.Y))

    End Function

    Private Function IsGeoLineIntersectingWindow(
    line As GeoLine,
    worldRect As RectangleF) As Boolean

        If line Is Nothing OrElse
       line.StartPoint Is Nothing OrElse
       line.EndPoint Is Nothing Then

            Return False
        End If

        Dim x1 As Double = line.StartPoint.X
        Dim y1 As Double = line.StartPoint.Y
        Dim x2 As Double = line.EndPoint.X
        Dim y2 As Double = line.EndPoint.Y

        Dim dx As Double = x2 - x1
        Dim dy As Double = y2 - y1

        Dim tMin As Double = 0.0
        Dim tMax As Double = 1.0

        Dim p() As Double = {-dx, dx, -dy, dy}

        Dim q() As Double = {
        x1 - worldRect.Left,
        worldRect.Right - x1,
        y1 - worldRect.Top,
        worldRect.Bottom - y1
    }

        For i As Integer = 0 To 3

            If Math.Abs(p(i)) < 0.000000000001 Then

                If q(i) < 0 Then Return False

            Else

                Dim t As Double = q(i) / p(i)

                If p(i) < 0 Then

                    tMin = Math.Max(tMin, t)

                Else

                    tMax = Math.Min(tMax, t)

                End If

                If tMin > tMax Then Return False

            End If

        Next

        Return True

    End Function

    Private Function IsGeoLineIntersectingWindow(
    line As LineSegment2D,
    worldRect As RectangleF) As Boolean

        If line Is Nothing Then Return False

        Dim x1 As Double = line.StartPoint.X
        Dim y1 As Double = line.StartPoint.Y
        Dim x2 As Double = line.EndPoint.X
        Dim y2 As Double = line.EndPoint.Y

        Dim dx As Double = x2 - x1
        Dim dy As Double = y2 - y1

        Dim tMin As Double = 0.0
        Dim tMax As Double = 1.0

        Dim p() As Double = {-dx, dx, -dy, dy}

        Dim q() As Double = {
        x1 - worldRect.Left,
        worldRect.Right - x1,
        y1 - worldRect.Top,
        worldRect.Bottom - y1
    }

        For i As Integer = 0 To 3

            If Math.Abs(p(i)) < 0.000000000001 Then

                If q(i) < 0 Then Return False

            Else

                Dim t As Double = q(i) / p(i)

                If p(i) < 0 Then
                    tMin = Math.Max(tMin, t)
                Else
                    tMax = Math.Min(tMax, t)
                End If

                If tMin > tMax Then Return False

            End If

        Next

        Return True

    End Function

    Private Function IsGeoPointFullyInsideWindow(
    pt As GeoPoint,
    worldRect As RectangleF) As Boolean

        If pt Is Nothing Then
            Return False
        End If

        Return worldRect.Contains(
            CSng(pt.X),
            CSng(pt.Y))

    End Function

    Private Function IsGeoCircleFullyInsideWindow(
    circle As GeoCircle,
    worldRect As RectangleF) As Boolean

        If circle Is Nothing OrElse
           circle.Center Is Nothing Then

            Return False

        End If

        Dim cx As Double = circle.Center.X
        Dim cy As Double = circle.Center.Y
        Dim r As Double = circle.Radius

        If r < 0 Then Return False

        Return cx - r >= worldRect.Left AndAlso
               cx + r <= worldRect.Right AndAlso
               cy - r >= worldRect.Top AndAlso
               cy + r <= worldRect.Bottom

    End Function

    Private Function IsGeoCircleIntersectingWindow(
    circle As GeoCircle,
    worldRect As RectangleF) As Boolean

        If circle Is Nothing OrElse
       circle.Center Is Nothing Then

            Return False
        End If

        Dim cx As Double = circle.Center.X
        Dim cy As Double = circle.Center.Y
        Dim r As Double = circle.Radius

        If r < 0 Then Return False

        ' Find the closest point on the rectangle
        ' to the circle center.

        Dim closestX As Double =
        Math.Max(worldRect.Left,
                 Math.Min(cx, worldRect.Right))

        Dim closestY As Double =
        Math.Max(worldRect.Top,
                 Math.Min(cy, worldRect.Bottom))

        Dim dx As Double = cx - closestX
        Dim dy As Double = cy - closestY

        Dim minDistSquared As Double =
        dx * dx + dy * dy

        ' Find the farthest rectangle corner
        ' from the circle center.

        Dim maxDx As Double =
        Math.Max(Math.Abs(cx - worldRect.Left),
                 Math.Abs(cx - worldRect.Right))

        Dim maxDy As Double =
        Math.Max(Math.Abs(cy - worldRect.Top),
                 Math.Abs(cy - worldRect.Bottom))

        Dim maxDistSquared As Double =
        maxDx * maxDx + maxDy * maxDy

        Dim radiusSquared As Double = r * r

        ' The circumference intersects the rectangle
        ' when its radius lies between the minimum
        ' and maximum distances.

        Return radiusSquared >= minDistSquared AndAlso
           radiusSquared <= maxDistSquared

    End Function

    Private Function IsGeoArcFullyInsideWindow(
    arc As GeoArc,
    worldRect As RectangleF) As Boolean

        If arc Is Nothing OrElse arc.Center Is Nothing Then
            Return False
        End If

        If arc.Radius < 0 Then Return False

        Dim testAngles As New List(Of Double) From {
            arc.StartAngle,
            arc.EndAngle
        }

        Dim cardinalAngles() As Double = {
            0.0, 90.0, 180.0, 270.0
        }

        For Each angle As Double In cardinalAngles

            If IsGeoAngleOnArc(
                angle,
                arc.StartAngle,
                arc.EndAngle,
                arc.IsClockwise) Then

                testAngles.Add(angle)

            End If

        Next

        For Each angle As Double In testAngles

            Dim radians As Double = angle * Math.PI / 180.0

            Dim x As Double =
                arc.Center.X + arc.Radius * Math.Cos(radians)

            Dim y As Double =
                arc.Center.Y + arc.Radius * Math.Sin(radians)

            If x < worldRect.Left OrElse
               x > worldRect.Right OrElse
               y < worldRect.Top OrElse
               y > worldRect.Bottom Then

                Return False

            End If

        Next

        Return True

    End Function



    Private Function IsGeoArcIntersectingWindow(
    arc As GeoArc,
    worldRect As RectangleF) As Boolean

        If arc Is Nothing OrElse
       arc.Center Is Nothing Then Return False

        If arc.Radius < 0 Then Return False

        Dim cx As Double = arc.Center.X
        Dim cy As Double = arc.Center.Y
        Dim r As Double = arc.Radius

        ' Check the arc endpoints.

        Dim endpointAngles() As Double = {
        arc.StartAngle,
        arc.EndAngle
    }

        For Each angle As Double In endpointAngles

            Dim radians As Double =
            angle * Math.PI / 180.0

            Dim x As Double = cx + r * Math.Cos(radians)
            Dim y As Double = cy + r * Math.Sin(radians)

            If worldRect.Contains(CSng(x), CSng(y)) Then
                Return True
            End If

        Next

        ' Check intersections with the vertical edges.

        Dim verticalEdges() As Double = {
        worldRect.Left,
        worldRect.Right
    }

        For Each edgeX As Double In verticalEdges

            Dim dx As Double = edgeX - cx
            Dim discriminant As Double = r * r - dx * dx

            If discriminant < 0 Then Continue For

            Dim dy As Double = Math.Sqrt(discriminant)

            Dim intersectionY() As Double = {
            cy + dy,
            cy - dy
        }

            For Each y As Double In intersectionY

                If y < worldRect.Top OrElse
               y > worldRect.Bottom Then Continue For

                Dim angle As Double =
                Math.Atan2(y - cy, edgeX - cx) *
                180.0 / Math.PI

                If IsGeoAngleOnArc(
                angle,
                arc.StartAngle,
                arc.EndAngle,
                arc.IsClockwise) Then

                    Return True

                End If

            Next

        Next

        ' Check intersections with the horizontal edges.

        Dim horizontalEdges() As Double = {
        worldRect.Top,
        worldRect.Bottom
    }

        For Each edgeY As Double In horizontalEdges

            Dim dy As Double = edgeY - cy
            Dim discriminant As Double = r * r - dy * dy

            If discriminant < 0 Then Continue For

            Dim dx As Double = Math.Sqrt(discriminant)

            Dim intersectionX() As Double = {
            cx + dx,
            cx - dx
        }

            For Each x As Double In intersectionX

                If x < worldRect.Left OrElse
               x > worldRect.Right Then Continue For

                Dim angle As Double =
                Math.Atan2(edgeY - cy, x - cx) *
                180.0 / Math.PI

                If IsGeoAngleOnArc(
                angle,
                arc.StartAngle,
                arc.EndAngle,
                arc.IsClockwise) Then

                    Return True

                End If

            Next

        Next

        Return False

    End Function


    Private Function IsGeoEntityFullyInsideWindow(
    ent As GeoEntity,
    worldRect As RectangleF) As Boolean

        If ent Is Nothing Then
            Return False
        End If

        If TypeOf ent Is GeoLine Then

            Return IsGeoLineFullyInsideWindow(
            DirectCast(ent, GeoLine),
            worldRect)

        ElseIf TypeOf ent Is GeoArc Then

            Return IsGeoArcFullyInsideWindow(
            DirectCast(ent, GeoArc),
            worldRect)

        ElseIf TypeOf ent Is GeoCircle Then

            Return IsGeoCircleFullyInsideWindow(
            DirectCast(ent, GeoCircle),
            worldRect)

        ElseIf TypeOf ent Is GeoPoint Then

            Return IsGeoPointFullyInsideWindow(
            DirectCast(ent, GeoPoint),
            worldRect)

        End If

        Return False

    End Function

    Private Function IsGeoAngleOnArc(
    testAngle As Double,
    startAngle As Double,
    endAngle As Double,
    clockwise As Boolean) As Boolean

        testAngle = ((testAngle Mod 360.0) + 360.0) Mod 360.0
        startAngle = ((startAngle Mod 360.0) + 360.0) Mod 360.0
        endAngle = ((endAngle Mod 360.0) + 360.0) Mod 360.0

        If clockwise Then

            Dim sweep As Double =
                (startAngle - endAngle + 360.0) Mod 360.0

            Dim distance As Double =
                (startAngle - testAngle + 360.0) Mod 360.0

            Return distance <= sweep

        Else

            Dim sweep As Double =
                (endAngle - startAngle + 360.0) Mod 360.0

            Dim distance As Double =
                (testAngle - startAngle + 360.0) Mod 360.0

            Return distance <= sweep

        End If

    End Function

    Public Sub SetGeoProfiles(profiles As IEnumerable(Of GeoProfile))

        If profiles Is Nothing Then
            _geoProfiles = New List(Of GeoProfile)
        Else
            _geoProfiles = profiles.ToList()
        End If

    End Sub


    Private Function FindProfileForEntity(
    entity As GeoEntity) As GeoProfile

        If entity Is Nothing Then
            Return Nothing
        End If

        If _geoProfiles Is Nothing Then
            Return Nothing
        End If

        For Each profile As GeoProfile In _geoProfiles

            If profile Is Nothing Then
                Continue For
            End If

            If profile.Entities Is Nothing Then
                Continue For
            End If

            For Each member As GeoEntity In profile.Entities

                If Object.ReferenceEquals(member, entity) Then
                    Return profile
                End If

            Next

        Next

        Return Nothing

    End Function

    Private Function DistancePointToLineSegment(
    pt As PointF,
    startPt As PointF,
    endPt As PointF) As Double

        Dim dx As Double = endPt.X - startPt.X
        Dim dy As Double = endPt.Y - startPt.Y

        Dim lengthSquared As Double = dx * dx + dy * dy

        ' Handle zero-length segments.
        If lengthSquared <= 0 Then
            Return Math.Sqrt(
                (pt.X - startPt.X) ^ 2 +
                (pt.Y - startPt.Y) ^ 2)
        End If

        ' Project the point onto the line.
        Dim t As Double =
            ((pt.X - startPt.X) * dx +
             (pt.Y - startPt.Y) * dy) / lengthSquared

        ' Clamp projection to the segment endpoints.
        t = Math.Max(0.0, Math.Min(1.0, t))

        Dim closestX As Double = startPt.X + t * dx
        Dim closestY As Double = startPt.Y + t * dy

        Return Math.Sqrt(
            (pt.X - closestX) ^ 2 +
            (pt.Y - closestY) ^ 2)

    End Function


    Private Function EvaluateTrimExtendSegmentDistance(
    segment As IPathSegment,
    ptWorld As PointF,
    Optional allowCircles As Boolean = False) As Double

        If segment Is Nothing Then
            Return Double.MaxValue
        End If

        If TypeOf segment Is LineSegment2D Then

            Dim line As LineSegment2D =
            DirectCast(segment, LineSegment2D)

            Return DistancePointToLineSegment(
            ptWorld,
            line.StartPoint,
            line.EndPoint)

        ElseIf TypeOf segment Is ArcSegment2D Then

            Dim arc As ArcSegment2D =
            DirectCast(segment, ArcSegment2D)

            If arc.Radius <= 0 OrElse
           Double.IsNaN(arc.Radius) OrElse
           Double.IsInfinity(arc.Radius) Then

                Return Double.MaxValue

            End If

            Dim dx As Double =
            CDbl(ptWorld.X) - arc.CenterD.X

            Dim dy As Double =
            CDbl(ptWorld.Y) - arc.CenterD.Y

            Dim radialDistance As Double =
            Math.Sqrt(dx * dx + dy * dy)

            Dim rawAngle As Double =
            Math.Atan2(dy, dx) * 180.0R / Math.PI

            Dim angle As Double =
            NormalizeAngle(rawAngle)

            Dim startAngle As Double =
            arc.StartAngle * 180.0R / Math.PI

            Dim endAngle As Double =
            arc.EndAngle * 180.0R / Math.PI

            Dim sweep As Double =
            ToolShapes.Geometry2D.GetDirectedArcSweep(
                arc.StartAngle,
                arc.EndAngle,
                arc.IsClockwise)

            ' Exclude invalid and zero-sweep arcs.
            If Double.IsNaN(sweep) OrElse
                 Double.IsInfinity(sweep) OrElse
                 sweep <= 0.000000000001R Then

                Return Double.MaxValue

            End If

            ' Full-circle geometry is eligible only when explicitly allowed.
            If sweep >= Math.PI * 2.0R -
                0.000000000001R Then

                If Not allowCircles Then
                    Return Double.MaxValue
                End If

                Return Math.Abs(
                     radialDistance - arc.Radius)

            End If

            If Not IsAngleOnArc(
            angle,
            startAngle,
            endAngle,
            arc.IsClockwise) Then

                Return Double.MaxValue

            End If

            Return Math.Abs(
            radialDistance - arc.Radius)

        End If

        Return Double.MaxValue

    End Function

    Public Function HitTestTrimExtendManufacturingSegment(
    ptWorld As PointF,
    tolWorld As Single,
    ByRef segmentIndex As Integer,
    ByRef hitDistance As Double,
    Optional allowCircles As Boolean = False) As ContourFeature

        segmentIndex = -1
        hitDistance = Double.MaxValue

        If Single.IsNaN(tolWorld) OrElse
       Single.IsInfinity(tolWorld) OrElse
       tolWorld <= 0 Then

            Return Nothing

        End If

        If _machiningFeatures Is Nothing Then
            Return Nothing
        End If

        Dim bestContour As ContourFeature = Nothing

        For Each contour As ContourFeature In
        _machiningFeatures.OfType(Of ContourFeature)()

            If contour.Path Is Nothing OrElse
           contour.Path.Segments Is Nothing Then

                Continue For

            End If

            Dim currentIndex As Integer = -1

            For Each segment As IPathSegment In
            contour.Path.Segments

                currentIndex += 1

                If Not TypeOf segment Is LineSegment2D AndAlso
               Not TypeOf segment Is ArcSegment2D Then

                    Continue For

                End If

                Dim distance As Double = EvaluateTrimExtendSegmentDistance(segment, ptWorld, allowCircles)

                If Double.IsNaN(distance) OrElse
               Double.IsInfinity(distance) Then

                    Continue For

                End If

                If distance <= tolWorld AndAlso
               distance < hitDistance Then

                    bestContour = contour
                    segmentIndex = currentIndex
                    hitDistance = distance

                End If

            Next

        Next

        Return bestContour

    End Function

    Public Function HitTestTrimExtendGeometry(
    ptWorld As PointF,
    tolWorld As Single,
    geometryFilter As TrimExtendGeometryFilter,
    ByRef partEntity As GeoEntity,
    ByRef manufacturingContour As ContourFeature,
    ByRef segmentIndex As Integer,
    ByRef isAmbiguous As Boolean,
    Optional allowCircles As Boolean = False) As Boolean

        partEntity = Nothing
        manufacturingContour = Nothing
        segmentIndex = -1
        isAmbiguous = False

        Const distanceTolerance As Double = 0.000001R

        Dim partDistance As Double = Double.MaxValue
        Dim manufacturingDistance As Double = Double.MaxValue

        Dim partHit As GeoEntity = Nothing
        Dim manufacturingHit As ContourFeature = Nothing
        Dim manufacturingIndex As Integer = -1

        Select Case geometryFilter

            Case TrimExtendGeometryFilter.AllGeometry,
             TrimExtendGeometryFilter.PartGeo

                partHit =
                    HitTestTrimExtendPartEntity(
                        ptWorld,
                        tolWorld,
                        partDistance,
                        allowCircles)

        End Select

        Select Case geometryFilter

            Case TrimExtendGeometryFilter.AllGeometry,
             TrimExtendGeometryFilter.ManufacturingGeo

                manufacturingHit =
                    HitTestTrimExtendManufacturingSegment(
                        ptWorld,
                        tolWorld,
                        manufacturingIndex,
                        manufacturingDistance,
                        allowCircles)

        End Select

        ' No eligible geometry.
        If partHit Is Nothing AndAlso
       manufacturingHit Is Nothing Then

            Return False

        End If

        ' Only PartGeo was found.
        If partHit IsNot Nothing AndAlso
       manufacturingHit Is Nothing Then

            partEntity = partHit

            Return True

        End If

        ' Only ManufacturingGeo was found.
        If partHit Is Nothing AndAlso
       manufacturingHit IsNot Nothing Then

            manufacturingContour = manufacturingHit
            segmentIndex = manufacturingIndex

            Return True

        End If

        ' Both geometry domains contain eligible candidates.
        ' Do not automatically resolve coincident geometry.
        If Math.Abs(
        partDistance - manufacturingDistance) <=
        distanceTolerance Then

            isAmbiguous = True

            Return False

        End If

        ' Return the closest eligible candidate.
        If partDistance < manufacturingDistance Then

            partEntity = partHit

        Else

            manufacturingContour = manufacturingHit
            segmentIndex = manufacturingIndex

        End If

        Return True

    End Function

    Public Sub ClearHover()

        If _nativeHovered Is Nothing Then Return

        _nativeHovered.IsHovered = False
        _nativeHovered = Nothing

        RaiseEvent HoverChanged(Nothing)

    End Sub

    Public Function HitTestTangentEntity(
    ptWorld As PointF,
    tolWorld As Single) As GeoEntity

        Dim hit As isSelectable =
            HitTestGeoAtPoint(
                ptWorld,
                tolWorld,
                Nothing,
                SelectionFilter.Circle Or SelectionFilter.Arc)

        If TypeOf hit Is GeoCircle OrElse
           TypeOf hit Is GeoArc Then

            Return DirectCast(hit, GeoEntity)

        End If

        Return Nothing

    End Function

    Public Function HitTestTrimExtendPartEntity(
    ptWorld As PointF,
    tolWorld As Single,
    ByRef hitDistance As Double,
    Optional allowCircles As Boolean = False) As GeoEntity

        hitDistance = Double.MaxValue

        If Single.IsNaN(tolWorld) OrElse
           Single.IsInfinity(tolWorld) OrElse
           tolWorld <= 0 Then

            Return Nothing

        End If

        If _geoEntities Is Nothing Then
            Return Nothing
        End If

        Dim candidates As List(Of GeoEntity)

        If _geoSpatialIndex IsNot Nothing Then

            candidates = _geoSpatialIndex.Query(
                New RectangleF(
                    ptWorld.X - tolWorld,
                    ptWorld.Y - tolWorld,
                    tolWorld * 2,
                    tolWorld * 2))

            If candidates.Count = 0 Then
                candidates = _geoEntities
            End If

        Else

            candidates = _geoEntities

        End If

        Dim bestEntity As GeoEntity = Nothing

        For Each entity As GeoEntity In candidates

            If entity Is Nothing Then Continue For

            ' Lines and arcs are eligible.
            ' Circles require explicit permission.
            If Not TypeOf entity Is GeoLine AndAlso
                    Not TypeOf entity Is GeoArc AndAlso
                    Not (allowCircles AndAlso
                    TypeOf entity Is GeoCircle) Then

                Continue For

            End If

            ' Exclude geometry on hidden layers.
            If TypeOf entity.Association Is Layer Then

                If Not DirectCast(
                    entity.Association, Layer).Visible Then

                    Continue For

                End If

            End If

            If TypeOf entity Is GeoArc Then

                Dim arc As GeoArc =
                    DirectCast(entity, GeoArc)

                Dim sweep As Double =
                    ToolShapes.Geometry2D.GetDirectedArcSweep(
                        arc.StartAngle * Math.PI / 180.0R,
                        arc.EndAngle * Math.PI / 180.0R,
                        arc.IsClockwise)

                ' Exclude zero-sweep and full-circle arcs.
                If Double.IsNaN(sweep) OrElse
                   Double.IsInfinity(sweep) OrElse
                   sweep <= 0.000000000001R OrElse
                   sweep >= Math.PI * 2.0R -
                            0.000000000001R Then

                    Continue For

                End If

            End If

            Dim distance As Double =
                EvaluateDistance(entity, ptWorld)

            If Double.IsNaN(distance) OrElse
               Double.IsInfinity(distance) Then

                Continue For

            End If

            If distance <= tolWorld AndAlso
               distance < hitDistance Then

                bestEntity = entity
                hitDistance = distance

            End If

        Next

        Return bestEntity

    End Function

End Class