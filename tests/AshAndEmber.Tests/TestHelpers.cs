using AshAndEmber.Core;

namespace AshAndEmber.Tests;

/// <summary>Shared helpers for constructing deterministic test runs.</summary>
public static class TestHelpers
{
    public static MetaState FreshMeta() => new();

    public static RunController NewRun(string classId = "ironclad", int seed = 42, int floor = 1, MetaState? meta = null)
    {
        meta ??= FreshMeta();
        meta.SelectedClassId = classId;
        return new RunController(meta, seed, floor);
    }

    /// <summary>Force a combat in the current room with the given enemy definitions at the given floor.</summary>
    public static RunController WithCombat(RunController run, params EnemyDef[] enemies)
    {
        var room = run.State.Map.Room(run.State.CurrentRoomId);
        room.Content.Enemies.Clear();
        for (var i = 0; i < enemies.Length; i++)
        {
            var instance = EnemyInstance.Create(enemies[i], run.State.Floor);
            instance.Slot = i + 1; // mirror GenerationSystem.AssignSlots
            room.Content.Enemies.Add(instance);
        }
        run.State.Context = RunContext.Combat;
        run.State.Combat = new CombatState();
        return run;
    }

    public static EnemyDef DummyEnemy(int hp = 20, int atk = 3, int def = 0, string name = "Dummy", string templateId = "ghoul")
    {
        // Use a real def id so EnemiesData.Get resolves correctly; stats/name are overridden.
        // NOTE: the AI template comes from the RESOLVED template def (DefId = templateId),
        // not from fields on this object — to test a specific AI, pass its templateId
        // (e.g. "direhound" for a Skirmisher, "cultist" for a Caster).
        return new EnemyDef
        {
            Id = templateId, // any real id works; stats below take precedence at spawn
            Name = name,
            Description = "A training dummy that happens to fight back.",
            BaseHp = hp,
            BaseAttack = atk,
            BaseDefense = def,
            MinFloor = 1,
            MaxFloor = 5,
            Ai = AiTemplate.Aggressive,
        };
    }
}