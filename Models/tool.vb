

Namespace WE_ENG_V25_0.Core.Models

    Public Class Tool
        Implements IGeoAssociation

        Public Property ID As Integer Implements IGeoAssociation.ID
        Public Property TypeID As Integer
        Public Property Description As String
        Private _attributes As New Dictionary(Of String, Object)(
       StringComparer.OrdinalIgnoreCase)

        <Newtonsoft.Json.JsonProperty(
            ObjectCreationHandling:=Newtonsoft.Json.ObjectCreationHandling.Replace)>
        Public Property Attributes As Dictionary(Of String, Object)

            Get
                Return _attributes
            End Get

            Set(value As Dictionary(Of String, Object))

                If value Is Nothing Then
                    _attributes = Nothing
                    Return
                End If

                Dim normalizedAttributes As New Dictionary(Of String, Object)(
                    StringComparer.OrdinalIgnoreCase)

                For Each attribute In value

                    Dim existingValue As Object = Nothing

                    If normalizedAttributes.TryGetValue(
                        attribute.Key, existingValue) Then

                        If Not Object.Equals(
                            existingValue, attribute.Value) Then

                            Throw New InvalidOperationException(
                                $"Tool ID {ID}: Conflicting values for attribute '{attribute.Key}'.")

                        End If

                        Continue For

                    End If

                    normalizedAttributes.Add(
                        attribute.Key,
                        attribute.Value)

                Next

                _attributes = normalizedAttributes

            End Set

        End Property

        <Newtonsoft.Json.JsonIgnore>
        Public ReadOnly Property Color As System.Drawing.Color
            Get

                If Attributes Is Nothing Then
                    Return System.Drawing.Color.White
                End If

                Dim colorValue As Object = Nothing

                If Attributes.TryGetValue("Color", colorValue) Then
                    Try
                        Return System.Drawing.ColorTranslator.FromOle(
                            Convert.ToInt32(colorValue))
                    Catch
                        Return System.Drawing.Color.White
                    End Try
                End If

                Return System.Drawing.Color.White

            End Get
        End Property

    End Class


    ' Tool Types
    Public Class ToolType
        Public Property ID As Integer
        Public Property Description As String
        Public Property Display As String
    End Class

    ' Tool Attribute Types
    Public Class ToolTypeAttribute
        Public Property ToolTypeID As Integer        ' ID of the Tool Type
        Public Property AttributeTypeID As Integer   ' ID of the Attribute (links to ToolAttributeType.ID)
    End Class


    ' Tool Type Attributes (maps ToolTypeID to ToolAttributeTypeID)
    Public Class ToolAttributeType
        Public Property ID As Integer
        Public Property Description As String    ' Display name
        Public Property Field As String           ' Dictionary / property key
        Public Property DataType As Integer       ' Lookup to datatype table
    End Class


    Public Class ToolSetup
        Public Property ID As Integer
        Public Property Description As String
        Public Property MachineID As Integer
        Public Shared Property ToolSetupMembers As List(Of ToolSetupMember)
        Public Property PreferredHorizontalCuttingToolID As Integer = 0
        Public Property PreferredVerticalCuttingToolID As Integer = 0
        Public Property OverHang As Double = 0.0
        Public Property ScallopHeight As Double = 0.0
        '  Public Property ToolSignatures As New List(Of ToolSignature)


        'Public Function GetToolByID(id As Integer) As Tool
        '    Return Tools.FirstOrDefault(Function(t) t.ID = id)
        'End Function

        Private Function NearlyEqualAngle(a As Double, b As Double) As Boolean
            Return Math.Abs(a - b) < 0.25
        End Function


        Public Function TryDecompose(profile As Polyline2D) As List(Of Integer)
            ' STUB — decomposition logic comes later
            Return Nothing
        End Function
    End Class

    Public Class ToolSetupMember
        Public Property ID As Integer           ' Unique ID for this mapping
        Public Property ToolSetupID As Integer  ' Which ToolSetup this belongs to
        Public Property StationID As Integer    ' Which Station this maps to
        Public Property ToolID As Integer       ' Tool assigned to the Station
        Public Property OrderID As Integer

        ' These come from ToolSetupMembers.json
        Public Property FixedStation As Boolean
        Public Property IndexAngle As Double
    End Class
    Public Class ToolSetupUDPValue
        Public Property ID As Integer
        Public Property ToolSetupID As Integer
        Public Property ToolSetupMemberID As Integer
        Public Property ParameterName As String
        Public Property Value As String
    End Class
End Namespace
