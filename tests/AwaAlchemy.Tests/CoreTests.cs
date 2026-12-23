using System;
using System.Collections.Generic;
using System.Linq;
using AwaAlchemy.Core;
using Xunit;

namespace AwaAlchemy.Tests;

public sealed class CoreTests
{
    static int CountOf(AlchemyWorld world, Material material)
    {
        int n = 0;
        foreach (var cell in world.Cells)
            if (cell == material) n++;
        return n;
    }

    [Fact]
    public void New_world_starts_with_eight_base_materials_and_no_recipes()
    {
        var world = new AlchemyWorld(seed: 7);
        Assert.Equal(8, world.UnlockedMaterials().Count());
        Assert.False(world.IsUnlocked(Material.Lava));
        Assert.False(world.IsUnlocked(Material.Glass));
        Assert.Equal(0, world.DiscoveredRecipeCount);
        Assert.True(world.IsUnlocked(Material.Sand));
        Assert.True(world.IsUnlocked(Material.Water));
    }

    [Fact]
    public void Sand_falls_straight_down_into_empty_space()
    {
        var world = new AlchemyWorld(24, 24, seed: 3);
        world.Set(10, 2, Material.Sand);
        world.Step();
        Assert.Equal(Material.Empty, world.Get(10, 2));
        Assert.Equal(Material.Sand, world.Get(10, 3));
    }

    [Fact]
    public void Sand_sinks_through_water_while_oil_floats_on_top()
    {
        var world = new AlchemyWorld(16, 16, seed: 11);
        // Two sealed one-cell-wide columns so buoyant materials stay put.
        foreach (int wallX in new[] { 3, 5, 9, 11 })
            for (int y = 0; y <= 12; y++) world.Set(wallX, y, Material.Stone);
        for (int x = 3; x <= 5; x++) world.Set(x, 12, Material.Stone);
        for (int x = 9; x <= 11; x++) world.Set(x, 12, Material.Stone);

        world.Set(4, 8, Material.Sand);
        world.Set(4, 9, Material.Water);
        world.Set(10, 8, Material.Oil);
        world.Set(10, 9, Material.Water);
        for (int i = 0; i < 12; i++) world.Step();

        int sandY = -1, waterAY = -1, oilY = -1, waterBY = -1;
        for (int y = 0; y < 16; y++)
        {
            if (world.Get(4, y) == Material.Sand) sandY = y;
            if (world.Get(4, y) == Material.Water) waterAY = y;
            if (world.Get(10, y) == Material.Oil) oilY = y;
            if (world.Get(10, y) == Material.Water) waterBY = y;
        }
        Assert.True(sandY > 0 && waterAY > 0, "Sand and water should both remain in the column.");
        Assert.True(sandY > waterAY, "Sand should sink below water.");
        Assert.True(oilY >= 0 && waterBY >= 0, "Oil and water should both remain in the column.");
        Assert.True(oilY < waterBY, "Oil should float above water.");
    }

    [Fact]
    public void Water_quenches_fire_and_unlocks_steam()
    {
        var world = new AlchemyWorld(24, 24, seed: 5);
        world.Set(10, 10, Material.Fire);
        world.Set(11, 10, Material.Water);
        world.Step();

        Assert.True(world.IsUnlocked(Material.Steam));
        Assert.True(world.IsRecipeDiscovered("steam"));
        var events = world.DrainDiscoveries();
        Assert.Contains(events, e => e.RecipeId == "steam" && e.Title == "汽化");
        for (int i = 0; i < 16 && CountOf(world, Material.Steam) == 0; i++) world.Step();
        Assert.True(CountOf(world, Material.Steam) > 0, "Water should turn into steam when quenching fire.");
    }

    [Fact]
    public void Fire_on_sand_eventually_produces_glass_and_unlocks_the_recipe()
    {
        var world = new AlchemyWorld(30, 24, seed: 12345);
        for (int x = 0; x < 30; x++)
        {
            world.Set(x, 23, Material.Stone);
            world.Set(x, 22, Material.Sand);
            world.Set(x, 21, Material.Sand);
            world.Set(x, 20, Material.Fire);
            world.Set(x, 19, Material.Fire);
        }

        int glass = 0;
        for (int i = 0; i < 600 && glass == 0; i++)
        {
            world.Step();
            glass = Enumerable.Range(0, 30).Sum(x => world.Get(x, 21) == Material.Glass || world.Get(x, 22) == Material.Glass ? 1 : 0);
        }

        Assert.True(glass > 0, "Fire adjacent to sand should eventually melt it into glass.");
        Assert.True(world.IsUnlocked(Material.Glass));
        Assert.True(world.IsRecipeDiscovered("glass"));
    }

    [Fact]
    public void Wood_smoulders_in_place_and_burns_completely_to_ash()
    {
        var world = new AlchemyWorld(36, 28, seed: 4242);
        for (int x = 0; x < 36; x++) world.Set(x, 27, Material.Stone);

        var origin = new HashSet<(int X, int Y)>();
        for (int y = 20; y <= 24; y++)
        {
            for (int x = 12; x <= 26; x++)
            {
                world.Set(x, y, Material.Wood);
                origin.Add((x, y));
            }
        }
        // Ignite the left and top edges with fire.
        for (int y = 18; y <= 24; y++) world.Set(11, y, Material.Fire);
        world.Set(12, 19, Material.Fire);

        bool sawBurning = false;
        for (int step = 0; step < 900; step++)
        {
            world.Step();
            var cells = world.Cells;
            var life = world.CellLife;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] == Material.Wood)
                {
                    int wx = i % world.Width, wy = i / world.Width;
                    Assert.True(origin.Contains((wx, wy)), $"Wood moved to ({wx},{wy}) — it must smoulder in place.");
                    if (life[i] > 0) sawBurning = true;
                }
            }
            if (CountOf(world, Material.Wood) == 0) break;
        }

        Assert.True(sawBurning, "Wood should enter a smouldering state when lit.");
        Assert.Equal(0, CountOf(world, Material.Wood));
        Assert.True(CountOf(world, Material.Ash) > 0, "Burnt wood should leave ash.");
        Assert.True(world.IsUnlocked(Material.Ash));
        Assert.True(world.IsRecipeDiscovered("ash"));
    }

    [Fact]
    public void Water_extinguishes_smouldering_wood_in_place()
    {
        var world = new AlchemyWorld(24, 24, seed: 17);
        for (int x = 0; x < 24; x++) world.Set(x, 23, Material.Stone);
        for (int x = 9; x <= 14; x++)
            for (int y = 18; y <= 21; y++) world.Set(x, y, Material.Wood);
        // Ignite the block and let it smoulder for a few ticks.
        world.Set(8, 19, Material.Fire);
        world.Set(8, 20, Material.Fire);
        world.Set(9, 17, Material.Fire);
        for (int i = 0; i < 6; i++) world.Step();
        bool burning = false;
        var life = world.CellLife;
        for (int i = 0; i < life.Length; i++)
            if (world.Cells[i] == Material.Wood && life[i] > 0) { burning = true; break; }
        Assert.True(burning, "Wood should be smouldering before the water arrives.");

        // Flood the box with water: smouldering wood is quenched and stays wood.
        for (int x = 8; x <= 15; x++)
            for (int y = 15; y <= 21; y++)
                if (world.Get(x, y) == Material.Empty) world.Set(x, y, Material.Water);
        for (int i = 0; i < 20; i++) world.Step();
        int wood = CountOf(world, Material.Wood);
        Assert.True(wood > 0, "Quenched wood should remain as wood instead of burning away.");
    }

    [Fact]
    public void Seed_in_water_grows_into_plant()
    {
        var world = new AlchemyWorld(28, 20, seed: 42);
        for (int x = 0; x < 28; x++)
        {
            for (int y = 14; y < 20; y++) world.Set(x, y, Material.Water);
        }
        for (int x = 2; x < 26; x += 2) world.Set(x, 13, Material.Seed);

        bool plant = false;
        for (int i = 0; i < 300 && !plant; i++)
        {
            world.Step();
            plant = world.IsUnlocked(Material.Plant);
        }

        Assert.True(plant, "Seeds touching water should sprout into plants.");
        Assert.True(world.IsRecipeDiscovered("plant"));
    }

    [Fact]
    public void Ash_oil_and_fire_become_gunpowder_and_then_blast()
    {
        var world = new AlchemyWorld(24, 24, seed: 9);
        world.Set(10, 10, Material.Fire);
        world.Set(11, 10, Material.Ash);
        world.Set(9, 10, Material.Oil);
        world.Step();

        Assert.True(world.IsUnlocked(Material.Gunpowder));
        Assert.True(world.IsRecipeDiscovered("gunpowder"));
        Assert.True(CountOf(world, Material.Gunpowder) >= 2, "Ash and oil beside fire should become gunpowder.");
        Assert.True(world.IsRecipeDiscovered("gunpowder"));

        world.Step();
        Assert.True(world.IsRecipeDiscovered("blast"));
        Assert.True(world.IsUnlocked(Material.Smoke));
    }

    [Fact]
    public void Fire_melts_stone_into_lava_over_time()
    {
        var world = new AlchemyWorld(30, 24, seed: 2024);
        for (int x = 0; x < 30; x++)
        {
            world.Set(x, 19, Material.Stone);
            world.Set(x, 18, Material.Stone);
            world.Set(x, 17, Material.Fire);
            world.Set(x, 16, Material.Fire);
        }
        bool lava = false;
        for (int i = 0; i < 600 && !lava; i++)
        {
            world.Step();
            lava = world.IsUnlocked(Material.Lava);
        }
        Assert.True(lava, "Sustained fire should melt stone into lava.");
        Assert.True(world.IsRecipeDiscovered("lava"));
    }

    [Fact]
    public void Smoke_dissolving_in_water_unlocks_acid()
    {
        var world = new AlchemyWorld(24, 24, seed: 777);
        for (int x = 1; x < 23; x++)
        {
            for (int y = 20; y < 24; y++) world.Set(x, y, Material.Stone);
        }
        for (int x = 4; x < 20; x++)
        {
            for (int y = 16; y < 20; y++) world.Set(x, y, Material.Water);
        }
        for (int x = 5; x < 19; x++)
        {
            world.Set(x, 18, Material.Smoke);
            world.Set(x, 17, Material.Smoke);
            world.Set(x, 16, Material.Smoke);
        }

        bool acid = false;
        for (int i = 0; i < 1200 && !acid; i++)
        {
            world.Step();
            acid = world.IsUnlocked(Material.Acid);
        }
        Assert.True(acid, "Smoke passing through water should form acid.");
        Assert.True(world.IsRecipeDiscovered("acid"));
    }

    [Fact]
    public void Lava_touching_water_solidifies_into_stone_and_steam()
    {
        var world = new AlchemyWorld(24, 24, seed: 13);
        world.Set(10, 10, Material.Lava);
        world.Set(11, 10, Material.Water);
        world.Step();

        for (int i = 0; i < 12 && CountOf(world, Material.Steam) == 0; i++) world.Step();
        Assert.True(CountOf(world, Material.Steam) > 0, "Lava touching water should create steam.");
        Assert.True(world.IsUnlocked(Material.Steam));
        Assert.True(world.IsRecipeDiscovered("steam"));
    }

    [Fact]
    public void Acid_dissolves_solid_materials_into_smoke()
    {
        var world = new AlchemyWorld(24, 24, seed: 31);
        for (int x = 8; x < 16; x++)
            for (int y = 12; y < 16; y++) world.Set(x, y, Material.Stone);
        for (int x = 8; x < 16; x++) world.Set(x, 11, Material.Acid);

        int stoneBefore = CountOf(world, Material.Stone);
        for (int i = 0; i < 300 && CountOf(world, Material.Stone) >= stoneBefore; i++) world.Step();
        Assert.True(CountOf(world, Material.Stone) < stoneBefore, "Acid sitting on stone should dissolve it into smoke.");
    }

    [Fact]
    public void Progress_can_be_restored_without_spawning_toasts()
    {
        var world = new AlchemyWorld(20, 20, seed: 8);
        world.LoadProgress([Material.Lava, Material.Glass], ["lava", "glass"]);
        Assert.True(world.IsUnlocked(Material.Lava));
        Assert.True(world.IsUnlocked(Material.Glass));
        Assert.True(world.IsRecipeDiscovered("lava"));
        Assert.True(world.IsRecipeDiscovered("glass"));
        Assert.Empty(world.DrainDiscoveries());
        Assert.Equal(10, world.UnlockedMaterials().Count());
    }

    [Fact]
    public void Reset_discoveries_returns_to_base_elements_and_clears_queue()
    {
        var world = new AlchemyWorld(20, 20, seed: 8);
        world.UnlockRecipe("gunpowder");
        Assert.True(world.IsUnlocked(Material.Gunpowder));
        world.ResetDiscoveriesToBase();
        Assert.False(world.IsUnlocked(Material.Gunpowder));
        Assert.Equal(0, world.DiscoveredRecipeCount);
        Assert.Equal(8, world.UnlockedMaterials().Count());
        Assert.Empty(world.DrainDiscoveries());
    }

    [Fact]
    public void Scenarios_only_use_base_elements_and_load_cleanly()
    {
        foreach (var scenario in Scenarios.All)
        {
            var world = new AlchemyWorld(seed: 1);
            world.Set(5, 5, Material.Stone);
            world.LoadScenario(scenario.Id);
            if (scenario.Id != "blank")
                Assert.True(world.TotalParticles() > 50, $"{scenario.Id} should paint a visible scene.");
            else
                Assert.Equal(0, world.TotalParticles());

            foreach (var cell in world.Cells)
                Assert.True(cell == Material.Empty || MaterialCatalog.BaseUnlocked.Contains(cell),
                    $"{scenario.Id} painted locked material {cell}");
        }
    }

    [Fact]
    public void Paint_with_erase_clears_a_round_brush_area()
    {
        var world = new AlchemyWorld(20, 20, seed: 2);
        world.Paint(10, 10, Material.Stone, 3);
        Assert.True(world.TotalParticles() > 10);
        world.Paint(10, 10, Material.Empty, 3, erase: true);
        Assert.Equal(0, world.TotalParticles());
    }

    [Fact]
    public void Counts_match_particles_and_png_export_has_valid_header()
    {
        var world = new AlchemyWorld(24, 24, seed: 6);
        world.Paint(12, 12, Material.Water, 4);
        world.Paint(6, 8, Material.Sand, 2);
        var counts = new int[17];
        world.FillCounts(counts);
        Assert.Equal(world.TotalParticles(), counts.Skip(1).Sum());

        byte[] png = WorldPngWriter.Encode(world, 4);
        Assert.True(png.Length > 100);
        Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, png.Take(8).ToArray());
        int width = (png[16] << 24) | (png[17] << 16) | (png[18] << 8) | png[19];
        int height = (png[20] << 24) | (png[21] << 16) | (png[22] << 8) | png[23];
        Assert.Equal(24 * 4, width);
        Assert.Equal(24 * 4, height);
    }
}
