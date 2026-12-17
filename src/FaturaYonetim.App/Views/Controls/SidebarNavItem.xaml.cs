using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MaterialDesignThemes.Wpf;

namespace FaturaYonetim.App.Views.Controls;

public partial class SidebarNavItem : UserControl
{
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(SidebarNavItem), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty OutlineKindProperty =
        DependencyProperty.Register(nameof(OutlineKind), typeof(PackIconKind), typeof(SidebarNavItem), new PropertyMetadata(PackIconKind.CircleOutline));

    public static readonly DependencyProperty FilledKindProperty =
        DependencyProperty.Register(nameof(FilledKind), typeof(PackIconKind), typeof(SidebarNavItem), new PropertyMetadata(PackIconKind.Circle));

    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(SidebarNavItem), new PropertyMetadata(false));

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(SidebarNavItem));

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(SidebarNavItem));

    public SidebarNavItem()
    {
        InitializeComponent();
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public PackIconKind OutlineKind
    {
        get => (PackIconKind)GetValue(OutlineKindProperty);
        set => SetValue(OutlineKindProperty, value);
    }

    public PackIconKind FilledKind
    {
        get => (PackIconKind)GetValue(FilledKindProperty);
        set => SetValue(FilledKindProperty, value);
    }

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }
}
