Imports System.Drawing

Namespace ToolShapes


    Friend Enum ArcOverlapClassification

        None = 0

        PartStartInToolRange = 8

        PartEndInToolRange = 4

        ToolStartInPartRange = 2

        ToolEndInPartRange = 1

    End Enum
    Friend Module ConvexHullGeometry
        Private Const VectorTolerance As Double = 0.0000001
        Private Const VectorSmall As Double = 0.000000000001
        Private Const SmallTolerance As Double = 0.000001

        Public Function DirectionAngle(
            fromPoint As PointF,
            toPoint As PointF) As Double

            Return Math.Atan2(
                toPoint.Y - fromPoint.Y,
                toPoint.X - fromPoint.X)

        End Function

        Public Function NormalizeAngle(
            angle As Double) As Double

            Dim result As Double =
                angle Mod (2.0 * Math.PI)

            If result < 0.0 Then
                result += 2.0 * Math.PI
            End If

            Return result

        End Function

        Public Function CreateMoveFromLine(
    line As LineSegment2D) As ConvexHullArc

            If line Is Nothing Then
                Throw New ArgumentNullException(NameOf(line))
            End If

            Dim tangent As Double =
                DirectionAngle(
                    line.StartPoint,
                    line.EndPoint)

            Return New ConvexHullArc(
                line.EndPoint,
                tangent,
                tangent,
                0.0,
                False)

        End Function

        Public Function CreateTurnFromArc(
    arc As ArcSegment2D) As ConvexHullArc

            If arc Is Nothing Then
                Throw New ArgumentNullException(NameOf(arc))
            End If

            Dim startTangent As Double
            Dim endTangent As Double

            If arc.IsClockwise Then

                startTangent =
                    NormalizeAngle(
                        arc.StartAngle - Math.PI / 2.0)

                endTangent =
                    NormalizeAngle(
                        arc.EndAngle - Math.PI / 2.0)

            Else

                startTangent =
                    NormalizeAngle(
                        arc.StartAngle + Math.PI / 2.0)

                endTangent =
                    NormalizeAngle(
                        arc.EndAngle + Math.PI / 2.0)

            End If

            Return New ConvexHullArc(
                arc.Center,
                startTangent,
                endTangent,
                arc.Radius,
                arc.IsClockwise)

        End Function


        Public Function ConvertSegment(
    segment As IPathSegment) As ConvexHullArc

            If segment Is Nothing Then
                Throw New ArgumentNullException(NameOf(segment))
            End If

            Select Case segment.SegmentType

                Case PathSegmentType.Line

                    Dim line As LineSegment2D =
                        TryCast(segment, LineSegment2D)

                    If line Is Nothing Then
                        Throw New InvalidCastException(
                            "Line segment could not be converted to LineSegment2D.")
                    End If

                    Return CreateMoveFromLine(line)

                Case PathSegmentType.Arc

                    Dim arc As ArcSegment2D =
                        TryCast(segment, ArcSegment2D)

                    If arc Is Nothing Then
                        Throw New InvalidCastException(
                            "Arc segment could not be converted to ArcSegment2D.")
                    End If

                    Return CreateTurnFromArc(arc)

                Case Else

                    Throw New NotSupportedException(
                        "Unsupported path segment type: " &
                        segment.SegmentType.ToString())

            End Select

        End Function

        Public Function TangentsMatch(
    firstTangent As Double,
    secondTangent As Double,
    Optional tolerance As Double = 0.000001) As Boolean

            Dim difference As Double =
                NormalizeAngle(
                    firstTangent - secondTangent)

            If difference > Math.PI Then
                difference =
                    (2.0 * Math.PI) - difference
            End If

            Return Math.Abs(difference) <= tolerance

        End Function

        Public Function CreateTransition(
    point As PointF,
    incomingTangent As Double,
    outgoingTangent As Double,
    isClockwise As Boolean) As ConvexHullArc

            Return New ConvexHullArc(
                point,
                incomingTangent,
                outgoingTangent,
                0.0,
                isClockwise)

        End Function

        Public Function CenterVector(
    partArc As ConvexHullArc,
    toolArc As ConvexHullArc) As PointF

            If partArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(partArc))
            End If

            If toolArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(toolArc))
            End If

            Return New PointF(
                partArc.Center.X - toolArc.Center.X,
                partArc.Center.Y - toolArc.Center.Y)

        End Function

        Public Function RadialVectorFromTangent(
    tangent As Double,
    offsetDirection As ProfileSide) As PointF

            Dim angle As Double

            If offsetDirection = ProfileSide.Outside Then
                angle = tangent - (Math.PI / 2.0)
            Else
                angle = tangent + (Math.PI / 2.0)
            End If

            Return New PointF(
                CSng(Math.Cos(angle)),
                CSng(Math.Sin(angle)))

        End Function

        Public Function ClassifyArcOverlap(
    partArc As ConvexHullArc,
    toolArc As ConvexHullArc,
    offsetDirection As Integer) As ArcOverlapClassification

            If partArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(partArc))
            End If

            If toolArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(toolArc))
            End If

            Dim ts As PointF
            Dim te As PointF

            ' Get the radial vectors for the tool arc.
            If toolArc.ArcType = ConvexHullArcType.Turn AndAlso
   Not toolArc.IsClockwise Then

                ' CCW tool arc
                ts = New PointF(
        CSng(Math.Sin(toolArc.StartTangent)),
        CSng(-Math.Cos(toolArc.StartTangent)))

                te = New PointF(
        CSng(Math.Sin(toolArc.EndTangent)),
        CSng(-Math.Cos(toolArc.EndTangent)))

            Else

                ' MOVE / legacy non-CCW case
                ts = New PointF(
        CSng(-Math.Sin(toolArc.StartTangent)),
        CSng(Math.Cos(toolArc.StartTangent)))

                te = New PointF(
        CSng(-Math.Sin(toolArc.EndTangent)),
        CSng(Math.Cos(toolArc.EndTangent)))

            End If

            Dim partArcDir As Integer

            If partArc.ArcType = ConvexHullArcType.Move Then
                partArcDir = 0
            ElseIf partArc.IsClockwise Then
                partArcDir = -1
            Else
                partArcDir = 1
            End If

            Dim offsetDir As Integer = offsetDirection

            If ((offsetDir < 0) AndAlso (partArcDir < 0)) OrElse
       ((offsetDir > 0) AndAlso (partArcDir > 0)) Then

                ts = New PointF(-ts.X, -ts.Y)
                te = New PointF(-te.X, -te.Y)

            End If

            ' Get the radial vectors for the part arc.
            Dim psAngle As Double =
    partArc.StartTangent -
    (offsetDir * (Math.PI / 2.0))

            Dim peAngle As Double =
    partArc.EndTangent -
    (offsetDir * (Math.PI / 2.0))

            Dim ps As New PointF(
    CSng(Math.Cos(psAngle)),
    CSng(Math.Sin(psAngle)))

            Dim pe As New PointF(
    CSng(Math.Cos(peAngle)),
    CSng(Math.Sin(peAngle)))

            Dim psDts As Double =
        DotProduct(ps, ts)

            Dim psDte As Double =
        DotProduct(ps, te)

            Dim peDts As Double =
        DotProduct(pe, ts)

            Dim peDte As Double =
        DotProduct(pe, te)

            If psDts < -VectorTolerance Then
                Return ArcOverlapClassification.None
            End If

            If psDte < -VectorTolerance Then
                Return ArcOverlapClassification.None
            End If

            If peDts < -VectorTolerance Then
                Return ArcOverlapClassification.None
            End If

            If peDte < -VectorTolerance Then
                Return ArcOverlapClassification.None
            End If

            Dim classification As ArcOverlapClassification =
        ArcOverlapClassification.None

            Dim psXts As Double =
        CrossProduct(ps, ts)

            Dim psXte As Double =
        CrossProduct(ps, te)

            Dim peXts As Double =
        CrossProduct(pe, ts)

            Dim peXte As Double =
        CrossProduct(pe, te)

            Dim test As Integer

            test =
        SignWithTolerance(psXts) +
        SignWithTolerance(psXte)

            If test > -2 AndAlso test < 2 Then

                classification =
            classification Or
            ArcOverlapClassification.ToolStartInPartRange

            Else

                Dim tsXps As Double =
            CrossProduct(ts, ps)

                Dim tsXpe As Double =
            CrossProduct(ts, pe)

                test =
            SignWithTolerance(tsXps) +
            SignWithTolerance(tsXpe)

                If test > -2 AndAlso test < 2 Then

                    classification =
                classification Or
                ArcOverlapClassification.PartStartInToolRange

                End If

            End If

            test =
        SignWithTolerance(peXts) +
        SignWithTolerance(peXte)

            If test > -2 AndAlso test < 2 Then

                classification =
            classification Or
            ArcOverlapClassification.ToolEndInPartRange

            Else

                Dim teXps As Double =
            CrossProduct(te, ps)

                Dim teXpe As Double =
            CrossProduct(te, pe)

                test =
            SignWithTolerance(teXps) +
            SignWithTolerance(teXpe)

                If test > -2 AndAlso test < 2 Then

                    classification =
                classification Or
                ArcOverlapClassification.PartEndInToolRange

                End If

            End If

            Return classification

        End Function


        Public Function DotProduct(
                                 first As PointF,
                                second As PointF) As Double

            Return (first.X * second.X) + (first.Y * second.Y)

        End Function

        Public Function CrossProduct(
                                first As PointF,
                                second As PointF) As Double

            Return (first.X * second.Y) - (first.Y * second.X)

        End Function


        Public Function SignWithTolerance(
    value As Double) As Integer

            If Math.Abs(value) < VectorTolerance Then
                Return 0
            End If

            If value < 0.0 Then
                Return -1
            End If

            Return 1

        End Function


        Public Function SameDirection(
    partArc As ConvexHullArc,
    toolArc As ConvexHullArc) As Boolean

            If partArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(partArc))
            End If

            If toolArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(toolArc))
            End If

            ' Legacy CChArc::SameDirection():
            ' A tool MOVE has no direction and always matches.
            If toolArc.ArcType = ConvexHullArcType.Move Then
                Return True
            End If

            If partArc.ArcType = ConvexHullArcType.Move Then
                Return False
            End If

            Dim toolDirection As Integer =
                If(toolArc.IsClockwise, -1, 1)

            Dim partDirection As Integer =
                If(partArc.IsClockwise, -1, 1)

            Return toolDirection = partDirection

        End Function

        Public Function SignDirection(
    value As Integer) As Integer

            If value < 0 Then
                Return -1
            End If

            If value > 0 Then
                Return 1
            End If

            Return 0

        End Function


        Public Function ConvolutionRadius(
    partArc As ConvexHullArc,
    toolArc As ConvexHullArc,
    offsetDirection As Integer) As Double

            If partArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(partArc))
            End If

            If toolArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(toolArc))
            End If

            Const stockAmount As Double = 0.0

            Dim radius As Double

            If partArc.ArcType = ConvexHullArcType.Move Then

                radius =
                    toolArc.Radius + stockAmount

            Else

                Dim subtractToolRadius As Boolean =
                    (partArc.IsClockwise AndAlso offsetDirection > 0) OrElse
                    ((Not partArc.IsClockwise) AndAlso offsetDirection < 0)

                If subtractToolRadius Then

                    radius =
                        partArc.Radius -
                        toolArc.Radius -
                        stockAmount

                Else

                    radius =
                        partArc.Radius +
                        toolArc.Radius +
                        stockAmount

                End If

            End If

            If Math.Abs(radius) < 0.0000001 Then
                radius = 0.0
            End If

            Return radius

        End Function

        Public Sub GetConvolutionToolTangents(
            partArc As ConvexHullArc,
            toolArc As ConvexHullArc,
            ByRef startTangent As Double,
            ByRef endTangent As Double)

            If partArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(partArc))
            End If

            If toolArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(toolArc))
            End If

            If SameDirection(partArc, toolArc) Then

                startTangent = toolArc.StartTangent
                endTangent = toolArc.EndTangent

            Else

                startTangent = toolArc.EndTangent
                endTangent = toolArc.StartTangent

            End If

        End Sub

        Public Sub ApplyConvolutionClassification(
    classification As ArcOverlapClassification,
    partArc As ConvexHullArc,
    offsetDirection As Integer,
    toolStartTangent As Double,
    toolEndTangent As Double,
    ByRef startTangent As Double,
    ByRef endTangent As Double)

            If partArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(partArc))
            End If

            startTangent = toolStartTangent
            endTangent = toolEndTangent

            If (classification And
                ArcOverlapClassification.PartStartInToolRange) <> 0 Then

                startTangent = partArc.StartTangent

            ElseIf (classification And
                    ArcOverlapClassification.ToolStartInPartRange) <> 0 Then

                If offsetDirection < 0 Then
                    startTangent =
                        toolStartTangent + Math.PI
                End If

            End If

            If (classification And
                ArcOverlapClassification.PartEndInToolRange) <> 0 Then

                endTangent = partArc.EndTangent

            ElseIf (classification And
                    ArcOverlapClassification.ToolEndInPartRange) <> 0 Then

                If offsetDirection < 0 Then
                    endTangent =
                        toolEndTangent + Math.PI
                End If

            End If

        End Sub


        Public Function CreateConvolutionArc(
    center As PointF,
    startTangent As Double,
    endTangent As Double,
    radius As Double,
    partArc As ConvexHullArc) As ConvexHullArc

            If partArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(partArc))
            End If

            If partArc.ArcType = ConvexHullArcType.Move Then
                Throw New ArgumentException(
                    "A convolution arc cannot be created directly from a MOVE part arc.",
                    NameOf(partArc))
            End If

            Return New ConvexHullArc(
                center,
                startTangent,
                endTangent,
                radius,
                partArc.IsClockwise)

        End Function

        Public Function CreateConvolutionMove(
    center As PointF,
    tangent As Double) As ConvexHullArc

            Return New ConvexHullArc(center, tangent)

        End Function


        Public Function TangentsNearlySame(
    startTangent As Double,
    endTangent As Double) As Boolean

            Dim startVector As New PointF(
                CSng(Math.Cos(startTangent)),
                CSng(Math.Sin(startTangent)))

            Dim endVector As New PointF(
                CSng(Math.Cos(endTangent)),
                CSng(Math.Sin(endTangent)))

            Dim dot As Double =
                DotProduct(startVector, endVector)

            Return dot > (1.0 - VectorSmall)

        End Function

        Public Function PointsWithinTolerance(
            firstPoint As PointF,
            secondPoint As PointF,
            tolerance As Double) As Boolean

            Dim dx As Double =
                firstPoint.X - secondPoint.X

            Dim dy As Double =
                firstPoint.Y - secondPoint.Y

            Return (dx * dx) + (dy * dy) <=
                   (tolerance * tolerance)

        End Function

        Public Function PointsWithinTolerance(
            firstPoint As PointD,
            secondPoint As PointD,
            tolerance As Double) As Boolean

            Dim dx As Double =
                firstPoint.X - secondPoint.X

            Dim dy As Double =
                firstPoint.Y - secondPoint.Y

            Return (dx * dx) + (dy * dy) <=
                   (tolerance * tolerance)

        End Function

        Public Function ConvolutionOfOverlap(
    classification As ArcOverlapClassification,
    offsetDirection As Integer,
    partArc As ConvexHullArc,
    toolArc As ConvexHullArc) As ConvexHullArc

            If partArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(partArc))
            End If

            If toolArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(toolArc))
            End If

            Dim center As PointF =
                CenterVector(partArc, toolArc)

            Dim radius As Double =
                ConvolutionRadius(
                    partArc,
                    toolArc,
                    offsetDirection)

            Dim toolStartTangent As Double
            Dim toolEndTangent As Double

            GetConvolutionToolTangents(
                partArc,
                toolArc,
                toolStartTangent,
                toolEndTangent)

            Dim startTangent As Double
            Dim endTangent As Double

            ApplyConvolutionClassification(
                classification,
                partArc,
                offsetDirection,
                toolStartTangent,
                toolEndTangent,
                startTangent,
                endTangent)

            If partArc.ArcType = ConvexHullArcType.Move Then

                Dim moveAngle As Double =
        startTangent +
        (SignDirection(offsetDirection) *
         (Math.PI / 2.0))

                Dim moveVector As New PointF(
        CSng(Math.Cos(moveAngle)),
        CSng(Math.Sin(moveAngle)))

                Dim moveCenter As New PointF(
        CSng(center.X + (moveVector.X * Math.Abs(radius))),
        CSng(center.Y + (moveVector.Y * Math.Abs(radius))))

                Return CreateConvolutionMove(
        moveCenter,
        startTangent)

            End If

            Dim result As ConvexHullArc =
        CreateConvolutionArc(
            center,
            startTangent,
            endTangent,
            radius,
            partArc)

            If TangentsNearlySame(startTangent, endTangent) Then

                If PointsWithinTolerance(result.StartPoint, result.EndPoint, SmallTolerance) Then

                    Dim moveCenter As PointF = CalculateDegenerateMoveCenter(center, startTangent, radius, partArc)

                    Dim moveTangent As Double = startTangent

                    If offsetDirection < 0 Then
                        moveTangent += Math.PI
                    End If

                    Return CreateConvolutionMove(moveCenter, moveTangent)

                End If

            End If

            Return result

        End Function

        Public Function CalculateDegenerateMoveCenter(center As PointF, tangent As Double, radius As Double, partArc As ConvexHullArc) As PointF

            If partArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(partArc))
            End If

            If partArc.ArcType = ConvexHullArcType.Move Then
                Throw New ArgumentException(
                    "Part arc must be a Turn.",
                    NameOf(partArc))
            End If

            Dim partDirection As Integer =
                If(partArc.IsClockwise, -1, 1)

            Dim moveAngle As Double =
                tangent -
                (partDirection * (Math.PI / 2.0))

            Dim moveVector As New PointF(CSng(Math.Cos(moveAngle)), CSng(Math.Sin(moveAngle)))

            Return New PointF(CSng(center.X + (moveVector.X * Math.Abs(radius))), CSng(center.Y + (moveVector.Y * Math.Abs(radius))))

        End Function

        Public Function IsOppositeDirection(
    fromPoint As PointF,
    toPoint As PointF,
    referenceTangent As Double) As Boolean

            Dim dx As Double =
                fromPoint.X - toPoint.X

            Dim dy As Double =
                fromPoint.Y - toPoint.Y

            Dim length As Double =
                Math.Sqrt((dx * dx) + (dy * dy))

            If length < SmallTolerance Then
                Return False
            End If

            Dim ux As Double = dx / length
            Dim uy As Double = dy / length

            Dim tangentX As Double =
                Math.Cos(referenceTangent)

            Dim tangentY As Double =
                Math.Sin(referenceTangent)

            Dim dot As Double =
                (ux * tangentX) +
                (uy * tangentY)

            Return dot < (-1.0 + VectorSmall)

        End Function

        Public Sub ToolPositionAdd(
    classification As ArcOverlapClassification,
    offsetDirection As Integer,
    partArc As ConvexHullArc,
    toolArc As ConvexHullArc,
    result As IList(Of ConvexHullArc))

            If partArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(partArc))
            End If

            If toolArc Is Nothing Then
                Throw New ArgumentNullException(NameOf(toolArc))
            End If

            If result Is Nothing Then
                Throw New ArgumentNullException(NameOf(result))
            End If

            Dim convol As ConvexHullArc =
                ConvolutionOfOverlap(
                    classification,
                    offsetDirection,
                    partArc,
                    toolArc)

            If convol Is Nothing Then
                Return
            End If

            If convol.ArcType = ConvexHullArcType.Move Then

                If result.Count > 0 Then

                    Dim previous As ConvexHullArc =
                        result(result.Count - 1)

                    If PointsWithinTolerance(
                        convol.StartPoint,
                        previous.EndPoint,
                        SmallTolerance) Then

                        Return
                    End If

                    If IsOppositeDirection(
                        convol.StartPoint,
                        previous.EndPoint,
                        previous.EndTangent) Then

                        Return
                    End If

                End If
            End If

            result.Add(convol)

        End Sub

        Public Function OffsetConvexHull(
            partArcs As IReadOnlyList(Of ConvexHullArc),
            toolArcs As IReadOnlyList(Of ConvexHullArc),
            offsetDirection As Integer) As IReadOnlyList(Of ConvexHullArc)

            If partArcs Is Nothing Then
                Throw New ArgumentNullException(NameOf(partArcs))
            End If

            If toolArcs Is Nothing Then
                Throw New ArgumentNullException(NameOf(toolArcs))
            End If

            If partArcs.Count = 0 Then
                Throw New ArgumentException(
                    "Part arc list cannot be empty.",
                    NameOf(partArcs))
            End If

            If toolArcs.Count = 0 Then
                Throw New ArgumentException(
                    "Tool arc list cannot be empty.",
                    NameOf(toolArcs))
            End If

            Dim partIterator As New ConvexHullArcIterator(partArcs)
            Dim toolIterator As New ConvexHullArcIterator(toolArcs)

            Dim result As New List(Of ConvexHullArc)

            Dim moveOnTool As Boolean = False
            Dim moveOnPart As Boolean = False
            Dim classification As ArcOverlapClassification

            While True

                If Not moveOnTool AndAlso Not moveOnPart Then

                    classification =
                        toolIterator.StartPosition(
                            partIterator,
                            offsetDirection)

                    If classification = ArcOverlapClassification.None Then
                        Exit While
                    End If

                    ToolPositionAdd(
                        classification,
                        offsetDirection,
                        partIterator.Current,
                        toolIterator.Current,
                        result)

                    moveOnTool = True

                End If

                If moveOnTool Then

                    If partIterator.AtEnd Then
                        Exit While
                    End If

                    classification =
                        toolIterator.Advance(
                            partIterator.Current,
                            offsetDirection)

                    If classification = ArcOverlapClassification.None Then

                        If partIterator.AtEnd Then
                            Exit While
                        End If

                        moveOnTool = False
                        moveOnPart = True

                    Else

                        ToolPositionAdd(
                            classification,
                            offsetDirection,
                            partIterator.Current,
                            toolIterator.Current,
                            result)

                    End If

                End If

                If moveOnPart Then

                    partIterator.MoveNext()

                    moveOnTool = False
                    moveOnPart = False

                End If

            End While

            Return result

        End Function

        Public Function ConvertRawOffsetChain(
    rawOffset As RawOffsetChain) As Path2D

            If rawOffset Is Nothing Then
                Throw New ArgumentNullException(NameOf(rawOffset))
            End If

            Dim result As New Path2D()

            If rawOffset.Count = 0 Then
                Return result
            End If

            For i As Integer = 0 To rawOffset.Count - 1

                Dim current As ConvexHullArc =
                    rawOffset.Arcs(i)

                If current.ArcType = ConvexHullArcType.Turn Then

                    Dim arc As New ArcSegment2D(
                        current.Center,
                        current.Radius,
                        current.StartTangent,
                        current.EndTangent,
                        current.IsClockwise)

                    result.Add(arc)

                Else
                    ' MOVE geometry is handled as a deferred
                    ' linear transition to the next arc.
                    If i < rawOffset.Count - 1 Then

                        Dim nextArc As ConvexHullArc =
                            rawOffset.Arcs(i + 1)

                        If Not PointsWithinTolerance(
                            current.EndPoint,
                            nextArc.StartPoint,
                            SmallTolerance) Then

                            result.Add(
                                New LineSegment2D(
                                    current.EndPoint,
                                    nextArc.StartPoint))

                        End If
                    End If
                End If

            Next

            Return result

        End Function

        Public Sub CleanupOffsetPath(path As Path2D)

            If path Is Nothing Then
                Throw New ArgumentNullException(NameOf(path))
            End If

            Dim segments As List(Of IPathSegment) =
                path.Segments.ToList()

            If segments.Count <= 2 Then
                Return
            End If

            ' Get the first and last elements.
            Dim lineA As LineSegment2D =
                TryCast(segments(0), LineSegment2D)

            Dim lineB As LineSegment2D =
                TryCast(segments(segments.Count - 1), LineSegment2D)

            ' The first and last elements must be lines.
            If lineA Is Nothing OrElse lineB Is Nothing Then
                Return
            End If

            ' ------------------------------------------------------------
            ' The lines must be colinear.
            '
            ' Equivalent to:
            '     C2dUnitVec tanA = lineA->StartTan();
            '     C2dUnitVec tanB = lineB->StartTan();
            '     dot = tanA * tanB;
            ' ------------------------------------------------------------

            Dim ax As Double =
                CDbl(lineA.EndPoint.X) -
                CDbl(lineA.StartPoint.X)

            Dim ay As Double =
                CDbl(lineA.EndPoint.Y) -
                CDbl(lineA.StartPoint.Y)

            Dim bx As Double =
                CDbl(lineB.EndPoint.X) -
                CDbl(lineB.StartPoint.X)

            Dim by As Double =
                CDbl(lineB.EndPoint.Y) -
                CDbl(lineB.StartPoint.Y)

            Dim lengthA As Double =
                Math.Sqrt(ax * ax + ay * ay)

            Dim lengthB As Double =
                Math.Sqrt(bx * bx + by * by)

            If lengthA <= VectorSmall OrElse
               lengthB <= VectorSmall Then

                Return
            End If

            ax /= lengthA
            ay /= lengthA

            bx /= lengthB
            by /= lengthB

            Dim dot As Double =
                ax * bx + ay * by

            If dot < (1.0 - VectorSmall) Then
                Return
            End If

            ' ------------------------------------------------------------
            ' The lines must be coincident.
            '
            ' Project both endpoints of lineB onto lineA.
            ' This reproduces PointClosest(..., &uA/uB).
            ' ------------------------------------------------------------

            Dim lineDx As Double =
                CDbl(lineA.EndPoint.X) -
                CDbl(lineA.StartPoint.X)

            Dim lineDy As Double =
                CDbl(lineA.EndPoint.Y) -
                CDbl(lineA.StartPoint.Y)

            Dim lineLengthSquared As Double =
                lineDx * lineDx +
                lineDy * lineDy

            If lineLengthSquared <= VectorSmall Then
                Return
            End If

            Dim startBx As Double =
                CDbl(lineB.StartPoint.X) -
                CDbl(lineA.StartPoint.X)

            Dim startBy As Double =
                CDbl(lineB.StartPoint.Y) -
                CDbl(lineA.StartPoint.Y)

            Dim endBx As Double =
                CDbl(lineB.EndPoint.X) -
                CDbl(lineA.StartPoint.X)

            Dim endBy As Double =
                CDbl(lineB.EndPoint.Y) -
                CDbl(lineA.StartPoint.Y)

            Dim uA As Double =
                (startBx * lineDx +
                 startBy * lineDy) /
                lineLengthSquared

            Dim uB As Double =
                (endBx * lineDx +
                 endBy * lineDy) /
                lineLengthSquared

            If Not (
                (uA > -VectorSmall AndAlso
                 uA < (1.0 + VectorSmall)) OrElse
                (uB > -VectorSmall AndAlso
                 uB < (1.0 + VectorSmall))) Then

                Return
            End If

            ' ------------------------------------------------------------
            ' Determine whether the end of lineB lies forward along lineA.
            '
            ' Equivalent to:
            '     vec = lineB.EndPt() - lineA.StartPt();
            '     dot = vec * tanA;
            ' ------------------------------------------------------------

            Dim vecX As Double =
                CDbl(lineB.EndPoint.X) -
                CDbl(lineA.StartPoint.X)

            Dim vecY As Double =
                CDbl(lineB.EndPoint.Y) -
                CDbl(lineA.StartPoint.Y)

            dot =
                vecX * ax +
                vecY * ay

            If dot > (1.0 - VectorSmall) Then

                ' Remove the last element in the offset.
                path.RemoveLast()

            End If

        End Sub

        Public Sub ReverseOffsetPath(path As Path2D)

            If path Is Nothing Then
                Throw New ArgumentNullException(NameOf(path))
            End If

            Dim original As List(Of IPathSegment) =
                path.Segments.ToList()

            If original.Count <= 1 Then
                Return
            End If

            Dim reversed As New List(Of IPathSegment)

            For index As Integer = original.Count - 1 To 0 Step -1

                Dim segment As IPathSegment =
                    original(index)

                Dim line As LineSegment2D =
                    TryCast(segment, LineSegment2D)

                If line IsNot Nothing Then

                    reversed.Add(
                        New LineSegment2D(
                            line.EndPoint,
                            line.StartPoint))

                    Continue For
                End If

                Dim arc As ArcSegment2D =
                    TryCast(segment, ArcSegment2D)

                If arc IsNot Nothing Then

                    reversed.Add(
                        New ArcSegment2D(
                            arc.Center,
                            arc.Radius,
                            arc.EndAngle,
                            arc.StartAngle,
                            Not arc.IsClockwise))

                    Continue For
                End If

                Throw New InvalidOperationException(
                    "Unsupported path segment type during offset reversal.")

            Next

            path.Clear()

            For Each segment As IPathSegment In reversed
                path.Add(segment)
            Next

        End Sub

        Private Sub ArcAngles(
    arc As ArcSegment2D,
    ByRef startAngle As Double,
    ByRef endAngle As Double)

            Const AngleTolerance As Double = 0.0002

            Dim asAngle As Double = arc.StartAngle
            Dim aeAngle As Double = arc.EndAngle

            Dim twoPi As Double = 2.0 * Math.PI

            ' CGeoArc::Angles()
            '
            ' Legacy convention:
            '   dir < 0 = clockwise
            '   dir > 0 = counter-clockwise
            '
            ' ArcSegment2D.IsClockwise is the equivalent here.

            If arc.IsClockwise Then

                If aeAngle > asAngle Then
                    asAngle += twoPi
                End If

            Else

                If aeAngle < asAngle Then
                    aeAngle += twoPi
                End If

            End If

            ' Legacy CGeoArc special handling for nearly equal
            ' angular endpoints.
            If Math.Abs(aeAngle - asAngle) < AngleTolerance Then

                Dim distance As Double =
                    2.0 * arc.Radius *
                    Math.Sin(0.5 * Math.Abs(aeAngle - asAngle))

                If distance < SmallTolerance Then

                    If arc.IsClockwise Then
                        asAngle += twoPi
                    Else
                        aeAngle += twoPi
                    End If

                End If

            End If

            startAngle = asAngle
            endAngle = aeAngle

        End Sub

        Private Function ArcAdjust(
    startAngle As Double,
    endAngle As Double,
    pointAngle As Double) As Double

            Dim twoPi As Double = 2.0 * Math.PI
            Dim adjustedAngle As Double = pointAngle

            ' CGeoArc::Adjust()
            '
            ' This deliberately mirrors the legacy angle handling.
            ' Do not normalize the angles globally.

            If startAngle >= (twoPi - SmallTolerance) AndAlso
               adjustedAngle < startAngle AndAlso
               adjustedAngle < endAngle Then

                adjustedAngle += twoPi

            ElseIf endAngle >= (twoPi - SmallTolerance) AndAlso
                   adjustedAngle < endAngle AndAlso
                   adjustedAngle < startAngle Then

                adjustedAngle += twoPi

            End If

            Dim delta As Double

            If endAngle < startAngle Then
                ' Clockwise
                delta = startAngle - adjustedAngle
            Else
                ' Counter-clockwise
                delta = adjustedAngle - startAngle
            End If

            Dim total As Double

            If endAngle < startAngle Then
                ' Clockwise
                total = startAngle - endAngle
            Else
                ' Counter-clockwise
                total = endAngle - startAngle
            End If

            If total < SmallTolerance Then
                Return Double.NaN
            End If

            Return delta / total

        End Function
        Private Function ArcUParam(
    arc As ArcSegment2D,
    point As PointD) As Double

            If arc Is Nothing OrElse
       arc.Radius <= 0.0 Then

                Return Double.NaN

            End If

            Const TwoPi As Double = Math.PI * 2.0

            Dim direction As Double =
        If(arc.IsClockwise, -1.0, 1.0)

            Dim sweep As Double =
    Geometry2D.GetDirectedArcSweep(
        arc.StartAngle,
        arc.EndAngle,
        arc.IsClockwise)

            If Double.IsNaN(sweep) OrElse
   sweep <= 0.0 Then

                Return Double.NaN

            End If

            Dim isFullCircle As Boolean =
    sweep >= TwoPi

            ' Calculate the candidate point's polar angle.
            Dim dx As Double =
        CDbl(point.X) - CDbl(arc.CenterD.X)

            Dim dy As Double =
        CDbl(point.Y) - CDbl(arc.CenterD.Y)

            If dx = 0.0 AndAlso dy = 0.0 Then
                Return Double.NaN
            End If

            Dim pointAngle As Double =
        Math.Atan2(dy, dx)

            ' Calculate angular travel in the arc direction.
            Dim offset As Double =
        direction * (pointAngle - arc.StartAngle)

            offset = offset Mod TwoPi

            If offset < 0.0 Then
                offset += TwoPi
            End If

            ' Account for numerical precision at the endpoints.
            If PointsWithinTolerance(
        point,
        arc.StartPointD,
        SmallTolerance) Then

                Return 0.0

            End If

            If Not isFullCircle AndAlso
       PointsWithinTolerance(
           point,
           arc.EndPointD,
           SmallTolerance) Then

                Return 1.0

            End If

            Return offset / sweep

        End Function

        Public Sub TestArcParameterization()

            Debug.WriteLine("===== ARC PARAMETERIZATION TEST =====")

            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Const tolerance As Double = 0.000001
            Const radius As Double = 5.0

            Dim center As New PointD(10.0, 20.0)

            Dim check As Action(Of String, Double, Double) =
        Sub(description, expected, actual)

            Dim success As Boolean

            If Double.IsNaN(expected) Then
                success = Double.IsNaN(actual)
            Else
                success =
                    Math.Abs(expected - actual) <= tolerance
            End If

            If success Then
                passed += 1
            Else
                failed += 1
            End If

            Debug.WriteLine(
                $"{If(success, "PASS", "FAIL")} | " &
                $"{description} | " &
                $"Expected={expected:F8} | " &
                $"Actual={actual:F8}")

        End Sub

            Dim createArc As Func(Of Double,
                              Double,
                              Boolean,
                              ArcSegment2D) =
        Function(startDegrees, endDegrees, clockwise)

            Return New ArcSegment2D(
                center,
                radius,
                startDegrees * Math.PI / 180.0,
                endDegrees * Math.PI / 180.0,
                clockwise)

        End Function

            Dim checkPoint As Action(Of String,
                                ArcSegment2D,
                                Double,
                                Double) =
        Sub(description, arc, pointDegrees, expected)

            Dim point As PointD =
                Geometry2D.PointOnCircleD(
                    arc.CenterD,
                    arc.Radius,
                    pointDegrees * Math.PI / 180.0)

            check(
                description,
                expected,
                ArcUParam(arc, point))

        End Sub

            Dim checkArc As Action(Of String,
                              Double,
                              Double,
                              Boolean,
                              Double) =
        Sub(description,
            startDegrees,
            endDegrees,
            clockwise,
            expectedSweep)

            Dim arc As ArcSegment2D =
                createArc(
                    startDegrees,
                    endDegrees,
                    clockwise)

            Dim direction As Double =
                If(clockwise, -1.0, 1.0)

            check(
                description & " - Start",
                0.0,
                ArcUParam(arc, arc.StartPointD))

            checkPoint(
                description & " - Quarter",
                arc,
                startDegrees +
                    direction * expectedSweep * 0.25,
                0.25)

            checkPoint(
                description & " - Midpoint",
                arc,
                startDegrees +
                    direction * expectedSweep * 0.5,
                0.5)

            checkPoint(
                description & " - Three quarters",
                arc,
                startDegrees +
                    direction * expectedSweep * 0.75,
                0.75)

            check(
                description & " - End",
                If(expectedSweep = 360.0, 0.0, 1.0),
                ArcUParam(arc, arc.EndPointD))

        End Sub

            '----------------------------------------
            ' Partial arcs
            '----------------------------------------
            checkArc("CCW quarter circle", 0, 90, False, 90)
            checkArc("CW quarter circle", 90, 0, True, 90)

            checkArc("CCW major arc", 90, 0, False, 270)
            checkArc("CW major arc", 0, 90, True, 270)

            checkArc("CCW wraparound", 350, 10, False, 20)
            checkArc("CW wraparound", 10, 350, True, 20)

            checkArc("CCW negative start", -30, 30, False, 60)
            checkArc("CW negative end", 30, -30, True, 60)

            checkArc("CCW shifted arc", 370, 400, False, 30)
            checkArc("CW shifted arc", 400, 370, True, 30)

            '----------------------------------------
            ' Full circles
            '----------------------------------------
            checkArc("CCW full circle", 0, 360, False, 360)
            checkArc("CW full circle", 360, 0, True, 360)

            checkArc("CCW shifted full circle",
             45, 405, False, 360)

            checkArc("CW shifted full circle",
             405, 45, True, 360)

            '----------------------------------------
            ' Candidates outside partial arcs
            '----------------------------------------
            Dim ccwArc As ArcSegment2D =
        createArc(0, 90, False)

            Dim cwArc As ArcSegment2D =
        createArc(90, 0, True)

            checkPoint(
        "CCW outside arc",
        ccwArc,
        180,
        2.0)

            checkPoint(
        "CW outside arc",
        cwArc,
        -90,
        2.0)

            checkPoint(
        "CCW before start",
        ccwArc,
        270,
        3.0)

            checkPoint(
        "CW before start",
        cwArc,
        180,
        3.0)

            '----------------------------------------
            ' Invalid parameterization
            '----------------------------------------
            check(
        "Missing arc",
        Double.NaN,
        ArcUParam(Nothing, center))

            check(
        "Candidate at circle center",
        Double.NaN,
        ArcUParam(ccwArc, center))

            Dim zeroSweep As ArcSegment2D =
        createArc(90, 90, False)

            check(
        "CCW zero sweep",
        Double.NaN,
        ArcUParam(zeroSweep, zeroSweep.StartPointD))

            Dim zeroSweepCW As ArcSegment2D =
        createArc(90, 90, True)

            check(
        "CW zero sweep",
        Double.NaN,
        ArcUParam(zeroSweepCW, zeroSweepCW.StartPointD))

            Dim zeroRadius As New ArcSegment2D(
        center,
        0.0,
        0.0,
        Math.PI / 2.0,
        False)

            check(
        "Zero radius",
        Double.NaN,
        ArcUParam(zeroRadius, center))

            Dim negativeRadius As New ArcSegment2D(
        center,
        -5.0,
        0.0,
        Math.PI / 2.0,
        False)

            check(
        "Negative radius",
        Double.NaN,
        ArcUParam(negativeRadius, center))

            Debug.WriteLine("------------------------------------")
            Debug.WriteLine($"Passed: {passed}")
            Debug.WriteLine($"Failed: {failed}")
            Debug.WriteLine("====================================")

        End Sub
        Private Function LineUParam(
    line As LineSegment2D,
    point As PointD) As Double

            Dim dx As Double =
                CDbl(line.EndPointD.X) - line.StartPointD.X

            Dim dy As Double =
                CDbl(line.EndPointD.Y) - line.StartPointD.Y

            Dim magnitudeSquared As Double =
                (dx * dx) + (dy * dy)

            ' Legacy CGeoLine::PointClosest()
            If magnitudeSquared <=
               (SmallTolerance * SmallTolerance) Then

                Return Double.NaN

            End If

            Dim px As Double =
                CDbl(point.X) - line.StartPointD.X

            Dim py As Double =
                CDbl(point.Y) - line.StartPointD.Y

            Dim dotProduct As Double =
                (dx * px) + (dy * py)

            Return dotProduct / magnitudeSquared

        End Function

        Private Function LinePointClosest(
    line As LineSegment2D,
    point As PointD,
    ByRef closestPoint As PointD,
    ByRef uParam As Double) As Double

            Dim dx As Double =
        CDbl(line.EndPointD.X) - line.StartPointD.X

            Dim dy As Double =
        CDbl(line.EndPointD.Y) - line.StartPointD.Y

            Dim magnitudeSquared As Double =
        (dx * dx) + (dy * dy)

            If magnitudeSquared <=
       (SmallTolerance * SmallTolerance) Then

                closestPoint = line.StartPointD
                uParam = Double.NaN

                Return Double.PositiveInfinity

            End If

            Dim px As Double =
        CDbl(point.X) - line.StartPointD.X

            Dim py As Double =
        CDbl(point.Y) - line.StartPointD.Y

            Dim dotProduct As Double =
        (dx * px) + (dy * py)

            uParam = dotProduct / magnitudeSquared

            Dim closestX As Double =
        CDbl(line.StartPointD.X) + (dx * uParam)

            Dim closestY As Double =
        CDbl(line.StartPointD.Y) + (dy * uParam)

            closestPoint = New PointD(
        closestX,
        closestY)

            Dim distanceX As Double =
        closestX - point.X

            Dim distanceY As Double =
        closestY - point.Y

            Return Math.Sqrt(
        (distanceX * distanceX) +
        (distanceY * distanceY))

        End Function

        Private Function IntersectArcLine(
    arc As ArcSegment2D,
    line As LineSegment2D,
    tolerance As Double,
    ByRef points As List(Of PointD),
    ByRef uArc As List(Of Double),
    ByRef uLine As List(Of Double)) As Boolean

            points = New List(Of PointD)()
            uArc = New List(Of Double)()
            uLine = New List(Of Double)()

            If arc.Radius < SmallTolerance Then
                Return False
            End If

            Dim closestPoint As PointD
            Dim lineU As Double

            Dim distance As Double =
        LinePointClosest(
            line,
            arc.CenterD,
            closestPoint,
            lineU)

            If Double.IsInfinity(distance) Then
                Return False
            End If

            If distance > (arc.Radius + tolerance) Then
                Return False
            End If

            Dim tangent As Boolean = False

            If Math.Abs(arc.Radius - distance) < SmallTolerance Then
                distance = arc.Radius
                tangent = True
            End If

            Dim lengthSquared As Double =
        (arc.Radius * arc.Radius) -
        (distance * distance)

            Dim length As Double

            If lengthSquared < (tolerance * tolerance) Then
                length = 0.0
            Else
                length = Math.Sqrt(lengthSquared)
            End If

            ' Unit tangent along the line.
            Dim dx As Double =
        CDbl(line.EndPointD.X) - line.StartPointD.X

            Dim dy As Double =
        CDbl(line.EndPointD.Y) - line.StartPointD.Y

            Dim magnitude As Double =
        Math.Sqrt((dx * dx) + (dy * dy))

            If magnitude <= SmallTolerance Then
                Return False
            End If

            Dim unitX As Double = dx / magnitude
            Dim unitY As Double = dy / magnitude

            Dim candidatePoints As New List(Of PointD)

            candidatePoints.Add(
    New PointD(
        closestPoint.X + (unitX * length),
        closestPoint.Y + (unitY * length)))

            candidatePoints.Add(
    New PointD(
        closestPoint.X - (unitX * length),
        closestPoint.Y - (unitY * length)))



            For index As Integer = 0 To 1

                Dim candidate As PointD =
            candidatePoints(index)

                Dim arcParam As Double =
            ArcUParam(
                arc,
                candidate)

                Dim lineParam As Double =
            LineUParam(
                line,
                candidate)

                If Double.IsNaN(arcParam) OrElse
           Double.IsNaN(lineParam) Then

                    Continue For

                End If

                Dim okayArc As Boolean =
            ResultCheck(
                arc.StartPointD,
                arc.EndPointD,
                candidate,
                arcParam)

                Dim okayLine As Boolean =
            ResultCheck(
                line.StartPointD,
                line.EndPointD,
                candidate,
                lineParam)

                If okayArc AndAlso okayLine Then

                    Dim duplicate As Boolean = False

                    For Each existing As PointD In points

                        If PointsWithinTolerance(
                    candidate,
                    existing,
                    tolerance) Then

                            duplicate = True
                            Exit For

                        End If

                    Next

                    If Not duplicate Then

                        points.Add(candidate)
                        uArc.Add(arcParam)
                        uLine.Add(lineParam)

                    End If

                End If

            Next

            Return points.Count > 0

        End Function

        Friend Function TestIntersectArcLine(
    arc As ArcSegment2D,
    line As LineSegment2D,
    tolerance As Double,
    ByRef points As List(Of PointF),
    ByRef uArc As List(Of Double),
    ByRef uLine As List(Of Double)) As Boolean

            Dim precisePoints As List(Of PointD) = Nothing
            Dim found As Boolean = TestIntersectArcLineD(
                arc, line, tolerance, precisePoints, uArc, uLine)

            points = New List(Of PointF)()
            For Each point As PointD In precisePoints
                points.Add(point.ToPointF())
            Next

            Return found
        End Function

        Friend Function TestIntersectArcLineD(
    arc As ArcSegment2D,
    line As LineSegment2D,
    tolerance As Double,
    ByRef points As List(Of PointD),
    ByRef uArc As List(Of Double),
    ByRef uLine As List(Of Double)) As Boolean

            Return IntersectArcLine(
        arc,
        line,
        tolerance,
        points,
        uArc,
        uLine)

        End Function
        Private Function ProcessLineArcIntersection(
    line As LineSegment2D,
    segmentIndexLine As Integer,
    arc As ArcSegment2D,
    segmentIndexArc As Integer,
    tolerance As Double,
    intersections As List(Of WmIntersectionRecord),
    curveRecords As List(Of WmCurveRecord),
    segments As IReadOnlyList(Of IPathSegment)) As Boolean

            Dim points As List(Of PointD)
            Dim uArc As List(Of Double)
            Dim uLine As List(Of Double)

            If Not IntersectArcLine(
        arc,
        line,
        tolerance,
        points,
        uArc,
        uLine) Then

                Return False

            End If

            For index As Integer = 0 To points.Count - 1

                Dim intersection As WmIntersectionRecord =
            FindOrCreateIntersection(
                intersections,
                points(index),
                tolerance)

                Dim curveRecordLine As WmCurveRecord =
            FindOrCreateCurveRecord(
                curveRecords,
                segmentIndexLine,
                segments)

                Dim curveRecordArc As WmCurveRecord =
            FindOrCreateCurveRecord(
                curveRecords,
                segmentIndexArc,
                segments)

                RegisterIntersection(
            intersection,
            curveRecordLine,
            curveRecordArc,
            uLine(index),
            uArc(index))

            Next

            Return True

        End Function


        Private Function ProcessArcArcIntersection(
    arcA As ArcSegment2D,
    segmentIndexA As Integer,
    arcB As ArcSegment2D,
    segmentIndexB As Integer,
    tolerance As Double,
    intersections As List(Of WmIntersectionRecord),
    curveRecords As List(Of WmCurveRecord),
    segments As IReadOnlyList(Of IPathSegment)) As Boolean

            Dim points As List(Of PointD)
            Dim uA As List(Of Double)
            Dim uB As List(Of Double)

            If Not IntersectArcArc(
        arcA,
        arcB,
        tolerance,
        points,
        uA,
        uB) Then

                Return False

            End If

            For index As Integer = 0 To points.Count - 1

                Dim intersection As WmIntersectionRecord =
            FindOrCreateIntersection(
                intersections,
                points(index),
                tolerance)

                Dim curveRecordA As WmCurveRecord =
            FindOrCreateCurveRecord(
                curveRecords,
                segmentIndexA,
                segments)

                Dim curveRecordB As WmCurveRecord =
            FindOrCreateCurveRecord(
                curveRecords,
                segmentIndexB,
                segments)

                RegisterIntersection(
            intersection,
            curveRecordA,
            curveRecordB,
            uA(index),
            uB(index))

            Next

            Return True

        End Function

        Private Function ResultCheck(
    startPoint As PointD,
    endPoint As PointD,
    point As PointD,
    ByRef uParam As Double) As Boolean

            ' Legacy VECTOR_SMALL check.
            '
            ' A result slightly outside [0,1] is normally rejected.
            ' However, if the calculated intersection is actually
            ' within SMALL of an endpoint, it is accepted and the
            ' U parameter is clamped to that endpoint.

            If uParam > -VectorSmall AndAlso
               uParam < (1.0 + VectorSmall) Then

                Return True

            End If

            If uParam <= -VectorSmall Then

                If PointsWithinTolerance(
                    point,
                    startPoint,
                    SmallTolerance) Then

                    uParam = 0.0
                    Return True

                End If

            ElseIf uParam >= (1.0 + VectorSmall) Then

                If PointsWithinTolerance(
                    point,
                    endPoint,
                    SmallTolerance) Then

                    uParam = 1.0
                    Return True

                End If

            End If

            Return False

        End Function

        Private Function IntersectLineLine(
    lineA As LineSegment2D,
    lineB As LineSegment2D,
    ByRef intersection As PointD,
    ByRef uA As Double,
    ByRef uB As Double) As Boolean

            Dim psA As PointD = lineA.StartPointD
            Dim peA As PointD = lineA.EndPointD

            Dim psB As PointD = lineB.StartPointD
            Dim peB As PointD = lineB.EndPointD

            ' Equivalent to:
            '
            ' C2dVec vecA = peA - psA;
            ' C2dVec vecB = peB - psB;

            Dim vecAX As Double =
                CDbl(peA.X) - psA.X

            Dim vecAY As Double =
                CDbl(peA.Y) - psA.Y

            Dim vecBX As Double =
                CDbl(peB.X) - psB.X

            Dim vecBY As Double =
                CDbl(peB.Y) - psB.Y

            ' Legacy:
            ' det = vecA.X() * vecB.Y() -
            '       vecA.Y() * vecB.X()
            '
            ' Parallel threshold is VECTOR_SMALL.
            Dim det As Double =
                (vecAX * vecBY) -
                (vecAY * vecBX)

            If Math.Abs(det) < VectorSmall Then
                Return False
            End If

            Dim numerator As Double =
                vecBX * (CDbl(psA.Y) - psB.Y) -
                vecBY * (CDbl(psA.X) - psB.X)

            Dim numeratorB As Double =
                vecAX * (CDbl(psB.Y) - psA.Y) -
                vecAY * (CDbl(psB.X) - psA.X)

            Dim paramA As Double =
                numerator / det

            Dim paramB As Double =
                -numeratorB / det

            ' Legacy onSegment behavior.
            If Not (
                paramA > -VectorSmall AndAlso
                paramA < (1.0 + VectorSmall) AndAlso
                paramB > -VectorSmall AndAlso
                paramB < (1.0 + VectorSmall)
            ) Then

                Return False

            End If

            Dim ix As Double =
                CDbl(psA.X) + (vecAX * paramA)

            Dim iy As Double =
                CDbl(psA.Y) + (vecAY * paramA)

            intersection = New PointD(
                ix,
                iy)

            uA = paramA
            uB = paramB

            Return True

        End Function

        Private Function FindOrCreateIntersection(
    intersections As List(Of WmIntersectionRecord),
    point As PointD,
    tolerance As Double) As WmIntersectionRecord

            ' Legacy CWmChainIntsctor::FindCreate()
            '
            ' Important:
            ' The legacy code searches from the beginning and uses
            ' the FIRST record within tolerance. It does not search
            ' for the nearest record.

            For Each record As WmIntersectionRecord In intersections

                If PointsWithinTolerance(
                    point,
                    record.PointD,
                    tolerance) Then

                    Return record

                End If

            Next

            Dim newRecord As New WmIntersectionRecord(point)

            intersections.Add(newRecord)

            Return newRecord

        End Function

        Private Function FindOrCreateCurveRecord(
    curveRecords As List(Of WmCurveRecord),
    segmentIndex As Integer,
    segments As IReadOnlyList(Of IPathSegment)) As WmCurveRecord

            ' One curve record per segment.
            For Each record As WmCurveRecord In curveRecords

                If record.SegmentIndex = segmentIndex Then
                    Return record
                End If

            Next

            Dim newRecord As New WmCurveRecord(
        segmentIndex,
        segments(segmentIndex))

            curveRecords.Add(newRecord)

            Return newRecord

        End Function

        Private Sub RegisterIntersection(
    intersection As WmIntersectionRecord,
    curveRecordA As WmCurveRecord,
    curveRecordB As WmCurveRecord,
    uA As Double,
    uB As Double)

            Dim extA As WmCurveRecordExtData =
                curveRecordA.Update(
                    intersection,
                    uA)

            Dim extB As WmCurveRecordExtData =
                curveRecordB.Update(
                    intersection,
                    uB)

            intersection.Update(extA)
            intersection.Update(extB)

        End Sub

        Private Function ProcessLineLineIntersection(
    lineA As LineSegment2D,
    segmentIndexA As Integer,
    lineB As LineSegment2D,
    segmentIndexB As Integer,
    tolerance As Double,
    intersections As List(Of WmIntersectionRecord),
    curveRecords As List(Of WmCurveRecord),
    segments As IReadOnlyList(Of IPathSegment)) As Boolean

            Dim intersectionPoint As PointD
            Dim uA As Double
            Dim uB As Double

            ' Perform the geometric intersection.
            If Not IntersectLineLine(
                lineA,
                lineB,
                intersectionPoint,
                uA,
                uB) Then

                Return False

            End If

            ' Legacy FindCreate(point, tol).
            Dim intersection As WmIntersectionRecord =
                FindOrCreateIntersection(
                    intersections,
                    intersectionPoint,
                    tolerance)

            Dim curveRecordA As WmCurveRecord =
    FindOrCreateCurveRecord(
        curveRecords,
        segmentIndexA,
        segments)

            Dim curveRecordB As WmCurveRecord =
    FindOrCreateCurveRecord(
        curveRecords,
        segmentIndexB,
        segments)

            ' Register the intersection on both curves and
            ' on the intersection record.
            RegisterIntersection(
                intersection,
                curveRecordA,
                curveRecordB,
                uA,
                uB)

            Return True

        End Function

        Private Function OkayToIntersect(
    segmentIndexA As Integer,
    segmentIndexB As Integer,
    segments As IReadOnlyList(Of IPathSegment)) As Boolean

            ' A segment never intersects itself.
            If segmentIndexA = segmentIndexB Then
                Return False
            End If

            Dim count As Integer = segments.Count

            ' The legacy chain is ordered, so adjacent elements are
            ' identified by Next() / Prev().
            '
            ' We reproduce that behavior using segment indexes.

            If segmentIndexB = segmentIndexA + 1 Then

                Dim pointA As PointD =
                    segments(segmentIndexA).EndPointD

                Dim pointB As PointD =
                    segments(segmentIndexB).StartPointD

                ' Normal shared endpoint:
                ' don't treat it as an intersection.
                '
                ' If the segments are actually disconnected by more
                ' than SMALL, however, they are allowed to intersect.
                Return Not PointsWithinTolerance(
                    pointA,
                    pointB,
                    SmallTolerance)

            End If

            If segmentIndexB = segmentIndexA - 1 Then

                Dim pointA As PointD =
                    segments(segmentIndexA).StartPointD

                Dim pointB As PointD =
                    segments(segmentIndexB).EndPointD

                Return Not PointsWithinTolerance(
                    pointA,
                    pointB,
                    SmallTolerance)

            End If

            ' Non-adjacent segments are always candidates.
            Return True

        End Function

        Private Function IntersectLineSegments(
    segments As IReadOnlyList(Of IPathSegment),
    tolerance As Double,
    intersections As List(Of WmIntersectionRecord),
    curveRecords As List(Of WmCurveRecord)) As Boolean

            Dim doesIntersect As Boolean = False

            For i As Integer = 0 To segments.Count - 1

                Dim lineA As LineSegment2D =
                    TryCast(segments(i), LineSegment2D)

                If lineA Is Nothing Then
                    Continue For
                End If

                For j As Integer = i + 1 To segments.Count - 1

                    ' Reproduce CWmChainIntsctor::OkayToIntersect().
                    If Not OkayToIntersect(
                        i,
                        j,
                        segments) Then

                        Continue For

                    End If

                    Dim lineB As LineSegment2D =
                        TryCast(segments(j), LineSegment2D)

                    If lineB Is Nothing Then
                        Continue For
                    End If

                    If ProcessLineLineIntersection(
                            lineA,
                            i,
                            lineB,
                            j,
                            tolerance,
                            intersections,
                            curveRecords,
                            segments) Then


                        doesIntersect = True

                    End If

                Next

            Next

            Return doesIntersect

        End Function

        Private Function IntersectLineArcSegments(
    segments As IReadOnlyList(Of IPathSegment),
    tolerance As Double,
    intersections As List(Of WmIntersectionRecord),
    curveRecords As List(Of WmCurveRecord)) As Boolean

            Dim doesIntersect As Boolean = False

            For i As Integer = 0 To segments.Count - 1

                For j As Integer = i + 1 To segments.Count - 1

                    If Not OkayToIntersect(
                i,
                j,
                segments) Then

                        Continue For

                    End If

                    Dim lineA As LineSegment2D =
                TryCast(segments(i), LineSegment2D)

                    Dim arcA As ArcSegment2D =
                TryCast(segments(i), ArcSegment2D)

                    Dim lineB As LineSegment2D =
                TryCast(segments(j), LineSegment2D)

                    Dim arcB As ArcSegment2D =
                TryCast(segments(j), ArcSegment2D)

                    ' Line / Arc
                    If lineA IsNot Nothing AndAlso
               arcB IsNot Nothing Then

                        If ProcessLineArcIntersection(
                    lineA,
                    i,
                    arcB,
                    j,
                    tolerance,
                    intersections,
                    curveRecords,
                    segments) Then

                            doesIntersect = True

                        End If

                        ' Arc / Line
                    ElseIf arcA IsNot Nothing AndAlso
                   lineB IsNot Nothing Then

                        If ProcessLineArcIntersection(
                    lineB,
                    j,
                    arcA,
                    i,
                    tolerance,
                    intersections,
                    curveRecords,
                    segments) Then

                            doesIntersect = True

                        End If

                    End If

                Next

            Next

            Return doesIntersect

        End Function

        Private Function IntersectArcArc(
    arcA As ArcSegment2D,
    arcB As ArcSegment2D,
    tolerance As Double,
    ByRef points As List(Of PointD),
    ByRef uA As List(Of Double),
    ByRef uB As List(Of Double)) As Boolean

            points = New List(Of PointD)()
            uA = New List(Of Double)()
            uB = New List(Of Double)()

            Dim radiusA As Double = arcA.Radius
            Dim radiusB As Double = arcB.Radius

            If radiusA < tolerance Then
                radiusA = 0.0
            End If

            If radiusB < tolerance Then
                radiusB = 0.0
            End If

            Dim dx As Double =
        CDbl(arcB.CenterD.X) - arcA.CenterD.X

            Dim dy As Double =
        CDbl(arcB.CenterD.Y) - arcA.CenterD.Y

            Dim centerDistance As Double =
        Math.Sqrt(
            (dx * dx) +
            (dy * dy))

            ' Same center.
            If centerDistance < tolerance Then
                Return False
            End If

            ' ------------------------------------------------------------
            ' External separation / external tangent
            ' ------------------------------------------------------------

            Dim delta As Double =
        centerDistance - (radiusA + radiusB)

            If delta > tolerance Then
                Return False
            End If

            If Math.Abs(delta) < tolerance Then

                Dim ux As Double = dx / centerDistance
                Dim uy As Double = dy / centerDistance

                Dim tangentPoint As New PointD(
            arcA.CenterD.X + (ux * radiusA),
            arcA.CenterD.Y + (uy * radiusA))

                Dim paramA As Double =
            ArcUParam(
                arcA,
                tangentPoint)

                Dim paramB As Double =
            ArcUParam(
                arcB,
                tangentPoint)

                If Double.IsNaN(paramA) OrElse
           Double.IsNaN(paramB) Then

                    Return False

                End If

                If Not ResultCheck(
            arcA.StartPointD,
            arcA.EndPointD,
            tangentPoint,
            paramA) Then

                    Return False

                End If

                If Not ResultCheck(
            arcB.StartPointD,
            arcB.EndPointD,
            tangentPoint,
            paramB) Then

                    Return False

                End If

                points.Add(tangentPoint)
                uA.Add(paramA)
                uB.Add(paramB)

                Return True

            End If

            ' ------------------------------------------------------------
            ' Internal separation / internal tangent
            ' ------------------------------------------------------------

            Dim radiusDifference As Double =
        Math.Abs(radiusA - radiusB)

            delta =
        radiusDifference - centerDistance

            If delta > tolerance Then
                Return False
            End If

            ' Legacy V13 internal tangent handling.
            If Math.Abs(delta) < (0.1 * tolerance) Then

                Dim ux As Double = dx / centerDistance
                Dim uy As Double = dy / centerDistance

                Dim tangentPoint As PointD

                If radiusB < radiusA Then

                    tangentPoint =
                New PointD(
                    arcA.CenterD.X + (ux * radiusA),
                    arcA.CenterD.Y + (uy * radiusA))

                Else

                    tangentPoint =
                New PointD(
                    arcA.CenterD.X - (ux * radiusA),
                    arcA.CenterD.Y - (uy * radiusA))

                End If

                Dim paramA As Double =
            ArcUParam(
                arcA,
                tangentPoint)

                Dim paramB As Double =
            ArcUParam(
                arcB,
                tangentPoint)

                If Double.IsNaN(paramA) OrElse
           Double.IsNaN(paramB) Then

                    Return False

                End If

                If Not ResultCheck(
            arcA.StartPointD,
            arcA.EndPointD,
            tangentPoint,
            paramA) Then

                    Return False

                End If

                If Not ResultCheck(
            arcB.StartPointD,
            arcB.EndPointD,
            tangentPoint,
            paramB) Then

                    Return False

                End If

                points.Add(tangentPoint)
                uA.Add(paramA)
                uB.Add(paramB)

                Return True

            End If

            ' ------------------------------------------------------------
            ' Two-circle intersection
            ' ------------------------------------------------------------

            Dim a As Double =
        ((radiusA * radiusA) -
         (radiusB * radiusB) +
         (centerDistance * centerDistance)) /
        (2.0 * centerDistance)

            Dim hSquared As Double =
        (radiusA * radiusA) -
        (a * a)

            If hSquared < 0.0 Then
                Return False
            End If

            Dim h As Double =
        Math.Sqrt(hSquared)

            Dim baseX As Double =
        CDbl(arcA.CenterD.X) +
        (a * dx / centerDistance)

            Dim baseY As Double =
        CDbl(arcA.CenterD.Y) +
        (a * dy / centerDistance)

            Dim offsetX As Double =
        -dy * h / centerDistance

            Dim offsetY As Double =
        dx * h / centerDistance

            Dim candidatePoints As New List(Of PointD)

            candidatePoints.Add(
        New PointD(
            baseX + offsetX,
            baseY + offsetY))

            candidatePoints.Add(
        New PointD(
            baseX - offsetX,
            baseY - offsetY))

            For Each candidate As PointD In candidatePoints

                Dim paramA As Double =
            ArcUParam(
                arcA,
                candidate)

                Dim paramB As Double =
            ArcUParam(
                arcB,
                candidate)

                If Double.IsNaN(paramA) OrElse
           Double.IsNaN(paramB) Then

                    Continue For

                End If

                If Not ResultCheck(
            arcA.StartPointD,
            arcA.EndPointD,
            candidate,
            paramA) Then

                    Continue For

                End If

                If Not ResultCheck(
            arcB.StartPointD,
            arcB.EndPointD,
            candidate,
            paramB) Then

                    Continue For

                End If

                Dim duplicate As Boolean = False

                For Each existing As PointD In points

                    If PointsWithinTolerance(
                candidate,
                existing,
                tolerance) Then

                        duplicate = True
                        Exit For

                    End If

                Next

                If Not duplicate Then

                    points.Add(candidate)
                    uA.Add(paramA)
                    uB.Add(paramB)

                End If

            Next

            Return points.Count > 0

        End Function


        Friend Function TestIntersectArcArc(
    arcA As ArcSegment2D,
    arcB As ArcSegment2D,
    tolerance As Double,
    ByRef points As List(Of PointF),
    ByRef uA As List(Of Double),
    ByRef uB As List(Of Double)) As Boolean

            Dim precisePoints As List(Of PointD) = Nothing
            Dim found As Boolean = TestIntersectArcArcD(
                arcA, arcB, tolerance, precisePoints, uA, uB)

            points = New List(Of PointF)()
            For Each point As PointD In precisePoints
                points.Add(point.ToPointF())
            Next

            Return found
        End Function

        Friend Function TestIntersectArcArcD(
    arcA As ArcSegment2D,
    arcB As ArcSegment2D,
    tolerance As Double,
    ByRef points As List(Of PointD),
    ByRef uA As List(Of Double),
    ByRef uB As List(Of Double)) As Boolean

            Return IntersectArcArc(
            arcA,
            arcB,
            tolerance,
            points,
            uA,
            uB)

        End Function

        Friend Function BuildLineIntersectionRecords(
    segments As IReadOnlyList(Of IPathSegment),
    tolerance As Double,
    ByRef intersections As List(Of WmIntersectionRecord),
    ByRef curveRecords As List(Of WmCurveRecord)) As Boolean

            intersections =
        New List(Of WmIntersectionRecord)()

            curveRecords =
        New List(Of WmCurveRecord)()

            Dim doesIntersect As Boolean =
        IntersectLineSegments(
            segments,
            tolerance,
            intersections,
            curveRecords)

            FinalizeCurveRecords(
        curveRecords)

            Return doesIntersect

        End Function

        Friend Function BuildLineArcIntersectionRecords(
    segments As IReadOnlyList(Of IPathSegment),
    tolerance As Double,
    ByRef intersections As List(Of WmIntersectionRecord),
    ByRef curveRecords As List(Of WmCurveRecord)) As Boolean

            intersections =
        New List(Of WmIntersectionRecord)()

            curveRecords =
        New List(Of WmCurveRecord)()

            Dim doesIntersect As Boolean =
        IntersectLineArcSegments(
            segments,
            tolerance,
            intersections,
            curveRecords)

            FinalizeCurveRecords(
        curveRecords)

            Return doesIntersect

        End Function

        Friend Function BuildArcArcIntersectionRecords(
    segments As IReadOnlyList(Of IPathSegment),
    tolerance As Double,
    ByRef intersections As List(Of WmIntersectionRecord),
    ByRef curveRecords As List(Of WmCurveRecord)) As Boolean

            intersections =
        New List(Of WmIntersectionRecord)()

            curveRecords =
        New List(Of WmCurveRecord)()

            Dim doesIntersect As Boolean =
        False

            For i As Integer = 0 To segments.Count - 1

                Dim arcA As ArcSegment2D =
            TryCast(segments(i), ArcSegment2D)

                If arcA Is Nothing Then
                    Continue For
                End If

                For j As Integer = i + 1 To segments.Count - 1

                    If Not OkayToIntersect(
                i,
                j,
                segments) Then

                        Continue For

                    End If

                    Dim arcB As ArcSegment2D =
                TryCast(segments(j), ArcSegment2D)

                    If arcB Is Nothing Then
                        Continue For

                    End If

                    If ProcessArcArcIntersection(
                arcA,
                i,
                arcB,
                j,
                tolerance,
                intersections,
                curveRecords,
                segments) Then

                        doesIntersect = True

                    End If

                Next

            Next

            FinalizeCurveRecords(
        curveRecords)

            Return doesIntersect

        End Function

        Friend Function BuildIntersectionRecords(
    segments As IReadOnlyList(Of IPathSegment),
    tolerance As Double,
    ByRef intersections As List(Of WmIntersectionRecord),
    ByRef curveRecords As List(Of WmCurveRecord)) As Boolean

            intersections =
        New List(Of WmIntersectionRecord)()

            curveRecords =
        New List(Of WmCurveRecord)()

            Dim doesIntersect As Boolean = False

            For i As Integer = 0 To segments.Count - 1

                For j As Integer = i + 1 To segments.Count - 1

                    If Not OkayToIntersect(
                i,
                j,
                segments) Then

                        Continue For

                    End If

                    Dim lineA As LineSegment2D =
                TryCast(segments(i), LineSegment2D)

                    Dim arcA As ArcSegment2D =
                TryCast(segments(i), ArcSegment2D)

                    Dim lineB As LineSegment2D =
                TryCast(segments(j), LineSegment2D)

                    Dim arcB As ArcSegment2D =
                TryCast(segments(j), ArcSegment2D)

                    ' ----------------------------------------------------
                    ' Line / Line
                    ' ----------------------------------------------------

                    If lineA IsNot Nothing AndAlso
               lineB IsNot Nothing Then

                        If ProcessLineLineIntersection(
                    lineA,
                    i,
                    lineB,
                    j,
                    tolerance,
                    intersections,
                    curveRecords,
                    segments) Then

                            doesIntersect = True

                        End If

                        ' ----------------------------------------------------
                        ' Line / Arc
                        ' ----------------------------------------------------

                    ElseIf lineA IsNot Nothing AndAlso
                   arcB IsNot Nothing Then

                        If ProcessLineArcIntersection(
                    lineA,
                    i,
                    arcB,
                    j,
                    tolerance,
                    intersections,
                    curveRecords,
                    segments) Then

                            doesIntersect = True

                        End If

                        ' ----------------------------------------------------
                        ' Arc / Line
                        ' ----------------------------------------------------

                    ElseIf arcA IsNot Nothing AndAlso
                   lineB IsNot Nothing Then

                        If ProcessLineArcIntersection(
                    lineB,
                    j,
                    arcA,
                    i,
                    tolerance,
                    intersections,
                    curveRecords,
                    segments) Then

                            doesIntersect = True

                        End If

                        ' ----------------------------------------------------
                        ' Arc / Arc
                        ' ----------------------------------------------------

                    ElseIf arcA IsNot Nothing AndAlso
                   arcB IsNot Nothing Then

                        If ProcessArcArcIntersection(
                    arcA,
                    i,
                    arcB,
                    j,
                    tolerance,
                    intersections,
                    curveRecords,
                    segments) Then

                            doesIntersect = True

                        End If

                    End If

                Next

            Next

            FinalizeCurveRecords(
        curveRecords)

            Return doesIntersect

        End Function


        '==========================================================
        ' Build intersection records between two separate chains.
        '
        ' Unlike the single-chain version, segments from chain A
        ' and chain B are always considered eligible for testing.
        '
        ' The two curve-record collections remain separate because
        ' SegmentIndex is only meaningful within its own chain.
        '
        ' WmIntersectionRecord objects are shared between both
        ' curve-record collections.
        '==========================================================
        Friend Function BuildIntersectionRecords(
    segmentsA As IReadOnlyList(Of IPathSegment),
    segmentsB As IReadOnlyList(Of IPathSegment),
    tolerance As Double,
    ByRef intersections As List(Of WmIntersectionRecord),
    ByRef curveRecordsA As List(Of WmCurveRecord),
    ByRef curveRecordsB As List(Of WmCurveRecord)) As Boolean

            intersections =
        New List(Of WmIntersectionRecord)()

            curveRecordsA =
        New List(Of WmCurveRecord)()

            curveRecordsB =
        New List(Of WmCurveRecord)()

            If segmentsA Is Nothing OrElse
       segmentsB Is Nothing Then

                Return False

            End If

            Dim doesIntersect As Boolean = False

            '==========================================================
            ' Every segment in A is tested against every segment in B.
            '
            ' There is intentionally NO OkayToIntersect() call here.
            ' Adjacency suppression applies only to segments belonging
            ' to the same chain.
            '==========================================================

            For segmentIndexA As Integer = 0 To segmentsA.Count - 1

                Dim segmentA As IPathSegment =
            segmentsA(segmentIndexA)

                If segmentA Is Nothing Then
                    Continue For
                End If

                For segmentIndexB As Integer = 0 To segmentsB.Count - 1

                    Dim segmentB As IPathSegment =
                segmentsB(segmentIndexB)

                    If segmentB Is Nothing Then
                        Continue For
                    End If

                    Dim found As Boolean = False

                    '==================================================
                    ' Line / Line
                    '==================================================

                    Dim lineA As LineSegment2D =
                TryCast(segmentA, LineSegment2D)

                    Dim lineB As LineSegment2D =
                TryCast(segmentB, LineSegment2D)

                    If lineA IsNot Nothing AndAlso
               lineB IsNot Nothing Then

                        Dim intersectionPoint As PointD
                        Dim uA As Double
                        Dim uB As Double

                        If IntersectLineLine(
                    lineA,
                    lineB,
                    intersectionPoint,
                    uA,
                    uB) Then

                            Dim intersection As WmIntersectionRecord =
                        FindOrCreateIntersection(
                            intersections,
                            intersectionPoint,
                            tolerance)

                            Dim curveRecordA As WmCurveRecord =
                        FindOrCreateCurveRecord(
                            curveRecordsA,
                            segmentIndexA,
                            segmentsA)

                            Dim curveRecordB As WmCurveRecord =
                        FindOrCreateCurveRecord(
                            curveRecordsB,
                            segmentIndexB,
                            segmentsB)

                            RegisterIntersection(
                        intersection,
                        curveRecordA,
                        curveRecordB,
                        uA,
                        uB)

                            found = True

                        End If

                    Else

                        '==================================================
                        ' Line / Arc
                        '==================================================

                        Dim arcA As ArcSegment2D =
                    TryCast(segmentA, ArcSegment2D)

                        Dim arcB As ArcSegment2D =
                    TryCast(segmentB, ArcSegment2D)

                        If lineA IsNot Nothing AndAlso
                   arcB IsNot Nothing Then

                            Dim points As List(Of PointD)
                            Dim uArc As List(Of Double)
                            Dim uLine As List(Of Double)

                            If IntersectArcLine(
                        arcB,
                        lineA,
                        tolerance,
                        points,
                        uArc,
                        uLine) Then

                                For index As Integer = 0 To points.Count - 1

                                    Dim intersection As WmIntersectionRecord =
                                FindOrCreateIntersection(
                                    intersections,
                                    points(index),
                                    tolerance)

                                    Dim curveRecordA As WmCurveRecord =
                                FindOrCreateCurveRecord(
                                    curveRecordsA,
                                    segmentIndexA,
                                    segmentsA)

                                    Dim curveRecordB As WmCurveRecord =
                                FindOrCreateCurveRecord(
                                    curveRecordsB,
                                    segmentIndexB,
                                    segmentsB)

                                    RegisterIntersection(
                                intersection,
                                curveRecordA,
                                curveRecordB,
                                uLine(index),
                                uArc(index))

                                    found = True

                                Next

                            End If

                        ElseIf arcA IsNot Nothing AndAlso
                       lineB IsNot Nothing Then

                            '==================================================
                            ' Arc / Line
                            '
                            ' IntersectArcLine returns the arc parameter first
                            ' and the line parameter second.
                            '==================================================

                            Dim points As List(Of PointD)
                            Dim uArc As List(Of Double)
                            Dim uLine As List(Of Double)

                            If IntersectArcLine(
                        arcA,
                        lineB,
                        tolerance,
                        points,
                        uArc,
                        uLine) Then

                                For index As Integer = 0 To points.Count - 1

                                    Dim intersection As WmIntersectionRecord =
                                FindOrCreateIntersection(
                                    intersections,
                                    points(index),
                                    tolerance)

                                    Dim curveRecordA As WmCurveRecord =
                                FindOrCreateCurveRecord(
                                    curveRecordsA,
                                    segmentIndexA,
                                    segmentsA)

                                    Dim curveRecordB As WmCurveRecord =
                                FindOrCreateCurveRecord(
                                    curveRecordsB,
                                    segmentIndexB,
                                    segmentsB)

                                    RegisterIntersection(
                                intersection,
                                curveRecordA,
                                curveRecordB,
                                uArc(index),
                                uLine(index))

                                    found = True

                                Next

                            End If

                        ElseIf arcA IsNot Nothing AndAlso
                       arcB IsNot Nothing Then

                            '==================================================
                            ' Arc / Arc
                            '==================================================

                            Dim points As List(Of PointD)
                            Dim uA As List(Of Double)
                            Dim uB As List(Of Double)

                            If IntersectArcArc(
                        arcA,
                        arcB,
                        tolerance,
                        points,
                        uA,
                        uB) Then

                                For index As Integer = 0 To points.Count - 1

                                    Dim intersection As WmIntersectionRecord =
                                FindOrCreateIntersection(
                                    intersections,
                                    points(index),
                                    tolerance)

                                    Dim curveRecordA As WmCurveRecord =
                                FindOrCreateCurveRecord(
                                    curveRecordsA,
                                    segmentIndexA,
                                    segmentsA)

                                    Dim curveRecordB As WmCurveRecord =
                                FindOrCreateCurveRecord(
                                    curveRecordsB,
                                    segmentIndexB,
                                    segmentsB)

                                    RegisterIntersection(
                                intersection,
                                curveRecordA,
                                curveRecordB,
                                uA(index),
                                uB(index))

                                    found = True

                                Next

                            End If

                        End If

                    End If

                    If found Then
                        doesIntersect = True
                    End If

                Next

            Next

            '==========================================================
            ' Add the implicit beginning/end records for every segment
            ' that received an intersection.
            '==========================================================

            FinalizeCurveRecords(curveRecordsA)
            FinalizeCurveRecords(curveRecordsB)

            Return doesIntersect

        End Function

        ' Regression: intersections must not depend on distance from the origin.
        ' At 1,000,000 a Single coordinate has a spacing of 0.0625.
        ' The test geometry is deliberately smaller than that spacing.
        Public Sub TestDoublePrecisionIntersections()

            Const tolerance As Double = 0.000001
            Const radius As Double = 0.02
            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Debug.WriteLine("===== DOUBLE PRECISION INTERSECTION TEST =====")

            Dim check As Action(Of String, Boolean) =
                Sub(description, success)
                    If success Then
                        passed += 1
                    Else
                        failed += 1
                    End If
                    Debug.WriteLine($"{If(success, "PASS", "FAIL")} | {description}")
                End Sub

            For Each origin As Double In New Double() {0.0, 1000000.0}

                Dim label As String = $"Origin={origin:F0} | "
                Dim center As New PointD(origin, origin)
                Dim circle As New ArcSegment2D(center, radius, 0.0, 2.0 * Math.PI, False)

                Dim horizontal As New LineSegment2D(
                    New PointD(origin - 0.04, origin),
                    New PointD(origin + 0.04, origin))

                Dim tangent As New LineSegment2D(
                    New PointD(origin - 0.04, origin + radius),
                    New PointD(origin + 0.04, origin + radius))

                Dim miss As New LineSegment2D(
                    New PointD(origin - 0.04, origin + 0.03),
                    New PointD(origin + 0.04, origin + 0.03))

                Dim points As List(Of PointD) = Nothing
                Dim uA As List(Of Double) = Nothing
                Dim uB As List(Of Double) = Nothing

                Dim found As Boolean =
                    TestIntersectArcLineD(circle, horizontal, tolerance, points, uA, uB)

                check(label & "Circle / line secant returns two points",
                    found AndAlso points.Count = 2 AndAlso uA.Count = 2 AndAlso uB.Count = 2)

                check(label & "Secant positions and parameters",
                    found AndAlso points.Count = 2 AndAlso
                    PointsWithinTolerance(points(0), New PointD(origin + radius, origin), tolerance) AndAlso
                    PointsWithinTolerance(points(1), New PointD(origin - radius, origin), tolerance) AndAlso
                    Math.Abs(uA(0)) <= tolerance AndAlso Math.Abs(uA(1) - 0.5) <= tolerance AndAlso
                    Math.Abs(uB(0) - 0.75) <= tolerance AndAlso Math.Abs(uB(1) - 0.25) <= tolerance)

                found = TestIntersectArcLineD(circle, tangent, tolerance, points, uA, uB)
                check(label & "Circle / line tangent returns one point",
                    found AndAlso points.Count = 1 AndAlso
                    PointsWithinTolerance(points(0), New PointD(origin, origin + radius), tolerance))

                found = TestIntersectArcLineD(circle, miss, tolerance, points, uA, uB)
                check(label & "Separated circle / line rejected", Not found AndAlso points.Count = 0)

                Dim quarter As New ArcSegment2D(center, radius, 0.0, Math.PI / 2.0, False)
                found = TestIntersectArcLineD(quarter, horizontal, tolerance, points, uA, uB)
                check(label & "Partial arc excludes other circle intersection",
                    found AndAlso points.Count = 1 AndAlso
                    PointsWithinTolerance(points(0), quarter.StartPointD, tolerance) AndAlso
                    Math.Abs(uA(0)) <= tolerance)

                Dim other As New ArcSegment2D(
                    New PointD(origin + radius, origin), radius, 0.0, 2.0 * Math.PI, False)
                found = TestIntersectArcArcD(circle, other, tolerance, points, uA, uB)
                Dim halfChord As Double = radius * Math.Sqrt(3.0) / 2.0
                check(label & "Circle / circle secant returns both positions",
                    found AndAlso points.Count = 2 AndAlso
                    PointsWithinTolerance(points(0), New PointD(origin + radius / 2.0, origin + halfChord), tolerance) AndAlso
                    PointsWithinTolerance(points(1), New PointD(origin + radius / 2.0, origin - halfChord), tolerance))

                Dim touching As New ArcSegment2D(
                    New PointD(origin + 2.0 * radius, origin), radius, 0.0, 2.0 * Math.PI, False)
                found = TestIntersectArcArcD(circle, touching, tolerance, points, uA, uB)
                check(label & "Circle / circle external tangent",
                    found AndAlso points.Count = 1 AndAlso
                    PointsWithinTolerance(points(0), New PointD(origin + radius, origin), tolerance))

                Dim separated As New ArcSegment2D(
                    New PointD(origin + 3.0 * radius, origin), radius, 0.0, 2.0 * Math.PI, False)
                found = TestIntersectArcArcD(circle, separated, tolerance, points, uA, uB)
                check(label & "Separated circles rejected", Not found AndAlso points.Count = 0)

                Dim vertical As New LineSegment2D(
                    New PointD(origin, origin - 0.04), New PointD(origin, origin + 0.04))
                Dim intersectionPoint As PointD
                Dim paramA As Double
                Dim paramB As Double
                found = IntersectLineLine(horizontal, vertical, intersectionPoint, paramA, paramB)
                check(label & "Line / line intersection and parameters",
                    found AndAlso PointsWithinTolerance(intersectionPoint, center, tolerance) AndAlso
                    Math.Abs(paramA - 0.5) <= tolerance AndAlso Math.Abs(paramB - 0.5) <= tolerance)

                Dim records As List(Of WmIntersectionRecord) = Nothing
                Dim curvesA As List(Of WmCurveRecord) = Nothing
                Dim curvesB As List(Of WmCurveRecord) = Nothing
                found = BuildIntersectionRecords(
                    New IPathSegment() {circle}, New IPathSegment() {horizontal},
                    tolerance, records, curvesA, curvesB)
                check(label & "Intersection records preserve distinct precise points",
                    found AndAlso records.Count = 2 AndAlso
                    Not PointsWithinTolerance(records(0).PointD, records(1).PointD, tolerance))

            Next

            Debug.WriteLine("------------------------------------")
            Debug.WriteLine($"Passed: {passed}")
            Debug.WriteLine($"Failed: {failed}")
            Debug.WriteLine("====================================")

        End Sub

        Private Sub FinalizeCurveRecords(
    curveRecords As List(Of WmCurveRecord))

            For Each curveRecord As WmCurveRecord In curveRecords

                If curveRecord.Count = 0 Then
                    curveRecord.Update(
                        Nothing,
                        0.0)

                    curveRecord.Update(
                        Nothing,
                        1.0)

                    Continue For
                End If

                Dim firstExt As WmCurveRecordExtData =
                    curveRecord.ExtData(0)

                If Math.Abs(firstExt.UParam) > SmallTolerance Then
                    curveRecord.Update(
                        Nothing,
                        0.0)
                End If

                Dim lastExt As WmCurveRecordExtData =
                    curveRecord.ExtData(
                        curveRecord.Count - 1)

                If (1.0 - Math.Abs(lastExt.UParam)) > SmallTolerance Then
                    curveRecord.Update(
                        Nothing,
                        1.0)
                End If

            Next

        End Sub

    End Module

    '==========================================================
    ' Intersection record
    ' Corresponds to legacy CWmIntRec
    '==========================================================
    Friend Class WmIntersectionRecord

        Public ReadOnly Property PointD As PointD

        Public ReadOnly Property Point As PointF
            Get
                Return PointD.ToPointF()
            End Get
        End Property

        Private ReadOnly _curveRecords As New List(Of WmCurveRecordExtData)

        Public ReadOnly Property Count As Integer
            Get
                Return _curveRecords.Count
            End Get
        End Property

        Public Sub New(point As PointF)
            Me.New(New PointD(point.X, point.Y))
        End Sub

        Public Sub New(point As PointD)
            Me.PointD = point
        End Sub

        Public Function ExtData(index As Integer) As WmCurveRecordExtData
            Return _curveRecords(index)
        End Function

        Public Sub Update(record As WmCurveRecordExtData)
            If record Is Nothing Then Return

            ' Prevent duplicate references to the same
            ' curve-record extension.
            If _curveRecords.Contains(record) Then Return

            _curveRecords.Add(record)
        End Sub

        Public Sub Reduce()
            If _curveRecords.Count <= 2 Then Return

            ' The legacy implementation removes tagged
            ' extension records when more than two references
            ' exist at an intersection.
            For i As Integer = _curveRecords.Count - 1 To 0 Step -1
                If _curveRecords(i).IsTagged Then
                    _curveRecords.RemoveAt(i)
                End If
            Next
        End Sub

        Public Function IsValid() As Boolean

            If _curveRecords.Count = 0 Then
                Return True
            End If

            Return _curveRecords(0) IsNot Nothing AndAlso
                   _curveRecords(_curveRecords.Count - 1) IsNot Nothing

        End Function



    End Class


    '==========================================================
    ' Curve record
    ' Corresponds to legacy CWmCrvRec
    '==========================================================
    Friend Class WmCurveRecord

        Public ReadOnly Property Segment As IPathSegment

        Public ReadOnly Property SegmentIndex As Integer

        Private ReadOnly _extData As New List(Of WmCurveRecordExtData)

        Public ReadOnly Property Count As Integer
            Get
                Return _extData.Count
            End Get
        End Property

        Public Sub New(
    segmentIndex As Integer,
    segment As IPathSegment)

            Me.SegmentIndex = segmentIndex
            Me.Segment = segment

        End Sub

        Public Function ExtData(index As Integer) As WmCurveRecordExtData
            Return _extData(index)
        End Function

        Public Function Update(
    intersection As WmIntersectionRecord,
    uParam As Double) As WmCurveRecordExtData

            For Each existing As WmCurveRecordExtData In _extData

                If Object.ReferenceEquals(
            existing.Intersection,
            intersection) AndAlso
           intersection IsNot Nothing Then

                    Return existing

                End If

                If Math.Abs(
            existing.UParam - uParam) <= 0.000000000001 Then

                    Return existing

                End If

            Next

            Dim newData As New WmCurveRecordExtData(
        Me,
        intersection,
        uParam)

            For i As Integer = 0 To _extData.Count - 1

                If uParam < _extData(i).UParam Then

                    _extData.Insert(
                i,
                newData)

                    Return newData

                End If

            Next

            _extData.Add(newData)

            Return newData

        End Function

        Friend Function AddIntersection(
    intersection As WmIntersectionRecord,
    uParam As Double) As WmCurveRecordExtData

            Return Update(intersection, uParam)

        End Function

    End Class


    '==========================================================
    ' Curve record extension data
    ' Corresponds to legacy CWmCrvRecExtData
    '==========================================================
    Friend Class WmCurveRecordExtData

        Public ReadOnly Property Owner As WmCurveRecord

        Public ReadOnly Property Intersection As WmIntersectionRecord

        Public ReadOnly Property UParam As Double

        Private _subChain As Object
        Private _tagged As Boolean

        Public Sub New(
            owner As WmCurveRecord,
            intersection As WmIntersectionRecord,
            uParam As Double)

            Me.Owner = owner
            Me.Intersection = intersection
            Me.UParam = uParam

        End Sub

        Public ReadOnly Property Point As PointF
            Get
                Return PointD.ToPointF()
            End Get
        End Property

        Public ReadOnly Property PointD As PointD
            Get

                If Intersection IsNot Nothing Then
                    Return Intersection.PointD
                End If

                If Owner Is Nothing OrElse
           Owner.Segment Is Nothing Then

                    Return New PointD(0.0, 0.0)

                End If

                If Math.Abs(UParam) < 0.000001 Then
                    Return Owner.Segment.StartPointD
                End If

                Return Owner.Segment.EndPointD

            End Get
        End Property

        Public Property SubChain As Object
            Get
                Return _subChain
            End Get
            Set(value As Object)
                _subChain = value
            End Set
        End Property

        Public Sub Tag()
            _tagged = True
        End Sub

        Public ReadOnly Property IsTagged As Boolean
            Get
                Return _tagged
            End Get
        End Property

    End Class
End Namespace