
Imports System.Drawing
Public Structure PointD

    Public ReadOnly Property X As Double
    Public ReadOnly Property Y As Double

    Public Sub New(x As Double, y As Double)

        Me.X = x
        Me.Y = y

    End Sub

    Public Function ToPointF() As PointF

        Return New PointF(
            CSng(X),
            CSng(Y))

    End Function

End Structure


Public Structure RectangleD

        Private ReadOnly _hasValue As Boolean

        Public ReadOnly Property X As Double
        Public ReadOnly Property Y As Double
        Public ReadOnly Property Width As Double
        Public ReadOnly Property Height As Double

        Public Sub New(
            x As Double,
            y As Double,
            width As Double,
            height As Double)

            Me.X = x
            Me.Y = y
            Me.Width = width
            Me.Height = height

            _hasValue = True

        End Sub

        Public ReadOnly Property Left As Double
            Get
                Return X
            End Get
        End Property

        Public ReadOnly Property Top As Double
            Get
                Return Y
            End Get
        End Property

        Public ReadOnly Property Right As Double
            Get
                Return X + Width
            End Get
        End Property

        Public ReadOnly Property Bottom As Double
            Get
                Return Y + Height
            End Get
        End Property

        Public ReadOnly Property IsEmpty As Boolean
            Get
                Return Not _hasValue
            End Get
        End Property

        Public Shared ReadOnly Property Empty As RectangleD
            Get
                Return New RectangleD()
            End Get
        End Property

        Public Shared Function FromLTRB(
            left As Double,
            top As Double,
            right As Double,
            bottom As Double) As RectangleD

            Return New RectangleD(
                left,
                top,
                right - left,
                bottom - top)

        End Function

        Public Function ToRectangleF() As RectangleF

            If IsEmpty Then Return RectangleF.Empty

            Return New RectangleF(
                CSng(X),
                CSng(Y),
                CSng(Width),
                CSng(Height))

        End Function

    End Structure

