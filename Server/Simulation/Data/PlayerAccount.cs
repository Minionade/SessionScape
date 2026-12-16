using SessionScape.Main.Items;using SessionScape.Main.Skills;
namespace SessionScape.Server.Simulation {
 public class PlayerAccount {
 public string Name;public byte[] PasswordHash;public byte[] PasswordSalt;public int X,Z;public float Y;public double RunEnergy;
 public InventoryData Inventory{get;set;}=new();public Dictionary<SkillType,SkillProgress> Skills{get;set;}=new();
 public PlayerAccount(){Inventory.Add(1001,1);Inventory.Add(1101,1);Inventory.Add(1201,1);Inventory.Add(1202,1);Inventory.Add(1204,1);Inventory.Add(1203,1);foreach(SkillType s in Enum.GetValues(typeof(SkillType)))Skills[s]=new SkillProgress();}
 }} 