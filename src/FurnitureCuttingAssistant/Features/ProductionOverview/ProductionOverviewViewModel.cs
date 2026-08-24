using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Navigation;
using FurnitureCuttingAssistant.Services;

namespace FurnitureCuttingAssistant.Features.ProductionOverview;

public partial class ProductionOverviewViewModel(IProjectProductionOverviewService overviewService, IProjectPdfExportWorkflow pdfWorkflow, IAppNavigationService navigation) : ObservableObject
{
    private const int WarningDisplayLimit = 8;
    private Guid projectId;
    private long loadGeneration;
    private CancellationTokenSource? loadCancellation;
    [ObservableProperty] private string projectName = string.Empty;
    [ObservableProperty] private string? projectNote;
    [ObservableProperty] private bool hasNote;
    [ObservableProperty] private string statusText = "Aktivan";
    [ObservableProperty] private int elementCount;
    [ObservableProperty] private int partCount;
    [ObservableProperty] private int pieceCount;
    [ObservableProperty] private bool isLoading = true;
    [ObservableProperty] private bool isActionBusy;
    [ObservableProperty] private bool isNotFound;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private int warningCount;
    public ObservableCollection<OverviewMaterialModel> Materials { get; } = [];
    public ObservableCollection<OverviewEdgeBandModel> EdgeBands { get; } = [];
    public ObservableCollection<OverviewWarningModel> Warnings { get; } = [];
    public bool HasContent => !IsLoading && !IsNotFound && string.IsNullOrEmpty(ErrorMessage);
    public bool IsEmpty => HasContent && ElementCount == 0;
    public bool HasWarnings => WarningCount > 0;
    public bool IsReady => HasContent && !HasWarnings && PartCount > 0;
    public bool HasMaterials => Materials.Count > 0;
    public bool HasEdgeBands => EdgeBands.Count > 0;
    public string WarningHeading => $"Problemi za proveru: {WarningCount}";
    public string WarningLimitText => WarningCount > WarningDisplayLimit ? $"Prikazano prvih {WarningDisplayLimit}." : string.Empty;

    partial void OnIsLoadingChanged(bool value) => NotifyState();
    partial void OnIsNotFoundChanged(bool value) => NotifyState();
    partial void OnErrorMessageChanged(string? value) => NotifyState();
    partial void OnElementCountChanged(int value) => OnPropertyChanged(nameof(IsEmpty));
    partial void OnPartCountChanged(int value) => OnPropertyChanged(nameof(IsReady));
    partial void OnWarningCountChanged(int value) { OnPropertyChanged(nameof(HasWarnings)); OnPropertyChanged(nameof(IsReady)); OnPropertyChanged(nameof(WarningHeading)); OnPropertyChanged(nameof(WarningLimitText)); }

    public async Task InitializeAsync(string? id) { if (!Guid.TryParse(id, out projectId)) { await ShowNotFoundAsync(); return; } await LoadAsync(); }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (projectId == Guid.Empty) return;
        var generation = Interlocked.Increment(ref loadGeneration);
        var cancellation = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref loadCancellation, cancellation); previous?.Cancel(); previous?.Dispose();
        IsLoading = true; ErrorMessage = null;
        try
        {
            var value = await overviewService.ComposeAsync(projectId, cancellation.Token);
            if (generation != Volatile.Read(ref loadGeneration) || cancellation.IsCancellationRequested) return;
            if (value is null) { await ShowNotFoundAsync(); return; }
            Apply(value);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch when (generation == Volatile.Read(ref loadGeneration)) { ErrorMessage = "Radni pregled trenutno nije moguće učitati.\nPokušajte ponovo."; }
        finally { if (generation == Volatile.Read(ref loadGeneration)) IsLoading = false; }
    }

    private void Apply(ProjectProductionOverview value)
    {
        ProjectName = value.ProjectName; ProjectNote = value.ProjectNote; HasNote = !string.IsNullOrWhiteSpace(value.ProjectNote);
        StatusText = value.IsArchived ? "Arhiviran" : "Aktivan"; ElementCount = value.ElementCount; PartCount = value.DistinctPartCount;
        PieceCount = value.TotalPieceCount; IsNotFound = false;
        Materials.Clear(); foreach (var item in value.Materials) Materials.Add(OverviewMaterialModel.From(item));
        EdgeBands.Clear(); foreach (var item in value.EdgeBands) EdgeBands.Add(OverviewEdgeBandModel.From(item));
        Warnings.Clear(); foreach (var item in value.Warnings.Take(WarningDisplayLimit)) Warnings.Add(new(item.Message, item.Target, item.TargetId));
        WarningCount = value.Warnings.Count; OnPropertyChanged(nameof(HasMaterials)); OnPropertyChanged(nameof(HasEdgeBands));
    }

    [RelayCommand] private async Task OpenFinalPartsListAsync() { if (IsActionBusy) return; IsActionBusy = true; try { await navigation.GoToFinalPartsListAsync(projectId); } finally { IsActionBusy = false; } }
    [RelayCommand] private async Task ExportPdfAsync() { if (IsActionBusy) return; IsActionBusy = true; try { await pdfWorkflow.ExportAsync(projectId); await LoadAsync(); } finally { IsActionBusy = false; } }
    [RelayCommand] private Task AddElementAsync() => navigation.GoToNewElementAsync(projectId);
    [RelayCommand] private Task BackAsync() => navigation.GoBackAsync();
    [RelayCommand] private Task RetryAsync() => LoadAsync();
    [RelayCommand] private Task OpenWarningAsync(OverviewWarningModel warning) => warning.Target switch
    {
        ProductionOverviewWarningTarget.Element when warning.TargetId.HasValue => navigation.GoToElementDetailsAsync(warning.TargetId.Value),
        ProductionOverviewWarningTarget.Part when warning.TargetId.HasValue => navigation.GoToEditPartAsync(warning.TargetId.Value),
        _ => Task.CompletedTask
    };
    private async Task ShowNotFoundAsync() { IsNotFound = true; IsLoading = false; await navigation.ShowMessageAsync("Radni pregled", "Projekat više ne postoji."); await navigation.GoToProjectsAsync(); }
    private void NotifyState() { OnPropertyChanged(nameof(HasContent)); OnPropertyChanged(nameof(IsEmpty)); OnPropertyChanged(nameof(IsReady)); }
}
