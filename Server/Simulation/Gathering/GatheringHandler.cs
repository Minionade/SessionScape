using SessionScape.Main.Items;
using SessionScape.Main.Protocol;
using SessionScape.Main.Protocol.Messages;
using SessionScape.Main.Skills;
using SessionScape.Server.Simulation.Handlers.Interaction;
using SessionScape.Server.Simulation.World;
namespace SessionScape.Server.Simulation.Gathering {
 public sealed class GatheringHandler:IInteractionHandler {
  private sealed class Session { public PlayerState Player=null!;public GatheringDefinition Definition=null!;public int InstanceId;public long NextAttempt; }
  private readonly WorldMap _map;private readonly WorldState _world;private readonly InteractionVerb _verb;
  private readonly Dictionary<string,Session> _sessions=new();private readonly Dictionary<int,long> _depletedUntil=new();private readonly Random _random=new();
  public GatheringHandler(WorldMap map,WorldState world,InteractionVerb verb){_map=map;_world=world;_verb=verb;}
  public InteractionTargetType TargetType=>InteractionTargetType.WorldObject;
  public InteractionVerb Verb=>_verb;
  public void Handle(InteractionRequest data,PendingAction action,long tick){
   if(!int.TryParse(data.EntityId,out int id)){Reply(action,tick,false,"Invalid resource target.");return;}
   var asset=FindAsset(id);if(asset==null){Reply(action,tick,false,"Resource not found.");return;}
   var def=GatheringDefinitions.All.FirstOrDefault(x=>string.Equals(x.AssetLabel,asset.Value.AssetLabel,StringComparison.OrdinalIgnoreCase));
   if(def==null||(_verb==InteractionVerb.Mine&&def.Skill!=SkillType.Mining)||(_verb==InteractionVerb.Chop&&def.Skill!=SkillType.Woodcutting)||(_verb==InteractionVerb.Fish&&def.Skill!=SkillType.Fishing)){Reply(action,tick,false,"That resource cannot be gathered this way.");return;}
   var account=action.Player.Account;account.Inventory.Normalize();
   if(account.Inventory.Count(def.ToolItemId)<1){Reply(action,tick,false,"You need the appropriate tool in your inventory.");return;}
   var skill=account.Skills.GetValueOrDefault(def.Skill)??new SkillProgress();
   if(skill.Level<def.RequiredLevel){Reply(action,tick,false,$"You need level {def.RequiredLevel} {def.Skill} to do that.");return;}
   if(_depletedUntil.TryGetValue(id,out long until)&&tick<until){Reply(action,tick,false,"This resource has been depleted.");return;}
   _sessions[action.Player.Id.ToString()]=new Session{Player=action.Player,Definition=def,InstanceId=id,NextAttempt=tick+3};
   Reply(action,tick,true,"");Notify(action.Player,"You begin gathering.");
  }
  public void Tick(long tick){
   foreach(var id in _depletedUntil.Where(x=>x.Value<=tick).Select(x=>x.Key).ToArray())_depletedUntil.Remove(id);
   foreach(var pair in _sessions.ToArray()){
    var s=pair.Value;var asset=FindAsset(s.InstanceId);
    if(asset==null||Math.Abs(s.Player.X-asset.Value.X)>1.5||Math.Abs(s.Player.Z-asset.Value.Z)>1.5){_sessions.Remove(pair.Key);continue;}
    if(tick<s.NextAttempt)continue;s.NextAttempt=tick+3;
    var account=s.Player.Account;var progress=account.Skills.GetValueOrDefault(s.Definition.Skill)??new SkillProgress();
    double chance=Math.Min(.95,s.Definition.BaseSuccessChance+(progress.Level-s.Definition.RequiredLevel)*.006);
    if(_random.NextDouble()>chance)continue;
    if(!account.Inventory.Add(s.Definition.ProductItemId,1,true)){Notify(s.Player,"Your inventory is full.");_sessions.Remove(pair.Key);continue;}
    progress.Experience+=s.Definition.Experience;account.Skills[s.Definition.Skill]=progress;
    Send(s.Player,MessageType.InventorySnapshot,new InventorySnapshot{Slots=account.Inventory.Slots});
    Send(s.Player,MessageType.SkillSnapshot,new SkillSnapshot{Skills=account.Skills});
    ItemCatalog.TryGet(s.Definition.ProductItemId,out var item);Notify(s.Player,$"You get some {item?.Name.ToLowerInvariant()??"resources"}.");
    if(s.Definition.Skill!=SkillType.Fishing&&_random.NextDouble()<.12){_depletedUntil[s.InstanceId]=tick+s.Definition.RespawnTicks;_sessions.Remove(pair.Key);Notify(s.Player,"The resource is depleted.");}
   }
  }
  private AssetInstanceData? FindAsset(int id){foreach(var c in _map.GetAllChunks())if(c.TryGetAsset(id,out var a))return a;return null;}
  private void Notify(PlayerState p,string msg)=>Send(p,MessageType.GatheringUpdate,new GatheringUpdate{Message=msg,IsGathering=true});
  private void Send<T>(PlayerState p,MessageType type,T data){if(_world.Players.TryGetValue(p.Id,out var connected))MessageFramer.WriteMessage(connected.Stream,MessageEnvelope.Create(type,0,0,data));}
  private static void Reply(PendingAction a,long tick,bool accepted,string reason)=>MessageFramer.WriteMessage(a.ResponseStream,MessageEnvelope.Create(MessageType.InteractionResponse,a.Envelope.Sequence,tick,new InteractionResponse{Accepted=accepted,RejectReason=reason}));
 }
}