using UnityEngine;
using UnityEngine.Tilemaps;

namespace StudentGrowth
{
    /// <summary>
    /// 一间房的「房间壳」瓦片集：把整张地板图 / 墙图按 64px 切成的 Sprite 与 Tile 都作为子资产挂在这里。
    /// 纯数据容器，由编辑器构建器生成（见 BedroomEditableSceneBuilder），运行时不读它。
    /// 下标约定：index = topRow * columns + column，topRow 0 是画布最上一行。
    /// </summary>
    public sealed class RoomShellTileSet : ScriptableObject
    {
        [SerializeField] private int columns;
        [SerializeField] private int rows;
        [SerializeField] private TileBase[] floorTiles = new TileBase[0];
        [SerializeField] private TileBase[] wallTiles = new TileBase[0];

        public int Columns => columns;
        public int Rows => rows;
        public TileBase[] FloorTiles => floorTiles;
        public TileBase[] WallTiles => wallTiles;

        public void Configure(int columnCount, int rowCount, TileBase[] floor, TileBase[] wall)
        {
            columns = columnCount;
            rows = rowCount;
            floorTiles = floor;
            wallTiles = wall;
        }
    }
}
