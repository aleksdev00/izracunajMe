using System.Windows.Input;
namespace FurnitureCuttingAssistant.Features.Shared.Components;
public partial class ProjectCardView : ContentView
{
 public static readonly BindableProperty ProjectNameProperty=BindableProperty.Create(nameof(ProjectName),typeof(string),typeof(ProjectCardView),string.Empty);
 public static readonly BindableProperty ElementCountTextProperty=BindableProperty.Create(nameof(ElementCountText),typeof(string),typeof(ProjectCardView),string.Empty);
 public static readonly BindableProperty LastModifiedTextProperty=BindableProperty.Create(nameof(LastModifiedText),typeof(string),typeof(ProjectCardView),string.Empty);
 public static readonly BindableProperty TapCommandProperty=BindableProperty.Create(nameof(TapCommand),typeof(ICommand),typeof(ProjectCardView));
 public static readonly BindableProperty OverflowCommandProperty=BindableProperty.Create(nameof(OverflowCommand),typeof(ICommand),typeof(ProjectCardView));
 public static readonly BindableProperty CommandParameterProperty=BindableProperty.Create(nameof(CommandParameter),typeof(object),typeof(ProjectCardView));
 public ProjectCardView()=>InitializeComponent();
 public string ProjectName{get=>(string)GetValue(ProjectNameProperty);set=>SetValue(ProjectNameProperty,value);} public string ElementCountText{get=>(string)GetValue(ElementCountTextProperty);set=>SetValue(ElementCountTextProperty,value);} public string LastModifiedText{get=>(string)GetValue(LastModifiedTextProperty);set=>SetValue(LastModifiedTextProperty,value);}
 public ICommand? TapCommand{get=>(ICommand?)GetValue(TapCommandProperty);set=>SetValue(TapCommandProperty,value);} public ICommand? OverflowCommand{get=>(ICommand?)GetValue(OverflowCommandProperty);set=>SetValue(OverflowCommandProperty,value);} public object? CommandParameter{get=>GetValue(CommandParameterProperty);set=>SetValue(CommandParameterProperty,value);}
}
