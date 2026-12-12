using System;

namespace WinAutoScaler.Next
{
    // Pure, deterministic policy: no timers, threads, registry writes or sensor polling.
    internal enum AppearanceMode { Manual, Scheduled, Ambient }
    internal enum AppearanceTheme { Light, Dark }
    internal readonly record struct AppearanceInput(
        bool AmbientEnabled, bool SensorAvailable, double Lux,
        bool ScheduleEnabled, AppearanceTheme ScheduledTheme,
        AppearanceTheme ManualTheme, AppearanceTheme CurrentTheme,
        double DarkBelowLux, double LightAboveLux,
        double SunlightAboveLux, bool SunlightModeEnabled);
    internal readonly record struct AppearanceDecision(
        AppearanceMode Mode, AppearanceTheme Theme, bool SunlightActive,
        string Reason);

    internal static class AppearancePolicy
    {
        public static AppearanceDecision Evaluate(in AppearanceInput x)
        {
            if (x.AmbientEnabled && x.SensorAvailable &&
                !double.IsNaN(x.Lux) && !double.IsInfinity(x.Lux) && x.Lux >= 0)
            {
                double low = Math.Max(0, x.DarkBelowLux);
                double high = Math.Max(low + 1, x.LightAboveLux);
                double sun = Math.Max(high + 1, x.SunlightAboveLux);
                bool sunlight = x.SunlightModeEnabled && x.Lux >= sun;
                var theme = sunlight || x.Lux >= high ? AppearanceTheme.Light :
                    x.Lux <= low ? AppearanceTheme.Dark : x.CurrentTheme;
                return new(AppearanceMode.Ambient, theme, sunlight,
                    sunlight ? "Luz solar intensa" : "Sensor ambiental");
            }
            if (x.ScheduleEnabled)
                return new(AppearanceMode.Scheduled, x.ScheduledTheme, false, "Horario programado");
            return new(AppearanceMode.Manual, x.ManualTheme, false, "Selección manual");
        }
    }
}
