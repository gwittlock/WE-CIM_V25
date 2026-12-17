Imports FabV25_WIN8.ToolShapes

Public Class frmTrimExtend
    Private _firstPartEntity As GeoEntity
    Private _secondPartEntity As GeoEntity

    Private _firstManufacturingContour As ContourFeature
    Private _secondManufacturingContour As ContourFeature

    Private _firstSegmentIndex As Integer = -1
    Private _secondSegmentIndex As Integer = -1

    Private _firstOriginalSegment As IPathSegment
    Private _secondOriginalSegment As IPathSegment

    Private ReadOnly _firstSolutions As New List(Of (
    MoveStart As Boolean?,
    TargetX As Double,
    TargetY As Double))

    Private ReadOnly _secondSolutions As New List(Of (
    MoveStart As Boolean?,
    TargetX As Double,
    TargetY As Double))

    Private _firstSolutionIndex As Integer = -1
    Private _secondSolutionIndex As Integer = -1

    Private _firstOriginalGeometry As (
    IsArc As Boolean,
    StartX As Double,
    StartY As Double,
    EndX As Double,
    EndY As Double,
    CenterX As Double,
    CenterY As Double,
    Radius As Double,
    StartAngle As Double,
    EndAngle As Double,
    IsClockwise As Boolean)?

    Private _secondOriginalGeometry As (
    IsArc As Boolean,
    StartX As Double,
    StartY As Double,
    EndX As Double,
    EndY As Double,
    CenterX As Double,
    CenterY As Double,
    Radius As Double,
    StartAngle As Double,
    EndAngle As Double,
    IsClockwise As Boolean)?

    Private ReadOnly _intersections As New List(Of (
    X As Double,
    Y As Double))

    Private _lastEntitySlot As Integer = 1

    Private _isResetting As Boolean = False

    Public Event AcceptRequested As EventHandler

    Public Event CancelRequested As EventHandler

    Public Event PreviewChanged As EventHandler

    Public Sub ResetOperation()

        _isResetting = True

        Try

            _firstPartEntity = Nothing
            _secondPartEntity = Nothing

            _firstManufacturingContour = Nothing
            _secondManufacturingContour = Nothing

            _firstSegmentIndex = -1
            _secondSegmentIndex = -1


            _firstOriginalGeometry = Nothing
            _secondOriginalGeometry = Nothing

            ClearSolutions()

            rowGeometryFilter.Properties.Value = "All Geometry"

            row1stEntity.Properties.Value = "Select Entity"
            row2ndEntity.Properties.Value = "Select Entity"

            rowShowSolutions.Properties.Value = "True"

            _lastEntitySlot = 1

            vgTrimExtend.FocusedRow = row1stEntity

        Finally

            _isResetting = False

        End Try

        RaiseEvent PreviewChanged(Me, EventArgs.Empty)

    End Sub


    Public ReadOnly Property GeometryFilter As TrimExtendGeometryFilter

        Get

            Select Case Convert.ToString(
                rowGeometryFilter.Properties.Value)

                Case "PartGeo"

                    Return TrimExtendGeometryFilter.PartGeo

                Case "ManufacturingGeo"

                    Return TrimExtendGeometryFilter.ManufacturingGeo

                Case Else

                    Return TrimExtendGeometryFilter.AllGeometry

            End Select

        End Get

    End Property


    Public ReadOnly Property ShowSolutions As Boolean

        Get

            Return String.Equals(
                Convert.ToString(rowShowSolutions.Properties.Value),
                "True",
                StringComparison.OrdinalIgnoreCase)

        End Get

    End Property

    Public ReadOnly Property HasFirstEntity As Boolean

        Get

            Return _firstPartEntity IsNot Nothing OrElse
               (_firstManufacturingContour IsNot Nothing AndAlso
                _firstSegmentIndex >= 0)

        End Get

    End Property


    Public ReadOnly Property HasSecondEntity As Boolean

        Get

            Return _secondPartEntity IsNot Nothing OrElse
               (_secondManufacturingContour IsNot Nothing AndAlso
                _secondSegmentIndex >= 0)

        End Get

    End Property


    Public ReadOnly Property HasBothEntities As Boolean

        Get

            Return HasFirstEntity AndAlso HasSecondEntity

        End Get

    End Property


    Public ReadOnly Property ActiveEntitySlot As Integer

        Get

            If vgTrimExtend.FocusedRow Is row1stEntity Then
                Return 1
            End If

            If vgTrimExtend.FocusedRow Is row2ndEntity Then
                Return 2
            End If

            Return 0

        End Get

    End Property

    Public Function TryGetSelectedEntity(
    entitySlot As Integer,
    ByRef partEntity As GeoEntity,
    ByRef manufacturingContour As ContourFeature,
    ByRef segmentIndex As Integer) As Boolean

        partEntity = Nothing
        manufacturingContour = Nothing
        segmentIndex = -1

        Select Case entitySlot

            Case 1

                If Not HasFirstEntity Then Return False

                partEntity = _firstPartEntity
                manufacturingContour = _firstManufacturingContour
                segmentIndex = _firstSegmentIndex

            Case 2

                If Not HasSecondEntity Then Return False

                partEntity = _secondPartEntity
                manufacturingContour = _secondManufacturingContour
                segmentIndex = _secondSegmentIndex

            Case Else

                Return False

        End Select

        Return True

    End Function

    Private Function IsOriginalManufacturingSegmentValid(
    entitySlot As Integer) As Boolean

        Dim contour As ContourFeature = Nothing
        Dim segmentIndex As Integer = -1
        Dim originalSegment As IPathSegment = Nothing

        Select Case entitySlot

            Case 1

                contour = _firstManufacturingContour
                segmentIndex = _firstSegmentIndex
                originalSegment = _firstOriginalSegment

            Case 2

                contour = _secondManufacturingContour
                segmentIndex = _secondSegmentIndex
                originalSegment = _secondOriginalSegment

            Case Else

                Return False

        End Select

        If contour Is Nothing OrElse
       contour.Path Is Nothing OrElse
       contour.Path.Segments Is Nothing OrElse
       originalSegment Is Nothing OrElse
       segmentIndex < 0 Then

            Return False

        End If

        Dim currentSegment As IPathSegment =
        contour.Path.Segments.ElementAtOrDefault(segmentIndex)

        If currentSegment Is Nothing Then

            Return False

        End If

        Return Object.ReferenceEquals(
        currentSegment,
        originalSegment)

    End Function

    Private Function IsOriginalPartGeometryValid(
    entitySlot As Integer) As Boolean

        Dim entity As GeoEntity = Nothing

        Select Case entitySlot

            Case 1

                entity = _firstPartEntity

            Case 2

                entity = _secondPartEntity

            Case Else

                Return False

        End Select

        If entity Is Nothing Then Return False

        Dim originalGeometry =
        If(entitySlot = 1,
           _firstOriginalGeometry,
           _secondOriginalGeometry)

        If Not originalGeometry.HasValue Then

            Return False

        End If

        Dim currentGeometry =
        CapturePartOriginalGeometry(entity)

        If Not currentGeometry.HasValue Then

            Return False

        End If

        Dim original = originalGeometry.Value
        Dim current = currentGeometry.Value

        Return original.IsArc = current.IsArc AndAlso
           original.StartX = current.StartX AndAlso
           original.StartY = current.StartY AndAlso
           original.EndX = current.EndX AndAlso
           original.EndY = current.EndY AndAlso
           original.CenterX = current.CenterX AndAlso
           original.CenterY = current.CenterY AndAlso
           original.Radius = current.Radius AndAlso
           original.StartAngle = current.StartAngle AndAlso
           original.EndAngle = current.EndAngle AndAlso
           original.IsClockwise = current.IsClockwise

    End Function
    Public Function IsSelectedEntityStillValid(
    entitySlot As Integer) As Boolean

        Dim partEntity As GeoEntity = Nothing
        Dim manufacturingContour As ContourFeature = Nothing
        Dim segmentIndex As Integer = -1

        If Not TryGetSelectedEntity(
        entitySlot,
        partEntity,
        manufacturingContour,
        segmentIndex) Then

            Return False

        End If

        If Not IsValidEntitySelection(
        partEntity,
        manufacturingContour,
        segmentIndex) Then

            Return False

        End If

        If partEntity IsNot Nothing Then

            Return IsOriginalPartGeometryValid(entitySlot)

        ElseIf manufacturingContour IsNot Nothing Then

            Return IsOriginalManufacturingSegmentValid(entitySlot)

        End If

        Return False

    End Function

    Public Function TryGetOriginalGeometry(
    entitySlot As Integer,
    ByRef geometry As (
        IsArc As Boolean,
        StartX As Double,
        StartY As Double,
        EndX As Double,
        EndY As Double,
        CenterX As Double,
        CenterY As Double,
        Radius As Double,
        StartAngle As Double,
        EndAngle As Double,
        IsClockwise As Boolean)) As Boolean

        geometry = Nothing

        Select Case entitySlot

            Case 1

                If Not _firstOriginalGeometry.HasValue Then
                    Return False
                End If

                geometry = _firstOriginalGeometry.Value

            Case 2

                If Not _secondOriginalGeometry.HasValue Then
                    Return False
                End If

                geometry = _secondOriginalGeometry.Value

            Case Else

                Return False

        End Select

        Return True

    End Function

    Public Function TryGetCurrentSolution(
    entitySlot As Integer,
    ByRef solution As (
        MoveStart As Boolean?,
        TargetX As Double,
        TargetY As Double)) As Boolean

        solution = (Nothing, 0.0R, 0.0R)

        Select Case entitySlot

            Case 1

                If _firstSolutionIndex < 0 OrElse
               _firstSolutionIndex >= _firstSolutions.Count Then

                    Return False

                End If

                solution = _firstSolutions(_firstSolutionIndex)

            Case 2

                If _secondSolutionIndex < 0 OrElse
               _secondSolutionIndex >= _secondSolutions.Count Then

                    Return False

                End If

                solution = _secondSolutions(_secondSolutionIndex)

            Case Else

                Return False

        End Select

        Return True

    End Function

    Public Function GetIntersections() As IReadOnlyList(Of (
    X As Double,
    Y As Double))

        Return _intersections.ToList().AsReadOnly()

    End Function



    Private Function IsDuplicateEntity(
    entitySlot As Integer,
    partEntity As GeoEntity,
    manufacturingContour As ContourFeature,
    segmentIndex As Integer) As Boolean

        Select Case entitySlot

            Case 1

                If partEntity IsNot Nothing Then

                    Return partEntity Is _secondPartEntity

                End If

                If manufacturingContour IsNot Nothing Then

                    Return manufacturingContour Is
                       _secondManufacturingContour AndAlso
                       segmentIndex = _secondSegmentIndex

                End If

            Case 2

                If partEntity IsNot Nothing Then

                    Return partEntity Is _firstPartEntity

                End If

                If manufacturingContour IsNot Nothing Then

                    Return manufacturingContour Is
                       _firstManufacturingContour AndAlso
                       segmentIndex = _firstSegmentIndex

                End If

        End Select

        Return False

    End Function

    Private Function IsValidEntitySelection(
    partEntity As GeoEntity,
    manufacturingContour As ContourFeature,
    segmentIndex As Integer) As Boolean

        ' Exactly one geometry domain must be supplied.
        If partEntity IsNot Nothing AndAlso
       manufacturingContour IsNot Nothing Then

            Return False

        End If

        ' Validate PartGeo selection.
        If partEntity IsNot Nothing Then

            If segmentIndex <> -1 Then Return False

            Return TypeOf partEntity Is GeoLine OrElse
               TypeOf partEntity Is GeoArc

        End If

        ' Validate ManufacturingGeo selection.
        If manufacturingContour Is Nothing Then
            Return False
        End If

        If manufacturingContour.Path Is Nothing OrElse
       manufacturingContour.Path.Segments Is Nothing Then

            Return False

        End If

        If segmentIndex < 0 Then Return False

        Dim segments As List(Of IPathSegment) =
        manufacturingContour.Path.Segments.ToList()

        If segmentIndex >= segments.Count Then
            Return False
        End If

        Dim segment As IPathSegment =
        segments(segmentIndex)

        Return TypeOf segment Is LineSegment2D OrElse
           TypeOf segment Is ArcSegment2D

    End Function

    Public Function SetSelectedEntity(
    entitySlot As Integer,
    partEntity As GeoEntity,
    manufacturingContour As ContourFeature,
    segmentIndex As Integer) As Boolean

        If entitySlot <> 1 AndAlso
       entitySlot <> 2 Then

            Return False

        End If

        If Not IsValidEntitySelection(
        partEntity,
        manufacturingContour,
        segmentIndex) Then

            Return False

        End If

        If IsDuplicateEntity(
        entitySlot,
        partEntity,
        manufacturingContour,
        segmentIndex) Then

            Return False

        End If

        Dim originalGeometry =
    If(partEntity IsNot Nothing,
       CapturePartOriginalGeometry(partEntity),
       CaptureManufacturingOriginalGeometry(
           manufacturingContour,
           segmentIndex))

        If Not originalGeometry.HasValue Then

            Return False

        End If

        Dim originalSegment As IPathSegment = Nothing

        If manufacturingContour IsNot Nothing Then

            originalSegment =
        manufacturingContour.Path.Segments.
        ElementAtOrDefault(segmentIndex)

            If originalSegment Is Nothing Then

                Return False

            End If

        End If

        Select Case entitySlot

            Case 1

                _firstPartEntity = partEntity
                _firstManufacturingContour = manufacturingContour
                _firstSegmentIndex = segmentIndex
                _firstOriginalSegment = originalSegment

                _firstOriginalGeometry = originalGeometry

            Case 2

                _secondPartEntity = partEntity
                _secondManufacturingContour = manufacturingContour
                _secondSegmentIndex = segmentIndex
                _secondOriginalSegment = originalSegment

                _secondOriginalGeometry = originalGeometry

        End Select

        Dim description As String =
    GetSelectedEntityDescription(
        partEntity,
        manufacturingContour,
        segmentIndex)

        If entitySlot = 1 Then

            row1stEntity.Properties.Value = description

        Else

            row2ndEntity.Properties.Value = description

        End If

        ' Existing solutions are no longer valid whenever
        ' either selected entity is replaced.
        ClearSolutions()

        ' Generate independent solutions when both
        ' entities have been selected.
        If HasBothEntities Then

            GenerateSolutions()

        End If

        If entitySlot = 1 AndAlso Not HasSecondEntity Then

            vgTrimExtend.FocusedRow = row2ndEntity

        End If

        RaiseEvent PreviewChanged(Me, EventArgs.Empty)

        Return True

    End Function

    Private Function GetSelectedEntityDescription(
    partEntity As GeoEntity,
    manufacturingContour As ContourFeature,
    segmentIndex As Integer) As String

        If TypeOf partEntity Is GeoLine Then

            Return $"PartGeo Line #{partEntity.ID}"

        ElseIf TypeOf partEntity Is GeoArc Then

            Return $"PartGeo Arc #{partEntity.ID}"

        End If

        If manufacturingContour IsNot Nothing AndAlso
       manufacturingContour.Path IsNot Nothing Then

            Dim segments As List(Of IPathSegment) =
            manufacturingContour.Path.Segments.ToList()

            If segmentIndex >= 0 AndAlso
           segmentIndex < segments.Count Then

                Dim segment As IPathSegment =
                segments(segmentIndex)

                Dim segmentType As String

                If TypeOf segment Is LineSegment2D Then

                    segmentType = "Line"

                ElseIf TypeOf segment Is ArcSegment2D Then

                    segmentType = "Arc"

                Else

                    Return "Select Entity"

                End If

                Return $"MfgGeo {segmentType} #{manufacturingContour.ID}" &
                   $" [{segmentIndex + 1}]"

            End If

        End If

        Return "Select Entity"

    End Function


    Private Function CapturePartOriginalGeometry(
    entity As GeoEntity) As (
        IsArc As Boolean,
        StartX As Double,
        StartY As Double,
        EndX As Double,
        EndY As Double,
        CenterX As Double,
        CenterY As Double,
        Radius As Double,
        StartAngle As Double,
        EndAngle As Double,
        IsClockwise As Boolean)?

        If TypeOf entity Is GeoLine Then

            Dim line As GeoLine =
            DirectCast(entity, GeoLine)

            If line.StartPoint Is Nothing OrElse
           line.EndPoint Is Nothing Then

                Return Nothing

            End If

            Return (
            False,
            line.StartPoint.X,
            line.StartPoint.Y,
            line.EndPoint.X,
            line.EndPoint.Y,
            0.0R,
            0.0R,
            0.0R,
            0.0R,
            0.0R,
            False)

        ElseIf TypeOf entity Is GeoArc Then

            Dim arc As GeoArc =
            DirectCast(entity, GeoArc)

            If arc.StartPoint Is Nothing OrElse
           arc.EndPoint Is Nothing OrElse
           arc.Center Is Nothing Then

                Return Nothing

            End If

            Return (
            True,
            arc.StartPoint.X,
            arc.StartPoint.Y,
            arc.EndPoint.X,
            arc.EndPoint.Y,
            arc.Center.X,
            arc.Center.Y,
            arc.Radius,
            arc.StartAngle * Math.PI / 180.0R,
            arc.EndAngle * Math.PI / 180.0R,
            arc.IsClockwise)

        End If

        Return Nothing

    End Function


    Private Function CaptureManufacturingOriginalGeometry(
    contour As ContourFeature,
    segmentIndex As Integer) As (
        IsArc As Boolean,
        StartX As Double,
        StartY As Double,
        EndX As Double,
        EndY As Double,
        CenterX As Double,
        CenterY As Double,
        Radius As Double,
        StartAngle As Double,
        EndAngle As Double,
        IsClockwise As Boolean)?

        If contour Is Nothing OrElse
       contour.Path Is Nothing OrElse
       contour.Path.Segments Is Nothing Then

            Return Nothing

        End If

        Dim segments As List(Of IPathSegment) =
        contour.Path.Segments.ToList()

        If segmentIndex < 0 OrElse
       segmentIndex >= segments.Count Then

            Return Nothing

        End If

        Dim segment As IPathSegment =
        segments(segmentIndex)

        If TypeOf segment Is LineSegment2D Then

            Dim line As LineSegment2D =
            DirectCast(segment, LineSegment2D)

            Return (
            False,
            line.StartPointD.X,
            line.StartPointD.Y,
            line.EndPointD.X,
            line.EndPointD.Y,
            0.0R,
            0.0R,
            0.0R,
            0.0R,
            0.0R,
            False)

        ElseIf TypeOf segment Is ArcSegment2D Then

            Dim arc As ArcSegment2D =
            DirectCast(segment, ArcSegment2D)

            Return (
            True,
            arc.StartPointD.X,
            arc.StartPointD.Y,
            arc.EndPointD.X,
            arc.EndPointD.Y,
            arc.CenterD.X,
            arc.CenterD.Y,
            arc.Radius,
            arc.StartAngle,
            arc.EndAngle,
            arc.IsClockwise)

        End If

        Return Nothing

    End Function

    Private Function CalculateIntersections() As Boolean

        _intersections.Clear()

        If Not _firstOriginalGeometry.HasValue OrElse
       Not _secondOriginalGeometry.HasValue Then

            Return False

        End If

        Dim first = _firstOriginalGeometry.Value
        Dim second = _secondOriginalGeometry.Value

        If Not first.IsArc AndAlso Not second.IsArc Then

            ' Line / Line

            Dim intersectionX As Double
            Dim intersectionY As Double

            If ToolShapes.Geometry2D.TryGetSupportingLineIntersection(
            first.StartX,
            first.StartY,
            first.EndX,
            first.EndY,
            second.StartX,
            second.StartY,
            second.EndX,
            second.EndY,
            intersectionX,
            intersectionY) Then

                _intersections.Add(
                (intersectionX, intersectionY))

            End If

        ElseIf Not first.IsArc AndAlso second.IsArc Then

            ' Line / Arc

            _intersections.AddRange(
            ToolShapes.Geometry2D.GetSupportingLineCircleIntersections(
                first.StartX,
                first.StartY,
                first.EndX,
                first.EndY,
                second.CenterX,
                second.CenterY,
                second.Radius))

        ElseIf first.IsArc AndAlso Not second.IsArc Then

            ' Arc / Line

            _intersections.AddRange(
            ToolShapes.Geometry2D.GetSupportingLineCircleIntersections(
                second.StartX,
                second.StartY,
                second.EndX,
                second.EndY,
                first.CenterX,
                first.CenterY,
                first.Radius))

        Else

            ' Arc / Arc

            _intersections.AddRange(
            ToolShapes.Geometry2D.GetSupportingCircleIntersections(
                first.CenterX,
                first.CenterY,
                first.Radius,
                second.CenterX,
                second.CenterY,
                second.Radius))

        End If

        Return _intersections.Count > 0

    End Function

    Private Sub GenerateLineSolutions(
    startX As Double,
    startY As Double,
    endX As Double,
    endY As Double,
    solutions As List(Of (
        MoveStart As Boolean?,
        TargetX As Double,
        TargetY As Double)))

        solutions.Clear()

        Dim candidates =
        ToolShapes.Geometry2D.GetTrimExtendLineSolutions(
            startX,
            startY,
            endX,
            endY,
            _intersections)

        ' Solution zero always represents Unchanged.
        solutions.Add((Nothing, 0.0R, 0.0R))

        For i As Integer = 1 To candidates.Count - 1

            Dim candidate = candidates(i)

            Dim startChanged As Boolean =
            candidate.StartX <> startX OrElse
            candidate.StartY <> startY

            Dim endChanged As Boolean =
            candidate.EndX <> endX OrElse
            candidate.EndY <> endY

            If startChanged AndAlso Not endChanged Then

                solutions.Add(
                (True,
                 candidate.StartX,
                 candidate.StartY))

            ElseIf endChanged AndAlso Not startChanged Then

                solutions.Add(
                (False,
                 candidate.EndX,
                 candidate.EndY))

            End If

        Next

    End Sub

    Private Sub GenerateArcSolutions(
    centerX As Double,
    centerY As Double,
    radius As Double,
    startAngle As Double,
    endAngle As Double,
    isClockwise As Boolean,
    solutions As List(Of (
        MoveStart As Boolean?,
        TargetX As Double,
        TargetY As Double)))

        solutions.Clear()

        Dim candidates =
        ToolShapes.Geometry2D.GetTrimExtendArcSolutions(
            centerX,
            centerY,
            radius,
            startAngle,
            endAngle,
            isClockwise,
            _intersections)

        ' Solution zero always represents Unchanged.
        solutions.Add((Nothing, 0.0R, 0.0R))

        For i As Integer = 1 To candidates.Count - 1

            Dim candidate = candidates(i)

            Dim startChanged As Boolean =
            candidate.StartAngle <> startAngle

            Dim endChanged As Boolean =
            candidate.EndAngle <> endAngle

            If startChanged AndAlso Not endChanged Then

                Dim targetX As Double =
                centerX + radius *
                Math.Cos(candidate.StartAngle)

                Dim targetY As Double =
                centerY + radius *
                Math.Sin(candidate.StartAngle)

                solutions.Add(
                (True, targetX, targetY))

            ElseIf endChanged AndAlso Not startChanged Then

                Dim targetX As Double =
                centerX + radius *
                Math.Cos(candidate.EndAngle)

                Dim targetY As Double =
                centerY + radius *
                Math.Sin(candidate.EndAngle)

                solutions.Add(
                (False, targetX, targetY))

            End If

        Next

    End Sub

    Private Function GenerateSolutions() As Boolean

        ClearSolutions()

        If Not HasBothEntities Then Return False

        If Not _firstOriginalGeometry.HasValue OrElse
       Not _secondOriginalGeometry.HasValue Then

            Return False

        End If

        If Not CalculateIntersections() Then

            Return False

        End If

        Dim first = _firstOriginalGeometry.Value
        Dim second = _secondOriginalGeometry.Value

        ' Generate first entity solutions.
        If first.IsArc Then

            GenerateArcSolutions(
            first.CenterX,
            first.CenterY,
            first.Radius,
            first.StartAngle,
            first.EndAngle,
            first.IsClockwise,
            _firstSolutions)

        Else

            GenerateLineSolutions(
            first.StartX,
            first.StartY,
            first.EndX,
            first.EndY,
            _firstSolutions)

        End If

        ' Generate second entity solutions.
        If second.IsArc Then

            GenerateArcSolutions(
            second.CenterX,
            second.CenterY,
            second.Radius,
            second.StartAngle,
            second.EndAngle,
            second.IsClockwise,
            _secondSolutions)

        Else

            GenerateLineSolutions(
            second.StartX,
            second.StartY,
            second.EndX,
            second.EndY,
            _secondSolutions)

        End If

        If _firstSolutions.Count = 0 OrElse
       _secondSolutions.Count = 0 Then

            ClearSolutions()

            Return False

        End If

        ' Both entities initially remain unchanged.
        _firstSolutionIndex = 0
        _secondSolutionIndex = 0

        row1stSolution.Properties.Value =
        $"1 of {_firstSolutions.Count}"

        row2ndSolution.Properties.Value =
        $"1 of {_secondSolutions.Count}"

        UpdateAcceptState()

        Return True

    End Function

    Private Sub NavigateSolution(
    entitySlot As Integer,
    direction As Integer)

        If direction <> -1 AndAlso
       direction <> 1 Then Return

        Select Case entitySlot

            Case 1

                If _firstSolutions.Count <= 1 Then Return
                If _firstSolutionIndex < 0 Then Return

                _firstSolutionIndex =
                (_firstSolutionIndex +
                 direction +
                 _firstSolutions.Count) Mod
                 _firstSolutions.Count

                row1stSolution.Properties.Value =
                $"{_firstSolutionIndex + 1} of {_firstSolutions.Count}"

            Case 2

                If _secondSolutions.Count <= 1 Then Return
                If _secondSolutionIndex < 0 Then Return

                _secondSolutionIndex =
                (_secondSolutionIndex +
                 direction +
                 _secondSolutions.Count) Mod
                 _secondSolutions.Count

                row2ndSolution.Properties.Value =
                $"{_secondSolutionIndex + 1} of {_secondSolutions.Count}"

        End Select

        UpdateAcceptState()

        RaiseEvent PreviewChanged(Me, EventArgs.Empty)

    End Sub

    Private Sub UpdateAcceptState()

        sbAccept.Enabled = False

        If Not HasBothEntities Then Return

        If _firstSolutionIndex < 0 OrElse
       _firstSolutionIndex >= _firstSolutions.Count Then

            Return

        End If

        If _secondSolutionIndex < 0 OrElse
       _secondSolutionIndex >= _secondSolutions.Count Then

            Return

        End If

        Dim firstSolution =
        _firstSolutions(_firstSolutionIndex)

        Dim secondSolution =
        _secondSolutions(_secondSolutionIndex)

        sbAccept.Enabled =
        firstSolution.MoveStart.HasValue OrElse
        secondSolution.MoveStart.HasValue

    End Sub

    Private Sub repTrimExtendSolution_ButtonClick(
    sender As Object,
    e As DevExpress.XtraEditors.Controls.ButtonPressedEventArgs
    ) Handles repTrimExtendSolution.ButtonClick

        Dim entitySlot As Integer

        If vgTrimExtend.FocusedRow Is row1stSolution Then

            entitySlot = 1

        ElseIf vgTrimExtend.FocusedRow Is row2ndSolution Then

            entitySlot = 2

        Else

            Return

        End If

        Select Case Convert.ToString(e.Button.Tag)

            Case "Previous"

                NavigateSolution(entitySlot, -1)

            Case "Next"

                NavigateSolution(entitySlot, 1)

        End Select

    End Sub

    Private Sub ClearSolutions()

        _intersections.Clear()

        _firstSolutions.Clear()
        _secondSolutions.Clear()

        _firstSolutionIndex = -1
        _secondSolutionIndex = -1

        row1stSolution.Properties.Value = "0 of 0"
        row2ndSolution.Properties.Value = "0 of 0"

        sbAccept.Enabled = False

    End Sub

    Private Sub repGeometryFilter_EditValueChanged(
    sender As Object,
    e As EventArgs
    ) Handles repGeometryFilter.EditValueChanged

        If _isResetting Then Return

        If vgTrimExtend.FocusedRow IsNot rowGeometryFilter Then Return

        vgTrimExtend.PostEditor()

    End Sub

    Private Sub repTrimExtend_EditValueChanged(
    sender As Object,
    e As EventArgs
    ) Handles repTrimExtend.EditValueChanged

        If _isResetting Then Return

        If vgTrimExtend.FocusedRow IsNot rowShowSolutions Then Return

        vgTrimExtend.PostEditor()

    End Sub

    Private Sub vgTrimExtend_CellValueChanged(
    sender As Object,
    e As DevExpress.XtraVerticalGrid.Events.CellValueChangedEventArgs
    ) Handles vgTrimExtend.CellValueChanged

        If _isResetting Then Return

        If e.Row Is rowShowSolutions Then

            RaiseEvent PreviewChanged(Me, EventArgs.Empty)

        ElseIf e.Row Is rowGeometryFilter Then

            If _lastEntitySlot = 1 Then

                vgTrimExtend.FocusedRow = row1stEntity

            ElseIf _lastEntitySlot = 2 Then

                vgTrimExtend.FocusedRow = row2ndEntity

            End If

        End If

    End Sub

    Private Sub vgTrimExtend_ShowingEditor(
    sender As Object,
    e As System.ComponentModel.CancelEventArgs
    ) Handles vgTrimExtend.ShowingEditor

        If vgTrimExtend.FocusedRow Is row1stEntity OrElse
       vgTrimExtend.FocusedRow Is row2ndEntity Then

            e.Cancel = True

        End If

    End Sub


    Private Sub vgTrimExtend_FocusedRowChanged(
    sender As Object,
    e As DevExpress.XtraVerticalGrid.Events.FocusedRowChangedEventArgs
    ) Handles vgTrimExtend.FocusedRowChanged

        If _isResetting Then Return

        If vgTrimExtend.FocusedRow Is row1stEntity Then

            _lastEntitySlot = 1

        ElseIf vgTrimExtend.FocusedRow Is row2ndEntity Then

            _lastEntitySlot = 2

        End If

    End Sub

    Private Sub frmTrimExtend_Load(
        sender As Object,
        e As EventArgs) Handles MyBase.Load

        repTrimExtend.TextEditStyle =
            DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor

        ResetOperation()

    End Sub
    Private Sub sbCancel_Click(
    sender As Object,
    e As EventArgs) Handles sbCancel.Click

        RaiseEvent CancelRequested(Me, EventArgs.Empty)

    End Sub

    Private Sub sbAccept_Click(
    sender As Object,
    e As EventArgs) Handles sbAccept.Click

        If _isResetting Then Return

        If Not sbAccept.Enabled Then Return

        RaiseEvent AcceptRequested(Me, EventArgs.Empty)

    End Sub
End Class