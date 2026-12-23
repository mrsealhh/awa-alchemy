using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace AwaAlchemy.Core;

/// <summary>Minimal pure-C# PNG encoder (RGBA8) used for exporting the reaction field.</summary>
public static class WorldPngWriter
{
    public static byte[] Encode(AlchemyWorld world, int scale = 4)
    {
        scale = Math.Clamp(scale, 1, 16);
        int width = world.Width * scale;
        int height = world.Height * scale;
        var palette = new uint[17];
        for (int i = 0; i < palette.Length; i++)
        {
            string hex = MaterialCatalog.Info((Material)i).ColorHex;
            palette[i] = ParseRgba(hex);
        }
        uint background = ParseRgba("#070C13");

        int stride = width * 4;
        var raw = new byte[(stride + 1) * height];
        int p = 0;
        for (int y = 0; y < world.Height; y++)
        {
            for (int sy = 0; sy < scale; sy++)
            {
                raw[p++] = 0; // filter type: None
                for (int x = 0; x < world.Width; x++)
                {
                    var cell = world.Get(x, y);
                    uint color = cell == Material.Empty ? background : palette[(int)cell];
                    if ((cell is Material.Wood or Material.Plant) && world.LifeAt(x, y) > 0)
                        color = palette[(int)Material.Fire];
                    if (cell is Material.Fire or Material.Lava && ((x * 7 + y * 13 + world.Tick) & 3) == 0)
                        color = Lighten(color, 0.18f);
                    for (int sx = 0; sx < scale; sx++)
                    {
                        raw[p++] = (byte)(color & 0xFF);
                        raw[p++] = (byte)((color >> 8) & 0xFF);
                        raw[p++] = (byte)((color >> 16) & 0xFF);
                        raw[p++] = 255;
                    }
                }
            }
        }

        byte[] compressed;
        using (var ms = new MemoryStream())
        {
            using (var z = new ZLibStream(ms, CompressionLevel.Optimal, leaveOpen: true))
                z.Write(raw, 0, raw.Length);
            compressed = ms.ToArray();
        }

        using var output = new MemoryStream();
        output.Write([137, 80, 78, 71, 13, 10, 26, 10]);

        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr[..4], width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.Slice(4, 4), height);
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 6;  // RGBA
        ihdr[10] = 0; // deflate
        ihdr[11] = 0; // adaptive filter
        ihdr[12] = 0; // no interlace
        WriteChunk(output, "IHDR", ihdr);
        WriteChunk(output, "IDAT", compressed);
        WriteChunk(output, "IEND", ReadOnlySpan<byte>.Empty);
        return output.ToArray();
    }

    static uint ParseRgba(string hex)
    {
        if (hex.StartsWith('#')) hex = hex[1..];
        if (hex.Length < 6) return 0xFF000000u;
        uint r = Convert.ToByte(hex.Substring(0, 2), 16);
        uint g = Convert.ToByte(hex.Substring(2, 2), 16);
        uint b = Convert.ToByte(hex.Substring(4, 2), 16);
        return r | (g << 8) | (b << 16) | (0xFFu << 24);
    }

    static uint Lighten(uint rgba, float amount)
    {
        uint r = rgba & 0xFF, g = (rgba >> 8) & 0xFF, b = (rgba >> 16) & 0xFF;
        r = (uint)Math.Min(255, r + (255 - r) * amount);
        g = (uint)Math.Min(255, g + (255 - g) * amount);
        b = (uint)Math.Min(255, b + (255 - b) * amount);
        return r | (g << 8) | (b << 16) | (0xFFu << 24);
    }

    static void WriteChunk(Stream output, string type, ReadOnlySpan<byte> data)
    {
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        output.Write(length);
        Span<byte> typeBytes = stackalloc byte[4];
        for (int i = 0; i < 4; i++) typeBytes[i] = (byte)type[i];
        output.Write(typeBytes);
        output.Write(data);

        uint crc = Crc32(typeBytes, data);
        Span<byte> crcBytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBytes, crc);
        output.Write(crcBytes);
    }

    static uint Crc32(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFF_FFFFu;
        for (int i = 0; i < type.Length; i++)
            crc = CrcTable[(crc ^ type[i]) & 0xFF] ^ (crc >> 8);
        for (int i = 0; i < data.Length; i++)
            crc = CrcTable[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
        return crc ^ 0xFFFF_FFFFu;
    }

    static readonly uint[] CrcTable = BuildCrcTable();

    static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB8_8320u ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }
}
