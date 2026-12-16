namespace SessionScape.Main.Protocol {
 public enum MessageType {
 EchoRequest=9001,EchoResponse=9002,LoginRequest=1,LoginResponse=2,ChatRequest=1001,ChatResponse=1002,
 EntitySnapshotList=2001,EntityMovementUpdate=2002,EntityUpdate=2003,EntityRemoved=2004,
 ChunkSnapshot=3001,MapSyncRequest=3002,MapUpToDate=3003,MapSyncComplete=3004,
 InteractionRequest=4001,InteractionResponse=4002,RunRequest=5001,RunUpdate=5002,RunEnergyUpdate=5003,
 InventorySnapshot=5101,SkillSnapshot=5102,GatheringUpdate=5103
 }} 