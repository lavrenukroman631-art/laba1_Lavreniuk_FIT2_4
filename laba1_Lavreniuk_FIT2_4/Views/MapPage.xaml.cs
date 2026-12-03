
using System.Text.Json;
using laba1_Lavreniuk_FIT2_4.Repositories;

namespace laba1_Lavreniuk_FIT2_4.Views;

public partial class MapPage : ContentPage
{
    private bool _isLoaded = false;
    private readonly IInspectionRepository _repository;

    public MapPage(IInspectionRepository repository)
    {
        InitializeComponent();
        _repository = repository;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_isLoaded)
            return;

        try
        {
            var inspections = await _repository.GetAllAsync();

            var markers = inspections
                .Where(x => x.Latitude.HasValue && x.Longitude.HasValue)
                .Select(x => new
                {
                    latitude = x.Latitude!.Value,
                    longitude = x.Longitude!.Value,
                    title = $"Об'єкт: {x.WagonNumber}",
                    description = string.IsNullOrWhiteSpace(x.DefectDescription)
                        ? "Опис відсутній"
                        : x.DefectDescription
                })
                .ToList();

            string markersJson = JsonSerializer.Serialize(markers);

            string html = $$"""
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset="utf-8">
                    <meta name="viewport" content="width=device-width, initial-scale=1.0">
                    <link rel="stylesheet"
                        href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css" />
                    <script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
                    <style>
                        html, body, #map {
                            height: 100%;
                            margin: 0;
                            padding: 0;
                        }
                    </style>
                </head>
                <body>
                    <div id="map"></div>

                    <script>
                        const map = L.map('map', {
                            zoomAnimation: false,
                            fadeAnimation: false,
                            markerZoomAnimation: false,
                            zoomControl: true
                        }).setView([50.4501, 30.5234], 11);

                        L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
                            maxZoom: 16,
                            updateWhenIdle: true,
                            keepBuffer: 1,
                            attribution: '&copy; OpenStreetMap contributors'
                        }).addTo(map);

                        const markers = {{markersJson}};

                        markers.forEach(item => {
                            L.marker([item.latitude, item.longitude])
                                .addTo(map)
                                .bindPopup(
                                    '<b>' + item.title + '</b><br>' +
                                    item.description
                                );
                        });

                        if (markers.length > 0) {
                            const bounds = L.latLngBounds(
                                markers.map(item => [item.latitude, item.longitude])
                            );
                            map.fitBounds(bounds, { padding: [30, 30] });
                        }
                    </script>
                </body>
                </html>
                """;

            MapWebView.Source = new HtmlWebViewSource
            {
                Html = html
            };
            _isLoaded = true;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Помилка", ex.Message, "OK");
        }
    }
}
