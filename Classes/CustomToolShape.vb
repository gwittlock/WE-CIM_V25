Imports System.Drawing
Imports System.Globalization
Imports System.IO

Namespace ToolShapes

    Public Class CustomToolShape
        Inherits ToolShape
        Public ReadOnly Property Filename As String
        Public ReadOnly Property Length As Double
        Public ReadOnly Property Width As Double

        Private Sub New(
            cuttingProfile As IPath2D,
            filename As String,
            length As Double,
            width As Double)

            MyBase.New(
                ToolShapeType.Custom,
                cuttingProfile)

            Me.Filename = filename
            Me.Length = length
            Me.Width = width
        End Sub

        Public Shared Function FromFile(
    fileName As String,
    fallbackLength As Double,
    fallbackWidth As Double) As CustomToolShape

            If String.IsNullOrWhiteSpace(fileName) Then
                Throw New ArgumentException(
            "CTG filename is empty.")
            End If

            If Not File.Exists(fileName) Then
                Throw New FileNotFoundException(
            "CTG file not found: " & fileName,
            fileName)
            End If

            Dim profile As IPath2D = LoadCtgProfile(fileName)

            If profile Is Nothing Then
                Throw New InvalidDataException(
            "Unable to load CTG profile: " & fileName)
            End If

            Return New CustomToolShape(
        profile,
        fileName,
        fallbackLength,
        fallbackWidth)

        End Function
        Public Overrides ReadOnly Property DisplayName As String
            Get
                Return "Custom"
            End Get
        End Property

        Public Overrides ReadOnly Property EffectiveDiameter As Double
            Get
                Return Math.Max(
                    CuttingProfile.BoundingBoxD.Width,
                    CuttingProfile.BoundingBoxD.Height)
            End Get
        End Property

        Public Overrides ReadOnly Property EffectiveRadius As Double
            Get
                Return EffectiveDiameter / 2.0
            End Get
        End Property

        Public Overrides Function CanCutInternalCorner(
            radius As Double) As Boolean

            Return radius >= MinInternalCornerRadius
        End Function

        Public Overrides Function CanSlot(
            width As Double) As Boolean

            Return width >= 0.0
        End Function

        Public Overrides Function GetProfileOffset() As Double
            Return 0.0
        End Function

        Public Overrides Function DecomposePath(
            inputPath As IPath2D) As IEnumerable(Of IToolMotion)

            Throw New NotImplementedException(
                "CustomToolShape path decomposition has not been implemented.")
        End Function

        ' Connect original file endpoints using the existing tolerance.
        Private Const EndpointTolerance As Double = 0.000001

        ' Legacy CTG coordinates can be rounded to five decimals.
        ' The difference between two radii calculated from independently
        ' rounded endpoints and center can reach 2 * Sqrt(2) * 0.00001.
        ' This is a file validation allowance, not machine Hole +/-.
        Private Const ArcRoundingTolerance As Double = 0.00003

        Private Shared Function LoadCtgProfile(
    fileName As String) As IPath2D

            Dim records As New List(Of CtgRecord)

            Using reader As New StreamReader(fileName)

                While Not reader.EndOfStream

                    Dim line As String = reader.ReadLine()

                    If String.IsNullOrWhiteSpace(line) Then
                        Continue While
                    End If

                    line = line.Trim()

                    If line.StartsWith("#", StringComparison.Ordinal) Then
                        Continue While
                    End If

                    Dim parts() As String =
                line.Split(
                    New Char() {" "c, ChrW(9)},
                    StringSplitOptions.RemoveEmptyEntries)

                    If parts.Length < 3 Then
                        Throw New FormatException(
                    "Invalid CTG record: " & line)
                    End If

                    Dim recordType As Integer

                    If Not Integer.TryParse(
                parts(0),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                recordType) Then

                        Throw New FormatException(
                    "Invalid CTG record type: " & line)
                    End If

                    Dim x As Double
                    Dim y As Double

                    If Not Double.TryParse(
                parts(1),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                x) Then

                        Throw New FormatException(
                    "Invalid CTG X coordinate: " & line)
                    End If

                    If Not Double.TryParse(
                parts(2),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                y) Then

                        Throw New FormatException(
                    "Invalid CTG Y coordinate: " & line)
                    End If

                    If Double.IsNaN(x) OrElse Double.IsInfinity(x) OrElse
                       Double.IsNaN(y) OrElse Double.IsInfinity(y) Then
                        Throw New InvalidDataException(
                            "CTG coordinates must be finite.")
                    End If

                    If recordType < 0 OrElse recordType > 3 Then
                        Throw New InvalidDataException(
                            "Unsupported CTG record type: " &
                            recordType.ToString(CultureInfo.InvariantCulture))
                    End If

                    records.Add(
                New CtgRecord(
                    recordType,
                    New PointD(
                        x,
                        y)))
                End While
            End Using

            If records.Count = 0 Then
                Throw New InvalidDataException(
            "Custom CTG file contains no geometry.")
            End If

            Dim segments As New List(Of IPathSegment)
            Dim endpoints As New List(Of PointD)

            Dim currentPoint As PointD = Nothing
            Dim haveCurrentPoint As Boolean = False

            Dim index As Integer = 0

            While index < records.Count

                Dim record As CtgRecord = records(index)

                Select Case record.Type

                    Case 0
                        '==================================================
                        ' Rapid move: establish a new segment start.
                        ' Multiple type-0 records can describe fragments
                        ' of the same geometric contour.
                        '==================================================
                        currentPoint = record.Point
                        haveCurrentPoint = True

                        index += 1

                    Case 1
                        '==================================================
                        ' Line endpoint.
                        '
                        ' Current point -> record point.
                        '==================================================

                        If Not haveCurrentPoint Then
                            Throw New InvalidDataException(
                        "CTG line endpoint has no starting point.")
                        End If

                        segments.Add(
                    New LineSegment2D(
                        currentPoint,
                        record.Point))

                        endpoints.Add(currentPoint)
                        endpoints.Add(record.Point)
                        currentPoint = record.Point

                        index += 1

                    Case 2, 3
                        '==================================================
                        ' Arc center.
                        '
                        ' Current point = arc start
                        ' Current record = arc center
                        ' Next record = arc endpoint
                        '
                        ' Type 2 = clockwise
                        ' Type 3 = counterclockwise
                        '==================================================

                        If Not haveCurrentPoint Then
                            Throw New InvalidDataException(
                        "CTG arc center has no starting point.")
                        End If

                        If index + 1 >= records.Count Then
                            Throw New InvalidDataException(
                        "CTG arc record is missing its endpoint.")
                        End If

                        Dim startPoint As PointD =
                    currentPoint

                        Dim center As PointD =
                    record.Point

                        Dim endPoint As PointD =
                    records(index + 1).Point

                        Dim radius As Double =
                    Distance(startPoint, center)

                        If Double.IsNaN(radius) OrElse
                           Double.IsInfinity(radius) OrElse radius <= 0.0 Then
                            Throw New InvalidDataException(
                        "CTG arc has an invalid radius.")
                        End If

                        Dim endRadius As Double = Distance(endPoint, center)
                        If Double.IsNaN(endRadius) OrElse
                           Double.IsInfinity(endRadius) OrElse endRadius <= 0.0 OrElse
                           Math.Abs(endRadius - radius) > ArcRoundingTolerance Then
                            Throw New InvalidDataException(
                                "CTG arc start and end radii do not match.")
                        End If

                        Dim startAngle As Double =
                    Math.Atan2(
                        startPoint.Y - center.Y,
                        startPoint.X - center.X)

                        Dim endAngle As Double =
                    Math.Atan2(
                        endPoint.Y - center.Y,
                        endPoint.X - center.X)

                        Dim isClockwise As Boolean =
                    (record.Type = 2)

                        If isClockwise Then

                            If endAngle >= startAngle Then
                                endAngle -= 2.0 * Math.PI
                            End If

                        Else

                            If endAngle <= startAngle Then
                                endAngle += 2.0 * Math.PI
                            End If

                        End If

                        segments.Add(
                    New ArcSegment2D(
                        center,
                        radius,
                        startAngle,
                        endAngle,
                        isClockwise))

                        endpoints.Add(startPoint)
                        endpoints.Add(endPoint)
                        ' The endpoint record has been consumed.
                        currentPoint = endPoint

                        index += 2

                    Case Else
                        Throw New InvalidDataException(
                    "Unsupported CTG record type: " &
                    record.Type.ToString(
                        CultureInfo.InvariantCulture))

                End Select

            End While

            Return ChainClosedToolProfile(segments, endpoints)
        End Function

        Private Shared Function ChainClosedToolProfile(
            segments As List(Of IPathSegment),
            endpoints As List(Of PointD)) As IPath2D

            If segments.Count = 0 Then
                Throw New InvalidDataException(
                    "Tool CTG contains no profile segments.")
            End If

            For Each segment As IPathSegment In segments
                If segment Is Nothing OrElse Double.IsNaN(segment.Length) OrElse
                   Double.IsInfinity(segment.Length) OrElse segment.Length <= 0.0 Then
                    Throw New InvalidDataException(
                        "Tool CTG contains an invalid or zero-length segment.")
                End If
            Next

            ' Each original endpoint must have exactly one partner.
            ' Do not choose the nearest of several or bridge missing geometry.
            ' A full-circle arc can connect to its own other endpoint.
            Dim partners(endpoints.Count - 1) As Integer
            For i As Integer = 0 To endpoints.Count - 1
                Dim partner As Integer = -1
                For j As Integer = 0 To endpoints.Count - 1
                    If i = j Then Continue For
                    If Distance(endpoints(i), endpoints(j)) > EndpointTolerance Then Continue For
                    If partner >= 0 Then
                        Throw New InvalidDataException(
                            "Tool CTG contains an ambiguous or branched connection.")
                    End If
                    partner = j
                Next
                If partner < 0 Then
                    Throw New InvalidDataException(
                        "Tool CTG must contain one continuous, closed profile.")
                End If
                partners(i) = partner
            Next

            ' Preserve the first segment's direction. Reorder and reverse
            ' traversal only; never translate or rotate the geometry.
            Dim visited(segments.Count - 1) As Boolean
            Dim ordered As New List(Of IPathSegment)
            Dim entry As Integer = 0
            For i As Integer = 0 To segments.Count - 1
                Dim segmentIndex As Integer = entry \ 2
                If visited(segmentIndex) Then
                    Throw New InvalidDataException(
                        "A tool CTG must contain exactly one connected contour.")
                End If
                visited(segmentIndex) = True
                Dim reverse As Boolean = (entry Mod 2 = 1)
                Dim segment As IPathSegment = segments(segmentIndex)
                If reverse Then segment = ReverseCtgSegment(segment)
                ordered.Add(segment)

                Dim exitEndpoint As Integer =
                    segmentIndex * 2 + If(reverse, 0, 1)
                entry = partners(exitEndpoint)
            Next
            If entry <> 0 Then
                Throw New InvalidDataException(
                    "Tool CTG must contain one continuous, closed profile.")
            End If

            ' Original endpoints passed strict topology validation.
            ' Analytical arc endpoints may differ from their file
            ' coordinates due to rounding of the original circular arc.
            Dim path As New Path2D()
            For i As Integer = 0 To ordered.Count - 1
                Dim segment As IPathSegment = ordered(i)
                Dim nextSegment As IPathSegment = ordered((i + 1) Mod ordered.Count)
                Dim gap As Double = Distance(segment.EndPointD, nextSegment.StartPointD)
                Dim allowedGap As Double = EndpointTolerance
                If TypeOf segment Is ArcSegment2D Then allowedGap += ArcRoundingTolerance
                If TypeOf nextSegment Is ArcSegment2D Then allowedGap += ArcRoundingTolerance
                If Double.IsNaN(gap) OrElse Double.IsInfinity(gap) OrElse gap > allowedGap Then
                    Throw New InvalidDataException(
                        "Tool CTG analytical endpoints do not form a closed profile.")
                End If
                path.Add(segment)
            Next
            Return path
        End Function

        Private Shared Function ReverseCtgSegment(segment As IPathSegment) As IPathSegment
            Dim line = TryCast(segment, LineSegment2D)
            If line IsNot Nothing Then
                Return New LineSegment2D(line.EndPointD, line.StartPointD)
            End If

            Dim arc = TryCast(segment, ArcSegment2D)
            If arc IsNot Nothing Then
                Return New ArcSegment2D(
                    arc.CenterD, arc.Radius,
                    arc.EndAngle, arc.StartAngle, Not arc.IsClockwise)
            End If

            Throw New InvalidDataException("Unsupported tool CTG segment.")
        End Function

        Private Shared Function Distance(
        p1 As PointD,
        p2 As PointD) As Double

            Dim dx As Double = p1.X - p2.X
            Dim dy As Double = p1.Y - p2.Y

            Return Math.Sqrt(
                (dx * dx) +
                (dy * dy))
        End Function

        Private Class CtgRecord

            Public ReadOnly Property Type As Integer
            Public ReadOnly Property Point As PointD

            Public Sub New(
        recordType As Integer,
        point As PointD)

                Me.Type = recordType
                Me.Point = point
            End Sub

        End Class

    End Class

End Namespace