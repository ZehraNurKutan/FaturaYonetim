using CommunityToolkit.Mvvm.ComponentModel;

namespace FaturaYonetim.App.ViewModels;

public abstract partial class PlaceholderViewModel : ObservableObject
{
    public string Title { get; }
    public string Description { get; }
    public string IconKind { get; }
    public string? ActionLabel { get; }
    public string? ActionDestination { get; }

    protected PlaceholderViewModel(
        string title,
        string description,
        string iconKind,
        string? actionLabel = null,
        string? actionDestination = null)
    {
        Title = title;
        Description = description;
        IconKind = iconKind;
        ActionLabel = actionLabel;
        ActionDestination = actionDestination;
    }
}
