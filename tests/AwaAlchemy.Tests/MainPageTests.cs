using System.Linq;
using AwaAlchemy.Core;
using AwaAlchemy.Pages;
using AwAUI.UI;
using Xunit;

namespace AwaAlchemy.Tests;

public sealed class MainPageTests
{
    [Fact]
    public void MainPage_mounts_and_renders_brand_and_default_scenario()
    {
        var root = new UIRoot();
        root.Mount(new MainPage { PlatformLabel = "HeadlessCI" });
        root.RunFrame();

        string text = root.RootElement.TextContent;
        Assert.Contains("AwaAlchemy", text);
        Assert.Contains("像素炼金实验室", text);
        Assert.Contains("火泉谷", text);
        Assert.Contains("元素调色盘", text);
        Assert.Contains("炼金手记", text);
        Assert.Contains("HeadlessCI", text);
    }

    [Fact]
    public void Store_starts_paused_and_only_unlocked_materials_can_be_selected()
    {
        using var store = new AlchemyStore();
        Assert.True(store.Paused.Value);
        Assert.Equal("ember-spring", store.ScenarioId.Value);
        Assert.Equal(Material.Sand, store.Selected.Value);

        store.SelectMaterial(Material.Lava);
        Assert.Equal(Material.Sand, store.Selected.Value);

        store.SelectMaterial(Material.Water);
        Assert.Equal(Material.Water, store.Selected.Value);

        store.ToggleEraser();
        Assert.True(store.Eraser.Value);
        store.SelectMaterial(Material.Fire);
        Assert.False(store.Eraser.Value);
        Assert.Equal(Material.Fire, store.Selected.Value);
    }

    [Fact]
    public void Store_controls_update_brush_speed_and_scenario()
    {
        using var store = new AlchemyStore();
        store.SetBrush(99);
        Assert.Equal(10, store.BrushSize.Value);
        store.SetBrush(0);
        Assert.Equal(1, store.BrushSize.Value);
        store.NudgeBrush(2);
        Assert.Equal(3, store.BrushSize.Value);

        store.SetSpeed(0);
        Assert.Equal(0.5, store.Speed.Value);
        store.SetSpeed(3);
        Assert.Equal(4.0, store.Speed.Value);

        store.LoadScenario("blank");
        Assert.Equal("blank", store.ScenarioId.Value);
        Assert.False(store.Paused.Value);
        Assert.Equal(0, store.ParticleCount.Value);

        store.World.Paint(20, 20, Material.Sand, 3);
        store.ClearBoard();
        Assert.Equal(0, store.World.TotalParticles());
    }

    [Fact]
    public void Discovery_from_world_flows_into_unlocked_state_and_toast_queue()
    {
        using var store = new AlchemyStore();
        Assert.False(store.IsUnlocked(Material.Glass));

        Assert.True(store.World.UnlockRecipe("glass"));
        store.ProcessDiscoveries();

        Assert.True(store.IsUnlocked(Material.Glass));
        Assert.True(store.IsRecipeFound("glass"));
        Assert.NotNull(store.Toast.Value);
        Assert.Equal("琉璃", store.Toast.Value!.Title);
        Assert.Equal("新配方", store.Toast.Value.Badge);
        Assert.Equal("玻璃", MaterialCatalog.Info(Material.Glass).NameZh);
    }

    [Fact]
    public void Reset_progress_restores_base_palette_and_clears_toast()
    {
        using var store = new AlchemyStore();
        store.World.UnlockRecipe("lava");
        store.World.UnlockRecipe("blast");
        store.ProcessDiscoveries();
        store.SelectMaterial(Material.Lava);
        Assert.Equal(Material.Lava, store.Selected.Value);

        store.ResetProgress();
        Assert.Equal(8, store.UnlockedCount);
        Assert.Equal(0, store.RecipesFound);
        Assert.False(store.IsUnlocked(Material.Lava));
        Assert.Equal(Material.Sand, store.Selected.Value);
        Assert.Null(store.Toast.Value);
    }

    [Fact]
    public void MainView_reacts_to_selection_discoveries_and_pause_state()
    {
        using var store = new AlchemyStore();
        var root = new UIRoot();
        root.Mount(new MainView { Store = store, PlatformLabel = "WebAssembly" });
        root.RunFrame();

        Assert.Contains("WebAssembly", root.RootElement.TextContent);
        Assert.Contains("已暂停", root.RootElement.TextContent);

        store.SelectMaterial(Material.Water);
        root.RunFrame();
        Assert.Contains("水 · Water", root.RootElement.TextContent);

        store.World.UnlockRecipe("glass");
        store.ProcessDiscoveries();
        root.RunFrame();
        Assert.Contains("新配方", root.RootElement.TextContent);
        Assert.Contains("琉璃", root.RootElement.TextContent);
        Assert.Contains("9 / 16", root.RootElement.TextContent);

        store.TogglePause();
        root.RunFrame();
        Assert.Contains("运行中", root.RootElement.TextContent);
    }

    [Fact]
    public void MainView_exposes_mobile_tabs_and_platform_badge()
    {
        using var store = new AlchemyStore();
        var root = new UIRoot();
        root.Mount(new MainView { Store = store, PlatformLabel = "Android" });
        root.RunFrame();

        string text = root.RootElement.TextContent;
        Assert.Contains("Android", text);
        Assert.Contains("反应场", text);
        Assert.Contains("元素", text);
        Assert.Contains("图鉴", text);
        Assert.Contains("沙", text);
    }

    [Fact]
    public void StepOnce_while_paused_advances_world_and_updates_particles()
    {
        using var store = new AlchemyStore();
        store.LoadScenario("ember-spring");
        int tickBefore = store.World.Tick;
        store.TogglePause();
        Assert.True(store.Paused.Value);
        store.StepOnce();
        Assert.Equal(tickBefore + 1, store.World.Tick);
        Assert.True(store.ParticleCount.Value > 100);
    }
}
