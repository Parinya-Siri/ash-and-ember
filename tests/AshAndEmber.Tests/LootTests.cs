using AshAndEmber.Core;
using Xunit;

namespace AshAndEmber.Tests;

public class LootTests
{
    [Fact]
    public void GeneratedItemsHaveSensibleStats()
    {
        var rng = new Rng(7);
        for (var floor = 1; floor <= 5; floor++)
        {
            for (var i = 0; i < 50; i++)
            {
                var item = LootSystem.GenerateItem(floor, rng);
                Assert.False(string.IsNullOrWhiteSpace(item.Name));
                Assert.True(item.Value > 0);
                switch (item.Kind)
                {
                    case ItemKind.Weapon:
                        Assert.True(item.Mods.GetValueOrDefault(StatMod.Attack, 0) >= 1);
                        break;
                    case ItemKind.Armor:
                        Assert.True(item.Mods.Values.Sum() != 0 || item.Affix != AffixKind.None);
                        break;
                }
            }
        }
    }

    [Fact]
    public void RaritySkewsRicherWithDepth()
    {
        var rng = new Rng(8);
        var shallowRare = 0;
        var deepRare = 0;
        for (var i = 0; i < 2000; i++)
        {
            if (LootSystem.GenerateItem(1, rng).Rarity == Rarity.Rare) shallowRare++;
            if (LootSystem.GenerateItem(4, rng).Rarity == Rarity.Rare) deepRare++;
        }
        Assert.True(deepRare > shallowRare, $"deep rares ({deepRare}) should outnumber shallow ({shallowRare})");
    }

    [Fact]
    public void AffixedItemsCarryTheAffixPremium()
    {
        // Affixes are power, so they must cost more (b7f62e F-02, decided (a)).
        var rng = new Rng(11);
        var sawAffixed = false;
        for (var i = 0; i < 2000; i++)
        {
            var item = LootSystem.GenerateItem(5, rng);
            var atk = item.Mods.GetValueOrDefault(StatMod.Attack, 0);
            var def = item.Mods.GetValueOrDefault(StatMod.Defense, 0);
            var hp = item.Mods.GetValueOrDefault(StatMod.MaxHp, 0);
            var crit = item.Mods.GetValueOrDefault(StatMod.CritChance, 0);
            var baseValue = item.Kind switch
            {
                ItemKind.Weapon => 15 + atk * 8,
                ItemKind.Armor => 15 + def * 10 + hp * 2,
                _ => 20 + atk * 6 + def * 8 + hp * 2 + crit * 4,
            };
            if (item.Affix != AffixKind.None)
            {
                sawAffixed = true;
                Assert.Equal(baseValue + LootSystem.AffixPremium, item.Value);
            }
            else
            {
                Assert.Equal(baseValue, item.Value);
            }
        }
        Assert.True(sawAffixed, "expected affixed items in 2000 generations");
    }

    [Fact]
    public void MerchantStockHasPotionsGearAndUtility()
    {
        var rng = new Rng(9);
        var stock = LootSystem.MerchantStock(3, rng);
        Assert.Contains(stock, i => i.Consumable is ConsumableKind.HealingPotion or ConsumableKind.GreaterHealing);
        Assert.Contains(stock, i => i.Consumable == ConsumableKind.Curseling);
        Assert.Contains(stock, i => i.Kind == ItemKind.Weapon);
        Assert.Contains(stock, i => i.Kind == ItemKind.Armor);
        Assert.All(stock, i => Assert.True(i.Value > 0));
    }

    [Fact]
    public void CursedItemsAreStrongButCostly()
    {
        var rng = new Rng(10);
        for (var i = 0; i < 30; i++)
        {
            var cursed = ItemsData.MakeCursed(rng);
            Assert.True(cursed.Cursed);
            Assert.Equal(Rarity.Cursed, cursed.Rarity);
            var positive = cursed.Mods.Values.Where(v => v > 0).Sum();
            var negative = cursed.Mods.Values.Where(v => v < 0).Sum();
            Assert.True(positive > 0, "cursed items should have a benefit");
            Assert.True(negative < 0, "cursed items should have a drawback");
        }
    }

    [Fact]
    public void CurselingRemovesCurseFromEquippedItem()
    {
        var run = TestHelpers.NewRun();
        var cursed = ItemsData.MakeCursed(new Rng(3));
        // Equip the cursed item directly.
        run.State.Player.Trinket = cursed;
        RunController.RecalculateStats(run.State);
        run.State.Player.Inventory.Add(ItemsData.Curseling());
        run.Execute("use curseling");
        Assert.False(run.State.Player.Trinket.Cursed);
    }

    [Fact]
    public void CursedItemsCannotBeDroppedOrReplaced()
    {
        var run = TestHelpers.NewRun();
        var cursed = ItemsData.MakeCursed(new Rng(4));
        run.State.Player.Weapon = cursed;
        RunController.RecalculateStats(run.State);

        run.State.Player.Inventory.Add(ItemsData.MakeWeapon("Test Blade", 2));
        var lines = run.Execute("equip test blade");
        Assert.Contains(lines, l => l.Text.Contains("curse"));
        Assert.Same(cursed, run.State.Player.Weapon);
    }

    [Fact]
    public void StrengthElixirIsPermanentForTheRun()
    {
        var run = TestHelpers.NewRun();
        var atkBefore = run.State.Player.Entity.BaseAttack;
        run.State.Player.Inventory.Add(ItemsData.StrengthElixir());
        run.Execute("use strength elixir");
        Assert.Equal(atkBefore + 2, run.State.Player.Entity.BaseAttack);
    }

    [Fact]
    public void TakeAllCollectsEverything()
    {
        var run = TestHelpers.NewRun(seed: 21);
        var room = run.State.Map.Room(run.State.CurrentRoomId);
        // Force a loot room.
        room.Content.Kind = RoomContentType.Loot;
        room.Content.Loot.Add(ItemsData.HealingPotion());
        room.Content.Loot.Add(ItemsData.MakeWeapon("Test Axe", 2));
        room.Content.LootGold = 15;
        var invBefore = run.State.Player.Inventory.Count;
        run.Execute("take all");
        Assert.Equal(invBefore + 2, run.State.Player.Inventory.Count);
        Assert.Equal(15, run.State.Gold - 10); // started with 10 gold
        Assert.True(room.Content.Consumed);
    }
}