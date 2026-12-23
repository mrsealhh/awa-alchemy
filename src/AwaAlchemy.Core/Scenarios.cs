using System;

namespace AwaAlchemy.Core;

public sealed record ScenarioInfo(string Id, string Name, string Subtitle, string Glyph);

/// <summary>Curated starting compositions built strictly from the eight base elements.</summary>
public static class Scenarios
{
    public static readonly ScenarioInfo[] All =
    [
        new("ember-spring", "火泉谷", "水、火、沙、木同场，适合第一次炼金", "谷"),
        new("frost-flame", "冰火岛", "冰架之下，油与火隔水相望", "岛"),
        new("dune-ruins", "沙海遗迹", "石柱火盆与流沙，制造琉璃的绝佳场所", "遗"),
        new("alchemy-bench", "炼金工坊", "一口盛满油与木的石釜，等火来点", "釜"),
        new("blank", "空白画布", "从零开始，画下你的第一粒沙", "空"),
    ];

    public static ScenarioInfo? Find(string id)
    {
        foreach (var s in All)
            if (s.Id == id) return s;
        return null;
    }

    public static void Paint(AlchemyWorld w, string scenarioId)
    {
        switch (scenarioId)
        {
            case "ember-spring": EmberSpring(w); break;
            case "frost-flame": FrostFlame(w); break;
            case "dune-ruins": DuneRuins(w); break;
            case "alchemy-bench": AlchemyBench(w); break;
            default: break;
        }
    }

    // ------------------------------------------------------------------ presets

    static void EmberSpring(AlchemyWorld w)
    {
        int W = w.Width, H = w.Height;
        // Stone floor and a stepped cliff on the left.
        Rect(w, 0f, 0.94f, 1f, 1.02f, Material.Stone);
        Rect(w, 0.015f, 0.56f, 0.085f, 0.95f, Material.Stone);
        Rect(w, 0.035f, 0.42f, 0.105f, 0.57f, Material.Stone);
        Rect(w, 0.02f, 0.34f, 0.07f, 0.43f, Material.Ice);
        // Stone basin rim + water pool.
        Ellipse(w, 0.29f, 0.845f, 0.16f, 0.085f, Material.Stone);
        Ellipse(w, 0.29f, 0.82f, 0.13f, 0.06f, Material.Water);
        // A seed row drifting above the pool.
        ScatterLine(w, 0.19f, 0.37f, 0.70f, 0.705f, 10, Material.Seed);
        // Center stone pillar with a small brazier ember.
        Rect(w, 0.535f, 0.64f, 0.575f, 0.94f, Material.Stone);
        Ellipse(w, 0.555f, 0.64f, 0.045f, 0.016f, Material.Stone);
        Ellipse(w, 0.555f, 0.565f, 0.014f, 0.020f, Material.Fire);
        // Unlit logs and an oil puddle on the right side of the pillar.
        Rect(w, 0.62f, 0.865f, 0.75f, 0.89f, Material.Wood);
        Rect(w, 0.645f, 0.835f, 0.72f, 0.86f, Material.Wood);
        Ellipse(w, 0.675f, 0.815f, 0.055f, 0.025f, Material.Oil);
        // Sand dune on the far right, waiting for a spark.
        for (int x = (int)(W * 0.76f); x < (int)(W * 0.985f); x++)
        {
            float u = (x - W * 0.76f) / (W * 0.225f);
            float top = 0.90f - 0.17f * MathF.Sin(u * MathF.PI) - 0.02f * MathF.Sin(u * 7f);
            int y0 = (int)(H * Math.Min(top, 0.93f));
            int y1 = (int)(H * 0.94f);
            for (int y = y0; y <= y1; y++)
            {
                if (y >= 0 && y < H) w.Set(x, y, Material.Sand);
            }
        }
        // A few ice shards near the top edge.
        Rect(w, 0.80f, 0.12f, 0.835f, 0.2f, Material.Ice);
        Rect(w, 0.89f, 0.20f, 0.92f, 0.27f, Material.Ice);
    }

    static void FrostFlame(AlchemyWorld w)
    {
        int W = w.Width, H = w.Height;
        Rect(w, 0f, 0.95f, 1f, 1.02f, Material.Stone);

        // Jagged ice shelves leaning in from both top corners.
        for (int y = (int)(H * 0.05f); y < (int)(H * 0.55f); y++)
        {
            float u = (y - H * 0.05f) / (H * 0.50f);
            int leftEdge = (int)(W * (0.22f - 0.16f * u - 0.025f * MathF.Sin(u * 17f)));
            int rightEdge = (int)(W * (0.78f + 0.16f * u + 0.03f * MathF.Sin(u * 13f)));
            for (int x = 0; x < leftEdge; x++) w.Set(x, y, Material.Ice);
            for (int x = rightEdge; x < W; x++) w.Set(x, y, Material.Ice);
        }

        // Central stone pedestal with a brazier flame.
        Ellipse(w, 0.50f, 0.86f, 0.31f, 0.095f, Material.Stone);
        Ellipse(w, 0.50f, 0.845f, 0.275f, 0.07f, Material.Water);
        Rect(w, 0.475f, 0.56f, 0.525f, 0.87f, Material.Stone);
        Ellipse(w, 0.50f, 0.56f, 0.105f, 0.026f, Material.Stone);
        Ellipse(w, 0.50f, 0.48f, 0.015f, 0.023f, Material.Fire);

        // Oil slick floating at the right of the pool, seeds on the left.
        Ellipse(w, 0.68f, 0.80f, 0.07f, 0.028f, Material.Oil);
        Ellipse(w, 0.25f, 0.80f, 0.06f, 0.025f, Material.Oil);
        ScatterLine(w, 0.30f, 0.33f, 0.775f, 0.79f, 8, Material.Seed);
        ScatterLine(w, 0.64f, 0.68f, 0.775f, 0.79f, 8, Material.Seed);
        // Falling ice shards.
        Rect(w, 0.42f, 0.14f, 0.45f, 0.22f, Material.Ice);
        Rect(w, 0.56f, 0.18f, 0.59f, 0.26f, Material.Ice);
        Rect(w, 0.33f, 0.30f, 0.36f, 0.36f, Material.Ice);
    }

    static void DuneRuins(AlchemyWorld w)
    {
        int W = w.Width, H = w.Height;
        Rect(w, 0f, 0.96f, 1f, 1.02f, Material.Stone);

        // Two layers of dunes.
        for (int x = 0; x < W; x++)
        {
            float u = x / (float)W;
            float top1 = 0.90f - 0.07f * MathF.Sin(u * MathF.PI * 1.4f + 0.4f);
            int y0 = (int)(H * top1);
            for (int y = y0; y < (int)(H * 0.94f); y++)
                if (y >= 0 && y < H) w.Set(x, y, Material.Sand);
        }
        for (int x = 0; x < W; x++)
        {
            float u = x / (float)W;
            float top2 = 0.91f - 0.035f * MathF.Sin(u * MathF.PI * 2.2f + 1.7f);
            int y0 = (int)(H * top2);
            for (int y = y0; y < (int)(H * 0.95f); y++)
                if (y >= 0 && y < H) w.Set(x, y, Material.Sand);
        }

        // Ruined stone pillars and lintels.
        Pillar(w, 0.14f, 0.46f, 0.925f, 0.045f);
        Pillar(w, 0.31f, 0.58f, 0.925f, 0.038f);
        Pillar(w, 0.69f, 0.55f, 0.925f, 0.038f);
        Pillar(w, 0.86f, 0.44f, 0.925f, 0.045f);
        Rect(w, 0.115f, 0.44f, 0.33f, 0.462f, Material.Stone);
        Rect(w, 0.67f, 0.42f, 0.885f, 0.442f, Material.Stone);

        // Braziers and fallen blocks.
        Ellipse(w, 0.14f, 0.355f, 0.014f, 0.020f, Material.Fire);
        Ellipse(w, 0.86f, 0.335f, 0.014f, 0.020f, Material.Fire);
        Rect(w, 0.41f, 0.93f, 0.47f, 0.95f, Material.Stone);
        Rect(w, 0.50f, 0.945f, 0.55f, 0.96f, Material.Stone);
        Rect(w, 0.39f, 0.915f, 0.405f, 0.935f, Material.Stone);

        // Hidden oasis at the centre.
        Ellipse(w, 0.53f, 0.875f, 0.055f, 0.03f, Material.Stone);
        Ellipse(w, 0.53f, 0.865f, 0.043f, 0.02f, Material.Water);
        ScatterLine(w, 0.495f, 0.565f, 0.83f, 0.835f, 6, Material.Seed);
        // Oil jar tipped over on the left dune, ashen wood on the right.
        Ellipse(w, 0.235f, 0.90f, 0.045f, 0.022f, Material.Oil);
        Rect(w, 0.74f, 0.90f, 0.83f, 0.918f, Material.Wood);
    }

    static void AlchemyBench(AlchemyWorld w)
    {
        int W = w.Width, H = w.Height;
        Rect(w, 0f, 0.95f, 1f, 1.02f, Material.Stone);

        // Stone cauldron: two thick walls plus a heavy base.
        Rect(w, 0.315f, 0.55f, 0.355f, 0.95f, Material.Stone);
        Rect(w, 0.645f, 0.55f, 0.685f, 0.95f, Material.Stone);
        Rect(w, 0.315f, 0.885f, 0.685f, 0.95f, Material.Stone);
        Rect(w, 0.30f, 0.535f, 0.37f, 0.56f, Material.Stone);
        Rect(w, 0.63f, 0.535f, 0.70f, 0.56f, Material.Stone);

        // Oil bath with floating wood, waiting for the player to bring a flame.
        Ellipse(w, 0.50f, 0.78f, 0.135f, 0.09f, Material.Oil);
        Rect(w, 0.425f, 0.82f, 0.52f, 0.85f, Material.Wood);
        Rect(w, 0.50f, 0.855f, 0.585f, 0.882f, Material.Wood);

        // Sand mound on the left under a small brazier, icy spring on the right.
        Ellipse(w, 0.155f, 0.92f, 0.13f, 0.055f, Material.Sand);
        Rect(w, 0.125f, 0.84f, 0.185f, 0.90f, Material.Stone);
        Ellipse(w, 0.155f, 0.77f, 0.014f, 0.020f, Material.Fire);

        Ellipse(w, 0.845f, 0.925f, 0.12f, 0.045f, Material.Water);
        Rect(w, 0.79f, 0.86f, 0.83f, 0.89f, Material.Ice);
        ScatterLine(w, 0.80f, 0.90f, 0.885f, 0.895f, 7, Material.Seed);

        // Shelf supplies along the top.
        Rect(w, 0.10f, 0.16f, 0.26f, 0.185f, Material.Stone);
        Rect(w, 0.12f, 0.12f, 0.155f, 0.16f, Material.Sand);
        Rect(w, 0.17f, 0.13f, 0.20f, 0.16f, Material.Ice);
        Rect(w, 0.215f, 0.125f, 0.245f, 0.16f, Material.Wood);
        ScatterLine(w, 0.68f, 0.76f, 0.21f, 0.215f, 5, Material.Seed);
        Rect(w, 0.80f, 0.19f, 0.87f, 0.215f, Material.Stone);
    }

    // ------------------------------------------------------------------ helpers

    static void Rect(AlchemyWorld w, float x0, float y0, float x1, float y1, Material m)
    {
        int ix0 = Math.Max(0, (int)(w.Width * x0));
        int ix1 = Math.Min(w.Width - 1, (int)(w.Width * x1));
        int iy0 = Math.Max(0, (int)(w.Height * y0));
        int iy1 = Math.Min(w.Height - 1, (int)(w.Height * y1));
        for (int y = iy0; y <= iy1; y++)
            for (int x = ix0; x <= ix1; x++)
                w.Set(x, y, m);
    }

    static void Ellipse(AlchemyWorld w, float cx, float cy, float rx, float ry, Material m)
    {
        int x0 = Math.Max(0, (int)(w.Width * (cx - rx)));
        int x1 = Math.Min(w.Width - 1, (int)(w.Width * (cx + rx)));
        int y0 = Math.Max(0, (int)(w.Height * (cy - ry)));
        int y1 = Math.Min(w.Height - 1, (int)(w.Height * (cy + ry)));
        float fcx = w.Width * cx, fcy = w.Height * cy;
        float frx = MathF.Max(1f, w.Width * rx), fry = MathF.Max(1f, w.Height * ry);
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float dx = (x - fcx) / frx;
                float dy = (y - fcy) / fry;
                if (dx * dx + dy * dy <= 1f) w.Set(x, y, m);
            }
        }
    }

    static void Pillar(AlchemyWorld w, float cx, float top, float bottom, float halfWidth)
    {
        Rect(w, cx - halfWidth, bottom - halfWidth * 1.7f, cx + halfWidth, bottom, Material.Stone);
        Rect(w, cx - halfWidth * 0.68f, top + halfWidth * 0.7f, cx + halfWidth * 0.68f, bottom, Material.Stone);
        Rect(w, cx - halfWidth * 1.15f, top, cx + halfWidth * 1.15f, top + halfWidth * 0.8f, Material.Stone);
    }

    static void ScatterLine(AlchemyWorld w, float x0, float x1, float y0, float y1, int count, Material m)
    {
        if (count <= 0) return;
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0.5f : i / (float)(count - 1);
            int x = (int)(w.Width * (x0 + (x1 - x0) * t));
            int y = (int)(w.Height * (y0 + (y1 - y0) * t + 0.006f * MathF.Sin(i * 2.3f)));
            w.Set(Math.Clamp(x, 0, w.Width - 1), Math.Clamp(y, 0, w.Height - 1), m);
        }
    }
}
