namespace AshAndEmber.Core;

/// <summary>
/// Headless game engine for a single run. Accepts raw command text and returns output lines.
/// The CLI is a thin shell over this class; the simulation bot uses the exact same interface.
/// </summary>
public sealed class RunController
{
    public RunState State { get; }
    public List<Line> OpeningLines { get; } = new();

    private readonly MetaState _meta;
    private readonly Rng _rng;
    private readonly List<Line> _log = new();

    public RunController(MetaState meta, int seed, int startFloor)
    {
        _meta = meta;
        _rng = new Rng(seed);
        State = BuildNewRun(meta, seed, startFloor);
        DescribeArrival();
    }

    public RunController(MetaState meta, RunState loaded)
    {
        _meta = meta;
        // Resume mid-sequence when a saved RNG position exists; old saves (0) re-seed.
        _rng = loaded.RngState != 0
            ? new Rng(loaded.Seed, unchecked((ulong)loaded.RngState))
            : new Rng(loaded.Seed);
        State = loaded;
        OpeningLines.Add(new Line("You pick your way back into the dark, exactly where you left off.", LineKind.Flavor));
        OpeningLines.AddRange(Look());
    }

    private static RunState BuildNewRun(MetaState meta, int seed, int startFloor)
    {
        var cls = ClassesData.Get(meta.SelectedClassId);
        var run = new RunState
        {
            Seed = seed,
            StartFloor = startFloor,
            Floor = startFloor,
            NgPlus = meta.NgPlus,
        };

        var player = run.Player;
        player.ClassId = cls.Id;
        // One milestone makes investment feel like a step, not a drip: Might
        // rank 4 grants a bonus ATK on top of the per-rank gain.
        player.BaseHp = cls.BaseHp + 4 * meta.Rank(UpgradesData.Vigor.Id);
        player.BaseAttack = cls.BaseAttack + meta.Rank(UpgradesData.Might.Id)
            + (meta.Rank(UpgradesData.Might.Id) >= 4 ? 1 : 0);
        player.BaseDefense = cls.BaseDefense + meta.Rank(UpgradesData.Ward.Id);
        player.BaseCrit = cls.CritChance + 2 * meta.Rank(UpgradesData.Fortune.Id);
        player.Entity.Name = "You";
        player.Entity.MaxHp = player.BaseHp;
        player.Entity.Hp = player.BaseHp;
        player.Entity.BaseAttack = player.BaseAttack;
        player.Entity.BaseDefense = player.BaseDefense;
        player.Entity.CritChance = player.BaseCrit;
        player.Mana = cls.Resource == ResourceKind.Mana ? 1 : 0;

        var (weapon, armor) = ItemsData.StartingGear(cls.Id);
        player.Weapon = weapon;
        player.Armor = armor;
        player.Inventory.Add(ItemsData.HealingPotion());
        if (meta.Rank(UpgradesData.HeadStart.Id) > 0)
            player.Inventory.Add(ItemsData.HealingPotion());

        // One random boon per descent — the run opens differently every time.
        run.BoonId = new Rng(seed + 7919).Pick(BoonsData.All).Id;
        switch (run.BoonId)
        {
            case "warbanner": player.BaseAttack += 1; break;
            case "ironhide": player.BaseDefense += 1; break;
            case "emberflask": player.Inventory.Add(ItemsData.HealingPotion()); break;
            case "keeneye": player.BaseCrit += 4; break;
        }

        RecalculateStats(run);

        run.Map = GenerationSystem.Generate(startFloor, new Rng(seed), meta.NgPlus);
        run.CurrentRoomId = run.Map.EntranceId;
        run.Map.Rooms[run.CurrentRoomId].Visited = true;
        run.VisitedRoomIds.Add(run.CurrentRoomId);
        run.Gold = 10;

        // NG+ twist: the Depths remember you. Each cycle adds a scar — a
        // run-start drawback with compensation — so deeper cycles open
        // differently from the start, not just with tougher enemies.
        var scar = ScarsData.ForCycle(meta.NgPlus);
        if (scar is not null)
        {
            run.ScarId = scar.Id;
            switch (scar.Id)
            {
                case "bloodied":
                    player.BaseAttack += 2;
                    run.Gold += 20;
                    break;
                case "cursedinheritance":
                    player.Inventory.Add(ItemsData.MakeCursed(new Rng(seed + 104729), 1));
                    run.Gold += 15;
                    break;
                case "emberdebt":
                    player.BaseAttack += 2;
                    player.BaseDefense += 1;
                    run.Gold = 0;
                    break;
            }
            if (scar.Id is "bloodied" or "emberdebt") RecalculateStats(run);
            // Bloodied's 60% start applies once final max HP is known.
            if (scar.Id == "bloodied")
                player.Entity.Hp = Math.Max(1, (int)Math.Round(player.Entity.MaxHp * 0.6));
        }
        return run;
    }

    /// <summary>Recompute player stats from class base + upgrades + gear. Call after any equipment change.</summary>
    public static void RecalculateStats(RunState run)
    {
        var p = run.Player;
        var hp = p.BaseHp;
        var atk = p.BaseAttack;
        var def = p.BaseDefense;
        var crit = p.BaseCrit;
        foreach (var item in p.Equipped)
        {
            if (item.Mods.TryGetValue(StatMod.MaxHp, out var mhp)) hp += mhp;
            if (item.Mods.TryGetValue(StatMod.Attack, out var matk)) atk += matk;
            if (item.Mods.TryGetValue(StatMod.Defense, out var mdef)) def += mdef;
            if (item.Mods.TryGetValue(StatMod.CritChance, out var mcrit)) crit += mcrit;
        }
        p.Entity.MaxHp = Math.Max(1, hp);
        p.Entity.BaseAttack = Math.Max(0, atk);
        p.Entity.BaseDefense = Math.Max(0, def);
        p.Entity.CritChance = Math.Max(0, crit);
        if (p.Entity.Hp > p.Entity.MaxHp) p.Entity.Hp = p.Entity.MaxHp;
    }

    /// <summary>777111 F-01: render a name with exactly one leading article. Names that
    /// already carry one ("The Ashen King") are used as-is instead of being doubled
    /// ("the The Ashen King"). Pass <paramref name="sentenceStart"/> when the article
    /// opens a sentence (capital "The").</summary>
    public static string WithArticle(string name, bool sentenceStart = false)
        => name.StartsWith("The ", StringComparison.OrdinalIgnoreCase)
            ? name
            : (sentenceStart ? "The " : "the ") + name;

    private Room CurrentRoom => State.Map.Room(State.CurrentRoomId);

    private List<EnemyInstance> LiveEnemies => CurrentRoom.Content.Enemies.Where(e => e.Entity.Alive).ToList();

    // ------------------------------------------------------------------
    // Command entry point
    // ------------------------------------------------------------------

    public List<Line> Execute(string raw)
    {
        var lines = ExecuteCore(raw);
        // Persist RNG position so a resumed run continues this exact sequence.
        State.RngState = unchecked((long)_rng.State);
        return lines;
    }

    private List<Line> ExecuteCore(string raw)
    {
        _log.Clear();
        var input = (raw ?? "").Trim();
        if (input.Length == 0) return _log;
        if (State.RunOver)
        {
            _log.Add(new Line(State.EndMessage, LineKind.Warning));
            _log.Add(new Line("The run is over. Return to the Sanctum.", LineKind.Info));
            return _log;
        }

        var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var verb = parts[0].ToLowerInvariant();
        var arg = parts.Length > 1 ? string.Join(' ', parts.Skip(1)).ToLowerInvariant() : "";

        switch (State.Context)
        {
            case RunContext.Combat:
                return CombatCommand(verb, arg);
            case RunContext.Shop:
                return ShopCommand(verb, arg);
            case RunContext.Shrine:
                return ShrineCommand(verb, arg);
            default:
                return DungeonCommand(verb, arg);
        }
    }

    private bool TryGlobal(string verb, string arg)
    {
        switch (verb)
        {
            case "help":
            case "?":
                _log.AddRange(HelpLines());
                return true;
            case "status":
            case "st":
                _log.AddRange(StatusLines());
                return true;
            case "inventory":
            case "inv":
            case "i":
                _log.AddRange(InventoryLines());
                return true;
            case "map":
                _log.AddRange(MapLines());
                return true;
            case "examine":
            case "x":
            case "inspect":
                _log.AddRange(ExamineLines(arg));
                return true;
            case "save":
                SaveSystem.SaveRun(State);
                _log.Add(new Line("The depths remember you. (Run saved.)", LineKind.Info));
                return true;
            case "brief":
                State.BriefMode = !State.BriefMode;
                _log.Add(new Line(State.BriefMode
                    ? "Brief mode on — moving no longer re-reads the room's description. (BRIEF to turn off.)"
                    : "Brief mode off — full room descriptions return.", LineKind.Info));
                return true;
            default:
                return false;
        }
    }

    // ------------------------------------------------------------------
    // Dungeon context
    // ------------------------------------------------------------------

    private List<Line> DungeonCommand(string verb, string arg)
    {
        if (TryGlobal(verb, arg)) return _log;

        // Bare direction words.
        var dir = ParseDirection(verb);
        if (dir is not null) return Move(dir.Value);
        if (verb is "go" or "move")
        {
            dir = ParseDirection(arg);
            if (dir is null && arg.Contains("down")) return GoDown();
            if (dir is null)
            {
                _log.Add(new Line("Go where? Try: north, south, east, west.", LineKind.Warning));
                return _log;
            }
            return Move(dir.Value);
        }

        switch (verb)
        {
            case "look":
            case "l":
                _log.AddRange(Look());
                return _log;

            case "down":
            case "stairs":
            case "descend":
                return GoDown();

            case "take":
            case "get":
            case "loot":
                return Take(arg);

            case "drop":
                return Drop(arg);

            case "rest":
                return Rest();

            case "talk":
                return Talk(arg);

            case "open":
                return OpenChest();

            case "leave":
                _log.Add(new Line("You leave it untouched. Some doors are better left unopened.", LineKind.Flavor));
                return _log;

            case "read":
                return ReadLore();

            case "use":
            case "drink":
                return UseConsumable(arg);

            case "equip":
                return Equip(arg);

            case "unequip":
                return Unequip(arg);

            default:
                _log.Add(new Line($"You can't '{verb}' here. Try HELP.", LineKind.Error));
                return _log;
        }
    }

    private static Direction? ParseDirection(string word) => word switch
    {
        "n" or "north" => Direction.North,
        "s" or "south" => Direction.South,
        "e" or "east" => Direction.East,
        "w" or "west" => Direction.West,
        _ => null,
    };

    private List<Line> Move(Direction dir)
    {
        var room = CurrentRoom;
        if (!room.Exits.TryGetValue(dir, out var nextId))
        {
            _log.Add(new Line("Solid rock. That way is blocked.", LineKind.Warning));
            return _log;
        }

        State.LastRoomId = State.CurrentRoomId;
        State.CurrentRoomId = nextId;
        var next = State.Map.Room(nextId);
        var firstVisit = !next.Visited;
        next.Visited = true;
        if (firstVisit) State.VisitedRoomIds.Add(nextId);

        _log.AddRange(Look(State.BriefMode));

        // Auto-encounters.
        if (LiveEnemies.Count > 0)
        {
            StartCombat();
        }
        else if (next.Content.Kind == RoomContentType.Shrine && !next.Content.Consumed)
        {
            EnterShrine();
        }
        return _log;
    }

    private List<Line> GoDown()
    {
        var room = CurrentRoom;
        if (room.Content.Kind != RoomContentType.Stairs)
        {
            _log.Add(new Line("There are no stairs here.", LineKind.Warning));
            return _log;
        }
        if (LiveEnemies.Count > 0)
        {
            _log.Add(new Line("The way down is barred. Something guards it.", LineKind.Warning));
            return _log;
        }
        Descend();
        return _log;
    }

    private void Descend()
    {
        State.Floor++;
        State.Map = GenerationSystem.Generate(State.Floor, _rng, State.NgPlus);
        State.CurrentRoomId = State.Map.EntranceId;
        State.Map.Rooms[State.CurrentRoomId].Visited = true;
        if (!State.VisitedRoomIds.Contains(State.CurrentRoomId)) State.VisitedRoomIds.Add(State.CurrentRoomId);
        State.LastRoomId = null;
        State.Context = RunContext.Dungeon;
        State.Combat = null;
        _log.Add(new Line($"You descend the stairs into floor {State.Floor}. The air grows heavier.", LineKind.Flavor));
        if (State.Map.OmenId.Length > 0)
        {
            var omen = OmensData.Get(State.Map.OmenId);
            _log.Add(new Line($"Floor omen — {omen.Name}: {omen.Description}", LineKind.Warning));
        }
        _log.AddRange(Look());
        if (LiveEnemies.Count > 0) StartCombat();
    }

    private List<Line> Take(string arg)
    {
        var content = CurrentRoom.Content;
        if (content.Kind != RoomContentType.Loot || content.Consumed || content.Loot.Count == 0)
        {
            _log.Add(new Line("There is nothing here to take.", LineKind.Warning));
            return _log;
        }

        if (string.IsNullOrWhiteSpace(arg) || arg is "all" or "everything")
        {
            var goldMult = 1.0 + 0.05 * _meta.Rank(UpgradesData.Fortune.Id);
            foreach (var item in content.Loot) State.Player.Inventory.Add(item);
            var gold = (int)Math.Round(content.LootGold * goldMult);
            State.Gold += gold;
            _log.Add(new Line($"You take everything: {content.Loot.Count} item(s) and {gold} gold.", LineKind.Reward));
            content.Loot.Clear();
            content.Consumed = true;
            return _log;
        }

        var match = content.Loot.FirstOrDefault(i => i.Name.ToLowerInvariant().Contains(arg));
        if (match is null)
        {
            _log.Add(new Line($"You don't see '{arg}' here.", LineKind.Warning));
            return _log;
        }
        content.Loot.Remove(match);
        State.Player.Inventory.Add(match);
        _log.Add(new Line($"You take the {match.Name}.", LineKind.Reward));
        if (content.Loot.Count == 0) content.Consumed = true;
        return _log;
    }

    private List<Line> Drop(string arg)
    {
        if (State.Context == RunContext.Combat)
        {
            _log.Add(new Line("Not while you're fighting!", LineKind.Warning));
            return _log;
        }
        var (item, ambiguous) = FindInventoryItem(arg);
        if (item is null)
        {
            if (!ambiguous) _log.Add(new Line("You're not carrying that.", LineKind.Warning));
            return _log;
        }
        State.Player.Inventory.Remove(item);
        _log.Add(new Line($"You drop the {item.Name}. It clatters once, then is silent.", LineKind.Flavor));
        return _log;
    }

    private List<Line> Rest()
    {
        // Resting is once per room: otherwise rest → ambush → flee is a free heal loop.
        var key = $"{State.Floor}:{State.CurrentRoomId}";
        if (State.RestedRoomKey == key)
        {
            _log.Add(new Line("You've already rested here. The cold wall gives nothing more.", LineKind.Warning));
            return _log;
        }
        State.RestedRoomKey = key;
        var healed = CombatSystem.Heal(State.Player.Entity, (int)Math.Round(State.Player.Entity.MaxHp * 0.25));
        _log.Add(new Line($"You rest against a cold wall. +{healed} HP.", LineKind.Heal));
        if (_rng.Chance(35))
        {
            _log.Add(new Line("Something heard you rest. Footsteps. Too many.", LineKind.Warning));
            // NOTE: do not overwrite Content.Kind — an ambush adds enemies but
            // must not erase the room's identity (stairs, shrine, merchant...).
            foreach (var def in EnemiesData.EncounterForFloor(State.Floor, _rng))
            {
                var ambush = EnemyInstance.Create(def, State.Floor, State.NgPlus);
                ambush.Slot = NextSlot();
                CurrentRoom.Content.Enemies.Add(ambush);
            }
            StartCombat();
        }
        return _log;
    }

    private List<Line> Talk(string arg)
    {
        var content = CurrentRoom.Content;
        if (content.Kind == RoomContentType.Merchant && !content.Consumed)
        {
            State.Context = RunContext.Shop;
            _log.AddRange(ShopFrontLines());
            return _log;
        }
        if (content.Kind == RoomContentType.Shrine && !content.Consumed)
        {
            EnterShrine();
            return _log;
        }
        _log.Add(new Line("No one here answers but the drips.", LineKind.Flavor));
        return _log;
    }

    private List<Line> OpenChest()
    {
        var content = CurrentRoom.Content;
        if (content.Kind != RoomContentType.TrappedChest || content.Consumed)
        {
            _log.Add(new Line("There is no chest to open.", LineKind.Warning));
            return _log;
        }
        content.Consumed = true;
        if (_rng.Chance(50))
        {
            var damage = _rng.NextInt(5, 9);
            CombatSystem.LoseHp(State.Player.Entity, damage);
            _log.Add(new Line($"The chest snaps! Needles bite your hands for {damage} damage.", LineKind.Damage));
            _log.Add(new Line("Inside: a few coins and a dead spider.", LineKind.Flavor));
            State.Gold += _rng.NextInt(3, 8);
        }
        else
        {
            _log.Add(new Line("The lock gives with a crack. Loot!", LineKind.Reward));
            content.Kind = RoomContentType.Loot;
            content.Loot = LootSystem.CachedLoot(State.Floor, _rng);
            content.LootGold = _rng.NextInt(8, 20) + State.Floor * 2;
            content.Consumed = false;
            _log.Add(new Line("Take what you want.", LineKind.Info));
        }
        if (!State.Player.Entity.Alive) EndRun(false, "Needles, of all things. The dungeon laughs.");
        return _log;
    }

    private List<Line> ReadLore()
    {
        var content = CurrentRoom.Content;
        if (content.Kind != RoomContentType.Lore || content.Consumed)
        {
            _log.Add(new Line("There is nothing to read here.", LineKind.Warning));
            return _log;
        }
        content.Consumed = true;
        foreach (var line in content.Lore)
            _log.Add(new Line(line, LineKind.Flavor));
        if (_rng.Chance(25))
        {
            State.Player.BaseHp += 2;
            RecalculateStats(State);
            var healed = CombatSystem.Heal(State.Player.Entity, 2);
            _log.Add(new Line(healed > 0
                ? $"The words settle into your bones. +2 max HP, restored {healed} HP."
                : "The words settle into your bones. +2 max HP.", LineKind.Reward));
        }
        return _log;
    }

    // ------------------------------------------------------------------
    // Items
    // ------------------------------------------------------------------

    /// <summary>
    /// Resolves an inventory argument to one item: numeric index first, then
    /// exact name (case-insensitive), then unique substring. B2 (playtest
    /// 2026-12-23): exact name beats a looser substring hit; same-named rolls
    /// prefer the better stats; several different names matching warns
    /// "Which one?" (like enemy targeting) and reports Ambiguous so callers
    /// skip their own not-carrying warning.
    /// </summary>
    private (Item? Item, bool Ambiguous) FindInventoryItem(string arg)
    {
        if (string.IsNullOrWhiteSpace(arg)) return (null, false);
        if (int.TryParse(arg, out var index) && index >= 1 && index <= State.Player.Inventory.Count)
            return (State.Player.Inventory[index - 1], false);

        var exact = State.Player.Inventory
            .Where(i => i.Name.Equals(arg, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (exact.Count > 0) return (BestOf(exact), false);

        var matches = State.Player.Inventory
            .Where(i => i.Name.Contains(arg, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (matches.Count == 1) return (matches[0], false);
        if (matches.Count > 1)
        {
            var names = matches.Select(m => m.Name).Distinct().ToList();
            if (names.Count == 1) return (BestOf(matches), false); // same item, better roll wins
            _log.Add(new Line($"Which one? ({string.Join(" / ", names)})", LineKind.Warning));
            return (null, true);
        }
        return (null, false);
    }

    /// <summary>Breaks ties between same-named items: higher total mods wins
    /// (an affix counts a little). Only used when the names are identical, so
    /// the items are always the same kind and the comparison is meaningful.</summary>
    private static Item BestOf(List<Item> items)
    {
        static int Score(Item i) => i.Mods.Values.Sum() + (i.Affix != AffixKind.None ? 2 : 0);
        return items.OrderByDescending(Score).First();
    }

    private List<Line> UseConsumable(string arg)
    {
        if (State.Context == RunContext.Combat)
        {
            // Allowed in combat: using an item consumes the turn.
        }

        var (item, ambiguous) = FindInventoryItem(arg);
        if (item is null)
        {
            if (!ambiguous) _log.Add(new Line("You can't use that.", LineKind.Warning));
            return _log;
        }
        if (item.Kind != ItemKind.Consumable || item.Consumable is null)
        {
            _log.Add(new Line("You can't use that.", LineKind.Warning));
            return _log;
        }

        var p = State.Player;
        switch (item.Consumable.Value)
        {
            case ConsumableKind.HealingPotion:
            case ConsumableKind.GreaterHealing:
                var alchemy = 1.0 + 0.25 * _meta.Rank(UpgradesData.Alchemy.Id);
                var heal = CombatSystem.Heal(p.Entity, (int)Math.Round(item.Power * alchemy));
                _log.Add(new Line($"You drink the {item.Name}. +{heal} HP.", LineKind.Heal));
                break;
            case ConsumableKind.StrengthElixir:
                p.BaseAttack += item.Power;
                RecalculateStats(State);
                _log.Add(new Line($"Fire in the veins. Permanently +{item.Power} ATK this run.", LineKind.Reward));
                break;
            case ConsumableKind.Curseling:
                var cursed = p.Equipped.FirstOrDefault(i => i.Cursed);
                if (cursed is null)
                {
                    _log.Add(new Line("No curse clings to you. The hook clicks uselessly.", LineKind.Info));
                    return _log;
                }
                cursed.Cursed = false;
                RecalculateStats(State);
                _log.Add(new Line($"The {cursed.Name} hisses, spits, and goes quiet. The curse is lifted.", LineKind.Reward));
                break;
            case ConsumableKind.TeleportScroll:
                if (State.Context == RunContext.Combat)
                {
                    _log.Add(new Line("The fold of space snaps shut mid-swing. Not now.", LineKind.Warning));
                    return _log;
                }
                if (State.Floor >= 5)
                {
                    _log.Add(new Line("The ash repels such magic. The King's floor will not be skipped.", LineKind.Warning));
                    return _log;
                }
                _log.Add(new Line("The world folds like paper.", LineKind.Flavor));
                Descend();
                break;
            case ConsumableKind.RegenDraught:
                p.Entity.AddStatus(StatusKind.Regen, item.Power, item.Power);
                var whenBlades = State.Context == RunContext.Combat
                    ? ""
                    : " It will matter when blades do.";
                _log.Add(new Line($"Dew mist fills your lungs. Regen x{item.Power} for {item.Power} round(s).{whenBlades}", LineKind.Heal));
                break;
        }

        p.Inventory.Remove(item);
        if (State.Context == RunContext.Combat)
            AfterPlayerAction();
        return _log;
    }

    private List<Line> Equip(string arg)
    {
        var (item, ambiguous) = FindInventoryItem(arg);
        if (item is null)
        {
            if (!ambiguous) _log.Add(new Line("You can't equip that.", LineKind.Warning));
            return _log;
        }
        if (item.Kind == ItemKind.Consumable)
        {
            _log.Add(new Line("You can't equip that.", LineKind.Warning));
            return _log;
        }

        var p = State.Player;
        var current = item.Kind switch
        {
            ItemKind.Weapon => p.Weapon,
            ItemKind.Armor => p.Armor,
            _ => p.Trinket,
        };
        if (current is { Cursed: true })
        {
            _log.Add(new Line($"The curse on your {current.Name} clings. Only a Curseling can lift it — nothing will replace it until then.", LineKind.Warning));
            return _log;
        }

        p.Inventory.Remove(item);
        switch (item.Kind)
        {
            case ItemKind.Weapon:
                p.Weapon = item;
                break;
            case ItemKind.Armor:
                p.Armor = item;
                break;
            default:
                p.Trinket = item;
                break;
        }
        if (current is not null) p.Inventory.Add(current);
        RecalculateStats(State);
        _log.Add(new Line($"You equip the {item.Name} ({item.ShortSummary()}).", LineKind.Info));
        return _log;
    }

    private List<Line> Unequip(string arg)
    {
        var p = State.Player;
        Item? item = arg switch
        {
            "weapon" => p.Weapon,
            "armor" => p.Armor,
            "trinket" => p.Trinket,
            _ => null,
        };
        if (item is null)
        {
            _log.Add(new Line("Unequip what? Try: weapon, armor, trinket.", LineKind.Warning));
            return _log;
        }
        if (item.Cursed)
        {
            _log.Add(new Line($"The {item.Name} is cursed. It will not come off until it is purged.", LineKind.Warning));
            return _log;
        }
        switch (arg)
        {
            case "weapon": p.Weapon = null; break;
            case "armor": p.Armor = null; break;
            case "trinket": p.Trinket = null; break;
        }
        p.Inventory.Add(item);
        RecalculateStats(State);
        _log.Add(new Line($"You remove the {item.Name}.", LineKind.Info));
        return _log;
    }

    // ------------------------------------------------------------------
    // Combat
    // ------------------------------------------------------------------

    private void StartCombat()
    {
        State.Context = RunContext.Combat;
        State.Combat = new CombatState();
        _lastAttackTarget = null; // fresh fight: nothing to repeat yet
        _log.Add(new Line("COMBAT", LineKind.Warning));
        _log.AddRange(CombatantLines());
        _log.Add(new Line("Attack (by number or name), use an ability, Defend, or flee. (HELP for commands.)", LineKind.Info));
    }

    private List<Line> CombatantLines()
    {
        var lines = new List<Line>();
        var enemies = LiveEnemies.OrderBy(e => e.Slot).ToList();
        foreach (var enemy in enemies)
        {
            // Enemy statuses are shown too: a Veil on an enemy means your next
            // strike will pass through it, and that must be visible to plan around.
            var statuses = enemy.Entity.StatusSummary();
            lines.Add(new Line($"  [{enemy.Slot}] {enemy.Entity.Name} — {enemy.Entity.Hp}/{enemy.Entity.MaxHp} HP" +
                (enemy.IsElite ? " [ELITE]" : "") +
                (statuses != "none" ? $" [{statuses}]" : "") +
                $". {enemy.Def.Description}", LineKind.Combat));
        }
        foreach (var ally in State.Allies.Where(a => a.Alive))
            lines.Add(new Line($"  [ally] {ally.Name} — {ally.Hp}/{ally.MaxHp} HP", LineKind.Normal));
        // Your own resources at a glance, so combat decisions don't need STATUS.
        var me = State.Player;
        var resource = me.Class.Resource switch
        {
            ResourceKind.Combo => $" · Combo {me.Combo}/5",
            ResourceKind.Mana => $" · Mana {me.Mana}/{me.Class.ManaMax}",
            _ => "",
        };
        lines.Add(new Line($"  You — {me.Entity.Hp}/{me.Entity.MaxHp} HP" +
            (me.Entity.Block > 0 ? $" · {me.Entity.Block} Block" : "") + resource, LineKind.Normal));
        return lines;
    }

    private List<Line> CombatCommand(string verb, string arg)
    {
        if (verb is "flee" or "run") return Flee();
        if (TryGlobal(verb, arg))
        {
            return _log;
        }

        switch (verb)
        {
            case "attack":
            case "a":
            case "hit":
            case "kill":
                return PlayerAttack(arg);
            case "again":
            {
                if (_lastAttackTarget is null)
                {
                    _log.Add(new Line("You have not attacked yet.", LineKind.Warning));
                    return _log;
                }
                var last = _lastAttackTarget;
                if (!last.Entity.Alive || !LiveEnemies.Contains(last))
                {
                    _log.Add(new Line($"{WithArticle(last.Entity.Name, true)} has fallen — nothing left to repeat.", LineKind.Warning));
                    return _log;
                }
                return PlayerAttack(last);
            }
            case "look":
            case "l":
                _log.AddRange(CombatantLines());
                return _log;
            case "ability":
            case "cast":
                return PlayerAbility(arg);
            case "abilities":
            case "spells":
                _log.AddRange(AbilitiesLines());
                return _log;
            case "defend":
            case "def":
            case "block":
                return PlayerDefend();
            case "use":
            case "drink":
                return UseConsumable(arg); // uses the turn
            case "flee":
                return Flee();
            default:
                _log.Add(new Line($"You can't '{verb}' in combat. Try HELP.", LineKind.Error));
                return _log;
        }
    }

    private bool StunnedCheck()
    {
        var p = State.Player.Entity;
        if (p.HasStatus(StatusKind.Stun))
        {
            p.RemoveStatus(StatusKind.Stun);
            _log.Add(new Line("You are stunned and lose your action!", LineKind.Warning));
            AfterPlayerAction();
            return true;
        }
        return false;
    }

    /// <summary>Last target of a basic attack; "again" repeats it.</summary>
    private EnemyInstance? _lastAttackTarget;

    private List<Line> PlayerAttack(string targetArg)
    {
        if (StunnedCheck()) return _log;
        var enemies = LiveEnemies;
        if (enemies.Count == 0)
        {
            _log.Add(new Line("Nothing to attack.", LineKind.Warning));
            return _log;
        }

        var target = ResolveEnemyTarget(enemies, targetArg);
        if (target is null) return _log;
        return PlayerAttack(target);
    }

    private List<Line> PlayerAttack(EnemyInstance target)
    {
        // The "again" path lands here directly; when reached through the string
        // overload the stun check above already ran, making this a no-op.
        if (StunnedCheck()) return _log;
        _lastAttackTarget = target;

        var p = State.Player;
        var cls = p.Class;

        // Class basic-attack rules.
        double mult = 1.0;
        if (cls.Id == "hexblade")
        {
            mult = 1.35; // Blood Price passive
            if (p.Entity.Hp <= 1)
            {
                _log.Add(new Line("There is no blood left to give. Your arm refuses.", LineKind.Warning));
                return _log;
            }
            CombatSystem.LoseHp(p.Entity, 1);
            if (!p.Entity.Alive) { EndRun(false, "The blood pact collected its final price."); return _log; }
        }
        else if (cls.Id == "sytheblade")
        {
            mult = 0.9;
        }
        else if (cls.Id == "embermage")
        {
            mult = 0.8;
        }

        var result = CombatSystem.ResolveHit(p.Entity, target.Entity, mult, _rng);
        LogHit(p.Entity, target.Entity, result, "attack");

        if (cls.Id == "sytheblade" && result.Damage > 0)
        {
            p.Combo = Math.Min(5, p.Combo + 1);
            _log.Add(new Line($"Combo: {p.Combo}/5.", LineKind.Info));
        }

        ApplyWeaponAffixOnHit(p, target);
        HandleEnemyDeath(target);
        AfterPlayerAction();
        return _log;
    }

    private void ApplyWeaponAffixOnHit(PlayerState p, EnemyInstance target)
    {
        if (!target.Entity.Alive) return;
        if (p.HasWeaponAffix(AffixKind.Cinders))
        {
            target.Entity.AddStatus(StatusKind.Burn, 1, 2);
            _log.Add(new Line($"Cinders cling to {WithArticle(target.Entity.Name)}. (Burn applied.)", LineKind.Info));
        }
        else if (p.HasWeaponAffix(AffixKind.Venom))
        {
            target.Entity.AddStatus(StatusKind.Poison, 1, 2);
            _log.Add(new Line($"Venom seeps into {WithArticle(target.Entity.Name)}. (Poison applied.)", LineKind.Info));
        }
    }

    private List<Line> PlayerAbility(string arg)
    {
        if (StunnedCheck()) return _log;
        var p = State.Player;
        var cls = p.Class;
        if (cls.Abilities.Count == 0)
        {
            _log.Add(new Line("Your class has no abilities.", LineKind.Warning));
            return _log;
        }

        // "ABILITY <n|name> [target]" — the target (number or name) is optional
        // and only applies to damaging abilities; omitted means the first enemy.
        var ability = ResolveAbility(arg, out var targetArg);
        if (ability is null)
        {
            _log.Add(new Line("Which ability? Try: " + string.Join(", ", cls.Abilities.Select(a => a.Name.ToLowerInvariant())), LineKind.Warning));
            return _log;
        }

        // Resource gates.
        if (ability.ManaCost > p.Mana)
        {
            _log.Add(new Line($"Not enough mana ({p.Mana}/{ability.ManaCost}).", LineKind.Warning));
            return _log;
        }
        if (ability.MinCombo > 0 && p.Combo < ability.MinCombo)
        {
            _log.Add(new Line($"Not enough combo ({p.Combo}/{ability.MinCombo}).", LineKind.Warning));
            return _log;
        }
        if (ability.ComboCost > 0 && p.Combo < ability.ComboCost)
        {
            _log.Add(new Line($"Not enough combo ({p.Combo}/{ability.ComboCost}).", LineKind.Warning));
            return _log;
        }
        if (ability.Cooldown > 0 && State.Combat is not null
            && State.Combat.AbilityLastUsedRound.TryGetValue(ability.Id, out var lastUsed)
            && State.Combat.Round - lastUsed < ability.Cooldown)
        {
            var readyIn = ability.Cooldown - (State.Combat.Round - lastUsed);
            _log.Add(new Line($"The {ability.Name} is not ready yet ({readyIn} round(s)).", LineKind.Warning));
            return _log;
        }

        var hpCost = ability.HpCost;
        // Sanguine Circle is priced on max HP, not current: on current HP it
        // gets cheaper the more hurt you are, and can be chained 30→15→7→3→1.
        if (hpCost < 0) hpCost = (int)Math.Ceiling(p.Entity.MaxHp / 2.0);
        if (hpCost > 0 && p.Entity.Hp <= hpCost)
        {
            _log.Add(new Line($"You cannot pay {hpCost} HP — it would kill you. The pact waits.", LineKind.Warning));
            return _log;
        }

        var enemies = LiveEnemies;
        if (enemies.Count == 0)
        {
            _log.Add(new Line("No targets.", LineKind.Warning));
            return _log;
        }

        // Validate everything that can fail BEFORE paying any cost, so a
        // rejected ability never charges mana/combo/HP for nothing.
        if (ability.Effect == AbilityEffectKind.SummonSkeleton && State.Allies.Count >= 2)
        {
            _log.Add(new Line("The bones refuse to answer twice. (2 skeletons already stand.)", LineKind.Warning));
            return _log;
        }
        var needsTarget = ability.Effect is AbilityEffectKind.Damage
            or AbilityEffectKind.DamageWithStatus or AbilityEffectKind.HealAndDamage;
        EnemyInstance? target = null;
        if (needsTarget)
        {
            target = ResolveEnemyTarget(enemies, targetArg);
            if (target is null) return _log;
        }

        // Pay costs.
        p.Mana -= ability.ManaCost;
        if (ability.ConsumeAllCombo)
        {
            _lastSpentCombo = p.Combo; // Finisher scales off the combo just spent
            p.Combo = 0;
        }
        else if (ability.ComboCost > 0) p.Combo -= ability.ComboCost;
        if (hpCost > 0)
        {
            CombatSystem.LoseHp(p.Entity, hpCost);
            _log.Add(new Line($"The {ability.Name} costs {hpCost} HP.", LineKind.Damage));
            if (!p.Entity.Alive) { EndRun(false, "You paid the Grave Tithe one coin too many."); return _log; }
        }
        if (State.Combat is not null)
            State.Combat.AbilityLastUsedRound[ability.Id] = State.Combat.Round;

        switch (ability.Effect)
        {
            case AbilityEffectKind.Damage:
            {
                DealAbilityDamage(p, target!, ability, ability.Multiplier);
                break;
            }
            case AbilityEffectKind.DamageWithStatus:
            {
                var mult = ability.Multiplier;
                var result = DealAbilityDamage(p, target!, ability, mult);
                // B1 (playtest 2026-12-23): an evaded/veiled hit lands nothing —
                // no status, no block. Only a connecting hit afflicts and pays out.
                var landed = result is { Evaded: false, Veiled: false };
                if (landed && target!.Entity.Alive && ability.ApplyStatus is not null)
                {
                    target.Entity.AddStatus(ability.ApplyStatus.Value, ability.StatusStacks, ability.StatusDuration);
                    _log.Add(new Line($"{WithArticle(target.Entity.Name, true)} is afflicted. ({ability.ApplyStatus} x{ability.StatusStacks}, {ability.StatusDuration} turn(s))", LineKind.Info));
                }
                if (landed && ability.BlockAmount > 0)
                {
                    CombatSystem.GainBlock(p.Entity, ability.BlockAmount);
                    _log.Add(new Line($"You brace behind the shield. +{ability.BlockAmount} Block.", LineKind.Info));
                }
                break;
            }
            case AbilityEffectKind.DamageAll:
            {
                // Crimson Cascade: one wide arc, every living enemy.
                foreach (var foe in LiveEnemies.ToList())
                {
                    DealAbilityDamage(p, foe, ability, ability.Multiplier);
                    if (State.RunOver) break; // a killing blow ended the run
                }
                break;
            }
            case AbilityEffectKind.Heal:
            {
                var amount = ability.HealPercentMaxHp > 0
                    ? (int)Math.Round(p.Entity.MaxHp * ability.HealPercentMaxHp)
                    : ability.HealAmount;
                var healed = CombatSystem.Heal(p.Entity, amount);
                _log.Add(new Line($"You rally. +{healed} HP.", LineKind.Heal));
                break;
            }
            case AbilityEffectKind.HealAndDamage:
            {
                var result = CombatSystem.ResolveHit(p.Entity, target!.Entity, ability.Multiplier, _rng);
                LogHit(p.Entity, target!.Entity, result, ability.Name);
                if (result.HpLost > 0)
                {
                    var healed = CombatSystem.Heal(p.Entity, result.HpLost);
                    if (healed > 0) _log.Add(new Line($"You drink it in. +{healed} HP.", LineKind.Heal));
                }
                HandleEnemyDeath(target!);
                break;
            }
            case AbilityEffectKind.Block:
            {
                // Cinder Armor deepens with the dungeon: 8 block on floor 1,
                // 16 on floor 5, so it doesn't fade against deep enemies.
                var block = ability.BlockAmount + (State.Floor - 1) * 2;
                CombatSystem.GainBlock(p.Entity, block);
                _log.Add(new Line($"Embers wreath you. +{block} Block.", LineKind.Info));
                break;
            }
            case AbilityEffectKind.Veil:
            {
                p.Entity.AddStatus(StatusKind.Veil, 2, 99);
                _log.Add(new Line("You vanish into smoke. (Veil: dodge the next 2 attacks.)", LineKind.Info));
                break;
            }
            case AbilityEffectKind.SummonSkeleton:
            {
                var skeleton = new Entity
                {
                    Name = "Skeleton",
                    MaxHp = 10 + State.Floor * 2,
                    Hp = 10 + State.Floor * 2,
                    BaseAttack = 3 + State.Floor / 2,
                    BaseDefense = 0,
                };
                skeleton.AddStatus(StatusKind.Taunt, 1, 99);
                State.Allies.Add(skeleton);
                _log.Add(new Line($"You raise a skeleton ally! ({skeleton.Hp} HP, it draws attacks.)", LineKind.Reward));
                break;
            }
        }

        AfterPlayerAction();
        return _log;
    }

    /// <summary>
    /// Parse "ABILITY &lt;n|name&gt; [target]" into the ability plus the optional
    /// target remainder ("" when omitted). Accepts "ability 2 ghoul",
    /// "ability firebolt ghoul", and "ability fire bolt 2".
    /// </summary>
    private AbilityDef? ResolveAbility(string arg, out string targetArg)
    {
        targetArg = "";
        if (string.IsNullOrWhiteSpace(arg)) return null;
        var cls = State.Player.Class;
        var tokens = arg.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        // Numeric form: first token is the ability index, the rest is the target.
        if (int.TryParse(tokens[0], out var idx) && idx >= 1 && idx <= cls.Abilities.Count)
        {
            targetArg = string.Join(' ', tokens.Skip(1));
            return cls.Abilities[idx - 1];
        }

        // Name form: match the longest ability name that prefixes the input.
        foreach (var ability in cls.Abilities.OrderByDescending(a => a.Name.Length))
        {
            var nameTokens = ability.Name.ToLowerInvariant().Split(' ');
            if (tokens.Length >= nameTokens.Length &&
                tokens.Take(nameTokens.Length).SequenceEqual(nameTokens, StringComparer.OrdinalIgnoreCase))
            {
                targetArg = string.Join(' ', tokens.Skip(nameTokens.Length));
                return ability;
            }
            // Spaceless form: "firebolt", "shieldbash", ...
            var squashed = string.Concat(tokens.Take(2));
            if (squashed.Equals(ability.Name.Replace(" ", ""), StringComparison.OrdinalIgnoreCase))
            {
                targetArg = string.Join(' ', tokens.Skip(2));
                return ability;
            }
            if (tokens[0].Equals(ability.Name.Replace(" ", ""), StringComparison.OrdinalIgnoreCase))
            {
                targetArg = string.Join(' ', tokens.Skip(1));
                return ability;
            }
        }

        // Fallback: first word matches a squashed name or is a unique substring.
        var first = tokens[0];
        var bySquash = cls.Abilities.FirstOrDefault(a =>
            a.Name.Replace(" ", "").Equals(first, StringComparison.OrdinalIgnoreCase));
        if (bySquash is not null)
        {
            targetArg = string.Join(' ', tokens.Skip(1));
            return bySquash;
        }
        var bySubstring = cls.Abilities.Where(a =>
            a.Name.ToLowerInvariant().Replace(" ", "").Contains(first)).ToList();
        if (bySubstring.Count == 1)
        {
            targetArg = string.Join(' ', tokens.Skip(1));
            return bySubstring[0];
        }
        return null;
    }

    private CombatSystem.HitResult? DealAbilityDamage(PlayerState p, EnemyInstance target, AbilityDef ability, double mult)
    {
        // Finisher scales with the combo that was just spent.
        if (ability.Id == "finisher")
        {
            mult = 0.8 + 0.5 * _lastSpentCombo;
        }
        var result = CombatSystem.ResolveHit(p.Entity, target.Entity, mult, _rng);
        LogHit(p.Entity, target.Entity, result, ability.Name);
        if (ability.Id == "finisher" && !result.Evaded && !result.Veiled)
            _log.Add(new Line($"Finisher unleashed at {_lastSpentCombo} Combo — ×{mult:F1} damage!", LineKind.Reward));
        HandleEnemyDeath(target);
        return result;
    }

    private int _lastSpentCombo;

    private List<Line> PlayerDefend()
    {
        if (StunnedCheck()) return _log;
        var p = State.Player;
        var block = 5 + p.Class.DefendBlockBonus + (p.HasWeaponAffix(AffixKind.Aegis) ? 1 : 0);
        CombatSystem.GainBlock(p.Entity, block);
        _log.Add(new Line($"You brace behind your guard. +{block} Block.", LineKind.Info));
        AfterPlayerAction();
        return _log;
    }

    private List<Line> Flee()
    {
        var chance = State.Player.ClassId == "sytheblade" ? 65 : 50;
        if (_rng.Chance(chance))
        {
            _log.Add(new Line("You break away into the dark!", LineKind.Info));
            State.Context = RunContext.Dungeon;
            State.Combat = null;
            if (State.LastRoomId is not null)
            {
                State.CurrentRoomId = State.LastRoomId;
                State.LastRoomId = null;
                _log.Add(new Line("You slip into the previous room, heart hammering.", LineKind.Flavor));
                _log.AddRange(Look());
            }
            else
            {
                _log.Add(new Line("There is nowhere to run but deeper. You stay where you are, gasping.", LineKind.Flavor));
                AfterPlayerAction(); // staying put still costs the turn — no free flee spam
            }
        }
        else
        {
            _log.Add(new Line("You slip — they were too fast! You lose your footing!", LineKind.Warning));
            AfterPlayerAction();
        }
        return _log;
    }

    /// <summary>Next free combat slot in the current room (max live slot + 1).</summary>
    private int NextSlot() => CurrentRoom.Content.Enemies.Count == 0
        ? 1
        : CurrentRoom.Content.Enemies.Max(e => e.Slot) + 1;

    private EnemyInstance? ResolveEnemyTarget(List<EnemyInstance> enemies, string arg)
    {
        // No target: finish the wounded one first.
        if (string.IsNullOrWhiteSpace(arg)) return enemies.OrderBy(e => e.Entity.Hp).First();
        // Numeric targeting: "attack 2" hits the enemy wearing stable slot 2,
        // which survives other enemies dying (slots are never renumbered).
        if (int.TryParse(arg, out var slot))
            return enemies.FirstOrDefault(e => e.Slot == slot);
        var matches = enemies.Where(e => e.Entity.Name.ToLowerInvariant().Contains(arg)).ToList();
        if (matches.Count == 1) return matches[0];
        if (matches.Count > 1)
        {
            _log.Add(new Line($"Which one? ({string.Join(" / ", matches.Select(m => m.Entity.Name))})", LineKind.Warning));
            return null;
        }
        _log.Add(new Line($"You see no '{arg}' here.", LineKind.Warning));
        return null;
    }

    private void LogHit(Entity attacker, Entity target, CombatSystem.HitResult result, string action)
    {
        if (result.Evaded)
        {
            _log.Add(new Line($"Your {action} misses — {WithArticle(target.Name)} slips away!", LineKind.Info));
            return;
        }
        if (result.Veiled)
        {
            _log.Add(new Line($"Your {action} passes through smoke. {WithArticle(target.Name, true)} was never there.", LineKind.Info));
            return;
        }
        var critText = result.Crit ? " CRITICAL!" : "";
        var blockText = result.BlockAbsorbed > 0 ? $" ({result.BlockAbsorbed} blocked)" : "";
        _log.Add(new Line($"You hit {WithArticle(target.Name)} for {result.HpLost} damage{blockText}.{critText}",
            result.Crit ? LineKind.Reward : LineKind.Combat));
        if (attacker.IsPlayer && !target.IsPlayer)
        {
            // Track boss damage for Embers.
            if (target.Name == EnemiesData.AshenKing.Name)
                State.DamageToBoss += result.HpLost;
        }
    }

    private void HandleEnemyDeath(EnemyInstance enemy)
    {
        if (enemy.Entity.Alive) return;
        State.Kills++;
        CurrentRoom.Content.Enemies.Remove(enemy);
        var goldMult = 1.0 + 0.05 * _meta.Rank(UpgradesData.Fortune.Id);
        var gold = (int)Math.Round(LootSystem.EnemyGold(State.Floor, _rng) * goldMult);
        State.Gold += gold;
        _log.Add(new Line($"{WithArticle(enemy.Entity.Name, true)} falls! +{gold} gold.", LineKind.Reward));

        if (State.Player.HasWeaponAffix(AffixKind.Leech))
            CombatSystem.Heal(State.Player.Entity, 1);

        // Elites always drop: beating a stair-guard should visibly pay off.
        if (enemy.Def.IsElite || LootSystem.RollDrop(State.Floor, _rng))
        {
            var drop = LootSystem.GenerateItem(State.Floor, _rng);
            State.Player.Inventory.Add(drop);
            _log.Add(new Line($"It drops: {drop.Name} ({drop.ShortSummary()}).", LineKind.Reward));
        }

        // Mini-bosses pay a lair hoard on top of everything else.
        if (enemy.Def.IsMiniBoss)
        {
            var hoard = 12 + State.Floor * 4;
            State.Gold += hoard;
            var prize = LootSystem.GenerateItem(State.Floor + 1, _rng);
            State.Player.Inventory.Add(prize);
            _log.Add(new Line($"You ransack the lair: +{hoard} gold — and a {prize.Name} ({prize.ShortSummary()}) rolled up in a shroud.", LineKind.Reward));
        }

        if (enemy.Def.IsBoss)
        {
            EndRun(true, "The Ashen King kneels, crumbles, and is finally just ash. The dungeon exhales.");
        }
    }

    /// <summary>After the player acts: allies act, enemies act, round ends.</summary>
    private void AfterPlayerAction()
    {
        if (State.RunOver) return;

        // Allies (skeletons) act.
        foreach (var ally in State.Allies.ToList())
        {
            if (!ally.Alive) continue;
            AllyAct(ally);
            if (State.Player.Entity.Hp <= 0) break;
        }
        State.Allies.RemoveAll(a => !a.Alive);

        // Enemies act.
        var enemies = LiveEnemies;
        foreach (var enemy in enemies)
        {
            if (!enemy.Entity.Alive) continue;
            EnemyAct(enemy);
            if (State.Player.Entity.Hp <= 0) break;
        }

        if (State.Player.Entity.Hp <= 0)
        {
            EndRun(false, $"You fall on floor {State.Floor}. The dark closes over you like water.");
            return;
        }

        EndRound();
    }

    private void AllyAct(Entity ally)
    {
        ally.Block = 0;
        if (ally.HasStatus(StatusKind.Stun))
        {
            ally.RemoveStatus(StatusKind.Stun);
            return;
        }
        var enemies = LiveEnemies;
        if (enemies.Count == 0) return;
        var target = _rng.Pick(enemies);
        var result = CombatSystem.ResolveHit(ally, target.Entity, 1.0, _rng);
        if (!result.Evaded && !result.Veiled)
        {
            _log.Add(new Line($"Your skeleton rakes {WithArticle(target.Entity.Name)} for {result.HpLost}.", LineKind.Combat));
            HandleEnemyDeath(target);
        }
    }

    private void EnemyAct(EnemyInstance ei)
    {
        var e = ei.Entity;
        e.Block = 0;
        if (e.HasStatus(StatusKind.Stun))
        {
            e.RemoveStatus(StatusKind.Stun);
            _log.Add(new Line($"{WithArticle(e.Name, true)} is stunned and cannot act.", LineKind.Info));
            return;
        }

        var target = ChooseEnemyTarget(ei);
        var def = ei.Def;

        switch (def.Ai)
        {
            case AiTemplate.Defensive:
                if (ei.AiCounter % 3 == 0)
                {
                    var block = Math.Max(1, (int)Math.Round(e.EffectiveAttack * 0.8));
                    CombatSystem.GainBlock(e, block);
                    _log.Add(new Line($"{WithArticle(e.Name, true)} raises a guard. (+{block} Block)", LineKind.Info));
                }
                else EnemyStrike(ei, target, def.AttackMultiplier);
                break;

            case AiTemplate.Caster:
                var opener = def.OpenerStatus;
                if (ei.AiCounter == 0 && opener is not null && target is not null)
                {
                    target.AddStatus(opener.Value, def.OpenerStacks, def.OpenerDuration);
                    _log.Add(new Line($"{WithArticle(e.Name, true)} mutates — you feel {opener.Value.ToString().ToLowerInvariant()} creep over you.", LineKind.Warning));
                }
                else if (!ei.UsedHeal && e.Hp < e.MaxHp * 0.4)
                {
                    ei.UsedHeal = true;
                    var healed = CombatSystem.Heal(e, (int)Math.Round(e.MaxHp * 0.25));
                    _log.Add(new Line($"{WithArticle(e.Name, true)} knits its wounds (+{healed} HP).", LineKind.Warning));
                }
                else EnemyStrike(ei, target, def.AttackMultiplier);
                break;

            case AiTemplate.Boss:
                BossAct(ei, target);
                break;

            case AiTemplate.Skirmisher:
                // Hit-and-run: every third turn the skirmisher slips into the
                // shadows instead of striking (Veil = it dodges your next
                // attack). The rhythm is visible in the log and its status.
                if (ei.AiCounter % 3 == 2 && !e.HasStatus(StatusKind.Veil))
                {
                    e.AddStatus(StatusKind.Veil, 1, 99);
                    _log.Add(new Line($"{WithArticle(e.Name, true)} slips into the shadows. (Veil — your next strike will pass through.)", LineKind.Info));
                }
                else EnemyStrike(ei, target, def.AttackMultiplier);
                break;

            case AiTemplate.Summoner:
                // The cantor sings the dead awake: every third turn it calls in
                // a minion (up to SummonMax per fight), and only while the
                // fight has room — four living enemies is the hard cap.
                if (!string.IsNullOrEmpty(def.SummonId) && ei.AiCounter % 3 == 2
                    && ei.SummonsUsed < def.SummonMax && LiveEnemies.Count < 4)
                {
                    ei.SummonsUsed++;
                    var minion = EnemyInstance.Create(EnemiesData.Get(def.SummonId), State.Floor, State.NgPlus);
                    minion.Slot = NextSlot();
                    CurrentRoom.Content.Enemies.Add(minion);
                    _log.Add(new Line($"{WithArticle(e.Name, true)} sings — a {minion.Entity.Name} crawls out of the dark to answer!", LineKind.Warning));
                }
                else EnemyStrike(ei, target, def.AttackMultiplier);
                break;

            default: // Aggressive
                EnemyStrike(ei, target, def.AttackMultiplier);
                break;
        }
        ei.AiCounter++;
    }

    private Entity? ChooseEnemyTarget(EnemyInstance ei)
    {
        var tauntAlly = State.Allies.FirstOrDefault(a => a.Alive && a.HasStatus(StatusKind.Taunt));
        if (tauntAlly is not null) return tauntAlly;
        var livingAllies = State.Allies.Where(a => a.Alive).ToList();
        if (livingAllies.Count > 0 && _rng.Chance(50)) return _rng.Pick(livingAllies);
        return State.Player.Entity;
    }

    private void EnemyStrike(EnemyInstance ei, Entity? target, double multiplier)
    {
        if (target is null) return;
        var result = CombatSystem.ResolveHit(ei.Entity, target, multiplier * ei.DamageMultiplier, _rng);
        var def = ei.Def;
        if (result.Evaded)
        {
            _log.Add(new Line($"{WithArticle(ei.Entity.Name, true)}'s attack misses you!", LineKind.Info));
        }
        else if (result.Veiled)
        {
            _log.Add(new Line($"{WithArticle(ei.Entity.Name, true)} strikes smoke.", LineKind.Info));
        }
        else
        {
            var blockText = result.BlockAbsorbed > 0 ? $" ({result.BlockAbsorbed} blocked)" : "";
            var critText = result.Crit ? " Critical!" : "";
            if (target.IsPlayer)
                _log.Add(new Line($"{WithArticle(ei.Entity.Name, true)} hits you for {result.HpLost} damage{blockText}.{critText}", LineKind.Damage));
            else
                _log.Add(new Line($"{WithArticle(ei.Entity.Name, true)} mauls your skeleton for {result.HpLost}.", LineKind.Damage));

            var onHit = def.OnHitStatus;
            if (!result.Evaded && onHit is not null && _rng.Chance(def.OnHitChance))
            {
                target.AddStatus(onHit.Value, def.OnHitStacks, def.OnHitDuration);
                _log.Add(new Line($"You are afflicted: {onHit.Value.ToString().ToLowerInvariant()}!", LineKind.Warning));
            }
        }

        if (target.IsPlayer && target.Hp <= 0)
            EndRun(false, $"Slain by {WithArticle(ei.Entity.Name)} on floor {State.Floor}.");
        else if (!target.IsPlayer && target.Hp <= 0)
        {
            _log.Add(new Line($"Your skeleton collapses into dust.", LineKind.Warning));
            State.Allies.Remove(target);
        }
    }

    private void BossAct(EnemyInstance ei, Entity? target)
    {
        if (target is null) return;
        var hpPct = (double)ei.Entity.Hp / ei.Entity.MaxHp;
        double mult;
        bool burnOnHit = false;
        int burnStacks = 0, burnDuration = 0;

        if (hpPct > 0.6)
        {
            if (ei.AiCounter % 2 == 0)
            {
                _log.Add(new Line("The Ashen King rises — CLEAVE!", LineKind.Warning));
                mult = 1.1;
            }
            else
            {
                _log.Add(new Line("The Ashen King hurls an ASH BOLT!", LineKind.Warning));
                mult = 0.9;
                burnOnHit = true; burnStacks = 2; burnDuration = 2;
            }
        }
        else if (hpPct > 0.3)
        {
            _log.Add(new Line("The Ashen King attacks with ruin!", LineKind.Warning));
            mult = 1.0;
            burnOnHit = _rng.Chance(30); burnStacks = 2; burnDuration = 2;
        }
        else
        {
            _log.Add(new Line("The Crown of Cinders roars — every strike leaves burning embers!", LineKind.Warning));
            mult = 1.1;
            burnOnHit = true; burnStacks = 2; burnDuration = 3;
        }

        var result = CombatSystem.ResolveHit(ei.Entity, target, mult * ei.DamageMultiplier, _rng);
        if (result.Evaded || result.Veiled)
        {
            _log.Add(new Line("The King's blow finds nothing but air and smoke.", LineKind.Info));
            return;
        }
        var blockText = result.BlockAbsorbed > 0 ? $" ({result.BlockAbsorbed} blocked)" : "";
        if (target.IsPlayer)
            _log.Add(new Line($"The King hits you for {result.HpLost} damage{blockText}.", LineKind.Damage));
        else
            _log.Add(new Line($"The King crushes your skeleton for {result.HpLost}.", LineKind.Damage));

        if (burnOnHit)
        {
            target.AddStatus(StatusKind.Burn, burnStacks, burnDuration);
            _log.Add(new Line("Embers cling to you. (Burn!)", LineKind.Warning));
        }

        if (target.IsPlayer && target.Hp <= 0)
            EndRun(false, $"The Ashen King wearing your death like a crown. Floor {State.Floor}.");
        else if (!target.IsPlayer && target.Hp <= 0)
        {
            State.Allies.Remove(target);
            _log.Add(new Line("Your skeleton collapses into dust.", LineKind.Warning));
        }
    }

    private void EndRound()
    {
        if (State.RunOver || State.Combat is null) return;

        // Snapshot the player's DoTs before ticking so a DoT death can name its
        // actual killer instead of blaming "poison and fire" generically.
        var hadPoison = State.Player.Entity.HasStatus(StatusKind.Poison);
        var hadBurn = State.Player.Entity.HasStatus(StatusKind.Burn);

        // Status ticks for everyone.
        var all = new List<Entity> { State.Player.Entity };
        all.AddRange(State.Allies);
        all.AddRange(LiveEnemies.Select(e => e.Entity));
        StatusSystem.TickAll(all, _log);

        // Deaths from damage-over-time. Iterate the UNFILTERED enemy list:
        // LiveEnemies already excludes dead entities, so the old loop's
        // !Alive check never fired and DoT kills skipped gold, drops, kill
        // credit — and the King's victory accounting (b7f62e F-04, Critical).
        // HandleEnemyDeath early-returns on alive entities and removes the
        // corpse from Content.Enemies, so the snapshot iteration is safe.
        foreach (var enemy in CurrentRoom.Content.Enemies.ToList())
        {
            if (!enemy.Entity.Alive) HandleEnemyDeath(enemy);
        }
        foreach (var ally in State.Allies.ToList())
        {
            if (!ally.Alive) _log.Add(new Line("Your skeleton crumbles, spent.", LineKind.Warning));
        }
        State.Allies.RemoveAll(a => !a.Alive);

        if (State.Player.Entity.Hp <= 0)
        {
            var chorus = (hadPoison, hadBurn) switch
            {
                (true, true) => "Poison and fire sing their final chorus",
                (true, false) => "Poison sings its final chorus",
                (false, true) => "Fire sings its final chorus",
                _ => "The Depths claim what they are owed",
            };
            EndRun(false, $"{chorus}. Floor {State.Floor}.");
            return;
        }

        // Boss phase transitions.
        var boss = LiveEnemies.FirstOrDefault(e => e.Def.IsBoss);
        if (boss is not null)
        {
            var hpPct = (double)boss.Entity.Hp / boss.Entity.MaxHp;
            if (hpPct <= 0.6 && !State.Combat.Phase2Done)
            {
                State.Combat.Phase2Done = true;
                _log.Add(new Line("The Ashen King ROARS. Ash thralls claw their way out of the floor!", LineKind.Warning));
                for (var i = 0; i < 2; i++)
                {
                    var thrall = EnemyInstance.Create(EnemiesData.Get("ashenthral"), 5, State.NgPlus);
                    thrall.Slot = NextSlot();
                    CurrentRoom.Content.Enemies.Add(thrall);
                }
                boss.Entity.AddStatus(StatusKind.Enrage, 1, 99);
            }
            else if (hpPct <= 0.3 && !State.Combat.Phase3Done)
            {
                State.Combat.Phase3Done = true;
                boss.DamageMultiplier = 1.25;
                _log.Add(new Line("The CROWN OF CINDERS IGNITES. The air itself begins to burn.", LineKind.Warning));
            }
        }

        if (!State.Player.Entity.Alive || State.RunOver) return;

        // Round upkeep.
        State.Combat.Round++;
        State.Turns++;
        var cls = State.Player.Class;
        if (cls.Resource == ResourceKind.Mana)
            State.Player.Mana = Math.Min(cls.ManaMax, State.Player.Mana + 1);
        State.Player.Entity.Block = 0; // block lasts until your next turn

        // Combat victory check (in case DoT cleared the room).
        if (LiveEnemies.Count == 0 && !State.RunOver)
        {
            _log.Add(new Line("The room falls silent. Victory.", LineKind.Reward));
            State.Context = RunContext.Dungeon;
            State.Combat = null;
        }
    }

    private void EndRun(bool victory, string message)
    {
        if (State.RunOver) return;
        State.RunOver = true;
        State.Victory = victory;
        State.EndMessage = message;
        State.Context = RunContext.Dungeon;
        _log.Add(new Line(message, victory ? LineKind.Reward : LineKind.Error));
        if (victory)
        {
            _log.Add(new Line("You did it. The Depths are silent, and your name walks out.", LineKind.Reward));
        }
        else
        {
            _log.Add(new Line("But death is not the end. Your deeds harden into Embers...", LineKind.Flavor));
        }
    }

    // ------------------------------------------------------------------
    // Shop context
    // ------------------------------------------------------------------

    private List<Line> ShopFrontLines()
    {
        var lines = new List<Line>
        {
            new Line("A merchant in a chair of bones unlocks a trunk with a smile of too-many teeth.", LineKind.Flavor),
            new Line("\"Coin for goods, goods for coin. Cursed goods, no sale. LEAVE when done.\"", LineKind.Info),
        };
        lines.AddRange(ShopStockLines());
        return lines;
    }

    private List<Line> ShopStockLines()
    {
        var lines = new List<Line> { new Line("Stock:", LineKind.Info) };
        var stock = CurrentRoom.Content.MerchantStock;
        for (var i = 0; i < stock.Count; i++)
        {
            var item = stock[i];
            lines.Add(new Line($"  [{i + 1}] {item.Name} — {item.ShortSummary()} — {item.Value} gold", LineKind.Normal));
        }
        lines.Add(new Line($"Your gold: {State.Gold}. BUY <n>, SELL <n>, LEAVE.", LineKind.Info));
        lines.Add(new Line("Stock re-numbers after each purchase — LOOK before batching BUYs.", LineKind.Info));
        return lines;
    }

    private List<Line> ShopCommand(string verb, string arg)
    {
        if (TryGlobal(verb, arg)) return _log;
        switch (verb)
        {
            case "buy":
            {
                if (!int.TryParse(arg, out var n) || n < 1 || n > CurrentRoom.Content.MerchantStock.Count)
                {
                    _log.Add(new Line("Buy what? Type LOOK to see the stock.", LineKind.Warning));
                    return _log;
                }
                var item = CurrentRoom.Content.MerchantStock[n - 1];
                if (State.Gold < item.Value)
                {
                    _log.Add(new Line($"Not enough gold ({State.Gold}/{item.Value}).", LineKind.Warning));
                    return _log;
                }
                State.Gold -= item.Value;
                CurrentRoom.Content.MerchantStock.RemoveAt(n - 1);
                State.Player.Inventory.Add(item);
                _log.Add(new Line($"Bought: {item.Name}. The merchant smiles: Pleasure doing business.", LineKind.Reward));
                _log.AddRange(ShopStockLines());
                return _log;
            }
            case "sell":
            {
                var (item, ambiguous) = FindInventoryItem(arg);
                if (item is null)
                {
                    if (!ambiguous) _log.Add(new Line("Sell what? You're not carrying that.", LineKind.Warning));
                    return _log;
                }
                if (item.Cursed)
                {
                    _log.Add(new Line("\"Tainted goods. No. Take it or leave it.\"", LineKind.Warning));
                    return _log;
                }
                State.Player.Inventory.Remove(item);
                var gold = Math.Max(1, item.Value / 2);
                State.Gold += gold;
                _log.Add(new Line($"Sold {item.Name} for {gold} gold.", LineKind.Reward));
                return _log;
            }
            case "leave":
            case "done":
                State.Context = RunContext.Dungeon;
                _log.Add(new Line("You leave the merchant to their counting.", LineKind.Flavor));
                return _log;
            case "look":
            case "l":
                _log.AddRange(ShopStockLines());
                return _log;
            default:
                _log.Add(new Line("The merchant raises an eyebrow. BUY, SELL, or LEAVE.", LineKind.Warning));
                return _log;
        }
    }

    // ------------------------------------------------------------------
    // Shrine context
    // ------------------------------------------------------------------

    private void EnterShrine()
    {
        State.Context = RunContext.Shrine;
        var shrine = ShrinesData.Get(CurrentRoom.Content.ShrineId);
        _log.Add(new Line($"{shrine.Title}: {shrine.Description}", LineKind.Flavor));
        _log.AddRange(ShrineChoiceLines());
    }

    private List<Line> ShrineChoiceLines()
    {
        var shrine = ShrinesData.Get(CurrentRoom.Content.ShrineId);
        var lines = new List<Line>();
        // The Pit idol reveals its specific offering before you decide (playtest
        // 2026-12-23, suggestion 5): a blind gamble vs guaranteed gold meant
        // everyone smashed — the take choice was dead content.
        if (shrine.Id == "idol" && !CurrentRoom.Content.Consumed)
        {
            var offer = EnsureIdolOffer();
            lines.Add(new Line($"The idol's hollow breathes: a {offer.Name} — [{offer.ShortSummary()}]. \"{offer.Description}\"", LineKind.Warning));
        }
        for (var i = 0; i < shrine.Choices.Count; i++)
            lines.Add(new Line($"  [{i + 1}] {shrine.Choices[i].Text}", LineKind.Normal));
        lines.Add(new Line("Choose with: CHOICE <n>", LineKind.Info));
        return lines;
    }

    /// <summary>The idol's offering, generated once per shrine and persisted on the
    /// room content, so what you see is what you get — across re-looks and resumes.</summary>
    private Item EnsureIdolOffer()
    {
        var content = CurrentRoom.Content;
        if (content.ShrineOffer is null)
            content.ShrineOffer = ItemsData.MakeCursed(_rng, State.Floor);
        return content.ShrineOffer;
    }

    private List<Line> ShrineCommand(string verb, string arg)
    {
        if (TryGlobal(verb, arg)) return _log;
        switch (verb)
        {
            case "choice":
            case "choose":
            {
                if (!int.TryParse(arg, out var n))
                {
                    _log.AddRange(ShrineChoiceLines());
                    return _log;
                }
                return ResolveShrineChoice(n);
            }
            case "leave":
                State.Context = RunContext.Dungeon;
                _log.Add(new Line("You step away from the shrine.", LineKind.Flavor));
                return _log;
            case "look":
            case "l":
                _log.AddRange(ShrineChoiceLines());
                return _log;
            default:
                _log.Add(new Line("The shrine waits. CHOICE <n> or LEAVE.", LineKind.Warning));
                return _log;
        }
    }

    private List<Line> ResolveShrineChoice(int n)
    {
        var p = State.Player;
        var shrine = ShrinesData.Get(CurrentRoom.Content.ShrineId);
        if (n < 1 || n > shrine.Choices.Count)
        {
            _log.AddRange(ShrineChoiceLines());
            return _log;
        }

        // Leaving is always safe and never consumes the shrine.
        if (n == shrine.Choices.Count)
        {
            State.Context = RunContext.Dungeon;
            _log.Add(new Line("You step away. The shrine's attention slides off you.", LineKind.Flavor));
            return _log;
        }

        CurrentRoom.Content.Consumed = true;
        State.Context = RunContext.Dungeon;

        switch (shrine.Id)
        {
            case "blood":
                if (n == 1)
                {
                    if (p.Entity.Hp <= 8)
                    {
                        _log.Add(new Line("You are too weak to offer blood. The shrine waits, unoffered.", LineKind.Warning));
                        CurrentRoom.Content.Consumed = false;
                        return _log;
                    }
                    CombatSystem.LoseHp(p.Entity, 8);
                    p.BaseAttack += 1;
                    RecalculateStats(State);
                    _log.Add(new Line("The slab drinks. Your strikes grow heavier. +1 ATK this run.", LineKind.Reward));
                    if (!p.Entity.Alive) EndRun(false, "The Shrine of Old Blood takes its offering. All of it.");
                }
                else
                {
                    if (_rng.Chance(50))
                    {
                        p.BaseHp += 5;
                        RecalculateStats(State);
                        CombatSystem.Heal(p.Entity, 5);
                        _log.Add(new Line("The shrine accepts your prayer. +5 max HP.", LineKind.Reward));
                    }
                    else
                    {
                        _log.Add(new Line("You pray. The shrine is silent. Nothing answers.", LineKind.Flavor));
                    }
                }
                break;

            case "gilded":
                if (n == 1)
                {
                    if (State.Gold < 20)
                    {
                        _log.Add(new Line("You cannot afford the offering (-20 gold).", LineKind.Warning));
                        CurrentRoom.Content.Consumed = false;
                        return _log;
                    }
                    State.Gold -= 20;
                    var blessing = _rng.NextInt(1, 3);
                    if (blessing == 1)
                    {
                        p.BaseAttack += 1;
                        RecalculateStats(State);
                        _log.Add(new Line("The ribbon tightens around your arm. +1 ATK this run.", LineKind.Reward));
                    }
                    else if (blessing == 2)
                    {
                        p.BaseHp += 6;
                        RecalculateStats(State);
                        var healed = CombatSystem.Heal(p.Entity, 6);
                        _log.Add(new Line(healed > 0
                            ? $"Warmth floods through you. +6 max HP, restored {healed} HP."
                            : "Warmth floods through you. +6 max HP.", LineKind.Reward));
                    }
                    else
                    {
                        p.BaseCrit += 5;
                        RecalculateStats(State);
                        _log.Add(new Line("The world slows, just for you. +5% crit this run.", LineKind.Reward));
                    }
                }
                else
                {
                    if (_rng.Chance(50))
                    {
                        State.Gold += 25;
                        _log.Add(new Line("You pick pockets in the rubble. +25 gold.", LineKind.Reward));
                    }
                    else
                    {
                        CombatSystem.LoseHp(p.Entity, 5);
                        _log.Add(new Line("A needle springs from the offering plate. -5 HP.", LineKind.Damage));
                        if (!p.Entity.Alive) EndRun(false, "Greed, at the Gilded Shrine. Classic.");
                    }
                }
                break;

            case "idol":
                if (n == 1)
                {
                    var cursed = EnsureIdolOffer(); // exactly the offer that was revealed
                    p.Inventory.Add(cursed);
                    CurrentRoom.Content.ShrineOffer = null;
                    _log.Add(new Line($"You take the idol. It becomes a {cursed.Name} in your hands. ({cursed.ShortSummary()})", LineKind.Warning));
                    _log.Add(new Line("It is cursed. It means business.", LineKind.Warning));
                }
                else
                {
                    CurrentRoom.Content.ShrineOffer = null;
                    State.Gold += 20;
                    _log.Add(new Line("You smash the idol. Gold coins spill from the hollow. +20 gold.", LineKind.Reward));
                }
                break;

            case "nameless":
                if (n == 1)
                {
                    if (State.Gold < 10)
                    {
                        _log.Add(new Line("You have no gold to gamble (-10 gold).", LineKind.Warning));
                        CurrentRoom.Content.Consumed = false;
                        return _log;
                    }
                    State.Gold -= 10;
                    if (_rng.Chance(50))
                    {
                        State.Gold += 40;
                        _log.Add(new Line("The stone pays out. +40 gold!", LineKind.Reward));
                    }
                    else
                    {
                        _log.Add(new Line("The stone swallows your gold and says nothing.", LineKind.Flavor));
                    }
                }
                else
                {
                    CombatSystem.Heal(p.Entity, 8);
                    _log.Add(new Line("You whisper the thing you never told anyone. It weighs less now. +8 HP.", LineKind.Heal));
                }
                break;
        }
        return _log;
    }

    // ------------------------------------------------------------------
    // Rendering helpers
    // ------------------------------------------------------------------

    private void DescribeArrival()
    {
        var cls = State.Player.Class;
        OpeningLines.Add(new Line($"=== FLOOR {State.Floor} ===", LineKind.Info));
        OpeningLines.Add(new Line($"The {cls.Name} descends into the Depths. Seed {State.Seed}.", LineKind.Flavor));
        if (State.BoonId.Length > 0)
        {
            var boon = BoonsData.Get(State.BoonId);
            OpeningLines.Add(new Line($"Run boon — {boon.Name}: {boon.Description}", LineKind.Reward));
        }
        if (State.ScarId.Length > 0)
        {
            var scar = ScarsData.Get(State.ScarId);
            OpeningLines.Add(new Line($"NG+{State.NgPlus} scar — {scar.Name}: {scar.Description}", LineKind.Warning));
        }
        if (State.Map.OmenId.Length > 0)
        {
            var omen = OmensData.Get(State.Map.OmenId);
            OpeningLines.Add(new Line($"Floor omen — {omen.Name}: {omen.Description}", LineKind.Warning));
        }
        OpeningLines.Add(new Line(State.NgPlus > 0
            ? $"NG+{State.NgPlus}: the Depths are crueler, and richer, than you remember."
            : "Goal: find the stairs (DOWN) on each floor and descend through all 5 to the Ashen King. MAP shows the floor; HELP lists commands.", LineKind.Info));
        OpeningLines.AddRange(Look());
    }

    private List<Line> Look(bool brief = false)
    {
        var room = CurrentRoom;
        var lines = new List<Line>
        {
            new Line($"{room.Name} ({room.Col},{room.Row})", LineKind.Info),
        };
        if (!brief) lines.Add(new Line(room.Description, LineKind.Flavor));

        var content = room.Content;
        switch (content.Kind)
        {
            case RoomContentType.Stairs:
                lines.Add(new Line("A stair heads down into darker dark. (DOWN to descend.)", LineKind.Info));
                break;
            case RoomContentType.Shrine when !content.Consumed:
                var shrine = ShrinesData.Get(content.ShrineId);
                lines.Add(new Line($"A {shrine.Title} stands here. (TALK to approach.)", LineKind.Info));
                break;
            case RoomContentType.Merchant when !content.Consumed:
                lines.Add(new Line("A merchant waits here, trunk open. (TALK to trade.)", LineKind.Info));
                break;
            case RoomContentType.TrappedChest when !content.Consumed:
                lines.Add(new Line("A heavy chest sits here, bound in rusted iron. (OPEN or leave it.)", LineKind.Info));
                break;
            case RoomContentType.Lore when !content.Consumed:
                lines.Add(new Line("A weathered stone tablet, text scratched into its face. (READ to decipher.)", LineKind.Info));
                break;
            case RoomContentType.Loot when !content.Consumed:
                lines.Add(new Line($"You see: {string.Join(", ", content.Loot.Select(i => i.Name))} and a small pile of gold. (TAKE to collect.)", LineKind.Info));
                break;
            case RoomContentType.Lair when content.Enemies.Any(e => e.Entity.Alive):
                lines.Add(new Line("Fresh drag-marks circle the room's center. Something massive makes its home here.", LineKind.Warning));
                break;
        }

        var enemies = LiveEnemies;
        if (enemies.Count > 0)
        {
            lines.Add(new Line($"You see: {string.Join(", ", enemies.Select(e => e.Entity.Name))} — hostile!", LineKind.Warning));
        }

        var exits = room.Exits.Keys.Select(d => d.ToString().ToLowerInvariant());
        lines.Add(new Line($"Exits: {string.Join(", ", exits)}.", LineKind.Normal));
        // Stair guards spring the moment you step in (playtest 2026-12-23), so
        // warn from the neighboring room: plan the fight before walking into it.
        foreach (var (dir, neighborId) in room.Exits)
        {
            if (!State.Map.Rooms.TryGetValue(neighborId, out var neighbor)) continue;
            if (neighbor.Content.Kind == RoomContentType.Stairs &&
                neighbor.Content.Enemies.Any(e => e.Entity.Alive))
                lines.Add(new Line($"From the {dir.ToString().ToLowerInvariant()} exit comes the scrape of steel on stone — guards bar the stair.", LineKind.Warning));
        }
        return lines;
    }

    private List<Line> StatusLines()
    {
        var p = State.Player;
        var e = p.Entity;
        var cls = p.Class;
        var lines = new List<Line>
        {
            new Line($"--- {cls.Name} (Floor {State.Floor}, Combat round {State.Turns}) ---", LineKind.Info),
            new Line($"HP: {e.Hp}/{e.MaxHp}   Block: {e.Block}   Gold: {State.Gold}", e.Hp < e.MaxHp * 0.35 ? LineKind.Warning : LineKind.Normal),
            new Line($"ATK: {e.BaseAttack}   DEF: {e.BaseDefense}   CRIT: {e.CritChance}%", LineKind.Normal),
        };
        if (cls.Resource == ResourceKind.Combo)
            lines.Add(new Line($"Combo: {p.Combo}/5", LineKind.Normal));
        if (cls.Resource == ResourceKind.Mana)
            lines.Add(new Line($"Mana: {p.Mana}/{cls.ManaMax}", LineKind.Normal));
        lines.Add(new Line($"Statuses: {e.StatusSummary()}", LineKind.Normal));
        if (State.Allies.Count > 0)
            lines.Add(new Line($"Allies: {string.Join(", ", State.Allies.Select(a => $"{a.Name} ({a.Hp} HP)"))}", LineKind.Normal));
        lines.Add(new Line($"Weapon: {p.Weapon?.Name ?? "bare hands"}   Armor: {p.Armor?.Name ?? "nothing"}   Trinket: {p.Trinket?.Name ?? "none"}", LineKind.Normal));
        lines.Add(new Line($"Passive: {cls.PassiveDescription}", LineKind.Normal));
        return lines;
    }

    private List<Line> InventoryLines()
    {
        var p = State.Player;
        var lines = new List<Line>();
        if (p.Weapon is not null) lines.Add(new Line($"[weapon] {p.Weapon.Name} — {p.Weapon.ShortSummary()}", LineKind.Normal));
        if (p.Armor is not null) lines.Add(new Line($"[armor]  {p.Armor.Name} — {p.Armor.ShortSummary()}", LineKind.Normal));
        if (p.Trinket is not null) lines.Add(new Line($"[trinket] {p.Trinket.Name} — {p.Trinket.ShortSummary()}", LineKind.Normal));
        if (p.Inventory.Count == 0)
        {
            lines.Add(new Line("Inventory: empty.", LineKind.Normal));
            return lines;
        }
        lines.Add(new Line("Inventory:", LineKind.Normal));
        for (var i = 0; i < p.Inventory.Count; i++)
        {
            var item = p.Inventory[i];
            lines.Add(new Line($"  [{i + 1}] {item.Name} — {item.ShortSummary()}" +
                (item.Kind != ItemKind.Consumable ? " (EQUIP)" : " (USE)"), LineKind.Normal));
        }
        return lines;
    }

    private List<Line> AbilitiesLines()
    {
        var p = State.Player;
        var lines = new List<Line> { new Line("Abilities:", LineKind.Info) };
        for (var i = 0; i < p.Class.Abilities.Count; i++)
        {
            var a = p.Class.Abilities[i];
            var suffix = "";
            if (a.Cooldown > 0 && State.Combat is not null
                && State.Combat.AbilityLastUsedRound.TryGetValue(a.Id, out var lastUsed)
                && State.Combat.Round - lastUsed < a.Cooldown)
                suffix = $" (ready in {a.Cooldown - (State.Combat.Round - lastUsed)} round(s))";
            lines.Add(new Line($"  [{i + 1}] {a.Name}: {a.Description}{suffix}", LineKind.Normal));
        }
        if (p.Class.Id == "hexblade")
            lines.Add(new Line("  Basic attack: Blood Price (costs 1 HP, +35% damage).", LineKind.Normal));
        lines.Add(new Line("Use with: ABILITY <n or name> [target n or name]", LineKind.Info));
        return lines;
    }

    private List<Line> MapLines()
    {
        var lines = new List<Line> { new Line(
            $"Map — Floor {State.Floor}" + (State.Map.OmenId.Length > 0 ? $" (Omen: {OmensData.Get(State.Map.OmenId).Name})" : "") + ":", LineKind.Info) };
        var map = State.Map;
        var maxCol = map.Rooms.Values.Max(r => r.Col);
        var minCol = map.Rooms.Values.Min(r => r.Col);
        var maxRow = map.Rooms.Values.Max(r => r.Row);
        var minRow = map.Rooms.Values.Min(r => r.Row);

        for (var row = minRow; row <= maxRow; row++)
        {
            var rowStr = $"{row} ";
            for (var col = minCol; col <= maxCol; col++)
                rowStr += CellSymbol(col, row) + " ";
            lines.Add(new Line(rowStr.TrimEnd(), LineKind.Normal));
        }
        lines.Add(new Line("  " + string.Join(" ", Enumerable.Range(minCol, maxCol - minCol + 1)), LineKind.Normal));
        lines.Add(new Line("@ you   # room   > stairs   $ merchant   + shrine   ~ lore   ! chest   * loot   X monsters   M lair   ? unexplored   . no room", LineKind.Normal));
        return lines;
    }

    private string CellSymbol(int col, int row)
    {
        var map = State.Map;
        var id = $"{col},{row}";
        if (!map.Rooms.ContainsKey(id)) return ".";
        var room = map.Rooms[id];
        if (room.Id == State.CurrentRoomId) return "@";
        if (!room.Visited) return "?";
        var content = room.Content;
        return content.Kind switch
        {
            RoomContentType.Stairs => ">",
            RoomContentType.Merchant when !content.Consumed => "$",
            RoomContentType.Shrine when !content.Consumed => "+",
            RoomContentType.Lore when !content.Consumed => "~",
            RoomContentType.TrappedChest when !content.Consumed => "!",
            RoomContentType.Monsters when content.Enemies.Any(e => e.Entity.Alive) => "X",
            RoomContentType.Lair when content.Enemies.Any(e => e.Entity.Alive) => "M",
            RoomContentType.Loot when !content.Consumed => "*",
            _ => "#",
        };
    }

    private List<Line> ExamineLines(string arg)
    {
        if (string.IsNullOrWhiteSpace(arg))
        {
            _log.AddRange(Look());
            return _log;
        }

        // Enemies first.
        var enemy = LiveEnemies.FirstOrDefault(e => e.Entity.Name.ToLowerInvariant().Contains(arg));
        if (enemy is not null)
        {
            var e = enemy.Entity;
            _log.Add(new Line($"{e.Name}: {e.Hp}/{e.MaxHp} HP, {e.BaseAttack} ATK, {e.BaseDefense} DEF. Statuses: {e.StatusSummary()}.", LineKind.Info));
            _log.Add(new Line(enemy.Def.Description, LineKind.Flavor));
            return _log;
        }

        // Room features.
        var room = CurrentRoom;
        var content = room.Content;
        if (arg.Contains("exit"))
        {
            _log.Add(new Line($"Exits: {string.Join(", ", room.Exits.Keys.Select(d => d.ToString().ToLowerInvariant()))}.", LineKind.Normal));
            return _log;
        }
        if (content.Kind == RoomContentType.Stairs && arg.Contains("stairs"))
        {
            _log.Add(new Line("Cold air rises from the stair. Whatever is down there has not had company in a while.", LineKind.Flavor));
            return _log;
        }
        if (content.Kind == RoomContentType.Shrine && !content.Consumed && arg.Contains("shrine"))
        {
            var shrine = ShrinesData.Get(content.ShrineId);
            _log.Add(new Line($"{shrine.Title}: {shrine.Description}", LineKind.Flavor));
            _log.AddRange(ShrineChoiceLines());
            return _log;
        }
        if (content.Kind == RoomContentType.Merchant && !content.Consumed && arg.Contains("merchant"))
        {
            _log.Add(new Line("The merchant watches you with the patience of something that has never needed to hunt.", LineKind.Flavor));
            return _log;
        }

        // Inventory items.
        var (item, ambiguous) = FindInventoryItem(arg);
        if (item is not null)
        {
            _log.Add(new Line($"{item.Name} ({item.Rarity}): {item.Description} [{item.ShortSummary()}]", LineKind.Info));
            return _log;
        }
        if (!ambiguous)
            _log.Add(new Line($"You see no '{arg}' to examine.", LineKind.Warning));
        return _log;
    }

    private List<Line> HelpLines()
    {
        var lines = new List<Line>();
        switch (State.Context)
        {
            case RunContext.Combat:
                lines.Add(new Line("Combat commands:", LineKind.Info));
                lines.Add(new Line("  ATTACK <n|name>   strike an enemy (no target = weakest)", LineKind.Normal));
                lines.Add(new Line("  AGAIN              repeat your last attack", LineKind.Normal));
                lines.Add(new Line("  ABILITY <n|name>  use a class ability (ABILITIES to list)", LineKind.Normal));
                lines.Add(new Line("  DEFEND             gain block", LineKind.Normal));
                lines.Add(new Line("  USE <n|name>      use a consumable (costs the turn)", LineKind.Normal));
                lines.Add(new Line("  FLEE              attempt to escape", LineKind.Normal));
                break;
            case RunContext.Shop:
                lines.Add(new Line("Shop commands:", LineKind.Info));
                lines.Add(new Line("  BUY <n> / SELL <n> / LEAVE / LOOK", LineKind.Normal));
                lines.Add(new Line("  (Stock re-numbers after each purchase — LOOK before batching BUYs.)", LineKind.Normal));
                break;
            case RunContext.Shrine:
                lines.Add(new Line("Shrine commands:", LineKind.Info));
                lines.Add(new Line("  CHOICE <n> / LEAVE / LOOK", LineKind.Normal));
                break;
            default:
                lines.Add(new Line("Dungeon commands:", LineKind.Info));
                lines.Add(new Line("  GO <n|s|e|w> (or just n/s/e/w)   move", LineKind.Normal));
                lines.Add(new Line("  DOWN                descend the stairs", LineKind.Normal));
                lines.Add(new Line("  LOOK / MAP          survey surroundings", LineKind.Normal));
                lines.Add(new Line("  TAKE <n|name|all>   loot a room", LineKind.Normal));
                lines.Add(new Line("  TALK                speak with what waits here", LineKind.Normal));
                lines.Add(new Line("  OPEN / READ         chests and lore", LineKind.Normal));
                lines.Add(new Line("  REST                heal, but risk an ambush", LineKind.Normal));
                break;
        }
        lines.Add(new Line("Always: STATUS, INVENTORY, EXAMINE <x>, USE <x>, EQUIP <n>, SAVE, BRIEF, HELP", LineKind.Normal));
        return lines;
    }
}
