using System.Text.Json.Serialization;

namespace AshAndEmber.Core;

public sealed class PlayerState
{
    public string ClassId { get; set; } = "";
    public Entity Entity { get; set; } = new() { IsPlayer = true };
    public List<Item> Inventory { get; set; } = new();
    public Item? Weapon { get; set; }
    public Item? Armor { get; set; }
    public Item? Trinket { get; set; }
    public int Combo { get; set; }
    public int Mana { get; set; }

    // Class base + permanent Sanctum upgrades (baked in at run start).
    public int BaseHp { get; set; }
    public int BaseAttack { get; set; }
    public int BaseDefense { get; set; }
    public int BaseCrit { get; set; }

    [JsonIgnore]
    public ClassDef Class => ClassesData.Get(ClassId);

    public bool HasWeaponAffix(AffixKind kind) => Weapon?.Affix == kind || Armor?.Affix == kind || Trinket?.Affix == kind;

    public IEnumerable<Item> Equipped => new[] { Weapon, Armor, Trinket }.Where(i => i is not null).Select(i => i!);
}

public sealed class CombatState
{
    public int Round { get; set; }
    public bool Phase2Done { get; set; }
    public bool Phase3Done { get; set; }
    /// <summary>Ability id → round it was last used (cooldown tracking, per combat).</summary>
    public Dictionary<string, int> AbilityLastUsedRound { get; set; } = new();
}

public sealed class RunState
{
    public int Seed { get; set; }
    /// <summary>Serialized RNG position, so a resumed run continues the sequence.</summary>
    public long RngState { get; set; }
    /// <summary>NG+ cycle this run was started on (0 = first cycle).</summary>
    public int NgPlus { get; set; }
    /// <summary>"floor:roomId" of the last room rested in; resting is once per room.</summary>
    public string? RestedRoomKey { get; set; }
    public int StartFloor { get; set; } = 1;
    public int Floor { get; set; } = 1;
    /// <summary>Random run-start boon (BoonsData id), baked into starting stats at run start.</summary>
    public string BoonId { get; set; } = "";
    /// <summary>NG+ run-start twist (empty on NG+0 runs). See ScarsData.</summary>
    public string ScarId { get; set; } = "";
    public int Gold { get; set; } = 0;
    public int Kills { get; set; }
    public int Turns { get; set; }
    public int DamageToBoss { get; set; }
    public PlayerState Player { get; set; } = new();
    public FloorMap Map { get; set; } = new();
    public string CurrentRoomId { get; set; } = "";
    public string? LastRoomId { get; set; }
    public List<string> VisitedRoomIds { get; set; } = new();
    public RunContext Context { get; set; } = RunContext.Dungeon;
    public CombatState? Combat { get; set; }
    public List<Entity> Allies { get; set; } = new(); // summoned skeletons
    /// <summary>Brief mode: moving skips the room's flavor description.</summary>
    public bool BriefMode { get; set; }
    public bool RunOver { get; set; }
    public bool Victory { get; set; }
    public string EndMessage { get; set; } = "";
}