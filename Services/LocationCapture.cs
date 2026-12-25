namespace SeiveIT.Services
{
    public static class LocationCapture
    {
        const double GoodAccuracy = 10;
        static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

        public static async Task<bool> RequestPermission()
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            return status is PermissionStatus.Granted or PermissionStatus.Restricted;
        }

        /// <summary>
        /// Listens until a position is good enough or time runs out, and returns the best one.
        /// Devices often start with a remembered position, so readings from before the capture are ignored.
        /// </summary>
        public static async Task<Location?> Capture(Action<Location> improved, CancellationToken cancel)
        {
            var geolocation = Geolocation.Default;
            var finished = new TaskCompletionSource();
            var isCurrent = CurrentReadings(DateTimeOffset.UtcNow);
            Location? best = null;

            void OnChanged(object? sender, GeolocationLocationChangedEventArgs e) => MainThread.BeginInvokeOnMainThread(() =>
            {
                if (finished.Task.IsCompleted || !isCurrent(e.Location.Timestamp) || Radius(e.Location) >= Radius(best))
                    return;
                best = e.Location;
                if (Radius(best) <= GoodAccuracy)
                    finished.TrySetResult();
                else
                    improved(best);
            });

            geolocation.LocationChanged += OnChanged;
            try
            {
                if (await geolocation.StartListeningForegroundAsync(new GeolocationListeningRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(1))))
                    await Task.WhenAny(finished.Task, Task.Delay(Limit, cancel));
                cancel.ThrowIfCancellationRequested();
                finished.TrySetResult();
                return best;
            }
            finally
            {
                geolocation.LocationChanged -= OnChanged;
                geolocation.StopListeningForeground();
            }
        }

        /// <summary>
        /// Accepts readings made since the capture started. A reading newer than the first one also counts,
        /// so capture still works when the device clock is wrong.
        /// </summary>
        public static Func<DateTimeOffset, bool> CurrentReadings(DateTimeOffset started)
        {
            DateTimeOffset? first = null;
            return reading =>
            {
                first ??= reading;
                return reading >= started - TimeSpan.FromSeconds(5) || reading > first;
            };
        }

        public static double? AltitudeOf(Location location)
        {
            if (location.Altitude is not double altitude || location.VerticalAccuracy < 0)
                return null;
            var unknown = altitude == 0 && location.VerticalAccuracy is null or 0;
            return unknown ? null : altitude;
        }

        static double Radius(Location? location) =>
            location is null ? double.PositiveInfinity : location.Accuracy ?? double.MaxValue;
    }
}
