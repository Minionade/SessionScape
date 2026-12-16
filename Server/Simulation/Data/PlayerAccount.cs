using SessionScape.Main.Items;
using SessionScape.Main.Skills;
using System.Collections.Generic;

namespace SessionScape.Server.Simulation
{
    public class PlayerAccount
    {
        public string Name;
        public byte[] PasswordHash;
        public byte[] PasswordSalt;
        public int X, Z;
        public float Y;
        public double RunEnergy;
        public InventoryData Inventory { get; set; } = new();
        public Dictionary<SkillType, SkillProgress> Skills { get; set; } = new()
        {
            [SkillType.Mining] = new(),
            [SkillType.Woodcutting] = new(),
            [SkillType.Fishing] = new()
        };

        public void NormalizeProgress()
        {
            Inventory ??= new InventoryData();
            Inventory.Normalize();
            Skills ??= new Dictionary<SkillType, SkillProgress>();
            foreach (SkillType skill in System.Enum.GetValues(typeof(SkillType)))
                if (!Skills.ContainsKey(skill) || Skills[skill] == null) Skills[skill] = new SkillProgress();
        }
    }
}