using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AwaAlchemy.Core;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwaAlchemy;

public sealed record ElementShare(Material Material, string Label, int Count, string ColorHex);

public sealed record ToastItem(
    string Title,
    string Formula,
    string Detail,
    string Glyph,
    string ColorHex,
    bool IsRecipe,
    string Badge);

/// <summary>
/// Shared UI state + command surface for the alchemy bench. All continuous simulation and
/// drawing stays imperative in <see cref="Components.SandboxView"/>; this store only publishes
/// discrete UI facts (selection, discoveries, stats) to the reactive .awaui tree.
/// </summary>
public sealed class AlchemyStore : IDisposable
{
    const string PrefMaterials = "awalchemy.unlocked.v1";
    const string PrefRecipes = "awalchemy.recipes.v1";
    const string PrefScenario = "awalchemy.scenario.v1";

    PreferencesStore? _prefs;
    readonly Queue<ToastItem> _toasts = new();
    readonly int[] _counts = new int[17];
    readonly List<ElementShare> _shares = [];

    long _toastUntilMs;
    long _lastStatsMs;
    int _toastKey;
    string _shareSignature = string.Empty;

    public AlchemyWorld World { get; }

    public State<Material> Selected { get; } = new(Material.Sand);
    public State<bool> Eraser { get; } = new(false);
    public State<int> BrushSize { get; } = new(4);
    public State<bool> Paused { get; } = new(false);
    public State<int> SpeedIndex { get; } = new(1);
    public State<double> Speed { get; } = new(1.0);
    public State<int> UnlockedMask { get; } = new(0);
    public State<int> RecipeMask { get; } = new(0);
    public State<string> ScenarioId { get; } = new("ember-spring");
    public State<IReadOnlyList<ElementShare>> Shares { get; } = new(Array.Empty<ElementShare>());
    public State<int> ParticleCount { get; } = new(0);
    public State<int> GridEpoch { get; } = new(0);
    public State<ToastItem?> Toast { get; } = new((ToastItem?)null);
    public State<int> ToastKey { get; } = new(0);
    public State<bool> ShowRecipeHints { get; } = new(true);

    public int TotalRecipes => MaterialCatalog.Recipes.Count;
    public int TotalMaterials => MaterialCatalog.Paintable.Length;
    public int UnlockedCount => MaterialCatalog.Paintable.Count(m => IsUnlocked(m));
    public int RecipesFound => CountBits((int)RecipeMask.Value, TotalRecipes);

    public AlchemyStore(PreferencesStore? prefs = null)
    {
        _prefs = prefs;
        World = new AlchemyWorld();
        var saved = LoadSavedScenario();
        ScenarioId.Value = saved;
        World.LoadScenario(saved);
        if (_prefs is not null)
        {
            LoadSavedProgress();
        }
        SyncMasks();
        SyncStats(force: true);
        // Sandboxes open in a calm paused state: the first click on “继续” (or a scene change)
        // starts the reactions, so every first discovery is the player's own doing.
        Paused.Value = true;
    }

    /// <summary>Late-binds host preferences (available once the component is mounted).</summary>
    public void AttachPreferences(PreferencesStore? prefs)
    {
        if (prefs is null || ReferenceEquals(_prefs, prefs)) return;
        _prefs = prefs;
        LoadSavedProgress();
        string saved = LoadSavedScenario();
        if (saved != ScenarioId.Value)
        {
            ScenarioId.Value = saved;
            World.LoadScenario(saved);
            World.ClearDiscoveriesQueue();
            GridEpoch.Value++;
        }
        SyncMasks();
        SyncStats(force: true);
    }

    // ---------------------------------------------------------------- preference persistence

    string LoadSavedScenario()
    {
        if (_prefs is null) return "ember-spring";
        string id = _prefs.GetString(PrefScenario, "ember-spring") ?? "ember-spring";
        return Scenarios.Find(id) is null ? "ember-spring" : id;
    }

    void LoadSavedProgress()
    {
        if (_prefs is null) return;
        var materials = new List<Material>();
        string rawM = _prefs.GetString(PrefMaterials, string.Empty) ?? string.Empty;
        if (!string.IsNullOrEmpty(rawM))
        {
            foreach (var part in rawM.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                if (int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) &&
                    id > 0 && id <= (int)Material.Gunpowder)
                {
                    materials.Add((Material)id);
                }
            }
        }

        var recipes = new List<string>();
        string rawR = _prefs.GetString(PrefRecipes, string.Empty) ?? string.Empty;
        if (!string.IsNullOrEmpty(rawR))
        {
            foreach (var part in rawR.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                if (MaterialCatalog.Recipes.Any(r => r.Id == part))
                    recipes.Add(part);
            }
        }

        World.LoadProgress(materials, recipes);
        World.ClearDiscoveriesQueue();
    }

    void SaveProgress()
    {
        if (_prefs is null) return;
        _prefs.SetString(PrefMaterials, string.Join(",", World.UnlockedMaterials().Select(m => ((int)m).ToString(CultureInfo.InvariantCulture))));
        _prefs.SetString(PrefRecipes, string.Join(",", World.UnlockedRecipeIds()));
        _prefs.SetString(PrefScenario, ScenarioId.Value);
        _prefs.Flush();
    }

    // ---------------------------------------------------------------- commands

    public bool IsUnlocked(Material material) => (UnlockedMask.Value & (1 << (int)material)) != 0;

    public bool IsRecipeFound(string recipeId)
    {
        for (int i = 0; i < MaterialCatalog.Recipes.Count; i++)
        {
            if (MaterialCatalog.Recipes[i].Id == recipeId)
                return (RecipeMask.Value & (1 << i)) != 0;
        }
        return false;
    }

    public void SelectMaterial(Material material)
    {
        if (!IsUnlocked(material)) return;
        Selected.Value = material;
        Eraser.Value = false;
    }

    public void ToggleEraser() => Eraser.Value = !Eraser.Value;

    public void SetBrush(int size) => BrushSize.Value = Math.Clamp(size, 1, 10);

    public void NudgeBrush(int delta) => SetBrush(BrushSize.Value + delta);

    public void TogglePause()
    {
        bool next = !Paused.Value;
        Paused.Value = next;
        if (!next) _lastStatsMs = 0;
    }

    public void SetSpeed(int index)
    {
        SpeedIndex.Value = Math.Clamp(index, 0, 3);
        Speed.Value = SpeedIndex.Value switch { 0 => 0.5, 1 => 1.0, 2 => 2.0, _ => 4.0 };
    }

    public void StepOnce()
    {
        World.Step();
        ProcessDiscoveries();
        SyncStats(force: true);
    }

    public void ClearBoard()
    {
        World.Clear();
        GridEpoch.Value++;
        SyncStats(force: true);
    }

    public void LoadScenario(string scenarioId)
    {
        if (Scenarios.Find(scenarioId) is null) return;
        World.LoadScenario(scenarioId);
        World.ClearDiscoveriesQueue();
        ScenarioId.Value = scenarioId;
        Paused.Value = false;
        GridEpoch.Value++;
        _lastStatsMs = 0;
        SyncStats(force: true);
        SaveProgress();
    }

    public void ResetProgress()
    {
        World.ResetDiscoveriesToBase();
        SyncMasks();
        if (!IsUnlocked(Selected.Value))
        {
            Selected.Value = Material.Sand;
            Eraser.Value = false;
        }
        _toasts.Clear();
        Toast.Value = null;
        SaveProgress();
        SyncStats(force: true);
    }

    public void ToggleRecipeHints() => ShowRecipeHints.Value = !ShowRecipeHints.Value;

    public void ShowNotice(string title, string formula, string detail, string glyph, string colorHex)
    {
        _toasts.Enqueue(new ToastItem(title, formula, detail, glyph, colorHex, false, "提示"));
        if (Toast.Value is null) ShowNextToast();
    }

    // ---------------------------------------------------------------- world -> UI

    public void ProcessDiscoveries()
    {
        if (World.PeekDiscoveries().Count == 0) return;
        var events = World.DrainDiscoveries();
        bool any = false;
        foreach (var ev in events)
        {
            any = true;
            _toasts.Enqueue(new ToastItem(
                ev.Title,
                ev.Formula,
                ev.Detail,
                ev.Glyph,
                ev.ColorHex,
                ev.Kind == DiscoveryKind.Recipe,
                ev.Kind == DiscoveryKind.Recipe ? "新配方" : "新元素"));
        }
        if (!any) return;
        SyncMasks();
        SaveProgress();
        if (Toast.Value is null) ShowNextToast();
    }

    public void TickToast()
    {
        long now = Environment.TickCount64;
        if (Toast.Value is not null)
        {
            if (now < _toastUntilMs) return;
            Toast.Value = null;
        }
        if (_toasts.Count > 0)
            ShowNextToast();
    }

    void ShowNextToast()
    {
        if (_toasts.Count == 0)
        {
            Toast.Value = null;
            return;
        }
        var next = _toasts.Dequeue();
        _toastUntilMs = Environment.TickCount64 + 3200;
        _toastKey++;
        ToastKey.Value = _toastKey;
        Toast.Value = next;
    }

    /// <summary>Called every rendered frame by the sandbox. Publishes stats at a calm cadence.</summary>
    public void OnFrame(bool running)
    {
        ProcessDiscoveries();
        TickToast();
        if (!running && _lastStatsMs != 0) return;
        long now = Environment.TickCount64;
        if (now - _lastStatsMs < 600) return;
        _lastStatsMs = now;
        SyncStats(force: false);
    }

    public void SyncMasks()
    {
        UnlockedMask.Value = World.UnlockedMask;
        RecipeMask.Value = World.RecipeMask;
    }

    public void SyncStats(bool force)
    {
        World.FillCounts(_counts);
        int total = 0;
        for (int i = 1; i < _counts.Length; i++) total += _counts[i];
        if (ParticleCount.Value != total) ParticleCount.Value = total;

        _shares.Clear();
        for (int i = 1; i < _counts.Length; i++)
        {
            if (_counts[i] > 0)
                _shares.Add(new ElementShare((Material)i, MaterialCatalog.Info((Material)i).NameZh, _counts[i], MaterialCatalog.Info((Material)i).ColorHex));
        }
        _shares.Sort((a, b) => b.Count.CompareTo(a.Count));

        var visible = new List<ElementShare>();
        if (_shares.Count <= 5)
        {
            visible.AddRange(_shares);
        }
        else
        {
            int other = 0;
            for (int i = 0; i < _shares.Count; i++)
            {
                if (i < 4) visible.Add(_shares[i]);
                else other += _shares[i].Count;
            }
            if (other > 0) visible.Add(new ElementShare(Material.Empty, "其他", other, "#556070"));
        }

        string signature = string.Join("|", visible.Select(s => $"{s.Label}:{s.Count}:{s.ColorHex}"));
        if (force || signature != _shareSignature)
        {
            _shareSignature = signature;
            Shares.Value = visible.ToArray();
        }
    }
static int CountBits(int bits, int max)
    {
        int n = 0;
        for (int i = 0; i < max; i++)
        {
            if ((bits & (1 << i)) != 0) n++;
        }
        return n;
    }

    public void Dispose()
    {
    }
}
