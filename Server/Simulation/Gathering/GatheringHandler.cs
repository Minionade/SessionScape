using SessionScape.Main.Items;
using SessionScape.Main.Protocol;
using SessionScape.Main.Protocol.Messages;
using SessionScape.Main.Skills;
using SessionScape.Main.World;
using SessionScape.Server.Simulation.Handlers.Interaction;
using SessionScape.Server.Simulation.World;
namespace SessionScape.Server.Simulation.Gathering {
 public sealed class GatheringHandler:IInteractionHandler {
  private sealed class Session { public PlayerState Player=null!;public GatheringDefinition Definition=null!;public int InstanceId;public long NextAttempt; }
  private readonly WorldMap _map;private readonly WorldState _world;private readonly PathRequestQueue _paths;private readonly InteractionVerb _verb;private readonly Action<PlayerState>? _stopOtherSessions;
  private readonly Dictionary<string,Session> _sessions=new();private readonly Dictionary<int,long> _depletedUntil=new();private readonly Random _random=new();
  public GatheringHandler(WorldMap map,WorldState world,PathRequestQueue paths,InteractionVerb verb,Action<PlayerState>? stopOtherSessions=null){_map=map;_world=world;_paths=paths;_verb=verb;_stopOtherSessions=stopOtherSessions;}
  public InteractionTargetType TargetType=>InteractionTargetType.WorldObject;public InteractionVerb Verb=>_verb;
  public void Handle(InteractionRequest data,PendingAction action,long tick){
   if(!int.TryParse(data.EntityId,out int id)){Reply(action,tick,false,"Invalid resource target.");return;}
   var target=FindAsset(id);if(target==null){Reply(action,tick,false,"Resource not found.");return;}
   var def=GatheringDefinitions.All.FirstOrDefault(x=>string.Equals(x.AssetLabel,target.Value.Asset.AssetLabel,StringComparison.OrdinalIgnoreCase));
   if(def==null||(_verb==InteractionVerb.Mine&&def.Skill!=SkillType.Mining)||(_verb==InteractionVerb.Chop&&def.Skill!=SkillType.Woodcutting)||(_verb==InteractionVerb.Fish&&def.Skill!=SkillType.Fishing)){Reply(action,tick,false,"That resource cannot be gathered this way.");return;}
   var account=action.Player.Account;account.Inventory.Normalize();
   if(!HasTool(account.Inventory,def)){Reply(action,tick,false,"You need the appropriate tool in your inventory.");return;}
   var progress=account.Skills.GetValueOrDefault(def.Skill)??new SkillProgress();
   if(progress.Level<def.RequiredLevel){Reply(action,tick,false,$"You need level {def.RequiredLevel} {def.Skill} to do that.");return;}
   if(_depletedUntil.TryGetValue(id,out long until)&&tick<until){Reply(action,tick,false,"This resource has been depleted.");return;}
   _stopOtherSessions?.Invoke(action.Player);
   _sessions.Remove(action.Player.Id.ToString());
   int tx=target.Value.WorldX,tz=target.Value.WorldZ;
   var destination=(tx,tz);
   if(Math.Abs(action.Player.X-tx)>1.5||Math.Abs(action.Player.Z-tz)>1.5){
    var candidates=new List<(int x,int z)>();
    for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++)if((dx!=0||dz!=0)&&_map.TryGetTile(tx+dx,tz+dz,out var tile)&&tile.Walkable)candidates.Add((tx+dx,tz+dz));
    if(candidates.Count==0){Reply(action,tick,false,"There is nowhere to stand beside that resource.");return;}
    destination=candidates.OrderBy(v=>Math.Abs(v.x-action.Player.X)+Math.Abs(v.z-action.Player.Z)).First();
    _paths.RequestPath((action.Player.X,action.Player.Z),destination,(path,success)=>{
     if(!success){Reply(action,tick,false,"Unable to reach that resource.");return;}
     action.Player.Movement.SetPath(path,success);
     _sessions[action.Player.Id.ToString()]=new Session{Player=action.Player,Definition=def,InstanceId=id,NextAttempt=tick+def.AttemptIntervalTicks};
     Reply(action,tick,true,"");Notify(action.Player,"You begin gathering.");
    });
    return;
   }
   _sessions[action.Player.Id.ToString()]=new Session{Player=action.Player,Definition=def,InstanceId=id,NextAttempt=tick+def.AttemptIntervalTicks};
   Reply(action,tick,true,"");Notify(action.Player,"You begin gathering.");
  }
  public void Stop(PlayerState p)=>_sessions.Remove(p.Id.ToString());
  public void Tick(long tick){
   foreach(var id in _depletedUntil.Where(x=>x.Value<=tick).Select(x=>x.Key).ToArray())
   {
    _depletedUntil.Remove(id);
    BroadcastResourceState(id,false);
   }
   foreach(var pair in _sessions.ToArray()){
    var s=pair.Value;var target=FindAsset(s.InstanceId);
    if(target==null||Math.Abs(s.Player.X-target.Value.WorldX)>1.5||Math.Abs(s.Player.Z-target.Value.WorldZ)>1.5)continue;
    if(tick<s.NextAttempt)continue;s.NextAttempt=tick+s.Definition.AttemptIntervalTicks;
    var account=s.Player.Account;var progress=account.Skills.GetValueOrDefault(s.Definition.Skill)??new SkillProgress();
    double chance=Math.Min(.95,s.Definition.BaseSuccessChance+(progress.Level-s.Definition.RequiredLevel)*.006);
    if(_random.NextDouble()>chance)continue;
    if(!account.Inventory.Add(s.Definition.ProductItemId,1,true)){Notify(s.Player,"Your inventory is full.");_sessions.Remove(pair.Key);continue;}
    progress.Experience+=s.Definition.Experience;account.Skills[s.Definition.Skill]=progress;
    Send(s.Player,MessageType.InventorySnapshot,new InventorySnapshot{Slots=account.Inventory.Slots});
    Send(s.Player,MessageType.SkillSnapshot,new SkillSnapshot{Skills=account.Skills});
    ItemCatalog.TryGet(s.Definition.ProductItemId,out var item);Notify(s.Player,$"You get some {item?.Name.ToLowerInvariant()??"resources"}.");
    if(s.Definition.Skill!=SkillType.Fishing&&_random.NextDouble()<.12){_depletedUntil[s.InstanceId]=tick+s.Definition.RespawnTicks;_sessions.Remove(pair.Key);BroadcastResourceState(s.InstanceId,true);Notify(s.Player,"The resource is depleted.");}
   }
  }
  private static bool HasTool(InventoryData inventory,GatheringDefinition def){
   if(def.Skill==SkillType.Mining)return Enumerable.Range(1001,6).Any(id=>inventory.Count(id)>0);
   if(def.Skill==SkillType.Woodcutting)return Enumerable.Range(1101,6).Any(id=>inventory.Count(id)>0);
   return inventory.Count(def.ToolItemId)>0;
  }
  private (AssetInstanceData Asset,int WorldX,int WorldZ)? FindAsset(int id){
   foreach(var c in _map.GetAllChunks())if(c.TryGetAsset(id,out var a))return(a,c.LocalX*WorldConstants.ChunkSize+(int)MathF.Floor(a.X),c.LocalZ*WorldConstants.ChunkSize+(int)MathF.Floor(a.Z));
   return null;
  }
  public void SendCurrentStates(PlayerState player)
  {
   foreach(var id in _depletedUntil.Keys)
    Send(player,MessageType.ResourceNodeStateUpdate,new ResourceNodeStateUpdate{InstanceId=id,IsDepleted=true});
  }
  private void BroadcastResourceState(int instanceId,bool depleted)
  {
   var update=new ResourceNodeStateUpdate{InstanceId=instanceId,IsDepleted=depleted};
   foreach(var connected in _world.Players.Values)
    MessageFramer.WriteMessage(connected.Stream,MessageEnvelope.Create(MessageType.ResourceNodeStateUpdate,0,0,update));
  }
  private void Notify(PlayerState p,string msg)=>Send(p,MessageType.GatheringUpdate,new GatheringUpdate{Message=msg,IsGathering=true});
  private void Send<T>(PlayerState p,MessageType type,T data){if(_world.Players.TryGetValue(p.Id,out var connected))MessageFramer.WriteMessage(connected.Stream,MessageEnvelope.Create(type,0,0,data));}
  private static void Reply(PendingAction a,long tick,bool accepted,string reason)=>MessageFramer.WriteMessage(a.ResponseStream,MessageEnvelope.Create(MessageType.InteractionResponse,a.Envelope.Sequence,tick,new InteractionResponse{Accepted=accepted,RejectReason=reason}));
 }
}