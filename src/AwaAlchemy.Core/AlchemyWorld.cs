using System;
using System.Collections.Generic;

namespace AwaAlchemy.Core;

/// <summary>
/// Deterministic falling-sand alchemy world. Pure C# with zero platform dependencies so the
/// same simulation runs on desktop, WebAssembly and headless CI.
/// </summary>
public sealed class AlchemyWorld
{
    public const int DefaultWidth = 180;
    public const int DefaultHeight = 144;

    readonly Material[] _cells;
    readonly byte[] _life;
    readonly bool[] _moved;
    readonly Queue<DiscoveryEvent> _pending = new();

    int _tick;
    int _unlockedBits;
    int _recipeBits;

    uint _rng;

    public int Width { get; }
    public int Height { get; }
    public int Tick => _tick;
    public int CellCount => _cells.Length;

    /// <summary>Direct read-only view of the grid for the renderer (row-major, width * height).</summary>
    public ReadOnlySpan<Material> Cells => _cells;

    /// <summary>Per-cell secondary state (burn life for wood/plant, lifetime for gases).</summary>
    public ReadOnlySpan<byte> CellLife => _life;

    public AlchemyWorld(
        int width = DefaultWidth,
        int height = DefaultHeight,
        uint seed = 0,
        IEnumerable<Material>? unlocked = null,
        IEnumerable<string>? recipes = null)
    {
        if (width < 8 || height < 8)
            throw new ArgumentOutOfRangeException(nameof(width), "The alchemy grid must be at least 8x8.");
        if (width > 1200 || height > 1200)
            throw new ArgumentOutOfRangeException(nameof(width), "The alchemy grid is too large.");

        Width = width;
        Height = height;
        _cells = new Material[width * height];
        _life = new byte[width * height];
        _moved = new bool[width * height];
        _rng = seed == 0 ? 0xA5A5_1F3Du : seed;

        foreach (var m in MaterialCatalog.BaseUnlocked)
            GrantMaterial(m, notify: false);

        if (unlocked is not null)
        {
            foreach (var m in unlocked)
                GrantMaterial(m, notify: false);
        }

        if (recipes is not null)
        {
            foreach (var id in recipes)
                GrantRecipe(id, notify: false);
        }
    }

    public int UnlockedMask => _unlockedBits;
    public int RecipeMask => _recipeBits;

    public bool IsUnlocked(Material material) =>
        material is Material.Empty || (_unlockedBits & (1 << (int)material)) != 0;

    public bool IsRecipeDiscovered(string recipeId)
    {
        for (int i = 0; i < MaterialCatalog.Recipes.Count; i++)
        {
            if (MaterialCatalog.Recipes[i].Id == recipeId)
                return (_recipeBits & (1 << i)) != 0;
        }
        return false;
    }

    public int DiscoveredRecipeCount
    {
        get
        {
            int n = 0;
            int bits = _recipeBits;
            while (bits != 0)
            {
                n += bits & 1;
                bits >>= 1;
            }
            return n;
        }
    }

    public int DiscoveredMaterialCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < MaterialCatalog.Paintable.Length; i++)
            {
                if (IsUnlocked(MaterialCatalog.Paintable[i])) n++;
            }
            return n;
        }
    }

    public IReadOnlyList<DiscoveryEvent> PeekDiscoveries() => _pending.ToArray();

    public DiscoveryEvent[] DrainDiscoveries()
    {
        if (_pending.Count == 0) return [];
        var result = _pending.ToArray();
        _pending.Clear();
        return result;
    }

    public Material Get(int x, int y) =>
        (uint)x < (uint)Width && (uint)y < (uint)Height ? _cells[y * Width + x] : Material.Empty;

    public byte LifeAt(int x, int y) =>
        (uint)x < (uint)Width && (uint)y < (uint)Height ? _life[y * Width + x] : (byte)0;

    /// <summary>Directly writes a cell (scenario/tests). Does not unlock discoveries.</summary>
    public void Set(int x, int y, Material material)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return;
        int i = y * Width + x;
        _cells[i] = material;
        _life[i] = material switch
        {
            Material.Fire => (byte)(22 + (int)(Next() % 26)),
            Material.Steam => (byte)(110 + (int)(Next() % 90)),
            Material.Smoke => (byte)(70 + (int)(Next() % 70)),
            _ => (byte)0,
        };
    }

    public void Clear()
    {
        Array.Clear(_cells);
        Array.Clear(_life);
        Array.Clear(_moved);
    }

    /// <summary>Paints a round brush blob. Empty + erase clears; locked materials are still accepted in core.</summary>
    public void Paint(int cx, int cy, Material material, int radius, bool erase = false)
    {
        if (erase) material = Material.Empty;
        if (material == Material.Empty)
        {
            int r0 = Math.Max(0, radius);
            long rr = (long)(r0 + 1) * (r0 + 1);
            for (int dy = -r0; dy <= r0; dy++)
            {
                int y = cy + dy;
                if ((uint)y >= (uint)Height) continue;
                for (int dx = -r0; dx <= r0; dx++)
                {
                    if ((long)dx * dx + (long)dy * dy > rr) continue;
                    int x = cx + dx;
                    if ((uint)x >= (uint)Width) continue;
                    int i = y * Width + x;
                    _cells[i] = Material.Empty;
                    _life[i] = 0;
                }
            }
            return;
        }

        if (material == Material.Steam || material == Material.Smoke)
        {
            int r0 = Math.Max(0, radius);
            for (int dy = -r0; dy <= r0; dy++)
            {
                int y = cy + dy;
                if ((uint)y >= (uint)Height) continue;
                for (int dx = -r0; dx <= r0; dx++)
                {
                    if (dx * dx + dy * dy > r0 * r0) continue;
                    int x = cx + dx;
                    if ((uint)x >= (uint)Width) continue;
                    if ((Next() & 3) != 0) continue;
                    Set(x, y, material);
                }
            }
            return;
        }

        int rr2 = radius * radius + radius;
        for (int dy = -radius; dy <= radius; dy++)
        {
            int y = cy + dy;
            if ((uint)y >= (uint)Height) continue;
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (dx * dx + dy * dy > rr2) continue;
                int x = cx + dx;
                if ((uint)x >= (uint)Width) continue;
                Set(x, y, material);
            }
        }
    }

    /// <summary>Loads a scenario preset built from base materials only (no free discoveries).</summary>
    public void LoadScenario(string scenarioId)
    {
        Clear();
        Scenarios.Paint(this, scenarioId);
    }

    public void FillCounts(Span<int> counts)
    {
        counts.Slice(0, 17).Clear();
        for (int i = 0; i < _cells.Length; i++)
            counts[(int)_cells[i]]++;
    }

    public int TotalParticles()
    {
        int n = 0;
        for (int i = 0; i < _cells.Length; i++)
        {
            if (_cells[i] != Material.Empty) n++;
        }
        return n;
    }

    /// <summary>Advances the whole simulation by one fixed step.</summary>
    public void Step()
    {
        _tick++;
        Array.Clear(_moved);
        Reactions();
        Physics();
    }

    /// <summary>Advances up to <paramref name="steps"/> fixed steps. Returns steps executed.</summary>
    public int StepMany(int steps)
    {
        for (int i = 0; i < steps; i++) Step();
        return steps;
    }

    // ---------------------------------------------------------------- discoveries

    void GrantMaterial(Material material, bool notify)
    {
        if (material == Material.Empty) return;
        int bit = 1 << (int)material;
        if ((_unlockedBits & bit) != 0) return;
        _unlockedBits |= bit;
        if (!notify) return;
        var info = MaterialCatalog.Info(material);
        _pending.Enqueue(new DiscoveryEvent(
            DiscoveryKind.Material,
            string.Empty,
            info.NameZh,
            $"新元素 · {info.NameEn}",
            info.Tagline,
            info.Glyph,
            info.ColorHex,
            material));
    }

    void GrantRecipe(string recipeId, bool notify)
    {
        int index = -1;
        for (int i = 0; i < MaterialCatalog.Recipes.Count; i++)
        {
            if (MaterialCatalog.Recipes[i].Id == recipeId)
            {
                index = i;
                break;
            }
        }
        if (index < 0) return;
        int bit = 1 << index;
        if ((_recipeBits & bit) != 0) return;
        _recipeBits |= bit;
        var recipe = MaterialCatalog.Recipes[index];
        if (recipe.Unlocks is { } unlocked)
            GrantMaterial(unlocked, notify: false);
        if (!notify) return;

        _pending.Enqueue(new DiscoveryEvent(
            DiscoveryKind.Recipe,
            recipe.Id,
            recipe.Name,
            recipe.Formula,
            recipe.Unlocks is { } m
                ? $"解锁新元素「{MaterialCatalog.Info(m).NameZh}」"
                : recipe.Hint,
            recipe.Glyph,
            recipe.ColorHex,
            recipe.Unlocks));
    }

    void DiscoverRecipe(string recipeId) => GrantRecipe(recipeId, notify: true);

    void DiscoverForMaterial(Material material)
    {
        if (MaterialCatalog.RecipeIdFor(material) is { } id)
            DiscoverRecipe(id);
    }

    /// <summary>Grants a recipe by id at runtime (used by tests and tools).</summary>
    public bool UnlockRecipe(string recipeId)
    {
        bool had = IsRecipeDiscovered(recipeId);
        GrantRecipe(recipeId, notify: true);
        return !had && IsRecipeDiscovered(recipeId);
    }

    /// <summary>Grants a material at runtime (used by tests and tools).</summary>
    public bool UnlockMaterial(Material material)
    {
        bool had = IsUnlocked(material);
        GrantMaterial(material, notify: true);
        return !had && IsUnlocked(material);
    }

    public void ClearDiscoveriesQueue() => _pending.Clear();

    public void LoadProgress(IEnumerable<Material> unlocked, IEnumerable<string> recipes)
    {
        _pending.Clear();
        foreach (var m in unlocked)
            GrantMaterial(m, notify: false);
        foreach (var id in recipes)
            GrantRecipe(id, notify: false);
    }

    public IEnumerable<Material> UnlockedMaterials()
    {
        for (int i = 0; i < MaterialCatalog.Paintable.Length; i++)
        {
            var m = MaterialCatalog.Paintable[i];
            if (IsUnlocked(m)) yield return m;
        }
    }

    public IEnumerable<string> UnlockedRecipeIds()
    {
        for (int i = 0; i < MaterialCatalog.Recipes.Count; i++)
        {
            if ((_recipeBits & (1 << i)) != 0)
                yield return MaterialCatalog.Recipes[i].Id;
        }
    }

    public void ResetDiscoveriesToBase()
    {
        _unlockedBits = 0;
        _recipeBits = 0;
        _pending.Clear();
        foreach (var m in MaterialCatalog.BaseUnlocked)
            GrantMaterial(m, notify: false);
    }

    // ---------------------------------------------------------------- RNG

    uint Next()
    {
        // SplitMix32: well-mixed low bits (xorshift32's low bits could correlate on small seeds,
        // which skews rare reaction rolls).
        _rng += 0x9E37_79B9u;
        uint z = _rng;
        z = (z ^ (z >> 16)) * 0x85EB_CA6Bu;
        z = (z ^ (z >> 13)) * 0xC2B2_AE35u;
        return z ^ (z >> 16);
    }

    int RandomInt(int max) => max <= 1 ? 0 : (int)(Next() % (uint)max);

    // ---------------------------------------------------------------- reactions

    void Reactions()
    {
        for (int y = Height - 1; y >= 0; y--)
        {
            for (int x = 0; x < Width; x++)
            {
                int idx = y * Width + x;
                switch (_cells[idx])
                {
                    case Material.Fire:
                        ReactFire(x, y, idx);
                        break;
                    case Material.Seed:
                        ReactSeed(x, y, idx);
                        break;
                    case Material.Smoke:
                        ReactSmoke(x, y, idx);
                        break;
                    case Material.Lava:
                        ReactLava(x, y, idx);
                        break;
                    case Material.Acid:
                        ReactAcid(x, y, idx);
                        break;
                    case Material.Wood:
                    case Material.Plant:
                        if (_life[idx] > 0) ReactBurningSolid(x, y, idx);
                        break;
                }
            }
        }
    }

    /// <summary>Sets a smouldering lifetime on an in-place solid fuel cell (wood / plant).</summary>
    void IgniteSolid(int idx) => _life[idx] = (byte)(70 + (int)(Next() % 55));

    /// <summary>
    /// Wood and plants burn in place: the cell slowly chars into ash (falling as powder) instead of
    /// turning into a rising fire cell. Flames only appear as short-lived sparks above the ember,
    /// which makes logs burn through completely without any anti-gravity looking levitation.
    /// </summary>
    void ReactBurningSolid(int x, int y, int idx)
    {
        bool isPlant = _cells[idx] == Material.Plant;

        // Water quenches the ember in place.
        for (int k = 0; k < 8; k++)
        {
            int nx = x + Dx8[k], ny = y + Dy8[k];
            if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) continue;
            if (_cells[ny * Width + nx] == Material.Water)
            {
                _life[idx] = 0;
                return;
            }
        }

        byte life = _life[idx];
        life--;
        _life[idx] = life;
        if (life == 0)
        {
            bool leaveAsh = (Next() % 100) < (isPlant ? 55 : 72);
            _life[idx] = 0;
            if (leaveAsh)
            {
                _cells[idx] = Material.Ash;
                DiscoverForMaterial(Material.Ash);
            }
            else
            {
                _cells[idx] = Material.Empty;
            }

            // A last short-lived tongue of flame above the burnt cell.
            if (y > 0)
            {
                int above = (y - 1) * Width + x;
                if (_cells[above] == Material.Empty && (Next() % 100) < 45)
                {
                    _cells[above] = Material.Fire;
                    _life[above] = (byte)(16 + (int)(Next() % 18));
                }
            }
            return;
        }

        // Occasional sparks above the ember for readable flames.
        if ((Next() % 100) < 7 && y > 0)
        {
            int above = (y - 1) * Width + x;
            if (_cells[above] == Material.Empty)
            {
                _cells[above] = Material.Fire;
                _life[above] = (byte)(14 + (int)(Next() % 16));
            }
        }

        // Spread to a neighbouring unlit solid fuel cell, so a whole log burns through.
        if ((Next() % 100) < 12)
        {
            int start = RandomInt(8);
            for (int k = 0; k < 8; k++)
            {
                int nx = x + Dx8[(start + k) & 7], ny = y + Dy8[(start + k) & 7];
                if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) continue;
                int ni = ny * Width + nx;
                var other = _cells[ni];
                if ((other == Material.Wood || other == Material.Plant) && _life[ni] == 0)
                {
                    IgniteSolid(ni);
                    break;
                }
            }
        }

        // Burning solids can also set nearby oil alight or detonate gunpowder.
        if ((Next() % 100) < 4)
        {
            int k = RandomInt(8);
            int nx = x + Dx8[k], ny = y + Dy8[k];
            if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) return;
            int ni = ny * Width + nx;
            var other = _cells[ni];
            if (other == Material.Oil)
            {
                Set(nx, ny, Material.Fire);
                DiscoverForMaterial(Material.Smoke);
            }
            else if (other == Material.Gunpowder)
            {
                Explode(nx, ny);
            }
        }
    }

    void ReactFire(int x, int y, int idx)
    {
        // Burn down before touching anything else.
        byte life = _life[idx];
        if (life > 0) _life[idx] = --life;
        if (life == 0)
        {
            if ((Next() % 100) < 14)
            {
                _cells[idx] = Material.Smoke;
                _life[idx] = (byte)(55 + (int)(Next() % 50));
                DiscoverForMaterial(Material.Smoke);
            }
            else
            {
                _cells[idx] = Material.Empty;
            }
            return;
        }

        int waterX = -1, waterY = -1;
        int iceX = -1, iceY = -1;
        int sandX = -1, sandY = -1;
        int stoneX = -1, stoneY = -1;
        int woodX = -1, woodY = -1;
        int plantX = -1, plantY = -1;
        int oilX = -1, oilY = -1;
        int ashX = -1, ashY = -1;
        int powderX = -1, powderY = -1;

        for (int k = 0; k < 8; k++)
        {
            int nx = x + Dx8[k], ny = y + Dy8[k];
            if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) continue;
            switch (_cells[ny * Width + nx])
            {
                case Material.Water: if (waterX < 0) { waterX = nx; waterY = ny; } break;
                case Material.Ice: if (iceX < 0) { iceX = nx; iceY = ny; } break;
                case Material.Sand: if (sandX < 0) { sandX = nx; sandY = ny; } break;
                case Material.Stone: if (stoneX < 0) { stoneX = nx; stoneY = ny; } break;
                case Material.Wood: if (woodX < 0) { woodX = nx; woodY = ny; } break;
                case Material.Plant: if (plantX < 0) { plantX = nx; plantY = ny; } break;
                case Material.Oil: if (oilX < 0) { oilX = nx; oilY = ny; } break;
                case Material.Ash: if (ashX < 0) { ashX = nx; ashY = ny; } break;
                case Material.Gunpowder: if (powderX < 0) { powderX = nx; powderY = ny; } break;
            }
        }

        // Water quenches fire and turns into steam.
        if (waterX >= 0)
        {
            _cells[idx] = Material.Empty;
            if ((Next() % 100) < 70)
            {
                Set(waterX, waterY, Material.Steam);
                DiscoverForMaterial(Material.Steam);
            }
            return;
        }

        if (iceX >= 0 && (Next() % 100) < 35)
        {
            Set(iceX, iceY, Material.Water);
            if ((Next() % 100) < 45) _cells[idx] = Material.Empty;
            return;
        }

        // Ash + Oil + Fire => Gunpowder.
        if (ashX >= 0 && oilX >= 0)
        {
            Set(ashX, ashY, Material.Gunpowder);
            Set(oilX, oilY, Material.Gunpowder);
            DiscoverForMaterial(Material.Gunpowder);
            return;
        }

        if (powderX >= 0)
        {
            Explode(powderX, powderY);
            return;
        }

        // Sustained heat transforms sand into glass, stone into lava.
        if (sandX >= 0 && (Next() % 10000) < 40)
        {
            Set(sandX, sandY, Material.Glass);
            DiscoverForMaterial(Material.Glass);
        }
        if (stoneX >= 0 && (Next() % 10000) < 30)
        {
            Set(stoneX, stoneY, Material.Lava);
            DiscoverForMaterial(Material.Lava);
        }

        // Ignite solid fuels in place (they smoulder and spread instead of flying off as gas).
        if (woodX >= 0)
        {
            int wi = woodY * Width + woodX;
            if (_life[wi] == 0 && (Next() % 100) < 18) IgniteSolid(wi);
        }

        if (plantX >= 0)
        {
            int pi = plantY * Width + plantX;
            if (_life[pi] == 0 && (Next() % 100) < 18) IgniteSolid(pi);
        }

        if (oilX >= 0 && (Next() % 1000) < 75)
        {
            Set(oilX, oilY, Material.Fire);
            if ((Next() % 100) < 65) SpawnSmokeNear(oilX, oilY);
            DiscoverForMaterial(Material.Smoke);
        }
    }

    void SpawnSmokeNear(int x, int y)
    {
        int start = RandomInt(8);
        for (int k = 0; k < 8; k++)
        {
            int nx = x + Dx8[(start + k) & 7];
            int ny = y + Dy8[(start + k) & 7];
            if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) continue;
            int i = ny * Width + nx;
            if (_cells[i] != Material.Empty) continue;
            _cells[i] = Material.Smoke;
            _life[i] = (byte)(60 + (int)(Next() % 60));
            return;
        }
    }

    void Explode(int cx, int cy)
    {
        DiscoverRecipe("blast");
        for (int dy = -4; dy <= 4; dy++)
        {
            int y = cy + dy;
            if ((uint)y >= (uint)Height) continue;
            for (int dx = -4; dx <= 4; dx++)
            {
                if (dx * dx + dy * dy > 19) continue;
                int x = cx + dx;
                if ((uint)x >= (uint)Width) continue;
                int i = y * Width + x;
                var cell = _cells[i];
                if (cell is Material.Stone or Material.Glass) continue;
                if (cell == Material.Empty)
                {
                    int r = (int)(Next() % 100);
                    if (r < 55)
                    {
                        _cells[i] = Material.Fire;
                        _life[i] = (byte)(18 + (int)(Next() % 26));
                    }
                    else if (r < 75)
                    {
                        _cells[i] = Material.Smoke;
                        _life[i] = (byte)(55 + (int)(Next() % 60));
                    }
                    continue;
                }
                _cells[i] = Material.Fire;
                _life[i] = (byte)(22 + (int)(Next() % 30));
                if (cell == Material.Gunpowder && (dx * dx + dy * dy) <= 9)
                {
                    // Nearby gunpowder becomes part of the fireball.
                    _cells[i] = Material.Fire;
                }
            }
        }
        DiscoverForMaterial(Material.Smoke);
        _cells[cy * Width + cx] = Material.Fire;
        _life[cy * Width + cx] = 35;
    }

    void ReactSeed(int x, int y, int idx)
    {
        for (int k = 0; k < 8; k++)
        {
            int nx = x + Dx8[k], ny = y + Dy8[k];
            if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) continue;
            if (_cells[ny * Width + nx] != Material.Water) continue;
            if ((Next() % 10000) < 8)
            {
                _cells[idx] = Material.Plant;
                _life[idx] = 0;
                DiscoverForMaterial(Material.Plant);
            }
            return;
        }
    }

    void ReactSmoke(int x, int y, int idx)
    {
        if ((Next() % 1000) >= 60) return;
        for (int k = 0; k < 8; k++)
        {
            int nx = x + Dx8[k], ny = y + Dy8[k];
            if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) continue;
            int ni = ny * Width + nx;
            if (_cells[ni] != Material.Water) continue;
            _cells[idx] = Material.Empty;
            Set(nx, ny, Material.Acid);
            DiscoverForMaterial(Material.Acid);
            return;
        }
    }

    void ReactLava(int x, int y, int idx)
    {
        for (int k = 0; k < 8; k++)
        {
            int nx = x + Dx8[k], ny = y + Dy8[k];
            if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) continue;
            int ni = ny * Width + nx;
            var other = _cells[ni];
            if (other == Material.Water)
            {
                _cells[idx] = Material.Stone;
                _life[idx] = 0;
                Set(nx, ny, Material.Steam);
                DiscoverForMaterial(Material.Steam);
                return;
            }
            if (other == Material.Ice && (Next() % 100) < 20)
            {
                Set(nx, ny, Material.Water);
            }
            else if (other is Material.Wood or Material.Plant)
            {
                if (_life[ni] == 0 && (Next() % 100) < 18) IgniteSolid(ni);
            }
            else if (other == Material.Oil)
            {
                if ((Next() % 100) < 18)
                {
                    Set(nx, ny, Material.Fire);
                    DiscoverForMaterial(Material.Smoke);
                }
            }
        }
    }

    void ReactAcid(int x, int y, int idx)
    {
        for (int attempt = 0; attempt < 2; attempt++)
        {
            int k = RandomInt(8);
            int nx = x + Dx8[k], ny = y + Dy8[k];
            if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) continue;
            int ni = ny * Width + nx;
            if (!MaterialCatalog.IsDissolvableByAcid(_cells[ni])) continue;
            if ((Next() % 100) >= 12) continue;
            _cells[ni] = Material.Smoke;
            _life[ni] = (byte)(45 + (int)(Next() % 40));
            DiscoverForMaterial(Material.Smoke);
            if ((Next() % 100) < 28) _cells[idx] = Material.Empty;
            return;
        }
    }

    // ---------------------------------------------------------------- physics

    void Physics()
    {
        for (int y = Height - 1; y >= 0; y--)
        {
            bool rightToLeft = (_tick & 1) == 0;
            for (int step = 0; step < Width; step++)
            {
                int x = rightToLeft ? Width - 1 - step : step;
                int idx = y * Width + x;
                if (_moved[idx]) continue;
                var cell = _cells[idx];
                if (cell == Material.Empty) continue;

                switch (cell)
                {
                    case Material.Sand:
                    case Material.Seed:
                    case Material.Ash:
                    case Material.Gunpowder:
                        MovePowder(x, y, idx, cell);
                        break;
                    case Material.Water:
                    case Material.Oil:
                    case Material.Acid:
                        MoveLiquid(x, y, idx, cell, dispersion: cell == Material.Oil ? 2 : 3, viscous: false);
                        break;
                    case Material.Lava:
                        MoveLiquid(x, y, idx, cell, dispersion: 1, viscous: true);
                        break;
                    case Material.Steam:
                    case Material.Smoke:
                        MoveGas(x, y, idx, cell);
                        break;
                    case Material.Fire:
                        MoveFire(x, y, idx);
                        break;
                }
            }
        }
    }

    void MovePowder(int x, int y, int idx, Material cell)
    {
        if (y + 1 >= Height) return;
        // Sink through lighter liquids (sand/ash/seed/gunpowder all denser than oil/water/acid).
        if (TryFall(x, y, idx, x, y + 1)) return;

        bool leftFirst = (Next() & 1) == 0;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            int dir = (attempt == 0) == leftFirst ? -1 : 1;
            if (TryFall(x, y, idx, x + dir, y + 1)) return;
        }
    }

    bool TryFall(int x, int y, int idx, int nx, int ny)
    {
        if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) return false;
        int ni = ny * Width + nx;
        var target = _cells[ni];
        if (target == Material.Empty)
        {
            SwapInto(idx, ni);
            return true;
        }
        if (MaterialCatalog.IsLiquid(target) && MaterialCatalog.IsPowder(_cells[idx]) &&
            MaterialCatalog.Density(_cells[idx]) > MaterialCatalog.Density(target))
        {
            SwapInto(idx, ni);
            return true;
        }
        return false;
    }

    void SwapInto(int idx, int ni)
    {
        var moving = _cells[idx];
        var target = _cells[ni];
        byte movingLife = _life[idx];
        byte targetLife = _life[ni];
        _cells[ni] = moving;
        _life[ni] = movingLife;
        _cells[idx] = target;
        _life[idx] = target == Material.Empty ? (byte)0 : targetLife;
        _moved[ni] = true;
        _moved[idx] = true;
    }

    void MoveLiquid(int x, int y, int idx, Material cell, int dispersion, bool viscous)
    {
        if (viscous && (Next() % 3) != 0) return;
        int density = MaterialCatalog.Density(cell);

        // Down (through empty, lighter liquid or lighter gas).
        if (y + 1 < Height && TryFlow(x, y, idx, x, y + 1, density)) return;

        bool leftFirst = (Next() & 1) == 0;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            int dir = (attempt == 0) == leftFirst ? -1 : 1;
            if (y + 1 < Height && TryFlow(x, y, idx, x + dir, y + 1, density)) return;
        }

        // Sideways spread along a blocking floor.
        for (int attempt = 0; attempt < 2; attempt++)
        {
            int dir = (attempt == 0) == leftFirst ? -1 : 1;
            if (TrySpread(x, y, idx, dir, dispersion, density)) return;
        }
    }

    bool TryFlow(int x, int y, int idx, int nx, int ny, int density)
    {
        if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) return false;
        int ni = ny * Width + nx;
        var target = _cells[ni];
        if (target == Material.Empty)
        {
            SwapInto(idx, ni);
            return true;
        }
        if (MaterialCatalog.IsLiquid(target) && density > MaterialCatalog.Density(target))
        {
            SwapInto(idx, ni);
            return true;
        }
        return false;
    }

    bool TrySpread(int x, int y, int idx, int dir, int dispersion, int density)
    {
        int bestX = -1;
        for (int step = 1; step <= dispersion; step++)
        {
            int nx = x + dir * step;
            if ((uint)nx >= (uint)Width) break;
            var target = _cells[y * Width + nx];
            if (target == Material.Empty)
            {
                bestX = nx;
                // Prefer the farthest floor tile; if the cell below is open, stop here and fall next tick.
                if (y + 1 >= Height) break;
                var below = _cells[(y + 1) * Width + nx];
                if (below == Material.Empty)
                    break;
                continue;
            }
            break;
        }
        if (bestX < 0) return false;
        SwapInto(idx, y * Width + bestX);
        return true;
    }

    void MoveGas(int x, int y, int idx, Material cell)
    {
        byte life = _life[idx];
        if (life > 0)
        {
            _life[idx] = --life;
            if (life == 0)
            {
                if (cell == Material.Steam && (Next() % 100) < 55)
                {
                    _cells[idx] = Material.Water;
                }
                else
                {
                    _cells[idx] = Material.Empty;
                }
                return;
            }
        }

        int density = MaterialCatalog.Density(cell);
        if (y - 1 >= 0 && TryRise(x, y, idx, x, y - 1, density)) return;

        bool leftFirst = (Next() & 1) == 0;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            int dir = (attempt == 0) == leftFirst ? -1 : 1;
            if (y - 1 >= 0 && (Next() % 100) < 55 && TryRise(x, y, idx, x + dir, y - 1, density)) return;
        }

        // Drift sideways when blocked above.
        if (y > 0 && (Next() % 100) < 35)
        {
            int dir = (Next() & 1) == 0 ? -1 : 1;
            int nx = x + dir;
            if ((uint)nx < (uint)Width)
            {
                int ni = y * Width + nx;
                if (_cells[ni] == Material.Empty)
                {
                    SwapInto(idx, ni);
                }
            }
        }
    }

    bool TryRise(int x, int y, int idx, int nx, int ny, int density)
    {
        if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) return false;
        int ni = ny * Width + nx;
        var target = _cells[ni];
        if (target == Material.Empty)
        {
            SwapInto(idx, ni);
            return true;
        }
        if (MaterialCatalog.IsLiquid(target) && density < MaterialCatalog.Density(target))
        {
            SwapInto(idx, ni);
            return true;
        }
        return false;
    }

    void MoveFire(int x, int y, int idx)
    {
        // Fire clings to its fuel/heat source and only drifts upward occasionally, so it has
        // time to melt sand and stone instead of rising away in a single tick.
        if ((Next() % 100) >= 6) return;
        if (y - 1 >= 0 && TryRise(x, y, idx, x, y - 1, 1)) return;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            int dir = (Next() & 1) == 0 ? -1 : 1;
            int nx = x + dir;
            if ((uint)nx >= (uint)Width) continue;
            if (y - 1 >= 0 && TryRise(x, y, idx, nx, y - 1, 1)) return;
        }
        if ((Next() % 100) < 25)
        {
            int dir = (Next() & 1) == 0 ? -1 : 1;
            int nx = x + dir;
            if ((uint)nx < (uint)Width)
            {
                int ni = y * Width + nx;
                if (_cells[ni] == Material.Empty)
                    SwapInto(idx, ni);
            }
        }
    }

    static readonly int[] Dx8 = [-1, 0, 1, -1, 1, -1, 0, 1];
    static readonly int[] Dy8 = [-1, -1, -1, 0, 0, 1, 1, 1];
}
