using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DCFormaCalc.Mobile.Models;
using DCFormaCalc.Mobile.Services.Api;
using System.Collections.ObjectModel;
using System.IO;

namespace DCFormaCalc.Mobile.ViewModels;

[QueryProperty(nameof(KitchenId), "kitchenId")]
public sealed partial class CutListViewModel(IApiClient apiClient) : ObservableObject
{
    [ObservableProperty] private string _kitchenId = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private CutListDto? _cutList;
    [ObservableProperty] private int _selectedFormat = 1; // 1=CSV, 2=JSON, 3=DXF, 4=PDF
    [ObservableProperty] private int _optimizationLevel = 1; // 1=Standard
    [ObservableProperty] private ExportFormatOption? _selectedFormatOption;
    [ObservableProperty] private OptimizationOption? _selectedOptimizationOption;

    partial void OnSelectedFormatOptionChanged(ExportFormatOption? value)
    {
        if (value is not null)
        {
            SelectedFormat = value.Value;
        }
    }

    partial void OnSelectedOptimizationOptionChanged(OptimizationOption? value)
    {
        if (value is not null)
        {
            OptimizationLevel = value.Value;
        }
    }

    public ObservableCollection<ExportFormatOption> ExportFormats { get; } = new()
    {
        new ExportFormatOption(1, "CSV", "Comma-separated values for spreadsheets"),
        new ExportFormatOption(2, "JSON", "Structured data for integration"),
        new ExportFormatOption(3, "DXF", "CAD-compatible 2D outlines"),
        new ExportFormatOption(4, "PDF/HTML", "Printable report (save as PDF)")
    };

    public ObservableCollection<OptimizationOption> OptimizationLevels { get; } = new()
    {
        new OptimizationOption(0, "None", "No optimization, parts as-generated"),
        new OptimizationOption(1, "Standard", "Sort by area for better nesting"),
        new OptimizationOption(2, "Aggressive", "Attempt rotation for space savings")
    };

    public void InitializeSelections()
    {
        SelectedFormatOption ??= ExportFormats.FirstOrDefault(f => f.Value == SelectedFormat);
        SelectedOptimizationOption ??= OptimizationLevels.FirstOrDefault(o => o.Value == OptimizationLevel);
    }

    async partial void OnKitchenIdChanged(string value)
    {
        if (Guid.TryParse(value, out Guid id))
        {
            await GenerateCutListAsync(id);
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (Guid.TryParse(KitchenId, out Guid id))
        {
            await GenerateCutListAsync(id);
        }
    }

    private async Task GenerateCutListAsync(Guid id)
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;
            StatusMessage = "Generating cut list...";

            var request = new GenerateCutListRequest(Guid.Empty, OptimizationLevel);
            ApiResult<CutListDto> result = await apiClient.GenerateCutListAsync(id, request);
            
            if (!result.Succeeded || result.Data is null)
            {
                StatusMessage = result.Error ?? "Could not generate cut list.";
                return;
            }

            CutList = result.Data;
            StatusMessage = $"Cut list generated: {CutList.Summary.TotalParts} parts, ~{CutList.Summary.TotalSheetsEstimated} sheets";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        if (CutList is null) return;

        try
        {
            IsBusy = true;
            StatusMessage = "Exporting...";

            var format = ExportFormats.FirstOrDefault(f => f.Value == SelectedFormat) ?? ExportFormats[0];
            var optimization = OptimizationLevels.FirstOrDefault(o => o.Value == OptimizationLevel) ?? OptimizationLevels[1];
            
            var request = new ExportCutListRequest(
                CutList.KitchenId,
                SelectedFormat,
                new GenerateCutListRequest(Guid.Empty, OptimizationLevel));

            var result = await apiClient.ExportCutListAsync(CutList.KitchenId, request);
            
            if (!result.Succeeded || result.Data is null)
            {
                StatusMessage = result.Error ?? "Export failed.";
                return;
            }

            var export = result.Data;
            
            // Save to file
            var savedPath = await SaveExportAsync(export);
            StatusMessage = $"Exported to {savedPath}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Export error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task<string> SaveExportAsync(ExportResultDto export)
    {
        // Save to app data directory (works on all platforms)
        var dir = FileSystem.AppDataDirectory;
        var path = Path.Combine(dir, export.FileName);
        await File.WriteAllTextAsync(path, export.Content);
        return path;
    }

    [RelayCommand]
    private Task GoBackAsync() => Shell.Current.GoToAsync("..");
}

public sealed record ExportFormatOption(int Value, string Name, string Description);
public sealed record OptimizationOption(int Value, string Name, string Description);