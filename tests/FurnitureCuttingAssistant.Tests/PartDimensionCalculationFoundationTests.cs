using FurnitureCuttingAssistant.Core.Application.Calculations;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Core.Domain.Geometry;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using FurnitureCuttingAssistant.Services;
using Microsoft.Extensions.Logging.Abstractions;
using FurnitureCuttingAssistant.Features.Parts;

namespace FurnitureCuttingAssistant.Tests;

public sealed class PartDimensionCalculationFoundationTests
{
    private readonly PartDimensionCalculationService service = new();

    [Theory]
    [InlineData("600", "500")]
    [InlineData("601.5", "499.8")]
    public void Direct_preserves_entered_decimals_exactly(string lengthText,string widthText)
    {
        var length=decimal.Parse(lengthText,System.Globalization.CultureInfo.InvariantCulture);
        var width=decimal.Parse(widthText,System.Globalization.CultureInfo.InvariantCulture);
        var result=service.Calculate(new(new(length,width)));

        Assert.Equal(length,result.EnteredDimension.Length);
        Assert.Equal(width,result.EnteredDimension.Width);
        Assert.Equal(length,result.CalculatedLength);
        Assert.Equal(width,result.CalculatedWidth);
        Assert.Equal(PartDimensionCalculationMode.Direct,result.Mode);
        Assert.False(result.AdjustmentApplied);
        Assert.Empty(result.Adjustments);
    }

    [Fact]
    public void Direct_ignores_one_structured_edge_thickness()
    {
        var result=service.Calculate(Request((EdgeSide.Top,2m)));
        Assert.Equal((600m,500m),(result.CalculatedLength,result.CalculatedWidth));
        Assert.False(result.AdjustmentApplied);Assert.Empty(result.Adjustments);
    }

    [Fact]
    public void Direct_ignores_all_structured_edge_thicknesses()
    {
        var result=service.Calculate(Request(
            (EdgeSide.Top,2m),(EdgeSide.Bottom,.8m),(EdgeSide.Left,.8m),(EdgeSide.Right,2m)));
        Assert.Equal((600m,500m),(result.CalculatedLength,result.CalculatedWidth));
        Assert.False(result.AdjustmentApplied);Assert.Empty(result.Adjustments);
    }

    [Fact]
    public void Reserved_finished_to_cut_mode_fails_in_a_controlled_way()
    {
        var error=Assert.Throws<UnsupportedPartDimensionCalculationModeException>(()=>
            service.Calculate(new(new(600,500),PartDimensionCalculationMode.FinishedToCut)));
        Assert.Equal(PartDimensionCalculationMode.FinishedToCut,error.Mode);
    }

    [Theory]
    [InlineData(EdgeSide.Top,PartDimensionAxis.Length)]
    [InlineData(EdgeSide.Bottom,PartDimensionAxis.Length)]
    [InlineData(EdgeSide.Left,PartDimensionAxis.Width)]
    [InlineData(EdgeSide.Right,PartDimensionAxis.Width)]
    public void Canonical_side_axis_mapping_is_protected(EdgeSide side,PartDimensionAxis expected)
        =>Assert.Equal(expected,PartEdgeGeometry.AxisFor(side));

    [Theory]
    [InlineData(EdgeSide.Top,600)]
    [InlineData(EdgeSide.Bottom,600)]
    [InlineData(EdgeSide.Left,500)]
    [InlineData(EdgeSide.Right,500)]
    public void Canonical_side_length_mapping_is_protected(EdgeSide side,decimal expected)
        =>Assert.Equal(expected,PartEdgeGeometry.SideLength(600,500,side));

    [Fact]
    public void Editor_session_uses_service_refreshes_for_edge_changes_and_resets_for_fast_entry()
    {
        var spy=new CalculationSpy();var session=new PartEditorCalculationSession(spy);
        var first=session.Calculate(Request());
        Assert.Empty(spy.LastRequest!.Edges!);
        var changed=session.Calculate(Request((EdgeSide.Top,2m)));
        Assert.Equal(2,spy.Calls);
        Assert.Equal((600m,500m),(first.CalculatedLength,first.CalculatedWidth));
        Assert.Equal((600m,500m),(changed.CalculatedLength,changed.CalculatedWidth));
        Assert.Single(spy.LastRequest.Edges!);
        Assert.NotNull(session.Preview);session.Reset();Assert.Null(session.Preview);
    }

    [Fact]
    public async Task Real_sqlite_graph_preserves_direct_dimensions_and_existing_outputs_after_reopen()
    {
        var path=Path.Combine(Path.GetTempPath(),$"fca-calc-v1-{Guid.NewGuid():N}.db3");
        DatabaseService? database=null;
        try
        {
            database=CreateDatabase(path);await database.InitializeAsync();
            var projects=new ProjectRepository(database);var materials=new MaterialRepository(database);
            var elements=new FurnitureElementRepository(database);var bands=new EdgeBandRepository(database);var parts=new PartRepository(database);
            var project=new Project{Name="Direct projekat"};await projects.AddAsync(project);
            var material=new Material{Name="Bela",Thickness=18};await materials.AddAsync(material);
            await materials.AddToProjectAsync(new ProjectMaterial{ProjectId=project.Id,MaterialId=material.Id});
            var element=new FurnitureElement{ProjectId=project.Id,Name="Element",Width=600,Height=700,Depth=500};await elements.AddAsync(element);
            var thin=new EdgeBand{Name="Tanak",Thickness=.8m};var thick=new EdgeBand{Name="Debeo",Thickness=2m};await bands.AddAsync(thin);await bands.AddAsync(thick);
            var edgeInputs=new Dictionary<EdgeSide,EdgeDimensionInput>
            {
                [EdgeSide.Top]=new(thick.Id,thick.Thickness),[EdgeSide.Bottom]=new(thin.Id,thin.Thickness),
                [EdgeSide.Left]=new(thin.Id,thin.Thickness),[EdgeSide.Right]=new(thick.Id,thick.Thickness)
            };
            var calculated=service.Calculate(new(new(600,500),PartDimensionCalculationMode.Direct,1,material.Id,material.Thickness,edgeInputs));
            Assert.Equal((600m,500m),(calculated.CalculatedLength,calculated.CalculatedWidth));
            var part=new Part{FurnitureElementId=element.Id,Name="Ploča",Quantity=1,Length=calculated.CalculatedLength,Width=calculated.CalculatedWidth,MaterialId=material.Id};
            part.EdgeBandAssignments=edgeInputs.Select(x=>new EdgeBandAssignment{PartId=part.Id,Side=x.Key,EdgeBandId=x.Value.EdgeBandId!.Value}).ToList();
            await parts.AddAsync(part);await (await database.GetConnectionAsync()).CloseAsync();

            database=CreateDatabase(path);await database.InitializeAsync();
            var reopened=Assert.Single(await new PartRepository(database).GetByElementIdAsync(element.Id));
            Assert.Equal((600m,500m),(reopened.Length,reopened.Width));Assert.Equal(4,reopened.EdgeBandAssignments.Count);
            var final=(await new FinalPartsListService(new FinalPartsListRepository(database)).ComposeAsync(project.Id))!;
            var finalPart=Assert.Single(Assert.Single(final.MaterialGroups).Parts);
            Assert.Equal((600m,500m),(finalPart.Length,finalPart.Width));
            var summary=(await new ProjectProductionSummaryService(new FinalPartsListRepository(database)).GetAsync(project.Id))!;
            Assert.Equal(.3m,Assert.Single(summary.Materials).TotalRawAreaSquareMetres);
            Assert.Equal(2.2m,summary.EdgeBands.Sum(x=>x.TotalLengthMetres));
            Assert.Equal("600",PdfExportService.FormatDimension(finalPart.Length,Core.Application.Models.PdfMeasurementUnit.Millimetres));
            Assert.Equal("500",PdfExportService.FormatDimension(finalPart.Width,Core.Application.Models.PdfMeasurementUnit.Millimetres));
        }
        finally
        {
            if(database is not null)await (await database.GetConnectionAsync()).CloseAsync();
            foreach(var file in new[]{path,path+"-wal",path+"-shm"})if(File.Exists(file))File.Delete(file);
        }
    }

    private static PartDimensionCalculationRequest Request(params (EdgeSide Side,decimal Thickness)[] edges)=>new(
        new(600,500),PartDimensionCalculationMode.Direct,2,Guid.NewGuid(),18m,
        edges.ToDictionary(x=>x.Side,x=>new EdgeDimensionInput(Guid.NewGuid(),x.Thickness)));

    private static DatabaseService CreateDatabase(string path)=>new(path,
        new MigrationRunner([new Migration001InitialSchema(),new Migration002OptionalElementDepth(),new Migration003ProjectArchive()]),
        NullLogger<DatabaseService>.Instance);

    private sealed class CalculationSpy : IPartDimensionCalculationService
    {
        private readonly PartDimensionCalculationService inner=new();
        public int Calls { get; private set; }
        public PartDimensionCalculationRequest? LastRequest { get; private set; }
        public PartDimensionCalculationResult Calculate(PartDimensionCalculationRequest request)
        { Calls++;LastRequest=request;return inner.Calculate(request); }
    }
}
