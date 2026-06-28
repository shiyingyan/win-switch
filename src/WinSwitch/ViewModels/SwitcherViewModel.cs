using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using WinSwitch.Core.Models;
using WinSwitch.Services;

namespace WinSwitch.ViewModels;

public sealed class AppItem : INotifyPropertyChanged
{
    public ImageSource? Icon { get; }
    public string Name { get; }

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set { if (_isSelected != value) { _isSelected = value; OnPropertyChanged(); } }
    }

    public AppItem(ImageSource? icon, string name)
    {
        Icon = icon;
        Name = name;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? p = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));
}

public sealed class SwitcherViewModel : INotifyPropertyChanged
{
    private readonly IconExtractor _icons;

    public ObservableCollection<AppItem> Apps { get; } = new();

    private string _selectedName = "";
    public string SelectedName
    {
        get => _selectedName;
        set { if (_selectedName != value) { _selectedName = value; OnPropertyChanged(); } }
    }

    public SwitcherViewModel(IconExtractor icons) => _icons = icons;

    public void Open(IReadOnlyList<AppEntry> apps, int selectedIndex)
    {
        Apps.Clear();
        foreach (var a in apps)
            Apps.Add(new AppItem(_icons.GetIcon(a.ProcessPath), a.DisplayName));
        Select(selectedIndex);
    }

    public void Select(int index)
    {
        for (int i = 0; i < Apps.Count; i++)
            Apps[i].IsSelected = i == index;
        SelectedName = index >= 0 && index < Apps.Count ? Apps[index].Name : "";
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? p = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));
}
