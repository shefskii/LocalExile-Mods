using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

public sealed record ShefsQolSettings(
    int UniqueLevelRequirement,
    bool HeadhunterLevel1,
    bool ChaseUniquesLevel1,
    bool LevellingUniquesLevel1,
    bool ScionPassiveStart,
    bool AllClassVendorSupports,
    bool AllClassVendorSkills,
    bool CheapGoldRespec,
    int GoldRespecBaseCost,
    double GoldRespecPerLevel,
    bool CheapGoldGamble,
    int GoldGambleBaseCost,
    double GoldGamblePerLevel);

public sealed class ShefsQolMod : IMod
{
    // PassiveSkills.dat seven1490 (Scion center start node).
    const ushort ScionStartNode = 58833;
    const int ClassCount = 7;

    static readonly string[] HeadhunterNames =
    [
        "Headhunter",
        "Replica Headhunter",
    ];

    static readonly string[] ChaseUniqueNames =
    [
        "Mageblood",
        "The Squire",
        "Kalandra's Touch",
        "Defiance of Destiny",
        "Original Sin",
        "Nimis",
        "Ashes of the Stars",
        "Crystallised Omniscience",
        "Aul's Uprising",
        "Stranglegasp",
        "Uul-Netol's Vow",
        "Stasis Prison",
        "Hateforge",
        "Ralakesh's Impatience",
        "Svalinn",
        "Aegis Aurora",
        "The Brass Dome",
        "Farrul's Fur",
        "Replica Farrul's Fur",
        "Doryani's Prototype",
        "Starforge",
        "Voidforge",
        "Echoforge",
        "Atziri's Disfavour",
        "The Saviour",
        "Rakiata's Dance",
        "Voltaxic Rift",
        "Soul Taker",
        "Marohi Erqi",
        "Lioneye's Glare",
        "Divinarius",
        "Varunastra",
        "Kingmaker",
        "Bino's Kitchen Knife",
        "Bloodseeker",
        "Progenesis",
        "Bottled Faith",
        "Oriath's End",
        "Dying Sun",
        "Taste of Hate",
        "Cinderswallow Urn",
        "Vessel of Vinktar",
    ];

    static readonly string[] LevellingUniqueNames =
    [
        // Helmets
        "Goldrim", "Thrillsteel", "Honorhome", "Honourhome", "Asenath's Mark", "Asenath's Chant",
        "Starkonja's Head", "Devoto's Devotion", "Heatshiver", "Deidbell", "Deidbellow",
        "Fairgraves' Tricorne", "Crown of Thorns", "Sudden Dawn",
        // Body Armours
        "Tabula Rasa", "Thousand Ribbons", "Bramblejack", "Skin of the Loyal", "Skin of the Lords",
        "Foxshade", "Fox's Fortune", "Ashrend", "Cloak of Flame", "Belly of the Beast",
        "Queen of the Forest", "Carcass Jack", "Kintsugi", "Dialla's Malefaction",
        // Gloves
        "Lochtonial Caress", "Ondar's Clasp", "Hrimsorrow", "Doedre's Tenure", "Sadima's Touch",
        "Facebreaker", "Meginord's Vise", "Winds of Change", "Shadows and Dust", "Flesh and Spirit",
        // Boots
        "Seven-League Step", "Wanderlust", "Nomic's Storm", "Victario's Flight", "Sundance",
        "Wake of Destruction", "Windscream", "Atziri's Step", "Darkray Vectors", "Kaom's Roots",
        // Belts
        "String of Servitude", "Belt of the Deceiver", "Wurm's Molt", "Prismweave",
        "Meginord's Girdle", "Darkness Enthroned",
        // Amulets
        "Karui Ward", "Replica Karui Ward", "Karui Charge", "Atziri's Foible", "Astramentis",
        "Stone of Lazhwar", "Tear of Purity", "Sidhebreath", "Araku Tiki", "Ngamahu Tiki",
        "Carnage Heart",
        // Rings
        "Praxis", "Le Heup of All", "Perandus Signet", "Berek's Respite", "Berek's Grip",
        "Berek's Pass", "Kaom's Sign", "Kaom's Way", "Thief's Torment", "Pyre",
        "Call of the Brotherhood", "Dream Fragments", "Blackheart", "Doedre's Damning",
        "Replica Doedre's Damning", "Malachai's Artifice", "Replica Malachai's Artifice",
        // Bows & Quivers
        "Quill Rain", "Storm Cloud", "The Tempest", "Roth's Reach", "Silverbranch", "Silverbough",
        "Doomfletch", "Doomfletch's Prism", "Death's Harp", "Death's Opus", "Chin Sol", "Windripper",
        "Hyrri's Bite", "Hyrri's Demise", "Craghead", "Cragfall", "Skirmish", "Blackgleam",
        "The Signal Fire", "Drillneck", "Asphyxia's Wrath", "Rigwald's Quills",
        // Wands & Sceptres & Daggers & Claws
        "Lifesprig", "Axiom Perpetuum", "Abberath's Horn", "Reverberation Rod", "Amplification Rod",
        "The Poet's Pen", "Apep's Rage", "Moonsorrow", "Piscator's Vigil", "Obliteration",
        "Cold Iron Point", "Clayshaper", "Mjölner", "Cospri's Malice", "The Dark Seer",
        "Singularity", "Doryani's Catalyst", "Doon Cuebiyari", "Wasp Nest", "Mortem Morsu",
        "Touch of Anguish", "Hand of Thought and Motion", "Hand of Wisdom and Action",
        // Swords, Axes, Maces, Staves
        "Redbeak", "Dreadbeak", "The Screaming Eagle", "The Gryphon", "Brightbeak",
        "Fidelitas' Spike", "The Princess", "Lakishu's Blade", "Oni-Goroshi", "Ewar's Mirage",
        "Ichimonji", "Scaeva", "Ahn's Might", "Dreamfeather", "Replica Dreamfeather",
        "Limbsplit", "Wideswing", "The Cauteriser", "Sinvicta's Mettle", "Shiversting",
        "Geofri's Baptism", "Pillar of the Caged God", "Chober Chaber", "Sire of Shards",
        "The Whispering Ice", "Tremor Rod", "Pledge of Hands", "Femurs of the Saints",
        // Shields
        "Crest of Perandus", "Lycosidae", "Atziri's Mirror", "Daresso's Courage",
        "Victario's Charity", "Prism Guardian", "Saffell's Frame", "Rise of the Phoenix",
        "Kaltenhalt", "Kaltensoul", "Springleaf", "The Oak", "Matua Tupuna", "Chernobog's Pillar",
    ];

    static readonly string CharactersPath = Path.Combine("data", "mods", "shefs-qol", "characters.json");
    static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    readonly ConcurrentDictionary<string, byte> _enrolled = new(StringComparer.OrdinalIgnoreCase);
    readonly Lock _saveLock = new();

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        LoadEnrolledCharacters();

        // Only characters created after loading this mod are enrolled for passive-tree start changes;
        // existing characters' passive trees are never touched.
        GameEvents.CharacterCreated.Add(id, ctx =>
        {
            Enroll(ctx.Account, ctx.Name);
            return Task.CompletedTask;
        });

        var settings = mod.Settings<ShefsQolSettings>();

        if (settings.HeadhunterLevel1 || settings.ChaseUniquesLevel1 || settings.LevellingUniquesLevel1)
            RegisterLevelOverrideUniques(id, Math.Clamp(settings.UniqueLevelRequirement, 1, 100),
                settings.HeadhunterLevel1, settings.ChaseUniquesLevel1, settings.LevellingUniquesLevel1);

        if (settings.ScionPassiveStart)
            OrdinaryPassiveRules.StartNodeOverride.Add(id, (player, _) =>
                player is not null && IsEnrolled(player) ? ScionStartNode : null);

        if (settings.AllClassVendorSupports || settings.AllClassVendorSkills)
            RegisterAllClassVendorGems(id, settings.AllClassVendorSupports, settings.AllClassVendorSkills);

        if (settings.CheapGoldRespec)
            RegisterCheapGoldRespec(id, Math.Clamp(settings.GoldRespecBaseCost, 0, 10000), Math.Clamp(settings.GoldRespecPerLevel, 0, 100));

        if (settings.CheapGoldGamble)
            RegisterCheapGoldGamble(id, Math.Clamp(settings.GoldGambleBaseCost, 1, 10000), Math.Clamp(settings.GoldGamblePerLevel, 0, 500));

        Task HandleCommand(Player conn, string[] args) => RunCommand(mod, conn, args);
        GameEvents.Command(id, "shefsqol", "/shefsqol [level|headhunter|chase|levelling|uniques|scionstart|supports|skills|gems|respec|respecbase|respecperlevel|gamble|gamblebase|gambleperlevel] [value] (configure shef's QoL)", HandleCommand);
        GameEvents.Command(id, "sqol", "/sqol [level|headhunter|chase|levelling|uniques|scionstart|supports|skills|gems|respec|respecbase|respecperlevel|gamble|gamblebase|gambleperlevel] [value] (alias for /shefsqol)", HandleCommand);
    }

    public static int GoldRespecCostPerNode(int level, int baseCost, double perLevel)
    {
        int clampedLevel = Math.Max(1, level);
        return Math.Max(0, (int)Math.Round(baseCost + (clampedLevel - 1) * perLevel, MidpointRounding.AwayFromZero));
    }

    public static uint GoldGambleCostForLevel(int level, int baseCost, double perLevel)
    {
        int clampedLevel = Math.Max(1, level);
        long cost = (long)Math.Round(baseCost + (clampedLevel - 1) * perLevel, MidpointRounding.AwayFromZero);
        return (uint)Math.Clamp(cost, 1, int.MaxValue);
    }

    static void RegisterCheapGoldRespec(string id, int baseCost, double perLevel)
    {
        Game.GoldRespecCostOverride.Add(id, (player, nodes, level, _) =>
        {
            long perNode = GoldRespecCostPerNode(level, baseCost, perLevel);
            var tree = Game.PassivesFor(player);
            return nodes.Sum(n => tree.Find(n) is { IsAscendancy: false } node ? perNode * node.RespecMultiplier : 0);
        });
    }

    static void RegisterCheapGoldGamble(string id, int baseCost, double perLevel)
    {
        GameEvents.Gambles.Add(id, window =>
        {
            uint price = GoldGambleCostForLevel(window.CharacterLevel, baseCost, perLevel);
            for (int i = 0; i < window.Offers.Count; i++)
                window.Offers[i] = window.Offers[i] with { Gold = price };
        });
    }

    static string CharacterKey(string account, string name) => $"{account.Trim()}:{name.Trim()}";

    bool IsEnrolled(Player player) =>
        player.Character.Account is { Length: > 0 } account &&
        player.Character.Name is { Length: > 0 } name &&
        _enrolled.ContainsKey(CharacterKey(account, name));

    void Enroll(string account, string name)
    {
        if (!_enrolled.TryAdd(CharacterKey(account, name), 0))
            return;

        lock (_saveLock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CharactersPath)!);
            string[] sorted = [.. _enrolled.Keys.Order(StringComparer.OrdinalIgnoreCase)];
            File.WriteAllText(CharactersPath, JsonSerializer.Serialize(sorted, JsonOpts));
        }
    }

    void LoadEnrolledCharacters()
    {
        if (!File.Exists(CharactersPath))
            return;

        try
        {
            string[]? keys = JsonSerializer.Deserialize<string[]>(File.ReadAllText(CharactersPath));
            if (keys is null) return;
            foreach (string key in keys)
                if (!string.IsNullOrWhiteSpace(key))
                    _enrolled.TryAdd(key, 0);
        }
        catch
        {
            // Keep existing characters untouched if the file cannot be read.
        }
    }

    static void RegisterLevelOverrideUniques(string id, int targetLevel, bool headhunter, bool chase, bool levelling)
    {
        string preferredModId = targetLevel == 4 ? "LevelRequirementOverrideUnique__4" : "LevelRequirementOverrideUnique__1";
        var overrideMod = Program.Items.Mods.ById(preferredModId) ?? Program.Items.Mods.ById("LevelRequirementOverrideUnique__1");
        if (overrideMod is null)
            throw new InvalidOperationException("LevelRequirementOverrideUnique modifier not found.");

        var modHashesByType = new Dictionary<uint, HashSet<ushort>>();
        var modlessTypes = new HashSet<uint>();

        void AddGroup(string[] names)
        {
            foreach (string name in names)
            {
                if (Game.Uniques.Find(name) is not { } def)
                    continue;
                if (Program.Items.Find(def.BaseTypeId) is not { } baseType)
                    continue;

                if (def.Mods.Length == 0)
                {
                    modlessTypes.Add(baseType.Hash);
                    continue;
                }

                if (!modHashesByType.TryGetValue(baseType.Hash, out var set))
                    modHashesByType[baseType.Hash] = set = [];

                foreach (string modId in def.Mods)
                    if (Program.Items.Mods.ById(modId) is { } modRow)
                        set.Add(modRow.Hash);
            }
        }

        if (headhunter) AddGroup(HeadhunterNames);
        if (chase) AddGroup(ChaseUniqueNames);
        if (levelling) AddGroup(LevellingUniqueNames);

        if (modHashesByType.Count == 0 && modlessTypes.Count == 0)
            return;

        ItemMod[] extra = [new(ModSection.Hidden, overrideMod.Hash, [targetLevel])];
        var deltaCache = new ConcurrentDictionary<int, ItemMod[]>();

        GameEvents.ItemExtraMods.Add(id, item =>
        {
            if (item.Rarity != ItemRarity.Unique)
                return null;

            bool matched = false;
            if (modHashesByType.TryGetValue(item.TypeHash, out var expectedMods))
            {
                foreach (var m in item.Mods)
                    if (expectedMods.Contains(m.Hash))
                    {
                        matched = true;
                        break;
                    }
            }
            if (!matched && !(item.Mods.Count == 0 && modlessTypes.Contains(item.TypeHash)))
                return null;

            // Inspect the item's own mods (including hidden LevelRequirementOverrideUnique__* mods from UniqueCatalog)
            // so we never raise a level 0/1 item and never double-add onto an existing override (e.g. Karui Ward's 5 + 4 = 9).
            int existingOverride = 0;
            int localPlus = 0;
            int maxModReq = 0;
            foreach (var m in item.Mods)
            {
                if (Program.Items.Mods.ByHash(m.Hash) is not { } modRow) continue;
                maxModReq = Math.Max(maxModReq, modRow.Level * 4 / 5);
                int count = Math.Min(modRow.Stats.Count, m.Values.Count);
                for (int i = 0; i < count; i++)
                {
                    if (!modRow.Stats[i].Local) continue;
                    uint stat = modRow.Stats[i].Id;
                    if (stat == Stat.LocalLevelRequirementOverride) existingOverride += m.Values[i];
                    else if (stat == Stat.LocalLevelRequirementPlus) localPlus += m.Values[i];
                }
            }

            if (existingOverride > 0)
            {
                if (existingOverride <= targetLevel)
                    return null;
                int delta = targetLevel - existingOverride;
                return deltaCache.GetOrAdd(delta, d => [new(ModSection.Hidden, overrideMod.Hash, [d])]);
            }

            int dropLevel = Program.Items.ByHash(item.TypeHash)?.DropLevel ?? 0;
            int naturalReq = Math.Max(0, Math.Max(dropLevel, maxModReq) + localPlus);
            return naturalReq <= targetLevel ? null : extra;
        });
    }

    static void RegisterAllClassVendorGems(string id, bool includeSupports, bool includeSkills)
    {
        int[] starterSupports = includeSupports ? LoadStarterGemRows("StartSupportGem", wantSupport: true) : [];
        int[] starterSkills = includeSkills ? LoadStarterGemRows("StartSkillGem", wantSupport: false) : [];

        VendorsFeature.ExtraGemVendorStock.Add(id, (player, npcId, flags) =>
        {
            var league = Program.LeagueFor(player);
            if (league.HardMode)
                return [];

            bool wantSupports = includeSupports && league.Rules.SellsSupportGems;
            bool wantSkills = includeSkills;
            if (!wantSupports && !wantSkills)
                return [];

            var catalog = Game.ItemsFor(player);
            var gems = GemVendorStock.For(catalog, Game.Npcs, Game.SkillsFor(player), league.HardMode, league.Rules.SupportGemRewards);
            var added = new HashSet<int>();

            // Include every class's quest-unlocked skill/support gems for this vendor (Acts 1-10).
            for (int cls = 0; cls < ClassCount; cls++)
            {
                foreach (int row in gems.Stock(npcId, cls, flags, league.HardMode, player.Pools.Level, league.Rules))
                {
                    if (catalog.Row(row) is not { } type || catalog.Gem(type) is not { } gem)
                        continue;
                    if ((gem.IsSupport && wantSupports) || (!gem.IsSupport && wantSkills))
                        added.Add(row);
                }
            }

            // Include every class's Twilight Strand starter gems at Act 1 Nessa (and Acts 7-9 / Siosa).
            bool includesAct1 =
                npcId.Equals("Metadata/NPC/Act1/Nessa", StringComparison.OrdinalIgnoreCase) ||
                npcId.Equals("Metadata/NPC/Act7/YeenaTown", StringComparison.OrdinalIgnoreCase) ||
                npcId.Equals("Metadata/NPC/Act8/ClarissaTown", StringComparison.OrdinalIgnoreCase) ||
                npcId.Equals("Metadata/NPC/Act9/PetarusVanja", StringComparison.OrdinalIgnoreCase) ||
                (npcId.Equals("Metadata/NPC/Act3/Siosa", StringComparison.OrdinalIgnoreCase) && flags.Contains(GemVendorStock.SiosaUnlock));

            if (includesAct1)
            {
                if (wantSupports)
                    foreach (int row in starterSupports)
                        if (catalog.Row(row) is { } type && league.Rules.AllowsGemBase(type.Id))
                            added.Add(row);

                if (wantSkills)
                    foreach (int row in starterSkills)
                        if (catalog.Row(row) is { } type && league.Rules.AllowsGemBase(type.Id))
                            added.Add(row);
            }

            return added;
        });
    }

    static int[] LoadStarterGemRows(string column, bool wantSupport)
    {
        var result = new HashSet<int>();
        if (!ClientTables.Has("Characters") || !ClientTables.Has("SkillGems"))
            return [];

        var chars = ClientTables.Table("Characters");
        var skillGems = ClientTables.Table("SkillGems");
        foreach (var ch in chars)
        {
            if (ch.IntOrNull(column) is int gemRow && gemRow >= 0 && gemRow < skillGems.Count
                && skillGems[gemRow].IntOrNull("BaseItemTypesKey") is int baseRow
                && Program.Items.Row(baseRow) is { } type
                && Program.Items.Gem(type) is { } gem
                && gem.IsSupport == wantSupport)
                result.Add(baseRow);
        }
        return [.. result];
    }

    Task RunCommand(IModContext mod, Player conn, string[] args)
    {
        var current = mod.Settings<ShefsQolSettings>();
        if (args.Length == 0)
        {
            string status = IsEnrolled(conn) ? "new (scion start active)" : "existing (scion start untouched)";
            int lvlNow = Math.Max(1, conn.Pools.Level);
            int perNodeNow = GoldRespecCostPerNode(lvlNow, current.GoldRespecBaseCost, current.GoldRespecPerLevel);
            uint gambleNow = GoldGambleCostForLevel(lvlNow, current.GoldGambleBaseCost, current.GoldGamblePerLevel);
            return conn.Commands!.Reply(
                $"shef's QoL [{status}] — uniqueLevel: {current.UniqueLevelRequirement}, headhunter: {OnOff(current.HeadhunterLevel1)}, " +
                $"chase: {OnOff(current.ChaseUniquesLevel1)}, levelling: {OnOff(current.LevellingUniquesLevel1)}, " +
                $"scionstart: {OnOff(current.ScionPassiveStart)}, supports: {OnOff(current.AllClassVendorSupports)}, " +
                $"skills: {OnOff(current.AllClassVendorSkills)}, respec: {OnOff(current.CheapGoldRespec)} ({current.GoldRespecBaseCost}+{current.GoldRespecPerLevel:0.##}/lvl={perNodeNow}g @ L{lvlNow}), " +
                $"gamble: {OnOff(current.CheapGoldGamble)} ({current.GoldGambleBaseCost}+{current.GoldGamblePerLevel:0.##}/lvl={gambleNow}g @ L{lvlNow}) " +
                "| usage: /shefsqol <level|headhunter|chase|levelling|uniques|scionstart|supports|skills|gems|respec|respecbase|respecperlevel|gamble|gamblebase|gambleperlevel> [value]");
        }

        string key = args[0].ToLowerInvariant();
        if (key is "level" or "lvl" or "uniquelevel" or "uniquelevelrequirement")
        {
            if (args.Length < 2 || !int.TryParse(args[1], out int lvl) || lvl < 1 || lvl > 100)
                return conn.Commands!.Reply("Expected a level from 1 to 100. Usage: /shefsqol level <1-100>");
            mod.SaveSettings(current with { UniqueLevelRequirement = lvl });
            return conn.Commands!.Reply($"shef's QoL: uniqueLevelRequirement = {lvl} (change areas to refresh existing item tooltips).");
        }

        if (key is "respecbase" or "goldrespecbasecost")
        {
            if (args.Length < 2 || !int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int baseCost) || baseCost < 0 || baseCost > 10000)
                return conn.Commands!.Reply("Expected a gold amount from 0 to 10000. Usage: /shefsqol respecbase <0-10000>");
            mod.SaveSettings(current with { GoldRespecBaseCost = baseCost });
            return conn.Commands!.Reply($"shef's QoL: goldRespecBaseCost = {baseCost} (applies on server now; restart client to update displayed respec cost).");
        }

        if (key is "respecperlevel" or "respecscale" or "goldrespecperlevel")
        {
            if (args.Length < 2 || !double.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double perLevel) || !double.IsFinite(perLevel) || perLevel < 0 || perLevel > 100)
                return conn.Commands!.Reply("Expected a number from 0 to 100 (0 = flat cost). Usage: /shefsqol respecperlevel <0-100>");
            mod.SaveSettings(current with { GoldRespecPerLevel = perLevel });
            return conn.Commands!.Reply($"shef's QoL: goldRespecPerLevel = {perLevel:0.##} (applies on server now; restart client to update displayed respec cost).");
        }

        if (key is "gamblebase" or "goldgamblebasecost")
        {
            if (args.Length < 2 || !int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int baseCost) || baseCost < 1 || baseCost > 10000)
                return conn.Commands!.Reply("Expected a gold amount from 1 to 10000. Usage: /shefsqol gamblebase <1-10000>");
            mod.SaveSettings(current with { GoldGambleBaseCost = baseCost });
            return conn.Commands!.Reply($"shef's QoL: goldGambleBaseCost = {baseCost} (reopen the gamble window to refresh prices).");
        }

        if (key is "gambleperlevel" or "gamblescale" or "goldgambleperlevel")
        {
            if (args.Length < 2 || !double.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double perLevel) || !double.IsFinite(perLevel) || perLevel < 0 || perLevel > 500)
                return conn.Commands!.Reply("Expected a number from 0 to 500 (0 = flat cost). Usage: /shefsqol gambleperlevel <0-500>");
            mod.SaveSettings(current with { GoldGamblePerLevel = perLevel });
            return conn.Commands!.Reply($"shef's QoL: goldGamblePerLevel = {perLevel:0.##} (reopen the gamble window to refresh prices).");
        }

        bool? explicitValue = args.Length >= 2 ? ParseBool(args[1]) : null;
        if (args.Length >= 2 && explicitValue is null)
            return conn.Commands!.Reply("Expected on/off (or true/false, 1/0). Usage: /shefsqol <headhunter|chase|levelling|uniques|scionstart|supports|skills|gems|respec|gamble> [on|off]");

        ShefsQolSettings next;
        string note;
        switch (key)
        {
            case "headhunter":
            case "hh":
            case "headhunterlevel1":
            {
                bool value = explicitValue ?? !current.HeadhunterLevel1;
                next = current with { HeadhunterLevel1 = value };
                note = $"headhunterLevel1 = {OnOff(value)} (change areas to refresh existing item tooltips).";
                break;
            }
            case "chase":
            case "chaseuniques":
            case "chaseuniqueslevel1":
            {
                bool value = explicitValue ?? !current.ChaseUniquesLevel1;
                next = current with { ChaseUniquesLevel1 = value };
                note = $"chaseUniquesLevel1 = {OnOff(value)} (change areas to refresh existing item tooltips).";
                break;
            }
            case "levelling":
            case "leveling":
            case "levellinguniques":
            case "levellinguniqueslevel1":
            {
                bool value = explicitValue ?? !current.LevellingUniquesLevel1;
                next = current with { LevellingUniquesLevel1 = value };
                note = $"levellingUniquesLevel1 = {OnOff(value)} (change areas to refresh existing item tooltips).";
                break;
            }
            case "uniques":
            {
                bool value = explicitValue ?? !(current.HeadhunterLevel1 && current.ChaseUniquesLevel1 && current.LevellingUniquesLevel1);
                next = current with { HeadhunterLevel1 = value, ChaseUniquesLevel1 = value, LevellingUniquesLevel1 = value };
                note = $"headhunter/chase/levelling uniques = {OnOff(value)} (change areas to refresh existing item tooltips).";
                break;
            }
            case "scionstart":
            case "scion":
            case "scionpassivestart":
            {
                bool value = explicitValue ?? !current.ScionPassiveStart;
                next = current with { ScionPassiveStart = value };
                note = $"scionPassiveStart = {OnOff(value)} (applies to new characters; restart client to update passive tree UI).";
                break;
            }
            case "supports":
            case "vendorsupports":
            case "allclassvendorsupports":
            {
                bool value = explicitValue ?? !current.AllClassVendorSupports;
                next = current with { AllClassVendorSupports = value };
                note = $"allClassVendorSupports = {OnOff(value)} (reopen the vendor shop to refresh stock).";
                break;
            }
            case "skills":
            case "skillgems":
            case "vendorskills":
            case "allclassvendorskills":
            {
                bool value = explicitValue ?? !current.AllClassVendorSkills;
                next = current with { AllClassVendorSkills = value };
                note = $"allClassVendorSkills = {OnOff(value)} (reopen the vendor shop to refresh stock).";
                break;
            }
            case "gems":
            {
                bool value = explicitValue ?? !(current.AllClassVendorSupports && current.AllClassVendorSkills);
                next = current with { AllClassVendorSupports = value, AllClassVendorSkills = value };
                note = $"allClassVendorSupports = {OnOff(value)}, allClassVendorSkills = {OnOff(value)} (reopen the vendor shop to refresh stock).";
                break;
            }
            case "respec":
            case "goldrespec":
            case "cheapgoldrespec":
            {
                bool value = explicitValue ?? !current.CheapGoldRespec;
                next = current with { CheapGoldRespec = value };
                note = $"cheapGoldRespec = {OnOff(value)} (applies on server now; restart client to update displayed respec cost).";
                break;
            }
            case "gamble":
            case "gambling":
            case "goldgamble":
            case "cheapgoldgamble":
            {
                bool value = explicitValue ?? !current.CheapGoldGamble;
                next = current with { CheapGoldGamble = value };
                note = $"cheapGoldGamble = {OnOff(value)} (reopen the gamble window to refresh prices).";
                break;
            }
            default:
                return conn.Commands!.Reply("Unknown option. Use: /shefsqol <level|headhunter|chase|levelling|uniques|scionstart|supports|skills|gems|respec|respecbase|respecperlevel|gamble|gamblebase|gambleperlevel> [value]");
        }

        mod.SaveSettings(next);
        return conn.Commands!.Reply($"shef's QoL: {note}");
    }

    static string OnOff(bool value) => value ? "on" : "off";

    static bool? ParseBool(string text) => text.ToLowerInvariant() switch
    {
        "on" or "true" or "1" or "yes" or "enable" => true,
        "off" or "false" or "0" or "no" or "disable" => false,
        _ => null,
    };
}
