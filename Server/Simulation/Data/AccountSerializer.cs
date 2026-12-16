using SessionScape.Main.Items;
using SessionScape.Main.Skills;
namespace SessionScape.Server.Simulation
{
 public static class AccountSerializer
 {
  private const int FormatMagic=0x53435332;
  public static byte[] Serialize(PlayerAccount a)
  {
   using MemoryStream ms=new();using BinaryWriter w=new(ms);
   w.Write(FormatMagic);w.Write(a.Name??"");WriteByteArray(w,a.PasswordHash);WriteByteArray(w,a.PasswordSalt);
   w.Write(a.X);w.Write(a.Y);w.Write(a.Z);w.Write(a.RunEnergy);
   a.Inventory??=new InventoryData();a.Inventory.Normalize();
   for(int i=0;i<InventoryData.SlotCount;i++){var s=a.Inventory.Slots[i];w.Write(s!=null);if(s!=null){w.Write(s.ItemId);w.Write(s.Quantity);}}
   foreach(SkillType skill in Enum.GetValues(typeof(SkillType))){var p=a.Skills?.GetValueOrDefault(skill)??new SkillProgress();w.Write(p.Experience);}
   return ms.ToArray();
  }
  public static PlayerAccount Deserialize(byte[] data)
  {
   using MemoryStream ms=new(data);using BinaryReader r=new(ms);
   if(r.ReadInt32()!=FormatMagic)throw new InvalidDataException("Account save format is outdated; development saves are intentionally reset.");
   PlayerAccount a=new(){Name=r.ReadString(),PasswordHash=ReadByteArray(r),PasswordSalt=ReadByteArray(r),X=r.ReadInt32(),Y=r.ReadSingle(),Z=r.ReadInt32(),RunEnergy=r.ReadDouble()};
   a.Inventory=new InventoryData();
   for(int i=0;i<InventoryData.SlotCount;i++)if(r.ReadBoolean())a.Inventory.Slots[i]=new ItemStack{ItemId=r.ReadInt32(),Quantity=r.ReadInt32()};
   a.Skills=new();foreach(SkillType skill in Enum.GetValues(typeof(SkillType)))a.Skills[skill]=new SkillProgress{Experience=r.ReadDouble()};
   return a;
  }
  public static void WriteByteArray(BinaryWriter w,byte[] data){if(data==null){w.Write(-1);return;}w.Write(data.Length);w.Write(data);}
  public static byte[] ReadByteArray(BinaryReader r){int n=r.ReadInt32();return n<0?null:r.ReadBytes(n);}
 }
}