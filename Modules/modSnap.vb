Imports FabV25_WIN8.CadEntity



Module modSnap
    Public Enum SnapType
        None
        Endpoint
        Midpoint
        Center
        Intersection
        Quadrant
    End Enum
    Public Structure SnapResult

        Public Type As SnapType
        Public WorldPointD As PointD
        Public Entity As GeoEntity
        Public Distance As Double

    End Structure


End Module
