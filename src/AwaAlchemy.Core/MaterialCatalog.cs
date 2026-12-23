using System.Collections.Generic;
using System.Linq;

namespace AwaAlchemy.Core;

/// <summary>All cells that can exist in the alchemy grid.</summary>
public enum Material : byte
{
    Empty = 0,
    Sand,
    Water,
    Fire,
    Stone,
    Wood,
    Oil,
    Seed,
    Ice,
    Plant,
    Ash,
    Steam,
    Glass,
    Lava,
    Smoke,
    Acid,
    Gunpowder,
}

public enum MaterialFamily : byte
{
    None,
    Powder,
    Liquid,
    Gas,
    Solid,
    Energy,
}

/// <summary>Static presentation + behaviour metadata for a material.</summary>
public sealed record MaterialInfo(
    Material Id,
    string Glyph,
    string NameZh,
    string NameEn,
    string Family,
    string Tagline,
    string ColorHex,
    string GlowHex,
    bool UnlockedAtStart);

/// <summary>The alchemy recipe book: each recipe unlocks a material or a reaction effect.</summary>
public sealed record RecipeInfo(
    string Id,
    string Name,
    string Formula,
    string Hint,
    Material? Unlocks,
    string ColorHex,
    string Glyph);

/// <summary>Immutable catalogue of materials, palette colours and recipes.</summary>
public static class MaterialCatalog
{
    public static readonly Material[] Paintable =
    [
        Material.Sand, Material.Water, Material.Fire, Material.Stone,
        Material.Wood, Material.Oil, Material.Seed, Material.Ice,
        Material.Plant, Material.Ash, Material.Steam, Material.Glass,
        Material.Lava, Material.Smoke, Material.Acid, Material.Gunpowder,
    ];

    public static readonly Material[] BaseUnlocked =
    [
        Material.Sand, Material.Water, Material.Fire, Material.Stone,
        Material.Wood, Material.Oil, Material.Seed, Material.Ice,
    ];

    static readonly MaterialInfo[] Infos =
    [
        new(Material.Empty, "·", "虚空", "Void", "空", "反应场的底色", "#070C13", "#070C13", false),
        new(Material.Sand, "沙", "沙", "Sand", "粉末", "倾泻、堆积，被烈焰烧成琉璃", "#E9C46A", "#FFD98A", true),
        new(Material.Water, "水", "水", "Water", "液体", "流动、汇聚，与火相争化作蒸汽", "#3B9EFF", "#7CC4FF", true),
        new(Material.Fire, "火", "火", "Fire", "能量", "短暂而炽热，点燃一切可燃之物", "#FF6B35", "#FFB15C", true),
        new(Material.Stone, "石", "石", "Stone", "固体", "沉默的容器，也能被烧成熔岩", "#8A94A6", "#C2CBD9", true),
        new(Material.Wood, "木", "木", "Wood", "固体", "可燃烧的骨架，余下灰烬", "#B07D4F", "#E3B27E", true),
        new(Material.Oil, "油", "油", "Oil", "液体", "浮于水面，遇火即燃并生出黑烟", "#8B6BFF", "#B9A5FF", true),
        new(Material.Seed, "种", "种子", "Seed", "粉末", "落入水中，便会生根发芽", "#86D96B", "#B9F2A4", true),
        new(Material.Ice, "冰", "冰", "Ice", "固体", "寒冷而脆弱，遇热融化成水", "#8FD8FF", "#D2F1FF", true),
        new(Material.Plant, "植", "植物", "Plant", "固体", "遇水而生，遇火成灰", "#34D399", "#8EF0C8", false),
        new(Material.Ash, "灰", "灰", "Ash", "粉末", "燃烧后的残骸，可与油炼成火药", "#B8B0A4", "#E3DDD2", false),
        new(Material.Steam, "汽", "蒸汽", "Steam", "气体", "升腾、冷凝，重归为水", "#CBD5E1", "#FFFFFF", false),
        new(Material.Glass, "璃", "玻璃", "Glass", "固体", "沙在烈焰中蜕变出的通透结晶", "#9FF5E4", "#E3FFF9", false),
        new(Material.Lava, "熔", "熔岩", "Lava", "液体", "缓慢流动的炽热岩石，遇水凝固", "#FF4D1C", "#FFB347", false),
        new(Material.Smoke, "烟", "烟", "Smoke", "气体", "袅袅上升，溶入水中便成酸", "#94A3B8", "#D6DEE8", false),
        new(Material.Acid, "酸", "酸", "Acid", "液体", "腐蚀岩石与草木，化作缕缕青烟", "#D4FF3F", "#F0FF9E", false),
        new(Material.Gunpowder, "药", "火药", "Gunpowder", "粉末", "一点火星，便是连锁的爆燃", "#FF5C8A", "#FFB3C8", false),
    ];

    static readonly Dictionary<Material, MaterialInfo> ById = Infos.ToDictionary(i => i.Id);

    public static readonly IReadOnlyList<RecipeInfo> Recipes =
    [
        new("steam", "汽化", "水 + 火 → 蒸汽", "让火焰触碰到水面", Material.Steam, "#CBD5E1", "汽"),
        new("plant", "萌芽", "种子 + 水 → 植物", "把种子撒进水里，等一等", Material.Plant, "#34D399", "植"),
        new("ash", "余烬", "木 + 火 → 灰", "点燃木柴，等它烧成灰烬", Material.Ash, "#B8B0A4", "灰"),
        new("smoke", "黑烟", "木 / 油 + 火 → 烟", "让火焰接触油或木柴", Material.Smoke, "#94A3B8", "烟"),
        new("glass", "琉璃", "沙 + 火 → 玻璃", "用持续的火灼烧沙堆", Material.Glass, "#9FF5E4", "璃"),
        new("lava", "熔融", "石 + 火 → 熔岩", "用烈焰持续灼烧石头", Material.Lava, "#FF4D1C", "熔"),
        new("acid", "酸雨", "烟 + 水 → 酸", "让黑烟溶入水中", Material.Acid, "#D4FF3F", "酸"),
        new("gunpowder", "火药", "灰 + 油 + 火 → 火药", "让火同时接触灰与油", Material.Gunpowder, "#FF5C8A", "药"),
        new("blast", "爆燃", "火药 + 火 → 爆炸", "点燃火药，见证连锁爆燃", null, "#FF6B35", "爆"),
    ];

    static readonly Dictionary<Material, string> RecipeByMaterial = Recipes
        .Where(r => r.Unlocks is not null)
        .ToDictionary(r => r.Unlocks!.Value, r => r.Id);

    static readonly int[] Densities =
    [
        0,  // Empty
        6,  // Sand
        4,  // Water
        1,  // Fire
        100,// Stone
        100,// Wood
        2,  // Oil
        6,  // Seed
        100,// Ice
        100,// Plant
        6,  // Ash
        1,  // Steam
        100,// Glass
        8,  // Lava
        1,  // Smoke
        5,  // Acid
        6,  // Gunpowder
    ];

    public static MaterialInfo Info(Material material) => ById[material];

    public static int Density(Material material) => Densities[(int)material];

    public static bool IsLiquid(Material material) =>
        material is Material.Water or Material.Oil or Material.Acid or Material.Lava;

    public static bool IsGas(Material material) =>
        material is Material.Fire or Material.Steam or Material.Smoke;

    public static bool IsPowder(Material material) =>
        material is Material.Sand or Material.Seed or Material.Ash or Material.Gunpowder;

    public static bool IsFlammable(Material material) =>
        material is Material.Wood or Material.Plant or Material.Oil or Material.Gunpowder;

    public static bool IsDissolvableByAcid(Material material) =>
        material is Material.Sand or Material.Stone or Material.Wood or Material.Seed
            or Material.Ice or Material.Plant or Material.Ash or Material.Glass;

    public static string? RecipeIdFor(Material material) =>
        RecipeByMaterial.TryGetValue(material, out var id) ? id : null;
}
