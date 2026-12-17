namespace FaturaYonetim.App.Services;

public interface IFileDialogService
{
    string? SaveFile(string title, string filter, string defaultFileName);
    string? OpenFile(string title, string filter);
}
