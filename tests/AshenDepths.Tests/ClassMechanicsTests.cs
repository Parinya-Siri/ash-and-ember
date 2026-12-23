using AshenDepths.Core;
using Xunit;

namespace AshenDepths.Tests;

public class ClassMechanicsTests
{
    [Fact]
    public void IroncladDefendGrantsBonusBlock()
    {
        var run = TestHelpers.NewRun("ironclad");
        var hpBefore = run.State.Player.Entity.Hp;
        // A Dummy with 5 ATK cannot scratch the Ironclad through 7 block (5 base + 2 passive).
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 100, atk: 5));
        run.Execute("defend");
        // Block resets at end of round, but it must have absorbed the retaliation:
        // 5 ATK - 3 DEF = ~2 damage, fully absorbed by 7 block.
        Assert.Equal(hpBefore, run.State.Player.Entity.Hp);
    }

    [Fact]
    public void BareAttackTargetsTheWeakestEnemy()
    {
        var run = TestHelpers.NewRun("ironclad");
        TestHelpers.WithCombat(run,
            TestHelpers.DummyEnemy(hp: 30, atk: 0, name: "Sturdy"),
            TestHelpers.DummyEnemy(hp: 10, atk: 0, name: "Wounded"));
        run.Execute("attack");
        var enemies = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies;
        Assert.Equal(30, enemies[0].Entity.Hp);
        Assert.True(enemies[1].Entity.Hp < 10, "bare attack should hit the weakest enemy");
    }

    [Fact]
    public void BriefModeSuppressesRoomFlavorOnMove()
    {
        var run = TestHelpers.NewRun("ironclad");
        var room = run.State.Map.Room(run.State.CurrentRoomId);
        var exit = room.Exits.First();
        var destination = run.State.Map.Room(exit.Value);
        run.Execute("brief");
        Assert.True(run.State.BriefMode);
        var lines = run.Execute("go " + exit.Key.ToString().ToLowerInvariant());
        Assert.DoesNotContain(lines, l => l.Text == destination.Description);
        Assert.Contains(lines, l => l.Text.Contains(destination.Name));
        Assert.Contains(lines, l => l.Text.Contains("Exits:"));
        run.Execute("brief");
        Assert.False(run.State.BriefMode);
    }

    [Fact]
    public void IroncladRallyHeals()
    {
        var run = TestHelpers.NewRun("ironclad");
        run.State.Player.Entity.Hp = 10;
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 100, atk: 0));
        run.Execute("ability rally");
        // 20% of 34 max HP = 7, minus exactly 1 chip damage from the dummy's retaliation.
        Assert.Equal(16, run.State.Player.Entity.Hp);
    }

    [Fact]
    public void HammerTossWeakensTheEnemyNextAction()
    {
        var run = TestHelpers.NewRun("ironclad");
        var hpBefore = run.State.Player.Entity.Hp;
        // ATK 20 unweakened deals 14+ damage through DEF; weakened (×0.7 → 14 ATK)
        // deals at most 13. HP above start-14 proves the Weaken landed in time.
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 20));
        var lines = run.Execute("ability hammertoss");
        Assert.Contains(lines, l => l.Text.Contains("Weaken"));
        Assert.True(run.State.Player.Entity.Hp > hpBefore - 14,
            $"expected weakened retaliation, lost {hpBefore - run.State.Player.Entity.Hp} HP");
    }

    [Fact]
    public void ShieldBashGrantsBlock()
    {
        var run = TestHelpers.NewRun("ironclad");
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 0));
        var lines = run.Execute("ability shieldbash");
        Assert.Contains(lines, l => l.Text.Contains("+4 Block"));
    }

    [Fact]
    public void CinderArmorBlockScalesWithFloor()
    {
        var run = TestHelpers.NewRun("embermage");
        run.State.Floor = 5;
        run.State.Player.Mana = 2;
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 100, atk: 0));
        var lines = run.Execute("ability cinderarmor");
        Assert.Contains(lines, l => l.Text.Contains("+16 Block")); // 8 + 4 floors × 2
    }

    [Fact]
    public void ShieldBashStunsOnceButCannotStunLock()
    {
        var run = TestHelpers.NewRun("ironclad");
        var hpBefore = run.State.Player.Entity.Hp;
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 10));

        // First bash: enemy is stunned and deals no damage.
        run.Execute("ability shieldbash");
        Assert.Equal(hpBefore, run.State.Player.Entity.Hp);

        // Immediate re-bash is on cooldown and does not consume the turn.
        var lines = run.Execute("ability shieldbash");
        Assert.Contains(lines, l => l.Text.Contains("not ready"));
        Assert.Equal(hpBefore, run.State.Player.Entity.Hp);

        // Two basic attacks (rounds 1 and 2) let the enemy act twice.
        run.Execute("attack");
        run.Execute("attack");
        var hpAfterAttacks = run.State.Player.Entity.Hp;
        Assert.True(hpAfterAttacks < hpBefore, "the enemy should have acted once the stun wore off");

        // Round 3: cooldown has expired, bash lands and stuns again.
        run.Execute("ability shieldbash");
        Assert.Equal(hpAfterAttacks, run.State.Player.Entity.Hp);
    }

    [Fact]
    public void HammerTossAndRallyAreOnCooldown()
    {
        var run = TestHelpers.NewRun("ironclad");
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 0));
        run.Execute("ability hammertoss");
        Assert.Contains(run.Execute("ability hammertoss"), l => l.Text.Contains("not ready"));
        run.Execute("attack"); // round 1: still on cooldown
        run.Execute("attack"); // round 2: cooldown (2 rounds) has expired
        run.Execute("ability hammertoss"); // allowed again

        var run2 = TestHelpers.NewRun("ironclad");
        run2.State.Player.Entity.Hp = 10;
        TestHelpers.WithCombat(run2, TestHelpers.DummyEnemy(hp: 200, atk: 0));
        run2.Execute("ability rally");
        Assert.Contains(run2.Execute("ability rally"), l => l.Text.Contains("not ready"));
    }

    [Fact]
    public void SanguineIsPricedOnMaxHpAndCannotBeChained()
    {
        var run = TestHelpers.NewRun("hexblade");
        run.State.Player.Entity.Hp = 10; // MaxHp is 30; half-current (5) would be a bargain.
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 0));
        var lines = run.Execute("ability sanguine");
        Assert.Contains(lines, l => l.Text.Contains("cannot pay"));
        Assert.Equal(10, run.State.Player.Entity.Hp);

        run.State.Player.Entity.Hp = 30;
        run.Execute("ability sanguine"); // pays 16 (half of max 32), takes 1 chip → 13 HP.
        Assert.Equal(13, run.State.Player.Entity.Hp);
        // 13 HP is below the 16-HP price: no chain of halving hits.
        Assert.Contains(run.Execute("ability sanguine"), l => l.Text.Contains("cannot pay"));
    }

    [Fact]
    public void AbilityCooldownsResetInANewCombat()
    {
        var run = TestHelpers.NewRun("ironclad");
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 0));
        run.Execute("ability shieldbash");
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 0));
        var lines = run.Execute("ability shieldbash");
        Assert.DoesNotContain(lines, l => l.Text.Contains("not ready"));
    }

    [Fact]
    public void SythebladeBuildsComboAndFinisherScales()
    {
        var run = TestHelpers.NewRun("sytheblade");
        var enemy = TestHelpers.DummyEnemy(hp: 100, atk: 0, name: "Training");
        TestHelpers.WithCombat(run, enemy);

        run.Execute("attack");
        Assert.Equal(1, run.State.Player.Combo);
        run.Execute("attack");
        Assert.Equal(2, run.State.Player.Combo);

        // Finisher needs 2+ combo and consumes all.
        run.Execute("ability finisher");
        Assert.Equal(0, run.State.Player.Combo);
    }

    [Fact]
    public void SythebladeFinisherRequiresCombo()
    {
        var run = TestHelpers.NewRun("sytheblade");
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 100, atk: 0));
        var lines = run.Execute("ability finisher");
        Assert.Contains(lines, l => l.Text.Contains("Not enough combo"));
        Assert.Equal(0, run.State.Player.Combo);
    }

    [Fact]
    public void SmokeVeilGrantsDodgeCharges()
    {
        var run = TestHelpers.NewRun("sytheblade");
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 100, atk: 0));
        run.Execute("attack");
        run.Execute("attack");
        run.Execute("ability smokeveil");
        Assert.True(run.State.Player.Entity.HasStatus(StatusKind.Veil));
        // 2 charges granted; the dummy's retaliation was dodged, consuming exactly one.
        Assert.Equal(1, run.State.Player.Entity.GetStatus(StatusKind.Veil)!.Stacks);
        Assert.Equal(0, run.State.Player.Combo);
    }

    [Fact]
    public void EmbermageRegainsManaEachRound()
    {
        var run = TestHelpers.NewRun("embermage");
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 100, atk: 0));
        Assert.Equal(1, run.State.Player.Mana); // starts at 1
        run.Execute("ability cinderarmor");      // costs 1 → 0, then +1 regen at end of round
        // If the cost had not been paid, regen would push mana to 2.
        Assert.Equal(1, run.State.Player.Mana);
    }

    [Fact]
    public void EmbermageFireboltCostsManaAndBurns()
    {
        var run = TestHelpers.NewRun("embermage");
        run.State.Player.Mana = 2;
        var enemy = TestHelpers.DummyEnemy(hp: 100, atk: 0);
        TestHelpers.WithCombat(run, enemy);
        run.Execute("ability firebolt");
        // 2 spent, +1 regained at end of round.
        Assert.Equal(1, run.State.Player.Mana);
        var roomEnemy = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies.FirstOrDefault();
        Assert.NotNull(roomEnemy);
        Assert.True(roomEnemy!.Entity.HasStatus(StatusKind.Burn));
    }

    [Fact]
    public void BoneShepherdPaysHpForAbilities()
    {
        var run = TestHelpers.NewRun("boneshepherd");
        var hpBefore = run.State.Player.Entity.Hp;
        // 1 HP enemy: Bone Spear kills it, so no retaliation damage muddies the accounting.
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 1, atk: 0));
        run.Execute("ability bonespear");
        Assert.Equal(hpBefore - 4, run.State.Player.Entity.Hp);
    }

    [Fact]
    public void BoneShepherdSummonsSkeletonWithTaunt()
    {
        var run = TestHelpers.NewRun("boneshepherd");
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 100, atk: 0));
        run.Execute("ability summon");
        Assert.Single(run.State.Allies);
        Assert.True(run.State.Allies[0].HasStatus(StatusKind.Taunt));
        // Floor-1 skeleton: 10 + 2 HP, 3 + 0 ATK.
        Assert.Equal(12, run.State.Allies[0].MaxHp);
        Assert.Equal(3, run.State.Allies[0].BaseAttack);
    }

    [Fact]
    public void SkeletonTauntDrawsEnemyAttacks()
    {
        var run = TestHelpers.NewRun("boneshepherd", seed: 5);
        run.State.Player.Entity.Hp = 100;
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 100, atk: 5, name: "Heavy"));
        // Summon twice? Max 2; summon one.
        run.Execute("ability summon"); // costs 6 HP
        var skeleton = run.State.Allies[0];
        var hpBefore = skeleton.Hp;
        // Enemy turn: with Taunt present, the skeleton must be the target.
        run.Execute("defend");
        Assert.True(skeleton.Hp < hpBefore || run.State.Context == RunContext.Dungeon,
            "Taunt should force the enemy to attack the skeleton.");
    }

    [Fact]
    public void HexbladeBasicAttackCostsHpAndHitsHard()
    {
        var run = TestHelpers.NewRun("hexblade");
        var hpBefore = run.State.Player.Entity.Hp;
        // 1 HP enemy dies to the first strike → no retaliation.
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 1, atk: 0));
        run.Execute("attack");
        Assert.Equal(hpBefore - 1, run.State.Player.Entity.Hp); // blood price
    }

    [Fact]
    public void HexbladeSanguineCostsHalfHp()
    {
        var run = TestHelpers.NewRun("hexblade");
        run.State.Player.Entity.Hp = 30;
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 0));
        run.Execute("ability sanguine");
        // Paid half of max HP (32 → 16), then ate exactly 1 chip damage.
        Assert.Equal(13, run.State.Player.Entity.Hp);
        var enemy = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies.First();
        Assert.True(enemy.Entity.HasStatus(StatusKind.Vulnerable));
    }

    [Fact]
    public void CannotPayLethalCost()
    {
        var run = TestHelpers.NewRun("boneshepherd");
        run.State.Player.Entity.Hp = 3; // bone spear costs 4
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 100, atk: 0));
        var lines = run.Execute("ability bonespear");
        Assert.Contains(lines, l => l.Text.Contains("cannot pay"));
        Assert.Equal(3, run.State.Player.Entity.Hp);
    }

    [Fact]
    public void ManaCannotExceedMaximum()
    {
        var cls = ClassesData.Get("embermage");
        Assert.Equal(6, cls.ManaMax);
        var run = TestHelpers.NewRun("embermage");
        run.State.Player.Mana = 6;
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 100, atk: 0));
        run.Execute("defend"); // ends a round → regen should cap at 6
        Assert.Equal(6, run.State.Player.Mana);
    }
}