using System.Buffers.Binary;
using System.Text;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.ShefsQol.Client;

/// <summary>
/// Replaces the opaque center stone medallion (<c>PassiveSkillScreenStartNodeBackgroundInactive</c>)
/// with a transparent-center bronze ring and three attribute-colored orbs (blue Int, red Str, green Dex)
/// so every class's portrait shows through the middle while keeping the attribute numbers colored like Scion.
/// </summary>
internal static class CenterRingOverlay
{
    public const string UiImagesPath = "Art/UIImages1.txt";
    const string CustomDdsPath = "Art/Textures/Interface/2D/2DArt/UIImages/InGame/Mods/shefs-qol/CenterRing.dds";
    const string CustomHeaderPath = CustomDdsPath + ".header";
    const int OverlayPriority = 100;

    const int Size = 512;
    const uint DdsMagic = 0x20534444u;
    const uint Dx10FourCc = 0x30315844u;
    const uint DxgiFormatRgba8Unorm = 28u;
    const int LegacyHeaderSize = 128;
    const int Dx10HeaderSize = 148;
    const int PoeHeaderPrefixSize = 28;
    const uint PoeHeaderVersion = 3u;
    const uint PoeHeaderFormatRgba8 = 21u;

    readonly record struct MipLevel(int Width, int Height, byte[] Pixels);

    public static void Register(IClientContext context, IGameServices game)
    {
        byte[]? stockUiImages = game.Files.ReadStockGameFile(UiImagesPath);
        if (stockUiImages is null || stockUiImages.Length < 4)
        {
            context.Logger.Warn($"Could not read stock '{UiImagesPath}'; skipping center ring overlay.");
            return;
        }

        byte[]? patchedUiImages = TryPatchUiImages(stockUiImages);
        if (patchedUiImages is null)
        {
            context.Logger.Warn("Could not locate PassiveSkillScreenStartNodeBackgroundInactive in UIImages1.txt; skipping center ring overlay.");
            return;
        }

        byte[] rgba = RenderCenterRing(Size);
        List<MipLevel> mips = BuildMipChain(new MipLevel(Size, Size, rgba));
        byte[] ddsBytes = BuildDx10Rgba8Dds(mips);
        byte[] headerBytes = BuildPoeDdsHeader(mips, ddsBytes.Length);

        context.TrackDisposable(game.Files.RegisterVirtualFile(CustomDdsPath, ddsBytes, OverlayPriority));
        context.TrackDisposable(game.Files.RegisterVirtualFile(CustomHeaderPath, headerBytes, OverlayPriority));
        context.TrackDisposable(game.Files.RegisterVirtualFile(UiImagesPath, patchedUiImages, OverlayPriority));
        context.Logger.Info("Registered transparent center ring overlay with blue/red/green attribute orbs.");
    }

    static byte[]? TryPatchUiImages(byte[] stockBytes)
    {
        bool hasBom = stockBytes.Length >= 2 && stockBytes[0] == 0xFF && stockBytes[1] == 0xFE;
        string text = Encoding.Unicode.GetString(stockBytes, hasBom ? 2 : 0, stockBytes.Length - (hasBom ? 2 : 0));
        string[] lines = text.Split('\n');
        int replaced = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            string trimmed = lines[i].TrimEnd('\r');
            if (trimmed.StartsWith("\"Art/2DArt/UIImages/InGame/PassiveSkillScreenStartNodeBackgroundInactive\" ", StringComparison.OrdinalIgnoreCase))
            {
                lines[i] = $"\"Art/2DArt/UIImages/InGame/PassiveSkillScreenStartNodeBackgroundInactive\" \"{CustomDdsPath}\" 0 0 {Size} {Size}" +
                    (lines[i].EndsWith('\r') ? "\r" : "");
                replaced++;
            }
            else if (trimmed.StartsWith("\"Art/2DArt/UIImages/InGame/4K/PassiveSkillScreenStartNodeBackgroundInactive\" ", StringComparison.OrdinalIgnoreCase))
            {
                lines[i] = $"\"Art/2DArt/UIImages/InGame/4K/PassiveSkillScreenStartNodeBackgroundInactive\" \"{CustomDdsPath}\" 0 0 {Size} {Size}" +
                    (lines[i].EndsWith('\r') ? "\r" : "");
                replaced++;
            }
        }

        if (replaced == 0)
            return null;

        string rebuilt = string.Join('\n', lines);
        byte[] payload = Encoding.Unicode.GetBytes(rebuilt);
        if (!hasBom)
            return payload;

        byte[] output = new byte[2 + payload.Length];
        output[0] = 0xFF;
        output[1] = 0xFE;
        Buffer.BlockCopy(payload, 0, output, 2, payload.Length);
        return output;
    }

    static byte[] RenderCenterRing(int size)
    {
        byte[] rgba = new byte[size * size * 4];
        float half = size * 0.5f;

        // Three attribute orb centers matching PoE's center attribute dial:
        // Int (top, blue), Str (bottom-left, red), Dex (bottom-right, green).
        float orbDist = half * 0.56f;
        float orbRadius = half * 0.175f;
        float orbRim = half * 0.195f;

        const float Cos30 = 0.8660254f;
        const float Sin30 = 0.5f;

        float intX = half, intY = half - orbDist;
        float strX = half - (orbDist * Cos30), strY = half + (orbDist * Sin30);
        float dexX = half + (orbDist * Cos30), dexY = half + (orbDist * Sin30);

        float ringInner = half * 0.72f;
        float ringMid = half * 0.79f;
        float ringOuter = half * 0.87f;

        for (int y = 0; y < size; y++)
        {
            float dy = (y + 0.5f) - half;
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) - half;
                float dist = MathF.Sqrt((dx * dx) + (dy * dy));

                float r = 0, g = 0, b = 0, a = 0;

                // Outer bronze/gold frame ring (transparent inside so the character portrait shows through).
                if (dist >= ringInner && dist <= ringOuter)
                {
                    float t = (dist - ringInner) / (ringOuter - ringInner);
                    float edgeAlpha = SmoothBand(dist, ringInner, ringOuter, 2.5f);
                    float bevel = 1f - MathF.Abs((dist - ringMid) / (ringOuter - ringMid));
                    bevel = Math.Clamp(bevel, 0f, 1f);
                    float sheen = 0.45f + (0.55f * bevel * bevel);

                    // Warm aged bronze/gold matching PoE's passive tree metalwork.
                    r = (48f + (135f * sheen)) * (1f - (0.25f * t));
                    g = (40f + (112f * sheen)) * (1f - (0.25f * t));
                    b = (28f + (76f * sheen)) * (1f - (0.25f * t));
                    a = edgeAlpha * 0.94f;
                }

                // Overlay the 3 attribute-colored orbs (blue Int, red Str, green Dex).
                BlendOrb(x + 0.5f, y + 0.5f, intX, intY, orbRadius, orbRim, 28f, 92f, 215f, ref r, ref g, ref b, ref a);
                BlendOrb(x + 0.5f, y + 0.5f, strX, strY, orbRadius, orbRim, 198f, 36f, 32f, ref r, ref g, ref b, ref a);
                BlendOrb(x + 0.5f, y + 0.5f, dexX, dexY, orbRadius, orbRim, 32f, 162f, 56f, ref r, ref g, ref b, ref a);

                int di = ((y * size) + x) * 4;
                rgba[di] = ClampByte(r);
                rgba[di + 1] = ClampByte(g);
                rgba[di + 2] = ClampByte(b);
                rgba[di + 3] = ClampByte(a * 255f);
            }
        }

        return rgba;
    }

    static void BlendOrb(float px, float py, float cx, float cy, float orbRadius, float rimRadius,
        float baseR, float baseG, float baseB, ref float dstR, ref float dstG, ref float dstB, ref float dstA)
    {
        float dx = px - cx;
        float dy = py - cy;
        float d = MathF.Sqrt((dx * dx) + (dy * dy));
        if (d > rimRadius + 2f) return;

        float srcR, srcG, srcB, srcA;
        if (d <= orbRadius)
        {
            // Radial jewel/liquid fill: darker saturated edge, brighter glowing center, subtle top specular.
            float u = d / orbRadius;
            float core = 1f - (0.55f * u * u);
            float specDx = (px - (cx - (orbRadius * 0.22f))) / orbRadius;
            float specDy = (py - (cy - (orbRadius * 0.28f))) / orbRadius;
            float spec = MathF.Exp(-((specDx * specDx) + (specDy * specDy)) * 7f) * 0.35f;

            srcR = (baseR * core) + (255f * spec);
            srcG = (baseG * core) + (255f * spec);
            srcB = (baseB * core) + (255f * spec);
            srcA = 0.88f;
        }
        else
        {
            // Thin bronze bezel around each attribute orb.
            float edge = Math.Clamp(1f - ((d - rimRadius) / 2f), 0f, 1f);
            float mid = (orbRadius + rimRadius) * 0.5f;
            float bevel = 1f - Math.Clamp(MathF.Abs(d - mid) / ((rimRadius - orbRadius) * 0.5f), 0f, 1f);
            srcR = 65f + (105f * bevel);
            srcG = 54f + (88f * bevel);
            srcB = 36f + (58f * bevel);
            srcA = edge * 0.95f;
        }

        float outA = srcA + (dstA * (1f - srcA));
        if (outA > 0.0001f)
        {
            dstR = ((srcR * srcA) + (dstR * dstA * (1f - srcA))) / outA;
            dstG = ((srcG * srcA) + (dstG * dstA * (1f - srcA))) / outA;
            dstB = ((srcB * srcA) + (dstB * dstA * (1f - srcA))) / outA;
            dstA = outA;
        }
    }

    static float SmoothBand(float d, float inner, float outer, float feather)
    {
        float inA = Math.Clamp((d - inner) / feather, 0f, 1f);
        float outA = Math.Clamp((outer - d) / feather, 0f, 1f);
        return MathF.Min(inA, outA);
    }

    static byte ClampByte(float v) => (byte)Math.Clamp((int)MathF.Round(v), 0, 255);

    static List<MipLevel> BuildMipChain(MipLevel mip0)
    {
        var mips = new List<MipLevel> { mip0 };
        MipLevel current = mip0;
        while (current.Width > 1 || current.Height > 1)
        {
            current = DownsampleHalf(current);
            mips.Add(current);
        }
        return mips;
    }

    static MipLevel DownsampleHalf(MipLevel src)
    {
        int nextW = Math.Max(1, src.Width >> 1);
        int nextH = Math.Max(1, src.Height >> 1);
        byte[] dst = new byte[nextW * nextH * 4];
        byte[] pixels = src.Pixels;

        for (int y = 0; y < nextH; y++)
        {
            int sy0 = Math.Min(y * 2, src.Height - 1);
            int sy1 = Math.Min((y * 2) + 1, src.Height - 1);
            for (int x = 0; x < nextW; x++)
            {
                int sx0 = Math.Min(x * 2, src.Width - 1);
                int sx1 = Math.Min((x * 2) + 1, src.Width - 1);

                int p00 = ((sy0 * src.Width) + sx0) * 4;
                int p10 = ((sy0 * src.Width) + sx1) * 4;
                int p01 = ((sy1 * src.Width) + sx0) * 4;
                int p11 = ((sy1 * src.Width) + sx1) * 4;

                int di = ((y * nextW) + x) * 4;
                for (int c = 0; c < 4; c++)
                {
                    int sum = pixels[p00 + c] + pixels[p10 + c] + pixels[p01 + c] + pixels[p11 + c];
                    dst[di + c] = (byte)((sum + 2) >> 2);
                }
            }
        }

        return new MipLevel(nextW, nextH, dst);
    }

    static byte[] BuildDx10Rgba8Dds(List<MipLevel> mips)
    {
        MipLevel mip0 = mips[0];
        int totalPayload = 0;
        foreach (MipLevel mip in mips) totalPayload += mip.Pixels.Length;

        byte[] output = new byte[Dx10HeaderSize + totalPayload];
        Span<byte> header = output.AsSpan(0, Dx10HeaderSize);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(0, 4), DdsMagic);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(4, 4), 124u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(8, 4), 0x00021007u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(12, 4), (uint)mip0.Height);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(16, 4), (uint)mip0.Width);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(24, 4), 1u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(28, 4), (uint)mips.Count);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(76, 4), 32u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(80, 4), 0x4u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(84, 4), Dx10FourCc);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(108, 4), mips.Count > 1 ? 0x00401008u : 0x00001000u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(128, 4), DxgiFormatRgba8Unorm);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(132, 4), 3u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(140, 4), 1u);

        int offset = Dx10HeaderSize;
        foreach (MipLevel mip in mips)
        {
            Buffer.BlockCopy(mip.Pixels, 0, output, offset, mip.Pixels.Length);
            offset += mip.Pixels.Length;
        }
        return output;
    }

    static byte[] BuildPoeDdsHeader(List<MipLevel> mips, int fullDdsLength)
    {
        int startMip = 0;
        for (int i = 0; i < mips.Count; i++)
        {
            startMip = i;
            if (Math.Max(mips[i].Width, mips[i].Height) <= 20) break;
        }

        List<MipLevel> tailMips = mips.GetRange(startMip, mips.Count - startMip);
        byte[] embeddedDds = BuildLegacyRgba8Dds(tailMips);
        byte[] output = new byte[PoeHeaderPrefixSize + embeddedDds.Length];

        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(0, 4), PoeHeaderVersion);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(4, 4), (uint)mips[0].Width);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(8, 4), (uint)mips[0].Height);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(12, 4), (uint)mips.Count);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(16, 4), PoeHeaderFormatRgba8);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(20, 4), (uint)embeddedDds.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(24, 4), (uint)fullDdsLength);
        Buffer.BlockCopy(embeddedDds, 0, output, PoeHeaderPrefixSize, embeddedDds.Length);
        return output;
    }

    static byte[] BuildLegacyRgba8Dds(List<MipLevel> mips)
    {
        MipLevel top = mips[0];
        int totalPayload = 0;
        foreach (MipLevel mip in mips) totalPayload += mip.Pixels.Length;

        byte[] output = new byte[LegacyHeaderSize + totalPayload];
        Span<byte> header = output.AsSpan(0, LegacyHeaderSize);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(0, 4), DdsMagic);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(4, 4), 124u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(8, 4), 0x0002100Fu);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(12, 4), (uint)top.Height);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(16, 4), (uint)top.Width);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(20, 4), (uint)(top.Width * 4));
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(24, 4), 1u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(28, 4), (uint)mips.Count);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(76, 4), 32u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(80, 4), 0x41u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(88, 4), 32u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(92, 4), 0x000000FFu);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(96, 4), 0x0000FF00u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(100, 4), 0x00FF0000u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(104, 4), 0xFF000000u);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(108, 4), mips.Count > 1 ? 0x00401008u : 0x00001000u);

        int offset = LegacyHeaderSize;
        foreach (MipLevel mip in mips)
        {
            Buffer.BlockCopy(mip.Pixels, 0, output, offset, mip.Pixels.Length);
            offset += mip.Pixels.Length;
        }
        return output;
    }
}
