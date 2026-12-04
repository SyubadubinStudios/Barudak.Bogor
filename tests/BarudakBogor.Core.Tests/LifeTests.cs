using BarudakBogor.Entities;
using BarudakBogor.Gameplay;
using BarudakBogor.Sim;
using BarudakBogor.World;

namespace BarudakBogor.Tests;

/// <summary>The town's daily rhythm: who is out when, umbrellas, small talk.</summary>
[Collection("world")]
public sealed class LifeTests(WorldFixture fixture)
{
    private const float Step = 1f / 30f;

    private readonly WorldMap _map = fixture.Map;

    private GameSession SessionAt(float hours, WeatherKind weather)
    {
        GameSession session = new(_map, CharacterId.Ujang, seed: 11);
        session.Clock.Set(1, hours);
        session.SyncPhase();
        session.Weather.Locked = true;
        session.Weather.Set(weather, 3_600f);
        session.Weather.Settle();
        return session;
    }

    private static void Run(GameSession session, float seconds)
    {
        for (float t = 0f; t < seconds; t += Step)
        {
            session.Update(Step, default);
        }
    }

    [Fact]
    public void StreetsFollowTheClock()
    {
        GameSession midday = SessionAt(12.6f, WeatherKind.Cerah);
        Run(midday, 12f);
        GameSession small = SessionAt(2.5f, WeatherKind.Cerah);
        Run(small, 12f);
        int busy = midday.Population.Pedestrians.Count;
        int quiet = small.Population.Pedestrians.Count;
        Assert.True(busy >= 20, $"only {busy} people out at midday");
        Assert.True(quiet * 3 < busy, $"{quiet} people out at 2.30 am against {busy} at midday");

        // Nobody's children are out in the small hours, and at ten they are in class.
        Assert.DoesNotContain(small.Population.Pedestrians, p => p.Kind is NpcKind.AnakSd or NpcKind.AnakSekolah);
        GameSession lesson = SessionAt(10f, WeatherKind.Cerah);
        Run(lesson, 12f);
        int children = lesson.Population.Pedestrians.Count(p => p.Kind is NpcKind.AnakSd or NpcKind.AnakSekolah);
        Assert.True(children * 8 <= lesson.Population.Pedestrians.Count, $"{children} children out during lessons");

        // The going-home bell fills the pavement with them.
        GameSession bell = SessionAt(13f, WeatherKind.Cerah);
        Run(bell, 12f);
        int after = bell.Population.Pedestrians.Count(p => p.Kind is NpcKind.AnakSd or NpcKind.AnakSekolah);
        Assert.True(after >= 5 && after > children, $"{after} children out after school against {children} during lessons");
    }

    [Fact]
    public void ScheduleCoversTheWholeDay()
    {
        // Someone must be allowed out at every hour, or the spawner would have nobody to place.
        for (float hours = 0f; hours < 24f; hours += 0.5f)
        {
            Assert.True(Enum.GetValues<NpcKind>().Any(kind => Population.ScheduleFactor(kind, hours) >= 1f), $"nobody is out at {hours}");
            Assert.InRange(Population.CrowdFactor(hours), 0.1f, 1f);
        }
    }

    [Fact]
    public void UmbrellasGoUpInTheRainAndDownAfterwards()
    {
        GameSession session = SessionAt(12f, WeatherKind.HujanDeras);
        Run(session, 12f);
        int people = session.Population.Pedestrians.Count;
        int umbrellas = session.Population.Pedestrians.Count(p => p.Umbrella);
        Assert.True(people >= 8, $"only {people} people out in the rain");
        Assert.True(umbrellas >= people / 4 && umbrellas < people, $"{umbrellas} umbrellas among {people} people");

        session.Weather.Set(WeatherKind.Cerah, 3_600f);
        session.Weather.Settle();
        Run(session, 1f);
        Assert.DoesNotContain(session.Population.Pedestrians, p => p.Umbrella);
    }

    [Fact]
    public void PassersBySpeakToAPlayerOnFoot()
    {
        GameSession session = SessionAt(9f, WeatherKind.Cerah);
        List<GameEvent> events = [];
        Run(session, 90f);
        session.DrainEvents(events);
        GameEvent[] chatter = [.. events.Where(e => e.Kind == GameEventKind.Chatter)];
        Assert.NotEmpty(chatter);
        Assert.All(chatter, e => Assert.False(string.IsNullOrWhiteSpace(e.Text.Id) || string.IsNullOrWhiteSpace(e.Text.En)));
        // Not a running commentary: a few lines in a minute and a half at most.
        Assert.True(chatter.Length <= 5, $"{chatter.Length} lines in 90 s");
    }

    [Fact]
    public void HeavyRainThinsCrowdTriggersShelteringAndLights()
    {
        GameSession clear = SessionAt(12.5f, WeatherKind.Cerah);
        Run(clear, 12f);
        GameSession storm = SessionAt(12.5f, WeatherKind.BadaiPetir);
        Run(storm, 12f);

        Assert.True(storm.Population.Pedestrians.Count < clear.Population.Pedestrians.Count,
            $"storm crowd ({storm.Population.Pedestrians.Count}) should be smaller than clear crowd ({clear.Population.Pedestrians.Count})");
        Assert.Contains(storm.Population.Pedestrians, p => p.State == PedestrianState.Shelter || p.Umbrella);
        Assert.Contains(storm.Population.Traffic, v => v.Spec.Motorised && v.LightsOn);
        Assert.True(Population.CrowdFactor(7f, LandUse.Pasar) > Population.CrowdFactor(23f, LandUse.Pasar));
        // Realistic citizens thin out in heavy storms while colorful flavor NPCs stay lively.
        Assert.True(Population.WeatherRoleFactor(NpcKind.AnakSekolah, WeatherKind.BadaiPetir) < 0.2f);
        Assert.True(Population.WeatherRoleFactor(NpcKind.Pns, WeatherKind.BadaiPetir) < 0.25f);
        Assert.True(Population.IsColorfulNpc(NpcKind.Badut));
        Assert.Equal(1f, Population.WeatherRoleFactor(NpcKind.Badut, WeatherKind.BadaiPetir));
        Assert.Equal(1f, Population.WeatherRoleFactor(NpcKind.Pengamen, WeatherKind.BadaiPetir));
        Assert.Equal(1f, Population.WeatherRoleFactor(NpcKind.AnakPunk, WeatherKind.BadaiPetir));
    }

    [Fact]
    public void LocationAwarePlacementMatchesDistrictAndKeepsColorfulLife()
    {
        GameSession civic = SessionAt(8f, WeatherKind.Cerah);
        civic.Player.Teleport(_map, _map[PoiId.BalaiKota].RoadPoint, 0f);
        Assert.Equal(LocationZone.Civic, civic.Population.LocationZoneAt(_map[PoiId.BalaiKota].Position));
        Assert.Equal(LocationZone.Campus, civic.Population.LocationZoneAt(_map[PoiId.KampusIpb].Position));
        Assert.Equal(LocationZone.Market, civic.Population.LocationZoneAt(_map[PoiId.PasarAnyar].Position));
        Assert.Equal(LocationZone.Mall, civic.Population.LocationZoneAt(_map[PoiId.BotaniSquare].Position));
        Assert.Equal(LocationZone.School, civic.Population.LocationZoneAt(_map[PoiId.SekolahBinaInsani].Position));
        Assert.Equal(LocationZone.Transit, civic.Population.LocationZoneAt(_map[PoiId.StasiunBogor].Position));
        Assert.Equal(LocationZone.Culinary, civic.Population.LocationZoneAt(_map[PoiId.SuryaKencana].Position));

        Assert.True(Population.LocationCrowdFactor(LocationZone.Mall, 15f) > Population.LocationCrowdFactor(LocationZone.Mall, 7f));
        Assert.True(Population.LocationCrowdFactor(LocationZone.Civic, 8.5f) > Population.LocationCrowdFactor(LocationZone.Civic, 23f));
        Assert.True(Population.LocationCrowdFactor(LocationZone.Culinary, 19.5f) > Population.LocationCrowdFactor(LocationZone.Culinary, 2f));
        Assert.True(Population.LocationCrowdFactor(LocationZone.Transit, 7.5f) > Population.LocationCrowdFactor(LocationZone.Transit, 2f));

        Run(civic, 18f);
        Assert.Contains(civic.Population.Pedestrians, p => p.Kind is NpcKind.Pns or NpcKind.Pegawai or NpcKind.Polisi);

        GameSession campus = SessionAt(10f, WeatherKind.Cerah);
        campus.Player.Teleport(_map, _map[PoiId.KampusIpb].RoadPoint, 0f);
        Run(campus, 18f);
        Assert.Contains(campus.Population.Pedestrians, p => p.Kind == NpcKind.Mahasiswa);

        GameSession market = SessionAt(7.5f, WeatherKind.Cerah);
        market.Player.Teleport(_map, _map[PoiId.PasarAnyar].RoadPoint, 0f);
        Run(market, 18f);
        Assert.Contains(market.Population.Pedestrians, p => p.Kind is NpcKind.Pedagang or NpcKind.Pkl);

        // Colorful NPCs stay active at all hours, and animals stay lively even in a thunderstorm.
        foreach (NpcKind flavor in (ReadOnlySpan<NpcKind>)[NpcKind.Badut, NpcKind.Pengamen, NpcKind.AnakPunk])
        {
            Assert.True(Population.ScheduleFactor(flavor, 2f) >= 0.6f, $"{flavor} should stay active at night");
            Assert.True(Population.ScheduleFactor(flavor, 14f) >= 0.7f, $"{flavor} should stay active in daytime");
        }

        GameSession stormAnimals = SessionAt(13f, WeatherKind.BadaiPetir);
        stormAnimals.Player.Teleport(_map, _map[PoiId.PasarAnyar].RoadPoint, 0f);
        Run(stormAnimals, 15f);
        Assert.NotEmpty(stormAnimals.Population.Animals);
    }

    [Fact]
    public void VehicleSuspensionRespondsToBrakingAndCornering()
    {
        Vehicle angkot = new(1, VehicleKind.Angkot);
        angkot.Place(_map, _map[PoiId.TuguKujang].RoadPoint, 0f);

        // Accelerate straight, then steer and brake hard.
        for (int i = 0; i < 45; i++)
        {
            angkot.Update(Step, new DriveInput(1f, 0f, 0f, false), _map, 0f);
        }

        Assert.True(angkot.BodyPitch > 0.005f, $"expected squat on acceleration, got {angkot.BodyPitch}");

        for (int i = 0; i < 20; i++)
        {
            angkot.Update(Step, new DriveInput(0.6f, 0f, 1f, false), _map, 0f);
        }

        Assert.True(MathF.Abs(angkot.BodyRoll) > 0.005f, $"expected body roll while cornering, got {angkot.BodyRoll}");

        for (int i = 0; i < 15; i++)
        {
            angkot.Update(Step, new DriveInput(0f, 1f, 0f, false), _map, 0f);
        }

        Assert.True(angkot.BodyPitch < -0.005f, $"expected nose-dive under braking, got {angkot.BodyPitch}");
    }
}
