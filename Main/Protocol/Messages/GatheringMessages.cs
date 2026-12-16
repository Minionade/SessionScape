using System.Collections.Generic;
using SessionScape.Main.Items;
using SessionScape.Main.Skills;

namespace SessionScape.Main.Protocol.Messages
{
    public class InventorySnapshot
    {
        public List<ItemStack?> Slots { get; set; } = new();
    }

    public class SkillSnapshot
    {
        public Dictionary<SkillType, SkillProgress> Skills { get; set; } = new();
    }

    public class GatheringUpdate
    {
        public string Message { get; set; } = "";
        public bool IsGathering { get; set; }
    }

    public class ResourceNodeStateUpdate
    {
        public int InstanceId { get; set; }
        public bool IsDepleted { get; set; }
    }
}
