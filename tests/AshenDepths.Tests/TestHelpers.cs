using AshenDepths.Core;

namespace AshenDepths.Tests;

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
        foreach (var def in enemies)
            room.Content.Enemies.Add(EnemyInstance.Create(def, run.State.Floor));
        run.State.Context = RunContext.Combat;
        run.State.Combat = new CombatState();
        return run;
    }

    public static EnemyDef DummyEnemy(int hp = 20, int atk = 3, int def = 0, string name = "Dummy")
    {
        // Use a real def id so EnemiesData.Get resolves correctly; stats/name are overridden.
        return new EnemyDef
        {
            Id = "ghoul", // any real id works; stats below take precedence at spawn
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