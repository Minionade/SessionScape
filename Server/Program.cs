using Server.Simulation;
using Server.Simulation.World;
using SessionScape.Main.Protocol;
using SessionScape.Main.Protocol.Messages;
using SessionScape.Server.Simulation;
using SessionScape.Server.Simulation.Handlers;
using SessionScape.Server.Simulation.Handlers.Interaction;
using SessionScape.Server.Simulation.Handlers.Interactions;
using SessionScape.Server.Simulation.Gathering;
using SessionScape.Server.Simulation.World;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

// Usage: Server [mapDirectory] [accountsDirectory]
var root = FindRepositoryRoot();
var mapDirectory = args.Length > 0 ? args[0] : Path.Combine(root, "Client", "Assets", "Maps", "DefaultMap");
var accountsDirectory = args.Length > 1 ? args[1] : Path.Combine(root, "Server", "Data", "Accounts");

var playerAccountRepository = new PlayerAccountRepository(accountsDirectory);
var onlineNames = new ConcurrentDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

var world = new WorldState();
var worldMap = new WorldMap();
var mapLoader = new MapLoader(mapDirectory);
mapLoader.LoadMap(worldMap);
var chunkStreamer = new ChunkStreamer(worldMap);

var pathRequestQueue = new PathRequestQueue(worldMap);
var movementSystem = new MovementSystem(world);

var mobSpawner = new MobSpawner(world);

var random = new Random();
for (int i = 0; i < 101; i++)
{
    int x = random.Next(-32, 33);
    int z = random.Next(-32, 33);
    mobSpawner.RegisterSpawnPoint(EntityType.Npc, x, z);
}

mobSpawner.SpawnAll();

foreach (Entity mob in world.Entities.Values)
{
    if (worldMap.TryGetTile(mob.X, mob.Z, out Tile mobTile))
        mob.Y = mobTile.WorldY;
}

var mobAiSystem = new MobAiSystem(world, pathRequestQueue);

var resolver = new InteractionResolver();
resolver.Register(new WalkHereHandler(world, chunkStreamer, pathRequestQueue));
GatheringHandler? miningHandler = null, woodcuttingHandler = null, fishingHandler = null;
Action<PlayerState> stopGathering = player =>
{
    miningHandler?.Stop(player);
    woodcuttingHandler?.Stop(player);
    fishingHandler?.Stop(player);
};
miningHandler = new GatheringHandler(worldMap, world, pathRequestQueue, InteractionVerb.Mine, stopGathering);
woodcuttingHandler = new GatheringHandler(worldMap, world, pathRequestQueue, InteractionVerb.Chop, stopGathering);
fishingHandler = new GatheringHandler(worldMap, world, pathRequestQueue, InteractionVerb.Fish, stopGathering);
resolver.Register(miningHandler);
resolver.Register(woodcuttingHandler);
resolver.Register(fishingHandler);

var registry = new MessageHandlerRegistry();
registry.Register(new InteractionHandler(resolver));
registry.Register(new EchoHandler());
registry.Register(new SprintHandler(world));
registry.Register(new ChatHandler(world));

var tickLoop = new TickLoop(registry);
TickLoop.OnTick += miningHandler.Tick;
TickLoop.OnTick += woodcuttingHandler.Tick;
TickLoop.OnTick += fishingHandler.Tick;
tickLoop.Start();

var listener = new TcpListener(IPAddress.Any, 7777);
listener.Start();
Console.WriteLine("Server listening on port 7777...");

while (true)
{
    TcpClient client = listener.AcceptTcpClient();
    Console.WriteLine("Client connected: " + client.Client.RemoteEndPoint);
    _ = Task.Run(() => HandleClient(client));
}

void HandleClient(TcpClient client)
{
    PlayerState player = null;
    bool joined = false;

    try
    {
        using NetworkStream stream = client.GetStream();

        stream.WriteTimeout = 5000;
        stream.ReadTimeout = 15000; // login and map sync must not hang forever

        player = PerformLoginHandshake(stream);
        if (player == null)
            return;

        var connectedPlayer = new ConnectedPlayer(player, stream);

        if (!chunkStreamer.PerformLoginSync(connectedPlayer))
            return;

        stream.ReadTimeout = Timeout.Infinite;

        if (!worldMap.TryGetTile(player.X, player.Z, out Tile playerTile))
        {
            if (!worldMap.TryGetTile(0, 0, out playerTile))
                throw new InvalidDataException("Map has no tile at (0, 0) to spawn on.");

            player.X = playerTile.WorldX;
            player.Z = playerTile.WorldZ;
        }

        player.Y = playerTile.WorldY;

        var existingSnapshots = world.Entities.Values
            .Select(EntitySnapshotHelper.AsSnapshot)
            .ToList();

        MessageFramer.WriteMessage(stream, MessageEnvelope.Create(MessageType.EntitySnapshotList, 0, 0,
            new EntitySnapshotList { Entities = existingSnapshots }));

        world.AddPlayer(connectedPlayer);
        joined = true;
        miningHandler.SendCurrentStates(player);
        woodcuttingHandler.SendCurrentStates(player);
        fishingHandler.SendCurrentStates(player);
        TickLoop.OnTick += player.Movement.RestoreRunEnergy;

        world.BroadcastToAll(MessageEnvelope.Create(MessageType.EntityUpdate, 0, 0,
            new EntityUpdate { Entity = EntitySnapshotHelper.AsSnapshot(player) }));

        MessageFramer.WriteMessage(stream, MessageEnvelope.Create(MessageType.InventorySnapshot, 0, 0,
            new InventorySnapshot { Slots = player.Account.Inventory.Slots }));
        MessageFramer.WriteMessage(stream, MessageEnvelope.Create(MessageType.SkillSnapshot, 0, 0,
            new SkillSnapshot { Skills = player.Account.Skills }));

        // The client only hears about energy when it changes, so send the starting value.
        MessageFramer.WriteMessage(stream, MessageEnvelope.Create(MessageType.RunEnergyUpdate, 0, 0,
            new RunEnergyUpdate { RunEnergy = player.Movement.RunEnergy }));

        while (true)
        {
            MessageEnvelope envelope = MessageFramer.ReadMessage(stream);
            if (envelope == null)
                break;

            tickLoop.Enqueue(new PendingAction(envelope, stream, player));
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("Client error: " + ex.Message);
    }
    finally
    {
        if (joined)
            RemoveFromWorld(player);

        if (player != null)
            onlineNames.TryRemove(player.Name, out _);

        client.Close();
        Console.WriteLine("Client disconnected.");
    }
}

void RemoveFromWorld(PlayerState player)
{
    miningHandler.Stop(player);
    woodcuttingHandler.Stop(player);
    fishingHandler.Stop(player);
    TickLoop.OnTick -= player.Movement.RestoreRunEnergy;

    player.Account.X = player.X;
    player.Account.Y = player.Y;
    player.Account.Z = player.Z;
    player.Account.RunEnergy = player.Movement.RunEnergy;

    try
    {
        playerAccountRepository.Save(player.Account);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Failed to save {player.Name}: {ex.Message}");
    }

    world.RemovePlayer(player.Id);

    world.BroadcastToAll(MessageEnvelope.Create(MessageType.EntityRemoved, 0, 0,
        new EntityRemoved { EntityId = player.Id.ToString() }));
}

static string FindRepositoryRoot()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
    {
        if (Directory.Exists(Path.Combine(dir.FullName, "Client", "Assets")))
            return dir.FullName;
    }

    return Directory.GetCurrentDirectory();
}

PlayerState PerformLoginHandshake(NetworkStream stream)
{
    MessageEnvelope envelope = MessageFramer.ReadMessage(stream);
    if (envelope == null || envelope.Type != MessageType.LoginRequest)
    {
        Console.WriteLine("Client did not send Login Request, dropping connection.");
        return null;
    }

    var request = envelope.GetData<LoginRequest>();

    PlayerState Reject(string reason)
    {
        Console.WriteLine($"Login rejected: {reason}");
        MessageFramer.WriteMessage(stream, MessageEnvelope.Create(MessageType.LoginResponse, envelope.Sequence, 0,
            new LoginResponse { Accepted = false, RejectReason = reason }));
        return null;
    }

    if (!SaveDataValidator.TryValidate(request, out string rejectReason))
        return Reject(rejectReason);

    // One session per account, otherwise the last one to disconnect overwrites the other's save.
    if (!onlineNames.TryAdd(request.PlayerName, true))
        return Reject("That account is already logged in.");

    bool accepted = false;
    try
    {
        PlayerAccount account;

        if (!playerAccountRepository.Exists(request.PlayerName))
            account = playerAccountRepository.CreateAccount(request.PlayerName, request.Password);
        else if (!playerAccountRepository.TryLoad(request.PlayerName, out account))
            return Reject("Account file could not be read.");

        if (!playerAccountRepository.VerifyPassword(account, request.Password))
            return Reject("Password or username is invalid.");

        var player = new PlayerState
        {
            Name = request.PlayerName,
            X = account.X,
            Y = account.Y,
            Z = account.Z,
            Account = account
        };


        var response = MessageEnvelope.Create(MessageType.LoginResponse, envelope.Sequence, 0,
            new LoginResponse { Accepted = true, PlayerId = player.Id.ToString() });

        MessageFramer.WriteMessage(stream, response);
        accepted = true;

        player.Movement.SetRunEnergy(account.RunEnergy);

        Console.WriteLine($"Login accepted: {player.Name} ({player.Id})");
        return player;
    }
    finally
    {
        // Once accepted, HandleClient releases the name on disconnect.
        if (!accepted)
            onlineNames.TryRemove(request.PlayerName, out _);
    }
}