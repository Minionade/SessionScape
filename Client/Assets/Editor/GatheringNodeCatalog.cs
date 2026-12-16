using System.Collections.Generic;

namespace SessionScape.Client.Assets.Editor
{
    public enum GatheringSkillCategory
    {
        Mining,
        Woodcutting,
        Fishing
    }

    public sealed class GatheringNodeEntry
    {
        public int AssetId { get; }
        public string AssetLabel { get; }
        public GatheringSkillCategory Skill { get; }

        public GatheringNodeEntry(int assetId, string assetLabel, GatheringSkillCategory skill)
        {
            AssetId = assetId;
            AssetLabel = assetLabel;
            Skill = skill;
        }
    }

    /// <summary>
    /// Editor-side catalog of the resource labels understood by the server.
    /// Keep these labels in sync with Server/Simulation/Gathering/GatheringDefinitions.cs.
    /// Asset IDs are map-asset identifiers, not item IDs.
    /// </summary>
    public static class GatheringNodeCatalog
    {
        public static readonly IReadOnlyList<GatheringNodeEntry> Entries =
            new List<GatheringNodeEntry>
            {
                new GatheringNodeEntry(1001, "copper_rock", GatheringSkillCategory.Mining),
                new GatheringNodeEntry(1002, "tin_rock", GatheringSkillCategory.Mining),
                new GatheringNodeEntry(1003, "iron_rock", GatheringSkillCategory.Mining),
                new GatheringNodeEntry(1004, "coal_rock", GatheringSkillCategory.Mining),
                new GatheringNodeEntry(1005, "mithril_rock", GatheringSkillCategory.Mining),
                new GatheringNodeEntry(1006, "adamantite_rock", GatheringSkillCategory.Mining),
                new GatheringNodeEntry(1007, "runite_rock", GatheringSkillCategory.Mining),

                new GatheringNodeEntry(1101, "tree", GatheringSkillCategory.Woodcutting),
                new GatheringNodeEntry(1102, "oak_tree", GatheringSkillCategory.Woodcutting),
                new GatheringNodeEntry(1103, "willow_tree", GatheringSkillCategory.Woodcutting),
                new GatheringNodeEntry(1104, "maple_tree", GatheringSkillCategory.Woodcutting),
                new GatheringNodeEntry(1105, "yew_tree", GatheringSkillCategory.Woodcutting),
                new GatheringNodeEntry(1106, "magic_tree", GatheringSkillCategory.Woodcutting),

                new GatheringNodeEntry(1201, "fishing_spot_net", GatheringSkillCategory.Fishing),
                new GatheringNodeEntry(1202, "fishing_spot_bait", GatheringSkillCategory.Fishing),
                new GatheringNodeEntry(1203, "fishing_spot_lure", GatheringSkillCategory.Fishing),
                new GatheringNodeEntry(1204, "fishing_spot_harpoon", GatheringSkillCategory.Fishing),
                new GatheringNodeEntry(1205, "fishing_spot_harpoon_swordfish", GatheringSkillCategory.Fishing),
                new GatheringNodeEntry(1206, "fishing_spot_cage", GatheringSkillCategory.Fishing),
                new GatheringNodeEntry(1207, "fishing_spot_big_net", GatheringSkillCategory.Fishing),
                new GatheringNodeEntry(1208, "fishing_spot_shark", GatheringSkillCategory.Fishing)
            };
    }
}