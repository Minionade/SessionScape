using SessionScape.Client.Assets.Scripts.World;
using SessionScape.Main.World;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SessionScape.Client.Assets.Editor
{
    /// <summary>
    /// Finds and fixes map problems that are hard to see by eye:
    /// chunk seams and tile connections that only exist on one side.
    /// </summary>
    public static class MapValidationMenu
    {
        private const string Root = "SessionScape/Map/";

        [MenuItem(Root + "Validate")]
        private static void Validate() => Run(fixSeams: false, fixConnections: false);

        [MenuItem(Root + "Stitch Chunk Seams")]
        private static void StitchSeams() => Run(fixSeams: true, fixConnections: false);

        // A one-way connection is already impassable in game, so clearing it only tidies the data.
        [MenuItem(Root + "Clear One-Way Connections")]
        private static void ClearOneWay() => Run(fixSeams: false, fixConnections: true);

        private static void Run(bool fixSeams, bool fixConnections)
        {
            MapBuilder map = Object.FindAnyObjectByType<MapBuilder>();

            if (map == null)
            {
                Debug.LogError("No MapBuilder in the open scene.");
                return;
            }

            map.ValidateRegisteredChunks();

            int seams = CheckSeams(map, fixSeams);
            int oneWay = CheckConnections(map, fixConnections);

            foreach (ChunkObject chunk in map.Chunkmap.Values)
            {
                if (fixSeams)
                    chunk.RebuildMesh();

                if (fixSeams || fixConnections)
                    EditorUtility.SetDirty(chunk);
            }

            if (fixSeams || fixConnections)
                EditorSceneManager.MarkSceneDirty(map.gameObject.scene);

            Debug.Log($"Map check: {seams} mismatched seam vertices{(fixSeams ? " (fixed)" : "")}, " +
                      $"{oneWay} one-way connections{(fixConnections ? " (cleared)" : "")}.");
        }

        private static int CheckSeams(MapBuilder map, bool fix)
        {
            int size = WorldConstants.ChunkSize;
            Dictionary<Vector2Int, List<(ChunkObject chunk, int index)>> vertices = new();

            foreach (var ((chunkX, chunkZ), chunk) in map.Chunkmap)
            {
                for (int x = 0; x <= size; x++)
                {
                    for (int z = 0; z <= size; z++)
                    {
                        if (x > 0 && x < size && z > 0 && z < size)
                            continue;

                        Vector2Int key = new(chunkX * size + x, chunkZ * size + z);

                        if (!vertices.TryGetValue(key, out var copies))
                            vertices[key] = copies = new();

                        copies.Add((chunk, chunk.Data.GetVertexIndex(x, z)));
                    }
                }
            }

            int mismatched = 0;
            HashSet<ChunkObject> recorded = new();

            foreach (var copies in vertices.Values)
            {
                VertexData first = copies[0].chunk.Data.Vertexmap[copies[0].index];
                float height = 0f;
                int r = 0, g = 0, b = 0, a = 0;
                bool differs = false;

                foreach (var (chunk, index) in copies)
                {
                    VertexData v = chunk.Data.Vertexmap[index];
                    differs |= !Mathf.Approximately(v.Height, first.Height) ||
                               v.R != first.R || v.G != first.G || v.B != first.B || v.A != first.A;
                    height += v.Height;
                    r += v.R;
                    g += v.G;
                    b += v.B;
                    a += v.A;
                }

                if (!differs)
                    continue;

                mismatched++;

                if (!fix)
                    continue;

                int n = copies.Count;
                VertexData average = new()
                {
                    Height = height / n,
                    R = (byte)(r / n),
                    G = (byte)(g / n),
                    B = (byte)(b / n),
                    A = (byte)(a / n)
                };

                foreach (var (chunk, index) in copies)
                {
                    if (recorded.Add(chunk))
                        Undo.RecordObject(chunk, "Stitch Chunk Seams");

                    chunk.Data.Vertexmap[index] = average;
                }
            }

            return mismatched;
        }

        private static int CheckConnections(MapBuilder map, bool fix)
        {
            (TileConnections direction, int dx, int dz)[] directions =
            {
                (TileConnections.north, 0, 1),
                (TileConnections.south, 0, -1),
                (TileConnections.east, 1, 0),
                (TileConnections.west, -1, 0),
            };

            int count = 0;
            HashSet<ChunkObject> recorded = new();

            foreach (ChunkObject chunk in map.Chunkmap.Values)
            {
                for (int x = 0; x < WorldConstants.ChunkSize; x++)
                {
                    for (int z = 0; z < WorldConstants.ChunkSize; z++)
                    {
                        TileCoordinateMath.LocalToWorldTile(chunk.Data.X, chunk.Data.Z, x, z,
                            out int worldX, out int worldZ);

                        foreach (var (direction, dx, dz) in directions)
                        {
                            int index = chunk.Data.GetTileIndex(x, z);

                            if (!chunk.Data.Tilemap[index].Connections.HasFlag(direction))
                                continue;

                            TileCoordinateMath.WorldToChunkCoord(worldX + dx, worldZ + dz,
                                out int otherX, out int otherZ);

                            // Edges that lead off the map are not a problem.
                            if (!map.TryGetChunk(otherX, otherZ, out ChunkObject other))
                                continue;

                            TileCoordinateMath.WorldToLocalTile(worldX + dx, worldZ + dz,
                                out int localX, out int localZ);

                            TileConnections back = TileCoordinateMath.GetOpposite(direction);

                            if (other.Data.GetTileConnections(localX, localZ).HasFlag(back))
                                continue;

                            count++;

                            if (!fix)
                                continue;

                            if (recorded.Add(chunk))
                                Undo.RecordObject(chunk, "Clear One-Way Connections");

                            TileData tile = chunk.Data.Tilemap[index];
                            tile.Connections &= ~direction;
                            chunk.Data.Tilemap[index] = tile;
                        }
                    }
                }
            }

            return count;
        }
    }
}
