using System.Windows.Input;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using Microsoft.Maui.Controls.Shapes;

namespace FurnitureCuttingAssistant.Features.Shared.Components;

public sealed class EdgeBandBoardView:Grid
{
    public static readonly BindableProperty LengthTextProperty=BindableProperty.Create(nameof(LengthText),typeof(string),typeof(EdgeBandBoardView),string.Empty,propertyChanged:Changed);
    public static readonly BindableProperty WidthTextProperty=BindableProperty.Create(nameof(WidthText),typeof(string),typeof(EdgeBandBoardView),string.Empty,propertyChanged:Changed);
    public static readonly BindableProperty DimensionTextProperty=BindableProperty.Create(nameof(DimensionText),typeof(string),typeof(EdgeBandBoardView),string.Empty,propertyChanged:Changed);
    public static readonly BindableProperty TopSelectedProperty=BindableProperty.Create(nameof(TopSelected),typeof(bool),typeof(EdgeBandBoardView),false,propertyChanged:Changed);
    public static readonly BindableProperty RightSelectedProperty=BindableProperty.Create(nameof(RightSelected),typeof(bool),typeof(EdgeBandBoardView),false,propertyChanged:Changed);
    public static readonly BindableProperty BottomSelectedProperty=BindableProperty.Create(nameof(BottomSelected),typeof(bool),typeof(EdgeBandBoardView),false,propertyChanged:Changed);
    public static readonly BindableProperty LeftSelectedProperty=BindableProperty.Create(nameof(LeftSelected),typeof(bool),typeof(EdgeBandBoardView),false,propertyChanged:Changed);
    public static readonly BindableProperty ActiveEdgeProperty=BindableProperty.Create(nameof(ActiveEdge),typeof(EdgeSide?),typeof(EdgeBandBoardView),null,propertyChanged:Changed);
    public static readonly BindableProperty EdgeTappedCommandProperty=BindableProperty.Create(nameof(EdgeTappedCommand),typeof(ICommand),typeof(EdgeBandBoardView));
    readonly Button top=new(),right=new(),bottom=new(),left=new();readonly Label dimensions=new();
    public string LengthText{get=>(string)GetValue(LengthTextProperty);set=>SetValue(LengthTextProperty,value);} public string WidthText{get=>(string)GetValue(WidthTextProperty);set=>SetValue(WidthTextProperty,value);} public string DimensionText{get=>(string)GetValue(DimensionTextProperty);set=>SetValue(DimensionTextProperty,value);}
    public bool TopSelected{get=>(bool)GetValue(TopSelectedProperty);set=>SetValue(TopSelectedProperty,value);}public bool RightSelected{get=>(bool)GetValue(RightSelectedProperty);set=>SetValue(RightSelectedProperty,value);}public bool BottomSelected{get=>(bool)GetValue(BottomSelectedProperty);set=>SetValue(BottomSelectedProperty,value);}public bool LeftSelected{get=>(bool)GetValue(LeftSelectedProperty);set=>SetValue(LeftSelectedProperty,value);}
    public EdgeSide? ActiveEdge{get=>(EdgeSide?)GetValue(ActiveEdgeProperty);set=>SetValue(ActiveEdgeProperty,value);}public ICommand? EdgeTappedCommand{get=>(ICommand?)GetValue(EdgeTappedCommandProperty);set=>SetValue(EdgeTappedCommandProperty,value);}
    public EdgeBandBoardView()
    {
        RowDefinitions=[new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)];ColumnDefinitions=[new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)];RowSpacing=6;ColumnSpacing=6;MinimumHeightRequest=250;
        Configure(top,"GORE",EdgeSide.Top,"Gornja ivica");Configure(right,"DESNO",EdgeSide.Right,"Desna ivica");Configure(bottom,"DOLE",EdgeSide.Bottom,"Donja ivica");Configure(left,"LEVO",EdgeSide.Left,"Leva ivica");
        Place(top,1,0);Place(left,0,1);Place(right,2,1);Place(bottom,1,2);
        var board=new Border{StrokeThickness=2,StrokeShape=new RoundRectangle{CornerRadius=4},Padding=12,MinimumHeightRequest=120,MinimumWidthRequest=190,HorizontalOptions=LayoutOptions.Fill,VerticalOptions=LayoutOptions.Fill,Content=dimensions};board.SetAppThemeColor(Border.StrokeProperty,Color.FromArgb("#687078"),Color.FromArgb("#AAB2B9"));board.SetAppThemeColor(BackgroundColorProperty,Color.FromArgb("#FFFFFF"),Color.FromArgb("#191D20"));dimensions.HorizontalTextAlignment=TextAlignment.Center;dimensions.VerticalTextAlignment=TextAlignment.Center;dimensions.FontSize=20;dimensions.FontAttributes=FontAttributes.Bold;Place(board,1,1);Refresh();
    }
    void Configure(Button button,string text,EdgeSide side,string semantic){button.Text=text;button.MinimumHeightRequest=52;button.MinimumWidthRequest=64;button.Padding=new Thickness(10);button.CornerRadius=8;button.CommandParameter=side;button.Clicked+=(_,_)=>{if(EdgeTappedCommand?.CanExecute(side)==true)EdgeTappedCommand.Execute(side);};SemanticProperties.SetDescription(button,$"{semantic}, dodirni za izbor kanta");}
    static void Changed(BindableObject b,object o,object n)=>((EdgeBandBoardView)b).Refresh();
    void Place(View view,int column,int row){Children.Add(view);SetColumn((BindableObject)view,column);SetRow((BindableObject)view,row);}
    void Refresh(){dimensions.Text=string.IsNullOrWhiteSpace(DimensionText)?$"{LengthText} × {WidthText}":DimensionText;ApplyEdgeStyle(top,EdgeSide.Top,TopSelected);ApplyEdgeStyle(right,EdgeSide.Right,RightSelected);ApplyEdgeStyle(bottom,EdgeSide.Bottom,BottomSelected);ApplyEdgeStyle(left,EdgeSide.Left,LeftSelected);}
    void ApplyEdgeStyle(Button button,EdgeSide side,bool selected){var active=ActiveEdge==side;button.TextColor=selected||active?Colors.White:Color.FromArgb("#202428");button.BackgroundColor=active?Color.FromArgb("#1677D2"):selected?Color.FromArgb("#339CFF"):Color.FromArgb("#F0F2F4");button.BorderWidth=selected?3:active?2:1;button.BorderColor=selected?Color.FromArgb("#10283E"):Color.FromArgb("#DDE1E5");button.FontAttributes=selected?FontAttributes.Bold:FontAttributes.None;button.Text=(side switch{EdgeSide.Top=>"GORE",EdgeSide.Right=>"DESNO",EdgeSide.Bottom=>"DOLE",_=>"LEVO"})+(selected?"  ✓":string.Empty);}
}
