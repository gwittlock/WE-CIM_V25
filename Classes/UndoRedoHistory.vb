
Option Explicit On
Option Strict On

Imports System
Imports System.Collections.Generic

Public NotInheritable Class UndoRedoHistory

    Private ReadOnly _undoStack As New Stack(Of (
        Description As String,
        UndoAction As Func(Of Boolean),
        RedoAction As Func(Of Boolean)))

    Private ReadOnly _redoStack As New Stack(Of (
        Description As String,
        UndoAction As Func(Of Boolean),
        RedoAction As Func(Of Boolean)))

    Private _busy As Boolean

    Public ReadOnly Property CanUndo As Boolean
        Get
            Return Not _busy AndAlso _undoStack.Count > 0
        End Get
    End Property

    Public ReadOnly Property CanRedo As Boolean
        Get
            Return Not _busy AndAlso _redoStack.Count > 0
        End Get
    End Property

    Public ReadOnly Property UndoCount As Integer
        Get
            Return _undoStack.Count
        End Get
    End Property

    Public ReadOnly Property RedoCount As Integer
        Get
            Return _redoStack.Count
        End Get
    End Property

    Public ReadOnly Property IsBusy As Boolean
        Get
            Return _busy
        End Get
    End Property

    Public ReadOnly Property UndoDescription As String
        Get

            If _undoStack.Count = 0 Then
                Return String.Empty
            End If

            Return _undoStack.Peek().Description

        End Get
    End Property

    Public ReadOnly Property RedoDescription As String
        Get

            If _redoStack.Count = 0 Then
                Return String.Empty
            End If

            Return _redoStack.Peek().Description

        End Get
    End Property

    '====================================================
    ' Record a successfully completed edit.
    '
    ' The model has already been modified.
    ' Both restoration actions must be available.
    '====================================================

    Public Function RecordAppliedEdit(
        description As String,
        undoAction As Func(Of Boolean),
        redoAction As Func(Of Boolean)) As Boolean

        If _busy Then Return False

        If String.IsNullOrWhiteSpace(description) OrElse
           undoAction Is Nothing OrElse
           redoAction Is Nothing Then

            Return False

        End If

        _undoStack.Push(
            (description, undoAction, redoAction))

        ' A successful new operation invalidates Redo.

        _redoStack.Clear()

        Return True

    End Function

    '====================================================
    ' Undo the most recent operation.
    '====================================================

    Public Function Undo() As Boolean

        If Not CanUndo Then Return False

        Dim entry = _undoStack.Peek()

        _busy = True

        Try

            If Not entry.UndoAction.Invoke() Then
                Return False
            End If

            _undoStack.Pop()
            _redoStack.Push(entry)

            Return True

        Finally

            _busy = False

        End Try

    End Function

    '====================================================
    ' Redo the most recently undone operation.
    '====================================================

    Public Function Redo() As Boolean

        If Not CanRedo Then Return False

        Dim entry = _redoStack.Peek()

        _busy = True

        Try

            If Not entry.RedoAction.Invoke() Then
                Return False
            End If

            _redoStack.Pop()
            _undoStack.Push(entry)

            Return True

        Finally

            _busy = False

        End Try

    End Function

    '====================================================
    ' Reset history when replacing the production model.
    '====================================================

    Public Function Clear() As Boolean

        If _busy Then Return False

        _undoStack.Clear()
        _redoStack.Clear()

        Return True

    End Function

End Class
