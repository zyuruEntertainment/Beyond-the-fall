using UnityEngine;
using UnityEngine.Tilemaps;

public class TerrainDetector : MonoBehaviour
{
    [SerializeField] private Tilemap tilemap;
    [SerializeField] private TerrainDetector detector;

    public TerrainType CurrentTerrain { get; private set; }

    private void Update()
    {
        Vector3Int position =
            tilemap.WorldToCell(transform.position);

        TileBase tile = tilemap.GetTile(position);

        if (tile is TileData data)
        {
            CurrentTerrain = data.terrainType;
        }

        if (detector.CurrentTerrain == TerrainType.Water)
        {
            Debug.Log("player sedang berada di air");
        }
    }
}
