using SessionScape.Main.Protocol;
using SessionScape.Main.Protocol.Messages;
using System.Collections.Concurrent;
public sealed class InventorySnapshotHandler : ClientMessageHandler<InventorySnapshot> {
 private readonly ConcurrentQueue<InventorySnapshot> q; public InventorySnapshotHandler(ConcurrentQueue<InventorySnapshot> q){this.q=q;}
 public override MessageType Type=>MessageType.InventorySnapshot; protected override void HandleTyped(InventorySnapshot d)=>q.Enqueue(d);
}
public sealed class SkillSnapshotHandler : ClientMessageHandler<SkillSnapshot> {
 private readonly ConcurrentQueue<SkillSnapshot> q; public SkillSnapshotHandler(ConcurrentQueue<SkillSnapshot> q){this.q=q;}
 public override MessageType Type=>MessageType.SkillSnapshot; protected override void HandleTyped(SkillSnapshot d)=>q.Enqueue(d);
}
public sealed class GatheringUpdateHandler : ClientMessageHandler<GatheringUpdate> {
 private readonly ConcurrentQueue<string> q; public GatheringUpdateHandler(ConcurrentQueue<string> q){this.q=q;}
 public override MessageType Type=>MessageType.GatheringUpdate; protected override void HandleTyped(GatheringUpdate d)=>q.Enqueue(d.Message);
}