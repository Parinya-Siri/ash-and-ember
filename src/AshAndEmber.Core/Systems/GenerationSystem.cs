namespace AshAndEmber.Core;

/// <summary>Procedural floor generation: a connected region of rooms on a coarse grid.</summary>
public static class GenerationSystem
{
    private const int Cols = 6;
    private const int Rows = 4;

    private static readonly string[] RoomNames =
    {
        "Crumbled Cellar", "Flooded Passage", "Rat Warren", "Chapel of Dust", "Storage Nook",
        "Broken Alcove", "Weeping Hall", "Collapsed Stairwell", "Mold-Choked Vault", "Whispering Gallery",
        "Sunken Archive", "Bone-Chalked Grotto", "Toppled Bazaar", "Drowned Nave", "Ash-Silted Landing",
    };

    private static readonly string[] RoomDescriptions =
    {
        "Water drips somewhere in the dark. The counting never matches.",
        "Old shelves lie toppled like skeletons. Something was catalogued here once.",
        "The air tastes of soot and older prayers.",
        "Scratches mar the walls, all of them pointing up.",
        "A cold draft breathes through cracks you cannot see.",
        "The floor is paved with tiles shaped like kneeling figures.",
        "Someone chalked warnings here. The last ten have been crossed out.",
        "Your footsteps echo twice. The second echo is late.",
    };

    public static FloorMap Generate(int floor, Rng rng, int ngPlus = 0)
    {
        return floor >= 5 ? GenerateBossFloor(floor, rng, ngPlus) : GenerateRegularFloor(floor, rng, ngPlus);
    }

    private static FloorMap GenerateRegularFloor(int floor, Rng rng, int ngPlus)
    {
        // One omen per regular floor: a risk/reward twist baked into the floor.
        var omen = rng.Pick(OmensData.All);
        var hpBonus = omen.Id switch { "bloodmoon" => 1.10, "quietdeep" => 0.90, _ => 1.0 };
        var atkBonus = hpBonus;
        var monsterChance = omen.Id switch { "emberbloom" => 70, "shrineflood" => 65, "quietdeep" => 35, _ => 55 };
        var targetRooms = rng.NextInt(9, 13);
        var cells = new HashSet<(int Col, int Row)>();
        var start = (Col: rng.NextInt(0, Cols - 1), Row: rng.NextInt(0, Rows - 1));
        cells.Add(start);

        // Grow a connected region: always add a cell orthogonally adjacent to the region.
        var frontier = new List<(int Col, int Row)>();
        void AddFrontier((int Col, int Row) cell)
        {
            void TryAdd(int c, int r)
            {
                if (c >= 0 && c < Cols && r >= 0 && r < Rows && !cells.Contains((c, r)) && !frontier.Contains((c, r)))
                    frontier.Add((c, r));
            }
            TryAdd(cell.Col + 1, cell.Row);
            TryAdd(cell.Col - 1, cell.Row);
            TryAdd(cell.Col, cell.Row + 1);
            TryAdd(cell.Col, cell.Row - 1);
        }
        AddFrontier(start);

        while (cells.Count < targetRooms && frontier.Count > 0)
        {
            var idx = rng.NextInt(0, frontier.Count - 1);
            var cell = frontier[idx];
            frontier.RemoveAt(idx);
            if (cells.Contains(cell)) continue;
            cells.Add(cell);
            AddFrontier(cell);
        }

        var map = new FloorMap { Floor = floor, OmenId = omen.Id };
        var names = rng.Shuffled(RoomNames);
        var descs = rng.Shuffled(RoomDescriptions);
        var nameIdx = 0;
        var descIdx = 0;

        foreach (var (col, row) in cells)
        {
            var room = new Room
            {
                Id = $"{col},{row}",
                Col = col,
                Row = row,
                Name = names[nameIdx++ % names.Count],
                Description = descs[descIdx++ % descs.Count],
            };
            map.Rooms[room.Id] = room;
        }

        // Exits between orthogonally adjacent rooms.
        foreach (var room in map.Rooms.Values)
        {
            void Link(int dc, int dr, Direction dir)
            {
                var neighbor = map.RoomAt(room.Col + dc, room.Row + dr);
                if (neighbor is not null)
                {
                    room.Exits[dir] = neighbor.Id;
                    if (!neighbor.Exits.ContainsKey(Opposite(dir))) neighbor.Exits[Opposite(dir)] = room.Id;
                }
            }
            Link(0, -1, Direction.North);
            Link(0, 1, Direction.South);
            Link(1, 0, Direction.East);
            Link(-1, 0, Direction.West);
        }

        map.EntranceId = start.Col + "," + start.Row;
        map.Rooms[map.EntranceId].Content.Kind = RoomContentType.Entrance;

        // Stairs = farthest room from entrance (BFS distance).
        var distances = BfsDistances(map, map.EntranceId);
        var stairsId = distances.OrderByDescending(kv => kv.Value).First().Key;
        map.StairsId = stairsId;
        map.Rooms[stairsId].Content.Kind = RoomContentType.Stairs;

        // Content assignment.
        var assignable = map.Rooms.Keys.Where(id => id != map.EntranceId && id != stairsId).ToList();
        assignable = rng.Shuffled(assignable);
        var cursor = 0;

        string Take() => cursor < assignable.Count ? assignable[cursor++] : "";

        // Merchant (floors 2+; Ember Bloom always draws one).
        if (omen.Id == "emberbloom" || (floor >= 2 && rng.Chance(70)))
        {
            var id = Take();
            if (id.Length > 0)
            {
                map.Rooms[id].Content.Kind = RoomContentType.Merchant;
                map.Rooms[id].Content.MerchantStock = LootSystem.MerchantStock(floor, rng);
            }
        }

        // Shrines (The Shrines Wake: 2-3 instead of 1-2).
        var shrineCount = omen.Id == "shrineflood"
            ? 2 + (rng.Chance(50) ? 1 : 0)
            : 1 + (rng.Chance(40) ? 1 : 0);
        for (var i = 0; i < shrineCount; i++)
        {
            var id = Take();
            if (id.Length == 0) break;
            map.Rooms[id].Content.Kind = RoomContentType.Shrine;
            map.Rooms[id].Content.ShrineId = rng.Pick(ShrinesData.All).Id;
        }

        // Lore stones. Quotes are drawn from the floor band without repeating
        // within one floor (777111 F-03: the old 2-quote pool duplicated in
        // adjacent rooms).
        var loreCount = rng.NextInt(1, 2);
        var usedLore = new HashSet<string>();
        for (var i = 0; i < loreCount; i++)
        {
            var id = Take();
            if (id.Length == 0) break;
            map.Rooms[id].Content.Kind = RoomContentType.Lore;
            map.Rooms[id].Content.Lore = GenerateLore(floor, rng, usedLore);
        }

        // Trapped chests (none under the Quiet Deep — safety, no upside).
        var chestCount = omen.Id == "quietdeep" ? 0 : rng.NextInt(1, 2);
        for (var i = 0; i < chestCount; i++)
        {
            var id = Take();
            if (id.Length == 0) break;
            map.Rooms[id].Content.Kind = RoomContentType.TrappedChest;
        }

        // Lair (floors 3-4): a mini-boss makes its home here and its hoard pays
        // for the trouble. Never under the Quiet Deep — that omen promised safety.
        if ((floor == 3 || floor == 4) && omen.Id != "quietdeep" && rng.Chance(60))
        {
            var id = Take();
            if (id.Length > 0)
            {
                var lair = map.Rooms[id];
                var mini = EnemiesData.MiniBossForFloor(floor, rng);
                lair.Content.Kind = RoomContentType.Lair;
                lair.Name = $"{mini.Name}'s Lair";
                lair.Description = "The air is thick and still. Everything here was once someone who came through.";
                lair.Content.Enemies.Add(EnemyInstance.Create(mini, floor, ngPlus, hpBonus, atkBonus));
            }
        }

        // Loot caches (Blood Moon: one extra; Ember Bloom: generated a floor deeper).
        var lootCount = Math.Max(1, assignable.Count / 4) + (omen.Id == "bloodmoon" ? 1 : 0);
        for (var i = 0; i < lootCount; i++)
        {
            var id = Take();
            if (id.Length == 0) break;
            map.Rooms[id].Content.Kind = RoomContentType.Loot;
            map.Rooms[id].Content.Loot = LootSystem.CachedLoot(omen.Id == "emberbloom" ? floor + 1 : floor, rng);
            map.Rooms[id].Content.LootGold = rng.NextInt(5, 12) + floor * 2;
        }

        // Monsters fill much of what remains (density depends on the omen).
        foreach (var id in assignable.Skip(cursor))
        {
            if (rng.Chance(monsterChance))
            {
                map.Rooms[id].Content.Kind = RoomContentType.Monsters;
                foreach (var def in EnemiesData.EncounterForFloor(floor, rng))
                    map.Rooms[id].Content.Enemies.Add(EnemyInstance.Create(def, floor, ngPlus, hpBonus, atkBonus));
            }
            else
            {
                map.Rooms[id].Content.Kind = RoomContentType.Empty;
            }
        }

        // The stairs are never free: an elite guards floors 3-4, and a pair of
        // floor-scaled enemies guards floors 1-2. Descending always costs a fight,
        // so a run cannot drift to the throne untested.
        if (floor >= 3 && floor <= 4)
        {
            var elite = EnemiesData.EliteForFloor(floor, rng);
            map.Rooms[stairsId].Content.Enemies.Add(EnemyInstance.Create(elite, floor, ngPlus, hpBonus, atkBonus));
        }
        else if (floor < 3)
        {
            foreach (var def in EnemiesData.EncounterForFloor(floor, rng))
                map.Rooms[stairsId].Content.Enemies.Add(EnemyInstance.Create(def, floor, ngPlus, hpBonus, atkBonus));
            // EncounterForFloor can return a single enemy on floor 1; top it up to a pair.
            if (map.Rooms[stairsId].Content.Enemies.Count < 2)
            {
                var extra = EnemiesData.EncounterForFloor(floor, rng).First();
                map.Rooms[stairsId].Content.Enemies.Add(EnemyInstance.Create(extra, floor, ngPlus, hpBonus, atkBonus));
            }
        }

        AssignSlots(map);
        return map;
    }

    /// <summary>Give each room's enemies stable combat slots (1-based, in spawn
    /// order) so numeric targeting survives other enemies dying.</summary>
    private static void AssignSlots(FloorMap map)
    {
        foreach (var room in map.Rooms.Values)
            for (var i = 0; i < room.Content.Enemies.Count; i++)
                room.Content.Enemies[i].Slot = i + 1;
    }

    private static FloorMap GenerateBossFloor(int floor, Rng rng, int ngPlus)
    {
        // A gauntlet, not a corridor: entrance -> floor-4 monsters -> loot cache
        // -> floor-5 monsters -> throne. Reaching the King requires surviving
        // two full-depth fights first, so a fresh run cannot stumble into him.
        var map = new FloorMap { Floor = 5 };
        var row = rng.NextInt(0, Rows - 1);
        var startCol = rng.NextInt(0, Cols - 5);

        void AddRoom(int col, RoomContentType kind)
        {
            var room = new Room
            {
                Id = $"{col},{row}",
                Col = col,
                Row = row,
                Name = kind == RoomContentType.BossArena ? "The Ashen Throne" : "Hall of Cinders",
                Description = kind == RoomContentType.BossArena
                    ? "A throne of fused bones under a crown of living ember. The Ashen King waits, and has always been waiting."
                    : "Heat rolls off the walls in waves. The corridor ahead is scrubbed clean of dust, as if by footsteps.",
                Content = new RoomContent { Kind = kind },
            };
            map.Rooms[room.Id] = room;
        }

        AddRoom(startCol, RoomContentType.Entrance);
        AddRoom(startCol + 1, RoomContentType.Monsters);
        AddRoom(startCol + 2, RoomContentType.Loot);
        AddRoom(startCol + 3, RoomContentType.Monsters);
        AddRoom(startCol + 4, RoomContentType.BossArena);
        map.EntranceId = $"{startCol},{row}";

        // Link linearly.
        for (var col = startCol; col < startCol + 4; col++)
        {
            var a = map.Rooms[$"{col},{row}"];
            var b = map.Rooms[$"{col + 1},{row}"];
            a.Exits[Direction.East] = b.Id;
            b.Exits[Direction.West] = a.Id;
        }

        // First gauntlet room: two floor-4 enemies.
        var deepPool = EnemiesData.All
            .Where(e => e.MinFloor <= 4 && e.MaxFloor >= 4 && !e.IsElite && !e.IsBoss)
            .ToList();
        for (var i = 0; i < 2; i++)
        {
            map.Rooms[$"{startCol + 1},{row}"].Content.Enemies
                .Add(EnemyInstance.Create(rng.Pick(deepPool), 4, ngPlus));
        }

        // Loot cache between the fights: a chance to catch your breath and re-equip.
        var lootRoom = map.Rooms[$"{startCol + 2},{row}"];
        lootRoom.Content.Loot = LootSystem.CachedLoot(5, rng);
        lootRoom.Content.LootGold = rng.NextInt(8, 20) + 5 * 2;

        // Final gauntlet room: two floor-5 enemies. This is the true gate.
        var apexPool = EnemiesData.All
            .Where(e => e.MinFloor <= 5 && e.MaxFloor >= 5 && !e.IsElite && !e.IsBoss)
            .ToList();
        for (var i = 0; i < 2; i++)
        {
            map.Rooms[$"{startCol + 3},{row}"].Content.Enemies
                .Add(EnemyInstance.Create(rng.Pick(apexPool), 5, ngPlus));
        }

        // The boss.
        map.Rooms[$"{startCol + 4},{row}"].Content.Enemies.Add(EnemyInstance.Create(EnemiesData.AshenKing, 5, ngPlus));

        AssignSlots(map);
        return map;
    }

    /// <summary>One lore quote for a lore room, drawn from the floor's band.
    /// <paramref name="used"/> tracks quotes already drawn on this floor so a
    /// floor never repeats a line (777111 F-03); when the band is exhausted the
    /// full pool is allowed again.</summary>
    private static List<string> GenerateLore(int floor, Rng rng, HashSet<string> used)
    {
        var lines = floor switch
        {
            1 => new[]
            {
                "\"The King was merciful once. He burned the surface world to keep it warm, they said. Then the warm stopped being enough.\"",
                "\"Day one underground. Rations for six. I count five shadows but only four of us.\"",
                "\"They say the first miners kept singing to keep the dark polite. Nobody sings anymore. The dark learned it never worked.\"",
                "\"My sister swears the ember speaks in her mother's voice. I say it is hungry, and wearing a familiar mouth.\"",
                "\"Rule one of the descent: never trust a light that casts no shadow. Rule two: there is no rule two.\"",
            },
            2 => new[]
            {
                "\"The cult does not worship the ember. They worship what the ember left behind: the hunger.\"",
                "\"We sealed the lower gates with bone and silence. The silence is losing.\"",
                "\"The map-makers guild charged triple for floors below the third. Cheaper than the funerals, they said. No one laughed.\"",
                "\"I heard the cult chanting at dawn once. There is no dawn here. It was the ventilation, probably. Probably.\"",
                "\"Someone has been counting our footsteps behind us. The count matches ours exactly — except when it doesn't.\"",
            },
            3 => new[]
            {
                "\"It walks the halls at midday-never, there is no midday here-and its footsteps are yours.\"",
                "\"Three candles lit for the King. He blew them out with a breath I felt in my teeth.\"",
                "\"The archive burned itself to stay warm, the keeper told us. She was the only one not looking for the matches.\"",
                "\"We buried the expedition's gold behind the third stair. The stair is gone. The gold, I suspect, is not.\"",
                "\"Do not polish the mirrors in the deep halls. What they reflect arrives a moment late, and it is always closer.\"",
            },
            _ => new[]
            {
                "\"The last map-maker said the dungeon had no bottom. He was right. He kept mapping anyway.\"",
                "\"If you read this, you are already deep enough that going back is a story, not a plan.\"",
                "\"The King was a man once. They kept his throne room cold enough to prove it. Nothing here is cold anymore.\"",
                "\"We took a vote on whether to descend or turn back. The dungeon carried the motion. Unanimous.\"",
                "\"If you are reading this by torchlight, pack spare oil. If you are reading this by ember-light, run.\"",
            },
        };
        var fresh = lines.Where(l => !used.Contains(l)).ToList();
        var line = rng.Pick(fresh.Count > 0 ? fresh : lines.ToList());
        used.Add(line);
        return new List<string> { line };
    }

    private static Dictionary<string, int> BfsDistances(FloorMap map, string fromId)
    {
        var distances = new Dictionary<string, int> { [fromId] = 0 };
        var queue = new Queue<string>();
        queue.Enqueue(fromId);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var next in map.Rooms[current].Exits.Values)
            {
                if (!distances.ContainsKey(next))
                {
                    distances[next] = distances[current] + 1;
                    queue.Enqueue(next);
                }
            }
        }
        return distances;
    }

    public static Direction Opposite(Direction dir) => dir switch
    {
        Direction.North => Direction.South,
        Direction.South => Direction.North,
        Direction.East => Direction.West,
        Direction.West => Direction.East,
        _ => dir,
    };
}