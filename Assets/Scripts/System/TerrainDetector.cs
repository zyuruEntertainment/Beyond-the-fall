
using UnityEngine;
using UnityEngine.Tilemaps;

public class TerrainDetector : MonoBehaviour
{
    [SerializeField] private Tilemap tilemap;

    private void Update()
    {
        Vector3Int position =
            tilemap.WorldToCell(transform.position);

        TileBase tile = tilemap.GetTile(position);

        Debug.Log("Posisi cell: " + position);
        Debug.Log("Tile: " + (tile == null ? "NULL" : tile.name));

        if (tile is TileData data)
        {
            Debug.Log("Terrain: " + data.terrainType);
        }
    }
}
