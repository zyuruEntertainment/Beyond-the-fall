using UnityEngine;
using UnityEngine.Tilemaps;

public enum TerrainType
{
    Ground,
    Wall,
    Water,
    Lava
    }

[CreateAssetMenu(fileName = "New Tile Data", menuName = "Tiles/Custom Tile")]
public class TileData : Tile
{
    public TerrainType terrainType;
}
