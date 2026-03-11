using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace WhereIsBackyardBuilder;

[QueryProperty(nameof(DistanceText), "distanceText")]
[QueryProperty(nameof(PhotoPath), "photoPath")]
public class PhotoPageViewModel : INotifyPropertyChanged
{
    private string _distanceText = string.Empty;
    private string _photoPath = string.Empty;

    public string DistanceText
    {
        get => _distanceText;
        set
        {
            _distanceText = Uri.UnescapeDataString(value ?? string.Empty);
            OnPropertyChanged();
            OnPropertyChanged(nameof(DistanceFromText));
        }
    }

    public string PhotoPath
    {
        get => _photoPath;
        set
        {
            _photoPath = Uri.UnescapeDataString(value ?? string.Empty);
            OnPropertyChanged();
            OnPropertyChanged(nameof(CapturedImageSource));
        }
    }

    public string DistanceFromText => $"{_distanceText} from";

    public ImageSource? CapturedImageSource =>
        string.IsNullOrEmpty(_photoPath) ? null : ImageSource.FromFile(_photoPath);

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
