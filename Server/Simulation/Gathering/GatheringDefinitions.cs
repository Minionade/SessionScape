using System.Collections.Generic;
using SessionScape.Main.Skills;
namespace SessionScape.Server.Simulation.Gathering {
public sealed class GatheringDefinition { public string AssetLabel{get;init;}=""; public SkillType Skill{get;init;} public int RequiredLevel{get;init;} public int ToolItemId{get;init;} public int ProductItemId{get;init;} public double Experience{get;init;} public int RespawnTicks{get;init;}=30; public int AttemptIntervalTicks{get;init;}=1; public double BaseSuccessChance{get;init;}=.25; }
public static class GatheringDefinitions {
 public const int BronzePickaxe=1001,IronPickaxe=1002,SteelPickaxe=1003,MithrilPickaxe=1004,AdamantPickaxe=1005,RunePickaxe=1006;
 public const int BronzeAxe=1101,IronAxe=1102,SteelAxe=1103,MithrilAxe=1104,AdamantAxe=1105,RuneAxe=1106;
 public const int SmallNet=1201,FishingRod=1202,Harpoon=1203, LobsterPot=1204;
 public static readonly IReadOnlyList<GatheringDefinition> All=new[]{
 M("copper_rock",1,BronzePickaxe,2101,17.5,25),M("tin_rock",1,BronzePickaxe,2102,17.5,25),M("iron_rock",15,BronzePickaxe,2103,35,35),M("coal_rock",30,IronPickaxe,2104,50,45),M("mithril_rock",55,MithrilPickaxe,2105,80,75),M("adamantite_rock",70,AdamantPickaxe,2106,95,90),M("runite_rock",85,RunePickaxe,2107,125,120),
 W("tree",1,BronzeAxe,2201,25,20),W("oak_tree",15,BronzeAxe,2202,37.5,30),W("willow_tree",30,SteelAxe,2203,67.5,45),W("maple_tree",45,MithrilAxe,2204,100,60),W("yew_tree",60,AdamantAxe,2205,175,90),W("magic_tree",75,RuneAxe,2206,250,120),
 F("fishing_spot_net",1,SmallNet,2301,10,20),F("fishing_spot_bait",20,FishingRod,2303,50,35),F("fishing_spot_lure",30,FishingRod,2304,70,40),F("fishing_spot_harpoon",35,Harpoon,2311,80,50),F("fishing_spot_harpoon_swordfish",50,Harpoon,2306,100,60),F("fishing_spot_cage",40,LobsterPot,2305,90,55),F("fishing_spot_big_net",16,SmallNet,2308,20,45),F("fishing_spot_shark",76,Harpoon,2307,110,90)};
 static GatheringDefinition M(string a,int l,int t,int p,double xp,int r)=>new(){AssetLabel=a,Skill=SkillType.Mining,RequiredLevel=l,ToolItemId=t,ProductItemId=p,Experience=xp,RespawnTicks=r,BaseSuccessChance=.18};
 static GatheringDefinition W(string a,int l,int t,int p,double xp,int r)=>new(){AssetLabel=a,Skill=SkillType.Woodcutting,RequiredLevel=l,ToolItemId=t,ProductItemId=p,Experience=xp,RespawnTicks=r,BaseSuccessChance=.22};
 static GatheringDefinition F(string a,int l,int t,int p,double xp,int r)=>new(){AssetLabel=a,Skill=SkillType.Fishing,RequiredLevel=l,ToolItemId=t,ProductItemId=p,Experience=xp,RespawnTicks=r,BaseSuccessChance=.25};
}}
