using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;
using TrailHeat.Models;
using TrailHeat.Services;

namespace TrailHeat.Views;

public partial class MainPage : ContentPage
{
    LocationDatabase locationDatabase;
    CancellationTokenSource cancellationTokenSource;
    bool trackingStarted;

    public MainPage()
    {
        InitializeComponent();

        locationDatabase = new LocationDatabase();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await LoadSavedLocations();
    }

    async void StartButtonClicked(object sender, EventArgs e)
    {
        bool permissionStatus = await CheckLocationPermission();

        if (!permissionStatus)
        {
            messageLabel.Text = "Location permission is required";
            return;
        }

        if (trackingStarted)
        {
            messageLabel.Text = "Tracking is already running";
            return;
        }

        trackingStarted = true;
        cancellationTokenSource = new CancellationTokenSource();

        messageLabel.Text = "Tracking started";

        _ = StartTracking(cancellationTokenSource.Token);
    }

    void StopButtonClicked(object sender, EventArgs e)
    {
        trackingStarted = false;

        if (cancellationTokenSource != null)
        {
            cancellationTokenSource.Cancel();
        }

        messageLabel.Text = "Tracking stopped";
    }

    async void ClearButtonClicked(object sender, EventArgs e)
    {
        StopButtonClicked(sender, e);

        await locationDatabase.ClearLocations();

        trackerMap.Pins.Clear();
        trackerMap.MapElements.Clear();

        messageLabel.Text = "Saved locations cleared";
    }

    async Task<bool> CheckLocationPermission()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();

        if (status != PermissionStatus.Granted)
        {
            status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
        }

        return status == PermissionStatus.Granted;
    }

    async Task StartTracking(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                var request = new GeolocationRequest(
                    GeolocationAccuracy.Best,
                    TimeSpan.FromSeconds(10));

                var currentLocation = await Geolocation.Default.GetLocationAsync(request, token);

                if (currentLocation != null)
                {
                    var savedLocation = new LocationPoint
                    {
                        Latitude = currentLocation.Latitude,
                        Longitude = currentLocation.Longitude,
                        SavedTime = DateTime.Now
                    };

                    await locationDatabase.SaveLocation(savedLocation);

                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        AddLocationToMap(savedLocation);
                        MoveMapToLocation(savedLocation);
                        messageLabel.Text = $"Saved: {savedLocation.Latitude:F5}, {savedLocation.Longitude:F5}";
                    });
                }
            }
            catch
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    messageLabel.Text = "Unable to read location";
                });
            }

            try
            {
                await Task.Delay(10000, token);
            }
            catch
            {
                break;
            }
        }
    }

    async Task LoadSavedLocations()
    {
        var locations = await locationDatabase.GetAllLocations();

        trackerMap.Pins.Clear();
        trackerMap.MapElements.Clear();

        foreach (var item in locations)
        {
            AddLocationToMap(item);
        }

        if (locations.Count > 0)
        {
            MoveMapToLocation(locations.Last());
            messageLabel.Text = $"{locations.Count} saved locations loaded";
        }
        else
        {
            await MoveMapToCurrentLocation();
        }
    }

    async Task MoveMapToCurrentLocation()
    {
        try
        {
            var location = await Geolocation.Default.GetLastKnownLocationAsync();

            if (location != null)
            {
                var mapLocation = new Location(location.Latitude, location.Longitude);
                var mapSpan = MapSpan.FromCenterAndRadius(mapLocation, Distance.FromKilometers(1));

                trackerMap.MoveToRegion(mapSpan);
            }
        }
        catch
        {
            messageLabel.Text = "Map loaded";
        }
    }

    void AddLocationToMap(LocationPoint locationPoint)
    {
        var location = new Location(locationPoint.Latitude, locationPoint.Longitude);

        var circle = new Circle
        {
            Center = location,
            Radius = Distance.FromMeters(45),
            StrokeColor = Colors.Blue,
            StrokeWidth = 1,
            FillColor = Color.FromRgba(0, 0, 255, 80)
        };

        trackerMap.MapElements.Add(circle);

        var pin = new Pin
        {
            Label = "Saved Location",
            Address = locationPoint.SavedTime.ToString("dd MMM yyyy hh:mm tt"),
            Type = PinType.Place,
            Location = location
        };

        trackerMap.Pins.Add(pin);
    }

    void MoveMapToLocation(LocationPoint locationPoint)
    {
        var location = new Location(locationPoint.Latitude, locationPoint.Longitude);
        var mapSpan = MapSpan.FromCenterAndRadius(location, Distance.FromKilometers(1));

        trackerMap.MoveToRegion(mapSpan);
    }
}