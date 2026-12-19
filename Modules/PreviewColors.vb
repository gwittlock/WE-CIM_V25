Imports System.Drawing

Public Module PreviewColors
    Private Function ColorFromHsl(
    hue As Double,
    saturation As Double,
    lightness As Double) As Color

        ' Normalize hue to the range 0 through 360.
        hue = ((hue Mod 360.0R) + 360.0R) Mod 360.0R

        saturation = Math.Max(0.0R, Math.Min(1.0R, saturation))
        lightness = Math.Max(0.0R, Math.Min(1.0R, lightness))

        Dim chroma As Double =
            (1.0R - Math.Abs(2.0R * lightness - 1.0R)) *
            saturation

        Dim hueSection As Double = hue / 60.0R

        Dim x As Double =
            chroma *
            (1.0R - Math.Abs((hueSection Mod 2.0R) - 1.0R))

        Dim m As Double = lightness - chroma / 2.0R

        Dim r As Double
        Dim g As Double
        Dim b As Double

        Select Case hueSection

            Case Is < 1.0R
                r = chroma
                g = x
                b = 0.0R

            Case Is < 2.0R
                r = x
                g = chroma
                b = 0.0R

            Case Is < 3.0R
                r = 0.0R
                g = chroma
                b = x

            Case Is < 4.0R
                r = 0.0R
                g = x
                b = chroma

            Case Is < 5.0R
                r = x
                g = 0.0R
                b = chroma

            Case Else
                r = chroma
                g = 0.0R
                b = x

        End Select

        Dim red As Integer =
            CInt(Math.Round((r + m) * 255.0R))

        Dim green As Integer =
            CInt(Math.Round((g + m) * 255.0R))

        Dim blue As Integer =
            CInt(Math.Round((b + m) * 255.0R))

        Return Color.FromArgb(
            Math.Max(0, Math.Min(255, red)),
            Math.Max(0, Math.Min(255, green)),
            Math.Max(0, Math.Min(255, blue)))

    End Function

    Public Function GetPreviewColors(
    selectedColor As Color) As (
        Target As Color,
        Intersector As Color,
        Marker As Color)

        ' Provide a default for an unusable color.
        If selectedColor.IsEmpty OrElse
           selectedColor.A = 0 Then

            selectedColor = Color.Cyan

        End If

        ' Preserve the selected RGB values, but use full opacity.
        Dim targetColor As Color =
            Color.FromArgb(
                selectedColor.R,
                selectedColor.G,
                selectedColor.B)

        Dim hue As Double = targetColor.GetHue()
        Dim saturation As Double = targetColor.GetSaturation()
        Dim lightness As Double = targetColor.GetBrightness()

        ' Ensure the derived colors have sufficient saturation.
        saturation = Math.Max(0.75R, saturation)

        ' Prevent derived colors from becoming excessively
        ' dark or excessively light.
        lightness = Math.Max(0.4R, Math.Min(0.6R, lightness))

        Dim intersectorColor As Color =
            ColorFromHsl(
                hue + 120.0R,
                saturation,
                lightness)

        Dim markerColor As Color =
            ColorFromHsl(
                hue - 120.0R,
                saturation,
                lightness)

        Return (
            targetColor,
            intersectorColor,
            markerColor)

    End Function

    Public Sub TestPreviewColors()

        Dim passed As Integer = 0
        Dim failed As Integer = 0

        Dim check As Action(Of Boolean, String) =
            Sub(condition As Boolean, description As String)

                If condition Then

                    passed += 1

                Else

                    failed += 1

                    System.Diagnostics.Debug.WriteLine(
                        "FAIL: " & description)

                End If

            End Sub

        Dim testCases As (
            Selected As Color,
            Intersector As Color,
            Marker As Color)() = {
            (Color.Red, Color.Lime, Color.Blue),
            (Color.Yellow, Color.Cyan, Color.Magenta),
            (Color.Lime, Color.Blue, Color.Red),
            (Color.Cyan, Color.Magenta, Color.Yellow),
            (Color.Blue, Color.Red, Color.Lime),
            (Color.Magenta, Color.Yellow, Color.Cyan)
        }

        ' Test the six primary and secondary RGB colors.
        For Each testCase In testCases

            Dim palette = GetPreviewColors(testCase.Selected)

            check(
                palette.Target.ToArgb() =
                testCase.Selected.ToArgb(),
                testCase.Selected.Name & " target")

            check(
                palette.Intersector.ToArgb() =
                testCase.Intersector.ToArgb(),
                testCase.Selected.Name & " intersector")

            check(
                palette.Marker.ToArgb() =
                testCase.Marker.ToArgb(),
                testCase.Selected.Name & " marker")

        Next

        ' Test neutral and custom RGB colors.
        Dim additionalColors As Color() = {
            Color.Black,
            Color.White,
            Color.Gray,
            Color.DarkGray,
            Color.LightGray,
            Color.FromArgb(128, 64, 32),
            Color.FromArgb(12, 180, 215),
            Color.FromArgb(250, 240, 230),
            Color.FromArgb(5, 10, 15),
            Color.FromArgb(128, 255, 0, 0)
        }

        For Each testColor As Color In additionalColors

            Dim palette = GetPreviewColors(testColor)

            Dim expectedTarget As Color =
                Color.FromArgb(
                    testColor.R,
                    testColor.G,
                    testColor.B)

            check(
                palette.Target.ToArgb() =
                expectedTarget.ToArgb(),
                testColor.Name & " target RGB preserved")

            check(
                palette.Target.A = 255 AndAlso
                palette.Intersector.A = 255 AndAlso
                palette.Marker.A = 255,
                testColor.Name & " full opacity")

            check(
                palette.Target.ToArgb() <>
                palette.Intersector.ToArgb(),
                testColor.Name & " target/intersector distinct")

            check(
                palette.Target.ToArgb() <>
                palette.Marker.ToArgb(),
                testColor.Name & " target/marker distinct")

            check(
                palette.Intersector.ToArgb() <>
                palette.Marker.ToArgb(),
                testColor.Name & " intersector/marker distinct")

        Next

        ' Test default palette fallback.
        Dim invalidColors As Color() = {
            Color.Empty,
            Color.Transparent,
            Color.FromArgb(0, 255, 0, 0)
        }

        For Each invalidColor As Color In invalidColors

            Dim palette = GetPreviewColors(invalidColor)

            check(
                palette.Target.ToArgb() =
                Color.Cyan.ToArgb(),
                "Invalid color fallback target")

            check(
                palette.Intersector.ToArgb() =
                Color.Magenta.ToArgb(),
                "Invalid color fallback intersector")

            check(
                palette.Marker.ToArgb() =
                Color.Yellow.ToArgb(),
                "Invalid color fallback marker")

        Next

        System.Diagnostics.Debug.WriteLine(
            "========================================")

        System.Diagnostics.Debug.WriteLine(
            "PREVIEW COLOR TEST SUMMARY")

        System.Diagnostics.Debug.WriteLine(
            $"Passed: {passed}")

        System.Diagnostics.Debug.WriteLine(
            $"Failed: {failed}")

        System.Diagnostics.Debug.WriteLine(
            $"Total:  {passed + failed}")

        System.Diagnostics.Debug.WriteLine(
            "========================================")

    End Sub


End Module