#nullable enable
using Godot;
using System.Collections.Generic;
using System.Linq;
using WeatherKit;

public partial class DemoHarness : Node
{
    private int _passed;
    private int _total;

    private void Check(string label, bool ok)
    {
        _total++;
        if (ok) _passed++;
        GD.Print($"{(ok ? "PASS" : "FAIL")}  {label}");
    }

    private static WeatherResource Weather(string name, float weight = 1f, float fog = 0f,
                                           float rain = -1f) =>
        new()
        {
            WeatherName = name,
            Weight = weight,
            FogDensity = fog,
            SkyEnergy = 1f,
            Precipitation = rain < 0f ? null : new PrecipitationResource { AmountRatio = rain },
        };

    public override void _Ready()
    {
        // ---------------------------------------------------------------- DayCycle
        var cycle = new DayCycle(dayDuration: 100f, timeScale: 1f, startTime: 0f, startDay: 1);
        Check("a new cycle starts at its start time and day",
            Mathf.IsZeroApprox(cycle.TimeOfDay) && cycle.Day == 1);
        Check("the day fraction is zero at the start", Mathf.IsZeroApprox(cycle.DayFraction));

        Check("advancing within the day does not roll it over", !cycle.Advance(50.0));
        Check("...and the fraction tracks the time", Mathf.IsEqualApprox(cycle.DayFraction, 0.5f));

        Check("advancing past the end rolls the day over", cycle.Advance(60.0));
        Check("...incrementing the day", cycle.Day == 2);
        Check("...and wrapping the time rather than running past the end",
            cycle.TimeOfDay < 100f && Mathf.IsEqualApprox(cycle.DayFraction, 0.1f));

        var scaled = new DayCycle(100f, timeScale: 10f);
        scaled.Advance(1.0);
        Check("the time scale multiplies real seconds into in-game ones",
            Mathf.IsEqualApprox(scaled.DayFraction, 0.1f));

        var clock = new DayCycle(dayDuration: 2400f, timeScale: 1f, startTime: 0f);
        clock.Advance(600.0);   // a quarter of the day
        Check("a quarter through the day reads as 06:00",
            clock.Hour == 6 && clock.Minute == 0 && clock.FormattedTime == "06:00");
        clock.Advance(150.0);
        Check("...and the clock keeps advancing", clock.FormattedTime == "07:30");

        var midnight = new DayCycle(2400f, 1f, startTime: 0f);
        Check("the start of the day reads as 00:00", midnight.FormattedTime == "00:00");

        var sleeper = new DayCycle(1000f, 1f, startTime: 900f, startDay: 3);
        var skipped = sleeper.SkipToNextDay(0.25f);
        Check("skipping a day advances the day counter", sleeper.Day == 4);
        Check("...landing a quarter in, not at midnight",
            Mathf.IsEqualApprox(sleeper.DayFraction, 0.25f));
        Check("...and reporting the time skipped, so waiting things can be aged",
            Mathf.IsEqualApprox(skipped, 350f));

        sleeper.SetDay(10);
        Check("the day can be set directly", sleeper.Day == 10);
        sleeper.SetDay(0);
        Check("...but not to zero or below", sleeper.Day == 10);

        var degenerate = new DayCycle(dayDuration: 0f);
        Check("a zero-length day does not divide by zero",
            !degenerate.Advance(1.0) && Mathf.IsZeroApprox(degenerate.DayFraction));

        // ---------------------------------------------------------------- SunModel
        var sun = new SunModel();
        Check("the middle of the night is the night colour",
            sun.SunColor(0.02f) == sun.NightColor && sun.SunColor(0.95f) == sun.NightColor);
        Check("midday is the midday colour", sun.SunColor(0.5f) == sun.MiddayColor);
        Check("sunrise starts warm and warms toward white",
            sun.SunColor(0.2f) == sun.SunriseSunsetColor
            && sun.SunColor(0.225f) != sun.SunriseSunsetColor
            && sun.SunColor(0.225f) != sun.MiddayColor);
        Check("sunset runs the other way",
            sun.SunColor(0.75f) == sun.MiddayColor && sun.SunColor(0.8f) == sun.SunriseSunsetColor);

        Check("daytime is between sunrise and sunset",
            sun.IsDaytime(0.5f) && !sun.IsDaytime(0.05f) && !sun.IsDaytime(0.9f));

        Check("the sun sweeps a full turn across the day",
            Mathf.IsEqualApprox(SunModel.SunPitch(1f) - SunModel.SunPitch(0f), Mathf.Tau));

        Check("ambience is fully day before the crossfade",
            Mathf.IsEqualApprox(sun.DayAmbienceVolume(0.1f), 1f)
            && Mathf.IsZeroApprox(sun.NightAmbienceVolume(0.1f)));
        Check("...fully night after it",
            Mathf.IsZeroApprox(sun.DayAmbienceVolume(0.9f))
            && Mathf.IsEqualApprox(sun.NightAmbienceVolume(0.9f), 1f));
        Check("...and half and half in the middle",
            Mathf.IsEqualApprox(sun.DayAmbienceVolume(0.5f), 0.5f));
        Check("the two volumes always sum to one, so the crossfade never dips",
            Enumerable.Range(0, 21)
                .Select(i => i / 20f)
                .All(f => Mathf.IsEqualApprox(sun.DayAmbienceVolume(f) + sun.NightAmbienceVolume(f), 1f)));

        var instant = new SunModel { AmbienceDayThreshold = 0.5f, AmbienceNightThreshold = 0.5f };
        Check("identical crossfade thresholds switch rather than dividing by zero",
            Mathf.IsZeroApprox(instant.NightAmbienceVolume(0.4f))
            && Mathf.IsEqualApprox(instant.NightAmbienceVolume(0.6f), 1f));

        // ---------------------------------------------------------- WeatherSelector
        var pool = new List<WeatherResource> { Weather("clear", 1f), Weather("rain", 1f), Weather("fog", 1f) };
        var selector = new WeatherSelector();
        selector.SetPool(pool);
        Check("the pool is built from the weathers", selector.Count == 3);

        Check("an unrun weather keeps its full weight",
            Mathf.IsEqualApprox(selector.EffectiveWeight(0), 1f));

        selector.Tick(activeIndex: 0, deltaSeconds: 5.0);
        Check("running a weather reduces its weight", selector.EffectiveWeight(0) < 1f);
        Check("...while the others are untouched",
            Mathf.IsEqualApprox(selector.EffectiveWeight(1), 1f));

        selector.Tick(0, 100.0);
        Check("a long-running weather is floored, never made impossible",
            selector.EffectiveWeight(0) >= selector.MinimumWeight
            && Mathf.IsEqualApprox(selector.EffectiveWeight(0), selector.MinimumWeight));

        selector.Tick(activeIndex: 1, deltaSeconds: 1.0);
        Check("switching weather resets the old one's penalty, so rotation cannot grind down",
            Mathf.IsEqualApprox(selector.EffectiveWeight(0), 1f));

        Check("a roll at zero picks the first entry", selector.Select(-1, 0f) == 0);
        Check("a roll at one picks the last", selector.Select(-1, 1f) == 2);
        Check("a roll in the middle picks the middle", selector.Select(-1, 0.5f) == 1);
        Check("an out-of-range roll is clamped rather than falling through",
            selector.Select(-1, 5f) == 2 && selector.Select(-1, -5f) == 0);

        Check("an empty pool selects nothing",
            new WeatherSelector().Select(0, 0.5f) == -1);

        var zeroWeights = new WeatherSelector();
        zeroWeights.SetPool(new List<WeatherResource> { Weather("a", 0f), Weather("b", 0f) });
        Check("all-zero weights still return a weather rather than nothing",
            zeroWeights.Select(-1, 0.5f) >= 0);

        selector.ResetAges();
        Check("resetting ages restores every weight",
            Mathf.IsEqualApprox(selector.EffectiveWeight(1), 1f));

        // ------------------------------------------------------------- WeatherBlend
        var clear = Weather("clear", fog: 0f);
        clear.SkyEnergy = 1f;
        clear.CloudInnerColour = Colors.White;
        var storm = Weather("storm", fog: 1f, rain: 1f);
        storm.SkyEnergy = 0.2f;
        storm.CloudInnerColour = Colors.Black;

        var start = WeatherBlend.Blend(clear, storm, 0f);
        Check("a blend at zero is the source weather",
            Mathf.IsZeroApprox(start.FogDensity) && Mathf.IsEqualApprox(start.SkyEnergy, 1f));

        var end = WeatherBlend.Blend(clear, storm, 1f);
        Check("a blend at one is the destination",
            Mathf.IsEqualApprox(end.FogDensity, 1f) && Mathf.IsEqualApprox(end.SkyEnergy, 0.2f));

        var half = WeatherBlend.Blend(clear, storm, 0.5f);
        Check("a blend halfway is halfway", Mathf.IsEqualApprox(half.FogDensity, 0.5f));
        Check("...including colours",
            Mathf.IsEqualApprox(half.CloudInnerColour.R, 0.5f));

        Check("an overshooting t is clamped rather than extrapolating past the sky",
            Mathf.IsEqualApprox(WeatherBlend.Blend(clear, storm, 3f).FogDensity, 1f)
            && Mathf.IsZeroApprox(WeatherBlend.Blend(clear, storm, -2f).FogDensity));

        Check("a weather with no precipitation contributes zero rain, so it fades out",
            Mathf.IsZeroApprox(WeatherBlend.Blend(clear, storm, 0f).ParticleAmountRatio)
            && Mathf.IsEqualApprox(WeatherBlend.Blend(clear, storm, 1f).ParticleAmountRatio, 1f)
            && Mathf.IsEqualApprox(half.ParticleAmountRatio, 0.5f));

        Check("blending rejects a null weather",
            Throws<System.ArgumentNullException>(() => WeatherBlend.Blend(null!, storm, 0.5f)));

        // ------------------------------------------------------------ the director
        var director = new WeatherDirector
        {
            DayDuration = 100f, TimeScale = 1f, StartTime = 0f, StartDay = 1,
        };
        director.Weathers.Add(Weather("clear"));
        director.Weathers.Add(Weather("rain", rain: 1f));
        AddChild(director);

        Check("the director starts on its configured weather",
            director.CurrentWeatherIndex == 0 && director.Cycle.Day == 1);
        Check("...with a selector pool built from its weathers", director.Selector.Count == 2);

        var dayChanges = 0;
        director.DayChanged += _ => dayChanges++;

        director._Process(60.0);
        Check("processing advances the clock", director.Cycle.DayFraction > 0f);
        Check("...and produces a blended snapshot", director.Current is not null);

        director._Process(60.0);
        Check("...and rolls the day over, emitting a signal",
            director.Cycle.Day == 2 && dayChanges == 1);

        var beforeSkip = director.Cycle.Day;
        director.SkipToNextDay();
        Check("skipping a day advances it and lands a quarter in",
            director.Cycle.Day == beforeSkip + 1
            && Mathf.IsEqualApprox(director.Cycle.DayFraction, 0.25f));

        Check("the director exposes its signals for a consumer to subscribe to",
            director.HasSignal(WeatherDirector.SignalName.WeatherChanged)
            && director.HasSignal(WeatherDirector.SignalName.WeatherTypeChanged)
            && director.HasSignal(WeatherDirector.SignalName.TimeOfDayChanged)
            && director.HasSignal(WeatherDirector.SignalName.DayChanged)
            && director.HasSignal(WeatherDirector.SignalName.DaySkipped));

        var empty = new WeatherDirector();
        AddChild(empty);
        Check("a director with no weathers does nothing rather than crashing",
            empty.Current is null);
        empty._Process(1.0);
        Check("...including when processed", empty.Current is null);

        director.QueueFree();
        empty.QueueFree();

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }

    private static bool Throws<T>(System.Action action) where T : System.Exception
    {
        try { action(); return false; }
        catch (T) { return true; }
        catch { return false; }
    }
}
