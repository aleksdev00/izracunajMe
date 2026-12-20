using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DCFormaCalc.Application.Preferences;
using DCFormaCalc.Domain.Entities;
using DCFormaCalc.Mobile.Models;
using DCFormaCalc.Mobile.Services.Api;
using System.Collections.ObjectModel;

namespace DCFormaCalc.Mobile.ViewModels;

public sealed partial class OnboardingViewModel(IApiClient apiClient) : ObservableObject
{
    [ObservableProperty] private int _currentStep = 0;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _canGoBack;
    [ObservableProperty] private bool _canGoNext = true;
    [ObservableProperty] private bool _isLastStep;

    public ObservableCollection<OnboardingStep> Steps { get; } = new()
    {
        new OnboardingStep(0, "Units & Standards", "Primary unit, precision, standards", "📏"),
        new OnboardingStep(1, "Construction", "Joinery, hole pattern, clearances", "🔧"),
        new OnboardingStep(2, "Materials", "Board, edge banding, grain direction", "📦"),
        new OnboardingStep(3, "Cabinet Types", "Enabled types, standard sizes, limits", "🗂️"),
        new OnboardingStep(4, "Hardware", "Hinges, slides, handles, shelf pins", "🔩"),
        new OnboardingStep(5, "Naming & Export", "Prefixes, code formats, export columns", "📤")
    };

    // Picker option lists bound from OnboardingPage.xaml
    public IReadOnlyList<string> UnitOptions { get; } = ["mm", "cm", "in"];
    public IReadOnlyList<string> AngleUnitOptions { get; } = ["deg", "rad"];
    public IReadOnlyList<string> ConstructionStandardOptions { get; } = ["eu", "us", "custom"];
    public IReadOnlyList<string> JoineryOptions { get; } = ["dowel_cam", "confirmat", "pocket_hole", "biscuit", "dado"];
    public IReadOnlyList<string> SecondaryJoineryOptions { get; } = ["none", "dowel", "screw", "glue_only"];
    public IReadOnlyList<string> GlueTypeOptions { get; } = ["pva", "pu", "epoxy", "none"];
    public IReadOnlyList<string> GrainDirectionOptions { get; } = ["height", "width", "none"];
    public IReadOnlyList<string> HingeTypeOptions { get; } = ["concealed_110", "concealed_170", "soft_close_110", "overlay"];
    public IReadOnlyList<string> DrawerSlideOptions { get; } = ["undermount", "side_mount", "soft_close_undermount", "ball_bearing"];
    public IReadOnlyList<string> HandleStyleOptions { get; } = ["bar", "knob", "integrated", "push_to_open"];
    public IReadOnlyList<string> ShelfPinOptions { get; } = ["metal", "plastic", "spoon", "locking"];

    // Step 0: Units & Standards
    [ObservableProperty] private string _primaryUnit = "mm";
    [ObservableProperty] private int _decimalPrecision = 1;
    [ObservableProperty] private string _angleUnit = "deg";
    [ObservableProperty] private string _constructionStandard = "eu";
    [ObservableProperty] private int _holeSystem = 32;

    // Step 1: Construction
    [ObservableProperty] private string _primaryJoinery = "dowel_cam";
    [ObservableProperty] private string _secondaryJoinery = "none";
    [ObservableProperty] private string _glueType = "pva";
    [ObservableProperty] private int _doorGap = 2;
    [ObservableProperty] private int _drawerGap = 2;
    [ObservableProperty] private int _hingeClearance = 3;
    [ObservableProperty] private int _fillerWidth = 50;
    [ObservableProperty] private int _toeKickHeight = 100;
    [ObservableProperty] private int _toeKickDepth = 50;

    // Step 2: Materials
    [ObservableProperty] private int _defaultBoardThickness = 18;
    [ObservableProperty] private int _edgeBandThickness = 1;
    [ObservableProperty] private string _grainDirection = "height";

    // Step 3: Cabinet Types
    [ObservableProperty] private bool _enableBaseCabinets = true;
    [ObservableProperty] private bool _enableWallCabinets = true;
    [ObservableProperty] private bool _enableTallCabinets = true;
    [ObservableProperty] private bool _enableCornerCabinets = true;
    [ObservableProperty] private string _standardWidths = "150,200,300,400,450,500,600,800,900,1000,1200";
    [ObservableProperty] private int _maxCabinetWidth = 1200;
    [ObservableProperty] private int _maxCabinetHeight = 2400;
    [ObservableProperty] private int _maxCabinetDepth = 600;

    // Step 4: Hardware
    [ObservableProperty] private string _hingeType = "concealed_110";
    [ObservableProperty] private string _drawerSlideType = "undermount";
    [ObservableProperty] private string _handleStyle = "bar";
    [ObservableProperty] private string _shelfPinType = "metal";

    // Step 5: Naming & Export
    [ObservableProperty] private string _projectPrefix = "PRJ";
    [ObservableProperty] private string _cabinetCodeFormat = "{type}{width}x{height}";
    [ObservableProperty] private string _componentCodeFormat = "{cabinet}-{componentType}{index:D2}";
    [ObservableProperty] private string _csvColumns = "PartId,Name,Type,Width,Height,Depth,Quantity,Material,MaterialCode,GrainDirection,EdgeTop,EdgeBottom,EdgeLeft,EdgeRight,BoardSpec,Notes";
    [ObservableProperty] private string _dxfLayers = "OUTLINE=1,DIMENSIONS=2,TEXT=3,HATCH=4,CENTERLINE=5,DOOR_SWING=6,DRAWER_FRONT=7";
    [ObservableProperty] private string _jsonSchemaVersion = "1.0";

    partial void OnCurrentStepChanged(int value)
    {
        CanGoBack = value > 0;
        IsLastStep = value == Steps.Count - 1;
        CanGoNext = !IsLastStep || ValidateCurrentStep();
        OnPropertyChanged(nameof(CurrentStepTitle));
        OnPropertyChanged(nameof(CurrentStepDescription));
        OnPropertyChanged(nameof(CurrentStepIcon));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(ProgressFraction));
    }

    public string CurrentStepTitle => Steps[CurrentStep].Title;
    public string CurrentStepDescription => Steps[CurrentStep].Description;
    public string CurrentStepIcon => Steps[CurrentStep].Icon;
    public string ProgressText => $"Step {CurrentStep + 1} of {Steps.Count}";
    public double ProgressFraction => (double)(CurrentStep + 1) / Steps.Count;

    [RelayCommand]
    private void GoBack()
    {
        if (CurrentStep > 0)
        {
            CurrentStep--;
        }
    }

    [RelayCommand]
    private async Task SkipAsync()
    {
        await Shell.Current.GoToAsync("//ProjectsPage");
    }

    [RelayCommand]
    private async Task GoNextAsync()
    {
        if (ValidateCurrentStep())
        {
            if (CurrentStep < Steps.Count - 1)
            {
                CurrentStep++;
            }
            else
            {
                // Last step - save and finish
                await SavePreferencesAsync();
            }
        }
    }

    private bool ValidateCurrentStep()
    {
        return CurrentStep switch
        {
            0 => !string.IsNullOrWhiteSpace(PrimaryUnit) && DecimalPrecision >= 0,
            1 => DoorGap >= 0 && DrawerGap >= 0,
            2 => DefaultBoardThickness > 0 && EdgeBandThickness >= 0,
            3 => MaxCabinetWidth > 0 && MaxCabinetHeight > 0 && MaxCabinetDepth > 0,
            4 => true,
            5 => !string.IsNullOrWhiteSpace(ProjectPrefix),
            _ => true
        };
    }

    [RelayCommand]
    private async Task SavePreferencesAsync()
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;
            StatusMessage = "Saving preferences...";

            var values = new Dictionary<string, object?>
            {
                // Units & Standards
                [PreferenceKeys.PrimaryUnit] = PrimaryUnit,
                [PreferenceKeys.DecimalPrecision] = DecimalPrecision,
                [PreferenceKeys.AngleUnit] = AngleUnit,
                [PreferenceKeys.ConstructionStandard] = ConstructionStandard,
                [PreferenceKeys.HoleSystem] = HoleSystem,

                // Construction
                [PreferenceKeys.PrimaryJoinery] = PrimaryJoinery,
                [PreferenceKeys.SecondaryJoinery] = SecondaryJoinery,
                [PreferenceKeys.GlueType] = GlueType,
                [PreferenceKeys.DoorGap] = DoorGap,
                [PreferenceKeys.DrawerGap] = DrawerGap,
                [PreferenceKeys.HingeClearance] = HingeClearance,
                [PreferenceKeys.FillerWidth] = FillerWidth,
                [PreferenceKeys.ToeKickHeight] = ToeKickHeight,
                [PreferenceKeys.ToeKickDepth] = ToeKickDepth,

                // Materials
                [PreferenceKeys.DefaultBoardThickness] = DefaultBoardThickness,
                [PreferenceKeys.EdgeBandThickness] = EdgeBandThickness,
                [PreferenceKeys.GrainDirection] = GrainDirection,

                // Cabinet Types
                [PreferenceKeys.EnableBaseCabinets] = EnableBaseCabinets,
                [PreferenceKeys.EnableWallCabinets] = EnableWallCabinets,
                [PreferenceKeys.EnableTallCabinets] = EnableTallCabinets,
                [PreferenceKeys.EnableCornerCabinets] = EnableCornerCabinets,
                [PreferenceKeys.StandardWidths] = StandardWidths.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(s => int.TryParse(s, out int val) ? val : 0)
                    .Where(val => val > 0)
                    .ToArray(),
                [PreferenceKeys.MaxCabinetWidth] = MaxCabinetWidth,
                [PreferenceKeys.MaxCabinetHeight] = MaxCabinetHeight,
                [PreferenceKeys.MaxCabinetDepth] = MaxCabinetDepth,

                // Hardware
                [PreferenceKeys.HingeType] = HingeType,
                [PreferenceKeys.DrawerSlideType] = DrawerSlideType,
                [PreferenceKeys.HandleStyle] = HandleStyle,
                [PreferenceKeys.ShelfPinType] = ShelfPinType,

                // Naming
                [PreferenceKeys.ProjectPrefix] = ProjectPrefix,
                [PreferenceKeys.CabinetCodeFormat] = CabinetCodeFormat,
                [PreferenceKeys.ComponentCodeFormat] = ComponentCodeFormat,

                // Export
                [PreferenceKeys.CsvColumns] = CsvColumns.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                [PreferenceKeys.DxfLayers] = ParseDxfLayers(DxfLayers),
                [PreferenceKeys.JsonSchemaVersion] = JsonSchemaVersion
            };

            var request = new DCFormaCalc.Application.Preferences.UpdatePreferencesRequest(values);
            var result = await apiClient.UpdatePreferencesAsync(request);

            if (!result.Succeeded)
            {
                StatusMessage = result.Error ?? "Failed to save preferences.";
                return;
            }

            StatusMessage = "Preferences saved! Welcome to DCFormaCalc.";
            await Task.Delay(1500);
            await Shell.Current.GoToAsync("//ProjectsPage");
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

    private static Dictionary<string, int> ParseDxfLayers(string input)
    {
        var dict = new Dictionary<string, int>();
        var parts = input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            var kv = part.Split('=', StringSplitOptions.RemoveEmptyEntries);
            if (kv.Length == 2 && int.TryParse(kv[1].Trim(), out int color))
            {
                dict[kv[0].Trim().ToUpperInvariant()] = color;
            }
        }
        return dict;
    }
}

public sealed record OnboardingStep(int Index, string Title, string Description, string Icon);