
Imports System.Drawing
Imports System.Diagnostics
Imports FabV25_WIN8

Public Class HotSpotManager

    Private _entities As List(Of GeoEntity)

    Private _currentHotSpot As HotSpot

    Public ReadOnly Property CurrentHotSpot As HotSpot
        Get
            Return _currentHotSpot
        End Get
    End Property
    Public Sub New(entities As List(Of GeoEntity))

        _entities = entities
        _currentHotSpot = Nothing

    End Sub


    Public Sub Clear()

        _currentHotSpot = Nothing

    End Sub

    Public Function FindHotSpot(
    worldPoint As PointF,
    toleranceWorld As Single) As HotSpot

        _currentHotSpot = Nothing

        If _entities Is Nothing Then
            Return Nothing
        End If

        Dim bestDistance As Double = Double.MaxValue

        For Each ent As GeoEntity In _entities

            If ent Is Nothing Then
                Continue For
            End If

            '==================================================
            ' Circle
            '==================================================

            If TypeOf ent Is GeoCircle Then

                Dim cadcircle As GeoCircle =
        DirectCast(ent, GeoCircle)

                If cadcircle IsNot Nothing Then

                    '----------------------------------------------
                    ' Center
                    '----------------------------------------------
                    Dim circleDistance As Double =
                        CalculateDistance(
                        worldPoint,
                        New PointD(
                        cadcircle.Center.X,
                        cadcircle.Center.Y))

                    If circleDistance <= toleranceWorld AndAlso
                        circleDistance < bestDistance Then

                        bestDistance = circleDistance

                        _currentHotSpot =
                                New HotSpot(
                                HotSpotType.Center,
                                New PointD(
                                cadcircle.Center.X,
                                cadcircle.Center.Y),
                                ent)
                    End If

                    '----------------------------------------------
                    ' 3 o'clock
                    '----------------------------------------------

                    Dim rightPoint As New PointD(
                            cadcircle.Center.X + cadcircle.Radius,
                            cadcircle.Center.Y)

                    Dim distanceRight As Double =
                        CalculateDistance(
                        worldPoint,
                        rightPoint)

                    If distanceRight <= toleranceWorld AndAlso
                        distanceRight < bestDistance Then

                        bestDistance = distanceRight

                        _currentHotSpot =
                            New HotSpot(
                            HotSpotType.Quadrant,
                            rightPoint,
                            ent)

                    End If


                    '----------------------------------------------
                    ' 9 o'clock
                    '----------------------------------------------
                    Dim leftPoint As New PointD(
                             cadcircle.Center.X - cadcircle.Radius,
                            cadcircle.Center.Y)

                    Dim distanceLeft As Double =
                        CalculateDistance(
                        worldPoint,
                        leftPoint)

                    If distanceLeft <= toleranceWorld AndAlso
                         distanceLeft < bestDistance Then

                        bestDistance = distanceLeft

                        _currentHotSpot =
                                New HotSpot(
                                HotSpotType.Quadrant,
                                leftPoint,
                                ent)

                    End If


                    '----------------------------------------------
                    ' 12 o'clock
                    '----------------------------------------------

                    Dim topPoint As New PointD(
                            cadcircle.Center.X,
                            cadcircle.Center.Y + cadcircle.Radius)

                    Dim distanceTop As Double =
                        CalculateDistance(
                        worldPoint,
                        topPoint)

                    If distanceTop <= toleranceWorld AndAlso
                        distanceTop < bestDistance Then

                        bestDistance = distanceTop

                        _currentHotSpot =
                                New HotSpot(
                                HotSpotType.Quadrant,
                                topPoint,
                                ent)

                    End If


                    '----------------------------------------------
                    ' 6 o'clock
                    '----------------------------------------------

                    Dim bottomPoint As New PointD(
                        cadcircle.Center.X,
                        cadcircle.Center.Y - cadcircle.Radius)

                    Dim distanceBottom As Double =
                        CalculateDistance(
                        worldPoint,
                        bottomPoint)

                    If distanceBottom <= toleranceWorld AndAlso
                         distanceBottom < bestDistance Then

                        bestDistance = distanceBottom

                        _currentHotSpot =
                                New HotSpot(
                                HotSpotType.Quadrant,
                                bottomPoint,
                                ent)

                    End If

                End If

                Continue For

            End If


            '==================================================
            ' Arc
            '==================================================

            If TypeOf ent Is GeoArc Then

                Dim cadarc As GeoArc = DirectCast(ent, GeoArc)

                If cadarc Is Nothing Then
                    Continue For
                End If


                '--------------------------------------------------
                ' Center
                '--------------------------------------------------

                Dim arcDistance As Double =
                    CalculateDistance(
                    worldPoint,
                    New PointD(
                    cadarc.Center.X,
                    cadarc.Center.Y))

                If arcDistance <= toleranceWorld AndAlso
               arcDistance < bestDistance Then

                    bestDistance = arcDistance

                    _currentHotSpot =
                            New HotSpot(
                            HotSpotType.Center,
                            New PointD(
                            cadarc.Center.X,
                            cadarc.Center.Y),
                            ent)

                End If

                '--------------------------------------------------
                ' Start point
                '--------------------------------------------------

                Dim startRadians As Double =
    CDbl(cadarc.StartAngle) *
    Math.PI / 180.0

                Dim startPoint As New PointD(
    cadarc.Center.X +
    Math.Cos(startRadians) * cadarc.Radius,
    cadarc.Center.Y +
    Math.Sin(startRadians) * cadarc.Radius)

                Dim startDistance As Double =
    CalculateDistance(
        worldPoint,
        startPoint)

                If startDistance <= toleranceWorld AndAlso
   startDistance < bestDistance Then

                    bestDistance = startDistance

                    _currentHotSpot =
        New HotSpot(
            HotSpotType.Endpoint,
            startPoint,
            ent)

                End If


                '--------------------------------------------------
                ' End point
                '--------------------------------------------------

                Dim endRadians As Double =
    CDbl(cadarc.EndAngle) *
    Math.PI / 180.0

                Dim endPoint As New PointD(
    cadarc.Center.X +
    Math.Cos(endRadians) * cadarc.Radius,
    cadarc.Center.Y +
    Math.Sin(endRadians) * cadarc.Radius)

                Dim endDistance As Double =
    CalculateDistance(
        worldPoint,
        endPoint)

                If endDistance <= toleranceWorld AndAlso
   endDistance < bestDistance Then

                    bestDistance = endDistance

                    _currentHotSpot =
        New HotSpot(
            HotSpotType.Endpoint,
            endPoint,
            ent)

                End If


                '--------------------------------------------------
                ' Midpoint
                '--------------------------------------------------

                Dim midpointAngle As Double

                If cadarc.IsClockwise Then

                    Dim clockwiseSweep As Double =
                    (CDbl(cadarc.StartAngle) -
                     CDbl(cadarc.EndAngle) +
                     360.0) Mod 360.0

                    midpointAngle =
                    CDbl(cadarc.StartAngle) -
                    clockwiseSweep / 2.0

                Else

                    Dim counterClockwiseSweep As Double =
                    (CDbl(cadarc.EndAngle) -
                     CDbl(cadarc.StartAngle) +
                     360.0) Mod 360.0

                    midpointAngle =
                    CDbl(cadarc.StartAngle) +
                    counterClockwiseSweep / 2.0

                End If


                Dim midpointRadians As Double =
                midpointAngle * Math.PI / 180.0

                Dim arcMidpoint As New PointD(
                    cadarc.Center.X +
                    Math.Cos(midpointRadians) * cadarc.Radius,
                    cadarc.Center.Y +
                    Math.Sin(midpointRadians) * cadarc.Radius)


                Dim arcMidpointDistance As Double =
                    CalculateDistance(
                    worldPoint,
                    arcMidpoint)

                If arcMidpointDistance <= toleranceWorld AndAlso
               arcMidpointDistance < bestDistance Then

                    bestDistance = arcMidpointDistance

                    _currentHotSpot =
                    New HotSpot(
                        HotSpotType.Midpoint,
                        arcMidpoint,
                        ent)

                End If


                Continue For

            End If


            '==================================================
            ' Line
            '==================================================

            If Not TypeOf ent Is GeoLine Then
                Continue For
            End If

            Dim cadline As GeoLine = DirectCast(ent, GeoLine)

            If cadline Is Nothing Then
                Continue For
            End If


            '--------------------------------------------------
            ' Start point
            '--------------------------------------------------

            Dim spotDistance As Double =
    CalculateDistance(
        worldPoint,
        New PointD(
            cadline.StartPoint.X,
            cadline.StartPoint.Y))

            If spotDistance <= toleranceWorld AndAlso
           spotDistance < bestDistance Then

                bestDistance = spotDistance

                _currentHotSpot =
                        New HotSpot(
                            HotSpotType.Endpoint,
                            New PointD(
                                cadline.StartPoint.X,
                                cadline.StartPoint.Y),
                            ent)

            End If


            '--------------------------------------------------
            ' End point
            '--------------------------------------------------

            spotDistance =
    CalculateDistance(
        worldPoint,
        New PointD(
            cadline.EndPoint.X,
            cadline.EndPoint.Y))


            If spotDistance <= toleranceWorld AndAlso
           spotDistance < bestDistance Then

                bestDistance = spotDistance

                _currentHotSpot =
                New HotSpot(
                HotSpotType.Endpoint,
                New PointD(
                cadline.EndPoint.X,
                cadline.EndPoint.Y),
                ent)

            End If


            '--------------------------------------------------
            ' Midpoint
            '--------------------------------------------------

            Dim midpoint As New PointD(
                    (cadline.StartPoint.X +
                    cadline.EndPoint.X) / 2.0R,
                    (cadline.StartPoint.Y +
                    cadline.EndPoint.Y) / 2.0R)


            spotDistance =
    CalculateDistance(
        worldPoint,
        midpoint)

            If spotDistance <= toleranceWorld AndAlso
           spotDistance < bestDistance Then

                bestDistance = spotDistance

                _currentHotSpot =
                New HotSpot(
                    HotSpotType.Midpoint,
                    midpoint,
                    ent)

            End If


            '==================================================
            ' Line-Line intersections
            '==================================================

            For i As Integer = 0 To _entities.Count - 1

                Dim otherEntity As GeoEntity = _entities(i)

                If otherEntity Is Nothing Then
                    Continue For
                End If

                If otherEntity Is ent Then
                    Continue For
                End If

                If Not TypeOf otherEntity Is GeoLine Then
                    Continue For
                End If

                Dim otherLine As GeoLine = TryCast(otherEntity, GeoLine)

                If otherLine Is Nothing Then
                    Continue For
                End If


                Dim intersectionPoint As PointD

                If Not FindLineLineIntersection(
                cadline,
                otherLine,
                intersectionPoint) Then

                    Continue For

                End If


                Dim intersectionDistance As Double =
                        CalculateDistance(
                        worldPoint,
                        intersectionPoint)

                If intersectionDistance <= toleranceWorld AndAlso
               intersectionDistance < bestDistance Then

                    bestDistance = intersectionDistance

                    _currentHotSpot =
                    New HotSpot(
                        HotSpotType.Intersection,
                        intersectionPoint,
                        ent,
                        otherEntity)

                End If

            Next


            '==================================================
            ' Line-Circle intersections
            '==================================================

            For i As Integer = 0 To _entities.Count - 1

                Dim otherEntity As GeoEntity = _entities(i)

                If otherEntity Is Nothing Then
                    Continue For
                End If

                If Not TypeOf otherEntity Is GeoCircle Then
                    Continue For
                End If

                Dim otherCircle As GeoCircle = DirectCast(otherEntity, GeoCircle)

                If otherCircle Is Nothing Then
                    Continue For
                End If


                Dim intersection1 As PointD
                Dim intersection2 As PointD


                Dim intersectionCount As Integer =
                FindLineCircleIntersections(
                    cadline,
                    otherCircle,
                    intersection1,
                    intersection2)


                '--------------------------------------------------
                ' First intersection
                '--------------------------------------------------

                If intersectionCount >= 1 Then

                    Dim intersectionDistance As Double =
                        CalculateDistance(
                        worldPoint,
                        intersection1)

                    If intersectionDistance <= toleranceWorld AndAlso
                   intersectionDistance < bestDistance Then

                        bestDistance = intersectionDistance

                        _currentHotSpot =
                        New HotSpot(
                            HotSpotType.Intersection,
                            intersection1,
                            ent,
                            otherEntity)

                    End If

                End If


                '--------------------------------------------------
                ' Second intersection
                '--------------------------------------------------

                If intersectionCount >= 2 Then

                    Dim intersectionDistance As Double =
                        CalculateDistance(
                        worldPoint,
                        intersection2)

                    If intersectionDistance <= toleranceWorld AndAlso
                   intersectionDistance < bestDistance Then

                        bestDistance = intersectionDistance

                        _currentHotSpot =
                        New HotSpot(
                            HotSpotType.Intersection,
                            intersection2,
                            ent,
                            otherEntity)

                    End If

                End If

            Next

        Next


        Return _currentHotSpot

    End Function

    Private Shared Function FindLineCircleIntersections(
    line As GeoLine,
    circle As GeoCircle,
    ByRef intersection1 As PointD,
    ByRef intersection2 As PointD) As Integer

        intersection1 = New PointD(0.0R, 0.0R)
        intersection2 = New PointD(0.0R, 0.0R)

        Dim dx As Double =
        CDbl(line.EndPoint.X) -
        CDbl(line.StartPoint.X)

        Dim dy As Double =
        CDbl(line.EndPoint.Y) -
        CDbl(line.StartPoint.Y)

        Dim fx As Double =
        CDbl(line.StartPoint.X) -
        CDbl(circle.Center.X)

        Dim fy As Double =
        CDbl(line.StartPoint.Y) -
        CDbl(circle.Center.Y)


        Dim a As Double =
        dx * dx +
        dy * dy

        If Math.Abs(a) < 0.0000001 Then
            Return 0
        End If


        Dim b As Double =
        2.0 * (fx * dx + fy * dy)

        Dim c As Double =
        fx * fx +
        fy * fy -
        CDbl(circle.Radius) *
        CDbl(circle.Radius)


        Dim discriminant As Double =
        b * b -
        4.0 * a * c


        If discriminant < 0.0 Then
            Return 0
        End If


        If Math.Abs(discriminant) < 0.0000001 Then

            Dim t As Double =
            -b / (2.0 * a)

            If t < 0.0 OrElse t > 1.0 Then
                Return 0
            End If

            intersection1 =
                 New PointD(
                 CDbl(line.StartPoint.X) + t * dx,
                 CDbl(line.StartPoint.Y) + t * dy)

            Return 1

        End If


        Dim sqrtDiscriminant As Double =
        Math.Sqrt(discriminant)


        Dim t1 As Double =
        (-b - sqrtDiscriminant) /
        (2.0 * a)

        Dim t2 As Double =
        (-b + sqrtDiscriminant) /
        (2.0 * a)


        Dim count As Integer = 0


        If t1 >= 0.0 AndAlso t1 <= 1.0 Then
            intersection1 =
                New PointD(
                CDbl(line.StartPoint.X) + t1 * dx,
                CDbl(line.StartPoint.Y) + t1 * dy)

            count += 1

        End If


        If t2 >= 0.0 AndAlso t2 <= 1.0 Then

            Dim point2 As New PointD(
                CDbl(line.StartPoint.X) + t2 * dx,
                CDbl(line.StartPoint.Y) + t2 * dy)


            If count = 0 Then

                intersection1 = point2

            Else

                intersection2 = point2

            End If

            count += 1

        End If


        Return count

    End Function

    Private Function CalculateDistance(
    p1 As PointF,
    p2 As PointD) As Double

        Dim dx As Double = CDbl(p1.X) - p2.X
        Dim dy As Double = CDbl(p1.Y) - p2.Y

        Return Math.Sqrt(
        dx * dx +
        dy * dy)

    End Function
    Private Function FindLineLineIntersection(
    line1 As GeoLine,
    line2 As GeoLine,
    ByRef intersection As PointD) As Boolean

        Dim x1 As Double = line1.StartPoint.X
        Dim y1 As Double = line1.StartPoint.Y

        Dim x2 As Double = line1.EndPoint.X
        Dim y2 As Double = line1.EndPoint.Y

        Dim x3 As Double = line2.StartPoint.X
        Dim y3 As Double = line2.StartPoint.Y

        Dim x4 As Double = line2.EndPoint.X
        Dim y4 As Double = line2.EndPoint.Y

        '--------------------------------------------
        ' Calculate local direction vectors.
        '--------------------------------------------

        Dim rx As Double = x2 - x1
        Dim ry As Double = y2 - y1

        Dim sx As Double = x4 - x3
        Dim sy As Double = y4 - y3

        Dim denominator As Double =
        rx * sy - ry * sx

        ' Parallel or coincident lines.
        If Math.Abs(denominator) < 0.0000001R Then

            intersection = New PointD(0.0R, 0.0R)

            Return False

        End If

        '--------------------------------------------
        ' Calculate intersection relative to
        ' the first line's starting point.
        '--------------------------------------------

        Dim qpx As Double = x3 - x1
        Dim qpy As Double = y3 - y1

        Dim t As Double =
        (qpx * sy - qpy * sx) / denominator

        '--------------------------------------------
        ' Translate intersection to world coordinates.
        '--------------------------------------------

        Dim ix As Double = x1 + t * rx
        Dim iy As Double = y1 + t * ry

        '--------------------------------------------
        ' Make sure the intersection is actually
        ' inside both finite line segments.
        '--------------------------------------------

        Dim tolerance As Double = 0.000001R

        If ix < Math.Min(x1, x2) - tolerance OrElse
       ix > Math.Max(x1, x2) + tolerance OrElse
       iy < Math.Min(y1, y2) - tolerance OrElse
       iy > Math.Max(y1, y2) + tolerance Then

            intersection = New PointD(0.0R, 0.0R)

            Return False

        End If

        If ix < Math.Min(x3, x4) - tolerance OrElse
       ix > Math.Max(x3, x4) + tolerance OrElse
       iy < Math.Min(y3, y4) - tolerance OrElse
       iy > Math.Max(y3, y4) + tolerance Then

            intersection = New PointD(0.0R, 0.0R)

            Return False

        End If

        intersection = New PointD(ix, iy)

        Return True

    End Function
#If DEBUG Then

    Public Shared Sub DebugTestLineHotSpots()

        Debug.WriteLine(
    "===== HOTSPOT REGRESSION TEST =====")

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of String, Boolean) =
            Sub(description, testPassed)

                If testPassed Then
                    passed += 1
                Else
                    failed += 1
                End If

                Debug.WriteLine(
                    $"{If(testPassed, "PASS", "FAIL")} | " &
                    description)

            End Sub



        Dim testLine As New GeoLine()

        testLine.StartPoint =
    ToGeoPoint(New PointF(0.0F, 0.0F))

        testLine.EndPoint =
    ToGeoPoint(New PointF(100.0F, 0.0F))

        Dim testEntities As New List(Of GeoEntity)
        testEntities.Add(testLine)

        Dim testManager As New HotSpotManager(testEntities)

        Dim tolerance As Single = 1.0F
        '--------------------------------------------------
        ' Test start endpoint
        '--------------------------------------------------

        Dim result As HotSpot =
    testManager.FindHotSpot(
        New PointF(0.25F, 0.0F),
        tolerance)

        check(
    "Start endpoint detected",
    result IsNot Nothing)

        check(
    "Start endpoint HotSpotType correct",
    result IsNot Nothing AndAlso
    result.Type = HotSpotType.Endpoint)

        check(
    "Start endpoint coordinates preserved",
    result IsNot Nothing AndAlso
    result.WorldPointD.X = testLine.StartPoint.X AndAlso
    result.WorldPointD.Y = testLine.StartPoint.Y)

        '--------------------------------------------------
        ' Test end endpoint
        '--------------------------------------------------

        result =
    testManager.FindHotSpot(
        New PointF(99.75F, 0.0F),
        tolerance)

        check(
    "End endpoint detected",
    result IsNot Nothing)

        check(
    "End endpoint coordinates within tolerance",
    result IsNot Nothing AndAlso
    Math.Abs(result.WorldPointD.X -
             testLine.EndPoint.X) < 0.001F AndAlso
    Math.Abs(result.WorldPointD.Y -
             testLine.EndPoint.Y) < 0.001F)

        check(
    "End endpoint HotSpotType correct",
    result IsNot Nothing AndAlso
    result.Type = HotSpotType.Endpoint)

        check(
    "End endpoint coordinates preserved",
    result IsNot Nothing AndAlso
    result.WorldPointD.X = testLine.EndPoint.X AndAlso
    result.WorldPointD.Y = testLine.EndPoint.Y)


        '--------------------------------------------------
        ' Test midpoint
        '--------------------------------------------------

        result =
    testManager.FindHotSpot(
        New PointF(50.25F, 0.0F),
        tolerance)

        check(
    "Midpoint detected",
    result IsNot Nothing)

        check(
    "Midpoint HotSpotType correct",
    result IsNot Nothing AndAlso
    result.Type = HotSpotType.Midpoint)

        check(
    "Midpoint coordinates preserved",
    result IsNot Nothing AndAlso
    result.WorldPointD.X = 50.0R AndAlso
    result.WorldPointD.Y = 0.0R)

        '--------------------------------------------------
        ' Test closest candidate
        '--------------------------------------------------

        result =
    testManager.FindHotSpot(
            New PointF(24.0F, 0.0F),
            30.0F)

        check(
    "Closest candidate detected",
    result IsNot Nothing)

        check(
    "Closest candidate HotSpotType correct",
    result IsNot Nothing AndAlso
    result.Type = HotSpotType.Endpoint)

        check(
    "Closest candidate coordinates correct",
    result IsNot Nothing AndAlso
    result.WorldPointD.X = testLine.StartPoint.X AndAlso
    result.WorldPointD.Y = testLine.StartPoint.Y)


        '--------------------------------------------------
        ' Test CurrentHotSpot
        '--------------------------------------------------

        check(
    "CurrentHotSpot updated correctly",
    result IsNot Nothing AndAlso
    testManager.CurrentHotSpot Is result)

        '--------------------------------------------------
        ' Circle center
        '--------------------------------------------------

        Dim testCircle As New GeoCircle()
        testCircle.Center = ToGeoPoint(New PointF(25.0F, 25.0F))
        testCircle.Radius = 10.0F

        Dim circleEntities As New List(Of GeoEntity)
        circleEntities.Add(testCircle)

        Dim circleManager As New HotSpotManager(circleEntities)

        Dim circleResult As HotSpot =
    circleManager.FindHotSpot(
        New PointF(25.5F, 25.0F),
        tolerance)

        check(
    "Circle center detected",
    circleResult IsNot Nothing)

        check(
    "Circle center HotSpotType correct",
    circleResult IsNot Nothing AndAlso
    circleResult.Type = HotSpotType.Center)

        check(
    "Circle center coordinates within tolerance",
    circleResult IsNot Nothing AndAlso
    Math.Abs(circleResult.WorldPointD.X -
             testCircle.Center.X) < 0.001F AndAlso
    Math.Abs(circleResult.WorldPointD.Y -
             testCircle.Center.Y) < 0.001F)

        '--------------------------------------------------
        ' Arc endpoints and center
        '--------------------------------------------------

        Dim testArc As New GeoArc()
        testArc.Center = ToGeoPoint(New PointF(50.0F, 50.0F))
        testArc.Radius = 20.0F
        testArc.StartAngle = 0.0F
        testArc.EndAngle = 90.0F
        testArc.IsClockwise = False

        Dim arcEntities As New List(Of GeoEntity)
        arcEntities.Add(testArc)

        Dim arcManager As New HotSpotManager(arcEntities)

        '--------------------------------------------------
        ' Arc start endpoint
        '--------------------------------------------------

        Dim arcStartResult As HotSpot =
    arcManager.FindHotSpot(
        New PointF(70.5F, 50.0F),
        tolerance)

        check(
    "Arc start endpoint detected",
    arcStartResult IsNot Nothing)

        check(
    "Arc start endpoint HotSpotType correct",
    arcStartResult IsNot Nothing AndAlso
    arcStartResult.Type = HotSpotType.Endpoint)

        check(
    "Arc start endpoint coordinates within tolerance",
    arcStartResult IsNot Nothing AndAlso
    Math.Abs(arcStartResult.WorldPointD.X - 70.0F) < 0.001F AndAlso
    Math.Abs(arcStartResult.WorldPointD.Y - 50.0F) < 0.001F)

        '--------------------------------------------------
        ' Arc end endpoint
        '--------------------------------------------------

        Dim arcEndResult As HotSpot =
    arcManager.FindHotSpot(
        New PointF(50.5F, 70.0F),
        tolerance)

        check(
    "Arc end endpoint detected",
    arcEndResult IsNot Nothing)

        check(
    "Arc end endpoint HotSpotType correct",
    arcEndResult IsNot Nothing AndAlso
    arcEndResult.Type = HotSpotType.Endpoint)

        check(
    "Arc end endpoint coordinates within tolerance",
    arcEndResult IsNot Nothing AndAlso
    Math.Abs(arcEndResult.WorldPointD.X - 50.0F) < 0.001F AndAlso
    Math.Abs(arcEndResult.WorldPointD.Y - 70.0F) < 0.001F)

        '--------------------------------------------------
        ' Arc center
        '--------------------------------------------------

        Dim arcResult As HotSpot =
    arcManager.FindHotSpot(
        New PointF(50.5F, 50.0F),
        tolerance)

        check(
    "Arc center detected",
    arcResult IsNot Nothing)

        check(
    "Arc center HotSpotType correct",
    arcResult IsNot Nothing AndAlso
    arcResult.Type = HotSpotType.Center)

        check(
    "Arc center coordinates within tolerance",
    arcResult IsNot Nothing AndAlso
    Math.Abs(arcResult.WorldPointD.X -
             testArc.Center.X) < 0.001F AndAlso
    Math.Abs(arcResult.WorldPointD.Y -
             testArc.Center.Y) < 0.001F)


        '--------------------------------------------------
        ' Clockwise arc midpoint
        '--------------------------------------------------

        Dim clockwiseArc As New GeoArc()
        clockwiseArc.Center = ToGeoPoint(New PointF(50.0F, 50.0F))
        clockwiseArc.Radius = 20.0F
        clockwiseArc.StartAngle = 90.0F
        clockwiseArc.EndAngle = 0.0F
        clockwiseArc.IsClockwise = True

        Dim clockwiseEntities As New List(Of GeoEntity)
        clockwiseEntities.Add(clockwiseArc)

        Dim clockwiseManager As New HotSpotManager(clockwiseEntities)

        Dim clockwiseResult As HotSpot =
    clockwiseManager.FindHotSpot(
        New PointF(64.5F, 64.142F),
        tolerance)

        check(
    "Clockwise arc midpoint detected",
    clockwiseResult IsNot Nothing)

        check(
    "Clockwise arc midpoint HotSpotType correct",
    clockwiseResult IsNot Nothing AndAlso
    clockwiseResult.Type = HotSpotType.Midpoint)

        check(
    "Clockwise arc midpoint coordinates within tolerance",
    clockwiseResult IsNot Nothing AndAlso
    Math.Abs(clockwiseResult.WorldPointD.X - 64.142F) < 0.01F AndAlso
    Math.Abs(clockwiseResult.WorldPointD.Y - 64.142F) < 0.01F)


        '--------------------------------------------------
        ' CW arc crossing zero
        '--------------------------------------------------

        Dim cwWrapArc As New GeoArc()
        cwWrapArc.Center = ToGeoPoint(New PointF(50.0F, 50.0F))
        cwWrapArc.Radius = 20.0F
        cwWrapArc.StartAngle = 10.0F
        cwWrapArc.EndAngle = 350.0F
        cwWrapArc.IsClockwise = True

        Dim cwWrapEntities As New List(Of GeoEntity)
        cwWrapEntities.Add(cwWrapArc)

        Dim cwWrapManager As New HotSpotManager(cwWrapEntities)

        Dim cwWrapResult As HotSpot =
    cwWrapManager.FindHotSpot(
        New PointF(70.5F, 50.0F),
        tolerance)

        check(
    "CW wrap midpoint detected",
    cwWrapResult IsNot Nothing)

        check(
    "CW wrap midpoint HotSpotType correct",
    cwWrapResult IsNot Nothing AndAlso
    cwWrapResult.Type = HotSpotType.Midpoint)

        check(
    "CW wrap midpoint coordinates within tolerance",
    cwWrapResult IsNot Nothing AndAlso
    Math.Abs(cwWrapResult.WorldPointD.X - 70.0F) < 0.01F AndAlso
    Math.Abs(cwWrapResult.WorldPointD.Y - 50.0F) < 0.01F)

        '--------------------------------------------------
        ' CCW wrap midpoint test
        ' Start = 350°, End = 10°
        ' Midpoint should be 0°
        '--------------------------------------------------

        Dim ccwWrapArc As New GeoArc()
        ccwWrapArc.Center = ToGeoPoint(New PointF(50.0F, 50.0F))
        ccwWrapArc.Radius = 20.0F
        ccwWrapArc.StartAngle = 350.0F
        ccwWrapArc.EndAngle = 10.0F
        ccwWrapArc.IsClockwise = False

        Dim ccwWrapEntities As New List(Of GeoEntity)
        ccwWrapEntities.Add(ccwWrapArc)

        Dim ccwWrapManager As New HotSpotManager(ccwWrapEntities)

        Dim ccwWrapResult As HotSpot =
    ccwWrapManager.FindHotSpot(
        New PointF(70.5F, 50.0F),
        tolerance)

        check(
    "CCW wrap midpoint detected",
    ccwWrapResult IsNot Nothing)

        check(
    "CCW wrap midpoint HotSpotType correct",
    ccwWrapResult IsNot Nothing AndAlso
    ccwWrapResult.Type = HotSpotType.Midpoint)

        check(
    "CCW wrap midpoint coordinates within tolerance",
    ccwWrapResult IsNot Nothing AndAlso
    Math.Abs(ccwWrapResult.WorldPointD.X - 70.0F) < 0.01F AndAlso
    Math.Abs(ccwWrapResult.WorldPointD.Y - 50.0F) < 0.01F)


        '--------------------------------------------------
        ' Line-Line intersection test
        '
        ' Line 1: (0,0) -> (100,100)
        ' Line 2: (0,100) -> (100,0)
        '
        ' Expected intersection: (50,50)
        '--------------------------------------------------

        Dim intersectionLine1 As New GeoLine()

        intersectionLine1.StartPoint =
    ToGeoPoint(New PointF(0.0F, 0.0F))

        intersectionLine1.EndPoint =
    ToGeoPoint(New PointF(80.0F, 100.0F))


        Dim intersectionLine2 As New GeoLine()

        intersectionLine2.StartPoint =
    ToGeoPoint(New PointF(0.0F, 100.0F))

        intersectionLine2.EndPoint =
    ToGeoPoint(New PointF(100.0F, 0.0F))

        Dim intersectionEntities As New List(Of GeoEntity)

        intersectionEntities.Add(intersectionLine1)
        intersectionEntities.Add(intersectionLine2)


        Dim intersectionManager As New HotSpotManager(
    intersectionEntities)
        '
        ' This confirms the test geometry is valid.
        ' Intersection detection itself has not yet
        ' been added.

        Dim intersectionResult As HotSpot =
    intersectionManager.FindHotSpot(
        New PointF(44.5F, 55.5F),
        tolerance)

        check(
    "Line-line intersection detected",
    intersectionResult IsNot Nothing)

        check(
    "Line-line intersection HotSpotType correct",
    intersectionResult IsNot Nothing AndAlso
    intersectionResult.Type = HotSpotType.Intersection)

        check(
    "Line-line intersection coordinates correct",
    intersectionResult IsNot Nothing AndAlso
    Math.Abs(intersectionResult.WorldPointD.X -
             (400.0R / 9.0R)) < 0.0000000001R AndAlso
    Math.Abs(intersectionResult.WorldPointD.Y -
             (500.0R / 9.0R)) < 0.0000000001R)

        '--------------------------------------------------
        ' Parallel line test
        '
        ' These lines never intersect.
        ' Expected result: Nothing
        '--------------------------------------------------

        Dim parallelLine1 As New GeoLine()

        parallelLine1.StartPoint =
    ToGeoPoint(New PointF(0.0F, 0.0F))

        parallelLine1.EndPoint =
    ToGeoPoint(New PointF(100.0F, 0.0F))


        Dim parallelLine2 As New GeoLine()

        parallelLine2.StartPoint =
    ToGeoPoint(New PointF(0.0F, 20.0F))

        parallelLine2.EndPoint =
    ToGeoPoint(New PointF(100.0F, 20.0F))


        Dim parallelEntities As New List(Of GeoEntity)

        parallelEntities.Add(parallelLine1)
        parallelEntities.Add(parallelLine2)


        Dim parallelManager As New HotSpotManager(
    parallelEntities)


        Dim parallelResult As HotSpot =
    parallelManager.FindHotSpot(
        New PointF(50.0F, 10.0F),
        tolerance)

        check(
    "Parallel lines correctly return no HotSpot",
    parallelResult Is Nothing)        '--------------------------------------------------
        ' Intersection outside finite segments
        '
        ' The infinite lines intersect, but the actual
        ' line segments do not.
        '
        ' Expected result: Nothing
        '--------------------------------------------------

        Dim outsideLine1 As New GeoLine()

        outsideLine1.StartPoint =
    ToGeoPoint(New PointF(0.0F, 0.0F))

        outsideLine1.EndPoint =
    ToGeoPoint(New PointF(10.0F, 10.0F))

        Dim outsideLine2 As New GeoLine()

        outsideLine2.StartPoint =
    ToGeoPoint(New PointF(20.0F, 10.0F))

        outsideLine2.EndPoint =
    ToGeoPoint(New PointF(25.0F, 5.0F))

        Dim outsideEntities As New List(Of GeoEntity)

        outsideEntities.Add(outsideLine1)
        outsideEntities.Add(outsideLine2)


        Dim outsideManager As New HotSpotManager(
    outsideEntities)


        Dim outsideResult As HotSpot =
    outsideManager.FindHotSpot(
        New PointF(15.0F, 15.0F),
        tolerance)


        check(
    "Outside finite line segments return no HotSpot",
    outsideResult Is Nothing)

        '--------------------------------------------------
        ' Line-Circle intersection test
        '
        ' Line:   (0,50) -> (100,50)
        ' Circle: Center (50,50), Radius 20
        '
        ' Expected intersections:
        '   (30,50)
        '   (70,50)
        '--------------------------------------------------

        Dim lineCircleLine As New GeoLine()

        lineCircleLine.StartPoint =
    ToGeoPoint(New PointF(0.0F, 50.0F))

        lineCircleLine.EndPoint =
    ToGeoPoint(New PointF(100.0F, 50.0F))


        Dim lineCircleCircle As New GeoCircle()

        lineCircleCircle.Center =
    ToGeoPoint(New PointF(50.0F, 50.0F))

        lineCircleCircle.Radius = 20.0F


        Dim lineCircleIntersection1 As PointD
        Dim lineCircleIntersection2 As PointD


        Dim lineCircleCount As Integer =
    FindLineCircleIntersections(
        lineCircleLine,
        lineCircleCircle,
        lineCircleIntersection1,
        lineCircleIntersection2)

        check(
    "Line-circle intersection count correct",
    lineCircleCount = 2)

        check(
    "First line-circle intersection coordinates correct",
    lineCircleCount = 2 AndAlso
    (Math.Abs(lineCircleIntersection1.X - 30.0F) < 0.01F OrElse
     Math.Abs(lineCircleIntersection1.X - 70.0F) < 0.01F) AndAlso
    Math.Abs(lineCircleIntersection1.Y - 50.0F) < 0.01F)

        check(
    "Second line-circle intersection coordinates correct",
    lineCircleCount = 2 AndAlso
    (Math.Abs(lineCircleIntersection2.X - 30.0F) < 0.01F OrElse
     Math.Abs(lineCircleIntersection2.X - 70.0F) < 0.01F) AndAlso
    Math.Abs(lineCircleIntersection2.Y - 50.0F) < 0.01F)

        check(
    "Line-circle intersection points are distinct",
    lineCircleCount = 2 AndAlso
    Math.Abs(lineCircleIntersection1.X -
             lineCircleIntersection2.X) > 0.01F)


        '--------------------------------------------------
        ' Clear current HotSpot
        '--------------------------------------------------

        testManager.Clear()

        check(
    "Clear correctly resets CurrentHotSpot",
    testManager.CurrentHotSpot Is Nothing)


        '--------------------------------------------------
        ' Double-precision line endpoints and midpoint
        '--------------------------------------------------

        Dim precisionLine As New GeoLine()

        precisionLine.StartPoint =
    ToGeoPoint(New PointD(
        1.123456789R,
        2.987654321R))

        precisionLine.EndPoint =
    ToGeoPoint(New PointD(
        9.876543219R,
        8.123456789R))

        Dim precisionLineEntities As New List(Of GeoEntity)

        precisionLineEntities.Add(precisionLine)

        Dim precisionLineManager As New HotSpotManager(
    precisionLineEntities)

        '--------------------------------------------------
        ' Double-precision start endpoint
        '--------------------------------------------------

        Dim precisionStartResult As HotSpot =
    precisionLineManager.FindHotSpot(
        New PointF(1.2F, 3.0F),
        tolerance)

        check(
    "Double-precision line start detected",
    precisionStartResult IsNot Nothing)

        check(
    "Double-precision line start type correct",
    precisionStartResult IsNot Nothing AndAlso
    precisionStartResult.Type = HotSpotType.Endpoint)

        check(
    "Double-precision line start X preserved",
    precisionStartResult IsNot Nothing AndAlso
    precisionStartResult.WorldPointD.X = 1.123456789R)

        check(
    "Double-precision line start Y preserved",
    precisionStartResult IsNot Nothing AndAlso
    precisionStartResult.WorldPointD.Y = 2.987654321R)

        '--------------------------------------------------
        ' Double-precision end endpoint
        '--------------------------------------------------

        Dim precisionEndResult As HotSpot =
    precisionLineManager.FindHotSpot(
        New PointF(9.9F, 8.1F),
        tolerance)

        check(
    "Double-precision line end detected",
    precisionEndResult IsNot Nothing)

        check(
    "Double-precision line end type correct",
    precisionEndResult IsNot Nothing AndAlso
    precisionEndResult.Type = HotSpotType.Endpoint)

        check(
    "Double-precision line end X preserved",
    precisionEndResult IsNot Nothing AndAlso
    precisionEndResult.WorldPointD.X = 9.876543219R)

        check(
    "Double-precision line end Y preserved",
    precisionEndResult IsNot Nothing AndAlso
    precisionEndResult.WorldPointD.Y = 8.123456789R)

        '--------------------------------------------------
        ' Double-precision midpoint
        '--------------------------------------------------

        Dim precisionMidpointResult As HotSpot =
    precisionLineManager.FindHotSpot(
        New PointF(5.5F, 5.6F),
        tolerance)

        check(
    "Double-precision line midpoint detected",
    precisionMidpointResult IsNot Nothing)

        check(
    "Double-precision line midpoint type correct",
    precisionMidpointResult IsNot Nothing AndAlso
    precisionMidpointResult.Type = HotSpotType.Midpoint)

        check(
    "Double-precision line midpoint X correct",
    precisionMidpointResult IsNot Nothing AndAlso
    Math.Abs(precisionMidpointResult.WorldPointD.X -
             5.500000004R) < 0.000000000001R)

        check(
    "Double-precision line midpoint Y correct",
    precisionMidpointResult IsNot Nothing AndAlso
    Math.Abs(precisionMidpointResult.WorldPointD.Y -
             5.555555555R) < 0.000000000001R)

        '--------------------------------------------------
        ' Double-precision circle center and quadrants
        '--------------------------------------------------

        Dim precisionCircle As New GeoCircle()

        precisionCircle.Center =
    ToGeoPoint(New PointD(
        12.123456789R,
        15.987654321R))

        precisionCircle.Radius = 4.123456789R

        Dim precisionCircleEntities As New List(Of GeoEntity)

        precisionCircleEntities.Add(precisionCircle)

        Dim precisionCircleManager As New HotSpotManager(
    precisionCircleEntities)

        '--------------------------------------------------
        ' Double-precision circle center
        '--------------------------------------------------

        Dim precisionCircleCenterResult As HotSpot =
    precisionCircleManager.FindHotSpot(
        New PointF(12.2F, 16.0F),
        tolerance)

        check(
    "Double-precision circle center detected",
    precisionCircleCenterResult IsNot Nothing)

        check(
    "Double-precision circle center type correct",
    precisionCircleCenterResult IsNot Nothing AndAlso
    precisionCircleCenterResult.Type = HotSpotType.Center)

        check(
    "Double-precision circle center X preserved",
    precisionCircleCenterResult IsNot Nothing AndAlso
    precisionCircleCenterResult.WorldPointD.X =
        12.123456789R)

        check(
    "Double-precision circle center Y preserved",
    precisionCircleCenterResult IsNot Nothing AndAlso
    precisionCircleCenterResult.WorldPointD.Y =
        15.987654321R)

        '--------------------------------------------------
        ' Double-precision circle quadrants
        '--------------------------------------------------

        Dim precisionQuadrantAngles As Integer() = {
    0, 90, 180, 270
}

        Dim precisionQuadrantExpected As PointD() = {
    New PointD(16.246913578R, 15.987654321R),
    New PointD(12.123456789R, 20.11111111R),
    New PointD(8.0R, 15.987654321R),
    New PointD(12.123456789R, 11.864197532R)
}

        For quadrantIndex As Integer =
    0 To precisionQuadrantExpected.Length - 1

            Dim expected As PointD =
        precisionQuadrantExpected(quadrantIndex)

            Dim quadrantAngle As Integer =
        precisionQuadrantAngles(quadrantIndex)

            Dim precisionQuadrantResult As HotSpot =
        precisionCircleManager.FindHotSpot(
            New PointF(
                CSng(expected.X),
                CSng(expected.Y)),
            tolerance)

            check(
        $"Double-precision circle quadrant {quadrantAngle} detected",
        precisionQuadrantResult IsNot Nothing)

            check(
        $"Double-precision circle quadrant {quadrantAngle} type correct",
        precisionQuadrantResult IsNot Nothing AndAlso
        precisionQuadrantResult.Type = HotSpotType.Quadrant)

            check(
        $"Double-precision circle quadrant {quadrantAngle} X correct",
        precisionQuadrantResult IsNot Nothing AndAlso
        Math.Abs(precisionQuadrantResult.WorldPointD.X -
                 expected.X) < 0.000000000001R)

            check(
        $"Double-precision circle quadrant {quadrantAngle} Y correct",
        precisionQuadrantResult IsNot Nothing AndAlso
        Math.Abs(precisionQuadrantResult.WorldPointD.Y -
                 expected.Y) < 0.000000000001R)

        Next


        '--------------------------------------------------
        ' Double-precision arc HotSpots
        '--------------------------------------------------

        For Each precisionArcClockwise As Boolean In
    New Boolean() {False, True}

            Dim precisionArc As New GeoArc()

            precisionArc.Center =
        ToGeoPoint(New PointD(
            25.123456789R,
            30.987654321R))

            precisionArc.Radius = 6.123456789R
            precisionArc.IsClockwise = precisionArcClockwise

            precisionArc.StartAngle =
        If(precisionArcClockwise, 90.0R, 0.0R)

            precisionArc.EndAngle =
        If(precisionArcClockwise, 0.0R, 90.0R)

            Dim precisionArcEntities As New List(Of GeoEntity)

            precisionArcEntities.Add(precisionArc)

            Dim precisionArcManager As New HotSpotManager(
        precisionArcEntities)

            Dim directionDescription As String =
        If(precisionArcClockwise, "CW", "CCW")

            Dim precisionArcRight As New PointD(
        31.246913578R,
        30.987654321R)

            Dim precisionArcTop As New PointD(
        25.123456789R,
        37.11111111R)

            Dim precisionArcMidOffset As Double =
        6.123456789R / Math.Sqrt(2.0R)

            Dim precisionArcExpected As PointD() = {
        New PointD(25.123456789R, 30.987654321R),
        If(precisionArcClockwise,
           precisionArcTop, precisionArcRight),
        If(precisionArcClockwise,
           precisionArcRight, precisionArcTop),
        New PointD(
            25.123456789R + precisionArcMidOffset,
            30.987654321R + precisionArcMidOffset)
    }

            Dim precisionArcExpectedTypes As HotSpotType() = {
        HotSpotType.Center,
        HotSpotType.Endpoint,
        HotSpotType.Endpoint,
        HotSpotType.Midpoint
    }

            Dim precisionArcDescriptions As String() = {
        "Center",
        "Start endpoint",
        "End endpoint",
        "Midpoint"
    }

            For precisionArcIndex As Integer =
        0 To precisionArcExpected.Length - 1

                Dim expected As PointD =
            precisionArcExpected(precisionArcIndex)

                Dim description As String =
            $"Double-precision {directionDescription} arc " &
            precisionArcDescriptions(precisionArcIndex)

                Dim precisionArcResult As HotSpot =
            precisionArcManager.FindHotSpot(
                New PointF(
                    CSng(expected.X),
                    CSng(expected.Y)),
                tolerance)

                check(
            $"{description} detected",
            precisionArcResult IsNot Nothing)

                check(
            $"{description} type correct",
            precisionArcResult IsNot Nothing AndAlso
            precisionArcResult.Type =
                precisionArcExpectedTypes(precisionArcIndex))

                check(
            $"{description} X correct",
            precisionArcResult IsNot Nothing AndAlso
            Math.Abs(precisionArcResult.WorldPointD.X -
                     expected.X) < 0.000000000001R)

                check(
            $"{description} Y correct",
            precisionArcResult IsNot Nothing AndAlso
            Math.Abs(precisionArcResult.WorldPointD.Y -
                     expected.Y) < 0.000000000001R)

            Next

        Next

        '--------------------------------------------------
        ' Double-precision Line-Line intersection
        '--------------------------------------------------

        Dim precisionIntersectionLine1 As New GeoLine()

        precisionIntersectionLine1.StartPoint =
    ToGeoPoint(New PointD(
        1.123456789R,
        2.987654321R))

        precisionIntersectionLine1.EndPoint =
    ToGeoPoint(New PointD(
        11.123456789R,
        2.987654321R))

        Dim precisionIntersectionLine2 As New GeoLine()

        precisionIntersectionLine2.StartPoint =
    ToGeoPoint(New PointD(
        4.234567891R,
        0.123456789R))

        precisionIntersectionLine2.EndPoint =
    ToGeoPoint(New PointD(
        4.234567891R,
        10.123456789R))

        Dim precisionIntersectionEntities As New List(Of GeoEntity)

        precisionIntersectionEntities.Add(
    precisionIntersectionLine1)

        precisionIntersectionEntities.Add(
    precisionIntersectionLine2)

        Dim precisionIntersectionManager As New HotSpotManager(
    precisionIntersectionEntities)

        Dim precisionIntersectionResult As HotSpot =
    precisionIntersectionManager.FindHotSpot(
        New PointF(4.25F, 3.0F),
        tolerance)

        check(
    "Double-precision Line-Line intersection detected",
    precisionIntersectionResult IsNot Nothing)

        check(
    "Double-precision Line-Line intersection type correct",
    precisionIntersectionResult IsNot Nothing AndAlso
    precisionIntersectionResult.Type =
        HotSpotType.Intersection)

        check(
    "Double-precision Line-Line intersection X correct",
    precisionIntersectionResult IsNot Nothing AndAlso
    Math.Abs(precisionIntersectionResult.WorldPointD.X -
             4.234567891R) < 0.000000000001R)

        check(
    "Double-precision Line-Line intersection Y correct",
    precisionIntersectionResult IsNot Nothing AndAlso
    Math.Abs(precisionIntersectionResult.WorldPointD.Y -
             2.987654321R) < 0.000000000001R)

        '--------------------------------------------------
        ' Double-precision Line-Circle intersections
        '--------------------------------------------------

        Dim precisionLCLine As New GeoLine()

        precisionLCLine.StartPoint =
    ToGeoPoint(New PointD(
        10.123456789R,
        23.987654321R))

        precisionLCLine.EndPoint =
    ToGeoPoint(New PointD(
        40.123456789R,
        23.987654321R))

        Dim precisionLCCircle As New GeoCircle()

        precisionLCCircle.Center =
    ToGeoPoint(New PointD(
        25.123456789R,
        20.987654321R))

        precisionLCCircle.Radius = 5.0R

        '--------------------------------------------------
        ' Expected intersections
        '
        ' Vertical offset = 3
        ' Radius = 5
        ' Horizontal offset = 4
        '--------------------------------------------------

        Dim precisionLCExpected As PointD() = {
    New PointD(21.123456789R, 23.987654321R),
    New PointD(29.123456789R, 23.987654321R)
}

        Dim precisionLCIntersection1 As PointD
        Dim precisionLCIntersection2 As PointD

        Dim precisionLCCount As Integer =
    FindLineCircleIntersections(
        precisionLCLine,
        precisionLCCircle,
        precisionLCIntersection1,
        precisionLCIntersection2)

        Const precisionLCTolerance As Double = 0.000000000001R

        check(
    "Double-precision Line-Circle intersection count",
    precisionLCCount = 2)

        Dim precisionLCActual As PointD() = {
    precisionLCIntersection1,
    precisionLCIntersection2
}

        '--------------------------------------------------
        ' Validate calculated intersections independently
        ' of their returned order.
        '--------------------------------------------------

        For precisionLCIndex As Integer = 0 To 1

            Dim expected As PointD =
        precisionLCExpected(precisionLCIndex)

            check(
        $"Double-precision Line-Circle calculated point {precisionLCIndex + 1}",
        precisionLCCount = 2 AndAlso
        precisionLCActual.Any(
            Function(p)
                Return Math.Abs(p.X - expected.X) <
                           precisionLCTolerance AndAlso
                       Math.Abs(p.Y - expected.Y) <
                           precisionLCTolerance
            End Function))

        Next

        '--------------------------------------------------
        ' Validate actual intersection HotSpots
        '--------------------------------------------------

        Dim precisionLCEntities As New List(Of GeoEntity)

        precisionLCEntities.Add(precisionLCLine)
        precisionLCEntities.Add(precisionLCCircle)

        Dim precisionLCManager As New HotSpotManager(
    precisionLCEntities)

        For precisionLCIndex As Integer = 0 To 1

            Dim expected As PointD =
        precisionLCExpected(precisionLCIndex)

            Dim description As String =
        $"Double-precision Line-Circle HotSpot {precisionLCIndex + 1}"

            Dim precisionLCResult As HotSpot =
        precisionLCManager.FindHotSpot(
            New PointF(
                CSng(expected.X),
                CSng(expected.Y)),
            tolerance)

            check(
        $"{description} detected",
        precisionLCResult IsNot Nothing)

            check(
        $"{description} type correct",
        precisionLCResult IsNot Nothing AndAlso
        precisionLCResult.Type =
            HotSpotType.Intersection)

            check(
        $"{description} X correct",
        precisionLCResult IsNot Nothing AndAlso
        Math.Abs(precisionLCResult.WorldPointD.X -
                 expected.X) < precisionLCTolerance)

            check(
        $"{description} Y correct",
        precisionLCResult IsNot Nothing AndAlso
        Math.Abs(precisionLCResult.WorldPointD.Y -
                 expected.Y) < precisionLCTolerance)

        Next

        '--------------------------------------------------
        ' Translated Double-precision line HotSpots
        '--------------------------------------------------

        Const precisionTranslation As Double = 1000000.0R
        Const translatedSnapTolerance As Double = 0.000000001R

        Dim translatedLine As New GeoLine()

        translatedLine.StartPoint =
    ToGeoPoint(New PointD(
        precisionTranslation + 1.123456789R,
        precisionTranslation + 2.987654321R))

        translatedLine.EndPoint =
    ToGeoPoint(New PointD(
        precisionTranslation + 9.876543219R,
        precisionTranslation + 8.123456789R))

        Dim translatedLineEntities As New List(Of GeoEntity)

        translatedLineEntities.Add(translatedLine)

        Dim translatedLineManager As New HotSpotManager(
    translatedLineEntities)

        Dim translatedLineExpected As PointD() = {
    New PointD(
        precisionTranslation + 1.123456789R,
        precisionTranslation + 2.987654321R),
    New PointD(
        precisionTranslation + 9.876543219R,
        precisionTranslation + 8.123456789R),
    New PointD(
        precisionTranslation + 5.500000004R,
        precisionTranslation + 5.555555555R)
}

        Dim translatedLineTypes As HotSpotType() = {
    HotSpotType.Endpoint,
    HotSpotType.Endpoint,
    HotSpotType.Midpoint
}

        Dim translatedLineDescriptions As String() = {
    "Start endpoint",
    "End endpoint",
    "Midpoint"
}

        For translatedLineIndex As Integer = 0 To 2

            Dim expected As PointD =
        translatedLineExpected(translatedLineIndex)

            Dim description As String =
        "Translated Double-precision line " &
        translatedLineDescriptions(translatedLineIndex)

            Dim translatedLineResult As HotSpot =
        translatedLineManager.FindHotSpot(
            New PointF(
                CSng(expected.X),
                CSng(expected.Y)),
            tolerance)

            check(
        $"{description} detected",
        translatedLineResult IsNot Nothing)

            check(
        $"{description} type correct",
        translatedLineResult IsNot Nothing AndAlso
        translatedLineResult.Type =
            translatedLineTypes(translatedLineIndex))

            check(
        $"{description} X correct",
        translatedLineResult IsNot Nothing AndAlso
        Math.Abs(translatedLineResult.WorldPointD.X -
                 expected.X) < translatedSnapTolerance)

            check(
        $"{description} Y correct",
        translatedLineResult IsNot Nothing AndAlso
        Math.Abs(translatedLineResult.WorldPointD.Y -
                 expected.Y) < translatedSnapTolerance)

        Next

        '--------------------------------------------------
        ' Translated Double-precision circle HotSpots
        '--------------------------------------------------

        Dim translatedCircle As New GeoCircle()

        translatedCircle.Center =
    ToGeoPoint(New PointD(
        precisionTranslation + 12.123456789R,
        precisionTranslation + 15.987654321R))

        translatedCircle.Radius = 4.123456789R

        Dim translatedCircleEntities As New List(Of GeoEntity)

        translatedCircleEntities.Add(translatedCircle)

        Dim translatedCircleManager As New HotSpotManager(
    translatedCircleEntities)

        Dim translatedCircleExpected As PointD() = {
    New PointD(
        precisionTranslation + 12.123456789R,
        precisionTranslation + 15.987654321R),
    New PointD(
        precisionTranslation + 16.246913578R,
        precisionTranslation + 15.987654321R),
    New PointD(
        precisionTranslation + 12.123456789R,
        precisionTranslation + 20.11111111R),
    New PointD(
        precisionTranslation + 8.0R,
        precisionTranslation + 15.987654321R),
    New PointD(
        precisionTranslation + 12.123456789R,
        precisionTranslation + 11.864197532R)
}

        Dim translatedCircleTypes As HotSpotType() = {
    HotSpotType.Center,
    HotSpotType.Quadrant,
    HotSpotType.Quadrant,
    HotSpotType.Quadrant,
    HotSpotType.Quadrant
}

        Dim translatedCircleDescriptions As String() = {
    "Center",
    "Quadrant 0",
    "Quadrant 90",
    "Quadrant 180",
    "Quadrant 270"
}

        For translatedCircleIndex As Integer = 0 To 4

            Dim expected As PointD =
        translatedCircleExpected(translatedCircleIndex)

            Dim description As String =
        "Translated Double-precision circle " &
        translatedCircleDescriptions(translatedCircleIndex)

            Dim translatedCircleResult As HotSpot =
        translatedCircleManager.FindHotSpot(
            New PointF(
                CSng(expected.X),
                CSng(expected.Y)),
            tolerance)

            check(
        $"{description} detected",
        translatedCircleResult IsNot Nothing)

            check(
        $"{description} type correct",
        translatedCircleResult IsNot Nothing AndAlso
        translatedCircleResult.Type =
            translatedCircleTypes(translatedCircleIndex))

            check(
        $"{description} X correct",
        translatedCircleResult IsNot Nothing AndAlso
        Math.Abs(translatedCircleResult.WorldPointD.X -
                 expected.X) < translatedSnapTolerance)

            check(
        $"{description} Y correct",
        translatedCircleResult IsNot Nothing AndAlso
        Math.Abs(translatedCircleResult.WorldPointD.Y -
                 expected.Y) < translatedSnapTolerance)

        Next

        '--------------------------------------------------
        ' Translated Double-precision arc HotSpots
        ' Including CW and CCW zero-degree crossings
        '--------------------------------------------------

        For Each translatedArcClockwise As Boolean In
    New Boolean() {False, True}

            Dim translatedArc As New GeoArc()

            Dim centerX As Double =
        precisionTranslation + 25.123456789R

            Dim centerY As Double =
        precisionTranslation + 30.987654321R

            Dim radius As Double = 6.123456789R

            translatedArc.Center =
        ToGeoPoint(New PointD(centerX, centerY))

            translatedArc.Radius = radius
            translatedArc.IsClockwise = translatedArcClockwise

            translatedArc.StartAngle =
        If(translatedArcClockwise, 30.0R, 330.0R)

            translatedArc.EndAngle =
        If(translatedArcClockwise, 330.0R, 30.0R)

            Dim translatedArcEntities As New List(Of GeoEntity)

            translatedArcEntities.Add(translatedArc)

            Dim translatedArcManager As New HotSpotManager(
        translatedArcEntities)

            Dim directionDescription As String =
        If(translatedArcClockwise, "CW", "CCW")

            Dim horizontalOffset As Double =
        radius * Math.Sqrt(3.0R) / 2.0R

            Dim verticalOffset As Double =
        radius / 2.0R

            Dim upperPoint As New PointD(
        centerX + horizontalOffset,
        centerY + verticalOffset)

            Dim lowerPoint As New PointD(
        centerX + horizontalOffset,
        centerY - verticalOffset)

            Dim translatedArcExpected As PointD() = {
        New PointD(centerX, centerY),
        If(translatedArcClockwise,
           upperPoint, lowerPoint),
        If(translatedArcClockwise,
           lowerPoint, upperPoint),
        New PointD(centerX + radius, centerY)
    }

            Dim translatedArcTypes As HotSpotType() = {
        HotSpotType.Center,
        HotSpotType.Endpoint,
        HotSpotType.Endpoint,
        HotSpotType.Midpoint
    }

            Dim translatedArcDescriptions As String() = {
        "Center",
        "Start endpoint",
        "End endpoint",
        "Midpoint"
    }

            For translatedArcIndex As Integer = 0 To 3

                Dim expected As PointD =
            translatedArcExpected(translatedArcIndex)

                Dim description As String =
            $"Translated Double-precision {directionDescription} arc " &
            translatedArcDescriptions(translatedArcIndex)

                Dim translatedArcResult As HotSpot =
            translatedArcManager.FindHotSpot(
                New PointF(
                    CSng(expected.X),
                    CSng(expected.Y)),
                tolerance)

                check(
            $"{description} detected",
            translatedArcResult IsNot Nothing)

                check(
            $"{description} type correct",
            translatedArcResult IsNot Nothing AndAlso
            translatedArcResult.Type =
                translatedArcTypes(translatedArcIndex))

                check(
            $"{description} X correct",
            translatedArcResult IsNot Nothing AndAlso
            Math.Abs(translatedArcResult.WorldPointD.X -
                     expected.X) < translatedSnapTolerance)

                check(
            $"{description} Y correct",
            translatedArcResult IsNot Nothing AndAlso
            Math.Abs(translatedArcResult.WorldPointD.Y -
                     expected.Y) < translatedSnapTolerance)

            Next

        Next


        '--------------------------------------------------
        ' Translated Double-precision Line-Line intersection
        '--------------------------------------------------

        Dim translatedLLLine1 As New GeoLine()

        translatedLLLine1.StartPoint =
            ToGeoPoint(New PointD(
                precisionTranslation + 0.123456789R,
                precisionTranslation + 0.987654321R))

        translatedLLLine1.EndPoint =
            ToGeoPoint(New PointD(
                precisionTranslation + 80.123456789R,
                precisionTranslation + 100.987654321R))

        Dim translatedLLLine2 As New GeoLine()

        translatedLLLine2.StartPoint =
            ToGeoPoint(New PointD(
                precisionTranslation + 0.123456789R,
                precisionTranslation + 100.987654321R))

        translatedLLLine2.EndPoint =
            ToGeoPoint(New PointD(
                precisionTranslation + 100.123456789R,
                precisionTranslation + 0.987654321R))

        Dim translatedLLEntities As New List(Of GeoEntity)

        translatedLLEntities.Add(translatedLLLine1)
        translatedLLEntities.Add(translatedLLLine2)

        Dim translatedLLManager As New HotSpotManager(
            translatedLLEntities)

        Dim translatedLLExpected As New PointD(
            precisionTranslation + 0.123456789R +
                (400.0R / 9.0R),
            precisionTranslation + 0.987654321R +
                (500.0R / 9.0R))

        Dim translatedLLResult As HotSpot =
            translatedLLManager.FindHotSpot(
                New PointF(
                    CSng(translatedLLExpected.X),
                    CSng(translatedLLExpected.Y)),
                tolerance)

        check(
            "Translated Line-Line intersection detected",
            translatedLLResult IsNot Nothing)

        check(
            "Translated Line-Line intersection type correct",
            translatedLLResult IsNot Nothing AndAlso
            translatedLLResult.Type = HotSpotType.Intersection)

        check(
            "Translated Line-Line intersection X correct",
            translatedLLResult IsNot Nothing AndAlso
            Math.Abs(translatedLLResult.WorldPointD.X -
                     translatedLLExpected.X) <
                         translatedSnapTolerance)

        check(
            "Translated Line-Line intersection Y correct",
            translatedLLResult IsNot Nothing AndAlso
            Math.Abs(translatedLLResult.WorldPointD.Y -
                     translatedLLExpected.Y) <
                         translatedSnapTolerance)

        '--------------------------------------------------
        ' Translated Double-precision Line-Circle intersections
        '--------------------------------------------------

        Dim translatedLCLine As New GeoLine()

        translatedLCLine.StartPoint =
            ToGeoPoint(New PointD(
                precisionTranslation + 10.123456789R,
                precisionTranslation + 23.987654321R))

        translatedLCLine.EndPoint =
            ToGeoPoint(New PointD(
                precisionTranslation + 40.123456789R,
                precisionTranslation + 23.987654321R))

        Dim translatedLCCircle As New GeoCircle()

        translatedLCCircle.Center =
            ToGeoPoint(New PointD(
                precisionTranslation + 25.123456789R,
                precisionTranslation + 20.987654321R))

        translatedLCCircle.Radius = 5.0R

        Dim translatedLCEntities As New List(Of GeoEntity)

        translatedLCEntities.Add(translatedLCLine)
        translatedLCEntities.Add(translatedLCCircle)

        Dim translatedLCManager As New HotSpotManager(
            translatedLCEntities)

        Dim translatedLCExpected As PointD() = {
            New PointD(
                precisionTranslation + 21.123456789R,
                precisionTranslation + 23.987654321R),
            New PointD(
                precisionTranslation + 29.123456789R,
                precisionTranslation + 23.987654321R)
        }

        For translatedLCIndex As Integer = 0 To 1

            Dim expected As PointD =
                translatedLCExpected(translatedLCIndex)

            Dim description As String =
                $"Translated Line-Circle intersection {translatedLCIndex + 1}"

            Dim translatedLCResult As HotSpot =
                translatedLCManager.FindHotSpot(
                    New PointF(
                        CSng(expected.X),
                        CSng(expected.Y)),
                    tolerance)

            check(
                $"{description} detected",
                translatedLCResult IsNot Nothing)

            check(
                $"{description} type correct",
                translatedLCResult IsNot Nothing AndAlso
                translatedLCResult.Type =
                    HotSpotType.Intersection)

            check(
                $"{description} X correct",
                translatedLCResult IsNot Nothing AndAlso
                Math.Abs(translatedLCResult.WorldPointD.X -
                         expected.X) < translatedSnapTolerance)

            check(
                $"{description} Y correct",
                translatedLCResult IsNot Nothing AndAlso
                Math.Abs(translatedLCResult.WorldPointD.Y -
                         expected.Y) < translatedSnapTolerance)

        Next

        '--------------------------------------------------
        ' Closest candidate and tolerance boundaries
        '--------------------------------------------------

        Dim candidateLine As New GeoLine()

        candidateLine.StartPoint =
    ToGeoPoint(New PointD(0.0R, 0.0R))

        candidateLine.EndPoint =
    ToGeoPoint(New PointD(100.0R, 0.0R))

        Dim candidateEntities As New List(Of GeoEntity)

        candidateEntities.Add(candidateLine)

        Dim candidateManager As New HotSpotManager(
    candidateEntities)

        '--------------------------------------------------
        ' Start endpoint wins over midpoint
        '--------------------------------------------------

        Dim candidateStartResult As HotSpot =
    candidateManager.FindHotSpot(
        New PointF(24.0F, 0.0F),
        30.0F)

        check(
    "Closest candidate start endpoint detected",
    candidateStartResult IsNot Nothing)

        check(
    "Closest candidate start endpoint type correct",
    candidateStartResult IsNot Nothing AndAlso
    candidateStartResult.Type = HotSpotType.Endpoint)

        check(
    "Closest candidate start endpoint coordinates correct",
    candidateStartResult IsNot Nothing AndAlso
    candidateStartResult.WorldPointD.X = 0.0R AndAlso
    candidateStartResult.WorldPointD.Y = 0.0R)

        '--------------------------------------------------
        ' Midpoint wins over start endpoint
        '--------------------------------------------------

        Dim candidateMidpointResult As HotSpot =
    candidateManager.FindHotSpot(
        New PointF(26.0F, 0.0F),
        30.0F)

        check(
    "Closest candidate midpoint detected",
    candidateMidpointResult IsNot Nothing)

        check(
    "Closest candidate midpoint type correct",
    candidateMidpointResult IsNot Nothing AndAlso
    candidateMidpointResult.Type = HotSpotType.Midpoint)

        check(
    "Closest candidate midpoint coordinates correct",
    candidateMidpointResult IsNot Nothing AndAlso
    candidateMidpointResult.WorldPointD.X = 50.0R AndAlso
    candidateMidpointResult.WorldPointD.Y = 0.0R)

        '--------------------------------------------------
        ' Inside and exactly on the tolerance boundary
        '--------------------------------------------------

        Dim candidateBoundaryOffsets As Single() = {
    0.999F,
    1.0F
}

        For Each boundaryOffset As Single In
    candidateBoundaryOffsets

            Dim description As String =
        If(boundaryOffset = 1.0F,
           "Exactly on tolerance boundary",
           "Inside tolerance boundary")

            Dim candidateBoundaryResult As HotSpot =
        candidateManager.FindHotSpot(
            New PointF(50.0F, boundaryOffset),
            1.0F)

            check(
        $"{description} HotSpot detected",
        candidateBoundaryResult IsNot Nothing)

            check(
        $"{description} HotSpot type correct",
        candidateBoundaryResult IsNot Nothing AndAlso
        candidateBoundaryResult.Type =
            HotSpotType.Midpoint)

            check(
        $"{description} HotSpot coordinates correct",
        candidateBoundaryResult IsNot Nothing AndAlso
        candidateBoundaryResult.WorldPointD.X = 50.0R AndAlso
        candidateBoundaryResult.WorldPointD.Y = 0.0R)

        Next

        '--------------------------------------------------
        ' Outside the tolerance boundary
        '--------------------------------------------------

        Dim candidateOutsideResult As HotSpot =
    candidateManager.FindHotSpot(
        New PointF(50.0F, 1.001F),
        1.0F)

        check(
    "Outside tolerance boundary returns no HotSpot",
    candidateOutsideResult Is Nothing)

        '--------------------------------------------------
        ' HotSpot rejection and recovery
        '--------------------------------------------------

        Dim recoveryLine As New GeoLine()

        recoveryLine.StartPoint =
    ToGeoPoint(New PointD(
        1.123456789R,
        2.987654321R))

        recoveryLine.EndPoint =
    ToGeoPoint(New PointD(
        9.876543219R,
        8.123456789R))

        Dim recoveryEntities As New List(Of GeoEntity)

        recoveryEntities.Add(recoveryLine)

        Dim recoveryManager As New HotSpotManager(
    recoveryEntities)

        For recoveryCycle As Integer = 1 To 10

            Dim description As String =
        $"HotSpot rejection/recovery cycle {recoveryCycle}"

            '----------------------------------------------
            ' Acquire valid start endpoint
            '----------------------------------------------

            Dim recoveryStart As HotSpot =
        recoveryManager.FindHotSpot(
            New PointF(1.2F, 3.0F),
            tolerance)

            check(
        $"{description} start detected",
        recoveryStart IsNot Nothing)

            check(
        $"{description} start type correct",
        recoveryStart IsNot Nothing AndAlso
        recoveryStart.Type = HotSpotType.Endpoint)

            check(
        $"{description} start coordinates preserved",
        recoveryStart IsNot Nothing AndAlso
        recoveryStart.WorldPointD.X = 1.123456789R AndAlso
        recoveryStart.WorldPointD.Y = 2.987654321R)

            check(
        $"{description} start CurrentHotSpot correct",
        recoveryStart IsNot Nothing AndAlso
        recoveryManager.CurrentHotSpot Is recoveryStart)

            '----------------------------------------------
            ' Reject out-of-range mouse position
            '----------------------------------------------

            Dim recoveryRejected As HotSpot =
        recoveryManager.FindHotSpot(
            New PointF(100.0F, 100.0F),
            tolerance)

            check(
        $"{description} invalid candidate rejected",
        recoveryRejected Is Nothing)

            check(
        $"{description} rejection clears CurrentHotSpot",
        recoveryManager.CurrentHotSpot Is Nothing)

            '----------------------------------------------
            ' Recover using the opposite endpoint
            '----------------------------------------------

            Dim recoveryEnd As HotSpot =
        recoveryManager.FindHotSpot(
            New PointF(9.9F, 8.1F),
            tolerance)

            check(
        $"{description} end detected after rejection",
        recoveryEnd IsNot Nothing)

            check(
        $"{description} recovered end type correct",
        recoveryEnd IsNot Nothing AndAlso
        recoveryEnd.Type = HotSpotType.Endpoint)

            check(
        $"{description} recovered end coordinates preserved",
        recoveryEnd IsNot Nothing AndAlso
        recoveryEnd.WorldPointD.X = 9.876543219R AndAlso
        recoveryEnd.WorldPointD.Y = 8.123456789R)

            check(
        $"{description} recovered CurrentHotSpot correct",
        recoveryEnd IsNot Nothing AndAlso
        recoveryManager.CurrentHotSpot Is recoveryEnd)

            '----------------------------------------------
            ' Explicitly clear HotSpot
            '----------------------------------------------

            recoveryManager.Clear()

            check(
        $"{description} explicit Clear successful",
        recoveryManager.CurrentHotSpot Is Nothing)

        Next
        Debug.WriteLine("------------------------------------")
        Debug.WriteLine($"Passed: {passed}")
        Debug.WriteLine($"Failed: {failed}")
        Debug.WriteLine("====================================")

    End Sub

#End If
    Private Shared Function ToPointF(p As GeoPoint) As PointF

        Return New PointF(CSng(p.X), CSng(p.Y))

    End Function

    Private Shared Function ToGeoPoint(p As PointF) As GeoPoint

        Return New GeoPoint With {
            .X = CDbl(p.X),
            .Y = CDbl(p.Y)
        }

    End Function

    Private Shared Function ToGeoPoint(p As PointD) As GeoPoint

        Return New GeoPoint With {
            .X = p.X,
            .Y = p.Y
        }

    End Function


End Class