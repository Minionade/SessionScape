using System.Linq;
using System.Collections.Generic;
namespace SessionScape.Main.Items {
public class InventoryData {
 public const int SlotCount=28;
 public List<ItemStack?> Slots {get;set;}=Enumerable.Repeat<ItemStack?>(null,SlotCount).ToList();
 public void Normalize(){Slots??=new();while(Slots.Count<SlotCount)Slots.Add(null);if(Slots.Count>SlotCount)Slots=Slots.Take(SlotCount).ToList();for(int i=0;i<Slots.Count;i++)if(Slots[i]!=null&&(Slots[i]!.ItemId<=0||Slots[i]!.Quantity<=0))Slots[i]=null;}
 public int Count(int id)=>Slots.Where(s=>s?.ItemId==id).Sum(s=>s!.Quantity);
 public bool Add(int id,int amount,bool stackable=false){if(id<=0||amount<=0)return false;Normalize();if(stackable){var s=Slots.FirstOrDefault(x=>x?.ItemId==id);if(s!=null){s.Quantity+=amount;return true;}}int slots=stackable?1:amount;if(Slots.Count(x=>x==null)<slots)return false;while(amount>0){int i=Slots.FindIndex(x=>x==null);int n=stackable?amount:1;Slots[i]=new ItemStack{ItemId=id,Quantity=n};amount-=n;}return true;}
 public bool Remove(int id,int amount=1){if(amount<=0||Count(id)<amount)return false;for(int i=0;i<Slots.Count&&amount>0;i++){var s=Slots[i];if(s?.ItemId!=id)continue;int n=System.Math.Min(amount,s.Quantity);s.Quantity-=n;amount-=n;if(s.Quantity==0)Slots[i]=null;}return true;}
}}
