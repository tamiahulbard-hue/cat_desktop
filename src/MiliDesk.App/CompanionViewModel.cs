using System.ComponentModel;
using MiliDesk.Core;
namespace MiliDesk.App;

internal sealed class CompanionViewModel(Care care, Preferences settings) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Caption => settings.English ? $"{settings.Name}    Food {care.Food:F0}    Mood {care.Mood:F0}" : $"{settings.Name}   ·   饱腹 {care.Food:F0}   心情 {care.Mood:F0}" + (care.Hungry ? "   想吃点心" : "");
    public void Refresh() => PropertyChanged?.Invoke(this, new(nameof(Caption)));
}
