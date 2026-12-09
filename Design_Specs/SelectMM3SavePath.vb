' Replace the existing SelectMM3SavePath function in frmMain.vb.
Private Function SelectMM3SavePath(
    Optional suggestedPath As String = Nothing) As String

    ' A new MM3 model imported from DXF uses the source filename
    ' as a suggestion only. Existing MM3 paths take precedence.
    If String.IsNullOrWhiteSpace(suggestedPath) AndAlso
       Not String.IsNullOrWhiteSpace(_selectedDxfPath) Then

        suggestedPath =
            System.IO.Path.GetFileNameWithoutExtension(
                _selectedDxfPath) & ".mm3"

    End If

    With dlgFileSaveDialog
        .Title = "Save WE-CIM Model"
        .FilterIndex = 1
        .DefaultExt = "mm3"
        .AddExtension = True
        .FileName = If(suggestedPath, String.Empty)
    End With

    If dlgFileSaveDialog.ShowDialog(Me) <> DialogResult.OK Then
        Return Nothing
    End If

    Return dlgFileSaveDialog.FileName

End Function
