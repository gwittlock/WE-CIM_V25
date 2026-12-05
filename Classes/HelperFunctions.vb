Imports Newtonsoft.Json.Linq
Imports FabV25_WIN8.CadEntity

Public Class HelperFunctions
    Public Class JsonColumnDef
        Public Property Field As String
        Public Property Header As String
        Public Property Visible As Boolean = True
        Public Property DataType As Integer? = Nothing

        Public Sub New(field As String, header As String,
                   Optional visible As Boolean = True,
                   Optional dataType As Integer? = Nothing)
            Me.Field = field
            Me.Header = header
            Me.Visible = visible
            Me.DataType = dataType
        End Sub
    End Class
    ''' <summary>
    ''' Creates a RectangleF from two points, automatically normalizing
    ''' so width and height are positive, regardless of point order.
    ''' </summary>
    Public Shared Function RectFromPoints(p1 As PointF, p2 As PointF) As RectangleF
        Dim x As Single = Math.Min(p1.X, p2.X)
        Dim y As Single = Math.Min(p1.Y, p2.Y)
        Dim w As Single = Math.Abs(p2.X - p1.X)
        Dim h As Single = Math.Abs(p2.Y - p1.Y)

        Return New RectangleF(x, y, w, h)
    End Function


    Public Function RectFromWorldBounds(
    minX As Single,
    minY As Single,
    maxX As Single,
    maxY As Single,
    transform As ViewTransform,
    panelHeight As Integer
) As RectangleF

        ' Convert world min/max to screen coordinates
        Dim p1 As PointF = WorldToScreen(minX, minY, transform, panelHeight)
        Dim p2 As PointF = WorldToScreen(maxX, maxY, transform, panelHeight)

        ' Use safe rectangle creation
        Return RectFromPoints(p1, p2)
    End Function

    ''' <summary>
    ''' Builds a JSON Columns array from a DataTable.
    ''' Each column will have Field, Header, Visible (True), and optional DataType (0 by default).
    ''' </summary>
    Public Function BuildColumns(dt As DataTable, Optional includeDataType As Boolean = True) As JArray
        Dim columns As New JArray()

        For Each col As DataColumn In dt.Columns
            Dim colObj As New JObject()
            colObj("Field") = col.ColumnName.Replace(" ", "")
            colObj("Header") = col.ColumnName
            colObj("Visible") = True
            If includeDataType Then
                colObj("DataType") = 0
            End If
            columns.Add(colObj)
        Next

        Return columns
    End Function
    Public Shared Function GetCadBounds(
    entities As List(Of CadEntity)) As RectangleD

        If entities Is Nothing OrElse entities.Count = 0 Then
            Return RectangleD.Empty
        End If

        Dim minX As Double = Double.MaxValue
        Dim minY As Double = Double.MaxValue
        Dim maxX As Double = Double.MinValue
        Dim maxY As Double = Double.MinValue

        For Each e As CadEntity In entities

            If TypeOf e Is CadLine Then

                Dim l = CType(e, CadLine)

                UpdateBounds(
                l.StartPoint,
                minX, minY, maxX, maxY)

                UpdateBounds(
                l.EndPoint,
                minX, minY, maxX, maxY)

            ElseIf TypeOf e Is CadCircle Then

                Dim c = CType(e, CadCircle)

                Dim r As Double = Math.Abs(c.Radius)

                UpdateBounds(
                New PointD(c.Center.X - r, c.Center.Y - r),
                minX, minY, maxX, maxY)

                UpdateBounds(
                New PointD(c.Center.X + r, c.Center.Y + r),
                minX, minY, maxX, maxY)

            ElseIf TypeOf e Is CadPoint Then

                Dim p = CType(e, CadPoint)

                UpdateBounds(
                p.Position,
                minX, minY, maxX, maxY)

            ElseIf TypeOf e Is CadArc Then

                Dim a = CType(e, CadArc)

                Dim radius As Double = Math.Abs(a.Radius)

                Dim startAngle As Double =
                a.StartAngle Mod 360.0

                Dim endAngle As Double =
                a.EndAngle Mod 360.0

                If startAngle < 0 Then startAngle += 360.0
                If endAngle < 0 Then endAngle += 360.0

                ' Always include the actual endpoints.
                Dim startRadians As Double =
                startAngle * Math.PI / 180.0

                Dim endRadians As Double =
                endAngle * Math.PI / 180.0

                UpdateBounds(
                New PointD(
                    a.Center.X + radius * Math.Cos(startRadians),
                    a.Center.Y + radius * Math.Sin(startRadians)),
                minX, minY, maxX, maxY)

                UpdateBounds(
                New PointD(
                    a.Center.X + radius * Math.Cos(endRadians),
                    a.Center.Y + radius * Math.Sin(endRadians)),
                minX, minY, maxX, maxY)

                ' Include cardinal points only if they
                ' lie on the actual arc sweep.
                For Each cardinal As Double In
                New Double() {0.0, 90.0, 180.0, 270.0}

                    Dim sweep As Double
                    Dim distance As Double

                    If a.IsClockwise Then

                        sweep =
                        (startAngle - endAngle + 360.0) Mod 360.0

                        distance =
                        (startAngle - cardinal + 360.0) Mod 360.0

                    Else

                        sweep =
                        (endAngle - startAngle + 360.0) Mod 360.0

                        distance =
                        (cardinal - startAngle + 360.0) Mod 360.0

                    End If

                    If distance <= sweep + 0.0000001 Then

                        Dim radians As Double =
                        cardinal * Math.PI / 180.0

                        UpdateBounds(
                        New PointD(
                            a.Center.X + radius * Math.Cos(radians),
                            a.Center.Y + radius * Math.Sin(radians)),
                        minX, minY, maxX, maxY)

                    End If

                Next

            End If

        Next

        If minX = Double.MaxValue Then
            Return RectangleD.Empty
        End If

        Return RectangleD.FromLTRB(
        minX,
        minY,
        maxX,
        maxY)

    End Function

    Public Shared Function GetGeoBounds(
    entities As IEnumerable(Of GeoEntity)) As RectangleF

        If entities Is Nothing Then Return RectangleF.Empty

        Dim minX As Single = Single.MaxValue
        Dim minY As Single = Single.MaxValue
        Dim maxX As Single = Single.MinValue
        Dim maxY As Single = Single.MinValue

        For Each entity As GeoEntity In entities

            If entity Is Nothing Then Continue For

            If TypeOf entity Is GeoLine Then

                Dim line = DirectCast(entity, GeoLine)

                UpdateBounds(
                New PointF(CSng(line.StartPoint.X),
                           CSng(line.StartPoint.Y)),
                minX, minY, maxX, maxY)

                UpdateBounds(
                New PointF(CSng(line.EndPoint.X),
                           CSng(line.EndPoint.Y)),
                minX, minY, maxX, maxY)

            ElseIf TypeOf entity Is GeoCircle Then

                Dim circle = DirectCast(entity, GeoCircle)
                Dim r As Double = Math.Abs(circle.Radius)

                UpdateBounds(
                New PointF(CSng(circle.Center.X - r),
                           CSng(circle.Center.Y - r)),
                minX, minY, maxX, maxY)

                UpdateBounds(
                New PointF(CSng(circle.Center.X + r),
                           CSng(circle.Center.Y + r)),
                minX, minY, maxX, maxY)

            ElseIf TypeOf entity Is GeoArc Then

                Dim arc = DirectCast(entity, GeoArc)

                Dim radius As Double = Math.Abs(arc.Radius)

                Dim startAngle As Double =
                arc.StartAngle Mod 360.0

                Dim endAngle As Double =
                arc.EndAngle Mod 360.0

                If startAngle < 0 Then startAngle += 360.0
                If endAngle < 0 Then endAngle += 360.0

                ' Include the actual arc endpoints.
                UpdateBounds(
                New PointF(CSng(arc.StartPoint.X),
                           CSng(arc.StartPoint.Y)),
                minX, minY, maxX, maxY)

                UpdateBounds(
                New PointF(CSng(arc.EndPoint.X),
                           CSng(arc.EndPoint.Y)),
                minX, minY, maxX, maxY)

                ' Include cardinal points within the arc sweep.
                For Each cardinal As Double In
                New Double() {0.0, 90.0, 180.0, 270.0}

                    Dim sweep As Double
                    Dim distance As Double

                    If arc.IsClockwise Then

                        sweep =
                        (startAngle - endAngle + 360.0) Mod 360.0

                        distance =
                        (startAngle - cardinal + 360.0) Mod 360.0

                    Else

                        sweep =
                        (endAngle - startAngle + 360.0) Mod 360.0

                        distance =
                        (cardinal - startAngle + 360.0) Mod 360.0

                    End If

                    If distance <= sweep + 0.0000001 Then

                        Dim radians As Double =
                        cardinal * Math.PI / 180.0

                        UpdateBounds(
                        New PointF(
                            CSng(arc.Center.X +
                                 radius * Math.Cos(radians)),
                            CSng(arc.Center.Y +
                                 radius * Math.Sin(radians))),
                        minX, minY, maxX, maxY)

                    End If

                Next

            ElseIf TypeOf entity Is GeoPoint Then

                Dim point = DirectCast(entity, GeoPoint)

                UpdateBounds(
                New PointF(CSng(point.X), CSng(point.Y)),
                minX, minY, maxX, maxY)

            End If

        Next

        If minX = Single.MaxValue Then
            Return RectangleF.Empty
        End If

        Return RectangleF.FromLTRB(
        minX, minY, maxX, maxY)

    End Function

    Public Shared Function GetManufacturingBounds(
    features As IEnumerable(Of MachiningFeature),
    sheetXExtent As Double,
    sheetYExtent As Double) As RectangleF

        If features Is Nothing Then Return RectangleF.Empty

        Dim minX As Single = Single.MaxValue
        Dim minY As Single = Single.MaxValue
        Dim maxX As Single = Single.MinValue
        Dim maxY As Single = Single.MinValue

        For Each feature As MachiningFeature In features

            If feature Is Nothing Then Continue For

            If TypeOf feature Is HoleFeature Then

                Dim hole = DirectCast(feature, HoleFeature)

                UpdateBounds(
                New PointF(CSng(hole.X), CSng(hole.Y)),
                minX, minY, maxX, maxY)

            ElseIf TypeOf feature Is LineOfHolesFeature Then

                Dim row = DirectCast(feature, LineOfHolesFeature)

                For Each point As PointF In
                HolePatternGeometry.GetLineOfHolesPoints(
                    row,
                    sheetXExtent,
                    sheetYExtent)

                    UpdateBounds(
                    point,
                    minX, minY, maxX, maxY)

                Next

            ElseIf TypeOf feature Is ContourFeature Then

                Dim contour = DirectCast(feature, ContourFeature)

                If contour.Path Is Nothing Then Continue For

                Dim bounds As RectangleF = contour.Path.BoundingBox

                If Not bounds.IsEmpty Then

                    UpdateBounds(
                    New PointF(bounds.Left, bounds.Top),
                    minX, minY, maxX, maxY)

                    UpdateBounds(
                    New PointF(bounds.Right, bounds.Bottom),
                    minX, minY, maxX, maxY)

                End If

            End If

        Next

        If minX = Single.MaxValue Then
            Return RectangleF.Empty
        End If

        Return RectangleF.FromLTRB(
        minX, minY, maxX, maxY)

    End Function

    Private Shared Sub UpdateBounds(
    p As PointD,
    ByRef minX As Double,
    ByRef minY As Double,
    ByRef maxX As Double,
    ByRef maxY As Double)

        minX = Math.Min(minX, p.X)
        minY = Math.Min(minY, p.Y)
        maxX = Math.Max(maxX, p.X)
        maxY = Math.Max(maxY, p.Y)

    End Sub


    Private Shared Sub UpdateBounds(
    p As PointF,
    ByRef minX As Single,
    ByRef minY As Single,
    ByRef maxX As Single,
    ByRef maxY As Single)

        minX = Math.Min(minX, p.X)
        minY = Math.Min(minY, p.Y)
        maxX = Math.Max(maxX, p.X)
        maxY = Math.Max(maxY, p.Y)

    End Sub

End Class
