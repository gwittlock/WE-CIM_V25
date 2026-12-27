Imports FabV25_WIN8.ToolShapes

Public Class PathSegmentMapper

    Public Shared Function ToRecord(
        segment As IPathSegment) As PathSegmentRecord

        If segment Is Nothing Then
            Throw New ArgumentNullException(NameOf(segment))
        End If

        If TypeOf segment Is LineSegment2D Then

            Dim line As LineSegment2D =
                DirectCast(segment, LineSegment2D)

            Return New PathSegmentRecord With {
                .SegmentType = PathSegmentType.Line,
                .StartX = line.StartPointD.X,
                .StartY = line.StartPointD.Y,
                .EndX = line.EndPointD.X,
                .EndY = line.EndPointD.Y
            }

        ElseIf TypeOf segment Is ArcSegment2D Then

            Dim arc As ArcSegment2D =
                DirectCast(segment, ArcSegment2D)

            Return New PathSegmentRecord With {
                .SegmentType = PathSegmentType.Arc,
                .CenterX = arc.CenterD.X,
                .CenterY = arc.CenterD.Y,
                .Radius = arc.Radius,
                .StartAngle = arc.StartAngle,
                .EndAngle = arc.EndAngle,
                .IsClockwise = arc.IsClockwise
            }

        Else

            Throw New NotSupportedException(
                "Unsupported path segment type: " &
                segment.GetType().FullName)

        End If

    End Function

    Public Shared Function FromRecord(
        record As PathSegmentRecord) As IPathSegment

        If record Is Nothing Then
            Throw New ArgumentNullException(NameOf(record))
        End If

        Select Case record.SegmentType

            Case PathSegmentType.Line

                Return New LineSegment2D(
                    New PointD(
                        record.StartX,
                        record.StartY),
                    New PointD(
                        record.EndX,
                        record.EndY))

            Case PathSegmentType.Arc

                Return New ArcSegment2D(
                    New PointD(
                        record.CenterX,
                        record.CenterY),
                    record.Radius,
                    record.StartAngle,
                    record.EndAngle,
                    record.IsClockwise)

            Case Else

                Throw New NotSupportedException(
                    "Unsupported path segment type: " &
                    record.SegmentType.ToString())

        End Select

    End Function

End Class