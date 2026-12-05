Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Linq

Namespace ToolShapes

    ' Stage 3: Exercise the production constructors directly.
    ' This is a test-only tolerance; it does not change AutoTool settings.
    Public Module ToolShapePrecisionTests

        Public Sub TestStage3ToolShapes()

            Debug.WriteLine("===== STAGE 3 TOOL SHAPE PRECISION TEST =====")

            Dim passed As Integer = 0
            Dim failed As Integer = 0

            Dim check As Action(Of String, Boolean) =
                Sub(description, success)
                    If success Then
                        passed += 1
                    Else
                        failed += 1
                    End If
                    Debug.WriteLine($"{If(success, "PASS", "FAIL")} | {description}")
                End Sub

            ' Deliberately use dimensions that cannot be represented
            ' accurately as Single values.
            Dim r As Double = 0.250123456
            Dim web As Double = 0.250234567
            Dim overall As Double = 1.500345678
            Dim corner As New CornerRadiusToolShape(r, web, overall)

            CheckProfile("Corner radius", corner, 16, 4, overall, overall, False, check)
            CheckNear("Corner radius - radius property", r, corner.Radius, check)
            CheckNear("Corner radius - overall width property", overall, corner.Width, check)
            CheckNear("Corner radius - physical web", web,
                      corner.CuttingProfile.Segments.First().Length, check)

            Dim diameter As Double = 0.750123456
            Dim singleWidth As Double = 0.437512345
            Dim singleD As New SingleDToolShape(diameter, singleWidth)

            CheckProfile("Single D", singleD, 2, 1, diameter, singleWidth, False, check)
            CheckNear("Single D - diameter property", diameter, singleD.Diameter, check)
            CheckNear("Single D - width property", singleWidth, singleD.Width, check)
            Dim flat As LineSegment2D = singleD.CuttingProfile.Segments.OfType(Of LineSegment2D)().Single()
            CheckNear("Single D - bottom flat Y", diameter / 2.0 - singleWidth, flat.StartPointD.Y, check)
            CheckNear("Single D - horizontal flat", flat.StartPointD.Y, flat.EndPointD.Y, check)

            Dim doubleDiameter As Double = 0.640123456
            Dim doubleWidth As Double = 0.375234567
            Dim doubleD As New DoubleDToolShape(doubleDiameter, doubleWidth)

            CheckProfile("Double D", doubleD, 4, 2, doubleDiameter, doubleWidth, False, check)
            CheckNear("Double D - diameter property", doubleDiameter, doubleD.Diameter, check)
            CheckNear("Double D - width property", doubleWidth, doubleD.Width, check)
            Dim flats = doubleD.CuttingProfile.Segments.OfType(Of LineSegment2D)().ToList()
            CheckNear("Double D - upper flat", doubleWidth / 2.0, flats(0).StartPointD.Y, check)
            CheckNear("Double D - lower flat", -doubleWidth / 2.0, flats(1).StartPointD.Y, check)

            Dim across As Double = 0.750234567
            Dim hexShape As New HexagonToolShape(across)

            CheckProfile("Hexagon", hexShape, 6, 0, 2.0 * across / Math.Sqrt(3.0), across, False, check)
            CheckNear("Hexagon - across flats property", across, hexShape.AcrossFlats, check)
            CheckNear("Hexagon - side length", across / Math.Sqrt(3.0), hexShape.SideLength, check)
            For Each side As IPathSegment In hexShape.CuttingProfile.Segments
                CheckNear("Hexagon - equal side", across / Math.Sqrt(3.0), side.Length, check)
            Next

            Dim keyLength As Double = 1.343123456
            Dim major As Double = 0.250234567
            Dim minor As Double = 0.093345678
            Dim keyShape As New KeyholeToolShape(keyLength, major, minor)

            CheckProfile("Keyhole", keyShape, 4, 2, keyLength, major, True, check)
            CheckNear("Keyhole - length property", keyLength, keyShape.Length, check)
            CheckNear("Keyhole - major diameter", major, keyShape.MajorDiameter, check)
            CheckNear("Keyhole - minor diameter", minor, keyShape.MinorDiameter, check)
            Dim keyArcs = keyShape.CuttingProfile.Segments.OfType(Of ArcSegment2D)().ToList()
            check("Keyhole - major end is on left", keyArcs(1).CenterD.X < keyArcs(0).CenterD.X)
            CheckNear("Keyhole - small end semicircle", Math.PI * minor / 2.0, keyArcs(0).Length, check)

            Dim trapLength As Double = 2.000123456
            Dim trapWidth As Double = 1.000234567
            Dim trapAngle As Double = 60.0
            Dim sharp As New TrapezoidToolShape(trapLength, trapWidth, trapAngle, 0.0)

            CheckProfile("Sharp trapezoid", sharp, 4, 0, trapLength, trapWidth, False, check)
            CheckNear("Sharp trapezoid - length property", trapLength, sharp.Length, check)
            CheckNear("Sharp trapezoid - width property", trapWidth, sharp.Width, check)
            CheckNear("Sharp trapezoid - angle property", trapAngle, sharp.Angle, check)

            Dim fillet As Double = 0.050123456
            Dim rounded As New TrapezoidToolShape(trapLength, trapWidth, trapAngle, fillet)

            ' Existing trapezoid convention: length is the virtual sharp
            ' base dimension, not the finished rounded bounding-box width.
            Dim finishedLength As Double = trapLength -
                2.0 * fillet * (1.0 / Math.Tan(trapAngle * Math.PI / 360.0) - 1.0)

            CheckProfile("Rounded trapezoid", rounded, 8, 4, finishedLength, trapWidth, False, check)
            CheckNear("Rounded trapezoid - length property", finishedLength, rounded.Length, check)
            CheckNear("Rounded trapezoid - width property", trapWidth, rounded.Width, check)
            CheckNear("Rounded trapezoid - angle property", trapAngle, rounded.Angle, check)

            For Each arc As ArcSegment2D In rounded.CuttingProfile.Segments.OfType(Of ArcSegment2D)()
                CheckNear("Rounded trapezoid - fillet radius", fillet, arc.Radius, check)
                check("Rounded trapezoid - minor arc", arc.Length < Math.PI * fillet)
            Next

            Debug.WriteLine("------------------------------------")
            Debug.WriteLine($"Passed: {passed}")
            Debug.WriteLine($"Failed: {failed}")
            Debug.WriteLine("====================================")

        End Sub

        Private Sub CheckProfile(
            description As String,
            shape As ToolShape,
            segmentCount As Integer,
            arcCount As Integer,
            expectedX As Double,
            expectedY As Double,
            clockwise As Boolean,
            check As Action(Of String, Boolean))

            Dim profile As IPath2D = shape.CuttingProfile
            Dim segments As List(Of IPathSegment) = profile.Segments.ToList()

            check(description & " - closed", profile.IsClosed)
            check(description & " - segment count", segments.Count = segmentCount)
            Dim arcs = segments.OfType(Of ArcSegment2D)().ToList()
            check(description & " - arc count", arcs.Count = arcCount)
            CheckNear(description & " - X extent", expectedX, profile.BoundingBoxD.Width, check)
            CheckNear(description & " - Y extent", expectedY, profile.BoundingBoxD.Height, check)

            For i As Integer = 0 To segments.Count - 1
                Dim a As IPathSegment = segments(i)
                Dim b As IPathSegment = segments((i + 1) Mod segments.Count)
                Dim dx As Double = a.EndPointD.X - b.StartPointD.X
                Dim dy As Double = a.EndPointD.Y - b.StartPointD.Y

                CheckNear($"{description} - junction {i}", 0.0, Math.Sqrt(dx * dx + dy * dy), check)
                check($"{description} - segment {i} positive length",
                      a.Length > 0.0 AndAlso Not Double.IsInfinity(a.Length))
            Next

            For Each arc As ArcSegment2D In arcs
                check(description & " - arc direction", arc.IsClockwise = clockwise)
            Next

        End Sub

        Private Sub CheckNear(
            description As String,
            expected As Double,
            actual As Double,
            check As Action(Of String, Boolean))

            Const testTolerance As Double = 0.0000000001
            check($"{description} | Expected={expected:F12} | Actual={actual:F12}",
                  Math.Abs(expected - actual) <= testTolerance)

        End Sub

    End Module

End Namespace
