using System;
using System.Runtime.InteropServices;
using AwaAlchemy.Core;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwaAlchemy.Components;

/// <summary>
/// High-performance reaction field. Owns the simulation clock, a native BGRA-free RGBA bitmap
/// and a DrawingSurface that draws the bitmap with nearest-neighbour sampling. Pointer-driven
/// painting never touches reactive state on the hot path.
/// </summary>
public sealed class SandboxView : Component
{
    const double StepMs = 25.0; // 40 logical simulation steps / second at 1x
    const int MaxStepsPerTick = 5;

    public AlchemyStore Store { get; set; } = null!;

    readonly Ref<Element> _surfaceRef = new();
    readonly uint[,] _palette = new uint[17, 4];
    readonly Action<DrawingSurfacePaintContext> _drawDelegate;
    readonly Action _tickDelegate;

    Bitmap? _bitmap;
    IDisposable? _timer;
    int _gridW;
    int _gridH;
    int _seenEpoch = -1;
    int _flicker;
    double _lastNowMs;
    double _accumulator;
    bool _drawing;
    long _activePointer = -1;
    bool _eraseStroke;
    int _lastGridX;
    int _lastGridY;
    double _lastRenderMs;
    bool _renderDirty;

    public SandboxView()
    {
        BuildPalette();
        _drawDelegate = DrawSurface;
        _tickDelegate = OnTick;
    }

    protected override Node Build()
    {
        EnsureBitmap();
        return new Div
        {
            Class = "sandbox-wrap",
            Children =
            [
                new DrawingSurface
                {
                    Ref = _surfaceRef,
                    Class = "sandbox-surface",
                    Draw = _drawDelegate,
                    OnPointerDown = OnPointerDown,
                    OnPointerMove = OnPointerMove,
                    OnPointerUp = OnPointerUp,
                    OnPointerCancel = OnPointerUp,
                },
            ],
        };
    }

    protected override void OnMount()
    {
        base.OnMount();
        EnsureBitmap();
        if (Store is null) return;
        _seenEpoch = Store.GridEpoch.Peek();
        double now = NowMs();
        _lastNowMs = now;
        UpdateBitmap(); // paint the initial scene even while the world starts paused
        ScheduleNext();
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
        _bitmap?.Dispose();
        _bitmap = null;
        base.OnUnmount();
    }

    void EnsureBitmap()
    {
        if (Store is null) return;
        int w = Store.World.Width, h = Store.World.Height;
        if (_bitmap is not null && w == _gridW && h == _gridH) return;
        _bitmap?.Dispose();
        _gridW = w;
        _gridH = h;
        _bitmap = new Bitmap(new PixelSize(w, h), PixelFormat.Rgba8888);
    }

    // ---------------------------------------------------------------- simulation loop

    double NowMs() => (Root?.Clock?.Now ?? TimeSpan.FromMilliseconds(Environment.TickCount64)).TotalMilliseconds;

    void ScheduleNext()
    {
        if (!IsMounted || _timer is not null) return;
        var clock = Root?.Clock;
        if (clock is null) return;
        _timer = clock.Schedule(TimeSpan.FromMilliseconds(16), _tickDelegate);
    }

    void OnTick()
    {
        _timer = null;
        if (!IsMounted || Store is null) return;

        double now = NowMs();
        double dt = now - _lastNowMs;
        if (dt < 0) dt = 0;
        if (dt > 100) dt = 100;
        _lastNowMs = now;

        bool changed = false;
        int epoch = Store.GridEpoch.Peek();
        if (epoch != _seenEpoch)
        {
            _seenEpoch = epoch;
            _accumulator = 0;
            changed = true;
        }

        bool paused = Store.Paused.Peek();
        if (!paused)
        {
            double speed = Store.Speed.Peek();
            _accumulator += dt * speed;
            int steps = 0;
            while (_accumulator >= StepMs && steps < MaxStepsPerTick)
            {
                Store.World.Step();
                _accumulator -= StepMs;
                steps++;
                changed = true;
            }
            if (_accumulator > StepMs * 2) _accumulator = 0;
        }

        if (changed) _renderDirty = true;
        // Simulation runs at 40 Hz, while the surface is repainted at up to 30 fps.
        if (_renderDirty && (paused || now - _lastRenderMs >= 32.0))
        {
            _renderDirty = false;
            _lastRenderMs = now;
            _flicker++;
            UpdateBitmap();
        }
Store.OnFrame(!paused);
        ScheduleNext();
    }

    // ---------------------------------------------------------------- rendering

    void BuildPalette()
    {
        float[] shades = [0.92f, 0.97f, 1.02f, 1.07f];
        float[] hot = [0.94f, 1.08f, 1.26f, 1.48f];
        float[] acid = [0.92f, 1.02f, 1.14f, 1.28f];
        for (int i = 0; i < 17; i++)
        {
            var info = MaterialCatalog.Info((Material)i);
            var (r, g, b) = ParseHex(info.ColorHex);
            var levels = (Material)i switch
            {
                Material.Fire or Material.Lava => hot,
                Material.Acid => acid,
                _ => shades,
            };
            for (int s = 0; s < 4; s++)
            {
                byte rr = (byte)Math.Clamp(r * levels[s], 0, 255);
                byte gg = (byte)Math.Clamp(g * levels[s], 0, 255);
                byte bb = (byte)Math.Clamp(b * levels[s], 0, 255);
                _palette[i, s] = (uint)(rr | (gg << 8) | (bb << 16) | (0xFF << 24));
            }
        }
    }

    static (int R, int G, int B) ParseHex(string hex)
    {
        if (hex.StartsWith('#')) hex = hex[1..];
        if (hex.Length < 6) return (7, 12, 19);
        return (Convert.ToInt32(hex.Substring(0, 2), 16),
                Convert.ToInt32(hex.Substring(2, 2), 16),
                Convert.ToInt32(hex.Substring(4, 2), 16));
    }

    void UpdateBitmap()
    {
        if (_bitmap is null || Store is null) return;
        var world = Store.World;
        int w = world.Width, h = world.Height;
        if (w != _gridW || h != _gridH) return;
        var cells = world.Cells;
        var life = world.CellLife;

        for (int y = 0; y < h; y++)
        {
            var row = MemoryMarshal.Cast<byte, uint>(_bitmap.GetRow(y));
            int rowOffset = y * w;
            for (int x = 0; x < w; x++)
            {
                var cell = cells[rowOffset + x];
                if (cell == Material.Empty)
                {
                    row[x] = _palette[0, 0];
                    continue;
                }
                if ((cell is Material.Wood or Material.Plant) && life[rowOffset + x] > 0)
                {
                    // Smouldering wood/plant glows like embers, dimming as it turns to ash.
                    int esh = life[rowOffset + x] < 24
                        ? ((x + y + _flicker) & 1)
                        : ((x * 7 + y * 5 + _flicker) & 3);
                    row[x] = _palette[(int)Material.Fire, esh];
                    continue;
                }
                int sh;
                if (cell is Material.Fire or Material.Lava or Material.Acid)
                    sh = (x * 7 + y * 5 + _flicker) & 3;
                else if (cell is Material.Water or Material.Smoke or Material.Steam)
                    sh = ((x + y + (_flicker >> 1)) & 1) + 1;
                else
                    sh = ((x * 3 + y * 5) & 1);
                row[x] = _palette[(int)cell, sh];
            }
        }
        _bitmap.Invalidate();
        if (_surfaceRef.Current is DrawingSurfaceElement surface)
            surface.InvalidatePaint();
    }

    void DrawSurface(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        var dc = ctx.DrawingContext;
        dc.FillRect(box, Color.FromRgb(7, 12, 19));
        var bmp = _bitmap;
        if (bmp is null || _gridW <= 0 || _gridH <= 0 || box.Width <= 2 || box.Height <= 2) return;

        float scale = MathF.Min(box.Width / _gridW, box.Height / _gridH);
        float dw = _gridW * scale, dh = _gridH * scale;
        float ox = box.Left + (box.Width - dw) * 0.5f;
        float oy = box.Top + (box.Height - dh) * 0.5f;

        var dst = new Rect(ox, oy, dw, dh);
        dc.DrawImage(bmp, new Rect(0, 0, _gridW, _gridH), dst, ImageSampling.Nearest, 1f);

        // Faint lab grid overlay for depth.
        var grid = Color.FromRgb(255, 255, 255).WithAlpha(0.045f);
        for (int gx = 10; gx < _gridW; gx += 10)
            dc.FillRect(new Rect(ox + gx * scale, oy, 1f, dh), grid);
        for (int gy = 10; gy < _gridH; gy += 10)
            dc.FillRect(new Rect(ox, oy + gy * scale, dw, 1f), grid);
    }

    // ---------------------------------------------------------------- input (imperative, zero rebuild)

    bool TryMap(PointerEvent e, out int gx, out int gy)
    {
        gx = gy = 0;
        if (_surfaceRef.Current is not { } el || Store is null) return false;
        var rect = el.GetBoundingClientRect();
        float w = (float)rect.Width, h = (float)rect.Height;
        if (w <= 1 || h <= 1) return false;
        int gw = Store.World.Width, gh = Store.World.Height;
        float scale = MathF.Min(w / gw, h / gh);
        float ox = (w - gw * scale) * 0.5f;
        float oy = (h - gh * scale) * 0.5f;
        float lx = (float)(e.Position.X - rect.Left) - ox;
        float ly = (float)(e.Position.Y - rect.Top) - oy;
        gx = (int)MathF.Floor(lx / scale);
        gy = (int)MathF.Floor(ly / scale);
        return gx >= 0 && gy >= 0 && gx < gw && gy < gh;
    }

    void OnPointerDown(PointerEvent e)
    {
        if (Store is null) return;
        if (e.Button == PointerButtons.Right)
            _eraseStroke = true;
        else if (e.Button == PointerButtons.Left)
            _eraseStroke = Store.Eraser.Peek();
        else
            return;

        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        _activePointer = e.PointerId;
        _drawing = true;
        if (TryMap(e, out int gx, out int gy))
        {
            _lastGridX = gx;
            _lastGridY = gy;
            PaintAt(gx, gy);
        }
    }

    void OnPointerMove(PointerEvent e)
    {
        if (!_drawing || e.PointerId != _activePointer || Store is null) return;
        if (!TryMap(e, out int gx, out int gy)) return;
        if (gx == _lastGridX && gy == _lastGridY) return;
        // Bresenham line so fast drags stay continuous.
        int x0 = _lastGridX, y0 = _lastGridY;
        int dx = Math.Abs(gx - x0), sx = x0 < gx ? 1 : -1;
        int dy = -Math.Abs(gy - y0), sy = y0 < gy ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            PaintAt(x0, y0);
            if (x0 == gx && y0 == gy) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
        _lastGridX = gx;
        _lastGridY = gy;
    }

    void OnPointerUp(PointerEvent e)
    {
        if (!_drawing || e.PointerId != _activePointer) return;
        _drawing = false;
        _activePointer = -1;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        Store?.SyncStats(force: true);
    }

    void PaintAt(int gx, int gy)
    {
        if (Store is null) return;
        var material = _eraseStroke ? Material.Empty : Store.Selected.Peek();
        int radius = Store.BrushSize.Peek();
        Store.World.Paint(gx, gy, material, radius, _eraseStroke);
        _flicker++;
        _lastRenderMs = NowMs();
        _renderDirty = false;
        UpdateBitmap();
    }
}
