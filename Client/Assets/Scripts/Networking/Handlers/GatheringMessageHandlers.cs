using SessionScape.Main.Protocol;
using SessionScape.Main.Protocol.Messages;
using System.Collections.Concurrent;

public sealed class InventorySnapshotHandler : ClientMessageHandler<InventorySnapshot>
{
    private readonly ConcurrentQueue<InventorySnapshot> queue;
    public InventorySnapshotHandler(ConcurrentQueue<InventorySnapshot> queue) { this.queue = queue; }
    public override MessageType Type => MessageType.InventorySnapshot;
    protected override void HandleTyped(InventorySnapshot data) => queue.Enqueue(data);
}

public sealed class SkillSnapshotHandler : ClientMessageHandler<SkillSnapshot>
{
    private readonly ConcurrentQueue<SkillSnapshot> queue;
    public SkillSnapshotHandler(ConcurrentQueue<SkillSnapshot> queue) { this.queue = queue; }
    public override MessageType Type => MessageType.SkillSnapshot;
    protected override void HandleTyped(SkillSnapshot data) => queue.Enqueue(data);
}

public sealed class GatheringUpdateHandler : ClientMessageHandler<GatheringUpdate>
{
    private readonly ConcurrentQueue<string> queue;
    public GatheringUpdateHandler(ConcurrentQueue<string> queue) { this.queue = queue; }
    public override MessageType Type => MessageType.GatheringUpdate;
    protected override void HandleTyped(GatheringUpdate data) => queue.Enqueue(data.Message);
}

public sealed class ResourceNodeStateUpdateHandler : ClientMessageHandler<ResourceNodeStateUpdate>
{
    private readonly ConcurrentQueue<ResourceNodeStateUpdate> queue;
    public ResourceNodeStateUpdateHandler(ConcurrentQueue<ResourceNodeStateUpdate> queue) { this.queue = queue; }
    public override MessageType Type => MessageType.ResourceNodeStateUpdate;
    protected override void HandleTyped(ResourceNodeStateUpdate data) => queue.Enqueue(data);
}
