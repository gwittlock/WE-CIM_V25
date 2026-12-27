Imports System.Drawing
Imports FabV25_WIN8.ToolShapes

Public Class ManufacturingFeatureFactory

    Public Function CreateCircularContour(
        sourceCircle As GeoCircle) As ContourFeature

        If sourceCircle Is Nothing Then
            Throw New ArgumentNullException(NameOf(sourceCircle))
        End If

        If sourceCircle.Center Is Nothing Then
            Throw New ArgumentException(
                "Circle center is not defined.",
                NameOf(sourceCircle))
        End If

        If sourceCircle.Radius <= 0 Then
            Throw New ArgumentOutOfRangeException(
                NameOf(sourceCircle),
                "Circle radius must be greater than zero.")
        End If

        Dim path As New Path2D()

        path.Add(
            New ArcSegment2D(
                New PointF(
                    CSng(sourceCircle.Center.X),
                    CSng(sourceCircle.Center.Y)),
                sourceCircle.Radius,
                0.0,
                Math.PI * 2.0,
                False))

        Return New ContourFeature With {
            .Path = path,
            .Description = "Circular Contour"
        }

    End Function

    Public Function CreateArcContour(
    centerX As Double,
    centerY As Double,
    radius As Double,
    startAngle As Double,
    endAngle As Double,
    isClockwise As Boolean) As ContourFeature

        Dim values As Double() = {
        centerX,
        centerY,
        radius,
        startAngle,
        endAngle
    }

        For Each value As Double In values

            If Double.IsNaN(value) OrElse
           Double.IsInfinity(value) Then

                Throw New ArgumentException(
                "Invalid arc geometry.")

            End If

        Next

        If radius <= 0.0R Then

            Throw New ArgumentOutOfRangeException(
            NameOf(radius),
            "Arc radius must be greater than zero.")

        End If

        Dim sweep As Double =
        Geometry2D.GetDirectedArcSweep(
            startAngle,
            endAngle,
            isClockwise)

        If Double.IsNaN(sweep) OrElse
       Double.IsInfinity(sweep) OrElse
       sweep <= 0.000000000001R OrElse
       sweep >= (2.0R * Math.PI) - 0.000000000001R Then

            Throw New ArgumentException(
            "The specified parameters do not produce a valid open arc.")

        End If

        Dim path As New Path2D()

        path.Add(
        New ArcSegment2D(
            New PointD(centerX, centerY),
            radius,
            startAngle,
            endAngle,
            isClockwise))

        Return New ContourFeature With {
        .Path = path,
        .Description = "Arc Contour",
        .IsLogicallyClosed = False
    }

    End Function

    Public Function CreateLinearContour(
    x1 As Double,
    y1 As Double,
    x2 As Double,
    y2 As Double) As ContourFeature

        If x1 = x2 AndAlso y1 = y2 Then
            Throw New ArgumentException(
                "Start Point and End Point cannot be identical.")
        End If

        Dim path As New Path2D()

        path.Add(
            New LineSegment2D(
            New PointD(x1, y1),
            New PointD(x2, y2)))

        Return New ContourFeature With {
            .Path = path,
            .Description = "Linear Contour",
            .IsLogicallyClosed = False
        }

    End Function

    Public Function CreateLinearContour(
    x1 As Double,
    y1 As Double,
    x2 As Double,
    y2 As Double,
    shape As ToolShape,
    indexAngle As Double,
    cutSide As String,
    distance As Double) As ContourFeature

        If cutSide = "Center" Then

            Dim contour As ContourFeature =
        CreateLinearContour(x1, y1, x2, y2)

            contour.ToolIndexAngle = indexAngle

            Return contour

        End If

        If shape Is Nothing Then
            Throw New ArgumentNullException(NameOf(shape))
        End If

        If distance < 0.0 Then
            Throw New ArgumentOutOfRangeException(NameOf(distance))
        End If

        Dim dx As Double = x2 - x1
        Dim dy As Double = y2 - y1

        Dim lineLength As Double =
            Math.Sqrt(dx * dx + dy * dy)

        If lineLength = 0.0 Then
            Throw New ArgumentException(
                "Start Point and End Point cannot be identical.")
        End If

        ' Unit vector along the cutting direction.
        Dim ux As Double = dx / lineLength
        Dim uy As Double = dy / lineLength

        ' Unit vector perpendicular to the left.
        Dim nx As Double = -uy
        Dim ny As Double = ux

        Dim lineAngle As Double =
            Math.Atan2(dy, dx) * 180.0 / Math.PI

        ' Obtain tool extents relative to the cutting direction.
        Dim bounds As RectangleF =
            Geometry2D.ComputeTransformedBoundingBox(
                shape.CuttingProfile.Segments,
                0.0,
                0.0,
                indexAngle - lineAngle)

        Dim startComp As Double = -CDbl(bounds.Left)
        Dim endComp As Double = CDbl(bounds.Right)

        Dim offset As Double

        Select Case cutSide

            Case "Left"
                offset = -CDbl(bounds.Top) + distance

            Case "Right"
                offset = -(CDbl(bounds.Bottom) + distance)

            Case Else
                Throw New ArgumentException(
                    "Invalid Cut Side.")

        End Select

        If lineLength <= startComp + endComp Then
            Throw New ArgumentException(
                "The compensated line does not produce a positive-length toolpath.")
        End If

        Dim sx As Double =
            x1 + ux * startComp + nx * offset

        Dim sy As Double =
            y1 + uy * startComp + ny * offset

        Dim ex As Double =
            x2 - ux * endComp + nx * offset

        Dim ey As Double =
            y2 - uy * endComp + ny * offset

        Dim compensatedContour As ContourFeature =
    CreateLinearContour(sx, sy, ex, ey)

        compensatedContour.ToolIndexAngle = indexAngle

        Return compensatedContour

    End Function

    Public Function CreateRoundPunchLinearContour(
    x1 As Double,
    y1 As Double,
    x2 As Double,
    y2 As Double,
    shape As RoundToolShape,
    cutSide As AppData.Directive.CutSideEnum,
    distance As Double) As ContourFeature

        If shape Is Nothing Then
            Throw New ArgumentNullException(NameOf(shape))
        End If

        If Double.IsNaN(distance) OrElse
           Double.IsInfinity(distance) OrElse
           distance < 0.0 Then

            Throw New ArgumentOutOfRangeException(NameOf(distance))

        End If

        Dim dx As Double = x2 - x1
        Dim dy As Double = y2 - y1

        Dim lineLength As Double =
            Math.Sqrt(dx * dx + dy * dy)

        If Double.IsNaN(lineLength) OrElse
           Double.IsInfinity(lineLength) OrElse
           lineLength <= 0.000001 Then

            Throw New ArgumentException(
                "Invalid source line.")

        End If

        ' Unit vector perpendicular to the left.
        Dim nx As Double = -dy / lineLength
        Dim ny As Double = dx / lineLength

        Dim offset As Double

        Select Case cutSide

            Case AppData.Directive.CutSideEnum.Left

                offset = shape.EffectiveRadius + distance

            Case AppData.Directive.CutSideEnum.Right

                offset = -(shape.EffectiveRadius + distance)

            Case AppData.Directive.CutSideEnum.None

                offset = 0.0

            Case Else

                Throw New ArgumentException(
                    "Cut Side must be resolved before compensation.")

        End Select

        Return CreateLinearContour(
            x1 + nx * offset,
            y1 + ny * offset,
            x2 + nx * offset,
            y2 + ny * offset)

    End Function

    Public Function GetRoundPunchCompensatedArcRadius(
    sourceRadius As Double,
    isClockwise As Boolean,
    shape As RoundToolShape,
    cutSide As AppData.Directive.CutSideEnum,
    distance As Double) As Double

        If shape Is Nothing Then
            Throw New ArgumentNullException(NameOf(shape))
        End If

        If Double.IsNaN(sourceRadius) OrElse
           Double.IsInfinity(sourceRadius) OrElse
           sourceRadius <= 0.0 Then

            Throw New ArgumentOutOfRangeException(
                NameOf(sourceRadius))

        End If

        If Double.IsNaN(distance) OrElse
           Double.IsInfinity(distance) OrElse
           distance < 0.0 Then

            Throw New ArgumentOutOfRangeException(
                NameOf(distance))

        End If

        Dim offset As Double =
            shape.EffectiveRadius + distance

        Select Case cutSide

            Case AppData.Directive.CutSideEnum.Left

                Return If(isClockwise,
                          sourceRadius + offset,
                          sourceRadius - offset)

            Case AppData.Directive.CutSideEnum.Right

                Return If(isClockwise,
                          sourceRadius - offset,
                          sourceRadius + offset)

            Case AppData.Directive.CutSideEnum.None

                Return sourceRadius

            Case Else

                Throw New ArgumentException(
                    "Cut Side must be resolved before compensation.")

        End Select

    End Function

    Public Function GetRoundPunchOverlap(
        shape As RoundToolShape,
        scallopHeight As Double) As Double

        If shape Is Nothing Then
            Throw New ArgumentNullException(NameOf(shape))
        End If

        Dim radius As Double = shape.EffectiveRadius

        If Double.IsNaN(radius) OrElse
           Double.IsInfinity(radius) OrElse
           radius <= 0.0 Then

            Throw New ArgumentException("Invalid round punch radius.")

        End If

        If Double.IsNaN(scallopHeight) OrElse
           Double.IsInfinity(scallopHeight) OrElse
           scallopHeight <= 0.0 OrElse
           scallopHeight >= radius Then

            Throw New ArgumentOutOfRangeException(
                NameOf(scallopHeight),
                "Scallop Height must be greater than zero " &
                "and less than the tool radius.")

        End If

        Dim maximumFeed As Double =
            2.0 * Math.Sqrt(
                scallopHeight * (2.0 * radius - scallopHeight))

        Return (2.0 * radius) - maximumFeed

    End Function


End Class