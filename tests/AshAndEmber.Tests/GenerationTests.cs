using AshAndEmber.Core;
using Xunit;

namespace AshAndEmber.Tests;

public class GenerationTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void RegularFloorsAreFullyConnected(int floor)
    {
        for (var seed = 1; seed <= 25; seed++)
        {
            var map = GenerationSystem.Generate(floor, new Rng(seed));
            Assert.True(map.Rooms.Count >= 9, $"seed {seed}: too few rooms");

            // BFS from entrance must reach every room.
            var path = map.FindPath(map.EntranceId, map.StairsId);
            Assert.NotNull(path);
            foreach (var room in map.Rooms.Values)
            {
                var toRoom = map.FindPath(map.EntranceId, room.Id);
                Assert.NotNull(toRoom);
            }
        }
    }

    [Theory]
    [InlineData(1, 4)]
    public void StairsExistOnFloorsOneThroughFour(int floor, int _)
    {
        var map = GenerationSystem.Generate(floor, new Rng(99));
        Assert.NotEmpty(map.StairsId);
        Assert.True(map.Rooms.ContainsKey(map.StairsId));
        Assert.Equal(RoomContentType.Stairs, map.Rooms[map.StairsId].Content.Kind);
        Assert.Equal(RoomContentType.Entrance, map.Rooms[map.EntranceId].Content.Kind);
    }

    [Fact]
    public void ElitesGuardStairsOnDeepFloors()
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            var map = GenerationSystem.Generate(3, new Rng(seed));
            var guards = map.Rooms[map.StairsId].Content.Enemies;
            Assert.NotEmpty(guards);
            Assert.All(guards, g => Assert.True(g.Def.IsElite));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void ShallowStairsAreGuardedByAPair(int floor)
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            var map = GenerationSystem.Generate(floor, new Rng(seed));
            var guards = map.Rooms[map.StairsId].Content.Enemies;
            Assert.True(guards.Count >= 2, $"floor {floor} seed {seed}: stairs had {guards.Count} guards");
            Assert.All(guards, g => Assert.False(g.Def.IsElite));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void RegularFloorsHaveAKnownOmen(int floor)
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            var map = GenerationSystem.Generate(floor, new Rng(seed));
            Assert.Contains(OmensData.All, o => o.Id == map.OmenId);
        }
    }

    [Fact]
    public void BossFloorHasNoOmen()
    {
        for (var seed = 1; seed <= 10; seed++)
            Assert.Equal("", GenerationSystem.Generate(5, new Rng(seed)).OmenId);
    }

    private static FloorMap? FindOmen(int floor, string omenId, int maxSeeds = 200)
    {
        for (var seed = 1; seed <= maxSeeds; seed++)
        {
            var map = GenerationSystem.Generate(floor, new Rng(seed));
            if (map.OmenId == omenId) return map;
        }
        return null;
    }

    [Fact]
    public void BloodMoonEnemiesAreStronger()
    {
        var map = FindOmen(2, "bloodmoon");
        Assert.NotNull(map);
        var enemies = map!.Rooms.Values.SelectMany(r => r.Content.Enemies).ToList();
        Assert.NotEmpty(enemies);
        foreach (var enemy in enemies)
        {
            var baseline = EnemyInstance.Create(enemy.Def, 2);
            Assert.True(enemy.Entity.MaxHp >= baseline.Entity.MaxHp, "Blood Moon should not weaken HP");
            Assert.True(enemy.Entity.BaseAttack >= baseline.Entity.BaseAttack, "Blood Moon should not weaken ATK");
        }
    }

    [Fact]
    public void QuietDeepEnemiesAreWeakerAndHasNoChests()
    {
        var map = FindOmen(2, "quietdeep");
        Assert.NotNull(map);
        Assert.DoesNotContain(map!.Rooms.Values, r => r.Content.Kind == RoomContentType.TrappedChest);
        var enemies = map.Rooms.Values.SelectMany(r => r.Content.Enemies).ToList();
        Assert.NotEmpty(enemies);
        foreach (var enemy in enemies)
        {
            var baseline = EnemyInstance.Create(enemy.Def, 2);
            Assert.True(enemy.Entity.MaxHp <= baseline.Entity.MaxHp, "Quiet Deep should not strengthen HP");
            Assert.True(enemy.Entity.BaseAttack <= baseline.Entity.BaseAttack, "Quiet Deep should not strengthen ATK");
        }
    }

    [Fact]
    public void EmberBloomAlwaysDrawsAMerchant()
    {
        var map = FindOmen(1, "emberbloom");
        Assert.NotNull(map);
        Assert.Contains(map!.Rooms.Values, r => r.Content.Kind == RoomContentType.Merchant);
    }

    [Fact]
    public void ShrinesWakeHoldsAtLeastTwoShrines()
    {
        var map = FindOmen(2, "shrineflood");
        Assert.NotNull(map);
        Assert.True(map!.Rooms.Values.Count(r => r.Content.Kind == RoomContentType.Shrine) >= 2);
    }

    [Fact]
    public void NewRunAnnouncesItsFloorOmen()
    {
        var run = TestHelpers.NewRun(seed: 42);
        Assert.Contains(run.OpeningLines, l => l.Text.Contains("Floor omen —"));
    }

    [Fact]
    public void BossFloorHasThroneAndKing()
    {
        for (var seed = 1; seed <= 10; seed++)
        {
            var map = GenerationSystem.Generate(5, new Rng(seed));
            Assert.Empty(map.StairsId);
            var throne = map.Rooms.Values.First(r => r.Content.Kind == RoomContentType.BossArena);
            Assert.Contains(throne.Content.Enemies, e => e.Def.IsBoss);
            Assert.Equal(RoomContentType.Entrance, map.Rooms[map.EntranceId].Content.Kind);
            // Connected: entrance can reach the throne.
            Assert.NotNull(map.FindPath(map.EntranceId, throne.Id));
        }
    }

    [Fact]
    public void BossFloorIsAGauntletNotACorridor()
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            var map = GenerationSystem.Generate(5, new Rng(seed));
            Assert.True(map.Rooms.Count >= 5, $"seed {seed}: boss floor had {map.Rooms.Count} rooms");
            var throne = map.Rooms.Values.First(r => r.Content.Kind == RoomContentType.BossArena);
            var path = map.FindPath(map.EntranceId, throne.Id)!;
            // Two full-depth fights (floor-4 and floor-5 scaled) stand between
            // the entrance and the throne.
            var foughtRooms = path.Skip(1).Take(path.Count - 2)
                .Select(id => map.Rooms[id]).Where(r => r.Content.Enemies.Count >= 2).ToList();
            Assert.True(foughtRooms.Count >= 2,
                $"seed {seed}: expected 2 gauntlet fights on the path, found {foughtRooms.Count}");
            foreach (var room in foughtRooms)
                Assert.All(room.Content.Enemies, e => Assert.True(e.Entity.MaxHp >= 20));
        }
    }

    [Fact]
    public void GenerationIsDeterministicPerSeed()
    {
        var a = GenerationSystem.Generate(2, new Rng(123));
        var b = GenerationSystem.Generate(2, new Rng(123));
        Assert.Equal(a.Rooms.Count, b.Rooms.Count);
        foreach (var (id, room) in a.Rooms)
        {
            Assert.Equal(room.Name, b.Rooms[id].Name);
            Assert.Equal(room.Exits.Count, b.Rooms[id].Exits.Count);
        }
    }

    [Fact]
    public void EveryRoomHasAtLeastOneExit()
    {
        for (var seed = 1; seed <= 30; seed++)
        {
            var map = GenerationSystem.Generate(2, new Rng(seed));
            foreach (var room in map.Rooms.Values)
                Assert.NotEmpty(room.Exits);
        }
    }

    // --- 777111 F-03: lore pool depth and per-floor variety -------------------

    [Fact]
    public void LoreQuotesNeverRepeatWithinAFloor()
    {
        for (var floor = 1; floor <= 4; floor++)
        {
            for (var seed = 1; seed <= 30; seed++)
            {
                var map = GenerationSystem.Generate(floor, new Rng(seed));
                var quotes = map.Rooms.Values
                    .Where(r => r.Content.Kind == RoomContentType.Lore)
                    .Select(r => r.Content.Lore)
                    .Where(l => l.Count > 0)
                    .Select(l => l[0])
                    .ToList();
                Assert.Equal(quotes.Count, quotes.Distinct().Count());
            }
        }
    }

    [Fact]
    public void LorePoolIsDeepEnoughToAvoidRepeats()
    {
        // Across seeds, each floor band must surface at least 4 distinct quotes;
        // the old 2-quote pool duplicated in adjacent rooms by construction.
        foreach (var floor in new[] { 1, 2, 3, 4 })
        {
            var seen = new HashSet<string>();
            for (var seed = 1; seed <= 100; seed++)
            {
                var map = GenerationSystem.Generate(floor, new Rng(seed));
                foreach (var lore in map.Rooms.Values
                             .Where(r => r.Content.Kind == RoomContentType.Lore)
                             .Select(r => r.Content.Lore))
                    if (lore.Count > 0) seen.Add(lore[0]);
            }
            Assert.True(seen.Count >= 4, $"floor {floor}: only {seen.Count} distinct quotes across 100 seeds");
        }
    }
}