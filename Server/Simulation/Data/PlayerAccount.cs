using SessionScape.Main.Items;
using SessionScape.Main.Skills;
namespace SessionScape.Server.Simulation
{
 public class PlayerAccount
 {
  public string Name; public byte[] PasswordHash; public byte[] PasswordSalt;
  public int X,Z; public float Y; public double RunEnergy;
  public InventoryData Inventory {get;set;}=new();
  public Dictionary<SkillType,SkillProgress> Skills {get;set;}=new();
  public PlayerAccount(){Inventory??=new();Skills??=new();foreach(SkillType s in Enum.GetValues(typeof(SkillType)))if(!Skills.ContainsKey(s))Skills[s]=new SkillProgress();}
 }
}