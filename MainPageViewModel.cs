using System.ComponentModel;
using System.Runtime.CompilerServices;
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

    public double ArrowRotation
    {
        get => _arrowRotation;
        private set { _arrowRotation = value; OnPropertyChanged(); }
    }

    public bool IsArrowVisible => _compassAvailable && _locationReady;

    private void UpdateArrowVisibility() => OnPropertyChanged(nameof(IsArrowVisible));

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

        _locationReady = false;
        DistanceText = Constants.ComputingDistance;
        UpdateArrowVisibility();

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
                            _locationReady = true;
                            DistanceText = FormatDistance(distance);
                            UpdateArrow();
                            UpdateArrowVisibility();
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
                        _locationReady = false;
                        DistanceText = Constants.LocationUnavailable;
                        UpdateArrowVisibility();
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

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
