using System.Collections.Generic;
namespace SessionScape.Main.Items {
public static class ItemCatalog {
 private static readonly Dictionary<int,ItemDefinition> Items=Build();
 private static Dictionary<int,ItemDefinition> Build(){var d=new Dictionary<int,ItemDefinition>();
 void A(int id,string n,bool stack=false)=>d[id]=new ItemDefinition{ItemId=id,Name=n,Stackable=stack};
 string[] p={"Bronze pickaxe","Iron pickaxe","Steel pickaxe","Mithril pickaxe","Adamant pickaxe","Rune pickaxe"},a={"Bronze axe","Iron axe","Steel axe","Mithril axe","Adamant axe","Rune axe"};for(int i=0;i<6;i++){A(1001+i,p[i]);A(1101+i,a[i]);}
 A(1201,"Small fishing net");A(1202,"Fishing rod");A(1203,"Harpoon");A(1204,"Lobster pot");A(2311,"Raw tuna",true);A(2308,"Raw mackerel",true);
 string[] o={"Copper ore","Tin ore","Iron ore","Coal","Mithril ore","Adamantite ore","Runite ore"},l={"Logs","Oak logs","Willow logs","Maple logs","Yew logs","Magic logs"},f={"Raw shrimps","Raw anchovies","Raw trout","Raw salmon","Raw lobster","Raw swordfish","Raw shark"};
 for(int i=0;i<o.Length;i++)A(2101+i,o[i],true);for(int i=0;i<l.Length;i++)A(2201+i,l[i],true);for(int i=0;i<f.Length;i++)A(2301+i,f[i],true);return d;}
 public static bool TryGet(int id,out ItemDefinition item)=>Items.TryGetValue(id,out item);
 public static IReadOnlyCollection<ItemDefinition> All=>Items.Values;
}}