using SessionScape.Main.World;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SessionScape.Server.Simulation.World
{
    public class WorldMap
    {
        private readonly ConcurrentDictionary<(int x, int z), Chunk> _chunks = new();
        private string _cachedMapHash;

        public WorldMap()
        { }

        public void RegisterChunk(int x, int z, Chunk chunk)
        {
            _chunks[(x, z)] = chunk;
            _cachedMapHash = null;
        }

        public void UnregisterChunk(int x, int z)
        {
            _chunks.Remove((x, z), out _);
            _cachedMapHash = null;
        }

        public IEnumerable<Chunk> GetAllChunks() => _chunks.Values;

        public string ComputeMapHash()
        {
            if (_cachedMapHash == null)
            {
                List<ChunkManifest> manifestEntries = new();

                foreach (Chunk chunk in _chunks.Values)
                {
                    manifestEntries.Add(new ChunkManifest
                    {
                        ChunkX = chunk.LocalX,
                        ChunkZ = chunk.LocalZ,
                        ContentHash = chunk.ContentHash
                    });
                }

                _cachedMapHash = MapManifestSerializer.ComputeMapHash(manifestEntries);
            }

            return _cachedMapHash;
        }

        private bool TryGetNeighbor(Tile tile, int searchX, int searchZ, out Tile neighbor)
        {
            neighbor = null;

            int worldX = tile.WorldX + searchX;
            int worldZ = tile.WorldZ + searchZ;

            if (!TryGetChunkFromWorld(worldX, worldZ, out Chunk neighborChunk))
                return false;

            TileCoordinateMath.WorldToLocalTile(worldX, worldZ, out int localX, out int localZ);

            neighbor = neighborChunk.GetTile(localX, localZ);

            if (neighbor == null)
                return false;

            return true;
        }

        private bool CanMoveBetween(Tile from, Tile to, int offsetX, int offsetZ)
        {
            if (offsetX == 0 || offsetZ == 0)
                return CanStep(from, to, offsetX, offsetZ);

            // A diagonal is only open if both L-shaped routes around the corner are.
            return TryGetNeighbor(from, offsetX, 0, out Tile horizontal) &&
                   TryGetNeighbor(from, 0, offsetZ, out Tile vertical) &&
                   CanStep(from, horizontal, offsetX, 0) &&
                   CanStep(horizontal, to, 0, offsetZ) &&
                   CanStep(from, vertical, 0, offsetZ) &&
                   CanStep(vertical, to, offsetX, 0);
        }

        private static bool CanStep(Tile from, Tile to, int offsetX, int offsetZ)
        {
            if (!from.Walkable || !to.Walkable)
                return false;

            TileConnections direction = TileCoordinateMath.GetDirection(offsetX, offsetZ);

            return from.Connections.HasFlag(direction) &&
                   to.Connections.HasFlag(TileCoordinateMath.GetOpposite(direction));
        }

        public bool TryGetChunkFromLocal(int chunkX, int chunkZ, out Chunk chunk)
        {
            chunk = null;
            if (!_chunks.ContainsKey((chunkX, chunkZ)))
                return false;

            chunk = _chunks[(chunkX, chunkZ)];
            return true;
        }
        
        public bool TryGetChunkFromWorld(int worldX, int worldZ, out Chunk chunk)
        {
            TileCoordinateMath.WorldToChunkCoord(worldX, worldZ, out int chunkX, out int chunkZ);
            return TryGetChunkFromLocal(chunkX, chunkZ, out chunk);
        }

        public bool TryGetTile(int worldX, int worldZ, out Tile tile)
        {
            tile = null;
            if (!TryGetChunkFromWorld(worldX, worldZ, out Chunk chunk))
                return false;

            TileCoordinateMath.WorldToLocalTile(worldX, worldZ, out int localX, out int localZ);
            tile = chunk.GetTile(localX, localZ);

            return tile != null;
        }

        public List<Tile> GetTileNeighbors(Tile targetTile, bool onlyValidTiles = false)
        {
            List<Tile> neighbors = new();

            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && z == 0)
                        continue;

                    if (!TryGetNeighbor(targetTile, x, z, out Tile neighborTile))
                        continue;

                    if (onlyValidTiles && !CanMoveBetween(targetTile, neighborTile, x, z))
                        continue;

                    neighbors.Add(neighborTile);
                }
            }

            return neighbors;
        }
    }
}
