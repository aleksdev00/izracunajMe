namespace DCFormaCalc.Mobile.Controls;

public sealed class LabeledPicker : ContentView
{
    public static readonly BindableProperty LabelProperty =
        BindableProperty.Create(nameof(Label), typeof(string), typeof(LabeledPicker), string.Empty);

    public static readonly BindableProperty ItemsSourceProperty =
        BindableProperty.Create(nameof(ItemsSource), typeof(System.Collections.IList), typeof(LabeledPicker), null);

    public static readonly BindableProperty SelectedItemProperty =
        BindableProperty.Create(nameof(SelectedItem), typeof(object), typeof(LabeledPicker), null, BindingMode.TwoWay);

    public static readonly BindableProperty PlaceholderProperty =
        BindableProperty.Create(nameof(Placeholder), typeof(string), typeof(LabeledPicker), string.Empty);

    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(LabeledPicker), string.Empty);

    public static readonly BindableProperty TextColorProperty =
        BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(LabeledPicker), Color.FromArgb("#F3EFFB"));

    public static readonly BindableProperty FontSizeProperty =
        BindableProperty.Create(nameof(FontSize), typeof(double), typeof(LabeledPicker), 14.0);

    public static readonly BindableProperty FontAttributesProperty =
        BindableProperty.Create(nameof(FontAttributes), typeof(FontAttributes), typeof(LabeledPicker), FontAttributes.None);

    public static readonly BindableProperty LabelFontSizeProperty =
        BindableProperty.Create(nameof(LabelFontSize), typeof(double), typeof(LabeledPicker), 11.0);

    public static readonly BindableProperty LabelColorProperty =
        BindableProperty.Create(nameof(LabelColor), typeof(Color), typeof(LabeledPicker), Color.FromArgb("#A79FC0"));

    public static readonly BindableProperty LabelFontAttributesProperty =
        BindableProperty.Create(nameof(LabelFontAttributes), typeof(FontAttributes), typeof(LabeledPicker), FontAttributes.Bold);

    public static readonly BindableProperty SpacingProperty =
        BindableProperty.Create(nameof(Spacing), typeof(double), typeof(LabeledPicker), 6.0);

    public static readonly BindableProperty DisplayPropertyProperty =
        BindableProperty.Create(nameof(DisplayProperty), typeof(string), typeof(LabeledPicker), string.Empty);

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public System.Collections.IList ItemsSource
    {
        get => (System.Collections.IList)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public object SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public Color TextColor
    {
        get => (Color)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public FontAttributes FontAttributes
    {
        get => (FontAttributes)GetValue(FontAttributesProperty);
        set => SetValue(FontAttributesProperty, value);
    }

    public double LabelFontSize
    {
        get => (double)GetValue(LabelFontSizeProperty);
        set => SetValue(LabelFontSizeProperty, value);
    }

    public Color LabelColor
    {
        get => (Color)GetValue(LabelColorProperty);
        set => SetValue(LabelColorProperty, value);
    }

    public FontAttributes LabelFontAttributes
    {
        get => (FontAttributes)GetValue(LabelFontAttributesProperty);
        set => SetValue(LabelFontAttributesProperty, value);
    }

    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public string DisplayProperty
    {
        get => (string)GetValue(DisplayPropertyProperty);
        set => SetValue(DisplayPropertyProperty, value);
    }

    private readonly Label _label;
    private readonly Picker _picker;

    public LabeledPicker()
    {
        _label = new Label
        {
            FontSize = 11,
            TextColor = Color.FromArgb("#A79FC0"),
            FontAttributes = FontAttributes.Bold,
            CharacterSpacing = 1.4
        };

        _picker = new Picker
        {
            BackgroundColor = Color.FromArgb("#221A33"),
            TextColor = Color.FromArgb("#F3EFFB"),
            FontSize = 14,
            HeightRequest = 40,
            Margin = new Thickness(0, 4, 0, 0),
            TitleColor = Color.FromArgb("#A79FC0")
        };

        _picker.SetBinding(Picker.ItemsSourceProperty, new Binding(nameof(ItemsSource), source: this));
        _picker.SetBinding(Picker.SelectedItemProperty, new Binding(nameof(SelectedItem), source: this, mode: BindingMode.TwoWay));
        _picker.SetBinding(Picker.TitleProperty, new Binding(nameof(Placeholder), source: this));
        _picker.SetBinding(Picker.TextColorProperty, new Binding(nameof(TextColor), source: this));
        _picker.SetBinding(Picker.FontSizeProperty, new Binding(nameof(FontSize), source: this));
        _picker.SetBinding(Picker.FontAttributesProperty, new Binding(nameof(FontAttributes), source: this));
        _picker.SetBinding(Picker.TitleColorProperty, new Binding(nameof(PlaceholderColor), source: this));

        _label.SetBinding(Microsoft.Maui.Controls.Label.TextProperty, new Binding(nameof(Label), source: this));
        _label.SetBinding(Microsoft.Maui.Controls.Label.FontSizeProperty, new Binding(nameof(LabelFontSize), source: this));
        _label.SetBinding(Microsoft.Maui.Controls.Label.TextColorProperty, new Binding(nameof(LabelColor), source: this));
        _label.SetBinding(Microsoft.Maui.Controls.Label.FontAttributesProperty, new Binding(nameof(LabelFontAttributes), source: this));

        var stack = new VerticalStackLayout
        {
            Spacing = 6
        };

        stack.SetBinding(VerticalStackLayout.SpacingProperty, new Binding(nameof(Spacing), source: this));

        stack.Add(_label);
        stack.Add(_picker);

        Content = stack;
    }

    // PlaceholderColor for Picker TitleColor binding
    public static readonly BindableProperty PlaceholderColorProperty =
        BindableProperty.Create(nameof(PlaceholderColor), typeof(Color), typeof(LabeledPicker), Color.FromArgb("#A79FC0"));

    public Color PlaceholderColor
    {
        get => (Color)GetValue(PlaceholderColorProperty);
        set => SetValue(PlaceholderColorProperty, value);
    }
}