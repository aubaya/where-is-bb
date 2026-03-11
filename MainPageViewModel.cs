using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;

namespace WhereIsBackyardBuilder;

public class MainPageViewModel : INotifyPropertyChanged
{
    private double _arrowRotation;
    private bool _compassAvailable = true;
    private bool _locationReady;
    private string _distanceText = Constants.ComputingDistance;
    private CancellationTokenSource? _gpsCts;
    private double _deviceHeading;
    private double _bearing;

    public MainPageViewModel()
    {
        OpenCameraCommand = new Command(async () => await OpenCameraAsync());
    }

    public ICommand OpenCameraCommand { get; }

    public double ArrowRotation
    {
        get => _arrowRotation;
        private set { _arrowRotation = value; OnPropertyChanged(); }
    }

    public bool IsArrowVisible => _compassAvailable && _locationReady;
    public bool IsLocationReady => _locationReady;

    private void UpdateArrowVisibility() => OnPropertyChanged(nameof(IsArrowVisible));

    private void SetLocationReady(bool value)
    {
        _locationReady = value;
        UpdateArrowVisibility();
        OnPropertyChanged(nameof(IsLocationReady));
    }

    public string DistanceText
    {
        get => _distanceText;
        private set { _distanceText = value; OnPropertyChanged(); }
    }

    public double LogoSize => Constants.LogoSize;
    public double ArrowSize => Constants.LogoSize * Constants.ArrowToLogoRatio;
    public double PivotOuterSize => ArrowSize * (20.0 / 220.0);
    public double PivotInnerSize => ArrowSize * (9.0 / 220.0);

    public PointCollection NorthPoints
    {
        get
        {
            var n = ArrowSize;
            var c = n / 2;
            return new PointCollection
            {
                new Point(c, n * 0.068),
                new Point(n * 0.582, c),
                new Point(c, n * 0.418),
                new Point(n * 0.418, c)
            };
        }
    }

    public PointCollection SouthPoints
    {
        get
        {
            var n = ArrowSize;
            var c = n / 2;
            return new PointCollection
            {
                new Point(c, n * 0.932),
                new Point(n * 0.582, c),
                new Point(c, n * 0.582),
                new Point(n * 0.418, c)
            };
        }
    }

    public async Task StartAsync()
    {
        await StartGpsAsync();
        StartCompass();
    }

    public void Stop()
    {
        _gpsCts?.Cancel();
        _gpsCts = null;

        DistanceText = Constants.ComputingDistance;
        SetLocationReady(false);

        if (Compass.Default.IsMonitoring)
        {
            Compass.Default.ReadingChanged -= OnCompassReadingChanged;
            Compass.Default.Stop();
        }
    }

    private async Task StartGpsAsync()
    {
        var status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
        if (status != PermissionStatus.Granted)
        {
            DistanceText = Constants.LocationPermissionDenied;
            return;
        }

        _gpsCts = new CancellationTokenSource();
        var token = _gpsCts.Token;

        _ = Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var location = await Geolocation.Default.GetLocationAsync(
                        new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(5)),
                        token);

                    if (location != null)
                    {
                        var distance = GeoCalculator.ComputeDistance(
                            location.Latitude, location.Longitude,
                            Constants.TargetLatitude, Constants.TargetLongitude);

                        _bearing = GeoCalculator.ComputeBearing(
                            location.Latitude, location.Longitude,
                            Constants.TargetLatitude, Constants.TargetLongitude);

                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            DistanceText = FormatDistance(distance);
                            UpdateArrow();
                            SetLocationReady(true);
                        });
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        DistanceText = Constants.LocationUnavailable;
                        SetLocationReady(false);
                    });
                }

                try
                {
                    await Task.Delay(3000, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }, token);
    }

    private void StartCompass()
    {
        try
        {
            if (!Compass.Default.IsMonitoring)
            {
                Compass.Default.ReadingChanged += OnCompassReadingChanged;
                Compass.Default.Start(SensorSpeed.UI);
            }
        }
        catch
        {
            _compassAvailable = false;
            UpdateArrowVisibility();
        }
    }

    private void OnCompassReadingChanged(object? sender, CompassChangedEventArgs e)
    {
        _deviceHeading = e.Reading.HeadingMagneticNorth;
        MainThread.BeginInvokeOnMainThread(UpdateArrow);
    }

    private void UpdateArrow()
    {
        ArrowRotation = (_bearing - _deviceHeading + 360) % 360;
    }

    private static string FormatDistance(double meters)
    {
        return meters < 1000
            ? $"{meters:F0} m"
            : $"{meters / 1000:F1} km";
    }

    private async Task OpenCameraAsync()
    {
        var status = await Permissions.RequestAsync<Permissions.Camera>();
        if (status != PermissionStatus.Granted)
        {
            await Shell.Current.DisplayAlert(
                "Camera permission",
                "Camera access is required to take photos.",
                "OK");
            return;
        }

        var photo = await MediaPicker.CapturePhotoAsync();
        if (photo == null) return;

        await Shell.Current.GoToAsync(
            $"{nameof(PhotoPage)}?distanceText={Uri.EscapeDataString(DistanceText)}&photoPath={Uri.EscapeDataString(photo.FullPath)}");
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
