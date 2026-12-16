using SessionScape.Main.Items;
using SessionScape.Main.Skills;
using System.Collections.Generic;

namespace SessionScape.Main.Protocol.Messages
{
    public class InventorySnapshot { public List<ItemStack?> Slots { get; set; } = new(); }
    public class SkillSnapshot { public Dictionary<SkillType, SkillProgress> Skills { get; set; } = new(); }
    public class GatheringRequest { public int TargetX { get; set; } public int TargetZ { get; set; } public SkillType Skill { get; set; } }
    public class GatheringUpdate { public string Message { get; set; } = ""; public bool IsGathering { get; set; } }
}