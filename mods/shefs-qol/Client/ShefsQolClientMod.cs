using System.Buffers.Binary;
using System.Text.Json;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.ShefsQol.Client;

public sealed class ShefsQolClientMod : IClientMod
{
    const string PassiveSkillsPath = "Data/PassiveSkills.datc64";
    const string VillageBalancePath = "Data/VillageBalancePerLevelShared.datc64";
    const int OverlayPriority = 100;

    // VillageBalancePerLevelShared.datc64 column offsets (7 x i32 = 28 bytes/row):
    // 0: MaxAccountLevel (i32), 4: __col1 (i32), 8: __col2 (i32), 12: GoldRespecCost (i32), 16..27: __col4..6 (3*i32).
    const int VillageLevelOffset = 0;
    const int VillageGoldRespecCostOffset = 12;
    const int VillageMinRowSize = 16;

    const int DefaultGoldRespecBaseCost = 2;
    const double DefaultGoldRespecPerLevel = 0.5;

    // PassiveSkills.datc64 column offsets (64-bit layout):
    // 0: Id (str 8), 8: Icon (str 8), 16: Stats (fk[] 16), 32..47: Stat1..4 (4*i32),
    // 48: PassiveSkillGraphId (u16), 50: Name (str 8), 58: Characters (fk[] 16: u64 count, u64 offset).
    const int GraphIdOffset = 48;
    const int CharactersCountOffset = 58;
    const int CharactersDataOffset = 66;
    const int MinRowSize = 74;

    const ushort ScionStartGraphId = 58833;
    const long ScionCharacterRow = 2;
    const int ClassCount = 7;

    static readonly HashSet<ushort> OtherClassStartGraphIds =
    [
        47175, // Marauder (row 0)
        54447, // Witch    (row 1)
        50459, // Ranger   (row 3)
        50986, // Duelist  (row 4)
        44683, // Shadow   (row 5)
        61525, // Templar  (row 6)
    ];

    sealed record ClientConfig(
        bool ScionPassiveStart,
        bool CheapGoldRespec,
        int GoldRespecBaseCost,
        double GoldRespecPerLevel);

    public void Load(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        ClientConfig config = ReadConfig(context);

        if (config.ScionPassiveStart)
            ApplyScionPassiveStart(context);
        else
            context.Logger.Info("scionPassiveStart is disabled in config; keeping stock PassiveSkills.datc64.");

        if (config.CheapGoldRespec)
            ApplyCheapGoldRespec(context, config.GoldRespecBaseCost, config.GoldRespecPerLevel);
        else
            context.Logger.Info("cheapGoldRespec is disabled in config; keeping stock VillageBalancePerLevelShared.datc64.");
    }

    public void Unload() { }

    static void ApplyScionPassiveStart(IClientContext context)
    {
        byte[]? stock = context.Game.Files.ReadStockGameFile(PassiveSkillsPath);
        if (stock is null || stock.Length < 12)
        {
            context.Logger.Warn($"Could not read stock '{PassiveSkillsPath}'; keeping default class starts.");
            return;
        }

        byte[]? patched = TryPatchPassiveSkills(stock, context.Logger);
        if (patched is null)
            return;

        IDisposable registration = context.Game.Files.RegisterVirtualFile(PassiveSkillsPath, patched, OverlayPriority);
        context.TrackDisposable(registration);
        context.Logger.Info("Patched Data/PassiveSkills.datc64: all 7 classes now start at the Scion center node (58833).");

        CenterRingOverlay.Register(context, context.Game);
    }

    static void ApplyCheapGoldRespec(IClientContext context, int baseCost, double perLevel)
    {
        byte[]? stock = context.Game.Files.ReadStockGameFile(VillageBalancePath);
        if (stock is null || stock.Length < 12)
        {
            context.Logger.Warn($"Could not read stock '{VillageBalancePath}'; keeping default gold respec costs.");
            return;
        }

        byte[]? patched = TryPatchVillageBalance(stock, baseCost, perLevel, context.Logger);
        if (patched is null)
            return;

        IDisposable registration = context.Game.Files.RegisterVirtualFile(VillageBalancePath, patched, OverlayPriority);
        context.TrackDisposable(registration);
        int l1 = ComputeGoldRespecCost(1, baseCost, perLevel);
        int l100 = ComputeGoldRespecCost(100, baseCost, perLevel);
        context.Logger.Info($"Patched {VillageBalancePath}: GoldRespecCost = {baseCost} + {perLevel:0.##}/lvl ({l1}g @ L1, {l100}g @ L100).");
    }

    static ClientConfig ReadConfig(IClientContext context)
    {
        bool scionStart = true;
        bool cheapRespec = true;
        int baseCost = DefaultGoldRespecBaseCost;
        double perLevel = DefaultGoldRespecPerLevel;

        try
        {
            string configPath = Path.GetFullPath(Path.Combine(context.ModDirectory, "..", "..", "..", "data", "mods", "shefs-qol.json"));
            if (!File.Exists(configPath))
                return new(scionStart, cheapRespec, baseCost, perLevel);

            using var doc = JsonDocument.Parse(File.ReadAllText(configPath));
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return new(scionStart, cheapRespec, baseCost, perLevel);

            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (prop.Name.Equals("scionPassiveStart", StringComparison.OrdinalIgnoreCase) &&
                    prop.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                    scionStart = prop.Value.GetBoolean();
                else if (prop.Name.Equals("cheapGoldRespec", StringComparison.OrdinalIgnoreCase) &&
                    prop.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                    cheapRespec = prop.Value.GetBoolean();
                else if (prop.Name.Equals("goldRespecBaseCost", StringComparison.OrdinalIgnoreCase) &&
                    prop.Value.ValueKind == JsonValueKind.Number && prop.Value.TryGetInt32(out int parsedBase))
                    baseCost = Math.Clamp(parsedBase, 0, 10000);
                else if (prop.Name.Equals("goldRespecPerLevel", StringComparison.OrdinalIgnoreCase) &&
                    prop.Value.ValueKind == JsonValueKind.Number && prop.Value.TryGetDouble(out double parsedPerLevel) &&
                    double.IsFinite(parsedPerLevel))
                    perLevel = Math.Clamp(parsedPerLevel, 0, 100);
            }
        }
        catch (Exception ex)
        {
            context.Logger.Warn($"Could not read shefs-qol config; using defaults ({ex.Message}).");
        }

        return new(scionStart, cheapRespec, baseCost, perLevel);
    }

    static int ComputeGoldRespecCost(int level, int baseCost, double perLevel)
    {
        int clampedLevel = Math.Max(1, level);
        return Math.Max(0, (int)Math.Round(baseCost + (clampedLevel - 1) * perLevel, MidpointRounding.AwayFromZero));
    }

    static byte[]? TryPatchVillageBalance(byte[] stock, int baseCost, double perLevel, IModLogger logger)
    {
        int rowCount = BinaryPrimitives.ReadInt32LittleEndian(stock.AsSpan(0, 4));
        if (rowCount <= 0)
        {
            logger.Warn("VillageBalancePerLevelShared.datc64 has invalid row count.");
            return null;
        }

        int sepOffset = FindMagicSeparator(stock);
        if (sepOffset < 4 || (sepOffset - 4) % rowCount != 0)
        {
            logger.Warn($"VillageBalancePerLevelShared.datc64 magic separator invalid (sep={sepOffset}, rows={rowCount}).");
            return null;
        }

        int rowSize = (sepOffset - 4) / rowCount;
        if (rowSize < VillageMinRowSize)
        {
            logger.Warn($"VillageBalancePerLevelShared.datc64 row size {rowSize} is smaller than expected ({VillageMinRowSize}).");
            return null;
        }

        byte[] patched = new byte[stock.Length];
        Buffer.BlockCopy(stock, 0, patched, 0, stock.Length);

        for (int i = 0; i < rowCount; i++)
        {
            int rowStart = 4 + (i * rowSize);
            int level = BinaryPrimitives.ReadInt32LittleEndian(patched.AsSpan(rowStart + VillageLevelOffset, 4));
            if (level <= 0)
                level = i + 1;
            int newCost = ComputeGoldRespecCost(level, baseCost, perLevel);
            BinaryPrimitives.WriteInt32LittleEndian(patched.AsSpan(rowStart + VillageGoldRespecCostOffset, 4), newCost);
        }

        return patched;
    }

    static byte[]? TryPatchPassiveSkills(byte[] stock, IModLogger logger)
    {
        int rowCount = BinaryPrimitives.ReadInt32LittleEndian(stock.AsSpan(0, 4));
        if (rowCount <= 0)
        {
            logger.Warn("PassiveSkills.datc64 has invalid row count.");
            return null;
        }

        int sepOffset = FindMagicSeparator(stock);
        if (sepOffset < 4 || (sepOffset - 4) % rowCount != 0)
        {
            logger.Warn($"PassiveSkills.datc64 magic separator invalid (sep={sepOffset}, rows={rowCount}).");
            return null;
        }

        int rowSize = (sepOffset - 4) / rowCount;
        if (rowSize < MinRowSize)
        {
            logger.Warn($"PassiveSkills.datc64 row size {rowSize} is smaller than expected ({MinRowSize}).");
            return null;
        }

        int scionRowOffset = -1;
        var otherRowOffsets = new List<int>(6);

        for (int i = 0; i < rowCount; i++)
        {
            int rowStart = 4 + (i * rowSize);
            ushort graphId = BinaryPrimitives.ReadUInt16LittleEndian(stock.AsSpan(rowStart + GraphIdOffset, 2));
            ulong charCount = BinaryPrimitives.ReadUInt64LittleEndian(stock.AsSpan(rowStart + CharactersCountOffset, 8));

            if (graphId == ScionStartGraphId)
            {
                if (charCount != 1)
                {
                    logger.Warn($"Scion start node 58833 has unexpected Characters count {charCount}; aborting patch.");
                    return null;
                }
                ulong charDataRel = BinaryPrimitives.ReadUInt64LittleEndian(stock.AsSpan(rowStart + CharactersDataOffset, 8));
                int charDataAbs = sepOffset + checked((int)charDataRel);
                if (charDataAbs < sepOffset || charDataAbs + 16 > stock.Length)
                {
                    logger.Warn("Scion start node Characters pointer out of bounds; aborting patch.");
                    return null;
                }
                long charRow = BinaryPrimitives.ReadInt64LittleEndian(stock.AsSpan(charDataAbs, 8));
                if (charRow != ScionCharacterRow)
                {
                    logger.Warn($"Scion start node points to character row {charRow} instead of {ScionCharacterRow}; aborting patch.");
                    return null;
                }
                scionRowOffset = rowStart;
            }
            else if (OtherClassStartGraphIds.Contains(graphId))
            {
                otherRowOffsets.Add(rowStart);
            }
        }

        if (scionRowOffset < 0 || otherRowOffsets.Count != OtherClassStartGraphIds.Count)
        {
            logger.Warn($"Could not find all 7 class start nodes (scion={scionRowOffset >= 0}, others={otherRowOffsets.Count}/6); aborting patch.");
            return null;
        }

        // Append 7 foreignrow entries (16 bytes each: i64 rowIndex, i64 unused=0) for character rows 0..6.
        byte[] patched = new byte[stock.Length + (ClassCount * 16)];
        Buffer.BlockCopy(stock, 0, patched, 0, stock.Length);

        ulong allCharsRelOffset = (ulong)(stock.Length - sepOffset);
        for (int c = 0; c < ClassCount; c++)
        {
            int pos = stock.Length + (c * 16);
            BinaryPrimitives.WriteInt64LittleEndian(patched.AsSpan(pos, 8), c);
            BinaryPrimitives.WriteInt64LittleEndian(patched.AsSpan(pos + 8, 8), 0);
        }

        // Assign all 7 classes to Scion's center start node.
        BinaryPrimitives.WriteUInt64LittleEndian(patched.AsSpan(scionRowOffset + CharactersCountOffset, 8), ClassCount);
        BinaryPrimitives.WriteUInt64LittleEndian(patched.AsSpan(scionRowOffset + CharactersDataOffset, 8), allCharsRelOffset);

        // Clear the other 6 class start nodes.
        foreach (int rowStart in otherRowOffsets)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(patched.AsSpan(rowStart + CharactersCountOffset, 8), 0);
            BinaryPrimitives.WriteUInt64LittleEndian(patched.AsSpan(rowStart + CharactersDataOffset, 8), 0);
        }

        return patched;
    }

    static int FindMagicSeparator(byte[] data)
    {
        ReadOnlySpan<byte> magic = [0xBB, 0xBB, 0xBB, 0xBB, 0xBB, 0xBB, 0xBB, 0xBB];
        return data.AsSpan(4).IndexOf(magic) is int idx and >= 0 ? idx + 4 : -1;
    }
}
