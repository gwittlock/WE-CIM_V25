
Imports System.Data.OleDb
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports System.IO
Imports System.Linq


' IxMilia DXF imports
Imports IxMilia.Dxf
Imports IxMilia.Dxf.Entities
Imports FabV25_WIN8.AppData
Imports FabV25_WIN8.ImportedEntity
Imports FabV25_WIN8.CamBuilder
Imports FabV25_WIN8.dxfImporter
Imports FabV25_WIN8.DrawableEntity

Imports FabV25_WIN8.CamEntity
Imports System.Runtime.CompilerServices
Imports FabV25_WIN8.AutoPunchingEngine
Imports FabV25_WIN8.WE_ENG_V25_0.Core.Models
Imports FabV25_WIN8.LayerDefinition
Imports FabV25_WIN8.MachineDefinition
Imports FabV25_WIN8.MaterialWrapper.Material
Imports FabV25_WIN8.WorkZone
Imports FabV25_WIN8.MachineEnvelope
Imports FabV25_WIN8.WorkZoneFactory
Imports FabV25_WIN8.modView
Imports FabV25_WIN8.ToolShapes


Public Module modFile

    Public loadTimer As Stopwatch
    Public _hotSpotManager As HotSpotManager

    Public _sceneReady As Boolean = False
    Public _visibleEntities As List(Of CadEntity) = Nothing

    ' Holds the currently selected LayerSetup object
    Public _selectedLayerSetup As layersetup
    Public _selectedToolSetup As ToolSetup
    Public _selectedMachine As Machine
    Public _selectedMaterial As MaterialSheet
    Private m_FileName As String

    Public CurrentJob As JobContext
    Public CurrentProductionJob As Job
    Public _importedEntities As List(Of ImportedEntity)

    ' Store all loaded CAD entities
    Public _cadEntities As List(Of CadEntity)

    ' Optional: layer color resolver
    Public _layerResolver As LayerColorResolver


    Public _DoDrawUI As Boolean = False

    Public PendingCustomerName As String
    Public PendingOrderPO As String
    Public PendingDueDate As Object



    Public Function PrePareUI(
    sFilename As String,
    candidateLayerSetup As AppData.layersetup,
    candidateToolSetupID As Integer,
    candidateMachineID As Integer,
    candidateLayerSetupID As Integer,
    candidateMaterialID As Integer,
    candidateMaterialTypeID As Integer,
    candidateCustomerName As String,
    candidateOrderPO As String,
    candidateDueDate As Object,
ByRef initialLayer As Layer) As Boolean

        '============================================================
        ' Validate Layer Setup
        '============================================================
        If candidateLayerSetup Is Nothing Then

            MessageBox.Show(
            "Unable to load the selected layer setup.",
            "Layer Setup",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return False

        End If


        Dim productionSheet As JobSheet = Nothing
        Dim candidateJob As Job = Nothing
        Dim candidateContext As JobContext = Nothing
        Dim candidateTransform As ViewTransform
        Dim machineDef As MachineDefinition = Nothing

        Dim candidateCadEntities As List(Of CadEntity) = Nothing
        Dim candidateVisibleEntities As List(Of CadEntity) = Nothing
        Dim importedPart As Part = Nothing

        '============================================================
        ' Construct Candidate Production Job
        '============================================================



        Try

            If Not InitializeProductionJob(
            productionSheet,
            machineDef,
            candidateJob,
            candidateContext,
            candidateTransform,
            candidateMachineID,
            candidateToolSetupID,
            candidateLayerSetupID,
            candidateMaterialID,
            candidateMaterialTypeID,
            candidateCustomerName,
            candidateOrderPO,
            candidateDueDate) Then

                Return False

            End If

            '============================================================
            ' Import DXF
            '============================================================
            candidateCadEntities = DxfImport.ImportDxf(sFilename)

            '============================================================
            ' Validate Imported Geometry
            '============================================================
            If candidateCadEntities Is Nothing OrElse
    candidateCadEntities.Count = 0 Then

                Throw New InvalidDataException(
        "The selected DXF file contains no supported geometry.")

            End If

            candidateVisibleEntities = candidateCadEntities.ToList()

            ''============================================================
            '' Normalize CAD Geometry to Sheet
            ''============================================================
            'NormalizeCadToSheet(
            'candidateCadEntities,
            'productionSheet.Length,
            'productionSheet.Width)
            '============================================================
            ' Native Part Geometry Conversion
            '============================================================
            Dim rejectedClosedProfiles As List(Of GeoProfile) = Nothing

            importedPart = PartGeometryBuilder.CreatePartGeometry(
    candidateCadEntities,
    candidateLayerSetup,
    rejectedClosedProfiles)

            '============================================================
            ' Validate Converted Part
            '============================================================
            If importedPart Is Nothing OrElse
    importedPart.Geometry Is Nothing Then

                Throw New InvalidDataException(
        "Unable to create Part Geometry from the selected DXF.")

            End If

            '============================================================
            ' Confirm Empty Part
            '============================================================
            If importedPart.Geometry.Count = 0 Then

                Dim result As DialogResult = MessageBox.Show(
        "No Part Geometry remains after applying the selected " &
        "Layer Setup and geometry processing." &
        Environment.NewLine & Environment.NewLine &
        "Do you want to continue with an empty Part?",
        "DXF Import",
        MessageBoxButtons.YesNo,
        MessageBoxIcon.Warning,
        MessageBoxDefaultButton.Button2)

                If result <> DialogResult.Yes Then

                    Return False

                End If

            End If

            '============================================================
            ' Classify Part Profiles
            '============================================================
            Dim profileClassifications As Dictionary(
            Of GeoProfile, GeoProfileClassification) =
            PartGeometryBuilder.ClassifyGeoProfiles(
                importedPart.GeoProfiles,
                candidateLayerSetup.GapTolerance,
                rejectedClosedProfiles)

            '============================================================
            ' Round Punch AutoTool
            '============================================================
            ProcessRoundPunchAutoTool(
            importedPart,
            machineDef,
            candidateToolSetupID,
            candidateLayerSetup)

            '============================================================
            ' Non-Round Standard Shape Exact Match AutoTool
            '============================================================
            ' Share source entity tracking across standard and CTG passes.
            ' Non-round holes may represent multiple source geometry entities.
            Dim tooledInsideEntityIDs As New HashSet(Of Integer)(
                importedPart.Features.OfType(Of HoleFeature)().
                    Select(Function(h) h.SourceGeometryID))

            ProcessStandardShapeAutoTool(
                importedPart,
                profileClassifications,
                candidateToolSetupID,
                candidateLayerSetup, machineDef,
                tooledInsideEntityIDs)

            '============================================================
            ' CTG Exact Match AutoTool (Custom and Forming only)
            '============================================================
            ProcessCtgShapeAutoTool(
                importedPart,
                profileClassifications,
                candidateToolSetupID,
                candidateLayerSetup, machineDef,
                tooledInsideEntityIDs)

            '============================================================
            ' Initialize Preferred AutoTool
            '============================================================
            Dim preferredContext As PreferredAutoToolContext =
            InitializePreferredAutoTools(candidateToolSetupID)

            '============================================================
            ' Track Successfully Tooled Exterior Geometry
            '============================================================
            '============================================================
            ' Track Successfully Tooled Exterior Geometry
            '============================================================
            Dim tooledExteriorEntityIDs As New HashSet(Of Integer)

            '============================================================
            ' Preferred Horizontal AutoTool
            '============================================================
            ProcessHorizontalAutoTool(
            importedPart,
            preferredContext,
            profileClassifications,
            candidateLayerSetup,
            tooledExteriorEntityIDs)

            '============================================================
            ' Preferred Vertical AutoTool
            '============================================================
            ProcessVerticalAutoTool(
                importedPart,
                preferredContext,
                profileClassifications,
                candidateLayerSetup,
                tooledExteriorEntityIDs)

            '============================================================
            ' Report Successfully Tooled Exterior Geometry
            '============================================================
            Debug.WriteLine(
                "Preferred AutoTool - Successfully Tooled Exterior Entities: " &
                tooledExteriorEntityIDs.Count)

            For Each entityID As Integer In tooledExteriorEntityIDs

                Debug.WriteLine(
        "    Tooled Exterior Entity ID=" & entityID)

            Next

#If False Then
            '============================================================
            ' Identify Remaining Exterior Geometry
            '============================================================
            Dim remainingExteriorCount As Integer = 0

            Dim roundLinearCandidates As New List(Of ContourFeature)

            Dim effectiveRoundHits As New Dictionary(
    Of ContourFeature, List(Of PointF))

            Dim roundCandidateHits As New Dictionary(
    Of ContourFeature, List(Of PointF))

            Dim roundCandidateSourceIDs As New Dictionary(
    Of ContourFeature, HashSet(Of Integer))

            Dim roundCandidateDirectives As New Dictionary(
    Of ContourFeature, AppData.Directive)

            Dim roundCandidateReversed As New Dictionary(
    Of ContourFeature, Boolean)

            Dim roundSingleHitCandidates As New Dictionary(
    Of Integer, (ToolSetupMemberID As Integer,
                 DirectiveID As Integer,
                 Location As PointF))

            '============================================================
            ' Retrieve AutoTool Helper Parameters
            '============================================================

            Dim activeAutoToolSetup As ToolSetup =
    AppData.ToolSetups.FirstOrDefault(
        Function(ts) ts.ID = candidateToolSetupID)

            If activeAutoToolSetup IsNot Nothing Then

                Debug.WriteLine(
        $"AutoTool Helpers | " &
        $"OverHang={activeAutoToolSetup.OverHang:F4} | " &
        $"ScallopHeight={activeAutoToolSetup.ScallopHeight:F4}")

            Else

                Debug.WriteLine("AutoTool Helpers | Tool Setup not found")

            End If

            For Each profile As GeoProfile In importedPart.GeoProfiles

                If profile Is Nothing OrElse
        Not profile.IsClosed Then Continue For

                Dim classification As GeoProfileClassification

                If Not profileClassifications.TryGetValue(
        profile, classification) Then Continue For

                If classification <> GeoProfileClassification.Outside Then
                    Continue For
                End If


                For Each segment As GeoProfileSegment In profile.Segments

                    If segment.Entity Is Nothing Then Continue For

                    If tooledExteriorEntityIDs.Contains(
            segment.Entity.ID) Then Continue For

                    remainingExteriorCount += 1

                    Dim camLayer As Layer = TryCast(segment.Entity.Association, Layer)

                    If camLayer Is Nothing Then Continue For

                    Dim directive = PartGeometryBuilder.FindDirectiveByCAMLayer(camLayer.Name, candidateLayerSetup)

                    If directive Is Nothing Then Continue For

                    Dim fallbackMember As ToolSetupMember = ResolveDesignatedStationMember(directive.Station, candidateToolSetupID)

                    If fallbackMember IsNot Nothing Then

                        Dim fallbackTool As Tool = Nothing
                        Dim fallbackShape As ToolShapes.ToolShape = Nothing

                        If ToolShapeResolver.TryResolve(
        fallbackMember.ID,
        fallbackTool,
        fallbackShape) Then

                            Debug.WriteLine(
            "Fallback Tool Resolved: " &
            fallbackTool.Description &
            " | TypeID=" & fallbackTool.TypeID &
            " | Shape=" & fallbackShape.GetType().Name)


                            ' Circular display geometry is not a round punch.
                            ' Tap, Drill and Center Punch must never participate in AutoTool fallback.
                            Dim roundShape As ToolShapes.RoundToolShape =
                                If(fallbackTool.TypeID = 15,
                                   TryCast(fallbackShape, ToolShapes.RoundToolShape), Nothing)

                            Dim sourceLine As GeoLine =
                                TryCast(segment.Entity, GeoLine)

                            If roundShape IsNot Nothing AndAlso
                               sourceLine IsNot Nothing Then

                                Dim reverseProfileDirection As Boolean

                                If Not PartGeometryBuilder.TryResolveProfileDirection(
                                    profile,
                                    classification,
                                    directive,
                                    reverseProfileDirection) Then

                                    Debug.WriteLine(
                                        "Fallback direction resolution failed: " &
                                        sourceLine.ID)

                                    Continue For

                                End If

                                Dim resolvedCutSide As AppData.Directive.CutSideEnum

                                If Not PartGeometryBuilder.TryResolveProfileCutSide(
                                    profile,
                                    classification,
                                    directive,
                                    reverseProfileDirection,
                                    resolvedCutSide) Then

                                    Debug.WriteLine(
                                        "Fallback cut side resolution failed: " &
                                        sourceLine.ID)

                                    Continue For

                                End If

                                Dim reverseSegment As Boolean =
                                    segment.Reversed Xor reverseProfileDirection

                                Dim startPoint As GeoPoint =
                                    If(reverseSegment,
                                       sourceLine.EndPoint,
                                       sourceLine.StartPoint)

                                Dim endPoint As GeoPoint =
                                    If(reverseSegment,
                                       sourceLine.StartPoint,
                                       sourceLine.EndPoint)

                                If startPoint Is Nothing OrElse
                                   endPoint Is Nothing Then Continue For
                                Try

                                    Dim factory As New ManufacturingFeatureFactory()

                                    Dim candidate As ContourFeature =
        factory.CreateRoundPunchLinearContour(
            startPoint.X,
            startPoint.Y,
            endPoint.X,
            endPoint.Y,
            roundShape,
            resolvedCutSide,
            directive.Distance)

                                    candidate.ToolSetupMemberID = fallbackMember.ID

                                    If activeAutoToolSetup Is Nothing Then

                                        Debug.WriteLine(
            "Round fallback skipped: Tool Setup not found.")

                                        Continue For

                                    End If

                                    candidate.OverLap =
        factory.GetRoundPunchOverlap(
            roundShape,
            activeAutoToolSetup.ScallopHeight)

                                    Dim maximumAllowedFeed As Double =
        roundShape.EffectiveDiameter - candidate.OverLap

                                    Dim candidateSegment =
        candidate.Path.Segments.First()

                                    Dim hitPositions As List(Of PointF) =
        ToolShapes.Geometry2D.GetLinearNibbleHitPositions(
            candidateSegment.StartPoint,
            candidateSegment.EndPoint,
            roundShape.EffectiveDiameter,
            candidate.OverLap)

                                    If hitPositions.Count < 2 Then

                                        Throw New InvalidOperationException(
            "Linear round candidate requires multiple hits.")

                                    End If

                                    Dim maximumActualFeed As Double = 0.0

                                    For hitIndex As Integer = 1 To hitPositions.Count - 1

                                        Dim dx As Double =
            CDbl(hitPositions(hitIndex).X) -
            hitPositions(hitIndex - 1).X

                                        Dim dy As Double =
            CDbl(hitPositions(hitIndex).Y) -
            hitPositions(hitIndex - 1).Y

                                        Dim actualFeed As Double =
            Math.Sqrt(dx * dx + dy * dy)

                                        If Double.IsNaN(actualFeed) OrElse
           Double.IsInfinity(actualFeed) OrElse
           actualFeed <= 0.0 OrElse
           actualFeed > maximumAllowedFeed + 0.000001 Then

                                            Throw New InvalidOperationException(
                "Invalid round candidate nibble hit spacing.")

                                        End If

                                        maximumActualFeed =
            Math.Max(maximumActualFeed, actualFeed)

                                    Next

                                    '========================================================
                                    ' Register candidate only after successful hit validation.
                                    '========================================================

                                    roundCandidateSourceIDs.Add(
        candidate,
        New HashSet(Of Integer) From {sourceLine.ID})

                                    roundCandidateDirectives.Add(
        candidate, directive)

                                    roundCandidateReversed.Add(
        candidate, reverseProfileDirection)

                                    roundCandidateHits.Add(
        candidate, hitPositions)

                                    roundLinearCandidates.Add(candidate)

                                    '========================================================
                                    ' Candidate diagnostics
                                    '========================================================

                                    Debug.WriteLine(
        $"    Scallop Height: {activeAutoToolSetup.ScallopHeight:F4}" &
        $" | Maximum Feed: {maximumAllowedFeed:F4}" &
        $" | OverLap: {candidate.OverLap:F4}")

                                    Debug.WriteLine(
        $"    Nibble Hit Count: {hitPositions.Count}")

                                    Dim firstHit As PointF = hitPositions.First()
                                    Dim lastHit As PointF = hitPositions.Last()

                                    Debug.WriteLine(
        $"    First Hit: ({firstHit.X:F6}, {firstHit.Y:F6})" &
        $" | Last Hit: ({lastHit.X:F6}, {lastHit.Y:F6})")

                                    Debug.WriteLine(
        $"    Maximum Actual Feed: {maximumActualFeed:F6}")

                                    Debug.WriteLine(
        "ROUND FALLBACK CANDIDATE" &
        " | EntityID=" & sourceLine.ID &
        " | MemberID=" & fallbackMember.ID &
        " | CutSide=" & resolvedCutSide.ToString() &
        " | Distance=" & directive.Distance.ToString("F4"))

                                    Debug.WriteLine(
        $"    Source Start: ({startPoint.X:F4}, {startPoint.Y:F4})" &
        $" End: ({endPoint.X:F4}, {endPoint.Y:F4})")

                                    Debug.WriteLine(
        $"    Tool Start: ({candidateSegment.StartPoint.X:F4}, " &
        $"{candidateSegment.StartPoint.Y:F4})" &
        $" End: ({candidateSegment.EndPoint.X:F4}, " &
        $"{candidateSegment.EndPoint.Y:F4})")

                                Catch ex As Exception

                                    Debug.WriteLine(
        "Round fallback candidate failed: " &
        sourceLine.ID & " | " & ex.Message)

                                End Try

                            End If

                            ' Evaluate round punch arc compensation.
                            Dim sourceArc As GeoArc =
                                TryCast(segment.Entity, GeoArc)

                            If roundShape IsNot Nothing AndAlso
                               sourceArc IsNot Nothing Then

                                Dim reverseProfileDirection As Boolean

                                If Not PartGeometryBuilder.TryResolveProfileDirection(
                                    profile,
                                    classification,
                                    directive,
                                    reverseProfileDirection) Then

                                    Continue For

                                End If

                                Dim resolvedCutSide As AppData.Directive.CutSideEnum

                                If Not PartGeometryBuilder.TryResolveProfileCutSide(
                                    profile,
                                    classification,
                                    directive,
                                    reverseProfileDirection,
                                    resolvedCutSide) Then

                                    Continue For

                                End If

                                Dim reverseSegment As Boolean =
                                    segment.Reversed Xor reverseProfileDirection

                                Dim machiningClockwise As Boolean =
                                    sourceArc.IsClockwise Xor reverseSegment

                                Try

                                    Dim factory As New ManufacturingFeatureFactory()

                                    Dim compensatedRadius As Double =
                                        factory.GetRoundPunchCompensatedArcRadius(
                                            sourceArc.Radius,
                                            machiningClockwise,
                                            roundShape,
                                            resolvedCutSide,
                                            directive.Distance)

                                    Debug.WriteLine(
                                        "ROUND FALLBACK ARC CANDIDATE" &
                                        " | EntityID=" & sourceArc.ID &
                                        " | MemberID=" & fallbackMember.ID &
                                        " | Direction=" &
                                        If(machiningClockwise, "CW", "CCW") &
                                        " | CutSide=" & resolvedCutSide.ToString())

                                    Debug.WriteLine(
                                        $"    Source Radius: {sourceArc.Radius:F6}" &
                                        $" | Compensated Radius: {compensatedRadius:F6}")

                                    Const radiusTolerance As Double = 0.000001

                                    If Math.Abs(compensatedRadius) <= radiusTolerance Then

                                        roundSingleHitCandidates.Add(
                                            sourceArc.ID,
                                            (fallbackMember.ID,
                                             directive.ID,
                                             New PointF(
                                                 CSng(sourceArc.Center.X),
                                                 CSng(sourceArc.Center.Y))))

                                        Debug.WriteLine(
                                            $"    SINGLE HIT CANDIDATE: " &
                                            $"({sourceArc.Center.X:F4}, " &
                                            $"{sourceArc.Center.Y:F4})")

                                    ElseIf compensatedRadius > radiusTolerance Then

                                        Debug.WriteLine("    ARC CONTOUR CANDIDATE")

                                    Else

                                        Debug.WriteLine("    TOOL RADIUS TOO LARGE")

                                    End If

                                Catch ex As Exception

                                    Debug.WriteLine(
                                        "Round fallback arc candidate failed: " &
                                        sourceArc.ID & " | " & ex.Message)

                                End Try

                            End If
                        Else

                            Debug.WriteLine(
            "Fallback Tool Resolution Failed: " &
            fallbackMember.ID)

                        End If

                    End If

                    Debug.WriteLine(
                        "Exterior Fallback: EntityID=" &
                        segment.Entity.ID &
                        " | Station=" & directive.Station &
                        " | ToolSetupMemberID=" &
                        If(fallbackMember Is Nothing,
                           "None",
                           fallbackMember?.ID.ToString()))


                    Debug.WriteLine(
                            "Remaining Exterior Entity: ID=" &
                            segment.Entity.ID &
                            " Type=" &
                             segment.Entity.GetType().Name)

                Next

            Next

            Debug.WriteLine(
    "Remaining Exterior Entities: " &
    remainingExteriorCount)

            '============================================================
            ' Identify Round-to-Round Concave Junctions
            '============================================================

            Dim roundEndpointCorrections As New Dictionary(
    Of ContourFeature,
    List(Of (UsesStart As Boolean,
             X As Double,
             Y As Double)))


            Dim roundCorrectionJunctions As New List(Of (Incoming As ContourFeature, Outgoing As ContourFeature))
            Dim failedRoundJunctionCandidates As New HashSet(Of ContourFeature)

            Dim roundConcaveJunctionCount As Integer = 0

            For Each cornerProfile As GeoProfile In importedPart.GeoProfiles

                If cornerProfile Is Nothing OrElse
       Not cornerProfile.IsClosed Then Continue For

                Dim cornerClassification As GeoProfileClassification

                If Not profileClassifications.TryGetValue(
        cornerProfile,
        cornerClassification) Then Continue For

                If cornerClassification <>
       GeoProfileClassification.Outside Then Continue For

                If cornerProfile.Segments Is Nothing OrElse
       cornerProfile.Segments.Count < 2 Then Continue For

                For junctionIndex As Integer = 0 To cornerProfile.Segments.Count - 1

                    Dim corner As PartGeometryBuilder.ProfileCornerType =
                        PartGeometryBuilder.GetProfileJunctionCorner(
                            cornerProfile,
                            cornerClassification,
                            junctionIndex)

                    If corner <>
           PartGeometryBuilder.ProfileCornerType.Concave Then

                        Continue For

                    End If

                    Dim nextIndex As Integer =
            (junctionIndex + 1) Mod cornerProfile.Segments.Count

                    Dim incomingSegment As GeoProfileSegment =
            cornerProfile.Segments(junctionIndex)

                    Dim outgoingSegment As GeoProfileSegment =
            cornerProfile.Segments(nextIndex)

                    Dim incomingLine As GeoLine =
            TryCast(incomingSegment.Entity, GeoLine)

                    Dim outgoingLine As GeoLine =
            TryCast(outgoingSegment.Entity, GeoLine)

                    If incomingLine Is Nothing OrElse
           outgoingLine Is Nothing Then Continue For

                    Dim incomingCandidate As ContourFeature =
            roundLinearCandidates.FirstOrDefault(
                Function(c) roundCandidateSourceIDs(c).
                    Contains(incomingLine.ID))

                    Dim outgoingCandidate As ContourFeature =
            roundLinearCandidates.FirstOrDefault(
                Function(c) roundCandidateSourceIDs(c).
                    Contains(outgoingLine.ID))

                    If incomingCandidate Is Nothing OrElse
           outgoingCandidate Is Nothing Then Continue For

                    If Object.ReferenceEquals(
            incomingCandidate,
            outgoingCandidate) Then Continue For

                    If incomingCandidate.ToolSetupMemberID <>
           outgoingCandidate.ToolSetupMemberID Then Continue For

                    If roundCandidateDirectives(incomingCandidate).ID <>
           roundCandidateDirectives(outgoingCandidate).ID Then

                        Continue For

                    End If

                    roundConcaveJunctionCount += 1

                    Debug.WriteLine(
            $"ROUND CONCAVE JUNCTION: " &
            $"{incomingLine.ID} -> {outgoingLine.ID}" &
            $" | MemberID={incomingCandidate.ToolSetupMemberID}")


                    Dim incomingToolSegment =
    incomingCandidate.Path.Segments.First()

                    Dim outgoingToolSegment =
                        outgoingCandidate.Path.Segments.First()

                    Dim incomingUsesStart As Boolean =
    roundCandidateReversed(incomingCandidate)

                    Dim outgoingUsesStart As Boolean =
    Not roundCandidateReversed(outgoingCandidate)

                    Dim incomingJunctionPoint As PointF =
    If(incomingUsesStart,
       incomingToolSegment.StartPoint,
       incomingToolSegment.EndPoint)

                    Dim outgoingJunctionPoint As PointF =
    If(outgoingUsesStart,
       outgoingToolSegment.StartPoint,
       outgoingToolSegment.EndPoint)

                    Debug.WriteLine(
    $"    Incoming Junction Endpoint: " &
    $"{If(incomingUsesStart, "Start", "End")}" &
    $" | ({incomingJunctionPoint.X:F6}, " &
    $"{incomingJunctionPoint.Y:F6})")

                    Debug.WriteLine(
    $"    Outgoing Junction Endpoint: " &
    $"{If(outgoingUsesStart, "Start", "End")}" &
    $" | ({outgoingJunctionPoint.X:F6}, " &
    $"{outgoingJunctionPoint.Y:F6})")

                    Dim intersectionX As Double
                    Dim intersectionY As Double

                    If ToolShapes.Geometry2D.TryGetSupportingLineIntersection(
                        incomingToolSegment.StartPoint.X,
                        incomingToolSegment.StartPoint.Y,
                        incomingToolSegment.EndPoint.X,
                        incomingToolSegment.EndPoint.Y,
                        outgoingToolSegment.StartPoint.X,
                        outgoingToolSegment.StartPoint.Y,
                        outgoingToolSegment.EndPoint.X,
                        outgoingToolSegment.EndPoint.Y,
                        intersectionX,
                        intersectionY) Then

                        Debug.WriteLine(
                            $"    PROPOSED CORNER INTERSECTION: " &
                            $"({intersectionX:F6}, {intersectionY:F6})")


                        Dim incomingMoveX As Double =
    intersectionX - incomingJunctionPoint.X

                        Dim incomingMoveY As Double =
                            intersectionY - incomingJunctionPoint.Y

                        Dim outgoingMoveX As Double =
                            intersectionX - outgoingJunctionPoint.X

                        Dim outgoingMoveY As Double =
                            intersectionY - outgoingJunctionPoint.Y

                        Dim incomingMovement As Double =
                            Math.Sqrt(incomingMoveX * incomingMoveX +
                                      incomingMoveY * incomingMoveY)

                        Dim outgoingMovement As Double =
                            Math.Sqrt(outgoingMoveX * outgoingMoveX +
                                      outgoingMoveY * outgoingMoveY)

                        Debug.WriteLine(
                            $"    Incoming Endpoint Movement: " &
                            $"{incomingMovement:F6}" &
                            $" | DX={incomingMoveX:F6}" &
                            $" | DY={incomingMoveY:F6}")

                        Debug.WriteLine(
                            $"    Outgoing Endpoint Movement: " &
                            $"{outgoingMovement:F6}" &
                            $" | DX={outgoingMoveX:F6}" &
                            $" | DY={outgoingMoveY:F6}")

                        Dim incomingFixedPoint As PointF =
    If(incomingUsesStart,
       incomingToolSegment.EndPoint,
       incomingToolSegment.StartPoint)

                        Dim outgoingFixedPoint As PointF =
                            If(outgoingUsesStart,
                               outgoingToolSegment.EndPoint,
                               outgoingToolSegment.StartPoint)

                        Dim incomingRemainingLength As Double
                        Dim outgoingRemainingLength As Double

                        Dim incomingTrimValid As Boolean =
                            ToolShapes.Geometry2D.TryGetLineTrimLength(
                                incomingJunctionPoint,
                                incomingFixedPoint,
                                intersectionX,
                                intersectionY,
                                incomingRemainingLength)

                        Dim outgoingTrimValid As Boolean =
                            ToolShapes.Geometry2D.TryGetLineTrimLength(
                                outgoingJunctionPoint,
                                outgoingFixedPoint,
                                intersectionX,
                                intersectionY,
                                outgoingRemainingLength)

                        Debug.WriteLine(
                            $"    Incoming Trim Valid: {incomingTrimValid}" &
                            $" | Remaining Length={incomingRemainingLength:F6}")

                        Debug.WriteLine(
                            $"    Outgoing Trim Valid: {outgoingTrimValid}" &
                            $" | Remaining Length={outgoingRemainingLength:F6}")

                        Debug.WriteLine(
                            $"    JUNCTION TRIM VALID: " &
                            $"{incomingTrimValid AndAlso outgoingTrimValid}")

                        If incomingTrimValid AndAlso outgoingTrimValid Then

                            If Not roundEndpointCorrections.ContainsKey(
                                incomingCandidate) Then

                                roundEndpointCorrections.Add(
                                    incomingCandidate,
                                    New List(Of (UsesStart As Boolean,
                                                 X As Double,
                                                 Y As Double)))

                            End If

                            If Not roundEndpointCorrections.ContainsKey(
                                outgoingCandidate) Then

                                roundEndpointCorrections.Add(
                                    outgoingCandidate,
                                    New List(Of (UsesStart As Boolean,
                                                 X As Double,
                                                 Y As Double)))

                            End If

                            roundEndpointCorrections(incomingCandidate).Add(
                                (incomingUsesStart, intersectionX, intersectionY))

                            roundEndpointCorrections(outgoingCandidate).Add(
                                (outgoingUsesStart, intersectionX, intersectionY))

                            roundCorrectionJunctions.Add((incomingCandidate, outgoingCandidate))
                            Debug.WriteLine("    ENDPOINT CORRECTIONS COLLECTED")

                        Else
                            failedRoundJunctionCandidates.Add(incomingCandidate)
                            failedRoundJunctionCandidates.Add(outgoingCandidate)
                        End If

                    Else

                        Debug.WriteLine(
                            "    CORNER INTERSECTION FAILED")
                        failedRoundJunctionCandidates.Add(incomingCandidate)
                        failedRoundJunctionCandidates.Add(outgoingCandidate)

                    End If

                Next

            Next

            Debug.WriteLine(
    "Round-to-Round Concave Junctions: " &
    roundConcaveJunctionCount)

            Debug.WriteLine(
    "Round Candidates Requiring Correction: " &
    roundEndpointCorrections.Count)

            Debug.WriteLine(
    "Total Proposed Endpoint Corrections: " &
    roundEndpointCorrections.Values.Sum(
        Function(corrections) corrections.Count))

            ' Detect conflicting endpoint corrections.
            Dim conflictingCorrectionCandidates As New HashSet(Of ContourFeature)

            For Each entry In roundEndpointCorrections
                Dim candidate As ContourFeature = entry.Key
                For Each endpointGroup In entry.Value.GroupBy(Function(correction) correction.UsesStart)
                    Dim corrections = endpointGroup.ToList()
                    For i As Integer = 0 To corrections.Count - 2
                        For j As Integer = i + 1 To corrections.Count - 1
                            Dim firstCorrection = corrections(i)
                            Dim secondCorrection = corrections(j)
                            If firstCorrection.X <> secondCorrection.X OrElse
                               firstCorrection.Y <> secondCorrection.Y Then
                                conflictingCorrectionCandidates.Add(candidate)
                                Dim dx As Double = secondCorrection.X - firstCorrection.X
                                Dim dy As Double = secondCorrection.Y - firstCorrection.Y
                                Dim separation As Double = Math.Sqrt(dx * dx + dy * dy)
                                Debug.WriteLine($"CONFLICTING ENDPOINT CORRECTION" &
                                    $" | SourceIDs=" & String.Join(",", roundCandidateSourceIDs(candidate)) &
                                    $" | Endpoint={If(endpointGroup.Key, "Start", "End")}" &
                                    $" | Separation={separation:G17}")
                            End If
                        Next
                    Next
                Next
            Next

            Debug.WriteLine("Candidates With Conflicting Corrections: " & conflictingCorrectionCandidates.Count)

            Dim invalidCombinedCorrectionCandidates As New HashSet(
    Of ContourFeature)

            Dim validatedRoundEndpoints As New Dictionary(Of ContourFeature,
                (StartX As Double, StartY As Double, EndX As Double, EndY As Double))

            For Each entry In roundEndpointCorrections

                Dim candidate As ContourFeature = entry.Key

                If conflictingCorrectionCandidates.Contains(candidate) Then
                    Continue For
                End If

                Dim originalSegment = candidate.Path.Segments.First()

                Dim originalStart As PointF = originalSegment.StartPoint
                Dim originalEnd As PointF = originalSegment.EndPoint

                Dim proposedStartX As Double = originalStart.X
                Dim proposedStartY As Double = originalStart.Y

                Dim proposedEndX As Double = originalEnd.X
                Dim proposedEndY As Double = originalEnd.Y

                For Each endpointGroup In entry.Value.GroupBy(
        Function(correction) correction.UsesStart)

                    Dim correction = endpointGroup.First()

                    If correction.UsesStart Then

                        proposedStartX = correction.X
                        proposedStartY = correction.Y

                    Else

                        proposedEndX = correction.X
                        proposedEndY = correction.Y

                    End If

                Next

                Dim originalDX As Double =
        CDbl(originalEnd.X) - originalStart.X

                Dim originalDY As Double =
        CDbl(originalEnd.Y) - originalStart.Y

                Dim originalLength As Double =
        Math.Sqrt(originalDX * originalDX +
                  originalDY * originalDY)

                Dim proposedLength As Double

                Dim combinedValid As Boolean =
    ToolShapes.Geometry2D.TryGetCombinedLineTrimLength(
        originalStart,
        originalEnd,
        proposedStartX,
        proposedStartY,
        proposedEndX,
        proposedEndY,
        proposedLength)

                If combinedValid Then
                    validatedRoundEndpoints.Add(candidate,
                        (proposedStartX, proposedStartY, proposedEndX, proposedEndY))
                Else
                    invalidCombinedCorrectionCandidates.Add(candidate)
                End If

                Debug.WriteLine(
        $"COMBINED CORRECTION" &
        $" | SourceIDs=" &
        String.Join(",", roundCandidateSourceIDs(candidate)) &
        $" | Original Length={originalLength:F6}" &
        $" | Proposed Length={proposedLength:F6}" &
        $" | Valid={combinedValid}")

            Next

            Debug.WriteLine(
    "Invalid Combined Corrections: " &
    invalidCombinedCorrectionCandidates.Count)

            ' Preserve junction-pair integrity.
            Dim rejectedRoundCorrectionCandidates As New HashSet(Of ContourFeature)
            rejectedRoundCorrectionCandidates.UnionWith(conflictingCorrectionCandidates)
            rejectedRoundCorrectionCandidates.UnionWith(invalidCombinedCorrectionCandidates)
            rejectedRoundCorrectionCandidates.UnionWith(failedRoundJunctionCandidates)

            Dim rejectionChanged As Boolean
            Do
                rejectionChanged = False
                For Each junction In roundCorrectionJunctions
                    If rejectedRoundCorrectionCandidates.Contains(junction.Incoming) OrElse
                       rejectedRoundCorrectionCandidates.Contains(junction.Outgoing) Then
                        If rejectedRoundCorrectionCandidates.Add(junction.Incoming) Then
                            rejectionChanged = True
                        End If
                        If rejectedRoundCorrectionCandidates.Add(junction.Outgoing) Then
                            rejectionChanged = True
                        End If
                    End If
                Next
            Loop While rejectionChanged

            For Each candidate In rejectedRoundCorrectionCandidates
                validatedRoundEndpoints.Remove(candidate)
            Next

            Debug.WriteLine("Collected Correction Junctions: " & roundCorrectionJunctions.Count)
            Debug.WriteLine("Failed Junction Candidates: " & failedRoundJunctionCandidates.Count)
            Debug.WriteLine("Rejected Round Correction Candidates: " & rejectedRoundCorrectionCandidates.Count)
            Debug.WriteLine("Validated Round Endpoint Corrections: " & validatedRoundEndpoints.Count)



            '============================================================
            ' Construct and Validate Corrected Round Candidate Paths
            '============================================================

            Dim correctedRoundPaths As New Dictionary(
    Of ContourFeature, ToolShapes.IPath2D)

            Dim correctedRoundHits As New Dictionary(
    Of ContourFeature, List(Of PointF))

            Dim failedCorrectedRoundCandidates As New HashSet(
    Of ContourFeature)

            For Each entry In validatedRoundEndpoints

                Dim candidate As ContourFeature = entry.Key
                Dim endpoints = entry.Value

                Try

                    Dim resolvedTool As Tool = Nothing
                    Dim resolvedShape As ToolShapes.ToolShape = Nothing

                    If Not ToolShapeResolver.TryResolve(
            candidate.ToolSetupMemberID,
            resolvedTool,
            resolvedShape) Then

                        Throw New InvalidOperationException(
                "Unable to resolve corrected candidate tool.")

                    End If

                    Dim roundShape As ToolShapes.RoundToolShape =
            TryCast(resolvedShape, ToolShapes.RoundToolShape)

                    If roundShape Is Nothing OrElse resolvedTool.TypeID <> 15 Then

                        Throw New InvalidOperationException(
                "Corrected candidate requires a round punch.")

                    End If

                    Dim factory As New ManufacturingFeatureFactory()

                    Dim correctedContour As ContourFeature =
            factory.CreateLinearContour(
                endpoints.StartX,
                endpoints.StartY,
                endpoints.EndX,
                endpoints.EndY)

                    Dim correctedSegment =
            correctedContour.Path.Segments.First()

                    Dim correctedStart As PointF =
            correctedSegment.StartPoint

                    Dim correctedEnd As PointF =
            correctedSegment.EndPoint

                    Dim correctedLength As Double

                    Dim originalSegment =
            candidate.Path.Segments.First()

                    If Not ToolShapes.Geometry2D.TryGetCombinedLineTrimLength(
            originalSegment.StartPoint,
            originalSegment.EndPoint,
            correctedStart.X,
            correctedStart.Y,
            correctedEnd.X,
            correctedEnd.Y,
            correctedLength) Then

                        Throw New InvalidOperationException(
                "Corrected path failed coordinate validation.")

                    End If

                    Dim hits As List(Of PointF) =
            ToolShapes.Geometry2D.GetLinearNibbleHitPositions(
                correctedStart,
                correctedEnd,
                roundShape.EffectiveDiameter,
                candidate.OverLap)

                    If hits.Count < 2 Then

                        Throw New InvalidOperationException(
                "Corrected linear path requires multiple hits.")

                    End If

                    Dim maximumAllowedFeed As Double =
            roundShape.EffectiveDiameter - candidate.OverLap

                    Dim maximumActualFeed As Double = 0.0

                    For i As Integer = 1 To hits.Count - 1

                        Dim dx As Double =
                CDbl(hits(i).X) - hits(i - 1).X

                        Dim dy As Double =
                CDbl(hits(i).Y) - hits(i - 1).Y

                        Dim actualFeed As Double =
                Math.Sqrt(dx * dx + dy * dy)

                        If actualFeed <= 0.0 OrElse
               actualFeed > maximumAllowedFeed + 0.000001 Then

                            Throw New InvalidOperationException(
                    "Invalid corrected nibble hit spacing.")

                        End If

                        maximumActualFeed =
                Math.Max(maximumActualFeed, actualFeed)

                    Next

                    correctedRoundPaths.Add(
            candidate, correctedContour.Path)

                    correctedRoundHits.Add(candidate, hits)

                    Debug.WriteLine(
            $"CORRECTED ROUND CANDIDATE" &
            $" | SourceIDs=" &
            String.Join(",", roundCandidateSourceIDs(candidate)))

                    Debug.WriteLine(
            $"    Corrected Start: " &
            $"({correctedStart.X:F6}, {correctedStart.Y:F6})")

                    Debug.WriteLine(
            $"    Corrected End: " &
            $"({correctedEnd.X:F6}, {correctedEnd.Y:F6})")

                    Debug.WriteLine(
            $"    Corrected Length: {correctedLength:F6}")

                    Debug.WriteLine(
            $"    Corrected Hit Count: {hits.Count}")

                    Debug.WriteLine(
            $"    Maximum Allowed Feed: {maximumAllowedFeed:F6}")

                    Debug.WriteLine(
            $"    Maximum Actual Feed: {maximumActualFeed:F6}")

                Catch ex As Exception

                    failedCorrectedRoundCandidates.Add(candidate)

                    Debug.WriteLine(
            "CORRECTED ROUND CANDIDATE FAILED: " &
            String.Join(",", roundCandidateSourceIDs(candidate)) &
            " | " & ex.Message)

                End Try

            Next

            ' Preserve junction-pair integrity after path construction.
            Dim correctedRejectionChanged As Boolean

            Do

                correctedRejectionChanged = False

                For Each junction In roundCorrectionJunctions

                    If failedCorrectedRoundCandidates.Contains(
            junction.Incoming) OrElse
           failedCorrectedRoundCandidates.Contains(
            junction.Outgoing) Then

                        If failedCorrectedRoundCandidates.Add(
                junction.Incoming) Then

                            correctedRejectionChanged = True

                        End If

                        If failedCorrectedRoundCandidates.Add(
                junction.Outgoing) Then

                            correctedRejectionChanged = True

                        End If

                    End If

                Next

            Loop While correctedRejectionChanged

            For Each candidate In failedCorrectedRoundCandidates

                correctedRoundPaths.Remove(candidate)
                correctedRoundHits.Remove(candidate)

            Next

            rejectedRoundCorrectionCandidates.UnionWith(
    failedCorrectedRoundCandidates)

            Debug.WriteLine(
    "Corrected Round Paths: " &
    correctedRoundPaths.Count)

            Debug.WriteLine(
    "Failed Corrected Round Candidates: " &
    failedCorrectedRoundCandidates.Count)

            Debug.WriteLine(
    "Total Corrected Round Hits: " &
    correctedRoundHits.Values.Sum(
        Function(hits) hits.Count))

            'start here
            '============================================================
            ' Evaluate Effective Round Candidate Paths
            '============================================================

            Dim effectiveRoundPaths As New Dictionary(
    Of ContourFeature, ToolShapes.IPath2D)

            Dim eligibleRoundCandidates As New List(Of ContourFeature)

            For Each candidate As ContourFeature In roundLinearCandidates

                If rejectedRoundCorrectionCandidates.Contains(candidate) Then
                    Continue For
                End If

                Dim effectivePath As ToolShapes.IPath2D = Nothing

                If Not correctedRoundPaths.TryGetValue(
        candidate, effectivePath) Then

                    effectivePath = candidate.Path

                End If

                Dim effectiveHits As List(Of PointF) = Nothing

                If Not correctedRoundHits.TryGetValue(
    candidate, effectiveHits) Then

                    If Not roundCandidateHits.TryGetValue(
        candidate, effectiveHits) Then

                        Continue For

                    End If

                End If

                If effectiveHits Is Nothing OrElse
   effectiveHits.Count < 2 Then

                    Continue For

                End If

                effectiveRoundPaths.Add(candidate, effectivePath)
                effectiveRoundHits.Add(candidate, effectiveHits)
                eligibleRoundCandidates.Add(candidate)

            Next

            Debug.WriteLine(
    "Round Linear Candidates Before Consolidation: " &
    roundLinearCandidates.Count)

            Debug.WriteLine(
    "Round Single-Hit Candidates Retained: " &
    roundSingleHitCandidates.Count)

            Debug.WriteLine(
    "Eligible Round Linear Candidates: " &
    eligibleRoundCandidates.Count)

            Debug.WriteLine(
    "Excluded Round Linear Candidates: " &
    (roundLinearCandidates.Count -
     eligibleRoundCandidates.Count))


            '============================================================
            ' Identify Provisionally Redundant Linear Candidates
            '============================================================

            Const duplicateTolerance As Double = 0.000001

            Dim redundantCandidates As New HashSet(Of ContourFeature)

            For i As Integer = 0 To eligibleRoundCandidates.Count - 2

                Dim firstCandidate As ContourFeature =
        eligibleRoundCandidates(i)

                If redundantCandidates.Contains(firstCandidate) Then
                    Continue For
                End If

                Dim firstSegment =
        effectiveRoundPaths(firstCandidate).Segments.First()

                For j As Integer = i + 1 To eligibleRoundCandidates.Count - 1

                    Dim secondCandidate As ContourFeature =
            eligibleRoundCandidates(j)

                    If redundantCandidates.Contains(secondCandidate) Then
                        Continue For
                    End If

                    If firstCandidate.ToolSetupMemberID <>
           secondCandidate.ToolSetupMemberID Then

                        Continue For

                    End If

                    If roundCandidateDirectives(firstCandidate).ID <>
           roundCandidateDirectives(secondCandidate).ID Then

                        Continue For

                    End If

                    If firstCandidate.OverLap <> secondCandidate.OverLap OrElse
           firstCandidate.DOff <> secondCandidate.DOff OrElse
           Not Nullable.Equals(firstCandidate.ToolIndexAngle,
                               secondCandidate.ToolIndexAngle) Then

                        Continue For

                    End If

                    Dim secondSegment =
            effectiveRoundPaths(secondCandidate).Segments.First()

                    Dim sameDirection As Boolean =
            Math.Abs(firstSegment.StartPoint.X -
                     secondSegment.StartPoint.X) <= duplicateTolerance AndAlso
            Math.Abs(firstSegment.StartPoint.Y -
                     secondSegment.StartPoint.Y) <= duplicateTolerance AndAlso
            Math.Abs(firstSegment.EndPoint.X -
                     secondSegment.EndPoint.X) <= duplicateTolerance AndAlso
            Math.Abs(firstSegment.EndPoint.Y -
                     secondSegment.EndPoint.Y) <= duplicateTolerance

                    Dim oppositeDirection As Boolean =
            Math.Abs(firstSegment.StartPoint.X -
                     secondSegment.EndPoint.X) <= duplicateTolerance AndAlso
            Math.Abs(firstSegment.StartPoint.Y -
                     secondSegment.EndPoint.Y) <= duplicateTolerance AndAlso
            Math.Abs(firstSegment.EndPoint.X -
                     secondSegment.StartPoint.X) <= duplicateTolerance AndAlso
            Math.Abs(firstSegment.EndPoint.Y -
                     secondSegment.StartPoint.Y) <= duplicateTolerance


                    If Not sameDirection AndAlso
   Not oppositeDirection Then

                        Continue For

                    End If

                    Dim firstHits As List(Of PointF) =
    effectiveRoundHits(firstCandidate)

                    Dim secondHits As List(Of PointF) =
    effectiveRoundHits(secondCandidate)

                    If firstHits.Count <> secondHits.Count Then
                        Continue For
                    End If

                    Dim matchingHits As Boolean = True

                    For hitIndex As Integer = 0 To firstHits.Count - 1

                        Dim comparisonIndex As Integer =
        If(oppositeDirection,
           secondHits.Count - 1 - hitIndex,
           hitIndex)

                        Dim firstHit As PointF =
        firstHits(hitIndex)

                        Dim secondHit As PointF =
        secondHits(comparisonIndex)

                        If Math.Abs(CDbl(firstHit.X) -
                secondHit.X) > duplicateTolerance OrElse
       Math.Abs(CDbl(firstHit.Y) -
                secondHit.Y) > duplicateTolerance Then

                            matchingHits = False
                            Exit For

                        End If

                    Next

                    If Not matchingHits Then
                        Continue For
                    End If


                    If sameDirection OrElse oppositeDirection Then

                        redundantCandidates.Add(secondCandidate)

                        Debug.WriteLine(
                $"PROVISIONALLY REDUNDANT ROUND CANDIDATES" &
                $" | First SourceIDs=" &
                String.Join(",", roundCandidateSourceIDs(firstCandidate)) &
                $" | Second SourceIDs=" &
                String.Join(",", roundCandidateSourceIDs(secondCandidate)) &
                $" | MemberID={firstCandidate.ToolSetupMemberID}" &
                $" | OppositeDirection={oppositeDirection}")

                    End If

                Next

            Next

            Debug.WriteLine(
    "Provisionally Redundant Round Linear Candidates: " &
    redundantCandidates.Count)

            Debug.WriteLine(
    "Round Linear Candidates After Provisional Consolidation: " &
    (eligibleRoundCandidates.Count - redundantCandidates.Count))

            Debug.WriteLine(
    "Preserved Round Linear Candidate Records: " &
    roundLinearCandidates.Count)


            '============================================================
            ' Collect Provisionally Represented Linear Source Entities
            '============================================================

            Dim representedSourceIDs As New HashSet(Of Integer)

            For Each candidate As ContourFeature In eligibleRoundCandidates

                representedSourceIDs.UnionWith(
        roundCandidateSourceIDs(candidate))

            Next

            Debug.WriteLine(
    "Linear Source Entities Represented: " &
    representedSourceIDs.Count)


            '============================================================
            ' Identify Provisionally Redundant Single-Hit Candidates
            '============================================================

            Dim redundantSingleHitIDs As New HashSet(Of Integer)

            For Each singleHit In roundSingleHitCandidates

                Dim sourceArcID As Integer = singleHit.Key

                Dim hitLocation As PointF =
        singleHit.Value.Location

                For Each candidate As ContourFeature In eligibleRoundCandidates

                    ' Only compare against surviving linear candidates.
                    If redundantCandidates.Contains(candidate) Then
                        Continue For
                    End If

                    If candidate.ToolSetupMemberID <>
           singleHit.Value.ToolSetupMemberID Then

                        Continue For

                    End If

                    If roundCandidateDirectives(candidate).ID <>
           singleHit.Value.DirectiveID Then

                        Continue For

                    End If
                    Dim candidateHits As List(Of PointF) =
                        effectiveRoundHits(candidate)

                    Dim matchingHitIndex As Integer = -1

                    For hitIndex As Integer = 0 To candidateHits.Count - 1

                        Dim candidateHit As PointF =
                            candidateHits(hitIndex)

                        If Math.Abs(CDbl(candidateHit.X) -
                                    hitLocation.X) <= duplicateTolerance AndAlso
                           Math.Abs(CDbl(candidateHit.Y) -
                                    hitLocation.Y) <= duplicateTolerance Then

                            matchingHitIndex = hitIndex
                            Exit For

                        End If

                    Next

                    If matchingHitIndex >= 0 Then

                        representedSourceIDs.Add(sourceArcID)

                        redundantSingleHitIDs.Add(sourceArcID)

                        Debug.WriteLine(
                            $"PROVISIONALLY REDUNDANT ROUND SINGLE HIT" &
                            $" | ArcID={sourceArcID}" &
                            $" | Linear SourceIDs=" &
                            String.Join(",", roundCandidateSourceIDs(candidate)) &
                            $" | MemberID={candidate.ToolSetupMemberID}" &
                            $" | Matching Hit Index={matchingHitIndex}")

                        Exit For

                    End If
                Next

            Next

            Debug.WriteLine(
    "Provisionally Redundant Single-Hit Candidates: " &
    redundantSingleHitIDs.Count)

            Debug.WriteLine(
    "Remaining Single-Hit Candidates: " &
    (roundSingleHitCandidates.Count -
     redundantSingleHitIDs.Count))

            Debug.WriteLine(
    "Preserved Single-Hit Candidate Records: " &
    roundSingleHitCandidates.Count)

            Debug.WriteLine(
    "Total Round Source Entities Represented: " &
    representedSourceIDs.Count)

                      'stop here
#End If

            '============================================================
            ' Create Part
            '============================================================
            importedPart.ID = 0

            importedPart.Description =
            Path.GetFileNameWithoutExtension(sFilename)

            productionSheet.Parts.Add(importedPart)

            '============================================================
            ' Establish Initial Active CAD Layer
            '============================================================
            initialLayer = importedPart.Layers.FirstOrDefault(
            Function(layer) String.Equals(
                layer.Name,
                "Layer_1",
                StringComparison.OrdinalIgnoreCase))

            If initialLayer Is Nothing Then

                initialLayer = importedPart.Layers.FirstOrDefault()

            End If

            If initialLayer Is Nothing Then

                initialLayer = New Layer With {
                .ID = 1,
                .Name = "Layer_1",
                .Color = System.Drawing.Color.White,
                .Visible = True
            }

                importedPart.Layers.Add(initialLayer)

            End If

            '============================================================
            ' Populate Candidate Manufacturing Model
            '============================================================
            productionSheet.ManufacturingModel.ManufacturingGeometry.AddRange(
            importedPart.Features)

        Catch ex As Exception

            Debug.WriteLine(
            "DXF PREPARATION FAILED: " & ex.ToString())

            MessageBox.Show(
            "Unable to prepare the DXF production job." &
            Environment.NewLine & Environment.NewLine &
            ex.Message,
            "DXF Import",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

            Return False

        End Try

        '============================================================
        ' Disable Rendering Before Production Job Activation
        '============================================================
        _DoDrawUI = False

        '============================================================
        ' Activate Production Job
        '============================================================
        ActivateProductionJob(
    candidateJob,
    candidateContext,
    productionSheet,
    candidateTransform)

        _cadEntities = candidateCadEntities
        _visibleEntities = candidateVisibleEntities
        _sceneReady = True

        Return True

    End Function
    Private Function ProcessRoundPunchAutoTool(
    importedPart As Part,
    machineDef As MachineDefinition,
    toolSetupID As Integer,
    selectedLayerSetup As AppData.layersetup) As Boolean

        For Each circle As GeoCircle In
        importedPart.Geometry.OfType(Of GeoCircle)()

            If circle.Center Is Nothing Then Continue For

            Dim camLayer As Layer =
            TryCast(circle.Association, Layer)

            If camLayer Is Nothing Then Continue For

            Dim directive =
            PartGeometryBuilder.FindDirectiveByCAMLayer(
                camLayer.Name,
                selectedLayerSetup)

            If directive Is Nothing Then Continue For

            Dim selectedStation As String =
            If(directive.Station, String.Empty).Trim()

            If String.IsNullOrWhiteSpace(selectedStation) Then
                Continue For
            End If

            ' None explicitly disables AutoTool.
            If String.Equals(
            selectedStation,
            "None",
            StringComparison.OrdinalIgnoreCase) Then

                Continue For

            End If

            ' Both Auto and a specified fallback station
            ' participate in exact punch matching.
            Dim memberID As Integer =
            AutoPunchingEngine.FindExactRoundPunch(
                circle,
                toolSetupID,
                machineDef)

            If memberID = 0 Then Continue For

            Dim hole As New HoleFeature With {
            .ID = importedPart.GetNextFeatureID(),
            .FeatureType = MachiningFeatureType.Hole,
            .Description = "Punch Hole",
            .X = circle.Center.X,
            .Y = circle.Center.Y,
            .Angle = 0,
            .SourceGeometryID = circle.ID,
            .ToolSetupMemberID = memberID
        }

            importedPart.Features.Add(hole)

        Next

        Return True

    End Function
    Private Sub ProcessStandardShapeAutoTool(
    importedPart As Part,
    profileClassifications As Dictionary(Of GeoProfile, GeoProfileClassification),
    toolSetupID As Integer,
    selectedLayerSetup As AppData.layersetup,
    machineDef As MachineDefinition,
    tooledEntityIDs As HashSet(Of Integer))

        If machineDef Is Nothing Then Return

        Dim numericalTolerance As Double

        Select Case machineDef.Units

            Case 0  ' Imperial
                numericalTolerance = 0.0001

            Case 1  ' Metric
                numericalTolerance = 0.00254

            Case Else
                Debug.WriteLine(
                "Standard Exact Match - Unsupported machine units: " &
                machineDef.Units)

                Return

        End Select

        Debug.WriteLine(
        $"Standard Exact Match | Units={machineDef.Units} | " &
        $"NumericalTolerance={numericalTolerance:F8}")

        Dim matchedCount As Integer = 0
        Dim squareRectangleToleranceCount As Integer = 0
        Dim obroundToleranceCount As Integer = 0
        Dim diamondToleranceCount As Integer = 0
        Dim cornerRadiusToleranceCount As Integer = 0
        Dim singleDToleranceCount As Integer = 0
        Dim doubleDToleranceCount As Integer = 0
        Dim trapezoidToleranceCount As Integer = 0
        Dim keyholeToleranceCount As Integer = 0
        Dim hexagonToleranceCount As Integer = 0

        For Each profile As GeoProfile In importedPart.GeoProfiles

            If profile IsNot Nothing Then
                If Not profile.IsClosed OrElse
       profile.Segments.Count = 8 Then

                    Debug.WriteLine(
            $"DIAMOND CHECK | Profile={profile.ID} | " &
            $"Closed={profile.IsClosed} | " &
            $"Segments={profile.Segments.Count}")

                End If
            End If

            If profile Is Nothing OrElse
           Not profile.IsClosed Then Continue For

            Dim classification As GeoProfileClassification

            If Not profileClassifications.TryGetValue(
            profile, classification) Then Continue For

            If classification <> GeoProfileClassification.Inside Then
                Continue For
            End If

            If profile.Segments Is Nothing OrElse
           profile.Segments.Count = 0 Then Continue For

            Dim camLayer As Layer = Nothing
            Dim validProfile As Boolean = True

            For Each segment As GeoProfileSegment In profile.Segments

                If segment Is Nothing OrElse
               segment.Entity Is Nothing Then

                    validProfile = False
                    Exit For

                End If

                If TypeOf segment.Entity Is GeoCircle OrElse
               tooledEntityIDs.Contains(segment.Entity.ID) Then

                    validProfile = False
                    Exit For

                End If

                Dim segmentLayer As Layer =
                TryCast(segment.Entity.Association, Layer)

                If segmentLayer Is Nothing Then

                    validProfile = False
                    Exit For

                End If

                If camLayer Is Nothing Then camLayer = segmentLayer

                If Not Object.ReferenceEquals(camLayer, segmentLayer) Then

                    validProfile = False
                    Exit For

                End If

            Next

            If Not validProfile OrElse
           camLayer Is Nothing Then Continue For

            Dim directive = PartGeometryBuilder.FindDirectiveByCAMLayer(
            camLayer.Name, selectedLayerSetup)

            If directive Is Nothing Then Continue For

            Dim selectedStation As String =
            If(directive.Station, String.Empty).Trim()

            If String.IsNullOrWhiteSpace(selectedStation) OrElse
           String.Equals(
               selectedStation,
               "None",
               StringComparison.OrdinalIgnoreCase) Then Continue For

            Dim match As AutoPunchingEngine.StandardShapeMatchResult =
            AutoPunchingEngine.FindExactStandardPunch(
                profile,
                toolSetupID,
                numericalTolerance)

            Dim usedSquareRectangleTolerance As Boolean = False
            Dim usedObroundTolerance As Boolean = False
            Dim usedDiamondTolerance As Boolean = False
            Dim usedCornerRadiusTolerance As Boolean = False
            Dim usedSingleDTolerance As Boolean = False
            Dim usedDoubleDTolerance As Boolean = False
            Dim usedTrapezoidTolerance As Boolean = False
            Dim usedKeyholeTolerance As Boolean = False
            Dim usedHexagonTolerance As Boolean = False

            If match Is Nothing Then
                match = AutoPunchingEngine.FindToleranceSquareOrRectanglePunch(
                    profile, toolSetupID, machineDef, numericalTolerance)
                usedSquareRectangleTolerance = match IsNot Nothing
            End If

            If match Is Nothing Then
                match = AutoPunchingEngine.FindToleranceObroundPunch(
                    profile, toolSetupID, machineDef, numericalTolerance)
                usedObroundTolerance = match IsNot Nothing
            End If

            If match Is Nothing Then
                match = AutoPunchingEngine.FindToleranceDiamondPunch(
                    profile, toolSetupID, machineDef, numericalTolerance)
                usedDiamondTolerance = match IsNot Nothing
            End If

            If match Is Nothing Then
                match = AutoPunchingEngine.FindToleranceCornerRadiusPunch(
                    profile, toolSetupID, machineDef, numericalTolerance)
                usedCornerRadiusTolerance = match IsNot Nothing
            End If

            If match Is Nothing Then
                match = AutoPunchingEngine.FindToleranceSingleDPunch(
                    profile, toolSetupID, machineDef, numericalTolerance)
                usedSingleDTolerance = match IsNot Nothing
            End If

            If match Is Nothing Then
                match = AutoPunchingEngine.FindToleranceDoubleDPunch(
                    profile, toolSetupID, machineDef, numericalTolerance)
                usedDoubleDTolerance = match IsNot Nothing
            End If

            If match Is Nothing Then
                match = AutoPunchingEngine.FindToleranceTrapezoidPunch(
                    profile, toolSetupID, machineDef, numericalTolerance)
                usedTrapezoidTolerance = match IsNot Nothing
            End If

            If match Is Nothing Then
                match = AutoPunchingEngine.FindToleranceKeyholePunch(
                    profile, toolSetupID, machineDef, numericalTolerance)
                usedKeyholeTolerance = match IsNot Nothing
            End If

            If match Is Nothing Then
                match = AutoPunchingEngine.FindToleranceHexagonPunch(
                    profile, toolSetupID, machineDef, numericalTolerance)
                usedHexagonTolerance = match IsNot Nothing
            End If

            If match Is Nothing Then Continue For

            Dim hole As New HoleFeature With {
            .ID = importedPart.GetNextFeatureID(),
            .FeatureType = MachiningFeatureType.Hole,
            .Description = "Punch Hole",
            .X = match.X,
            .Y = match.Y,
            .Angle = match.Angle,
            .ToolSetupMemberID = match.ToolSetupMemberID
        }

            importedPart.Features.Add(hole)

            For Each segment As GeoProfileSegment In profile.Segments
                tooledEntityIDs.Add(segment.Entity.ID)
            Next

            Dim matchLabel As String = "Standard Exact Match"
            If usedSquareRectangleTolerance Then
                squareRectangleToleranceCount += 1
                matchLabel = "Standard Square/Rectangle Tolerance Match"
            ElseIf usedObroundTolerance Then
                obroundToleranceCount += 1
                matchLabel = "Standard Obround Tolerance Match"
            ElseIf usedDiamondTolerance Then
                diamondToleranceCount += 1
                matchLabel = "Standard Diamond Tolerance Match"
            ElseIf usedCornerRadiusTolerance Then
                cornerRadiusToleranceCount += 1
                matchLabel = "Standard Corner Radius Tolerance Match"
            ElseIf usedSingleDTolerance Then
                singleDToleranceCount += 1
                matchLabel = "Standard Single D Tolerance Match"
            ElseIf usedDoubleDTolerance Then
                doubleDToleranceCount += 1
                matchLabel = "Standard Double D Tolerance Match"
            ElseIf usedTrapezoidTolerance Then
                trapezoidToleranceCount += 1
                matchLabel = "Standard Trapezoid Tolerance Match"
            ElseIf usedKeyholeTolerance Then
                keyholeToleranceCount += 1
                matchLabel = "Standard Keyhole Tolerance Match"
            ElseIf usedHexagonTolerance Then
                hexagonToleranceCount += 1
                matchLabel = "Standard Hexagon Tolerance Match"
            Else
                matchedCount += 1
            End If

            Debug.WriteLine(
            $"{matchLabel} | ProfileID={profile.ID} | " &
            $"MemberID={match.ToolSetupMemberID} | " &
            $"X={match.X:F6} | Y={match.Y:F6} | " &
            $"Angle={match.Angle:F6}")

        Next

        Debug.WriteLine(
        "Standard Exact Match - Successfully Tooled Profiles: " &
        matchedCount)

        Debug.WriteLine(
        "Standard Square/Rectangle Tolerance Match - Successfully Tooled Profiles: " &
        squareRectangleToleranceCount)

        Debug.WriteLine(
        "Standard Obround Tolerance Match - Successfully Tooled Profiles: " &
        obroundToleranceCount)

        Debug.WriteLine(
        "Standard Diamond Tolerance Match - Successfully Tooled Profiles: " &
        diamondToleranceCount)

        Debug.WriteLine(
        "Standard Corner Radius Tolerance Match - Successfully Tooled Profiles: " &
        cornerRadiusToleranceCount)

        Debug.WriteLine(
        "Standard Single D Tolerance Match - Successfully Tooled Profiles: " &
        singleDToleranceCount)

        Debug.WriteLine(
        "Standard Double D Tolerance Match - Successfully Tooled Profiles: " &
        doubleDToleranceCount)

        Debug.WriteLine(
        "Standard Trapezoid Tolerance Match - Successfully Tooled Profiles: " &
        trapezoidToleranceCount)

        Debug.WriteLine(
        "Standard Keyhole Tolerance Match - Successfully Tooled Profiles: " &
        keyholeToleranceCount)

        Debug.WriteLine(
        "Standard Hexagon Tolerance Match - Successfully Tooled Profiles: " &
        hexagonToleranceCount)

    End Sub

    Private Sub ProcessCtgShapeAutoTool(
        importedPart As Part,
        profileClassifications As Dictionary(Of GeoProfile, GeoProfileClassification),
        toolSetupID As Integer,
        selectedLayerSetup As AppData.layersetup,
        machineDef As MachineDefinition,
        tooledEntityIDs As HashSet(Of Integer))

        If machineDef Is Nothing Then Return

        ' Same numerical comparison allowance as the existing standard
        ' profile match. No machine Hole +/- tolerance is applied.
        Dim numericalTolerance As Double
        Select Case machineDef.Units
            Case 0
                numericalTolerance = 0.0001
            Case 1
                numericalTolerance = 0.00254
            Case Else
                Debug.WriteLine("CTG Exact Match - Unsupported machine units: " &
                                machineDef.Units)
                Return
        End Select

        Dim matchedCount As Integer = 0

        For Each profile As GeoProfile In importedPart.GeoProfiles
            If profile Is Nothing OrElse Not profile.IsClosed Then Continue For

            Dim classification As GeoProfileClassification
            If Not profileClassifications.TryGetValue(profile, classification) Then Continue For
            If classification <> GeoProfileClassification.Inside Then Continue For
            If profile.Segments Is Nothing OrElse profile.Segments.Count = 0 Then Continue For

            Dim camLayer As Layer = Nothing
            Dim validProfile As Boolean = True

            For Each segment As GeoProfileSegment In profile.Segments
                If segment Is Nothing OrElse segment.Entity Is Nothing Then
                    validProfile = False
                    Exit For
                End If

                ' Unlike standard non-round matching, a GeoCircle may be
                ' matched by a CTG if round AutoTool did not already tool it.
                If tooledEntityIDs.Contains(segment.Entity.ID) Then
                    validProfile = False
                    Exit For
                End If

                Dim segmentLayer As Layer = TryCast(segment.Entity.Association, Layer)
                If segmentLayer Is Nothing Then
                    validProfile = False
                    Exit For
                End If

                If camLayer Is Nothing Then camLayer = segmentLayer
                If Not Object.ReferenceEquals(camLayer, segmentLayer) Then
                    validProfile = False
                    Exit For
                End If
            Next

            If Not validProfile OrElse camLayer Is Nothing Then Continue For

            Dim directive = PartGeometryBuilder.FindDirectiveByCAMLayer(
                camLayer.Name, selectedLayerSetup)
            If directive Is Nothing Then Continue For

            Dim selectedStation As String = If(directive.Station, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(selectedStation) OrElse
               String.Equals(selectedStation, "None", StringComparison.OrdinalIgnoreCase) Then
                Continue For
            End If

            Dim match As AutoPunchingEngine.StandardShapeMatchResult =
                AutoPunchingEngine.FindExactCtgPunch(profile, toolSetupID, numericalTolerance)

            If match Is Nothing Then Continue For

            Dim hole As New HoleFeature With {
                .ID = importedPart.GetNextFeatureID(),
                .FeatureType = MachiningFeatureType.Hole,
                .Description = "Punch Hole",
                .X = match.X,
                .Y = match.Y,
                .Angle = match.Angle,
                .ToolSetupMemberID = match.ToolSetupMemberID
            }

            If profile.Segments.Count = 1 Then
                hole.SourceGeometryID = profile.Segments(0).Entity.ID
            End If

            importedPart.Features.Add(hole)

            For Each segment As GeoProfileSegment In profile.Segments
                tooledEntityIDs.Add(segment.Entity.ID)
            Next

            matchedCount += 1

            Debug.WriteLine(
                $"CTG Exact Match | ProfileID={profile.ID} | " &
                $"MemberID={match.ToolSetupMemberID} | " &
                $"X={match.X:F6} | Y={match.Y:F6} | Angle={match.Angle:F6}")
        Next

        Debug.WriteLine("CTG Exact Match - Successfully Tooled Profiles: " & matchedCount)

    End Sub

    Private Sub ProcessHorizontalAutoTool(
        importedPart As Part,
        preferredContext As PreferredAutoToolContext,
        profileClassifications As Dictionary(
            Of GeoProfile, GeoProfileClassification),
        selectedLayerSetup As AppData.layersetup,
        tooledExteriorEntityIDs As HashSet(Of Integer))

        Dim horizontalMember As ToolSetupMember = preferredContext.HorizontalMember

        Dim horizontalTool As Tool = preferredContext.HorizontalTool

        Dim horizontalAngleValid As Boolean = preferredContext.HorizontalAngleValid

        Dim closedProfileCount As Integer = 0
        Dim horizontalLineCount As Integer = 0
        Dim eligibleHorizontalCount As Integer = 0

        For Each profile As GeoProfile In importedPart.GeoProfiles

            If profile Is Nothing OrElse
       Not profile.IsClosed Then Continue For

            closedProfileCount += 1

            Dim classification As GeoProfileClassification

            If Not profileClassifications.TryGetValue(
                profile, classification) Then

                Continue For

            End If

            'Preferred Horizontal AutoTool applies only to exterior profiles.
            If classification <> GeoProfileClassification.Outside Then
                Continue For
            End If

            Dim reverseProfileDirection As Boolean = False

            If Not PartGeometryBuilder.TryResolveProfileDirection(
        profile,
        classification,
        reverseProfileDirection) Then

                Debug.WriteLine(
            "Horizontal AutoTool skipped profile ID=" &
            profile.ID &
            " Classification=" &
            classification.ToString())

                Continue For

            End If
            For Each segment As GeoProfileSegment In profile.Segments

                Dim line As GeoLine = TryCast(segment.Entity, GeoLine)

                If line Is Nothing Then Continue For

                'Only process geometry configured for AutoTool
                Dim camLayer As Layer =
                    TryCast(line.Association, Layer)

                If camLayer Is Nothing Then Continue For

                Dim directive =
     PartGeometryBuilder.FindDirectiveByCAMLayer(
         camLayer.Name,
         selectedLayerSetup)

                If directive Is Nothing Then Continue For

                'Allow AutoTool and designated stations.
                'None explicitly prohibits all tooling.
                Dim selectedStation As String = If(directive.Station, String.Empty).Trim()

                If String.IsNullOrWhiteSpace(selectedStation) Then
                    Continue For
                End If

                If String.Equals(
                        selectedStation,
                        "None",
                        StringComparison.OrdinalIgnoreCase) Then

                    Continue For

                End If



                If line.StartPoint Is Nothing OrElse
           line.EndPoint Is Nothing Then Continue For

                Dim dx As Double =
            line.EndPoint.X - line.StartPoint.X

                Dim dy As Double =
            line.EndPoint.Y - line.StartPoint.Y

                If Math.Abs(dy) > 0.000001 Then Continue For

                horizontalLineCount += 1

                Dim lineLength As Double = Math.Abs(dx)

                If horizontalAngleValid AndAlso
     horizontalTool IsNot Nothing AndAlso
     horizontalTool.TypeID <> 25 AndAlso
     horizontalTool.TypeID <> 7 AndAlso
     horizontalTool.TypeID <> 8 AndAlso
     horizontalTool.TypeID <> 12 AndAlso
     lineLength >=
         1.5 * Convert.ToDouble(
             horizontalTool.Attributes("LENGTH"),
             Globalization.CultureInfo.InvariantCulture) Then
                    eligibleHorizontalCount += 1

                    Debug.WriteLine(
                        "AutoTool Directive: " &
                        "CAMLayer=" & camLayer.Name &
                        " CutSide=" & directive.CutSide.ToString() &
                        " CutDirection=" & directive.CutDirection.ToString() &
                        " SegmentReversed=" & segment.Reversed.ToString())

                    Debug.WriteLine(
                "Eligible Horizontal Line: " &
                "Length=" & lineLength.ToString("F3") &
                " Start=(" &
                line.StartPoint.X & "," &
                line.StartPoint.Y & ")" &
                " End=(" &
                line.EndPoint.X & "," &
                line.EndPoint.Y & ")")

                    Dim halfToolLength As Double =
                        Convert.ToDouble(
                            horizontalTool.Attributes("LENGTH"),
                            Globalization.CultureInfo.InvariantCulture) / 2.0

                    Dim directionX As Double = Math.Sign(dx)

                    If segment.Reversed Xor reverseProfileDirection Then
                        directionX = -directionX
                    End If

                    Dim effectiveStartX As Double = line.StartPoint.X
                    Dim effectiveEndX As Double = line.EndPoint.X

                    If segment.Reversed Xor reverseProfileDirection Then
                        effectiveStartX = line.EndPoint.X
                        effectiveEndX = line.StartPoint.X
                    End If

                    Dim toolStartX As Double = effectiveStartX + directionX * halfToolLength

                    Dim toolEndX As Double = effectiveEndX - directionX * halfToolLength
                    Debug.WriteLine(
                                "Horizontal Tool Center: StartX=" &
                                toolStartX.ToString("F3") &
                                " EndX=" &
                                toolEndX.ToString("F3") &
                                " Y=" &
                                line.StartPoint.Y.ToString("F3"))

                    Dim halfToolWidth As Double =
                            Convert.ToDouble(
                                horizontalTool.Attributes("WIDTH"),
                                Globalization.CultureInfo.InvariantCulture) / 2.0

                    Dim toolCenterY As Double = line.StartPoint.Y

                    Select Case directive.CutSide.ToString()

                        Case "Left"
                            toolCenterY += directionX * halfToolWidth

                        Case "Right"
                            toolCenterY -= directionX * halfToolWidth

                        Case "None"
        ' No perpendicular offset.

                        Case "Auto"
                            ' Material-side calculation comes later.
                            Debug.WriteLine("Auto CutSide: Not yet implemented")
                            Continue For

                    End Select

                    Debug.WriteLine(
                        "Offset Tool Center: Start=(" &
                        toolStartX.ToString("F3") & "," &
                        toolCenterY.ToString("F3") &
                        ") End=(" &
                        toolEndX.ToString("F3") & "," &
                        toolCenterY.ToString("F3") & ")")


                    Dim toolPath As New ToolShapes.Path2D()

                    toolPath.Add(
                            New ToolShapes.LineSegment2D(
                                New PointD(
                                    toolStartX,
                                    toolCenterY),
                                New PointD(
                                    toolEndX,
                                    toolCenterY)))

                    Dim contour As New ContourFeature With {
                        .ID = importedPart.GetNextFeatureID(),
                        .Description = "Preferred Horizontal AutoTool",
                        .ToolSetupMemberID = horizontalMember.ID,
                        .ToolIndexAngle = 0.0,
                        .Path = toolPath,
                        .IsLogicallyClosed = False
                    }

                    importedPart.Features.Add(contour)

                    tooledExteriorEntityIDs.Add(line.ID)

                    Debug.WriteLine(
                    "Created AutoTool Contour ID=" & contour.ID &
                    " ToolMemberID=" & contour.ToolSetupMemberID)



                    Debug.WriteLine(
                        "AutoTool Profile ID: " & profile.ID &
                        " SegmentReversed: " & segment.Reversed)
                End If

            Next

        Next

        Debug.WriteLine("Closed Profiles: " & closedProfileCount)
        Debug.WriteLine("Horizontal Lines: " & horizontalLineCount)
        Debug.WriteLine("Eligible Horizontal Lines: " & eligibleHorizontalCount)

    End Sub
    Private Sub ProcessVerticalAutoTool(
        importedPart As Part,
        preferredContext As PreferredAutoToolContext,
        profileClassifications As Dictionary(
            Of GeoProfile, GeoProfileClassification),
        selectedLayerSetup As AppData.layersetup,
        tooledExteriorEntityIDs As HashSet(Of Integer))


        Dim verticalMember As ToolSetupMember =
    preferredContext.VerticalMember

        Dim verticalTool As Tool =
            preferredContext.VerticalTool

        Dim verticalAngleValid As Boolean =
            preferredContext.VerticalAngleValid


        Dim verticalLineCount As Integer = 0
        Dim eligibleVerticalCount As Integer = 0

        For Each profile As GeoProfile In importedPart.GeoProfiles

            If profile Is Nothing OrElse
       Not profile.IsClosed Then Continue For

            Dim classification As GeoProfileClassification

            If Not profileClassifications.TryGetValue(
        profile, classification) Then

                Continue For

            End If


            'Preferred Vertical AutoTool applies only to exterior profiles.
            If classification <> GeoProfileClassification.Outside Then
                Continue For
            End If
            Dim reverseProfileDirection As Boolean = False

            If Not PartGeometryBuilder.TryResolveProfileDirection(
        profile,
        classification,
        reverseProfileDirection) Then

                Debug.WriteLine(
            "Vertical AutoTool skipped profile ID=" &
            profile.ID &
            " Classification=" &
            classification.ToString())

                Continue For

            End If

            For Each segment As GeoProfileSegment In profile.Segments

                Dim line As GeoLine = TryCast(segment.Entity, GeoLine)
                If line Is Nothing Then Continue For

                Dim camLayer As Layer =
    TryCast(line.Association, Layer)

                If camLayer Is Nothing Then Continue For
                Dim directive = PartGeometryBuilder.FindDirectiveByCAMLayer(camLayer.Name, selectedLayerSetup)

                If directive Is Nothing Then Continue For

                'Allow AutoTool and designated stations.
                'None explicitly prohibits all tooling.
                Dim selectedStation As String =
    If(directive.Station, String.Empty).Trim()

                If String.IsNullOrWhiteSpace(selectedStation) Then
                    Continue For
                End If

                If String.Equals(
                    selectedStation,
                    "None",
                    StringComparison.OrdinalIgnoreCase) Then

                    Continue For

                End If
                If line.StartPoint Is Nothing OrElse
                line.EndPoint Is Nothing Then Continue For

                Dim dx As Double = line.EndPoint.X - line.StartPoint.X
                Dim dy As Double = line.EndPoint.Y - line.StartPoint.Y

                If Math.Abs(dx) > 0.000001 Then Continue For

                verticalLineCount += 1

                Dim lineLength As Double = Math.Abs(dy)

                If verticalAngleValid AndAlso
           verticalTool IsNot Nothing AndAlso
           verticalTool.TypeID <> 25 AndAlso
           verticalTool.TypeID <> 7 AndAlso
           verticalTool.TypeID <> 8 AndAlso
           verticalTool.TypeID <> 12 AndAlso
           lineLength >= 1.5 * Convert.ToDouble(
               verticalTool.Attributes("LENGTH"),
               Globalization.CultureInfo.InvariantCulture) Then

                    eligibleVerticalCount += 1

                    Dim halfToolLength As Double =
    Convert.ToDouble(
        verticalTool.Attributes("LENGTH"),
        Globalization.CultureInfo.InvariantCulture) / 2.0

                    Dim directionY As Double = Math.Sign(dy)

                    Dim effectiveStartY As Double = line.StartPoint.Y
                    Dim effectiveEndY As Double = line.EndPoint.Y


                    If segment.Reversed Xor reverseProfileDirection Then
                        directionY = -directionY
                        effectiveStartY = line.EndPoint.Y
                        effectiveEndY = line.StartPoint.Y
                    End If

                    Dim toolStartY As Double =
    effectiveStartY + directionY * halfToolLength

                    Dim toolEndY As Double =
    effectiveEndY - directionY * halfToolLength

                    Debug.WriteLine(
                        "Vertical Tool Center: StartY=" &
                        toolStartY.ToString("F3") &
                        " EndY=" &
                        toolEndY.ToString("F3") &
                        " X=" &
                        line.StartPoint.X.ToString("F3"))

                    Dim halfToolWidth As Double =
    Convert.ToDouble(
        verticalTool.Attributes("WIDTH"),
        Globalization.CultureInfo.InvariantCulture) / 2.0

                    Dim toolCenterX As Double = line.StartPoint.X


                    Select Case directive.CutSide.ToString()

                        Case "Left"
                            toolCenterX -= directionY * halfToolWidth

                        Case "Right"
                            toolCenterX += directionY * halfToolWidth

                        Case "None"
        ' No perpendicular offset.

                        Case "Auto"
                            Debug.WriteLine("Vertical Auto CutSide: Not yet implemented")
                            Continue For

                    End Select

                    Debug.WriteLine(
                        "Vertical Offset Tool Center: Start=(" &
                        toolCenterX.ToString("F3") & "," &
                        toolStartY.ToString("F3") &
                        ") End=(" &
                        toolCenterX.ToString("F3") & "," &
                        toolEndY.ToString("F3") & ")")


                    Dim toolPath As New ToolShapes.Path2D()

                    toolPath.Add(
    New ToolShapes.LineSegment2D(
        New PointD(
            toolCenterX,
            toolStartY),
        New PointD(
            toolCenterX,
            toolEndY)))

                    Dim contour As New ContourFeature With {
                    .ID = importedPart.GetNextFeatureID(),
                    .Description = "Preferred Vertical AutoTool",
                    .ToolSetupMemberID = verticalMember.ID,
                    .ToolIndexAngle = 90.0,
                    .Path = toolPath,
                    .IsLogicallyClosed = False
                }

                    importedPart.Features.Add(contour)

                    tooledExteriorEntityIDs.Add(line.ID)

                    Debug.WriteLine(
    "Created Vertical AutoTool Contour ID=" & contour.ID &
    " ToolMemberID=" & contour.ToolSetupMemberID)



                    Debug.WriteLine(
                "Eligible Vertical Line: Length=" &
                lineLength.ToString("F3") &
                " Start=(" & line.StartPoint.X & "," & line.StartPoint.Y & ")" &
                " End=(" & line.EndPoint.X & "," & line.EndPoint.Y & ")")

                End If

            Next

        Next

        Debug.WriteLine("Vertical Lines: " & verticalLineCount)
        Debug.WriteLine("Eligible Vertical Lines: " & eligibleVerticalCount)

    End Sub


    Private Class PreferredAutoToolContext

        Public Property HorizontalMember As ToolSetupMember
        Public Property VerticalMember As ToolSetupMember

        Public Property HorizontalTool As Tool
        Public Property VerticalTool As Tool

        Public Property HorizontalShape As ToolShape
        Public Property VerticalShape As ToolShape

        Public Property HorizontalAngleValid As Boolean
        Public Property VerticalAngleValid As Boolean

    End Class

    Private Function InitializePreferredAutoTools(
    toolSetupID As Integer) As PreferredAutoToolContext

        Dim context As New PreferredAutoToolContext()

        Dim activeToolSetup As ToolSetup =
    AppData.ToolSetups.FirstOrDefault(
        Function(ts) ts.ID = toolSetupID)

        If activeToolSetup Is Nothing Then
            Return context
        End If


        context.HorizontalMember =
    AppData.ToolSetupMembers.FirstOrDefault(
        Function(m) m.ID =
            activeToolSetup.PreferredHorizontalCuttingToolID)

        Dim horizontalStation = Nothing

        If context.HorizontalMember IsNot Nothing Then

            horizontalStation =
        AppData.StationsTable.Rows.FirstOrDefault(
            Function(s) CInt(s("ID")) =
                context.HorizontalMember.StationID)

        End If


        context.VerticalMember =
    AppData.ToolSetupMembers.FirstOrDefault(
        Function(m) m.ID =
            activeToolSetup.PreferredVerticalCuttingToolID)

        Dim verticalStation = Nothing

        If context.VerticalMember IsNot Nothing Then

            verticalStation =
        AppData.StationsTable.Rows.FirstOrDefault(
            Function(s) CInt(s("ID")) =
                context.VerticalMember.StationID)

        End If

        Dim horizontalAutoIndex As Boolean = False

        If horizontalStation IsNot Nothing Then
            horizontalAutoIndex =
        Not IsDBNull(horizontalStation("AutoIndex")) AndAlso
        Convert.ToBoolean(horizontalStation("AutoIndex"))
        End If

        context.HorizontalAngleValid =
    context.HorizontalMember IsNot Nothing AndAlso
    (horizontalAutoIndex OrElse
     Math.Abs(context.HorizontalMember.IndexAngle - 0.0) < 0.001 OrElse
     Math.Abs(context.HorizontalMember.IndexAngle - 180.0) < 0.001)


        Dim verticalAutoIndex As Boolean = False

        If verticalStation IsNot Nothing Then
            verticalAutoIndex =
        Not IsDBNull(verticalStation("AutoIndex")) AndAlso
        Convert.ToBoolean(verticalStation("AutoIndex"))
        End If

        context.VerticalAngleValid =
    context.VerticalMember IsNot Nothing AndAlso
    (verticalAutoIndex OrElse
     Math.Abs(context.VerticalMember.IndexAngle - 90.0) < 0.001 OrElse
     Math.Abs(context.VerticalMember.IndexAngle - 270.0) < 0.001)


        If context.HorizontalAngleValid Then

            ToolShapeResolver.TryResolve(
        context.HorizontalMember.ID,
        context.HorizontalTool,
        context.HorizontalShape)

        End If

        If context.VerticalAngleValid Then

            ToolShapeResolver.TryResolve(
        context.VerticalMember.ID,
        context.VerticalTool,
        context.VerticalShape)

        End If


        Debug.WriteLine(
    "Preferred AutoTool Context | " &
    "HorizontalMember=" &
    If(context.HorizontalMember Is Nothing,
       "None",
       context.HorizontalMember?.ID.ToString()) &
    " | VerticalMember=" &
    If(context.VerticalMember Is Nothing,
       "None",
       context.VerticalMember?.ID.ToString()) &
    " | HorizontalResolved=" &
    (context.HorizontalTool IsNot Nothing).ToString() &
    " | VerticalResolved=" &
    (context.VerticalTool IsNot Nothing).ToString())

        Return context

    End Function


    Public Function FileOpen()

        frmMain.Cursor = Cursors.WaitCursor

        Try

            Debug.WriteLine("Right before New DXFFileSelectionDialog()")

            Using dlg As New DXFFileSelectionDialog()

                If dlg.ShowDialog() <> DialogResult.OK Then
                    Return Nothing
                End If

                Select Case dlg.SelectedFileType

                    Case "MM3"

                        Try

                            Dim nativeFile As MM3NativeFile =
                            MM3NativeFileService.ReadNativeFile(
                                dlg.SelectedFilePath)

                            Dim restoredJob As Job =
                            MM3NativeFileService.RestoreJobInformation(
                                nativeFile)

                            Dim restoredContext As JobContext =
                            MM3NativeFileService.RestoreManufacturingEnvironment(
                                nativeFile)

                            Dim restoredActiveLayer As Layer = Nothing

                            Dim restoredSheet As JobSheet =
                            MM3NativeFileService.RestoreJobSheet(
                                nativeFile,
                                restoredActiveLayer)

                            restoredJob.JobSheets.Add(restoredSheet)

                            '============================================================
                            ' Establish Active Layer for Older MM3 Files
                            '============================================================
                            If restoredActiveLayer Is Nothing Then

                                If restoredSheet.Parts.Count <> 1 Then

                                    Throw New InvalidDataException(
                                    "The restored JobSheet must contain exactly one Part.")

                                End If

                                Dim restoredPart As Part =
                                restoredSheet.Parts(0)

                                restoredActiveLayer =
                                restoredPart.Layers.FirstOrDefault(
                                    Function(layer) String.Equals(
                                        layer.Name,
                                        "Layer_1",
                                        StringComparison.OrdinalIgnoreCase))

                                If restoredActiveLayer Is Nothing Then

                                    restoredActiveLayer =
                                    restoredPart.Layers.FirstOrDefault()

                                End If

                                If restoredActiveLayer Is Nothing Then

                                    restoredActiveLayer = New Layer With {
                                    .ID = 1,
                                    .Name = "Layer_1",
                                    .Color = System.Drawing.Color.White,
                                    .Visible = True
                                }

                                    restoredPart.Layers.Add(restoredActiveLayer)

                                End If

                            End If

                            restoredContext.WorkZones =
                            restoredSheet.WorkZones

                            Dim mm As MM3 =
                            restoredSheet.ManufacturingModel

                            '============================================================
                            ' Report Restored Collections
                            '============================================================
                            Debug.WriteLine("===== MM3 RESTORED COLLECTIONS =====")

                            Debug.WriteLine(
                            "Parts: " & restoredSheet.Parts.Count)

                            Dim partGeometryCount As Integer = 0

                            For Each part As Part In restoredSheet.Parts

                                If part Is Nothing OrElse
                                part.Geometry Is Nothing Then Continue For

                                partGeometryCount += part.Geometry.Count

                            Next

                            Debug.WriteLine(
                            "PartGeometry: " &
                            partGeometryCount.ToString())

                            Debug.WriteLine(
                            "ManufacturingGeometry: " &
                            If(mm.ManufacturingGeometry Is Nothing,
                               "Nothing",
                               mm.ManufacturingGeometry.Count.ToString()))

                            Debug.WriteLine(
                            "WorkZones: " &
                            restoredSheet.WorkZones.Count)

                            Debug.WriteLine(
                            "WorkZoneAssignments: " &
                            restoredSheet.ManufacturingModel.
                                WorkZoneAssignments.Count)

                            '============================================================
                            ' Preserve Original MM3 Filename
                            '============================================================
                            restoredSheet.MM3FilePath =
                            dlg.SelectedFilePath

                            '============================================================
                            ' Restore Saved Sheet Dimensions
                            '============================================================
                            matWidth = CDbl(restoredSheet.Width)
                            matLength = CDbl(restoredSheet.Length)

                            '============================================================
                            ' Initialize MM3 Drawing View
                            '============================================================
                            Dim panelWidth As Integer =
                            frmMain.pnlPicmodeler.ClientSize.Width

                            Dim panelHeight As Integer =
                            frmMain.pnlPicmodeler.ClientSize.Height

                            If matLength <= 0 OrElse
                            matWidth <= 0 OrElse
                            panelWidth <= 40 OrElse
                            panelHeight <= 40 Then

                                Throw New InvalidDataException(
                                "Invalid MM3 sheet dimensions or drawing panel size.")

                            End If

                            Dim margin As Integer = 20

                            Dim scaleX As Double =
                            (panelWidth - 2 * margin) / matLength

                            Dim scaleY As Double =
                            (panelHeight - 2 * margin) / matWidth

                            Dim scale As Double =
                            Math.Min(scaleX, scaleY)

                            Dim offsetX As Double =
                            (panelWidth - matLength * scale) / 2

                            Dim offsetY As Double =
                            panelHeight - (matWidth * scale) - margin

                            myTransform = New ViewTransform With {
                            .Scale = scale,
                            .OffsetX = offsetX,
                            .OffsetY = offsetY
                        }

                            '============================================================
                            ' Activate Restored MM3 Job
                            '============================================================
                            CurrentProductionJob = restoredJob
                            CurrentJob = restoredContext

                            ' MM3 is already restored.
                            ' Do not run DXF import.

                            _DoDrawUI = True

                            '============================================================
                            ' Register Restored MM3 Geometry
                            '============================================================
                            frmMain.BuildDrawables()

                            frmMain.pnlPicmodeler.Invalidate()

                            frmMain.RefreshEntityList()

                        Catch ex As Exception

                            MessageBox.Show(
                            "MM3 restoration failed:" &
                            Environment.NewLine &
                            ex.ToString(),
                            "Open Model",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error)

                        End Try

                        Return Nothing

                    Case "NST", "CTG"

                        MessageBox.Show(
                        "Opening " & dlg.SelectedFileType &
                        " files is not connected yet." &
                        Environment.NewLine &
                        dlg.SelectedFilePath,
                        "Open Model",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information)

                        Return Nothing

                    Case "DXF"

                        ' Continue through the DXF workflow.

                    Case Else

                        MessageBox.Show("Unsupported file type.")

                        Return Nothing

                End Select

                '============================================================
                ' DXF Import
                '============================================================
                Dim pendingDxfPath As String =
                dlg.SelectedDxfPath

                Using frm As New frmOpenProject(pendingDxfPath)

                    If frm.ShowDialog() <> DialogResult.OK Then
                        Return Nothing
                    End If

                    '============================================================
                    ' Retrieve Accepted Configuration
                    '============================================================
                    Dim candidateMachineID As Integer = frm.AcceptedMachineID

                    Dim candidateToolSetupID As Integer = frm.AcceptedToolSetupID

                    Dim candidateLayerSetupID As Integer = frm.AcceptedLayerSetupID

                    Dim candidateMaterialID As Integer = frm.AcceptedMaterialID

                    Dim candidateMaterialTypeID As Integer = frm.AcceptedMaterialTypeID

                    Dim candidateToolSetup As ToolSetup = frm.AcceptedToolSetup
                    Dim candidateLayerSetup As AppData.layersetup = frm.AcceptedLayerSetup

                    Dim candidateMaterial As MaterialSheet = frm.AcceptedMaterial

                    '============================================================
                    ' Retrieve Accepted Job Information
                    '============================================================
                    Dim candidateCustomerName As String = frm.CustomerName

                    Dim candidateOrderPO As String = frm.OrderPO

                    Dim candidateDueDate As Object = frm.DueDate

                    Dim initialLayer As Layer = Nothing

                    '============================================================
                    ' Prepare and Activate Production Job
                    '============================================================
                    If Not PrePareUI(
                            pendingDxfPath,
                            candidateLayerSetup,
                            candidateToolSetupID,
                            candidateMachineID,
                            candidateLayerSetupID,
                            candidateMaterialID,
                            candidateMaterialTypeID,
                            candidateCustomerName,
                            candidateOrderPO,
                            candidateDueDate,
                            initialLayer) Then

                        Return Nothing

                    End If

                    '============================================================
                    ' Commit Accepted Configuration
                    '============================================================
                    SelectedMachineID = candidateMachineID

                    SelectedToolSetupID = candidateToolSetupID
                    _selectedToolSetup = candidateToolSetup

                    SelectedLayerSetupID = candidateLayerSetupID
                    _selectedLayerSetup = candidateLayerSetup

                    _SelectedMaterialID = candidateMaterialID
                    _selectedMaterial = candidateMaterial

                    '============================================================
                    ' Commit Accepted Job Information
                    '============================================================
                    PendingCustomerName = candidateCustomerName
                    PendingOrderPO = candidateOrderPO
                    PendingDueDate = candidateDueDate

                    _selectedDxfPath = pendingDxfPath


                    '============================================================
                    ' Initialize Activated Production Job UI
                    '============================================================
                    Try

                        '--------------------------------------------------------
                        ' Establish Active CAD Layer
                        '--------------------------------------------------------
                        frmMain.OnActiveLayerChanged(initialLayer)

                        '--------------------------------------------------------
                        ' Initialize Entity List
                        '--------------------------------------------------------
                        'frmMain.InitializeEntityList()

                        '--------------------------------------------------------
                        ' Reset Previous Production Selection
                        '--------------------------------------------------------
                        frmMain.ResetProductionSelection()

                        '--------------------------------------------------------
                        ' Initialize Graphics and Selection
                        '--------------------------------------------------------
                        frmMain.BuildDrawables()

                        '--------------------------------------------------------
                        ' Initialize Project UI
                        '--------------------------------------------------------
                        frmMain.InitializeWorkZonesPanel()
                        frmMain.RefreshEntityList()

                        '--------------------------------------------------------
                        ' Enable Rendering
                        '--------------------------------------------------------
                        _DoDrawUI = True

                        frmMain.pnlPicmodeler.Invalidate()

                    Catch ex As Exception

                        _DoDrawUI = False

                        Debug.WriteLine(
                            "PRODUCTION UI INITIALIZATION FAILED: " &
                            ex.ToString())

                        frmMain.pnlPicmodeler.Invalidate()

                        MessageBox.Show(
                                "The new production job has been activated, but " &
                                "the user interface could not be initialized." &
                                Environment.NewLine & Environment.NewLine &
                                "Rendering has been disabled." &
                                Environment.NewLine &
                                "Configuration defaults have not been saved." &
                                Environment.NewLine & Environment.NewLine &
                                ex.Message,
                                "Production Job Initialization",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error)

                        Return Nothing

                    End Try                    '============================================================
                    ' Persist Accepted Configuration Defaults
                    '============================================================
                    Try

                        frm.SaveAcceptedSelections()

                    Catch ex As Exception

                        Debug.WriteLine(
                            "CONFIGURATION DEFAULTS SAVE FAILED: " &
                            ex.ToString())

                        MessageBox.Show(
                            "The production job was prepared successfully, but " &
                            "the configuration defaults could not be saved." &
                            Environment.NewLine & Environment.NewLine &
                            ex.Message,
                            "Configuration Defaults",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning)

                    End Try
                End Using

            End Using

        Finally

            frmMain.Cursor = Cursors.Default

        End Try

    End Function


    Public Function ResolveWinding(
        role As AutoPunchingEngine.ProfileRole,
        cutDir As AutoPunchingEngine.CutDirection) _
        As AutoPunchingEngine.WindingDirection

        If cutDir = AutoPunchingEngine.CutDirection.Auto Then

            Return If(
                role = AutoPunchingEngine.ProfileRole.Inside,
                AutoPunchingEngine.WindingDirection.CCW,
                AutoPunchingEngine.WindingDirection.CW)

        End If

        ' For explicit CutDirection
        Return If(
            cutDir = AutoPunchingEngine.CutDirection.CW,
            AutoPunchingEngine.WindingDirection.CW,
            AutoPunchingEngine.WindingDirection.CCW)

    End Function


    Public Function BuildLayerColorMap(
        layerSetup As AppData.layersetup
    ) As Dictionary(Of String, Color)

        Dim dict As New Dictionary(Of String, Color)(
            StringComparer.OrdinalIgnoreCase)

        For Each layer In layerSetup.Layers
            dict(layer.CADLayer) = layer.DisplayColor
        Next

        Return dict

    End Function


    Function DetermineType(entity As Object) As CamEntityType

        ' This is simplified; adapt based on your DXF entity type

        If TypeOf entity Is DxfLine Then
            Return CamEntityType.Line
        End If

        If TypeOf entity Is DxfCircle Then
            Return CamEntityType.Circle
        End If

        If TypeOf entity Is DxfArc Then
            Return CamEntityType.Arc
        End If

        If TypeOf entity Is DxfPoint Then
            Return CamEntityType.Point
        End If

        Return CamEntityType.Line ' default fallback

    End Function


    Public Function DxfColorToDrawingColor(
        dxfColor As DxfColor,
        bgColor As Color) As Color

        Dim result As Color =
            System.Drawing.Color.Black

        If dxfColor IsNot Nothing Then

            Dim aci As Short =
                dxfColor.RawValue

            Select Case aci

                Case 1
                    result = System.Drawing.Color.Red

                Case 2
                    result = System.Drawing.Color.Yellow

                Case 3
                    result = System.Drawing.Color.Green

                Case 4
                    result = System.Drawing.Color.Cyan

                Case 5
                    result = System.Drawing.Color.Blue

                Case 6
                    result = System.Drawing.Color.Magenta

                Case 7
                    result = System.Drawing.Color.White

                Case Else
                    result = System.Drawing.Color.Black

            End Select

        End If

        ' Background safety
        If result.ToArgb() = bgColor.ToArgb() Then

            result =
                If(
                    bgColor.GetBrightness() > 0.5,
                    System.Drawing.Color.Black,
                    System.Drawing.Color.White)

        End If

        Return result

    End Function


    '-----------------------------------
    ' Map AutoCAD ColorIndex to Drawing.Color
    '-----------------------------------

    Private Function IxMiliaColorIndexToDrawingColor(
        index As Integer) As System.Drawing.Color

        ' Minimal palette mapping

        Select Case index

            Case 1
                Return System.Drawing.Color.Red

            Case 2
                Return System.Drawing.Color.Yellow

            Case 3
                Return System.Drawing.Color.Green

            Case 4
                Return System.Drawing.Color.Cyan

            Case 5
                Return System.Drawing.Color.Blue

            Case 6
                Return System.Drawing.Color.Magenta

            Case 7
                Return System.Drawing.Color.White

            Case Else
                Return System.Drawing.Color.Black

        End Select

    End Function


    '-------------------------------------------------
    ' Helper functions for DXF entities
    '-------------------------------------------------

    Public Function GetEntityStartPoint(
        e As ImportedEntity) As DxfPoint

        Select Case e.GeometryType

            Case ImportedEntity.GeometryTypeEnum.Line

                Return e.Line.P1

            Case ImportedEntity.GeometryTypeEnum.Arc

                Return GetArcStartPoint(e.Arc)

            Case ImportedEntity.GeometryTypeEnum.Circle

                ' For circles, arbitrarily pick a point on circumference (0 degrees)

                Return New DxfPoint(
                    e.Circle.Center.X + e.Circle.Radius,
                    e.Circle.Center.Y,
                    0)

            Case Else

                Throw New ArgumentException(
                    "Unsupported geometry type")

        End Select

    End Function


    ''' <summary>
    ''' Computes the start point of a DXF Arc based on its center, radius, and start angle.
    ''' </summary>

    Public Function MinDistanceBetweenEntities(
        e1 As ImportedEntity,
        e2 As ImportedEntity) As Double

        ' Profiles must not cross CAM layers.
        If Not String.Equals(
            e1.CAMLayer,
            e2.CAMLayer,
            StringComparison.OrdinalIgnoreCase) Then

            Return Double.MaxValue

        End If

        Dim points1 As New List(Of DxfPoint)
        Dim points2 As New List(Of DxfPoint)


        ' ---------------------------------------
        ' Entity 1 connection points
        ' ---------------------------------------

        Select Case e1.GeometryType

            Case ImportedEntity.GeometryTypeEnum.Line

                points1.Add(e1.Line.P1)
                points1.Add(e1.Line.P2)

            Case ImportedEntity.GeometryTypeEnum.Arc

                points1.Add(GetArcStartPoint(e1.Arc))
                points1.Add(GetArcEndPoint(e1.Arc))

            Case ImportedEntity.GeometryTypeEnum.Circle

                ' A circle is already closed.
                ' It does not have an open connection endpoint.

                Return Double.MaxValue

        End Select


        ' ---------------------------------------
        ' Entity 2 connection points
        ' ---------------------------------------

        Select Case e2.GeometryType

            Case ImportedEntity.GeometryTypeEnum.Line

                points2.Add(e2.Line.P1)
                points2.Add(e2.Line.P2)

            Case ImportedEntity.GeometryTypeEnum.Arc

                points2.Add(GetArcStartPoint(e2.Arc))
                points2.Add(GetArcEndPoint(e2.Arc))

            Case ImportedEntity.GeometryTypeEnum.Circle

                Return Double.MaxValue

        End Select


        ' ---------------------------------------
        ' Find minimum endpoint-to-endpoint distance
        ' ---------------------------------------

        Dim minDistance As Double =
            Double.MaxValue

        For Each p1 As DxfPoint In points1

            For Each p2 As DxfPoint In points2

                Dim dx As Double =
                    p1.X - p2.X

                Dim dy As Double =
                    p1.Y - p2.Y

                Dim dz As Double =
                    p1.Z - p2.Z

                Dim distance As Double =
                    Math.Sqrt(
                        dx * dx +
                        dy * dy +
                        dz * dz)

                If distance < minDistance Then
                    minDistance = distance
                End If

            Next

        Next

        Return minDistance

    End Function


    ''' <summary>
    ''' Computes the start point of a DXF Arc based on its center, radius, and start angle.
    ''' </summary>

    Public Function GetArcStartPoint(
        arc As DxfArc) As DxfPoint

        Dim rad As Double =
            arc.StartAngle * Math.PI / 180.0

        Return New DxfPoint(
            arc.Center.X +
                arc.Radius * Math.Cos(rad),
            arc.Center.Y +
                arc.Radius * Math.Sin(rad),
            0)

    End Function


    ''' <summary>
    ''' Computes the end point of a DXF Arc based on its center, radius, and end angle.
    ''' </summary>

    Public Function GetArcEndPoint(
        arc As DxfArc) As DxfPoint

        Dim rad As Double =
            arc.EndAngle * Math.PI / 180.0

        Return New DxfPoint(
            arc.Center.X +
                arc.Radius * Math.Cos(rad),
            arc.Center.Y +
                arc.Radius * Math.Sin(rad),
            0)

    End Function


    ' Helper function to avoid drawing on the same color as the background

    Private Function AdjustColorForBackground(
        c As Color,
        bgColor As Color) As Color

        If c.ToArgb() = bgColor.ToArgb() Then

            ' Simple adjustment: invert color

            Return System.Drawing.Color.FromArgb(
                c.A,
                255 - c.R,
                255 - c.G,
                255 - c.B)

        End If

        Return c

    End Function


    Private Function MatchDirective(
        entity As DxfEntity,
        layerSetup As AppData.layersetup) As Directive

        ' IMPORTANT:
        ' Directives are evaluated in the order they appear in LayerSetups.json
        ' First match wins. Only one Directive may apply.

        For Each d In layerSetup.Layers

            If DirectiveMatchesEntity(d, entity) Then
                Return d
            End If

        Next

        Return Nothing

    End Function


    Private Function DirectiveMatchesEntity(
        directive As AppData.Directive,
        entity As DxfEntity) As Boolean

        If directive Is Nothing OrElse
           entity Is Nothing Then

            Return False

        End If

        If String.IsNullOrWhiteSpace(
            directive.CADLayer) Then

            Return False

        End If

        If String.IsNullOrWhiteSpace(
            entity.Layer) Then

            Return False

        End If

        Return String.Equals(
            entity.Layer.Trim(),
            directive.CADLayer.Trim(),
            StringComparison.OrdinalIgnoreCase)

    End Function


    ' Helper to compute key points for arc bounding box

    Private Function GetArcBoundingPoints(
        a As DxfArc) As List(Of DxfPoint)

        Dim points As New List(Of DxfPoint)

        ' Start and end points

        Dim startRad =
            a.StartAngle * Math.PI / 180

        Dim endRad =
            a.EndAngle * Math.PI / 180

        points.Add(
            New DxfPoint(
                a.Center.X +
                    a.Radius * Math.Cos(startRad),
                a.Center.Y +
                    a.Radius * Math.Sin(startRad),
                0))

        points.Add(
            New DxfPoint(
                a.Center.X +
                    a.Radius * Math.Cos(endRad),
                a.Center.Y +
                    a.Radius * Math.Sin(endRad),
                0))


        ' Check cardinal points (0, 90, 180, 270 degrees)

        Dim angles = {0, 90, 180, 270}

        For Each deg In angles

            Dim rad =
                deg * Math.PI / 180

            If deg >= a.StartAngle AndAlso
               deg <= a.EndAngle Then

                points.Add(
                    New DxfPoint(
                        a.Center.X +
                            a.Radius * Math.Cos(rad),
                        a.Center.Y +
                            a.Radius * Math.Sin(rad),
                        0))

            End If

        Next

        Return points

    End Function


    ' Compute all pairs of entities closer than gapTolerance
    '-------------------------------------------------

    Public Function ComputeGapPairs(
        entities As List(Of ImportedEntity),
        gapTolerance As Double) _
        As List(Of Tuple(Of ImportedEntity, ImportedEntity))

        Dim gapPairs As New List(Of Tuple(Of ImportedEntity, ImportedEntity))()

        For i As Integer = 0 To entities.Count - 2

            For j As Integer = i + 1 To entities.Count - 1

                Dim e1 = entities(i)
                Dim e2 = entities(j)


                ' Profiles cannot cross CAD layers.

                If e1.CadEntity Is Nothing OrElse
                   e2.CadEntity Is Nothing Then

                    Continue For

                End If


                If Not String.Equals(
                    e1.CadEntity.LayerName,
                    e2.CadEntity.LayerName,
                    StringComparison.OrdinalIgnoreCase) Then

                    Continue For

                End If


                Dim dist =
                    MinDistanceBetweenEntities(
                        e1,
                        e2)


                If dist <= gapTolerance Then

                    gapPairs.Add(
                        Tuple.Create(Of ImportedEntity, ImportedEntity)(
                            e1,
                            e2))

                End If

            Next

        Next

        Return gapPairs

    End Function


    'Public Function ComputeSignedArea(profile As List(Of CadEntity)) As Double
    '    ' Treat profile as polygon using start points of entities
    '    Dim points As New List(Of (Double, Double))()
    '
    '    For Each e As CadEntity In profile
    '        Dim endpoints = GetEntityEndpoints(e)
    '        points.Add(endpoints.Item1)
    '    Next
    '
    '    Dim area As Double = 0
    '    Dim n As Integer = points.Count
    '
    '    For i As Integer = 0 To n - 1
    '        Dim j As Integer = (i + 1) Mod n
    '        area += (points(i).Item1 * points(j).Item2) -
    '                (points(j).Item1 * points(i).Item2)
    '    Next
    '
    '    Return area / 2.0
    'End Function


    '-----------------------------------------
    ' Compute 2D distance between DxfPoints
    '-----------------------------------------

    Public Function Distance(
        p1 As DxfPoint,
        p2 As DxfPoint) As Double

        Dim dx As Double =
            p2.X - p1.X

        Dim dy As Double =
            p2.Y - p1.Y

        Return Math.Sqrt(
            dx * dx +
            dy * dy)

    End Function


    Public ReadOnly Property SelectedLayerSetup _
        As AppData.layersetup

        Get
            Return _selectedLayerSetup
        End Get

    End Property


    Public Sub SetFilename(
        ByVal Filename As String)

        m_FileName = Filename

    End Sub


    Public Function GetFilename() As String

        GetFilename = m_FileName

    End Function


    Private Function FindLayer(
        dxf As DxfFile,
        layerName As String) As DxfLayer

        Return dxf.Layers.FirstOrDefault(
            Function(l) l.Name = layerName)

    End Function


    Public Function ConvertCadEntitiesToImportedEntities(
        cadEntities As List(Of CadEntity),
        layerSetup As AppData.layersetup) _
        As List(Of ImportedEntity)

        Dim results As New List(Of ImportedEntity)()

        If cadEntities Is Nothing OrElse
           cadEntities.Count = 0 Then

            Return results

        End If

        If layerSetup Is Nothing OrElse
           layerSetup.Layers Is Nothing OrElse
           layerSetup.Layers.Count = 0 Then

            Return results

        End If


        ' Find the *DEFAULT* directive once.

        Dim defaultDirective As AppData.Directive =
            layerSetup.Layers.FirstOrDefault(
                Function(d) String.Equals(
                    d.CADLayer,
                    "*DEFAULT*",
                    StringComparison.OrdinalIgnoreCase))


        For Each cad As CadEntity In cadEntities

            If cad Is Nothing Then Continue For


            ' ----------------------------------------
            ' Find directive for this CAD layer.
            ' ----------------------------------------

            Dim directive As AppData.Directive =
                layerSetup.Layers.FirstOrDefault(
                    Function(d) String.Equals(
                        d.CADLayer,
                        cad.LayerName,
                        StringComparison.OrdinalIgnoreCase))


            ' No specific layer match -> use *DEFAULT*

            If directive Is Nothing Then
                directive = defaultDirective
            End If


            ' There should always be a default according
            ' to layersetup.Validate(), but don't fail the
            ' entire import if one is missing.

            If directive Is Nothing Then
                Continue For
            End If


            Dim imported As New ImportedEntity()

            cad.LayerName = directive.CAMLayer

            imported.CadEntity = cad

            imported.CAMLayer = directive.CAMLayer
            imported.DirectiveID = directive.ID
            imported.DisplayColor = directive.DisplayColor

            ' ----------------------------------------
            ' Geometry.
            ' ----------------------------------------

            If TypeOf cad Is CadEntity.CadLine Then

                Dim line As CadEntity.CadLine =
                    DirectCast(
                        cad,
                        CadEntity.CadLine)

                imported.GeometryType =
                    DxfGeometryHelpers.GeometryTypeEnum.Line

                imported.Line =
                    New DxfLine(
                        New DxfPoint(
                            line.StartPoint.X,
                            line.StartPoint.Y,
                            0),
                        New DxfPoint(
                            line.EndPoint.X,
                            line.EndPoint.Y,
                            0))


            ElseIf TypeOf cad Is CadEntity.CadCircle Then

                Dim circle As CadEntity.CadCircle =
                    DirectCast(
                        cad,
                        CadEntity.CadCircle)

                imported.GeometryType =
                    DxfGeometryHelpers.GeometryTypeEnum.Circle

                imported.Circle =
                    New DxfCircle(
                        New DxfPoint(
                            circle.Center.X,
                            circle.Center.Y,
                            0),
                        circle.Radius)

                imported.Radius =
                    circle.Radius


            ElseIf TypeOf cad Is CadEntity.CadArc Then

                Dim arc As CadEntity.CadArc =
                    DirectCast(
                        cad,
                        CadEntity.CadArc)

                imported.GeometryType =
                    DxfGeometryHelpers.GeometryTypeEnum.Arc

                imported.Arc =
                    New DxfArc(
                        New DxfPoint(
                            arc.Center.X,
                            arc.Center.Y,
                            0),
                        arc.Radius,
                        arc.StartAngle,
                        arc.EndAngle)

                imported.Radius =
                    arc.Radius

                imported.StartAngle =
                    arc.StartAngle

                imported.EndAngle =
                    arc.EndAngle


            ElseIf TypeOf cad Is CadPoint Then

                Dim point As CadPoint =
                    DirectCast(
                        cad,
                        CadPoint)

                imported.GeometryType =
                    DxfGeometryHelpers.GeometryTypeEnum.Point

                imported.Point =
                    New DxfPoint(
                        point.Position.X,
                        point.Position.Y,
                        0)


            Else

                ' Unsupported CAD entity type for the
                ' current profile pipeline.

                Continue For

            End If


            results.Add(imported)

        Next


        Return results

    End Function


    '-----------------------------------------
    ' Get the start point of an imported entity
    '-----------------------------------------

    Private Function GetImportedEntityStartPoint(
        entity As ImportedEntity) As PointF

        If entity Is Nothing Then
            Return PointF.Empty
        End If


        Select Case entity.GeometryType

            Case DxfGeometryHelpers.GeometryTypeEnum.Line

                If entity.Line Is Nothing Then
                    Return PointF.Empty
                End If

                Return New PointF(
                    CSng(entity.Line.P1.X),
                    CSng(entity.Line.P1.Y))


            Case DxfGeometryHelpers.GeometryTypeEnum.Arc

                If entity.Arc Is Nothing Then
                    Return PointF.Empty
                End If

                Return Geometry2D.PointOnCircle(
                    New PointF(
                        CSng(entity.Arc.Center.X),
                        CSng(entity.Arc.Center.Y)),
                    entity.Arc.Radius,
                    DegreesToRadians(
                        entity.Arc.StartAngle))


            Case Else

                Return PointF.Empty

        End Select

    End Function


    '-----------------------------------------
    ' Get the end point of an imported entity
    '-----------------------------------------

    Private Function GetImportedEntityEndPoint(
        entity As ImportedEntity) As PointF

        If entity Is Nothing Then
            Return PointF.Empty
        End If


        Select Case entity.GeometryType

            Case DxfGeometryHelpers.GeometryTypeEnum.Line

                If entity.Line Is Nothing Then
                    Return PointF.Empty
                End If

                Return New PointF(
                    CSng(entity.Line.P2.X),
                    CSng(entity.Line.P2.Y))


            Case DxfGeometryHelpers.GeometryTypeEnum.Arc

                If entity.Arc Is Nothing Then
                    Return PointF.Empty
                End If

                Return Geometry2D.PointOnCircle(
                    New PointF(
                        CSng(entity.Arc.Center.X),
                        CSng(entity.Arc.Center.Y)),
                    entity.Arc.Radius,
                    DegreesToRadians(
                        entity.Arc.EndAngle))


            Case Else

                Return PointF.Empty

        End Select

    End Function


    '-----------------------------------------
    ' Convert CAD degrees to path radians
    '-----------------------------------------

    Private Function DegreesToRadians(
        degrees As Double) As Double

        Return degrees * Math.PI / 180.0

    End Function


    ''-----------------------------------------
    '' Order the entities in a connected profile
    ''-----------------------------------------

    'Public Function OrderProfileEntities(
    '    profileEntities As List(Of ImportedEntity),
    '    tolerance As Double) _
    '    As List(Of ImportedEntity)

    '    Dim ordered As New List(Of ImportedEntity)()

    '    If profileEntities Is Nothing OrElse
    '       profileEntities.Count = 0 Then

    '        Return ordered

    '    End If


    '    Dim remaining As New List(Of ImportedEntity)(
    '        profileEntities)


    '    ' Start with the first entity.

    '    Dim current As ImportedEntity =
    '        remaining(0)

    '    remaining.RemoveAt(0)

    '    ordered.Add(current)


    '    Dim currentEnd As PointF =
    '        GetImportedEntityEndPoint(current)


    '    While remaining.Count > 0

    '        Dim foundIndex As Integer = -1
    '        Dim reverse As Boolean = False


    '        For i As Integer = 0 To remaining.Count - 1

    '            Dim candidate As ImportedEntity =
    '                remaining(i)

    '            Dim candidateStart As PointF =
    '                GetImportedEntityStartPoint(candidate)

    '            Dim candidateEnd As PointF =
    '                GetImportedEntityEndPoint(candidate)


    '            If DistanceBetweenPoints(
    '                currentEnd,
    '                candidateStart) <= tolerance Then

    '                foundIndex = i
    '                reverse = False

    '                Exit For

    '            End If


    '            If DistanceBetweenPoints(
    '                currentEnd,
    '                candidateEnd) <= tolerance Then

    '                foundIndex = i
    '                reverse = True

    '                Exit For

    '            End If

    '        Next


    '        If foundIndex < 0 Then
    '            Exit While
    '        End If


    '        Dim nextEntity As ImportedEntity =
    '            remaining(foundIndex)

    '        remaining.RemoveAt(foundIndex)


    '        If reverse Then

    '            nextEntity =
    '                ReverseImportedEntity(
    '                    nextEntity)

    '        End If


    '        ordered.Add(nextEntity)


    '        currentEnd =
    '            GetImportedEntityEndPoint(
    '                nextEntity)

    '    End While


    '    Return ordered

    'End Function


    '-----------------------------------------
    ' Distance between two world points
    '-----------------------------------------

    Private Function DistanceBetweenPoints(
        p1 As PointF,
        p2 As PointF) As Double

        Dim dx As Double =
            p2.X - p1.X

        Dim dy As Double =
            p2.Y - p1.Y

        Return Math.Sqrt(
            dx * dx +
            dy * dy)

    End Function


    '-----------------------------------------
    ' Create a reversed copy of an imported
    ' entity for profile path ordering.
    '-----------------------------------------

    Private Function ReverseImportedEntity(
        source As ImportedEntity) As ImportedEntity

        If source Is Nothing Then
            Return Nothing
        End If


        Dim reversed As New ImportedEntity()


        ' Copy common properties.

        reversed.CAMLayer =
            source.CAMLayer

        reversed.ColorMode =
            source.ColorMode

        reversed.ExplicitColor =
            source.ExplicitColor

        reversed.DisplayColor =
            source.DisplayColor

        reversed.DirectiveID =
            source.DirectiveID

        reversed.GeometryType =
            source.GeometryType

        reversed.Radius =
            source.Radius

        reversed.StartAngle =
            source.StartAngle

        reversed.EndAngle =
            source.EndAngle

        reversed.CadEntity =
            source.CadEntity

        reversed.WindingDirection =
            source.WindingDirection


        Select Case source.GeometryType

            Case DxfGeometryHelpers.GeometryTypeEnum.Line

                If source.Line Is Nothing Then
                    Return reversed
                End If

                reversed.Line =
                    New DxfLine(
                        source.Line.P2,
                        source.Line.P1)


            Case DxfGeometryHelpers.GeometryTypeEnum.Arc

                If source.CadEntity Is Nothing Then
                    Return reversed
                End If


                Dim sourceArc As CadEntity.CadArc =
                    TryCast(
                        source.CadEntity,
                        CadEntity.CadArc)

                If sourceArc Is Nothing Then
                    Return reversed
                End If


                ' Reverse the arc direction.

                reversed.StartAngle =
                    sourceArc.EndAngle

                reversed.EndAngle =
                    sourceArc.StartAngle

                reversed.WindingDirection =
                    If(
                        sourceArc.IsClockwise,
                        "CCW",
                        "CW")


                reversed.Arc =
                    New DxfArc(
                        New DxfPoint(
                            sourceArc.Center.X,
                            sourceArc.Center.Y,
                            0),
                        sourceArc.Radius,
                        reversed.StartAngle,
                        reversed.EndAngle)

        End Select


        Return reversed

    End Function


    '-----------------------------------------
    ' Convert an ordered imported profile into
    ' the nominal Path2D representation.
    ''-----------------------------------------

    'Public Function BuildProfilePath(
    '    orderedEntities As List(Of ImportedEntity)) _
    '    As IPath2D

    '    Dim path As New Path2D()


    '    If orderedEntities Is Nothing OrElse
    '       orderedEntities.Count = 0 Then

    '        Return path

    '    End If


    '    For Each entity As ImportedEntity _
    '        In orderedEntities

    '        If entity Is Nothing Then
    '            Continue For
    '        End If


    '        Select Case entity.GeometryType

    '            Case DxfGeometryHelpers.GeometryTypeEnum.Line

    '                If entity.Line Is Nothing Then
    '                    Continue For
    '                End If


    '                Dim startPoint As New PointF(
    '                    CSng(entity.Line.P1.X),
    '                    CSng(entity.Line.P1.Y))

    '                Dim endPoint As New PointF(
    '                    CSng(entity.Line.P2.X),
    '                    CSng(entity.Line.P2.Y))


    '                path.Add(
    '                    New LineSegment2D(
    '                        startPoint,
    '                        endPoint))


    '            Case DxfGeometryHelpers.GeometryTypeEnum.Arc

    '                If entity.Arc Is Nothing Then
    '                    Continue For
    '                End If


    '                Dim center As New PointF(
    '                    CSng(entity.Arc.Center.X),
    '                    CSng(entity.Arc.Center.Y))


    '                Dim startAngle As Double =
    '                    DegreesToRadians(
    '                        entity.Arc.StartAngle)

    '                Dim endAngle As Double =
    '                    DegreesToRadians(
    '                        entity.Arc.EndAngle)


    '                path.Add(
    '                    New ArcSegment2D(
    '                        center,
    '                        entity.Arc.Radius,
    '                        startAngle,
    '                        endAngle,
    '                        GetArcClockwise(entity)))

    '        End Select

    '    Next


    '    Return path

    'End Function


    Private Function GetImportedArcClockwise(
        entity As ImportedEntity) As Boolean

        If entity Is Nothing Then
            Return False
        End If


        If String.Equals(
            entity.WindingDirection,
            "CW",
            StringComparison.OrdinalIgnoreCase) Then

            Return True

        End If


        If String.Equals(
            entity.WindingDirection,
            "CCW",
            StringComparison.OrdinalIgnoreCase) Then

            Return False

        End If


        If entity.CadEntity Is Nothing Then
            Return False
        End If


        Dim arc As CadEntity.CadArc =
            TryCast(
                entity.CadEntity,
                CadEntity.CadArc)

        If arc Is Nothing Then
            Return False
        End If


        Return arc.IsClockwise

    End Function


    Private Function GetArcClockwise(
        entity As ImportedEntity) As Boolean

        If entity Is Nothing OrElse
           entity.CadEntity Is Nothing Then

            Return False

        End If


        Dim arc As CadEntity.CadArc =
            TryCast(
                entity.CadEntity,
                CadEntity.CadArc)

        If arc Is Nothing Then
            Return False
        End If


        Return arc.IsClockwise

    End Function
    Private Function InitializeProductionJob(
    ByRef productionSheet As JobSheet,
    ByRef machineDef As MachineDefinition,
    ByRef candidateJob As Job,
    ByRef candidateContext As JobContext,
    ByRef candidateTransform As ViewTransform,
    candidateMachineID As Integer,
    candidateToolSetupID As Integer,
    candidateLayerSetupID As Integer,
    candidateMaterialID As Integer,
    candidateMaterialTypeID As Integer,
    candidateCustomerName As String,
    candidateOrderPO As String,
    candidateDueDate As Object) As Boolean

        '============================================================
        ' Material Dimensions
        '============================================================
        Dim candidateWidth As Double = GetMaterialWidth(
                MaterialSheets,
                candidateMaterialID)

        Dim candidateLength As Double = GetMaterialLength(
                MaterialSheets,
                candidateMaterialID)

        If candidateLength <= 0 OrElse candidateWidth <= 0 Then

            MessageBox.Show("Invalid material dimensions.",
                        "Material",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning)

            Return False

        End If

        '============================================================
        ' Load Machine Definition
        '============================================================
        machineDef = MachineLoader.LoadMachineDefinition(
    candidateMachineID)

        If machineDef Is Nothing Then

            MessageBox.Show(
            "Unable to load the selected machine definition.",
            "Machine Definition",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return False

        End If

        '============================================================
        ' Calculate Initial View
        '============================================================
        Dim margin As Integer = 20

        Dim scaleX As Double =
        (panelWidth - 2 * margin) / candidateLength

        Dim scaleY As Double =
        (panelHeight - 2 * margin) / candidateWidth

        Dim scale As Double =
        Math.Min(scaleX, scaleY)

        Dim offsetX As Double =
        (panelWidth - candidateLength * scale) / 2

        Dim offsetY As Double =
        panelHeight - (candidateWidth * scale) - margin
        candidateTransform = New ViewTransform With {
    .Scale = scale,
    .OffsetX = offsetX,
    .OffsetY = offsetY
}


        '============================================================
        ' Create Production Job
        '============================================================
        candidateJob = New Job With {
       .MachineID = candidateMachineID,
      .ToolSetupID = candidateToolSetupID,
        .LayerSetupID = candidateLayerSetupID,
     .MaterialTypeID = candidateMaterialTypeID
    }
        '============================================================
        ' Transfer Candidate Job Information
        '============================================================
        candidateJob.UDPs("Customer") = candidateCustomerName
        candidateJob.UDPs("PONumber") = candidateOrderPO

        If candidateDueDate Is Nothing OrElse
   candidateDueDate Is DBNull.Value Then

            candidateJob.UDPs("DueDate") = Nothing

        Else

            candidateJob.UDPs("DueDate") =
        Convert.ToDateTime(candidateDueDate)

        End If

        '============================================================
        ' Create Production Sheet
        '============================================================
        productionSheet = New JobSheet With {
    .MaterialSheetID = candidateMaterialID,
    .Length = candidateLength,
    .Width = candidateWidth
}
        candidateJob.JobSheets.Add(productionSheet)

        '============================================================
        ' Create Candidate Job Context
        '============================================================
        candidateContext = New JobContext()

        candidateContext.MachineDefinition = machineDef
        candidateContext.ToolSetupID = candidateToolSetupID
        candidateContext.MaterialID = candidateMaterialID
        candidateContext.LayerSetupID = candidateLayerSetupID

        '============================================================
        ' Set Selected Machine Configuration
        '============================================================
        machineDef.SelectedToolSetupID = candidateToolSetupID
        machineDef.SelectedLayerSetupID = candidateLayerSetupID
        machineDef.SelectedMaterialID = candidateMaterialID

        '============================================================
        ' Initialize WorkZones
        '============================================================
        If candidateContext.WorkZones.Count = 0 Then

            candidateContext.WorkZones =
                WorkZoneFactory.CreateInitialZones(
                    machineDef,
                    candidateLength,
                    candidateWidth)

        End If

        productionSheet.WorkZones = candidateContext.WorkZones

        productionSheet.ManufacturingModel.WorkZones =
            productionSheet.WorkZones





        Return True

    End Function

    Public Function CreateNewProductionJob() As Boolean

        Dim productionSheet As JobSheet = Nothing
        Dim machineDef As MachineDefinition = Nothing


        Dim candidateJob As Job = Nothing
        Dim candidateContext As JobContext = Nothing
        Dim candidateTransform As ViewTransform
        If Not InitializeProductionJob(
                productionSheet,
                machineDef,
                candidateJob,
                candidateContext,
                candidateTransform,
                SelectedMachineID,
                SelectedToolSetupID,
                SelectedLayerSetupID,
                _SelectedMaterialID,
                _selectedMaterial.TypeID,
                PendingCustomerName,
                PendingOrderPO,
                PendingDueDate) Then

            Return False

        End If
        '============================================================
        ' Create Empty Part
        '============================================================
        Dim newPart As New Part With {
            .ID = 0,
            .Description = "Untitled"
        }


        '============================================================
        ' Initialize Project Layers from selected Layer Setup
        '============================================================
        Dim layerNames As New HashSet(Of String)(
    StringComparer.OrdinalIgnoreCase)

        '============================================================
        ' Create Standard Project Layers
        '============================================================
        newPart.Layers.Add(New Layer With {.ID = 1, .Name = "Layer_1", .Color = System.Drawing.Color.Orange, .Visible = True})

        newPart.Layers.Add(New Layer With {.ID = 2, .Name = "Part_Outline", .Color = System.Drawing.Color.Yellow, .Visible = True})

        layerNames.Add("Layer_1")
        layerNames.Add("Part_Outline")

        For Each directive In _selectedLayerSetup.Layers

            If String.IsNullOrWhiteSpace(directive.CAMLayer) Then
                Continue For
            End If

            If Not layerNames.Add(directive.CAMLayer) Then
                Continue For
            End If

            Dim newLayer As New Layer With {
        .ID = newPart.Layers.Count + 1,
        .Name = directive.CAMLayer,
        .Color = directive.DisplayColor,
        .Visible = True
    }

            newPart.Layers.Add(newLayer)

        Next


        productionSheet.Parts.Add(newPart)

        ActivateProductionJob(
            candidateJob,
            candidateContext,
            productionSheet,
            candidateTransform)

        Return True

    End Function


    Private Sub ActivateProductionJob(
    candidateJob As Job,
    candidateContext As JobContext,
    candidateSheet As JobSheet,
    candidateTransform As ViewTransform)

        CurrentProductionJob = candidateJob
        CurrentJob = candidateContext
        matWidth = candidateSheet.Width
        matLength = candidateSheet.Length
        myTransform = candidateTransform

    End Sub

    Private Function ResolveDesignatedStationMember(
    selectedStation As String,
    toolSetupID As Integer) As ToolSetupMember

        selectedStation = If(selectedStation, String.Empty).Trim()

        If String.IsNullOrWhiteSpace(selectedStation) Then
            Return Nothing
        End If

        If String.Equals(
            selectedStation,
            "None",
            StringComparison.OrdinalIgnoreCase) Then

            Return Nothing

        End If

        If String.Equals(
            selectedStation,
            "**Auto**",
            StringComparison.OrdinalIgnoreCase) Then

            Return Nothing

        End If

        Dim ncCodeNumber As Integer

        If Not Integer.TryParse(
            selectedStation, ncCodeNumber) Then

            Return Nothing

        End If

        Dim resolvedMember As ToolSetupMember = Nothing

        For Each member As ToolSetupMember In AppData.ToolSetupMembers

            If member.ToolSetupID <> toolSetupID Then
                Continue For
            End If

            Dim station = AppData.StationList.FirstOrDefault(
                Function(s) s.ID = member.StationID)

            If station Is Nothing Then Continue For

            If station.NCCodeNumber <> ncCodeNumber Then
                Continue For
            End If

            If resolvedMember IsNot Nothing Then

                Debug.WriteLine(
                    "Ambiguous designated station: " &
                    selectedStation)

                Return Nothing

            End If

            resolvedMember = member

        Next

        Return resolvedMember

    End Function

End Module

